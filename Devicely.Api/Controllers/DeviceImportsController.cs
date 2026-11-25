using System.ComponentModel.DataAnnotations;
using Devicely.Api.Mappings;
using Devicely.Application.Interfaces;
using Devicely.Domain.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace Devicely.Api.Controllers
{
    [Route("api/imports")]
    [ApiController]
    public class DeviceImportsController(
        IDeviceImportService deviceImportService,
        ILogger<DeviceImportsController> logger) : ControllerBase
    {
        private readonly IDeviceImportService _deviceImportService = deviceImportService;
        private readonly ILogger<DeviceImportsController> _logger = logger;

        /// <summary>
        /// Import devices in batch, validating each item independently.
        /// </summary>
        /// <param name="importRequestDto">Batch import data</param>
        /// <remarks>
        /// Example request:
        ///
        ///     POST /api/imports
        ///     {
        ///         "fileName": "devices-2026.csv",
        ///         "items": [
        ///             { "rowNumber": 1, "name": "Device A", "brand": "Brand A", "state": 1 },
        ///             { "rowNumber": 2, "name": "", "brand": "Brand B", "state": 2 }
        ///         ]
        ///     }
        ///
        /// </remarks>
        /// <response code="201">Import processed; inspect per-item results</response>
        /// <response code="400">Invalid request data</response>
        /// <response code="500">Internal Server Error</response>
        [HttpPost]
        [Consumes("application/json")]
        public async Task<ActionResult<DeviceImportResultDto>> ImportDevices([FromBody] DeviceImportRequestDto importRequestDto)
        {
            var result = await _deviceImportService.ImportAsync(importRequestDto);

            return CreatedAtAction(nameof(GetImportResult), new { batchId = result.BatchId }, result);
        }

        /// <summary>
        /// Get the per-item result of a previously executed import.
        /// </summary>
        /// <param name="batchId">Import batch ID (int)</param>
        /// <response code="200">Import result retrieved</response>
        /// <response code="404">Import batch not found</response>
        /// <response code="500">Internal Server Error</response>
        [HttpGet("{batchId:int}")]
        public async Task<ActionResult<DeviceImportResultDto>> GetImportResult([Required] int batchId)
        {
            var result = await _deviceImportService.GetImportResultAsync(batchId);

            if (result == null) return NotFound();

            return Ok(result);
        }

        /// <summary>
        /// List import batches with pagination.
        /// </summary>
        /// <param name="paginationDto">Pagination Parameters</param>
        /// <response code="200">Successfully Retrieved Data</response>
        /// <response code="400">Invalid Request Data</response>
        /// <response code="500">Internal Server Error</response>
        [HttpGet]
        public ActionResult<PaginatedResultDto<DeviceImportBatchDto>> GetImportBatches([FromQuery] PaginationDto paginationDto)
        {
            var (batches, totalCount) = _deviceImportService.GetImportBatches(paginationDto.PageSize, paginationDto.PageNumber);

            return Ok(batches.ToPaginatedResultDto(totalCount, paginationDto.PageNumber, paginationDto.PageSize));
        }
    }
}
