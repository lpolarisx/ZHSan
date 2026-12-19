using System;
using System.Collections.Generic;

namespace GameDatas
{
    /// <summary>
    /// 势力体量平衡、小势力外交求生与大势力内部反叛配置（存放于 CommonData.dat 内 FactionBalance.json，缺失时使用内置默认）
    /// </summary>
    public class FactionBalanceConfig
    {
        public int Version { get; set; } = 1;

        public ScaleBrakeConfig ScaleBrake { get; set; } = new();
        public SmallFactionDiplomacyConfig Diplomacy { get; set; } = new();
        public RebellionConfig Rebellion { get; set; } = new();
        public AIStrategyConfig AIStrategy { get; set; } = new();

        public static FactionBalanceConfig CreateDefault()
        {
            return new FactionBalanceConfig
            {
                Version = 2,
                ScaleBrake = new ScaleBrakeConfig(),
                Diplomacy = new SmallFactionDiplomacyConfig(),
                Rebellion = new RebellionConfig(),
                AIStrategy = new AIStrategyConfig()
            };
        }
    }

    /// <summary>
    /// 大势力规模刹车配置：小势力吃满 AI 保底倍率，大势力随城池规模平滑递减额外倍率并略增远疆行政压力
    /// </summary>
    public class ScaleBrakeConfig
    {
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// 小势力满额享受 AI 加成的最大城池数（含）
        /// </summary>
        public int SmallFactionArchCap { get; set; } = 6;

        /// <summary>
        /// 大势力达到衰减下限的城池数
        /// </summary>
        public int LargeFactionArchCap { get; set; } = 28;

        /// <summary>
        /// 超大势力保留多少比例的"超出 1.0 部分"的 AI 资金/军粮/募兵/训练/军经验红利（0~1）
        /// </summary>
        public float LargeAIFundBonusRetention { get; set; } = 0.50f;
        public float LargeAIFoodBonusRetention { get; set; } = 0.50f;
        public float LargeAIRecruitBonusRetention { get; set; } = 0.55f;
        public float LargeAITrainBonusRetention { get; set; } = 0.60f;
        public float LargeAIArmyExpBonusRetention { get; set; } = 0.60f;

        /// <summary>
        /// 远疆行政成本免算半径覆写（>0 时替代 Parameters.AdminDistanceFreeRadius）
        /// </summary>
        public int AdminFreeRadiusOverride { get; set; } = 34;

        /// <summary>
        /// 远疆行政成本上限覆写（>0 时替代 Parameters.AdminDistanceMaxRate）
        /// </summary>
        public float AdminMaxRateOverride { get; set; } = 0.30f;

        /// <summary>
        /// 是否取消大势力 AI 主敌选择时对弱小邻国的顺手清理加分（关闭后大势力既重视同级争霸，也会顺手清扫孤弱邻邦）
        /// </summary>
        public bool RemoveWeakNeighborFocusBonus { get; set; } = false;
    }

    /// <summary>
    /// 小势力外交求生、藩属称臣、合纵抗强与霸权戒心配置
    /// </summary>
    public class SmallFactionDiplomacyConfig
    {
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// 小势力可主动请求称臣纳贡的最大城池数
        /// </summary>
        public int VassalProposalMaxArchs { get; set; } = 4;

        /// <summary>
        /// 邻近强敌战力达到己方多少倍时，小势力会主动请降称臣保命
        /// </summary>
        public double VassalPowerRatioThreshold { get; set; } = 2.8;

        /// <summary>
        /// 遭遇大军压境或城池失守时允许主动请降称臣的最低外交关系下限（非血海深仇）
        /// </summary>
        public int VassalSubmissionMinRelation { get; set; } = -380;

        /// <summary>
        /// 边界敌军兵力规模达到己方接壤边城多少倍时，即视为“大军压境”触发称臣/求和考量
        /// </summary>
        public double VassalOverwhelmingBorderRatio { get; set; } = 2.5;

        /// <summary>
        /// 宗主大势力主动向弱小邻国劝降收藩的最小城池数
        /// </summary>
        public int OverlordDemandVassalMinArchs { get; set; } = 8;

