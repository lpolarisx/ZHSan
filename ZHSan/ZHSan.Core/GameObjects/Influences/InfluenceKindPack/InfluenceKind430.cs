using System.Runtime.Serialization;

namespace GameObjects.Influences.InfluenceKindPack;

[DataContract]
public class InfluenceKind430 : InfluenceKind
{
    public override void ApplyInfluenceKind(Influence influence, Troop troop)
    {
        troop.MultipleOfArmyExperience += influence.GetFloatParam() - 1f;
    }

    public override void PurifyInfluenceKind(Influence influence, Troop troop)
    {
        troop.MultipleOfArmyExperience -= influence.GetFloatParam() - 1f;
    }
}