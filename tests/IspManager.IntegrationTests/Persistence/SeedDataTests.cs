using IspManager.Domain.Customers;
using IspManager.Domain.Numbering;
using IspManager.Domain.Users;
using IspManager.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IspManager.IntegrationTests.Persistence;

// Read-only checks that stay true after staff start editing the data.
public sealed class SeedDataTests : IAsyncDisposable
{
    private readonly ServiceProvider _provider = TestServices.Create();
    private readonly AsyncServiceScope _scope;

    public SeedDataTests() => _scope = _provider.CreateAsyncScope();

    private AppDbContext Db => _scope.ServiceProvider.GetRequiredService<AppDbContext>();

    [Fact]
    public async Task There_is_one_settings_row() =>
        Assert.Equal(1, (await Db.SystemSettings.SingleAsync(TestContext.Current.CancellationToken)).Id);

    [Fact]
    public async Task Every_document_type_has_a_counter()
    {
        var types = await Db.DocumentCounters
            .Select(counter => counter.Type)
            .ToListAsync(TestContext.Current.CancellationToken);

        Assert.Equal(Enum.GetValues<DocumentType>().Order(), types.Order());
    }

    [Fact]
    public async Task There_is_a_main_warehouse() =>
        Assert.True(await Db.StockLocations.AnyAsync(
            location => location.TechnicianUserId == null, TestContext.Current.CancellationToken));

    [Fact]
    public async Task There_is_an_admin_account()
    {
        var admin = await Db.Users.SingleAsync(
            user => user.Username == "admin", TestContext.Current.CancellationToken);

        Assert.Equal(UserRole.Admin, admin.Role);
    }

    [Fact]
    public void New_Ids_start_above_the_seeded_ones()
    {
        var area = ServiceArea.Create("Not saved");

        Db.Add(area);

        Assert.True(area.Id > 1000);
    }

    public async ValueTask DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _provider.DisposeAsync();
    }
}