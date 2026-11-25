using System.Linq;
using System.Runtime.Serialization;

namespace GameObjects.Conditions.ConditionKindPack;

/// <summary>
/// 势力内任一城池拥有指定地域资源（Parameter=资源种类Id）
/// </summary>
[DataContract]
public class ConditionKind3220 : ConditionKind
{
    public override bool CheckConditionKind(Condition condition, Faction faction)
    {
        var resourceKindId = condition.GetIntParam();

        return faction.Architectures.Any(arch => arch.ResourceKinds.ContainsKey(resourceKindId));
    }
}
