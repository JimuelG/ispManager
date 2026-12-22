using IspManager.Domain.Common;
using IspManager.Domain.Customers;
using IspManager.Domain.Network;
using static IspManager.Domain.Customers.ServiceStatus;

namespace IspManager.Tests.Domain.Customers;

public class CustomerTests
{
    private static readonly DateOnly Registered = new(2026, 12, 1);
    private static readonly DateOnly Activated = new(2026, 12, 10);
    private static readonly DateOnly Changed = new(2026, 12, 11);
    private static readonly DateOnly Later = new(2026, 12, 20);

    private static readonly Address SampleAddress =
        Address.Create("Purok 3", "Poblacion", "Tarlac City", "Tarlac");

    private static readonly NetworkIdentity SampleNetwork =
        NetworkIdentity.Pppoe("juan", "enc-pw");

    private static Customer NewCustomer(
        string accountNumber = "ACC-000001",
        string fullName = "Juan Dela Cruz",
        string mobile = "0917 123 4567",
        int planId = 1,
        int serviceAreaId = 1,
        DateOnly? registeredOn = null) =>
        Customer.Register(
            accountNumber, fullName, mobile, null, null, SampleAddress, planId, serviceAreaId, SampleNetwork,
            registeredOn ?? Registered);

    // Builds a customer in the wanted status using only legal changes.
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

    // ---- Registration ----

    [Fact]
    public void Register_stores_normalized_details_and_starts_pending()
    {
        var customer = Customer.Register(
            " ACC-000001 ", "  Juan Dela Cruz ", "+63 917 123 4567", "0918-765-4321", " juan@example.com ",
            SampleAddress, 3, 2, SampleNetwork, Registered);

        Assert.Equal("ACC-000001", customer.AccountNumber);
        Assert.Equal("Juan Dela Cruz", customer.FullName);
        Assert.Equal("09171234567", customer.PrimaryMobile);
        Assert.Equal("09187654321", customer.SecondaryMobile);
        Assert.Equal("juan@example.com", customer.Email);
        Assert.Equal(SampleAddress, customer.Address);
        Assert.Equal(3, customer.PlanId);
        Assert.Equal(2, customer.ServiceAreaId);
        Assert.Equal(SampleNetwork, customer.Network);
        Assert.Equal(PendingInstallation, customer.Status);
        Assert.Equal(Registered, customer.StatusChangedOn);
        Assert.Null(customer.StatusReason);
        Assert.Null(customer.ActivatedOn);
        Assert.Null(customer.BillingDay);
    }

    [Fact]
    public void Register_keeps_a_legacy_account_number_as_typed_apart_from_trimming()
    {
        var customer = NewCustomer(accountNumber: " OLD-1023 ");

        Assert.Equal("OLD-1023", customer.AccountNumber);
    }

    [Theory]
    [InlineData("", "Juan Dela Cruz", "09171234567", 1, 1, "Account number is required.")]
    [InlineData("ACC-1", "  ", "09171234567", 1, 1, "Full name is required.")]
    [InlineData("ACC-1", "Juan Dela Cruz", "12345", 1, 1, "Mobile number must be a valid Philippine mobile number, for example 0917 123 4567.")]
    [InlineData("ACC-1", "Juan Dela Cruz", "09171234567", 0, 1, "Plan is required.")]
    [InlineData("ACC-1", "Juan Dela Cruz", "09171234567", 1, 0, "Service area is required.")]
    public void Register_rejects_bad_values(
        string accountNumber, string fullName, string mobile, int planId, int serviceAreaId, string expectedMessage)
    {
        var error = Assert.Throws<DomainException>(
            () => NewCustomer(accountNumber, fullName, mobile, planId, serviceAreaId));

        Assert.Equal(expectedMessage, error.Message);
    }

    [Fact]
    public void Register_rejects_an_account_number_that_is_too_long()
    {
        var error = Assert.Throws<DomainException>(() => NewCustomer(accountNumber: new string('A', 31)));

        Assert.Equal("Account number cannot be longer than 30 characters.", error.Message);
    }

