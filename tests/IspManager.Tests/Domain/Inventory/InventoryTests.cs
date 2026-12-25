using IspManager.Domain.Common;
using IspManager.Domain.Inventory;

namespace IspManager.Tests.Domain.Inventory;

public class InventoryTests
{
    private static InventoryItem Cable() =>
        InventoryItem.Create("Drop cable", InventoryItemKind.Consumable, "m", 100m);

    private static SerializedUnit Unit() => SerializedUnit.Receive(1, "sn-001", null, 1);

    private static SerializedUnit DeployedUnit()
    {
        var unit = Unit();
        unit.Deploy(5, EquipmentOwnership.CompanyOwned);
        return unit;
    }

    // ---- Items ----

    [Fact]
    public void An_item_is_created_active_with_trimmed_text()
    {
        var item = InventoryItem.Create(" Drop cable ", InventoryItemKind.Consumable, " m ", 100m);

        Assert.Equal("Drop cable", item.Name);
        Assert.Equal("m", item.UnitOfMeasure);
        Assert.Equal(InventoryItemKind.Consumable, item.Kind);
        Assert.Equal(100m, item.ReorderLevel);
        Assert.True(item.IsActive);
    }

    [Fact]
    public void A_refused_item_change_leaves_it_untouched()
    {
        var item = Cable();

        var error = Assert.Throws<DomainException>(() => item.ChangeDetails("Changed", "m", -1m));

        Assert.Equal("Reorder level must be between 0 and 1000000.", error.Message);
        Assert.Equal("Drop cable", item.Name);
    }

    [Theory]
    [InlineData(100, 101, false)]
    [InlineData(100, 100, true)]
    [InlineData(100, 0, true)]
    [InlineData(0, 0, false)]
    public void Low_stock_means_at_or_below_the_reorder_level(int reorderLevel, int onHand, bool expected)
    {
        var item = InventoryItem.Create("Cable", InventoryItemKind.Consumable, "m", reorderLevel);

        Assert.Equal(expected, item.IsLowStock(onHand));
    }

    // ---- Locations ----

    [Fact]
    public void A_location_is_the_warehouse_or_belongs_to_a_technician()
    {
        var warehouse = StockLocation.MainWarehouse("Main warehouse");
        var carried = StockLocation.ForTechnician("Ben's stock", 3);

        Assert.True(warehouse.IsMainWarehouse);
        Assert.False(carried.IsMainWarehouse);
        Assert.Equal(3, carried.TechnicianUserId);
    }

    [Fact]
    public void The_main_warehouse_cannot_be_deactivated()
    {
        var warehouse = StockLocation.MainWarehouse("Main warehouse");

        var error = Assert.Throws<DomainException>(() => warehouse.Deactivate());

        Assert.Equal("The main warehouse cannot be deactivated.", error.Message);
        Assert.True(warehouse.IsActive);
    }

    // ---- Serialized units ----

    [Fact]
    public void A_received_unit_is_in_stock_with_normalized_numbers()
    {
        var unit = SerializedUnit.Receive(1, " sn-001 ", "aa-bb-cc-dd-ee-ff", 2);

        Assert.Equal("SN-001", unit.SerialNumber);
        Assert.Equal("AA:BB:CC:DD:EE:FF", unit.MacAddress);
        Assert.Equal(SerializedUnitState.InStock, unit.State);
        Assert.Equal(2, unit.StockLocationId);
        Assert.Null(unit.CustomerId);
    }

    [Fact]
    public void Deploying_moves_the_unit_to_the_customer_and_returning_brings_it_back()
    {
        var unit = DeployedUnit();

        Assert.Equal(SerializedUnitState.Deployed, unit.State);
        Assert.Equal(5, unit.CustomerId);
        Assert.Equal(EquipmentOwnership.CompanyOwned, unit.Ownership);
        Assert.Null(unit.StockLocationId);

        unit.ReturnToStock(2);

        Assert.Equal(SerializedUnitState.InStock, unit.State);
        Assert.Equal(2, unit.StockLocationId);
        Assert.Null(unit.CustomerId);
        Assert.Null(unit.Ownership);
    }

    [Fact]
    public void A_unit_can_be_transferred_damaged_and_repaired()
    {
        var unit = Unit();

        unit.TransferTo(2);
        unit.MarkDamaged();
        Assert.Equal(SerializedUnitState.Damaged, unit.State);
        Assert.Equal(2, unit.StockLocationId);

        unit.MarkRepaired();
        Assert.Equal(SerializedUnitState.InStock, unit.State);
    }

    [Fact]
    public void A_deployed_unit_cannot_be_deployed_again()
    {
        var unit = DeployedUnit();

        var error = Assert.Throws<DomainException>(() => unit.Deploy(6, EquipmentOwnership.CompanyOwned));

        Assert.Equal("Unit SN-001 cannot be deployed because it is deployed.", error.Message);
        Assert.Equal(5, unit.CustomerId);
    }

    [Fact]
    public void A_retired_unit_can_never_be_used_again()
    {
        var unit = DeployedUnit();
        unit.Retire();

        var error = Assert.Throws<DomainException>(() => unit.ReturnToStock(1));
        Assert.Throws<DomainException>(() => unit.Retire());

        Assert.Equal("Unit SN-001 cannot be returned to stock because it is retired.", error.Message);
        Assert.Null(unit.CustomerId);
        Assert.Null(unit.StockLocationId);
    }

    [Fact]
    public void Transferring_to_the_same_location_is_refused()
    {
        var error = Assert.Throws<DomainException>(() => Unit().TransferTo(1));

        Assert.Equal("The unit is already at that location.", error.Message);
    }

    [Theory]
    [InlineData(0, "SN", 1, "Item is required.")]
    [InlineData(1, " ", 1, "Serial number is required.")]
    [InlineData(1, "SN", 0, "Stock location is required.")]
    public void A_bad_receipt_is_refused(int itemId, string serial, int locationId, string expectedMessage)
    {
        var error = Assert.Throws<DomainException>(
            () => SerializedUnit.Receive(itemId, serial, null, locationId));

        Assert.Equal(expectedMessage, error.Message);
    }
}