namespace IspManager.Domain.Billing;

public enum BillingStatus
{
    Paid = 0,
    Due =1,
    Partial = 2,
    Overdue = 3,
}