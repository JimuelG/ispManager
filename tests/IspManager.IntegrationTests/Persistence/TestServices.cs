using IspManager.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace IspManager.IntegrationTests.Persistence;

internal static class TestServices
{
    // No password here: Npgsql reads it from pgpass.conf.
    private const string ConnectionString = "Host=localhost;Port=5432;Database=isp_manager;Username=isp_app";

    public static ServiceProvider Create() =>
        new ServiceCollection()
            .AddInfrastructure(ConnectionString)
            .BuildServiceProvider(validateScopes: true);
}