using Devicely.Database.Entities;
using Devicely.Domain.Dtos;

namespace Devicely.Api.Mappings;

public static class DeviceAuditMappings
{
    public static DeviceAuditDto ToDto(this DeviceAudit audit)
    {
        return new DeviceAuditDto
        {
            Id = audit.Id,
            DeviceId = audit.DeviceId,
            Action = audit.Action,
            PreviousState = audit.PreviousState,
            NewState = audit.NewState,
            Details = audit.Details,
            PerformedBy = audit.PerformedBy,
            Timestamp = audit.Timestamp
        };
    }

    public static List<DeviceAuditDto> ToDtoList(this List<DeviceAudit> audits)
        => audits.Select(a => a.ToDto()).ToList();

    public static PaginatedResultDto<DeviceAuditDto> ToPaginatedResultDto(this List<DeviceAudit> result, int totalCount, int pageNumber, int pageSize)
    {
        return new PaginatedResultDto<DeviceAuditDto>
        {
            Items = result.ToDtoList(),
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }
}
