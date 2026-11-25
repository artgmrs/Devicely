# Relatório de testes de revisão — device-operations-suite

## Branch / SHA
- Branch de testes: `agent/device-operations-suite-review-tests`
- Base: `agent/device-operations-suite` @ `3ea6149` (`feat: add device fleet operations suite`)
- Produção **não foi alterada**; apenas testes e infraestrutura de teste (referência ao projeto `Devicely.Api` no `.csproj` de teste + pacotes transitivos de Swagger herdados dessa referência, refletidos no `packages.lock.json`).

## Resultado do `dotnet test`
- `dotnet test Devicely.Test/Devicely.Test.csproj`
- **80 aprovados, 0 falhas, 0 ignorados** (688 ms). Nenhum teste reproduz bug com falha — ver seção "Bugs / limites".

## Testes adicionados (32 novos; 48 originais)

### API — Controllers (`Devicely.Test/Api/Controllers/`) — 14
Testes unitários dos controllers com `IReservationService` / `IDeviceImportService` / `IDeviceAuditService` mockados (Moq) e `NullLogger`. Fecham a lacuna "controllers/mappings" do replay sem subir o pipeline HTTP (ver limite de WebApplicationFactory abaixo).
- `ReservationsControllerTest` (8): `GetReservations` 200 + `PaginatedResultDto`; `GetReservationById` 200/404; `ReserveDevice` 201 `CreatedAtAction` → `GetReservationById` com `RouteValues["id"]`; `ReleaseReservation` 200/404; `CancelReservation` 200/404.
- `DeviceImportsControllerTest` (4): `ImportDevices` 201 `CreatedAtAction` → `GetImportResult` com `RouteValues["batchId"]`; `GetImportResult` 200/404; `GetImportBatches` 200 + paginação.
- `DeviceAuditControllerTest` (2): `GetAuditHistory` 200 + paginação; `GetDeviceAuditHistory` delega com `deviceId` concreto e filtro de ação nulo.
- **Origem das asserções**: contrato de cada action (status code, DTO mapeado, nomes de action/route) lido em `Devicely.Api/Controllers/*`. Documentada em comentário `// Origin:` por teste.

### API — Mappings (`Devicely.Test/Api/Mappings/`) — 9
Testam as extensões `ToDto` / `ToEntity` / `ToPaginatedResultDto` campo a campo.
- `DeviceMappingExtensionsTest` (3): `Device.ToDto` mapeia todos os escalares; `CreateDeviceDto.ToEntity` mapeia Name/Brand/State deixando Id/audit no default; `EditDeviceDto.ToEntity` só atribui `State` quando `HasValue` (quando nulo fica em `(DeviceState)0`) — derivado de `DeviceMappingExtensions.cs:83-86`.
- `ReservationMappingsTest` (2), `ImportMappingsTest` (2), `DeviceAuditMappingsTest` (2): `ToDto` copia todos os escalares; `ToPaginatedResultDto` mapeia itens via `ToDto` e copia `TotalCount`/`PageNumber`/`PageSize` verbatim.

### Application — edge cases de reserva (`ReservationServiceEdgeCaseTest`) — 5
- `CancelReservationAsync` → `null` quando reserva inexistente; lança `InvalidOperationException` quando a reserva já não está `Active` (`EnsureReservationIsActive`).
- `ReleaseReservationAsync` / `CancelReservationAsync` gravam `DeviceAudit` com `Action=Released`/`ReservationCancelled`, `PreviousState=InUse`, `NewState=Available`.
- `ReleaseReservationAsync` lança `InvalidOperationException` quando o device referenciado por uma reserva `Active` não existe (InMemory não força FK, logo o estado pendente é representável) — deriva de `ReservationService.cs:61-62`.

### Application — concorrência de reserva (`ReservationConcurrencyTest`) — 2
- `ReserveDeviceAsync_SecondReservationOnSameDevice_ShouldThrow`: após a 1ª reserva confirmada (device → `InUse`), a 2ª reserva no **mesmo device** lança `InvalidOperationException` ("not available"); confirma exatamente **1** reserva `Active`. Metade determinística do cenário "duas reservas no mesmo device".
- `Store_AllowsTwoActiveReservationsForSameDevice_NoUniqueConstraint`: documenta que **nem o serviço nem a migration** impõem unicidade de `(DeviceId, Status=Active)` — duas reservas `Active` para o mesmo device são persistíveis. Ver "Bugs / limites".

