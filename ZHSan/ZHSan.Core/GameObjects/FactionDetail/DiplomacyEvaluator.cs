using GameManager;
using System;
using System.Collections.Generic;
using System.Linq;

namespace GameObjects.FactionDetail
{
    public enum DiplomacyResponseKind
    {
        Accept,
        Counter,
        Reject,
        Refuse
    }

    /// <summary>
    /// 对方对一份条款的回应
    /// </summary>
    public class DiplomacyResponse
    {
        public DiplomacyResponseKind Kind;
        public string Text;
        public int ExtraFund;
        public int ExtraFood;
    }

    /// <summary>
    /// 接受方给一份条款估值。所有价值折算成资金：正数表示对接受方有利。
    /// 实利分成得到和付出两笔；情面（双方关系、君主好恶、使者才能、姻亲与守信信誉）决定让利率。
    /// </summary>
    public static class DiplomacyEvaluator
    {
        public const int MaxNegotiationsPerMonth = 3;

        /// <summary>
        /// 结盟时附带的最短停战天数，防止刚结盟就被 AI 立即撕毁
        /// </summary>
        public const int AllianceTruceDays = 180;

        /// <summary>
        /// 解除同盟后多少个月内不能再结盟
        /// </summary>
        public const int AllianceCooldownMonths = 12;

        /// <summary>
        /// 解除同盟后，被背弃的一方与背盟者的关系
        /// </summary>
        public const int BetrayalRelation = -80;

        /// <summary>
        /// 解除同盟后，其他势力与背盟者的关系下降多少
        /// </summary>
        public const int BetrayalPenalty = 20;

        /// <summary>
        /// 主动缔结军事同盟的基础关系门槛（联姻后可降低至 80）
        /// </summary>
        public const int AllyRelation = 120;
        public const int AllyRelationWithMarriage = 80;

        public static int GetRequiredAllianceRelation(DiplomaticRelation relation, bool includeMarriageClause = false)
        {
            int req = (relation?.HasMarriage == true || includeMarriageClause) ? AllyRelationWithMarriage : AllyRelation;
            var cfg = FactionScaleHelper.Diplomacy;
            if (cfg.Enabled && relation != null)
            {
                Faction f1 = relation.RelationFaction1;
                Faction f2 = relation.RelationFaction2;
                if (f1 != null && f2 != null && HasCommonStrongerEnemy(f1, f2))
                {
                    req = Math.Min(req, cfg.CoalitionAllianceRelationMin);
                }
            }
            return req;
        }

        /// <summary>
        /// 解除同盟（背弃盟约）：清除同盟期、降关系、损君主德行、记入毁约记录、影响天下诸侯关系
        /// </summary>
        public static void BreakAlliance(Faction breaker, DiplomaticRelation relation)
        {
            if (breaker == null || relation == null) return;
            Faction victim = relation.GetDiplomaticFaction(breaker.ID);
            bool hadMarriage = relation.HasMarriage;

            relation.AllianceMonths = 0;
            relation.Relation = Math.Min(relation.Relation, BetrayalRelation);
            relation.AllianceCooldown = AllianceCooldownMonths;
            relation.TradeMonths = 0;
            relation.MilitaryPassageMonths = 0;
            relation.ClearJointCampaign();

            DiplomacyTreatyHelper.HandleHostageOnBetrayal(breaker, relation);

            breaker.Leader?.DecreaseKarma(hadMarriage ? 8 : 5);
            foreach (var other in Session.Current.Scenario.GetDiplomaticRelationListByFactionID(breaker.ID))
            {
                if (other != relation)
                {
                    other.Worsen(BetrayalPenalty);
                }
            }

            if (victim != null)
            {
                Session.Current.Scenario.AddDiplomacyRecord(breaker, victim, "Betrayal",
                    $"{breaker.Name}背弃与{victim.Name}的军事同盟！天下诸侯好感下降 {BetrayalPenalty}。",
                    isBreach: true, breakerFactionId: breaker.ID);
            }
        }

        public static float FoodPerFund => (Session.Parameters.FundToFoodMultiple + Session.Parameters.FoodToFundDivisor) / 2f;

        public const double MaxConcession = 0.35;
        public const double MaxPremium = 0.5;
        public const int GoodwillPerTenPercent = 30000;

        public static int Evaluate(DiplomacyDeal deal)
        {
            return (int)(GetGainAndRequired(deal, out double required) - required);
        }

        private static double GetGainAndRequired(DiplomacyDeal deal, out double required)
        {
            GetMaterialBalance(deal, out double gain, out double cost);
            required = Math.Max(0, cost - GetAidValue(deal)) * (1 - GetConcessionRate(deal));
            return gain + (deal.ReplyEagerness ?? 0);
        }

        public const int AidMinRelation = 50;
        public const int AidValuePerRelation = 2000;

        public static double GetAidValue(DiplomacyDeal deal)
        {
            if (deal.RequestFund == 0 && deal.RequestFood == 0) return 0;

            var relation = deal.GetRelation();
            Architecture capital = deal.Target.Capital;
            Architecture receiver = deal.SourceArchitecture ?? deal.Source.Capital;
            if (relation == null || capital == null || receiver == null) return 0;

            double generosity = GetGenerosity(relation, deal.Source, deal.Target);
            if (generosity <= 0) return 0;

            int spareFund = Math.Max(0, capital.Fund - capital.EnoughFund);
            int spareFood = Math.Max(0, capital.Food - capital.EnoughFood);
            int fund = Math.Min(deal.RequestFund, (int)(spareFund * (receiver.IsFundEnough ? 0.1 : 0.5) * generosity));
            int food = Math.Min(deal.RequestFood, (int)(spareFood * (receiver.IsFoodEnough ? 0.1 : 0.5) * generosity));
            return fund * GetFundLossFactor(capital) + food / FoodPerFund * GetFoodLossFactor(capital);
        }

