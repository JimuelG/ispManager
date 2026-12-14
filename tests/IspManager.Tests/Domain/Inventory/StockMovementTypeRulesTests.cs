using IspManager.Domain.Inventory;

namespace IspManager.Tests.Domain.Inventory;

public class StockMovementTypeRulesTests
{
    [Theory]
    [InlineData(StockMovementType.Damaged, true)]
    [InlineData(StockMovementType.Adjustment, true)]
    [InlineData(StockMovementType.In, false)]
    [InlineData(StockMovementType.Out, false)]
    [InlineData(StockMovementType.Transfer, false)]
    [InlineData(StockMovementType.Return, false)]
    public void Only_damaged_and_adjustment_movements_require_notes(StockMovementType type, bool expected) =>
        Assert.Equal(expected, type.RequiresNotes());
}