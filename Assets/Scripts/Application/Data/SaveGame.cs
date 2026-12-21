using System.Collections.Generic;
using System.Globalization;
using System.Runtime.Serialization;
using System;
using SecondSpring.Domain.Animals;
using SecondSpring.Domain.MainHouse;
using SecondSpring.Domain.Minigames;
using SecondSpring.Domain.Time;
using SecondSpring.Infrastructure.Persistence;

namespace SecondSpring.Application.Data
{
    // Thiếu bất kỳ phần nào thì từ chối đọc thay vì tự tạo dữ liệu mặc định.
    [DataContract]
    public sealed class SaveGame
    {
        public const int CurrentVersion = 1;
        [DataMember(IsRequired = true)] public int Version = CurrentVersion;
        public DateTime SavedAt { get; set; }

        // Giữ chuỗi thời gian UTC của định dạng JSON phiên bản 1.
        [DataMember(Name = "SavedAt", IsRequired = true)]
        private string Timestamp
        {
            get => SavedAt.ToString("O", CultureInfo.InvariantCulture);
            set => SavedAt = DateTime.ParseExact(value, "O", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        }
        [DataMember(IsRequired = true)] public GameClockSaveData Clock;
        [DataMember(IsRequired = true)] public GameStatus Status;
        [DataMember(IsRequired = true)] public int Balance;
        [DataMember(IsRequired = true)] public Dictionary<string, int> InventoryItems;

        public List<AnimalPenSaveData> Pens { get; set; }
        public int NextAnimalId { get; set; }

        [DataMember(Name = "Pens", IsRequired = true)]
        private AnimalHerdSaveData Herd
        {
            get => Pens == null ? null : new AnimalHerdSaveData { NextId = NextAnimalId, Pens = Pens.ToArray() };
            set
            {
                if (value?.Pens == null) return;
                NextAnimalId = value.NextId;
                Pens = new List<AnimalPenSaveData>(value.Pens);
            }
        }
        [DataMember(IsRequired = true)] public FarmPlotSaveData[] Plots;
        [DataMember(IsRequired = true)] public DailyOrderSaveData DailyOrder;
        [DataMember(IsRequired = true)] public MinigameSaveData Minigame;
    }
}
