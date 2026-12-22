using System;
using System.Collections.Generic;
using System.Linq;
using GameDatas;
using GameEnums;
using GameManager;
using Microsoft.Xna.Framework;

namespace GameObjects.TroopDetail
{
    public enum EngineerBlueprintCategory
    {
        SiegeEngine = 0,
        FieldFortification = 1
    }

    public sealed class EngineerBlueprint
    {
        /// <summary>
        /// 轻装机动工兵营兵种 ID（紧邻冲车 30 / 井栏 31 / 投石车 32）
        /// </summary>
        public const int EngineerKindId = 33;

        /// <summary>
        /// 玩家出征默认随身军资（默认不自动扣城池资金，需由玩家手动设置）
        /// </summary>
        public const int DefaultCarryFund = 0;

        /// <summary>
        /// 工兵营携带军资上限
        /// </summary>
        public const int MaxCarryFund = 60000;

        /// <summary>
        /// 攻城器械允许构筑时距离最近敌城的最大格数（切比雪夫边距）
        /// </summary>
        public const int SiegeMaxEnemyArchDistance = 4;

        /// <summary>
        /// 已展开攻城器械远离最近敌城超过此格数时自动拆毁收装
        /// </summary>
        public const int SiegeAutoDismantleDistance = 6;

        /// <summary>
        /// 施工期防御倍率
        /// </summary>
        public const float ConstructingDefenceRate = 0.45f;

        /// <summary>
        /// 施工期火伤倍率
        /// </summary>
        public const float ConstructingFireDamageRate = 2.0f;

        /// <summary>
        /// 手动/自动拆毁收装退还铁构件折价比例
        /// </summary>
        public const float DismantleRefundRate = 0.20f;

        /// <summary>
        /// 施工中主动取消退还军资比例
        /// </summary>
        public const float CancelRefundRate = 0.50f;

        /// <summary>
        /// 击破携带军资的敌方工兵营缴获比例
        /// </summary>
        public const float RoutLootFundRate = 0.50f;

        /// <summary>
        /// 友军井栏在附近时为冲车提供的城防反击减免
        /// </summary>
        public const float WellTowerCoverCounterReduction = 0.35f;

        /// <summary>
        /// 霹雳车/投石台对敌方器械/野战工事的额外伤害加成
        /// </summary>
        public const float HeavyTrebuchetVsSiegeBonus = 1.40f;

        public int TargetKindId { get; }
        public EngineerBlueprintCategory Category { get; }
        public int BaseFundCost { get; }
        public int FoodDaysCost { get; }
        public int BaseDays { get; }
        public int RequiredTechniqueId { get; }
        public int FallbackTechnology { get; }
        public int RequiredTechnology { get; }
        public bool ForbidDesert { get; }
        public int RequiredIntelligence { get; }
        public int UpgradeFromKindId { get; }
        public string RoleSummary { get; }

        public EngineerBlueprint(
            int targetKindId,
            EngineerBlueprintCategory category,
            int baseFundCost,
            int foodDaysCost,
            int baseDays,
            int requiredTechniqueId = -1,
            int fallbackTechnology = 0,
            int requiredTechnology = 0,
            bool forbidDesert = false,
            int requiredIntelligence = 0,
            int upgradeFromKindId = -1,
            string roleSummary = "")
        {
            TargetKindId = targetKindId;
            Category = category;
            BaseFundCost = baseFundCost;
            FoodDaysCost = foodDaysCost;
            BaseDays = baseDays;
            RequiredTechniqueId = requiredTechniqueId;
            FallbackTechnology = fallbackTechnology;
            RequiredTechnology = requiredTechnology;
            ForbidDesert = forbidDesert;
            RequiredIntelligence = requiredIntelligence;
            UpgradeFromKindId = upgradeFromKindId;
            RoleSummary = roleSummary;
        }

