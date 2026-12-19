
using System;
using System.Collections.Generic;
using System.Linq;
using GameDatas;
using GameEnums;
using GameGlobal;
using GameManager;
using GameObjects.Conditions;
using GameObjects.FactionDetail;
using GameObjects.Influences;

namespace GameObjects.ArchitectureDetail;

public enum FacilityBuildStage
{
    Root = 0,
    Economy = 1,
    MilitaryDefense = 2,
    Advanced = 3,
    Major = 4
}

public class FacilityKindLevel : GameObject
{
    public int Id { get; set; }

    /// <summary>
    /// 设施种类Id
    /// </summary>
    public int KindId { get; set; }

    /// <summary>
    /// 等级
    /// </summary>
    public int Level { get; set; } = 1;

    /// <summary>
    /// 占用位置
    /// </summary>
    public int PositionOccupied { get; set; }

    /// <summary>
    /// 新建所需技术
    /// </summary>
    public int TechnologyNeeded { get; set; }

    /// <summary>
    /// 新建所需技巧
    /// </summary>
    public int PointCost { get; set; }

    /// <summary>
    /// 新建所需资金
    /// </summary>
    public int FundCost { get; set; }

    /// <summary>
    /// 维持费用（完全由 CommonData 的 FacilityKindLevels.json 配置驱动）
    /// </summary>
    public int MaintenanceCost { get; set; }

    /// <summary>
    /// 建造所需时间
    /// </summary>
    public int Days { get; set; }

    /// <summary>
    /// 耐久度
    /// </summary>
    public int Endurance { get; set; }

    /// <summary>
    /// 影响
    /// </summary>
    public string InfluencesString { get; set; }

    /// <summary>
    /// 兴建条件
    /// </summary>
    public string ConditionTableString { get; set; }

    /// <summary>
    /// 可容纳妃子数
    /// </summary>
    public int ConcubineCapacity { get; set; }

    private readonly string levelName;

    public FacilityKindLevel(FacilityKindLevelConfig config)
    {
        Id = config.Id;
        ID = config.Id;
        KindId = config.KindId;
        Level = config.Level;
        levelName = config.Name;
        PositionOccupied = config.PositionOccupied;
        TechnologyNeeded = config.TechnologyNeeded;
        PointCost = config.PointCost;
        FundCost = config.FundCost;
        MaintenanceCost = config.MaintenanceCost;
        Days = config.Days;
        Endurance = config.Endurance;
        InfluencesString = config.InfluencesString;
        ConditionTableString = config.ConditionTableString;
        ConcubineCapacity = config.ConcubineCapacity;
    }

    public new string Name => !string.IsNullOrEmpty(levelName) ? levelName : facilityKind?.Name ?? "";

    public string KindName => facilityKind?.Name ?? "";

    public bool HasCustomName => !string.IsNullOrEmpty(levelName) && levelName != facilityKind?.Name;

    public bool IsUpgrade => Level > 1;

    public float AILevel => facilityKind.AILevel;

    public int ArchitectureLimit => facilityKind.ArchitectureLimit;

    public int FactionLimit => facilityKind.FactionLimit;

    public bool IsDemolishable => facilityKind.IsDemolishable;

    public int DaysText => Days * Session.Parameters.DayInTurn;

    public string Description
    {
        get
        {
            var str = ConcubineCapacity > 0 ? $"•可以容纳{ConcubineCapacity}名美女" : "";

            str += string.Join("•", Influences.Select(x => x.Description));

            return str;
        }
    }

    public string ConditionString => StaticMethods.SaveNameToString(Conditions);

    public Dictionary<Condition, float> AIBuildConditionWeight => facilityKind.AIBuildConditionWeight;

    public List<Influence> Influences { get; set; } = new();

    public List<Condition> Conditions { get; set; } = new();

    private FacilityKind facilityKind => Session.Current.Scenario.GameCommonData.AllFacilityKinds.GetValueOrDefault(KindId);

    private double cachedSpaceFactor = -1.0;
    private int cachedSpacePos = -1;

