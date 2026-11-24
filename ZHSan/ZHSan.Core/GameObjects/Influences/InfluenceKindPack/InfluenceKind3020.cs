using System;
using System.Runtime.Serialization;

namespace GameObjects.Influences.InfluenceKindPack;

[DataContract]
public class InfluenceKind3020 : InfluenceKind
{
    public override void ApplyInfluenceKind(Influence influence, Architecture arch)
    {
        arch.RateIncrementOfMonthFund += influence.GetFloatParam();
    }

    public override void PurifyInfluenceKind(Influence influence, Architecture arch)
    {
        arch.RateIncrementOfMonthFund -= influence.GetFloatParam();
    }

    public override double AIFacilityValue(Influence influence, Architecture arch)
    {
        var rate = influence.GetFloatParam();
        if (!arch.IsFundIncomeEnough)
        {
            return 45.0 + Math.Clamp(rate * 40.0, 0.0, 35.0);
        }
        var fundRatio = Math.Clamp((double)arch.Fund / Math.Max(1, arch.FundCeiling), 0.0, 1.0);
        var need = (1.0 - Math.Sqrt(fundRatio)) * 16.0 + 10.0 + (arch.IsFundEnough ? 0.0 : 12.0) + (arch.IsFundAbundant ? 0.0 : 6.0);
        var incomeScale = Math.Clamp(arch.ExpectedFund / 4000.0, 0.5, 1.8);
        var rateScale = Math.Clamp(rate / 0.1, 0.5, 4.0);
        var frontMult = arch.HostileLine ? 0.55 : (arch.FrontLine ? 0.8 : 1.15);
        return Math.Clamp(need * incomeScale * rateScale * 0.6 * frontMult, 5.0, 58.0);
    }
}