using IspManager.Domain.Common;

namespace IspManager.Domain.Payments;

public class Payment : AuditableEntity, IAggregateRoot
{
    public const int ReferenceMaxLength = 50;
    public const int ReceiptNumberMaxLength = 30;
    public const int ReasonMaxLength = 200;
    public const int ProofPathMaxLength = 260;
    public const decimal MaxAmount = 1_000_000m;

    private readonly List<PaymentAllocation> _allocations = [];

    private Payment()
    {

    }

    public int CustomerId { get; private set; }
    public PaymentMethod Method { get; private set; }
    public decimal Amount { get; private set; }
    public DateOnly PaidOn { get; private set; }
    public string? ReferenceNumber { get; private set; }
    public string? ReferenceKey { get; private set; }
    public PaymentStatus Status { get; private set; }
    public string? ReceiptNumber { get; private set; }
    public DateTime? VerifiedAtUtc { get; private set; }
    public int? VerifiedByUserId { get; private set; }
    public DateTime? VoidedAtUtc { get; private set; }
    public string? StatusReason { get; private set; }
    public string? ProofImagePath { get; private set; }
    public decimal AllocatedAmount { get; private set; }
    public decimal UnallocatedAmount => Status == PaymentStatus.Verified ? Amount - AllocatedAmount : 0m;
    public IReadOnlyList<PaymentAllocation> Allocations => _allocations.AsReadOnly();

    public static Payment RecordCash(
        int customerId,
        decimal amount,
        DateOnly paidOn,
        DateOnly today,
        string receiptNumber,
        int userId,
        DateTime utcNow)
    {
        var payment = CreatePending(customerId, PaymentMethod.Cash, amount, paidOn, today);
        payment.Verify(receiptNumber, userId, utcNow);

        return payment;
    }

    public static Payment RecordNonCash(
        int customerId,
        PaymentMethod method,
        decimal amount,
        DateOnly paidOn,
        DateOnly today,
        string referenceNumber)
    {
        if (method.IsVerifiedWhenRecorded())
        {
            throw new DomainException("Record cash as a cash payment.");
        }

        var reference = Guard.NotBlank(referenceNumber, "Reference number", ReferenceMaxLength);

        var payment = CreatePending(customerId, method, amount, paidOn, today);
        payment.ReferenceNumber = reference;
        payment.ReferenceKey = ToReferenceKey(reference);

        return payment;
    }

    public static string ToReferenceKey(string referenceNumber) =>
        string.Concat(referenceNumber.Where(c => !char.IsWhiteSpace(c))).ToUpperInvariant();

    public void Verify(string receiptNumber, int userId, DateTime utcNow)
    {
        if (Status != PaymentStatus.Pending)
        {
            throw new DomainException("Only a pending payment can be verified.");
        }

        var number = Guard.NotBlank(receiptNumber, "Receipt number", ReceiptNumberMaxLength);
        var verifier = userId > 0 ? userId : throw new DomainException("User is required.");

        Status = PaymentStatus.Verified;
        ReceiptNumber = number;
        VerifiedByUserId = verifier;
        VerifiedAtUtc = utcNow;
    }

    public void Reject(string reason)
    {
        if (Status != PaymentStatus.Pending)
        {
            throw new DomainException("Only a pending payment can be rejected.");
        }

        StatusReason = Guard.NotBlank(reason, "Reason", ReasonMaxLength);
        Status = PaymentStatus.Rejected;
    }

    public void Void(string reason, DateTime utcNow)
    {
        if (Status != PaymentStatus.Verified)
        {
            throw new DomainException("Only a verified payment can be voided.");
        }

        var cleanReason = Guard.NotBlank(reason, "Reason", ReasonMaxLength);
        EnsureAllocationsLoaded();

        foreach (var allocation in _allocations.Where(a => !a.IsReleased))
        {
            allocation.Release(utcNow);
        }

        AllocatedAmount = 0m;
        Status = PaymentStatus.Voided;
        StatusReason = cleanReason;
        VoidedAtUtc = utcNow;
    }

    public void Allocate(OpenInvoice invoice, decimal amount)
    {
        if (Status != PaymentStatus.Verified)
        {
            throw new DomainException("Only a verified payment can be applied to invoices.");
        }

        if (invoice.CustomerId != CustomerId)
        {
            throw new DomainException("The invoice belongs to a different customer.");
        }

        if (invoice.InvoiceId <= 0)
        {
            throw new DomainException("Invoice is required.");
        }

        var value = Guard.Money(amount, 0.01m, MaxAmount, "Allocated amount");

        if (value > UnallocatedAmount)
        {
            throw new DomainException("The amount is more than what is left of this payment.");
        }

        if (value > invoice.Balance)
        {
            throw new DomainException("The amount is more than what is still owed on the invoice.");
        }

        _allocations.Add(PaymentAllocation.Create(invoice.InvoiceId, value));
        AllocatedAmount += value;
    }

    public void ReleaseAllocations(int invoiceId, DateTime utcNow)
    {
        EnsureAllocationsLoaded();

        foreach (var allocation in _allocations.Where(a => a.InvoiceId == invoiceId && !a.IsReleased))
        {
            allocation.Release(utcNow);
            AllocatedAmount -= allocation.Amount;
        }
    }

    public void AttachProof(string relativePath)
    {
        if (Status is PaymentStatus.Rejected or PaymentStatus.Voided)
        {
            throw new DomainException("A rejected or voided payment can no longer be changed.");
        }

        var path = Guard.NotBlank(relativePath, "Image path", ProofPathMaxLength);

        if (path.Contains(':') || path[0] is '\\' or '/' || path.Split('\\', '/').Contains(".."))
        {
            throw new DomainException("The image path must be inside the image folder.");
        }

        ProofImagePath = path;
    }

    private static Payment CreatePending(
        int customerId,
        PaymentMethod method,
        decimal amount,
        DateOnly paidOn,
        DateOnly today)
    {
        if (!Enum.IsDefined(method))
        {
            throw new DomainException("Unknown payment method.");
        }

        if (paidOn == default)
        {
            throw new DomainException("Payment date is required.");
        }

        if (paidOn > today)
        {
            throw new DomainException("The payment date cannot be in the future.");
        }

        return new Payment
        {
            CustomerId = customerId > 0 ? customerId : throw new DomainException("Customer is required."),
            Method = method,
            Amount = Guard.Money(amount, 0.01m, MaxAmount, "Amount"),
            PaidOn = paidOn,
            Status = PaymentStatus.Pending,
        };
    }

    private void EnsureAllocationsLoaded()
    {
        if (_allocations.Where(a => !a.IsReleased).Sum(a => a.Amount) != AllocatedAmount)
        {
            throw new InvalidOperationException("The payment's allocations have not been loaded.");
        }
    }
}