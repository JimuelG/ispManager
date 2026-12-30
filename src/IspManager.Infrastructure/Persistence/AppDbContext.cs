using IspManager.Domain.Customers;
using IspManager.Domain.Numbering;
using IspManager.Domain.Settings;
using IspManager.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace IspManager.Infrastructure.Persistence;
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<SystemSettings> SystemSettings => Set<SystemSettings>();
    public DbSet<DocumentCounter> DocumentCounters => Set<DocumentCounter>();
    public DbSet<Plan> Plans => Set<Plan>();
    public DbSet<ServiceArea> ServiceAreas => Set<ServiceArea>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<decimal>().HavePrecision(12, 2);
    }
}