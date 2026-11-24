using System;
using System.Runtime.Serialization;
using System.Collections.Generic;

namespace GameObjects.Influences.InfluenceKindPack;

[DataContract]
public class InfluenceKind6140 : InfluenceKind
{
    public override void ApplyInfluenceKind(Influence influence, Architecture arch)
    {
        var threshold = influence.GetIntParam();
        var increment = influence.GetIntParam2();

        arch.captiveLoyaltyFall.Add(new KeyValuePair<int, int>(threshold, increment));
    }

    public override void PurifyInfluenceKind(Influence influence, Architecture arch)
    {
        var threshold = influence.GetIntParam();
        var increment = influence.GetIntParam2();

        arch.captiveLoyaltyFall.Remove(new KeyValuePair<int, int>(threshold, increment));
    }

    public override double AIFacilityValue(Influence influence, Architecture arch)
    {
        var threshold = influence.GetIntParam();
        var increment = influence.GetIntParam2();
        var captiveBoost = arch.CaptiveCount > 0 ? 1.5 : 0.7;
        var baseScore = threshold > 110 ? 28.0 * Math.Max(1, increment) : Math.Clamp(increment * threshold * 0.15, 5.0, 25.0);
        return Math.Min(50.0, baseScore * (arch.FrontLine ? 1.2 : 0.6) * captiveBoost);
    }
}