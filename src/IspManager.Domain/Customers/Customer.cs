using IspManager.Domain.Common;
using IspManager.Domain.Network;
using System.Globalization;

namespace IspManager.Domain.Customers;

public class Customer : AuditableEntity, IAggregateRoot
{
    public const int AccountNumberMaxLength = 30;
    public const int FullNameMaxLength = 150;
    public const int ReasonMaxLength = 200;

    private Customer()
    {

    }

    public string AccountNumber { get; private set; } = null!;
    public string FullName { get; private set; } = null!;
    public string PrimaryMobile { get; private set; } = null!;
    public string? SecondaryMobile { get; private set; } = null!;

    public string? Email { get; private set; }
    public Address Address { get; private set; } = null!;
    public int PlanId { get; private set; }
    public int ServiceAreaId { get; private set; }
    public NetworkIdentity Network { get; private set; } = null!;

    public ServiceStatus Status { get; private set; }
    public DateOnly StatusChangedOn { get; private set; }
    public string? StatusReason { get; private set; }
    public DateOnly? ActivatedOn { get; private set; }
    public int? BillingDay { get; private set; }

    public static Customer Register(
        string accountNumber,
        string fullName,
        string primaryMobile,
        string? secondaryMobile,
        string? email,
        Address address,
        int planId,
        int serviceAreaId,
        NetworkIdentity network,
        DateOnly registeredOn)
    {
        if (registeredOn == default)
        {
            throw new DomainException("Registration date is required.");
        }

        var customer = new Customer
        {
            AccountNumber = Guard.NotBlank(accountNumber, "Account number", AccountNumberMaxLength),
            Status = ServiceStatus.PendingInstallation,
            StatusChangedOn = registeredOn,
        };

        customer.ChangeContactDetails(fullName, primaryMobile, secondaryMobile, email);
        customer.ChangeAddress(address, serviceAreaId);
        customer.ChangeNetworkIdentity(network);
        customer.PlanId = RequiredId(planId, "Plan");

        return customer;
    }

    public void ChangeContactDetails(string fullName, string primaryMobile, string? secondaryMobile, string? email)
    {
        var newName = Guard.NotBlank(fullName, "Full name", FullNameMaxLength);
        var newPrimary = ContactFormats.Mobile(primaryMobile, "Mobile number");
        var newSecondary = ContactFormats.OptionalMobile(secondaryMobile, "Second mobile number");
        var newEmail = ContactFormats.OptionalEmail(email, "Email");

        FullName = newName;
        PrimaryMobile = newPrimary;
        SecondaryMobile = newSecondary;
        Email = newEmail;
    }

    public void ChangeAddress(Address address, int serviceAreaId)
    {
        ArgumentNullException.ThrowIfNull(address);
        var areaId = RequiredId(serviceAreaId, "Service area");

        Address = address;
        ServiceAreaId = areaId;
    }

    public void ChangeNetworkIdentity(NetworkIdentity network)
    {
        ArgumentNullException.ThrowIfNull(network);

        Network = network;
    }

    public void Activate(DateOnly effectiveDate)
    {
        var isFirstActivation = ActivatedOn is null;

        ChangeStatus(ServiceStatus.Active, effectiveDate, reason: null);

        if (isFirstActivation)
        {
            ActivatedOn = effectiveDate;
            BillingDay = effectiveDate.Day;
        }
    }

    public void Suspend(DateOnly effectiveDate) =>
        ChangeStatus(ServiceStatus.Suspended, effectiveDate, reason: null);

    public void Disconnect(DateOnly effectiveDate, string reason)
    {
        var cleanReason = Guard.NotBlank(reason, "Reason", ReasonMaxLength);

        ChangeStatus(ServiceStatus.Disconnected, effectiveDate, cleanReason);
    }

    public void Terminate(DateOnly effectiveDate, DateOnly today, string reason)
    {
        var cleanReason = Guard.NotBlank(reason, "Reason", ReasonMaxLength);

        if (effectiveDate > today)
        {
            throw new DomainException("A termination cannot be dated in the future.");
        }

        ChangeStatus(ServiceStatus.Terminated, effectiveDate, cleanReason);
    }

    private void ChangeStatus(ServiceStatus to, DateOnly effectiveDate, string? reason)
    {
        ServiceStatusTransitions.EnsureAllowed(Status, to);

        if (effectiveDate < StatusChangedOn)
        {
            throw new DomainException($"The change cannot be dated before {FormatDate(StatusChangedOn)}, when the customer's current status started.");
        }

        Status = to;
        StatusChangedOn = effectiveDate;
        StatusReason = reason;
    }

    private static int RequiredId(int id, string displayName) =>
        id > 0 ? id : throw new DomainException($"{displayName} is required.");

    private static string FormatDate(DateOnly date) =>
        date.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
}