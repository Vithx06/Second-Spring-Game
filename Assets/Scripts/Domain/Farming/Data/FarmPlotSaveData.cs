using System;

namespace SecondSpring.Domain.Farming
{
    [Serializable]
    public sealed class FarmPlotSaveData
    {
        public string Id;
        public int Phase;
        public float Duration;
        public float HoursLeft;
        public CropSaveData Crop;
    }

    [Serializable]
    public sealed class CropSaveData
    {
        public string Species;
        public int Waterings;
        public float DryHours;
        public bool DroughtLoss;
        public int Fertilizer;
        public float NextStageFactor;
        public int Yield;
        [System.Runtime.Serialization.OptionalField]
        public int HarvestCount;
        internal CropSaveData Copy() => (CropSaveData)MemberwiseClone();
    }
}
