using IspManager.Domain.Common;
using System.Globalization;

namespace IspManager.Domain.Billing;
public class Invoice : AuditableEntity, IAggregateRoot
{
    public const int NumberMaxLength = 30;
    public const int ReasonMaxLength = 200;
    public const decimal MaxAmount = 1_000_000m;

    private readonly List<InvoiceLine> _lines = [];

    private Invoice()
    {

    }

    public string Number { get; private set; } = null!;
    public int CustomerId { get; private set; }
    public InvoiceKind Kind { get; private set; }
    public DateOnly IssueDate { get; private set; }
    public DateOnly DueDate { get; private set; }
    public DateOnly? PeriodStart { get; private set; }
    public DateOnly? PeriodEnd { get; private set; }
    public decimal Total { get; private set; }
    public DateTime? VoidedAtUtc { get; private set; }
    public string? VoidReason { get; private set; }
    public bool IsVoided => VoidedAtUtc is not null;

    public IReadOnlyList<InvoiceLine> Lines => _lines.AsReadOnly();

    public static Invoice CreateRecurring(
        string number,
        int customerId,
        DateOnly issueDate,
        DateOnly dueDate,
        DateOnly periodStart,
        DateOnly periodEnd,
        IReadOnlyCollection<SubscriptionCharge> charges)
    {
        var daysInPeriod = periodEnd.DayNumber - periodStart.DayNumber + 1;

        if (daysInPeriod is < 28 or > 31)
        {
            throw new DomainException("A billing period must be 28 to 31 days long.");
        }

        EnsureHasCharges(charges.Count);

        if (charges.Select(charge => charge.PlanId).Distinct().Count() != charges.Count)
        {
            throw new DomainException("A plan can only appear once on an invoice.");
        }

        if (charges.Sum(charge => charge.DaysBilled) > daysInPeriod)
        {
            throw new DomainException("The billed days cannot be more than the days in the billing period.");
        }

        var invoice = CreateEmpty(number, customerId, InvoiceKind.Recurring, issueDate, dueDate);
        invoice.PeriodStart = periodStart;
        invoice.PeriodEnd = periodEnd;

        foreach (var charge in charges)
        {
            invoice.AddLine(InvoiceLine.Subscription(charge, periodStart, periodEnd));
        }

        return invoice;
    }

    public static Invoice CreateOneOff(
        string number,
        int customerId,
        DateOnly issueDate,
        DateOnly dueDate,
        IReadOnlyCollection<OneOffCharge> charges)
    {
        if (dueDate < issueDate)
        {
            throw new DomainException("The due date cannot be earlier than the invoice date.");
        }

        EnsureHasCharges(charges.Count);

        var invoice = CreateEmpty(number, customerId, InvoiceKind.OneOff, issueDate, dueDate);

        foreach (var charge in charges)
        {
            invoice.AddLine(InvoiceLine.Charge(charge));
        }

        return invoice;
    }

    public static Invoice CreateOpeningBalance(
        string number,
        int customerId,
        DateOnly issueDate,
        DateOnly originalDueDate,
        decimal amount)
    {
        var invoice = CreateEmpty(number, customerId, InvoiceKind.OpeningBalance, issueDate, originalDueDate);
        invoice.AddLine(InvoiceLine.OpeningBalance(amount));

        return invoice;
    }

    public void AddAdjustment(decimal amount, string reason, decimal amountPaid)
    {
        EnsureNotVoided();

        if (amount == 0m)
        {
            throw new DomainException("Adjustment amount cannot be zero.");
        }

        var value = Guard.Money(amount, -MaxAmount, MaxAmount, "Adjustment amount");
        var cleanReason = Guard.NotBlank(reason, "Reason", ReasonMaxLength);
        var paid = Guard.AtLeast(amountPaid, 0m, "Amount paid");

        if (value < 0m && Total + value < paid)
        {
            throw new DomainException(string.Create(
                CultureInfo.InvariantCulture,
                $"The adjustment would reduce the total below the amount already paid ({paid:0.00})."));
        }

        AddLine(InvoiceLine.Adjustment(value, cleanReason));
    }

    public void Void(string reason, DateTime utcNow)
    {
        EnsureNotVoided();

        VoidReason = Guard.NotBlank(reason, "Reason", ReasonMaxLength);
        VoidedAtUtc = utcNow;
    }

    public decimal BalanceFor(decimal amountPaid) =>
        IsVoided ? 0m : Math.Max(Total - amountPaid, 0m);

    public BillingStatus GetBillingStatus(decimal amountPaid, DateOnly today)
    {
        if (IsVoided)
        {
            throw new InvalidOperationException("A voided invoice has no billing status.");
        }

        if (BalanceFor(amountPaid) == 0m)
        {
            return BillingStatus.Paid;
        }

        if (today > DueDate)
        {
            return BillingStatus.Overdue;
        }

        return amountPaid > 0m ? BillingStatus.Partial : BillingStatus.Due;
    }

    private static Invoice CreateEmpty(
        string number,
        int customerId,
        InvoiceKind kind,
        DateOnly issueDate,
        DateOnly dueDate)
    {
        if (issueDate == default)
        {
            throw new DomainException("Invoice date is required.");
        }

        if (dueDate == default)
        {
            throw new DomainException("Due date is required.");
        }

        return new Invoice
        {
            Number = Guard.NotBlank(number, "Invoice number", NumberMaxLength),
            CustomerId = customerId > 0 ? customerId : throw new DomainException("Customer is required."),
            Kind = kind,
            IssueDate = issueDate,
            DueDate = dueDate,
        };
    }

    private static void EnsureHasCharges(int count)
    {
        if (count == 0)
        {
            throw new DomainException("An invoice needs at least one charge.");
        }
    }

    private void EnsureNotVoided()
    {
        if (IsVoided)
        {
            throw new DomainException("This invoice has been voided and can no longer be changed.");
        }
    }

    public void AddLine(InvoiceLine line)
    {
        _lines.Add(line);
        Total += line.Amount;
    }
}