        public static double GetGenerosity(DiplomaticRelation relation, Faction receiver, Faction giver)
        {
            double baseRef = Math.Max(200, Session.GlobalVariables.FriendlyDiplomacyThreshold);
            double generosity = Math.Clamp((relation.Relation - AidMinRelation) / (baseRef - AidMinRelation), 0, 1.5);
            if (relation.IsAlliance)
            {
                generosity = Math.Min(1.5, Math.Max(generosity, 0.75) + 0.25);
            }
            var date = Session.Current.Scenario.Date;
            int seed = unchecked((date.Year * 12 + date.Month) * 7919 + receiver.ID * 131 + giver.ID * 31);
            return generosity * (0.6 + (seed & 0x7fffffff) % 81 / 100.0);
        }

        public static int GetMaterialValue(DiplomacyDeal deal)
        {
            GetMaterialBalance(deal, out double gain, out double cost);
            return (int)(gain - cost);
        }

        public static void GetMaterialBalance(DiplomacyDeal deal, out double gain, out double cost)
        {
            Architecture capital = deal.Target.Capital;
            gain = 0;
            cost = 0;

            double resourceGain = deal.GiveFund * GetFundFactor(capital) + deal.GiveFood / FoodPerFund * GetFoodFactor(capital);
            cost += deal.RequestFund * GetFundLossFactor(capital);
            cost += deal.RequestFood / FoodPerFund * GetFoodLossFactor(capital);

            // 定期贡赋折现估值
            if (deal.HasGiveTribute)
            {
                // 防止空头支票：按支付方实力/资金做合理上限折算
                int maxCredibleMonthly = Math.Max(5000, deal.Source.ArchitectureCount * 6000);
                double effectiveMonthly = Math.Min(deal.GiveTributeFund, maxCredibleMonthly) + Math.Max(0, deal.GiveTributeFund - maxCredibleMonthly) * 0.25;
                resourceGain += effectiveMonthly * deal.GiveTributeMonths * 0.82 * GetFundFactor(capital);
            }
            if (deal.HasRequestTribute)
            {
                int monthlyCap = DiplomacyTreatyHelper.EstimateMonthlyTributeCapacity(deal.Target, deal.RequestTributeMonths);
                int withinCap = Math.Min(deal.RequestTributeFund, monthlyCap);
                int overCap = Math.Max(0, deal.RequestTributeFund - monthlyCap);
                double effectiveCostMonthly = withinCap * 1.12 + overCap * 2.50;
                cost += effectiveCostMonthly * deal.RequestTributeMonths * GetFundLossFactor(capital);
            }

            // 城池割让与索要
            foreach (var a in deal.GiveArchitectures)
            {
                double value = GetReceivedArchitectureValue(a, deal.Target);
                if (value > 0) gain += value;
                else cost -= value;
            }
            double architectureCost = deal.RequestArchitectures.Sum(a => GetArchitectureValue(a) * 1.5);

            // 俘虏交换/释放
            foreach (var c in deal.GiveCaptives)
            {
                gain += GetCaptiveValue(c, true);
            }
            foreach (var c in deal.RequestCaptives)
            {
                cost += GetCaptiveValue(c, false);
            }

            // 名宝赠予与索取
            foreach (var t in deal.GiveTreasures)
            {
                gain += GetTreasureValue(t);
            }
            foreach (var t in deal.RequestTreasures)
            {
                cost += GetTreasureValue(t) * 1.6;
            }

            // 质子/人质
            if (deal.GiveHostagePerson != null)
            {
                gain += GetHostageValue(deal.GiveHostagePerson, deal.HostageMonths, deal.Source);
            }
            if (deal.RequestHostagePerson != null)
            {
                cost += GetHostageValue(deal.RequestHostagePerson, deal.HostageMonths, deal.Target) * 1.45;
            }

            // 各类条约利弊
            double[] treatyValues =
            {
                GetTruceValue(deal),
                GetNonAggressionValue(deal),
                GetAllianceValue(deal),
                GetMilitaryPassageValue(deal),
                GetTradeValue(deal),
                GetJointCampaignValue(deal),
                GetReinforceValue(deal),
                GetMarriageValue(deal),
                GetVassalValue(deal)
            };
            foreach (double value in treatyValues)
            {
                if (value > 0) gain += value;
                else cost -= value;
            }

            // 钱粮抵城池有上限，避免后期纯靠买城
            if (architectureCost > 0)
            {
                resourceGain = Math.Min(resourceGain, cost + architectureCost * MaxResourceShareOfArchitecture);
            }
            gain += resourceGain;
            cost += architectureCost;
        }

        public static double GetCaptiveValue(Captive c, bool targetReceivingOwnOfficer)
        {
            if (c?.CaptivePerson == null) return 0;
            Person p = c.CaptivePerson;
            double baseVal = Math.Max(18000, Math.Max(c.Ransom * 2.5, p.Merit * 5.0));
            if (c.CaptiveFaction != null)
            {
                if (p == c.CaptiveFaction.Leader) baseVal *= 2.5;
                else if (p.ID == c.CaptiveFaction.PrinceID) baseVal *= 1.5;
            }
            return targetReceivingOwnOfficer ? baseVal * 1.15 : baseVal * 1.35;
        }

        public static double GetTreasureValue(Treasure t)
        {
            if (t == null) return 0;
            return Math.Max(15000, t.Worth * 650.0);
        }

        public static double GetHostageValue(Person p, int months, Faction owner)
        {
            if (p == null) return 0;
            int m = months > 0 ? months : 12;
            double baseVal = 35000 + p.Merit * 2.5;
            if (owner != null && p.ID == owner.PrinceID) baseVal += 45000;
            return baseVal * (m / 12.0);
        }

