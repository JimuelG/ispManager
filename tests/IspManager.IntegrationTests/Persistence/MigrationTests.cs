using IspManager.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace IspManager.IntegrationTests.Persistence;

// These use the real isp_manager database, signed in as the app.
public sealed class MigrationTests : IAsyncDisposable
{
    private readonly ServiceProvider _provider = TestServices.Create();
    private readonly AsyncServiceScope _scope;

    public MigrationTests() => _scope = _provider.CreateAsyncScope();

    private AppDbContext Db => _scope.ServiceProvider.GetRequiredService<AppDbContext>();

    [Fact]
    public void The_model_has_no_changes_without_a_migration() =>
        Assert.False(Db.Database.HasPendingModelChanges());

    [Fact]
    public async Task Every_migration_has_been_applied()
    {
        var token = TestContext.Current.CancellationToken;

        Assert.NotEmpty(await Db.Database.GetAppliedMigrationsAsync(token));
        Assert.Empty(await Db.Database.GetPendingMigrationsAsync(token));
    }

    [Fact]
    public async Task The_app_login_can_read_the_new_tables()
    {
        var count = await Db.Customers.CountAsync(TestContext.Current.CancellationToken);

        Assert.True(count >= 0);
    }

    [Fact]
    public async Task The_app_login_cannot_change_tables()
    {
        var token = TestContext.Current.CancellationToken;
        // If the ALTER ever succeeded, disposing the transaction would undo it.
        await using var transaction = await Db.Database.BeginTransactionAsync(token);

        var error = await Assert.ThrowsAsync<PostgresException>(() =>
            Db.Database.ExecuteSqlRawAsync("ALTER TABLE customers ADD COLUMN zz_not_allowed int", token));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }

    public async ValueTask DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _provider.DisposeAsync();
    }
}