using System;

// Loại con được xác định từ chuồng chứa nó khi khôi phục đàn.
[Serializable]
public sealed class AnimalSaveData
{
    public int Id;
    // Tuổi tăng mỗi ngày, còn tiến độ lớn chỉ tăng trong ngày được ăn.
    public int Age;
    public int GrowthProgress;
    // null với loài chỉ thu thịt/cá; bằng 0 vẫn có nghĩa với loài đang bắt đầu chu kỳ trứng/sữa.
    public int? ProductionProgress;
}
