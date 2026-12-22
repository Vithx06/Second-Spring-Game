using SecondSpring.Application.Services;
using SecondSpring.Domain.Farming;
using SecondSpring.Domain.Inventory;

namespace SecondSpring.UnityGame
{
    // Mỗi lần thao tác đều lấy dịch vụ của ván hiện tại, kể cả khi vừa tải lại.
    internal sealed class PlantSystemController
    {
        private FarmingService Farming => FarmHud.Instance.Session.Farming;
        public FarmPlot GetPlot(string id) => Farming.GetPlot(id);
        public bool ApplyTool(FarmPlot plot, CropDefinition seed) =>
            seed == null ? Farming.Till(plot) : Farming.Plant(plot, seed);

        public bool Water(FarmPlot plot) => Farming.Water(plot);
        public bool Fertilize(FarmPlot plot, ItemType item) => Farming.Fertilize(plot, item);
        public bool Harvest(FarmPlot plot) => Farming.Harvest(plot);
    }
}
