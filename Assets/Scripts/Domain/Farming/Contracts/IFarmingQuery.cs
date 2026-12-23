namespace SecondSpring.Domain.Farming
{
    // Nhà chính chỉ cần số liệu tổng hợp, không cần quyền sửa ô đất.
    public interface IFarmingQuery
    {
        int GetTotalPlotCount();
        int GetPlantedCropCount();
        int GetMatureCropCount();
    }
}
