using System.Collections.Generic;

// Bản tổng hợp tại thời điểm mở hoặc làm mới nhà chính; sửa dữ liệu này không thay đổi mô hình đang chơi.
public sealed class FarmOverviewData
{
    public int Balance;
    public int MoneyGoal;
    public float MoneyProgress;
    public int CurrentDay;
    public int MaxDay;
    // Có tính ngày hiện tại theo quy tắc của WinConditionManager.
    public int RemainingDays;
    public int TotalPlotCount;
    public int PlantedCropCount;
    public int MatureCropCount;
    public int TotalAnimalCount;
    public Dictionary<AnimalType, int> AnimalCounts = new Dictionary<AnimalType, int>();
    public Dictionary<AnimalType, int> AdultCounts = new Dictionary<AnimalType, int>();
    // Sức chứa tối đa của từng chuồng/ao, không phải số chỗ trống còn lại.
    public Dictionary<AnimalType, int> PenCapacities = new Dictionary<AnimalType, int>();
}
