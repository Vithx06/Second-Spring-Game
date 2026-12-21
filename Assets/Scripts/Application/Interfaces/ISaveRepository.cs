using SecondSpring.Application.Data;

namespace SecondSpring.Application.Interfaces
{
    // Chỉ có một ô lưu. Kho lưu trữ phải giữ nguyên bản cũ nếu quá trình ghi thất bại.
    public interface ISaveRepository
    {
        bool Exists();
        SaveGame Read();
        bool Write(SaveGame game, bool overwrite = false);
    }
}
