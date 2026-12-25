using IspManager.Domain.Common;

namespace IspManager.Domain.Inventory;
public class StockLocation : AuditableEntity, IAggregateRoot
{
    public const int NameMaxLength = 100;

    private StockLocation()
    {

    }

    public string Name { get; private set; } = null!;
    public int? TechnicianUserId { get; private set; }
    public bool IsActive { get; private set; }
    public bool IsMainWarehouse => TechnicianUserId is null;

    public static StockLocation MainWarehouse(string name) => new()
    {
        Name = Guard.NotBlank(name, "Location name", NameMaxLength),
        IsActive = true,
    };

    public static StockLocation ForTechnician(string name, int technicianUserId) => new()
    {
        Name = Guard.NotBlank(name, "Location name", NameMaxLength),
        TechnicianUserId = technicianUserId > 0
            ? technicianUserId
            : throw new DomainException("Technician is required."),
        IsActive = true,
    };

    public void Rename(string name) => Name = Guard.NotBlank(name, "Location name", NameMaxLength);

    public void Deactivate()
    {
        if (IsMainWarehouse)
        {
            throw new DomainException("The main warehouse cannot be deactivated.");
        }

        IsActive = false;
    }

    public void Reactivate() => IsActive = true;
}