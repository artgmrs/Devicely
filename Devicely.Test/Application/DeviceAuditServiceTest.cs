using Devicely.Application.Services;
using Devicely.Database.Context;
using Devicely.Database.Entities;
using Devicely.Domain.Constants;
using Devicely.Domain.Enums;
using Devicely.Test.Configuration;

namespace Devicely.Test.Application;

public class DeviceAuditServiceTest
{
    [Theory, AutoDomainData]
    public void GetAuditHistory_ShouldReturnAuditsForDevice(DeviceAuditService sut, DevicelyDbContext context)
    {
        var deviceId = context.Devices.First().Id;

        context.DeviceAudits.Add(new DeviceAudit
        {
            DeviceId = deviceId,
            Action = AuditAction.Created,
            Timestamp = DateTime.UtcNow
        });
        context.SaveChanges();

        var (result, totalCount) = sut.GetAuditHistory(deviceId, null, PaginationConstants.DefaultPageSize, PaginationConstants.DefaultPageNumber);

        Assert.Equal(1, totalCount);
        Assert.Single(result);
        Assert.Equal(AuditAction.Created, result[0].Action);
    }

    [Theory, AutoDomainData]
    public void GetAuditHistory_ShouldFilterByAction(DeviceAuditService sut, DevicelyDbContext context)
    {
        var deviceId = context.Devices.First().Id;

        context.DeviceAudits.AddRange(
            new DeviceAudit { DeviceId = deviceId, Action = AuditAction.Created, Timestamp = DateTime.UtcNow },
            new DeviceAudit { DeviceId = deviceId, Action = AuditAction.Reserved, Timestamp = DateTime.UtcNow });
        context.SaveChanges();

        var (result, totalCount) = sut.GetAuditHistory(deviceId, AuditAction.Reserved, PaginationConstants.DefaultPageSize, PaginationConstants.DefaultPageNumber);

        Assert.Equal(1, totalCount);
        Assert.All(result, a => Assert.Equal(AuditAction.Reserved, a.Action));
    }

    [Theory, AutoDomainData]
    public void GetAuditHistory_ShouldOrderByTimestampDescending(DeviceAuditService sut, DevicelyDbContext context)
    {
        var deviceId = context.Devices.First().Id;
        var older = DateTime.UtcNow.AddHours(-2);
        var newer = DateTime.UtcNow;

        context.DeviceAudits.AddRange(
            new DeviceAudit { DeviceId = deviceId, Action = AuditAction.Created, Timestamp = older },
            new DeviceAudit { DeviceId = deviceId, Action = AuditAction.Reserved, Timestamp = newer });
        context.SaveChanges();

        var (result, _) = sut.GetAuditHistory(deviceId, null, PaginationConstants.DefaultPageSize, PaginationConstants.DefaultPageNumber);

        Assert.Equal(newer, result[0].Timestamp);
        Assert.Equal(older, result[1].Timestamp);
    }

    [Theory, AutoDomainData]
    public void GetAuditHistory_ShouldReturnEmpty_WhenDeviceHasNoAudits(DeviceAuditService sut)
    {
        var (result, totalCount) = sut.GetAuditHistory(9999, null, PaginationConstants.DefaultPageSize, PaginationConstants.DefaultPageNumber);

        Assert.Equal(0, totalCount);
        Assert.Empty(result);
    }

    [Theory, AutoDomainData]
    public void GetAuditHistory_ShouldPaginate(DeviceAuditService sut, DevicelyDbContext context)
    {
        var deviceId = context.Devices.First().Id;

        for (var i = 0; i < 3; i++)
        {
            context.DeviceAudits.Add(new DeviceAudit
            {
                DeviceId = deviceId,
                Action = AuditAction.Updated,
                Timestamp = DateTime.UtcNow.AddMinutes(i)
            });
        }
        context.SaveChanges();

        var (firstPage, totalCount) = sut.GetAuditHistory(deviceId, null, 2, 1);

        Assert.Equal(3, totalCount);
        Assert.Equal(2, firstPage.Count);

        var (secondPage, _) = sut.GetAuditHistory(deviceId, null, 2, 2);

        Assert.Single(secondPage);
    }
}