        public static double GetConcessionRate(DiplomacyDeal deal)
        {
            return Math.Clamp(GetGoodwill(deal) / (GoodwillPerTenPercent * 10.0), -MaxPremium, MaxConcession);
        }

        /// <summary>
        /// 情面：双方关系、君主好恶、使者才能、姻亲加分、毁约信誉扣分
        /// </summary>
        public static int GetGoodwill(DiplomacyDeal deal)
        {
            Person leader = deal.Target.Leader;
            int value = 0;
            var relation = deal.GetRelation();
            if (relation != null)
            {
                value += Math.Clamp(relation.Relation, -500, 500) * 100;
                if (relation.HasMarriage)
                {
                    value += 25000;
                }
            }
            if (leader != null && deal.Source.Leader != null)
            {
                if (leader.Hates(deal.Source.Leader)) value -= 30000;
                else if (leader.IsCloseTo(deal.Source.Leader)) value += 20000;
            }
            if (leader != null)
            {
                value += GetEnvoyValue(deal.Envoys, leader);
            }
            // 毁约记录惩罚：频繁毁约的势力难以获得他国让利
            int breaches = Math.Min(4, Session.Current.Scenario.GetRecentBreachCount(deal.Source.ID));
            value -= breaches * 15000;
            return value;
        }

        public const int MaxCountedCompanions = 2;

        public static int GetEnvoyValue(List<Person> envoys, Person leader)
        {
            if (envoys.Count == 0 || leader == null) return 0;

            var values = envoys.Select(x => GetSingleEnvoyValue(x, leader)).OrderByDescending(x => x).ToList();
            int companions = values.Skip(1).Take(MaxCountedCompanions).Sum(x => Math.Max(0, x) / 2);
            bool anyHated = envoys.Any(leader.Hates);
            return values[0] + companions - (anyHated ? 20000 : 0);
        }

        public static int GetSingleEnvoyValue(Person envoy, Person leader)
        {
            int value = (envoy.Politics - 60) * 500 - Person.GetIdealOffset(envoy, leader) * 200;
            if (leader.Hates(envoy)) value -= 40000;
            else if (leader.IsCloseTo(envoy)) value += 15000;
            return value;
        }

        public const int ArchitectureValueMultiple = 3;
        public const double MaxResourceShareOfArchitecture = 0.25;
        public const double SurvivalValuePerMonth = 0.04;

        public static int GetArchitectureValue(Architecture a)
        {
            int resourceBonus = 0;
            if (a.ResourceKinds != null)
            {
                foreach (int resId in a.ResourceKinds.Keys)
                {
                    resourceBonus += ResourceTradeHelper.GetResourceArchitectureBonus(resId);
                }
            }
            return (30000 * a.JianzhuGuimo + a.Population / 2 + (a.Agriculture + a.Commerce + a.Technology) * 30 + (a.IsImportant ? 100000 : 0) + resourceBonus) * ArchitectureValueMultiple;
        }

        public const double ThreatenedArchitectureValueRate = -0.5;
        public const double OverpoweredNeighborRatio = 2;
        public const double MinOverpoweredValueRate = 0.3;

        public static double GetReceivedArchitectureValue(Architecture a, Faction receiver)
        {
            double value = GetArchitectureValue(a);
            if (IsThreatenedFor(a, receiver))
            {
                return value * ThreatenedArchitectureValueRate;
            }

            int strongest = 0;
            foreach (var linked in a.AILandLinks.Concat(a.AIWaterLinks))
            {
                Faction f = linked.BelongedFaction;
                if (f != null && f != receiver && f != a.BelongedFaction && !receiver.IsFriendly(f))
                {
                    strongest = Math.Max(strongest, f.Power);
                }
            }
            double ratio = strongest / (double)Math.Max(1, receiver.Power);
            if (ratio > OverpoweredNeighborRatio)
            {
                value *= Math.Max(MinOverpoweredValueRate, OverpoweredNeighborRatio / ratio);
            }
            return value;
        }

        public static bool IsThreatenedFor(Architecture a, Faction receiver)
        {
            foreach (var point in a.ViewArea.Area)
            {
                Faction f = Session.Current.Scenario.GetTroopByPosition(point)?.BelongedFaction;
                if (f != null && f != receiver && !receiver.IsFriendly(f)) return true;
            }
            return false;
        }

        public static bool IsLinkedTo(Architecture a, Faction faction)
        {
            foreach (var linked in a.AILandLinks)
            {
                if (linked.BelongedFaction == faction) return true;
            }
            foreach (var linked in a.AIWaterLinks)
            {
                if (linked.BelongedFaction == faction) return true;
            }
            return false;
        }

        private static double GetFundFactor(Architecture a)
        {
            if (a == null) return 1.0;
            if (!a.IsFundEnough) return 1.3;
            return a.Fund > a.AbundantFund ? 0.8 : 1.0;
        }

        private static double GetFoodFactor(Architecture a)
        {
            if (a == null) return 1.0;
            return a.IsFoodEnough ? 1.0 : 1.3;
        }

        private static double GetFundLossFactor(Architecture a)
        {
            if (a == null) return 1.2;
            return a.IsFundEnough ? 1.2 : 1.8;
        }

        private static double GetFoodLossFactor(Architecture a)
        {
            if (a == null) return 1.2;
            return a.IsFoodEnough ? 1.2 : 1.8;
        }

