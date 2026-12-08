namespace GameDatas;

/// <summary>
/// 外交事件记录（存档用），用于外交界面的“外交记录”页签与毁约信誉统计
/// </summary>
public class DiplomacyRecordConfig
{
    public int Year { get; set; }
    public int Month { get; set; }
    public int Day { get; set; }

    public int Faction1ID { get; set; }
    public int Faction2ID { get; set; }
    public string Faction1Name { get; set; }
    public string Faction2Name { get; set; }

    /// <summary>
    /// 记录类型标识（Alliance/AllianceExpired/Truce/NonAggression/MilitaryPassage/Trade/Tribute/JointCampaign/Marriage/Captive/Hostage/Vassal/War/Denounce/Confer/Homage/Surrender/Betrayal/Deal）
    /// </summary>
    public string Kind { get; set; }

    /// <summary>
    /// 事件简述
    /// </summary>
    public string Summary { get; set; }

    /// <summary>
    /// 是否属于毁约行为（背盟、撕毁停战/互不侵犯、违约断贡等）
    /// </summary>
    public bool IsBreach { get; set; }

    /// <summary>
    /// 若为毁约记录，毁约方势力ID
    /// </summary>
    public int BreakerFactionID { get; set; }
}
