using Devicely.Database.Entities;
using Microsoft.EntityFrameworkCore;

namespace Devicely.Database.Context;

public class DevicelyDbContext(DbContextOptions<DevicelyDbContext> options) : DbContext(options)
{
    public DbSet<Device> Devices { get; set; }
    public DbSet<DeviceReservation> DeviceReservations { get; set; }
    public DbSet<DeviceAudit> DeviceAudits { get; set; }
    public DbSet<DeviceImportBatch> DeviceImportBatches { get; set; }
    public DbSet<DeviceImportItem> DeviceImportItems { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<DeviceReservation>(entity =>
        {
            entity.HasOne(r => r.Device)
                .WithMany()
                .HasForeignKey(r => r.DeviceId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(r => r.DeviceId);
            entity.HasIndex(r => r.Status);
        });

        modelBuilder.Entity<DeviceAudit>(entity =>
        {
            entity.HasOne(a => a.Device)
                .WithMany()
                .HasForeignKey(a => a.DeviceId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(a => a.DeviceId);
            entity.HasIndex(a => a.Timestamp);
        });

        modelBuilder.Entity<DeviceImportBatch>(entity =>
        {
            entity.HasIndex(b => b.ImportedAt);
        });

        modelBuilder.Entity<DeviceImportItem>(entity =>
        {
            entity.HasOne(i => i.Batch)
                .WithMany(b => b.Items)
                .HasForeignKey(i => i.BatchId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(i => i.BatchId);
        });
    }
}
