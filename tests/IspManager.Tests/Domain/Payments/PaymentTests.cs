using System.Globalization;
using IspManager.Domain.Common;
using IspManager.Domain.Payments;

namespace IspManager.Tests.Domain.Payments;

public class PaymentTests
{
    private static readonly DateOnly Today = new(2027, 2, 10);
    private static readonly DateTime Now = new(2027, 2, 10, 2, 0, 0, DateTimeKind.Utc);

    private static decimal Amount(string text) => decimal.Parse(text, CultureInfo.InvariantCulture);

    private static Payment Pending(string reference = "REF 001") =>
        Payment.RecordNonCash(5, PaymentMethod.GCash, 1000m, Today, Today, reference);

    private static Payment Verified()
    {
        var payment = Pending();
        payment.Verify("OR-0000001", 2, Now);
        return payment;
    }

    // ---- Recording ----

    [Fact]
    public void Cash_is_verified_at_once_with_its_receipt_number()
    {
        var payment = Payment.RecordCash(5, 800m, Today, Today, "OR-0000001", 2, Now);

        Assert.Equal(PaymentMethod.Cash, payment.Method);
        Assert.Equal(PaymentStatus.Verified, payment.Status);
        Assert.Equal("OR-0000001", payment.ReceiptNumber);
        Assert.Equal(2, payment.VerifiedByUserId);
        Assert.Equal(Now, payment.VerifiedAtUtc);
        Assert.Null(payment.ReferenceNumber);
        Assert.Null(payment.ReferenceKey);
        Assert.Equal(800m, payment.UnallocatedAmount);
    }

    [Fact]
    public void A_non_cash_payment_starts_pending_without_a_receipt_or_credit()
    {
        var payment = Pending(" abc 123 ");

        Assert.Equal(PaymentStatus.Pending, payment.Status);
        Assert.Equal("abc 123", payment.ReferenceNumber);
        Assert.Equal("ABC123", payment.ReferenceKey);
        Assert.Null(payment.ReceiptNumber);
        Assert.Equal(0m, payment.UnallocatedAmount);
    }

    [Theory]
    [InlineData("abc123")]
    [InlineData("ABC 123")]
    [InlineData(" a B c 1 2 3 ")]
    public void References_ignore_spaces_and_letter_case(string reference) =>
        Assert.Equal("ABC123", Payment.ToReferenceKey(reference));

    [Fact]
    public void A_non_cash_payment_needs_a_reference()
    {
        var error = Assert.Throws<DomainException>(() => Pending("  "));

        Assert.Equal("Reference number is required.", error.Message);
    }

    [Fact]
    public void Cash_cannot_be_recorded_as_a_non_cash_payment()
    {
        var error = Assert.Throws<DomainException>(
            () => Payment.RecordNonCash(5, PaymentMethod.Cash, 100m, Today, Today, "X"));

        Assert.Equal("Record cash as a cash payment.", error.Message);
    }

    [Fact]
    public void A_payment_received_on_an_earlier_day_keeps_that_date()
    {
        var yesterday = Today.AddDays(-1);

        var payment = Payment.RecordNonCash(5, PaymentMethod.GCash, 100m, yesterday, Today, "X1");

        Assert.Equal(yesterday, payment.PaidOn);
    }

    [Theory]
    [InlineData(0, "100", 0, "Customer is required.")]
    [InlineData(5, "0", 0, "Amount must be between 0.01 and 1000000.00.")]
    [InlineData(5, "10.001", 0, "Amount can have at most 2 decimal places.")]
    [InlineData(5, "100", 1, "The payment date cannot be in the future.")]
    public void Bad_payment_details_are_refused(int customerId, string amount, int daysAfterToday, string expectedMessage)
    {
        var error = Assert.Throws<DomainException>(() => Payment.RecordNonCash(
            customerId, PaymentMethod.GCash, Amount(amount), Today.AddDays(daysAfterToday), Today, "X1"));

        Assert.Equal(expectedMessage, error.Message);
    }

    // ---- Verify, reject, void ----

    [Fact]
    public void Verifying_issues_the_receipt_and_turns_the_amount_into_credit()
    {
        var payment = Verified();

        Assert.Equal(PaymentStatus.Verified, payment.Status);
        Assert.Equal("OR-0000001", payment.ReceiptNumber);
        Assert.Equal(1000m, payment.UnallocatedAmount);
    }

    [Fact]
    public void A_payment_cannot_be_verified_twice()
    {
        var payment = Verified();

        var error = Assert.Throws<DomainException>(() => payment.Verify("OR-0000002", 2, Now));

        Assert.Equal("Only a pending payment can be verified.", error.Message);
        Assert.Equal("OR-0000001", payment.ReceiptNumber);
    }

    [Fact]
    public void A_pending_payment_can_be_rejected_with_a_reason()
    {
        var payment = Pending();

        payment.Reject(" Money not received ");

        Assert.Equal(PaymentStatus.Rejected, payment.Status);
        Assert.Equal("Money not received", payment.StatusReason);
        Assert.Null(payment.ReceiptNumber);
    }

    [Fact]
    public void Rejecting_needs_a_reason()
    {
        var payment = Pending();

        Assert.Throws<DomainException>(() => payment.Reject(" "));

        Assert.Equal(PaymentStatus.Pending, payment.Status);
    }

    [Fact]
    public void A_verified_payment_cannot_be_rejected()
    {
        var error = Assert.Throws<DomainException>(() => Verified().Reject("Wrong"));

        Assert.Equal("Only a pending payment can be rejected.", error.Message);
    }

    [Fact]
    public void A_pending_payment_cannot_be_voided()
    {
        var error = Assert.Throws<DomainException>(() => Pending().Void("Wrong", Now));

        Assert.Equal("Only a verified payment can be voided.", error.Message);
    }

