using System;

// Dữ liệu một mặt hàng: giá và quyền mua/bán; không tự trừ kho hoặc tiền.
public sealed class ShopOffer
{
    public ItemDefinition Item { get; }
    public int BuyPrice { get; }
    public int SellPrice { get; }
    public bool CanBuy { get; }
    public bool CanSell { get; }

    public ShopOffer(ItemDefinition item, int buyPrice, int sellPrice, bool canBuy, bool canSell)
    {
        Item = item ?? throw new ArgumentNullException(nameof(item));
        if (buyPrice < 0 || sellPrice < 0 || (!canBuy && !canSell)
            || (canBuy && buyPrice == 0) || (canSell && sellPrice == 0))
            throw new ArgumentException("Invalid shop prices or trade directions.");
        BuyPrice = buyPrice;
        SellPrice = sellPrice;
        CanBuy = canBuy;
        CanSell = canSell;
    }
}
