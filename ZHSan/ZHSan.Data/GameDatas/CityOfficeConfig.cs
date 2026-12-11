using System.Collections.Generic;
using System.Linq;

namespace GameDatas;

/// <summary>
/// 城池实权地方官制配置（存放于 CommonData.dat 内的 CityOffices.json，未配置时使用内置默认）
/// 区分“朝廷本官（Titles）”与“地方实权任官（主官 + 文/武佐官）”，并配置州/郡掌控度线性折扣与 AI 稳态轮换。
/// </summary>
public class CityOfficeConfig
{
    public string Description { get; set; } = "城池实权地方官制配置（分级主官、固定文武佐官、品阶联动、成长培养、州郡掌控折扣、AI周期考评）";

    /// <summary>
    /// 任职磨合满槽天数（默认 90 天）
    /// </summary>
    public int OnDutyRampDays { get; set; } = 90;

    /// <summary>
    /// 分级官位配置（Tier 0=关隘/港口, 1=普通小城, 2=二扩郡城/特化重镇, 3=三扩名城/州治/都城）
    /// </summary>
    public List<CityOfficeTierConfig> Tiers { get; set; } = new();

    /// <summary>
    /// 朝廷本官品阶与地方实权官的联动参数
    /// </summary>
    public CityOfficeRankSynergyConfig RankSynergy { get; set; } = new();

    /// <summary>
    /// 固定文佐槽位效果与成长配置
    /// </summary>
    public CityCivilDeputyConfig CivilDeputy { get; set; } = new();

    /// <summary>
    /// 固定武佐槽位效果与成长配置
    /// </summary>
    public CityMilitaryDeputyConfig MilitaryDeputy { get; set; } = new();

    /// <summary>
    /// 州域 / 郡域掌控度折扣与州治所辐射光环配置
    /// </summary>
    public CityStateControlConfig StateControl { get; set; } = new();

    /// <summary>
    /// AI 稳态考评、慢频轮换与前线智将保护配置
    /// </summary>
    public CityOfficeAIRotationConfig AIRotation { get; set; } = new();

    public CityOfficeTierConfig GetTier(int tier)
    {
        if (Tiers != null && Tiers.Count > 0)
        {
            var exact = Tiers.FirstOrDefault(t => t != null && t.Tier == tier);
            if (exact != null) return exact;
            var fallback = Tiers.FirstOrDefault(t => t != null);
            if (fallback != null) return fallback;
        }
        return CreateDefault().GetTier(tier);
    }

