using System;
using System.Runtime.Serialization;

namespace GameObjects.Conditions.ConditionKindPack;

/// <summary>
/// 城池满足指定定位特质之一（参数支持 '|' 分隔多项取或：agri / commerce / military / tech / fortress / metro / guimo:N / pop:N）
/// </summary>
[DataContract]
public class ConditionKind2955 : ConditionKind
{
    public override bool CheckConditionKind(Condition condition, Architecture arch)
    {
        if (arch == null || string.IsNullOrWhiteSpace(condition?.Parameter)) return false;
        var tokens = condition.Parameter.Split('|', StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < tokens.Length; i++)
        {
            string t = tokens[i].Trim().ToLowerInvariant();
            if (t == "agri" && arch.HasAgriSpecialty) return true;
            if (t == "commerce" && arch.HasCommerceSpecialty) return true;
            if (t == "military" && arch.HasMilitarySpecialty) return true;
            if (t == "tech" && arch.HasTechSpecialty) return true;
            if (t == "fortress" && arch.HasFortressSpecialty) return true;
            if (t == "metro" && arch.IsMetropolisOrCore) return true;
            if (t.StartsWith("guimo:") && int.TryParse(t.Substring(6), out int minG) && arch.JianzhuGuimo >= minG) return true;
            if (t.StartsWith("pop:") && int.TryParse(t.Substring(4), out int minP) && arch.Population >= minP) return true;
        }
        return false;
    }
}
