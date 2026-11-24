using System.Runtime.Serialization;

namespace GameObjects.Influences.InfluenceKindPack;

[DataContract]
public class InfluenceKind1050 : InfluenceKind
{
    public override void ApplyInfluenceKind(Influence influence, Architecture architecture)
    {
        architecture.RateIncrementOfPopulationCeiling += influence.GetFloatParam();
    }

    public override void PurifyInfluenceKind(Influence influence, Architecture architecture)
    {
        architecture.RateIncrementOfPopulationCeiling -= influence.GetFloatParam();
    }

    public override double AIFacilityValue(Influence influence, Architecture arch)
    {
        if (!arch.Kind.HasPopulation) return -1;
        return GetCeilingBoostFacilityScore(arch.Population, arch.PopulationCeiling, influence.GetFloatParam(), 0.2, 1.0);
    }
}