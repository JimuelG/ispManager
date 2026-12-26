using IspManager.Domain.Common;
using IspManager.Domain.Customers;
using IspManager.Domain.Inventory;

namespace IspManager.Domain.JobOrders;

public enum JobPriority
{
    Low,
    Normal,
    High,
    Urgent
}

public class JobOrder : AuditableEntity, IAggregateRoot
{
    public const int NumberMaxLength = 30;
    public const int DescriptionMaxLength = 500;
    public const int ReasonMaxLength = 200;

    private readonly List<JobOrderMaterial> _materials = [];
    private readonly List<JobOrderAttachment> _attachments = [];

    private JobOrder()
    {

    }

    public string Number { get; private set; } = null!;
    public JobOrderType Type { get; private set; }
    public int CustomerId { get; private set; }
    public JobOrderStatus Status { get; private set; }
    public JobPriority Priority { get; private set; }
    public string? Description { get; private set; }
    public DateOnly? ScheduledOn { get; private set; }
    public int? AssignedTechnicianId { get; private set; }
    public DateTime? StartedAtUtc { get; private set; }
    public DateOnly? CompletedOn { get; private set; }
    public string? CancelReason { get; private set; }
    public int? NewPlanId { get; private set; }
    public Address? NewAddress { get; private set; }
    public int? NewServiceAreaId { get; private set; }
    public bool IsOpen => Status is not (JobOrderStatus.Completed or JobOrderStatus.Cancelled);
    public IReadOnlyList<JobOrderMaterial> Materials => _materials.AsReadOnly();
    public IReadOnlyList<JobOrderAttachment> Attachments => _attachments.AsReadOnly();

    public static JobOrder Create(
        string number,
        JobOrderType type,
        int customerId,
        JobPriority priority = JobPriority.Normal,
        string? description = null,
        DateOnly? scheduledOn = null)
    {
        if (!Enum.IsDefined(type))
        {
            throw new DomainException("Unknown job type.");
        }

        var job = new JobOrder
        {
            Number = Guard.NotBlank(number, "Job order number", NumberMaxLength),
            Type = type,
            CustomerId = RequiredId(customerId, "Customer"),
            Status = JobOrderStatus.Open,
        };

        job.ChangeDetails(priority, description, scheduledOn);

        return job;
    }

    public void ChangeDetails(JobPriority priority, string? description, DateOnly? scheduledOn)
    {
        EnsureOpen();

        if (!Enum.IsDefined(priority))
        {
            throw new DomainException("Unknown priority.");
        }

        var text = string.IsNullOrWhiteSpace(description)
            ? null
            : Guard.NotBlank(description, "Description", DescriptionMaxLength);

        Priority = priority;
        Description = text;
        ScheduledOn = scheduledOn;
    }

    public void Assign(int technicianUserId)
    {
        EnsureOpen();
        var technician = RequiredId(technicianUserId, "Technician");

        if (technician == AssignedTechnicianId)
        {
            throw new DomainException("The job is already assigned to that technician.");
        }

        AssignedTechnicianId = technician;
        Status = JobOrderStatus.Assigned;
        StartedAtUtc = null;
    }

    public void Start(DateTime utcNow)
    {
        if (Status != JobOrderStatus.Assigned)
        {
            throw new DomainException("Only an assigned job can be started.");
        }

        Status = JobOrderStatus.InProgress;
        StartedAtUtc = utcNow;
    }

    public void Complete(DateOnly completedOn, DateOnly today)
    {
        if (Status != JobOrderStatus.InProgress)
        {
            throw new DomainException("Only a job in progress can be completed.");
        }

        if (completedOn == default)
        {
            throw new DomainException("Completion date is required.");
        }

        if (completedOn > today)
        {
            throw new DomainException("The completion date cannot be in the future.");
        }

        if (Type == JobOrderType.Upgrade && NewPlanId is null)
        {
            throw new DomainException("Choose the new plan before completing an upgrade.");
        }

        if (Type == JobOrderType.Relocation && NewAddress is null)
        {
            throw new DomainException("Enter the new address before completing a relocation.");
        }

        Status = JobOrderStatus.Completed;
        CompletedOn = completedOn;
    }

    public void Cancel(string reason)
    {
        EnsureOpen();

        CancelReason = Guard.NotBlank(reason, "Reason", ReasonMaxLength);
        Status = JobOrderStatus.Cancelled;
    }
    
    public void SetNewPlan(int planId)
    {
        EnsureOpen();

        if (Type != JobOrderType.Upgrade)
        {
            throw new DomainException("Only an upgrade job can have a new plan.");
        }

        NewPlanId = RequiredId(planId, "Plan");
    }

    public void SetNewAddress(Address address, int serviceAreaId)
    {
        ArgumentNullException.ThrowIfNull(address);
        EnsureOpen();

        if (Type != JobOrderType.Relocation)
        {
            throw new DomainException("Only a relocation job can hance a new address.");
        }

        var areaId = RequiredId(serviceAreaId, "Service area");

        NewAddress = address;
        NewServiceAreaId = areaId;
    }

    public JobOrderMaterial AddMaterial(
        int itemId,
        InventoryItemKind kind,
        decimal quantity,
        int? serializedUnitId = null,
        int? sourceLocationId = null,
        EquipmentOwnership ownership = EquipmentOwnership.CompanyOwned)
    {
        EnsureOpen();

        if (Type == JobOrderType.PullOut && kind == InventoryItemKind.Serialized)
        {
            throw new DomainException("A pull-out job cannot deploy equipment.");
        }

        var material = JobOrderMaterial.Create(itemId, kind, quantity, serializedUnitId, sourceLocationId, ownership);

        if (serializedUnitId is not null && _materials.Any(m => m.SerializedUnitId == serializedUnitId))
        {
            throw new DomainException("This unit is already on the job.");
        }

        _materials.Add(material);

        return material;
    }

    public void RemoveMaterial(JobOrderMaterial material)
    {
        EnsureOpen();
        _materials.Remove(material);
    }

    public JobOrderAttachment AddPhoto(string relativePath, string? caption = null)
    {
        EnsureOpen();

        var attachment = JobOrderAttachment.Create(relativePath, caption);
        _attachments.Add(attachment);

        return attachment;
    }

    public void RemovePhoto(JobOrderAttachment attachment)
    {
        EnsureOpen();
        _attachments.Remove(attachment);
    }

    public bool GrantsCustomerDataAccessTo(int technicianUserId) =>
        AssignedTechnicianId == technicianUserId && Status.GrantsCustomerDataAccess();

    private void EnsureOpen()
    {
        if (!IsOpen)
        {
            throw new DomainException($"This job order is {(Status == JobOrderStatus.Completed ? "completed" : "cancelled")} and can no longer be changed.");
        }
    }

    private static int RequiredId(int id, string displayName) =>
        id > 0 ? id : throw new DomainException($"{displayName} is required.");
}