using System;
using System.Runtime.Serialization;

namespace GameObjects.Influences.InfluenceKindPack;

[DataContract]
public class InfluenceKind3030 : InfluenceKind
{
    public override void ApplyInfluenceKind(Influence influence, Architecture arch)
    {
        arch.RateIncrementOfMonthFood += influence.GetFloatParam();
    }

    public override void PurifyInfluenceKind(Influence influence, Architecture arch)
    {
        arch.RateIncrementOfMonthFood -= influence.GetFloatParam();
    }

    public override double AIFacilityValue(Influence influence, Architecture arch)
    {
        var rate = influence.GetFloatParam();
        if (!arch.IsFoodIncomeEnough || !arch.IsFoodIncomeEnoughWithoutAIBonus)
        {
            return 45.0 + Math.Clamp(rate * 65.0, 0.0, 45.0);
        }
        var foodRatio = Math.Clamp((double)arch.Food / Math.Max(1, arch.FoodCeiling), 0.0, 1.0);
        var need = (1.0 - Math.Sqrt(foodRatio)) * 16.0 + 10.0 + (arch.IsFoodEnough ? 0.0 : 12.0) + (arch.IsFoodAbundant ? 0.0 : 6.0);
        var incomeScale = Math.Clamp(arch.ExpectedFoodWithoutAIBonus / 100000.0, 0.5, 1.8);
        var rateScale = Math.Clamp(rate / 0.1, 0.5, 6.0);
        // 前线/后方权重由 CommonData 的 AIBuildConditionWeight 统一控制，这里不再重复折减
        return Math.Clamp(need * incomeScale * rateScale * 0.6, 5.0, 75.0);
    }
}