### Application — atomicidade de importação (`DeviceImportAtomicityTest`) — 2
- `ImportAsync_MixedBatch_PersistsOnlyValidDevices`: lote misto persiste **apenas** o device válido como linha real em `Devices` e **nenhuma** linha para o item inválido (nome vazio). Prova semântica por-item (não all-or-nothing). Complementa os testes originais, que só verificavam contadores do DTO e `DeviceId` nulo, não as linhas persistidas.
- `ImportAsync_AllInvalid_CreatesNoDevicesAndMarksBatchFailed`: lote 100% inválido → `SucceededItems=0`, batch `Failed`, contagem de `Devices` inalterada.

## Capítulos antes impossíveis — cobertura
- **Controllers/mappings** (antes sem referência ao `Devicely.Api` no projeto de teste): adicionada a `ProjectReference` → 23 testes de controller+mapping agora possíveis.
- **Transições de reserva/liberação/cancelamento e auditoria**: cobertas por `ReservationServiceEdgeCaseTest` + concorrência.
- **Importação em lote com falhas parciais/atomicidade**: cobertura explícita de persistência real (não só DTO) via `DeviceImportAtomicityTest`.
- **Concorrência de duas reservas no mesmo device**: parte determinística coberta; corrida real a nível de banco permanece **não verificada** (ver limites).

## Bugs / limites
1. **Sem proteção de unicidade para reserva ativa (potencial bug de concorrência).** `ReserveDeviceAsync` relê `device.State` no início da chamada, mas não há transação/lock nem índice único em `(DeviceId, Status=Active)`. A migration `20261125110213_FleetOperations` cria apenas índices **não-únicos** `IX_DeviceReservations_DeviceId` e `IX_DeviceReservations_Status`. Sob concorrência real (dois requests lendo `Available` antes de qualquer commit), ambos podem passar o guard e criar duas reservas `Active` no mesmo device. Documentado por `Store_AllowsTwoActiveReservationsForSameDevice_NoUniqueConstraint`. **Não corrigido** (fora de escopo desta tarefa). A corrida em tempo de commit não foi reproduzida porque exige PostgreSQL (ver abaixo).
2. **PostgreSQL / migration real NÃO verificados.** Docker daemon indisponível no ambiente (`npipe:////./pipe/dockerDesktopLinuxEngine` não encontrado; `docker info` retorna erro de Server). Portanto **não** foram usados Testcontainers; migration real, locking de linha e constraints de banco não foram exercidos. Os testes de serviço usam EF Core InMemory (um banco único por fixture em `AutoDomainDataAttribute`), que **não** força FKs, transações nem unicidade — logo não substitui a verificação em Postgres e é tratado como tal, não como equivalente.
3. **WebApplicationFactory (API in-process) inviável sem Docker.** `Devicely.Api/Program.cs:46` chama `app.Services.ApplyMigrations()` → `DbContext.Database.Migrate()` sobre Npgsql, incondicionalmente no startup. Subir `WebApplicationFactory<Program>` dispararia `Migrate()` contra Postgres (indisponível); e sobrescrever o provider para InMemory faria `Migrate()` lançar (InMemory não suporta migrations). Por isso os controllers foram cobertos por testes unitários diretos (mocks de serviço), que validam status codes, DTOs mapeados e nomes de action/route, mas **não** o binding/roteamento/DI do pipeline HTTP. Essa cobertura de integração permanece não verificada enquanto Docker estiver ausente.

## Como o macro gera replay desta branch
1. Fazer checkout da branch de testes:
   `git checkout agent/device-operations-suite-review-tests`
2. Rodar a suíte: `dotnet test Devicely.Test/Devicely.Test.csproj`
   - Esperado: 80 aprovados, 0 falhas (sem Docker).
3. Para exercer os capítulos hoje não verificados (Postgres/migration/WebApplicationFactory/corrida real), subir Docker Desktop e adicionar Testcontainers PostgreSQL + `Microsoft.AspNetCore.Mvc.Testing`; tornar `ApplyMigrations` condicional ao ambiente para permitir WAF. Enquanto Docker estiver ausente, esses itens devem continuar marcados como não verificados.
