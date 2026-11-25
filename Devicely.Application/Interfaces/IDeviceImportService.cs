using Devicely.Database.Entities;
using Devicely.Domain.Dtos;

namespace Devicely.Application.Interfaces;

public interface IDeviceImportService
{
    Task<DeviceImportResultDto> ImportAsync(DeviceImportRequestDto request);
    Task<DeviceImportResultDto?> GetImportResultAsync(int batchId);
    (List<DeviceImportBatch> result, int totalCount) GetImportBatches(int pageSize, int pageNumber);
}
