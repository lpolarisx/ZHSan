using System.Runtime.Serialization;

namespace GameObjects.Influences.InfluenceKindPack;

[DataContract]
public class InfluenceKind721 : InfluenceKind
{
    public override void ApplyInfluenceKind(Influence influence, Troop troop)
    {
        // 计略影响只在施计时有效，被特技等其他途径触发时没有当前计略/目标，直接跳过
        var enemy = troop.StratagemTargetTroop;
        if (troop.CurrentStratagem == null || enemy == null || enemy.Destroyed || troop.IsFriendly(enemy.BelongedFaction)) return;

        var maxDays = influence.GetIntParam();
        var inevitableSuccess = troop.InevitableAttractOnLowerIntelligence || troop.InevitableStratagemOnLowerIntelligence;

        if (troop.GetCurrentStratagemSuccess(enemy, inevitableSuccess, enemy.InvincibleAttract, enemy.InvincibleStratagemFromLowerIntelligence))
        {
            enemy.SetAttract(troop, troop.GenerateCastAttractDay(maxDays));
        }

        foreach (var troop2 in troop.AreaStratagemTroops)
        {
            if (troop.GetCurrentStratagemSuccess(troop2, inevitableSuccess, troop2.InvincibleAttract, troop2.InvincibleStratagemFromLowerIntelligence))
            {
                troop2.SetAttract(troop, troop.GenerateCastAttractDay(maxDays));
            }
        }
    }

    public override int GetCredit(Influence influence, Troop source, Troop destination)
    {
        var inevitableSuccess = source.InevitableAttractOnLowerIntelligence || source.InevitableStratagemOnLowerIntelligence;

        var sum = 0;
        int pureFightingForce = source.PureFightingForce;
        foreach (var troop in source.GetAreaStratagemTroops(destination))
        {
            if (troop.FightingForce > source.FightingForce) return -100;

            int num3 = source.GetStratagemSuccessChanceCredit(troop, inevitableSuccess, troop.InvincibleAttract, troop.InvincibleStratagemFromLowerIntelligence);
            if (num3 > 0)
            {
                num3 = (num3 + (100 - troop.Morale) / 2 + (40 - troop.Army.Scales) * 5) * troop.PureFightingForce / pureFightingForce;
                sum += num3;
            }
        }
        return sum * (2 + source.IncrementOfAttractDay * 3) / 2;
    }
}