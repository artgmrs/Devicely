using System.ComponentModel.DataAnnotations;
using Devicely.Api.Mappings;
using Devicely.Application.Interfaces;
using Devicely.Domain.Dtos;
using Devicely.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace Devicely.Api.Controllers
{
    [Route("api/reservations")]
    [ApiController]
    public class ReservationsController(
        IReservationService reservationService,
        ILogger<ReservationsController> logger) : ControllerBase
    {
        private readonly IReservationService _reservationService = reservationService;
        private readonly ILogger<ReservationsController> _logger = logger;

        /// <summary>
        /// List reservations with optional device and status filters.
        /// </summary>
        /// <param name="deviceId">Device ID filter</param>
        /// <param name="status">1- Active, 2- Released, 3- Cancelled, 4- Expired</param>
        /// <param name="paginationDto">Pagination Parameters</param>
        /// <response code="200">Successfully Retrieved Data</response>
        /// <response code="400">Invalid Request Data</response>
        /// <response code="500">Internal Server Error</response>
        [HttpGet]
        public ActionResult<PaginatedResultDto<ReservationDto>> GetReservations([FromQuery] int? deviceId, [FromQuery] ReservationStatus? status, [FromQuery] PaginationDto paginationDto)
        {
            var (reservations, totalCount) = _reservationService.GetReservations(deviceId, status, paginationDto.PageSize, paginationDto.PageNumber);

            return Ok(reservations.ToPaginatedResultDto(totalCount, paginationDto.PageNumber, paginationDto.PageSize));
        }

        /// <summary>
        /// Get a reservation by its ID
        /// </summary>
        /// <param name="id">Reservation ID (int)</param>
        /// <response code="200">Successfully retrieved the reservation</response>
        /// <response code="404">Reservation not found</response>
        /// <response code="500">Internal Server Error</response>
        [HttpGet("{id:int}")]
        public async Task<ActionResult<ReservationDto>> GetReservationById([Required] int id)
        {
            var reservation = await _reservationService.GetReservationByIdAsync(id);

            if (reservation == null) return NotFound();

            return Ok(reservation.ToDto());
        }

        /// <summary>
        /// Reserve an available device
        /// </summary>
        /// <param name="reserveDeviceDto">Reservation data</param>
        /// <remarks>
        /// Example request:
        ///
        ///     POST /api/reservations
        ///     {
        ///         "deviceId": 1,
        ///         "reservedBy": "john.doe@example.com",
        ///         "notes": "Needed for the QA sprint"
        ///     }
        ///
        /// </remarks>
        /// <response code="201">Device successfully reserved</response>
        /// <response code="400">Invalid request data or device not available</response>
        /// <response code="404">Device not found</response>
        /// <response code="500">Internal Server Error</response>
        [HttpPost]
        [Consumes("application/json")]
        public async Task<ActionResult<ReservationDto>> ReserveDevice([FromBody] ReserveDeviceDto reserveDeviceDto)
        {
            var reservation = await _reservationService.ReserveDeviceAsync(reserveDeviceDto.DeviceId, reserveDeviceDto.ReservedBy, reserveDeviceDto.Notes);

            return CreatedAtAction(nameof(GetReservationById), new { id = reservation.Id }, reservation.ToDto());
        }

        /// <summary>
        /// Release an active reservation, returning the device to Available
        /// </summary>
        /// <param name="id">Reservation ID (int)</param>
        /// <response code="200">Reservation successfully released</response>
        /// <response code="404">Reservation not found</response>
        /// <response code="500">Internal Server Error</response>
        [HttpPost("{id:int}/release")]
        public async Task<ActionResult<ReservationDto>> ReleaseReservation([Required] int id)
        {
            var reservation = await _reservationService.ReleaseReservationAsync(id);

            if (reservation == null) return NotFound();

            return Ok(reservation.ToDto());
        }

        /// <summary>
        /// Cancel an active reservation, returning the device to Available
        /// </summary>
        /// <param name="id">Reservation ID (int)</param>
        /// <response code="200">Reservation successfully cancelled</response>
        /// <response code="404">Reservation not found</response>
        /// <response code="500">Internal Server Error</response>
        [HttpPost("{id:int}/cancel")]
        public async Task<ActionResult<ReservationDto>> CancelReservation([Required] int id)
        {
            var reservation = await _reservationService.CancelReservationAsync(id);

            if (reservation == null) return NotFound();

            return Ok(reservation.ToDto());
        }
    }
}
