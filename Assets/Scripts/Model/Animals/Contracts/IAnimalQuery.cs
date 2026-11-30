public interface IAnimalQuery
{
    int GetOwnedCount(AnimalType type);
    int GetAdultCount(AnimalType type);
    int GetCapacity(AnimalType type);
    int GetTotalAnimalCount();
}
