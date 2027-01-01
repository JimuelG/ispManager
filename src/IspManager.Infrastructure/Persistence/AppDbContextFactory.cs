using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace IspManager.Infrastructure.Persistence;

public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    private const string ConnectionVariable = "ISPMANAGER_MIGRATIONS_CONNECTIONS";

    private const string DevelopmentConnection = "Host=localhost;Port=5432;Database=isp_manager;Username=isp_owner";

    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionVariable) ?? DevelopmentConnection;

        var options = new DbContextOptionsBuilder<AppDbContext>();
        options.UseIspDatabase(connectionString);

        return new AppDbContext(options.Options);
    }
}