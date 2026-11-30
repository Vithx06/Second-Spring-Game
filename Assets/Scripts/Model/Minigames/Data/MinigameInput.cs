// Dữ liệu thao tác do phía điều khiển gửi vào mô hình, không phụ thuộc chuột hoặc tọa độ Unity.
public sealed class MinigameInput
{
    // Chỉ số ô trên bàn; null khi con trỏ ở ngoài bàn chơi.
    public int? CellIndex;
    // Ô của lần rê trước để trò cắt cỏ tính cả các ô nằm trên đường di chuyển.
    public int? PreviousCellIndex;
    public bool IsClick;
    public bool IsHover;
}
