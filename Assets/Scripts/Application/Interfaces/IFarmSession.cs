using System.Collections.Generic;
using SecondSpring.Application.Services;
using SecondSpring.Domain.Animals;
using SecondSpring.Domain.Time;

namespace SecondSpring.Application.Interfaces
{
    // Dịch vụ lưu chỉ cần trạng thái nghiệp vụ, không tham chiếu tới Unity hoặc lớp hiển thị.
    public interface IFarmSession
    {
        GameClock Clock { get; }
        int Balance { get; }
        Dictionary<string, int> CaptureItems();
        bool TryRestoreStore(int balance, Dictionary<string, int> items);
        AnimalPenRegistry Pens { get; }
        MinigameManager Games { get; }
        DailyOrderService Order { get; }
        WinConditionManager Conditions { get; }
    }
}
