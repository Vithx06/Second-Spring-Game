using System;
using System.Linq;
using NUnit.Framework;

namespace SecondSpring.Tests.Integration
{
    [TestFixture, Category("Vu"), Category("Integration")]
    public sealed class VuIntegrationTests
    {
        private Farm _farm;

        [SetUp]
        public void SetUp() => _farm = new Farm();

        [Test, Description("Mua đủ 50 hạt vào kho, yêu cầu mua thêm bị từ chối và không trừ thêm tiền.")]
        public void SeedPurchase_RespectsInventoryLimitWithoutChargingRejectedBatch()
        {
            _farm.Shop.Buy(ItemType.RiceSeed, 50);
            var error = Assert.Throws<InventoryFullException>(() => _farm.Shop.Buy(ItemType.RiceSeed, 1));

            Assert.That(_farm.Inventory.GetQuantity(ItemType.RiceSeed), Is.EqualTo(50));
            Assert.That(_farm.Wallet.Balance, Is.EqualTo(500));
            Assert.That(error.ItemType, Is.EqualTo(ItemType.RiceSeed));
            Assert.That(error.RemainingCapacity, Is.Zero);
        }

        [Test, Description("Chợ báo đúng lỗi thiếu tiền, giữ nguyên ví và không nhập hàng vào kho.")]
        public void SeedPurchase_InsufficientMoneyKeepsInventoryAndBalanceUnchanged()
        {
            var farm = new Farm(balance: 10);

            var error = Assert.Throws<InsufficientMoneyException>(() => farm.Shop.Buy(ItemType.RiceSeed, 2));

            Assert.That(error.RequiredAmount, Is.EqualTo(20));
            Assert.That(error.AvailableAmount, Is.EqualTo(10));
            Assert.That(farm.Wallet.Balance, Is.EqualTo(10));
            Assert.That(farm.Inventory.GetItems(), Is.Empty);
        }

        [Test, Description("Gieo trên đất đã xới tiêu hao đúng một hạt cùng loại, không lấy nhầm hạt giống khác.")]
        public void Planting_ConsumesExactlyOneMatchingSeed()
        {
            _farm.Inventory.TryAdd(ItemType.RiceSeed, 2);
            _farm.Inventory.TryAdd(ItemType.CornSeed, 3);
            _farm.ReadyPlot();

            _farm.Plants.Plant(_farm.Plot, _farm.Rice);

            Assert.That(_farm.Inventory.GetQuantity(ItemType.RiceSeed), Is.EqualTo(1));
            Assert.That(_farm.Inventory.GetQuantity(ItemType.CornSeed), Is.EqualTo(3));
            Assert.That(_farm.Plot.Status, Is.EqualTo(FarmPlotStatus.HavePlant));
            Assert.That(_farm.Plot.CurrentCrop.Definition, Is.SameAs(_farm.Rice));
        }

        [Test, Description("Thiếu hạt thì gieo báo InsufficientItemsException và ô đất vẫn sẵn sàng, không tạo cây dở dang.")]
        public void Planting_WithoutSeedKeepsReadyPlotEmpty()
        {
            _farm.ReadyPlot();

            var error = Assert.Throws<InsufficientItemsException>(() => _farm.Plants.Plant(_farm.Plot, _farm.Rice));

            Assert.That(error.ItemType, Is.EqualTo(ItemType.RiceSeed));
            Assert.That(error.RequiredQuantity, Is.EqualTo(1));
            Assert.That(_farm.Plot.Status, Is.EqualTo(FarmPlotStatus.ReadyToSow));
            Assert.That(_farm.Plot.CurrentCrop, Is.Null);
            Assert.That(_farm.Inventory.GetItems(), Is.Empty);
        }

        [Test, Description("Bón phân lấy đúng một vật phẩm khỏi kho; bón lần hai bị từ chối và không mất thêm phân.")]
        public void Fertilizing_ConsumesOneItemAndRejectsSecondApplication()
        {
            _farm.PlantRice();
            _farm.Inventory.TryAdd(ItemType.YieldBoostFertilizer, 2);

            _farm.Plants.Fertilize(_farm.Plot, ItemType.YieldBoostFertilizer);
            Assert.Throws<InvalidActionException>(() => _farm.Plants.Fertilize(_farm.Plot, ItemType.YieldBoostFertilizer));

            Assert.That(_farm.Inventory.GetQuantity(ItemType.YieldBoostFertilizer), Is.EqualTo(1));
            Assert.That(_farm.Plot.CurrentCrop.FertilizerType, Is.EqualTo(FertilizerType.YieldBoost));
            Assert.That(_farm.Plot.CurrentCrop.CanFertilize(), Is.False);
        }