        /// <summary>
        /// 共同霸权威胁判定：只要目标势力战力 >= 己方该倍数，且双方均在 2 跳范围内，即视为共同威胁
        /// </summary>
        public double CommonThreatPowerRatio { get; set; } = 2.2;

        /// <summary>
        /// 面对共同霸权威胁时，中小势力缔结军事同盟的最低关系门槛（平时仍需 120）
        /// </summary>
        public int CoalitionAllianceRelationMin { get; set; } = 80;

        /// <summary>
        /// 小势力向强敌求停战时，实力比惩罚系数封顶（防止 1 城小国停战索价数十万）
        /// </summary>
        public double SmallTruceMaxPenaltyRatio { get; set; } = 2.5;

        /// <summary>
        /// 触发霸权戒心的最小城池数
        /// </summary>
        public int HegemonMinArchs { get; set; } = 12;

        /// <summary>
        /// 每月霸权戒心对周边 2 跳内非友好/非藩属势力的关系衰减下限（最低衰减到此值，避免直接变死敌）
        /// </summary>
        public int HegemonThreatFloorRelation { get; set; } = -120;

        /// <summary>
        /// 霸主对非盟友/非藩属邻国的历史虚高好感（超过该阈值）每月额外按比例自然降温，避免早年老好人永久无视霸权扩张
        /// </summary>
        public int HegemonHighRelationCoolThreshold { get; set; } = 120;
        public float HegemonHighRelationCoolRate { get; set; } = 0.04f;

        /// <summary>
        /// 扩张震慑（吞城/灭国冲击）：达到该城池数的势力每攻陷敌城或灭国，对周边 1~2 跳非盟友/非藩属势力产生即时警觉扣关系
        /// </summary>
        public int ExpansionShockMinArchs { get; set; } = 10;
        public int ExpansionShockCaptureBase { get; set; } = 40;
        public int ExpansionShockDestroyFactionBonus { get; set; } = 75;
        public float ExpansionShockTwoHopFactor { get; set; } = 0.50f;
        public float ExpansionShockTreatyReliefFactor { get; set; } = 0.25f;

        /// <summary>
        /// 弃嫌合纵（共同面对大霸主时，周边诸侯每月自动化解前嫌回暖关系，并倾向互相停战一致对外）
        /// </summary>
        public bool CoalitionThawEnabled { get; set; } = true;
        public double CoalitionThawPowerRatio { get; set; } = 2.0;
        public int CoalitionThawBaseMonthlyGain { get; set; } = 14;
        public float CoalitionThawNegDecayRate { get; set; } = 0.08f;
        public int CoalitionThawCapRelation { get; set; } = 140;
        public int CoalitionAutoTruceChance { get; set; } = 32;

        /// <summary>
        /// 中小势力响应或发起传檄声讨霸主/玩家所需的最低单城资金门槛，以及包围网成立时参与方彼此好感加成
        /// </summary>
        public int SmallEncircleMinFund { get; set; } = 35000;
        public int EncirclePlayerMinFund { get; set; } = 45000;
        public int HegemonEncircleMinFactions { get; set; } = 3;
        public int EncircleCoalitionRelationBoost { get; set; } = 60;
        public int EncircleCoalitionTruceDays { get; set; } = 240;
    }

    /// <summary>
    /// 大势力内部反叛体系配置：体量越大、官爵越高风险越高；按亲密人物、家族血缘、野心、义理、相性与实权官职驱动多城/后方/前方领兵反叛
    /// </summary>
    public class RebellionConfig
    {
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// 触发大势力深度内部反叛的最小城池数（跨两州成 14 城以上大势力才逐步出现内患，创业前中期保持平稳）
        /// </summary>
        public int MinFactionArchs { get; set; } = 14;

        /// <summary>
        /// 单一势力两次大反叛之间的整肃冷却月数（AI 32 月 / 玩家 42 月，杜绝频繁平叛破坏爽感）
        /// </summary>
        public int AIFactionCooldownMonths { get; set; } = 32;
        public int PlayerFactionCooldownMonths { get; set; } = 42;

        /// <summary>
        /// 玩家势力高危风声预警缓冲月数（启用区域模糊密报，不再精准点名剧透操作手册）
        /// </summary>
        public int PlayerWarningGraceMonths { get; set; } = 2;
        public bool UseFuzzyRegionalWarning { get; set; } = true;

