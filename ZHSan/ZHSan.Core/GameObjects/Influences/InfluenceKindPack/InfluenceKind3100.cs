using System.Runtime.Serialization;

namespace GameObjects.Influences.InfluenceKindPack;

[DataContract]
public class InfluenceKind3100 : InfluenceKind
{
    public override void ApplyInfluenceKind(Influence influence, Architecture arch)
    {
        arch.MultipleOfTraining += influence.GetFloatParam() - 1;
    }

    public override void PurifyInfluenceKind(Influence influence, Architecture arch)
    {
        arch.MultipleOfTraining -= influence.GetFloatParam() - 1;
    }

    public override double AIFacilityValue(Influence influence, Architecture arch)
    {
        return (influence.GetFloatParam() - 1.0) * 26.0 * GetFrontlineWeight(arch) * GetArmyReadinessWeight(arch);
    }
}