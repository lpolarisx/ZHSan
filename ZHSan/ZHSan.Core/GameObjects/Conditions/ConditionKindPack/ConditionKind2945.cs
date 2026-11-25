using System.Runtime.Serialization;

namespace GameObjects.Conditions.ConditionKindPack;

/// <summary>
/// 城池不为所属州的州治所（State.StateAdmin）
/// </summary>
[DataContract]
public class ConditionKind2945 : ConditionKind
{
    public override bool CheckConditionKind(Condition condition, Architecture arch)
    {
        return arch.LocationState?.StateAdmin != arch;
    }
}