        /// <summary>
        /// 禁止直接在城池「新编」的兵种集合（统一由工兵营野外现造）
        /// 含 4 种攻城器械（30/31/32/501）与原 11 组野战建筑及其建造态（600~631）
        /// </summary>
        private static readonly HashSet<int> FieldConstructOnlyKindIds = new()
        {
            30, 31, 32, 501,
            600, 601, 602, 603, 604, 605,
            610, 611, 612, 613, 614, 615, 616, 617,
            620, 621, 622, 623, 624, 625,
            630, 631
        };

        /// <summary>
        /// 展开后属于攻城器械的兵种集合（远离敌城自动收装、禁止跨城调兵）
        /// </summary>
        private static readonly HashSet<int> SiegeEngineKindIds = new()
        {
            30, 31, 32, 501
        };

        /// <summary>
        /// 展开后属于固定野战工事的兵种集合
        /// </summary>
        private static readonly HashSet<int> FieldFortificationKindIds = new()
        {
            600, 602, 604,
            610, 612, 614, 616,
            620, 622, 624,
            630
        };

        public static readonly IReadOnlyList<EngineerBlueprint> All = new List<EngineerBlueprint>
        {
            // 一、攻城器械（需距敌城 <= 4 格；均支持研发对应科技或达到高城池技术门槛后解锁）
            new(30,  EngineerBlueprintCategory.SiegeEngine,        6000,  1, 2, requiredTechniqueId: 33, fallbackTechnology: 200,  forbidDesert: false, roleSummary: "近城破防主力，对城防耐久伤害极高，易受火攻，受友军井栏掩护时城防反击 -35%"),
            new(31,  EngineerBlueprintCategory.SiegeEngine,        10000, 1, 2, requiredTechniqueId: 35, fallbackTechnology: 550,  forbidDesert: true,  roleSummary: "远程俯射城内守军（对城内 +50%），并为 2 格内友军冲车减免 35% 城防反击"),
            new(32,  EngineerBlueprintCategory.SiegeEngine,        18000, 2, 3, requiredTechniqueId: 37, fallbackTechnology: 850,  forbidDesert: true,  roleSummary: "架设后 3 格远程砸城破墙，可就地补差价升级为霹雳车"),
            new(501, EngineerBlueprintCategory.SiegeEngine,        30000, 2, 3, requiredTechniqueId: 37, fallbackTechnology: 1200, requiredTechnology: 700, forbidDesert: true, upgradeFromKindId: 32, roleSummary: "4 格顶级重炮，破墙附带火矢与震慑，对敌方器械/野战工事伤害 +40%"),

            // 二、野战工事（野外陆地）
            new(614, EngineerBlueprintCategory.FieldFortification, 1000,  0, 1, roleSummary: "廉价前哨瞭望，扩大周边侦查视野"),
            new(616, EngineerBlueprintCategory.FieldFortification, 2000,  0, 1, requiredTechnology: 200, upgradeFromKindId: 614, roleSummary: "大视野瞭望台，防敌埋伏偷袭"),
            new(610, EngineerBlueprintCategory.FieldFortification, 3000,  0, 1, requiredTechnology: 200, roleSummary: "视野内友军暴击 +5%、每日恢复战意"),
            new(612, EngineerBlueprintCategory.FieldFortification, 6000,  1, 2, requiredTechnology: 500, upgradeFromKindId: 610, roleSummary: "强化战意鼓舞与暴击支援，适合长期对峙"),
            new(600, EngineerBlueprintCategory.FieldFortification, 5000,  1, 1, roleSummary: "前沿扎营据点：高防驻守，视野内友军防御 +5%、持续降疲劳"),
            new(602, EngineerBlueprintCategory.FieldFortification, 12000, 1, 2, requiredTechnology: 450, upgradeFromKindId: 600, roleSummary: "主力大营：视野内友军防 +10%、回伤兵、快速消疲劳"),
            new(604, EngineerBlueprintCategory.FieldFortification, 25000, 2, 3, requiredTechnology: 800, upgradeFromKindId: 602, roleSummary: "坚固野战城塞：极高防御，友军防 +20%、持续恢复士气与伤兵"),
            new(620, EngineerBlueprintCategory.FieldFortification, 6000,  1, 1, roleSummary: "2 格精准齐射箭塔，不误伤友军，适合卡路口防守"),
            new(622, EngineerBlueprintCategory.FieldFortification, 14000, 1, 2, requiredTechnology: 450, upgradeFromKindId: 620, roleSummary: "3 格强力连弩塔，高攻暴击封锁要道"),
            new(624, EngineerBlueprintCategory.FieldFortification, 25000, 2, 3, requiredTechniqueId: 37, fallbackTechnology: 800, upgradeFromKindId: 622, roleSummary: "4 格固定重炮台，远程压制集群敌军，对敌器械/工事伤害 +40%"),
            new(630, EngineerBlueprintCategory.FieldFortification, 25000, 2, 3, requiredIntelligence: 90, roleSummary: "高智谋士专属奇阵：视野内敌军 30% 致乱，友军计略成功率提升"),
        };

