using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using SecondSpring.Domain.MainHouse;

namespace SecondSpring.Infrastructure.Persistence
{
    // Thiếu bất kỳ phần nào thì từ chối đọc thay vì tự tạo dữ liệu mặc định.
    [DataContract]
    public sealed class SaveGame
    {
        public const int CurrentVersion = 1;
        [DataMember(IsRequired = true)] public int Version = CurrentVersion;
        [DataMember(IsRequired = true)] public string SavedAt;
        [DataMember(IsRequired = true)] public GameClockSaveData Clock;
        [DataMember(IsRequired = true)] public GameStatus Status;
        [DataMember(IsRequired = true)] public int Balance;
        [DataMember(IsRequired = true)] public Dictionary<string, int> InventoryItems;
        [DataMember(IsRequired = true)] public AnimalHerdSaveData Pens;
        [DataMember(IsRequired = true)] public FarmPlotSaveData[] Plots;
        [DataMember(IsRequired = true)] public DailyOrderSaveData DailyOrder;
        [DataMember(IsRequired = true)] public MinigameSaveData Minigame;
    }
}
