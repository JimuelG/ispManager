using System.Globalization;
using IspManager.Domain.Billing;
using IspManager.Domain.Common;

namespace IspManager.Tests.Domain.Billing;

public class InvoiceTests
{
    // A 31-day billing period: activated on the 10th, invoiced 7 days before the next billing day.
    private static readonly DateOnly PeriodStart = new(2027, 1, 10);
    private static readonly DateOnly PeriodEnd = new(2027, 2, 9);
    private static readonly DateOnly IssueDate = new(2027, 2, 3);
    private static readonly DateOnly DueDate = new(2027, 2, 10);
    private static readonly DateTime Now = new(2027, 2, 3, 1, 0, 0, DateTimeKind.Utc);

    private static decimal Amount(string text) => decimal.Parse(text, CultureInfo.InvariantCulture);

    private static SubscriptionCharge FullPeriod() =>
        new(1, "Basic 10", 800m, PeriodStart, PeriodEnd, 31, 800m);

    private static Invoice Recurring(params SubscriptionCharge[] charges) =>
        Invoice.CreateRecurring("INV-0000001", 5, IssueDate, DueDate, PeriodStart, PeriodEnd, charges);

    private static Invoice NewInvoice() => Recurring(FullPeriod());

    // ---- Recurring invoices ----

    [Fact]
    public void A_full_period_invoice_has_one_subscription_line()
    {
        var invoice = NewInvoice();

        Assert.Equal(InvoiceKind.Recurring, invoice.Kind);
        Assert.Equal(800m, invoice.Total);
        Assert.Equal(PeriodStart, invoice.PeriodStart);
        Assert.Equal(PeriodEnd, invoice.PeriodEnd);
        Assert.Equal(DueDate, invoice.DueDate);
        Assert.False(invoice.IsVoided);

        var line = Assert.Single(invoice.Lines);
        Assert.Equal(InvoiceLineType.Subscription, line.Type);
        Assert.Equal(1, line.PlanId);
        Assert.Equal(800m, line.MonthlyRate);
        Assert.Equal(31, line.DaysBilled);
        Assert.Equal(31, line.DaysInCycle);
        Assert.Equal("Basic 10: 10 Jan 2027 to 9 Feb 2027 (31 of 31 days)", line.Description);
    }

    [Fact]
    public void A_plan_change_gives_one_line_for_each_plan()
    {
        var invoice = Recurring(
            new SubscriptionCharge(1, "Basic 10", 800m, PeriodStart, new DateOnly(2027, 1, 19), 10, 258.06m),
            new SubscriptionCharge(2, "Basic 20", 1000m, new DateOnly(2027, 1, 20), PeriodEnd, 21, 677.42m));

        Assert.Equal(2, invoice.Lines.Count);
        Assert.Equal(935.48m, invoice.Total);
    }

    // The two offsets are days counted from the first day of the period.
    [Theory]
    [InlineData(-1, 30, 31, "800", "The billed dates must fall inside the billing period.")]
    [InlineData(0, 31, 31, "800", "The billed dates must fall inside the billing period.")]
    [InlineData(5, 4, 1, "100", "The billed dates must fall inside the billing period.")]
    [InlineData(0, 9, 11, "100", "Days billed must be between 1 and 10.")]
    [InlineData(0, 30, 0, "100", "Days billed must be between 1 and 31.")]
    [InlineData(0, 30, 31, "800.01", "Subscription amount must be between 0.01 and 800.00.")]
    public void A_bad_subscription_charge_is_refused(
        int fromOffset, int toOffset, int daysBilled, string amount, string expectedMessage)
    {
        var charge = new SubscriptionCharge(
            1, "Basic 10", 800m,
            PeriodStart.AddDays(fromOffset), PeriodStart.AddDays(toOffset), daysBilled, Amount(amount));

        var error = Assert.Throws<DomainException>(() => Recurring(charge));

        Assert.Equal(expectedMessage, error.Message);
    }

    [Fact]
    public void A_plan_cannot_appear_twice()
    {
        var first = FullPeriod() with { DaysBilled = 10, Amount = 258.06m };
        var second = FullPeriod() with { DaysBilled = 21, Amount = 541.94m };

        var error = Assert.Throws<DomainException>(() => Recurring(first, second));

        Assert.Equal("A plan can only appear once on an invoice.", error.Message);
    }

