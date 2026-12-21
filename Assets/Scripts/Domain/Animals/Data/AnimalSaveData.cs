using System.Runtime.Serialization;

namespace SecondSpring.Domain.Animals
{
    [DataContract]
    public sealed class AnimalSaveData
    {
        [DataMember(IsRequired = true)] public int Id;
        [DataMember(IsRequired = true)] public int Age;
        [DataMember(IsRequired = true)] public int GrowthProgress;
        [DataMember(IsRequired = true)] public int? ProductionProgress;
    }
}
