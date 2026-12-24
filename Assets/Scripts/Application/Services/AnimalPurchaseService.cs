using SecondSpring.Application.Interfaces;
using SecondSpring.Domain.Wallet;
using System;
using SecondSpring.Domain.Animals;
using SecondSpring.Domain.Time;

namespace SecondSpring.Application.Services
{
    public sealed class AnimalPurchaseService : IAnimalPurchaseService
    {
        private readonly AnimalPenRegistry _registry;
        private readonly IWallet _wallet;
        private readonly GameClock _clock;

        public AnimalPurchaseService(AnimalPenRegistry registry, IWallet wallet, GameClock clock)
        {
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        }

        private IAnimalCreator ResolveCreator(AnimalDefinition definition)
        {
            foreach (var creator in _registry.Creators)
                if (creator.CanCreate(definition)) return creator;
            return null;
        }

        public AnimalPurchaseResult BuyAnimal(AnimalType type, int quantity, int unitPrice)
        {
            if (quantity <= 0) return AnimalPurchaseResult.InvalidQuantity;
            if (_clock.IsStopped || _clock.Day > WinConditionManager.MaxDay
                || !_registry.TryGetPen(type, out var pen) || unitPrice <= 0
                || quantity > int.MaxValue - _registry.NextId || unitPrice > int.MaxValue / quantity)
                return AnimalPurchaseResult.TransactionFailed;

            // Chỉ trừ tiền khi cả đàn mới đều có chỗ trong chuồng.
            if (!pen.CanAdd(quantity)) return AnimalPurchaseResult.PenFull;
            var creator = ResolveCreator(pen.Definition);
            if (creator == null) return AnimalPurchaseResult.TransactionFailed;
            return _registry.AddNewborns(pen, quantity, creator, () => _wallet.TrySpend(unitPrice * quantity));
        }
    }
}
