using System;
using SecondSpring.Application.Data;
using SecondSpring.Application.Interfaces;
using SecondSpring.Domain.MainHouse;

namespace SecondSpring.Application.Services
{
    public sealed partial class SaveManager
    {
        internal static SaveGame CaptureState(IFarmSession session, IFarmPlotStorage plots) => new SaveGame
        {
            Status = session.Conditions.CaptureState(),
            Balance = session.Balance,
            InventoryItems = session.CaptureItems(),
            Clock = session.Clock.CaptureState(),
            Pens = session.Pens.CaptureState(),
            NextAnimalId = session.Pens.NextId,
            Minigame = session.Games.CaptureState(),
            DailyOrder = session.Order.CaptureState(),
            Plots = plots.CapturePlots()
        };

        // Chỉ phục hồi trên phiên mới, chưa gắn với màn hình đang chơi.
        internal static bool RestoreState(IFarmSession next, SaveGame data, IFarmPlotStorage plots)
        {
            if (data.InventoryItems == null || data.Pens == null || data.Plots == null
                || !Enum.IsDefined(typeof(GameStatus), data.Status)) return false;
            if (!next.TryRestoreStore(data.Balance, data.InventoryItems)) return false;
            next.Pens.RestoreState(data.Pens, data.NextAnimalId, next.Clock.Day, next.Clock.Hour);
            if (!next.Order.TryRestoreState(data.DailyOrder)) return false;
            next.Games.RestoreState(data.Minigame);
            next.Conditions.RestoreState(data.Status);
            next.Conditions.EvaluateRestoredState();
            // Chỉ cập nhật ô đất trong cảnh sau khi các phần còn lại đều hợp lệ.
            return plots.TryRestorePlots(data.Plots);
        }
    }
}
