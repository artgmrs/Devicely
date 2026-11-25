using Devicely.Application.Services;
using Devicely.Database.Context;
using Devicely.Database.Entities;
using Devicely.Domain.Dtos;
using Devicely.Domain.Enums;
using Devicely.Test.Configuration;
using Microsoft.EntityFrameworkCore;

namespace Devicely.Test.Application;

public class DeviceImportAtomicityTest
{
    // Origin: DeviceImportService.ImportAsync validates each item and only queues the
    // valid ones into pendingItems; invalid items are recorded as Failed results and are
    // never turned into Device rows (DeviceImportService.cs:32-101). The batch is then
    // saved once. This proves the import is NON-atomic at batch granularity but atomic
    // per item: a mixed batch persists exactly the valid devices and NONE of the invalid
    // ones, rather than rolling the whole batch back. The existing suite asserts the
    // result-DTO counts and the null DeviceId of the failed item, but not the actual
    // persisted device rows — this test closes that gap.
    [Theory, AutoDomainData]
    public async Task ImportAsync_MixedBatch_PersistsOnlyValidDevices(
        DeviceImportService sut, DevicelyDbContext context)
    {
        var request = new DeviceImportRequestDto
        {
            FileName = "devices.csv",
            Items =
            [
                new DeviceImportItemDto { RowNumber = 1, Name = "Valid Import Device", Brand = "Brand A", State = DeviceState.Available },
                new DeviceImportItemDto { RowNumber = 2, Name = "", Brand = "Brand B", State = DeviceState.Available }
            ]
        };

        var result = await sut.ImportAsync(request);

        Assert.Equal(1, result.SucceededItems);
        Assert.Equal(1, result.FailedItems);

        // The valid item became a real, persisted Device row.
        var validDevice = await context.Devices.SingleOrDefaultAsync(d => d.Name == "Valid Import Device");
        Assert.NotNull(validDevice);
        Assert.Equal(DeviceState.Available, validDevice!.State);

        // The failed item (blank name) produced NO Device row: the batch was not rolled
        // back for the valid item, and the invalid item was not partially persisted.
        var blankNamed = await context.Devices.CountAsync(d => d.Name == "" && d.Brand == "Brand B");
        Assert.Equal(0, blankNamed);
    }

    // Origin: when every item fails validation, ImportService queues nothing into
    // pendingItems, so SucceededItems == 0 and the batch status becomes Failed
    // (DeviceImportService.cs:103-109). No Device rows are created at all, confirming
    // that a fully-invalid batch is effectively a no-op on the Devices table while still
    // persisting the batch + per-item failure record for auditing.
    [Theory, AutoDomainData]
    public async Task ImportAsync_AllInvalid_CreatesNoDevicesAndMarksBatchFailed(
        DeviceImportService sut, DevicelyDbContext context)
    {
        var devicesBefore = await context.Devices.CountAsync();

        var request = new DeviceImportRequestDto
        {
            FileName = "devices.csv",
            Items =
            [
                new DeviceImportItemDto { RowNumber = 1, Name = "", Brand = "Brand A", State = DeviceState.Available },
                new DeviceImportItemDto { RowNumber = 2, Name = "Device B", Brand = "Brand B", State = (DeviceState)99 }
            ]
        };

        var result = await sut.ImportAsync(request);

        Assert.Equal(0, result.SucceededItems);
        Assert.Equal(2, result.FailedItems);

        var batch = await context.DeviceImportBatches.FindAsync(result.BatchId);
        Assert.Equal(ImportBatchStatus.Failed, batch!.Status);

        var devicesAfter = await context.Devices.CountAsync();
        Assert.Equal(devicesBefore, devicesAfter);
    }
}
