using System.ComponentModel.DataAnnotations;

namespace Devicely.Domain.Dtos;

public class DeviceImportRequestDto
{
    [Required]
    [MaxLength(255)]
    public string FileName { get; set; } = string.Empty;

    [Required]
    public List<DeviceImportItemDto> Items { get; set; } = [];
}
