using System;
using System.Collections.Generic;
using System.Linq;

public sealed class AnimalPurchaseService
{
    private readonly IWallet _wallet;
    private readonly ShopCatalog _catalog;
    private readonly AnimalPenRegistry _penRegistry;
    private readonly Dictionary<AnimalType, AnimalDefinition> _definitions;
    private readonly List<IAnimalCreator> _creators;
    private bool _trading;

    public AnimalPurchaseService(IWallet wallet, ShopCatalog catalog, AnimalPenRegistry penRegistry,
        IEnumerable<AnimalDefinition> definitions = null, IEnumerable<IAnimalCreator> creators = null)
    {
        _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _penRegistry = penRegistry ?? throw new ArgumentNullException(nameof(penRegistry));
        _definitions = new Dictionary<AnimalType, AnimalDefinition>();
        _creators = (creators ?? new IAnimalCreator[] {
            new PeriodicProductAnimalCreator(), new HarvestOnlyAnimalCreator()
        }).ToList();
        if (_creators.Any(creator => creator == null)) throw new ArgumentException("Null animal creator.");
        var types = (AnimalType[])Enum.GetValues(typeof(AnimalType));
        foreach (var definition in definitions ?? types.Select(type => _penRegistry.GetPen(type).Definition))
        {
            if (definition == null || _definitions.ContainsKey(definition.Type)
                || !ReferenceEquals(definition, _penRegistry.GetPen(definition.Type).Definition))
                throw new ArgumentException("Purchase definitions must match the registered pens.");
            if (_creators.Count(creator => creator.CanCreate(definition)) != 1)
                throw new ArgumentException("Each animal definition requires exactly one creator.");
            _definitions.Add(definition.Type, definition);
        }
        if (_definitions.Count != types.Length) throw new ArgumentException("Missing animal definitions.");
    }

    public TradeResult BuyAnimal(AnimalType type, int quantity)
    {
        if (_trading) return TradeResult.TransactionFailed;
        _trading = true;
        try
        {
            if (quantity <= 0) return TradeResult.InvalidQuantity;
            if (!_definitions.TryGetValue(type, out var definition)) return TradeResult.OfferNotFound;
            int? price = _catalog.GetAnimalPrice(type);
            if (!price.HasValue) return TradeResult.OfferNotFound;
            long total = (long)price.Value * quantity;
            if (total > int.MaxValue) return TradeResult.TransactionFailed;
            if (!_wallet.CanAfford((int)total)) return TradeResult.NotEnoughMoney;
            var pen = _penRegistry.GetPen(type);
            if (!pen.CanAdd(quantity)) return TradeResult.PenFull;
            var creator = ResolveCreator(definition);
            var animals = new List<Animal>(quantity);
            for (int i = 0; i < quantity; i++)
            {
                var animal = creator.CreateAnimal(definition);
                if (animal == null || animal.Owner != null || !ReferenceEquals(animal.Definition, definition)
                    || animal.Age != 0 || animal.GrowthProgress != 0
                    || (animal is PeriodicProductAnimal periodic && periodic.ProductionProgress != 0))
                    return TradeResult.TransactionFailed;
                animals.Add(animal);
            }
            if (!pen.AddAnimals(animals)) return TradeResult.TransactionFailed;
            // Đưa đủ lô vào chuồng trước: khi ví phát BalanceChanged, người đọc thấy đàn đã cập nhật.
            if (_wallet.TrySpend((int)total)) return TradeResult.Success;
            if (!pen.RemoveAnimals(animals)) throw new InvalidOperationException("Animal purchase rollback failed.");
            return TradeResult.TransactionFailed;
        }
        finally { _trading = false; }
    }

    private IAnimalCreator ResolveCreator(AnimalDefinition definition) =>
        _creators.Single(creator => creator.CanCreate(definition));
}
