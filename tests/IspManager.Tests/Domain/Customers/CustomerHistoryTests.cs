using IspManager.Domain.Common;
using IspManager.Domain.Customers;
using IspManager.Domain.Network;
using static IspManager.Domain.Customers.ServiceStatus;

namespace IspManager.Tests.Domain.Customers;

public class CustomerHistoryTests
{
    private static readonly DateOnly Registered = new(2026, 12, 1);
    private static readonly DateOnly Activated = new(2026, 12, 10);
    private static readonly DateOnly Changed = new(2026, 12, 11);
    private static readonly DateOnly Later = new(2026, 12, 20);

    private static readonly Address SampleAddress =
        Address.Create("Purok 3", "Poblacion", "Tarlac City", "Tarlac");

    private static readonly NetworkIdentity SampleNetwork =
        NetworkIdentity.Pppoe("juan", "enc-pw");

    private static Customer NewCustomer(int planId = 1) =>
        Customer.Register(
            "ACC-000001", "Juan Dela Cruz", "09171234567", null, null, SampleAddress, planId, 1, SampleNetwork,
            Registered);

    // Builds a customer in the wanted status using only legal changes, always on plan 1.
    // Pending: since Dec 1. Active: since Dec 10. Suspended, Disconnected and Terminated: since Dec 11.
    private static Customer CustomerIn(ServiceStatus status)
    {
        var customer = NewCustomer();

        if (status == PendingInstallation)
        {
            return customer;
        }

        customer.Activate(Activated);

        switch (status)
        {
            case Suspended:
                customer.Suspend(Changed);
                break;
            case Disconnected:
                customer.Disconnect(Changed, "Customer request");
                break;
            case Terminated:
                customer.Terminate(Changed, Changed, "Moved abroad");
                break;
        }

        return customer;
    }

    // ---- Rows written by status changes ----

    [Fact]
    public void Registration_records_the_first_history_row()
    {
        var customer = NewCustomer(planId: 3);

        var row = Assert.Single(customer.History);

        Assert.Equal(1, row.Sequence);
        Assert.Equal(Registered, row.EffectiveOn);
        Assert.Equal(PendingInstallation, row.Status);
        Assert.Equal(3, row.PlanId);
        Assert.Null(row.Reason);
    }

    [Fact]
    public void Activation_adds_a_row_with_the_new_status_and_the_same_plan()
    {
        var customer = NewCustomer();

        customer.Activate(Activated);

        Assert.Equal(2, customer.History.Count);
        var row = customer.History.Last();
        Assert.Equal(2, row.Sequence);
        Assert.Equal(Activated, row.EffectiveOn);
        Assert.Equal(Active, row.Status);
        Assert.Equal(1, row.PlanId);
        Assert.Null(row.Reason);
    }

    [Fact]
    public void A_disconnection_row_stores_the_reason()
    {
        var customer = CustomerIn(Active);

        customer.Disconnect(Later, " Customer request ");

        var row = customer.History.Last();
        Assert.Equal(Disconnected, row.Status);
        Assert.Equal(Later, row.EffectiveOn);
        Assert.Equal("Customer request", row.Reason);
    }

    [Fact]
    public void A_termination_row_stores_the_reason()
    {
        var customer = CustomerIn(Active);

        customer.Terminate(Later, Later, "Moved abroad");

        var row = customer.History.Last();
        Assert.Equal(Terminated, row.Status);
        Assert.Equal("Moved abroad", row.Reason);
    }

    [Fact]
    public void A_reactivation_row_has_no_reason()
    {
        var customer = CustomerIn(Active);
        customer.Disconnect(Later, "Customer request");

        customer.Activate(new DateOnly(2026, 12, 25));

        var row = customer.History.Last();
        Assert.Equal(Active, row.Status);
        Assert.Null(row.Reason);
    }

    [Fact]
    public void A_refused_status_change_adds_no_history_row()
    {
        var customer = NewCustomer();

        // Pending to Suspended is not an allowed transition.
        Assert.Throws<DomainException>(() => customer.Suspend(Later));

        // Activation before the registration day would run the timeline backwards.
        Assert.Throws<DomainException>(() => customer.Activate(new DateOnly(2026, 11, 30)));

        Assert.Single(customer.History);
    }

    // ---- Plan changes ----

    [Fact]
    public void ChangePlan_adds_a_row_with_the_new_plan_and_the_current_status()
    {
        var customer = CustomerIn(Active);

        customer.ChangePlan(2, new DateOnly(2026, 12, 15));

        Assert.Equal(2, customer.PlanId);
        Assert.Equal(3, customer.History.Count);
        var row = customer.History.Last();
        Assert.Equal(3, row.Sequence);
        Assert.Equal(new DateOnly(2026, 12, 15), row.EffectiveOn);
        Assert.Equal(Active, row.Status);
        Assert.Equal(2, row.PlanId);
        Assert.Null(row.Reason);
    }

    [Fact]
    public void A_plan_change_does_not_touch_the_status_the_activation_date_or_the_billing_day()
    {
        var customer = CustomerIn(Active);

        customer.ChangePlan(2, new DateOnly(2026, 12, 15));

        Assert.Equal(Active, customer.Status);
        Assert.Equal(Activated, customer.StatusChangedOn);
        Assert.Equal(Activated, customer.ActivatedOn);
        Assert.Equal(10, customer.BillingDay);
    }

