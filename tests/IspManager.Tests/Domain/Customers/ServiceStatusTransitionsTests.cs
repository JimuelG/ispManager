using IspManager.Domain.Common;
using IspManager.Domain.Customers;
using static IspManager.Domain.Customers.ServiceStatus;

namespace IspManager.Tests.Domain.Customers;

public class ServiceStatusTransitionsTests
{
    // The table from the project brief, restated independently of the production code.
    private static readonly (ServiceStatus From, ServiceStatus To)[] Documented =
    [
        (PendingInstallation, Active), (PendingInstallation, Terminated),
        (Active, Suspended), (Active, Disconnected), (Active, Terminated),
        (Suspended, Active), (Suspended, Disconnected), (Suspended, Terminated),
        (Disconnected, Active), (Disconnected, Terminated),
    ];

    [Fact]
    public void Exactly_the_documented_transitions_are_allowed()
    {
        foreach (var from in Enum.GetValues<ServiceStatus>())
        {
            foreach (var to in Enum.GetValues<ServiceStatus>())
            {
                var expected = Documented.Contains((from, to));

                Assert.True(
                    expected == ServiceStatusTransitions.IsAllowed(from, to),
                    $"{from} -> {to} should be {(expected ? "allowed" : "refused")}.");
            }
        }
    }

    [Fact]
    public void A_refused_transition_throws_a_staff_friendly_message()
    {
        var error = Assert.Throws<DomainException>(
            () => ServiceStatusTransitions.EnsureAllowed(Terminated, Active));

        Assert.Equal("A customer's service status cannot change from Terminated to Active.", error.Message);
    }

    [Fact]
    public void An_allowed_transition_does_not_throw()
    {
        ServiceStatusTransitions.EnsureAllowed(PendingInstallation, Active);
    }
}