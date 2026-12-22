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
        if (mkId == 2 && arch?.BelongedFaction != null)
        {
            // 牧马场/御马苑建成后全势力解锁平价正规骑兵(ID=2)与重骑配额，尚未开发良马时提高战略建造权重
            bool hasHorse = FactionDetail.ResourceTradeHelper.FactionHasResource(arch.BelongedFaction, 9);
            if (!hasHorse)
            {
                return 72.0;
            }
            return arch.FrontLine ? 24.0 : 18.0;
        }
        var alreadyAvailable = arch.BelongedFaction != null && arch.BelongedFaction.AvailableMilitaryKinds.ContainsKey(mkId);
        if (alreadyAvailable)
        {
            return arch.FrontLine ? 6.0 : 2.0;
        }
        var eliteMult = mkId >= 100 ? 1.4 : 1.0;
        return 30.0 * eliteMult * (arch.FrontLine ? 1.25 : 0.8);
    }
}