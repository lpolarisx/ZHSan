using GameDatas;
using GameManager;
using System;
using System.Collections.Generic;
using System.Linq;

namespace GameObjects.FactionDetail
{
    /// <summary>
    /// 一份外交条款：包含我方提供、对方提供以及双方共同条约。
    /// 支持资金、粮草、城池、定期贡赋、释放/赎还俘虏、名宝、质子、停战、互不侵犯、
    /// 时效性军事同盟、军事通行（借道）、共同讨伐、请求援军、开通商路、联姻与称臣归附。
    /// </summary>
    public class DiplomacyDeal
    {
        /// <summary>
        /// 停战可选天数，0表示不停战（3/6/12/24个月）
        /// </summary>
        public static readonly int[] TruceOptions = { 0, 90, 180, 360, 720 };

        /// <summary>
        /// 互不侵犯可选月数
        /// </summary>
        public static readonly int[] NonAggressionOptions = { 0, 6, 12, 24 };

        /// <summary>
        /// 主动缔结军事同盟可选月数
        /// </summary>
        public static readonly int[] AllianceMonthOptions = { 0, 6, 12, 24, 36 };

        /// <summary>
        /// 军事通行（借道）可选月数
        /// </summary>
        public static readonly int[] PassageMonthOptions = { 0, 6, 12, 24 };

        /// <summary>
        /// 地域物产通商协定可选月数
        /// </summary>
        public static readonly int[] TradeOptions = ResourceTradeHelper.TradeMonthOptions;

        /// <summary>
        /// 定期贡赋可选月数与每月档位
        /// </summary>
        public static readonly int[] TributeMonthOptions = { 6, 12, 24 };
        public static readonly int[] TributeAmountOptions = { 2000, 5000, 10000, 20000 };

        /// <summary>
        /// 质子留质可选月数
        /// </summary>
        public static readonly int[] HostageMonthOptions = { 12, 24 };

        /// <summary>
        /// 联姻默认姻亲纽带月数、共同讨伐默认月数、藩属默认月数
        /// </summary>
        public const int DefaultMarriageMonths = 36;
        public const int DefaultJointCampaignMonths = 12;
        public const int DefaultVassalMonths = 24;

        public Faction Source;
        public Faction Target;

        /// <summary>
        /// 提议方出钱粮的城池，对方给的钱粮也运到这里
        /// </summary>
        public Architecture SourceArchitecture;

        /// <summary>
        /// 提议方的使者，影响对方的态度，可以派几个人同去。对方遣使来访时为空
        /// </summary>
        public List<Person> Envoys = new List<Person>();

        // === 我方提供 ===
        public int GiveFund;
        public int GiveFood;
        public List<Architecture> GiveArchitectures = new List<Architecture>();
        public int GiveTributeFund;
        public int GiveTributeMonths;
        public List<Captive> GiveCaptives = new List<Captive>();
        public List<Treasure> GiveTreasures = new List<Treasure>();
        public Person GiveHostagePerson;
        public bool SourceBecomesVassal;

        // === 对方提供 ===
        public int RequestFund;
        public int RequestFood;
        public List<Architecture> RequestArchitectures = new List<Architecture>();
        public int RequestTributeFund;
        public int RequestTributeMonths;
        public List<Captive> RequestCaptives = new List<Captive>();
        public List<Treasure> RequestTreasures = new List<Treasure>();
        public Person RequestHostagePerson;
        public bool TargetBecomesVassal;
        public Faction RequestReinforceTarget;

        // === 双方共同条约 ===
        public int TruceDays;
        public int NonAggressionMonths;
        public int AllianceMonths;
        public int MilitaryPassageMonths;
        public int TradeMonths;
        public Faction JointCampaignTarget;
        public bool Marriage;
        public Person SourceMarriagePerson;
        public Person TargetMarriagePerson;
        public int PaidMarriageFee;

        /// <summary>
        /// 质子期限月数（GiveHostagePerson 或 RequestHostagePerson 任一不为空时生效）
        /// </summary>
        public int HostageMonths = 12;

        /// <summary>
        /// 藩属期限月数
        /// </summary>
        public int VassalMonths = DefaultVassalMonths;

        /// <summary>
        /// 兼容旧代码属性：是否包含军事同盟条款
        /// </summary>
        public bool Alliance
        {
            get => this.AllianceMonths > 0;
            set => this.AllianceMonths = value ? (this.AllianceMonths > 0 ? this.AllianceMonths : 12) : 0;
        }

        /// <summary>
        /// 回复来使时，对方为促成自己的提议肯多让的价值
        /// </summary>
        public int? ReplyEagerness;

        public DiplomacyDeal(Faction source, Faction target, Architecture sourceArchitecture)
        {
            this.Source = source;
            this.Target = target;
            this.SourceArchitecture = sourceArchitecture;
        }

        /// <summary>
        /// 主使：政治最高的那位，带着条款去交割，其余是随行
        /// </summary>
        public Person LeadEnvoy => this.Envoys.Count == 0 ? null : this.Envoys.MaxBy(x => x.Politics);

        public bool HasGiveTribute => GiveTributeFund > 0 && GiveTributeMonths > 0;
        public bool HasRequestTribute => RequestTributeFund > 0 && RequestTributeMonths > 0;
        public bool HasSpecificMarriagePersons => Marriage && SourceMarriagePerson != null && TargetMarriagePerson != null;
        public bool IsSourceMarryingTargetFemale => HasSpecificMarriagePersons && !SourceMarriagePerson.Sex && TargetMarriagePerson.Sex;
        public bool IsSourceMarryingOutFemale => HasSpecificMarriagePersons && SourceMarriagePerson.Sex && !TargetMarriagePerson.Sex;

        /// <summary>
        /// 当前协议需由提议方承担的联姻礼金（使者已出发则取实际预扣数额）
        /// </summary>
        public int GetMarriageBetrothalFee()
        {
            if (!this.Marriage) return 0;
            if (this.PaidMarriageFee > 0) return this.PaidMarriageFee;
            return DiplomacyTreatyHelper.GetMarriageBetrothalFee(this.Source, this.SourceMarriagePerson, this.Target, this.TargetMarriagePerson);
        }

        public bool IsEmpty =>
            GiveFund == 0 && GiveFood == 0 && GiveArchitectures.Count == 0 && !HasGiveTribute
            && GiveCaptives.Count == 0 && GiveTreasures.Count == 0 && GiveHostagePerson == null && !SourceBecomesVassal
            && RequestFund == 0 && RequestFood == 0 && RequestArchitectures.Count == 0 && !HasRequestTribute
            && RequestCaptives.Count == 0 && RequestTreasures.Count == 0 && RequestHostagePerson == null && !TargetBecomesVassal
            && RequestReinforceTarget == null
            && TruceDays == 0 && NonAggressionMonths == 0 && AllianceMonths == 0 && MilitaryPassageMonths == 0
            && TradeMonths == 0 && JointCampaignTarget == null && !Marriage;

