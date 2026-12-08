using System.Runtime.Serialization;
using GameEnums;

namespace GameObjects.Influences.InfluenceKindPack;

[DataContract]
public class InfluenceKind397 : InfluenceKind
{
    public override void ApplyInfluenceKind(Influence influence, Troop troop)
    {
        // 计略影响只在施计时有效，被特技等其他途径触发时没有当前计略/目标，直接跳过
        var friendly = troop.StratagemTargetTroop;
        if (troop.CurrentStratagem == null || friendly == null || friendly.Destroyed || !troop.IsFriendly(friendly.BelongedFaction)) return;

        var baseIncrement = influence.GetIntParam();

        if (troop.GetCurrentStratagemSuccess(friendly, false, false, false))
        {
            friendly.PreAction = TroopPreAction.Inspire;
            friendly.IncreaseMorale(troop.GenerateBoostIncrement(baseIncrement));
        }
        foreach (var troop2 in troop.AreaStratagemTroops)
        {
            if (troop.GetCurrentStratagemSuccess(troop2, false, false, false))
            {
                troop2.PreAction = TroopPreAction.Inspire;
                troop2.IncreaseMorale(troop.GenerateBoostIncrement(baseIncrement));
            }
        }
    }

    public override int GetCredit(Influence influence, Troop source, Troop destination)
    {
        if (!IsVaild(influence, destination)) return 0;

        var baseIncrement = influence.GetIntParam();

        var sum = 0;
        int fightingForce = source.FightingForce;
        foreach (var troop in source.GetAreaStratagemTroops(destination, true))
        {
            int num3 = troop.Army.MoraleCeiling - troop.Army.Morale;
            if (num3 >= 5 || !GetChance(0x5f))
            {
                int num4 = source.GetStratagemSuccessChanceCredit(troop, false, false, false);
                if (num4 > 0)
                {
                    int num5 = source.GenerateBoostIncrement(baseIncrement);

                    num4 = (num4 + (100 - troop.Morale) / 2) * troop.FightingForce / fightingForce;

                    if (num3 < num5)
                    {
                        num4 *= num3 / num5;
                    }
                   
                    sum += num4;
                }
            }
        }
        return sum;
    }

    public override bool IsVaild(Influence influence, Troop troop)
    {
        return troop.Morale < troop.Army.EncourageMoraleCeiling;
    }
}