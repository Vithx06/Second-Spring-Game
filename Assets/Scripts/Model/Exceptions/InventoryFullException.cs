using System;

// Báo kho không đủ chỗ cho số lượng của một loại vật phẩm.
public sealed class InventoryFullException : BusinessException
{
    public ItemType ItemType { get; }
    public int RequestedQuantity { get; }
    public int RemainingCapacity { get; }

    // Giữ lượng cần nhập và chỗ còn lại, không thực hiện nhập kho một phần tại đây.
    public InventoryFullException(ItemType itemType, int requestedQuantity, int remainingCapacity, Exception innerException = null)
        : base($"Kho không đủ chỗ cho {requestedQuantity} {itemType}; còn chứa được {remainingCapacity}.", innerException)
    {
        ItemType = itemType;
        RequestedQuantity = requestedQuantity;
        RemainingCapacity = remainingCapacity;
    }
}
