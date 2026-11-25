using System.Linq;
using System.Runtime.Serialization;

namespace GameObjects.Conditions.ConditionKindPack;

/// <summary>
/// 势力内没有任何城池拥有指定地域资源（Parameter=资源种类Id）
/// </summary>
[DataContract]
public class ConditionKind3225 : ConditionKind
{
    public override bool CheckConditionKind(Condition condition, Faction faction)
    {
        var resourceKindId = condition.GetIntParam();

        return !faction.Architectures.Any(arch => arch.ResourceKinds.ContainsKey(resourceKindId));
    }
}
