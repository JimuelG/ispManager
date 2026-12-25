namespace IspManager.Domain.Payments;

public sealed record OpenInvoice(
    int InvoiceId,
    int CustomerId,
    DateOnly DueDate,
    decimal Balance);

public static class PaymentAllocator
{
    public static void Allocate(Payment payment, IEnumerable<OpenInvoice> openInvoices)
    {
        var oldestFirst = openInvoices
            .Where(invoice => invoice.Balance > 0m)
            .OrderBy(invoice => invoice.DueDate)
            .ThenBy(invoice => invoice.InvoiceId);

        foreach (var invoice in oldestFirst)
        {
            if (payment.UnallocatedAmount <= 0m)
            {
                break;
            }

            payment.Allocate(invoice, Math.Min(invoice.Balance, payment.UnallocatedAmount));
        }
    }
}