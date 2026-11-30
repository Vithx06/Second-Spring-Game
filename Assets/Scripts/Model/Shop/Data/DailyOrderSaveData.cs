using System;

// DTO chỉ chở dữ liệu lưu/tải, không thực hiện giao dịch.
[Serializable]
public sealed class DailyOrderSaveData
{
    public int Day;
    public ItemType ItemType;
    public int RewardAmount;
    public bool IsCompleted;
}
