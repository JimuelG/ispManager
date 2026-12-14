namespace IspManager.Domain.JobOrders;
public static class JobOrderStatusRules
{
    public static bool GrantsCustomerDataAccess(this JobOrderStatus status) =>
        status is JobOrderStatus.Assigned or JobOrderStatus.InProgress;
}