using System;
using System.Runtime.Serialization;

namespace GameObjects.Influences.InfluenceKindPack;

[DataContract]
public class InfluenceKind3080 : InfluenceKind
{
    public override void ApplyInfluenceKind(Influence influence, Architecture arch)
    {
        arch.NoCounterStrikeInArchitecture = true;
    }

    public override void PurifyInfluenceKind(Influence influence, Architecture arch)
    {
        arch.NoCounterStrikeInArchitecture = false;
    }

    public override double AIFacilityValue(Influence influence, Architecture arch)
    {
        if (!arch.FrontLine) return 2.0;

        int count = 0;
        foreach (Military m in arch.Militaries)
        {
            if (m.Kind.BeCountered)
            {
                count++;
            }
        }

        var ratio = (double)count / Math.Max(1, arch.EffectiveMilitaryCount);
        return (12.0 + ratio * 14.0) * GetFrontlineWeight(arch);
    }
}