    [Fact]
    public void Voiding_keeps_the_receipt_number_and_releases_everything()
    {
        var payment = Verified();
        payment.Allocate(new OpenInvoice(11, 5, Today, 800m), 800m);

        payment.Void("Encoded twice", Now);

        Assert.Equal(PaymentStatus.Voided, payment.Status);
        Assert.Equal("OR-0000001", payment.ReceiptNumber);
        Assert.Equal("Encoded twice", payment.StatusReason);
        Assert.Equal(Now, payment.VoidedAtUtc);
        Assert.Equal(0m, payment.AllocatedAmount);
        Assert.Equal(0m, payment.UnallocatedAmount);
        Assert.True(Assert.Single(payment.Allocations).IsReleased);
    }

    // ---- Allocations ----

    [Fact]
    public void Allocating_reduces_the_credit()
    {
        var payment = Verified();

        payment.Allocate(new OpenInvoice(11, 5, Today, 800m), 300m);

        Assert.Equal(300m, payment.AllocatedAmount);
        Assert.Equal(700m, payment.UnallocatedAmount);
        var allocation = Assert.Single(payment.Allocations);
        Assert.Equal(11, allocation.InvoiceId);
        Assert.Equal(300m, allocation.Amount);
        Assert.False(allocation.IsReleased);
    }

    [Fact]
    public void A_pending_payment_cannot_be_allocated()
    {
        var error = Assert.Throws<DomainException>(
            () => Pending().Allocate(new OpenInvoice(11, 5, Today, 800m), 100m));

        Assert.Equal("Only a verified payment can be applied to invoices.", error.Message);
    }

    [Theory]
    [InlineData(6, "800", "100", "The invoice belongs to a different customer.")]
    [InlineData(5, "2000", "1000.01", "The amount is more than what is left of this payment.")]
    [InlineData(5, "800", "800.01", "The amount is more than what is still owed on the invoice.")]
    [InlineData(5, "800", "0", "Allocated amount must be between 0.01 and 1000000.00.")]
    public void A_bad_allocation_is_refused(int invoiceCustomerId, string balance, string amount, string expectedMessage)
    {
        var payment = Verified();

        var error = Assert.Throws<DomainException>(() => payment.Allocate(
            new OpenInvoice(11, invoiceCustomerId, Today, Amount(balance)), Amount(amount)));

        Assert.Equal(expectedMessage, error.Message);
        Assert.Empty(payment.Allocations);
    }

    [Fact]
    public void Releasing_one_invoice_returns_only_that_money_to_credit()
    {
        var payment = Verified();
        payment.Allocate(new OpenInvoice(11, 5, Today, 600m), 600m);
        payment.Allocate(new OpenInvoice(12, 5, Today, 300m), 300m);

        payment.ReleaseAllocations(11, Now);

        Assert.Equal(300m, payment.AllocatedAmount);
        Assert.Equal(700m, payment.UnallocatedAmount);
        Assert.True(payment.Allocations[0].IsReleased);
        Assert.False(payment.Allocations[1].IsReleased);
    }

    [Fact]
    public void Allocation_pays_the_oldest_due_date_first()
    {
        var payment = Verified();

        PaymentAllocator.Allocate(payment,
        [
            new OpenInvoice(12, 5, Today, 800m),
            new OpenInvoice(11, 5, Today.AddDays(-31), 800m),
        ]);

        Assert.Equal(2, payment.Allocations.Count);
        Assert.Equal(11, payment.Allocations[0].InvoiceId);
        Assert.Equal(800m, payment.Allocations[0].Amount);
        Assert.Equal(12, payment.Allocations[1].InvoiceId);
        Assert.Equal(200m, payment.Allocations[1].Amount);
        Assert.Equal(0m, payment.UnallocatedAmount);
    }

    [Fact]
    public void Invoices_due_the_same_day_are_paid_in_the_order_they_were_created()
    {
        var payment = Verified();

        PaymentAllocator.Allocate(payment,
            [new OpenInvoice(12, 5, Today, 800m), new OpenInvoice(11, 5, Today, 800m)]);

        Assert.Equal(11, payment.Allocations[0].InvoiceId);
    }

    [Fact]
    public void Money_left_over_stays_as_credit_and_paid_invoices_are_skipped()
    {
        var payment = Verified();

        PaymentAllocator.Allocate(payment,
            [new OpenInvoice(11, 5, Today, 0m), new OpenInvoice(12, 5, Today, 800m)]);

        Assert.Equal(12, Assert.Single(payment.Allocations).InvoiceId);
        Assert.Equal(200m, payment.UnallocatedAmount);
    }

    // ---- Proof of payment ----

    [Fact]
    public void A_relative_image_path_can_be_attached()
    {
        var payment = Pending();

        payment.AttachProof(@"payments\2027\ref001.jpg");

        Assert.Equal(@"payments\2027\ref001.jpg", payment.ProofImagePath);
    }

    [Theory]
    [InlineData(@"C:\Users\ana\proof.jpg")]
    [InlineData(@"\\server\share\proof.jpg")]
    [InlineData("/etc/proof.jpg")]
    [InlineData(@"payments\..\..\proof.jpg")]
    public void A_path_outside_the_image_folder_is_refused(string path)
    {
        var payment = Pending();

        var error = Assert.Throws<DomainException>(() => payment.AttachProof(path));

        Assert.Equal("The image path must be inside the image folder.", error.Message);
        Assert.Null(payment.ProofImagePath);
    }

    [Fact]
    public void A_rejected_payment_cannot_get_a_new_image()
    {
        var payment = Pending();
        payment.Reject("Fake screenshot");

        Assert.Throws<DomainException>(() => payment.AttachProof("proof.jpg"));
    }
}