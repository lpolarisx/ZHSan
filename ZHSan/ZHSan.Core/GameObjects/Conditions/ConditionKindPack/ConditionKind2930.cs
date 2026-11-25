using System.Runtime.Serialization;

namespace GameObjects.Conditions.ConditionKindPack;

/// <summary>
/// 城池拥有指定地域资源（Parameter=资源种类Id）
/// </summary>
[DataContract]
public class ConditionKind2930 : ConditionKind
{
    public override bool CheckConditionKind(Condition condition, Architecture arch)
    {
        return arch.ResourceKinds.ContainsKey(condition.GetIntParam());
    }
}
