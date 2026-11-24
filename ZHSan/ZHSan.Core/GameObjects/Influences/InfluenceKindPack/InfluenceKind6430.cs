using System;
using System.Runtime.Serialization;

namespace GameObjects.Influences.InfluenceKindPack;

[DataContract]
public class InfluenceKind6430 : InfluenceKind
{
    public override void ApplyInfluenceKind(Influence influence, Architecture arch)
    {
        var disasterId = influence.GetIntParam();
        var increment = influence.GetFloatParam2();

        if (arch.disasterDamageRateDecrease.ContainsKey(disasterId))
        {
            arch.disasterDamageRateDecrease[disasterId] += increment;
        }
        else
        {
            arch.disasterDamageRateDecrease[disasterId] = increment;
        }
    }

    public override void PurifyInfluenceKind(Influence influence, Architecture arch)
    {
        var disasterId = influence.GetIntParam();
        var increment = influence.GetFloatParam2();

        if (arch.disasterDamageRateDecrease.ContainsKey(disasterId))
        {
            arch.disasterDamageRateDecrease[disasterId] -= increment;
        }
    }

    public override double AIFacilityValue(Influence influence, Architecture arch)
    {
        var p = influence.GetFloatParam2();
        var ratio = p > 1f ? p / 100.0 : p;
        return Math.Clamp(ratio * 28.0, 2.0, 28.0);
    }
}