        private static double GetTruceValue(DiplomacyDeal deal)
        {
            if (deal.TruceDays <= 0) return 0;

            var relation = deal.GetRelation();
            int days = deal.TruceDays - (relation?.Truce ?? 0);
            if (days <= 0) return 0;

            var dipCfg = FactionScaleHelper.Diplomacy;
            double maxRatio = (dipCfg.Enabled && deal.Source.ArchitectureCount <= dipCfg.VassalProposalMaxArchs)
                ? Math.Max(1.5, dipCfg.SmallTruceMaxPenaltyRatio)
                : 5.0;
            double ratio = Math.Clamp((double)deal.Target.Power / Math.Max(1, deal.Source.Power), 0.2, maxRatio);
            double perMonth = 20000 * (1 - ratio) - 10000;
            if (ratio < 1 && deal.Target.IsAttackedBy(deal.Source))
            {
                perMonth += (1 - ratio) * SurvivalValuePerMonth * deal.Target.Architectures.Sum(GetArchitectureValue);
            }
            if (!deal.Source.adjacentTo(deal.Target))
            {
                perMonth *= 0.3;
            }
            return perMonth * days / 30.0;
        }

        private static double GetNonAggressionValue(DiplomacyDeal deal)
        {
            if (deal.NonAggressionMonths <= 0) return 0;
            var relation = deal.GetRelation();
            int addedMonths = deal.NonAggressionMonths - (relation?.NonAggressionMonths ?? 0);
            if (addedMonths <= 0) return 0;

            double ratio = Math.Clamp((double)deal.Target.Power / Math.Max(1, deal.Source.Power), 0.3, 4);
            double perMonth = 10000 * (1 - ratio) - 3500;
            if ((relation?.Relation ?? 0) >= 50)
            {
                perMonth += 2500;
            }
            if (!deal.Source.adjacentTo(deal.Target))
            {
                perMonth *= 0.35;
            }
            return perMonth * addedMonths;
        }

        /// <summary>
        /// 时效性军事同盟对接受方的估值：按新增盟期、实力对比、双方好感、姻亲、共同强敌、已有盟友数、君主野心/相性与接壤情况综合评估
        /// </summary>
        private static double GetAllianceValue(DiplomacyDeal deal)
        {
            if (deal.AllianceMonths <= 0) return 0;

            var relation = deal.GetRelation();
            int currentMonths = relation?.AllianceMonths ?? 0;
            int addedMonths = deal.AllianceMonths - currentMonths;
            if (addedMonths <= 0) return 0;

            int relVal = relation?.Relation ?? 0;
            int minReq = GetRequiredAllianceRelation(relation, deal.Marriage);
            bool commonThreat = HasCommonStrongerEnemy(deal.Source, deal.Target);
            double ratio = Math.Clamp((double)deal.Source.Power / Math.Max(1, deal.Target.Power), 0.1, 1.8);
            double baseAnnual = -85000 + (relVal - minReq) * 500 + 40000 * ratio;
            if (relation?.HasMarriage == true || deal.Marriage)
            {
                baseAnnual += 22000;
            }
            if (commonThreat)
            {
                baseAnnual += 30000;
            }

            // 接受方每多一个其他同盟，新增同盟的边际阻力大幅上升，防止全图四处乱结盟
            int targetOtherAllies = Session.Current.Scenario.GetDiplomaticRelationListByFactionID(deal.Target.ID)
                .Count(r => r != relation && r.IsAlliance);
            baseAnnual -= targetOtherAllies * 30000;

            // 高野心枭雄与相性差异较大者更不愿受军事同盟束缚
            if (deal.Target.Leader != null)
            {
                int amb = deal.Target.Leader.Ambition;
                if (amb >= 3)
                {
                    baseAnnual -= (amb - 2) * 12000;
                }
                if (deal.Source.Leader != null)
                {
                    int idealOffset = Person.GetIdealOffset(deal.Target.Leader, deal.Source.Leader);
                    if (idealOffset > 20)
                    {
                        baseAnnual -= Math.Min(30000, (idealOffset - 20) * 600);
                    }
                }
            }

            // 不接壤的远国同盟实际协防价值更低
            if (!deal.Source.adjacentTo(deal.Target))
            {
                baseAnnual -= commonThreat ? 10000 : 25000;
            }

            return baseAnnual * (addedMonths / 12.0);
        }

        public static bool HasCommonStrongerEnemy(Faction a, Faction b)
        {
            if (a == null || b == null || a == b || a.Destroyed || b.Destroyed) return false;
            var cfg = FactionScaleHelper.Diplomacy;
            double threatRatio = cfg.Enabled ? Math.Max(1.8, cfg.CommonThreatPowerRatio) : 2.4;

            var aNeighbors = a.GetAdjecentFactions();
            var bNeighbors = b.GetAdjecentFactions();
            foreach (var n in bNeighbors)
            {
                if (n != null && n != a && n != b && !n.Destroyed
                    && !b.IsFriendly(n) && !a.IsFriendly(n)
                    && n.Power >= a.Power * 1.3 && n.Power >= b.Power * 1.3
                    && aNeighbors.Contains(n))
                {
                    return true;
                }
            }

            if (!cfg.Enabled) return false;

            // 扩展至 2 跳预警范围：仅当真正形成大霸主（>= HegemonMinArchs 城且战力大幅碾压双方）时才触发远距合纵
            var scenario = Session.Current?.Scenario;
            if (scenario == null) return false;

            int minHegemonArchs = Math.Max(8, cfg.HegemonMinArchs);
            var aTwoHop = new HashSet<Faction>(aNeighbors);
            foreach (var mid in aNeighbors)
            {
                if (mid == null || mid.Destroyed) continue;
                foreach (var f2 in mid.GetAdjecentFactions()) aTwoHop.Add(f2);
            }
            var bTwoHop = new HashSet<Faction>(bNeighbors);
            foreach (var mid in bNeighbors)
            {
                if (mid == null || mid.Destroyed) continue;
                foreach (var f2 in mid.GetAdjecentFactions()) bTwoHop.Add(f2);
            }

            Faction topPowerFaction = scenario.Factions.Values
                .Where(f => f != null && !f.Destroyed && !f.IsAlien && f.ArchitectureCount > 0)
                .OrderByDescending(f => f.Power)
                .FirstOrDefault();

            foreach (var hegemon in aTwoHop)
            {
                if (hegemon == null || hegemon == a || hegemon == b || hegemon.Destroyed || hegemon.IsAlien) continue;
                if (hegemon.ArchitectureCount < minHegemonArchs || !bTwoHop.Contains(hegemon)) continue;
                if (a.IsFriendly(hegemon) || b.IsFriendly(hegemon)) continue;
                if (scenario.TryGetDiplomaticRelation(hegemon.ID, a.ID, out var ra) && (ra.IsAlliance || ra.HasVassal || ra.Relation >= 200)) continue;
                if (scenario.TryGetDiplomaticRelation(hegemon.ID, b.ID, out var rb) && (rb.IsAlliance || rb.HasVassal || rb.Relation >= 200)) continue;

                bool ratioThreat = hegemon.Power >= a.Power * threatRatio && hegemon.Power >= b.Power * threatRatio;
                bool superpowerThreat = hegemon == topPowerFaction
                    && hegemon.ArchitectureCount >= minHegemonArchs + 4
                    && hegemon.Power >= a.Power * 0.90
                    && hegemon.Power >= b.Power * 0.90;
                if (ratioThreat || superpowerThreat)
                {
                    return true;
                }
            }
            return false;
        }

