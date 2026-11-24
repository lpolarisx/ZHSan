using System;
using System.Runtime.Serialization;

namespace GameObjects.Influences.InfluenceKindPack;

[DataContract]
public class InfluenceKind3260 : InfluenceKind
{
    public override void ApplyInfluenceKind(Influence influence, Architecture arch)
    {
        arch.RateIncrementOfPopulationDevelop += influence.GetFloatParam();
    }

    public override void PurifyInfluenceKind(Influence influence, Architecture arch)
    {
        arch.RateIncrementOfPopulationDevelop -= influence.GetFloatParam();
    }

    public override double AIFacilityValue(Influence influence, Architecture arch)
    {
        if (!arch.Kind.HasPopulation) return -1;
        var popRatio = Math.Clamp((double)arch.Population / Math.Max(1, arch.PopulationCeiling), 0.0, 1.0);
        var popGap = 1.0 - Math.Sqrt(popRatio);
        return Math.Clamp(influence.GetFloatParam() / 0.00001, 0.3, 4.0) * popGap * 14.0;
    }
}