        /// <summary>
        /// 清空所有谈判条款（保留双方势力与使者）
        /// </summary>
        public void ClearTerms()
        {
            GiveFund = 0;
            GiveFood = 0;
            GiveArchitectures.Clear();
            GiveTributeFund = 0;
            GiveTributeMonths = 0;
            GiveCaptives.Clear();
            GiveTreasures.Clear();
            GiveHostagePerson = null;
            SourceBecomesVassal = false;

            RequestFund = 0;
            RequestFood = 0;
            RequestArchitectures.Clear();
            RequestTributeFund = 0;
            RequestTributeMonths = 0;
            RequestCaptives.Clear();
            RequestTreasures.Clear();
            RequestHostagePerson = null;
            TargetBecomesVassal = false;
            RequestReinforceTarget = null;

            TruceDays = 0;
            NonAggressionMonths = 0;
            AllianceMonths = 0;
            MilitaryPassageMonths = 0;
            TradeMonths = 0;
            JointCampaignTarget = null;
            Marriage = false;
            SourceMarriagePerson = null;
            TargetMarriagePerson = null;
            PaidMarriageFee = 0;
            HostageMonths = 12;
            VassalMonths = DefaultVassalMonths;
        }

        /// <summary>
        /// 估算使者从 sourceArch 出发抵达 target 都城所需天数（与 Person.GoToNegotiation 保持一致）
        /// </summary>
        public static int EstimateTravelDays(Architecture sourceArch, Faction target)
        {
            if (sourceArch == null || target?.Capital == null) return 0;
            if (sourceArch == target.Capital) return 1;
            int days = (int)Math.Ceiling(Session.Current.Scenario.GetDistance(sourceArch.Position, target.Capital.Position) / 10.0) * Session.Parameters.DayInTurn;
            return Math.Clamp(days, 1, 5);
        }

        /// <summary>
        /// 换成对方的立场：对方给出的变成索要的。用于玩家对AI的来使还价
        /// </summary>
        public DiplomacyDeal Reverse(Architecture sourceArchitecture)
        {
            return new DiplomacyDeal(this.Target, this.Source, sourceArchitecture)
            {
                GiveFund = this.RequestFund,
                GiveFood = this.RequestFood,
                GiveArchitectures = new List<Architecture>(this.RequestArchitectures),
                GiveTributeFund = this.RequestTributeFund,
                GiveTributeMonths = this.RequestTributeMonths,
                GiveCaptives = new List<Captive>(this.RequestCaptives),
                GiveTreasures = new List<Treasure>(this.RequestTreasures),
                GiveHostagePerson = this.RequestHostagePerson,
                SourceBecomesVassal = this.TargetBecomesVassal,

                RequestFund = this.GiveFund,
                RequestFood = this.GiveFood,
                RequestArchitectures = new List<Architecture>(this.GiveArchitectures),
                RequestTributeFund = this.GiveTributeFund,
                RequestTributeMonths = this.GiveTributeMonths,
                RequestCaptives = new List<Captive>(this.GiveCaptives),
                RequestTreasures = new List<Treasure>(this.GiveTreasures),
                RequestHostagePerson = this.GiveHostagePerson,
                TargetBecomesVassal = this.SourceBecomesVassal,
                RequestReinforceTarget = null,

                TruceDays = this.TruceDays,
                NonAggressionMonths = this.NonAggressionMonths,
                AllianceMonths = this.AllianceMonths,
                MilitaryPassageMonths = this.MilitaryPassageMonths,
                TradeMonths = this.TradeMonths,
                JointCampaignTarget = this.JointCampaignTarget,
                Marriage = this.Marriage,
                SourceMarriagePerson = this.TargetMarriagePerson,
                TargetMarriagePerson = this.SourceMarriagePerson,
                HostageMonths = this.HostageMonths,
                VassalMonths = this.VassalMonths
            };
        }

        public DiplomacyDealConfig ToConfig()
        {
            return new DiplomacyDealConfig
            {
                SourceFactionID = Source.ID,
                TargetFactionID = Target.ID,
                SourceArchitectureID = SourceArchitecture?.ID ?? -1,
                CompanionIDs = Envoys.Where(x => x != LeadEnvoy).Select(x => x.ID).ToList(),
                GiveFund = GiveFund,
                GiveFood = GiveFood,
                GiveArchitectureIDs = GiveArchitectures.Select(x => x.ID).ToList(),
                GiveTributeFund = GiveTributeFund,
                GiveTributeMonths = GiveTributeMonths,
                GiveCaptivePersonIDs = GiveCaptives.Where(x => x?.CaptivePerson != null).Select(x => x.CaptivePerson.ID).ToList(),
                GiveTreasureIDs = GiveTreasures.Where(x => x != null).Select(x => x.ID).ToList(),
                GiveHostagePersonID = GiveHostagePerson?.ID ?? 0,
                SourceBecomesVassal = SourceBecomesVassal,

                RequestFund = RequestFund,
                RequestFood = RequestFood,
                RequestArchitectureIDs = RequestArchitectures.Select(x => x.ID).ToList(),
                RequestTributeFund = RequestTributeFund,
                RequestTributeMonths = RequestTributeMonths,
                RequestCaptivePersonIDs = RequestCaptives.Where(x => x?.CaptivePerson != null).Select(x => x.CaptivePerson.ID).ToList(),
                RequestTreasureIDs = RequestTreasures.Where(x => x != null).Select(x => x.ID).ToList(),
                RequestHostagePersonID = RequestHostagePerson?.ID ?? 0,
                TargetBecomesVassal = TargetBecomesVassal,
                RequestReinforceTargetFactionID = RequestReinforceTarget?.ID ?? 0,

                TruceDays = TruceDays,
                NonAggressionMonths = NonAggressionMonths,
                Alliance = AllianceMonths > 0,
                AllianceMonths = AllianceMonths,
                MilitaryPassageMonths = MilitaryPassageMonths,
                TradeMonths = TradeMonths,
                JointCampaignTargetFactionID = JointCampaignTarget?.ID ?? 0,
                Marriage = Marriage,
                SourceMarriagePersonID = SourceMarriagePerson?.ID ?? 0,
                TargetMarriagePersonID = TargetMarriagePerson?.ID ?? 0,
                MarriageFee = PaidMarriageFee > 0 ? PaidMarriageFee : GetMarriageBetrothalFee(),
                HostageMonths = HostageMonths,
                VassalMonths = VassalMonths
            };
        }

