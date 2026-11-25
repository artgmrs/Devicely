using System.ComponentModel.DataAnnotations;
using Devicely.Api.Mappings;
using Devicely.Application.Interfaces;
using Devicely.Domain.Dtos;
using Devicely.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace Devicely.Api.Controllers
{
    [Route("api/audit")]
    [ApiController]
    public class DeviceAuditController(
        IDeviceAuditService deviceAuditService,
        ILogger<DeviceAuditController> logger) : ControllerBase
    {
        private readonly IDeviceAuditService _deviceAuditService = deviceAuditService;
        private readonly ILogger<DeviceAuditController> _logger = logger;

        /// <summary>
        /// List device audit entries with optional filters and pagination.
        /// </summary>
        /// <param name="deviceId">Device ID filter</param>
        /// <param name="action">1- Created, 2- Updated, 3- Deleted, 4- Reserved, 5- Released, 6- ReservationCancelled, 7- Imported</param>
        /// <param name="paginationDto">Pagination Parameters</param>
        /// <response code="200">Successfully Retrieved Data</response>
        /// <response code="400">Invalid Request Data</response>
        /// <response code="500">Internal Server Error</response>
        [HttpGet]
        public ActionResult<PaginatedResultDto<DeviceAuditDto>> GetAuditHistory([FromQuery] int? deviceId, [FromQuery] AuditAction? action, [FromQuery] PaginationDto paginationDto)
        {
            var (audits, totalCount) = _deviceAuditService.GetAuditHistory(deviceId, action, paginationDto.PageSize, paginationDto.PageNumber);

            return Ok(audits.ToPaginatedResultDto(totalCount, paginationDto.PageNumber, paginationDto.PageSize));
        }

        /// <summary>
        /// List the audit history of a single device.
        /// </summary>
        /// <param name="deviceId">Device ID (int)</param>
        /// <param name="paginationDto">Pagination Parameters</param>
        /// <response code="200">Successfully Retrieved Data</response>
        /// <response code="400">Invalid Request Data</response>
        /// <response code="500">Internal Server Error</response>
        [HttpGet("/api/devices/{deviceId:int}/audit")]
        public ActionResult<PaginatedResultDto<DeviceAuditDto>> GetDeviceAuditHistory([Required] int deviceId, [FromQuery] PaginationDto paginationDto)
        {
            var (audits, totalCount) = _deviceAuditService.GetAuditHistory(deviceId, null, paginationDto.PageSize, paginationDto.PageNumber);

            return Ok(audits.ToPaginatedResultDto(totalCount, paginationDto.PageNumber, paginationDto.PageSize));
        }
    }
}
