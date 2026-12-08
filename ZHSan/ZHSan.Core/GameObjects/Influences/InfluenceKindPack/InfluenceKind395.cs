using System.Runtime.Serialization;
using GameEnums;

namespace GameObjects.Influences.InfluenceKindPack;

[DataContract]
public class InfluenceKind395 : InfluenceKind
{
    public override void ApplyInfluenceKind(Influence influence, Troop troop)
    {
        // 计略影响只在施计时有效，被特技等其他途径触发时没有当前计略/目标，直接跳过
        var friendly = troop.StratagemTargetTroop;
        if (troop.CurrentStratagem == null || friendly == null || friendly.Destroyed || !troop.IsFriendly(friendly.BelongedFaction)) return;

        if (troop.GetCurrentStratagemSuccess(friendly, false, false, false))
        {
            friendly.SetRecoverFromChaos();
        }
        
        foreach (var troop2 in troop.AreaStratagemTroops)
        {
            if (troop.GetCurrentStratagemSuccess(troop2, false, false, false))
            {
                troop2.SetRecoverFromChaos();
            }
        }
    }

    public override int GetCredit(Influence influence, Troop source, Troop destination)
    {
        if (!IsVaild(influence, destination)) return 0;

        var sum = 0;
        int pureFightingForce = source.PureFightingForce;
        foreach (var troop in source.GetAreaStratagemTroops(destination, true))
        {
            int num3 = source.GetStratagemSuccessChanceCredit(troop, false, false, false);
            if (num3 > 0)
            {
                num3 = num3 * troop.FightingForce / pureFightingForce;
                sum += num3;
            }
        }
        return sum * 2;
    }

    public override bool IsVaild(Influence influence, Troop troop)
    {
        return troop.Status == TroopStatus.Chaos || troop.Status == TroopStatus.Attract || troop.Status == TroopStatus.Rumour;
    }
}