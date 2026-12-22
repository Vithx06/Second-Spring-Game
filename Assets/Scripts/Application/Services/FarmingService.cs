using SecondSpring.Infrastructure.Persistence;
using System.Collections.Generic;
using System.Linq;
using System;
using SecondSpring.Application.Interfaces;
using SecondSpring.Domain.Farming;
using SecondSpring.Domain.Inventory;
using SecondSpring.Domain.Time;

namespace SecondSpring.Application.Services
{
    public sealed class FarmingService : IFarmPlotStorage, IGameTimeListener, IDisposable
    {
        private readonly GameClock _clock;
        private readonly IInventory _inventory;
        private Dictionary<string, FarmPlot> _plots = new Dictionary<string, FarmPlot>();
        private readonly ICropCreator[] _creators = { new SingleHarvestCropCreator(), new RegrowingCropCreator() };
        private readonly Dictionary<ItemType, FertilizerDefinition> _fertilizers = new Dictionary<ItemType, FertilizerDefinition>
        {
            [ItemType.FertilizerYield] = new FertilizerDefinition(ItemType.FertilizerYield),
            [ItemType.FertilizerSpeed] = new FertilizerDefinition(ItemType.FertilizerSpeed)
        };

        public FarmingService(GameClock clock, IInventory inventory, IEnumerable<string> ids)
        {
            _clock = clock;
            _inventory = inventory;
            foreach (var id in ids) _plots.Add(id, new FarmPlot(id));
            _clock.Subscribe(this);
        }

        public int TotalPlotCount => GetTotalPlotCount();
        public int PlantedCropCount => GetPlantedCropCount();
        public int MatureCropCount => GetMatureCropCount();
        public FarmPlotSaveData[] CapturePlots() => CaptureState().ToArray();
        public bool TryRestorePlots(FarmPlotSaveData[] plots)
        {
            if (plots == null) return false;
            try { RestoreState(plots.ToList()); return true; }
            catch (ArgumentException) { return false; }
        }

        public FarmPlot GetPlot(string id) => _plots[id];
        public int GetTotalPlotCount() => _plots.Count;
        public int GetPlantedCropCount() => _plots.Values.Count(p => p.CurrentCrop?.Growing == true || p.Status == FarmPlotStatus.Ripe);
        public int GetMatureCropCount() => _plots.Values.Count(p => p.Status == FarmPlotStatus.Ripe);

        // Không nhận ô của ván cũ sau khi người chơi tải lại.
        private bool CanUse(FarmPlot plot) => !_clock.IsStopped && plot != null
            && _plots.TryGetValue(plot.Id, out var current) && current == plot;

        private Crop CreateCrop(CropDefinition definition)
        {
            foreach (var creator in _creators)
                if (creator.CanCreate(definition)) return creator.CreateCrop(definition);
            return null;
        }

        public bool Till(FarmPlot plot) => CanUse(plot) && plot.StartTilling();
        public bool Water(FarmPlot plot)
        {
            if (!CanUse(plot) || plot.CurrentCrop?.Water() != true) return false;
            if (plot.Status == FarmPlotStatus.Rotten) plot.RemoveCrop();
            return true;
        }

        public bool Plant(FarmPlot plot, CropDefinition definition)
        {
            if (!CanUse(plot) || !plot.CanPlant() || definition == null) return false;
            var crop = CreateCrop(definition);
            if (crop == null || !_inventory.TryRemove(definition.SeedItem, 1)) return false;
            if (plot.Plant(crop)) return true;
            _inventory.TryAdd(definition.SeedItem, 1);
            return false;
        }

        public bool Fertilize(FarmPlot plot, ItemType fertilizerItem)
        {
            if (!CanUse(plot) || plot.CurrentCrop?.CanFertilize() != true
                || !_fertilizers.TryGetValue(fertilizerItem, out var definition)
                || !_inventory.TryRemove(fertilizerItem, definition.RequiredQuantity)) return false;
            if (plot.CurrentCrop.Fertilize(definition)) return true;
            _inventory.TryAdd(fertilizerItem, definition.RequiredQuantity);
            return false;
        }

        public bool Harvest(FarmPlot plot)
        {
            if (!CanUse(plot) || plot.CurrentCrop?.CanHarvest() != true) return false;
            var crop = plot.CurrentCrop;
            int amount = crop.Yield;
            if (!_inventory.TryAdd(crop.Definition.ProductItem, amount)) return false;
            if (crop.Harvest())
            {
                if (plot.Status == FarmPlotStatus.Residue) plot.RemoveCrop();
                return true;
            }
            _inventory.TryRemove(crop.Definition.ProductItem, amount);
            return false;
        }

        public void OnTimeElapsed(float elapsedGameHours)
        {
            foreach (var plot in _plots.Values)
            {
                plot.UpdateTilling(elapsedGameHours);
                plot.CurrentCrop?.UpdateGrowth(elapsedGameHours);
                if (plot.Status == FarmPlotStatus.Rotten) plot.RemoveCrop();
            }
        }

        public void OnHourChanged(int day, int hour) { }
        public void OnDayChanged(int day) { }
        public void Dispose() => _clock.Unsubscribe(this);

        public List<FarmPlotSaveData> CaptureState() => _plots.Values.Select(p => p.CaptureState()).ToList();

        public void RestoreState(List<FarmPlotSaveData> data)
        {
            if (data == null || data.Count != _plots.Count) throw new ArgumentException("Sai số ô đất.");
            var next = new Dictionary<string, FarmPlot>();
            foreach (var entry in data)
            {
                if (entry == null || string.IsNullOrEmpty(entry.Id) || !_plots.ContainsKey(entry.Id))
                    throw new ArgumentException("Mã ô đất không hợp lệ.");
                var plot = new FarmPlot(entry.Id);
                var definition = entry.Crop == null ? null : CropDefinition.All.FirstOrDefault(d => d.SpriteKey == entry.Crop.Species);
                if (!plot.RestoreState(entry, CreateCrop(definition))) throw new ArgumentException("Sai dữ liệu cây.");
                next.Add(entry.Id, plot);
            }
            // Chỉ đổi cả ruộng sau khi kiểm tra đủ mã ô và trạng thái từng cây.
            _plots = next;
        }
    }
}
