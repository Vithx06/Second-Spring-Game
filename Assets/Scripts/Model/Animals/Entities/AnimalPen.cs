using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

public sealed class AnimalPen
{
    private readonly AnimalDefinition _definition;
    private readonly List<Animal> _animals = new List<Animal>();
    private readonly Dictionary<ItemType, int> _storedProducts = new Dictionary<ItemType, int>();
    private readonly IReadOnlyDictionary<ItemType, int> _productsView;
    private readonly Func<int, bool> _idExists;
    // 0 là chưa từng ăn; ngày đã ăn thuộc cả chuồng, kể cả con được mua thêm trong ngày đó.
    private int _fedDay;

    public AnimalType AnimalType => _definition.Type;
    public AnimalDefinition Definition => _definition;
    public int AnimalCount => _animals.Count;
    public int AdultCount => _animals.Count(animal => animal.IsAdult());
    public int Capacity => 20;
    public int FedDay => _fedDay;

    // Tạo chuồng trống cho một giống, không có kiểm tra ID liên chuồng của registry.
    public AnimalPen(AnimalDefinition definition) : this(definition, null) { }

    // Tạo chuồng do registry quản lý, nhận thêm hàm phát hiện ID đã tồn tại ở chuồng khác.
    internal AnimalPen(AnimalDefinition definition, Func<int, bool> idExists)
    {
        _definition = definition ?? throw new ArgumentNullException(nameof(definition));
        _idExists = idExists;
        _productsView = new ReadOnlyDictionary<ItemType, int>(_storedProducts);
    }

    // Kiểm tra còn đủ chỗ cho toàn bộ số con yêu cầu, không chấp nhận thêm một phần.
    public bool CanAdd(int quantity) => quantity > 0 && quantity <= Capacity - AnimalCount;

    // Tính thức ăn cho đàn hiện có: mỗi nhóm tối đa 5 con dùng một đơn vị, làm tròn lên.
    public int GetFeedRequired() => (AnimalCount + 4) / 5;

    // Thêm cả lô cùng cấu hình giống, chưa có chủ và không trùng ID vào chuồng.
    public bool AddAnimals(IReadOnlyList<Animal> animals)
    {
        if (animals == null || !CanAdd(animals.Count)) return false;
        var ids = new HashSet<int>(_animals.Select(animal => animal.Id));
        // Dùng cùng đối tượng cấu hình để mọi cá thể trong chuồng tuân theo một bộ thông số.
        foreach (var animal in animals)
            if (animal == null || animal.Owner != null || !ReferenceEquals(animal.Definition, _definition)
                || !ids.Add(animal.Id) || (_idExists != null && _idExists(animal.Id))) return false;
        // Chỉ thay đàn sau khi toàn bộ lô mua đã hợp lệ.
        foreach (var animal in animals)
        {
            _animals.Add(animal);
            animal.Owner = this;
        }
        return true;
    }

    // Đánh dấu chuồng đã ăn trong ngày; service chịu trách nhiệm kiểm tra giờ và trừ thức ăn.
    public bool Feed(int day)
    {
        if (day < 1) throw new ArgumentOutOfRangeException(nameof(day));
        if (AnimalCount == 0 || day <= _fedDay) return false;
        _fedDay = day;
        return true;
    }

    // Kết toán tăng trưởng và cộng sản phẩm tồn; service gọi đúng một lần cho ngày vừa kết thúc.
    public void ApplyDailyUpdate(int day)
    {
        int produced = ValidateDailyUpdate(day);
        foreach (var animal in _animals) animal.AdvanceOneDay(_fedDay == day);
        if (produced > 0)
        {
            ItemType item = _definition.ProductItem.Value;
            _storedProducts.TryGetValue(item, out int stored);
            _storedProducts[item] = stored + produced;
        }
    }

    // Kiểm tra khả năng kết toán và tính trước sản lượng, chưa thay tuổi, tiến độ hoặc sản phẩm.
    internal int ValidateDailyUpdate(int day)
    {
        if (day < 1 || day < _fedDay) throw new ArgumentOutOfRangeException(nameof(day));
        bool fed = _fedDay == day;
        long produced = 0;
        foreach (var animal in _animals)
        {
            if (animal.Age == int.MaxValue) throw new InvalidOperationException("Animal age limit reached.");
            // Chỉ con đã trưởng thành và sắp đủ chu kỳ mới sinh sản phẩm trong lần kết toán này.
            if (fed && animal.IsAdult() && animal is PeriodicProductAnimal periodic
                && periodic.ProductionProgress == _definition.ProductionCycleDays - 1)
                produced += _definition.ProductUnits;
        }
        int stored = _definition.ProductItem.HasValue && _storedProducts.TryGetValue(_definition.ProductItem.Value, out int count) ? count : 0;
        // Không áp trần kho lên sản phẩm tại chuồng; chỉ chặn vượt khả năng biểu diễn của int.
        if (produced + stored > int.MaxValue) throw new OverflowException("Stored product count is too large.");
        return (int)produced;
    }

    // Cho đọc sản phẩm đang tồn bằng giao diện chỉ đọc; dữ liệu phản ánh trạng thái hiện tại của chuồng.
    public IReadOnlyDictionary<ItemType, int> GetStoredProducts() => _productsView;

