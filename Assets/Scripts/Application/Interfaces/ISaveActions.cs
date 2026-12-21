namespace SecondSpring.Application.Interfaces
{
    public enum SaveResult
    {
        Success, ConfirmationRequired, Missing, Blocked, InvalidData, StorageError
    }

    // Nhà chính và menu chỉ biết các thao tác, không tự mở hay thay tệp JSON.
    public interface ISaveActions
    {
        bool HasSaveGame();
        (System.DateTime savedAt, int day, int balance)? GetSaveInfo();
        SaveResult SaveWithResult(bool overwrite = false);
        SaveResult LoadWithResult();
    }
}
