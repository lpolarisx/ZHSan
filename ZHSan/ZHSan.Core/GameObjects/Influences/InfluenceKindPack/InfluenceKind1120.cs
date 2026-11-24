using System.Runtime.Serialization;

namespace GameObjects.Influences.InfluenceKindPack;

[DataContract]
public class InfluenceKind1120 : InfluenceKind
{
    public override void ApplyInfluenceKind(Influence influence, Architecture architecture)
    {
        architecture.AddMilitaryKind(influence.GetIntParam());
    }

    public override void PurifyInfluenceKind(Influence influence, Architecture architecture)
    {
        architecture.RemoveMilitaryKind(influence.GetIntParam());
    }

    public override double AIFacilityValue(Influence influence, Architecture arch)
    {
        var mkId = influence.GetIntParam();
        var alreadyAvailable = arch.BelongedFaction != null && arch.BelongedFaction.AvailableMilitaryKinds.ContainsKey(mkId);
        if (alreadyAvailable)
        {
            return arch.FrontLine ? 6.0 : 2.0;
        }
        var eliteMult = mkId >= 100 ? 1.4 : 1.0;
        return 30.0 * eliteMult * (arch.FrontLine ? 1.25 : 0.8);
    }
}