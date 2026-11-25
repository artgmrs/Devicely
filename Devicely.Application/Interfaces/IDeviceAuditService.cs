using Devicely.Database.Entities;
using Devicely.Domain.Enums;

namespace Devicely.Application.Interfaces;

public interface IDeviceAuditService
{
    (List<DeviceAudit> result, int totalCount) GetAuditHistory(int? deviceId, AuditAction? action, int pageSize, int pageNumber);
}
