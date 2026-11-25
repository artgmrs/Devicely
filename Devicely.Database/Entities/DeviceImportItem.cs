using Devicely.Domain.Enums;

namespace Devicely.Database.Entities;

public class DeviceImportItem
{
    public int Id { get; set; }
    public int BatchId { get; set; }
    public int RowNumber { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public DeviceState State { get; set; }
    public ImportItemStatus Status { get; set; }
    public string? Error { get; set; }
    public int? DeviceId { get; set; }

    public DeviceImportBatch Batch { get; set; } = null!;
}
