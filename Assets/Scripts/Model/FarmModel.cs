using System;
using System.Collections.Generic;

// Giữ các Model của cùng một ván để các nghiệp vụ dùng chung kho, ví, đồng hồ và đàn.
public sealed class FarmModel
{
    public ItemCatalog Catalog { get; }
    public Inventory Inventory { get; }
    public Wallet Wallet { get; }
    public GameClock Clock { get; }
    public IReadOnlyList<CropDefinition> CropDefinitions { get; }
    public FarmingService Farming { get; }
    public AnimalPenRegistry Pens { get; }
    public AnimalService Animals { get; }
    public AnimalPurchaseService AnimalPurchases { get; }
    public ShopCatalog MarketCatalog { get; }
    public ShopFacade Shop { get; }

    // Khởi tạo ván với các ô đất đã được tạo sẵn; lượt nối sự kiện sẽ đăng ký dịch vụ vào đồng hồ sau.
    public FarmModel(IEnumerable<FarmPlot> plots)
    {
        if (plots == null) throw new ArgumentNullException(nameof(plots));
        Catalog = ItemCatalog.CreateDefault();
        Inventory = new Inventory(Catalog);
        Wallet = new Wallet();
        Clock = new GameClock();

        CropDefinitions = Array.AsReadOnly(CropGameRules.CreateDefinitions());
        Farming = new FarmingService(Inventory, plots, Catalog,
            new ICropCreator[] { new SingleHarvestCropCreator(), new RegrowingCropCreator() },
            FertilizerDefinition.CreateDefaults(), CropDefinitions);

        Pens = new AnimalPenRegistry();
        Animals = new AnimalService(Pens, Inventory, Clock);
        MarketCatalog = ShopCatalog.CreateDefault(Catalog);
        AnimalPurchases = new AnimalPurchaseService(Wallet, MarketCatalog, Pens);
        // Chợ chuyển mua con giống cho dịch vụ chăn nuôi; dịch vụ này xử lý cả tiền và đàn.
        Shop = new ShopFacade(Inventory, Wallet, MarketCatalog, Clock, AnimalPurchases.BuyAnimal);
    }
}
