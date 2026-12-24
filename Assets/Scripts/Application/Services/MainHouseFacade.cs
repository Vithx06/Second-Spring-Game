using SecondSpring.Domain.Wallet;
using System.Collections.Generic;
using System;
using SecondSpring.Application.Data;
using SecondSpring.Domain.Animals;
using SecondSpring.Domain.Farming;
using SecondSpring.Domain.Inventory;
using SecondSpring.Domain.Time;

namespace SecondSpring.Application.Services
{
    public sealed class MainHouseFacade
    {
        private static readonly AnimalType[] Species = (AnimalType[])Enum.GetValues(typeof(AnimalType));
        private readonly IFarmingQuery _plots;
        private readonly IAnimalQuery _animals;
        private readonly IWallet _wallet;
        private readonly IInventory _inventory;
        private readonly GameClock _clock;
        private readonly WinConditionManager _conditions;
        private readonly SaveManager _saveManager;

        public MainHouseFacade(IFarmingQuery plots, IAnimalQuery animals, IWallet wallet,
            IInventory inventory, GameClock clock, WinConditionManager conditions, SaveManager saveManager)
        {
            _plots = plots;
            _animals = animals;
            _wallet = wallet;
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _clock = clock;
            _conditions = conditions;
            _saveManager = saveManager;
        }

        // Đọc lại số liệu khi vẽ vì nông trại vẫn hoạt động trong lúc mở nhà chính.
        public FarmOverviewData GetOverview()
        {
            int adults = 0;
            int itemCount = 0;
            foreach (var stack in _inventory.GetItems())
                itemCount += stack.Quantity;
            var counts = new Dictionary<AnimalType, int>();
            var adultCounts = new Dictionary<AnimalType, int>();
            var capacities = new Dictionary<AnimalType, int>();
            foreach (var type in Species)
            {
                counts[type] = _animals.GetOwnedCount(type);
                adultCounts[type] = _animals.GetAdultCount(type);
                capacities[type] = _animals.GetCapacity(type);
                adults += adultCounts[type];
            }
            return new FarmOverviewData(_wallet.Balance, _conditions.GetMoneyGoal(), _clock.GetCurrentDay(),
                _conditions.GetMaxDay(), _plots.GetTotalPlotCount(), _plots.GetPlantedCropCount(),
                _plots.GetMatureCropCount(), _animals.GetTotalAnimalCount(), adults, itemCount,
                _conditions.GetMoneyProgress(), _conditions.GetRemainingDays(), counts, adultCounts, capacities);
        }

        public int GetSpeedMultiplier() => _clock.SpeedMultiplier;
        public bool SetSpeed(int multiplier) => !_clock.IsStopped && _clock.SetSpeed(multiplier);

        public bool HasSaveGame() => _saveManager?.HasSaveGame() == true;
        public (DateTime savedAt, int day, int balance)? GetSaveInfo() => _saveManager?.GetSaveInfo();
        public bool SaveGame() => SaveWithResult() == SaveResult.Success;

        public SaveResult SaveWithResult(bool overwrite = false) => _saveManager?.SaveWithResult(overwrite) ?? SaveResult.Blocked;
    }
}
