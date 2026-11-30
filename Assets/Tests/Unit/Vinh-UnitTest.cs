using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace SecondSpring.Tests.Unit
{
    [TestFixture, Category("Vinh"), Category("Unit")]
    public sealed class VinhUnitTests
    {
        [Test, Description("Gà đủ ba ngày ăn mới trưởng thành, quả trứng đầu xuất hiện ở ngày ăn thứ tư.")]
        public void Chicken_ProducesFirstEggOnFourthFedDay()
        {
            var definition = AnimalDefinition.CreateDefaults().Single(item => item.Type == AnimalType.Chicken);
            var chicken = new PeriodicProductAnimal(definition);

            Assert.That(chicken.AdvanceOneDay(true), Is.Zero);
            Assert.That(chicken.AdvanceOneDay(true), Is.Zero);
            Assert.That(chicken.IsAdult(), Is.False);
            Assert.That(chicken.AdvanceOneDay(true), Is.Zero);
            Assert.That(chicken.IsAdult(), Is.True);
            Assert.That(chicken.AdvanceOneDay(true), Is.EqualTo(1));
            Assert.That(chicken.Age, Is.EqualTo(4));
        }

        [Test, Description("Bò bỏ ăn chỉ dừng sản xuất, không mất ngày sản xuất đã tích trước đó.")]
        public void Cow_KeepsProductionProgressAcrossUnfedDay()
        {
            var definition = AnimalDefinition.CreateDefaults().Single(item => item.Type == AnimalType.Cow);
            var cow = new PeriodicProductAnimal(definition);
            for (int day = 0; day < 7; day++) cow.AdvanceOneDay(true);

            Assert.That(cow.AdvanceOneDay(true), Is.Zero);
            Assert.That(cow.ProductionProgress, Is.EqualTo(1));
            Assert.That(cow.AdvanceOneDay(false), Is.Zero);
            Assert.That(cow.ProductionProgress, Is.EqualTo(1));
            Assert.That(cow.AdvanceOneDay(true), Is.EqualTo(2));
            Assert.That(cow.ProductionProgress, Is.Zero);
        }

        [Test, Description("Chọn con trưởng thành theo ID tăng dần, bỏ qua con non và chưa xóa con đã chọn.")]
        public void Pen_SelectsAdultsByAscendingIdWithoutRemovingThem()
        {
            var definition = AnimalDefinition.CreateDefaults().Single(item => item.Type == AnimalType.Chicken);
            var juvenile = new PeriodicProductAnimal(definition);
            var firstAdult = new PeriodicProductAnimal(definition);
            var secondAdult = new PeriodicProductAnimal(definition);
            for (int day = 0; day < 3; day++)
            {
                firstAdult.AdvanceOneDay(true);
                secondAdult.AdvanceOneDay(true);
            }
            var pen = new AnimalPen(definition);
            Assert.That(pen.AddAnimals(new Animal[] { secondAdult, juvenile, firstAdult }), Is.True);

            var selected = pen.SelectAdults(2);

            Assert.That(selected.Select(animal => animal.Id), Is.EqualTo(new[] { firstAdult.Id, secondAdult.Id }));
            Assert.That(pen.AnimalCount, Is.EqualTo(3));
            Assert.That(pen.SelectAdults(3), Is.Empty);
        }

        [Test, Description("Một frame ở tốc độ x5 vẫn phát đủ mốc giờ và ngày theo đúng thứ tự qua nửa đêm.")]
        public void Clock_EmitsEveryBoundaryWhenFastFrameCrossesMidnight()
        {
            var clock = new GameClock();
            clock.RestoreState(new GameClockSaveData { CurrentDay = 1, CurrentHour = 22, SpeedMultiplier = 5 });
            var listener = new RecordingListener();
            clock.Subscribe(listener);

            clock.Advance(7.5); // 7,5 giây thực ở x5 tương ứng 3 giờ game.

            Assert.That(listener.Events, Is.EqualTo(new[] { "H1:23", "D2", "H2:0", "H2:1" }));
            Assert.That(listener.ElapsedHours, Is.EqualTo(3f).Within(0.0001f));
            Assert.That(clock.Day, Is.EqualTo(2));
            Assert.That(clock.Hour, Is.EqualTo(1));
        }

        [Test, Description("Bấm ô trống không mất mạng; bỏ lỡ ba chuột thì kết thúc lượt thua và không có thưởng.")]
        public void WhackAMole_EmptyClickIsHarmlessButThreeMissesLose()
        {
            var game = new WhackAMoleMinigame(new System.Random(7));
            game.StartGame();
            game.HandleInput(new MinigameInput { CellIndex = 0, IsClick = true });
            Assert.That(game.Lives, Is.EqualTo(3));

            game.Tick(3.5f);

            Assert.That(game.Lives, Is.Zero);
            Assert.That(game.Status, Is.EqualTo(MinigameStatus.Lost));
            Assert.That(game.Result.IsWon, Is.False);
            Assert.That(game.Result.RewardQuantity, Is.Zero);
        }

        [Test, Description("Con non vẫn tăng tuổi khi bỏ ăn nhưng chỉ tăng tiến độ trưởng thành vào ngày đủ ăn.")]
        public void Juvenile_UnfedDaysIncreaseAgeWithoutGrowth()
        {
            var definition = AnimalDefinition.CreateDefaults().Single(item => item.Type == AnimalType.Chicken);
            var chicken = new PeriodicProductAnimal(definition);

            chicken.AdvanceOneDay(false);
            chicken.AdvanceOneDay(true);
            chicken.AdvanceOneDay(false);

            Assert.That(chicken.Age, Is.EqualTo(3));
            Assert.That(chicken.GrowthProgress, Is.EqualTo(1));
            Assert.That(chicken.IsAdult(), Is.False);
            Assert.That(chicken.ProductionProgress, Is.Zero);
        }

        [Test, Description("Lượng thức ăn làm tròn lên theo nhóm năm con: chuồng trống cần 0, năm con cần 1, sáu con cần 2.")]
        public void Pen_FeedRequirementRoundsUpAtFiveAnimalBoundary()
        {
            var definition = AnimalDefinition.CreateDefaults().Single(item => item.Type == AnimalType.Chicken);
            var pen = new AnimalPen(definition);
            Assert.That(pen.GetFeedRequired(), Is.Zero);
            var firstGroup = Enumerable.Range(0, 5).Select(index => (Animal)new PeriodicProductAnimal(definition)).ToArray();
            Assert.That(pen.AddAnimals(firstGroup), Is.True);
            Assert.That(pen.GetFeedRequired(), Is.EqualTo(1));

            Assert.That(pen.AddAnimals(new Animal[] { new PeriodicProductAnimal(definition) }), Is.True);

            Assert.That(pen.AnimalCount, Is.EqualTo(6));
            Assert.That(pen.GetFeedRequired(), Is.EqualTo(2));
        }

        [Test, Description("Giữ con trỏ trên cùng một đá chỉ mất một mạng; rời đá rồi quay lại mới mất thêm mạng.")]
        public void GrassCutting_RepeatedRockContactCostsOneLifeUntilPointerLeaves()
        {
            var game = new GrassCuttingMinigame(new System.Random(7));
            game.StartGame();
            int rock = game.Rocks.First();
            int grass = Enumerable.Range(0, 100).First(cell => !game.Rocks.Contains(cell));

            game.HandleInput(new MinigameInput { CellIndex = rock, IsHover = true });
            game.HandleInput(new MinigameInput { CellIndex = rock, IsHover = true });
            Assert.That(game.Lives, Is.EqualTo(2));
            game.HandleInput(new MinigameInput { CellIndex = grass, IsHover = true });
            game.HandleInput(new MinigameInput { CellIndex = rock, IsHover = true });

            Assert.That(game.Lives, Is.EqualTo(1));
            Assert.That(game.CutCells.Count, Is.EqualTo(1));
            Assert.That(game.Status, Is.EqualTo(MinigameStatus.Running));
        }

        [Test, Description("Khôi phục giờ không hợp lệ phải giữ nguyên ngày, thời gian lẻ, tốc độ và trạng thái dừng đang có.")]
        public void Clock_InvalidRestoreKeepsCurrentTimeSpeedAndStoppedState()
        {
            var clock = new GameClock();
            clock.SetSpeed(5);
            clock.Advance(1.5);
            clock.Stop();
            int day = clock.Day;
            double minute = clock.MinuteOfDay;

            Assert.Throws<System.ArgumentException>(() => clock.RestoreState(new GameClockSaveData {
                CurrentDay = 9, CurrentHour = 24, SpeedMultiplier = 1
            }));

            Assert.That(clock.Day, Is.EqualTo(day));
            Assert.That(clock.MinuteOfDay, Is.EqualTo(minute));
            Assert.That(clock.SpeedMultiplier, Is.EqualTo(5));
            Assert.That(clock.IsStopped, Is.True);
        }

        [Test, Description("Xét thắng dùng số dư thực trong ví thay vì số trong callback, hiệu ứng kết thúc chỉ áp dụng một lần.")]
        public void Victory_UsesCurrentBalanceAndAppliesEndStateOnlyOnce()
        {
            var wallet = new BalanceStub { Balance = 99999 };
            var clock = new GameClock();
            int cancellations = 0;
            var win = new WinConditionManager(wallet, clock, () => cancellations++);

            win.OnBalanceChanged(100000);
            Assert.That(win.Status, Is.EqualTo(GameStatus.Playing));
            Assert.That(clock.IsStopped, Is.False);
            Assert.That(cancellations, Is.Zero);
            wallet.Balance = 100000;
            win.OnBalanceChanged(100000);
            win.OnBalanceChanged(100001);
            win.OnDayChanged(clock.Day);

            Assert.That(win.Status, Is.EqualTo(GameStatus.Won));
            Assert.That(clock.IsStopped, Is.True);
            Assert.That(cancellations, Is.EqualTo(1));
        }

        // Chỉ cung cấp số dư cho WinConditionManager, không chạy giao dịch của module tiền tệ.
        private sealed class BalanceStub : IWallet
        {
            public int Balance { get; set; }
            public event System.Action<int> BalanceChanged { add { } remove { } }
            public bool CanAfford(int amount) => amount >= 0 && amount <= Balance;
            public bool TrySpend(int amount) => false;
            public bool TryEarn(int amount) => false;
        }

        // Listener giả chỉ ghi thông báo để kiểm tra riêng GameClock.
        private sealed class RecordingListener : IGameTimeListener
        {
            public readonly List<string> Events = new List<string>();
            public float ElapsedHours;
            public void OnTimeElapsed(float elapsedGameHours) => ElapsedHours += elapsedGameHours;
            public void OnHourChanged(int day, int hour) => Events.Add($"H{day}:{hour}");
            public void OnDayChanged(int day) => Events.Add($"D{day}");
        }
    }
}
