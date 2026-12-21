using SecondSpring.Infrastructure.Persistence;

namespace SecondSpring.Application.Interfaces
{
    // Chỉ có một ô lưu. Kho lưu trữ phải giữ nguyên bản cũ nếu quá trình ghi thất bại.
    public interface ISaveRepository
    {
        bool Exists { get; }
        SaveGame Read();
        void Write(SaveGame game, bool overwrite);
    }
}
