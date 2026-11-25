using Devicely.Domain.Enums;

namespace Devicely.Domain.Dtos;

public class DeviceImportBatchDto
{
    public int Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public DateTime ImportedAt { get; set; }
    public int TotalItems { get; set; }
    public int SucceededItems { get; set; }
    public int FailedItems { get; set; }
    public ImportBatchStatus Status { get; set; }
}
