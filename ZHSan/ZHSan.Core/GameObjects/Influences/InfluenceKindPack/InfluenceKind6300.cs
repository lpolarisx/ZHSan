using System;
using System.Runtime.Serialization;

namespace GameObjects.Influences.InfluenceKindPack;

[DataContract]
public class InfluenceKind6300 : InfluenceKind
{
    public override void ApplyInfluenceKind(Influence influence, Person person)
    {
        person.pregnantChance += influence.GetIntParam();
    }

    public override void PurifyInfluenceKind(Influence influence, Person person)
    {
        person.pregnantChance -= influence.GetIntParam();
    }

    public override double AIFacilityValue(Influence influence, Architecture arch)
    {
        var baseCap = Math.Max(arch.Meinvkongjian, arch.GetConcubines().Count);
        return Math.Clamp(baseCap * (influence.GetIntParam() / 100.0) * 8.0 + 3.0, 3.0, 28.0);
    }
}