using GameManager;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;

namespace GameObjects.ArchitectureDetail.EventEffect;

[DataContract]
public class EventEffect280 : EventEffectKind
{
    public override void ApplyEffectKind(EventEffect eventEffect, Person person, Event e)
    {
        var factionId = eventEffect.GetIntParam();
        var mergeFaction = Session.Current.Scenario.Factions.GetValueOrDefault(factionId);
        if (mergeFaction == null)
        {
            var leaderId = eventEffect.GetIntParam2();
            if (leaderId > 0)
            {
                mergeFaction = Session.Current.Scenario.Factions.GetValueOrDefault(leaderId)
                    ?? Session.Current.Scenario.Factions.Values.FirstOrDefault(f => f.Leader?.ID == leaderId);
            }
        }

        if (mergeFaction == null) return;

        var oldFaction = person.BelongedFaction;
        if (oldFaction != null && person == oldFaction.Leader && oldFaction != mergeFaction)
        {
            oldFaction.ChangeFaction(mergeFaction);
            //oldFaction.Leader.InitialLoyalty();
        }
    }
}