    public static CityOfficeConfig CreateDefault()
    {
        return new CityOfficeConfig
        {
            OnDutyRampDays = 90,
            Tiers = new List<CityOfficeTierConfig>
            {
                new CityOfficeTierConfig
                {
                    Tier = 0,
                    Name = "军事据点",
                    GovernorTitle = "关都尉",
                    PortGovernorTitle = "水军都督",
                    RequiresGovernor = false,
                    CivilDeputySlots = 0,
                    MilitaryDeputySlots = 0,
                    MilitarySpecialtyOpensMilitaryDeputy = false,
                    RecommendedTitleLevel = 1,
                    GovernorSalaryAllowance = 25,
                    DeputySalaryAllowance = 0,
                    InternalRateScale = 0.65f,
                    AdminDiscountCap = 0.15f,
                    CombatAuraScale = 1.25f,
                    SpecialtyOutputBonusMax = 0f,
                    NoGovernorInternalMultiplier = 1.0f,
                    NoGovernorSpecialtyScale = 1.0f,
                    NoGovernorLoyaltyPenalty = 0,
                    GovernorPolIntExpPerMonth = 12,
                    GovernorGlamourExpPerMonth = 12,
                    GovernorCmdStrExpPerMonth = 35,
                    GovernorMeritPerMonth = 45,
                    GovernorReputationPerMonth = 8
                },
                new CityOfficeTierConfig
                {
                    Tier = 1,
                    Name = "普通县城",
                    GovernorTitle = "县令",
                    RequiresGovernor = false,
                    CivilDeputySlots = 0,
                    MilitaryDeputySlots = 0,
                    MilitarySpecialtyOpensMilitaryDeputy = false,
                    RecommendedTitleLevel = 1,
                    GovernorSalaryAllowance = 20,
                    DeputySalaryAllowance = 0,
                    InternalRateScale = 0.85f,
                    AdminDiscountCap = 0.22f,
                    CombatAuraScale = 0.90f,
                    SpecialtyOutputBonusMax = 0f,
                    NoGovernorInternalMultiplier = 1.0f,
                    NoGovernorSpecialtyScale = 1.0f,
                    NoGovernorLoyaltyPenalty = 0,
                    GovernorPolIntExpPerMonth = 20,
                    GovernorGlamourExpPerMonth = 15,
                    GovernorCmdStrExpPerMonth = 8,
                    GovernorMeritPerMonth = 40,
                    GovernorReputationPerMonth = 6
                },
                new CityOfficeTierConfig
                {
                    Tier = 2,
                    Name = "郡城重镇",
                    GovernorTitle = "太守",
                    CivilDeputyTitle = "长史",
                    AgriCivilDeputyTitle = "司农",
                    CommerceCivilDeputyTitle = "市令",
                    TechCivilDeputyTitle = "祭酒",
                    MilitaryDeputyTitle = "军司马",
                    FortressMilitaryDeputyTitle = "校尉",
                    RequiresGovernor = true,
                    CivilDeputySlots = 1,
                    MilitaryDeputySlots = 0,
                    MilitarySpecialtyOpensMilitaryDeputy = true,
                    RecommendedTitleLevel = 2,
                    GovernorSalaryAllowance = 50,
                    DeputySalaryAllowance = 20,
                    InternalRateScale = 1.05f,
                    AdminDiscountCap = 0.30f,
                    CombatAuraScale = 1.05f,
                    SpecialtyOutputBonusMax = 0.14f,
                    NoGovernorInternalMultiplier = 0.75f,
                    NoGovernorSpecialtyScale = 0.50f,
                    NoGovernorLoyaltyPenalty = 2,
                    GovernorPolIntExpPerMonth = 35,
                    GovernorGlamourExpPerMonth = 28,
                    GovernorCmdStrExpPerMonth = 15,
                    GovernorMeritPerMonth = 75,
                    GovernorReputationPerMonth = 12
                },
                new CityOfficeTierConfig
                {
                    Tier = 3,
                    Name = "名城州治",
                    GovernorTitle = "都督",
                    CapitalGovernorTitle = "京尹",
                    StateAdminFullTitle = "州牧",
                    StateAdminPartialTitle = "刺史",
                    MetropolisGovernorTitle = "都督",
                    CivilDeputyTitle = "别驾",
                    CapitalCivilDeputyTitle = "治中",
                    AgriCivilDeputyTitle = "大司农佐",
                    CommerceCivilDeputyTitle = "治粟都尉",
                    TechCivilDeputyTitle = "博士祭酒",
                    MilitaryDeputyTitle = "中护军",
                    StateMilitaryDeputyTitle = "护军",
                    FortressMilitaryDeputyTitle = "镇军司马",
                    RequiresGovernor = true,
                    CivilDeputySlots = 1,
                    MilitaryDeputySlots = 1,
                    MilitarySpecialtyOpensMilitaryDeputy = false,
                    RecommendedTitleLevel = 4,
                    GovernorSalaryAllowance = 90,
                    DeputySalaryAllowance = 25,
                    InternalRateScale = 1.20f,
                    AdminDiscountCap = 0.35f,
                    CombatAuraScale = 1.15f,
                    SpecialtyOutputBonusMax = 0.18f,
                    NoGovernorInternalMultiplier = 0.70f,
                    NoGovernorSpecialtyScale = 0.50f,
                    NoGovernorLoyaltyPenalty = 3,
                    GovernorPolIntExpPerMonth = 48,
                    GovernorGlamourExpPerMonth = 38,
                    GovernorCmdStrExpPerMonth = 20,
                    GovernorMeritPerMonth = 110,
                    GovernorReputationPerMonth = 20
                }
            },
            RankSynergy = new CityOfficeRankSynergyConfig(),
            CivilDeputy = new CityCivilDeputyConfig(),
            MilitaryDeputy = new CityMilitaryDeputyConfig(),
            StateControl = new CityStateControlConfig(),
            AIRotation = new CityOfficeAIRotationConfig()
        };
    }
}

