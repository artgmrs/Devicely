using Devicely.Application.Services;
using Devicely.Database.Context;
using Devicely.Database.Entities;
using Devicely.Domain.Constants;
using Devicely.Domain.Enums;
using Devicely.Test.Configuration;
using Microsoft.EntityFrameworkCore;

namespace Devicely.Test.Application;

public class ReservationServiceTest
{
    [Theory, AutoDomainData]
    public async Task ReserveDeviceAsync_ShouldCreateReservationAndSetDeviceInUse(ReservationService sut, DevicelyDbContext context, Device device)
    {
        device.State = DeviceState.Available;
        device.IsDeleted = false;
        device.Id = 0;
        context.Devices.Add(device);
        await context.SaveChangesAsync();

        var reservation = await sut.ReserveDeviceAsync(device.Id, "tester@example.com", "QA sprint");

        Assert.NotNull(reservation);
        Assert.Equal(ReservationStatus.Active, reservation.Status);
        Assert.Equal(device.Id, reservation.DeviceId);

        var updatedDevice = await context.Devices.FindAsync(device.Id);
        Assert.Equal(DeviceState.InUse, updatedDevice!.State);
    }

    [Theory, AutoDomainData]
    public async Task ReserveDeviceAsync_ShouldWriteAuditEntry(ReservationService sut, DevicelyDbContext context, Device device)
    {
        device.State = DeviceState.Available;
        device.IsDeleted = false;
        device.Id = 0;
        context.Devices.Add(device);
        await context.SaveChangesAsync();

        await sut.ReserveDeviceAsync(device.Id, "tester@example.com", null);

        var audit = await context.DeviceAudits.FirstOrDefaultAsync(a => a.DeviceId == device.Id);
        Assert.NotNull(audit);
        Assert.Equal(AuditAction.Reserved, audit.Action);
        Assert.Equal(DeviceState.Available, audit.PreviousState);
        Assert.Equal(DeviceState.InUse, audit.NewState);
    }

