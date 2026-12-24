namespace IspManager.Domain.Billing;
public enum InvoiceKind
{
    Recurring,
    OneOff,
    OpeningBalance,
}

public enum InvoiceLineType
{
    Subscription,
    Charge,
    Adjustment,
    OpeningBalance,
}

public sealed record SubscriptionCharge(
    int PlanId,
    string PlanName,
    decimal MonthlyRate,
    DateOnly FromDate,
    DateOnly ToDate,
    int DaysBilled,
    decimal Amount);

public sealed record OneOffCharge(string Description, decimal Amount);