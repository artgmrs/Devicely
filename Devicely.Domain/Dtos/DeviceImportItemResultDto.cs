using Devicely.Domain.Enums;

namespace Devicely.Domain.Dtos;

public class DeviceImportItemResultDto
{
    public int RowNumber { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public ImportItemStatus Status { get; set; }
    public string? Error { get; set; }
    public int? DeviceId { get; set; }
}
