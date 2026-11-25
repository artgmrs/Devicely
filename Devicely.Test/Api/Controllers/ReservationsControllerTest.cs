using Devicely.Api.Controllers;
using Devicely.Application.Interfaces;
using Devicely.Database.Entities;
using Devicely.Domain.Dtos;
using Devicely.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Devicely.Test.Api.Controllers;

public class ReservationsControllerTest
{
    // Origin: ReservationsController.GetReservations delegates to
    // IReservationService.GetReservations and wraps with ToPaginatedResultDto, 200 OK.
    [Fact]
    public void GetReservations_ShouldReturnOk_WithPaginatedResult()
    {
        var reservations = new List<DeviceReservation>
        {
            new() { Id = 1, DeviceId = 1, ReservedBy = "tester", ReservedAt = DateTime.UtcNow, Status = ReservationStatus.Active }
        };
        var service = new Mock<IReservationService>();
        service.Setup(s => s.GetReservations(It.IsAny<int?>(), It.IsAny<ReservationStatus?>(), It.IsAny<int>(), It.IsAny<int>()))
            .Returns((reservations, totalCount: 1));

        var controller = new ReservationsController(service.Object, NullLogger<ReservationsController>.Instance);

        var result = controller.GetReservations(null, null, new PaginationDto { PageSize = 10, PageNumber = 1 });

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var payload = Assert.IsType<PaginatedResultDto<ReservationDto>>(ok.Value);
        Assert.Single(payload.Items);
        Assert.Equal(ReservationStatus.Active, payload.Items[0].Status);
        Assert.Equal(1, payload.TotalCount);
    }

    // Origin: ReservationsController.GetReservationById returns 200 with the mapped DTO when found.
    [Fact]
    public async Task GetReservationById_ShouldReturnOk_WhenFound()
    {
        var reservation = new DeviceReservation
        {
            Id = 5,
            DeviceId = 3,
            ReservedBy = "tester@example.com",
            ReservedAt = DateTime.UtcNow,
            Status = ReservationStatus.Active,
            Notes = "QA"
        };
        var service = new Mock<IReservationService>();
        service.Setup(s => s.GetReservationByIdAsync(5)).ReturnsAsync(reservation);

        var controller = new ReservationsController(service.Object, NullLogger<ReservationsController>.Instance);

        var actionResult = await controller.GetReservationById(5);

        var ok = Assert.IsType<OkObjectResult>(actionResult.Result);
        var dto = Assert.IsType<ReservationDto>(ok.Value);
        Assert.Equal(5, dto.Id);
        Assert.Equal(3, dto.DeviceId);
        Assert.Equal("tester@example.com", dto.ReservedBy);
        Assert.Equal(ReservationStatus.Active, dto.Status);
    }

    // Origin: ReservationsController.GetReservationById returns 404 when not found.
    [Fact]
    public async Task GetReservationById_ShouldReturnNotFound_WhenMissing()
    {
        var service = new Mock<IReservationService>();
        service.Setup(s => s.GetReservationByIdAsync(999)).ReturnsAsync((DeviceReservation?)null);

        var controller = new ReservationsController(service.Object, NullLogger<ReservationsController>.Instance);

        var actionResult = await controller.GetReservationById(999);

        Assert.IsType<NotFoundResult>(actionResult.Result);
    }

