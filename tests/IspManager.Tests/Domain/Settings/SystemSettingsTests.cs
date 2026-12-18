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

    [Fact]
    public void CreateDefault_uses_the_sign_in_security_defaults()
    {
        var settings = SystemSettings.CreateDefault();

        Assert.Equal(5, settings.MaxFailedSignInAttempts);
        Assert.Equal(15, settings.LockoutMinutes);
        Assert.Equal(15, settings.InactivityTimeoutMinutes);
        Assert.Equal(8, settings.MinimumPasswordLength);
    }

    [Fact]
    public void The_lockout_policy_can_be_changed()
    {
        var settings = SystemSettings.CreateDefault();

        settings.ChangeLockoutPolicy(maxFailedSignInAttempts: 3, lockoutMinutes: 30);

        Assert.Equal(3, settings.MaxFailedSignInAttempts);
        Assert.Equal(30, settings.LockoutMinutes);
    }

    [Theory]
    [InlineData(0, 30)]
    [InlineData(21, 30)]
    [InlineData(3, 0)]
    [InlineData(3, 1441)]
    public void A_bad_lockout_policy_is_refused_and_changes_nothing(int maxFailedSignInAttempts, int lockoutMinutes)
    {
        var settings = SystemSettings.CreateDefault();

        Assert.Throws<DomainException>(() => settings.ChangeLockoutPolicy(maxFailedSignInAttempts, lockoutMinutes));

        Assert.Equal(5, settings.MaxFailedSignInAttempts);
        Assert.Equal(15, settings.LockoutMinutes);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(15)]
    [InlineData(480)]
    public void The_inactivity_timeout_accepts_0_to_480_minutes(int minutes)
    {
        var settings = SystemSettings.CreateDefault();

        settings.ChangeInactivityTimeout(minutes);

        Assert.Equal(minutes, settings.InactivityTimeoutMinutes);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(481)]
    public void The_inactivity_timeout_must_be_between_0_and_480_minutes(int minutes)
    {
        var settings = SystemSettings.CreateDefault();

        var error = Assert.Throws<DomainException>(() => settings.ChangeInactivityTimeout(minutes));

        Assert.Equal("Inactivity timeout (minutes) must be between 0 and 480.", error.Message);
        Assert.Equal(15, settings.InactivityTimeoutMinutes);
    }

    [Fact]
    public void The_minimum_password_length_can_be_raised()
    {
        var settings = SystemSettings.CreateDefault();

        settings.ChangeMinimumPasswordLength(12);

        Assert.Equal(12, settings.MinimumPasswordLength);
    }

    [Theory]
    [InlineData(7)]
    [InlineData(129)]
    public void The_minimum_password_length_must_be_between_8_and_128(int length)
    {
        var settings = SystemSettings.CreateDefault();

        var error = Assert.Throws<DomainException>(() => settings.ChangeMinimumPasswordLength(length));

        Assert.Equal("Minimum password length must be between 8 and 128.", error.Message);
        Assert.Equal(8, settings.MinimumPasswordLength);
    }
}