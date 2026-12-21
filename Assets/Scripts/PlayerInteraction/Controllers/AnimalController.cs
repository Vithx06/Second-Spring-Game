using System;
using SecondSpring.Application.Services;
using SecondSpring.Domain.Animals;
using SecondSpring.Domain.Time;
using SecondSpring.Infrastructure;
using SecondSpring.Infrastructure.Persistence;

namespace SecondSpring.UnityGame
{
    // Các giao diện trong cùng một ván dùng chung đàn, kho và ví.
    public sealed class AnimalController : IDisposable
    {
        private readonly GameClock _clock;
        public AnimalPenRegistry Registry { get; }
        public AnimalStore Store { get; }
        public AnimalService Service { get; }
        public AnimalPurchaseService Purchases { get; }

        public AnimalController(GameClock clock, AnimalStore store = null)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            Store = store ?? new AnimalStore();
            Registry = new AnimalPenRegistry(clock.Day);
            Service = new AnimalService(clock, Registry, Store);
            Purchases = new AnimalPurchaseService(Registry, Store, clock);
        }

        public AnimalHerdSaveData CaptureHerd() => AnimalHerdSaveData.Capture(Registry);

        // Đồng hồ cần được khôi phục trước đàn để kiểm tra ngày và giờ cho ăn.
        public bool TryRestoreHerd(AnimalHerdSaveData data) =>
            data != null && data.TryRestore(Registry, _clock.Day, _clock.Hour);

        public void Dispose() => Service.Dispose();
    }
}
