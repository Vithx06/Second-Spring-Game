using System;
using System.Collections.Generic;
using System.Linq;

public sealed class AnimalPenRegistry : IAnimalQuery
{
    private Dictionary<AnimalType, AnimalPen> _pens;
    private readonly Dictionary<AnimalType, AnimalDefinition> _definitions;
    private readonly List<IAnimalCreator> _creators;

    public AnimalPenRegistry() : this(AnimalDefinition.CreateDefaults(),
        new IAnimalCreator[] { new PeriodicProductAnimalCreator(), new HarvestOnlyAnimalCreator() }) { }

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

    private Dictionary<AnimalType, AnimalPen> CreatePens()
    {
        var pens = new Dictionary<AnimalType, AnimalPen>();
        foreach (var definition in _definitions.Values)
            pens.Add(definition.Type, new AnimalPen(definition,
                id => pens.Any(pair => pair.Key != definition.Type && pair.Value.ContainsId(id))));
        return pens;
    }

    public AnimalPen GetPen(AnimalType type)
    {
        if (!_pens.TryGetValue(type, out var pen)) throw new ArgumentOutOfRangeException(nameof(type));
        return pen;
    }

    public int GetOwnedCount(AnimalType type) => GetPen(type).AnimalCount;
    public int GetAdultCount(AnimalType type) => GetPen(type).AdultCount;
    public int GetCapacity(AnimalType type) => GetPen(type).Capacity;
    public int GetTotalAnimalCount() => _pens.Values.Sum(pen => pen.AnimalCount);

    public List<AnimalPenSaveData> CaptureState() => _pens.OrderBy(pair => pair.Key)
        .Select(pair => pair.Value.CaptureState()).ToList();

    public void RestoreState(List<AnimalPenSaveData> data)
    {
        if (data == null || data.Count != _pens.Count) throw new ArgumentException("Save must contain every pen.");
        var types = new HashSet<AnimalType>();
        var ids = new HashSet<int>();
        foreach (var savedPen in data)
        {
            if (savedPen == null || !_definitions.ContainsKey(savedPen.AnimalType)
                || !types.Add(savedPen.AnimalType) || savedPen.FedDay < 0
                || savedPen.Animals == null || savedPen.Animals.Count > 20 || savedPen.StoredProducts == null)
                throw new ArgumentException("Invalid saved pen.");
            foreach (var animal in savedPen.Animals)
                if (animal == null || !ids.Add(animal.Id)) throw new ArgumentException("Animal IDs must be unique across pens.");
        }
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
        foreach (var pen in _pens.Values) pen.DetachAnimals();
        _pens = restored;
    }
}
