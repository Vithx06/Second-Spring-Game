using System.IO;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System;
using SecondSpring.Application.Data;
using SecondSpring.Application.Interfaces;

namespace SecondSpring.Infrastructure.Persistence
{
    public sealed class JsonSaveRepository : ISaveRepository
    {
        private const int MaxBytes = 4 * 1024 * 1024;
        private readonly string _path;
        public bool Exists() => File.Exists(_path);

        public JsonSaveRepository(string directory)
        {
            _path = Path.Combine(directory, "second-spring.json");
        }

        private static DataContractJsonSerializer Serializer() =>
            new DataContractJsonSerializer(typeof(SaveGame), new DataContractJsonSerializerSettings
            {
                UseSimpleDictionaryFormat = true,
                MaxItemsInObjectGraph = 100000
            });

        public SaveGame Read()
        {
            using var stream = File.OpenRead(_path);
            if (stream.Length == 0 || stream.Length > MaxBytes)
                throw new InvalidDataException("Kích thước bản lưu không hợp lệ.");

            SaveGame data;
            try
            {
                data = Serializer().ReadObject(stream) as SaveGame;
            }
            // Unity Mono bọc lỗi kiểm tra dữ liệu trong lời gọi OnDeserialized.
            catch (TargetInvocationException ex) when (ex.InnerException is SerializationException)
            {
                throw new InvalidDataException("Dữ liệu bản lưu không hợp lệ.", ex.InnerException);
            }
            if (data == null || data.Version != SaveGame.CurrentVersion)
                throw new InvalidDataException("Phiên bản bản lưu không được hỗ trợ.");
            return data;
        }

        public bool Write(SaveGame game, bool overwrite = false)
        {
            if (game == null) throw new ArgumentNullException(nameof(game));
            if (Exists() && !overwrite) throw new IOException("Cần xác nhận ghi đè.");
            Directory.CreateDirectory(Path.GetDirectoryName(_path));

            // Ghi cùng thư mục để có thể thay tệp chính trong một thao tác.
            string temp = _path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    Serializer().WriteObject(stream, game);
                    if (stream.Length > MaxBytes) throw new InvalidDataException("Bản lưu quá lớn.");
                    stream.Flush(true);
                }
                if (overwrite && Exists()) File.Replace(temp, _path, null);
                else File.Move(temp, _path);
                return true;
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }
    }
}
