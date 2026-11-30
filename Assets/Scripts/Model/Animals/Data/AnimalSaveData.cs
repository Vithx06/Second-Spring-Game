using System;

// Loại con được xác định từ chuồng chứa nó khi khôi phục đàn.
[Serializable]
public sealed class AnimalSaveData
{
    public int Id;
    public int Age;
    public int GrowthProgress;
    public int? ProductionProgress;
}
