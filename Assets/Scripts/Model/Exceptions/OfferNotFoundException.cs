using System;

// Báo danh mục chợ không có vật phẩm hoặc con giống được yêu cầu.
public sealed class OfferNotFoundException : BusinessException
{
    public ItemType? ItemType { get; }
    public AnimalType? AnimalType { get; }

    // Xác định mặt hàng vật phẩm không tìm thấy trong danh mục.
    public OfferNotFoundException(ItemType itemType, Exception innerException = null)
        : base($"Không tìm thấy mặt hàng {itemType} trong chợ.", innerException)
    {
        ItemType = itemType;
    }

    // Xác định con giống không tìm thấy, phân biệt với mặt hàng vật phẩm.
    public OfferNotFoundException(AnimalType animalType, Exception innerException = null)
        : base($"Không tìm thấy con giống {animalType} trong chợ.", innerException)
    {
        AnimalType = animalType;
    }
}
