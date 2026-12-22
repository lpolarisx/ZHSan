using GameEnums;
using GameGlobal;
using GameManager;
using GameObjects.PersonDetail;
using GameObjects.SectionDetail;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;

namespace GameObjects.FactionDetail
{
    /// <summary>
    /// 外交条约的月度结算、单方面外交行动、质子/俘虏/联姻/名宝候选查询与状态文本汇总。
    /// 主动缔结的时效性同盟、互不侵犯、军事通行、定期贡赋、共同讨伐、藩属、联姻、质子均在此统一维护。
    /// </summary>
    public static class DiplomacyTreatyHelper
    {
        public const int ConferFee = 20000;
        public const int ConferCooldownMonths = 12;
        public const int HomageFee = 30000;
        public const int HomageCooldownMonths = 12;
        public const int WarBreachPenalty = 15;
        public const int BreachLookbackMonths = 60;

        /// <summary>
        /// 计算某势力当前所有有效定期贡赋条约的每月应付资金总额（作为付款方）
        /// </summary>
        public static int GetMonthlyTributeExpense(Faction faction)
        {
            var scenario = Session.Current?.Scenario;
            if (scenario == null || faction == null || faction.Destroyed) return 0;

            long total = 0;
            foreach (var other in scenario.Factions.Values)
            {
                if (other == null || other.ID == faction.ID || other.Destroyed) continue;
                if (scenario.TryGetDiplomaticRelation(faction.ID, other.ID, out var rel)
                    && rel.HasTribute
                    && rel.TributeFromFactionID == faction.ID)
                {
                    total += rel.TributeMonthlyFund;
                }
            }
            return (int)Math.Clamp(total, 0L, int.MaxValue);
        }

        /// <summary>
        /// 计算某势力当前所有有效定期贡赋条约的每月预计受贡资金总额（作为收款方）
        /// </summary>
        public static int GetMonthlyTributeIncome(Faction faction)
        {
            var scenario = Session.Current?.Scenario;
            if (scenario == null || faction == null || faction.Destroyed) return 0;

            long total = 0;
            foreach (var other in scenario.Factions.Values)
            {
                if (other == null || other.ID == faction.ID || other.Destroyed) continue;
                if (scenario.TryGetDiplomaticRelation(faction.ID, other.ID, out var rel)
                    && rel.HasTribute
                    && rel.TributeFromFactionID == other.ID)
                {
                    total += rel.TributeMonthlyFund;
                }
            }
            return (int)Math.Clamp(total, 0L, int.MaxValue);
        }

        /// <summary>
        /// 统计除都城外其他城池高于保底线（EnoughFund）的可调拨富余资金总额
        /// </summary>
        public static long GetFactionSpareFundExcludingCapital(Faction faction)
        {
            if (faction == null || faction.Destroyed) return 0L;

            long spare = 0L;
            foreach (var arch in faction.Architectures)
            {
                if (arch == null || arch.Abandoned || arch == faction.Capital) continue;
                int surplus = arch.Fund - arch.EnoughFund;
                if (surplus > 0)
                {
                    spare += surplus;
                }
            }
            return spare;
        }

        /// <summary>
        /// 估算某势力在维持常规财政与既有贡赋后，能够持续承付的新增定期贡赋月上限
        /// </summary>
        public static int EstimateMonthlyTributeCapacity(Faction faction, int months = 12)
        {
            if (faction == null || faction.Destroyed || faction.Capital == null) return 0;

            long totalNetFund = 0L;
            long totalSpareFund = 0L;
            foreach (var arch in faction.Architectures)
            {
                if (arch == null || arch.Abandoned) continue;
                totalNetFund += arch.ExpectedNetFund;
                int spare = arch.Fund - arch.EnoughFund;
                if (spare > 0)
                {
                    totalSpareFund += spare;
                }
            }

            int spreadMonths = Math.Max(6, months);
            long capacity = Math.Max(0L, totalNetFund) + totalSpareFund / spreadMonths;
            return (int)Math.Clamp(capacity, 0L, int.MaxValue);
        }

        /// <summary>
        /// 每月初统一结算非经济类外交条约（同盟、互不侵犯、军事通行、联姻、共同讨伐、质子）与冷却。
        /// 定期贡赋与藩属称臣岁贡在各城月度税收与通商红利结算后由 SettleMonthlyEconomicTreaties 统一扣款。
        /// </summary>
        public static void SettleMonthlyTreaties(GameScenario scenario)
        {
            if (scenario == null) return;

            foreach (var relation in scenario.DiplomaticRelations.Values)
            {
                relation.NegotiationCount = 0;
                if (relation.ProposalCooldown > 0) relation.ProposalCooldown--;
                if (relation.AllianceCooldown > 0) relation.AllianceCooldown--;
                if (relation.ConferCooldown > 0) relation.ConferCooldown--;
                if (relation.HomageCooldown > 0) relation.HomageCooldown--;

                Faction f1 = relation.RelationFaction1;
                Faction f2 = relation.RelationFaction2;
                bool bothAlive = f1 != null && f2 != null && f1.ArchitectureCount > 0 && f2.ArchitectureCount > 0;

                if (!bothAlive)
                {
                    relation.AllianceMonths = 0;
                    relation.NonAggressionMonths = 0;
                    relation.MilitaryPassageMonths = 0;
                    relation.MarriageMonths = 0;
                    relation.ClearTribute();
                    relation.ClearJointCampaign();
                    relation.ClearVassal();
                    relation.ClearHostage();
                    continue;
                }

                // 1. 时效性军事同盟倒计时与自然期满
                if (relation.AllianceMonths > 0)
                {
                    if (relation.Relation < 220)
                    {
                        relation.Relation = Math.Min(220, relation.Relation + 2);
                    }
                    relation.AllianceMonths--;
                    if (relation.AllianceMonths == 0)
                    {
                        scenario.AddDiplomacyRecord(f1, f2, "AllianceExpired",
                            $"{f1.Name}与{f2.Name}的军事同盟期满自然解除。");
                        if (scenario.IsPlayer(f1) || scenario.IsPlayer(f2))
                        {
                            Faction other = scenario.IsPlayer(f1) ? f2 : f1;
                            Session.MainGame?.mainGameScreen?.Plugins?.GameRecordPlugin?.AddBranch(
                                scenario.IsPlayer(f1) ? f1 : f2, "BreakDiplomaticRelation", other.Capital?.Position ?? Microsoft.Xna.Framework.Point.Zero);
                        }
                    }
                }

                // 2. 互不侵犯条约
                if (relation.NonAggressionMonths > 0)
                {
                    if (relation.Relation < 150)
                    {
                        relation.Relation = Math.Min(150, relation.Relation + 2);
                    }
                    relation.NonAggressionMonths--;
                    if (relation.NonAggressionMonths == 0)
                    {
                        scenario.AddDiplomacyRecord(f1, f2, "NonAggression",
                            $"{f1.Name}与{f2.Name}的互不侵犯条约期满结束。");
                    }
                }

                // 3. 军事通行（借道）条约
                if (relation.MilitaryPassageMonths > 0)
                {
                    relation.MilitaryPassageMonths--;
                }

                // 4. 联姻纽带
                if (relation.MarriageMonths > 0)
                {
                    if (relation.Relation < 240)
                    {
                        relation.Relation = Math.Min(240, relation.Relation + 3);
                    }
                    relation.MarriageMonths--;
                }

                // 5. 共同讨伐
                if (relation.HasJointCampaign)
                {
                    Faction target = relation.JointCampaignTarget;
                    if (target == null || target.ArchitectureCount == 0)
                    {
                        relation.ClearJointCampaign();
                    }
                    else
                    {
                        relation.JointCampaignMonths--;
                        if (relation.JointCampaignMonths <= 0)
                        {
                            relation.ClearJointCampaign();
                        }
                    }
                }

                // 6. 质子/人质倒计时
                if (relation.HasHostage)
                {
                    Person hostage = relation.HostagePerson;
                    Faction owner = relation.HostageOwner;
                    Faction holder = relation.HostageHolder;
                    if (hostage == null || !hostage.Alive || owner == null || holder == null || hostage.BelongedFaction != owner)
                    {
                        relation.ClearHostage();
                    }
                    else
                    {
                        if (relation.Relation < 200)
                        {
                            relation.Relation = Math.Min(200, relation.Relation + 2);
                        }
                        relation.HostageMonths--;
                        if (relation.HostageMonths <= 0)
                        {
                            string hostageName = hostage.Name;
                            relation.ClearHostage();
                            scenario.AddDiplomacyRecord(owner, holder, "Hostage",
                                $"质子{hostageName}期满，自{holder.Name}安然归返{owner.Name}。");
                        }
                    }
                }
            }

            scenario.RefreshDiplomaticHostageCache();
            ApplyMonthlyHegemonThreat(scenario);
            ApplyMonthlyCoalitionThaw(scenario);
        }

