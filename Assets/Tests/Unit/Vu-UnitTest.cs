using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace SecondSpring.Tests.Unit
{
    [TestFixture, Category("Vu"), Category("Unit")]
    public sealed class VuUnitTests
    {
        [Test, Description("Xới đất cần đủ một giờ game, không được gieo hoặc xới trùng khi lượt xới chưa xong.")]
        public void Plot_BecomesReadyOnlyAfterFullTillingHour()
        {
            var plot = new FarmPlot(1, 1);
            Assert.That(plot.StartTilling(), Is.True);
            Assert.That(plot.StartTilling(), Is.False);

            plot.UpdateTilling(0.5f);
            Assert.That(plot.CanPlant(), Is.False);
            Assert.That(plot.TillingTimeRemaining, Is.EqualTo(0.5f));
            plot.UpdateTilling(0.5f);

            Assert.That(plot.Status, Is.EqualTo(FarmPlotStatus.ReadyToSow));
            Assert.That(plot.TillingTimeRemaining, Is.Zero);
        }

        [Test, Description("Hai ngưỡng hạn cùng tính từ lúc chờ nước: 12 giờ phạt năng suất, 24 giờ làm cây chết.")]
        public void Crop_DroughtPenaltyAtTwelveHoursAndDeathAtTwentyFour()
        {
            var definition = CropGameRules.CreateDefinitions().Single(item => item.Type == CropType.Rice);
            var crop = new SingleHarvestCrop(definition);

            crop.UpdateGrowth(11.5f);
            Assert.That(crop.HasDroughtPenalty, Is.False);
            crop.UpdateGrowth(0.5f);
            Assert.That(crop.HasDroughtPenalty, Is.True);
            Assert.That(crop.State, Is.EqualTo(CropState.Stage1));
            crop.UpdateGrowth(12);

            Assert.That(crop.State, Is.EqualTo(CropState.Dead));
            Assert.That(crop.CanHarvest(), Is.False);
        }

        [Test, Description("Tưới thêm không tăng tốc; tưới lần thứ năm trong cùng giai đoạn làm cây chết.")]
        public void Crop_ExtraWaterDoesNotAccelerateAndFifthWaterKills()
        {
            var definition = CropGameRules.CreateDefinitions().Single(item => item.Type == CropType.Rice);
            var crop = new SingleHarvestCrop(definition);
            crop.Water();
            crop.UpdateGrowth(6);

            for (int count = 0; count < 3; count++) Assert.That(crop.Water(), Is.True);
            Assert.That(crop.GrowthTimeRemaining, Is.EqualTo(18));
            Assert.That(crop.State, Is.EqualTo(CropState.Stage1));
            crop.Water();

            Assert.That(crop.WateringCount, Is.EqualTo(5));
            Assert.That(crop.State, Is.EqualTo(CropState.Dead));
        }

        [Test, Description("Phân chín nhanh giảm 25% thời gian còn lại của cả hai giai đoạn, lứa tái sinh vẫn dùng thời gian gốc.")]
        public void GrowthFertilizer_ShortensNextRipeningButNotFollowingRegrowth()
        {
            var definition = CropGameRules.CreateDefinitions().Single(item => item.Type == CropType.Apple);
            var crop = new RegrowingCrop(definition);
            var fertilizer = FertilizerDefinition.CreateDefaults().Single(item => item.Type == FertilizerType.GrowthBoost);
            crop.Water();
            crop.UpdateGrowth(48);

            Assert.That(crop.Fertilize(fertilizer), Is.True);
            Assert.That(crop.GrowthTimeRemaining, Is.EqualTo(36));
            crop.UpdateGrowth(36);
            Assert.That(crop.GrowthTimeRemaining, Is.EqualTo(72));
            crop.Water();
            crop.UpdateGrowth(72);
            Assert.That(crop.Harvest(), Is.True);

            Assert.That(crop.State, Is.EqualTo(CropState.Regrowing));
            Assert.That(crop.GrowthTimeRemaining, Is.EqualTo(48));
            Assert.That(crop.CanFertilize(), Is.False);
        }

        [Test, Description("Ví từ chối chi vượt số dư và cộng tràn số; giao dịch thất bại không phát BalanceChanged.")]
        public void Wallet_RejectedTransactionsDoNotChangeBalanceOrEmitEvents()
        {
            var wallet = new Wallet(int.MaxValue - 5);
            int events = 0;
            wallet.BalanceChanged += balance => events++;

            Assert.That(wallet.TrySpend(int.MaxValue), Is.False);
            Assert.That(wallet.TryEarn(6), Is.False);
            Assert.That(wallet.Balance, Is.EqualTo(int.MaxValue - 5));
            Assert.That(events, Is.Zero);
            Assert.That(wallet.TryEarn(5), Is.True);

            Assert.That(wallet.Balance, Is.EqualTo(int.MaxValue));
            Assert.That(events, Is.EqualTo(1));
        }

        [Test, Description("Kho áp trần riêng từng loại, không nhập dở lô vượt trần và xóa mục khi số lượng về 0.")]
        public void Inventory_RejectsOverCapacityBatchAndRemovesEmptyStack()
        {
            var inventory = new Inventory(ItemCatalog.CreateDefault());
            Assert.That(inventory.TryAdd(ItemType.RiceSeed, 49), Is.True);

            Assert.That(inventory.TryAdd(ItemType.RiceSeed, 2), Is.False);
            Assert.That(inventory.GetQuantity(ItemType.RiceSeed), Is.EqualTo(49));
            Assert.That(inventory.TryAdd(ItemType.Rice, 100), Is.True);
            Assert.That(inventory.GetRemainingCapacity(ItemType.Rice), Is.Zero);
            Assert.That(inventory.TryRemove(ItemType.RiceSeed, 49), Is.True);

            Assert.That(inventory.GetQuantity(ItemType.RiceSeed), Is.Zero);
            Assert.That(inventory.GetItems().Count, Is.EqualTo(1));
            Assert.That(inventory.GetItems().Single().Item.Type, Is.EqualTo(ItemType.Rice));
        }

        [Test, Description("Một mục vượt trần trong dữ liệu khôi phục phải khiến toàn bộ lượt bị từ chối, không đổi kho đang có.")]
        public void Inventory_InvalidRestoreDoesNotApplyValidEntriesPartially()
        {
            var inventory = new Inventory(ItemCatalog.CreateDefault());
            inventory.TryAdd(ItemType.Rice, 7);
            var invalid = new Dictionary<ItemType, int> {
                { ItemType.Rice, 12 }, { ItemType.RiceSeed, 51 }
            };

            Assert.Throws<System.ArgumentException>(() => inventory.RestoreState(invalid));

            Assert.That(inventory.GetQuantity(ItemType.Rice), Is.EqualTo(7));
            Assert.That(inventory.GetQuantity(ItemType.RiceSeed), Is.Zero);
            Assert.That(inventory.GetItems().Count, Is.EqualTo(1));
        }

        [Test, Description("Sản lượng 4,5 chỉ bốc làm tròn một lần; khôi phục cây chín phải dùng đúng số nguyên đã chốt.")]
        public void Crop_CommittedYieldIsRolledOnceAndPreservedByRestore()
        {
            var definition = CropGameRules.CreateDefinitions().Single(item => item.Type == CropType.Rice);
            int rolls = 0;
            var crop = new SingleHarvestCrop(definition, () => { rolls++; return 0.9; });
            var fertilizer = FertilizerDefinition.CreateDefaults().Single(item => item.Type == FertilizerType.YieldBoost);
            crop.Water();
            crop.Fertilize(fertilizer);
            crop.UpdateGrowth(24);
            crop.Water();
            crop.UpdateGrowth(24);
            Assert.That(crop.CalculateYield(), Is.EqualTo(5));
            Assert.That(crop.CalculateYield(), Is.EqualTo(5));
            Assert.That(rolls, Is.EqualTo(1));
            var restored = new SingleHarvestCrop(definition,
                () => throw new System.InvalidOperationException("Không được bốc lại sản lượng đã lưu."));

            restored.RestoreState(crop.CaptureState());

            Assert.That(restored.CalculateYield(), Is.EqualTo(5));
            Assert.That(restored.CommittedYield, Is.EqualTo(5));
            Assert.That(restored.CanHarvest(), Is.True);
        }

        [Test, Description("Cây còn thu được trước mốc 48 giờ chín, nhưng thối ngay khi đã chín đủ hai ngày game.")]
        public void Crop_RotsAtExactlyFortyEightRipeHours()
        {
            var definition = CropGameRules.CreateDefinitions().Single(item => item.Type == CropType.Rice);
            var crop = new SingleHarvestCrop(definition);
            crop.Water();
            crop.UpdateGrowth(24);
            crop.Water();
            crop.UpdateGrowth(24);

            crop.UpdateGrowth(47.5f);
            Assert.That(crop.CanHarvest(), Is.True);
            crop.UpdateGrowth(0.5f);

            Assert.That(crop.State, Is.EqualTo(CropState.Dead));
            Assert.That(crop.CanHarvest(), Is.False);
            Assert.That(crop.CommittedYield, Is.Null);
        }

        [Test, Description("Đơn chỉ nhận đủ hàng đúng ngày; trạng thái đã giao giữ qua khôi phục và không thể hoàn thành lần hai.")]
        public void DailyOrder_RequiresCurrentDayAndPreservesCompletionAfterRestore()
        {
            var order = new DailyOrder(5, ItemType.Rice, 160);
            Assert.That(order.CanComplete(4, 10), Is.False);
            Assert.That(order.CanComplete(5, 9), Is.False);
            Assert.That(order.CanComplete(5, 10), Is.True);
            order.MarkCompleted();
            Assert.That(order.CanComplete(5, 10), Is.False);
            Assert.Throws<System.InvalidOperationException>(() => order.MarkCompleted());
            var restored = new DailyOrder(1, ItemType.Corn, 240);

            restored.RestoreState(order.CaptureState());

            Assert.That(restored.Day, Is.EqualTo(5));
            Assert.That(restored.ItemType, Is.EqualTo(ItemType.Rice));
            Assert.That(restored.RewardAmount, Is.EqualTo(160));
            Assert.That(restored.IsCompleted, Is.True);
            Assert.That(restored.CanComplete(5, 10), Is.False);
        }
    }
}
