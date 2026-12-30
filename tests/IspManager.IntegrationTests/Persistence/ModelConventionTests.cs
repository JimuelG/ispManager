using IspManager.Domain.Customers;
using IspManager.Domain.Numbering;
using IspManager.Domain.Settings;
using IspManager.Domain.Users;
using IspManager.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;

namespace IspManager.IntegrationTests.Persistence;

// These read the EF model only; they do not touch the database.
public class ModelConventionTests
{
    private static IModel Model()
    {
        using var provider = TestServices.Create();
        using var scope = provider.CreateScope();

        return scope.ServiceProvider.GetRequiredService<AppDbContext>().Model;
    }

    [Theory]
    [InlineData(typeof(User), "users")]
    [InlineData(typeof(SystemSettings), "system_settings")]
    [InlineData(typeof(DocumentCounter), "document_counters")]
    [InlineData(typeof(Plan), "plans")]
    [InlineData(typeof(ServiceArea), "service_areas")]
    public void Table_names_use_snake_case(Type entity, string expected) =>
        Assert.Equal(expected, Model().FindEntityType(entity)!.GetTableName());

    [Fact]
    public void Column_names_use_snake_case()
    {
        var settings = Model().FindEntityType(typeof(SystemSettings))!;

        var column = settings.FindProperty(nameof(SystemSettings.InvoiceLeadDays))!.GetColumnName();

        Assert.Equal("invoice_lead_days", column);
    }

    [Fact]
    public void Every_enum_is_stored_as_text()
    {
        var enumProperties = Model().GetEntityTypes()
            .SelectMany(entity => entity.GetProperties())
            .Where(property => (Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType).IsEnum)
            .ToList();

        Assert.NotEmpty(enumProperties);
        Assert.All(enumProperties, property => Assert.Equal("character varying(40)", property.GetColumnType()));
    }

    [Fact]
    public void Money_is_stored_with_two_decimals()
    {
        var plan = Model().FindEntityType(typeof(Plan))!;

        var type = plan.FindProperty(nameof(Plan.MonthlyRate))!.GetColumnType();

        Assert.Equal("numeric(12,2)", type);
    }
}