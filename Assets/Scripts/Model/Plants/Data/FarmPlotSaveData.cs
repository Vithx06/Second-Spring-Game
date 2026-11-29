using System;

[Serializable]
public sealed class FarmPlotSaveData
{
    public int Id;
    public FarmPlotStatus Status;
    public float TillingTimeRemaining;
    public ResidueType ResidueType;
    public CropSaveData CurrentCrop;
}