        /// <summary>
        /// 每月初在各城税收、固定支出与通商红利结算完成后，统一扣缴定期贡赋与藩属称臣岁贡，
        /// 避免都城当月税收尚未入账就被误判无力支付而断贡违约。
        /// </summary>
        public static void SettleMonthlyEconomicTreaties(GameScenario scenario)
        {
            if (scenario == null) return;

            foreach (var relation in scenario.DiplomaticRelations.Values)
            {
                if (!relation.HasTribute && !relation.HasVassal) continue;

                Faction f1 = relation.RelationFaction1;
                Faction f2 = relation.RelationFaction2;
                bool bothAlive = f1 != null && f2 != null && !f1.Destroyed && !f2.Destroyed
                    && f1.ArchitectureCount > 0 && f2.ArchitectureCount > 0;
                if (!bothAlive)
                {
                    relation.ClearTribute();
                    relation.ClearVassal();
                    continue;
                }

                // 1. 定期贡赋月度结算
                if (relation.HasTribute)
                {
                    Faction payer = relation.TributePayer;
                    Faction receiver = relation.TributeReceiver;
                    if (payer?.Capital == null || payer.Capital.BelongedFaction != payer
                        || receiver?.Capital == null || receiver.Capital.BelongedFaction != receiver)
                    {
                        relation.ClearTribute();
                    }
                    else
                    {
                        int due = relation.TributeMonthlyFund;
                        int available = payer.Capital.Fund;
                        if (available >= due)
                        {
                            payer.Capital.DecreaseFund(due);
                            receiver.Capital.IncreaseFund(due);
                            if (relation.Relation < 180)
                            {
                                relation.Relation = Math.Min(180, relation.Relation + 2);
                            }
                            relation.TributeMonths--;
                            if (relation.TributeMonths <= 0)
                            {
                                scenario.AddDiplomacyRecord(payer, receiver, "Tribute",
                                    $"{payer.Name}向{receiver.Name}的定期贡赋如期履约完毕。");
                                relation.ClearTribute();
                            }
                        }
                        else if (available >= due / 2)
                        {
                            // 资金吃紧时勉强支付余款，略微降关系但不算彻底毁约
                            payer.Capital.DecreaseFund(available);
                            receiver.Capital.IncreaseFund(available);
                            relation.Worsen(5);
                            relation.TributeMonths--;
                            if (relation.TributeMonths <= 0)
                            {
                                relation.ClearTribute();
                            }
                        }
                        else
                        {
                            // 彻底无力支付视为违约断贡
                            relation.Worsen(30);
                            scenario.AddDiplomacyRecord(payer, receiver, "Betrayal",
                                $"{payer.Name}无力支付对{receiver.Name}的定期贡赋（每月{due:N0}），贡约破裂。",
                                isBreach: true, breakerFactionId: payer.ID);
                            relation.ClearTribute();
                        }
                    }
                }

                // 2. 藩属称臣月度结算
                if (relation.HasVassal)
                {
                    Faction vassal = relation.VassalFaction;
                    Faction overlord = relation.OverlordFaction;
                    if (vassal?.Capital == null || vassal.Capital.BelongedFaction != vassal
                        || overlord?.Capital == null || overlord.Capital.BelongedFaction != overlord)
                    {
                        relation.ClearVassal();
                    }
                    else
                    {
                        int tribute = Math.Clamp((int)(vassal.Capital.Fund * 0.10), 0, 10000);
                        if (tribute > 0)
                        {
                            vassal.Capital.DecreaseFund(tribute);
                            overlord.Capital.IncreaseFund(tribute);
                        }
                        overlord.Reputation += 10;
                        if (relation.Relation < 180)
                        {
                            relation.Relation = Math.Min(180, relation.Relation + 2);
                        }
                        relation.VassalMonths--;
                        if (relation.VassalMonths <= 0)
                        {
                            scenario.AddDiplomacyRecord(vassal, overlord, "Vassal",
                                $"{vassal.Name}向{overlord.Name}的藩属称臣期满结束。");
                            relation.ClearVassal();
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 扩张震慑（吞城/灭国冲击）：当已具规模的势力攻陷敌城或灭掉诸侯时，
        /// 周边 1~2 跳非盟友/非藩属势力立刻感到唇亡齿寒、好感骤降；同盟/藩属豁免，联姻/通商/互不侵犯大幅减免。
        /// </summary>
        public static void ApplyConquestExpansionShock(
            GameScenario scenario,
            Faction conqueror,
            Faction formerOwner,
            Architecture conqueredCity,
            bool factionDestroyed)
        {
            var cfg = FactionScaleHelper.Diplomacy;
            if (!cfg.Enabled || scenario == null || conqueror == null || conqueror.IsAlien) return;
            if (formerOwner == null || formerOwner == conqueror) return;
            if (conqueror.ArchitectureCount < cfg.ExpansionShockMinArchs) return;

            int baseShock = cfg.ExpansionShockCaptureBase;
            if (conqueredCity != null && (conqueredCity.IsImportant || conqueredCity.IsRegionCore))
            {
                baseShock += 15;
            }
            baseShock += Math.Min(25, Math.Max(0, conqueror.ArchitectureCount - cfg.ExpansionShockMinArchs) * 2);
            if (factionDestroyed)
            {
                baseShock += cfg.ExpansionShockDestroyFactionBonus;
            }

            var hop1 = new HashSet<Faction>(conqueror.GetAdjecentFactions());
            if (conqueredCity != null)
            {
                foreach (var n in conqueredCity.AIAllLinkNodes.Values)
                {
                    if (n.Level > 1) break;
                    var f = n.A?.BelongedFaction;
                    if (f != null && f != conqueror && !f.Destroyed) hop1.Add(f);
                }
            }
            var hop2 = new HashSet<Faction>(hop1);
            foreach (var n in hop1)
            {
                if (n == null || n.Destroyed) continue;
                foreach (var n2 in n.GetAdjecentFactions())
                {
                    if (n2 != null && n2 != conqueror && !n2.Destroyed) hop2.Add(n2);
                }
            }

            var shockedNames = new List<string>();
            foreach (var other in hop2)
            {
                if (other == null || other == conqueror || other == formerOwner || other.Destroyed || other.IsAlien) continue;
                if (!scenario.TryGetDiplomaticRelation(conqueror.ID, other.ID, out var rel)) continue;

                // 盟友与本方藩属豁免扩张震慑，让经营盟友/收藩具备实打实的战略回报
                if (rel.IsAlliance || (rel.HasVassal && rel.VassalFactionID == other.ID)) continue;

                double mult = hop1.Contains(other) ? 1.0 : Math.Clamp(cfg.ExpansionShockTwoHopFactor, 0.1f, 1.0f);
                if (rel.HasMarriage || rel.IsTrading || rel.IsNonAggression)
                {
                    mult *= Math.Clamp(cfg.ExpansionShockTreatyReliefFactor, 0f, 1f);
                }

                // 若对方原本就敌视被吞势力且自身体量不弱于征服者太多，略减震慑（敌之敌缓冲）
                int relToVictim = scenario.GetDiplomaticRelation(other.ID, formerOwner.ID);
                if (relToVictim < -150 && conqueror.Power < other.Power * 1.5 && !factionDestroyed)
                {
                    mult *= 0.55;
                }

                int drop = (int)Math.Round(baseShock * mult);
                if (drop <= 0) continue;

                rel.Relation = Math.Max(-2500, rel.Relation - drop);
                if (hop1.Contains(other) && drop >= 25)
                {
                    shockedNames.Add(other.Name);
                }
            }

            if (shockedNames.Count > 0 && (factionDestroyed || scenario.IsPlayer(conqueror)))
            {
                string cityName = conqueredCity?.Name ?? "重镇";
                string deed = factionDestroyed ? $"攻克{cityName}并灭亡{formerOwner.Name}" : $"攻克{formerOwner.Name}重镇{cityName}";
                string affected = shockedNames.Count <= 3
                    ? string.Join("、", shockedNames)
                    : $"{string.Join("、", shockedNames.Take(3))}等{shockedNames.Count}国";
                string msg = $"【天下震动】{conqueror.Name}{deed}，威势日炽，{affected}深感唇亡齿寒，戒心骤起！";
                scenario.YearTable.addTableEntry(scenario.Date, new List<Faction> { conqueror }, msg, global: factionDestroyed);
            }
        }

        /// <summary>
        /// 霸权戒心：超大势力（达到 HegemonMinArchs）会对周边 2 跳内非盟友、非藩属势力产生持续戒心；
        /// 对历史虚高好感（如早年共同讨董攒下的 +1000）按比例加速降温，促使诸侯随霸主扩张自然清醒转向制衡。
        /// </summary>
        private static void ApplyMonthlyHegemonThreat(GameScenario scenario)
        {
            var cfg = FactionScaleHelper.Diplomacy;
            if (!cfg.Enabled || scenario == null) return;

            var hegemons = scenario.Factions.Values
                .Where(f => f != null && !f.Destroyed && !f.IsAlien && f.ArchitectureCount >= cfg.HegemonMinArchs)
                .ToList();
            if (hegemons.Count == 0) return;

            foreach (var hegemon in hegemons)
            {
                int excess = hegemon.ArchitectureCount - cfg.HegemonMinArchs;
                int decay = 2 + Math.Min(4, excess / 3);
                if (hegemon.guanjue >= 12) decay += 1;
                if ((hegemon.Leader?.Karma ?? 0) < 0) decay += 1;
                decay = Math.Clamp(decay, 2, 7);

                var hop1 = new HashSet<Faction>(hegemon.GetAdjecentFactions());
                var hop2 = new HashSet<Faction>(hop1);
                foreach (var n in hop1)
                {
                    if (n == null || n.Destroyed) continue;
                    foreach (var n2 in n.GetAdjecentFactions()) hop2.Add(n2);
                }

                foreach (var other in hop2)
                {
                    if (other == null || other == hegemon || other.Destroyed || other.IsAlien) continue;
                    if (!scenario.TryGetDiplomaticRelation(hegemon.ID, other.ID, out var rel)) continue;
                    if (rel.IsAlliance || rel.HasVassal) continue;

                    bool softTreaty = rel.HasMarriage || rel.IsTrading || rel.IsNonAggression;
                    if (softTreaty && rel.Relation <= cfg.HegemonHighRelationCoolThreshold) continue;
                    if (rel.Relation <= cfg.HegemonThreatFloorRelation) continue;

                    bool isHop1 = hop1.Contains(other);
                    int step = isHop1 ? decay : Math.Max(1, decay / 2);

                    // 历史虚高好感（如 +600~+1300）按比例自然冷却，避免几十年前的老好感锁死霸权博弈
                    if (rel.Relation > cfg.HegemonHighRelationCoolThreshold && cfg.HegemonHighRelationCoolRate > 0f)
                    {
                        float coolRate = isHop1 ? cfg.HegemonHighRelationCoolRate : cfg.HegemonHighRelationCoolRate * 0.5f;
                        if (softTreaty) coolRate *= 0.35f;
                        int coolExtra = (int)Math.Ceiling((rel.Relation - cfg.HegemonHighRelationCoolThreshold) * coolRate);
                        step = softTreaty ? Math.Max(1, coolExtra) : (step + coolExtra);
                    }

                    int floor = softTreaty ? cfg.HegemonHighRelationCoolThreshold : cfg.HegemonThreatFloorRelation;
                    rel.Relation = Math.Max(floor, rel.Relation - step);
                }
            }
        }

        /// <summary>
        /// 弃嫌合纵：当周边出现崛起大霸主时，同处其 2 跳威胁圈内且未向其称臣/结盟的诸侯每月自动化解前嫌、回暖关系，
        /// 并在局势吃紧时优先彼此停战止戈，逐步走向互不侵犯、军事同盟与联合讨伐。
        /// </summary>
        private static void ApplyMonthlyCoalitionThaw(GameScenario scenario)
        {
            var cfg = FactionScaleHelper.Diplomacy;
            if (!cfg.Enabled || !cfg.CoalitionThawEnabled || scenario == null) return;

            var activeFactions = scenario.Factions.Values
                .Where(f => f != null && !f.Destroyed && !f.IsAlien && f.ArchitectureCount > 0)
                .ToList();
            if (activeFactions.Count < 3) return;

            var hegemons = activeFactions
                .Where(f => f.ArchitectureCount >= cfg.HegemonMinArchs)
                .OrderByDescending(f => f.Power)
                .ToList();
            if (hegemons.Count == 0) return;

            Faction topPowerFaction = activeFactions.OrderByDescending(f => f.Power).FirstOrDefault();

            // 预计算每个霸主的 1 跳 / 2 跳覆盖集，避免 O(N^3) 重复扫描邻接图
            var hegemonHop1 = new Dictionary<int, HashSet<Faction>>();
            var hegemonHop2 = new Dictionary<int, HashSet<Faction>>();
            foreach (var h in hegemons)
            {
                var h1 = new HashSet<Faction>(h.GetAdjecentFactions().Where(x => x != null && !x.Destroyed));
                var h2 = new HashSet<Faction>(h1);
                foreach (var mid in h1)
                {
                    foreach (var n2 in mid.GetAdjecentFactions())
                    {
                        if (n2 != null && !n2.Destroyed && n2 != h) h2.Add(n2);
                    }
                }
                hegemonHop1[h.ID] = h1;
                hegemonHop2[h.ID] = h2;
            }

            int autoTrucesThisMonth = 0;
            for (int i = 0; i < activeFactions.Count; i++)
            {
                Faction a = activeFactions[i];
                for (int j = i + 1; j < activeFactions.Count; j++)
                {
                    Faction b = activeFactions[j];
                    if (a.Leader != null && b.Leader != null && (a.Leader.Hates(b.Leader) || b.Leader.Hates(a.Leader)))
                    {
                        continue;
                    }

                    // 查找同时威慑 A 与 B 的最大共同霸主
                    Faction threatHegemon = null;
                    foreach (var h in hegemons)
                    {
                        if (h == a || h == b) continue;
                        var h1 = hegemonHop1[h.ID];
                        var h2 = hegemonHop2[h.ID];
                        if (!h2.Contains(a) || !h2.Contains(b)) continue;
                        if (!h1.Contains(a) && !h1.Contains(b)) continue; // 至少一方与霸主直接接壤

                        if (scenario.TryGetDiplomaticRelation(h.ID, a.ID, out var ra))
                        {
                            if (ra.IsAlliance || (ra.HasVassal && ra.VassalFactionID == a.ID) || ra.Relation >= 200) continue;
                        }
                        if (scenario.TryGetDiplomaticRelation(h.ID, b.ID, out var rb))
                        {
                            if (rb.IsAlliance || (rb.HasVassal && rb.VassalFactionID == b.ID) || rb.Relation >= 200) continue;
                        }

                        bool ratioThreat = h.Power >= a.Power * cfg.CoalitionThawPowerRatio
                            && h.Power >= b.Power * cfg.CoalitionThawPowerRatio;
                        bool superpowerThreat = h == topPowerFaction
                            && h.ArchitectureCount >= cfg.HegemonMinArchs + 4
                            && h.Power >= a.Power * 0.90
                            && h.Power >= b.Power * 0.90;
                        if (!ratioThreat && !superpowerThreat) continue;

                        threatHegemon = h;
                        break;
                    }

                    if (threatHegemon == null) continue;
                    if (!scenario.TryGetDiplomaticRelation(a.ID, b.ID, out var rel)) continue;

                    bool directlyAttacked = a.IsAttackedBy(threatHegemon) || b.IsAttackedBy(threatHegemon);

                    // 1) 逐月弃嫌回暖：积怨越深按比例化解越快，同时受上限封顶
                    if (rel.Relation < cfg.CoalitionThawCapRelation)
                    {
                        double gain = cfg.CoalitionThawBaseMonthlyGain;
                        if (rel.Relation < 0)
                        {
                            gain += (-rel.Relation) * cfg.CoalitionThawNegDecayRate;
                        }
                        if (directlyAttacked)
                        {
                            gain *= 1.4;
                        }
                        if (a.adjacentTo(b))
                        {
                            gain *= 1.15;
                        }
                        int step = Math.Max(1, (int)Math.Round(gain));
                        rel.Relation = Math.Min(cfg.CoalitionThawCapRelation, rel.Relation + step);
                    }

                    // 2) 面临大霸主威胁的相邻 AI 诸侯若仍在内斗，按概率主动停战止戈、转向一致对外
                    if (autoTrucesThisMonth < 2
                        && !scenario.IsPlayer(a) && !scenario.IsPlayer(b)
                        && a.adjacentTo(b)
                        && !rel.IsPeaceTreatyActive
                        && rel.Truce <= 0
                        && rel.Relation >= -260
                        && (directlyAttacked || threatHegemon.ArchitectureCount >= cfg.HegemonMinArchs + 2))
                    {
                        int truceChance = directlyAttacked
                            ? Math.Min(80, cfg.CoalitionAutoTruceChance + 20)
                            : cfg.CoalitionAutoTruceChance;
                        if (GameObject.GetChance(truceChance))
                        {
                            rel.Truce = 180;
                            autoTrucesThisMonth++;
                            if (scenario.IsPlayer(threatHegemon) || threatHegemon == topPowerFaction)
                            {
                                string msg = $"【弃嫌止戈】迫于{threatHegemon.Name}日盛之势，{a.Name}与{b.Name}暂释前嫌、停战百八十日，共商抗衡之策。";
                                scenario.AddDiplomacyRecord(a, b, "CoalitionTruce", msg);
                                scenario.YearTable.addTableEntry(scenario.Date, new List<Faction> { a, b, threatHegemon }, msg, global: scenario.IsPlayer(threatHegemon));
                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 若质子原属方背盟或宣战，留质方立即扣押质子为俘虏并清除质子条约
        /// </summary>
        public static void HandleHostageOnBetrayal(Faction betrayer, DiplomaticRelation relation)
        {
            if (relation == null || !relation.HasHostage) return;

            Person hostage = relation.HostagePerson;
            Faction owner = relation.HostageOwner;
            Faction holder = relation.HostageHolder;
            relation.ClearHostage();
            Session.Current?.Scenario?.RefreshDiplomaticHostageCache();

            if (hostage == null || !hostage.Alive || holder?.Capital == null) return;

            if (owner == betrayer && hostage.BelongedFaction == owner)
            {
                // 质子所属方背约，质子被留质方当场扣押为俘虏
                hostage.LocationTroop = null;
                hostage.LocationArchitecture = holder.Capital;
                Captive.Create(hostage, holder);
                if (betrayer.Leader != null)
                {
                    hostage.AdjustRelation(betrayer.Leader, -20f, -6);
                }
                Session.Current.Scenario.AddDiplomacyRecord(betrayer, holder, "Hostage",
                    $"{betrayer.Name}背约，在{holder.Name}为质的{hostage.Name}被当场扣押为俘！",
                    isBreach: true, breakerFactionId: betrayer.ID);
            }
        }

        /// <summary>
        /// 正式宣战（若双方签有停战、互不侵犯或借道条约，则属于撕毁条约宣战并承担毁约惩罚）
        /// </summary>
        public static string ExecuteDeclareWar(Faction declarer, DiplomaticRelation relation)
        {
            if (declarer == null || relation == null) return null;
            Faction target = relation.GetDiplomaticFaction(declarer.ID);
            if (target == null) return null;
            if (relation.IsAlliance) return "双方尚在同盟中，须先解除同盟。";

            bool breach = relation.Truce > 0 || relation.IsNonAggression || relation.IsMilitaryPassage || relation.HasVassal;
            relation.Truce = 0;
            relation.NonAggressionMonths = 0;
            relation.MilitaryPassageMonths = 0;
            relation.TradeMonths = 0;
            relation.ClearTribute();
            relation.ClearJointCampaign();
            relation.ClearVassal();
            HandleHostageOnBetrayal(declarer, relation);

            relation.Relation = Math.Min(relation.Relation - 100, -150);
            target.Leader?.AdjustRelation(declarer.Leader, -18f, -6);

            if (breach)
            {
                declarer.Leader?.DecreaseKarma(4);
                foreach (var other in Session.Current.Scenario.GetDiplomaticRelationListByFactionID(declarer.ID))
                {
                    if (other != relation)
                    {
                        other.Worsen(WarBreachPenalty);
                    }
                }
                Session.Current.Scenario.AddDiplomacyRecord(declarer, target, "Betrayal",
                    $"{declarer.Name}撕毁和平条约，向{target.Name}强行宣战！天下侧目。",
                    isBreach: true, breakerFactionId: declarer.ID);
                return $"已撕毁条约向{target.Name}宣战！君主德行受损，天下诸侯对我方关系下降 {WarBreachPenalty}。";
            }

            Session.Current.Scenario.AddDiplomacyRecord(declarer, target, "War",
                $"{declarer.Name}正式向{target.Name}宣战，两军陈兵疆场。");
            return $"已正式向{target.Name}宣战，双方进入交战敌对状态。";
        }

        /// <summary>
        /// 主动终止物产通商协定（释放通商席位）
        /// </summary>
        public static string ExecuteCancelTrade(Faction actor, DiplomaticRelation relation)
        {
            if (actor == null || relation == null || !relation.IsTrading) return null;
            Faction target = relation.GetDiplomaticFaction(actor.ID);
            relation.TradeMonths = 0;
            relation.Worsen(10);
            Session.Current.Scenario.AddDiplomacyRecord(actor, target, "Trade",
                $"{actor.Name}主动终止了与{target?.Name}的物产通商协定。");
            return $"已终止与{target?.Name}的物产通商协定，双方关系下降 10。";
        }

        /// <summary>
        /// 提前撤销互不侵犯条约
        /// </summary>
        public static string ExecuteCancelNonAggression(Faction actor, DiplomaticRelation relation)
        {
            if (actor == null || relation == null || !relation.IsNonAggression) return null;
            Faction target = relation.GetDiplomaticFaction(actor.ID);
            relation.NonAggressionMonths = 0;
            relation.Worsen(35);
            actor.Leader?.DecreaseKarma(2);
            foreach (var other in Session.Current.Scenario.GetDiplomaticRelationListByFactionID(actor.ID))
            {
                if (other != relation) other.Worsen(8);
            }
            Session.Current.Scenario.AddDiplomacyRecord(actor, target, "Betrayal",
                $"{actor.Name}提前废除了与{target?.Name}的互不侵犯条约。",
                isBreach: true, breakerFactionId: actor.ID);
            return $"已撤销与{target?.Name}的互不侵犯条约，双方关系下降 35，各势力好感下降 8。";
        }

        /// <summary>
        /// 提前取消军事通行（借道）条约
        /// </summary>
        public static string ExecuteCancelPassage(Faction actor, DiplomaticRelation relation)
        {
            if (actor == null || relation == null || !relation.IsMilitaryPassage) return null;
            Faction target = relation.GetDiplomaticFaction(actor.ID);
            relation.MilitaryPassageMonths = 0;
            relation.Worsen(15);
            Session.Current.Scenario.AddDiplomacyRecord(actor, target, "MilitaryPassage",
                $"{actor.Name}取消了与{target?.Name}的军事通行（借道）协定。");
            return $"已取消与{target?.Name}的军事通行协定，双方关系下降 15。";
        }

        /// <summary>
        /// 解除藩属关系（宗主主动放归不毁约，藩属反叛独立则关系大跌）
        /// </summary>
        public static string ExecuteCancelVassal(Faction actor, DiplomaticRelation relation)
        {
            if (actor == null || relation == null || !relation.HasVassal) return null;
            Faction target = relation.GetDiplomaticFaction(actor.ID);
            bool actorIsVassal = relation.VassalFactionID == actor.ID;
            relation.ClearVassal();
            if (actorIsVassal)
            {
                relation.Worsen(80);
                actor.Leader?.DecreaseKarma(2);
                Session.Current.Scenario.AddDiplomacyRecord(actor, target, "Betrayal",
                    $"{actor.Name}不再向{target?.Name}称臣，自立脱藩！",
                    isBreach: true, breakerFactionId: actor.ID);
                return $"已脱离{target?.Name}藩属自立！双方关系骤降 80。";
            }
            else
            {
                relation.Worsen(10);
                Session.Current.Scenario.AddDiplomacyRecord(actor, target, "Vassal",
                    $"{actor.Name}主动解除了对{target?.Name}的藩属约束。");
                return $"已解除{target?.Name}的藩属地位。";
            }
        }

        /// <summary>
        /// 颁诏册封：挟天子或已称帝势力对诸侯颁赐官爵，换取好感与声望
        /// </summary>
        public static string GetConferBlocker(Architecture sourceArch, DiplomaticRelation relation)
        {
            if (sourceArch?.BelongedFaction == null || relation == null) return "无有效势力。";
            Faction actor = sourceArch.BelongedFaction;
            Faction target = relation.GetDiplomaticFaction(actor.ID);
            if (target == null) return "目标势力不存在。";
            if (!CanFactionConfer(actor)) return "须拥立天子或已称帝，方可颁诏册封诸侯。";
            if (target.IsAlien) return "无法册封异族势力。";
            if (IsFactionEmperor(target)) return "对方已称帝，不接受册封。";
            if (relation.Relation < -50) return "双方关系过于敌对（需 ≥ -50），对方不肯受封。";
            if (relation.ConferCooldown > 0) return $"近期已册封过对方，{relation.ConferCooldown}个月后方可再封。";
            if (sourceArch.Fund < ConferFee) return $"本城资金不足（需 {ConferFee:N0}）。";
            return null;
        }

        public static string ExecuteConferTitle(Architecture sourceArch, DiplomaticRelation relation)
        {
            string blocker = GetConferBlocker(sourceArch, relation);
            if (blocker != null) return blocker;

            Faction actor = sourceArch.BelongedFaction;
            Faction target = relation.GetDiplomaticFaction(actor.ID);
            sourceArch.DecreaseFund(ConferFee);
            relation.Relation += 40;
            relation.ConferCooldown = ConferCooldownMonths;
            actor.Reputation += 200;
            target.Reputation += 100;
            target.Leader?.AdjustRelation(actor.Leader, 10f, 4);
            actor.Leader?.AdjustRelation(target.Leader, 6f, 2);

            Session.Current.Scenario.AddDiplomacyRecord(actor, target, "Confer",
                $"{actor.Name}奉诏册封{target.Name}官爵，双方关系+40，{actor.Name}声望+200。");
            return $"已颁诏册封{target.Name}！双方关系 +40（现为 {relation.Relation}），我方声望 +200。";
        }

        /// <summary>
        /// 尊奉拥立（奉旨进贡）：向挟天子的势力上表朝廷进贡，获得朝廷贡献度与声望并改善关系
        /// </summary>
        public static string GetHomageBlocker(Architecture sourceArch, DiplomaticRelation relation)
        {
            if (sourceArch?.BelongedFaction == null || relation == null) return "无有效势力。";
            Faction actor = sourceArch.BelongedFaction;
            Faction target = relation.GetDiplomaticFaction(actor.ID);
            if (target == null) return "目标势力不存在。";
            if (actor.IsAlien) return "异族势力无法向汉室朝廷上表进贡。";
            if (IsFactionEmperor(actor)) return "我方已称帝，无须再奉他朝天子。";
            if (!target.HasEmperor()) return "对方并未拥立天子。";
            if (relation.Relation < -100) return "双方关系过于敌对（需 ≥ -100），使者难以入朝。";
            if (relation.HomageCooldown > 0) return $"近期已上表进贡，{relation.HomageCooldown}个月后方可再进表。";
            if (sourceArch.Fund < HomageFee) return $"本城资金不足（需 {HomageFee:N0}）。";
            return null;
        }

        public static string ExecutePayHomage(Architecture sourceArch, DiplomaticRelation relation)
        {
            string blocker = GetHomageBlocker(sourceArch, relation);
            if (blocker != null) return blocker;

            Faction actor = sourceArch.BelongedFaction;
            Faction target = relation.GetDiplomaticFaction(actor.ID);
            sourceArch.DecreaseFund(HomageFee);
            target.Capital?.IncreaseFund(HomageFee / 2);
            actor.chaotinggongxiandu += 300;
            actor.Reputation += 150;
            relation.Relation += 25;
            relation.HomageCooldown = HomageCooldownMonths;

            Session.Current.Scenario.AddDiplomacyRecord(actor, target, "Homage",
                $"{actor.Name}向{target.Name}朝廷上表尊奉进贡，获朝廷贡献+300、声望+150，双方关系+25。");
            return $"已向{target.Name}上表尊奉天子！朝廷贡献 +300，声望 +150，双方关系 +25（现为 {relation.Relation}）。";
        }

        public static bool IsFactionEmperor(Faction faction)
        {
            if (faction == null) return false;
            var allTitles = Session.Current?.Scenario?.GameCommonData?.AllOfficialTitleKinds;
            return allTitles != null && allTitles.Count > 0 && faction.guanjue >= allTitles.Count - 1;
        }

        public static bool CanFactionConfer(Faction faction)
        {
            if (faction == null || faction.IsAlien) return false;
            return faction.HasEmperor() || IsFactionEmperor(faction);
        }

        /// <summary>
        /// 关系值对应的好感等级（与是否结盟完全独立）
        /// </summary>
        public static string GetRelationTierText(int relation)
        {
            if (relation >= 200) return "亲密";
            if (relation > 0) return "友好";
            if (relation == 0) return "中立";
            if (relation > -200) return "不睦";
            return "敌对";
        }

        /// <summary>
        /// 顶栏条约状态标签（对照参考图：非交战 | 未结盟 | 未通商，或显示当前生效条约）
        /// </summary>
        public static List<string> GetHeaderStatusTags(DiplomaticRelation relation, Faction viewer)
        {
            var tags = new List<string>();
            if (relation == null) return tags;

            Faction other = viewer != null ? relation.GetDiplomaticFaction(viewer.ID) : null;
            bool atWar = other != null && viewer != null && !relation.IsPeaceTreatyActive
                && (relation.Relation <= -100 || viewer.IsAttackedBy(other) || other.IsAttackedBy(viewer));

            if (relation.Truce > 0)
            {
                tags.Add($"停战{relation.Truce}天");
            }
            else if (atWar)
            {
                tags.Add("交战中");
            }
            else
            {
                tags.Add("非交战");
            }

            tags.Add(relation.IsAlliance ? $"同盟{relation.AllianceMonths}月" : "未结盟");
            tags.Add(relation.IsTrading ? $"通商{relation.TradeMonths}月" : "未通商");

            if (relation.IsNonAggression) tags.Add($"互不侵犯{relation.NonAggressionMonths}月");
            if (relation.IsMilitaryPassage) tags.Add($"借道{relation.MilitaryPassageMonths}月");
            if (relation.HasMarriage) tags.Add("联姻");
            if (relation.HasTribute)
            {
                tags.Add(viewer != null && relation.TributeFromFactionID == viewer.ID
                    ? $"纳贡{relation.TributeMonths}月"
                    : $"受贡{relation.TributeMonths}月");
            }
            if (relation.HasVassal)
            {
                tags.Add(viewer != null && relation.VassalFactionID == viewer.ID ? "称臣中" : "藩属");
            }
            if (relation.HasJointCampaign && relation.JointCampaignTarget != null)
            {
                tags.Add($"共讨{relation.JointCampaignTarget.Name}");
            }
            if (relation.HasHostage)
            {
                tags.Add("质子");
            }
            return tags;
        }

        /// <summary>
        /// 卡片上的精简条约角标（最多2~3字）
        /// </summary>
        public static string GetCardBadgeText(DiplomaticRelation relation)
        {
            if (relation == null) return "";
            var parts = new List<string>();
            if (relation.IsAlliance) parts.Add("盟");
            if (relation.Truce > 0) parts.Add("停");
            if (relation.IsNonAggression) parts.Add("和");
            if (relation.IsMilitaryPassage) parts.Add("道");
            if (relation.IsTrading) parts.Add("商");
            if (relation.HasMarriage) parts.Add("姻");
            if (relation.HasVassal) parts.Add("藩");
            if (relation.HasTribute) parts.Add("贡");
            return parts.Count == 0 ? "" : string.Join("·", parts.Take(3));
        }

        /// <summary>
        /// 势力信誉评级文字
        /// </summary>
        public static string GetCreditText(int breachCount)
        {
            if (breachCount <= 0) return "守信";
            if (breachCount == 1) return "微瑕";
            if (breachCount == 2) return "失信";
            return "背信弃义";
        }

        /// <summary>
        /// 获取 holder 关押的属于 victim 的俘虏列表
        /// </summary>
        public static List<Captive> GetCaptivesHeldBy(Faction holder, Faction victim)
        {
            if (holder == null || victim == null) return new List<Captive>();
            return holder.Captives
                .Where(c => c != null && c.CaptiveFaction == victim && c.CaptivePerson != null && c.CaptivePerson.Alive)
                .OrderByDescending(c => c.CaptivePerson == victim.Leader ? 1 : 0)
                .ThenByDescending(c => c.Merit)
                .ToList();
        }

        /// <summary>
        /// 获取势力君主当前持有的可用于外交赠予/索取的名宝列表
        /// </summary>
        public static List<Treasure> GetTradableTreasures(Faction faction)
        {
            if (faction?.Leader?.Treasures == null) return new List<Treasure>();
            return faction.Leader.Treasures
                .Where(t => t != null && t.Available)
                .OrderByDescending(t => t.Worth)
                .ToList();
        }

        /// <summary>
        /// 获取可派往他国为质的候选武将（非君主、健在、非女官、非正在为质、未在外出/被俘）
        /// </summary>
        public static List<Person> GetEligibleHostageCandidates(Faction owner)
        {
            if (owner == null) return new List<Person>();
            return owner.Persons
                .Where(p => p != null && p.Alive && p != owner.Leader && !p.NvGuan
                    && p.Status == PersonStatus.Normal && !p.IsDiplomaticHostage
                    && p.LocationArchitecture != null && p.LocationTroop == null)
                .OrderByDescending(p => p.ID == owner.PrinceID ? 1 : 0)
                .ThenByDescending(p => p.Merit)
                .ToList();
        }

        /// <summary>
        /// 计算外交联姻礼金（高于普通赐婚费用 MakeMarriageCost）：
        /// - 宗室联姻：1.5 倍普通赐婚费（保底 12,000），由提议方承担；
        /// - 我方迎娶对方女将（我方男×对方女）：君主迎娶 3 倍（保底 24,000），普通武将迎娶 2 倍（保底 16,000），成交后作为聘礼归对方都城；
        /// - 我方嫁女和亲（我方女×对方男）：0（我方出嫁女将作为高价值谈判筹码，免付礼金）。
        /// </summary>
        public static int GetMarriageBetrothalFee(Faction source, Person sourcePerson, Faction target, Person targetPerson)
        {
            int baseCost = Math.Max(8000, Session.Parameters?.MakeMarriageCost ?? 8000);
            if (sourcePerson == null || targetPerson == null)
            {
                return Math.Max(12000, (int)Math.Round(baseCost * 1.5));
            }
            if (!sourcePerson.Sex && targetPerson.Sex)
            {
                bool isLeaderGroom = source != null && sourcePerson == source.Leader;
                return isLeaderGroom
                    ? Math.Max(24000, baseCost * 3)
                    : Math.Max(16000, baseCost * 2);
            }
            return 0;
        }

        /// <summary>
        /// 判断单个人物当前是否具备参与外交联姻的基础资格（全势力在任武将，含男君主，排除女君主出嫁、质子、出征/移动中与后宫妃嫔）
        /// </summary>
        public static bool IsPersonEligibleForMarriage(Person p, Faction faction)
        {
            if (p == null || faction == null || !p.Alive || p.BelongedFaction != faction) return false;
            if (p.Status != PersonStatus.Normal || p.IsDiplomaticHostage || p.LocationTroop != null
                || p.LocationArchitecture == null || p.OutsideTask != OutsideTaskKind.无)
            {
                return false;
            }
            if (Session.GlobalVariables.PersonNaturalDeath == true)
            {
                if (p.Age < 16) return false;
                if (p.Sex && p.Age >= 50) return false;
            }
            if (p.Sex)
            {
                // 女性将嫁入男方势力：不可为势力君主，且必须未婚
                return !p.IsFactionLeader && p.Spouse == null;
            }
            // 男性留在己方势力：未婚，或为已开启后宫的势力君主（可纳妃入后宫）
            return p.Spouse == null || (p == faction.Leader && faction.hougongValid);
        }

        /// <summary>
        /// 校验两名跨势力人物是否可以合法缔结外交联姻（复用 isLegalFeiZi 的异性、血缘与年龄规则，并检验互不厌恶及身份约束）
        /// </summary>
        public static bool CanMarryDiplomatically(Person src, Faction srcFaction, Person dst, Faction dstFaction, out string reason)
        {
            reason = null;
            if (src == null || dst == null || srcFaction == null || dstFaction == null || srcFaction == dstFaction)
            {
                reason = "所选婚配人选或势力有误。";
                return false;
            }
            if (src == dst)
            {
                reason = "不可与同一人议亲。";
                return false;
            }
            if (!IsPersonEligibleForMarriage(src, srcFaction))
            {
                reason = $"{src.Name}眼下不便议亲（须在城闲暇、未出征亦未为质，且适婚）。";
                return false;
            }
            if (!IsPersonEligibleForMarriage(dst, dstFaction))
            {
                reason = $"{dst.Name}眼下不便议亲（须在城闲暇、未出征亦未为质，且适婚）。";
                return false;
            }
            if (src.Sex == dst.Sex)
            {
                reason = "须择一男一女方能结亲。";
                return false;
            }
            if (src.HasLooseStrainTo(dst) || dst.HasLooseStrainTo(src))
            {
                reason = $"{src.Name}与{dst.Name}乃同宗近亲，依礼不可通婚。";
                return false;
            }
            if (!src.isLegalFeiZi(dst) || !dst.isLegalFeiZi(src))
            {
                reason = $"{src.Name}与{dst.Name}年岁未合，难以结亲。";
                return false;
            }
            if (src.Hates(dst) || dst.Hates(src))
            {
                reason = $"{src.Name}与{dst.Name}素有嫌隙，不愿结亲。";
                return false;
            }
            Person bride = src.Sex ? src : dst;
            Person groom = !src.Sex ? src : dst;
            Faction groomFaction = !src.Sex ? srcFaction : dstFaction;
            if (bride.IsFactionLeader)
            {
                reason = $"{bride.Name}乃一国之主，不便远嫁他邦。";
                return false;
            }
            if (bride.Spouse != null)
            {
                reason = $"{bride.Name}已有所适，不可再嫁。";
                return false;
            }
            if (groom.Spouse != null && !(groom == groomFaction.Leader && groomFaction.hougongValid))
            {
                reason = $"{groom.Name}已有正室，不便再娶。";
                return false;
            }
            return true;
        }

        private static int GetMarriagePriorityRank(Person p, Faction faction)
        {
            if (p == null || faction == null) return 0;
            if (p == faction.Leader) return 5;
            if (p.ID == faction.PrinceID) return 4;
            if (faction.Leader != null && p.HasCloseStrainTo(faction.Leader)) return 3;
            if (faction.Leader != null && p.HasLooseStrainTo(faction.Leader)) return 2;
            return 1;
        }

        private static int GetPersonAbilitySum(Person p)
        {
            return p == null ? 0 : p.Command + p.Strength + p.Intelligence + p.Politics + p.Glamour;
        }

        public const int MaxMarriageCandidateDisplay = 10;

        /// <summary>
        /// 获取人物在联姻界面中的简洁身份标签（不含重复性别字样）
        /// </summary>
        public static string GetMarriageRoleTag(Person p, Faction faction)
        {
            if (p == null || faction == null) return "武将";
            if (p == faction.Leader) return p.Spouse != null ? "君主·可纳后宫" : "君主";
            if (p.ID == faction.PrinceID) return "储君";
            if (faction.Leader != null && p.HasCloseStrainTo(faction.Leader)) return "宗室至亲";
            if (faction.Leader != null && p.HasLooseStrainTo(faction.Leader)) return "宗室";
            return p.NvGuan ? "女官" : "武将";
        }

        /// <summary>
        /// 生成联姻候选行副标题：仅展示性别、身份与（开启寿命时的）年龄，避免无关数值与重复字样
        /// </summary>
        public static string GetMarriagePersonSubtitle(Person p, Faction faction)
        {
            if (p == null) return "";
            string sex = p.Sex ? "女" : "男";
            string role = GetMarriageRoleTag(p, faction);
            bool showAge = Session.GlobalVariables.PersonNaturalDeath == true && !p.Immortal;
            return showAge ? $"{sex} · {role} · {p.Age}岁" : $"{sex} · {role}";
        }

        private static bool IsMarriageRelative(Person p, Faction faction)
        {
            if (p == null || faction == null || p == faction.Leader) return false;
            if (p.ID == faction.PrinceID) return true;
            return faction.Leader != null && p.HasLooseStrainTo(faction.Leader);
        }

        private static Random CreateMonthlyMarriageRandom(Faction f1, Faction f2, int salt)
        {
            var date = Session.Current?.Scenario?.Date;
            int ym = date != null ? date.Year * 12 + date.Month : 0;
            int seed = unchecked(ym * 10007 + (f1?.ID ?? 0) * 313 + (f2?.ID ?? 0) * 97 + salt * 19);
            return new Random(seed);
        }

        private static List<Person> PickRandomSubset(List<Person> pool, int count, Random rng, HashSet<Person> exclude)
        {
            var picked = new List<Person>();
            if (count <= 0 || pool == null || pool.Count == 0) return picked;

            var avail = pool.Where(p => p != null && !exclude.Contains(p)).ToList();
            if (avail.Count <= count)
            {
                foreach (var p in avail)
                {
                    exclude.Add(p);
                    picked.Add(p);
                }
                return picked;
            }

            // Fisher-Yates 部分洗牌，按当月稳定随机种子抽取
            for (int i = 0; i < count; i++)
            {
                int j = i + rng.Next(avail.Count - i);
                (avail[i], avail[j]) = (avail[j], avail[i]);
                exclude.Add(avail[i]);
                picked.Add(avail[i]);
            }
            return picked;
        }

        private static List<Person> SortMarriageDisplayOrder(IEnumerable<Person> persons, Faction faction)
        {
            return persons
                .OrderByDescending(p => GetMarriagePriorityRank(p, faction))
                .ThenBy(p => p.Sex ? 1 : 0)
                .ThenByDescending(p => p.Merit)
                .ThenBy(p => p.ID)
                .ToList();
        }

        /// <summary>
        /// 按比例精简抽样我方联姻候选（最多 10 人）：
        /// 固定君主 1 人 + 亲属 3 人（男 2 / 女 1，储君优先）+ 普通武将 6 人（男 4 / 女 2）；
        /// 任一分组不足时同组或跨组顺延补足，超出则按当月稳定种子随机抽取（跨月轮换，同月点击不闪烁）。
        /// </summary>
        public static List<Person> SampleMarriageCandidates(Faction source, Faction target, Person pinned = null, int maxCount = MaxMarriageCandidateDisplay)
        {
            var all = GetEligibleMarriagePersons(source, target);
            if (all.Count <= maxCount)
            {
                return SortMarriageDisplayOrder(all, source);
            }

            var rng = CreateMonthlyMarriageRandom(source, target, 1);
            var selected = new List<Person>();
            var used = new HashSet<Person>();

            void TryAdd(Person p)
            {
                if (p != null && used.Add(p)) selected.Add(p);
            }

            // 1. 固定君主（1 人）
            if (source.Leader != null && all.Contains(source.Leader))
            {
                TryAdd(source.Leader);
            }

            // 2. 亲属分组（目标 3 人：女 1 / 男 2，储君与直系优先）
            var relFemales = all.Where(p => p.Sex && IsMarriageRelative(p, source)).ToList();
            var relMales = all.Where(p => !p.Sex && IsMarriageRelative(p, source)).ToList();

            var relPicked = new List<Person>();
            // 亲属女 1 人（直系优先，超额随机）
            var closeRelFemales = relFemales.Where(p => source.Leader != null && p.HasCloseStrainTo(source.Leader)).ToList();
            relPicked.AddRange(PickRandomSubset(closeRelFemales.Count > 0 ? closeRelFemales : relFemales, 1, rng, used));

            // 亲属男 2 人（储君优先占 1 位，其余直系优先后随机）
            int relMaleQuota = 2;
            Person prince = relMales.FirstOrDefault(p => p.ID == source.PrinceID && !used.Contains(p));
            if (prince != null)
            {
                used.Add(prince);
                relPicked.Add(prince);
                relMaleQuota--;
            }
            if (relMaleQuota > 0)
            {
                var closeRelMales = relMales.Where(p => !used.Contains(p) && source.Leader != null && p.HasCloseStrainTo(source.Leader)).ToList();
                var gotClose = PickRandomSubset(closeRelMales, relMaleQuota, rng, used);
                relPicked.AddRange(gotClose);
                relMaleQuota -= gotClose.Count;
            }
            if (relMaleQuota > 0)
            {
                relPicked.AddRange(PickRandomSubset(relMales, relMaleQuota, rng, used));
            }
            // 亲属组内不足 3 人时，由亲属另一性别补足
            if (relPicked.Count < 3)
            {
                var relRest = relMales.Concat(relFemales).Where(p => !used.Contains(p)).ToList();
                relPicked.AddRange(PickRandomSubset(relRest, 3 - relPicked.Count, rng, used));
            }
            selected.AddRange(relPicked);

            // 3. 普通武将分组（目标 6 人：女 2 / 男 4）
            var normFemales = all.Where(p => p.Sex && p != source.Leader && !IsMarriageRelative(p, source)).ToList();
            var normMales = all.Where(p => !p.Sex && p != source.Leader && !IsMarriageRelative(p, source)).ToList();

            var normPicked = new List<Person>();
            normPicked.AddRange(PickRandomSubset(normFemales, 2, rng, used));
            normPicked.AddRange(PickRandomSubset(normMales, 4, rng, used));
            if (normPicked.Count < 6)
            {
                var normRest = normFemales.Concat(normMales).Where(p => !used.Contains(p)).ToList();
                normPicked.AddRange(PickRandomSubset(normRest, 6 - normPicked.Count, rng, used));
            }
            selected.AddRange(normPicked);

            // 4. 若君主缺席或某大组不足导致总数未满 maxCount，先尽量补齐女性到 3 人，再随机补满
            if (selected.Count < maxCount)
            {
                int currentFemales = selected.Count(p => p.Sex);
                if (currentFemales < 3)
                {
                    var remFemales = all.Where(p => p.Sex && !used.Contains(p)).ToList();
                    selected.AddRange(PickRandomSubset(remFemales, Math.Min(3 - currentFemales, maxCount - selected.Count), rng, used));
                }
            }
            if (selected.Count < maxCount)
            {
                var remAll = all.Where(p => !used.Contains(p)).ToList();
                selected.AddRange(PickRandomSubset(remAll, maxCount - selected.Count, rng, used));
            }

            // 5. 若编辑已有条款，确保原已选人物必在列表中
            if (pinned != null && all.Contains(pinned) && !used.Contains(pinned))
            {
                if (selected.Count >= maxCount)
                {
                    int replaceIdx = selected.FindLastIndex(p => p != source.Leader && p.Sex == pinned.Sex);
                    if (replaceIdx < 0) replaceIdx = selected.FindLastIndex(p => p != source.Leader);
                    if (replaceIdx >= 0) selected.RemoveAt(replaceIdx);
                }
                selected.Add(pinned);
            }

            return SortMarriageDisplayOrder(selected, source);
        }

        /// <summary>
        /// 按比例精简抽样对方异性合法配对对象（最多 10 人）：
        /// - 对方为男方时：君主 1 + 亲属 3（储君优先）+ 普通 6；
        /// - 对方为女方时：亲属 3（直系优先）+ 普通 7；
        /// 不足顺延补齐，超额按当月稳定种子随机抽样。
        /// </summary>
        public static List<Person> SampleMarriagePartners(Person chosen, Faction chosenFaction, Faction otherFaction, Person pinned = null, int maxCount = MaxMarriageCandidateDisplay)
        {
            var all = GetEligibleMarriagePartners(chosen, chosenFaction, otherFaction);
            if (all.Count <= maxCount)
            {
                return SortMarriageDisplayOrder(all, otherFaction);
            }

            var rng = CreateMonthlyMarriageRandom(chosenFaction, otherFaction, chosen.Sex ? 2 : 3);
            var selected = new List<Person>();
            var used = new HashSet<Person>();

            // 若对方为男方，优先固定对方君主 1 人
            if (chosen.Sex && otherFaction.Leader != null && all.Contains(otherFaction.Leader))
            {
                used.Add(otherFaction.Leader);
                selected.Add(otherFaction.Leader);
            }

            // 亲属 3 人（储君/直系优先，超额随机）
            var relatives = all.Where(p => IsMarriageRelative(p, otherFaction)).ToList();
            int relQuota = 3;
            Person prince = relatives.FirstOrDefault(p => p.ID == otherFaction.PrinceID && !used.Contains(p));
            if (prince != null)
            {
                used.Add(prince);
                selected.Add(prince);
                relQuota--;
            }
            if (relQuota > 0)
            {
                var closeRel = relatives.Where(p => !used.Contains(p) && otherFaction.Leader != null && p.HasCloseStrainTo(otherFaction.Leader)).ToList();
                var gotClose = PickRandomSubset(closeRel, relQuota, rng, used);
                selected.AddRange(gotClose);
                relQuota -= gotClose.Count;
            }
            if (relQuota > 0)
            {
                selected.AddRange(PickRandomSubset(relatives, relQuota, rng, used));
            }

            // 其余名额由普通武将随机补满，若普通武将不足再从剩余亲属补足
            var normals = all.Where(p => p != otherFaction.Leader && !IsMarriageRelative(p, otherFaction)).ToList();
            selected.AddRange(PickRandomSubset(normals, maxCount - selected.Count, rng, used));
            if (selected.Count < maxCount)
            {
                var rem = all.Where(p => !used.Contains(p)).ToList();
                selected.AddRange(PickRandomSubset(rem, maxCount - selected.Count, rng, used));
            }

            if (pinned != null && all.Contains(pinned) && !used.Contains(pinned))
            {
                if (selected.Count >= maxCount)
                {
                    int replaceIdx = selected.FindLastIndex(p => p != otherFaction.Leader);
                    if (replaceIdx >= 0) selected.RemoveAt(replaceIdx);
                }
                selected.Add(pinned);
            }

            return SortMarriageDisplayOrder(selected, otherFaction);
        }

        /// <summary>
        /// 获取势力可参与政治联姻的候选人物；传入 otherFaction 时仅返回与对方存在至少一位合法配对对象的候选人
        /// </summary>
        public static List<Person> GetEligibleMarriagePersons(Faction faction, Faction otherFaction = null)
        {
            if (faction == null) return new List<Person>();
            var candidates = faction.Persons
                .Where(p => IsPersonEligibleForMarriage(p, faction))
                .ToList();

            if (otherFaction != null)
            {
                var otherPool = otherFaction.Persons
                    .Where(q => IsPersonEligibleForMarriage(q, otherFaction))
                    .ToList();
                candidates = candidates
                    .Where(p => otherPool.Any(q => CanMarryDiplomatically(p, faction, q, otherFaction, out _)))
                    .ToList();
            }

            return candidates
                .OrderByDescending(p => GetMarriagePriorityRank(p, faction))
                .ThenByDescending(GetPersonAbilitySum)
                .ThenByDescending(p => p.Merit)
                .ToList();
        }

        /// <summary>
        /// 根据已选人物，筛选对方势力中所有与之合法配对（异性、无血缘、互不厌恶）的联姻对象
        /// </summary>
        public static List<Person> GetEligibleMarriagePartners(Person chosen, Faction chosenFaction, Faction otherFaction)
        {
            if (chosen == null || chosenFaction == null || otherFaction == null) return new List<Person>();
            return otherFaction.Persons
                .Where(q => CanMarryDiplomatically(chosen, chosenFaction, q, otherFaction, out _))
                .OrderByDescending(q => GetMarriagePriorityRank(q, otherFaction))
                .ThenByDescending(GetPersonAbilitySum)
                .ThenByDescending(q => q.Merit)
                .ToList();
        }

        /// <summary>
        /// 执行指定人物外交联姻：女方正式转入男方势力（配君主且开启后宫则纳入后宫，否则为普通配偶并赴男方所在城），建立配偶与人物关联。
        /// </summary>
        public static bool ExecuteDiplomaticPersonMarriage(
            GameScenario scenario,
            Person srcPerson, Faction srcFaction,
            Person dstPerson, Faction dstFaction,
            out Person groom, out Person bride,
            out bool enteredHougong, out Architecture destArch)
        {
            groom = null;
            bride = null;
            enteredHougong = false;
            destArch = null;

            if (scenario == null || !CanMarryDiplomatically(srcPerson, srcFaction, dstPerson, dstFaction, out _))
            {
                return false;
            }

            groom = !srcPerson.Sex ? srcPerson : dstPerson;
            Faction groomFaction = !srcPerson.Sex ? srcFaction : dstFaction;
            bride = srcPerson.Sex ? srcPerson : dstPerson;

            Architecture fromArch = bride.LocationArchitecture;
            destArch = (groom.BelongedArchitecture != null && groom.BelongedArchitecture.BelongedFaction == groomFaction)
                ? groom.BelongedArchitecture
                : groomFaction.Capital;
            if (destArch == null)
            {
                return false;
            }

            // 清除女方在原城池的太守/副将职位，防止转投后残留旧官职或误触复位太守
            if (fromArch != null)
            {
                if (fromArch.Mayor == bride) fromArch.Mayor = null;
                fromArch.ClearOfficerFromDeputies(bride);
            }

            bride.ChangeFaction(groomFaction);
            bride.WorkKind = ArchitectureWorkKind.无;
            bride.OutsideTask = OutsideTaskKind.无;
            bride.TaskDays = 0;
            bride.LocationTroop = null;
            bride.wasMayor = false;

            bool toLeaderHougong = groom == groomFaction.Leader && groomFaction.hougongValid;
            if (toLeaderHougong)
            {
                enteredHougong = true;
                int travelDays = 1;
                if (fromArch != null && fromArch != destArch && fromArch.ArchitectureArea != null && destArch.ArchitectureArea != null)
                {
                    double dist = scenario.GetDistance(fromArch.ArchitectureArea, destArch.ArchitectureArea);
                    travelDays = Math.Max(1, (int)Math.Ceiling(dist / 10.0));
                    travelDays = Math.Max(1, (int)(travelDays * (1 - bride.MovementDaysBonus)));
                }

                bride.Status = PersonStatus.Princess;
                bride.NvGuan = true;
                bride.PrincessTaker = groom;
                bride.TargetArchitecture = null;
                bride.LocationArchitecture = destArch;
                bride.ArrivingDays = travelDays;
            }
            else
            {
                Point? startPt = fromArch?.ArchitectureArea?.Area != null && fromArch.ArchitectureArea.Area.Count > 0
                    ? fromArch.ArchitectureArea.Area[0]
                    : (Point?)null;
                bride.MoveToArchitecture(destArch, startPt, false, true, null);
                bride.wasMayor = false;
            }

            if (groom.Spouse == null)
            {
                groom.Spouse = bride;
            }
            bride.Spouse = groom;
            bride.marriageGranter = groomFaction.Leader;

            if (!groom.suoshurenwuList.Contains(bride)) groom.suoshurenwuList.Add(bride);
            if (!bride.suoshurenwuList.Contains(groom)) bride.suoshurenwuList.Add(groom);

            groom.AdjustRelation(bride, 25f, 5);
            bride.AdjustRelation(groom, 25f, 5);

            if (toLeaderHougong)
            {
                scenario.YearTable.addBecomePrincessEntry(scenario.Date, bride, groom);
            }
            scenario.YearTable.addCreateSpouseEntry(scenario.Date, groom, bride);
            scenario.ClearPersonStatusCache();
            return true;
        }

        /// <summary>
        /// 获取双方可以共同讨伐的第三方势力列表
        /// </summary>
        public static List<Faction> GetJointCampaignTargets(Faction source, Faction target)
        {
            var scenario = Session.Current?.Scenario;
            if (scenario == null || source == null || target == null) return new List<Faction>();

            var result = new List<Faction>();
            foreach (var f in scenario.Factions.Values)
            {
                if (f == null || f == source || f == target || f.ArchitectureCount == 0 || f.Capital == null) continue;
                if (scenario.TryGetDiplomaticRelation(target.ID, f.ID, out var targetRel) && targetRel.IsAlliance) continue;
                if (scenario.TryGetDiplomaticRelation(source.ID, f.ID, out var sourceRel) && sourceRel.IsAlliance) continue;
                result.Add(f);
            }
            return result
                .OrderByDescending(f => target.adjacentTo(f) ? 1 : 0)
                .ThenByDescending(f => source.adjacentTo(f) ? 1 : 0)
                .ThenByDescending(f => f.Power)
                .ToList();
        }

        /// <summary>
        /// 获取可向对方请求出兵援救/牵制的敌对势力（优先正在进攻我方或与我方敌对/接壤的势力）
        /// </summary>
        public static List<Faction> GetReinforceTargets(Faction source, Faction target)
        {
            var scenario = Session.Current?.Scenario;
            if (scenario == null || source == null || target == null) return new List<Faction>();

            var result = new List<Faction>();
            foreach (var f in scenario.Factions.Values)
            {
                if (f == null || f == source || f == target || f.ArchitectureCount == 0 || f.Capital == null) continue;
                if (source.IsFriendly(f)) continue;
                if (scenario.TryGetDiplomaticRelation(target.ID, f.ID, out var targetRel) && targetRel.IsAlliance) continue;
                bool attacking = source.IsAttackedBy(f);
                bool hostileNeighbor = source.adjacentTo(f) && scenario.GetDiplomaticRelation(source.ID, f.ID) < 0;
                if (attacking || hostileNeighbor)
                {
                    result.Add(f);
                }
            }
            return result
                .OrderByDescending(f => source.IsAttackedBy(f) ? 1 : 0)
                .ThenByDescending(f => target.adjacentTo(f) ? 1 : 0)
                .ThenByDescending(f => f.Power)
                .ToList();
        }

        /// <summary>
        /// 强制引导 AI 势力将第一军区及前线进攻倾向对准目标势力（用于共同讨伐与请求援军）
        /// </summary>
        public static void ApplyJointWarOrientation(Faction actor, Faction enemy)
        {
            if (actor == null || enemy == null || Session.Current.Scenario.IsPlayer(actor)) return;

            if (actor.FirstSection != null)
            {
                var details = CommonData.GetSectionAIDetailsByConditions(
                    SectionOrientationKind.Faction,
                    autoRun: true,
                    valueOffensiveCampaign: true,
                    allowOffensiveCampaign: true,
                    allowMilitaryTransfer: false,
                    valueRecruitment: true);
                if (details != null && details.Count > 0)
                {
                    actor.FirstSection.AIDetail = StaticMethods.GetRandomItem(details);
                }
                actor.FirstSection.OrientationFaction = enemy;
            }
            // 清空原非敌方进攻计划，促使前线尽快重新评估并进攻目标
            foreach (var arch in actor.Architectures)
            {
                if (arch.PlanArchitecture != null && arch.PlanArchitecture.BelongedFaction != enemy)
                {
                    arch.PlanArchitecture = null;
                }
            }
        }
    }
}
