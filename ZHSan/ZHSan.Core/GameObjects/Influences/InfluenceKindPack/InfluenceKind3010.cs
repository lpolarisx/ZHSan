using System;
using System.Runtime.Serialization;

namespace GameObjects.Influences.InfluenceKindPack;

[DataContract]
public class InfluenceKind3010 : InfluenceKind
{
    public override void ApplyInfluenceKind(Influence influence, Architecture arch)
    {
        arch.IncrementOfMonthFood += influence.GetIntParam();
    }

    public override void PurifyInfluenceKind(Influence influence, Architecture arch)
    {
        arch.IncrementOfMonthFood -= influence.GetIntParam();
    }

    public override double AIFacilityValue(Influence influence, Architecture arch)
    {
        var inc = influence.GetIntParam();
        if (!arch.IsFoodIncomeEnough || !arch.IsFoodIncomeEnoughWithoutAIBonus)
        {
            return 42.0 + Math.Clamp(inc / 5000.0, 0.0, 35.0);
        }
        var foodRatio = Math.Clamp((double)arch.Food / Math.Max(1, arch.FoodCeiling), 0.0, 1.0);
        var need = (1.0 - Math.Sqrt(foodRatio)) * 16.0 + (arch.IsFoodEnough ? 0.0 : 12.0) + (arch.IsFoodAbundant ? 0.0 : 6.0);
        var frontPenalty = arch.HostileLine ? 0.7 : 1.0;
        return Math.Clamp(need * Math.Clamp(inc / 20000.0, 0.4, 3.0) * frontPenalty, 3.0, 50.0);
    }
}