using Devicely.Application.Services;
using Devicely.Database.Context;
using Devicely.Database.Entities;
using Devicely.Domain.Enums;
using Devicely.Test.Configuration;
using Microsoft.EntityFrameworkCore;

namespace Devicely.Test.Application;

public class ReservationServiceEdgeCaseTest
{
    // Origin: ReservationService.CancelReservationAsync returns null when the reservation id
    // does not exist (mirrors ReleaseReservationAsync behaviour).
    [Theory, AutoDomainData]
    public async Task CancelReservationAsync_ShouldReturnNull_WhenReservationNotFound(ReservationService sut)
    {
        var result = await sut.CancelReservationAsync(9999);

        Assert.Null(result);
    }

    // Origin: ReservationService.CancelReservationAsync calls EnsureReservationIsActive and
    // throws InvalidOperationException when the reservation is no longer Active.
    [Theory, AutoDomainData]
    public async Task CancelReservationAsync_ShouldThrow_WhenReservationIsNotActive(ReservationService sut, DevicelyDbContext context, Device device)
    {
        device.State = DeviceState.Available;
        device.IsDeleted = false;
        device.Id = 0;
        context.Devices.Add(device);
        await context.SaveChangesAsync();

        var reservation = await sut.ReserveDeviceAsync(device.Id, "tester", null);
        await sut.CancelReservationAsync(reservation.Id);

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.CancelReservationAsync(reservation.Id));
    }

    // Origin: ReservationService.ReleaseReservationAsync writes a DeviceAudit with
    // Action=Released, PreviousState=InUse, NewState=Available.
    [Theory, AutoDomainData]
    public async Task ReleaseReservationAsync_ShouldWriteReleasedAuditEntry(ReservationService sut, DevicelyDbContext context, Device device)
    {
        device.State = DeviceState.Available;
        device.IsDeleted = false;
        device.Id = 0;
        context.Devices.Add(device);
        await context.SaveChangesAsync();

        var reservation = await sut.ReserveDeviceAsync(device.Id, "tester", "QA sprint");

        await sut.ReleaseReservationAsync(reservation.Id);

        var audit = await context.DeviceAudits
            .SingleAsync(a => a.DeviceId == device.Id && a.Action == AuditAction.Released);

        Assert.Equal(AuditAction.Released, audit.Action);
        Assert.Equal(DeviceState.InUse, audit.PreviousState);
        Assert.Equal(DeviceState.Available, audit.NewState);
    }

    // Origin: ReservationService.CancelReservationAsync writes a DeviceAudit with
    // Action=ReservationCancelled, PreviousState=InUse, NewState=Available.
    [Theory, AutoDomainData]
    public async Task CancelReservationAsync_ShouldWriteCancelledAuditEntry(ReservationService sut, DevicelyDbContext context, Device device)
    {
        device.State = DeviceState.Available;
        device.IsDeleted = false;
        device.Id = 0;
        context.Devices.Add(device);
        await context.SaveChangesAsync();

        var reservation = await sut.ReserveDeviceAsync(device.Id, "tester", null);

        await sut.CancelReservationAsync(reservation.Id);

        var audit = await context.DeviceAudits
            .OrderBy(a => a.Id)
            .LastAsync(a => a.DeviceId == device.Id);

        Assert.Equal(AuditAction.ReservationCancelled, audit.Action);
        Assert.Equal(DeviceState.InUse, audit.PreviousState);
        Assert.Equal(DeviceState.Available, audit.NewState);
    }

    // Origin: ReservationService.ReleaseReservationAsync throws InvalidOperationException when
    // the device referenced by an active reservation no longer exists in the store.
    [Theory, AutoDomainData]
    public async Task ReleaseReservationAsync_ShouldThrow_WhenReferencedDeviceMissing(ReservationService sut, DevicelyDbContext context)
    {
        // InMemory does not enforce FKs, so a dangling Active reservation is representable.
        context.DeviceReservations.Add(new DeviceReservation
        {
            DeviceId = 9999,
            ReservedBy = "tester",
            ReservedAt = DateTime.UtcNow,
            Status = ReservationStatus.Active
        });
        await context.SaveChangesAsync();
        var reservationId = context.DeviceReservations.Single().Id;

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.ReleaseReservationAsync(reservationId));
    }
}
