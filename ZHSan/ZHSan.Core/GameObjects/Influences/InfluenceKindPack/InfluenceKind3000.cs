using System;
using System.Runtime.Serialization;

namespace GameObjects.Influences.InfluenceKindPack;

[DataContract]
public class InfluenceKind3000 : InfluenceKind
{
    public override void ApplyInfluenceKind(Influence influence, Architecture arch)
    {
        arch.IncrementOfMonthFund += influence.GetIntParam();
    }

    public override void PurifyInfluenceKind(Influence influence, Architecture arch)
    {
        arch.IncrementOfMonthFund -= influence.GetIntParam();
    }

    public override double AIFacilityValue(Influence influence, Architecture arch)
    {
        var inc = influence.GetIntParam();
        if (!arch.IsFundIncomeEnough || !arch.IsFundIncomeEnoughWithoutAIBonus)
        {
            return 42.0 + Math.Clamp(inc / 200.0, 0.0, 35.0);
        }
        var fundRatio = Math.Clamp((double)arch.Fund / Math.Max(1, arch.FundCeiling), 0.0, 1.0);
        var need = (1.0 - Math.Sqrt(fundRatio)) * 16.0 + (arch.IsFundEnough ? 0.0 : 12.0) + (arch.IsFundAbundant ? 0.0 : 6.0);
        var frontPenalty = arch.HostileLine ? 0.7 : 1.0;
        return Math.Clamp(need * Math.Clamp(inc / 500.0, 0.4, 3.0) * frontPenalty, 3.0, 50.0);
    }
}