        /// <summary>
        /// 灭国收编/新投效武将消化期（年）：刚入仕前几年若直接握有前线重权或旧部扎堆，反叛/献城风险明显提高
        /// </summary>
        public int NewRecruitDigestionYears { get; set; } = 3;
        public float NewRecruitBaseRiskScore { get; set; } = 18f;
        public float NewRecruitFrontlineBonus { get; set; } = 12f;
        public float OldBondClusterBonusPerPerson { get; set; } = 6f;

        /// <summary>
        /// 城池献城倒戈给临近势力（CityDefection）：接壤敌国存在旧主/亲近人物时，可据边城直接献城投敌
        /// </summary>
        public bool CityDefectionEnabled { get; set; } = true;
        public float CrossBorderBondScore { get; set; } = 24f;
        public int MaxCityDefectionCities { get; set; } = 2;

        /// <summary>
        /// 外部多线敌对/反霸压力对内部暗流的传导加分上限（外有合纵、内有暗流）
        /// </summary>
        public float ExternalCoalitionPressurePerEnemy { get; set; } = 3.5f;
        public float ExternalCoalitionPressureMax { get; set; } = 14f;

        /// <summary>
        /// 高危异心人物（新降/宿仇/高野心/跨国勾连）对临时赏赐忠诚（TempLoyaltyChange）的免疫折算比例（0.20 = 赏赐仅抵消 20%）
        /// </summary>
        public float TempLoyaltyResistanceForHighRisk { get; set; } = 0.20f;

        /// <summary>
        /// 极高危隐秘里应外合（如新降即守亲友接壤前线城或高智权谋家）允许跳过密报直接发动突发倒戈/叛乱
        /// </summary>
        public bool SurprisePlotEnabled { get; set; } = true;
        public float SurprisePlotMinDesireScore { get; set; } = 90f;
        public float SurprisePlotChanceMultiplier { get; set; } = 0.45f;

        /// <summary>
        /// 粗暴削藩逼反（狗急跳墙）：玩家未派亲信压阵、未拆散党羽就直接免职或调离高危实权武将时，有概率当场提前发难
        /// </summary>
        public bool ForcedMutinyOnAbruptRemoval { get; set; } = true;
        public int AbruptRemovalMutinyBaseChance { get; set; } = 28;
        public int AbruptRemovalMutinyMaxChance { get; set; } = 55;

        /// <summary>
        /// 首谋综合谋反倾向分（RebellionDesire）最低起事阈值（仅真正积怨/高野心低义理/剧烈志异的核心人物会起事）
        /// </summary>
        public float MinDesireScore { get; set; } = 58f;

        /// <summary>
        /// 玩家势力高危首谋触发密报预警的倾向分阈值
        /// </summary>
        public float PlayerWarningDesireScore { get; set; } = 64f;

        /// <summary>
        /// 每月基础检验系数（低频高戏剧性，避免频繁平叛）
        /// </summary>
        public float BaseMonthlyScale { get; set; } = 0.00050f;

        /// <summary>
        /// 单月单势力反叛概率上限（即便超大霸主也保持合理节奏，不致阻断统一大势）
        /// </summary>
        public float MaxMonthlyChancePerFaction { get; set; } = 0.042f;

        /// <summary>
        /// 玩家势力相对 AI 势力的概率系数（给予玩家更多可控空间）
        /// </summary>
        public float PlayerProbabilityMultiplier { get; set; } = 0.45f;

        /// <summary>
        /// 单次多城联动反叛最多带走原势力城池的比例与绝对上限
        /// </summary>
        public float MaxRebelCityShare { get; set; } = 0.30f;
        public int MaxRebelCitiesAbsolute { get; set; } = 4;

        /// <summary>
        /// 原势力反叛后至少保留多少座城（绝不因反叛直接灭国）
        /// </summary>
        public int MinRemainingCitiesForOldFaction { get; set; } = 2;

        /// <summary>
        /// 前方领兵反叛：部队最低兵力门槛（倒戈 / 反戈自立）
        /// </summary>
        public int MinFieldDefectTroopQty { get; set; } = 3000;
        public int MinFieldMutinyTroopQty { get; set; } = 4000;

