using System.Collections.Generic;

namespace SecondSpring.Domain.Inventory
{
    public interface IInventory
    {
        int GetQuantity(ItemType type);
        IReadOnlyList<ItemStack> GetItems();
        int GetMaxQuantity(ItemType type);
        int GetRemainingCapacity(ItemType type);
        bool CanAdd(ItemType type, int quantity);
        bool TryAdd(ItemType type, int quantity);
        bool TryRemove(ItemType type, int quantity);
    }
}
