using System.Runtime.Serialization;

namespace GameObjects.Influences.InfluenceKindPack;

[DataContract]
public class InfluenceKind1001 : InfluenceKind
{
    public override void ApplyInfluenceKind(Influence influence, Architecture architecture)
    {
        architecture.IncrementOfCommerceCeiling += influence.GetIntParam();
    }

    public override void PurifyInfluenceKind(Influence influence, Architecture architecture)
    {
        architecture.IncrementOfCommerceCeiling -= influence.GetIntParam();
    }

    public override double AIFacilityValue(Influence influence, Architecture arch)
    {
        if (!arch.Kind.HasCommerce) return -1;
        return GetCeilingBoostFacilityScore(arch.Commerce, arch.CommerceCeiling, influence.GetIntParam(), 200.0, arch.FrontLine ? 0.9 : 1.15);
    }
}