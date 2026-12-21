using System;
using SecondSpring.Application.Interfaces;
using SecondSpring.Application.Data;
using SecondSpring.Application.Services;
using SecondSpring.Domain.Minigames;
using SecondSpring.Domain.Time;

namespace SecondSpring.UnityGame
{
    public sealed class MinigameController : IDisposable
    {
        private readonly GameClock _clock;
        private (double X, double Y)? _previous;
        public MinigameManager Manager { get; }

        public MinigameController(GameClock clock, IMinigameInventory inventory, Random random = null)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            Manager = new MinigameManager(clock, inventory, random);
        }

        public bool AcceptInvitation()
        {
            var invitation = Manager.CurrentInvitation;
            if (!invitation.HasValue || !Manager.StartSelected(invitation.Value)) return false;
            _previous = null;
            return true;
        }

        // Tọa độ đầu vào tính theo tỷ lệ chiều rộng và chiều cao của bàn.
        public void Step(double seconds, double x, double y, bool click)
        {
            var game = Manager.ActiveMinigame;
            if (game == null) return;

            MinigameInput? input = null;
            if (double.IsNaN(x) || double.IsNaN(y) || double.IsInfinity(x) || double.IsInfinity(y))
                _previous = null;
            else
            {
                double column = x * game.BoardSize;
                double row = y * game.BoardSize;
                input = new MinigameInput(column, row, click, _previous, game.BoardSize);
                _previous = (column, row);
            }

            Manager.Tick((float)seconds);
            if (input.HasValue) Manager.HandleInput(input.Value);
            if (Manager.ActiveMinigame == null && Manager.LastResult?.RewardItem is MinigameReward item)
                Manager.ClaimReward(item);
        }

        public int ClaimAll()
        {
            int received = 0;
            foreach (var item in new System.Collections.Generic.List<MinigameReward>(Manager.PendingRewards.Keys))
                received += Manager.ClaimQuantity(item);
            return received;
        }

        public MinigameSaveData CaptureState() => Manager.CaptureState();

        public bool TryRestoreState(MinigameSaveData data) =>
            data != null && data.TryRestore(Manager, _clock);

        public void Dispose() => Manager.Dispose();
    }
}
