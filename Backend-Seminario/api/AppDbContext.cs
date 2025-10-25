using Microsoft.EntityFrameworkCore;
using RedDiff.Api.Models;

namespace RedDiff.Api
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) {}

        public DbSet<User> Users => Set<User>();
        public DbSet<Device> Devices => Set<Device>();
        public DbSet<Configuration> Configurations => Set<Configuration>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Username)
                .IsUnique();

            modelBuilder.Entity<Device>()
                .HasIndex(d => d.IpAddress);

            modelBuilder.Entity<Configuration>()
                .HasKey(c => c.ConfigId);

            modelBuilder.Entity<Configuration>()
                .HasOne(c => c.Device)
                .WithMany(d => d.Configurations)
                .HasForeignKey(c => c.DeviceId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Configuration>()
                .HasIndex(c => new { c.DeviceId, c.FechaCaptura });
        }
    }
}
