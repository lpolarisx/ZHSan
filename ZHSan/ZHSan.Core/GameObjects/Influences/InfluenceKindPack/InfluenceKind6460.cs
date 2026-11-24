using System;
using System.Runtime.Serialization;

namespace GameObjects.Influences.InfluenceKindPack;

[DataContract]
public class InfluenceKind6460 : InfluenceKind
{
    public override void ApplyInfluenceKind(Influence influence, Architecture arch)
    {
        arch.militaryPopulationRateIncrease += influence.GetFloatParam();
    }

    public override void PurifyInfluenceKind(Influence influence, Architecture arch)
    {
        arch.militaryPopulationRateIncrease -= influence.GetFloatParam();
    }

    public override double AIFacilityValue(Influence influence, Architecture arch)
    {
        var p = influence.GetFloatParam();
        var ratio = p > 1f ? p / 100.0 : p;
        return Math.Clamp(ratio * 120.0 * (arch.FrontLine ? 1.3 : 0.8), 4.0, 40.0);
    }
}