    // Trừ đúng lượng sản phẩm đã được service nhập kho thành công, giữ phần chưa thu tại chuồng.
    public bool CollectProducts(ItemType itemType, int quantity)
    {
        if (quantity <= 0 || !_storedProducts.TryGetValue(itemType, out int stored) || quantity > stored) return false;
        if (quantity == stored) _storedProducts.Remove(itemType);
        else _storedProducts[itemType] = stored - quantity;
        return true;
    }

    // Chọn đủ số con trưởng thành theo ID tăng dần mà chưa loại chúng khỏi đàn.
    public IReadOnlyList<Animal> SelectAdults(int quantity)
    {
        if (quantity <= 0 || quantity > AdultCount) return Array.Empty<Animal>();
        return _animals.Where(animal => animal.IsAdult()).OrderBy(animal => animal.Id).Take(quantity).ToList().AsReadOnly();
    }

    // Loại cả nhóm trưởng thành đã chọn sau khi service nhập đủ thịt/cá vào kho.
    public bool RemoveAdults(IReadOnlyList<Animal> animals)
    {
        if (animals == null || animals.Any(animal => animal == null || !animal.IsAdult())) return false;
        return RemoveAnimals(animals);
    }

    // Gỡ cả lô và giải phóng quyền sở hữu; dùng cho thu trưởng thành và hoàn nguyên lô mua bị ví từ chối.
    internal bool RemoveAnimals(IReadOnlyList<Animal> animals)
    {
        if (animals == null || animals.Count == 0) return false;
        var selected = new HashSet<Animal>();
        // Kiểm tra đủ lô trước khi xóa; không thay FedDay hay sản phẩm còn tại chuồng.
        foreach (var animal in animals)
            if (animal == null || !_animals.Contains(animal) || !selected.Add(animal)) return false;
        foreach (var animal in animals)
        {
            _animals.Remove(animal);
            animal.Owner = null;
        }
        return true;
    }

    // Chụp bản sao ngày đã ăn, sản phẩm tồn và từng cá thể để dữ liệu lưu không sửa ngược đàn đang chơi.
    public AnimalPenSaveData CaptureState() => new AnimalPenSaveData {
        AnimalType = AnimalType, FedDay = _fedDay,
        StoredProducts = new Dictionary<ItemType, int>(_storedProducts),
        Animals = _animals.Select(animal => animal.CaptureState()).ToList()
    };

    // Khôi phục chuồng từ dữ liệu và các cá thể đã dựng; chỉ thay trạng thái sau khi kiểm tra toàn bộ.
    public void RestoreState(AnimalPenSaveData data, List<Animal> animals)
    {
        ValidateState(data);
        if (animals == null || animals.Count != data.Animals.Count) throw new ArgumentException("Invalid pen animals.");
        var ids = new HashSet<int>();
        // Danh sách được dựng phải khớp từng bản ghi lưu, kể cả tiến độ sản xuất và thứ tự cá thể.
        for (int i = 0; i < animals.Count; i++)
        {
            var animal = animals[i];
            var saved = data.Animals[i];
            if (animal == null || saved == null || animal.Owner != null
                || !ReferenceEquals(animal.Definition, _definition) || !ids.Add(animal.Id)
                || (_idExists != null && _idExists(animal.Id))
                || animal.Id != saved.Id || animal.Age != saved.Age || animal.GrowthProgress != saved.GrowthProgress
                || animal.CaptureState().ProductionProgress != saved.ProductionProgress)
                throw new ArgumentException("Invalid pen animal.");
        }
        foreach (var animal in _animals) animal.Owner = null;
        _animals.Clear();
        foreach (var animal in animals) { _animals.Add(animal); animal.Owner = this; }
        _fedDay = data.FedDay;
        _storedProducts.Clear();
        foreach (var product in data.StoredProducts) _storedProducts.Add(product.Key, product.Value);
    }

    // Kiểm tra dữ liệu chuồng và từng cá thể trước khi dựng đàn; chưa thay đàn, sản phẩm hoặc bộ cấp ID.
    internal void ValidateState(AnimalPenSaveData data)
    {
        if (data == null || data.AnimalType != AnimalType || data.FedDay < 0
            || data.StoredProducts == null || data.Animals == null || data.Animals.Count > Capacity)
            throw new ArgumentException("Invalid pen state.");
        foreach (var product in data.StoredProducts)
            if (product.Key != _definition.ProductItem || product.Value <= 0)
                throw new ArgumentException("Invalid stored product.");
        var ids = new HashSet<int>();
        foreach (var animal in data.Animals)
        {
            Animal.ValidateState(animal, _definition);
            if (!ids.Add(animal.Id)) throw new ArgumentException("Duplicate animal ID.");
        }
    }

    // Hỗ trợ registry kiểm tra ID trên toàn bộ chuồng mà không công khai danh sách có thể sửa.
    internal bool ContainsId(int id) => _animals.Any(animal => animal.Id == id);
    // Giải phóng đàn của chuồng cũ sau khi registry đã dựng và kiểm tra xong trạng thái thay thế.
    internal void DetachAnimals()
    {
        foreach (var animal in _animals) animal.Owner = null;
        _animals.Clear();
    }
}