        /// <summary>
        /// 从存档恢复。提议方或接受方已经灭亡时返回null
        /// </summary>
        public static DiplomacyDeal FromConfig(DiplomacyDealConfig config, Person envoy)
        {
            var scenario = Session.Current.Scenario;
            Faction source = scenario.Factions.GetValueOrDefault(config.SourceFactionID);
            Faction target = scenario.Factions.GetValueOrDefault(config.TargetFactionID);
            if (source == null || target == null)
            {
                return null;
            }
            var allCaptives = scenario.GetAllCaptivesCached();
            Captive FindCaptive(int personId) => allCaptives.FirstOrDefault(c => c.CaptivePersonID == personId);

            int allianceMonths = config.AllianceMonths > 0 ? config.AllianceMonths : (config.Alliance ? 12 : 0);

            return new DiplomacyDeal(source, target, scenario.Architectures.GetValueOrDefault(config.SourceArchitectureID))
            {
                Envoys = new List<Person> { envoy }
                    .Concat((config.CompanionIDs ?? new List<int>())
                        .Select(x => scenario.AllPersons.GetValueOrDefault(x))
                        .Where(x => x != null && x != envoy))
                    .ToList(),
                GiveFund = config.GiveFund,
                GiveFood = config.GiveFood,
                GiveArchitectures = (config.GiveArchitectureIDs ?? new List<int>()).Select(x => scenario.Architectures.GetValueOrDefault(x)).Where(x => x != null).ToList(),
                GiveTributeFund = config.GiveTributeFund,
                GiveTributeMonths = config.GiveTributeMonths,
                GiveCaptives = (config.GiveCaptivePersonIDs ?? new List<int>()).Select(FindCaptive).Where(x => x != null).ToList(),
                GiveTreasures = (config.GiveTreasureIDs ?? new List<int>()).Select(x => scenario.Treasures.GetValueOrDefault(x)).Where(x => x != null).ToList(),
                GiveHostagePerson = config.GiveHostagePersonID > 0 ? scenario.AllPersons.GetValueOrDefault(config.GiveHostagePersonID) : null,
                SourceBecomesVassal = config.SourceBecomesVassal,

                RequestFund = config.RequestFund,
                RequestFood = config.RequestFood,
                RequestArchitectures = (config.RequestArchitectureIDs ?? new List<int>()).Select(x => scenario.Architectures.GetValueOrDefault(x)).Where(x => x != null).ToList(),
                RequestTributeFund = config.RequestTributeFund,
                RequestTributeMonths = config.RequestTributeMonths,
                RequestCaptives = (config.RequestCaptivePersonIDs ?? new List<int>()).Select(FindCaptive).Where(x => x != null).ToList(),
                RequestTreasures = (config.RequestTreasureIDs ?? new List<int>()).Select(x => scenario.Treasures.GetValueOrDefault(x)).Where(x => x != null).ToList(),
                RequestHostagePerson = config.RequestHostagePersonID > 0 ? scenario.AllPersons.GetValueOrDefault(config.RequestHostagePersonID) : null,
                TargetBecomesVassal = config.TargetBecomesVassal,
                RequestReinforceTarget = config.RequestReinforceTargetFactionID > 0 ? scenario.Factions.GetValueOrDefault(config.RequestReinforceTargetFactionID) : null,

                TruceDays = config.TruceDays,
                NonAggressionMonths = config.NonAggressionMonths,
                AllianceMonths = allianceMonths,
                MilitaryPassageMonths = config.MilitaryPassageMonths,
                TradeMonths = config.TradeMonths,
                JointCampaignTarget = config.JointCampaignTargetFactionID > 0 ? scenario.Factions.GetValueOrDefault(config.JointCampaignTargetFactionID) : null,
                Marriage = config.Marriage,
                SourceMarriagePerson = config.SourceMarriagePersonID > 0 ? scenario.AllPersons.GetValueOrDefault(config.SourceMarriagePersonID) : null,
                TargetMarriagePerson = config.TargetMarriagePersonID > 0 ? scenario.AllPersons.GetValueOrDefault(config.TargetMarriagePersonID) : null,
                PaidMarriageFee = Math.Max(0, config.MarriageFee),
                HostageMonths = config.HostageMonths > 0 ? config.HostageMonths : 12,
                VassalMonths = config.VassalMonths > 0 ? config.VassalMonths : DefaultVassalMonths
            };
        }

        /// <summary>
        /// 提议方能割让的城池：与对方接壤的城，都城和出钱粮的城除外
        /// </summary>
        public List<Architecture> GetGivableArchitectures()
        {
            var result = new List<Architecture>();
            foreach (var a in this.Source.Architectures)
            {
                if (a != this.Source.Capital && a != this.SourceArchitecture && DiplomacyEvaluator.IsLinkedTo(a, this.Target))
                {
                    result.Add(a);
                }
            }
            return result;
        }

        /// <summary>
        /// 能向对方索要的城池：与我方接壤的城，对方都城除外
        /// </summary>
        public List<Architecture> GetRequestableArchitectures()
        {
            var result = new List<Architecture>();
            foreach (var a in this.Target.Architectures)
            {
                if (a != this.Target.Capital && DiplomacyEvaluator.IsLinkedTo(a, this.Source))
                {
                    result.Add(a);
                }
            }
            return result;
        }