    /// <summary>
    /// 获取AI值（统一 0~100 量纲后的综合评分）
    /// </summary>
    /// <param name="architecture"></param>
    /// <param name="forExisting">是否为评估已建设施的保留价值</param>
    /// <returns></returns>
    public float AiValue(Architecture architecture, bool forExisting = false)
    {
        int infCount = Influences.Count;
        if (infCount == 0)
        {
            return float.MinValue;
        }

        double maxScore = double.NegativeInfinity;
        double sumPositive = 0.0;
        for (int i = 0; i < infCount; i++)
        {
            double s = Influences[i].AIFacilityValue(architecture);
            if (s > maxScore) maxScore = s;
            if (s > 0) sumPositive += s;
        }

        // 若所有影响均 <= 0，保留负值信号供 AI 决定拆除
        if (maxScore <= 0)
        {
            return (float)maxScore;
        }

        // 多效果复合设施：主影响 + 其余正向影响 35% 叠加，避免复合设施被白板碾压
        var combined = maxScore + (sumPositive - maxScore) * 0.35;

        // 维护费负担惩罚（按月维持占去 AI 倍率后月预期收入比例扣分，经济供血类设施减半惩罚）
        if (MaintenanceCost > 0)
        {
            var maintRatio = (MaintenanceCost * 30.0) / System.Math.Max(1.0, architecture.ExpectedFundWithoutAIBonus);
            var maintPenalty = maintRatio * (IsEconomic ? 15.0 : 35.0);
            combined -= maintPenalty;
        }

        if (combined <= 0)
        {
            return (float)combined;
        }

        // 亚线性空间惩罚（Pos^0.7），兼顾紧凑效率又不至于把中大型功能设施直接抹零
        int pos = System.Math.Max(1, PositionOccupied);
        if (cachedSpacePos != pos)
        {
            cachedSpacePos = pos;
            cachedSpaceFactor = System.Math.Pow(pos, 0.7);
        }
        var kind = facilityKind;
        var aiWeight = kind.AILevel / 30.0;
        var value = combined * aiWeight / cachedSpaceFactor;

        // 可重复建造设施（如市集/农田）边际递减，防止单个城池无脑堆爆同一种设施
        if (kind.ArchitectureLimit > 1)
        {
            var existingCount = architecture.GetFacilityKindCount(KindId, includeBuilding: !forExisting);
            var effectiveCopies = forExisting ? System.Math.Max(0, existingCount - 1) : existingCount;
            if (effectiveCopies > 0)
            {
                value /= 1.0 + 0.65 * effectiveCopies;
            }
        }

        return (float)value;
    }

    /// <summary>
    /// 是否盈利
    /// </summary>
    public bool IsProfitable
    {
        get
        {
            int fundIncrease = 0;
            foreach (var influence in Influences)
            {
                var influenceKindId = influence.Kind.ID;

                if (influenceKindId == 3000)
                {
                    fundIncrease += influence.GetIntParam();
                }
                else if (influenceKindId == 3020 || influenceKindId == 3210)
                {
                    // 资金加成 & 商业值增长默认盈利
                    return true;
                }
            }

            // 资金增长扣除成本
            var isProfitable = fundIncrease - MaintenanceCost * 30 > 0;

            return isProfitable;
        }
    }

    /// <summary>
    /// 是否产粮/促农设施
    /// </summary>
    public bool IsFoodProducing
    {
        get
        {
            foreach (var influence in Influences)
            {
                var id = influence.Kind.ID;
                if (id == 3010 || id == 3030 || id == 3200)
                {
                    return true;
                }
            }
            return false;
        }
    }

    public bool HasInfluenceKind(int kindId)
    {
        for (int i = 0; i < Influences.Count; i++)
        {
            if (Influences[i]?.Kind != null && Influences[i].Kind.ID == kindId)
            {
                return true;
            }
        }
        return false;
    }

    public bool HasAnyInfluenceKind(List<int> kindIds)
    {
        if (kindIds == null || kindIds.Count == 0) return false;
        for (int i = 0; i < Influences.Count; i++)
        {
            var kind = Influences[i]?.Kind;
            if (kind != null && FacilityAIConfig.ContainsId(kindIds, kind.ID))
            {
                return true;
            }
        }
        return false;
    }

    public FacilityType FacilityType => facilityKind?.Type ?? FacilityType.General;

    /// <summary>
    /// 是否属于基础经济/供血设施（商税盈利或产粮）
    /// </summary>
    public bool IsEconomic => IsProfitable || IsFoodProducing;

    /// <summary>
    /// 是否属于核心经济五件套（仓曹/金曹/工曹/农田系/市集系等，由 IsEconomic + CoreEconOfficeInfluenceIds 驱动）
    /// </summary>
    public bool IsCoreEconBundle =>
        !IsMajorFacility && (IsEconomic || HasAnyInfluenceKind(FactionScaleHelper.FacilityAI.CoreEconOfficeInfluenceIds));

