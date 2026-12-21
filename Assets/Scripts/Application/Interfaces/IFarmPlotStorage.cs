using SecondSpring.Infrastructure.Persistence;

namespace SecondSpring.Application.Interfaces
{
    public interface IFarmPlotStorage : IFarmingQuery
    {
        FarmPlotSaveData[] CapturePlots();

        // Kiểm tra hết các ô trước khi cập nhật. Nếu thất bại, giữ nguyên ruộng cũ.
        bool TryRestorePlots(FarmPlotSaveData[] plots);
    }
}
