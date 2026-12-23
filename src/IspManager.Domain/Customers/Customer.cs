using IspManager.Domain.Common;
using IspManager.Domain.Network;
using System.Globalization;

namespace IspManager.Domain.Customers;

public class Customer : AuditableEntity, IAggregateRoot
{
    public const int AccountNumberMaxLength = 30;
    public const int FullNameMaxLength = 150;
    public const int ReasonMaxLength = 200;

    private readonly List<CustomerHistoryEntry> _history = [];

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
    public IReadOnlyList<CustomerHistoryEntry> History => _history.AsReadOnly();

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

        customer.AppendHistory(registeredOn, reason: null);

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

    public void ChangePlan(int newPlanId, DateOnly effectiveDate)
    {
        var planId = RequiredId(newPlanId, "Plan");

        if (Status == ServiceStatus.Terminated)
        {
            throw new DomainException("The plan of a terminated customer cannot be changed.");
        }

        if (planId == PlanId)
        {
            throw new DomainException("The customer is already on this plan.");
        }

        EnsureNotBackdated(effectiveDate);

        PlanId = planId;
        AppendHistory(effectiveDate, reason: null);
    }

    public CustomerHistoryEntry? StateOn(DateOnly date) =>
        _history.Where(entry => entry.EffectiveOn <= date).MaxBy(entry => entry.Sequence);

    private void ChangeStatus(ServiceStatus to, DateOnly effectiveDate, string? reason)
    {
        ServiceStatusTransitions.EnsureAllowed(Status, to);
        EnsureNotBackdated(effectiveDate);

        Status = to;
        StatusChangedOn = effectiveDate;
        StatusReason = reason;
        AppendHistory(effectiveDate, reason);
    }

    private void EnsureNotBackdated(DateOnly effectiveDate)
    {
        var latestChange = LatestEntry.EffectiveOn;

        if (effectiveDate < latestChange)
        {
            throw new DomainException($"The change cannot be dated before {FormatDate(latestChange)}, the date of the customer's latest change.");
        }
    }

    private void AppendHistory(DateOnly effectiveOn, string? reason)
    {
        var nextSequence = _history.Count == 0 ? 1 : _history.Max(entry => entry.Sequence) + 1;

        _history.Add(CustomerHistoryEntry.Create(nextSequence, effectiveOn, Status, PlanId, reason));
    }
    private CustomerHistoryEntry LatestEntry =>
        _history.MaxBy(entry => entry.Sequence)
        ?? throw new InvalidOperationException("The customer's history has not been loaded.");

    private static int RequiredId(int id, string displayName) =>
        id > 0 ? id : throw new DomainException($"{displayName} is required.");

    private static string FormatDate(DateOnly date) =>
        date.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
}