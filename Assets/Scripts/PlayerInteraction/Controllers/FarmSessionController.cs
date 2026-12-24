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
            Saves = new SaveManager(repository, clock.Settings, CanSave, () => SaveManager.CaptureState(Current), TryRestoreState);
            BindSession(new FarmSession(clock, _ids, saves: Saves));
        }

        private void BindSession(FarmSession session)
        {
            var animals = new AnimalController(session);
            var minigames = new MinigameController(session.Minigames);
            Current = session;
            Animals = animals;
            Minigames = minigames;
        }

        private bool CanSave() => Current.Conditions.Status == GameStatus.Playing
            && Current.Minigames.CanSave;

        private bool TryRestoreState(SaveGame data, GameClock clock)
        {
            // Dịch vụ tạm dùng đồng hồ và ví riêng để không làm thay đổi ván đang chơi.
            var next = new FarmSession(clock, _ids, Saves);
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
