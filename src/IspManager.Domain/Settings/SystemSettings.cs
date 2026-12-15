using IspManager.Domain.Common;

namespace IspManager.Domain.Settings;

public class SystemSettings : AuditableEntity, IAggregateRoot
{
    public const int DefaultInvoiceLeadDays = 7;
    public const int DefaultDueOffsetDays = 0;
    public const int DefaultConnectivityStaleMinutes = 10;

    private const int MaxBillingDays = 28;
    private const int MaxGracePeriodDays = 365;
    private const int MaxConnectivityStaleMinutes = 1440;

    private SystemSettings()
    {

    }

    public int InvoiceLeadDays { get; private set; }
    public int DueOffsetDays { get; private set; }
    public int? GracePeriodDays { get; private set; }
    public bool AutoSuspendEnabled { get; private set; }

    public int ConnectivityStaleMinutes { get; private set; }
    public static SystemSettings CreateDefault() => new()
    {
        InvoiceLeadDays = DefaultInvoiceLeadDays,
        DueOffsetDays = DefaultDueOffsetDays,
        ConnectivityStaleMinutes = DefaultConnectivityStaleMinutes,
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
}