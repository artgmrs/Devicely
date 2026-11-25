using Devicely.Application.Interfaces;
using Devicely.Database.Context;
using Devicely.Database.Entities;
using Devicely.Domain.Dtos;
using Devicely.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Devicely.Application.Services;

public class DeviceImportService(DevicelyDbContext context) : ServiceBase(context), IDeviceImportService
{
    public async Task<DeviceImportResultDto> ImportAsync(DeviceImportRequestDto request)
    {
        if (request.Items.Count == 0)
            throw new InvalidOperationException("Import batch must contain at least one item.");

        var now = DateTime.UtcNow;

        var batch = new DeviceImportBatch
        {
            FileName = request.FileName,
            ImportedAt = now,
            TotalItems = request.Items.Count,
            SucceededItems = 0,
            FailedItems = 0,
            Status = ImportBatchStatus.Completed
        };

        var results = new List<DeviceImportItemResultDto>(request.Items.Count);
        var pendingItems = new List<(DeviceImportItem item, Device device, DeviceImportItemResultDto result)>();

        foreach (var item in request.Items)
        {
            var error = ValidateItem(item);

            if (error != null)
            {
                results.Add(new DeviceImportItemResultDto
                {
                    RowNumber = item.RowNumber,
                    Name = item.Name,
                    Brand = item.Brand,
                    Status = ImportItemStatus.Failed,
                    Error = error
                });

                continue;
            }

            var device = new Device
            {
                Name = item.Name.Trim(),
                Brand = item.Brand.Trim(),
                State = item.State,
                CreatedAt = now,
                UpdatedAt = now,
                IsDeleted = false
            };

            var importItem = new DeviceImportItem
            {
                Batch = batch,
                RowNumber = item.RowNumber,
                Name = device.Name,
                Brand = device.Brand,
                State = device.State,
                Status = ImportItemStatus.Succeeded
            };

            var result = new DeviceImportItemResultDto
            {
                RowNumber = item.RowNumber,
                Name = device.Name,
                Brand = device.Brand,
                Status = ImportItemStatus.Succeeded
            };

            results.Add(result);
            pendingItems.Add((importItem, device, result));

            await Context.Devices.AddAsync(device);
            Context.DeviceImportItems.Add(importItem);
            Context.DeviceAudits.Add(new DeviceAudit
            {
                Device = device,
                Action = AuditAction.Imported,
                NewState = device.State,
                PerformedBy = "batch-import",
                Details = $"Device imported from '{batch.FileName}'.",
                Timestamp = now
            });
        }

        await Context.DeviceImportBatches.AddAsync(batch);
        await Context.SaveChangesAsync();

        foreach (var (item, device, result) in pendingItems)
        {
            item.DeviceId = device.Id;
            result.DeviceId = device.Id;
        }

        batch.SucceededItems = pendingItems.Count;
        batch.FailedItems = results.Count - pendingItems.Count;
        batch.Status = batch.FailedItems == 0
            ? ImportBatchStatus.Completed
            : batch.SucceededItems == 0
                ? ImportBatchStatus.Failed
                : ImportBatchStatus.CompletedWithErrors;

        await Context.SaveChangesAsync();

        return new DeviceImportResultDto
        {
            BatchId = batch.Id,
            FileName = batch.FileName,
            TotalItems = batch.TotalItems,
            SucceededItems = batch.SucceededItems,
            FailedItems = batch.FailedItems,
            Items = results
        };
    }

    public async Task<DeviceImportResultDto?> GetImportResultAsync(int batchId)
    {
        var batch = await Context.DeviceImportBatches
            .AsNoTracking()
            .Include(b => b.Items)
            .FirstOrDefaultAsync(b => b.Id == batchId);

        if (batch == null) return null;

        return new DeviceImportResultDto
        {
            BatchId = batch.Id,
            FileName = batch.FileName,
            TotalItems = batch.TotalItems,
            SucceededItems = batch.SucceededItems,
            FailedItems = batch.FailedItems,
            Items = batch.Items
                .OrderBy(i => i.RowNumber)
                .Select(i => new DeviceImportItemResultDto
                {
                    RowNumber = i.RowNumber,
                    Name = i.Name,
                    Brand = i.Brand,
                    Status = i.Status,
                    Error = i.Error,
                    DeviceId = i.DeviceId
                })
                .ToList()
        };
    }

    public (List<DeviceImportBatch> result, int totalCount) GetImportBatches(int pageSize, int pageNumber)
    {
        var query = Context.DeviceImportBatches
            .AsNoTracking()
            .OrderByDescending(b => b.ImportedAt);

        var totalCount = query.Count();

        var result = query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return (result, totalCount);
    }

    private static string? ValidateItem(DeviceImportItemDto item)
    {
        if (string.IsNullOrWhiteSpace(item.Name))
            return "Name is required.";

        if (item.Name.Length > 100)
            return "Name exceeds 100 characters.";

        if (string.IsNullOrWhiteSpace(item.Brand))
            return "Brand is required.";

        if (item.Brand.Length > 100)
            return "Brand exceeds 100 characters.";

        if (!Enum.IsDefined(item.State))
            return $"State '{item.State}' is not a valid device state.";

        return null;
    }
}
