using IspManager.Domain.Common;
using IspManager.Domain.Network;

namespace IspManager.Domain.Inventory;

public enum SerializedUnitState
{
    InStock,
    Deployed,
    Damaged,
    Retired
}

public class SerializedUnit : AuditableEntity, IAggregateRoot
{
    public const int SerialNumberMaxLength = 64;

    private SerializedUnit()
    {

    }

    public int ItemId { get; private set; }
    public string SerialNumber { get; private set; } = null!;
    public string? MacAddress { get; private set; }
    public SerializedUnitState State { get; private set; }
    public int? StockLocationId { get; private set; }
    public int? CustomerId { get; private set; }
    public EquipmentOwnership? Ownership { get; private set; }

    public static SerializedUnit Receive(int itemId, string serialNumber, string? macAddress, int locationId) => new()
    {
        ItemId = RequiredId(itemId, "Item"),
        SerialNumber = Guard.NotBlank(serialNumber, "Serial number", SerialNumberMaxLength).ToUpperInvariant(),
        MacAddress = MacAddressFormat.Optional(macAddress),
        State = SerializedUnitState.InStock,
        StockLocationId = RequiredId(locationId, "Stock location"),
    };

    public void TransferTo(int locationId)
    {
        EnsureState("transferred", SerializedUnitState.InStock);
        var target = RequiredId(locationId, "Stock location");

        if (target == StockLocationId)
        {
            throw new DomainException("The unit is already at that location.");
        }

        StockLocationId = target;
    }

    public void Deploy(int customerId, EquipmentOwnership ownership)
    {
        EnsureState("deployed", SerializedUnitState.InStock);
        var customer = RequiredId(customerId, "Customer");

        if (!Enum.IsDefined(ownership))
        {
            throw new DomainException("Unknown ownership.");
        }

        State = SerializedUnitState.Deployed;
        StockLocationId = null;
        CustomerId = customer;
        Ownership = ownership;
    }

    public void ReturnToStock(int locationId)
    {
        EnsureState("returned to stock", SerializedUnitState.Deployed);
        var target = RequiredId(locationId, "Stock lcoation");

        State = SerializedUnitState.InStock;
        StockLocationId = target;
        CustomerId = null;
        Ownership = null;
    }

    public void MarkDamaged()
    {
        EnsureState("marked as damaged", SerializedUnitState.InStock);
        State = SerializedUnitState.Damaged;
    }

    public void MarkRepaired()
    {
        EnsureState("marked as repaired", SerializedUnitState.Damaged);
        State = SerializedUnitState.InStock;
    }

    public void Retire()
    {
        EnsureState("retired", SerializedUnitState.InStock, SerializedUnitState.Deployed, SerializedUnitState.Damaged);

        State = SerializedUnitState.Retired;
        StockLocationId = null;
        CustomerId = null;
        Ownership = null;
    }

    private void EnsureState(string action, params SerializedUnitState[] allowed)
    {
        if (!allowed.Contains(State))
        {
            throw new DomainException($"Unit {SerialNumber} cannot be {action} because it is {Describe(State)}.");
        }
    }

    private static string Describe(SerializedUnitState state) => state switch
    {
        SerializedUnitState.InStock => "in stock",
        SerializedUnitState.Deployed => "deployed",
        SerializedUnitState.Damaged => "damaged",
        SerializedUnitState.Retired => "retired",
        _ => state.ToString(),
    };

    private static int RequiredId(int id, string displayName) =>
        id > 0 ? id : throw new DomainException($"{displayName} is required.");
}