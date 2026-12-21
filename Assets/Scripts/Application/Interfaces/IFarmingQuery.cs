namespace SecondSpring.Application.Interfaces
{
    // Nhà chính chỉ cần số liệu tổng hợp, không cần quyền sửa ô đất.
    public interface IFarmingQuery
    {
        int TotalPlotCount { get; }
        int PlantedCropCount { get; }
        int MatureCropCount { get; }
    }
}
