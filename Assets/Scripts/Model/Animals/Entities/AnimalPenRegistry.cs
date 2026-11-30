using System;
using System.Collections.Generic;
using System.Linq;

public sealed class AnimalPenRegistry : IAnimalQuery
{
    private Dictionary<AnimalType, AnimalPen> _pens;
    private readonly Dictionary<AnimalType, AnimalDefinition> _definitions;
    private readonly List<IAnimalCreator> _creators;

    // Khởi tạo đủ năm chuồng trống với cấu hình và hai creator mặc định.
    public AnimalPenRegistry() : this(AnimalDefinition.CreateDefaults(),
        new IAnimalCreator[] { new PeriodicProductAnimalCreator(), new HarvestOnlyAnimalCreator() }) { }

    // Đăng ký cấu hình các loài; mỗi loài phải có đúng một creator phù hợp và một chuồng.
    public AnimalPenRegistry(IEnumerable<AnimalDefinition> definitions, IEnumerable<IAnimalCreator> creators)
    {
        if (definitions == null) throw new ArgumentNullException(nameof(definitions));
        if (creators == null) throw new ArgumentNullException(nameof(creators));
        _definitions = new Dictionary<AnimalType, AnimalDefinition>();
        _creators = creators.ToList();
        if (_creators.Count == 0 || _creators.Any(creator => creator == null))
            throw new ArgumentException("Animal creators are required.");
        foreach (var definition in definitions)
        {
            if (definition == null || _definitions.ContainsKey(definition.Type))
                throw new ArgumentException("Animal definitions must be unique.");
            if (_creators.Count(creator => creator.CanCreate(definition)) != 1)
                throw new ArgumentException("Each definition requires exactly one creator.");
            _definitions.Add(definition.Type, definition);
        }
        foreach (AnimalType type in Enum.GetValues(typeof(AnimalType)))
            if (!_definitions.ContainsKey(type)) throw new ArgumentException("All animal types require a definition.");
        _pens = CreatePens();
    }

    // Dựng bộ chuồng trống có kiểm tra ID liên chuồng, dùng lúc bắt đầu ván và lúc tải dữ liệu.
    private Dictionary<AnimalType, AnimalPen> CreatePens()
    {
        var pens = new Dictionary<AnimalType, AnimalPen>();
        // Hàm kiểm tra giữ tham chiếu tới đúng bộ chuồng đang dựng, không lẫn với bộ chuồng của ván cũ.
        foreach (var definition in _definitions.Values)
            pens.Add(definition.Type, new AnimalPen(definition,
                id => pens.Any(pair => pair.Key != definition.Type && pair.Value.ContainsId(id))));
        return pens;
    }

    // Tra chuồng hoặc ao theo loài; từ chối loại không được đăng ký.
    public AnimalPen GetPen(AnimalType type)
    {
        if (!_pens.TryGetValue(type, out var pen)) throw new ArgumentOutOfRangeException(nameof(type));
        return pen;
    }

    // Đếm cả con non và trưởng thành của loài được yêu cầu.
    public int GetOwnedCount(AnimalType type) => GetPen(type).AnimalCount;
    // Đếm các con của loài đã đủ điều kiện thu thịt/cá.
    public int GetAdultCount(AnimalType type) => GetPen(type).AdultCount;
    // Trả sức chứa tối đa, không phải số chỗ trống còn lại.
    public int GetCapacity(AnimalType type) => GetPen(type).Capacity;
    // Đếm tổng đàn của tất cả năm chuồng và ao.
    public int GetTotalAnimalCount() => _pens.Values.Sum(pen => pen.AnimalCount);

    // Chụp toàn bộ chuồng theo thứ tự loài ổn định để lưu ván.
    public List<AnimalPenSaveData> CaptureState() => _pens.OrderBy(pair => pair.Key)
        .Select(pair => pair.Value.CaptureState()).ToList();

    // Kiểm tra đủ chuồng, trạng thái cá thể và ID duy nhất mà không tạo con mới hoặc thay đàn đang chơi.
    internal void ValidateState(List<AnimalPenSaveData> data)
    {
        if (data == null || data.Count != _pens.Count) throw new ArgumentException("Save must contain every pen.");
        var types = new HashSet<AnimalType>();
        // Dùng một tập ID cho toàn bản lưu để bắt cả trường hợp hai loài khác nhau bị trùng ID.
        var ids = new HashSet<int>();
        foreach (var savedPen in data)
        {
            if (savedPen == null || !_definitions.ContainsKey(savedPen.AnimalType)
                || !types.Add(savedPen.AnimalType) || savedPen.FedDay < 0
                || savedPen.Animals == null || savedPen.Animals.Count > 20 || savedPen.StoredProducts == null)
                throw new ArgumentException("Invalid saved pen.");
            foreach (var animal in savedPen.Animals)
                if (animal == null || !ids.Add(animal.Id)) throw new ArgumentException("Animal IDs must be unique across pens.");
            _pens[savedPen.AnimalType].ValidateState(savedPen);
        }
    }

    // Kiểm tra đủ chuồng và ID duy nhất, dựng đàn riêng rồi thay toàn bộ trạng thái khi dữ liệu hợp lệ.
    public void RestoreState(List<AnimalPenSaveData> data)
    {
        ValidateState(data);
        // Dựng đàn mới riêng; dữ liệu lỗi không thay đàn hoặc sản phẩm đang chơi.
        var restored = CreatePens();
        foreach (var savedPen in data)
        {
            var definition = _definitions[savedPen.AnimalType];
            var creator = _creators.Single(candidate => candidate.CanCreate(definition));
            var animals = new List<Animal>();
            foreach (var savedAnimal in savedPen.Animals)
            {
                var animal = creator.CreateAnimal(definition);
                animal.RestoreState(savedAnimal);
                animals.Add(animal);
            }
            restored[savedPen.AnimalType].RestoreState(savedPen, animals);
        }
        // Chỉ thay bộ chuồng ở bước cuối; phía sử dụng cần tra lại GetPen sau khi khôi phục.
        foreach (var pen in _pens.Values) pen.DetachAnimals();
        _pens = restored;
    }
}
