using SecondSpring.Infrastructure;
using SecondSpring.Infrastructure.Persistence;

namespace SecondSpring.Application.Services
{
    // Chuyển đơn của chợ sang định dạng bản lưu cũ, không tạo thêm đơn thứ hai.
    public sealed class DailyOrderService
    {
        private readonly ShopFacade _shop;
        public DailyOrderService(ShopFacade shop) => _shop = shop;
        public bool Completed => _shop.GetDailyOrder().IsCompleted;
        public bool Deliver() => _shop.CompleteDailyOrder() == TradeResult.Success;

        public DailyOrderSaveData CaptureState()
        {
            var order = _shop.CaptureState();
            return new DailyOrderSaveData
            {
                Day = order.Day, Item = order.Item, Reward = order.RewardAmount,
                Completed = order.IsCompleted
            };
        }

        public bool TryRestoreState(DailyOrderSaveData data) =>
            data != null && _shop.TryRestoreState(new SecondSpring.Domain.Trading.DailyOrderSaveData
            {
                Day = data.Day, Item = data.Item, RewardAmount = data.Reward,
                IsCompleted = data.Completed
            });
    }
}
