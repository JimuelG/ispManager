using IspManager.Domain.Common;
using IspManager.Infrastructure;
using IspManager.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace IspManager.IntegrationTests.Persistence;

/// <summary>All the tables, built inside a transaction that is never committed.</summary>
public sealed class TemporarySchema : IAsyncDisposable
{
    private const string OwnerConnectionString = "Host=localhost;Port=5432;Database=isp_manager;Username=isp_owner";
    private static int _count;

    private readonly ServiceProvider _provider;
    private readonly AsyncServiceScope _scope;
    private IDbContextTransaction _transaction = null!;

    private TemporarySchema()
    {
        _provider = new ServiceCollection().AddInfrastructure(OwnerConnectionString).BuildServiceProvider();
        _scope = _provider.CreateAsyncScope();
        Db = _scope.ServiceProvider.GetRequiredService<AppDbContext>();
    }

    public AppDbContext Db { get; }

    public static async Task<TemporarySchema> CreateAsync(CancellationToken cancellationToken)
    {
        var schema = new TemporarySchema();
        var name = $"zz_{Guid.NewGuid():N}";
        // HiLo blocks are cached between tests, so give each schema its own Id range.
        var firstId = Interlocked.Increment(ref _count) * 100_000;
        var script = schema.Db.Database.GenerateCreateScript();

        schema._transaction = await schema.Db.Database.BeginTransactionAsync(cancellationToken);
        await using var command = schema.Db.Database.GetDbConnection().CreateCommand();
        command.CommandText =
            $"CREATE SCHEMA {name}; SET LOCAL search_path TO {name};\n{script}\n"
            + $"SELECT setval('entity_ids', {firstId});";
        await command.ExecuteNonQueryAsync(cancellationToken);

        return schema;
    }

    public Task SaveAsync(CancellationToken cancellationToken)
    {
        // Stands in for the audit interceptor (2.6).
        foreach (var entry in Db.ChangeTracker.Entries<ICreationAudited>().Where(e => e.State == EntityState.Added))
        {
            entry.Property(nameof(ICreationAudited.CreatedAtUtc)).CurrentValue = DateTime.UtcNow;
        }

        return Db.SaveChangesAsync(cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await _transaction.DisposeAsync();
        await _scope.DisposeAsync();
        await _provider.DisposeAsync();
    }
}