        /// <summary>
        /// 条款现在能不能交割，不能时给出原因。谈的时候和使者到达时都要检查
        /// </summary>
        public string GetInvalidReason(bool sourcePaid)
        {
            if (this.Source.Capital == null || this.Target.Capital == null)
            {
                return "一方已无都城。";
            }
            if (this.IsEmpty)
            {
                return "条款是空的。";
            }
            if (!sourcePaid && this.SourceArchitecture != null)
            {
                int marriageFee = this.GetMarriageBetrothalFee();
                int totalFundNeeded = this.GiveFund + marriageFee;
                if (totalFundNeeded > this.SourceArchitecture.Fund)
                {
                    return marriageFee > 0
                        ? $"{this.SourceArchitecture.Name}资金不足（需 {totalFundNeeded:N0}，含联姻礼金 {marriageFee:N0}）。"
                        : this.SourceArchitecture.Name + "资金不足。";
                }
                if (this.GiveFood > this.SourceArchitecture.Food)
                {
                    return this.SourceArchitecture.Name + "粮草不足。";
                }
            }
            var givable = this.GetGivableArchitectures();
            foreach (var a in this.GiveArchitectures)
            {
                if (!givable.Contains(a))
                {
                    return a.Name + (a.BelongedFaction == this.Source && a != this.Source.Capital && a != this.SourceArchitecture ? "不与对方接壤，无法割让。" : "已无法割让。");
                }
            }
            var requestable = this.GetRequestableArchitectures();
            foreach (var a in this.RequestArchitectures)
            {
                if (!requestable.Contains(a))
                {
                    return a.Name + (a.BelongedFaction == this.Target && a != this.Target.Capital ? "不与我方接壤，无法索要。" : "已不在对方手中。");
                }
            }
            if (this.RequestFund > this.Target.Capital.Fund)
            {
                return "对方都城资金不足。";
            }
            if (this.RequestFood > this.Target.Capital.Food)
            {
                return "对方都城粮草不足。";
            }

            if (this.HasGiveTribute && this.HasRequestTribute)
            {
                return "不能同时约定双方互纳定期贡赋。";
            }
            if (this.SourceBecomesVassal && this.TargetBecomesVassal)
            {
                return "不能同时约定双方互相称臣。";
            }
            if (this.GiveHostagePerson != null && this.RequestHostagePerson != null)
            {
                return "单份协议仅能约定一方遣质。";
            }

            foreach (var c in this.GiveCaptives)
            {
                if (c?.CaptivePerson == null || !c.CaptivePerson.Alive || c.BelongedFaction != this.Source || c.CaptiveFaction != this.Target)
                {
                    return "所选释放的俘虏状态已变化。";
                }
            }
            foreach (var c in this.RequestCaptives)
            {
                if (c?.CaptivePerson == null || !c.CaptivePerson.Alive || c.BelongedFaction != this.Target || c.CaptiveFaction != this.Source)
                {
                    return "所选赎还的俘虏状态已变化。";
                }
            }
            foreach (var t in this.GiveTreasures)
            {
                if (t == null || t.BelongedPerson != this.Source.Leader)
                {
                    return (t?.Name ?? "宝物") + "已不在我方君主手中。";
                }
            }
            foreach (var t in this.RequestTreasures)
            {
                if (t == null || t.BelongedPerson != this.Target.Leader)
                {
                    return (t?.Name ?? "宝物") + "已不在对方君主手中。";
                }
            }

            var relation = this.GetRelation();
            if (relation == null)
            {
                return "双方没有外交关系。";
            }

            // 质子检查
            if (this.GiveHostagePerson != null)
            {
                if (!this.GiveHostagePerson.Alive || this.GiveHostagePerson.BelongedFaction != this.Source || this.GiveHostagePerson == this.Source.Leader || this.GiveHostagePerson.IsDiplomaticHostage)
                {
                    return "所派质子已不符合遣质条件。";
                }
                if (relation.HasHostage)
                {
                    return "双方已有质子在约，须待期满后再议。";
                }
            }
            if (this.RequestHostagePerson != null)
            {
                if (!this.RequestHostagePerson.Alive || this.RequestHostagePerson.BelongedFaction != this.Target || this.RequestHostagePerson == this.Target.Leader || this.RequestHostagePerson.IsDiplomaticHostage)
                {
                    return "所索人质已不符合条件。";
                }
                if (relation.HasHostage)
                {
                    return "双方已有质子在约，须待期满后再议。";
                }
            }

            // 时效性军事同盟检查（支持新结盟与同盟续约）
            if (this.AllianceMonths > 0)
            {
                if (relation.AllianceCooldown > 0)
                {
                    return "双方解除同盟不久，" + relation.AllianceCooldown + "个月内不能再结盟。";
                }
                if (relation.IsAlliance && this.AllianceMonths <= relation.AllianceMonths)
                {
                    return $"当前军事同盟尚余 {relation.AllianceMonths} 个月，续约期限须长于现有盟期。";
                }
                int minRel = DiplomacyEvaluator.GetRequiredAllianceRelation(relation, this.Marriage);
                if (!relation.IsAlliance && relation.Relation < minRel)
                {
                    return $"双方关系需达到 {minRel} 方可缔结军事同盟（当前 {relation.Relation}）。";
                }
            }

            // 停战检查
            if (this.TruceDays > 0 && relation.Truce >= this.TruceDays)
            {
                return $"当前停战期尚余 {relation.Truce} 天，新停战期限须长于现有停战。";
            }

            // 互不侵犯检查
            if (this.NonAggressionMonths > 0)
            {
                if (relation.IsAlliance || this.AllianceMonths > 0)
                {
                    return "军事同盟已包含互不侵犯，无须重复签订。";
                }
                if (relation.Relation < -100)
                {
                    return "双方关系过于敌对（需 ≥ -100），请先签订停战协议。";
                }
                if (relation.IsNonAggression && relation.NonAggressionMonths >= this.NonAggressionMonths)
                {
                    return $"当前互不侵犯条约尚余 {relation.NonAggressionMonths} 个月，新期限须更长。";
                }
            }

            // 军事通行检查
            if (this.MilitaryPassageMonths > 0)
            {
                if (relation.IsAlliance || this.AllianceMonths > 0)
                {
                    return "军事同盟已含借道通行权限，无须重复签订。";
                }
                if (relation.Relation < 0 && this.NonAggressionMonths == 0 && !relation.IsNonAggression)
                {
                    return "双方关系须达到中立及以上（≥ 0）或同签互不侵犯，方可约定军事通行。";
                }
                if (relation.IsMilitaryPassage && relation.MilitaryPassageMonths >= this.MilitaryPassageMonths)
                {
                    return $"当前军事通行协定尚余 {relation.MilitaryPassageMonths} 个月，新期限须更长。";
                }
            }

            // 共同讨伐检查
            if (this.JointCampaignTarget != null)
            {
                if (this.JointCampaignTarget == this.Source || this.JointCampaignTarget == this.Target || this.JointCampaignTarget.ArchitectureCount == 0)
                {
                    return "共同讨伐目标势力无效或已灭亡。";
                }
                if (Session.Current.Scenario.TryGetDiplomaticRelation(this.Target.ID, this.JointCampaignTarget.ID, out var tRel) && tRel.IsAlliance)
                {
                    return $"对方与{this.JointCampaignTarget.Name}尚在同盟中，不会参与讨伐。";
                }
                if (Session.Current.Scenario.TryGetDiplomaticRelation(this.Source.ID, this.JointCampaignTarget.ID, out var sRel) && sRel.IsAlliance)
                {
                    return $"我方与{this.JointCampaignTarget.Name}尚在同盟中，不能发起共同讨伐。";
                }
            }

            // 请求援军检查
            if (this.RequestReinforceTarget != null)
            {
                if (this.RequestReinforceTarget == this.Source || this.RequestReinforceTarget == this.Target || this.RequestReinforceTarget.ArchitectureCount == 0)
                {
                    return "请求援军针对的敌对势力无效或已灭亡。";
                }
                if (!relation.IsAlliance && this.AllianceMonths == 0 && relation.Relation < 30)
                {
                    return "双方须为同盟或关系达到 30 以上方可请求出兵驰援。";
                }
                if (Session.Current.Scenario.TryGetDiplomaticRelation(this.Target.ID, this.RequestReinforceTarget.ID, out var tRel) && tRel.IsAlliance)
                {
                    return $"对方与{this.RequestReinforceTarget.Name}为同盟，无法出兵援救。";
                }
            }

            // 联姻检查
            if (this.Marriage)
            {
                if (relation.HasMarriage)
                {
                    return $"双方已结姻亲（余 {relation.MarriageMonths} 个月），无须重复联姻。";
                }
                if (relation.Relation < 20)
                {
                    return "双方关系须达到 20 以上方可提请联姻。";
                }
                if ((this.SourceMarriagePerson != null) != (this.TargetMarriagePerson != null))
                {
                    return "指定人物联姻须同时选定双方人选。";
                }
                if (this.SourceMarriagePerson != null && this.TargetMarriagePerson != null)
                {
                    if (!DiplomacyTreatyHelper.CanMarryDiplomatically(
                        this.SourceMarriagePerson, this.Source, this.TargetMarriagePerson, this.Target, out string marriageReason))
                    {
                        return marriageReason;
                    }
                    if (this.Envoys != null && this.Envoys.Contains(this.SourceMarriagePerson))
                    {
                        return $"{this.SourceMarriagePerson.Name}乃此次婚配当事人，不便兼充议亲使者，请另择他人出使。";
                    }
                }
            }

            // 称臣归附检查
            if (this.SourceBecomesVassal || this.TargetBecomesVassal)
            {
                if (relation.HasVassal)
                {
                    return "双方已存在藩属关系。";
                }
                Faction sub = this.SourceBecomesVassal ? this.Source : this.Target;
                if (sub != null && sub.IsVassalOfAny())
                {
                    return $"{sub.Name}已向其他势力称臣，不能重复归附。";
                }
            }

            // 物产通商检查
            if (this.TradeMonths > 0)
            {
                if (relation.Relation < 0 && !relation.IsAlliance && this.AllianceMonths == 0)
                {
                    return "双方关系须达到中立及以上（≥0）方可通商。";
                }
                if (relation.IsTrading && relation.TradeMonths >= this.TradeMonths)
                {
                    return $"双方物产通商协定尚余 {relation.TradeMonths} 个月，续约须选更长期限。";
                }
                if (!relation.IsTrading)
                {
                    int srcUsed = ResourceTradeHelper.GetActiveTradePactCount(this.Source);
                    int srcMax = ResourceTradeHelper.GetMaxTradePacts(this.Source);
                    if (srcUsed >= srcMax)
                    {
                        return $"我方通商协定已达上限（{srcUsed}/{srcMax}）。";
                    }
                    int dstUsed = ResourceTradeHelper.GetActiveTradePactCount(this.Target);
                    int dstMax = ResourceTradeHelper.GetMaxTradePacts(this.Target);
                    if (dstUsed >= dstMax)
                    {
                        return $"对方通商协定已达上限（{dstUsed}/{dstMax}）。";
                    }
                }
                ResourceTradeHelper.GetTradePairSummary(this.Source, this.Target, relation.IsAlliance || this.AllianceMonths > 0, out var exports, out var imports, out _, out var route);
                if (!route.IsReachable)
                {
                    return route.Status == TradeRouteStatus.BlockedByHostile
                        ? "商路被敌对势力阻断，无法通商。"
                        : $"双方距离过远（超过{ResourceTradeHelper.MaxTransitFactions}方借道上限），无法通商。";
                }
                if (exports.Count == 0 && imports.Count == 0)
                {
                    return "双方没有可互补交易的地域物产。";
                }
            }
            return null;
        }

