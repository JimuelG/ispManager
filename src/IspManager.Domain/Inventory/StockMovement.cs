using IspManager.Domain.Common;

namespace IspManager.Domain.Inventory;
public class StockMovement : AppendOnlyEntity<int>, IAggregateRoot
{
    public const int NotesMaxLength = 200;
    public const decimal MaxQuantity = 1_000_000m;

    private StockMovement()
    {

    }

    public int ItemId { get; private set; }
    public StockMovementType Type { get; private set; }
    public decimal Quantity { get; private set; }
    public int? FromLocationId { get; private set; }
    public int? ToLocationId { get; private set; }
    public int? SerializedUnitId { get; private set; }
    public int? JobOrderId { get; private set; }
    public string? Notes { get; private set; }

    public static StockMovement Create(
        StockMovementType type,
        int itemId,
        InventoryItemKind kind,
        decimal quantity,
        int? fromLocationId,
        int? toLocationId,
        int? serializedUnitId = null,
        string? notes = null,
        int? jobOrderId = null)
    {
        if (!Enum.IsDefined(type))
        {
            throw new DomainException("Unknon stock movement type.");
        }

        if (itemId <= 0)
        {
            throw new DomainException("Item is required.");
        }

        var amount = Guard.Money(quantity, 0.01m, MaxQuantity, "Quantity");

        EnsureLocations(type, fromLocationId, toLocationId);
        EnsureSerialRules(kind, amount, serializedUnitId);

        var cleanNotes = string.IsNullOrWhiteSpace(notes) ? null : Guard.NotBlank(notes, "Notes", NotesMaxLength);

        if (type.RequiresNotes() && cleanNotes is null)
        {
            throw new DomainException("Notes are required for damaged stock and adjustments.");
        }

        return new StockMovement
        {
            Type = type,
            ItemId = itemId,
            Quantity = amount,
            FromLocationId = fromLocationId,
            ToLocationId = toLocationId,
            SerializedUnitId = serializedUnitId,
            Notes = cleanNotes,
            JobOrderId = jobOrderId,
        };
    }

    private static void EnsureLocations(StockMovementType type, int? from, int? to)
    {
        if (from <= 0 || to <= 0)
        {
            throw new DomainException("Stock location is not valid.");
        }

        var hasFrom = from is not null;
        var hasTo = to is not null;

        var (isValid, message) = type switch
        {
            StockMovementType.In or StockMovementType.Return =>
                (!hasFrom && hasTo, "Stock in and returns need a destination location only."),
            StockMovementType.Out or StockMovementType.Damaged =>
                (hasFrom && !hasTo, "Stock out and damaged stock need a source location only."),
            StockMovementType.Transfer =>
                (hasFrom && hasTo && from != to, "A transfer needs two differenct locations."),
            _ => (hasFrom != hasTo, "An adjustment needs exactly one location."),
        };

        if (!isValid)
        {
            throw new DomainException(message);
        }
    }

    private static void EnsureSerialRules(InventoryItemKind kind, decimal quantity, int? serializedUnitId)
    {
        if (kind == InventoryItemKind.Consumable)
        {
            if (serializedUnitId is not null)
            {
                throw new DomainException("Consumables have no serial number.");
            }

            return;
        }

        if (serializedUnitId is null or <= 0)
        {
            throw new DomainException("Choose the serial number of the unit.");
        }

        if (quantity != 1m)
        {
            throw new DomainException("A serialized unit moves one at a time.");
        }
    }
}