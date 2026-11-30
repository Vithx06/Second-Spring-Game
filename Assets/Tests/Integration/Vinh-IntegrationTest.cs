using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace SecondSpring.Tests.Integration
{
    [TestFixture, Category("Vinh"), Category("Integration")]
    public sealed class VinhIntegrationTests
    {
        private Farm _farm;
        private string _saveDirectory;

        [SetUp]
        public void SetUp()
        {
            _farm = new Farm();
            _saveDirectory = Path.Combine(Path.GetTempPath(), "SecondSpring.Tests." + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            // Chỉ xóa hai tệp thử nghiệm đã đặt tên trong thư mục riêng của test này.
            foreach (string name in new[] { "save.json", "save.json.tmp" })
            {
                string path = Path.Combine(_saveDirectory, name);
                if (File.Exists(path)) File.Delete(path);
            }
            if (Directory.Exists(_saveDirectory)) Directory.Delete(_saveDirectory);
        }

        [Test, Description("Mua qua chợ trừ tiền đúng một lần, thêm con non vào chuồng và không thêm vật nuôi vào kho.")]
        public void ShopPurchase_ChargesOnceAndAddsJuvenilesToCorrectPen()
        {
            _farm.Shop.BuyAnimal(AnimalType.Chicken, 2);

            var chickens = _farm.Pens.GetPen(AnimalType.Chicken).CaptureState().Animals;
            Assert.That(_farm.Wallet.Balance, Is.EqualTo(960));
            Assert.That(chickens.Count, Is.EqualTo(2));
            Assert.That(chickens.Select(animal => animal.Id).Distinct().Count(), Is.EqualTo(2));
            Assert.That(chickens.All(animal => animal.Age == 0 && animal.GrowthProgress == 0), Is.True);
            Assert.That(_farm.Pens.GetOwnedCount(AnimalType.Duck), Is.Zero);
            Assert.That(_farm.Inventory.GetItems(), Is.Empty);
        }

        [Test, Description("Chuồng chỉ còn một chỗ thì yêu cầu mua hai con bị từ chối, không trừ tiền hoặc thêm một phần đàn.")]
        public void Purchase_InsufficientPenSpaceKeepsWalletAndHerdUnchanged()
        {
            _farm.Shop.BuyAnimal(AnimalType.Chicken, 19);
            int balance = _farm.Wallet.Balance;
            var ids = _farm.Pens.GetPen(AnimalType.Chicken).CaptureState().Animals.Select(animal => animal.Id).ToArray();

            var error = Assert.Throws<PenFullException>(() => _farm.Shop.BuyAnimal(AnimalType.Chicken, 2));

            Assert.That(error.RequestedQuantity, Is.EqualTo(2));
            Assert.That(error.RemainingCapacity, Is.EqualTo(1));
            Assert.That(_farm.Wallet.Balance, Is.EqualTo(balance));
            Assert.That(_farm.Pens.GetPen(AnimalType.Chicken).CaptureState().Animals.Select(animal => animal.Id), Is.EqualTo(ids));
        }

        [Test, Description("Cho sáu gà ăn tốn hai thức ăn, không được ăn lần hai; gà mua sau bữa vẫn được tính ngày nuôi.")]
        public void Feeding_ChargesOnceAndIncludesAnimalsBoughtAfterMeal()
        {
            _farm.Shop.BuyAnimal(AnimalType.Chicken, 6);
            _farm.Inventory.TryAdd(ItemType.PoultryFeed, 3);

            _farm.Animals.FeedPen(AnimalType.Chicken);
            Assert.Throws<InvalidActionException>(() => _farm.Animals.FeedPen(AnimalType.Chicken));
            _farm.Shop.BuyAnimal(AnimalType.Chicken, 4);
            _farm.Clock.Advance(17 * 12.5); // Từ 07:00 tới 00:00 ngày kế tiếp.

            Assert.That(_farm.Inventory.GetQuantity(ItemType.PoultryFeed), Is.EqualTo(1));
            Assert.That(_farm.Clock.Day, Is.EqualTo(2));
            var animals = _farm.Pens.GetPen(AnimalType.Chicken).CaptureState().Animals;
            Assert.That(animals.Count, Is.EqualTo(10));
            Assert.That(animals.All(animal => animal.Age == 1 && animal.GrowthProgress == 1), Is.True);
        }

        [Test, Description("Kết toán theo đồng hồ giữ tiến độ sản xuất của bò qua ngày bỏ ăn và cộng sữa đủ chu kỳ.")]
        public void ClockAndFeeding_CowProductionContinuesAfterSkippedMealDay()
        {
            _farm.Clock.Advance(7 * 12.5); // Tới giờ ăn của bò lúc 14:00.
            _farm.Shop.BuyAnimal(AnimalType.Cow, 1);
            _farm.Inventory.TryAdd(ItemType.LivestockFeed, 10);
            for (int day = 0; day < 7; day++)
            {
                _farm.Animals.FeedPen(AnimalType.Cow);
                _farm.Clock.Advance(300);
            }
            var cow = (PeriodicProductAnimal)_farm.Pens.GetPen(AnimalType.Cow).SelectAdults(1).Single();

            _farm.Animals.FeedPen(AnimalType.Cow);
            _farm.Clock.Advance(300);
            Assert.That(cow.ProductionProgress, Is.EqualTo(1));
            _farm.Clock.Advance(300); // Một ngày bỏ ăn.
            Assert.That(cow.ProductionProgress, Is.EqualTo(1));
            Assert.That(_farm.Pens.GetPen(AnimalType.Cow).GetStoredProducts(), Is.Empty);
            _farm.Animals.FeedPen(AnimalType.Cow);
            _farm.Clock.Advance(300);

            Assert.That(cow.ProductionProgress, Is.Zero);
            Assert.That(_farm.Pens.GetPen(AnimalType.Cow).GetStoredProducts()[ItemType.Milk], Is.EqualTo(2));
        }

        [Test, Description("Kho có 98 trứng chỉ nhận thêm hai; ba trứng còn lại giữ trong chuồng và lần thu khi kho đầy bị từ chối.")]
        public void ProductCollection_TakesOnlyFreeInventorySpaceAndKeepsRemainder()
        {
            _farm.Shop.BuyAnimal(AnimalType.Chicken, 5);
            _farm.Inventory.TryAdd(ItemType.PoultryFeed, 4);
            for (int day = 0; day < 4; day++)
            {
                _farm.Animals.FeedPen(AnimalType.Chicken);
                _farm.Clock.Advance(300);
            }
            _farm.Inventory.TryAdd(ItemType.ChickenEgg, 98);

            _farm.Animals.CollectProducts(AnimalType.Chicken, ItemType.ChickenEgg);
            var error = Assert.Throws<InventoryFullException>(() => _farm.Animals.CollectProducts(AnimalType.Chicken, ItemType.ChickenEgg));

            Assert.That(error.ItemType, Is.EqualTo(ItemType.ChickenEgg));
            Assert.That(_farm.Inventory.GetQuantity(ItemType.ChickenEgg), Is.EqualTo(100));
            Assert.That(_farm.Pens.GetPen(AnimalType.Chicken).GetStoredProducts()[ItemType.ChickenEgg], Is.EqualTo(3));
        }

        [Test, Description("Thưởng cắt cỏ đi vào kho chung và được AnimalService sử dụng để cho đúng nhóm vật nuôi ăn.")]
        public void GrassReward_CanBeClaimedAndUsedAsAnimalFeed()
        {
            _farm.Clock.Advance(23 * 12.5); // Tới lời mời cắt cỏ lúc 06:00 ngày 2.
            _farm.Mini.StartSelected(MinigameType.GrassCutting);
            var game = (GrassCuttingMinigame)_farm.Mini.ActiveMinigame;
            foreach (int cell in Enumerable.Range(0, 100).Where(cell => !game.Rocks.Contains(cell)).Take(72))
                _farm.Mini.HandleInput(new MinigameInput { CellIndex = cell, IsHover = true });
            var reward = _farm.Mini.PendingRewards.Single();
            Assert.That(reward.Value, Is.EqualTo(3));
            Assert.That(_farm.Mini.LastResult.IsWon, Is.True);

            _farm.Mini.ClaimReward(reward.Key);
            AnimalType type = reward.Key == ItemType.PoultryFeed ? AnimalType.Chicken
                : reward.Key == ItemType.LivestockFeed ? AnimalType.Pig : AnimalType.Fish;
            _farm.Shop.BuyAnimal(type, 1);
            int feedHour = _farm.Pens.GetPen(type).Definition.FeedStartHour;
            _farm.Clock.Advance((feedHour - _farm.Clock.Hour) * 12.5);
            _farm.Animals.FeedPen(type);

            Assert.That(_farm.Inventory.GetQuantity(reward.Key), Is.EqualTo(2));
            Assert.That(_farm.Pens.GetPen(type).FedDay, Is.EqualTo(2));
            Assert.That(_farm.Mini.PendingRewards, Is.Empty);
        }

        [Test, Description("Tiền bán hàng đạt mục tiêu sẽ xét thắng ngay, dừng đồng hồ, hủy minigame và chặn mua tiếp.")]
        public void ShopSale_ReachingGoalStopsFarmAndCancelsMinigame()
        {
            var farm = new Farm(moneyGoal: 1050);
            farm.Clock.Advance(11 * 12.5);
            farm.Mini.StartSelected(MinigameType.WhackAMole);
            farm.Inventory.TryAdd(ItemType.ChickenEgg, 10);

            farm.Shop.Sell(ItemType.ChickenEgg, 10);

            Assert.That(farm.Wallet.Balance, Is.EqualTo(1050));
            Assert.That(farm.Inventory.GetQuantity(ItemType.ChickenEgg), Is.Zero);
            Assert.That(farm.Win.Status, Is.EqualTo(GameStatus.Won));
            Assert.That(farm.Clock.IsStopped, Is.True);
            Assert.That(farm.Mini.ActiveMinigame, Is.Null);
            Assert.Throws<GameNotRunningException>(() => farm.Shop.BuyAnimal(AnimalType.Chicken, 1));
            Assert.That(farm.Pens.GetTotalAnimalCount(), Is.Zero);
        }

        [Test, Description("Lưu/tải JSON phục hồi chung cây, đàn, bữa ăn, ví, kho, phần thời gian lẻ, đơn đã giao và thưởng chưa nhận.")]
        public void JsonSaveLoad_RestoresSharedModelStateWithoutRepeatingTransactions()
        {
            var saves = _farm.CreateSaveManager(Path.Combine(_saveDirectory, "save.json"));
            _farm.Shop.BuyAnimal(AnimalType.Chicken, 2);
            _farm.Inventory.TryAdd(ItemType.PoultryFeed, 3);
            _farm.Animals.FeedPen(AnimalType.Chicken);
            _farm.Shop.Buy(ItemType.ChickenEgg, 10);
            _farm.Shop.CompleteDailyOrder();
            _farm.Mini.RestoreState(new MinigameSaveData {
                PendingRewards = new Dictionary<ItemType, int> { { ItemType.FishFeed, 3 } }
            });
            _farm.Inventory.TryAdd(ItemType.FishFeed, 49);
            _farm.Mini.ClaimReward(ItemType.FishFeed); // Lưu lại hai thức ăn còn chờ nhận.
            _farm.Inventory.TryAdd(ItemType.RiceSeed, 1);
            _farm.Plants.Till(_farm.Plot);
            _farm.Clock.Advance(12.5);
            _farm.Plants.Plant(_farm.Plot, _farm.Crops.Single(item => item.Type == CropType.Rice));
            _farm.Plants.Water(_farm.Plot);
            _farm.Clock.Advance(1.25);
            _farm.Clock.SetSpeed(5);
            double savedMinute = _farm.Clock.MinuteOfDay;
            var savedCrop = _farm.Plot.CurrentCrop.CaptureState();
            saves.SaveGame();

            _farm.Wallet.TrySpend(10);
            _farm.Shop.BuyAnimal(AnimalType.Duck, 1);
            _farm.Inventory.TryRemove(ItemType.FishFeed, 20);
            _farm.Mini.ClaimReward(ItemType.FishFeed);
            for (int count = 0; count < 4; count++) _farm.Plants.Water(_farm.Plot);
            Assert.That(_farm.Plot.CurrentCrop, Is.Null);
            _farm.Clock.Advance(1);
            int balanceEvents = 0;
            _farm.Wallet.BalanceChanged += balance => balanceEvents++;
            saves.LoadGame();

            Assert.That(_farm.Wallet.Balance, Is.EqualTo(980));
            Assert.That(balanceEvents, Is.Zero);
            Assert.That(_farm.Pens.GetOwnedCount(AnimalType.Chicken), Is.EqualTo(2));
            Assert.That(_farm.Pens.GetOwnedCount(AnimalType.Duck), Is.Zero);
            Assert.That(_farm.Inventory.GetQuantity(ItemType.PoultryFeed), Is.EqualTo(2));
            Assert.That(_farm.Inventory.GetQuantity(ItemType.FishFeed), Is.EqualTo(50));
            Assert.That(_farm.Mini.PendingRewards[ItemType.FishFeed], Is.EqualTo(2));
            Assert.That(_farm.Plot.Status, Is.EqualTo(FarmPlotStatus.HavePlant));
            Assert.That(_farm.Plot.CurrentCrop.State, Is.EqualTo(savedCrop.State));
            Assert.That(_farm.Plot.CurrentCrop.WateringCount, Is.EqualTo(1));
            Assert.That(_farm.Plot.CurrentCrop.GrowthTimeRemaining, Is.EqualTo(savedCrop.GrowthTimeRemaining).Within(0.0001f));
            Assert.That(_farm.Clock.MinuteOfDay, Is.EqualTo(savedMinute).Within(0.0001));
            Assert.That(_farm.Clock.SpeedMultiplier, Is.EqualTo(5));
            Assert.Throws<DailyOrderUnavailableException>(() => _farm.Shop.CompleteDailyOrder());
            Assert.Throws<InvalidActionException>(() => _farm.Animals.FeedPen(AnimalType.Chicken));
            // Đi qua nửa đêm để xác nhận service mới kết toán đúng một ngày sau tải.
            _farm.Clock.Advance(17 * 12.5 / 5);
            Assert.That(_farm.Clock.Day, Is.EqualTo(2));
            Assert.That(_farm.Pens.GetPen(AnimalType.Chicken).CaptureState().Animals.All(animal => animal.Age == 1), Is.True);
        }

        [Test, Description("Tải lỗi và callback rollback cũng lỗi phải giữ cả hai nguyên nhân, dừng ván và cho phép tải lại bản hợp lệ.")]
        public void FailedLoadAndRollback_StopsClockAndPreservesBothCauses()
        {
            string path = Path.Combine(_saveDirectory, "save.json");
            var saves = _farm.CreateSaveManager(path);
            saves.SaveGame();
            _farm.Wallet.TrySpend(10);
            var loadError = new InvalidOperationException("Lỗi đồng bộ sau tải.");
            var rollbackError = new InvalidOperationException("Lỗi đồng bộ khi rollback.");
            int callbacks = 0;
            var broken = _farm.CreateSaveManager(path, () => {
                callbacks++;
                if (callbacks == 1) throw loadError;
                throw rollbackError;
            });

            var error = Assert.Throws<SaveRecoveryException>(() => broken.LoadGame());

            Assert.That(error.LoadError, Is.SameAs(loadError));
            Assert.That(error.RollbackError, Is.SameAs(rollbackError));
            Assert.That(_farm.Clock.IsStopped, Is.True);
            Assert.That(broken.HasSaveGame(), Is.True);
            saves.LoadGame();
            Assert.That(_farm.Clock.IsStopped, Is.False);
            Assert.That(_farm.Wallet.Balance, Is.EqualTo(1000));
        }

        [Test, Description("00:00 ngày 366 phải xét thua trước khi chợ sinh đơn ngày mới.")]
        public void Deadline_LosesBeforeDay366BusinessRuns()
        {
            var farm = new Farm(startDay: 365, startHour: 23);

            farm.Clock.Advance(12.5);

            Assert.That(farm.Clock.Day, Is.EqualTo(366));
            Assert.That(farm.Clock.Hour, Is.Zero);
            Assert.That(farm.Win.Status, Is.EqualTo(GameStatus.Lost));
            Assert.That(farm.Clock.IsStopped, Is.True);
            Assert.That(farm.Shop.GetDailyOrder().Day, Is.EqualTo(365));
            Assert.Throws<GameNotRunningException>(() => farm.Animals.FeedPen(AnimalType.Chicken));
        }

        // Fixture chỉ nối các Model thật; không chứa luật nghiệp vụ hoặc tạo đối tượng trong scene.
        private sealed class Farm
        {
            public readonly ItemCatalog Items = ItemCatalog.CreateDefault();
            public readonly Inventory Inventory;
            public readonly Wallet Wallet = new Wallet();
            public readonly GameClock Clock = new GameClock();
            public readonly AnimalPenRegistry Pens = new AnimalPenRegistry();
            public readonly FarmPlot Plot = new FarmPlot(1, 1);
            public readonly CropDefinition[] Crops = CropGameRules.CreateDefinitions();
            public readonly FarmingService Plants;
            public AnimalService Animals { get; private set; }
            public readonly MinigameManager Mini;
            public readonly ShopFacade Shop;
            public readonly WinConditionManager Win;

            public Farm(int moneyGoal = 100000, int startDay = 1, int startHour = 7)
            {
                Clock.RestoreState(new GameClockSaveData { CurrentDay = startDay, CurrentHour = startHour, SpeedMultiplier = 1 });
                Inventory = new Inventory(Items);
                Mini = new MinigameManager(Inventory, Clock, new Random(42));
                Win = new WinConditionManager(Wallet, Clock, Mini.CancelActiveGame, moneyGoal);
                Wallet.BalanceChanged += Win.OnBalanceChanged;
                Clock.Subscribe(Win); // Xét hạn trước các nghiệp vụ ngày mới.
                Plants = new FarmingService(Inventory, new[] { Plot }, Items,
                    new ICropCreator[] { new SingleHarvestCropCreator(), new RegrowingCropCreator() },
                    FertilizerDefinition.CreateDefaults(), Clock, Crops);
                var catalog = ShopCatalog.CreateDefault(Items);
                var purchase = new AnimalPurchaseService(Wallet, catalog, Pens, Clock);
                Shop = new ShopFacade(Inventory, Wallet, catalog, Clock, purchase,
                    size => catalog.GetSellOffers().ToList().FindIndex(offer => offer.Item.Type == ItemType.ChickenEgg));
                Clock.Subscribe(Plants);
                Clock.Subscribe(Shop);
                Clock.Subscribe(Mini);
                RecreateAnimals();
            }

            public SaveManager CreateSaveManager(string path, Action onStateRestored = null) =>
                new SaveManager(Plants, Pens, Inventory, Wallet, Clock, Mini, Win,
                    new JsonSaveRepository(path), Shop, onStateRestored ?? RecreateAnimals);

            private void RecreateAnimals()
            {
                if (Animals != null) Clock.Unsubscribe(Animals);
                Animals = new AnimalService(Pens, Inventory, Clock);
                Clock.Subscribe(Animals);
            }
        }
    }
}