    [Fact]
    public void The_billed_days_cannot_exceed_the_period()
    {
        var first = FullPeriod() with { DaysBilled = 20, Amount = 516.13m };
        var second = FullPeriod() with { PlanId = 2, DaysBilled = 20, Amount = 516.13m };

        var error = Assert.Throws<DomainException>(() => Recurring(first, second));

        Assert.Equal("The billed days cannot be more than the days in the billing period.", error.Message);
    }

    [Fact]
    public void A_recurring_invoice_needs_at_least_one_charge()
    {
        var error = Assert.Throws<DomainException>(() => Recurring());

        Assert.Equal("An invoice needs at least one charge.", error.Message);
    }

    [Theory]
    [InlineData(26)]
    [InlineData(31)]
    public void The_billing_period_must_be_28_to_31_days(int endOffset)
    {
        var error = Assert.Throws<DomainException>(() => Invoice.CreateRecurring(
            "INV-0000001", 5, IssueDate, DueDate, PeriodStart, PeriodStart.AddDays(endOffset), [FullPeriod()]));

        Assert.Equal("A billing period must be 28 to 31 days long.", error.Message);
    }

    // ---- One-off and opening balance invoices ----

    [Fact]
    public void A_one_off_invoice_totals_its_charges_and_has_no_period()
    {
        var invoice = Invoice.CreateOneOff(
            "INV-0000002", 5, IssueDate, IssueDate,
            [new("Replacement router", 1500m), new("Extra cable, 20 m", 300m)]);

        Assert.Equal(InvoiceKind.OneOff, invoice.Kind);
        Assert.Equal(1800m, invoice.Total);
        Assert.Null(invoice.PeriodStart);
        Assert.Null(invoice.PeriodEnd);
        Assert.Equal(2, invoice.Lines.Count);
        Assert.True(invoice.Lines.All(line => line.Type == InvoiceLineType.Charge));
    }

    [Fact]
    public void A_one_off_invoice_cannot_be_due_before_its_date()
    {
        var error = Assert.Throws<DomainException>(() => Invoice.CreateOneOff(
            "INV-0000002", 5, IssueDate, IssueDate.AddDays(-1), [new("Router", 100m)]));

        Assert.Equal("The due date cannot be earlier than the invoice date.", error.Message);
    }

    [Theory]
    [InlineData("", "100", "Description is required.")]
    [InlineData("Router", "0", "Amount must be between 0.01 and 1000000.00.")]
    [InlineData("Router", "1.001", "Amount can have at most 2 decimal places.")]
    public void A_bad_one_off_charge_is_refused(string description, string amount, string expectedMessage)
    {
        var error = Assert.Throws<DomainException>(() => Invoice.CreateOneOff(
            "INV-0000002", 5, IssueDate, IssueDate, [new(description, Amount(amount))]));

        Assert.Equal(expectedMessage, error.Message);
    }

    [Fact]
    public void An_opening_balance_keeps_its_original_due_date()
    {
        var originalDueDate = new DateOnly(2026, 11, 15);

        var invoice = Invoice.CreateOpeningBalance("INV-0000003", 5, IssueDate, originalDueDate, 1600m);

        Assert.Equal(InvoiceKind.OpeningBalance, invoice.Kind);
        Assert.Equal(originalDueDate, invoice.DueDate);
        Assert.Equal(1600m, invoice.Total);
        Assert.Equal("Opening balance", Assert.Single(invoice.Lines).Description);
    }

    [Theory]
    [InlineData("", 5, "Invoice number is required.")]
    [InlineData("INV-0000003", 0, "Customer is required.")]
    public void An_invoice_needs_a_number_and_a_customer(string number, int customerId, string expectedMessage)
    {
        var error = Assert.Throws<DomainException>(
            () => Invoice.CreateOpeningBalance(number, customerId, IssueDate, DueDate, 100m));

        Assert.Equal(expectedMessage, error.Message);
    }

    // ---- Adjustments ----

    [Fact]
    public void A_discount_adds_a_line_and_leaves_the_original_unchanged()
    {
        var invoice = NewInvoice();

        invoice.AddAdjustment(-100m, " Goodwill ", amountPaid: 0m);

        Assert.Equal(700m, invoice.Total);
        Assert.Equal(2, invoice.Lines.Count);
        Assert.Equal(800m, invoice.Lines[0].Amount);
        Assert.Equal(InvoiceLineType.Adjustment, invoice.Lines[1].Type);
        Assert.Equal(-100m, invoice.Lines[1].Amount);
        Assert.Equal("Goodwill", invoice.Lines[1].Description);
    }