        public DiplomaticRelation GetRelation()
        {
            Session.Current.Scenario.TryGetDiplomaticRelation(this.Source.ID, this.Target.ID, out var relation);
            return relation;
        }

        /// <summary>
        /// 使者出发时先扣下提议方的钱粮及联姻礼金，由使者带去
        /// </summary>
        public void PaySource()
        {
            int marriageFee = this.GetMarriageBetrothalFee();
            this.PaidMarriageFee = marriageFee;
            this.SourceArchitecture.DecreaseFund(this.GiveFund + marriageFee);
            this.SourceArchitecture.DecreaseFood(this.GiveFood);
        }

        /// <summary>
        /// 谈不成时退回提议方的钱粮及联姻礼金
        /// </summary>
        public void RefundSource()
        {
            int marriageFee = this.PaidMarriageFee > 0 ? this.PaidMarriageFee : this.GetMarriageBetrothalFee();
            Refund(this.Source, this.SourceArchitecture, this.GiveFund + marriageFee, this.GiveFood);
            this.PaidMarriageFee = 0;
        }

        public static void RefundSource(DiplomacyDealConfig config)
        {
            var scenario = Session.Current.Scenario;
            Faction source = scenario.Factions.GetValueOrDefault(config.SourceFactionID);
            if (source != null)
            {
                Refund(source, scenario.Architectures.GetValueOrDefault(config.SourceArchitectureID), config.GiveFund + Math.Max(0, config.MarriageFee), config.GiveFood);
            }
        }

        private static void Refund(Faction source, Architecture sourceArchitecture, int fund, int food)
        {
            Architecture a = sourceArchitecture != null && sourceArchitecture.BelongedFaction == source ? sourceArchitecture : source.Capital;
            if (a != null)
            {
                a.IncreaseFund(fund);
                a.IncreaseFood(food);
            }
        }

