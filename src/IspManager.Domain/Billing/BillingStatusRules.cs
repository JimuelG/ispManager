namespace IspManager.Domain.Billing;

public static class BillingStatusRules
{
    public static BillingStatus MostUrgent(IEnumerable<BillingStatus> invoiceStatuses) =>
        invoiceStatuses.DefaultIfEmpty(BillingStatus.Paid).Max();
}