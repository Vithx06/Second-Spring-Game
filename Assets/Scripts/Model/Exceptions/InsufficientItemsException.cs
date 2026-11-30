using System;

// Báo thiếu đúng loại hạt giống, thức ăn, phân bón hoặc hàng cần dùng.
public sealed class InsufficientItemsException : BusinessException
{
    public ItemType ItemType { get; }
    public int RequiredQuantity { get; }
    public int AvailableQuantity { get; }

    // Giữ loại vật phẩm và lượng cần/có để Controller có thể trình bày thông báo phù hợp.
    public InsufficientItemsException(ItemType itemType, int requiredQuantity, int availableQuantity, Exception innerException = null)
        : base($"Không đủ vật phẩm {itemType}: cần {requiredQuantity}, hiện có {availableQuantity}.", innerException)
    {
        ItemType = itemType;
        RequiredQuantity = requiredQuantity;
        AvailableQuantity = availableQuantity;
    }
}
