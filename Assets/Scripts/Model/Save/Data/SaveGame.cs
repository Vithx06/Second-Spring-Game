using System;
using System.Collections.Generic;

// Ảnh chụp toàn ván; không giữ tham chiếu tới thực thể đang chơi và không tính thời gian ngoài trò chơi.
[Serializable]
public sealed class SaveGame
{
    public DateTime SavedAt;
    public List<FarmPlotSaveData> Plots;
    public List<AnimalPenSaveData> Pens;
    public Dictionary<ItemType, int> InventoryItems;
    public int Balance;
    public GameClockSaveData Clock;
    public MinigameSaveData Minigame;
    public GameStatus Status;
    public DailyOrderSaveData DailyOrder;
}
