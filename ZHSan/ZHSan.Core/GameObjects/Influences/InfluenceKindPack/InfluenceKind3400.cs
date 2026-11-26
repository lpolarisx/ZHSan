using System;
using System.Runtime.Serialization;

namespace GameObjects.Influences.InfluenceKindPack;

[DataContract]
public class InfluenceKind3400 : InfluenceKind
{
    public override void ApplyInfluenceKind(Influence influence, Architecture arch)
    {
        arch.RateOfFoodReduceRate -= influence.GetFloatParam();
    }

    public override void PurifyInfluenceKind(Influence influence, Architecture arch)
    {
        arch.RateOfFoodReduceRate += influence.GetFloatParam();
    }

    public override double AIFacilityValue(Influence influence, Architecture arch)
    {
        var ratio = (double)arch.Food / Math.Max(1, arch.FoodCeiling);
        // 仅在粮仓接近满仓或已经超仓时显著提升评分
        double urgency = ratio > 1.0
            ? Math.Clamp(1.0 + (ratio - 1.0) * 1.5, 1.0, 1.6)
            : ratio >= 0.75
                ? 0.4 + (ratio - 0.75) * 2.4
                : Math.Clamp(ratio * 0.4, 0.05, 0.4);
        return urgency * 35.0 * Math.Clamp(influence.GetFloatParam() / 0.5, 0.5, 2.0);
    }
}