    /// <summary>
    /// 是否为修复耐久/设施保护/兴建提速类设施（如郡司空/督造署，由 DurabilityRepairInfluenceIds 驱动）
    /// </summary>
    public bool IsDurabilityRepairFacility =>
        !IsMajorFacility && HasAnyInfluenceKind(FactionScaleHelper.FacilityAI.DurabilityRepairInfluenceIds);

    /// <summary>
    /// 是否为城防城墙类设施（如土城/砖城/坚城/关城壁垒，由 CityWallInfluenceIds 驱动）
    /// </summary>
    public bool IsCityWallFacility =>
        HasAnyInfluenceKind(FactionScaleHelper.FacilityAI.CityWallInfluenceIds);

    /// <summary>
    /// 是否为非大型的常规行政增筑（如治所→郡府：0 占位、非大型且非人口增筑）
    /// </summary>
    public bool IsNonMajorAdminExtension =>
        IsExtension && !IsMajorFacility && !IsPopulationExpansion;

    /// <summary>
    /// 是否为人口增筑类设施（数据驱动：0 占位且具备配置中人口上限增筑影响）
    /// </summary>
    public bool IsPopulationExpansion =>
        PositionOccupied == 0 && HasAnyInfluenceKind(FactionScaleHelper.FacilityAI.PopulationExpansionInfluenceIds);

    /// <summary>
    /// 是否为基础根基设施（数据驱动：0 占位、1 级、非人口增筑且造价不超过根基上限，如治所 Lv1）
    /// </summary>
    public bool IsBasicOffice =>
        PositionOccupied == 0
        && Level == 1
        && !IsPopulationExpansion
        && FundCost <= FactionScaleHelper.FacilityAI.RootExtensionMaxFundCost;

    /// <summary>
    /// 是否为大型/高成本/奇观设施（阈值走 FactionBalance.json 的 AIStrategy.Facility 配置）
    /// </summary>
    public bool IsMajorFacility
    {
        get
        {
            var cfg = FactionScaleHelper.FacilityAI;
            return FundCost >= cfg.MajorFacilityFundThreshold
                || (FactionLimit == 1 && FundCost >= cfg.MajorUniqueFacilityFundThreshold);
        }
    }

    /// <summary>
    /// 是否为核心练兵/城防骨干设施（由配置表 CoreMilitaryInfluenceIds 驱动）
    /// </summary>
    public bool IsCoreMilitaryAnchor =>
        !IsMajorFacility && HasAnyInfluenceKind(FactionScaleHelper.FacilityAI.CoreMilitaryInfluenceIds);

    /// <summary>
    /// 前线危急时允许在第一阶段应急插队的 1 级军防设施（由配置表 EmergencyDefenseInfluenceIds 与造价上限驱动）
    /// </summary>
    public bool IsEmergencyDefenseOrBarracks
    {
        get
        {
            var cfg = FactionScaleHelper.FacilityAI;
            return Level == 1
                && !IsMajorFacility
                && FundCost <= cfg.EmergencyDefenseMaxFundCost
                && HasAnyInfluenceKind(cfg.EmergencyDefenseInfluenceIds);
        }
    }

    /// <summary>
    /// 是否属于军事/城防/军工/伤兵恢复类设施（由 FacilityType.Military 与配置表 MilitaryDefenseInfluenceIds 驱动）
    /// </summary>
    public bool IsMilitaryOrDefense
    {
        get
        {
            var cfg = FactionScaleHelper.FacilityAI;
            if (!IsMajorFacility && FacilityType == FacilityType.Military)
            {
                return true;
            }
            return HasAnyInfluenceKind(cfg.MilitaryDefenseInfluenceIds);
        }
    }

    /// <summary>
    /// 配置表中按 FacilityKindId 附加的自定义权重倍率（未配置时返回 1.0）
    /// </summary>
    public float ConfiguredWeightMultiplier
    {
        get
        {
            var map = FactionScaleHelper.FacilityAI.KindWeightMultipliers;
            if (map != null && map.TryGetValue(KindId, out float mult) && mult > 0f)
            {
                return mult;
            }
            return 1f;
        }
    }