        /// <summary>
        /// 前方领兵反叛最多连带周边/同军团几支响应部队
        /// </summary>
        public int MaxJoinedFieldTroops { get; set; } = 3;

        /// <summary>
        /// 势力城池规模系数阶梯（键：最小城池数，按从高到低匹配；仅跨州大帝国才显著升温）
        /// </summary>
        public List<ThresholdFactor> SizeFactors { get; set; } = new()
        {
            new ThresholdFactor { Threshold = 48, Factor = 1.60f },
            new ThresholdFactor { Threshold = 32, Factor = 1.15f },
            new ThresholdFactor { Threshold = 22, Factor = 0.70f },
            new ThresholdFactor { Threshold = 16, Factor = 0.30f }
        };

        /// <summary>
        /// 君主官爵等级系数阶梯（对应 OfficialTitleKinds.json 的 Id：11=大司马, 12=大将军, 13=王, 14=皇帝）
        /// </summary>
        public List<ThresholdFactor> OfficialRankFactors { get; set; } = new()
        {
            new ThresholdFactor { Threshold = 14, Factor = 2.25f },
            new ThresholdFactor { Threshold = 13, Factor = 1.95f },
            new ThresholdFactor { Threshold = 12, Factor = 1.65f },
            new ThresholdFactor { Threshold = 11, Factor = 1.45f },
            new ThresholdFactor { Threshold = 9, Factor = 1.20f },
            new ThresholdFactor { Threshold = 7, Factor = 1.00f },
            new ThresholdFactor { Threshold = 0, Factor = 0.75f }
        };

        /// <summary>
        /// 关系/血缘党羽响应基础概率（百分比 0~100）
        /// </summary>
        public int CloseStrainJoinChance { get; set; } = 92;
        public int SameStrainJoinChance { get; set; } = 78;
        public int VeryCloseJoinChance { get; set; } = 86;
        public int CloseFriendJoinChance { get; set; } = 68;
        public int SameCityDissidentJoinChance { get; set; } = 48;

        public float GetSizeFactor(int archCount)
        {
            float result = 0f;
            int bestThreshold = -1;
            if (SizeFactors != null)
            {
                foreach (var item in SizeFactors)
                {
                    if (archCount >= item.Threshold && item.Threshold > bestThreshold)
                    {
                        bestThreshold = item.Threshold;
                        result = item.Factor;
                    }
                }
            }
            return result;
        }

        public float GetOfficialRankFactor(int officialRank)
        {
            float result = 0.75f;
            int bestThreshold = -1;
            if (OfficialRankFactors != null)
            {
                foreach (var item in OfficialRankFactors)
                {
                    if (officialRank >= item.Threshold && item.Threshold > bestThreshold)
                    {
                        bestThreshold = item.Threshold;
                        result = item.Factor;
                    }
                }
            }
            return result;
        }
    }

    public class ThresholdFactor
    {
        public int Threshold { get; set; }
        public float Factor { get; set; }
    }

    /// <summary>
    /// AI 设施建序/权重、财政止血与内政、后方满编练兵与高阶兵、战区聚焦与名将换防总配置（存放于 FactionBalance.json 的 AIStrategy 节点）
    /// </summary>
    public class AIStrategyConfig
    {
        public FacilityAIConfig Facility { get; set; } = new();
        public MilitaryAIConfig Military { get; set; } = new();
        public EconomyAIConfig Economy { get; set; } = new();
        public TheaterAIConfig Theater { get; set; } = new();
    }

    /// <summary>
    /// AI 设施建设阶段、大型设施统筹门禁、角色权重与影响分类配置（完全数据驱动，不写死具体设施 KindId）
    /// </summary>
    public class FacilityAIConfig
    {
        /// <summary>造价达到该阈值即视为大型/昂贵设施</summary>
        public int MajorFacilityFundThreshold { get; set; } = 50000;

        /// <summary>势力唯一（FactionLimit == 1）设施造价达到该阈值即视为大型奇观设施</summary>
        public int MajorUniqueFacilityFundThreshold { get; set; } = 40000;

        /// <summary>基础根基设施（如 0 占位的 1 级治所）最高造价判定上限</summary>
        public int RootExtensionMaxFundCost { get; set; } = 9000;