    [Theory, AutoDomainData]
    public async Task ReserveDeviceAsync_ShouldThrow_WhenDeviceNotFound(ReservationService sut)
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.ReserveDeviceAsync(1999, "tester", null));
    }

    [Theory, AutoDomainData]
    public async Task ReserveDeviceAsync_ShouldThrow_WhenDeviceIsDeleted(ReservationService sut, DevicelyDbContext context, Device device)
    {
        device.State = DeviceState.Available;
        device.IsDeleted = true;
        device.Id = 0;
        context.Devices.Add(device);
        await context.SaveChangesAsync();

        await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.ReserveDeviceAsync(device.Id, "tester", null));
    }

    [Theory, AutoDomainData]
    public async Task ReserveDeviceAsync_ShouldThrow_WhenDeviceIsInUse(ReservationService sut, DevicelyDbContext context, Device device)
    {
        device.State = DeviceState.InUse;
        device.IsDeleted = false;
        device.Id = 0;
        context.Devices.Add(device);
        await context.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.ReserveDeviceAsync(device.Id, "tester", null));
    }

    [Theory, AutoDomainData]
    public async Task ReserveDeviceAsync_ShouldThrow_WhenDeviceIsInactive(ReservationService sut, DevicelyDbContext context, Device device)
    {
        device.State = DeviceState.Inactive;
        device.IsDeleted = false;
        device.Id = 0;
        context.Devices.Add(device);
        await context.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.ReserveDeviceAsync(device.Id, "tester", null));
    }

    [Theory, AutoDomainData]
    public async Task ReleaseReservationAsync_ShouldReleaseAndSetDeviceAvailable(ReservationService sut, DevicelyDbContext context, Device device)
    {
        device.State = DeviceState.Available;
        device.IsDeleted = false;
        device.Id = 0;
        context.Devices.Add(device);
        await context.SaveChangesAsync();

        var reservation = await sut.ReserveDeviceAsync(device.Id, "tester", null);

        var released = await sut.ReleaseReservationAsync(reservation.Id);

        Assert.NotNull(released);
        Assert.Equal(ReservationStatus.Released, released.Status);
        Assert.NotNull(released.ReleasedAt);

        var updatedDevice = await context.Devices.FindAsync(device.Id);
        Assert.Equal(DeviceState.Available, updatedDevice!.State);
    }

    [Theory, AutoDomainData]
    public async Task ReleaseReservationAsync_ShouldReturnNull_WhenReservationNotFound(ReservationService sut)
    {
        var result = await sut.ReleaseReservationAsync(9999);

        Assert.Null(result);
    }

    [Theory, AutoDomainData]
    public async Task ReleaseReservationAsync_ShouldThrow_WhenReservationIsNotActive(ReservationService sut, DevicelyDbContext context, Device device)
    {
        device.State = DeviceState.Available;
        device.IsDeleted = false;
        device.Id = 0;
        context.Devices.Add(device);
        await context.SaveChangesAsync();

        var reservation = await sut.ReserveDeviceAsync(device.Id, "tester", null);
        await sut.ReleaseReservationAsync(reservation.Id);

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.ReleaseReservationAsync(reservation.Id));
    }

    [Theory, AutoDomainData]
    public async Task CancelReservationAsync_ShouldCancelAndSetDeviceAvailable(ReservationService sut, DevicelyDbContext context, Device device)
    {
        device.State = DeviceState.Available;
        device.IsDeleted = false;
        device.Id = 0;
        context.Devices.Add(device);
        await context.SaveChangesAsync();

        var reservation = await sut.ReserveDeviceAsync(device.Id, "tester", null);

        var cancelled = await sut.CancelReservationAsync(reservation.Id);

        Assert.NotNull(cancelled);
        Assert.Equal(ReservationStatus.Cancelled, cancelled.Status);
        Assert.NotNull(cancelled.ReleasedAt);

        var updatedDevice = await context.Devices.FindAsync(device.Id);
        Assert.Equal(DeviceState.Available, updatedDevice!.State);
    }

    [Theory, AutoDomainData]
    public async Task GetReservationByIdAsync_ShouldReturnReservation_WhenExists(ReservationService sut, DevicelyDbContext context, Device device)
    {
        device.State = DeviceState.Available;
        device.IsDeleted = false;
        device.Id = 0;
        context.Devices.Add(device);
        await context.SaveChangesAsync();

        var created = await sut.ReserveDeviceAsync(device.Id, "tester", null);

        var found = await sut.GetReservationByIdAsync(created.Id);

        Assert.NotNull(found);
        Assert.Equal(created.Id, found.Id);
    }

    [Theory, AutoDomainData]
    public async Task GetReservationByIdAsync_ShouldReturnNull_WhenNotExists(ReservationService sut)
    {
        var found = await sut.GetReservationByIdAsync(9999);

        Assert.Null(found);
    }

    [Theory, AutoDomainData]
    public async Task GetActiveReservationForDeviceAsync_ShouldReturnActiveReservation(ReservationService sut, DevicelyDbContext context, Device device)
    {
        device.State = DeviceState.Available;
        device.IsDeleted = false;
        device.Id = 0;
        context.Devices.Add(device);
        await context.SaveChangesAsync();

        var created = await sut.ReserveDeviceAsync(device.Id, "tester", null);

        var active = await sut.GetActiveReservationForDeviceAsync(device.Id);

        Assert.NotNull(active);
        Assert.Equal(created.Id, active.Id);
    }

    [Theory, AutoDomainData]
    public async Task GetActiveReservationForDeviceAsync_ShouldReturnNull_AfterRelease(ReservationService sut, DevicelyDbContext context, Device device)
    {
        device.State = DeviceState.Available;
        device.IsDeleted = false;
        device.Id = 0;
        context.Devices.Add(device);
        await context.SaveChangesAsync();

        var created = await sut.ReserveDeviceAsync(device.Id, "tester", null);
        await sut.ReleaseReservationAsync(created.Id);

        var active = await sut.GetActiveReservationForDeviceAsync(device.Id);

        Assert.Null(active);
    }

    [Theory, AutoDomainData]
    public async Task GetReservations_ShouldFilterByDevice(ReservationService sut, DevicelyDbContext context, Device device)
    {
        device.State = DeviceState.Available;
        device.IsDeleted = false;
        device.Id = 0;
        context.Devices.Add(device);
        await context.SaveChangesAsync();

        context.DeviceReservations.Add(new DeviceReservation
        {
            DeviceId = device.Id,
            ReservedBy = "tester",
            ReservedAt = DateTime.UtcNow,
            Status = ReservationStatus.Active
        });
        await context.SaveChangesAsync();

        var (result, totalCount) = sut.GetReservations(device.Id, null, PaginationConstants.DefaultPageSize, PaginationConstants.DefaultPageNumber);

        Assert.Equal(1, totalCount);
        Assert.Single(result);
        Assert.Equal(device.Id, result[0].DeviceId);

        var (filtered, filteredCount) = sut.GetReservations(9999, null, PaginationConstants.DefaultPageSize, PaginationConstants.DefaultPageNumber);

        Assert.Equal(0, filteredCount);
        Assert.Empty(filtered);
    }

    [Theory, AutoDomainData]
    public async Task GetReservations_ShouldFilterByStatus(ReservationService sut, DevicelyDbContext context, Device device)
    {
        device.State = DeviceState.Available;
        device.IsDeleted = false;
        device.Id = 0;
        context.Devices.Add(device);
        await context.SaveChangesAsync();

        context.DeviceReservations.AddRange(
            new DeviceReservation { DeviceId = device.Id, ReservedBy = "tester", ReservedAt = DateTime.UtcNow, Status = ReservationStatus.Active },
            new DeviceReservation { DeviceId = device.Id, ReservedBy = "tester", ReservedAt = DateTime.UtcNow, Status = ReservationStatus.Released });
        await context.SaveChangesAsync();

        var (active, activeCount) = sut.GetReservations(null, ReservationStatus.Active, PaginationConstants.DefaultPageSize, PaginationConstants.DefaultPageNumber);

        Assert.Equal(1, activeCount);
        Assert.All(active, r => Assert.Equal(ReservationStatus.Active, r.Status));
    }
}
