using Devicely.Domain.Enums;

namespace Devicely.Domain.Dtos;

public class ReservationDto
{
    public int Id { get; set; }
    public int DeviceId { get; set; }
    public string ReservedBy { get; set; } = string.Empty;
    public DateTime ReservedAt { get; set; }
    public DateTime? ReleasedAt { get; set; }
    public ReservationStatus Status { get; set; }
    public string? Notes { get; set; }
}