        private static readonly Dictionary<int, EngineerBlueprint> ByTargetId = All.ToDictionary(x => x.TargetKindId);

        public static bool IsEngineerKind(int kindId) => kindId == EngineerKindId;

        public static bool IsFieldConstructOnlyKind(int kindId) => FieldConstructOnlyKindIds.Contains(kindId);

        public static bool IsSiegeEngineKind(int kindId) => SiegeEngineKindIds.Contains(kindId);

        public static bool IsFieldFortificationKind(int kindId) => FieldFortificationKindIds.Contains(kindId);

        public static EngineerBlueprint GetByTargetKindId(int targetKindId)
        {
            return ByTargetId.TryGetValue(targetKindId, out var bp) ? bp : null;
        }

        public static EngineerBlueprint GetUpgradeBlueprint(int currentDeployedKindId)
        {
            return All.FirstOrDefault(x => x.UpgradeFromKindId == currentDeployedKindId);
        }

        public static bool IsHeavyAntiSiegeKind(int kindId) => kindId == 501 || kindId == 624;

        public static bool IsHeavyWoodBlueprint(int targetKindId)
            => targetKindId == 31 || targetKindId == 32 || targetKindId == 501 || targetKindId == 604 || targetKindId == 624;

        public static bool HasFactionTimberAccess(Troop troop)
        {
            if (troop == null) return false;
            if (FactionDetail.ResourceTradeHelper.ArchitectureHasDevelopedResource(troop.StartingArchitecture, 7))
            {
                return true;
            }
            return troop.BelongedFaction != null
                && FactionDetail.ResourceTradeHelper.FactionHasResource(troop.BelongedFaction, 7);
        }

        /// <summary>
        /// 在 CommonData 加载完成后，兜底注入工兵营(33)并收紧展开态攻城器械的机动与架设约束，确保旧包/MOD零崩溃兼容。
        /// </summary>
        public static void EnsureEngineerCommonData(CommonData commonData)
        {
            if (commonData?.AllMilitaryKinds == null) return;

            if (!commonData.AllMilitaryKinds.ContainsKey(EngineerKindId))
            {
                var config = BuildDefaultEngineerMilitaryKindConfig();
                var engineerKind = new MilitaryKind(config);
                commonData.AllMilitaryKinds[EngineerKindId] = engineerKind;
            }
            else
            {
                var engineerKind = commonData.AllMilitaryKinds[EngineerKindId];
                if (engineerKind.zijinshangxian < MaxCarryFund)
                {
                    engineerKind.zijinshangxian = MaxCarryFund;
                }
            }

            // 展开态攻城器械统一启用“移动后不可攻击”并收紧机动，杜绝千里推车与边推边砸
            PatchDeployedSiegeKind(commonData, 30, movability: 8, fireDamageRate: 1.6f);
            PatchDeployedSiegeKind(commonData, 31, movability: 7, fireDamageRate: 1.5f);
            PatchDeployedSiegeKind(commonData, 32, movability: 6, fireDamageRate: 1.4f);
            PatchDeployedSiegeKind(commonData, 501, movability: 6, fireDamageRate: 1.35f);
        }

