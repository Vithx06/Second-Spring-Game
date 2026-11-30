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
    private int _fedDay;

    public AnimalType AnimalType => _definition.Type;
    public AnimalDefinition Definition => _definition;
    public int AnimalCount => _animals.Count;
    public int AdultCount => _animals.Count(animal => animal.IsAdult());
    public int Capacity => 20;
    public int FedDay => _fedDay;

    public AnimalPen(AnimalDefinition definition) : this(definition, null) { }

    internal AnimalPen(AnimalDefinition definition, Func<int, bool> idExists)
    {
        _definition = definition ?? throw new ArgumentNullException(nameof(definition));
        _idExists = idExists;
        _productsView = new ReadOnlyDictionary<ItemType, int>(_storedProducts);
    }

    public bool CanAdd(int quantity) => quantity > 0 && quantity <= Capacity - AnimalCount;
    public int GetFeedRequired() => (AnimalCount + 4) / 5;

    public bool AddAnimals(IReadOnlyList<Animal> animals)
    {
        if (animals == null || !CanAdd(animals.Count)) return false;
        var ids = new HashSet<int>(_animals.Select(animal => animal.Id));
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

    public bool Feed(int day)
    {
        if (day < 1) throw new ArgumentOutOfRangeException(nameof(day));
        if (AnimalCount == 0 || day <= _fedDay) return false;
        _fedDay = day;
        return true;
    }

    // Service gọi đúng một lần cho mỗi ngày vừa kết thúc, sau khi kiểm tra đồng hồ chung.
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

    // Service kiểm tra tất cả chuồng trước khi kết toán bất kỳ chuồng nào.
    internal int ValidateDailyUpdate(int day)
    {
        if (day < 1 || day < _fedDay) throw new ArgumentOutOfRangeException(nameof(day));
        bool fed = _fedDay == day;
        long produced = 0;
        foreach (var animal in _animals)
        {
            if (animal.Age == int.MaxValue) throw new InvalidOperationException("Animal age limit reached.");
            if (fed && animal.IsAdult() && animal is PeriodicProductAnimal periodic
                && periodic.ProductionProgress == _definition.ProductionCycleDays - 1)
                produced += _definition.ProductUnits;
        }
        int stored = _definition.ProductItem.HasValue && _storedProducts.TryGetValue(_definition.ProductItem.Value, out int count) ? count : 0;
        if (produced + stored > int.MaxValue) throw new OverflowException("Stored product count is too large.");
        return (int)produced;
    }

    public IReadOnlyDictionary<ItemType, int> GetStoredProducts() => _productsView;

    public bool CollectProducts(ItemType itemType, int quantity)
    {
        if (quantity <= 0 || !_storedProducts.TryGetValue(itemType, out int stored) || quantity > stored) return false;
        if (quantity == stored) _storedProducts.Remove(itemType);
        else _storedProducts[itemType] = stored - quantity;
        return true;
    }

    public IReadOnlyList<Animal> SelectAdults(int quantity)
    {
        if (quantity <= 0 || quantity > AdultCount) return Array.Empty<Animal>();
        return _animals.Where(animal => animal.IsAdult()).OrderBy(animal => animal.Id).Take(quantity).ToList().AsReadOnly();
    }

    public bool RemoveAdults(IReadOnlyList<Animal> animals)
    {
        if (animals == null || animals.Any(animal => animal == null || !animal.IsAdult())) return false;
        return RemoveAnimals(animals);
    }

    // Hoàn nguyên lô con non khi ví từ chối giao dịch; không phải thao tác bán vật nuôi.
    internal bool RemoveAnimals(IReadOnlyList<Animal> animals)
    {
        if (animals == null || animals.Count == 0) return false;
        var selected = new HashSet<Animal>();
        foreach (var animal in animals)
            if (animal == null || !_animals.Contains(animal) || !selected.Add(animal)) return false;
        foreach (var animal in animals)
        {
            _animals.Remove(animal);
            animal.Owner = null;
        }
        return true;
    }

    public AnimalPenSaveData CaptureState() => new AnimalPenSaveData {
        AnimalType = AnimalType, FedDay = _fedDay,
        StoredProducts = new Dictionary<ItemType, int>(_storedProducts),
        Animals = _animals.Select(animal => animal.CaptureState()).ToList()
    };

    public void RestoreState(AnimalPenSaveData data, List<Animal> animals)
    {
        if (data == null || data.AnimalType != AnimalType || data.FedDay < 0
            || data.StoredProducts == null || data.Animals == null || animals == null
            || animals.Count > Capacity || animals.Count != data.Animals.Count)
            throw new ArgumentException("Invalid pen state.");
        foreach (var product in data.StoredProducts)
            if (product.Key != _definition.ProductItem || product.Value <= 0)
                throw new ArgumentException("Invalid stored product.");
        var ids = new HashSet<int>();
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

    internal bool ContainsId(int id) => _animals.Any(animal => animal.Id == id);
    internal void DetachAnimals()
    {
        foreach (var animal in _animals) animal.Owner = null;
        _animals.Clear();
    }
}
