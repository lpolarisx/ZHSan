using System.Runtime.Serialization;

namespace GameObjects.Conditions.ConditionKindPack;

/// <summary>
/// 城池建筑规模达到指定格数（如 5 表示已二扩，9 表示三扩名城）
/// </summary>
[DataContract]
public class ConditionKind2960 : ConditionKind
{
    public override bool CheckConditionKind(Condition condition, Architecture arch)
    {
        if (arch == null) return false;
        if (int.TryParse(condition.Parameter, out int minGuimo))
        {
            return arch.JianzhuGuimo >= minGuimo;
        }
        return false;
    }
}
