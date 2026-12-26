using IspManager.Domain.Common;
using IspManager.Domain.Customers;
using IspManager.Domain.Inventory;
using IspManager.Domain.JobOrders;

namespace IspManager.Tests.Domain.JobOrders;

public class JobOrderTests
{
    private static readonly DateOnly Today = new(2027, 3, 1);
    private static readonly DateTime Now = new(2027, 3, 1, 1, 0, 0, DateTimeKind.Utc);

    private static JobOrder NewJob(JobOrderType type = JobOrderType.Repair) =>
        JobOrder.Create("JO-000001", type, 5);

    // Builds a job in the wanted status using only legal steps. Technician 3 does the work.
    private static JobOrder JobIn(JobOrderStatus status, JobOrderType type = JobOrderType.Repair)
    {
        var job = NewJob(type);

        if (status == JobOrderStatus.Cancelled)
        {
            job.Cancel("Customer changed their mind");
        }

        if (status is JobOrderStatus.Assigned or JobOrderStatus.InProgress or JobOrderStatus.Completed)
        {
            job.Assign(3);
        }

        if (status is JobOrderStatus.InProgress or JobOrderStatus.Completed)
        {
            job.Start(Now);
        }

        if (status == JobOrderStatus.Completed)
        {
            job.Complete(Today, Today);
        }

        return job;
    }

    // ---- Creating ----

    [Fact]
    public void A_new_job_is_open_with_normal_priority_and_no_schedule()
    {
        var job = JobOrder.Create(" JO-000001 ", JobOrderType.Repair, 5, description: " No signal ");

        Assert.Equal("JO-000001", job.Number);
        Assert.Equal(JobOrderStatus.Open, job.Status);
        Assert.Equal(JobPriority.Normal, job.Priority);
        Assert.Equal("No signal", job.Description);
        Assert.Null(job.ScheduledOn);
        Assert.Null(job.AssignedTechnicianId);
        Assert.True(job.IsOpen);
    }

    [Theory]
    [InlineData("", 5, "Job order number is required.")]
    [InlineData("JO-000001", 0, "Customer is required.")]
    public void A_job_needs_a_number_and_a_customer(string number, int customerId, string expectedMessage)
    {
        var error = Assert.Throws<DomainException>(
            () => JobOrder.Create(number, JobOrderType.Repair, customerId));

        Assert.Equal(expectedMessage, error.Message);
    }

    // ---- Workflow ----

    [Fact]
    public void A_job_goes_from_open_to_completed()
    {
        var job = NewJob();

        job.Assign(3);
        Assert.Equal(JobOrderStatus.Assigned, job.Status);

        job.Start(Now);
        Assert.Equal(JobOrderStatus.InProgress, job.Status);
        Assert.Equal(Now, job.StartedAtUtc);

        job.Complete(Today.AddDays(-1), Today);
        Assert.Equal(JobOrderStatus.Completed, job.Status);
        Assert.Equal(Today.AddDays(-1), job.CompletedOn);
        Assert.False(job.IsOpen);
    }

    [Fact]
    public void Reassigning_a_started_job_puts_it_back_to_assigned()
    {
        var job = JobIn(JobOrderStatus.InProgress);

        job.Assign(4);

        Assert.Equal(JobOrderStatus.Assigned, job.Status);
        Assert.Equal(4, job.AssignedTechnicianId);
        Assert.Null(job.StartedAtUtc);
    }

    [Fact]
    public void Assigning_the_same_technician_again_is_refused()
    {
        var job = JobIn(JobOrderStatus.InProgress);

        var error = Assert.Throws<DomainException>(() => job.Assign(3));

        Assert.Equal("The job is already assigned to that technician.", error.Message);
        Assert.Equal(JobOrderStatus.InProgress, job.Status);
    }

    [Theory]
    [InlineData(JobOrderStatus.Open)]
    [InlineData(JobOrderStatus.InProgress)]
    [InlineData(JobOrderStatus.Completed)]
    public void Only_an_assigned_job_can_be_started(JobOrderStatus status)
    {
        var error = Assert.Throws<DomainException>(() => JobIn(status).Start(Now));

        Assert.Equal("Only an assigned job can be started.", error.Message);
    }

