using System.Globalization;
using IspManager.Domain.Common;
using IspManager.Domain.Customers;

namespace IspManager.Tests.Domain.Customers;

public class PlanTests
{
    private static decimal Amount(string text) => decimal.Parse(text, CultureInfo.InvariantCulture);

    private static Plan NewPlan() => Plan.Create("Basic 10", 10, 10, 800m, "10M");

    [Fact]
    public void Create_trims_the_text_and_starts_active()
    {
        var plan = Plan.Create("  Basic 10 ", 10, 5, 799.50m, " 10M-5M ");

        Assert.Equal("Basic 10", plan.Name);
        Assert.Equal(10, plan.DownloadMbps);
        Assert.Equal(5, plan.UploadMbps);
        Assert.Equal(799.50m, plan.MonthlyRate);
        Assert.Equal("10M-5M", plan.RouterProfile);
        Assert.True(plan.IsActive);
    }

    [Theory]
    [InlineData("", 10, 10, "800", "10M", "Plan name is required.")]
    [InlineData("Basic 10", 0, 10, "800", "10M", "Download speed (Mbps) must be between 1 and 10000.")]
    [InlineData("Basic 10", 10, 10001, "800", "10M", "Upload speed (Mbps) must be between 1 and 10000.")]
    [InlineData("Basic 10", 10, 10, "0", "10M", "Monthly rate must be between 0.01 and 1000000.00.")]
    [InlineData("Basic 10", 10, 10, "800.555", "10M", "Monthly rate can have at most 2 decimal places.")]
    [InlineData("Basic 10", 10, 10, "800", " ", "Router profile is required.")]
    public void Create_rejects_bad_values(
        string name, int downloadMbps, int uploadMbps, string rate, string routerProfile, string expectedMessage)
    {
        var error = Assert.Throws<DomainException>(
            () => Plan.Create(name, downloadMbps, uploadMbps, Amount(rate), routerProfile));

        Assert.Equal(expectedMessage, error.Message);
    }

    [Fact]
    public void ChangeDetails_updates_every_value()
    {
        var plan = NewPlan();

        plan.ChangeDetails("Basic 20", 20, 10, 1000m, "20M-10M");

        Assert.Equal("Basic 20", plan.Name);
        Assert.Equal(20, plan.DownloadMbps);
        Assert.Equal(10, plan.UploadMbps);
        Assert.Equal(1000m, plan.MonthlyRate);
        Assert.Equal("20M-10M", plan.RouterProfile);
    }

    [Fact]
    public void A_refused_change_leaves_the_plan_untouched()
    {
        var plan = NewPlan();

        // Everything is valid except the rate, so a half-applied change would show up in the name or speeds.
        Assert.Throws<DomainException>(() => plan.ChangeDetails("Changed", 20, 20, 0m, "20M"));

        Assert.Equal("Basic 10", plan.Name);
        Assert.Equal(10, plan.DownloadMbps);
        Assert.Equal(10, plan.UploadMbps);
        Assert.Equal(800m, plan.MonthlyRate);
        Assert.Equal("10M", plan.RouterProfile);
    }

    [Fact]
    public void A_plan_can_be_deactivated_and_reactivated()
    {
        var plan = NewPlan();

        plan.Deactivate();
        Assert.False(plan.IsActive);

        plan.Reactivate();
        Assert.True(plan.IsActive);
    }
}