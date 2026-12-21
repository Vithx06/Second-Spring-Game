using System;
using System.Linq;
using SecondSpring.Domain.Time;
using SecondSpring.Infrastructure;
using SecondSpring.Infrastructure.Persistence;

namespace SecondSpring.Application.Services
{
    // Lưu chính đơn đã chọn trong ván để khi tải không đổi mặt hàng hoặc trả tiền lần nữa.
    public sealed class DailyOrderService : IGameTimeListener, IDisposable
    {
        public const int Quantity = 10;
        private static readonly Product[] Offers = Product.All.Where(p => p.Sell > 0).ToArray();
        private readonly GameClock _clock;
        private readonly AnimalStore _store;
        private readonly Random _random = new Random();
        public Product Item { get; private set; }
        public bool Completed { get; private set; }
        public int Reward => Quantity * 2 * Item.Sell;

        public DailyOrderService(GameClock clock, AnimalStore store)
        {
            _clock = clock;
            _store = store;
            Item = Offers[_random.Next(Offers.Length)];
            _clock.Subscribe(this);
        }

        public void OnDayChanged(int day)
        {
            Item = Offers[_random.Next(Offers.Length)];
            Completed = false;
        }

        public void OnHourChanged(int day, int hour) { }
        public void OnTimeElapsed(float elapsedGameHours) { }
        public void Dispose() => _clock.Unsubscribe(this);

        public bool Deliver()
        {
            if (_clock.IsStopped || Completed) return false;
            // Khóa đơn trước khi ví phát thông báo để không giao trùng trong cùng giao dịch.
            Completed = true;
            if (_store.SellProduct(Item.Icon, Quantity, Item.Sell * 2)) return true;
            Completed = false;
            return false;
        }

        public DailyOrderSaveData CaptureState() => new DailyOrderSaveData
        {
            Day = _clock.Day, Item = Item.Icon, Reward = Reward, Completed = Completed
        };

        public bool TryRestoreState(DailyOrderSaveData data)
        {
            if (data == null || data.Day != _clock.Day) return false;
            var item = Product.Find(data.Item);
            if (item == null || item.Sell <= 0 || data.Reward != Quantity * 2 * item.Sell) return false;
            Item = item;
            Completed = data.Completed;
            return true;
        }
    }
}