        private static double GetMilitaryPassageValue(DiplomacyDeal deal)
        {
            if (deal.MilitaryPassageMonths <= 0) return 0;
            var relation = deal.GetRelation();
            int addedMonths = deal.MilitaryPassageMonths - (relation?.MilitaryPassageMonths ?? 0);
            if (addedMonths <= 0) return 0;

            double ratio = Math.Clamp((double)deal.Source.Power / Math.Max(1, deal.Target.Power), 0.3, 3);
            double annual = -18000 * ratio + ((relation?.Relation ?? 0) * 120);
            if (HasCommonStrongerEnemy(deal.Source, deal.Target))
            {
                annual += 18000;
            }
            return Math.Min(15000, annual) * (addedMonths / 12.0);
        }

        private static double GetJointCampaignValue(DiplomacyDeal deal)
        {
            Faction enemy = deal.JointCampaignTarget;
            if (enemy == null) return 0;

            var scenario = Session.Current.Scenario;
            int targetToEnemy = scenario.GetDiplomaticRelation(deal.Target.ID, enemy.ID);
            bool targetAdjacent = deal.Target.adjacentTo(enemy);
            double powerBalance = (double)(deal.Source.Power + deal.Target.Power) / Math.Max(1, enemy.Power);

            double val = -35000;
            // 对方原本就厌恶/敌视该目标时更愿联手讨伐
            if (targetToEnemy < 0) val += Math.Min(55000, -targetToEnemy * 300.0);
            else val -= targetToEnemy * 450.0;

            if (targetAdjacent && enemy.Power >= deal.Target.Power * 0.7)
            {
                val += 25000;
            }
            if (powerBalance < 0.8)
            {
                val -= 55000;
            }
            else if (powerBalance > 1.4)
            {
                val += 15000;
            }
            return val;
        }

        private static double GetReinforceValue(DiplomacyDeal deal)
        {
            Faction enemy = deal.RequestReinforceTarget;
            if (enemy == null) return 0;

            var relation = deal.GetRelation();
            int targetToEnemy = Session.Current.Scenario.GetDiplomaticRelation(deal.Target.ID, enemy.ID);
            bool allied = (relation?.IsAlliance ?? false) || deal.AllianceMonths > 0;
            double enemyRatio = Math.Clamp((double)enemy.Power / Math.Max(1, deal.Target.Power), 0.2, 3.0);

            double cost = 45000 * enemyRatio;
            if (allied) cost *= 0.45;
            if (targetToEnemy < -50) cost *= 0.55;
            else if (targetToEnemy > 50) cost += targetToEnemy * 350.0;

            return -cost;
        }

        /// <summary>
        /// 计算政治联姻中出嫁女将的武将与宗室筹码价值（正值）
        /// </summary>
        public static double GetBrideMarriageValue(Person bride, Faction brideFaction, Person groom, Faction groomFaction)
        {
            if (bride == null) return 0;
            int abilitySum = bride.Command + bride.Strength + bride.Intelligence + bride.Politics + bride.Glamour;
            int topStat = Math.Max(Math.Max(bride.Command, bride.Strength), Math.Max(bride.Intelligence, Math.Max(bride.Politics, bride.Glamour)));
            double val = 22000
                + Math.Max(0, abilitySum - 200) * 140.0
                + Math.Max(0, topStat - 70) * 450.0
                + Math.Max(0, bride.Glamour - 65) * 500.0
                + Math.Min(35000, bride.Merit * 1.5);

            if (brideFaction?.Leader != null)
            {
                if (bride.HasCloseStrainTo(brideFaction.Leader)) val += 25000;
                else if (bride.HasLooseStrainTo(brideFaction.Leader)) val += 15000;
            }
            if (groomFaction?.Leader != null && groom != null)
            {
                if (groom == groomFaction.Leader) val *= 1.15;
                else if (groom.ID == groomFaction.PrinceID) val *= 1.08;
            }
            if (bride.NvGuan) val *= 0.85;
            return val;
        }

