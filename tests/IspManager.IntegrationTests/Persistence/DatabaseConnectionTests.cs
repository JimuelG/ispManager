using IspManager.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IspManager.IntegrationTests.Persistence;

public class DatabaseConnectionTests
{
    [Fact]
    public async Task The_app_login_can_connect()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var provider = TestServices.Create();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await db.Database.OpenConnectionAsync(cancellationToken);
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = "SELECT current_user";

        Assert.Equal("isp_app", await command.ExecuteScalarAsync(cancellationToken));
    }
}