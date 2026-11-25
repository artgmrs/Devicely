using Devicely.Domain.Enums;

namespace Devicely.Domain.Dtos;

public class DeviceAuditDto
{
    public long Id { get; set; }
    public int DeviceId { get; set; }
    public AuditAction Action { get; set; }
    public DeviceState? PreviousState { get; set; }
    public DeviceState? NewState { get; set; }
    public string? Details { get; set; }
    public string? PerformedBy { get; set; }
    public DateTime Timestamp { get; set; }
}
