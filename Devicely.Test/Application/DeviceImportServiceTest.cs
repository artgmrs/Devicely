using Devicely.Application.Services;
using Devicely.Database.Context;
using Devicely.Database.Entities;
using Devicely.Domain.Constants;
using Devicely.Domain.Dtos;
using Devicely.Domain.Enums;
using Devicely.Test.Configuration;
using Microsoft.EntityFrameworkCore;

namespace Devicely.Test.Application;

public class DeviceImportServiceTest
{
    [Theory, AutoDomainData]
    public async Task ImportAsync_ShouldCreateDevicesForValidItems(DeviceImportService sut, DevicelyDbContext context)
    {
        var request = new DeviceImportRequestDto
        {
            FileName = "devices.csv",
            Items =
            [
                new DeviceImportItemDto { RowNumber = 1, Name = "Device A", Brand = "Brand A", State = DeviceState.Available },
                new DeviceImportItemDto { RowNumber = 2, Name = "Device B", Brand = "Brand B", State = DeviceState.Inactive }
            ]
        };

        var result = await sut.ImportAsync(request);

        Assert.Equal(2, result.TotalItems);
        Assert.Equal(2, result.SucceededItems);
        Assert.Equal(0, result.FailedItems);
        Assert.All(result.Items, i => Assert.Equal(ImportItemStatus.Succeeded, i.Status));
        Assert.All(result.Items, i => Assert.NotNull(i.DeviceId));

        var createdDevices = await context.Devices.CountAsync(d => d.Name == "Device A" || d.Name == "Device B");
        Assert.Equal(2, createdDevices);
    }

    [Theory, AutoDomainData]
    public async Task ImportAsync_ShouldReportFailuresPerItem(DeviceImportService sut)
    {
        var request = new DeviceImportRequestDto
        {
            FileName = "devices.csv",
            Items =
            [
                new DeviceImportItemDto { RowNumber = 1, Name = "", Brand = "Brand A", State = DeviceState.Available },
                new DeviceImportItemDto { RowNumber = 2, Name = "Device B", Brand = "Brand B", State = DeviceState.Available }
            ]
        };

        var result = await sut.ImportAsync(request);

        Assert.Equal(2, result.TotalItems);
        Assert.Equal(1, result.SucceededItems);
        Assert.Equal(1, result.FailedItems);

        var failed = result.Items.Single(i => i.RowNumber == 1);
        Assert.Equal(ImportItemStatus.Failed, failed.Status);
        Assert.Equal("Name is required.", failed.Error);
        Assert.Null(failed.DeviceId);

        var succeeded = result.Items.Single(i => i.RowNumber == 2);
        Assert.Equal(ImportItemStatus.Succeeded, succeeded.Status);
        Assert.NotNull(succeeded.DeviceId);
    }

    [Theory, AutoDomainData]
    public async Task ImportAsync_ShouldValidateInvalidState(DeviceImportService sut)
    {
        var request = new DeviceImportRequestDto
        {
            FileName = "devices.csv",
            Items = [new DeviceImportItemDto { RowNumber = 1, Name = "Device A", Brand = "Brand A", State = (DeviceState)99 }]
        };

        var result = await sut.ImportAsync(request);

        Assert.Equal(1, result.FailedItems);
        Assert.Equal(0, result.SucceededItems);

        var failed = result.Items[0];
        Assert.Equal(ImportItemStatus.Failed, failed.Status);
        Assert.Contains("not a valid device state", failed.Error);
    }

    [Theory, AutoDomainData]
    public async Task ImportAsync_ShouldTrimNamesAndBrands(DeviceImportService sut)
    {
        var request = new DeviceImportRequestDto
        {
            FileName = "devices.csv",
            Items = [new DeviceImportItemDto { RowNumber = 1, Name = "  Device A  ", Brand = "  Brand A  ", State = DeviceState.Available }]
        };

        var result = await sut.ImportAsync(request);

        var created = result.Items[0];
        Assert.Equal("Device A", created.Name);
        Assert.Equal("Brand A", created.Brand);
    }

    [Theory, AutoDomainData]
    public async Task ImportAsync_ShouldThrow_WhenNoItems(DeviceImportService sut)
    {
        var request = new DeviceImportRequestDto { FileName = "empty.csv", Items = [] };

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.ImportAsync(request));
    }

    [Theory, AutoDomainData]
    public async Task ImportAsync_ShouldWriteImportAudit(DeviceImportService sut, DevicelyDbContext context)
    {
        var request = new DeviceImportRequestDto
        {
            FileName = "devices.csv",
            Items = [new DeviceImportItemDto { RowNumber = 1, Name = "Device A", Brand = "Brand A", State = DeviceState.Available }]
        };

        await sut.ImportAsync(request);

        var audit = await context.DeviceAudits.FirstOrDefaultAsync(a => a.Action == AuditAction.Imported);
        Assert.NotNull(audit);
        Assert.Equal(DeviceState.Available, audit.NewState);
    }

    [Theory, AutoDomainData]
    public async Task ImportAsync_ShouldSetBatchStatusCompletedWithErrors(DeviceImportService sut, DevicelyDbContext context)
    {
        var request = new DeviceImportRequestDto
        {
            FileName = "devices.csv",
            Items =
            [
                new DeviceImportItemDto { RowNumber = 1, Name = "Device A", Brand = "Brand A", State = DeviceState.Available },
                new DeviceImportItemDto { RowNumber = 2, Name = "", Brand = "Brand B", State = DeviceState.Available }
            ]
        };

        var result = await sut.ImportAsync(request);

        Assert.Equal(1, result.SucceededItems);
        Assert.Equal(1, result.FailedItems);

        var batch = await context.DeviceImportBatches.FindAsync(result.BatchId);
        Assert.Equal(ImportBatchStatus.CompletedWithErrors, batch!.Status);
    }

    [Theory, AutoDomainData]
    public async Task GetImportResultAsync_ShouldReturnPersistedResult(DeviceImportService sut)
    {
        var request = new DeviceImportRequestDto
        {
            FileName = "devices.csv",
            Items = [new DeviceImportItemDto { RowNumber = 1, Name = "Device A", Brand = "Brand A", State = DeviceState.Available }]
        };

        var created = await sut.ImportAsync(request);

        var result = await sut.GetImportResultAsync(created.BatchId);

        Assert.NotNull(result);
        Assert.Equal(created.BatchId, result.BatchId);
        Assert.Equal(created.TotalItems, result.TotalItems);
        Assert.Single(result.Items);
        Assert.NotNull(result.Items[0].DeviceId);
    }

    [Theory, AutoDomainData]
    public async Task GetImportResultAsync_ShouldReturnNull_WhenBatchNotFound(DeviceImportService sut)
    {
        var result = await sut.GetImportResultAsync(9999);

        Assert.Null(result);
    }

    [Theory, AutoDomainData]
    public void GetImportBatches_ShouldReturnBatches(DeviceImportService sut, DevicelyDbContext context)
    {
        context.DeviceImportBatches.Add(new DeviceImportBatch
        {
            FileName = "a.csv",
            ImportedAt = DateTime.UtcNow,
            TotalItems = 1,
            SucceededItems = 1,
            FailedItems = 0,
            Status = ImportBatchStatus.Completed
        });
        context.SaveChanges();

        var (result, totalCount) = sut.GetImportBatches(PaginationConstants.DefaultPageSize, PaginationConstants.DefaultPageNumber);

        Assert.Equal(1, totalCount);
        Assert.Single(result);
        Assert.Equal("a.csv", result[0].FileName);
    }
}
