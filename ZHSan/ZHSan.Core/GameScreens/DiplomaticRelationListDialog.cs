using GameManager;
using GameObjects;
using GameObjects.FactionDetail;
using System.Collections.Generic;
using System.Linq;

namespace WorldOfTheThreeKingdoms.GameScreens
{
    /// <summary>
    /// 外交关系列表：列出一个势力与其他势力的关系、时效性军事同盟、停战、通商与其他生效条约。
    /// 支持按同盟、友好、中立、敌对、停战、通商、条约中筛选，点表头排序；点一行在右侧显示对方势力详情。
    /// </summary>
    internal static class DiplomaticRelationListDialog
    {
        public static void Show(Faction faction)
        {
            var displays = Session.Current.Scenario.GetDiplomaticRelationDisplays(faction.ID)
                .OrderByDescending(x => x.AllianceMonths > 0 ? 1 : 0)
                .ThenByDescending(x => x.Relation)
                .ThenByDescending(x => x.Truce)
                .ToList();
            var columns = new[]
            {
                new InfoColumn<DiplomaticRelationDisplay>("势力", 0, (x, width) => InformationLists.CreateDiplomacyFactionCell(GetOtherFaction(faction, x), x.FactionName), x => x.FactionName)
                {
                    MinWidth = 140
                },
                new InfoColumn<DiplomaticRelationDisplay>("关系", 70, x => x.Relation.ToString(), x => x.Relation,
                    x => DiplomacyDialog.GetStatusColor(x.LinkedDiplomaticRelation)),
                new InfoColumn<DiplomaticRelationDisplay>("同盟", 74, x => x.AllianceMonths > 0 ? x.AllianceMonths + "月" : "——", x => x.AllianceMonths,
                    x => x.AllianceMonths > 0 ? MyraSkin.TextFriendly : MyraSkin.TextDisabled),
                new InfoColumn<DiplomaticRelationDisplay>("停战", 74, x => x.Truce > 0 ? x.Truce + "天" : "——", x => x.Truce,
                    x => x.Truce > 0 ? MyraSkin.TextHighlight : MyraSkin.TextDisabled),
                new InfoColumn<DiplomaticRelationDisplay>("通商", 74, x => x.TradeMonths > 0 ? x.TradeMonths + "月" : "——", x => x.TradeMonths,
                    x => x.TradeMonths > 0 ? MyraSkin.TextFriendly : MyraSkin.TextDisabled),
                new InfoColumn<DiplomaticRelationDisplay>("生效条约", 150, x => x.TreatySummary, x => x.TreatySummary,
                    x => x.LinkedDiplomaticRelation.HasAnyTreaty ? MyraSkin.TextPrimary : MyraSkin.TextDisabled)
            };
            var filters = new List<InfoFilter<DiplomaticRelationDisplay>>
            {
                new InfoFilter<DiplomaticRelationDisplay>("同盟中", x => x.AllianceMonths > 0),
                new InfoFilter<DiplomaticRelationDisplay>("友好", x => x.Relation > 0),
                new InfoFilter<DiplomaticRelationDisplay>("中立", x => x.Relation == 0),
                new InfoFilter<DiplomaticRelationDisplay>("敌对", x => x.Relation < 0),
                new InfoFilter<DiplomaticRelationDisplay>("停战中", x => x.Truce > 0),
                new InfoFilter<DiplomaticRelationDisplay>("通商中", x => x.TradeMonths > 0),
                new InfoFilter<DiplomaticRelationDisplay>("条约中", x => x.LinkedDiplomaticRelation.HasAnyTreaty)
            }.Where(f => displays.Any(f.Match));
            InfoListDialog<DiplomaticRelationDisplay>.ShowWithDetail(faction.Name + " 外交关系", displays, columns, filters, (panel, x, width) =>
            {
                Faction other = GetOtherFaction(faction, x);
                if (other != null)
                {
                    InformationLists.FillFaction(panel, other, width);
                }
                else
                {
                    panel.Widgets.Add(MyraWidgets.CreateLabel(x.FactionName + " 已灭亡", 16, MyraSkin.TextSecondary));
                }
            });
        }

        private static Faction GetOtherFaction(Faction faction, DiplomaticRelationDisplay display)
        {
            DiplomaticRelation relation = display.LinkedDiplomaticRelation;
            return relation.RelationFaction1ID == faction.ID ? relation.RelationFaction2 : relation.RelationFaction1;
        }
    }
}