        /// <summary>
        /// 交割所有条款并记录外交事件
        /// </summary>
        public string Execute(bool sourcePaid)
        {
            int relationGain = DiplomacyEvaluator.GetRelationGain(this);
            var parts = new List<string>();
            var scenario = Session.Current.Scenario;
            Architecture receiver = this.SourceArchitecture != null && this.SourceArchitecture.BelongedFaction == this.Source ? this.SourceArchitecture : this.Source.Capital;

            if (!sourcePaid)
            {
                this.PaySource();
            }
            if (this.GiveFund > 0) this.Target.Capital.IncreaseFund(this.GiveFund);
            if (this.GiveFood > 0) this.Target.Capital.IncreaseFood(this.GiveFood);

            if (this.RequestFund > 0 || this.RequestFood > 0)
            {
                int days = Math.Max(1, scenario.GetTransferFundDays(this.Target.Capital, receiver));
                this.Target.Capital.DecreaseFund(this.RequestFund);
                this.Target.Capital.DecreaseFood(this.RequestFood);
                if (this.RequestFund > 0) receiver.AddFundPack(this.RequestFund, days, this.Target.Capital.ID);
                if (this.RequestFood > 0) receiver.AddFoodPack(this.RequestFood, days, this.Target.Capital.ID);
                var goods = new List<string>();
                if (this.RequestFund > 0) goods.Add("资金" + this.RequestFund.ToString("N0"));
                if (this.RequestFood > 0) goods.Add("粮草" + this.RequestFood.ToString("N0"));
                parts.Add(string.Join("、", goods) + "将于" + days + "日后运抵" + receiver.Name);
            }

            foreach (var a in this.GiveArchitectures)
            {
                this.Source.CedeArchitecture(a, this.Target);
            }
            foreach (var a in this.RequestArchitectures)
            {
                this.Target.CedeArchitecture(a, this.Source);
            }
            foreach (var a in this.GiveArchitectures.Concat(this.RequestArchitectures))
            {
                if (scenario.IsPlayer(a.BelongedFaction) && a.BelongedSection?.AIDetail?.AutoRun == true)
                {
                    parts.Add(a.Name + "归入委任的" + a.BelongedSection.Name + "，由电脑运行");
                }
            }

            // 俘虏交换/释放
            if (this.GiveCaptives.Count > 0)
            {
                var names = new List<string>();
                foreach (var c in this.GiveCaptives.ToList())
                {
                    if (c?.CaptivePerson != null && c.BelongedFaction == this.Source)
                    {
                        names.Add(c.CaptivePerson.Name);
                        c.ReleaseByDiplomacy();
                    }
                }
                if (names.Count > 0)
                {
                    parts.Add("释放对方俘虏：" + string.Join("、", names));
                }
            }
            if (this.RequestCaptives.Count > 0)
            {
                var names = new List<string>();
                foreach (var c in this.RequestCaptives.ToList())
                {
                    if (c?.CaptivePerson != null && c.BelongedFaction == this.Target)
                    {
                        names.Add(c.CaptivePerson.Name);
                        c.ReleaseByDiplomacy();
                    }
                }
                if (names.Count > 0)
                {
                    parts.Add("赎还我方俘虏：" + string.Join("、", names));
                }
            }

            // 名宝赠予/索取
            foreach (var t in this.GiveTreasures.ToList())
            {
                if (t != null && t.BelongedPerson == this.Source.Leader)
                {
                    this.Source.Leader.LoseTreasure(t);
                    this.Target.Leader.ReceiveTreasure(t);
                    parts.Add("赠予名宝「" + t.Name + "」");
                }
            }
            foreach (var t in this.RequestTreasures.ToList())
            {
                if (t != null && t.BelongedPerson == this.Target.Leader)
                {
                    this.Target.Leader.LoseTreasure(t);
                    this.Source.Leader.ReceiveTreasure(t);
                    parts.Add("获赠名宝「" + t.Name + "」");
                }
            }

            var relation = this.GetRelation();
            string primaryRecordKind = "Deal";
            if (relation != null)
            {
                int before = relation.Relation;
                if (relationGain > 0)
                {
                    // 关系独立于同盟，不再强制卡在阈值×0.95，上限 500
                    int cap = Math.Max(relation.Relation, 500);
                    relation.Relation = Math.Min(cap, relation.Relation + relationGain);
                }
                else if (relationGain < 0)
                {
                    relation.Worsen(-relationGain);
                }

                // 主动缔结时效性军事同盟
                if (this.AllianceMonths > 0)
                {
                    bool wasAllied = relation.IsAlliance;
                    relation.AllianceMonths = Math.Max(relation.AllianceMonths, this.AllianceMonths);
                    relation.NonAggressionMonths = 0; // 同盟包含更高阶和平约束
                    // 结盟附带至少 6 个月停战，防止刚结盟就被 AI 解除
                    int allianceTruce = Math.Max(this.TruceDays, Math.Min(DiplomacyEvaluator.AllianceTruceDays, this.AllianceMonths * 30));
                    if (allianceTruce > relation.Truce) relation.Truce = allianceTruce;
                    relation.Relation = Math.Max(relation.Relation, 120);
                    parts.Add((wasAllied ? "续订" : "缔结") + MonthsText(this.AllianceMonths) + "军事同盟");
                    primaryRecordKind = "Alliance";
                }
                else if (this.TruceDays > relation.Truce)
                {
                    relation.Truce = this.TruceDays;
                    parts.Add("缔结" + TruceText(this.TruceDays) + "停战协议");
                    if (primaryRecordKind == "Deal") primaryRecordKind = "Truce";
                }

                // 互不侵犯
                if (this.NonAggressionMonths > relation.NonAggressionMonths && !relation.IsAlliance)
                {
                    relation.NonAggressionMonths = this.NonAggressionMonths;
                    parts.Add("缔结" + MonthsText(this.NonAggressionMonths) + "互不侵犯条约");
                    if (primaryRecordKind == "Deal") primaryRecordKind = "NonAggression";
                }

                // 军事通行（借道）
                if (this.MilitaryPassageMonths > relation.MilitaryPassageMonths && !relation.IsAlliance)
                {
                    relation.MilitaryPassageMonths = this.MilitaryPassageMonths;
                    parts.Add("缔结" + MonthsText(this.MilitaryPassageMonths) + "军事通行（借道）协定");
                    if (primaryRecordKind == "Deal") primaryRecordKind = "MilitaryPassage";
                }

                // 物产通商
                if (this.TradeMonths > relation.TradeMonths && (relation.Relation >= 0 || relation.IsAlliance))
                {
                    relation.TradeMonths = this.TradeMonths;
                    parts.Add("缔结" + TradeText(this.TradeMonths) + "物产通商协定");
                    if (primaryRecordKind == "Deal") primaryRecordKind = "Trade";
                }

                // 定期贡赋
                if (this.HasGiveTribute)
                {
                    relation.TributeFromFactionID = this.Source.ID;
                    relation.TributeMonthlyFund = this.GiveTributeFund;
                    relation.TributeMonths = this.GiveTributeMonths;
                    parts.Add($"约定每月向{this.Target.Name}进贡资金 {this.GiveTributeFund:N0}（共{MonthsText(this.GiveTributeMonths)}）");
                    if (primaryRecordKind == "Deal") primaryRecordKind = "Tribute";
                }
                else if (this.HasRequestTribute)
                {
                    relation.TributeFromFactionID = this.Target.ID;
                    relation.TributeMonthlyFund = this.RequestTributeFund;
                    relation.TributeMonths = this.RequestTributeMonths;
                    parts.Add($"约定{this.Target.Name}每月进贡资金 {this.RequestTributeFund:N0}（共{MonthsText(this.RequestTributeMonths)}）");
                    if (primaryRecordKind == "Deal") primaryRecordKind = "Tribute";
                }

                // 共同讨伐
                if (this.JointCampaignTarget != null && this.JointCampaignTarget.ArchitectureCount > 0)
                {
                    relation.JointCampaignTargetFactionID = this.JointCampaignTarget.ID;
                    relation.JointCampaignMonths = DefaultJointCampaignMonths;
                    relation.Relation += 25;
                    scenario.ChangeDiplomaticRelation(this.Source.ID, this.JointCampaignTarget.ID, -60);
                    scenario.ChangeDiplomaticRelation(this.Target.ID, this.JointCampaignTarget.ID, -80);
                    DiplomacyTreatyHelper.ApplyJointWarOrientation(this.Target, this.JointCampaignTarget);
                    parts.Add($"约定共同讨伐{this.JointCampaignTarget.Name}（{DefaultJointCampaignMonths}个月）");
                    primaryRecordKind = "JointCampaign";
                }

                // 请求援军
                if (this.RequestReinforceTarget != null && this.RequestReinforceTarget.ArchitectureCount > 0)
                {
                    relation.JointCampaignTargetFactionID = this.RequestReinforceTarget.ID;
                    relation.JointCampaignMonths = Math.Max(relation.JointCampaignMonths, 6);
                    scenario.ChangeDiplomaticRelation(this.Target.ID, this.RequestReinforceTarget.ID, -50);
                    DiplomacyTreatyHelper.ApplyJointWarOrientation(this.Target, this.RequestReinforceTarget);
                    // 若对方非玩家且已结盟，附赠急援军粮鼓舞士气
                    if (relation.IsAlliance && this.Target.Capital != null && this.Target.Capital.Food > this.Target.Capital.EnoughFood + 20000)
                    {
                        int aidFood = Math.Min(30000, (this.Target.Capital.Food - this.Target.Capital.EnoughFood) / 3);
                        if (aidFood >= 5000)
                        {
                            this.Target.Capital.DecreaseFood(aidFood);
                            int days = Math.Max(1, scenario.GetTransferFundDays(this.Target.Capital, receiver));
                            receiver.AddFoodPack(aidFood, days, this.Target.Capital.ID);
                            parts.Add($"{this.Target.Name}遣军牵制{this.RequestReinforceTarget.Name}并急运援粮 {aidFood:N0}");
                        }
                        else
                        {
                            parts.Add($"{this.Target.Name}答应发兵牵制{this.RequestReinforceTarget.Name}以解我方之围");
                        }
                    }
                    else
                    {
                        parts.Add($"{this.Target.Name}答应发兵牵制{this.RequestReinforceTarget.Name}");
                    }
                    if (primaryRecordKind == "Deal") primaryRecordKind = "Reinforce";
                }

                // 联姻
                if (this.Marriage)
                {
                    int marriageFee = this.PaidMarriageFee > 0 ? this.PaidMarriageFee : this.GetMarriageBetrothalFee();
                    relation.MarriageMonths = DefaultMarriageMonths;

                    if (this.HasSpecificMarriagePersons
                        && DiplomacyTreatyHelper.ExecuteDiplomaticPersonMarriage(
                            scenario, this.SourceMarriagePerson, this.Source, this.TargetMarriagePerson, this.Target,
                            out Person groom, out Person bride, out bool enteredHougong, out Architecture destArch))
                    {
                        bool royalInvolved = groom == this.Source.Leader || groom == this.Target.Leader
                            || (this.Source.Leader != null && this.SourceMarriagePerson.HasCloseStrainTo(this.Source.Leader))
                            || (this.Target.Leader != null && this.TargetMarriagePerson.HasCloseStrainTo(this.Target.Leader));
                        relation.Relation += royalInvolved ? 75 : 60;
                        this.Source.Leader?.AdjustRelation(this.Target.Leader, 20f, 5);
                        this.Target.Leader?.AdjustRelation(this.Source.Leader, 20f, 5);

                        if (this.IsSourceMarryingTargetFemale && marriageFee > 0)
                        {
                            this.Target.Capital?.IncreaseFund(marriageFee);
                        }

                        string groomFactionName = groom == this.SourceMarriagePerson ? this.Source.Name : this.Target.Name;
                        relation.MarriageNote = $"{groom.Name}×{bride.Name}";
                        string roleResult = enteredHougong ? $"入{groom.Name}后宫" : $"与{groom.Name}结为连理，赴{destArch.Name}完婚";
                        string feeNote = marriageFee > 0 ? $"，奉聘礼{marriageFee:N0}" : "";
                        parts.Add($"喜结秦晋之好（{bride.Name}远嫁{groomFactionName}，{roleResult}{feeNote}，姻亲{DefaultMarriageMonths}个月）");
                    }
                    else
                    {
                        relation.Relation += 40;
                        this.Source.Leader?.AdjustRelation(this.Target.Leader, 12f, 4);
                        this.Target.Leader?.AdjustRelation(this.Source.Leader, 12f, 4);
                        relation.MarriageNote = $"{this.Source.Name}与{this.Target.Name}宗室联姻";
                        string feeNote = marriageFee > 0 ? $"，备礼{marriageFee:N0}" : "";
                        parts.Add($"宗室互通婚好（姻亲{DefaultMarriageMonths}个月{feeNote}）");
                    }
                    primaryRecordKind = "Marriage";
                }

                // 称臣归附（藩属）
                if (this.SourceBecomesVassal)
                {
                    relation.VassalFactionID = this.Source.ID;
                    relation.VassalMonths = this.VassalMonths > 0 ? this.VassalMonths : DefaultVassalMonths;
                    relation.Relation = Math.Max(relation.Relation, 10);
                    relation.Truce = Math.Max(relation.Truce, 90);
                    this.Target.Reputation += 250;
                    parts.Add($"{this.Source.Name}向{this.Target.Name}称臣归附（{MonthsText(relation.VassalMonths)}）");
                    primaryRecordKind = "Vassal";
                }
                else if (this.TargetBecomesVassal)
                {
                    relation.VassalFactionID = this.Target.ID;
                    relation.VassalMonths = this.VassalMonths > 0 ? this.VassalMonths : DefaultVassalMonths;
                    relation.Relation = Math.Max(relation.Relation, 10);
                    relation.Truce = Math.Max(relation.Truce, 90);
                    this.Source.Reputation += 250;
                    parts.Add($"{this.Target.Name}向{this.Source.Name}称臣归附（{MonthsText(relation.VassalMonths)}）");
                    primaryRecordKind = "Vassal";
                }

                // 质子/人质
                if (this.GiveHostagePerson != null && this.GiveHostagePerson.Alive && this.GiveHostagePerson.BelongedFaction == this.Source)
                {
                    relation.HostagePersonID = this.GiveHostagePerson.ID;
                    relation.HostageOwnerFactionID = this.Source.ID;
                    relation.HostageMonths = this.HostageMonths > 0 ? this.HostageMonths : 12;
                    scenario.RefreshDiplomaticHostageCache();
                    parts.Add($"遣{this.GiveHostagePerson.Name}赴{this.Target.Name}为质（{MonthsText(relation.HostageMonths)}）");
                    if (primaryRecordKind == "Deal") primaryRecordKind = "Hostage";
                }
                else if (this.RequestHostagePerson != null && this.RequestHostagePerson.Alive && this.RequestHostagePerson.BelongedFaction == this.Target)
                {
                    relation.HostagePersonID = this.RequestHostagePerson.ID;
                    relation.HostageOwnerFactionID = this.Target.ID;
                    relation.HostageMonths = this.HostageMonths > 0 ? this.HostageMonths : 12;
                    scenario.RefreshDiplomaticHostageCache();
                    parts.Add($"{this.Target.Name}遣{this.RequestHostagePerson.Name}入质（{MonthsText(relation.HostageMonths)}）");
                    if (primaryRecordKind == "Deal") primaryRecordKind = "Hostage";
                }

                if (primaryRecordKind == "Deal" && (this.GiveCaptives.Count > 0 || this.RequestCaptives.Count > 0))
                {
                    primaryRecordKind = "Captive";
                }

                int delta = relation.Relation - before;
                parts.Add("双方关系" + (delta > 0 ? "+" + delta : delta < 0 ? delta.ToString() : "不变") + "（现为" + relation.Relation + "）");
                relation.NegotiationCount = 0;

                // 写入外交记录（非纯微额互市、或含玩家/重要条约时记入）
                bool notable = primaryRecordKind != "Deal" || this.GiveArchitectures.Count > 0 || this.RequestArchitectures.Count > 0
                    || this.GiveTreasures.Count > 0 || this.RequestTreasures.Count > 0
                    || scenario.IsPlayer(this.Source) || scenario.IsPlayer(this.Target);
                if (notable)
                {
                    string brief = $"{this.Source.Name}与{this.Target.Name}达成协议：{string.Join("；", parts.Take(3))}。";
                    scenario.AddDiplomacyRecord(this.Source, this.Target, primaryRecordKind, brief);
                }
            }

            this.Source.Leader?.AdjustRelation(this.Target.Leader, 6f, 2);
            this.Target.Leader?.AdjustRelation(this.Source.Leader, 6f, 2);

            Person lead = this.LeadEnvoy;
            foreach (var envoy in this.Envoys)
            {
                if (!envoy.Alive || envoy.BelongedFaction != this.Source) continue;

                int share = envoy == lead ? 2 : 1;
                envoy.AddPoliticsExperience(5 * share);
                envoy.IncreaseReputation(100 * share);
                envoy.IncreaseOfficerMerit(50 * share);
            }
            return string.Join("；", parts) + "。";
        }

