using System;

[Serializable]
public sealed class CropSaveData
{
    public CropType Type;
    public CropState State;
    public int WateringCount;
    public float GrowthTimeRemaining;
    public float WaterDeprivationElapsedTime;
    public bool HasDroughtPenalty;
    public FertilizerType FertilizerType;
    public float YieldBonus;
    public float RipeElapsedTime;
    public float PendingStageTimeMultiplier;
    // Explicit fields keep the cached integer serializable by Unity JsonUtility.
    public bool HasCommittedYield;
    public int CommittedYield;
}
