using System;

// Báo mặt hàng không hỗ trợ chiều mua hoặc bán được yêu cầu.
public sealed class TradeNotAllowedException : BusinessException
{
    public ItemType ItemType { get; }
    public bool IsBuying { get; }

    // Giữ mặt hàng và chiều giao dịch; true là mua, false là bán.
    public TradeNotAllowedException(ItemType itemType, bool isBuying, Exception innerException = null)
        : base($"Không được {(isBuying ? "mua" : "bán")} mặt hàng {itemType}.", innerException)
    {
        ItemType = itemType;
        IsBuying = isBuying;
    }
}
