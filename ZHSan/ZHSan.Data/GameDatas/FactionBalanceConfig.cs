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

        public static FactionBalanceConfig CreateDefault()
        {
            return new FactionBalanceConfig
            {
                Version = 1,
                ScaleBrake = new ScaleBrakeConfig(),
                Diplomacy = new SmallFactionDiplomacyConfig(),
                Rebellion = new RebellionConfig()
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
        public int VassalProposalMaxArchs { get; set; } = 3;

        /// <summary>
        /// 邻近强敌战力达到己方多少倍时，小势力会主动请降称臣保命
        /// </summary>
        public double VassalPowerRatioThreshold { get; set; } = 3.0;

        /// <summary>
        /// 宗主大势力主动向弱小邻国劝降收藩的最小城池数
        /// </summary>
        public int OverlordDemandVassalMinArchs { get; set; } = 8;

        /// <summary>
        /// 共同霸权威胁判定：只要目标势力战力 >= 己方该倍数，且双方均在 2 跳范围内，即视为共同威胁
        /// </summary>
        public double CommonThreatPowerRatio { get; set; } = 2.6;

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
        public int HegemonThreatFloorRelation { get; set; } = -80;

        /// <summary>
        /// 中小势力响应或发起传檄声讨霸主所需的最低单城资金门槛
        /// </summary>
        public int SmallEncircleMinFund { get; set; } = 35000;

        /// <summary>
        /// 针对霸主发起包围讨伐所需的最低参与势力数
        /// </summary>
        public int HegemonEncircleMinFactions { get; set; } = 3;
    }

    /// <summary>
    /// 大势力内部反叛体系配置：体量越大、官爵越高风险越高；按亲密人物、家族血缘、野心、义理、相性与实权官职驱动多城/后方/前方领兵反叛
    /// </summary>
    public class RebellionConfig
    {
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// 触发大势力深度内部反叛的最小城池数（跨两州成 16 城以上大帝国才逐步出现内患，避免中盘霸主尚未成型就被打断）
        /// </summary>
        public int MinFactionArchs { get; set; } = 16;

        /// <summary>
        /// 单一势力两次大反叛之间的整肃冷却月数（AI 3 年 / 玩家 4 年，杜绝频繁平叛）
        /// </summary>
        public int AIFactionCooldownMonths { get; set; } = 36;
        public int PlayerFactionCooldownMonths { get; set; } = 48;

        /// <summary>
        /// 玩家势力高危人物正式反叛前必须先给几个月的密报预警缓冲
        /// </summary>
        public int PlayerWarningGraceMonths { get; set; } = 3;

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
}
