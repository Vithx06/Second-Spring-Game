namespace SecondSpring.Domain.Farming
{
    public interface ICropCreator
    {
        bool CanCreate(CropDefinition definition);
        Crop CreateCrop(CropDefinition definition);
    }

    public sealed class SingleHarvestCropCreator : ICropCreator
    {
        public bool CanCreate(CropDefinition definition) => definition?.HarvestType == HarvestType.Single;
        public Crop CreateCrop(CropDefinition definition) => new SingleHarvestCrop(definition);
    }

    public sealed class RegrowingCropCreator : ICropCreator
    {
        public bool CanCreate(CropDefinition definition) => definition?.HarvestType == HarvestType.Regrowing;
        public Crop CreateCrop(CropDefinition definition) => new RegrowingCrop(definition);
    }
}
