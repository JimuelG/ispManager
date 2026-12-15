using IspManager.Domain.Common;
using IspManager.Domain.Settings;

namespace IspManager.Tests.Domain.Settings;

public class SystemSettingsTests
{
    [Fact]
    public void CreateDefault_uses_the_defaults_from_the_brief()
    {
        var settings = SystemSettings.CreateDefault();

        Assert.Equal(7, settings.InvoiceLeadDays);
        Assert.Equal(0, settings.DueOffsetDays);
        Assert.Equal(10, settings.ConnectivityStaleMinutes);
        Assert.Null(settings.GracePeriodDays);
        Assert.False(settings.AutoSuspendEnabled);
    }

    [Fact]
    public void Auto_suspend_cannot_be_enabled_before_a_grace_period_is_set()
    {
        var settings = SystemSettings.CreateDefault();

        var error = Assert.Throws<DomainException>(() => settings.EnableAutoSuspend());

        Assert.Equal("Set the grace period before turning on automatic suspension.", error.Message);
        Assert.False(settings.AutoSuspendEnabled);
    }

    [Fact]
    public void Auto_suspend_can_be_enabled_and_disabled_once_a_grace_period_is_set()
    {
        var settings = SystemSettings.CreateDefault();
        settings.ChangeGracePeriod(5);

        settings.EnableAutoSuspend();
        Assert.True(settings.AutoSuspendEnabled);

        settings.DisableAutoSuspend();
        Assert.False(settings.AutoSuspendEnabled);
        Assert.Equal(5, settings.GracePeriodDays);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(366)]
    public void The_grace_period_must_be_between_0_and_365_days(int days)
    {
        var settings = SystemSettings.CreateDefault();

        var error = Assert.Throws<DomainException>(() => settings.ChangeGracePeriod(days));

        Assert.Equal("Grace period (days) must be between 0 and 365.", error.Message);
        Assert.Null(settings.GracePeriodDays);
    }

    [Fact]
    public void The_billing_schedule_can_be_changed()
    {
        var settings = SystemSettings.CreateDefault();

        settings.ChangeBillingSchedule(invoiceLeadDays: 5, dueOffsetDays: 2);

        Assert.Equal(5, settings.InvoiceLeadDays);
        Assert.Equal(2, settings.DueOffsetDays);
    }

    [Theory]
    [InlineData(3, -1)]
    [InlineData(3, 29)]
    [InlineData(-1, 2)]
    [InlineData(29, 2)]
    public void A_bad_billing_schedule_is_refused_and_changes_nothing(int invoiceLeadDays, int dueOffsetDays)
    {
        var settings = SystemSettings.CreateDefault();

        Assert.Throws<DomainException>(() => settings.ChangeBillingSchedule(invoiceLeadDays, dueOffsetDays));

        Assert.Equal(7, settings.InvoiceLeadDays);
        Assert.Equal(0, settings.DueOffsetDays);
    }

    [Fact]
    public void The_connectivity_timeout_can_be_changed()
    {
        var settings = SystemSettings.CreateDefault();

        settings.ChangeConnectivityStaleMinutes(15);

        Assert.Equal(15, settings.ConnectivityStaleMinutes);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1441)]
    public void The_connectivity_timeout_must_be_between_1_minute_and_1_day(int minutes)
    {
        var settings = SystemSettings.CreateDefault();

        Assert.Throws<DomainException>(() => settings.ChangeConnectivityStaleMinutes(minutes));

        Assert.Equal(10, settings.ConnectivityStaleMinutes);
    }
}