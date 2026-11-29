// String identifiers for the existing prototype interfaces.
public sealed partial class CropDefinition
{
    public string Id => CropIdentifiers.GetId(Type);
    public string SeedItemId => ItemIdentifiers.GetId(SeedItem);
    public string ProductItemId => ItemIdentifiers.GetId(ProductItem);
}
