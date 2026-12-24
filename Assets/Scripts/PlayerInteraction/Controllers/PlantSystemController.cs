using SecondSpring.Application.Services;
using SecondSpring.Domain.Farming;
using SecondSpring.Domain.Inventory;

namespace SecondSpring.UnityGame
{
    // Bộ điều khiển ô đất giữ cùng tham chiếu này qua các lần đổi phiên.
    internal sealed class PlantSystemController
    {
        private FarmingService Farming { get; set; }
        public void Bind(FarmingService farming) => Farming = farming;
        public FarmPlot GetPlot(string id) => Farming.GetPlot(id);
        public bool ApplyTool(FarmPlot plot, CropDefinition seed) =>
            seed == null ? Farming.Till(plot) : Farming.Plant(plot, seed);

        public bool Water(FarmPlot plot) => Farming.Water(plot);
        public bool Fertilize(FarmPlot plot, ItemType item) => Farming.Fertilize(plot, item);
        public bool Harvest(FarmPlot plot) => Farming.Harvest(plot);
    }
}
