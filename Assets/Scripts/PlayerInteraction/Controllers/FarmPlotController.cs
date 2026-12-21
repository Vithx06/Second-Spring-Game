using SecondSpring.Domain.Farming;

namespace SecondSpring.UnityGame
{
    internal sealed class FarmPlotController
    {
        private readonly string _id;
        private readonly PlantSystemController _system;
        public FarmPlot Plot => _system.GetPlot(_id);

        public FarmPlotController(string id, PlantSystemController system)
        {
            _id = id;
            _system = system;
        }
    }
}