        private static void PatchDeployedSiegeKind(CommonData commonData, int kindId, int movability, float fireDamageRate)
        {
            if (!commonData.AllMilitaryKinds.TryGetValue(kindId, out var mk)) return;
            mk.OffenceOnlyBeforeMove = true;
            mk.Movability = Math.Min(mk.Movability, movability);
            if (mk.FireDamageRate < fireDamageRate)
            {
                mk.FireDamageRate = fireDamageRate;
            }
        }

        public static MilitaryKindConfig BuildDefaultEngineerMilitaryKindConfig()
        {
            return new MilitaryKindConfig
            {
                Id = EngineerKindId,
                Name = "工兵营",
                Type = MilitaryType.SiegeEquipment,
                Description = "轻装随军工匠与辎重营，行军与步兵同速，可携带随身军资在前线按需构筑攻城器械或野战工事。",
                Merit = 65,
                SuccessorString = "",
                Speed = 15,
                ObtainProb = 0,
                TitleInfluence = -1,
                CreateCost = 4000,
                CreateTechnology = 100,
                CreateBesideWater = false,
                Offence = 38,
                Defence = 640,
                OffenceRadius = 1,
                CounterOffence = true,
                BeCountered = true,
                ObliqueOffence = false,
                ArrowOffence = false,
                AirOffence = false,
                ContactOffence = true,
                ArchitectureDamageRate = 0.35f,
                ArchitectureCounterDamageRate = 0.8f,
                StratagemRadius = 1,
                ObliqueStratagem = false,
                ViewRadius = 2,
                ObliqueView = true,
                InjuryChance = 30,
                Movability = 19,
                OneAdaptabilityKind = 0,
                PlainAdaptability = 5,
                GrasslandAdaptability = 5,
                ForrestAdaptability = 8,
                MarshAdaptability = 20,
                MountainAdaptability = 10,
                WaterAdaptability = 8,
                RidgeAdaptability = 100,
                WastelandAdaptability = 8,
                DesertAdaptability = 15,
                CliffAdaptability = 14,
                PlainRate = 1.0f,
                GrasslandRate = 1.0f,
                ForrestRate = 0.9f,
                MarshRate = 0.7f,
                MountainRate = 0.85f,
                WaterRate = 0.7f,
                RidgeRate = 0.5f,
                WastelandRate = 0.9f,
                DesertRate = 0.8f,
                CliffRate = 0.75f,
                FireDamageRate = 1.2f,
                RecruitLimit = 9999,
                FoodPer1000Soldiers = 4000,
                FundPer1000Soldiers = 100,
                RationDays = 25,
                PointsPerSoldier = 10,
                MinScale = 100,
                OffencePerScale = 1,
                DefencePerScale = 14,
                MaxScale = 4000,
                CanLevelUp = false,
                LevelUpKindID = new List<int>(),
                LevelUpExperience = 0,
                OffencePer100Experience = 1,
                DefencePer100Experience = 10,
                InfluencesString = "",
                MinCommand = 0,
                CreateConditionsString = "",
                zijinshangxian = MaxCarryFund,
                AttackDefaultKind = TroopAttackDefaultKind.WeakestDefense,
                AttackTargetKind = TroopAttackTargetKind.NoCounterattackDefault,
                CastDefaultKind = TroopCastDefaultKind.IntelligenceWeakest,
                CastTargetKind = TroopCastTargetKind.SpecificDefault,
                IsShell = false,
                OffenceOnlyBeforeMove = false,
                MorphToKindId = -1,
                AICreateArchitectureConditionWeightString = "",
                AIUpgradeArchitectureConditionWeightString = "",
                AIUpgradeLeaderConditionWeightString = "",
                AILeaderConditionWeightString = ""
            };
        }

