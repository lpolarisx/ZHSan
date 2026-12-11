using System.Runtime.Serialization;

namespace GameObjects.Conditions.ConditionKindPack;

/// <summary>
/// 城池为名城大都（都城、州治所、地区核心城、势力都城或战略要地）
/// </summary>
[DataContract]
public class ConditionKind2950 : ConditionKind
{
    public override bool CheckConditionKind(Condition condition, Architecture arch)
    {
        return arch != null && arch.IsMetropolisOrCore;
    }
}