        /// <summary>
        /// 一方的条款列成一行
        /// </summary>
        public string DescribeSide(bool giving)
        {
            var parts = new List<string>();
            int fund = giving ? this.GiveFund : this.RequestFund;
            int food = giving ? this.GiveFood : this.RequestFood;
            List<Architecture> architectures = giving ? this.GiveArchitectures : this.RequestArchitectures;
            bool hasTribute = giving ? this.HasGiveTribute : this.HasRequestTribute;
            int tribFund = giving ? this.GiveTributeFund : this.RequestTributeFund;
            int tribMonths = giving ? this.GiveTributeMonths : this.RequestTributeMonths;
            List<Captive> captives = giving ? this.GiveCaptives : this.RequestCaptives;
            List<Treasure> treasures = giving ? this.GiveTreasures : this.RequestTreasures;
            Person hostage = giving ? this.GiveHostagePerson : this.RequestHostagePerson;
            bool vassal = giving ? this.SourceBecomesVassal : this.TargetBecomesVassal;

            if (fund > 0) parts.Add("资金 " + fund.ToString("N0"));
            if (food > 0) parts.Add("粮草 " + food.ToString("N0"));
            if (architectures.Count > 0) parts.Add("城池 " + string.Join("、", architectures.Select(x => x.Name)));
            if (hasTribute) parts.Add($"定期贡赋 {tribFund:N0}/月×{tribMonths}月");
            if (captives.Count > 0) parts.Add((giving ? "释放俘虏 " : "赎还俘虏 ") + string.Join("、", captives.Select(x => x.Name)));
            if (treasures.Count > 0) parts.Add("名宝 " + string.Join("、", treasures.Select(x => x.Name)));
            if (hostage != null) parts.Add($"质子 {hostage.Name}({HostageMonths}月)");
            if (vassal) parts.Add($"称臣归附({VassalMonths}月)");
            if (!giving && this.RequestReinforceTarget != null) parts.Add($"出兵牵制 {this.RequestReinforceTarget.Name}");

            return parts.Count == 0 ? "无" : string.Join("、", parts);
        }

