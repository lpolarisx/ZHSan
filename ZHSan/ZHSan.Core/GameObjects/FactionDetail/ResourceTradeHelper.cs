using GameManager;
using GameObjects.ArchitectureDetail;
using System;
using System.Collections.Generic;
using System.Linq;

namespace GameObjects.FactionDetail
{
    public enum TradeRouteStatus
    {
        Reachable,
        BlockedByHostile,
        TooFar,
        Invalid
    }

    public readonly struct TradeRouteInfo
    {
        public TradeRouteStatus Status { get; }
        public int TransitFactions { get; }
        public double TariffRate { get; }
        public bool IsReachable => Status == TradeRouteStatus.Reachable;

        public TradeRouteInfo(TradeRouteStatus status, int transitFactions, double tariffRate)
        {
            Status = status;
            TransitFactions = transitFactions;
            TariffRate = tariffRate;
        }
    }

    /// <summary>
    /// 战略地域资源对应的精英兵种共享产能池（按已开发资源设施 L1/L2 提供势力编制配额）
    /// </summary>
    public enum ResourceMilitaryPool
    {
        None = 0,
        IronEliteInfantry = 1,   // 铁矿(1)：顶阶重甲/重刃步兵 (57,58,59,64,65,67)
        HorseHeavyCavalry = 2,   // 良马(9)：重骑全线 (17,83,84,91,92)
        TimberWarship = 3,       // 木材(7)：主力斗舰 (25)
        CrossbowElite = 4,       // 铜矿(2)+生漆(10)：顶阶强弩/连弩 (78,79)
        LeatherSkirmisher = 5    // 皮革(8)：精锐皮甲/胡骑 (74,86,89)
    }

    /// <summary>
    /// 地域物产开发、战略产能配额与通商月度钱粮结算工具。
    /// - 势力科技/兵种/特殊加成仅认本势力【已建成 L1+ 资源设施】的自产地域资源；
    /// - 通商协定仅提供钱粮红利与关系升温，不解锁兵种与科技。
    /// </summary>
    public static class ResourceTradeHelper
    {
        public static readonly int[] TradeMonthOptions = { 0, 6, 12, 24 };

        /// <summary>
        /// 单条通商协定的月资金/月粮草红利封顶，防止极端后期通胀
        /// </summary>
        public const int MaxMonthlyFundPerPact = 6000;
        public const int TradeFoodPerFund = 15;
        public const int MaxMonthlyFoodPerPact = MaxMonthlyFundPerPact * TradeFoodPerFund;

        /// <summary>
        /// 通商期间每月双方关系自然升温点数，上限为同盟阈值的 90%
        /// </summary>
        public const int MonthlyRelationWarmup = 2;

        /// <summary>
        /// 商路允许经过的最多第三方中立/友好势力数量
        /// </summary>
        public const int MaxTransitFactions = 1;

        /// <summary>
        /// 势力同时生效通商协定上限：基础 1 条，每 6 座城池 +1 条，封顶 4 条
        /// </summary>
        public const int BaseMaxTradePacts = 1;
        public const int ArchsPerExtraTradePact = 6;
        public const int MaxTradePactsCap = 4;

        public static double GetTariffRate(int transitFactions)
        {
            return transitFactions switch
            {
                0 => 1.0,
                1 => 0.70,
                _ => 0.0
            };
        }

        public static int ComputeMonthlyTradeFood(int monthlyFund)
        {
            if (monthlyFund <= 0) return 0;
            return (int)Math.Min((long)MaxMonthlyFoodPerPact, (long)monthlyFund * TradeFoodPerFund);
        }

        public static int GetResourceFacilityKindId(int resourceId) => 320 + resourceId;

        /// <summary>
        /// 获取某城指定地域资源的开发设施等级（0=未建资源设施或无该资源，1=L1，2+=L2+）
        /// </summary>
        public static int GetArchitectureResourceFacilityLevel(Architecture arch, int resourceId)
        {
            if (arch == null || resourceId <= 0 || arch.ResourceKinds == null || !arch.ResourceKinds.ContainsKey(resourceId))
            {
                return 0;
            }
            int expectedFacilityKindId = GetResourceFacilityKindId(resourceId);
            int maxLevel = 0;
            foreach (var facility in arch.Facilities)
            {
                if (facility.KindID == expectedFacilityKindId && facility.Level > maxLevel)
                {
                    maxLevel = facility.Level;
                }
            }
            return maxLevel;
        }

