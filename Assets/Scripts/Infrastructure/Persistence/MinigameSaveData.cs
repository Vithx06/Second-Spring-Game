using System;
using System.Collections.Generic;
using SecondSpring.Application.Services;
using SecondSpring.Domain.Minigames;
using SecondSpring.Domain.Time;

namespace SecondSpring.Infrastructure.Persistence
{
    [Serializable]
    public sealed class MinigameSaveData
    {
        [Serializable]
        public struct RewardEntry
        {
            public MinigameReward Item;
            public int Quantity;
        }

        // Dùng cờ và mảng để Unity có thể ghi đầy đủ dữ liệu vào JSON.
        public int Day;
        public int Hour;
        public bool HasInvitation;
        public MinigameType Invitation;
        public RewardEntry[] PendingRewards;

        internal static MinigameSaveData Capture(MinigameManager manager, GameClock clock)
        {
            if (!manager.CanSave)
                throw new InvalidOperationException("Không thể lưu giữa lượt chơi hoặc khi ván đã dừng.");

            var rewards = new RewardEntry[manager.PendingRewards.Count];
            int i = 0;
            foreach (var pair in manager.PendingRewards)
                rewards[i++] = new RewardEntry { Item = pair.Key, Quantity = pair.Value };

            return new MinigameSaveData
            {
                Day = clock.Day,
                Hour = clock.Hour,
                HasInvitation = manager.CurrentInvitation.HasValue,
                Invitation = manager.CurrentInvitation.GetValueOrDefault(),
                PendingRewards = rewards
            };
        }

        internal bool TryRestore(MinigameManager manager, GameClock clock)
        {
            if (!manager.CanSave || Day != clock.Day || Hour != clock.Hour || Day > 365
                || PendingRewards == null || (HasInvitation && MinigameManager.InvitationAt(Hour) != Invitation))
                return false;

            // Tối đa hai lượt thắng mỗi ngày, mỗi lượt nhận ba đơn vị.
            var pending = new Dictionary<MinigameReward, int>();
            int total = 0;
            foreach (var entry in PendingRewards)
            {
                if (!Enum.IsDefined(typeof(MinigameReward), entry.Item) || pending.ContainsKey(entry.Item)
                    || entry.Quantity <= 0 || entry.Quantity > Day * 6 - total) return false;
                pending.Add(entry.Item, entry.Quantity);
                total += entry.Quantity;
            }

            manager.Restore(HasInvitation ? Invitation : (MinigameType?)null, pending);
            return true;
        }
    }
}
