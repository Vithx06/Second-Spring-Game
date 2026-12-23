using SecondSpring.Domain.Inventory;
using System;
using SecondSpring.Application.Services;
using SecondSpring.Domain.Minigames;

namespace SecondSpring.UnityGame
{
    public sealed class MinigameController
    {
        private (double X, double Y)? _previous;
        public MinigameManager Manager { get; }

        public MinigameController(MinigameManager manager)
        {
            Manager = manager ?? throw new ArgumentNullException(nameof(manager));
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
            if (Manager.ActiveMinigame == null && Manager.LastResult?.RewardItem is ItemType item)
                Manager.ClaimReward(item);
        }

        public int ClaimAll()
        {
            int received = 0;
            foreach (var item in new System.Collections.Generic.List<ItemType>(Manager.PendingRewards.Keys))
                received += Manager.ClaimQuantity(item);
            return received;
        }
    }
}
