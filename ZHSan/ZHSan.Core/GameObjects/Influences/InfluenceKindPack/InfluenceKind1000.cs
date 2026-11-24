using System.Runtime.Serialization;

namespace GameObjects.Influences.InfluenceKindPack;

[DataContract]
public class InfluenceKind1000 : InfluenceKind
{
    public override void ApplyInfluenceKind(Influence influence, Architecture architecture)
    {
        architecture.IncrementOfAgricultureCeiling += influence.GetIntParam();
    }

    public override void PurifyInfluenceKind(Influence influence, Architecture architecture)
    {
        architecture.IncrementOfAgricultureCeiling -= influence.GetIntParam();
    }

    public override double AIFacilityValue(Influence influence, Architecture arch)
    {
        if (!arch.Kind.HasAgriculture) return -1;
        return GetCeilingBoostFacilityScore(arch.Agriculture, arch.AgricultureCeiling, influence.GetIntParam(), 200.0, arch.FrontLine ? 0.9 : 1.15);
    }
}