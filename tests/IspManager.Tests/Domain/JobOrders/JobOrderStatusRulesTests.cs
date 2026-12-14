using IspManager.Domain.JobOrders;

namespace IspManager.Tests.Domain.JobOrders;

public class JobOrderStatusRulesTests
{
    [Theory]
    [InlineData(JobOrderStatus.Assigned, true)]
    [InlineData(JobOrderStatus.InProgress, true)]
    [InlineData(JobOrderStatus.Open, false)]
    [InlineData(JobOrderStatus.Completed, false)]
    [InlineData(JobOrderStatus.Cancelled, false)]
    public void Only_assigned_or_in_progress_jobs_grant_access_to_customer_data(JobOrderStatus status, bool expected) =>
        Assert.Equal(expected, status.GrantsCustomerDataAccess());
}