using Devicely.Api.Controllers;
using Devicely.Application.Interfaces;
using Devicely.Database.Entities;
using Devicely.Domain.Dtos;
using Devicely.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Devicely.Test.Api.Controllers;

public class DeviceAuditControllerTest
{
    // Origin: DeviceAuditController.GetAuditHistory delegates to
    // IDeviceAuditService.GetAuditHistory(deviceId, action, pageSize, pageNumber) and wraps the
    // returned entities with ToPaginatedResultDto, returning 200 OK.
    [Fact]
    public void GetAuditHistory_ShouldReturnOk_WithPaginatedResult()
    {
        var audits = new List<DeviceAudit>
        {
            new() { Id = 1, DeviceId = 1, Action = AuditAction.Reserved, Timestamp = DateTime.UtcNow }
        };
        var service = new Mock<IDeviceAuditService>();
        service.Setup(s => s.GetAuditHistory(It.IsAny<int?>(), It.IsAny<AuditAction?>(), It.IsAny<int>(), It.IsAny<int>()))
            .Returns((audits, totalCount: 1));

        var controller = new DeviceAuditController(service.Object, NullLogger<DeviceAuditController>.Instance);

        var result = controller.GetAuditHistory(deviceId: null, action: null, new PaginationDto { PageSize = 10, PageNumber = 1 });

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var payload = Assert.IsType<PaginatedResultDto<DeviceAuditDto>>(ok.Value);
        Assert.Single(payload.Items);
        Assert.Equal(AuditAction.Reserved, payload.Items[0].Action);
        Assert.Equal(1, payload.TotalCount);
        Assert.Equal(1, payload.PageNumber);
        Assert.Equal(10, payload.PageSize);
    }

    // Origin: DeviceAuditController.GetDeviceAuditHistory delegates to the same service method
    // with a concrete deviceId and null action filter.
    [Fact]
    public void GetDeviceAuditHistory_ShouldReturnOk_WithPaginatedResult()
    {
        var service = new Mock<IDeviceAuditService>();
        service.Setup(s => s.GetAuditHistory(7, (AuditAction?)null, It.IsAny<int>(), It.IsAny<int>()))
            .Returns((new List<DeviceAudit>(), totalCount: 0));

        var controller = new DeviceAuditController(service.Object, NullLogger<DeviceAuditController>.Instance);

        var result = controller.GetDeviceAuditHistory(7, new PaginationDto { PageSize = 10, PageNumber = 1 });

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var payload = Assert.IsType<PaginatedResultDto<DeviceAuditDto>>(ok.Value);
        Assert.Empty(payload.Items);
        Assert.Equal(0, payload.TotalCount);
    }
}
