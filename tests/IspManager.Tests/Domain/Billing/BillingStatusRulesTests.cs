using IspManager.Domain.Billing;
using IspManager.Domain.Common;
using static IspManager.Domain.Billing.BillingStatus;

namespace IspManager.Tests.Domain.Billing;

public class BillingStatusRulesTests
{
    [Fact]
    public void No_invoices_means_Paid() =>
        Assert.Equal(Paid, BillingStatusRules.MostUrgent([]));

    [Fact]
    public void Overdue_wins_over_everything() =>
        Assert.Equal(Overdue, BillingStatusRules.MostUrgent([Paid, Due, Overdue, Partial]));

    [Fact]
    public void Partial_wins_over_Due_and_Paid() =>
        Assert.Equal(Partial, BillingStatusRules.MostUrgent([Due, Partial, Paid]));

    [Fact]
    public void Due_wins_over_Paid() =>
        Assert.Equal(Due, BillingStatusRules.MostUrgent([Paid, Due]));

    [Fact]
    public void All_paid_is_Paid() =>
        Assert.Equal(Paid, BillingStatusRules.MostUrgent([Paid, Paid]));
}