using SecondSpring.Domain.Minigames;

namespace SecondSpring.Application.Interfaces
{
    public interface IMinigameInventory
    {
        // Nhập tối đa theo chỗ trống của đúng loại vật phẩm và trả về số thực nhận.
        // Nếu kho đầy, trả về 0 để phần thưởng tiếp tục nằm trong danh sách chờ.
        int ReceiveReward(MinigameReward item, int quantity);
    }
}
