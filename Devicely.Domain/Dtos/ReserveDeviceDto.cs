using System.ComponentModel.DataAnnotations;

namespace Devicely.Domain.Dtos;

public class ReserveDeviceDto
{
    [Required]
    public int DeviceId { get; set; }

    [Required]
    [MaxLength(100)]
    public string ReservedBy { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Notes { get; set; }
}
