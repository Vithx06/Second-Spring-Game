using System;
using System.IO;
using System.Text.Json;

// Một ô lưu JSON; đường dẫn do nơi khởi tạo cung cấp, Model không phụ thuộc đường dẫn hoặc API Unity.
public sealed class JsonSaveRepository : ISaveRepository
{
    private readonly string _filePath;
    // IncludeFields giữ các DTO hiện có; serializer hỗ trợ cả dictionary và số/enum nullable.
    private readonly JsonSerializerOptions _options = new JsonSerializerOptions { IncludeFields = true, WriteIndented = true };

    // Chốt đường dẫn tuyệt đối của ô lưu để đọc, ghi và tệp tạm luôn ở cùng thư mục.
    public JsonSaveRepository(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath)) throw new ArgumentException("Save path is required.");
        _filePath = Path.GetFullPath(filePath);
    }

    // Kiểm tra tệp bản lưu chính; tệp tạm không được xem là một bản lưu hoàn tất.
    public bool Exists() => File.Exists(_filePath);

    // Đọc JSON mà không áp vào ván; SaveManager chịu trách nhiệm kiểm tra luật và khôi phục.
    public SaveGame Read()
    {
        try
        {
            var data = JsonSerializer.Deserialize<SaveGame>(File.ReadAllText(_filePath), _options);
            if (data == null) throw new InvalidSaveDataException("Bản lưu không có nội dung.");
            return data;
        }
        // Đọc trực tiếp để phân biệt tệp không tồn tại với lỗi quyền truy cập hoặc lỗi đọc.
        catch (FileNotFoundException error) { throw new SaveNotFoundException(error); }
        catch (DirectoryNotFoundException error) { throw new SaveNotFoundException(error); }
        catch (IOException error) { throw new SaveOperationException("đọc", error); }
        catch (UnauthorizedAccessException error) { throw new SaveOperationException("đọc", error); }
        catch (JsonException error) { throw new InvalidSaveDataException("Nội dung JSON bị lỗi.", error); }
    }

    // Ghi và flush tệp tạm trước, sau đó thay bản chính; lỗi ghi không được làm mất bản lưu cũ.
    public void Write(SaveGame data)
    {
        if (data == null) throw new InvalidSaveDataException("Không có dữ liệu để ghi.");
        byte[] json;
        // Chuyển dữ liệu trước khi mở tệp để lỗi JSON không làm thay đổi bản lưu hoặc tệp tạm.
        try { json = JsonSerializer.SerializeToUtf8Bytes(data, _options); }
        catch (Exception error) when (error is JsonException || error is ArgumentException || error is NotSupportedException)
        {
            throw new InvalidSaveDataException("Dữ liệu không thể chuyển sang JSON.", error);
        }
        string temporaryPath = _filePath + ".tmp";
        bool createdTemporary = false;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath));
            using (var stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                createdTemporary = true;
                stream.Write(json, 0, json.Length);
                stream.Flush(true);
            }
            // Replace diễn ra trong cùng thư mục để bản chính không bị ghi đè dở giữa chừng.
            if (Exists()) File.Replace(temporaryPath, _filePath, null);
            else File.Move(temporaryPath, _filePath);
        }
        catch (IOException error) { throw new SaveOperationException("ghi", error); }
        catch (UnauthorizedAccessException error) { throw new SaveOperationException("ghi", error); }
        finally
        {
            if (createdTemporary)
            {
                try { if (File.Exists(temporaryPath)) File.Delete(temporaryPath); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }
}
