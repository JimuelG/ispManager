using IspManager.Domain.Common;
using System.Globalization;

namespace IspManager.Domain.Billing;

public class InvoiceLine : AppendOnlyEntity<int>
{
    public const int DescriptionMaxLength = 200;
    public const int PlanNameMaxLength = 100;

    private InvoiceLine()
    {

    }

    public int InvoiceId { get; private set; }
    public InvoiceLineType Type { get; private set; }
    public string Description { get; private set; } = null!;

    public decimal Amount { get; private set; }
    public int PlanId { get; private set; }
    public decimal? MonthlyRate { get; private set; }
    public DateOnly? FromDate { get; private set; }
    public DateOnly? ToDate { get; private set; }
    public int? DaysBilled { get; private set; }
    public int? DaysInCycle { get; private set; }

    internal static InvoiceLine Subscription(SubscriptionCharge charge, DateOnly periodStart, DateOnly periodEnd)
    {
        if (charge.PlanId <= 0)
        {
            throw new DomainException("Plan is required.");
        }

        if (charge.FromDate > charge.ToDate || charge.FromDate < periodStart || charge.ToDate > periodEnd)
        {
            throw new DomainException("The billed dates must fall inside the billing period.");
        }

        var planName = Guard.NotBlank(charge.PlanName, "Plan name", PlanNameMaxLength);
        var rate = Guard.Money(charge.MonthlyRate, 0.01m, Invoice.MaxAmount, "Monthly rate");
        var daysInRange = charge.ToDate.DayNumber - charge.FromDate.DayNumber + 1;
        var daysBilled = Guard.InRange(charge.DaysBilled, 1, daysInRange, "Days billed");
        var daysInCycle = periodEnd.DayNumber - periodStart.DayNumber + 1;
        var amount = Guard.Money(charge.Amount, 0.01m, rate, "Subscription amount");

        var description = string.Create(
            CultureInfo.InvariantCulture,
            $"{planName}: {charge.FromDate:d MMM yyyy} to {charge.ToDate:d MMM yyyy} ({daysBilled} of {daysInCycle} days)");

        return new InvoiceLine
        {
            Type = InvoiceLineType.Subscription,
            Description = description,
            Amount = amount,
            PlanId = charge.PlanId,
            MonthlyRate = rate,
            FromDate = charge.FromDate,
            ToDate = charge.ToDate,
            DaysBilled = daysBilled,
            DaysInCycle = daysInCycle,
        };
    }

    internal static InvoiceLine Charge(OneOffCharge charge) => new()
    {
        Type = InvoiceLineType.Charge,
        Description = Guard.NotBlank(charge.Description, "Description", DescriptionMaxLength),
        Amount = Guard.Money(charge.Amount, 0.01m, Invoice.MaxAmount, "Amount"),
    };

    internal static InvoiceLine OpeningBalance(decimal amount) => new()
    {
        Type = InvoiceLineType.OpeningBalance,
        Description = "Opening balance",
        Amount = Guard.Money(amount, 0.01m, Invoice.MaxAmount, "Opening balance"),
    };

    internal static InvoiceLine Adjustment(decimal amount, string reason) => new()
    {
        Type = InvoiceLineType.Adjustment,
        Description = reason,
        Amount = amount,
    };
}