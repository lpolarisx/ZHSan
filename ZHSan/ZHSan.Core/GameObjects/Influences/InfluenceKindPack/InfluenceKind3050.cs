using GameManager;
using Microsoft.Xna.Framework;
using System.Runtime.Serialization;

namespace GameObjects.Influences.InfluenceKindPack;

[DataContract]
public class InfluenceKind3050 : InfluenceKind
{
    public override void ApplyInfluenceKind(Influence influence, Architecture arch)
    {
        var faction = arch.BelongedFaction;

        if (faction != null)
        {
            faction.RemoveArchitectureKnownData(arch);

            if (arch.AutoRefillFoodInLongViewArea)
            {
                foreach (Point point in arch.LongViewArea.Area)
                {
                    if (!Session.Current.Scenario.PositionOutOfRange(point))
                    {
                        Session.Current.Scenario.MapTileData[point.X, point.Y].RemoveSupplyingArchitecture(arch);
                    }
                }
            }
            arch.IncrementOfViewRadius += influence.GetIntParam();
            arch.ViewArea = null;
            arch.LongViewArea = null;
            if (!Session.Current.Scenario.Preparing)
            {
                foreach (var architecture2 in Session.Current.Scenario.Architectures.Values)
                {
                    architecture2.RefreshViewArea();
                }
                foreach (var troop in Session.Current.Scenario.Troops.Values)
                {
                    troop.RefreshViewArchitectureRelatedArea();
                }
            }

            if (arch.AutoRefillFoodInLongViewArea)
            {
                foreach (Point point in arch.LongViewArea.Area)
                {
                    if (!Session.Current.Scenario.PositionOutOfRange(point))
                    {
                        Session.Current.Scenario.MapTileData[point.X, point.Y].AddSupplyingArchitecture(arch);
                    }
                }
            }
            faction.AddArchitectureKnownData(arch);
        }
    }

    public override void PurifyInfluenceKind(Influence influence, Architecture arch)
    {
        var faction = arch.BelongedFaction;

        if (faction != null)
        {
            faction.RemoveArchitectureKnownData(arch);
            if (arch.AutoRefillFoodInLongViewArea)
            {
                foreach (Point point in arch.LongViewArea.Area)
                {
                    if (!Session.Current.Scenario.PositionOutOfRange(point))
                    {
                        Session.Current.Scenario.MapTileData[point.X, point.Y].RemoveSupplyingArchitecture(arch);
                    }
                }
            }
            arch.IncrementOfViewRadius -= influence.GetIntParam();
            arch.ViewArea = null;
            arch.LongViewArea = null;
            if (!Session.Current.Scenario.Preparing)
            {
                foreach (var architecture2 in Session.Current.Scenario.Architectures.Values)
                {
                    architecture2.RefreshViewArea();
                }
                foreach (var troop in Session.Current.Scenario.Troops.Values)
                {
                    troop.RefreshViewArchitectureRelatedArea();
                }
            }
            if (arch.AutoRefillFoodInLongViewArea)
            {
                foreach (Point point in arch.LongViewArea.Area)
                {
                    if (!Session.Current.Scenario.PositionOutOfRange(point))
                    {
                        Session.Current.Scenario.MapTileData[point.X, point.Y].AddSupplyingArchitecture(arch);
                    }
                }
            }
            faction.AddArchitectureKnownData(arch);
        }
    }

    public override double AIFacilityValue(Influence influence, Architecture arch)
    {
        return influence.GetIntParam() * 10.0 * GetFrontlineWeight(arch) * GetArmyReadinessWeight(arch);
    }
}