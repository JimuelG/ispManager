using IspManager.Domain.Common;

namespace IspManager.Domain.Customers;

public static class  ServiceStatusTransitions
{
    private static readonly Dictionary<ServiceStatus, ServiceStatus[]> Allowed = new()
    {
        [ServiceStatus.PendingInstallation] = [ServiceStatus.Active, ServiceStatus.Terminated],
        [ServiceStatus.Active] = [ServiceStatus.Suspended, ServiceStatus.Disconnected, ServiceStatus.Terminated],
        [ServiceStatus.Suspended] = [ServiceStatus.Active, ServiceStatus.Disconnected, ServiceStatus.Terminated],
        [ServiceStatus.Disconnected] = [ServiceStatus.Active, ServiceStatus.Terminated],
        [ServiceStatus.Terminated] = [],
    };

    public static bool IsAllowed(ServiceStatus from, ServiceStatus to) =>
        Allowed.TryGetValue(from, out var targets) && targets.Contains(to);

    public static void EnsureAllowed(ServiceStatus from, ServiceStatus to)
    {
        if (!IsAllowed(from, to))
        {
            throw new DomainException($"A customer's service status cannot change from {DisplayName(from)} to {DisplayName(to)}.");
        }
    }

    private static string DisplayName(ServiceStatus status) =>
        status switch
        {
            ServiceStatus.PendingInstallation => "Pending Installation",
            _ => status.ToString()
        };
}