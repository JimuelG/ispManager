namespace IspManager.Domain.Inventory;
public static class StockMovementTypeRules
{
    public static bool RequiresNotes(this StockMovementType type) =>
        type is StockMovementType.Damaged or StockMovementType.Adjustment;
}