        /// <summary>前线危急允许在第一阶段插队的 1 级应急军防设施造价上限</summary>
        public int EmergencyDefenseMaxFundCost { get; set; } = 20000;

        /// <summary>AbundantFund 为非大型规划设施预留的最高资金上限（保护城池攒钱升二级市集/农田/军营）</summary>
        public int NonMajorPlanFundReserveCap { get; set; } = 30000;

        /// <summary>第一/二阶段非大型设施允许跨月规划攒钱的最大预计等待月数</summary>
        public int MaxPlanWaitMonthsEconMil { get; set; } = 4;

        /// <summary>第三阶段非大型设施允许跨月规划攒钱的最大预计等待月数</summary>
        public int MaxPlanWaitMonthsAdvanced { get; set; } = 3;

        /// <summary>建造大型设施后，本城至少还需保留的额外现金缓冲底线</summary>
        public int MajorCityMinExtraBuffer { get; set; } = 15000;

        /// <summary>大型设施势力总资金门槛 = 造价 × 倍率 + 城池数 × 每城底金</summary>
        public float MajorFactionCostMultiplier { get; set; } = 2.0f;
        public int MajorFactionPerCityReserve { get; set; } = 4000;

        /// <summary>允许建造大型设施时，全势力守备薄弱活跃前线的最大容忍占比（0.25 表示超过 1/4 前线空虚则全势力禁建大型设施）</summary>
        public float MajorMaxUnderGarrisonedFrontShare { get; set; } = 0.25f;

        /// <summary>人口上限增筑（如城池增筑）要求当前人口至少达到上限的该比例</summary>
        public float PopulationExpansionMinFillRatio { get; set; } = 0.85f;

        /// <summary>经济基础设施升级（如草市→市集 Lv2、农田→良田 Lv2、渔港→商港）的评分倍率加成</summary>
        public float EconomicUpgradePriorityBoost { get; set; } = 1.50f;

        /// <summary>基础经济五件套（仓曹/金曹/工曹/农田系/市集系）的通用权重加成</summary>
        public float CoreEconBundleBoost { get; set; } = 1.38f;

        /// <summary>资金盈余时，修复耐久/兴建提速/设施保护类设施（如郡司空）的权重加成</summary>
        public float SurplusDurabilityRepairBoost { get; set; } = 1.45f;

        /// <summary>资金盈余时，核心城池或活跃前线建设零/低维护城墙防壁（如土城/砖城）的权重加成</summary>
        public float CoreCityWallSurplusBoost { get; set; } = 1.55f;

        /// <summary>后方城池对非经济、非募兵、非城防/耐久类的低性价比维护费设施（如酒馆/郡狱/鼓楼）的权重压制</summary>
        public float RearLowValueFacilityPenalty { get; set; } = 0.45f;

        /// <summary>普通安全后方非募兵枢纽城池在完成经济五件套前，无需强行建设军事设施即可升级非大型治所（如郡府）与耐久修缮</summary>
        public bool RearPureEconSkipMilGate { get; set; } = true;

        /// <summary>进入第二阶段且核心军事尚未建成时，核心军事设施的评分倍率加成</summary>
        public float CoreMilitaryAnchorStage2Boost { get; set; } = 1.45f;

        /// <summary>按城池定位区分的设施权重倍率</summary>
        public float ActiveFrontCombatBuffMult { get; set; } = 1.35f;
        public float ActiveFrontDefenseMult { get; set; } = 1.30f;
        public float ActiveFrontRecruitMult { get; set; } = 1.15f;
        public float RecruitHubRecruitMult { get; set; } = 1.35f;
        public float RecruitHubEconMult { get; set; } = 1.25f;
        public float SafeRearEconMult { get; set; } = 1.30f;
        public float SafeRearLv2DevEconMult { get; set; } = 1.40f;
        public float SafeRearRecruitMult { get; set; } = 1.10f;
        public float SafeRearDefensePenaltyMult { get; set; } = 0.65f;
        public float DefaultEconMult { get; set; } = 1.15f;
        public float DefaultLv2DevEconMult { get; set; } = 1.25f;
        public float DefaultMilitaryMult { get; set; } = 1.15f;
        public float AgriSpecialtyMult { get; set; } = 1.25f;
        public float CommerceSpecialtyMult { get; set; } = 1.25f;
        public float MilitarySpecialtyMult { get; set; } = 1.20f;
        public float RoleMultiplierMin { get; set; } = 0.65f;
        public float RoleMultiplierMax { get; set; } = 1.85f;

