using Devicely.Application.Interfaces;
using Devicely.Database.Context;
using Devicely.Database.Entities;
using Devicely.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Devicely.Application.Services;

public class ReservationService(DevicelyDbContext context) : ServiceBase(context), IReservationService
{
    public async Task<DeviceReservation> ReserveDeviceAsync(int deviceId, string reservedBy, string? notes)
    {
        var device = await Context.Devices.FirstOrDefaultAsync(d => d.Id == deviceId && !d.IsDeleted);

        if (device == null)
            throw new KeyNotFoundException($"Device '{deviceId}' was not found.");

        if (device.State != DeviceState.Available)
            throw new InvalidOperationException($"Device '{deviceId}' is not available for reservation.");

        var now = DateTime.UtcNow;

        var reservation = new DeviceReservation
        {
            DeviceId = deviceId,
            ReservedBy = reservedBy,
            ReservedAt = now,
            Status = ReservationStatus.Active,
            Notes = notes
        };

        device.State = DeviceState.InUse;
        device.UpdatedAt = now;

        await Context.DeviceReservations.AddAsync(reservation);
        await Context.DeviceAudits.AddAsync(new DeviceAudit
        {
            DeviceId = deviceId,
            Action = AuditAction.Reserved,
            PreviousState = DeviceState.Available,
            NewState = DeviceState.InUse,
            PerformedBy = reservedBy,
            Details = notes,
            Timestamp = now
        });

        await Context.SaveChangesAsync();

        return reservation;
    }

    public async Task<DeviceReservation?> ReleaseReservationAsync(int reservationId)
    {
        var reservation = await Context.DeviceReservations
            .FirstOrDefaultAsync(r => r.Id == reservationId);

        if (reservation == null) return null;

        EnsureReservationIsActive(reservation);

        var device = await Context.Devices.FindAsync(reservation.DeviceId)
            ?? throw new InvalidOperationException($"Device '{reservation.DeviceId}' referenced by reservation '{reservation.Id}' was not found.");

        var now = DateTime.UtcNow;

        reservation.Status = ReservationStatus.Released;
        reservation.ReleasedAt = now;
        device.State = DeviceState.Available;
        device.UpdatedAt = now;

        await Context.DeviceAudits.AddAsync(new DeviceAudit
        {
            DeviceId = reservation.DeviceId,
            Action = AuditAction.Released,
            PreviousState = DeviceState.InUse,
            NewState = DeviceState.Available,
            PerformedBy = reservation.ReservedBy,
            Details = $"Reservation '{reservation.Id}' released.",
            Timestamp = now
        });

        await Context.SaveChangesAsync();

        return reservation;
    }

    public async Task<DeviceReservation?> CancelReservationAsync(int reservationId)
    {
        var reservation = await Context.DeviceReservations
            .FirstOrDefaultAsync(r => r.Id == reservationId);

        if (reservation == null) return null;

        EnsureReservationIsActive(reservation);

        var device = await Context.Devices.FindAsync(reservation.DeviceId)
            ?? throw new InvalidOperationException($"Device '{reservation.DeviceId}' referenced by reservation '{reservation.Id}' was not found.");

        var now = DateTime.UtcNow;

        reservation.Status = ReservationStatus.Cancelled;
        reservation.ReleasedAt = now;
        device.State = DeviceState.Available;
        device.UpdatedAt = now;

        await Context.DeviceAudits.AddAsync(new DeviceAudit
        {
            DeviceId = reservation.DeviceId,
            Action = AuditAction.ReservationCancelled,
            PreviousState = DeviceState.InUse,
            NewState = DeviceState.Available,
            PerformedBy = reservation.ReservedBy,
            Details = $"Reservation '{reservation.Id}' cancelled.",
            Timestamp = now
        });

        await Context.SaveChangesAsync();

        return reservation;
    }

    public async Task<DeviceReservation?> GetReservationByIdAsync(int reservationId)
        => await Context.DeviceReservations
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == reservationId);

    public async Task<DeviceReservation?> GetActiveReservationForDeviceAsync(int deviceId)
        => await Context.DeviceReservations
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.DeviceId == deviceId && r.Status == ReservationStatus.Active);

    public (List<DeviceReservation> result, int totalCount) GetReservations(int? deviceId, ReservationStatus? status, int pageSize, int pageNumber)
    {
        var query = Context.DeviceReservations.AsQueryable();

        if (deviceId.HasValue)
            query = query.Where(r => r.DeviceId == deviceId.Value);

        if (status.HasValue)
            query = query.Where(r => r.Status == status.Value);

        var totalCount = query.Count();

        var result = query.AsNoTracking()
            .OrderByDescending(r => r.ReservedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return (result, totalCount);
    }

    private static void EnsureReservationIsActive(DeviceReservation reservation)
    {
        if (reservation.Status != ReservationStatus.Active)
            throw new InvalidOperationException($"Reservation '{reservation.Id}' is not active.");
    }
}
