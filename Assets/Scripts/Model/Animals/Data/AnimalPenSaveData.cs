using System;
using System.Collections.Generic;

[Serializable]
public sealed class AnimalPenSaveData
{
    public AnimalType AnimalType;
    public int FedDay;
    public Dictionary<ItemType, int> StoredProducts = new Dictionary<ItemType, int>();
    public List<AnimalSaveData> Animals = new List<AnimalSaveData>();
}