    [Fact]
    public void Register_requires_a_registration_date()
    {
        var error = Assert.Throws<DomainException>(() => NewCustomer(registeredOn: default(DateOnly)));

        Assert.Equal("Registration date is required.", error.Message);
    }

    // ---- Editing ----

    [Fact]
    public void ChangeContactDetails_updates_and_normalizes_every_value()
    {
        var customer = NewCustomer();

        customer.ChangeContactDetails(" Maria Santos ", "639181234567", "0919 555 0000", " maria@example.com ");

        Assert.Equal("Maria Santos", customer.FullName);
        Assert.Equal("09181234567", customer.PrimaryMobile);
        Assert.Equal("09195550000", customer.SecondaryMobile);
        Assert.Equal("maria@example.com", customer.Email);
    }

    [Fact]
    public void ChangeContactDetails_can_clear_the_optional_details()
    {
        var customer = NewCustomer();
        customer.ChangeContactDetails("Juan Dela Cruz", "09171234567", "09195550000", "juan@example.com");

        customer.ChangeContactDetails("Juan Dela Cruz", "09171234567", null, "  ");

        Assert.Null(customer.SecondaryMobile);
        Assert.Null(customer.Email);
    }

    [Fact]
    public void A_refused_contact_change_leaves_the_customer_untouched()
    {
        var customer = NewCustomer();

        // Name and mobile are valid; only the email is bad, so a half-applied change would show up.
        Assert.Throws<DomainException>(
            () => customer.ChangeContactDetails("Changed Name", "09181234567", null, "not-an-email"));

        Assert.Equal("Juan Dela Cruz", customer.FullName);
        Assert.Equal("09171234567", customer.PrimaryMobile);
    }

    [Fact]
    public void ChangeAddress_updates_the_address_and_the_service_area()
    {
        var customer = NewCustomer();
        var newAddress = Address.Create("Purok 5", "San Roque", "Tarlac City", "Tarlac", 15.486123m, 120.597012m);

        customer.ChangeAddress(newAddress, 4);

        Assert.Equal(newAddress, customer.Address);
        Assert.Equal(4, customer.ServiceAreaId);
    }

    [Fact]
    public void ChangeAddress_rejects_a_missing_service_area_and_keeps_the_old_address()
    {
        var customer = NewCustomer();
        var newAddress = Address.Create("Purok 5", "San Roque", "Tarlac City", "Tarlac");

        var error = Assert.Throws<DomainException>(() => customer.ChangeAddress(newAddress, 0));

        Assert.Equal("Service area is required.", error.Message);
        Assert.Equal(SampleAddress, customer.Address);
        Assert.Equal(1, customer.ServiceAreaId);
    }

    [Fact]
    public void ChangeNetworkIdentity_replaces_the_identity()
    {
        var customer = NewCustomer();
        var newNetwork = NetworkIdentity.StaticIp("203.0.113.10");

        customer.ChangeNetworkIdentity(newNetwork);

        Assert.Equal(newNetwork, customer.Network);
    }

    // ---- Activation and the billing day ----

    [Fact]
    public void The_first_activation_sets_the_status_the_activation_date_and_the_billing_day()
    {
        var customer = NewCustomer();

        customer.Activate(Activated);

        Assert.Equal(Active, customer.Status);
        Assert.Equal(Activated, customer.StatusChangedOn);
        Assert.Equal(Activated, customer.ActivatedOn);
        Assert.Equal(10, customer.BillingDay);
        Assert.Null(customer.StatusReason);
    }

    [Fact]
    public void The_billing_day_is_stored_as_the_raw_day_even_for_the_31st()
    {
        var customer = NewCustomer();

        customer.Activate(new DateOnly(2026, 12, 31));

        Assert.Equal(31, customer.BillingDay);
    }

    [Fact]
    public void Activation_on_the_registration_day_is_allowed()
    {
        var customer = NewCustomer();

        customer.Activate(Registered);

        Assert.Equal(Active, customer.Status);
        Assert.Equal(1, customer.BillingDay);
    }

    [Fact]
    public void Activation_cannot_be_dated_before_registration()
    {
        var customer = NewCustomer();

        var error = Assert.Throws<DomainException>(() => customer.Activate(new DateOnly(2026, 11, 30)));

        Assert.Equal(
            "The change cannot be dated before 1 Dec 2026, when the customer's current status started.",
            error.Message);
        Assert.Equal(PendingInstallation, customer.Status);
        Assert.Null(customer.ActivatedOn);
    }

