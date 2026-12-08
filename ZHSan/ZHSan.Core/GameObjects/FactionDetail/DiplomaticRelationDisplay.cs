using System.Collections.Generic;

namespace GameObjects.FactionDetail;

public class DiplomaticRelationDisplay : GameObject
{
    public string FactionName { get; private set; }

    public DiplomaticRelation LinkedDiplomaticRelation { get; private set; }

    public DiplomaticRelationDisplay(DiplomaticRelation diplomaticRelation, string factionName)
    {
        LinkedDiplomaticRelation = diplomaticRelation;
        FactionName = factionName;
    }

    public int Relation => LinkedDiplomaticRelation.Relation;

    public int Truce => LinkedDiplomaticRelation.Truce;

    public int TruceDays => Truce;

    public int AllianceMonths => LinkedDiplomaticRelation.IsAlliance ? LinkedDiplomaticRelation.AllianceMonths : 0;

    public int TradeMonths => LinkedDiplomaticRelation.IsTrading ? LinkedDiplomaticRelation.TradeMonths : 0;

    public int NonAggressionMonths => LinkedDiplomaticRelation.IsNonAggression ? LinkedDiplomaticRelation.NonAggressionMonths : 0;

    public int MilitaryPassageMonths => LinkedDiplomaticRelation.IsMilitaryPassage ? LinkedDiplomaticRelation.MilitaryPassageMonths : 0;

    public string TreatySummary
    {
        get
        {
            var r = LinkedDiplomaticRelation;
            var parts = new List<string>();
            if (r.IsAlliance) parts.Add($"同盟{r.AllianceMonths}月");
            if (r.Truce > 0) parts.Add($"停战{r.Truce}天");
            if (r.IsNonAggression) parts.Add($"互不侵犯{r.NonAggressionMonths}月");
            if (r.IsMilitaryPassage) parts.Add($"借道{r.MilitaryPassageMonths}月");
            if (r.IsTrading) parts.Add($"通商{r.TradeMonths}月");
            if (r.HasTribute) parts.Add($"贡赋{r.TributeMonths}月");
            if (r.HasMarriage) parts.Add($"联姻{r.MarriageMonths}月");
            if (r.HasVassal) parts.Add($"藩属{r.VassalMonths}月");
            if (r.HasJointCampaign) parts.Add($"共讨{r.JointCampaignMonths}月");
            if (r.HasHostage) parts.Add($"质子{r.HostageMonths}月");
            return parts.Count == 0 ? "——" : string.Join(" / ", parts);
        }
    }
}