        [Test, Description("Đồng hồ phát triển cây qua hai giai đoạn đã tưới; thu hoạch nhập đúng sản lượng và để lại bã thân.")]
        public void ClockDrivenHarvest_AddsProductsAndLeavesResidue()
        {
            _farm.PlantRice();
            _farm.RipenRice();

            _farm.Plants.Harvest(_farm.Plot);

            Assert.That(_farm.Inventory.GetQuantity(ItemType.Rice), Is.EqualTo(3));
            Assert.That(_farm.Inventory.GetQuantity(ItemType.RiceSeed), Is.Zero);
            Assert.That(_farm.Plot.CurrentCrop, Is.Null);
            Assert.That(_farm.Plot.Status, Is.EqualTo(FarmPlotStatus.HaveResidue));
            Assert.That(_farm.Plot.ResidueType, Is.EqualTo(ResidueType.CropRemains));
        }

        [Test, Description("Sản lượng 4,5 đã chốt thành 5 phải giữ qua thu thất bại và khôi phục; đủ chỗ mới nhập trọn lượt.")]
        public void FullInventory_KeepsCommittedYieldAcrossFailedHarvestAndRestore()
        {
            var farm = new Farm(roundYieldUp: true);
            farm.PlantRice();
            farm.Inventory.TryAdd(ItemType.YieldBoostFertilizer, 1);
            farm.Plants.Fertilize(farm.Plot, ItemType.YieldBoostFertilizer);
            farm.RipenRice();
            farm.Inventory.TryAdd(ItemType.Rice, 96);

            var error = Assert.Throws<InventoryFullException>(() => farm.Plants.Harvest(farm.Plot));
            Assert.That(error.RequestedQuantity, Is.EqualTo(5));
            Assert.That(farm.Plot.CurrentCrop.State, Is.EqualTo(CropState.Ripe));
            Assert.That(farm.Inventory.GetQuantity(ItemType.Rice), Is.EqualTo(96));
            farm.Plants.RestoreState(farm.Plants.CaptureState());
            Assert.That(farm.Plot.CurrentCrop.CommittedYield, Is.EqualTo(5));
            Assert.Throws<InventoryFullException>(() => farm.Plants.Harvest(farm.Plot));
            farm.Inventory.TryRemove(ItemType.Rice, 1);
            farm.Plants.Harvest(farm.Plot);

            Assert.That(farm.Inventory.GetQuantity(ItemType.Rice), Is.EqualTo(100));
            Assert.That(farm.Plot.CurrentCrop, Is.Null);
        }

        [Test, Description("Phân thưởng từ minigame thật được nhận vào kho chung và bón cho cây, không dùng bản sao vật phẩm riêng.")]
        public void MinigameFertilizerReward_CanBeUsedByFarmingService()
        {
            var mini = new MinigameManager(_farm.Inventory, _farm.Clock, new Random(19));
            _farm.Clock.Subscribe(mini);
            _farm.Clock.Advance(11 * 12.5); // Tới lời mời đập chuột lúc 18:00.
            mini.StartSelected(MinigameType.WhackAMole);
            for (int hit = 0; hit < 20; hit++)
            {
                _farm.Clock.Advance(1);
                mini.Tick(1);
                var game = (WhackAMoleMinigame)mini.ActiveMinigame;
                mini.HandleInput(new MinigameInput { CellIndex = game.ActiveTargets.Single(), IsClick = true });
            }
            var reward = mini.PendingRewards.Single();
            Assert.That(mini.LastResult.IsWon, Is.True);
            Assert.That(reward.Value, Is.EqualTo(3));
            mini.ClaimReward(reward.Key);
            _farm.PlantRice();

            _farm.Plants.Fertilize(_farm.Plot, reward.Key);

            var fertilizer = FertilizerDefinition.CreateDefaults().Single(item => item.Item == reward.Key);
            Assert.That(_farm.Plot.CurrentCrop.FertilizerType, Is.EqualTo(fertilizer.Type));
            Assert.That(_farm.Inventory.GetQuantity(reward.Key), Is.EqualTo(2));
            Assert.That(mini.PendingRewards, Is.Empty);
        }

        [Test, Description("Mua 10 trứng hết 80, giao đơn nhận 100; không thể nhận thưởng đơn lần hai.")]
        public void DailyOrder_AcceptsPurchasedGoodsAndPaysOnlyOnce()
        {
            _farm.Shop.Buy(ItemType.ChickenEgg, 10);

            _farm.Shop.CompleteDailyOrder();
            Assert.Throws<DailyOrderUnavailableException>(() => _farm.Shop.CompleteDailyOrder());

            Assert.That(_farm.Wallet.Balance, Is.EqualTo(1020));
            Assert.That(_farm.Inventory.GetQuantity(ItemType.ChickenEgg), Is.Zero);
            Assert.That(_farm.Shop.GetDailyOrder().IsCompleted, Is.True);
        }

