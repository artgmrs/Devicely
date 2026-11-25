using Devicely.Api.Mappings;
using Devicely.Database.Entities;
using Devicely.Domain.Dtos;
using Devicely.Domain.Enums;

namespace Devicely.Test.Api.Mappings;

public class ReservationMappingsTest
{
    // Origin: ReservationMappings.ToDto copies every scalar property of DeviceReservation
    // (Id, DeviceId, ReservedBy, ReservedAt, ReleasedAt, Status, Notes) into ReservationDto.
    [Fact]
    public void ToDto_ShouldMapAllFields()
    {
        var reservedAt = new DateTime(2026, 11, 25, 9, 0, 0, DateTimeKind.Utc);
        var releasedAt = new DateTime(2026, 11, 25, 10, 0, 0, DateTimeKind.Utc);
        var reservation = new DeviceReservation
        {
            Id = 5,
            DeviceId = 3,
            ReservedBy = "tester@example.com",
            ReservedAt = reservedAt,
            ReleasedAt = releasedAt,
            Status = ReservationStatus.Released,
            Notes = "Needed for QA"
        };

        var dto = reservation.ToDto();

        Assert.Equal(5, dto.Id);
        Assert.Equal(3, dto.DeviceId);
        Assert.Equal("tester@example.com", dto.ReservedBy);
        Assert.Equal(reservedAt, dto.ReservedAt);
        Assert.Equal(releasedAt, dto.ReleasedAt);
        Assert.Equal(ReservationStatus.Released, dto.Status);
        Assert.Equal("Needed for QA", dto.Notes);
    }

    // Origin: ReservationMappings.ToPaginatedResultDto maps items through ToDto and
    // copies paging metadata verbatim.
    [Fact]
    public void ToPaginatedResultDto_ShouldMapItemsAndPagingMetadata()
    {
        var reservations = new List<DeviceReservation>
        {
            new() { Id = 1, DeviceId = 1, Status = ReservationStatus.Active, ReservedAt = DateTime.UtcNow },
            new() { Id = 2, DeviceId = 2, Status = ReservationStatus.Cancelled, ReservedAt = DateTime.UtcNow }
        };

        var result = reservations.ToPaginatedResultDto(totalCount: 9, pageNumber: 1, pageSize: 10);

        Assert.Equal(2, result.Items.Count);
        Assert.All(result.Items, i => Assert.IsType<ReservationDto>(i));
        Assert.Equal(9, result.TotalCount);
        Assert.Equal(1, result.PageNumber);
        Assert.Equal(10, result.PageSize);
    }
}
