using IspManager.Domain.Common;
using System.Globalization;

namespace IspManager.Domain.Inventory;
public static class StockLevels
{
    public static decimal OnHandAt(IEnumerable<StockMovement> movements, int locationId) =>
        movements.Sum(movement =>
            (movement.ToLocationId == locationId ? movement.Quantity : 0m)
            - (movement.FromLocationId == locationId ? movement.Quantity : 0m));

    public static void EnsureAvailable(decimal onHand, decimal requested, string itemName)
    {
        if (requested > onHand)
        {
            throw new DomainException(string.Create(
                CultureInfo.InvariantCulture,
                $"Not enough stock of {itemName}: {onHand:0.##} on hand, {requested:0.##} needed."));
        }
    }
}