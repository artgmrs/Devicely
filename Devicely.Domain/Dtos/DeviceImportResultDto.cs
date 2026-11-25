namespace Devicely.Domain.Dtos;

public class DeviceImportResultDto
{
    public int BatchId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public int TotalItems { get; set; }
    public int SucceededItems { get; set; }
    public int FailedItems { get; set; }
    public List<DeviceImportItemResultDto> Items { get; set; } = [];
}