    [Fact]
    public void Suspending_keeps_the_activation_date_and_billing_day()
    {
        var customer = CustomerIn(Active);

        customer.Suspend(Later);

        Assert.Equal(Suspended, customer.Status);
        Assert.Equal(Later, customer.StatusChangedOn);
        Assert.Equal(Activated, customer.ActivatedOn);
        Assert.Equal(10, customer.BillingDay);
        Assert.Null(customer.StatusReason);
    }

    [Fact]
    public void Reactivating_keeps_the_original_activation_date_and_billing_day_and_clears_the_reason()
    {
        var customer = CustomerIn(Active);
        customer.Disconnect(Later, "Customer request");
        var reconnectedOn = new DateOnly(2026, 12, 25);

        customer.Activate(reconnectedOn);

        Assert.Equal(Active, customer.Status);
        Assert.Equal(reconnectedOn, customer.StatusChangedOn);
        Assert.Equal(Activated, customer.ActivatedOn);
        Assert.Equal(10, customer.BillingDay);
        Assert.Null(customer.StatusReason);
    }

    // ---- Disconnect ----

    [Theory]
    [InlineData(Active)]
    [InlineData(Suspended)]
    public void Disconnect_stores_the_trimmed_reason_and_the_date(ServiceStatus start)
    {
        var customer = CustomerIn(start);

        customer.Disconnect(Later, " Customer request ");

        Assert.Equal(Disconnected, customer.Status);
        Assert.Equal(Later, customer.StatusChangedOn);
        Assert.Equal("Customer request", customer.StatusReason);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Disconnect_requires_a_reason(string reason)
    {
        var customer = CustomerIn(Active);

        var error = Assert.Throws<DomainException>(() => customer.Disconnect(Later, reason));

        Assert.Equal("Reason is required.", error.Message);
        Assert.Equal(Active, customer.Status);
    }

    [Fact]
    public void Disconnect_rejects_a_reason_that_is_too_long()
    {
        var customer = CustomerIn(Active);

        var error = Assert.Throws<DomainException>(() => customer.Disconnect(Later, new string('x', 201)));

        Assert.Equal("Reason cannot be longer than 200 characters.", error.Message);
        Assert.Equal(Active, customer.Status);
    }

    // ---- Terminate ----

    [Theory]
    [InlineData(PendingInstallation)]
    [InlineData(Active)]
    [InlineData(Suspended)]
    [InlineData(Disconnected)]
    public void Terminate_works_from_every_live_status(ServiceStatus start)
    {
        var customer = CustomerIn(start);

        customer.Terminate(Later, Later, " Moved abroad ");

        Assert.Equal(Terminated, customer.Status);
        Assert.Equal(Later, customer.StatusChangedOn);
        Assert.Equal("Moved abroad", customer.StatusReason);
    }

    [Fact]
    public void Terminating_a_customer_who_was_never_activated_leaves_the_activation_details_empty()
    {
        var customer = CustomerIn(PendingInstallation);

        customer.Terminate(Later, Later, "Customer changed their mind");

        Assert.Null(customer.ActivatedOn);
        Assert.Null(customer.BillingDay);
    }

    [Fact]
    public void A_termination_can_be_dated_in_the_past_after_the_last_change()
    {
        var customer = CustomerIn(Active);
        var earlier = new DateOnly(2026, 12, 15);

        customer.Terminate(earlier, Later, "Moved abroad");

        Assert.Equal(Terminated, customer.Status);
        Assert.Equal(earlier, customer.StatusChangedOn);
    }

    [Fact]
    public void A_termination_cannot_be_dated_in_the_future()
    {
        var customer = CustomerIn(Active);

        var error = Assert.Throws<DomainException>(
            () => customer.Terminate(Later.AddDays(1), Later, "Moved abroad"));

        Assert.Equal("A termination cannot be dated in the future.", error.Message);
        Assert.Equal(Active, customer.Status);
    }

    [Fact]
    public void A_termination_requires_a_reason()
    {
        var customer = CustomerIn(Active);

        var error = Assert.Throws<DomainException>(() => customer.Terminate(Later, Later, ""));

        Assert.Equal("Reason is required.", error.Message);
        Assert.Equal(Active, customer.Status);
    }

    [Fact]
    public void A_terminated_customer_cannot_change_status_again()
    {
        var customer = CustomerIn(Terminated);

        var activate = Assert.Throws<DomainException>(() => customer.Activate(Later));
        var suspend = Assert.Throws<DomainException>(() => customer.Suspend(Later));
        var disconnect = Assert.Throws<DomainException>(() => customer.Disconnect(Later, "Abuse"));
        var terminate = Assert.Throws<DomainException>(() => customer.Terminate(Later, Later, "Again"));

        Assert.Equal("A customer's service status cannot change from Terminated to Active.", activate.Message);
        Assert.Equal("A customer's service status cannot change from Terminated to Suspended.", suspend.Message);
        Assert.Equal("A customer's service status cannot change from Terminated to Disconnected.", disconnect.Message);
        Assert.Equal("A customer's service status cannot change from Terminated to Terminated.", terminate.Message);
        Assert.Equal(Terminated, customer.Status);
        Assert.Equal(Changed, customer.StatusChangedOn);
    }

    // ---- Refused transitions ----

    [Theory]
    [InlineData(PendingInstallation)]
    [InlineData(Suspended)]
    [InlineData(Disconnected)]
    [InlineData(Terminated)]
    public void Suspend_is_refused_unless_the_customer_is_Active(ServiceStatus start)
    {
        var customer = CustomerIn(start);
        var changedOn = customer.StatusChangedOn;

        Assert.Throws<DomainException>(() => customer.Suspend(Later));

        Assert.Equal(start, customer.Status);
        Assert.Equal(changedOn, customer.StatusChangedOn);
    }

    [Theory]
    [InlineData(Active)]
    [InlineData(Terminated)]
    public void Activate_is_refused_when_the_customer_is_already_Active_or_Terminated(ServiceStatus start)
    {
        var customer = CustomerIn(start);
        var changedOn = customer.StatusChangedOn;

        Assert.Throws<DomainException>(() => customer.Activate(Later));

        Assert.Equal(start, customer.Status);
        Assert.Equal(changedOn, customer.StatusChangedOn);
    }

    [Theory]
    [InlineData(PendingInstallation)]
    [InlineData(Disconnected)]
    [InlineData(Terminated)]
    public void Disconnect_is_refused_from_Pending_Disconnected_and_Terminated(ServiceStatus start)
    {
        var customer = CustomerIn(start);
        var changedOn = customer.StatusChangedOn;

        Assert.Throws<DomainException>(() => customer.Disconnect(Later, "Customer request"));

        Assert.Equal(start, customer.Status);
        Assert.Equal(changedOn, customer.StatusChangedOn);
    }

    // ---- The no-backdating rule ----

    [Fact]
    public void A_status_change_cannot_be_dated_before_the_previous_one()
    {
        var customer = CustomerIn(Active);

        var error = Assert.Throws<DomainException>(() => customer.Suspend(new DateOnly(2026, 12, 9)));

        Assert.Equal(
            "The change cannot be dated before 10 Dec 2026, when the customer's current status started.",
            error.Message);
        Assert.Equal(Active, customer.Status);
    }

    [Fact]
    public void A_status_change_can_be_dated_the_same_day_as_the_previous_one()
    {
        var customer = CustomerIn(Active);

        customer.Suspend(Activated);

        Assert.Equal(Suspended, customer.Status);
        Assert.Equal(Activated, customer.StatusChangedOn);
    }

    [Fact]
    public void Backdating_is_checked_against_the_latest_change_not_the_first()
    {
        var customer = CustomerIn(Active);
        customer.Suspend(Later);

        var error = Assert.Throws<DomainException>(() => customer.Activate(new DateOnly(2026, 12, 19)));

        Assert.Equal(
            "The change cannot be dated before 20 Dec 2026, when the customer's current status started.",
            error.Message);
        Assert.Equal(Suspended, customer.Status);
    }
}