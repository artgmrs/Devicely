using Devicely.Database.Entities;
using Devicely.Domain.Dtos;

namespace Devicely.Api.Mappings;

public static class ImportMappings
{
    public static DeviceImportBatchDto ToDto(this DeviceImportBatch batch)
    {
        return new DeviceImportBatchDto
        {
            Id = batch.Id,
            FileName = batch.FileName,
            ImportedAt = batch.ImportedAt,
            TotalItems = batch.TotalItems,
            SucceededItems = batch.SucceededItems,
            FailedItems = batch.FailedItems,
            Status = batch.Status
        };
    }

    public static List<DeviceImportBatchDto> ToDtoList(this List<DeviceImportBatch> batches)
        => batches.Select(b => b.ToDto()).ToList();

    public static PaginatedResultDto<DeviceImportBatchDto> ToPaginatedResultDto(this List<DeviceImportBatch> result, int totalCount, int pageNumber, int pageSize)
    {
        return new PaginatedResultDto<DeviceImportBatchDto>
        {
            Items = result.ToDtoList(),
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }
}