    [Fact]
    public void A_positive_adjustment_raises_the_total()
    {
        var invoice = NewInvoice();

        invoice.AddAdjustment(50m, "Plan changed in the last week", amountPaid: 0m);

        Assert.Equal(850m, invoice.Total);
    }

    [Fact]
    public void The_total_can_be_reduced_to_exactly_what_has_been_paid()
    {
        var invoice = NewInvoice();

        invoice.AddAdjustment(-300m, "Discount", amountPaid: 500m);

        Assert.Equal(500m, invoice.Total);
    }

    [Fact]
    public void The_total_cannot_be_reduced_below_what_has_been_paid()
    {
        var invoice = NewInvoice();

        var error = Assert.Throws<DomainException>(
            () => invoice.AddAdjustment(-300.01m, "Discount", amountPaid: 500m));

        Assert.Equal("The adjustment would reduce the total below the amount already paid (500.00).", error.Message);
        Assert.Equal(800m, invoice.Total);
        Assert.Single(invoice.Lines);
    }

    [Theory]
    [InlineData("0", "Discount", "Adjustment amount cannot be zero.")]
    [InlineData("-50", "  ", "Reason is required.")]
    [InlineData("10.001", "Discount", "Adjustment amount can have at most 2 decimal places.")]
    public void A_bad_adjustment_is_refused(string amount, string reason, string expectedMessage)
    {
        var invoice = NewInvoice();

        var error = Assert.Throws<DomainException>(
            () => invoice.AddAdjustment(Amount(amount), reason, amountPaid: 0m));

        Assert.Equal(expectedMessage, error.Message);
        Assert.Equal(800m, invoice.Total);
    }

    // ---- Voiding ----

    [Fact]
    public void Voiding_keeps_the_invoice_and_records_why_and_when()
    {
        var invoice = NewInvoice();

        invoice.Void(" Issued by mistake ", Now);

        Assert.True(invoice.IsVoided);
        Assert.Equal("Issued by mistake", invoice.VoidReason);
        Assert.Equal(Now, invoice.VoidedAtUtc);
        Assert.Equal(800m, invoice.Total);
        Assert.Single(invoice.Lines);
        Assert.Equal(0m, invoice.BalanceFor(0m));
    }

    [Fact]
    public void Voiding_requires_a_reason()
    {
        var invoice = NewInvoice();

        var error = Assert.Throws<DomainException>(() => invoice.Void(" ", Now));

        Assert.Equal("Reason is required.", error.Message);
        Assert.False(invoice.IsVoided);
    }

    [Fact]
    public void A_voided_invoice_cannot_be_changed()
    {
        var invoice = NewInvoice();
        invoice.Void("Issued by mistake", Now);

        var voidAgain = Assert.Throws<DomainException>(() => invoice.Void("Again", Now));
        var adjust = Assert.Throws<DomainException>(() => invoice.AddAdjustment(-10m, "Discount", 0m));

        Assert.Equal("This invoice has been voided and can no longer be changed.", voidAgain.Message);
        Assert.Equal("This invoice has been voided and can no longer be changed.", adjust.Message);
        Assert.Equal("Issued by mistake", invoice.VoidReason);
    }

    // ---- Balance and billing status ----

    [Theory]
    [InlineData("0", -1, BillingStatus.Due)]
    [InlineData("0", 0, BillingStatus.Due)]
    [InlineData("0", 1, BillingStatus.Overdue)]
    [InlineData("300", 0, BillingStatus.Partial)]
    [InlineData("300", 1, BillingStatus.Overdue)]
    [InlineData("800", 1, BillingStatus.Paid)]
    public void The_billing_status_depends_on_the_payments_and_the_due_date(
        string amountPaid, int daysAfterDueDate, BillingStatus expected)
    {
        var invoice = NewInvoice();

        var status = invoice.GetBillingStatus(Amount(amountPaid), DueDate.AddDays(daysAfterDueDate));

        Assert.Equal(expected, status);
    }

    [Fact]
    public void A_voided_invoice_has_no_billing_status()
    {
        var invoice = NewInvoice();
        invoice.Void("Issued by mistake", Now);

        Assert.Throws<InvalidOperationException>(() => invoice.GetBillingStatus(0m, DueDate));
    }

    [Fact]
    public void The_balance_is_what_is_left_and_never_negative()
    {
        var invoice = NewInvoice();

        Assert.Equal(500m, invoice.BalanceFor(300m));
        Assert.Equal(0m, invoice.BalanceFor(900m));
    }
}