public class CityOfficeTierConfig
{
    public int Tier { get; set; }
    public string Name { get; set; } = "";
    public string GovernorTitle { get; set; } = "县令";
    public string PortGovernorTitle { get; set; } = "水军都督";
    public string CapitalGovernorTitle { get; set; } = "京尹";
    public string StateAdminFullTitle { get; set; } = "州牧";
    public string StateAdminPartialTitle { get; set; } = "刺史";
    public string MetropolisGovernorTitle { get; set; } = "都督";

    public string CivilDeputyTitle { get; set; } = "长史";
    public string CapitalCivilDeputyTitle { get; set; } = "治中";
    public string AgriCivilDeputyTitle { get; set; } = "司农";
    public string CommerceCivilDeputyTitle { get; set; } = "市令";
    public string TechCivilDeputyTitle { get; set; } = "祭酒";

    public string MilitaryDeputyTitle { get; set; } = "军司马";
    public string StateMilitaryDeputyTitle { get; set; } = "护军";
    public string FortressMilitaryDeputyTitle { get; set; } = "校尉";

    /// <summary>
    /// 是否为需要主官的大城/重镇（空缺时软惩罚但绝不锁扩建或建造）
    /// </summary>
    public bool RequiresGovernor { get; set; }

    public int CivilDeputySlots { get; set; }
    public int MilitaryDeputySlots { get; set; }

    /// <summary>
    /// 若为 true 且该城偏向军工/边防要塞，则把唯一佐官席位转为武佐（否则开文佐）
    /// </summary>
    public bool MilitarySpecialtyOpensMilitaryDeputy { get; set; }

    public int RecommendedTitleLevel { get; set; } = 1;
    public int GovernorSalaryAllowance { get; set; } = 20;
    public int DeputySalaryAllowance { get; set; } = 20;

    public float InternalRateScale { get; set; } = 1.0f;
    public float AdminDiscountCap { get; set; } = 0.30f;
    public float CombatAuraScale { get; set; } = 1.0f;
    public float SpecialtyOutputBonusMax { get; set; } = 0.0f;

    public float NoGovernorInternalMultiplier { get; set; } = 1.0f;
    public float NoGovernorSpecialtyScale { get; set; } = 1.0f;
    public int NoGovernorLoyaltyPenalty { get; set; } = 0;

    public int GovernorPolIntExpPerMonth { get; set; } = 150;
    public int GovernorGlamourExpPerMonth { get; set; } = 120;
    public int GovernorCmdStrExpPerMonth { get; set; } = 50;
    public int GovernorMeritPerMonth { get; set; } = 50;
    public int GovernorReputationPerMonth { get; set; } = 10;
}

public class CityOfficeRankSynergyConfig
{
    public float QualifiedBonusMultiplier { get; set; } = 1.12f;
    public float UnderqualifiedEfficiencyMultiplier { get; set; } = 0.82f;
    public float UnderqualifiedGrowthMultiplier { get; set; } = 1.20f;
}

public class CityCivilDeputyConfig
{
    public float InternalRateMax { get; set; } = 0.35f;
    public float OutputBonusMax { get; set; } = 0.10f;
    public float AdminDiscountMax { get; set; } = 0.08f;
    public int PolIntExpPerMonth { get; set; } = 25;
    public int GlamourExpPerMonth { get; set; } = 20;
    public int MeritPerMonth { get; set; } = 45;
    public int ReputationPerMonth { get; set; } = 7;
    public float AmbitionLoyaltyMultiplier { get; set; } = 1.5f;
}

public class CityMilitaryDeputyConfig
{
    public float TrainingRateMax { get; set; } = 0.30f;
    public float EnduranceRateMax { get; set; } = 0.25f;
    public float HomeDefenceAuraMax { get; set; } = 0.06f;
    public float PersonalCombatAuraScale { get; set; } = 0.60f;
    public int CmdStrExpPerMonth { get; set; } = 25;
    public int MeritPerMonth { get; set; } = 45;
    public int ReputationPerMonth { get; set; } = 7;
    public float AmbitionLoyaltyMultiplier { get; set; } = 1.5f;
}

