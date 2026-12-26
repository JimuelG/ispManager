using IspManager.Domain.Common;
using IspManager.Domain.Inventory;

namespace IspManager.Domain.JobOrders;

public class JobOrderMaterial : AuditableEntity
{
    public const decimal MaxQuantity = 1_000_000m;

    private JobOrderMaterial()
    {

    }
    public int JobOrderId { get; private set; }
    public int ItemId { get; private set; }
    public decimal Quantity { get; private set; }
    public int? SerializedUnitId { get; private set; }
    public int? SourceLocationId { get; private set; }
    public EquipmentOwnership? Ownership { get; private set; }

    internal static JobOrderMaterial Create(
        int itemId,
        InventoryItemKind kind,
        decimal quanitity,
        int? serializedUnitId,
        int? sourceLocationId,
        EquipmentOwnership ownership)
    {
        if (itemId <= 0)
        {
            throw new DomainException("Item is required.");
        }

        var amount = Guard.Money(quanitity, 0.01m, MaxQuantity, "Quantity");

        if (sourceLocationId <= 0)
        {
            throw new DomainException("Stock location is not valid.");
        }

        var isSerialized = kind == InventoryItemKind.Serialized;

        if (isSerialized && serializedUnitId is null or <= 0)
        {
            throw new DomainException("Choose the serial number of the unit.");
        }

        if (isSerialized && amount != 1m)
        {
            throw new DomainException("A serialized unit moves one at a time.");
        }

        if (!isSerialized && serializedUnitId is not null)
        {
            throw new DomainException("Consumables have no serial number.");
        }

        if (!Enum.IsDefined(ownership))
        {
            throw new DomainException("Unknown ownership.");
        }

        return new JobOrderMaterial
        {
            ItemId = itemId,
            Quantity = amount,
            SerializedUnitId = serializedUnitId,
            SourceLocationId = sourceLocationId,
            Ownership = isSerialized ? ownership : null,
        };
    }
}