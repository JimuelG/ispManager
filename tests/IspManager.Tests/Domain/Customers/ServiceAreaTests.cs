using IspManager.Domain.Common;
using IspManager.Domain.Customers;

namespace IspManager.Tests.Domain.Customers;

public class ServiceAreaTests
{
    [Fact]
    public void Create_trims_the_name_and_starts_active()
    {
        var area = ServiceArea.Create("  Poblacion ");

        Assert.Equal("Poblacion", area.Name);
        Assert.True(area.IsActive);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_rejects_a_blank_name(string? name)
    {
        var error = Assert.Throws<DomainException>(() => ServiceArea.Create(name!));

        Assert.Equal("Service area name is required.", error.Message);
    }

    [Fact]
    public void Rename_changes_the_name()
    {
        var area = ServiceArea.Create("Poblacion");

        area.Rename("San Roque");

        Assert.Equal("San Roque", area.Name);
    }

    [Fact]
    public void Rename_rejects_a_blank_name_and_keeps_the_old_one()
    {
        var area = ServiceArea.Create("Poblacion");

        Assert.Throws<DomainException>(() => area.Rename("  "));

        Assert.Equal("Poblacion", area.Name);
    }

    [Fact]
    public void A_service_area_can_be_deactivated_and_reactivated()
    {
        var area = ServiceArea.Create("Poblacion");

        area.Deactivate();
        Assert.False(area.IsActive);

        area.Reactivate();
        Assert.True(area.IsActive);
    }
}