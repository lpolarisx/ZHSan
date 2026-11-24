using System;
using System.Runtime.Serialization;

namespace GameObjects.Influences.InfluenceKindPack;

[DataContract]
public class InfluenceKind6440 : InfluenceKind
{
    public override void ApplyInfluenceKind(Influence influence, Architecture arch)
    {
        arch.facilityConstructionTimeRateDecrease += influence.GetFloatParam();
    }

    public override void PurifyInfluenceKind(Influence influence, Architecture arch)
    {
        arch.facilityConstructionTimeRateDecrease -= influence.GetFloatParam();
    }

    public override double AIFacilityValue(Influence influence, Architecture arch)
    {
        var spaceBoost = arch.FacilityPositionLeft > 4 ? 1.2 : 0.4;
        return Math.Clamp(influence.GetFloatParam() * 100.0 * spaceBoost, 4.0, 28.0);
    }
}