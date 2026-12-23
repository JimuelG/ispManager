using IspManager.Domain.Common;

namespace IspManager.Domain.Customers;

public class CustomerHistoryEntry : AppendOnlyEntity<int>
{
    private CustomerHistoryEntry()
    {
    }

    public int CustomerId { get; private set; }

    public int Sequence { get; private set; }
    public DateOnly EffectiveOn { get; private set; }
    public ServiceStatus Status { get; private set; }
    public int PlanId { get; private set; }
    public string? Reason { get; private set; }

    internal static CustomerHistoryEntry Create(
        int sequence,
        DateOnly effectiveOn,
        ServiceStatus status,
        int planId,
        string? reason) => new()
        {
            Sequence = sequence,
            EffectiveOn = effectiveOn,
            Status = status,
            PlanId = planId,
            Reason = reason,
        };
}