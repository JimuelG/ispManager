using IspManager.Domain.Common;
using System.Net.NetworkInformation;

namespace IspManager.Domain.Network;

public class ConnectivityState : BaseEntity, IAggregateRoot
{
    private ConnectivityState()
    {

    }

    public int CustomerId { get; private set; }
    public ConnectivityStatus Status { get; private set; }
    public DateTime? LastCheckedAtUtc { get; private set; }
    public DateTime? LastSeenAtUtc { get; private set; }

    public static ConnectivityState For(int customerId) => new()
    {
        CustomerId = customerId > 0 ? customerId : throw new DomainException("Customer is required."),
        Status = ConnectivityStatus.Unknown,
    };

    public ConnectivityEvent? Record(bool isOnline, DateTime utcNow)
    {
        var reading = isOnline ? ConnectivityStatus.Online : ConnectivityStatus.Offline;
        var changed = reading != Status;

        Status = reading;
        LastCheckedAtUtc = utcNow;

        if (isOnline)
        {
            LastSeenAtUtc = utcNow;
        }

        return changed ? ConnectivityEvent.Create(CustomerId, reading, utcNow) : null;
    }

    public ConnectivityStatus StatusAt(DateTime utcNow, int staleMinutes) =>
        LastCheckedAtUtc is { } checkedAt && utcNow - checkedAt <= TimeSpan.FromMinutes(staleMinutes)
            ? Status
            : ConnectivityStatus.Unknown;

}