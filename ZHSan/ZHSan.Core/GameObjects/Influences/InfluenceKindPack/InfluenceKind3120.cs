using System.Runtime.Serialization;

namespace GameObjects.Influences.InfluenceKindPack;

[DataContract]
public class InfluenceKind3120 : InfluenceKind
{
    public override void ApplyInfluenceKind(Influence influence, Architecture arch)
    {
        arch.CombativityOfRecruitment += influence.GetIntParam() - 50;
    }

    public override void PurifyInfluenceKind(Influence influence, Architecture arch)
    {
        arch.CombativityOfRecruitment -= influence.GetIntParam() - 50;
    }

    public override double AIFacilityValue(Influence influence, Architecture arch)
    {
        return ((influence.GetIntParam() - 50) / 25.0) * 22.0 * GetFrontlineWeight(arch) * GetArmyReadinessWeight(arch);
    }
}