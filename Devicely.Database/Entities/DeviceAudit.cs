using Devicely.Domain.Enums;

namespace Devicely.Database.Entities;

public class DeviceAudit
{
    public long Id { get; set; }
    public int DeviceId { get; set; }
    public AuditAction Action { get; set; }
    public DeviceState? PreviousState { get; set; }
    public DeviceState? NewState { get; set; }
    public string? Details { get; set; }
    public string? PerformedBy { get; set; }
    public DateTime Timestamp { get; set; }

    public Device Device { get; set; } = null!;
}
