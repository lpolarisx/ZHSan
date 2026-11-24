using System;
using System.Runtime.Serialization;

namespace GameObjects.Influences.InfluenceKindPack;

[DataContract]
public class InfluenceKind6110 : InfluenceKind
{
    private int increment;

    public override void ApplyInfluenceKind(Influence influence, Architecture arch)
    {
        arch.captureChance += influence.GetIntParam();
    }

    public override void PurifyInfluenceKind(Influence influence, Architecture arch)
    {
        arch.captureChance -= influence.GetIntParam();
    }

    public override double AIFacilityValue(Influence influence, Architecture arch)
    {
        return Math.Clamp(influence.GetIntParam() * 0.6, 4.0, 35.0) * (arch.FrontLine ? 1.3 : 0.4);
    }
}