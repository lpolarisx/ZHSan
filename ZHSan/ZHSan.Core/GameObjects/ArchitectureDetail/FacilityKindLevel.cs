
using System.Collections.Generic;
using System.Linq;
using GameDatas;
using GameGlobal;
using GameManager;
using GameObjects.Conditions;
using GameObjects.Influences;

namespace GameObjects.ArchitectureDetail;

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

    /// <summary>
    /// 是否属于基础经济/供血设施（商税盈利或产粮）
    /// </summary>
    public bool IsEconomic => IsProfitable || IsFoodProducing;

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