    [Theory]
    [InlineData(JobOrderStatus.Open)]
    [InlineData(JobOrderStatus.Assigned)]
    [InlineData(JobOrderStatus.Completed)]
    public void Only_a_job_in_progress_can_be_completed(JobOrderStatus status)
    {
        var error = Assert.Throws<DomainException>(() => JobIn(status).Complete(Today, Today));

        Assert.Equal("Only a job in progress can be completed.", error.Message);
    }

    [Fact]
    public void Completion_cannot_be_dated_in_the_future()
    {
        var job = JobIn(JobOrderStatus.InProgress);

        var error = Assert.Throws<DomainException>(() => job.Complete(Today.AddDays(1), Today));

        Assert.Equal("The completion date cannot be in the future.", error.Message);
        Assert.Equal(JobOrderStatus.InProgress, job.Status);
    }

    [Theory]
    [InlineData(JobOrderStatus.Open)]
    [InlineData(JobOrderStatus.Assigned)]
    [InlineData(JobOrderStatus.InProgress)]
    public void Any_unfinished_job_can_be_cancelled_with_a_reason(JobOrderStatus status)
    {
        var job = JobIn(status);

        job.Cancel(" Duplicate ");

        Assert.Equal(JobOrderStatus.Cancelled, job.Status);
        Assert.Equal("Duplicate", job.CancelReason);
    }

    [Fact]
    public void Cancelling_needs_a_reason()
    {
        var job = NewJob();

        Assert.Throws<DomainException>(() => job.Cancel(" "));

        Assert.Equal(JobOrderStatus.Open, job.Status);
    }

    [Theory]
    [InlineData(JobOrderStatus.Completed, "This job order is completed and can no longer be changed.")]
    [InlineData(JobOrderStatus.Cancelled, "This job order is cancelled and can no longer be changed.")]
    public void A_finished_job_cannot_be_changed(JobOrderStatus status, string expectedMessage)
    {
        var job = JobIn(status);

        var assign = Assert.Throws<DomainException>(() => job.Assign(4));
        var cancel = Assert.Throws<DomainException>(() => job.Cancel("Late"));
        var material = Assert.Throws<DomainException>(() => job.AddMaterial(1, InventoryItemKind.Consumable, 1m));
        var photo = Assert.Throws<DomainException>(() => job.AddPhoto("jobs/a.jpg"));

        Assert.Equal(expectedMessage, assign.Message);
        Assert.Equal(expectedMessage, cancel.Message);
        Assert.Equal(expectedMessage, material.Message);
        Assert.Equal(expectedMessage, photo.Message);
    }

    // ---- Upgrade and relocation ----

    [Fact]
    public void An_upgrade_cannot_be_completed_without_the_new_plan()
    {
        var job = JobIn(JobOrderStatus.InProgress, JobOrderType.Upgrade);

        var error = Assert.Throws<DomainException>(() => job.Complete(Today, Today));
        job.SetNewPlan(2);
        job.Complete(Today, Today);

        Assert.Equal("Choose the new plan before completing an upgrade.", error.Message);
        Assert.Equal(2, job.NewPlanId);
        Assert.Equal(JobOrderStatus.Completed, job.Status);
    }

    [Fact]
    public void A_relocation_cannot_be_completed_without_the_new_address()
    {
        var job = JobIn(JobOrderStatus.InProgress, JobOrderType.Relocation);
        var address = Address.Create("Purok 5", "San Roque", "Tarlac City", "Tarlac");

        var error = Assert.Throws<DomainException>(() => job.Complete(Today, Today));
        job.SetNewAddress(address, 4);
        job.Complete(Today, Today);

        Assert.Equal("Enter the new address before completing a relocation.", error.Message);
        Assert.Equal(address, job.NewAddress);
        Assert.Equal(4, job.NewServiceAreaId);
    }

