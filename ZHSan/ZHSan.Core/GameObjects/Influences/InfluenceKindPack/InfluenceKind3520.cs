using System;
using System.Runtime.Serialization;

namespace GameObjects.Influences.InfluenceKindPack;

[DataContract]
public class InfluenceKind3520 : InfluenceKind
{
    public override double AIFacilityValue(Influence influence, Architecture arch)
    {
        return arch.IsFundAbundant && arch.IsFoodAbundant ? Math.Clamp(arch.PersonCount * 1.8, 4.0, 22.0) : 0;
    }
}