        public static bool ArchitectureHasDevelopedResource(Architecture arch, int resourceId)
        {
            return GetArchitectureResourceFacilityLevel(arch, resourceId) >= 1;
        }

        public static int GetOwnedResourceCityCount(Faction faction, int resourceId)
        {
            if (faction == null || resourceId <= 0) return 0;
            int cnt = 0;
            foreach (var arch in faction.Architectures)
            {
                if (arch.ResourceKinds != null && arch.ResourceKinds.ContainsKey(resourceId))
                {
                    cnt++;
                }
            }
            return cnt;
        }

        public static int GetDevelopedResourceCityCount(Faction faction, int resourceId)
        {
            if (faction == null || resourceId <= 0) return 0;
            int cnt = 0;
            foreach (var arch in faction.Architectures)
            {
                if (GetArchitectureResourceFacilityLevel(arch, resourceId) >= 1)
                {
                    cnt++;
                }
            }
            return cnt;
        }

        public static ResourceMilitaryPool GetMilitaryQuotaPool(int militaryKindId)
        {
            return militaryKindId switch
            {
                57 or 58 or 59 or 64 or 65 or 67 => ResourceMilitaryPool.IronEliteInfantry,
                17 or 83 or 84 or 91 or 92 => ResourceMilitaryPool.HorseHeavyCavalry,
                25 => ResourceMilitaryPool.TimberWarship,
                78 or 79 => ResourceMilitaryPool.CrossbowElite,
                74 or 86 or 89 => ResourceMilitaryPool.LeatherSkirmisher,
                _ => ResourceMilitaryPool.None
            };
        }

        public static ResourceMilitaryPool GetResourceQuotaPool(int resourceId)
        {
            return resourceId switch
            {
                1 => ResourceMilitaryPool.IronEliteInfantry,
                9 => ResourceMilitaryPool.HorseHeavyCavalry,
                7 => ResourceMilitaryPool.TimberWarship,
                2 or 10 => ResourceMilitaryPool.CrossbowElite,
                8 => ResourceMilitaryPool.LeatherSkirmisher,
                _ => ResourceMilitaryPool.None
            };
        }

        public static (string PoolName, string ResourceHint, int PerL1, int PerL2) GetPoolDisplayInfo(ResourceMilitaryPool pool)
        {
            return pool switch
            {
                ResourceMilitaryPool.IronEliteInfantry => ("顶阶重步配额", "铁矿（冶铁坊/铁官署）", 4, 8),
                ResourceMilitaryPool.HorseHeavyCavalry => ("重骑系配额", "良马（牧马场/御马苑）", 4, 8),
                ResourceMilitaryPool.TimberWarship => ("斗舰编队配额", "木材（伐木场/材木署）", 5, 10),
                ResourceMilitaryPool.CrossbowElite => ("顶阶强弩配额", "铜矿/生漆（采铜场/采漆坊）", 4, 8),
                ResourceMilitaryPool.LeatherSkirmisher => ("精锐皮甲/胡骑配额", "皮革（制革坊/革甲坊）", 4, 8),
                _ => ("", "", 0, 0)
            };
        }

        /// <summary>
        /// 按势力内所有已开发对应资源设施（L1/L2）汇总该兵种池的编队总配额
        /// </summary>
        public static int GetFactionPoolQuota(Faction faction, ResourceMilitaryPool pool)
        {
            if (faction == null || pool == ResourceMilitaryPool.None) return 0;

            var (_, _, perL1, perL2) = GetPoolDisplayInfo(pool);
            int total = 0;

            foreach (var arch in faction.Architectures)
            {
                if (arch.ResourceKinds == null || arch.ResourceKinds.Count == 0) continue;

                switch (pool)
                {
                    case ResourceMilitaryPool.IronEliteInfantry:
                        total += QuotaFromLevel(GetArchitectureResourceFacilityLevel(arch, 1), perL1, perL2);
                        break;
                    case ResourceMilitaryPool.HorseHeavyCavalry:
                        total += QuotaFromLevel(GetArchitectureResourceFacilityLevel(arch, 9), perL1, perL2);
                        break;
                    case ResourceMilitaryPool.TimberWarship:
                        total += QuotaFromLevel(GetArchitectureResourceFacilityLevel(arch, 7), perL1, perL2);
                        break;
                    case ResourceMilitaryPool.CrossbowElite:
                        total += QuotaFromLevel(GetArchitectureResourceFacilityLevel(arch, 2), perL1, perL2);
                        total += QuotaFromLevel(GetArchitectureResourceFacilityLevel(arch, 10), perL1, perL2);
                        break;
                    case ResourceMilitaryPool.LeatherSkirmisher:
                        total += QuotaFromLevel(GetArchitectureResourceFacilityLevel(arch, 8), perL1, perL2);
                        break;
                }
            }

            return total;
        }

