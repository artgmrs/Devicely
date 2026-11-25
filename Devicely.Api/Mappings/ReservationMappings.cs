using Devicely.Database.Entities;
using Devicely.Domain.Dtos;

namespace Devicely.Api.Mappings;

public static class ReservationMappings
{
    public static ReservationDto ToDto(this DeviceReservation reservation)
    {
        return new ReservationDto
        {
            Id = reservation.Id,
            DeviceId = reservation.DeviceId,
            ReservedBy = reservation.ReservedBy,
            ReservedAt = reservation.ReservedAt,
            ReleasedAt = reservation.ReleasedAt,
            Status = reservation.Status,
            Notes = reservation.Notes
        };
    }

    public static List<ReservationDto> ToDtoList(this List<DeviceReservation> reservations)
        => reservations.Select(r => r.ToDto()).ToList();

    public static PaginatedResultDto<ReservationDto> ToPaginatedResultDto(this List<DeviceReservation> result, int totalCount, int pageNumber, int pageSize)
    {
        return new PaginatedResultDto<ReservationDto>
        {
            Items = result.ToDtoList(),
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }
}
