using System;
using System.IO;
using System.Text.Json;

// Một ô lưu JSON; đường dẫn do nơi khởi tạo cung cấp, mô hình không phụ thuộc đường dẫn hoặc thư viện Unity.
public sealed class JsonSaveRepository : ISaveRepository
{
    private readonly string _filePath;
    // Đọc cả các trường dữ liệu hiện có; hỗ trợ bảng tra cứu và giá trị có thể bỏ trống.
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
            if (!Exists()) return null;
            return JsonSerializer.Deserialize<SaveGame>(File.ReadAllText(_filePath), _options);
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
        catch (JsonException) { return null; }
    }

    // Ghi và đẩy toàn bộ dữ liệu của tệp tạm xuống thiết bị lưu trữ trước, sau đó thay bản chính; lỗi ghi không được làm mất bản lưu cũ.
    public bool Write(SaveGame data)
    {
        if (data == null) return false;
        string temporaryPath = _filePath + ".tmp";
        bool createdTemporary = false;
        try
        {
            byte[] json = JsonSerializer.SerializeToUtf8Bytes(data, _options);
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath));
            using (var stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                createdTemporary = true;
                stream.Write(json, 0, json.Length);
                stream.Flush(true);
            }
            // Việc thay tệp diễn ra trong cùng thư mục để bản chính không bị ghi đè dở giữa chừng.
            if (Exists()) File.Replace(temporaryPath, _filePath, null);
            else File.Move(temporaryPath, _filePath);
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
        catch (JsonException) { return false; }
        catch (ArgumentException) { return false; }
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
