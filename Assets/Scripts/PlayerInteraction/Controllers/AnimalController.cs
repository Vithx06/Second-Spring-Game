using System;
using System.Collections.Generic;
using SecondSpring.Application;
using SecondSpring.Domain.Animals;

namespace SecondSpring.UnityGame
{
    // Chỉ điều khiển đàn của phiên được gắn khi tạo hoặc tải ván.
    public sealed class AnimalController
    {
        private readonly FarmSession _farm;

        public AnimalController(FarmSession farm)
        {
            _farm = farm ?? throw new ArgumentNullException(nameof(farm));
        }

        public IReadOnlyList<Animal> GetAnimals(AnimalType type) => _farm.Pens.GetPen(type).Animals;
        public int GetAdultCount(AnimalType type) => _farm.Pens.GetAdultCount(type);
        public int GetStoredProducts(AnimalType type) => _farm.Pens.GetPen(type).StoredProducts;

        public (bool fedToday, int startHour, int required, int available) GetFeedInfo(AnimalType type)
        {
            var pen = _farm.Pens.GetPen(type);
            return (pen.FedDay == _farm.Clock.Day, pen.Definition.FeedStartHour,
                pen.GetFeedRequired(), _farm.Inventory.GetQuantity(pen.Definition.FeedItem));
        }

        public bool NeedsFeed(AnimalType type) => _farm.Animals.NeedsFeed(type);
        public bool FeedPen(AnimalType type) => _farm.Animals.FeedPen(type);
        public int CollectProducts(AnimalType type) => _farm.Animals.CollectProducts(type);
        public bool HarvestAnimal(AnimalType type, int id) => _farm.Animals.HarvestAnimal(type, id);
        public bool HarvestAllAdults(AnimalType type) => _farm.Animals.HarvestAllAdults(type);
    }
}
