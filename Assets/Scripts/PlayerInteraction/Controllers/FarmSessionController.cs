using System;
using SecondSpring.Application.Data;
using SecondSpring.Application.Interfaces;
using SecondSpring.Application.Services;
using SecondSpring.Domain.MainHouse;
using SecondSpring.Domain.Time;

namespace SecondSpring.UnityGame
{
    public sealed class FarmSessionController : IDisposable
    {
        private readonly IFarmPlotStorage _plots;
        public FarmSession Current { get; private set; }
        public ISaveActions Saves { get; }

        public FarmSessionController(GameClock clock, IFarmPlotStorage plots, ISaveRepository repository)
        {
            _plots = plots ?? throw new ArgumentNullException(nameof(plots));
            Saves = new SaveManager(repository, CanSave, () => SaveManager.CaptureState(Current, _plots), TryRestoreState);
            Current = new FarmSession(clock, plots, saves: Saves);
        }

        private bool CanSave() => Current.Conditions.Status == GameStatus.Playing
            && Current.Minigames.Manager.CanSave;

        private bool TryRestoreState(SaveGame data)
        {
            var clock = data.Clock?.Restore();
            if (clock == null || clock.Day > WinConditionManager.MaxDay || data.Plots == null
                || !Enum.IsDefined(typeof(GameStatus), data.Status)) return false;

            // Dịch vụ tạm dùng đồng hồ và ví riêng để không làm thay đổi ván đang chơi.
            var next = new FarmSession(clock, _plots, Current.Conditions.MoneyGoal, Saves);
            try
            {
                if (!SaveManager.RestoreState(next, data, _plots)) return false;

                var previous = Current;
                Current = next;
                previous.Dispose();
                return true;
            }
            finally
            {
                if (Current != next) next.Dispose();
            }
        }

        public void Dispose() => Current.Dispose();
    }
}
