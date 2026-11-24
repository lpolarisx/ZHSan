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
        var storageRatio = Math.Clamp((double)arch.Food / Math.Max(1, arch.FoodCeiling), 0.1, 1.0);
        return storageRatio * 35.0 * Math.Clamp(influence.GetFloatParam() / 0.5, 0.5, 2.0);
    }
}