using IspManager.Domain.Common;

namespace IspManager.Domain.Network;

public class ConnectivityEvent : AppendOnlyEntity<long>, IAggregateRoot
{
    private ConnectivityEvent()
    {

    }

    public int CustomerId { get; private set; }
    public ConnectivityStatus Status { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }

    internal static ConnectivityEvent Create(int customerId, ConnectivityStatus status, DateTime occurredAtUtc) => new()
    {
        CustomerId = customerId,
        Status = status,
        OccurredAtUtc = occurredAtUtc,
    };
}