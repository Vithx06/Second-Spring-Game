using System;
using SecondSpring.Application;
using SecondSpring.Application.Data;
using SecondSpring.Application.Interfaces;
using SecondSpring.Application.Services;
using SecondSpring.Domain.MainHouse;
using SecondSpring.Domain.Time;

namespace SecondSpring.UnityGame
{
    public sealed class FarmSessionController : IDisposable
    {
        public FarmSession Current { get; private set; }
        public AnimalController Animals { get; private set; }
        public MinigameController Minigames { get; private set; }
        public SaveManager Saves { get; }

        private readonly string[] _ids;

        public FarmSessionController(GameClock clock, string[] ids, ISaveRepository repository)
        {
            _ids = (string[])ids.Clone();
            Saves = new SaveManager(repository, CanSave, () => SaveManager.CaptureState(Current), TryRestoreState);
            BindSession(new FarmSession(clock, _ids, saves: Saves));
        }

        private void BindSession(FarmSession session)
        {
            var animals = new AnimalController(session.Pens, session.Animals);
            var minigames = new MinigameController(session.Minigames);
            Current = session;
            Animals = animals;
            Minigames = minigames;
        }

        private bool CanSave() => Current.Conditions.Status == GameStatus.Playing
            && Current.Minigames.CanSave;

        private bool TryRestoreState(SaveGame data)
        {
            var clock = data.Clock?.Restore();
            if (clock == null || clock.Day > WinConditionManager.MaxDay || data.Plots == null
                || !Enum.IsDefined(typeof(GameStatus), data.Status)) return false;

            // Dịch vụ tạm dùng đồng hồ và ví riêng để không làm thay đổi ván đang chơi.
            var next = new FarmSession(clock, _ids, Current.Conditions.MoneyGoal, Saves);
            try
            {
                if (!SaveManager.RestoreState(next, data)) return false;

                var previous = Current;
                BindSession(next);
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