        /// <summary>
        /// 获取部队当前位置（或相邻 8 格）是否邻近森林（伐木加速）
        /// </summary>
        public static bool HasNearbyForest(Point position)
        {
            var scenario = Session.Current?.Scenario;
            if (scenario == null) return false;

            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    var p = new Point(position.X + dx, position.Y + dy);
                    if (scenario.GetTerrainKindByPosition(p) == TerrainKind.Forrest)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// 计算点到城池边缘格的最小切比雪夫距离
        /// </summary>
        public static int GetEdgeDistanceToArchitecture(Point pos, Architecture arch)
        {
            if (arch?.ArchitectureArea?.Area == null || arch.ArchitectureArea.Area.Count == 0)
                return int.MaxValue;

            int minDist = int.MaxValue;
            foreach (var tile in arch.ArchitectureArea.Area)
            {
                int d = Math.Max(Math.Abs(pos.X - tile.X), Math.Abs(pos.Y - tile.Y));
                if (d < minDist) minDist = d;
            }
            return minDist;
        }

        /// <summary>
        /// 查找部队当前位置最近的敌对（或无主）城池及其边距
        /// </summary>
        public static (Architecture arch, int distance) GetNearestHostileArchitecture(Troop troop)
        {
            var scenario = Session.Current?.Scenario;
            if (troop == null || scenario == null) return (null, int.MaxValue);

            Architecture nearest = null;
            int minDist = int.MaxValue;
            foreach (var arch in scenario.Architectures.Values)
            {
                if (arch == null || arch.BelongedFaction == troop.BelongedFaction) continue;
                if (troop.BelongedFaction != null && arch.BelongedFaction != null && troop.BelongedFaction.IsFriendly(arch.BelongedFaction))
                    continue;

                int d = GetEdgeDistanceToArchitecture(troop.Position, arch);
                if (d < minDist)
                {
                    minDist = d;
                    nearest = arch;
                }
            }
            return (nearest, minDist);
        }

        /// <summary>
        /// 获取部队最高有效技术参考值（出发城技术或势力最高城池技术）
        /// </summary>
        public static int GetReferenceTechnology(Troop troop)
        {
            if (troop == null) return 0;
            int tech = troop.StartingArchitecture != null ? troop.StartingArchitecture.Technology : 0;
            if (troop.BelongedFaction != null)
            {
                foreach (var arch in troop.BelongedFaction.Architectures)
                {
                    if (arch != null && arch.Technology > tech)
                    {
                        tech = arch.Technology;
                    }
                }
            }
            return tech;
        }

        /// <summary>
        /// 部队中最高智力
        /// </summary>
        public static int GetMaxTroopIntelligence(Troop troop)
        {
            if (troop == null) return 0;
            int maxInt = troop.Leader?.Intelligence ?? 0;
            if (troop.Persons != null)
            {
                foreach (var p in troop.Persons)
                {
                    if (p != null && p.Intelligence > maxInt)
                    {
                        maxInt = p.Intelligence;
                    }
                }
            }
            return maxInt;
        }

        public static bool HasWorkshopBonus(Troop troop)
        {
            var arch = troop?.StartingArchitecture;
            if (arch == null) return false;
            return arch.SiegeTrainingFacilityRate > 0f || arch.RateOfNewQixieMilitaryFundCost < 0.99f;
        }

        private static readonly int[] AIOffensiveCandidateKindIds = { 501, 32, 31, 30 };
        private static readonly int[] AIDefensiveCandidateKindIds = { 624, 622, 620, 602, 600 };

        /// <summary>
        /// 计算 AI 派出工兵营时的合理随身军资拨款：
        /// 1. 保留城池动态底金（至少 max(3000, 城池资金 25%)），避免掏空城池运转资金；
        /// 2. 按势力/城池当前已解锁的攻城器械或防守工事蓝图（叠加器械坊与木材折扣）计算实际预算；
        /// 3. 扣除留底后若不足以构筑最低门槛蓝图则返回 0，不拿走无法成事的散钱。
        /// </summary>
        public static int EstimateAIFundAllocation(Architecture arch, Troop troop, bool offensive, int? cityFundOverride = null, bool highEnduranceTarget = false)
        {
            if (troop == null || !troop.IsEngineerUnit || troop.Army == null) return 0;

            var startArch = arch ?? troop.StartingArchitecture;
            if (startArch == null) return 0;

            var scenario = Session.Current?.Scenario;
            if (scenario?.GameCommonData?.AllMilitaryKinds == null) return 0;

            int cityFund = cityFundOverride ?? startArch.Fund;
            int reserve = (offensive && highEnduranceTarget)
                ? Math.Max(2000, cityFund / 5)
                : Math.Max(3000, cityFund / 4);
            int available = Math.Max(0, cityFund - reserve);
            int cap = troop.Army.zijinzuidazhi;
            if (available <= 0 || cap <= 0) return 0;

            var faction = startArch.BelongedFaction ?? troop.BelongedFaction;
            int refTech = startArch.Technology;
            if (faction != null)
            {
                foreach (var a in faction.Architectures)
                {
                    if (a != null && a.Technology > refTech)
                    {
                        refTech = a.Technology;
                    }
                }
            }

            int maxInt = troop.Leader?.Intelligence ?? 0;
            if (troop.Persons != null)
            {
                foreach (var p in troop.Persons)
                {
                    if (p != null && p.Intelligence > maxInt)
                    {
                        maxInt = p.Intelligence;
                    }
                }
            }
            if (troop.Candidates != null)
            {
                foreach (var p in troop.Candidates)
                {
                    if (p != null && p.Intelligence > maxInt)
                    {
                        maxInt = p.Intelligence;
                    }
                }
            }

            bool hasWorkshop = startArch.SiegeTrainingFacilityRate > 0f || startArch.RateOfNewQixieMilitaryFundCost < 0.99f;
            float workshopRate = hasWorkshop ? Math.Clamp(startArch.RateOfNewQixieMilitaryFundCost, 0.5f, 0.85f) : 1.0f;
            bool hasTimber = FactionDetail.ResourceTradeHelper.ArchitectureHasDevelopedResource(startArch, 7)
                || (faction != null && FactionDetail.ResourceTradeHelper.FactionHasResource(faction, 7));

            int[] candidateIds = offensive ? AIOffensiveCandidateKindIds : AIDefensiveCandidateKindIds;
            int minCost = int.MaxValue;
            var unlockedCosts = new List<int>(candidateIds.Length);

            foreach (int kindId in candidateIds)
            {
                if (!scenario.GameCommonData.AllMilitaryKinds.ContainsKey(kindId)) continue;
                var bp = GetByTargetKindId(kindId);
                if (bp == null) continue;

                if (bp.RequiredTechniqueId > 0)
                {
                    bool hasTech = faction != null && faction.HasTechnique(bp.RequiredTechniqueId);
                    bool hasAvailable = faction != null && faction.AvailableMilitaryKinds.ContainsKey(kindId);
                    bool hasFallback = bp.FallbackTechnology > 0 && refTech >= bp.FallbackTechnology;
                    if (!hasTech && !hasAvailable && !hasFallback) continue;
                }

                if (bp.RequiredTechnology > 0)
                {
                    if (kindId == 501)
                    {
                        bool techOk = refTech >= bp.RequiredTechnology || hasWorkshop || maxInt >= 85;
                        if (!techOk || !hasTimber) continue;
                    }
                    else if (refTech < bp.RequiredTechnology)
                    {
                        continue;
                    }
                }

                if (bp.RequiredIntelligence > 0 && maxInt < bp.RequiredIntelligence)
                {
                    continue;
                }

                float fundRate = 1.0f;
                if (IsHeavyWoodBlueprint(kindId) && hasTimber)
                {
                    fundRate *= 0.85f;
                }
                if (hasWorkshop)
                {
                    fundRate *= workshopRate;
                }

                int cost = Math.Max(500, (int)Math.Round(bp.BaseFundCost * fundRate / 100.0) * 100);
                if (cost <= cap)
                {
                    unlockedCosts.Add(cost);
                    if (cost < minCost) minCost = cost;
                }
            }

            if (unlockedCosts.Count == 0 || available < minCost) return 0;

            int softBudget = offensive
                ? (highEnduranceTarget
                    ? Math.Min(40000, Math.Max(minCost, available * 2 / 3))
                    : Math.Min(35000, Math.Max(minCost, available / 2)))
                : Math.Min(25000, Math.Max(minCost, available / 4));
            int budgetLimit = Math.Min(available, Math.Min(cap, softBudget));

            int bestCost = 0;
            foreach (int cost in unlockedCosts)
            {
                if (cost <= budgetLimit && cost > bestCost)
                {
                    bestCost = cost;
                }
            }

            return bestCost;
        }

        /// <summary>
        /// 计算某蓝图对指定工兵营的实际军资、军粮、工期及明细标签（兼容全新构筑与原地升级差价）
        /// </summary>
        public void EvaluateCost(
            Troop troop,
            bool isUpgrade,
            out int fundCost,
            out int foodCost,
            out int days,
            out List<string> modifiers)
        {
            modifiers = new List<string>();
            int rawFund = BaseFundCost;
            int rawDays = BaseDays;

            if (isUpgrade && UpgradeFromKindId > 0)
            {
                var prevBp = GetByTargetKindId(UpgradeFromKindId);
                if (prevBp != null)
                {
                    rawFund = Math.Max(2000, BaseFundCost - prevBp.BaseFundCost);
                    rawDays = Math.Max(1, BaseDays - 1);
                    modifiers.Add("原地升级补差价");
                }
            }

            float fundRate = 1.0f;
            if (HasNearbyForest(troop.Position))
            {
                fundRate *= 0.9f;
                rawDays -= 1;
                modifiers.Add("邻近森林伐木（工期-1天、费用-10%）");
            }

            if (IsHeavyWoodBlueprint(TargetKindId) && HasFactionTimberAccess(troop))
            {
                fundRate *= 0.85f;
                modifiers.Add("势力木材供应（重木费用-15%）");
            }

            if (HasWorkshopBonus(troop))
            {
                float workshopRate = Math.Clamp(troop.StartingArchitecture.RateOfNewQixieMilitaryFundCost, 0.5f, 0.85f);
                fundRate *= workshopRate;
                rawDays -= 1;
                modifiers.Add($"出发城器械坊随军工匠（费用×{workshopRate:0.##}、工期-1天）");
            }

            if (GetMaxTroopIntelligence(troop) >= 85)
            {
                rawDays -= 1;
                modifiers.Add("高智将领督造（工期-1天）");
            }

            fundCost = Math.Max(500, (int)Math.Round(rawFund * fundRate / 100.0) * 100);
            int dailyFood = troop.Army?.RealMilitaryKind != null
                ? Math.Max(1, (int)Math.Round(troop.Army.RealMilitaryKind.EffectiveFoodPer1000Soldiers * (troop.Army.Quantity / 1000.0) * 0.4))
                : Math.Max(1, troop.FoodCostPerDay);
            foodCost = FoodDaysCost * dailyFood;
            days = Math.Max(1, rawDays);
        }

        /// <summary>
        /// 检查指定工兵营当前是否可构筑（或升级至）本蓝图，并返回详细阻塞原因
        /// </summary>
        public bool CanConstruct(Troop troop, bool isUpgrade, out List<string> blockers)
        {
            blockers = new List<string>();
            if (troop == null || troop.Army == null)
            {
                blockers.Add("部队数据无效");
                return false;
            }

            if (!troop.IsEngineerUnit)
            {
                blockers.Add("仅工兵营可执行战地构筑");
                return false;
            }

            if (troop.IsConstructing)
            {
                blockers.Add("当前正在施工中");
                return false;
            }

            if (isUpgrade)
            {
                if (troop.Army.DeployedKindId != UpgradeFromKindId)
                {
                    blockers.Add("当前形态无法直接升级至此蓝图");
                    return false;
                }
            }
            else if (troop.Army.IsDeployed)
            {
                blockers.Add("请先拆毁收装当前器械/工事，或选择原地升级");
                return false;
            }

            var scenario = Session.Current?.Scenario;
            if (scenario == null)
            {
                blockers.Add("剧本未就绪");
                return false;
            }

            if (!scenario.GameCommonData.AllMilitaryKinds.ContainsKey(TargetKindId))
            {
                blockers.Add("目标兵种数据缺失");
                return false;
            }

            // 1. 地形与位置校验
            var terrain = scenario.GetTerrainKindByPosition(troop.Position);
            if (terrain == TerrainKind.Water || terrain == TerrainKind.Ridge)
            {
                blockers.Add("水域与峻岭无法构筑器械或工事");
            }
            if (ForbidDesert && terrain == TerrainKind.Desert)
            {
                blockers.Add("荒漠缺乏大木，无法就地构筑该重型器械");
            }

            var archOnTile = scenario.GetArchitectureByPosition(troop.Position);
            if (archOnTile != null)
            {
                blockers.Add("城池格内不可构筑，请移至城外空地");
            }

            // 2. 攻城器械需距敌城 <= 4 格
            if (Category == EngineerBlueprintCategory.SiegeEngine)
            {
                var (enemyArch, dist) = GetNearestHostileArchitecture(troop);
                if (enemyArch == null || dist > SiegeMaxEnemyArchDistance)
                {
                    string distText = enemyArch == null ? "无目标敌城" : $"当前距最近敌城 {dist} 格";
                    blockers.Add($"攻城器械须在敌城 {SiegeMaxEnemyArchDistance} 格内就地打造（{distText}）");
                }
            }

            // 3. 科技 / 技术 / 智力门槛校验
            var faction = troop.BelongedFaction;
            int refTech = GetReferenceTechnology(troop);
            if (RequiredTechniqueId > 0)
            {
                bool hasTech = faction != null && faction.HasTechnique(RequiredTechniqueId);
                bool hasAvailable = faction != null && faction.AvailableMilitaryKinds.ContainsKey(TargetKindId);
                bool hasFallback = FallbackTechnology > 0 && refTech >= FallbackTechnology;
                if (!hasTech && !hasAvailable && !hasFallback)
                {
                    string techName = scenario.GameCommonData.AllTechniques.TryGetValue(RequiredTechniqueId, out var t)
                        ? t.Name
                        : $"科技#{RequiredTechniqueId}";
                    string extra = FallbackTechnology > 0 ? $"或技术≥{FallbackTechnology}" : "";
                    blockers.Add($"需要势力研发「{techName}」{extra}");
                }
            }

            if (RequiredTechnology > 0)
            {
                bool ok = refTech >= RequiredTechnology;
                if (TargetKindId == 501)
                {
                    // 霹雳车：高技术 OR 出发城有器械坊/武库 OR 高智工匠主将（刘晔/诸葛亮/马钧）
                    ok = ok || HasWorkshopBonus(troop) || GetMaxTroopIntelligence(troop) >= 85;
                    if (!ok)
                    {
                        blockers.Add($"需技术≥{RequiredTechnology}、出发城建有器械坊/武库或部队智力≥85");
                    }
                    // 霹雳车需要木材供应或邻近森林伐木
                    if (!HasFactionTimberAccess(troop) && !HasNearbyForest(troop.Position))
                    {
                        blockers.Add("需势力拥有木材产地/通商或邻近森林伐木");
                    }
                }
                else if (!ok)
                {
                    blockers.Add($"需要城池/势力技术达到 {RequiredTechnology}（当前 {refTech}）");
                }
            }

            if (RequiredIntelligence > 0)
            {
                int maxInt = GetMaxTroopIntelligence(troop);
                if (maxInt < RequiredIntelligence)
                {
                    blockers.Add($"需要部队武将智力 ≥ {RequiredIntelligence}（当前最高 {maxInt}）");
                }
            }

            // 4. 随身钱粮校验
            EvaluateCost(troop, isUpgrade, out int fundCost, out int foodCost, out _, out _);
            if (troop.zijin < fundCost)
            {
                blockers.Add($"随身军资不足（需 {fundCost:#,0}，当前 {troop.zijin:#,0}）");
            }
            if (foodCost > 0 && troop.Food < foodCost)
            {
                blockers.Add($"部队军粮不足（需消耗 {FoodDaysCost} 天军粮 {foodCost:#,0}，当前 {troop.Food:#,0}）");
            }

            return blockers.Count == 0;
        }
    }
}
