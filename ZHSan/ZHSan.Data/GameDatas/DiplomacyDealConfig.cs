using System.Collections.Generic;

namespace GameDatas;

/// <summary>
/// 谈成的外交条款，使者带着它出发，到达对方都城时交割
/// </summary>
public class DiplomacyDealConfig
{
    /// <summary>
    /// 提议方
    /// </summary>
    public int SourceFactionID { get; set; }

    /// <summary>
    /// 接受方
    /// </summary>
    public int TargetFactionID { get; set; }

    /// <summary>
    /// 提议方出钱粮的城池
    /// </summary>
    public int SourceArchitectureID { get; set; } = -1;

    /// <summary>
    /// 随行的使者，交割时一同领赏
    /// </summary>
    public List<int> CompanionIDs { get; set; } = new();

    public int GiveFund { get; set; }

    public int GiveFood { get; set; }

    /// <summary>
    /// 提议方割让的城池
    /// </summary>
    public List<int> GiveArchitectureIDs { get; set; } = new();

    public int RequestFund { get; set; }

    public int RequestFood { get; set; }

    /// <summary>
    /// 提议方索要的城池
    /// </summary>
    public List<int> RequestArchitectureIDs { get; set; } = new();

    /// <summary>
    /// 双方停战天数，0表示不停战
    /// </summary>
    public int TruceDays { get; set; }

    /// <summary>
    /// 旧字段兼容：双方结盟（新版使用 AllianceMonths）
    /// </summary>
    public bool Alliance { get; set; }

    /// <summary>
    /// 主动缔结的军事同盟月数，0表示不结盟
    /// </summary>
    public int AllianceMonths { get; set; }

    /// <summary>
    /// 双方地域物产通商协定月数，0表示不通商
    /// </summary>
    public int TradeMonths { get; set; }

    /// <summary>
    /// 互不侵犯条约月数，0表示不签
    /// </summary>
    public int NonAggressionMonths { get; set; }

    /// <summary>
    /// 军事通行（借道）条约月数，0表示不签
    /// </summary>
    public int MilitaryPassageMonths { get; set; }

    /// <summary>
    /// 共同讨伐目标第三方势力ID，0表示无
    /// </summary>
    public int JointCampaignTargetFactionID { get; set; }

    /// <summary>
    /// 请求援军：请求对方出兵牵制/驰援的敌对势力ID，0表示无
    /// </summary>
    public int RequestReinforceTargetFactionID { get; set; }

    /// <summary>
    /// 提议方给出的定期贡赋（每月资金与月数）
    /// </summary>
    public int GiveTributeFund { get; set; }
    public int GiveTributeMonths { get; set; }

    /// <summary>
    /// 提议方索要的定期贡赋（每月资金与月数）
    /// </summary>
    public int RequestTributeFund { get; set; }
    public int RequestTributeMonths { get; set; }

    /// <summary>
    /// 双方联姻
    /// </summary>
    public bool Marriage { get; set; }

    /// <summary>
    /// 可选联姻人物ID（均大于0时真实结为配偶，否则为宗室联姻）
    /// </summary>
    public int SourceMarriagePersonID { get; set; }
    public int TargetMarriagePersonID { get; set; }

    /// <summary>
    /// 提议方出发时已预扣的联姻礼金（用于谈崩/中断时精确退回）
    /// </summary>
    public int MarriageFee { get; set; }

    /// <summary>
    /// 提议方释放的对方俘虏（人物ID列表）
    /// </summary>
    public List<int> GiveCaptivePersonIDs { get; set; } = new();

    /// <summary>
    /// 提议方赎回/索要的我方俘虏（人物ID列表）
    /// </summary>
    public List<int> RequestCaptivePersonIDs { get; set; } = new();

    /// <summary>
    /// 提议方赠予的名宝ID列表
    /// </summary>
    public List<int> GiveTreasureIDs { get; set; } = new();

    /// <summary>
    /// 提议方索要的名宝ID列表
    /// </summary>
    public List<int> RequestTreasureIDs { get; set; } = new();

    /// <summary>
    /// 质子：提议方派往对方的质子人物ID / 要求对方派来的质子人物ID 及留质月数
    /// </summary>
    public int GiveHostagePersonID { get; set; }
    public int RequestHostagePersonID { get; set; }
    public int HostageMonths { get; set; }

    /// <summary>
    /// 藩属归附：提议方称臣 / 接受方称臣 及期限月数
    /// </summary>
    public bool SourceBecomesVassal { get; set; }
    public bool TargetBecomesVassal { get; set; }
    public int VassalMonths { get; set; }
}
