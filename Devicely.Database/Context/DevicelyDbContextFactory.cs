using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Devicely.Database.Context;

public class DevicelyDbContextFactory : IDesignTimeDbContextFactory<DevicelyDbContext>
{
    public DevicelyDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<DevicelyDbContext>();
        optionsBuilder.UseNpgsql("Host=localhost;Port=5432;Username=dev;Password=dev;Database=devices_db");

        return new DevicelyDbContext(optionsBuilder.Options);
    }
}
