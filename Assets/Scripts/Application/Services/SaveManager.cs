using System;
using System.Globalization;
using System.IO;
using System.Runtime.Serialization;
using System.Xml;
using SecondSpring.Application.Interfaces;
using SecondSpring.Infrastructure.Persistence;

namespace SecondSpring.Application.Services
{
    public sealed class SaveManager : ISaveActions
    {
        private readonly ISaveRepository _repository;
        private readonly Func<bool> _canSave;
        private readonly Func<SaveGame> _capture;
        private readonly Func<SaveGame, bool> _restore;
        private bool _busy;
        public bool HasSave => _repository.Exists;

        public SaveManager(ISaveRepository repository, Func<bool> canSave,
            Func<SaveGame> capture, Func<SaveGame, bool> restore)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _canSave = canSave ?? throw new ArgumentNullException(nameof(canSave));
            _capture = capture ?? throw new ArgumentNullException(nameof(capture));
            _restore = restore ?? throw new ArgumentNullException(nameof(restore));
        }

        public SaveResult SaveGame(bool overwrite = false)
        {
            if (_busy || !_canSave()) return SaveResult.Blocked;
            if (HasSave && !overwrite) return SaveResult.ConfirmationRequired;

            return Run(() =>
            {
                var snapshot = _capture();
                // Thời điểm lưu chỉ dùng để nhận diện bản lưu, không cộng giờ khi tải.
                snapshot.SavedAt = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
                _repository.Write(snapshot, overwrite);
                return SaveResult.Success;
            });
        }

        public SaveResult LoadGame()
        {
            if (_busy || !_canSave()) return SaveResult.Blocked;
            if (!HasSave) return SaveResult.Missing;

            return Run(() =>
            {
                var data = _repository.Read();
                if (!DateTime.TryParseExact(data.SavedAt, "O", CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind, out _)) return SaveResult.InvalidData;

                // Chỉ công bố ván mới khi mọi phần đã được khôi phục thành công.
                return _restore(data) ? SaveResult.Success : SaveResult.InvalidData;
            });
        }

        // Ngăn hai thao tác lưu và tải chồng lên nhau. Luôn mở khóa sau lỗi.
        private SaveResult Run(Func<SaveResult> action)
        {
            _busy = true;
            try { return action(); }
            catch (Exception ex) when (ex is InvalidDataException || ex is SerializationException
                || ex is XmlException || ex is FormatException || ex is ArgumentException || ex is OverflowException)
            {
                return SaveResult.InvalidData;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException
                || ex is System.Security.SecurityException || ex is NotSupportedException)
            {
                return SaveResult.StorageError;
            }
            finally { _busy = false; }
        }
    }
}
