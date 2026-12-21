using System;
using SecondSpring.Application.Interfaces;
using SecondSpring.Domain.Animals;
using SecondSpring.Domain.MainHouse;
using SecondSpring.Domain.Time;

namespace SecondSpring.Application.Services
{
    public sealed class MainHouseFacade
    {
        private static readonly AnimalType[] Species = (AnimalType[])Enum.GetValues(typeof(AnimalType));
        private readonly IFarmingQuery _plots;
        private readonly IAnimalQuery _animals;
        private readonly IBalanceSource _wallet;
        private readonly GameClock _clock;
        private readonly WinConditionManager _conditions;
        private readonly ISaveActions _saves;

        public MainHouseFacade(IFarmingQuery plots, IAnimalQuery animals, IBalanceSource wallet,
            GameClock clock, WinConditionManager conditions, ISaveActions saves)
        {
            _plots = plots;
            _animals = animals;
            _wallet = wallet;
            _clock = clock;
            _conditions = conditions;
            _saves = saves;
        }

        // Đọc lại số liệu khi vẽ vì nông trại vẫn hoạt động trong lúc mở nhà chính.
        public FarmOverviewData GetOverview()
        {
            int adults = 0;
            foreach (var type in Species) adults += _animals.GetAdultCount(type);
            return new FarmOverviewData(_wallet.Balance, _conditions.MoneyGoal, _clock.Day,
                WinConditionManager.MaxDay, _plots.TotalPlotCount, _plots.PlantedCropCount,
                _plots.MatureCropCount, _animals.GetTotalAnimalCount(), adults);
        }

        public bool SetSpeed(int multiplier) => !_clock.IsStopped && _clock.SetSpeed(multiplier);

        public bool HasSave => _saves?.HasSave == true;
        public SaveResult SaveGame(bool overwrite = false) => _saves?.SaveGame(overwrite) ?? SaveResult.Blocked;
        public SaveResult LoadGame() => _saves?.LoadGame() ?? SaveResult.Blocked;
    }
}