    [Theory]
    [InlineData(PendingInstallation)]
    [InlineData(Active)]
    [InlineData(Suspended)]
    [InlineData(Disconnected)]
    public void A_plan_change_keeps_the_current_status_in_the_new_row(ServiceStatus start)
    {
        var customer = CustomerIn(start);

        customer.ChangePlan(2, Later);

        var row = customer.History.Last();
        Assert.Equal(start, row.Status);
        Assert.Equal(2, row.PlanId);
        Assert.Equal(start, customer.Status);
    }

    [Fact]
    public void The_plan_of_a_terminated_customer_cannot_be_changed()
    {
        var customer = CustomerIn(Terminated);
        var rows = customer.History.Count;

        var error = Assert.Throws<DomainException>(() => customer.ChangePlan(2, Later));

        Assert.Equal("The plan of a terminated customer cannot be changed.", error.Message);
        Assert.Equal(1, customer.PlanId);
        Assert.Equal(rows, customer.History.Count);
    }

    [Fact]
    public void Changing_to_the_plan_the_customer_already_has_is_refused()
    {
        var customer = CustomerIn(Active);
        var rows = customer.History.Count;

        var error = Assert.Throws<DomainException>(() => customer.ChangePlan(1, Later));

        Assert.Equal("The customer is already on this plan.", error.Message);
        Assert.Equal(rows, customer.History.Count);
    }

    [Fact]
    public void ChangePlan_requires_a_plan()
    {
        var customer = CustomerIn(Active);

        var error = Assert.Throws<DomainException>(() => customer.ChangePlan(0, Later));

        Assert.Equal("Plan is required.", error.Message);
        Assert.Equal(1, customer.PlanId);
    }

    // ---- The timeline never runs backwards ----

    [Fact]
    public void A_plan_change_cannot_be_dated_before_the_latest_change()
    {
        var customer = CustomerIn(Active);
        var rows = customer.History.Count;

        var error = Assert.Throws<DomainException>(() => customer.ChangePlan(2, new DateOnly(2026, 12, 9)));

        Assert.Equal(
            "The change cannot be dated before 10 Dec 2026, the date of the customer's latest change.",
            error.Message);
        Assert.Equal(1, customer.PlanId);
        Assert.Equal(rows, customer.History.Count);
    }

    [Fact]
    public void A_status_change_cannot_be_dated_before_a_later_plan_change()
    {
        var customer = CustomerIn(Active);
        customer.ChangePlan(2, new DateOnly(2026, 12, 15));

        // Dec 12 is after the Dec 10 activation, but before the Dec 15 plan change.
        var error = Assert.Throws<DomainException>(() => customer.Suspend(new DateOnly(2026, 12, 12)));

        Assert.Equal(
            "The change cannot be dated before 15 Dec 2026, the date of the customer's latest change.",
            error.Message);
        Assert.Equal(Active, customer.Status);
        Assert.Equal(3, customer.History.Count);
    }

    [Fact]
    public void A_plan_change_can_be_dated_the_same_day_as_the_latest_change()
    {
        var customer = CustomerIn(Active);

        customer.ChangePlan(2, Activated);

        Assert.Equal(2, customer.PlanId);
        Assert.Equal(Activated, customer.History.Last().EffectiveOn);
    }

    [Fact]
    public void Sequences_are_consecutive_and_dates_never_decrease()
    {
        var customer = CustomerIn(Active);
        customer.ChangePlan(2, new DateOnly(2026, 12, 15));
        customer.Suspend(Later);

        var sequences = customer.History.Select(entry => entry.Sequence).ToArray();
        var dates = customer.History.Select(entry => entry.EffectiveOn).ToArray();

        Assert.Equal(new[] { 1, 2, 3, 4 }, sequences);
        Assert.Equal(dates.OrderBy(date => date).ToArray(), dates);
    }

    // ---- Which plan and status applied on a day ----

    [Fact]
    public void StateOn_is_empty_before_the_customer_registered()
    {
        var customer = NewCustomer();

        Assert.Null(customer.StateOn(new DateOnly(2026, 11, 30)));
    }

    [Fact]
    public void StateOn_the_registration_day_is_the_pending_row()
    {
        var customer = NewCustomer();

        var state = customer.StateOn(Registered);

        Assert.NotNull(state);
        Assert.Equal(PendingInstallation, state!.Status);
        Assert.Equal(1, state.PlanId);
    }

    [Theory]
    [InlineData(5, PendingInstallation, 1)]
    [InlineData(10, Active, 1)]
    [InlineData(14, Active, 1)]
    [InlineData(15, Active, 2)]
    [InlineData(19, Active, 2)]
    [InlineData(20, Suspended, 2)]
    [InlineData(31, Suspended, 2)]
    public void StateOn_returns_the_last_change_made_on_or_before_the_day(int day, ServiceStatus status, int planId)
    {
        var customer = NewCustomer();                          // Dec 1: Pending, plan 1
        customer.Activate(Activated);                          // Dec 10: Active, plan 1
        customer.ChangePlan(2, new DateOnly(2026, 12, 15));    // Dec 15: Active, plan 2
        customer.Suspend(Later);                               // Dec 20: Suspended, plan 2

        var state = customer.StateOn(new DateOnly(2026, 12, day));

        Assert.NotNull(state);
        Assert.Equal(status, state!.Status);
        Assert.Equal(planId, state.PlanId);
    }

    [Fact]
    public void When_several_changes_happen_on_the_same_day_the_last_one_counts()
    {
        var customer = CustomerIn(Active);
        customer.Suspend(Later);
        customer.Activate(Later);

        var state = customer.StateOn(Later);

        Assert.Equal(4, customer.History.Count);
        Assert.NotNull(state);
        Assert.Equal(Active, state!.Status);
        Assert.Equal(Active, customer.Status);
        Assert.Equal(Activated, customer.ActivatedOn);
    }
}