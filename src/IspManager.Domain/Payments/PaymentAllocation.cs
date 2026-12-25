using IspManager.Domain.Common;

namespace IspManager.Domain.Payments;
public class PaymentAllocation : AuditableEntity
{
    private PaymentAllocation()
    {

    }

    public int PaymentId { get; private set; }
    public int InvoiceId { get; private set; }
    public decimal Amount { get; private set; }
    public DateTime? ReleasedAtUtc { get; private set; }
    public bool IsReleased => ReleasedAtUtc is not null;
    
    internal static PaymentAllocation Create(int invoiceId, decimal amount) => new()
    {
        InvoiceId = invoiceId,
        Amount = amount,
    };

    internal void Release(DateTime utcNow) => ReleasedAtUtc = utcNow;
}