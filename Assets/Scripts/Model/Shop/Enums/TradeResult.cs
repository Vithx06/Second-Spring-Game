public enum TradeResult
{
    Success, // Giao dịch hoàn tất
    InvalidQuantity, // Số lượng không hợp lệ
    OfferNotFound, // Không tìm thấy mặt hàng hoặc loại con giống
    NotBuyable, // Mặt hàng không được mua
    NotSellable, // Mặt hàng không được bán
    NotEnoughMoney, // Ví không đủ tiền
    NotEnoughItems, // Kho không đủ vật phẩm
    InventoryFull, // Loại vật phẩm đã hết chỗ trong kho
    PenFull, // Chuồng hoặc ao không đủ chỗ
    TransactionFailed, // Không thể hoàn tất, ván đã dừng hoặc chưa nối dịch vụ cần thiết
    OrderUnavailable // Đơn đã giao hoặc không thuộc ngày hiện tại
}
