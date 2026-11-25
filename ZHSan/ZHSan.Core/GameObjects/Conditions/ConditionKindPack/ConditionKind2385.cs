using System.Linq;
using System.Runtime.Serialization;

namespace GameObjects.Conditions.ConditionKindPack;

/// <summary>
/// 建筑不拥有指定种类且等级不低于某值的设施（Parameter=最低等级, Parameter2=设施种类Id）
/// </summary>
[DataContract]
public class ConditionKind2385 : ConditionKind
{
    public override bool CheckConditionKind(Condition condition, Architecture arch)
    {
        var requiredLevel = condition.GetIntParam();
        var kindId = condition.GetIntParam2();

        return !arch.Facilities.Any(x => x.KindID == kindId && x.Level >= requiredLevel);
    }
}
