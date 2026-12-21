using System;
using SecondSpring.Application.Interfaces;
using SecondSpring.Domain.Animals;
using SecondSpring.Domain.Time;

namespace SecondSpring.Application.Services
{
    public sealed class AnimalPurchaseService
    {
        private readonly AnimalPenRegistry _registry;
        private readonly IAnimalStore _store;
        private readonly GameClock _clock;

        public AnimalPurchaseService(AnimalPenRegistry registry, IAnimalStore store, GameClock clock)
        {
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        }

        public AnimalPurchaseResult BuyAnimal(AnimalType type, int quantity, int unitPrice)
        {
            if (quantity <= 0) return AnimalPurchaseResult.InvalidQuantity;
            if (_clock.IsStopped || _clock.Day > 365 || !_registry.TryGetPen(type, out var pen) || unitPrice <= 0
                || quantity > int.MaxValue - _registry.NextId || unitPrice > int.MaxValue / quantity)
                return AnimalPurchaseResult.TransactionFailed;

            // Chỉ trừ tiền khi cả đàn mới đều có chỗ trong chuồng.
            if (!pen.CanAdd(quantity)) return AnimalPurchaseResult.PenFull;
            if (!_store.TrySpend(unitPrice * quantity)) return AnimalPurchaseResult.NotEnoughMoney;

            _registry.AddNewborns(pen, quantity);
            return AnimalPurchaseResult.Success;
        }
    }
}
