using System;
using System.Collections.Generic;
using System.Linq;

public sealed class AnimalPurchaseService
{
    private readonly IWallet _wallet;
    private readonly ShopCatalog _catalog;
    private readonly AnimalPenRegistry _penRegistry;
    private readonly GameClock _clock;
    private readonly Dictionary<AnimalType, AnimalDefinition> _definitions;
    private readonly List<IAnimalCreator> _creators;
    private bool _trading;

    // Nối ví, bảng giá và chuồng; kiểm tra các cấu hình dùng chung và creator trước khi cho phép mua.
    public AnimalPurchaseService(IWallet wallet, ShopCatalog catalog, AnimalPenRegistry penRegistry, GameClock clock,
        IEnumerable<AnimalDefinition> definitions = null, IEnumerable<IAnimalCreator> creators = null)
    {
        _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _penRegistry = penRegistry ?? throw new ArgumentNullException(nameof(penRegistry));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _definitions = new Dictionary<AnimalType, AnimalDefinition>();
        _creators = (creators ?? new IAnimalCreator[] {
            new PeriodicProductAnimalCreator(), new HarvestOnlyAnimalCreator()
        }).ToList();
        if (_creators.Any(creator => creator == null)) throw new ArgumentException("Null animal creator.");
        var types = (AnimalType[])Enum.GetValues(typeof(AnimalType));
        // Mặc định lấy chính cấu hình của chuồng để cá thể tạo ra được AddAnimals chấp nhận.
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

    // Mua trọn lô con non vào đúng chuồng/ao; trả kết quả lỗi nếu thiếu tiền, thiếu chỗ hoặc lô không hợp lệ.
    public TradeResult BuyAnimal(AnimalType type, int quantity)
    {
        // BalanceChanged có thể gọi ngược service; chặn giao dịch lồng nhau khi lượt hiện tại chưa kết thúc.
        if (_trading || _clock.IsStopped) return TradeResult.TransactionFailed;
        _trading = true;
        try
        {
            if (quantity <= 0) return TradeResult.InvalidQuantity;
            if (!_definitions.TryGetValue(type, out var definition)) return TradeResult.OfferNotFound;
            int? price = _catalog.GetAnimalPrice(type);
            if (!price.HasValue) return TradeResult.OfferNotFound;
            // Nhân bằng long để phát hiện vượt giới hạn tiền trước khi ép về int hoặc tạo cá thể.
            long total = (long)price.Value * quantity;
            if (total > int.MaxValue) return TradeResult.TransactionFailed;
            if (!_wallet.CanAfford((int)total)) return TradeResult.NotEnoughMoney;
            var pen = _penRegistry.GetPen(type);
            if (!pen.CanAdd(quantity)) return TradeResult.PenFull;
            var creator = ResolveCreator(definition);
            var animals = new List<Animal>(quantity);
            // Tạo đủ lô ở ngoài chuồng trước; creator lỗi không được thêm dở đàn hoặc làm mất tiền.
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
            // Ví từ chối thì chỉ gỡ lô vừa thêm, không ảnh hưởng đàn cũ, FedDay hay sản phẩm tồn.
            if (!pen.RemoveAnimals(animals)) throw new InvalidOperationException("Animal purchase rollback failed.");
            return TradeResult.TransactionFailed;
        }
        // Luôn mở lại giao dịch sau khi trả kết quả hoặc gặp ngoại lệ.
        finally { _trading = false; }
    }

    // Tra creator duy nhất phù hợp nhóm sản xuất của giống đã được kiểm tra lúc khởi tạo service.
    private IAnimalCreator ResolveCreator(AnimalDefinition definition) =>
        _creators.Single(creator => creator.CanCreate(definition));
}