    // Origin: ReservationsController.ReserveDevice returns 201 CreatedAtAction to
    // GetReservationById with the reservation id and the mapped DTO.
    [Fact]
    public async Task ReserveDevice_ShouldReturnCreatedAtAction_WithDto()
    {
        var reservation = new DeviceReservation
        {
            Id = 9,
            DeviceId = 2,
            ReservedBy = "tester@example.com",
            ReservedAt = DateTime.UtcNow,
            Status = ReservationStatus.Active
        };
        var service = new Mock<IReservationService>();
        service.Setup(s => s.ReserveDeviceAsync(2, "tester@example.com", It.IsAny<string?>()))
            .ReturnsAsync(reservation);

        var controller = new ReservationsController(service.Object, NullLogger<ReservationsController>.Instance);

        var actionResult = await controller.ReserveDevice(new ReserveDeviceDto { DeviceId = 2, ReservedBy = "tester@example.com", Notes = null });

        var created = Assert.IsType<CreatedAtActionResult>(actionResult.Result);
        Assert.Equal(nameof(ReservationsController.GetReservationById), created.ActionName);
        Assert.Equal(9, created.RouteValues!["id"]);

        var dto = Assert.IsType<ReservationDto>(created.Value);
        Assert.Equal(9, dto.Id);
        Assert.Equal(2, dto.DeviceId);
        Assert.Equal(ReservationStatus.Active, dto.Status);
    }

    // Origin: ReservationsController.ReleaseReservation returns 200 with the mapped DTO when found.
    [Fact]
    public async Task ReleaseReservation_ShouldReturnOk_WhenFound()
    {
        var reservation = new DeviceReservation { Id = 5, DeviceId = 3, ReservedBy = "tester", ReservedAt = DateTime.UtcNow, ReleasedAt = DateTime.UtcNow, Status = ReservationStatus.Released };
        var service = new Mock<IReservationService>();
        service.Setup(s => s.ReleaseReservationAsync(5)).ReturnsAsync(reservation);

        var controller = new ReservationsController(service.Object, NullLogger<ReservationsController>.Instance);

        var actionResult = await controller.ReleaseReservation(5);

        var ok = Assert.IsType<OkObjectResult>(actionResult.Result);
        var dto = Assert.IsType<ReservationDto>(ok.Value);
        Assert.Equal(ReservationStatus.Released, dto.Status);
    }

    // Origin: ReservationsController.ReleaseReservation returns 404 when not found.
    [Fact]
    public async Task ReleaseReservation_ShouldReturnNotFound_WhenMissing()
    {
        var service = new Mock<IReservationService>();
        service.Setup(s => s.ReleaseReservationAsync(999)).ReturnsAsync((DeviceReservation?)null);

        var controller = new ReservationsController(service.Object, NullLogger<ReservationsController>.Instance);

        var actionResult = await controller.ReleaseReservation(999);

        Assert.IsType<NotFoundResult>(actionResult.Result);
    }

    // Origin: ReservationsController.CancelReservation returns 200 with the mapped DTO when found.
    [Fact]
    public async Task CancelReservation_ShouldReturnOk_WhenFound()
    {
        var reservation = new DeviceReservation { Id = 5, DeviceId = 3, ReservedBy = "tester", ReservedAt = DateTime.UtcNow, ReleasedAt = DateTime.UtcNow, Status = ReservationStatus.Cancelled };
        var service = new Mock<IReservationService>();
        service.Setup(s => s.CancelReservationAsync(5)).ReturnsAsync(reservation);

        var controller = new ReservationsController(service.Object, NullLogger<ReservationsController>.Instance);

        var actionResult = await controller.CancelReservation(5);

        var ok = Assert.IsType<OkObjectResult>(actionResult.Result);
        var dto = Assert.IsType<ReservationDto>(ok.Value);
        Assert.Equal(ReservationStatus.Cancelled, dto.Status);
    }

    // Origin: ReservationsController.CancelReservation returns 404 when not found.
    [Fact]
    public async Task CancelReservation_ShouldReturnNotFound_WhenMissing()
    {
        var service = new Mock<IReservationService>();
        service.Setup(s => s.CancelReservationAsync(999)).ReturnsAsync((DeviceReservation?)null);

        var controller = new ReservationsController(service.Object, NullLogger<ReservationsController>.Instance);

        var actionResult = await controller.CancelReservation(999);

        Assert.IsType<NotFoundResult>(actionResult.Result);
    }
}