        private static double GetMarriageValue(DiplomacyDeal deal)
        {
            if (!deal.Marriage) return 0;
            var relation = deal.GetRelation();
            int relVal = relation?.Relation ?? 0;
            double ratio = Math.Clamp((double)deal.Source.Power / Math.Max(1, deal.Target.Power), 0.2, 2.0);
            double baseTreaty = -35000 + (relVal - 20) * 350 + 25000 * ratio;
            bool hatesLeader = deal.Source.Leader != null && deal.Target.Leader != null && deal.Target.Leader.Hates(deal.Source.Leader);
            if (hatesLeader)
            {
                baseTreaty -= 50000;
            }

            if (deal.IsSourceMarryingTargetFemale)
            {
                // 我方迎娶对方女将：对方永久失去该女将（按 1.45 倍惜才溢价计价），但收获我方支付的聘礼
                double brideLoss = GetBrideMarriageValue(deal.TargetMarriagePerson, deal.Target, deal.SourceMarriagePerson, deal.Source) * 1.45;
                double feeGain = deal.GetMarriageBetrothalFee() * GetFundFactor(deal.Target.Capital);
                return baseTreaty - brideLoss + feeGain;
            }

            if (deal.IsSourceMarryingOutFemale)
            {
                // 我方嫁女和亲：我方女将永久转入对方势力，折算为实打实的谈判筹码
                double brideGain = GetBrideMarriageValue(deal.SourceMarriagePerson, deal.Source, deal.TargetMarriagePerson, deal.Target);
                double treatyFloor = hatesLeader ? -65000 : -15000;
                return Math.Max(treatyFloor, baseTreaty) + brideGain;
            }

            return baseTreaty;
        }

        private static double GetVassalValue(DiplomacyDeal deal)
        {
            if (deal.SourceBecomesVassal)
            {
                // 对方收我方为藩属：通常乐于收获名望与岁贡；但若对方是已志在统一的大势力且正攻打我方/以我方为主敌，则更愿直接吞地而非空口受降
                int months = deal.VassalMonths > 0 ? deal.VassalMonths : DiplomacyDeal.DefaultVassalMonths;
                double expectedTribute = Math.Clamp((deal.Source.Capital?.Fund ?? 0) * 0.1, 1000, 10000) * months * 0.6;
                double val = 60000 + expectedTribute;
                bool targetIsAI = !Session.Current.Scenario.IsPlayer(deal.Target);
                if (targetIsAI && deal.Target.adjacentTo(deal.Source))
                {
                    bool conqueringNow = deal.Source.IsAttackedBy(deal.Target) || deal.Target.MainEnemyFaction == deal.Source;
                    bool ambitiousUnifier = deal.Target.ArchitectureCount >= 10 || (deal.Target.ArchitectureCount >= 6 && (deal.Target.Leader?.Ambition ?? 2) >= 4);
                    if (conqueringNow && ambitiousUnifier)
                    {
                        val -= 220000;
                    }
                    else if (conqueringNow)
                    {
                        val -= 90000;
                    }
                }
                return val;
            }
            if (deal.TargetBecomesVassal)
            {
                // 要求对方称臣：小势力面对压倒性强敌时愿权衡称臣求活，中大势力仍坚决拒绝
                double ratio = (double)deal.Source.Power / Math.Max(1, deal.Target.Power);
                double prideCost = 280000 + deal.Target.ArchitectureCount * 60000 + (deal.Target.Leader?.Ambition ?? 2) * 40000;
                if (ratio >= 2.5)
                {
                    prideCost /= Math.Min(5.0, ratio / 1.35);
                }
                if (deal.Target.IsAttackedBy(deal.Source) && ratio >= 2.0)
                {
                    prideCost *= 0.35;
                }
                if (FactionScaleHelper.Diplomacy.Enabled && deal.Target.ArchitectureCount <= 2 && ratio >= 2.6)
                {
                    int targetAmb = deal.Target.Leader?.Ambition ?? 2;
                    bool attacked = deal.Target.IsAttackedBy(deal.Source);
                    int targetAllies = Session.Current.Scenario.GetDiplomaticRelationListByFactionID(deal.Target.ID).Count(r => r.IsAlliance);
                    // 孤弱小势力（非高野心枭雄且非强盟成员，或正遭强敌压境）更愿称臣自保
                    if (attacked || (targetAmb <= 2 && targetAllies == 0))
                    {
                        double survivalScale = attacked ? 0.14 : 0.30;
                        if (targetAmb <= 2) survivalScale *= 0.65;
                        prideCost *= survivalScale;
                    }
                }
                return -prideCost;
            }
            return 0;
        }

        private static double GetTradeValue(DiplomacyDeal deal)
        {
            if (deal.TradeMonths <= 0) return 0;

            var relation = deal.GetRelation();
            int currentMonths = relation != null && relation.IsTrading ? relation.TradeMonths : 0;
            int addedMonths = deal.TradeMonths - currentMonths;
            if (addedMonths <= 0) return 0;

            bool allied = (relation?.IsAlliance ?? false) || deal.AllianceMonths > 0;
            ResourceTradeHelper.GetTradePairSummary(deal.Target, deal.Source, allied, out var targetExports, out var targetImports, out int targetMonthly, out var route);
            if (!route.IsReachable) return 0;
            ResourceTradeHelper.GetTradePairSummary(deal.Source, deal.Target, allied, out _, out var sourceImports, out int sourceMonthly);
            if (targetExports.Count == 0 && targetImports.Count == 0) return 0;

            // 通商仅产生钱粮收益，不再折算兵种/科技解锁权重
            double targetMonthlyVal = targetMonthly + ResourceTradeHelper.ComputeMonthlyTradeFood(targetMonthly) / FoodPerFund;
            double sourceMonthlyVal = sourceMonthly + ResourceTradeHelper.ComputeMonthlyTradeFood(sourceMonthly) / FoodPerFund;

            double oneSidedPenalty = targetImports.Count == 0
                ? sourceMonthlyVal * 0.95
                : Math.Max(0, sourceMonthlyVal - targetMonthlyVal) * 0.65;

            // 关系偏冷且未结盟时，若对方所获钱粮高于己方，会有小幅警惕溢价
            int relValue = relation?.Relation ?? 0;
            double cautionPenalty = (!allied && relValue < 80)
                ? Math.Max(0, sourceMonthlyVal - targetMonthlyVal) * 0.20
                : 0;

            double netPerMonth = targetMonthlyVal * 0.55 - oneSidedPenalty - cautionPenalty;
            return netPerMonth * addedMonths;
        }

