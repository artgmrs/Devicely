using Devicely.Api.Controllers;
using Devicely.Application.Interfaces;
using Devicely.Database.Entities;
using Devicely.Domain.Dtos;
using Devicely.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Devicely.Test.Api.Controllers;

public class DeviceImportsControllerTest
{
    // Origin: DeviceImportsController.ImportDevices returns 201 CreatedAtAction to
    // GetImportResult with the batch id as route value and the result DTO as body.
    [Fact]
    public async Task ImportDevices_ShouldReturnCreatedAtAction_WithResult()
    {
        var result = new DeviceImportResultDto { BatchId = 12, FileName = "devices.csv", TotalItems = 1, SucceededItems = 1, FailedItems = 0 };
        var service = new Mock<IDeviceImportService>();
        service.Setup(s => s.ImportAsync(It.IsAny<DeviceImportRequestDto>()))
            .ReturnsAsync(result);

        var controller = new DeviceImportsController(service.Object, NullLogger<DeviceImportsController>.Instance);

        var actionResult = await controller.ImportDevices(new DeviceImportRequestDto { FileName = "devices.csv", Items = [] });

        var created = Assert.IsType<CreatedAtActionResult>(actionResult.Result);
        Assert.Equal(nameof(DeviceImportsController.GetImportResult), created.ActionName);
        Assert.Equal(12, created.RouteValues!["batchId"]);
        Assert.Same(result, created.Value);
    }

    // Origin: DeviceImportsController.GetImportResult returns 200 with the DTO when found.
    [Fact]
    public async Task GetImportResult_ShouldReturnOk_WhenFound()
    {
        var result = new DeviceImportResultDto { BatchId = 12, FileName = "devices.csv" };
        var service = new Mock<IDeviceImportService>();
        service.Setup(s => s.GetImportResultAsync(12)).ReturnsAsync(result);

        var controller = new DeviceImportsController(service.Object, NullLogger<DeviceImportsController>.Instance);

        var actionResult = await controller.GetImportResult(12);

        var ok = Assert.IsType<OkObjectResult>(actionResult.Result);
        Assert.Same(result, ok.Value);
    }

    // Origin: DeviceImportsController.GetImportResult returns 404 when the batch is missing.
    [Fact]
    public async Task GetImportResult_ShouldReturnNotFound_WhenMissing()
    {
        var service = new Mock<IDeviceImportService>();
        service.Setup(s => s.GetImportResultAsync(999)).ReturnsAsync((DeviceImportResultDto?)null);

        var controller = new DeviceImportsController(service.Object, NullLogger<DeviceImportsController>.Instance);

        var actionResult = await controller.GetImportResult(999);

        Assert.IsType<NotFoundResult>(actionResult.Result);
    }

    // Origin: DeviceImportsController.GetImportBatches wraps entities with ToPaginatedResultDto, 200 OK.
    [Fact]
    public void GetImportBatches_ShouldReturnOk_WithPaginatedResult()
    {
        var batches = new List<DeviceImportBatch>
        {
            new() { Id = 1, FileName = "a.csv", ImportedAt = DateTime.UtcNow, Status = ImportBatchStatus.Completed }
        };
        var service = new Mock<IDeviceImportService>();
        service.Setup(s => s.GetImportBatches(It.IsAny<int>(), It.IsAny<int>()))
            .Returns((batches, totalCount: 1));

        var controller = new DeviceImportsController(service.Object, NullLogger<DeviceImportsController>.Instance);

        var result = controller.GetImportBatches(new PaginationDto { PageSize = 10, PageNumber = 1 });

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var payload = Assert.IsType<PaginatedResultDto<DeviceImportBatchDto>>(ok.Value);
        Assert.Single(payload.Items);
        Assert.Equal("a.csv", payload.Items[0].FileName);
        Assert.Equal(1, payload.TotalCount);
    }
}