    /// <summary>
    /// AI 设施建设阶段：0=治所根基 -> 1=钱粮经济 -> 2=出兵城防 -> 3=进阶功能 -> 4=大型奇观（支持配置覆写）
    /// </summary>
    public FacilityBuildStage AIBuildStage
    {
        get
        {
            var cfg = FactionScaleHelper.FacilityAI;
            if (cfg.KindStageOverrides != null && cfg.KindStageOverrides.TryGetValue(KindId, out int overrideStage))
            {
                return (FacilityBuildStage)Math.Clamp(overrideStage, 0, (int)FacilityBuildStage.Major);
            }
            if (IsBasicOffice) return FacilityBuildStage.Root;
            if (IsMajorFacility) return FacilityBuildStage.Major;
            if (IsEconomic || HasAnyInfluenceKind(cfg.EconomySupportInfluenceIds)) return FacilityBuildStage.Economy;
            if (IsMilitaryOrDefense) return FacilityBuildStage.MilitaryDefense;
            return FacilityBuildStage.Advanced;
        }
    }

    /// <summary>
    /// 是否可增筑
    /// </summary>
    public bool IsExtension
    {
        get
        {
            // 增筑 & 治所占用位置为0
            if (PositionOccupied > 0) return false;

            // 治所（治所→郡府→州府）是绝大多数城池设施的前置根基，优先由 AIExtension 建/升
            if (KindId == 0) return true;

            // 农业、商业、技术、耐久、设施空间、人口上限
            for (int i = 0; i < Influences.Count; i++)
            {
                switch (Influences[i].Kind.ID)
                {
                    case 1000:
                    case 1001:
                    case 1002:
                    case 1003:
                    case 1020:
                    case 1050:
                        return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// 可建造/可升级
    /// </summary>
    /// <param name="architecture">建筑</param>
    /// <param name="isUpgrade">是否为原地升级现有设施</param>
    /// <returns></returns>
    public bool CanBuild(Architecture architecture, bool isUpgrade = false)
    {
        // 9999表示无上限
        var noLimit = 9999;

        // 建筑总空间不足
        if (PositionOccupied > 0 && architecture.FacilityPositionCount == 0)
            return false;

        // 设施人口相关不匹配
        if (facilityKind.PopulationRelated && !architecture.Kind.HasPopulation)
            return false;

        // 建筑技术不足
        if (TechnologyNeeded > architecture.Technology)
            return false;

        if (!Condition.CheckConditionList(Conditions, architecture))
            return false;

        if (isUpgrade)
        {
            // 原地升级必须存在对应的前一级设施
            if (Level <= 1 || architecture.FindUpgradeSourceFacility(this) == null)
                return false;
        }
        else
        {
            // 已达建筑上限（完全遵循 CommonData 配置）
            if (facilityKind.ArchitectureLimit < noLimit && facilityKind.ArchitectureLimit <= architecture.GetFacilityKindCount(KindId))
                return false;
        }

        var faction = architecture.BelongedFaction;

        // 势力技巧不足
        var pointCost = architecture.GetFacilityPointCost(this);
        var factionPoint = faction != null ? faction.TechniquePoint + faction.TechniquePointForFacility + faction.TechniquePointForTechnique : 0;
        if (pointCost > factionPoint)
            return false;

        if (!isUpgrade)
        {
            // 已达势力上限
            var factionLimit = faction?.GetFacilityKindCount(KindId) ?? 0;
            if (facilityKind.FactionLimit < noLimit && facilityKind.FactionLimit <= factionLimit)
                return false;
        }

        return true;
    }

    /// <summary>
    /// 是否可由已有设施升级到当前等级（不含资金、剩余空间差值与在建互斥检查）
    /// </summary>
    public bool CanUpgrade(Architecture architecture, Facility currentFacility)
    {
        if (architecture == null || currentFacility == null || currentFacility.KindID != KindId || Level <= currentFacility.Level)
            return false;

        // 建筑总空间不足
        if (PositionOccupied > 0 && architecture.FacilityPositionCount == 0)
            return false;

        // 设施人口相关不匹配
        if (facilityKind.PopulationRelated && !architecture.Kind.HasPopulation)
            return false;

        // 建筑技术不足
        if (TechnologyNeeded > architecture.Technology)
            return false;

        if (!Condition.CheckConditionList(Conditions, architecture))
            return false;

        var faction = architecture.BelongedFaction;

        // 势力技巧不足
        var pointCost = architecture.GetFacilityPointCost(this);
        var factionPoint = faction != null ? faction.TechniquePoint + faction.TechniquePointForFacility + faction.TechniquePointForTechnique : 0;
        if (pointCost > factionPoint)
            return false;

        return true;
    }
}