public class CityStateControlConfig
{
    /// <summary>
    /// 未全控州域时的线性折扣斜率（全控为 1.0；未全控为 owned/total * PartialControlLinearScale）
    /// 例如 5 城占 2 城 -> 0.4 * 0.50 = 0.20；占 3 城 -> 0.6 * 0.50 = 0.30；全占 5/5 -> 1.00
    /// </summary>
    public float PartialControlLinearScale { get; set; } = 0.50f;

    public float BaseStateIncomeBonus { get; set; } = 0.20f;
    public float BaseStateHostilePenalty { get; set; } = 0.20f;
    public float BaseStateAdminDiscount { get; set; } = 0.35f;

    public float NoStateGovernorQualityFactor { get; set; } = 0.45f;
    public float MinStateGovernorQualityFactor { get; set; } = 0.72f;

    public float StateGovernorInternalAuraMax { get; set; } = 0.15f;
    public float StateGovernorAdminDiscountMax { get; set; } = 0.12f;
    public int StateGovernorLoyaltyAuraMax { get; set; } = 2;

    /// <summary>
    /// 郡域未全控时的线性折扣斜率（仅同郡 >= 2 城时生效；全郡一统跃升至 1.0）
    /// </summary>
    public float CommanderyPartialScale { get; set; } = 0.35f;
    public float CommanderyFullIncomeBonus { get; set; } = 0.06f;
    public float CommanderyFullInternalBonus { get; set; } = 0.08f;
}

public class CityOfficeAIRotationConfig
{
    /// <summary>
    /// 大城/重镇/州治所主官空缺检查间隔（天）
    /// </summary>
    public int LargeCityVacancyCheckDays { get; set; } = 30;

    /// <summary>
    /// 小城主官与大城佐官空缺检查间隔（天）
    /// </summary>
    public int SmallCityAndDeputyCheckDays { get; set; } = 180;

    /// <summary>
    /// 主官最小任期保护（天，默认 360 天即 1 年内不轻易撤换）
    /// </summary>
    public int GovernorTenureProtectionDays { get; set; } = 360;

    /// <summary>
    /// 佐官最小任期保护（天）
    /// </summary>
    public int DeputyTenureProtectionDays { get; set; } = 360;

    /// <summary>
    /// 常规年度考评换任间隔（天，默认 360 天）
    /// </summary>
    public int ReviewIntervalDays { get; set; } = 360;

    /// <summary>
    /// 触发换任所需的新候选人适配分优势倍率（默认需高出现任 30%）
    /// </summary>
    public float ReplacementScoreRatio { get; set; } = 1.30f;

    /// <summary>
    /// 小城顺手任命县令所需的城内最少武将数（人少留给大城和前线）
    /// </summary>
    public int MinSmallCityPersonsForGovernor { get; set; } = 3;

    /// <summary>
    /// 大城任命第 1 / 第 2 名佐官所需的城内最少武将数
    /// </summary>
    public int MinLargeCityPersonsForFirstDeputy { get; set; } = 3;
    public int MinLargeCityPersonsForSecondDeputy { get; set; } = 5;

    /// <summary>
    /// 识别适合前线带兵/做军师的智将与统帅阈值（避免全部调往后方种田）
    /// </summary>
    public int FrontlineStrategistIntelThreshold { get; set; } = 78;
    public int FrontlineCommanderThreshold { get; set; } = 72;
    public float RearFrontlineTalentPenalty { get; set; } = 0.72f;
    public float FrontlineGrowthBonusMultiplier { get; set; } = 1.20f;

    /// <summary>
    /// 君主宗室/结义/亲信在大城要职与爵位封赏中的信任偏好（危急前线自动减半并设最低能力安全阀）
    /// </summary>
    public float DirectKinOrSwornGovernorBonus { get; set; } = 60f;
    public float ClanOrCloseFriendGovernorBonus { get; set; } = 35f;
    public float FrontlineFavorScale { get; set; } = 0.45f;
    public int FrontlineMinCombatForFavor { get; set; } = 45;
    public int PeerageDirectKinScoreBonus { get; set; } = 18000;
    public int PeerageClanOrCloseScoreBonus { get; set; } = 9000;
}
