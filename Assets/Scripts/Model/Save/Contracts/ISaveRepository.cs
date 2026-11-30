public interface ISaveRepository
{
    // Kiểm tra ô lưu đã có tệp, không thay đổi trạng thái ván.
    bool Exists();
    // Đọc đủ dữ liệu; báo SaveNotFoundException, InvalidSaveDataException hoặc SaveOperationException khi thất bại.
    SaveGame Read();
    // Ghi trọn bản lưu mới; ném lỗi cụ thể và giữ bản cũ nếu không thể hoàn tất.
    void Write(SaveGame data);
}