    [Fact]
    public void A_repair_job_takes_neither_a_new_plan_nor_a_new_address()
    {
        var job = NewJob();
        var address = Address.Create("Purok 5", "San Roque", "Tarlac City", "Tarlac");

        Assert.Throws<DomainException>(() => job.SetNewPlan(2));
        Assert.Throws<DomainException>(() => job.SetNewAddress(address, 4));

        Assert.Null(job.NewPlanId);
        Assert.Null(job.NewAddress);
    }

    // ---- Data privacy ----

    [Theory]
    [InlineData(JobOrderStatus.Assigned, 3, true)]
    [InlineData(JobOrderStatus.InProgress, 3, true)]
    [InlineData(JobOrderStatus.InProgress, 4, false)]
    [InlineData(JobOrderStatus.Completed, 3, false)]
    public void Only_the_assigned_technician_of_an_open_job_sees_customer_data(
        JobOrderStatus status, int userId, bool expected) =>
        Assert.Equal(expected, JobIn(status).GrantsCustomerDataAccessTo(userId));

    // ---- Materials and photos ----

    [Fact]
    public void Materials_can_be_added_and_removed()
    {
        var job = JobIn(JobOrderStatus.InProgress);

        var cable = job.AddMaterial(1, InventoryItemKind.Consumable, 12.5m);
        var router = job.AddMaterial(2, InventoryItemKind.Serialized, 1m, serializedUnitId: 7);

        Assert.Equal(2, job.Materials.Count);
        Assert.Null(cable.Ownership);
        Assert.Null(cable.SourceLocationId);
        Assert.Equal(EquipmentOwnership.CompanyOwned, router.Ownership);

        job.RemoveMaterial(cable);

        Assert.Equal(7, Assert.Single(job.Materials).SerializedUnitId);
    }

    [Theory]
    [InlineData(InventoryItemKind.Serialized, 1, null, "Choose the serial number of the unit.")]
    [InlineData(InventoryItemKind.Serialized, 2, 7, "A serialized unit moves one at a time.")]
    [InlineData(InventoryItemKind.Consumable, 1, 7, "Consumables have no serial number.")]
    [InlineData(InventoryItemKind.Consumable, 0, null, "Quantity must be between 0.01 and 1000000.00.")]
    public void A_bad_material_is_refused(InventoryItemKind kind, int quantity, int? unitId, string expectedMessage)
    {
        var job = NewJob();

        var error = Assert.Throws<DomainException>(() => job.AddMaterial(1, kind, quantity, unitId));

        Assert.Equal(expectedMessage, error.Message);
        Assert.Empty(job.Materials);
    }

    [Fact]
    public void The_same_unit_cannot_be_added_twice()
    {
        var job = NewJob();
        job.AddMaterial(2, InventoryItemKind.Serialized, 1m, serializedUnitId: 7);

        var error = Assert.Throws<DomainException>(
            () => job.AddMaterial(2, InventoryItemKind.Serialized, 1m, serializedUnitId: 7));

        Assert.Equal("This unit is already on the job.", error.Message);
        Assert.Single(job.Materials);
    }

    [Fact]
    public void A_pull_out_job_cannot_deploy_equipment()
    {
        var job = NewJob(JobOrderType.PullOut);

        var error = Assert.Throws<DomainException>(
            () => job.AddMaterial(2, InventoryItemKind.Serialized, 1m, serializedUnitId: 7));

        Assert.Equal("A pull-out job cannot deploy equipment.", error.Message);
    }

    [Fact]
    public void Photos_can_be_added_and_removed()
    {
        var job = JobIn(JobOrderStatus.InProgress);

        var photo = job.AddPhoto("jobs/JO-000001/pole.jpg", " Before ");

        Assert.Equal("jobs/JO-000001/pole.jpg", photo.ImagePath);
        Assert.Equal("Before", photo.Caption);

        job.RemovePhoto(photo);

        Assert.Empty(job.Attachments);
    }

    [Fact]
    public void A_photo_outside_the_image_folder_is_refused()
    {
        var job = NewJob();

        Assert.Throws<DomainException>(() => job.AddPhoto(@"C:\Photos\a.jpg"));

        Assert.Empty(job.Attachments);
    }
}