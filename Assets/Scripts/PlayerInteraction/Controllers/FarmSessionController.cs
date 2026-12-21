using System;
using SecondSpring.Application.Interfaces;
using SecondSpring.Application.Services;
using SecondSpring.Domain.MainHouse;
using SecondSpring.Domain.Time;
using SecondSpring.Infrastructure.Persistence;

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
            Saves = new SaveManager(repository, CanSave, CaptureState, TryRestoreState);
            Current = new FarmSession(clock, plots, saves: Saves);
        }

        private bool CanSave() => Current.Conditions.Status == GameStatus.InProgress
            && Current.Minigames.Manager.CanSave;

        private SaveGame CaptureState() => new SaveGame
        {
            Status = Current.Conditions.Status,
            Balance = Current.Store.Balance,
            InventoryItems = Current.Store.CaptureItems(),
            Clock = GameClockSaveData.Capture(Current.Clock),
            Pens = Current.Animals.CaptureHerd(),
            Minigame = Current.Minigames.CaptureState(),
            DailyOrder = Current.Order.CaptureState(),
            Plots = _plots.CapturePlots()
        };

        private bool TryRestoreState(SaveGame data)
        {
            var clock = data.Clock?.Restore();
            if (clock == null || clock.Day > WinConditionManager.MaxDay || data.Plots == null
                || !Enum.IsDefined(typeof(GameStatus), data.Status)) return false;

            // Dịch vụ tạm dùng đồng hồ và ví riêng để không làm thay đổi ván đang chơi.
            var next = new FarmSession(clock, _plots, Current.Conditions.MoneyGoal, Saves);
            try
            {
                if (!next.Store.TryRestore(data.Balance, data.InventoryItems)
                    || !next.Animals.TryRestoreHerd(data.Pens)
                    || !next.Minigames.TryRestoreState(data.Minigame)
                    || !next.Order.TryRestoreState(data.DailyOrder)) return false;

                next.Conditions.EvaluateRestoredState(data.Status);
                if (!_plots.TryRestorePlots(data.Plots)) return false;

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
