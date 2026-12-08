using GameDatas;
using GameManager;
using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace GameObjects.FactionDetail
{
    [DataContract]
    public class DiplomaticRelation : GameObject
    {
        /// <summary>
        /// 旧剧本/旧存档兼容迁移时赋予的默认初始同盟月数
        /// </summary>
        public const int LegacyMigratedAllianceMonths = 24;

        [DataMember]
        public int RelationFaction1ID { get; set; }

        [DataMember]
        public int RelationFaction2ID { get; set; }

        [DataMember]
        public int Relation { get; set; }

        [DataMember]
        public int Truce { get; set; }

        // 本月谈判未成的次数，每月初清零
        [DataMember]
        public int NegotiationCount { get; set; }

        // AI再次主动遣使提议之前还要等的月数
        [DataMember]
        public int ProposalCooldown { get; set; }

        // 解除同盟后还要等几个月才能再结盟
        [DataMember]
        public int AllianceCooldown { get; set; }

        // 地域物产通商协定剩余月数，0表示未通商
        [DataMember]
        public int TradeMonths { get; set; }

        // 主动缔结的军事同盟剩余月数，0表示未结盟
        [DataMember]
        public int AllianceMonths { get; set; }

        // 互不侵犯条约剩余月数，0表示未签订
        [DataMember]
        public int NonAggressionMonths { get; set; }

        // 军事通行（借道）条约剩余月数，0表示未签订
        [DataMember]
        public int MilitaryPassageMonths { get; set; }

        // 联姻纽带剩余月数，0表示无有效联姻
        [DataMember]
        public int MarriageMonths { get; set; }

        // 联姻备注
        [DataMember]
        public string MarriageNote { get; set; }

        // 定期贡赋
        [DataMember]
        public int TributeFromFactionID { get; set; }

        [DataMember]
        public int TributeMonthlyFund { get; set; }

        [DataMember]
        public int TributeMonths { get; set; }

        // 共同讨伐目标与期限
        [DataMember]
        public int JointCampaignTargetFactionID { get; set; }

        [DataMember]
        public int JointCampaignMonths { get; set; }

        // 藩属归附（称臣方与期限）
        [DataMember]
        public int VassalFactionID { get; set; }

        [DataMember]
        public int VassalMonths { get; set; }

        // 质子/人质
        [DataMember]
        public int HostagePersonID { get; set; }

        [DataMember]
        public int HostageOwnerFactionID { get; set; }

        [DataMember]
        public int HostageMonths { get; set; }

        // 册封与拥立进贡冷却月数
        [DataMember]
        public int ConferCooldown { get; set; }

        [DataMember]
        public int HomageCooldown { get; set; }

        /// <summary>
        /// 是否需要在加载完全局配置后执行旧剧本/旧存档的初始同盟迁移（不序列化）
        /// </summary>
        internal bool NeedsLegacyAllianceMigration { get; set; }

        /// <summary>
        /// 双方是否同盟：仅由主动缔结的时效性同盟决定，不再依赖关系固定阈值自动结盟
        /// </summary>
        public bool IsAlliance => AllianceMonths > 0;

        /// <summary>
        /// 是否处于互不侵犯条约期
        /// </summary>
        public bool IsNonAggression => NonAggressionMonths > 0;

        /// <summary>
        /// 是否拥有军事通行（借道）协定
        /// </summary>
        public bool IsMilitaryPassage => MilitaryPassageMonths > 0;

        /// <summary>
        /// 双方是否处于有效通商状态（有剩余月数且关系不低于中立或为同盟）
        /// </summary>
        public bool IsTrading => TradeMonths > 0 && (Relation >= 0 || IsAlliance);

        /// <summary>
        /// 双方是否处于姻亲关系期
        /// </summary>
        public bool HasMarriage => MarriageMonths > 0;

        /// <summary>
        /// 是否存在有效定期贡赋条约
        /// </summary>
        public bool HasTribute => TributeMonths > 0 && TributeMonthlyFund > 0 && TributeFromFactionID > 0;

        /// <summary>
        /// 是否存在有效共同讨伐协定
        /// </summary>
        public bool HasJointCampaign => JointCampaignMonths > 0 && JointCampaignTargetFactionID > 0;

        /// <summary>
        /// 是否存在有效藩属归附关系
        /// </summary>
        public bool HasVassal => VassalMonths > 0 && VassalFactionID > 0;

        /// <summary>
        /// 是否存在有效质子/人质条约
        /// </summary>
        public bool HasHostage => HostageMonths > 0 && HostagePersonID > 0 && HostageOwnerFactionID > 0;

        /// <summary>
        /// 双方是否存在任意和平/互不攻击类条约（军事同盟、停战、互不侵犯、军事通行、藩属归附）
        /// </summary>
        public bool IsPeaceTreatyActive => IsAlliance || Truce > 0 || IsNonAggression || IsMilitaryPassage || HasVassal;

        /// <summary>
        /// 是否存在任一条约（用于界面筛选与高亮）
        /// </summary>
        public bool HasAnyTreaty => IsAlliance || Truce > 0 || IsNonAggression || IsMilitaryPassage || IsTrading || HasMarriage || HasTribute || HasJointCampaign || HasVassal || HasHostage;

        /// <summary>
        /// 是否拥有有效借道权限（同盟、军事通行或藩属均允许借道）
        /// </summary>
        public bool AllowsMilitaryPassage => IsAlliance || IsMilitaryPassage || HasVassal;

        public Faction TributePayer => HasTribute ? Session.Current?.Scenario?.Factions.GetValueOrDefault(TributeFromFactionID) : null;

        public Faction TributeReceiver => HasTribute ? GetDiplomaticFaction(TributeFromFactionID) : null;

        public Faction JointCampaignTarget => HasJointCampaign ? Session.Current?.Scenario?.Factions.GetValueOrDefault(JointCampaignTargetFactionID) : null;

        public Faction VassalFaction => HasVassal ? Session.Current?.Scenario?.Factions.GetValueOrDefault(VassalFactionID) : null;

        public Faction OverlordFaction => HasVassal ? GetDiplomaticFaction(VassalFactionID) : null;

        public Person HostagePerson => HasHostage ? Session.Current?.Scenario?.AllPersons.GetValueOrDefault(HostagePersonID) : null;

        public Faction HostageOwner => HasHostage ? Session.Current?.Scenario?.Factions.GetValueOrDefault(HostageOwnerFactionID) : null;

        public Faction HostageHolder => HasHostage ? GetDiplomaticFaction(HostageOwnerFactionID) : null;

        public void ClearTribute()
        {
            TributeFromFactionID = 0;
            TributeMonthlyFund = 0;
            TributeMonths = 0;
        }

        public void ClearJointCampaign()
        {
            JointCampaignTargetFactionID = 0;
            JointCampaignMonths = 0;
        }

        public void ClearVassal()
        {
            VassalFactionID = 0;
            VassalMonths = 0;
        }

        public void ClearHostage()
        {
            HostagePersonID = 0;
            HostageOwnerFactionID = 0;
            HostageMonths = 0;
        }

        /// <summary>
        /// 关系下降。同盟不再靠关系阈值维持，但同盟期内不会因小事悄悄散伙；
        /// 非同盟时关系跌破中立（<0）会自动终止通商与军事通行。
        /// </summary>
        public void Worsen(int amount)
        {
            if (amount <= 0) return;
            Relation -= amount;
            if (!IsAlliance && Relation < 0)
            {
                TradeMonths = 0;
                if (Relation < -100)
                {
                    MilitaryPassageMonths = 0;
                }
            }
        }

        public DiplomaticRelation(DiplomaticRelationConfig config)
        {
            RelationFaction1ID = config.RelationFaction1ID;
            RelationFaction2ID = config.RelationFaction2ID;
            Relation = config.Relation;
            Truce = config.Truce;
            NegotiationCount = config.NegotiationCount;
            ProposalCooldown = config.ProposalCooldown;
            AllianceCooldown = config.AllianceCooldown;
            TradeMonths = config.TradeMonths;
            if (config.AllianceMonths.HasValue)
            {
                AllianceMonths = Math.Max(0, config.AllianceMonths.Value);
                NeedsLegacyAllianceMigration = false;
            }
            else
            {
                AllianceMonths = 0;
                NeedsLegacyAllianceMigration = true;
            }
            NonAggressionMonths = Math.Max(0, config.NonAggressionMonths);
            MilitaryPassageMonths = Math.Max(0, config.MilitaryPassageMonths);
            MarriageMonths = Math.Max(0, config.MarriageMonths);
            MarriageNote = config.MarriageNote;
            TributeFromFactionID = config.TributeFromFactionID;
            TributeMonthlyFund = Math.Max(0, config.TributeMonthlyFund);
            TributeMonths = Math.Max(0, config.TributeMonths);
            JointCampaignTargetFactionID = config.JointCampaignTargetFactionID;
            JointCampaignMonths = Math.Max(0, config.JointCampaignMonths);
            VassalFactionID = config.VassalFactionID;
            VassalMonths = Math.Max(0, config.VassalMonths);
            HostagePersonID = config.HostagePersonID;
            HostageOwnerFactionID = config.HostageOwnerFactionID;
            HostageMonths = Math.Max(0, config.HostageMonths);
            ConferCooldown = Math.Max(0, config.ConferCooldown);
            HomageCooldown = Math.Max(0, config.HomageCooldown);
        }

        public DiplomaticRelationConfig ToConfig()
        {
            return new DiplomaticRelationConfig
            {
                RelationFaction1ID = RelationFaction1ID,
                RelationFaction2ID = RelationFaction2ID,
                Relation = Relation,
                Truce = Truce,
                NegotiationCount = NegotiationCount,
                ProposalCooldown = ProposalCooldown,
                AllianceCooldown = AllianceCooldown,
                TradeMonths = TradeMonths,
                AllianceMonths = AllianceMonths,
                NonAggressionMonths = NonAggressionMonths,
                MilitaryPassageMonths = MilitaryPassageMonths,
                MarriageMonths = MarriageMonths,
                MarriageNote = MarriageNote,
                TributeFromFactionID = TributeFromFactionID,
                TributeMonthlyFund = TributeMonthlyFund,
                TributeMonths = TributeMonths,
                JointCampaignTargetFactionID = JointCampaignTargetFactionID,
                JointCampaignMonths = JointCampaignMonths,
                VassalFactionID = VassalFactionID,
                VassalMonths = VassalMonths,
                HostagePersonID = HostagePersonID,
                HostageOwnerFactionID = HostageOwnerFactionID,
                HostageMonths = HostageMonths,
                ConferCooldown = ConferCooldown,
                HomageCooldown = HomageCooldown,
            };
        }

        public DiplomaticRelation(int faction1ID, int faction2ID, int relation)
        {
            RelationFaction1ID = faction1ID;
            RelationFaction2ID = faction2ID;
            Relation = relation;
            NeedsLegacyAllianceMigration = false;
        }

        public Faction GetDiplomaticFaction(int factionID)
        {
            if (factionID == RelationFaction1ID)
            {
                return RelationFaction2;
            }
            if (factionID == RelationFaction2ID)
            {
                return RelationFaction1;
            }
            return null;
        }

        public int GetTheOtherFactionID(int factionID)
        {
            if (factionID == RelationFaction1ID)
            {
                return RelationFaction2ID;
            }

            return RelationFaction1ID;
        }

        // 基类按ID比较，而关系对象的ID都是0，不重写的话任意两条关系都算相等，Contains、IndexOf都会出错
        public override bool Equals(object obj)
        {
            return obj is DiplomaticRelation other
                && RelationFaction1ID == other.RelationFaction1ID
                && RelationFaction2ID == other.RelationFaction2ID;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(RelationFaction1ID, RelationFaction2ID);
        }

        public Faction RelationFaction1 => Session.Current.Scenario.Factions.GetValueOrDefault(RelationFaction1ID);

        public string RelationFaction1String => RelationFaction1?.Name ?? "----";

        public Faction RelationFaction2 => Session.Current.Scenario.Factions.GetValueOrDefault(RelationFaction2ID);

        public string RelationFaction2String => RelationFaction2?.Name ?? "----";
    }
}
