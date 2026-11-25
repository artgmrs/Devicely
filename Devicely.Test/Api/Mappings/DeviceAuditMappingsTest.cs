using Devicely.Api.Mappings;
using Devicely.Database.Entities;
using Devicely.Domain.Dtos;
using Devicely.Domain.Enums;

namespace Devicely.Test.Api.Mappings;

public class DeviceAuditMappingsTest
{
    // Origin: DeviceAuditMappings.ToDto copies every scalar property of DeviceAudit
    // (Id, DeviceId, Action, PreviousState, NewState, Details, PerformedBy, Timestamp)
    // into DeviceAuditDto without transformation.
    [Fact]
    public void ToDto_ShouldMapAllFields()
    {
        var audit = new DeviceAudit
        {
            Id = 42,
            DeviceId = 7,
            Action = AuditAction.Reserved,
            PreviousState = DeviceState.Available,
            NewState = DeviceState.InUse,
            Details = "QA sprint",
            PerformedBy = "tester@example.com",
            Timestamp = new DateTime(2026, 11, 25, 12, 0, 0, DateTimeKind.Utc)
        };

        var dto = audit.ToDto();

        Assert.Equal(42L, dto.Id);
        Assert.Equal(7, dto.DeviceId);
        Assert.Equal(AuditAction.Reserved, dto.Action);
        Assert.Equal(DeviceState.Available, dto.PreviousState);
        Assert.Equal(DeviceState.InUse, dto.NewState);
        Assert.Equal("QA sprint", dto.Details);
        Assert.Equal("tester@example.com", dto.PerformedBy);
        Assert.Equal(new DateTime(2026, 11, 25, 12, 0, 0, DateTimeKind.Utc), dto.Timestamp);
    }

    // Origin: DeviceAuditMappings.ToPaginatedResultDto maps each item through ToDto and
    // copies TotalCount/PageNumber/PageSize verbatim from the caller.
    [Fact]
    public void ToPaginatedResultDto_ShouldMapItemsAndPagingMetadata()
    {
        var audits = new List<DeviceAudit>
        {
            new() { Id = 1, DeviceId = 1, Action = AuditAction.Created, Timestamp = DateTime.UtcNow },
            new() { Id = 2, DeviceId = 1, Action = AuditAction.Imported, Timestamp = DateTime.UtcNow }
        };

        var result = audits.ToPaginatedResultDto(totalCount: 5, pageNumber: 2, pageSize: 2);

        Assert.Equal(2, result.Items.Count);
        Assert.All(result.Items, i => Assert.IsType<DeviceAuditDto>(i));
        Assert.Equal(5, result.TotalCount);
        Assert.Equal(2, result.PageNumber);
        Assert.Equal(2, result.PageSize);
    }
}