        private static int QuotaFromLevel(int facilityLevel, int perL1, int perL2)
        {
            if (facilityLevel >= 2) return perL2;
            if (facilityLevel == 1) return perL1;
            return 0;
        }

        public static int GetFactionPoolUsed(Faction faction, ResourceMilitaryPool pool)
        {
            if (faction == null || pool == ResourceMilitaryPool.None) return 0;
            int used = 0;
            foreach (var military in faction.Militaries)
            {
                if (military != null && GetMilitaryQuotaPool(military.RealKindID) == pool)
                {
                    used++;
                }
            }
            return used;
        }

        public static bool GetResourceMilitaryQuotaSummary(
            Faction faction,
            int resourceId,
            out string poolName,
            out int used,
            out int cap,
            out int perL1,
            out int perL2)
        {
            var pool = GetResourceQuotaPool(resourceId);
            if (pool == ResourceMilitaryPool.None)
            {
                poolName = "";
                used = 0;
                cap = 0;
                perL1 = 0;
                perL2 = 0;
                return false;
            }
            var info = GetPoolDisplayInfo(pool);
            poolName = info.PoolName;
            perL1 = info.PerL1;
            perL2 = info.PerL2;
            used = faction != null ? GetFactionPoolUsed(faction, pool) : 0;
            cap = faction != null ? GetFactionPoolQuota(faction, pool) : 0;
            return true;
        }

        public static int GetMaxTradePacts(Faction faction)
        {
            if (faction == null || faction.ArchitectureCount <= 0) return 0;
            return Math.Min(MaxTradePactsCap, BaseMaxTradePacts + faction.ArchitectureCount / ArchsPerExtraTradePact);
        }

