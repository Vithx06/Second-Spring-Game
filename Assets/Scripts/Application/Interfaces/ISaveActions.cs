namespace SecondSpring.Application.Interfaces
{
    public enum SaveResult
    {
        Success, ConfirmationRequired, Missing, Blocked, InvalidData, StorageError
    }

    // Nhà chính và menu chỉ biết các thao tác, không tự mở hay thay tệp JSON.
    public interface ISaveActions
    {
        bool HasSave { get; }
        SaveResult SaveGame(bool overwrite = false);
        SaveResult LoadGame();
    }
}