        /// <summary>影响类型 ID 分类表（驱动设施阶段与定位判断，MOD 可自由增删，无需改代码）</summary>
        public List<int> CoreEconOfficeInfluenceIds { get; set; } = new() { 3200, 3210, 3220 };
        public List<int> DurabilityRepairInfluenceIds { get; set; } = new() { 3250, 3140, 6440 };
        public List<int> CityWallInfluenceIds { get; set; } = new() { 3080, 1003, 6470 };
        public List<int> EconomySupportInfluenceIds { get; set; } = new() { 3400, 3220 };
        public List<int> CoreMilitaryInfluenceIds { get; set; } = new() { 3100, 3110, 1200, 3080 };
        public List<int> EmergencyDefenseInfluenceIds { get; set; } = new() { 3100, 3080, 3250 };
        public List<int> MilitaryDefenseInfluenceIds { get; set; } = new()
        {
            1003, 1100, 1120, 1200, 1300, 3050, 3060, 3080, 3100, 3110, 3120, 3130, 3140, 3250
        };
        public List<int> PopulationExpansionInfluenceIds { get; set; } = new() { 1050 };
        public List<int> EconOrGrowthInfluenceIds { get; set; } = new()
        {
            1000, 1001, 1002, 1004, 1005, 1020, 1050, 3040, 3220, 3230, 3240, 3260, 3310, 3400, 6400, 6440, 6600, 6610, 6620, 6630
        };
        public List<int> RecruitOrTrainInfluenceIds { get; set; } = new()
        {
            1100, 1120, 3100, 3110, 3120, 3270, 6460, 6480, 6490, 6495
        };
        public List<int> FrontlineCombatBuffInfluenceIds { get; set; } = new() { 1200, 1300 };
        public List<int> FrontlineDefenseInfluenceIds { get; set; } = new()
        {
            1003, 3050, 3060, 3080, 3130, 3140, 3250, 6410, 6470
        };

        /// <summary>可选：按 FacilityKindId 覆写建设阶段（0=Root, 1=Economy, 2=MilitaryDefense, 3=Advanced, 4=Major）</summary>
        public Dictionary<int, int> KindStageOverrides { get; set; } = new();

        /// <summary>可选：按 FacilityKindId 附加 AI 评分权重倍率（如提高市集/农田/军营权重）</summary>
        public Dictionary<int, float> KindWeightMultipliers { get; set; } = new();

