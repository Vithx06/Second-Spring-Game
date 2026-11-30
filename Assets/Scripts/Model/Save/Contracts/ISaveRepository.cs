public interface ISaveRepository
{
    // Kiểm tra ô lưu đã có tệp, không thay đổi trạng thái ván.
    bool Exists();
    // Đọc dữ liệu JSON; trả null nếu chưa có tệp hoặc không đọc được.
    SaveGame Read();
    // Ghi trọn bản lưu mới; giữ bản cũ nếu không thể hoàn tất.
    bool Write(SaveGame data);
}
