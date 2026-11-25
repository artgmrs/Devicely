using Devicely.Application.Services;
using Devicely.Database.Context;
using Devicely.Database.Entities;
using Devicely.Domain.Enums;
using Devicely.Test.Configuration;
using Microsoft.EntityFrameworkCore;

namespace Devicely.Test.Application;

public class ReservationConcurrencyTest
{
    // Origin: ReserveDeviceAsync guards on device.State != DeviceState.Available
    // (ReservationService.cs:18-19) and, on success, flips the device to InUse
    // (line 32) before SaveChanges. Therefore a SECOND reservation attempt on the
    // SAME device, issued after the first has committed, must observe InUse and throw
    // InvalidOperationException. This is the application-level protection against two
    // active reservations on one device and the deterministic half of the
    // "duas reservas no mesmo device" scenario.
    [Theory, AutoDomainData]
    public async Task ReserveDeviceAsync_SecondReservationOnSameDevice_ShouldThrow(
        ReservationService sut, DevicelyDbContext context, Device device)
    {
        device.State = DeviceState.Available;
        device.IsDeleted = false;
        device.Id = 0;
        context.Devices.Add(device);
        await context.SaveChangesAsync();

        var first = await sut.ReserveDeviceAsync(device.Id, "first@example.com", null);
        Assert.Equal(ReservationStatus.Active, first.Status);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.ReserveDeviceAsync(device.Id, "second@example.com", null));
        Assert.Contains("not available", ex.Message);

        // Guard held: exactly one active reservation exists for the device.
        var activeCount = await context.DeviceReservations
            .CountAsync(r => r.DeviceId == device.Id && r.Status == ReservationStatus.Active);
        Assert.Equal(1, activeCount);

        var reloaded = await context.Devices.FindAsync(device.Id);
        Assert.Equal(DeviceState.InUse, reloaded!.State);
    }

    // Origin: ReserveDeviceAsync re-reads the device state at the start of every call
    // (line 13) but neither the service nor the FleetOperations migration enforces a DB
    // uniqueness constraint on (DeviceId, Status=Active) — the migration only creates the
    // non-unique IX_DeviceReservations_DeviceId / IX_DeviceReservations_Status indexes.
    // So protection against two active reservations depends entirely on the two callers
    // not both reading "Available" before either commits. This test documents the gap:
    // two Active reservations for the same device ARE representable in the store, and the
    // single-active invariant is NOT enforced by any constraint (only by the read-check
    // under non-concurrent access). A true commit-time race requires PostgreSQL row
    // locking / a unique index and is left unverified here (Docker/Testcontainers absent).
    [Theory, AutoDomainData]
    public async Task Store_AllowsTwoActiveReservationsForSameDevice_NoUniqueConstraint(
        DevicelyDbContext context, Device device)
    {
        device.State = DeviceState.InUse;
        device.IsDeleted = false;
        device.Id = 0;
        context.Devices.Add(device);
        await context.SaveChangesAsync();

        context.DeviceReservations.Add(new DeviceReservation
        {
            DeviceId = device.Id,
            ReservedBy = "first@example.com",
            ReservedAt = DateTime.UtcNow,
            Status = ReservationStatus.Active
        });
        context.DeviceReservations.Add(new DeviceReservation
        {
            DeviceId = device.Id,
            ReservedBy = "second@example.com",
            ReservedAt = DateTime.UtcNow,
            Status = ReservationStatus.Active
        });

        // No store-level constraint rejects the second active reservation.
        await context.SaveChangesAsync();

        var activeCount = await context.DeviceReservations
            .CountAsync(r => r.DeviceId == device.Id && r.Status == ReservationStatus.Active);
        Assert.Equal(2, activeCount);
    }
}
