using Devicely.Api.Mappings;
using Devicely.Database.Entities;
using Devicely.Domain.Dtos;
using Devicely.Domain.Enums;

namespace Devicely.Test.Api.Mappings;

public class ImportMappingsTest
{
    // Origin: ImportMappings.ToDto copies every scalar property of DeviceImportBatch
    // (Id, FileName, ImportedAt, TotalItems, SucceededItems, FailedItems, Status) into DeviceImportBatchDto.
    [Fact]
    public void ToDto_ShouldMapAllFields()
    {
        var importedAt = new DateTime(2026, 11, 25, 11, 30, 0, DateTimeKind.Utc);
        var batch = new DeviceImportBatch
        {
            Id = 8,
            FileName = "devices.csv",
            ImportedAt = importedAt,
            TotalItems = 3,
            SucceededItems = 2,
            FailedItems = 1,
            Status = ImportBatchStatus.CompletedWithErrors
        };

        var dto = batch.ToDto();

        Assert.Equal(8, dto.Id);
        Assert.Equal("devices.csv", dto.FileName);
        Assert.Equal(importedAt, dto.ImportedAt);
        Assert.Equal(3, dto.TotalItems);
        Assert.Equal(2, dto.SucceededItems);
        Assert.Equal(1, dto.FailedItems);
        Assert.Equal(ImportBatchStatus.CompletedWithErrors, dto.Status);
    }

    // Origin: ImportMappings.ToPaginatedResultDto maps items through ToDto and
    // copies paging metadata verbatim.
    [Fact]
    public void ToPaginatedResultDto_ShouldMapItemsAndPagingMetadata()
    {
        var batches = new List<DeviceImportBatch>
        {
            new() { Id = 1, FileName = "a.csv", ImportedAt = DateTime.UtcNow, Status = ImportBatchStatus.Completed },
            new() { Id = 2, FileName = "b.csv", ImportedAt = DateTime.UtcNow, Status = ImportBatchStatus.Failed }
        };

        var result = batches.ToPaginatedResultDto(totalCount: 2, pageNumber: 1, pageSize: 10);

        Assert.Equal(2, result.Items.Count);
        Assert.All(result.Items, i => Assert.IsType<DeviceImportBatchDto>(i));
        Assert.Equal(2, result.TotalCount);
        Assert.Equal(1, result.PageNumber);
        Assert.Equal(10, result.PageSize);
    }
}
