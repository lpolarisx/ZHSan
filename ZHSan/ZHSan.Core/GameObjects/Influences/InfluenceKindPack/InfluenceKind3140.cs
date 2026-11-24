using System.Runtime.Serialization;

namespace GameObjects.Influences.InfluenceKindPack;

[DataContract]
public class InfluenceKind3140 : InfluenceKind
{
    public override void ApplyInfluenceKind(Influence influence, Architecture arch)
    {
        arch.RateOfFacilityEnduranceDown -= 1 - influence.GetFloatParam();
    }

    public override void PurifyInfluenceKind(Influence influence, Architecture arch)
    {
        arch.RateOfFacilityEnduranceDown += 1 - influence.GetFloatParam();
    }

    public override double AIFacilityValue(Influence influence, Architecture arch)
    {
        if (arch.FacilityCount <= 1) return 2.0;
        return (1.0 - influence.GetFloatParam()) * 32.0 * GetFrontlineWeight(arch);
    }
}