        public static bool ContainsId(List<int> list, int id)
        {
            if (list == null) return false;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == id) return true;
            }
            return false;
        }
    }

    /// <summary>
    /// AI 后方满编练兵、高阶/精锐兵偏好、编队上限与季度预备兵役恢复配置
    /// </summary>
    public class MilitaryAIConfig
    {
        /// <summary>深后方和平城在非紧急调兵前，编队至少需补充到的满编比例（0.90 = 90%，尽量满编再上前线）</summary>
        public float SafeRearMinTransferFillRate { get; set; } = 0.90f;

        /// <summary>二线/普通非活跃前线城在非紧急调兵前的最低满编比例</summary>
        public float RearMinTransferFillRate { get; set; } = 0.80f;

        /// <summary>普通调兵时禁止抽调的残编最低比例（除非 Tier 0 城下救急或来源城已无法继续征兵）</summary>
        public float MinNormalTransferFillRate { get; set; } = 0.35f;

        /// <summary>面对主敌/玩家的重压前线兵力严重弱于对面时，后方/次要战区提前驰援的最低满编比例（仍优先挑满编高的整队）</summary>
        public float UrgentFrontlineMinTransferFillRate { get; set; } = 0.50f;

        /// <summary>AI 主动进攻敌城（非防守、非占空城）时，若本城还能继续补充，编队至少需达到的满编比例（避免 12% 残编出征送人头）</summary>
        public float OffensiveMinFillRate { get; set; } = 0.55f;

        /// <summary>判定为高阶兵 / 精锐兵的功勋（Merit）门槛</summary>
        public int HighTierMeritThreshold { get; set; } = 50;
        public int EliteMeritThreshold { get; set; } = 80;

        /// <summary>新建编队选择兵种时的 Merit 权重幂次（>1 显著抬高高阶/精锐兵入选概率）</summary>
        public float MilitaryMeritWeightExponent { get; set; } = 1.75f;

        /// <summary>同池存在可选高阶/精锐兵时，对低阶基础兵种（Merit &lt; HighTier）的权重压制系数</summary>
        public float BasicUnitWeightPenaltyWhenHighTierAvail { get; set; } = 0.22f;

        /// <summary>安全后方/募兵城已解锁高阶/精锐兵但暂差少量资金时，愿意等待攒钱的最多月数（避免抢建白板低阶兵）</summary>
        public float WaitForHighTierMaxMonths { get; set; } = 2.0f;

        /// <summary>全势力战斗编队推荐上限 = 有效武将数 × 该系数（避免摊大饼造出 60 支残编小队）</summary>
        public float MaxFactionSquadsPerOfficer { get; set; } = 0.72f;

        /// <summary>已有编队平均满编率低于该阈值时，禁止再新开低阶基础编队（先补满老队）</summary>
        public float RestrictBasicMinAvgFillRate { get; set; } = 0.80f;

        /// <summary>季度预备兵役自然恢复：常规城基础目标比例、安全后方额外预备比例、总上限、每季缺口恢复比例</summary>
        public float SeasonalMilPopBaseRatio { get; set; } = 0.15f;
        public float SafeRearBonusMilPopRatio { get; set; } = 0.05f;
        public float SeasonalMilPopMaxRatio { get; set; } = 0.45f;
        public float SeasonalMilPopRecoveryRate { get; set; } = 0.12f;
    }

    /// <summary>
    /// AI 财政止血（卖粮节制、赎俘限额）与后方内政分工权重配置
    /// </summary>
    public class EconomyAIConfig
    {
        /// <summary>资金跌破 EnoughFund × 该比例时才触发紧急卖粮，避免轻度资金波动就按 230:1 贱卖数百万粮草</summary>
        public float EmergencyFoodSaleTriggerRatio { get; set; } = 0.50f;

        /// <summary>资金极度紧张时，紧急卖粮仅补足到 EnoughFund × 该倍率，且单次最多卖掉超额粮草的指定比例</summary>
        public float EmergencyFoodSaleFundBufferRatio { get; set; } = 1.05f;
        public float EmergencyFoodSaleMaxSurplusShare { get; set; } = 0.15f;

        /// <summary>冬春粮贵卖粮时，单次最多出售超额余粮的该比例，且不超过补足 AbundantFund 所需资金</summary>
        public float LeanSeasonFoodSaleMaxShare { get; set; } = 0.10f;

        /// <summary>AI 单城情报月维持费上限占该城月资金收入的比例（严格控费，效仿玩家避免无效情报黑洞）</summary>
        public float MaxInfoMonthlyFundShare { get; set; } = 0.05f;

        /// <summary>AI 全势力允许同时维持的最大情报网数量（非富裕势力强制为 0，富裕势力上限由本项控制）</summary>
        public int MaxFactionAIInformations { get; set; } = 1;

        /// <summary>允许 AI 主动维持/新建情报网的最低势力总资金门槛</summary>
        public int InfoRichFactionMinFund { get; set; } = 250000;

        /// <summary>即使单城当前现金高于 AbundantFund，若情报月费超限或势力超出上限仍主动裁撤止血</summary>
        public bool PruneInfoEvenIfAbundant { get; set; } = true;

        /// <summary>AI 发起流言/离间/越狱等外部计谋消耗资金时，至少需在 EnoughFund 之外预留的额外现金缓冲</summary>
        public int TacticsMinSurplusBuffer { get; set; } = 5000;

        /// <summary>赎回非君主俘虏时，单城必须保留 EnoughFund 底线，且单次赎金不超过盈余现金的该比例</summary>
        public bool RansomKeepEnoughFund { get; set; } = true;
        public float RansomMaxShareOfSurplus { get; set; } = 0.50f;

        /// <summary>非富裕势力（总资金低于门槛）拒绝高价赎回低价值俘虏（功勋低于阈值且非高属性名将）</summary>
        public int RansomRichFactionFund { get; set; } = 250000;
        public int RansomMinOfficerAbility { get; set; } = 75;

        /// <summary>AI 内政分工参数：和平后方优先冲农/商/技，压低过剩民心/耐久抢占</summary>
        public float RearEconomyUrgencyBoost { get; set; } = 1.30f;
        public float RearTechUrgencyBoost { get; set; } = 1.35f;
        public double FacilityTechBlockerUrgencyBonus { get; set; } = 26.0;
        public float RearNonUrgentMoraleEnduranceScale { get; set; } = 0.60f;
        public int RearSafeMoraleTarget { get; set; } = 220;
    }

    /// <summary>
    /// AI 战区分层、主敌/玩家前线兵将聚焦、跨战区名将换防与侧翼停战配置（全走配置数据，不写死）
    /// </summary>
    public class TheaterAIConfig
    {
        /// <summary>次要战区判定：相邻敌国既非主敌、非玩家，且城池数 ≤ 该值且战力 &lt; 己方该比例，即视为次要/弱邻战区</summary>
        public int SecondaryTheaterMaxEnemyArchs { get; set; } = 6;
        public float SecondaryTheaterMaxEnemyPowerRatio { get; set; } = 0.45f;

        /// <summary>次要战区收敛囤兵系数（相对正常前线 minTroop / goodTroop 的缩放比例，把主力腾给主敌/玩家战区）</summary>
        public float SecondaryTheaterMinTroopScale { get; set; } = 0.65f;
        public float SecondaryTheaterGoodTroopScale { get; set; } = 0.55f;

        /// <summary>主敌/玩家前线目标兵力加成（规模值）</summary>
        public int MajorFrontPlayerBonusScale { get; set; } = 60;
        public int MajorFrontMainEnemyBonusScale { get; set; } = 55;

        /// <summary>允许主敌/玩家重战区直接向次要战区借调超出 minTroop 的部队（打破平等 Tier 1 锁死）</summary>
        public bool AllowMajorFrontBorrowFromSecondary { get; set; } = true;

        /// <summary>主敌/玩家重战区当前兵力低于对面最大敌城兵力的该比例时，视为重压缺兵，触发提前驰援与侧翼节流</summary>
        public float MajorFrontUrgentEnemyRatio { get; set; } = 0.55f;

        /// <summary>直面主敌/玩家的前线城池自身兵力低于对面敌城该比例时，禁止向非主敌的无关小城分兵出征</summary>
        public float BlockMajorFrontDiversionRatio { get; set; } = 0.75f;

        /// <summary>当超过该比例的主敌/玩家前线城处于重压缺兵状态时，节流次要战区对无关弱邻的主动出征，集中兵力与名将</summary>
        public float SecondaryThrottlePressuredFrontShare { get; set; } = 0.35f;

        /// <summary>跨战区名将换防参数：允许将滞留在后方或次要战区的一线名将换到主敌/玩家重战区</summary>
        public int MaxStarSwapsPerTick { get; set; } = 5;
        public int MaxOfficerSwapsPerTick { get; set; } = 2;
        public int StarGeneralMinFightingForce { get; set; } = 36000;
        public int StarGeneralMinCommand { get; set; } = 78;
        public int StarGeneralMinStrength { get; set; } = 80;
        public int StarSwapMinFightingForceGap { get; set; } = 14000;
        public int StarSwapMinStatGap { get; set; } = 12;
        public int SecondaryOfficerSwapMinTenureDays { get; set; } = 60;
        public bool ProtectMajorFrontlineStars { get; set; } = true;

        /// <summary>大势力多线敌对且面临同级强敌/玩家主敌时，主动与次要邻国停战/媾和以腾出安全后方</summary>
        public bool FlankPeaceEnabled { get; set; } = true;
        public int FlankPeaceMinFactionArchs { get; set; } = 8;
        public int FlankPeaceMinHostileNeighbors { get; set; } = 4;
        public int FlankPeaceMaxTargetArchs { get; set; } = 6;
        public int FlankPeaceMinRelation { get; set; } = -600;
        public int FlankPeaceTruceDays { get; set; } = 270;
        public int FlankPeaceChance { get; set; } = 40;
    }
}
