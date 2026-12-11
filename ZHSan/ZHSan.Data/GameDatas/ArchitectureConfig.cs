
using System.Collections.Generic;
using System.Text.Json.Serialization;
using GameDatas.Converts;

namespace GameDatas;

/// <summary>
/// 建筑
/// </summary>
public class ArchitectureConfig : BaseConfig
{
    public bool TodayPersonArriveNote { get; set; }

    public int CaptionId { get; set; }

    public bool HasManualHire { get; set; }

    public string AILandLinksString { get; set; }

    public string AIWaterLinksString { get; set; }

    public string ArchitectureAreaString { get; set; }

    public string CharacteristicsString { get; set; }

    /// <summary>
    /// 资源种类Id，空格分隔
    /// </summary>
    public string ResourceKindsString { get; set; }

    public int DefensiveLegionId { get; set; }

    public string FacilitiesString { get; set; }

    public string FundPacksString { get; set; }

    public string FoodPacksString { get; set; }

    public string InformationsString { get; set; }

    public int StateId { get; set; }

    public string MilitariesString { get; set; }

    public int PlanArchitectureId { get; set; }

    public int PlanFacilityKindId { get; set; }

    public string PopulationPacksString { get; set; }

    public string MilitaryPopulationPacksString { get; set; }

    public int RecentlyAttacked { get; set; }

    public int RecentlyHit { get; set; }

    public int RecentlyBreaked { get; set; }

    public int RobberTroopId { get; set; }

    public int TransferFoodArchitectureId { get; set; }

    public int TransferFundArchitectureID { get; set; }

    public bool TroopershipAvailable { get; set; }

    // public zainanlei zainan { get; set; }

    [JsonConverter(typeof(KeyValuePairListJsonConverter))]
    public List<KeyValuePair<int, int>> CaptiveLoyaltyFall { get; set; }

    public bool NoFundToSustainFacility { get; set; }

    public int SuspendTroopTransfer { get; set; }

    public int MayorOnDutyDays { get; set; }

    public string OldFactionName { get; set; }

    public int MilitaryPopulation { get; set; }

    public string CaptivesString { get; set; }

    public string PersonsString { get; set; }

    public string MovingPersonsString { get; set; }

    public string NoFactionPersonsString { get; set; }

    public string NoFactionMovingPersonsString { get; set; }

    public string ConcubineString { get; set; }

    public int Agriculture { get; set; }

    public bool AutoHiring { get; set; }

    public bool AutoRewarding { get; set; }

    public bool AutoSearching { get; set; }

    public bool AutoZhaoXian { get; set; }

    public bool AutoWorking { get; set; }

    public bool AutoRecruiting { get; set; }

    public int BuildingDaysLeft { get; set; }

    public int BuildingFacility { get; set; }

    public int UpgradingFacilityId { get; set; } = -1;

    public int Commerce { get; set; }

    public int Domination { get; set; }

    public int Endurance { get; set; }

    public bool FacilityEnabled { get; set; }

    public int Food { get; set; }

    public int Fund { get; set; }

    public bool HireFinished { get; set; }

    public bool IsStrategicCenter { get; set; }

    public int KindId { get; set; }

    public int Morale { get; set; }

    public int Population { get; set; }

    public int Technology { get; set; }

    /// <summary>
    /// 辖区影响力（百分比），0表示尚未计算
    /// </summary>
    public int TerritoryInfluence { get; set; }

    /// <summary>
    /// 有灾难
    /// </summary>
    public bool HasDisaster { get; set; }

    /// <summary>
    /// 皇帝所在
    /// </summary>
    public bool HasEmperor { get; set; }

    /// <summary>
    /// 县令Id
    /// </summary>
    public int MayorId { get; set; }

    /// <summary>
    /// 文佐Id（固定文职佐官，-1 表示空缺）
    /// </summary>
    public int CivilDeputyId { get; set; } = -1;

    /// <summary>
    /// 文佐在任天数
    /// </summary>
    public int CivilDeputyOnDutyDays { get; set; }

    /// <summary>
    /// 武佐Id（固定武职佐官，-1 表示空缺）
    /// </summary>
    public int MilitaryDeputyId { get; set; } = -1;

    /// <summary>
    /// 武佐在任天数
    /// </summary>
    public int MilitaryDeputyOnDutyDays { get; set; }

    /// <summary>
    /// 上次 AI 官职考评累计天数（用于按季/年慢频评估）
    /// </summary>
    public int LastOfficeReviewDay { get; set; }

    /// <summary>
    /// 战时犒赏冷却剩余天数
    /// </summary>
    public int FeastCooldownDays { get; set; }

    /// <summary>
    /// 紧急抢修冷却剩余天数
    /// </summary>
    public int EmergencyRepairCooldownDays { get; set; }
}