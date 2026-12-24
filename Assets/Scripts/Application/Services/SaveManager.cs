using System.IO;
using System.Runtime.Serialization;
using System.Xml;
using System;
using SecondSpring.Application.Data;
using SecondSpring.Application.Interfaces;
using SecondSpring.Domain;
using SecondSpring.Domain.Time;
using SecondSpring.Domain.Animals;
using SecondSpring.Domain.MainHouse;
using SecondSpring.Exceptions;

namespace SecondSpring.Application.Services
{
    public sealed class SaveManager
    {
        private readonly ISaveRepository _repository;
        private readonly GameSettings _settings;
        private readonly Func<bool> _canSave;
        private readonly Func<SaveGame> _capture;
        private readonly Func<SaveGame, GameClock, bool> _restore;
        private bool _busy;
        // Giao diện chỉ cần biết có thể hiển thị lựa chọn tải hay không.
        public bool HasSaveGame()
        {
            try { return _repository.Exists(); }
            catch (Exception ex) when (IsStorageError(ex)) { return false; }
        }

        private static bool IsStorageError(Exception ex) =>
            ex is IOException || ex is UnauthorizedAccessException
            || ex is System.Security.SecurityException || ex is NotSupportedException;

        // Đọc thông tin để người chơi nhận diện bản lưu. Không thay đổi phiên đang chạy.
        public (DateTime savedAt, int day, int balance)? GetSaveInfo()
        {
            if (_busy) return null;
            (DateTime savedAt, int day, int balance)? info = null;
            Run(() =>
            {
                if (!_repository.Exists()) return SaveResult.Missing;
                var data = _repository.Read();
                if (!Validate(data, out _)) return SaveResult.InvalidData;
                info = (data.SavedAt, data.Clock.CurrentDay, data.Balance);
                return SaveResult.Success;
            });
            return info;
        }

        private bool Validate(SaveGame data, out GameClock clock)
        {
            clock = data?.Clock?.Restore(_settings);
            return clock != null && data.Status == GameStatus.Playing && data.Balance >= 0
                && data.SavedAt != default;
        }

        public SaveManager(ISaveRepository repository, GameSettings settings, Func<bool> canSave,
            Func<SaveGame> capture, Func<SaveGame, GameClock, bool> restore)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _canSave = canSave ?? throw new ArgumentNullException(nameof(canSave));
            _capture = capture ?? throw new ArgumentNullException(nameof(capture));
            _restore = restore ?? throw new ArgumentNullException(nameof(restore));
        }

        public bool SaveGame() => SaveWithResult() == SaveResult.Success;
        public bool LoadGame() => LoadWithResult() == SaveResult.Success;

        public SaveResult SaveWithResult(bool overwrite = false)
        {
            if (_busy || !_canSave()) return SaveResult.Blocked;

            return Run(() =>
            {
                if (!overwrite && _repository.Exists()) return SaveResult.ConfirmationRequired;
                var snapshot = _capture();
                // Thời điểm lưu chỉ dùng để nhận diện bản lưu, không cộng giờ khi tải.
                snapshot.SavedAt = DateTime.UtcNow;
                return _repository.Write(snapshot, overwrite) ? SaveResult.Success : SaveResult.StorageError;
            });
        }

        public SaveResult LoadWithResult()
        {
            if (_busy || !_canSave()) return SaveResult.Blocked;

            return Run(() =>
            {
                if (!_repository.Exists()) return SaveResult.Missing;
                var data = _repository.Read();
                if (!Validate(data, out var clock)) return SaveResult.InvalidData;

                // Chỉ công bố ván mới khi mọi phần đã được khôi phục thành công.
                return _restore(data, clock) ? SaveResult.Success : SaveResult.InvalidData;
            });
        }

        // Ngăn hai thao tác lưu và tải chồng lên nhau. Luôn mở khóa sau lỗi.
        private SaveResult Run(Func<SaveResult> action)
        {
            _busy = true;
            try { return action(); }
            catch (Exception ex) when (ex is InvalidSaveDataException
                || ex is InvalidDataException || ex is SerializationException
                || ex is XmlException || ex is FormatException || ex is ArgumentException || ex is OverflowException)
            {
                return SaveResult.InvalidData;
            }
            catch (Exception ex) when (IsStorageError(ex))
            {
                return SaveResult.StorageError;
            }
            finally { _busy = false; }
        }

        internal static SaveGame CaptureState(FarmSession session) => new SaveGame
        {
            Status = session.Conditions.CaptureState(),
            Balance = session.Wallet.CaptureState(),
            InventoryItems = session.Inventory.CaptureState(),
            Clock = session.Clock.CaptureState(),
            Herd = AnimalHerdSaveData.Capture(session.Pens),
            Minigame = session.Minigames.CaptureState(),
            DailyOrder = session.Shop.CaptureState(),
            Plots = session.Farming.CaptureState()
        };

        // Chỉ phục hồi trên phiên mới, chưa gắn với màn hình đang chơi.
        internal static bool RestoreState(FarmSession next, SaveGame data)
        {
            if (data.InventoryItems == null || data.Herd == null || data.Plots == null) return false;
            next.Inventory.RestoreState(data.InventoryItems);
            next.Wallet.RestoreState(data.Balance);
            next.Farming.RestoreState(data.Plots);
            if (!data.Herd.TryRestore(next.Pens, next.Clock)) return false;
            if (!next.Shop.TryRestoreState(data.DailyOrder)) return false;
            next.Minigames.RestoreState(data.Minigame);
            next.Conditions.RestoreState(data.Status);
            return true;
        }
    }
}