        /// <summary>
        /// 双方共同条约列成一行
        /// </summary>
        public string DescribeMutual()
        {
            var parts = new List<string>();
            if (this.TruceDays > 0) parts.Add("停战 " + TruceText(this.TruceDays));
            if (this.NonAggressionMonths > 0) parts.Add("互不侵犯 " + MonthsText(this.NonAggressionMonths));
            if (this.AllianceMonths > 0) parts.Add("军事同盟 " + MonthsText(this.AllianceMonths));
            if (this.MilitaryPassageMonths > 0) parts.Add("军事通行 " + MonthsText(this.MilitaryPassageMonths));
            if (this.TradeMonths > 0) parts.Add("通商 " + TradeText(this.TradeMonths));
            if (this.JointCampaignTarget != null) parts.Add("共同讨伐 " + this.JointCampaignTarget.Name);
            if (this.Marriage)
            {
                int fee = this.GetMarriageBetrothalFee();
                if (this.HasSpecificMarriagePersons)
                {
                    string dir = this.IsSourceMarryingTargetFemale
                        ? $"{this.SourceMarriagePerson.Name}娶{this.TargetMarriagePerson.Name}，备聘{fee:N0}"
                        : $"{this.SourceMarriagePerson.Name}远嫁{this.TargetMarriagePerson.Name}";
                    parts.Add($"联姻({dir})");
                }
                else
                {
                    parts.Add(fee > 0 ? $"宗室联姻(备礼{fee:N0})" : "宗室联姻");
                }
            }
            return parts.Count == 0 ? "无" : string.Join("、", parts);
        }

        public static string TruceText(int days)
        {
            if (days <= 0) return "无";
            return days % 360 == 0 ? (days / 360) + "年" : (days / 30) + "个月";
        }

        public static string TradeText(int months) => MonthsText(months);

        public static string MonthsText(int months)
        {
            if (months <= 0) return "无";
            return months % 12 == 0 ? (months / 12) + "年" : months + "个月";
        }
    }
}
