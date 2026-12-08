namespace GameDatas;

public class DiplomaticRelationConfig
{
    /// <summary>
    /// 势力-1
    /// </summary>
    public int RelationFaction1ID { get; set; }

    /// <summary>
    /// 势力-2
    /// </summary>
    public int RelationFaction2ID { get; set; }

    /// <summary>
    /// 外交关系
    /// </summary>
    public int Relation { get; set; }

    /// <summary>
    /// 停战天数
    /// </summary>
    public int Truce { get; set; }

    /// <summary>
    /// 本月谈判未成的次数，满了这个月就不再谈
    /// </summary>
    public int NegotiationCount { get; set; }

    /// <summary>
    /// AI再次主动遣使提议之前还要等的月数
    /// </summary>
    public int ProposalCooldown { get; set; }

    /// <summary>
    /// 解除同盟后还要等几个月才能再结盟
    /// </summary>
    public int AllianceCooldown { get; set; }

    /// <summary>
    /// 地域物产通商协定剩余月数，0表示未通商
    /// </summary>
    public int TradeMonths { get; set; }

    /// <summary>
    /// 主动缔结的军事同盟剩余月数。为 null 表示旧剧本或旧存档，读取时按原同盟阈值做一次性迁移；
    /// 新存档固定写入 0 或正整数，之后同盟仅通过主动缔结产生并按月倒计时。
    /// </summary>
    public int? AllianceMonths { get; set; }

    /// <summary>
    /// 互不侵犯条约剩余月数，0表示未签订
    /// </summary>
    public int NonAggressionMonths { get; set; }

    /// <summary>
    /// 军事通行（借道）条约剩余月数，0表示未签订
    /// </summary>
    public int MilitaryPassageMonths { get; set; }

    /// <summary>
    /// 联姻纽带剩余月数，0表示无有效联姻关系
    /// </summary>
    public int MarriageMonths { get; set; }

    /// <summary>
    /// 联姻备注（如“宗室联姻”或具体人物姓名）
    /// </summary>
    public string MarriageNote { get; set; }

    /// <summary>
    /// 定期贡赋的付款势力ID，0表示无贡赋条约
    /// </summary>
    public int TributeFromFactionID { get; set; }

    /// <summary>
    /// 定期贡赋每月资金数额
    /// </summary>
    public int TributeMonthlyFund { get; set; }

    /// <summary>
    /// 定期贡赋剩余月数
    /// </summary>
    public int TributeMonths { get; set; }

    /// <summary>
    /// 共同讨伐的目标第三方势力ID，0表示无共同讨伐
    /// </summary>
    public int JointCampaignTargetFactionID { get; set; }

    /// <summary>
    /// 共同讨伐剩余月数
    /// </summary>
    public int JointCampaignMonths { get; set; }

    /// <summary>
    /// 称臣归附（藩属）条约中称臣的势力ID，另一方为宗主；0表示无藩属关系
    /// </summary>
    public int VassalFactionID { get; set; }

    /// <summary>
    /// 藩属关系剩余月数
    /// </summary>
    public int VassalMonths { get; set; }

    /// <summary>
    /// 质子/人质武将ID，0表示无质子
    /// </summary>
    public int HostagePersonID { get; set; }

    /// <summary>
    /// 质子原属势力ID（另一方为留质方）
    /// </summary>
    public int HostageOwnerFactionID { get; set; }

    /// <summary>
    /// 质子留质剩余月数
    /// </summary>
    public int HostageMonths { get; set; }

    /// <summary>
    /// 颁诏册封冷却月数
    /// </summary>
    public int ConferCooldown { get; set; }

    /// <summary>
    /// 尊奉进贡（拥立朝廷）冷却月数
    /// </summary>
    public int HomageCooldown { get; set; }
}
