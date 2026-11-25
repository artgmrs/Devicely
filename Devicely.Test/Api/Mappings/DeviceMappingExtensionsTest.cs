using Devicely.Api.Mappings;
using Devicely.Database.Entities;
using Devicely.Domain.Dtos;
using Devicely.Domain.Enums;

namespace Devicely.Test.Api.Mappings;

public class DeviceMappingExtensionsTest
{
    // Origin: DeviceMappings.ToDto copies every scalar property of Device into DeviceDto.
    [Fact]
    public void ToDto_ShouldMapAllFields()
    {
        var createdAt = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
        var updatedAt = new DateTime(2026, 11, 2, 0, 0, 0, DateTimeKind.Utc);
        var device = new Device
        {
            Id = 4,
            Name = "Device 4",
            Brand = "Brand A",
            State = DeviceState.Inactive,
            CreatedAt = createdAt,
            UpdatedAt = updatedAt,
            IsDeleted = true
        };

        var dto = device.ToDto();

        Assert.Equal(4, dto.Id);
        Assert.Equal("Device 4", dto.Name);
        Assert.Equal("Brand A", dto.Brand);
        Assert.Equal(DeviceState.Inactive, dto.State);
        Assert.Equal(createdAt, dto.CreatedAt);
        Assert.Equal(updatedAt, dto.UpdatedAt);
        Assert.True(dto.IsDeleted);
    }

    // Origin: DeviceMappings.ToEntity(CreateDeviceDto) maps Name, Brand and State,
    // leaving Id/audit fields at their CLR defaults (CreateDeviceDto carries only those three).
    [Fact]
    public void ToEntity_CreateDeviceDto_ShouldMapNameBrandState()
    {
        var dto = new CreateDeviceDto { Name = "New Device", Brand = "Brand X", State = DeviceState.Available };

        var entity = dto.ToEntity();

        Assert.Equal("New Device", entity.Name);
        Assert.Equal("Brand X", entity.Brand);
        Assert.Equal(DeviceState.Available, entity.State);
        Assert.Equal(0, entity.Id);
        Assert.False(entity.IsDeleted);
    }

    // Origin: DeviceMappings.ToEntity(EditDeviceDto) maps Name, Brand, IsDeleted and
    // maps State only when it has a value (nullable edit contract).
    [Fact]
    public void ToEntity_EditDeviceDto_ShouldMapStateOnlyWhenProvided()
    {
        var withState = new EditDeviceDto { Name = "Renamed", Brand = "Brand Y", State = DeviceState.Inactive, IsDeleted = false };
        var withStateEntity = withState.ToEntity();
        Assert.Equal("Renamed", withStateEntity.Name);
        Assert.Equal("Brand Y", withStateEntity.Brand);
        Assert.Equal(DeviceState.Inactive, withStateEntity.State);
        Assert.False(withStateEntity.IsDeleted);

        var withoutState = new EditDeviceDto { Name = "Renamed", Brand = "Brand Y", State = null, IsDeleted = false };
        var withoutStateEntity = withoutState.ToEntity();
        // State is only assigned when HasValue; when null the field stays at the enum default (0).
        // UpdateDeviceAsync guards this by passing updateState == false alongside.
        Assert.Equal((DeviceState)0, withoutStateEntity.State);
    }
}
