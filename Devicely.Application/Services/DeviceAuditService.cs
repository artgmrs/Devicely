using Devicely.Application.Interfaces;
using Devicely.Database.Context;
using Devicely.Database.Entities;
using Devicely.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Devicely.Application.Services;

public class DeviceAuditService(DevicelyDbContext context) : ServiceBase(context), IDeviceAuditService
{
    public (List<DeviceAudit> result, int totalCount) GetAuditHistory(int? deviceId, AuditAction? action, int pageSize, int pageNumber)
    {
        var query = Context.DeviceAudits.AsQueryable();

        if (deviceId.HasValue)
            query = query.Where(a => a.DeviceId == deviceId.Value);

        if (action.HasValue)
            query = query.Where(a => a.Action == action.Value);

        var totalCount = query.Count();

        var result = query.AsNoTracking()
            .OrderByDescending(a => a.Timestamp)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return (result, totalCount);
    }
}
