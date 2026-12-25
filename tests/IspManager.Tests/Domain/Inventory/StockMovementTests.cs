using IspManager.Domain.Common;
using IspManager.Domain.Inventory;
using static IspManager.Domain.Inventory.StockMovementType;

namespace IspManager.Tests.Domain.Inventory;

public class StockMovementTests
{
    private static StockMovement Cable(StockMovementType type, int? from, int? to, int quantity = 10) =>
        StockMovement.Create(type, 1, InventoryItemKind.Consumable, quantity, from, to, notes: "Count check");

    [Theory]
    [InlineData(In, null, 1)]
    [InlineData(Return, null, 1)]
    [InlineData(Out, 1, null)]
    [InlineData(Damaged, 1, null)]
    [InlineData(Transfer, 1, 2)]
    [InlineData(Adjustment, 1, null)]
    [InlineData(Adjustment, null, 1)]
    public void Each_type_accepts_its_own_locations(StockMovementType type, int? from, int? to)
    {
        var movement = Cable(type, from, to);

        Assert.Equal(from, movement.FromLocationId);
        Assert.Equal(to, movement.ToLocationId);
    }

    [Theory]
    [InlineData(In, 1, null)]
    [InlineData(Return, 1, 2)]
    [InlineData(Out, null, 1)]
    [InlineData(Damaged, null, null)]
    [InlineData(Transfer, 1, 1)]
    [InlineData(Transfer, 1, null)]
    [InlineData(Adjustment, 1, 2)]
    [InlineData(Adjustment, null, null)]
    [InlineData(In, null, 0)]
    public void Wrong_locations_are_refused(StockMovementType type, int? from, int? to)
    {
        Assert.Throws<DomainException>(() => Cable(type, from, to));
    }

    [Theory]
    [InlineData(Damaged)]
    [InlineData(Adjustment)]
    public void Damaged_and_adjustment_movements_need_notes(StockMovementType type)
    {
        var error = Assert.Throws<DomainException>(
            () => StockMovement.Create(type, 1, InventoryItemKind.Consumable, 1m, 1, null, notes: "  "));

        Assert.Equal("Notes are required for damaged stock and adjustments.", error.Message);
    }

    [Theory]
    [InlineData(InventoryItemKind.Serialized, 1, null, "Choose the serial number of the unit.")]
    [InlineData(InventoryItemKind.Serialized, 2, 7, "A serialized unit moves one at a time.")]
    [InlineData(InventoryItemKind.Consumable, 1, 7, "Consumables have no serial number.")]
    [InlineData(InventoryItemKind.Consumable, 0, null, "Quantity must be between 0.01 and 1000000.00.")]
    public void Serial_and_quantity_rules_are_enforced(
        InventoryItemKind kind, int quantity, int? unitId, string expectedMessage)
    {
        var error = Assert.Throws<DomainException>(
            () => StockMovement.Create(In, 1, kind, quantity, null, 1, unitId));

        Assert.Equal(expectedMessage, error.Message);
    }

    [Fact]
    public void On_hand_is_derived_from_the_movements()
    {
        StockMovement[] movements =
        [
            Cable(In, null, 1, 100),
            Cable(Transfer, 1, 2, 30),
            Cable(Out, 2, null, 5),
            Cable(Damaged, 1, null, 2),
            Cable(Return, null, 1, 1),
        ];

        Assert.Equal(69m, StockLevels.OnHandAt(movements, 1));
        Assert.Equal(25m, StockLevels.OnHandAt(movements, 2));
    }

    [Fact]
    public void Exactly_the_quantity_on_hand_can_be_used()
    {
        StockLevels.EnsureAvailable(10m, 10m, "Drop cable");
    }

    [Fact]
    public void Stock_can_never_go_negative()
    {
        var error = Assert.Throws<DomainException>(
            () => StockLevels.EnsureAvailable(5m, 10.5m, "Drop cable"));

        Assert.Equal("Not enough stock of Drop cable: 5 on hand, 10.5 needed.", error.Message);
    }
}