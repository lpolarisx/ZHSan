using System.Runtime.Serialization;

namespace GameObjects.Influences.InfluenceKindPack;

[DataContract]
public class InfluenceKind3130 : InfluenceKind
{
    public override void ApplyInfluenceKind(Influence influence, Architecture arch)
    {
        arch.MultipleOfRecovery += influence.GetFloatParam() - 1;
    }

    public override void PurifyInfluenceKind(Influence influence, Architecture arch)
    {
        arch.MultipleOfRecovery -= influence.GetFloatParam() - 1;
    }

    public override double AIFacilityValue(Influence influence, Architecture arch)
    {
        return (influence.GetFloatParam() - 1.0) * 24.0 * GetFrontlineWeight(arch) * (0.35 + 0.65 * GetArmyReadinessWeight(arch));
    }
}