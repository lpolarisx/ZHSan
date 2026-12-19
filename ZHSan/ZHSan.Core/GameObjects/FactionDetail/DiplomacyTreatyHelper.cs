using GameEnums;
using GameGlobal;
using GameManager;
using GameObjects.PersonDetail;
using GameObjects.SectionDetail;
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
        /// 每月初统一结算所有外交条约（同盟、互不侵犯、军事通行、联姻、定期贡赋、共同讨伐、藩属、质子）与冷却。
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

                // 6. 定期贡赋月度结算
                if (relation.HasTribute)
                {
                    Faction payer = relation.TributePayer;
                    Faction receiver = relation.TributeReceiver;
                    if (payer?.Capital == null || receiver?.Capital == null)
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

                // 7. 藩属称臣月度结算
                if (relation.HasVassal)
                {
                    Faction vassal = relation.VassalFaction;
                    Faction overlord = relation.OverlordFaction;
                    if (vassal?.Capital == null || overlord?.Capital == null)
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

                // 8. 质子/人质倒计时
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
        /// 获取势力可参与政治联姻的未婚适龄人物（可选，若无则支持宗室联姻）
        /// </summary>
        public static List<Person> GetEligibleMarriagePersons(Faction faction)
        {
            if (faction == null) return new List<Person>();
            return faction.Persons
                .Where(p => p != null && p.Alive && p.Spouse == null && p.Age >= 16 && p.Age <= 45
                    && (p.Status == PersonStatus.Normal || p.Status == PersonStatus.Princess))
                .OrderByDescending(p => p == faction.Leader ? 2 : p.ID == faction.PrinceID ? 1 : 0)
                .ThenByDescending(p => p.Merit)
                .ToList();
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
