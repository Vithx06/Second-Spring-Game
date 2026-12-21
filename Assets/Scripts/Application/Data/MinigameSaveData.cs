using System.Collections.Generic;
using System.Runtime.Serialization;
using System;
using SecondSpring.Application.Services;
using SecondSpring.Domain.Minigames;
using SecondSpring.Domain.Time;

namespace SecondSpring.Application.Data
{
    [DataContract]
    public sealed class MinigameSaveData
    {
        [Serializable]
        public struct RewardEntry
        {
            public MinigameReward Item;
            public int Quantity;
        }

        [DataMember] public int Day;
        [DataMember] public int Hour;
        public MinigameType? CurrentInvitation { get; set; }
        public Dictionary<MinigameReward, int> PendingRewards { get; set; }

        // Giữ các trường JSON cũ. Chỉ ghép lời mời sau khi đọc đủ cả cờ và loại trò.
        [DataMember] private bool HasInvitation;
        [DataMember] private MinigameType Invitation;
        [DataMember(Name = "PendingRewards")] private RewardEntry[] _entries;

        [OnSerializing]
        private void WriteFields(StreamingContext context)
        {
            HasInvitation = CurrentInvitation.HasValue;
            Invitation = CurrentInvitation.GetValueOrDefault();
            if (PendingRewards == null) { _entries = null; return; }
            _entries = new RewardEntry[PendingRewards.Count];
            int index = 0;
            foreach (var pair in PendingRewards)
                _entries[index++] = new RewardEntry { Item = pair.Key, Quantity = pair.Value };
        }

        [OnDeserialized]
        private void ReadFields(StreamingContext context)
        {
            CurrentInvitation = HasInvitation ? Invitation : null;
            if (_entries == null) return;
            PendingRewards = new Dictionary<MinigameReward, int>();
            foreach (var entry in _entries)
            {
                if (PendingRewards.ContainsKey(entry.Item)) throw new SerializationException("Trùng loại thưởng.");
                PendingRewards.Add(entry.Item, entry.Quantity);
            }
        }

        internal static MinigameSaveData Capture(MinigameManager manager, GameClock clock)
        {
            if (!manager.CanSave)
                throw new InvalidOperationException("Không thể lưu giữa lượt chơi hoặc khi ván đã dừng.");

            return new MinigameSaveData
            {
                Day = clock.Day, Hour = clock.Hour, CurrentInvitation = manager.CurrentInvitation,
                PendingRewards = new Dictionary<MinigameReward, int>(manager.PendingRewards)
            };
        }

        internal bool TryRestore(MinigameManager manager, GameClock clock)
        {
            if (!manager.CanSave || Day != clock.Day || Hour != clock.Hour || Day > 365
                || PendingRewards == null || (CurrentInvitation.HasValue && MinigameManager.InvitationAt(Hour) != CurrentInvitation))
                return false;

            // Tối đa hai lượt thắng mỗi ngày, mỗi lượt nhận ba đơn vị.
            var pending = new Dictionary<MinigameReward, int>();
            int total = 0;
            foreach (var entry in PendingRewards)
            {
                if (entry.Key < MinigameReward.PoultryFeed || entry.Key > MinigameReward.FertilizerSpeed || pending.ContainsKey(entry.Key)
                    || entry.Value <= 0 || entry.Value > Day * 6 - total) return false;
                pending.Add(entry.Key, entry.Value);
                total += entry.Value;
            }

            manager.Restore(CurrentInvitation, pending);
            return true;
        }
    }
}