        public static int GetActiveTradePactCount(Faction faction)
        {
            var scenario = Session.Current?.Scenario;
            if (faction == null || scenario == null || faction.ArchitectureCount <= 0) return 0;

            int count = 0;
            foreach (var relation in scenario.GetDiplomaticRelationListByFactionID(faction.ID))
            {
                if (!relation.IsTrading) continue;
                Faction partner = relation.GetDiplomaticFaction(faction.ID);
                if (partner != null && partner.ArchitectureCount > 0)
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>
        /// 基于城池陆路/水路网络评估两势力之间的商路连通性与最少借道势力数。
        /// 双方对称判定：借道第三方势力须同时对双方均非敌对（关系 ≥ 0），空城可自由穿行。
        /// </summary>
        public static TradeRouteInfo EvaluateTradeRoute(Faction f1, Faction f2)
        {
            var scenario = Session.Current?.Scenario;
            if (scenario == null || f1 == null || f2 == null || f1 == f2
                || f1.ArchitectureCount == 0 || f2.ArchitectureCount == 0)
            {
                return new TradeRouteInfo(TradeRouteStatus.Invalid, -1, 0.0);
            }

            int hops = FindMinTransitFactions(scenario, f1, f2, ignoreHostility: false);
            if (hops >= 0)
            {
                return new TradeRouteInfo(TradeRouteStatus.Reachable, hops, GetTariffRate(hops));
            }

            int geoHops = FindMinTransitFactions(scenario, f1, f2, ignoreHostility: true);
            if (geoHops >= 0)
            {
                return new TradeRouteInfo(TradeRouteStatus.BlockedByHostile, -1, 0.0);
            }

            return new TradeRouteInfo(TradeRouteStatus.TooFar, -1, 0.0);
        }

        private static bool CanTransitThrough(GameScenario scenario, Faction f1, Faction f2, Faction transit)
        {
            if (transit == null) return true;
            if (!scenario.TryGetDiplomaticRelation(f1.ID, transit.ID, out var r1) || (r1.Relation < 0 && !r1.AllowsMilitaryPassage))
            {
                return false;
            }
            if (!scenario.TryGetDiplomaticRelation(f2.ID, transit.ID, out var r2) || (r2.Relation < 0 && !r2.AllowsMilitaryPassage))
            {
                return false;
            }
            return true;
        }

        private static int FindMinTransitFactions(GameScenario scenario, Faction f1, Faction f2, bool ignoreHostility)
        {
            var f1Archs = new HashSet<Architecture>(f1.Architectures);
            var f2Archs = new HashSet<Architecture>(f2.Architectures);

            var queues = new Queue<Architecture>[MaxTransitFactions + 1];
            for (int i = 0; i <= MaxTransitFactions; i++)
            {
                queues[i] = new Queue<Architecture>();
            }

            var bestCost = new Dictionary<Architecture, int>();
            var lastTransit = new Dictionary<Architecture, Faction>();

            foreach (var arch in f1Archs)
            {
                if (arch == null) continue;
                bestCost[arch] = 0;
                lastTransit[arch] = null;
                queues[0].Enqueue(arch);
            }

            for (int cost = 0; cost <= MaxTransitFactions; cost++)
            {
                var q = queues[cost];
                while (q.Count > 0)
                {
                    var curr = q.Dequeue();
                    if (bestCost[curr] < cost) continue;

                    Faction currTransit = lastTransit[curr];

                    if (TryStepLinks(curr.AILandLinks, cost, currTransit, scenario, f1, f2, f1Archs, f2Archs, ignoreHostility, bestCost, lastTransit, queues)
                        || TryStepLinks(curr.AIWaterLinks, cost, currTransit, scenario, f1, f2, f1Archs, f2Archs, ignoreHostility, bestCost, lastTransit, queues))
                    {
                        return cost;
                    }
                }
            }

            return -1;
        }

        private static bool TryStepLinks(
            List<Architecture> links,
            int cost,
            Faction currTransit,
            GameScenario scenario,
            Faction f1,
            Faction f2,
            HashSet<Architecture> f1Archs,
            HashSet<Architecture> f2Archs,
            bool ignoreHostility,
            Dictionary<Architecture, int> bestCost,
            Dictionary<Architecture, Faction> lastTransit,
            Queue<Architecture>[] queues)
        {
            if (links == null) return false;

            foreach (var next in links)
            {
                if (next == null) continue;
                if (next.BelongedFaction == f2 || f2Archs.Contains(next))
                {
                    return true;
                }
                if (next.BelongedFaction == f1 || f1Archs.Contains(next))
                {
                    continue;
                }

                Faction nextFac = next.BelongedFaction;
                int nextCost;
                Faction nextTransit;

                if (nextFac == null)
                {
                    nextCost = cost;
                    nextTransit = currTransit;
                }
                else if (nextFac == currTransit)
                {
                    nextCost = cost;
                    nextTransit = currTransit;
                }
                else
                {
                    if (!ignoreHostility && !CanTransitThrough(scenario, f1, f2, nextFac))
                    {
                        continue;
                    }
                    nextCost = cost + 1;
                    nextTransit = nextFac;
                }

                if (nextCost <= MaxTransitFactions && (!bestCost.TryGetValue(next, out int prev) || nextCost < prev))
                {
                    bestCost[next] = nextCost;
                    lastTransit[next] = nextTransit;
                    queues[nextCost].Enqueue(next);
                }
            }

            return false;
        }

        /// <summary>
        /// 获取势力自产的地域资源及其最高开发倍率（未建资源设施 1.0x，L1 1.4x，L2+ 1.8x）
        /// </summary>
        public static Dictionary<int, double> GetOwnedResourcesWithMultiplier(Faction faction)
        {
            var result = new Dictionary<int, double>();
            if (faction == null) return result;

            foreach (var arch in faction.Architectures)
            {
                if (arch.ResourceKinds == null || arch.ResourceKinds.Count == 0) continue;

                foreach (int resourceId in arch.ResourceKinds.Keys)
                {
                    double mult = GetArchitectureResourceMultiplier(arch, resourceId);
                    if (!result.TryGetValue(resourceId, out double current) || mult > current)
                    {
                        result[resourceId] = mult;
                    }
                }
            }
            return result;
        }

        private static double GetArchitectureResourceMultiplier(Architecture arch, int resourceId)
        {
            int maxLevel = GetArchitectureResourceFacilityLevel(arch, resourceId);
            if (maxLevel >= 2) return 2.0;
            if (maxLevel == 1) return 1.4;
            return 0.7;
        }

        /// <summary>
        /// 获取势力自产地域资源 ID 集合
        /// </summary>
        public static HashSet<int> GetOwnedResourceIds(Faction faction)
        {
            var result = new HashSet<int>();
            if (faction == null) return result;

            foreach (var arch in faction.Architectures)
            {
                if (arch.ResourceKinds == null) continue;
                foreach (int resourceId in arch.ResourceKinds.Keys)
                {
                    result.Add(resourceId);
                }
            }
            return result;
        }

        public static bool IsTradeRouteReachable(Faction f1, Faction f2)
        {
            var scenario = Session.Current?.Scenario;
            if (scenario == null || f1 == null || f2 == null || f1 == f2
                || f1.ArchitectureCount == 0 || f2.ArchitectureCount == 0)
            {
                return false;
            }
            return FindMinTransitFactions(scenario, f1, f2, ignoreHostility: false) >= 0;
        }

        private static int ComputeMonthlyFundFromResources(
            Dictionary<int, double> ours,
            Dictionary<int, double> theirs,
            double tariffRate,
            bool allied)
        {
            if (tariffRate <= 0.0 || (ours.Count == 0 && theirs.Count == 0)) return 0;

            int baseFund = Math.Max(0, Session.Parameters.ResourceTradeBaseFund);
            double raw = 0;
            bool anyComplementary = false;

            foreach (var kv in ours)
            {
                if (!theirs.ContainsKey(kv.Key))
                {
                    anyComplementary = true;
                    raw += baseFund * kv.Value;
                }
            }
            foreach (var kv in theirs)
            {
                if (!ours.ContainsKey(kv.Key))
                {
                    anyComplementary = true;
                    raw += baseFund * 0.65;
                }
            }

            if (!anyComplementary) return 0;

            raw *= tariffRate;
            if (allied)
            {
                raw *= 1.25;
            }
            return (int)Math.Min(MaxMonthlyFundPerPact, Math.Round(raw));
        }

        /// <summary>
        /// 仅计算势力当前有效通商的月资金总红利（用于 Architecture.ExpectedTradeIncome）
        /// </summary>
        public static int GetFactionMonthlyTradeFundOnly(Faction faction)
        {
            GetFactionMonthlyTradeTotalsOnly(faction, out int totalFund, out _);
            return totalFund;
        }

        /// <summary>
        /// 仅计算势力当前有效通商的月粮草总红利（用于 Architecture.ExpectedTradeFoodIncome）
        /// </summary>
        public static int GetFactionMonthlyTradeFoodOnly(Faction faction)
        {
            GetFactionMonthlyTradeTotalsOnly(faction, out _, out int totalFood);
            return totalFood;
        }

        public static void GetFactionMonthlyTradeTotalsOnly(Faction faction, out int totalFund, out int totalFood)
        {
            totalFund = 0;
            totalFood = 0;
            var scenario = Session.Current?.Scenario;
            if (faction == null || scenario == null || faction.ArchitectureCount == 0) return;

            var relations = scenario.GetDiplomaticRelationListByFactionID(faction.ID);
            Dictionary<int, double> ours = null;
            long fundSum = 0;
            long foodSum = 0;

            foreach (var relation in relations)
            {
                if (!relation.IsTrading) continue;
                Faction partner = relation.GetDiplomaticFaction(faction.ID);
                if (partner == null || partner.ArchitectureCount == 0 || partner.Capital?.BelongedFaction != partner) continue;
                if (faction.IsAlien && partner.IsAlien) continue;

                int hops = FindMinTransitFactions(scenario, faction, partner, ignoreHostility: false);
                if (hops < 0) continue;

                ours ??= GetOwnedResourcesWithMultiplier(faction);
                var theirs = GetOwnedResourcesWithMultiplier(partner);
                int pactFund = ComputeMonthlyFundFromResources(ours, theirs, GetTariffRate(hops), relation.IsAlliance);
                fundSum += pactFund;
                foodSum += ComputeMonthlyTradeFood(pactFund);
            }

            totalFund = (int)Math.Clamp(fundSum, 0L, int.MaxValue);
            totalFood = (int)Math.Clamp(foodSum, 0L, int.MaxValue);
        }

        /// <summary>
        /// 获取势力当前通过有效且商路畅通的通商协定进口的地域资源 ID 集合（不含本势力已自产的）
        /// </summary>
        public static HashSet<int> GetImportedResourceIds(Faction faction)
        {
            var result = new HashSet<int>();
            var scenario = Session.Current?.Scenario;
            if (faction == null || scenario == null) return result;

            HashSet<int> owned = null;
            foreach (var relation in scenario.GetDiplomaticRelationListByFactionID(faction.ID))
            {
                if (!relation.IsTrading) continue;
                Faction partner = relation.GetDiplomaticFaction(faction.ID);
                if (partner == null || partner.ArchitectureCount == 0) continue;
                if (!IsTradeRouteReachable(faction, partner)) continue;

                owned ??= GetOwnedResourceIds(faction);
                foreach (var arch in partner.Architectures)
                {
                    if (arch.ResourceKinds == null) continue;
                    foreach (int resourceId in arch.ResourceKinds.Keys)
                    {
                        if (!owned.Contains(resourceId))
                        {
                            result.Add(resourceId);
                        }
                    }
                }
            }
            return result;
        }

        /// <summary>
        /// 势力是否拥有已开发（至少建成 L1 资源设施）的指定地域资源。
        /// 通商仅提供钱粮红利，不再用于解锁兵种、科技或战略加成。
        /// </summary>
        public static bool FactionHasResource(Faction faction, int resourceKindId, bool includeTrade = false)
        {
            if (faction == null || resourceKindId <= 0) return false;
            foreach (var arch in faction.Architectures)
            {
                if (GetArchitectureResourceFacilityLevel(arch, resourceKindId) >= 1)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 计算双方通商的互补物产明细与我方预计月商税红利（含商路过境折减）
        /// </summary>
        public static void GetTradePairSummary(
            Faction ourFaction,
            Faction partnerFaction,
            bool allied,
            out List<int> exports,
            out List<int> imports,
            out int monthlyFund)
        {
            GetTradePairSummary(ourFaction, partnerFaction, allied, out exports, out imports, out monthlyFund, out _);
        }

        /// <summary>
        /// 计算双方通商的互补物产明细、商路连通状态与我方预计月商税红利
        /// </summary>
        public static void GetTradePairSummary(
            Faction ourFaction,
            Faction partnerFaction,
            bool allied,
            out List<int> exports,
            out List<int> imports,
            out int monthlyFund,
            out TradeRouteInfo route)
        {
            exports = new List<int>();
            imports = new List<int>();
            monthlyFund = 0;
            route = EvaluateTradeRoute(ourFaction, partnerFaction);

            if (ourFaction == null || partnerFaction == null || ourFaction == partnerFaction) return;
            if (ourFaction.IsAlien && partnerFaction.IsAlien) return;

            var ours = GetOwnedResourcesWithMultiplier(ourFaction);
            var theirs = GetOwnedResourcesWithMultiplier(partnerFaction);

            int baseFund = Math.Max(0, Session.Parameters.ResourceTradeBaseFund);
            double raw = 0;

            foreach (var kv in ours)
            {
                if (!theirs.ContainsKey(kv.Key))
                {
                    exports.Add(kv.Key);
                    raw += baseFund * kv.Value;
                }
            }
            foreach (var kv in theirs)
            {
                if (!ours.ContainsKey(kv.Key))
                {
                    imports.Add(kv.Key);
                    raw += baseFund * 0.65;
                }
            }

            exports.Sort();
            imports.Sort();

            if (exports.Count == 0 && imports.Count == 0) return;
            if (!route.IsReachable) return;

            raw *= route.TariffRate;
            if (allied)
            {
                raw *= 1.25;
            }
            monthlyFund = (int)Math.Min(MaxMonthlyFundPerPact, Math.Round(raw));
        }

        /// <summary>
        /// 汇总势力当前所有生效通商协定的月商税总红利、贸易伙伴数与进口物产名称
        /// </summary>
        public static int GetFactionMonthlyTradeIncome(Faction faction, out int activePartnerCount, out List<string> importedResourceNames)
        {
            return GetFactionMonthlyTradeIncome(faction, out activePartnerCount, out _, out importedResourceNames);
        }

        /// <summary>
        /// 汇总势力当前生效通商协定的月商税总红利、畅通伙伴数、断路伙伴数与进口物产名称
        /// </summary>
        public static int GetFactionMonthlyTradeIncome(
            Faction faction,
            out int activePartnerCount,
            out int blockedPartnerCount,
            out List<string> importedResourceNames)
        {
            activePartnerCount = 0;
            blockedPartnerCount = 0;
            importedResourceNames = new List<string>();
            var scenario = Session.Current?.Scenario;
            if (faction == null || scenario == null || faction.ArchitectureCount == 0) return 0;

            long total = 0;
            var importedIds = new HashSet<int>();
            Dictionary<int, double> ours = null;
            foreach (var relation in scenario.GetDiplomaticRelationListByFactionID(faction.ID))
            {
                if (!relation.IsTrading) continue;
                Faction partner = relation.GetDiplomaticFaction(faction.ID);
                if (partner == null || partner.ArchitectureCount == 0 || partner.Capital?.BelongedFaction != partner) continue;

                int hops = FindMinTransitFactions(scenario, faction, partner, ignoreHostility: false);
                if (hops < 0)
                {
                    blockedPartnerCount++;
                    continue;
                }

                activePartnerCount++;
                if (faction.IsAlien && partner.IsAlien) continue;

                ours ??= GetOwnedResourcesWithMultiplier(faction);
                var theirs = GetOwnedResourcesWithMultiplier(partner);
                total += ComputeMonthlyFundFromResources(ours, theirs, GetTariffRate(hops), relation.IsAlliance);
                foreach (int id in theirs.Keys)
                {
                    if (!ours.ContainsKey(id))
                    {
                        importedIds.Add(id);
                    }
                }
            }

            var allKinds = scenario.GameCommonData.AllResourceKinds;
            foreach (int id in importedIds.OrderBy(x => x))
            {
                if (allKinds.TryGetValue(id, out var kind))
                {
                    importedResourceNames.Add(kind.Name);
                }
            }
            return (int)Math.Clamp(total, 0L, int.MaxValue);
        }

        public static string FormatRouteTag(TradeRouteInfo route)
        {
            if (route.IsReachable)
            {
                int pct = (int)Math.Round(route.TariffRate * 100);
                return route.TransitFactions == 0
                    ? $"直连 {pct}%"
                    : $"借道{route.TransitFactions}方 {pct}%";
            }
            return route.Status == TradeRouteStatus.BlockedByHostile
                ? "商路受阻"
                : "过远不可通商";
        }

        /// <summary>
        /// 各类地域资源在外交谈判中的月度战略解锁估值（对应兵种/科技/奇观/战时医疗等解锁权重）
        /// </summary>
        public static double GetResourceStrategicMonthlyValue(int resourceId)
        {
            return resourceId switch
            {
                9 => 1800.0,  // 良马：全势力低价骑兵 + 重骑线 + 骑兵毕业科技
                1 => 1100.0,  // 铁矿：顶阶重步 + 4 项军事科技
                7 => 1100.0,  // 木材：斗舰 + 霹雳车 + 重木构筑减费 + 水械科技
                4 => 1000.0,  // 金银：铜雀台 + 皇宫/奇观造价工期减免
                2 => 850.0,   // 铜矿：顶阶强弩/连弩 + 弩兵科技
                10 => 850.0,  // 生漆：顶阶强弩/连弩 + 弩兵科技
                8 => 750.0,   // 皮革：精锐皮甲/胡骑 + 双毕业科技
                6 => 600.0,   // 茶药：战时犒赏伤兵立愈 50% + 便携药品
                3 => 450.0,   // 官盐：安居乐业 + 高商税
                5 => 450.0,   // 丝绸：安居乐业 + 声望商税
                _ => 300.0
            };
        }

        /// <summary>
        /// 城池拥有的地域资源在领土/割城外交评估中的基础价值加成
        /// </summary>
        public static int GetResourceArchitectureBonus(int resourceId)
        {
            return resourceId switch
            {
                9 => 25000,   // 良马
                4 => 22000,   // 金银
                1 => 18000,   // 铁矿
                7 => 18000,   // 木材
                2 => 15000,   // 铜矿
                10 => 15000,  // 生漆
                8 => 14000,   // 皮革
                3 => 14000,   // 官盐
                5 => 12000,   // 丝绸
                6 => 12000,   // 茶药
                _ => 8000
            };
        }

        /// <summary>
        /// 计算某势力通过本笔通商新获得进口物产的月度战略价值（考虑已通过其他协定进口时的边际递减与二选一替代资源折减）
        /// </summary>
        public static double CalculateImportsStrategicMonthlyValue(Faction receiver, List<int> importIds)
        {
            if (receiver == null || importIds == null || importIds.Count == 0) return 0;

            var owned = GetOwnedResourceIds(receiver);
            var alreadyImported = GetImportedResourceIds(receiver);

            double total = 0;
            foreach (int id in importIds)
            {
                double baseVal = GetResourceStrategicMonthlyValue(id);

                // 若其他有效通商协定已进口该资源，新协定仅按备份冗余估值
                if (alreadyImported.Contains(id))
                {
                    baseVal *= 0.25;
                }
                else
                {
                    // 互补“二选一”解锁对（铜矿2/生漆10、官盐3/丝绸5）：已拥有其一时折减边际解锁权重
                    bool hasPairAlt =
                        (id == 2 && (owned.Contains(10) || alreadyImported.Contains(10)))
                        || (id == 10 && (owned.Contains(2) || alreadyImported.Contains(2)))
                        || (id == 3 && (owned.Contains(5) || alreadyImported.Contains(5)))
                        || (id == 5 && (owned.Contains(3) || alreadyImported.Contains(3)));
                    if (hasPairAlt)
                    {
                        baseVal *= 0.60;
                    }
                }

                total += baseVal;
            }
            return total;
        }

        /// <summary>
        /// 格式化通商互补物产与商路说明（用于外交面板提示）
        /// </summary>
        public static string FormatTradeSummary(Faction ourFaction, Faction partnerFaction, bool allied)
        {
            GetTradePairSummary(ourFaction, partnerFaction, allied, out var exports, out var imports, out int monthly, out var route);
            string routeTag = FormatRouteTag(route);

            if (exports.Count == 0 && imports.Count == 0)
            {
                return $"[{routeTag}] 双方无互补地域物产";
            }

            var allKinds = Session.Current.Scenario.GameCommonData.AllResourceKinds;
            string FormatNames(List<int> ids)
            {
                if (ids.Count == 0) return "无";
                var names = ids
                    .Select(id => allKinds.TryGetValue(id, out ResourceKind k) ? k.Name : id.ToString())
                    .ToList();
                return names.Count <= 4
                    ? string.Join("、", names)
                    : string.Join("、", names.Take(4)) + "等" + names.Count + "种";
            }

            int monthlyFood = ComputeMonthlyTradeFood(monthly);
            string tail = route.IsReachable
                ? $"预估 +{monthly:N0}金 / +{monthlyFood:N0}粮/月"
                : route.Status == TradeRouteStatus.BlockedByHostile
                    ? "需打通沿途关系或通道"
                    : $"超出{MaxTransitFactions}方借道上限";
            return $"[{routeTag}] 出口：{FormatNames(exports)} ｜ 互补：{FormatNames(imports)}（{tail}，纯钱粮收益）";
        }

        /// <summary>
        /// 每月初统一结算全图通商协定：商路畅通时发放都城商税红利并温和提升关系；
        /// 商路被敌国截断时当月暂停收益（不立刻作废），关系跌破中立或失都时自动终止。
        /// </summary>
        public static void SettleMonthlyTrade(GameScenario scenario)
        {
            if (scenario == null) return;
            const int warmupCap = 240;

            foreach (var relation in scenario.DiplomaticRelations.Values)
            {
                if (relation.TradeMonths <= 0) continue;

                Faction f1 = relation.RelationFaction1;
                Faction f2 = relation.RelationFaction2;
                if (f1 == null || f2 == null
                    || f1.Capital == null || f1.Capital.BelongedFaction != f1
                    || f2.Capital == null || f2.Capital.BelongedFaction != f2
                    || (relation.Relation < 0 && !relation.IsAlliance))
                {
                    relation.TradeMonths = 0;
                    continue;
                }

                int hops = FindMinTransitFactions(scenario, f1, f2, ignoreHostility: false);
                if (hops >= 0)
                {
                    if (!(f1.IsAlien && f2.IsAlien))
                    {
                        bool allied = relation.IsAlliance;
                        double tariff = GetTariffRate(hops);
                        var res1 = GetOwnedResourcesWithMultiplier(f1);
                        var res2 = GetOwnedResourcesWithMultiplier(f2);
                        int income1 = ComputeMonthlyFundFromResources(res1, res2, tariff, allied);
                        int income2 = ComputeMonthlyFundFromResources(res2, res1, tariff, allied);
                        int food1 = ComputeMonthlyTradeFood(income1);
                        int food2 = ComputeMonthlyTradeFood(income2);

                        if (income1 > 0)
                        {
                            f1.Capital.IncreaseFund(income1);
                            if (food1 > 0) f1.Capital.IncreaseFood(food1);
                        }
                        if (income2 > 0)
                        {
                            f2.Capital.IncreaseFund(income2);
                            if (food2 > 0) f2.Capital.IncreaseFood(food2);
                        }
                    }

                    if (relation.Relation < warmupCap)
                    {
                        relation.Relation = Math.Min(warmupCap, relation.Relation + MonthlyRelationWarmup);
                    }
                }

                relation.TradeMonths--;
            }
        }
    }
}
