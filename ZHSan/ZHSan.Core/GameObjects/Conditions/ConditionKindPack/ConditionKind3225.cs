using GameObjects.FactionDetail;
using System.Runtime.Serialization;

namespace GameObjects.Conditions.ConditionKindPack;

/// <summary>
/// 势力内没有任何城池已开发指定地域资源（Parameter=资源种类Id）
/// </summary>
[DataContract]
public class ConditionKind3225 : ConditionKind
{
    public override bool CheckConditionKind(Condition condition, Faction faction)
    {
        var resourceKindId = condition.GetIntParam();

        return !ResourceTradeHelper.FactionHasResource(faction, resourceKindId);
    }
}
