namespace SecondSpring.Domain.Inventory
{
    // Giữ mã 0 đến 4 của phần thưởng để đọc được bản lưu trước đây.
    public enum ItemType
    {
        PoultryFeed = 0,
        LivestockFeed = 1,
        FishFeed = 2,
        FertilizerYield = 3,
        FertilizerSpeed = 4,
        RiceSeed, CornSeed, SugarcaneSeed, StrawberrySeed, AppleSeed, OrangeSeed, RoseSeed, OrchidSeed,
        Rice, Corn, Sugarcane, Strawberry, Apple, Orange, Rose, Orchid,
        ChickenEgg, DuckEgg, Milk, ChickenMeat, DuckMeat, Beef, Pork, FishMeat
    }
}
