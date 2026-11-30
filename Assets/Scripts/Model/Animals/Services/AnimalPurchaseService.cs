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

    // Mua trọn lô con non vào đúng chuồng/ao; ném lỗi cụ thể khi giao dịch không thực hiện được.
    public void BuyAnimal(AnimalType type, int quantity)
    {
        // BalanceChanged có thể gọi ngược service; chặn giao dịch lồng nhau khi lượt hiện tại chưa kết thúc.
        if (_clock.IsStopped) throw new GameNotRunningException("mua vật nuôi");
        if (_trading) throw new InvalidActionException("mua vật nuôi", "Một giao dịch khác đang được xử lý.");
        _trading = true;
        try
        {
            if (quantity <= 0) throw new InvalidQuantityException(quantity);
            if (!_definitions.TryGetValue(type, out var definition)) throw new OfferNotFoundException(type);
            int? price = _catalog.GetAnimalPrice(type);
            if (!price.HasValue) throw new OfferNotFoundException(type);
            // Nhân bằng long để phát hiện vượt giới hạn tiền trước khi ép về int hoặc tạo cá thể.
            long total = (long)price.Value * quantity;
            if (total > int.MaxValue) throw new InvalidQuantityException(quantity);
            if (!_wallet.CanAfford((int)total)) throw new InsufficientMoneyException((int)total, _wallet.Balance);
            var pen = _penRegistry.GetPen(type);
            if (!pen.CanAdd(quantity)) throw new PenFullException(type, quantity, pen.Capacity - pen.AnimalCount);
            var creator = ResolveCreator(definition);
            var animals = new List<Animal>(quantity);
            // Tạo đủ lô ở ngoài chuồng trước; creator lỗi không được thêm dở đàn hoặc làm mất tiền.
            for (int i = 0; i < quantity; i++)
            {
                var animal = creator.CreateAnimal(definition);
                if (animal == null || animal.Owner != null || !ReferenceEquals(animal.Definition, definition)
                    || animal.Age != 0 || animal.GrowthProgress != 0
                    || (animal is PeriodicProductAnimal periodic && periodic.ProductionProgress != 0))
                    throw new InvalidOperationException("Invalid animal creator result.");
                animals.Add(animal);
            }
            if (!pen.AddAnimals(animals)) throw new InvalidOperationException("Created animals cannot be added to the pen.");
            // Đưa đủ lô vào chuồng trước: khi ví phát BalanceChanged, người đọc thấy đàn đã cập nhật.
            if (_wallet.TrySpend((int)total)) return;
            // Ví từ chối thì chỉ gỡ lô vừa thêm, không ảnh hưởng đàn cũ, FedDay hay sản phẩm tồn.
            if (!pen.RemoveAnimals(animals))
            {
                _clock.Stop();
                throw new TransactionRollbackException("mua vật nuôi");
            }
            throw new InvalidActionException("mua vật nuôi", "Ví không thể hoàn tất thanh toán.");
        }
        // Luôn mở lại giao dịch sau khi trả kết quả hoặc gặp ngoại lệ.
        finally { _trading = false; }
    }

    // Tra creator duy nhất phù hợp nhóm sản xuất của giống đã được kiểm tra lúc khởi tạo service.
    private IAnimalCreator ResolveCreator(AnimalDefinition definition) =>
        _creators.Single(creator => creator.CanCreate(definition));
}
