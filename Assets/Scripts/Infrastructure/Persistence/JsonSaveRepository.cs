using System;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using SecondSpring.Application.Data;
using SecondSpring.Application.Interfaces;
using SecondSpring.Exceptions;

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
                throw new InvalidSaveDataException("Kích thước bản lưu không hợp lệ.");

            SaveGame data;
            try
            {
                data = Serializer().ReadObject(stream) as SaveGame;
            }
            // Unity Mono có thể bọc lỗi của thuộc tính hoặc hàm OnDeserialized.
            catch (TargetInvocationException ex) when (IsDataError(ex.InnerException))
            {
                throw new InvalidSaveDataException("Dữ liệu bản lưu không hợp lệ.", ex.InnerException);
            }
            catch (Exception ex) when (IsDataError(ex))
            {
                throw new InvalidSaveDataException("Không đọc được dữ liệu bản lưu.", ex);
            }
            if (data == null || data.Version != SaveGame.CurrentVersion)
                throw new InvalidSaveDataException("Phiên bản bản lưu không được hỗ trợ.");
            return data;
        }

        private static bool IsDataError(Exception error) =>
            error is SerializationException || error is System.Xml.XmlException
            || error is FormatException || error is ArgumentException || error is OverflowException;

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
                    // Thụt hai dấu cách mỗi cấp và giữ luồng mở để kiểm tra kích thước.
                    using (var writer = JsonReaderWriterFactory.CreateJsonWriter(stream, Encoding.UTF8, false, true, "  "))
                    {
                        Serializer().WriteObject(writer, game);
                    }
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