        public static bool IsPureGift(DiplomacyDeal deal)
        {
            return IsOnlyGiving(deal) && deal.GiveArchitectures.Count == 0 && !deal.IsEmpty;
        }

        private static bool IsOnlyGiving(DiplomacyDeal deal)
        {
            return deal.RequestFund == 0 && deal.RequestFood == 0 && deal.RequestArchitectures.Count == 0
                && !deal.HasRequestTribute && deal.RequestCaptives.Count == 0 && deal.RequestTreasures.Count == 0
                && deal.RequestHostagePerson == null && !deal.TargetBecomesVassal && deal.RequestReinforceTarget == null
                && deal.TruceDays == 0 && deal.NonAggressionMonths == 0 && deal.AllianceMonths == 0
                && deal.MilitaryPassageMonths == 0 && deal.TradeMonths == 0 && deal.JointCampaignTarget == null && !deal.Marriage;
        }

        public static int GetRelationGain(DiplomacyDeal deal)
        {
            GetMaterialBalance(deal, out double gain, out double cost);
            double aid = Math.Min(cost, GetAidValue(deal));
            return Math.Clamp((int)((gain - cost + aid) / 500 - aid / AidValuePerRelation), -60, 60);
        }

        public static int GetAttitudeLevel(DiplomacyDeal deal)
        {
            if (IsPureGift(deal)) return 3;

            double gain = GetGainAndRequired(deal, out double required);
            if (required <= 0) return 3;
            double ratio = gain / required;
            if (ratio >= 1.2) return 3;
            if (ratio >= 0.8) return 2;
            if (ratio >= 0.3) return 1;
            return 0;
        }

        public static string GetAttitudeText(int level)
        {
            switch (level)
            {
                case 3: return "欣然应允";
                case 2: return "有所考虑";
                case 1: return "颇为不满";
                default: return "不屑一顾";
            }
        }

        public static DiplomacyResponse Respond(DiplomacyDeal deal)
        {
            string invalid = deal.GetInvalidReason(false);
            if (invalid != null)
            {
                return new DiplomacyResponse { Kind = DiplomacyResponseKind.Reject, Text = invalid };
            }

            var relation = deal.GetRelation();
            if (deal.ReplyEagerness == null && relation.NegotiationCount >= MaxNegotiationsPerMonth)
            {
                return new DiplomacyResponse { Kind = DiplomacyResponseKind.Refuse, Text = "此事已议过多次，改日再谈吧。" };
            }

            if (IsPureGift(deal))
            {
                return new DiplomacyResponse { Kind = DiplomacyResponseKind.Accept, Text = "盛情难却，却之不恭。" };
            }

            if (deal.HasRequestTribute)
            {
                int monthlyCap = DiplomacyTreatyHelper.EstimateMonthlyTributeCapacity(deal.Target, deal.RequestTributeMonths);
                long maxAffordableMonthly = Math.Max(2000L, (long)(monthlyCap * 1.25));
                long firstMonthLiquidity = (long)(deal.Target.Capital?.Fund ?? 0)
                    + Math.Max(0, deal.Target.Capital?.ExpectedNetFund ?? 0)
                    + DiplomacyTreatyHelper.GetFactionSpareFundExcludingCapital(deal.Target);
                if (deal.RequestTributeFund > maxAffordableMonthly || firstMonthLiquidity < deal.RequestTributeFund)
                {
                    return new DiplomacyResponse
                    {
                        Kind = DiplomacyResponseKind.Reject,
                        Text = "此等岁币远超我国库岁入，纵使应下亦无力如期履约，恕难从命。"
                    };
                }
            }

            int score = Evaluate(deal);
            if (score >= 0)
            {
                bool aided = GetMaterialValue(deal) < 0 && GetAidValue(deal) > 0;
                return new DiplomacyResponse { Kind = DiplomacyResponseKind.Accept, Text = aided ? "两家素来交好，些许钱粮，权当相助。" : "此议甚合我意，便依此缔约。" };
            }

            if (IsOnlyGiving(deal) && deal.GiveArchitectures.Count > 0)
            {
                Architecture threatened = deal.GiveArchitectures.FirstOrDefault(a => IsThreatenedFor(a, deal.Target));
                return new DiplomacyResponse
                {
                    Kind = DiplomacyResponseKind.Reject,
                    Text = threatened != null ? threatened.Name + "城下敌军压境，危在旦夕，恕不敢受。" : "此城强邻环伺，我军难以久守，恕不敢受。"
                };
            }

            int deficit = -score;
            Architecture source = deal.SourceArchitecture;
            Architecture capital = deal.Target.Capital;
            int reservedMarriageFee = deal.GetMarriageBetrothalFee();
            int extraFund = RoundUp(deficit / GetFundFactor(capital), 1000);
            if (source != null && extraFund <= source.Fund - deal.GiveFund - reservedMarriageFee && IsEnoughWith(deal, extraFund, 0))
            {
                return new DiplomacyResponse
                {
                    Kind = DiplomacyResponseKind.Counter,
                    ExtraFund = extraFund,
                    Text = "若再添资金 " + extraFund.ToString("N0") + "，此事可成。"
                };
            }
            int extraFood = RoundUp(deficit * FoodPerFund / GetFoodFactor(capital), 10000);
            if (source != null && extraFood <= source.Food - deal.GiveFood && IsEnoughWith(deal, 0, extraFood))
            {
                return new DiplomacyResponse
                {
                    Kind = DiplomacyResponseKind.Counter,
                    ExtraFood = extraFood,
                    Text = "若再添粮草 " + extraFood.ToString("N0") + "，此事可成。"
                };
            }
            if (deal.RequestArchitectures.Count > 0)
            {
                return new DiplomacyResponse { Kind = DiplomacyResponseKind.Reject, Text = "城池乃立国之本，非钱粮所能易，须以城池相换。" };
            }
            if (deal.TargetBecomesVassal)
            {
                return new DiplomacyResponse { Kind = DiplomacyResponseKind.Reject, Text = "大丈夫岂能久居人下，休要妄想！" };
            }
            return new DiplomacyResponse { Kind = DiplomacyResponseKind.Reject, Text = "条件相差太远，恕难从命。" };
        }