        [Test, Description("Ví từ chối thanh toán thì chợ hoàn lại kho; giao dịch tiếp theo vẫn chạy sau khi lỗi được xử lý.")]
        public void PaymentFailure_RollsBackInventoryAndReleasesTradeGuard()
        {
            var wallet = new RefusingPaymentWallet();
            var farm = new Farm(wallet: wallet);

            Assert.Throws<InvalidActionException>(() => farm.Shop.Buy(ItemType.RiceSeed, 2));
            Assert.That(farm.Wallet.Balance, Is.EqualTo(1000));
            Assert.That(farm.Inventory.GetItems(), Is.Empty);
            Assert.That(farm.Clock.IsStopped, Is.False);
            wallet.RefusePayment = false;
            farm.Shop.Buy(ItemType.RiceSeed, 2);

            Assert.That(farm.Inventory.GetQuantity(ItemType.RiceSeed), Is.EqualTo(2));
            Assert.That(farm.Wallet.Balance, Is.EqualTo(980));
        }

        // Fixture dùng cùng kho, ví và đồng hồ cho trồng trọt và chợ.
        private sealed class Farm
        {
            public readonly Inventory Inventory;
            public readonly IWallet Wallet;
            public readonly GameClock Clock = new GameClock();
            public readonly FarmPlot Plot = new FarmPlot(1, 1);
            public readonly CropDefinition Rice;
            public readonly FarmingService Plants;
            public readonly ShopFacade Shop;

            public Farm(int balance = 1000, IWallet wallet = null, bool roundYieldUp = false)
            {
                var items = ItemCatalog.CreateDefault();
                Inventory = new Inventory(items);
                Wallet = wallet ?? new Wallet(balance);
                var definitions = CropGameRules.CreateDefinitions();
                Rice = definitions.Single(item => item.Type == CropType.Rice);
                ICropCreator single = roundYieldUp ? (ICropCreator)new RoundingUpCreator() : new SingleHarvestCropCreator();
                Plants = new FarmingService(Inventory, new[] { Plot }, items,
                    new[] { single, new RegrowingCropCreator() }, FertilizerDefinition.CreateDefaults(), Clock, definitions);
                var catalog = ShopCatalog.CreateDefault(items);
                var purchases = new AnimalPurchaseService(Wallet, catalog, new AnimalPenRegistry(), Clock);
                Shop = new ShopFacade(Inventory, Wallet, catalog, Clock, purchases,
                    size => catalog.GetSellOffers().ToList().FindIndex(offer => offer.Item.Type == ItemType.ChickenEgg));
                Clock.Subscribe(Plants);
                Clock.Subscribe(Shop);
            }

            public void ReadyPlot()
            {
                Plants.Till(Plot);
                Clock.Advance(12.5);
            }

            public void PlantRice()
            {
                Inventory.TryAdd(ItemType.RiceSeed, 1);
                ReadyPlot();
                Plants.Plant(Plot, Rice);
            }

            public void RipenRice()
            {
                Plants.Water(Plot);
                Clock.Advance(24 * 12.5);
                Plants.Water(Plot);
                Clock.Advance(24 * 12.5);
            }
        }

        // Chốt nhánh làm tròn lên để test không phụ thuộc kết quả ngẫu nhiên 50/50.
        private sealed class RoundingUpCreator : ICropCreator
        {
            public bool CanCreate(CropDefinition definition) => definition.HarvestType == HarvestType.SingleHarvest;
            public Crop CreateCrop(CropDefinition definition) => new SingleHarvestCrop(definition, () => 0.9);
        }

        // Chỉ thay hành vi thanh toán để đi vào nhánh rollback; kho và chợ vẫn là các Model thật.
        private sealed class RefusingPaymentWallet : IWallet
        {
            private readonly Wallet _wallet = new Wallet();
            public bool RefusePayment = true;
            public int Balance => _wallet.Balance;
            public event Action<int> BalanceChanged
            {
                add { _wallet.BalanceChanged += value; }
                remove { _wallet.BalanceChanged -= value; }
            }
            public bool CanAfford(int amount) => _wallet.CanAfford(amount);
            public bool TrySpend(int amount) => !RefusePayment && _wallet.TrySpend(amount);
            public bool TryEarn(int amount) => _wallet.TryEarn(amount);
        }
    }
}
