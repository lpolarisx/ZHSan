using System;
using System.Runtime.Serialization;

namespace GameObjects.Influences.InfluenceKindPack;

[DataContract]
public class InfluenceKind6120 : InfluenceKind
{
    public override void ApplyInfluenceKind(Influence influence, Architecture arch)
    {
        arch.noEscapeChance += influence.GetIntParam();
    }

    public override void PurifyInfluenceKind(Influence influence, Architecture arch)
    {
        arch.noEscapeChance -= influence.GetIntParam();
    }

    public override double AIFacilityValue(Influence influence, Architecture arch)
    {
        var captiveBoost = arch.CaptiveCount > 0 ? 1.5 : 0.7;
        return Math.Clamp(influence.GetIntParam() * 0.7, 4.0, 32.0) * (arch.FrontLine ? 1.2 : 0.6) * captiveBoost;
    }
}