using SecondSpring.Domain.Inventory;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System;

namespace SecondSpring.Domain.Minigames
{
    [DataContract]
    public sealed class MinigameSaveData
    {
        [Serializable]
        public struct RewardEntry
        {
            public ItemType Item;
            public int Quantity;
        }

        [DataMember(IsRequired = true)] public int Day;
        [DataMember(IsRequired = true)] public int Hour;
        public MinigameType? CurrentInvitation { get; set; }
        public Dictionary<ItemType, int> PendingRewards { get; set; }

        // Chỉ ghép lời mời sau khi đọc đủ cả cờ và loại trò.
        [DataMember(IsRequired = true)] private bool HasInvitation;
        [DataMember(IsRequired = true)] private MinigameType Invitation;
        [DataMember(Name = "PendingRewards", IsRequired = true)] private RewardEntry[] _entries;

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
            if (!Enum.IsDefined(typeof(MinigameType), Invitation))
                throw new SerializationException("Loại minigame không hợp lệ.");
            CurrentInvitation = HasInvitation ? Invitation : null;
            if (_entries == null) return;
            PendingRewards = new Dictionary<ItemType, int>();
            foreach (var entry in _entries)
            {
                if (PendingRewards.ContainsKey(entry.Item)) throw new SerializationException("Trùng loại thưởng.");
                PendingRewards.Add(entry.Item, entry.Quantity);
            }
        }
    }
}
