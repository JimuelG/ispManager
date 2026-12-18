using IspManager.Domain.Common;

namespace IspManager.Domain.Settings;

public class SystemSettings : AuditableEntity, IAggregateRoot
{
    public const int DefaultInvoiceLeadDays = 7;
    public const int DefaultDueOffsetDays = 0;
    public const int DefaultConnectivityStaleMinutes = 10;
    public const int DefaultMaxFailedSignInAttempts = 5;
    public const int DefaultLockoutMinutes = 15;
    public const int DefaultInactivityTimeoutMinutes = 15;
    public const int DefaultMinimumPasswordLength = 8;

    private const int MaxBillingDays = 28;
    private const int MaxGracePeriodDays = 365;
    private const int MaxConnectivityStaleMinutes = 1440;
    private const int MaxSignInAttemptsLimit = 20;
    private const int MaxLockoutMinutes = 1440;
    private const int MaxInactivityTimeoutMinutes = 480;
    private const int PasswordLengthFloor = 8;
    private const int PasswordLengthCeiling = 128;

    private SystemSettings()
    {

    }

    public int InvoiceLeadDays { get; private set; }
    public int DueOffsetDays { get; private set; }
    public int? GracePeriodDays { get; private set; }
    public bool AutoSuspendEnabled { get; private set; }
    public int ConnectivityStaleMinutes { get; private set; }
    public int MaxFailedSignInAttempts { get; private set; }
    public int LockoutMinutes { get; private set; }
    public int InactivityTimeoutMinutes { get; private set; }
    public int MinimumPasswordLength { get; private set; }

    public static SystemSettings CreateDefault() => new()
    {
        InvoiceLeadDays = DefaultInvoiceLeadDays,
        DueOffsetDays = DefaultDueOffsetDays,
        ConnectivityStaleMinutes = DefaultConnectivityStaleMinutes,
        MaxFailedSignInAttempts = DefaultMaxFailedSignInAttempts,
        LockoutMinutes = DefaultLockoutMinutes,
        InactivityTimeoutMinutes = DefaultInactivityTimeoutMinutes,
        MinimumPasswordLength = DefaultMinimumPasswordLength,
    };

    public void ChangeBillingSchedule(int invoiceLeadDays, int dueOffsetDays)
    {
        var leadDays = Guard.InRange(invoiceLeadDays, 0, MaxBillingDays, "Invoice lead days");
        var offsetDays = Guard.InRange(dueOffsetDays, 0, MaxBillingDays, "Due offset days");

        InvoiceLeadDays = leadDays;
        DueOffsetDays = offsetDays;
    }

    public void ChangeGracePeriod(int days) =>
        GracePeriodDays = Guard.InRange(days, 0, MaxGracePeriodDays, "Grace period (days)");

    public void EnableAutoSuspend()
    {
        if (GracePeriodDays is null)
        {
            throw new DomainException("Set the grace period before turning on automatic suspension.");
        }

        AutoSuspendEnabled = true;
    }

    public void DisableAutoSuspend() => AutoSuspendEnabled = false;

    public void ChangeConnectivityStaleMinutes(int minutes) =>
        ConnectivityStaleMinutes = Guard.InRange(minutes, 1, MaxConnectivityStaleMinutes, "Connectivity timeout (minutes)");

    public void ChangeLockoutPolicy(int maxFailedSignInAttempts, int lockoutMinutes)
    {
        var attempts = Guard.InRange(maxFailedSignInAttempts, 1, MaxSignInAttemptsLimit, "Maximum failed sign-in attempts");
        var minutes = Guard.InRange(lockoutMinutes, 1, MaxLockoutMinutes, "Lockout time (minutes)");

        MaxFailedSignInAttempts = attempts;
        LockoutMinutes = minutes;
    }

    public void ChangeInactivityTimeout(int minutes) =>
        InactivityTimeoutMinutes = Guard.InRange(minutes, 0, MaxInactivityTimeoutMinutes, "Inactivity timeout (minutes)");

    public void ChangeMinimumPasswordLength(int length) =>
        MinimumPasswordLength = Guard.InRange(length, PasswordLengthFloor, PasswordLengthCeiling, "Minimum password length");
}