        private static bool IsEnoughWith(DiplomacyDeal deal, int extraFund, int extraFood)
        {
            deal.GiveFund += extraFund;
            deal.GiveFood += extraFood;
            bool enough = Evaluate(deal) >= 0;
            deal.GiveFund -= extraFund;
            deal.GiveFood -= extraFood;
            return enough;
        }

        public static void RecordFailure(DiplomacyDeal deal)
        {
            var relation = deal.GetRelation();
            if (relation == null) return;

            relation.NegotiationCount++;
            if (GetAttitudeLevel(deal) == 0)
            {
                relation.Worsen(5);
            }
        }

        private static int RoundUp(double value, int unit)
        {
            return (int)Math.Ceiling(value / unit) * unit;
        }

        public static bool TryBalanceProposal(DiplomacyDeal deal)
        {
            Architecture source = deal.SourceArchitecture;
            if (source == null || source.BelongedFaction != deal.Source || deal.Target.Capital == null) return false;

            int marriageFee = deal.GetMarriageBetrothalFee();
            if (source.Fund - source.EnoughFund < marriageFee) return false;
            int fundBudget = Math.Max(0, source.Fund - source.EnoughFund - marriageFee);
            int foodBudget = Math.Max(0, source.Food - source.EnoughFood);
            deal.GiveFund = 0;
            deal.GiveFood = 0;
            FillProposalResources(deal, fundBudget, foodBudget);
            if (Evaluate(deal) >= 0) return deal.GetInvalidReason(false) == null;

            if (deal.TruceDays <= 0 || deal.AllianceMonths > 0 || deal.GiveArchitectures.Count > 0 ||
                deal.Source.ArchitectureCount < 3 || (double)deal.Target.Power / Math.Max(1, deal.Source.Power) <= 3)
                return false;

            foreach (var city in deal.GetGivableArchitectures()
                .Where(a => !a.HasHostileTroopsInView() && IsLinkedTo(a, deal.Target))
                .OrderBy(GetArchitectureValue))
            {
                deal.GiveArchitectures.Add(city);
                deal.GiveFund = 0;
                deal.GiveFood = 0;
                FillProposalResources(deal, fundBudget, foodBudget);
                if (Evaluate(deal) >= 0 && deal.GetInvalidReason(false) == null) return true;
                deal.GiveArchitectures.Remove(city);
            }
            return false;
        }

        private static void FillProposalResources(DiplomacyDeal deal, int fundBudget, int foodBudget)
        {
            double deficit = Math.Max(0, -Evaluate(deal));
            deal.GiveFund = (int)Math.Min(fundBudget, Math.Ceiling(deficit / GetFundFactor(deal.Target.Capital) / 1000) * 1000);
            deficit = Math.Max(0, -Evaluate(deal));
            deal.GiveFood = (int)Math.Min(foodBudget, Math.Ceiling(deficit * FoodPerFund / GetFoodFactor(deal.Target.Capital) / 10000) * 10000);
        }

        public const int PersuadeFee = 50000;
        public const int DenounceFee = 120000;
        public const double PersuadeLikelyChance = 0.1;

        public static string GetPersuadeBlocker(Faction source, Faction target, Person envoy)
        {
            Person leader = target.Leader;
            if (Session.Current.Scenario.IsPlayer(target)) return "玩家势力不能被劝降。";
            if (source.Reputation <= target.Reputation) return "本势力声望不高于对方。";
            if (source.Army == 0 || source.Army < target.Army * 5) return "本势力兵力不足对方的五倍。";
            if (!source.GetPersuadableFactions().Contains(target)) return "只能劝降与本势力领地相接且有路线相连的势力。";
            if (leader.Hates(envoy)) return "对方君主厌恶这名使者。";

            int closeness = leader.IsCloseTo(envoy) ? 50 : 10;
            int persuasion = closeness * 10 + envoy.ConvinceAbility + (envoy.Politics + envoy.Intelligence) * envoy.Calmness;
            int resistance = Person.GetIdealOffset(envoy, leader) * 20 + (leader.Intelligence + leader.Politics) * leader.Calmness;
            return persuasion > resistance ? null : "使者说服不了对方君主。";
        }

        public static double GetPersuadeChance(Faction target)
        {
            int ambition = target.Leader.Ambition;
            double chance = 0.3 / Math.Max(1, target.ArchitectureCount);
            return ambition > -1 ? chance * (100 / (ambition + 1)) / 100.0 : chance;
        }

        public static int GetPersuadeLevel(Faction source, Faction target, Person envoy)
        {
            if (GetPersuadeBlocker(source, target, envoy) != null) return 0;
            return GetPersuadeChance(target) >= PersuadeLikelyChance ? 3 : 2;
        }

        public static string GetPersuadeText(int level)
        {
            return level == 3 ? "颇有动摇" : level == 2 ? "尚存疑虑" : "断无可能";
        }

        public static bool IsWithinProposalBudget(DiplomacyDeal deal)
        {
            var source = deal.SourceArchitecture;
            return source != null && source.BelongedFaction == deal.Source &&
                deal.GiveFund + deal.GetMarriageBetrothalFee() <= Math.Max(0, source.Fund - source.EnoughFund) &&
                deal.GiveFood <= Math.Max(0, source.Food - source.EnoughFood);
        }
    }
}
