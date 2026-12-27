using IspManager.Domain.Common;
using IspManager.Domain.Network;

namespace IspManager.Tests.Domain.Network;

public class ConnectivityTests
{
    private static readonly DateTime Now = new(2027, 3, 1, 1, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void A_customer_never_checked_is_Unknown()
    {
        var state = ConnectivityState.For(5);

        Assert.Equal(ConnectivityStatus.Unknown, state.StatusAt(Now, 10));
        Assert.Null(state.LastSeenAtUtc);
    }

    [Fact]
    public void The_first_reading_creates_an_event()
    {
        var state = ConnectivityState.For(5);

        var change = state.Record(isOnline: true, Now);

        Assert.NotNull(change);
        Assert.Equal(5, change!.CustomerId);
        Assert.Equal(ConnectivityStatus.Online, change.Status);
        Assert.Equal(Now, change.OccurredAtUtc);
        Assert.Equal(Now, state.LastSeenAtUtc);
    }

    [Fact]
    public void The_same_reading_again_updates_the_times_without_an_event()
    {
        var state = ConnectivityState.For(5);
        state.Record(isOnline: true, Now);
        var later = Now.AddMinutes(5);

        var change = state.Record(isOnline: true, later);

        Assert.Null(change);
        Assert.Equal(later, state.LastCheckedAtUtc);
        Assert.Equal(later, state.LastSeenAtUtc);
    }

    [Fact]
    public void Going_offline_creates_an_event_and_keeps_the_last_seen_time()
    {
        var state = ConnectivityState.For(5);
        state.Record(isOnline: true, Now);

        var change = state.Record(isOnline: false, Now.AddMinutes(5));

        Assert.NotNull(change);
        Assert.Equal(ConnectivityStatus.Offline, change!.Status);
        Assert.Equal(ConnectivityStatus.Offline, state.Status);
        Assert.Equal(Now, state.LastSeenAtUtc);
    }

    [Theory]
    [InlineData(0, ConnectivityStatus.Online)]
    [InlineData(10, ConnectivityStatus.Online)]
    [InlineData(11, ConnectivityStatus.Unknown)]
    public void A_reading_older_than_the_limit_shows_as_Unknown(int minutesLater, ConnectivityStatus expected)
    {
        var state = ConnectivityState.For(5);
        state.Record(isOnline: true, Now);

        Assert.Equal(expected, state.StatusAt(Now.AddMinutes(minutesLater), 10));
    }

    [Fact]
    public void Connectivity_needs_a_customer()
    {
        Assert.Throws<DomainException>(() => ConnectivityState.For(0));
    }
}