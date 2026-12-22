namespace SecondSpring.Domain.Inventory
{
    public interface IItemCatalog
    {
        ItemDefinition FindItem(ItemType type);
    }
}
