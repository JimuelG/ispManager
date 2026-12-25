using IspManager.Domain.Common;

namespace IspManager.Domain.Inventory;
public class InventoryItem : AuditableEntity, IAggregateRoot
{
    public const int NameMaxLength = 100;
    public const int UnitMaxLength = 10;
    public const decimal MaxReorderLevel = 1_000_000m;

    private InventoryItem()
    {

    }

    public string Name { get; private set; } = null!;
    public InventoryItemKind Kind { get; private set; }
    public string UnitOfMeasure { get; private set; } = null!;
    public decimal ReorderLevel { get; private set; }
    public bool IsActive { get; private set; }

    public static InventoryItem Create(string name, InventoryItemKind kind, string unitOfMeasure, decimal reorderLevel)
    {
        if (!Enum.IsDefined(kind))
        {
            throw new DomainException("Unknown item kind.");
        }

        var item = new InventoryItem { Kind = kind, IsActive = true };
        item.ChangeDetails(name, unitOfMeasure, reorderLevel);

        return item;
    }

    public void ChangeDetails(string name, string unitOfMeasure, decimal reorderLevel)
    {
        var newName = Guard.NotBlank(name, "Item name", NameMaxLength);
        var newUnit = Guard.NotBlank(unitOfMeasure, "Unit of measure", UnitMaxLength);
        var newLevel = Guard.InRange(reorderLevel, 0m, MaxReorderLevel, "Reorder level");

        Name = newName;
        UnitOfMeasure = newUnit;
        ReorderLevel = newLevel;
    }

    public bool IsLowStock(decimal onHand) => ReorderLevel > 0m && onHand <= ReorderLevel;
    public void Deactivate() => IsActive = false;
    public void Reactivate() => IsActive = true;
}