using Devicely.Database.Entities;
using Devicely.Domain.Enums;

namespace Devicely.Application.Interfaces;

public interface IReservationService
{
    Task<DeviceReservation> ReserveDeviceAsync(int deviceId, string reservedBy, string? notes);
    Task<DeviceReservation?> ReleaseReservationAsync(int reservationId);
    Task<DeviceReservation?> CancelReservationAsync(int reservationId);
    Task<DeviceReservation?> GetReservationByIdAsync(int reservationId);
    Task<DeviceReservation?> GetActiveReservationForDeviceAsync(int deviceId);
    (List<DeviceReservation> result, int totalCount) GetReservations(int? deviceId, ReservationStatus? status, int pageSize, int pageNumber);
}
