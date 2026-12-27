using IspManager.Domain.Common;

namespace IspManager.Domain.Network;
public class RouterCommand : AuditableEntity, IAggregateRoot
{
    public const int ErrorMaxLength = 500;

    private RouterCommand()
    {

    }

    public int CustomerId { get; private set; }
    public RouterCommandType Type { get; private set; }
    public RouterCommandStatus Status { get; private set; }
    public DateTime? ProcessedAtUtc { get; private set; }
    public string? Error { get; private set; }

    public static RouterCommand Queue(int customerId, RouterCommandType type)
    {
        if (!Enum.IsDefined(type))
        {
            throw new DomainException("Unknown router command.");
        }

        return new RouterCommand
        {
            CustomerId = customerId > 0 ? customerId : throw new DomainException("Customer is required."),
            Type = type,
            Status = RouterCommandStatus.Queued
        };
    }

    public void MarkDone(DateTime utcNow) => Finish(RouterCommandStatus.Done, utcNow);

    public void MarkFailed(string? error, DateTime utcNow)
    {
        Finish(RouterCommandStatus.Failed, utcNow);

        var text = string.IsNullOrWhiteSpace(error) ? "Unknown error" : error.Trim();
        Error = text.Length > ErrorMaxLength ? text[..ErrorMaxLength] : text;
    }

    public void Cancel(DateTime utcNow) => Finish(RouterCommandStatus.Cancelled, utcNow);

    public RouterCommand CreateRetry()
    {
        if (Status != RouterCommandStatus.Failed)
        {
            throw new DomainException("Only a failed command can be retried.");
        }

        return Queue(CustomerId, Type);
    }

    private void Finish(RouterCommandStatus status, DateTime utcNow)
    {
        if (Status != RouterCommandStatus.Queued)
        {
            throw new DomainException("This router command has already been processed.");
        }

        Status = status;
        ProcessedAtUtc = utcNow;
    }
}