using GameManager;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;

namespace GameObjects.ArchitectureDetail.EventEffect;

[DataContract]
public class EventEffect250 : EventEffectKind
{
    public override void ApplyEffectKind(EventEffect eventEffect, Person person, Event e)
    {
        int factionId = eventEffect.GetIntParam();
        var targetFaction = Session.Current.Scenario.Factions.GetValueOrDefault(factionId);
        if (targetFaction == null)
        {
            int leaderId = eventEffect.GetIntParam2();
            if (leaderId > 0)
            {
                targetFaction = Session.Current.Scenario.Factions.GetValueOrDefault(leaderId)
                    ?? Session.Current.Scenario.Factions.Values.FirstOrDefault(f => f.Leader?.ID == leaderId);
            }
        }

        if (targetFaction == null || targetFaction.Capital == null) return;

        var location = person.LocationArchitecture;

        if (location != null)
        {
            if (person.BelongedFaction == null)
            {
                //person.Status = GameObjects.PersonDetail.PersonStatus.Normal;
                person.MoveToArchitecture(targetFaction.Capital, null, true, true, person.BelongedFaction);
                person.ChangeFaction(targetFaction);
            }
            else if (location.BelongedFaction != null)
            {
                person.MoveToArchitecture(targetFaction.Capital, null, true, true, person.BelongedFaction);
                person.ChangeFaction(targetFaction);
            }
        }
    }
}