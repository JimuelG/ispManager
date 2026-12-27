using IspManager.Domain.Common;
using IspManager.Domain.Network;

namespace IspManager.Tests.Domain.Network;

public class RouterCommandTests
{
    private static readonly DateTime Now = new(2027, 3, 1, 1, 0, 0, DateTimeKind.Utc);

    private static RouterCommand Queued() => RouterCommand.Queue(5, RouterCommandType.Disconnect);

    private static RouterCommand CommandIn(RouterCommandStatus status)
    {
        var command = Queued();

        switch (status)
        {
            case RouterCommandStatus.Done:
                command.MarkDone(Now);
                break;
            case RouterCommandStatus.Failed:
                command.MarkFailed("Router unreachable", Now);
                break;
            case RouterCommandStatus.Cancelled:
                command.Cancel(Now);
                break;
        }

        return command;
    }

    [Fact]
    public void A_new_command_is_queued()
    {
        var command = Queued();

        Assert.Equal(5, command.CustomerId);
        Assert.Equal(RouterCommandType.Disconnect, command.Type);
        Assert.Equal(RouterCommandStatus.Queued, command.Status);
        Assert.Null(command.ProcessedAtUtc);
        Assert.Null(command.Error);
    }

    [Fact]
    public void A_command_needs_a_customer()
    {
        var error = Assert.Throws<DomainException>(() => RouterCommand.Queue(0, RouterCommandType.Reconnect));

        Assert.Equal("Customer is required.", error.Message);
    }

    [Theory]
    [InlineData(RouterCommandStatus.Done)]
    [InlineData(RouterCommandStatus.Failed)]
    [InlineData(RouterCommandStatus.Cancelled)]
    public void A_queued_command_can_be_finished_once(RouterCommandStatus status)
    {
        var command = CommandIn(status);

        var error = Assert.Throws<DomainException>(() => command.MarkDone(Now));

        Assert.Equal("This router command has already been processed.", error.Message);
        Assert.Equal(status, command.Status);
        Assert.Equal(Now, command.ProcessedAtUtc);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void A_failure_without_a_message_is_still_recorded(string? message)
    {
        var command = Queued();

        command.MarkFailed(message, Now);

        Assert.Equal(RouterCommandStatus.Failed, command.Status);
        Assert.Equal("Unknown error", command.Error);
    }

    [Fact]
    public void A_very_long_error_is_shortened()
    {
        var command = Queued();

        command.MarkFailed(new string('x', 600), Now);

        Assert.Equal(new string('x', 500), command.Error);
    }

    [Fact]
    public void Retrying_queues_a_new_command_and_keeps_the_failed_one()
    {
        var failed = CommandIn(RouterCommandStatus.Failed);

        var retry = failed.CreateRetry();

        Assert.Equal(RouterCommandStatus.Queued, retry.Status);
        Assert.Equal(failed.CustomerId, retry.CustomerId);
        Assert.Equal(failed.Type, retry.Type);
        Assert.Equal(RouterCommandStatus.Failed, failed.Status);
        Assert.Equal("Router unreachable", failed.Error);
    }

    [Theory]
    [InlineData(RouterCommandStatus.Queued)]
    [InlineData(RouterCommandStatus.Done)]
    [InlineData(RouterCommandStatus.Cancelled)]
    public void Only_a_failed_command_can_be_retried(RouterCommandStatus status)
    {
        var error = Assert.Throws<DomainException>(() => CommandIn(status).CreateRetry());

        Assert.Equal("Only a failed command can be retried.", error.Message);
    }
}