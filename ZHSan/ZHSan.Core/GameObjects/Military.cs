using GameGlobal;
using GameObjects.TroopDetail;
using Microsoft.Xna.Framework;
using System;
using System.Runtime.Serialization;
using GameManager;
using GameEnums;
using GameDatas;
using System.Collections.Generic;
using GameObjects.PersonDetail;
using Extensions;

namespace GameObjects
{
    public class Military : GameObject
    {
        private Architecture belongedArchitecture;
        public Faction BelongedFaction;
        public Troop BelongedTroop;
        private int combativity;
        private float experience;
        private Person followedLeader;
        private int injuryQuantity;
        private MilitaryKind kind;

        private int kindID { get; set; }

        /// <summary>
        /// 工兵营野外展开后的器械/工事兵种 ID（-1 表示未展开，处于行军态）
        /// </summary>
        public int DeployedKindId { get; set; } = -1;

        public bool IsDeployed => DeployedKindId > 0 && BelongedArchitecture == null;

        public bool IsEngineerUnit => RealKindID == EngineerBlueprint.EngineerKindId;

        private Person leader;

        private int leaderExperience { get; set; }
        private int morale;
        private int quantity;
        public Military ShelledMilitary;

        public int ShelledMilitaryID { get; set; }

        public Military ShellingMilitary;

        private Architecture startingArchitecture;

        private Architecture targetArchitecture;

        public void Init() {}

        public int RoutCount { get; set; }
        public int YearCreated { get; set; }
        public int TroopDamageDealt { get; set; }
        public int TroopBeDamageDealt { get; set; }
        public int ArchitectureDamageDealt { get; set; }
        public int OfficerKillCount { get; set; }
        public int CaptiveCount { get; set; }
        public int StratagemSuccessCount { get; set; }
        public int StratagemFailCount { get; set; }
        public int StratagemBeSuccessCount { get; set; }
        public int StratagemBeFailCount { get; set; }

        public int belongedArchitectureID { get; set; }

        public int KindMerit => Kind.Merit;

        public Military(MilitaryConfig config)
        {
            ID = config.Id;
            Name = config.Name;
            kindID = config.KindId;
            Quantity = config.Quantity;
            Morale = config.Morale;
            Combativity = config.Combativity;
            Experience = config.Experience;
            InjuryQuantity = config.InjuryQuantity;
            FollowedLeaderID = config.FollowedLeaderID;
            LeaderID = config.LeaderID;
            LeaderExperience = config.LeaderExperience;
            Tiredness = config.Tiredness;
            ArrivingDays = config.ArrivingDays;
            belongedArchitectureID = config.BelongedArchitectureID;
            StartingArchitectureID = config.StartingArchitectureID;
            TargetArchitectureID = config.TargetArchitectureID;
            ShelledMilitaryID = config.ShelledMilitaryID;
            RecruitmentPersonID = config.RecruitmentPersonID;
            TroopDamageDealt = config.TroopDamageDealt;
            RoutCount = config.RoutCount;
            YearCreated = config.YearCreated;
            TroopBeDamageDealt = config.TroopBeDamageDealt;
            ArchitectureDamageDealt = config.ArchitectureDamageDealt;
            StratagemSuccessCount = config.StratagemSuccessCount;
            StratagemFailCount = config.StratagemFailCount;
            StratagemBeSuccessCount = config.StratagemBeSuccessCount;
            StratagemBeFailCount = config.StratagemBeFailCount;
            OfficerKillCount = config.OfficerKillCount;
            CaptiveCount = config.CaptiveCount;
            DeployedKindId = config.DeployedKindId;
        }

        public MilitaryConfig ToConfig()
        {
            return new MilitaryConfig
            {
                Id = ID,
                Name = Name,
                KindId = kindID,  // 存真实兵种，KindID在水上会返回运兵船
                Quantity = Quantity,
                Morale = Morale,
                Combativity = Combativity,
                Experience = Experience,
                InjuryQuantity = InjuryQuantity,
                FollowedLeaderID = FollowedLeaderID,
                LeaderID = LeaderID,
                LeaderExperience = LeaderExperience,
                Tiredness = Tiredness,
                ArrivingDays = ArrivingDays,
                BelongedArchitectureID = belongedArchitectureID,
                StartingArchitectureID = StartingArchitectureID,
                TargetArchitectureID = TargetArchitectureID,
                ShelledMilitaryID = ShelledMilitaryID,
                RecruitmentPersonID = RecruitmentPersonID,
                TroopDamageDealt = TroopDamageDealt,
                RoutCount = RoutCount,
                YearCreated = YearCreated,
                TroopBeDamageDealt = TroopBeDamageDealt,
                ArchitectureDamageDealt = ArchitectureDamageDealt,
                StratagemSuccessCount = StratagemSuccessCount,
                StratagemFailCount = StratagemFailCount,
                StratagemBeSuccessCount = StratagemBeSuccessCount,
                StratagemBeFailCount = StratagemBeFailCount,
                OfficerKillCount = OfficerKillCount,
                CaptiveCount = CaptiveCount,
                DeployedKindId = DeployedKindId,
            };
        }

        public Military() {}

        public Architecture BelongedArchitecture
        {
            get
            {
                if (belongedArchitectureID == -1) return null;

                if (belongedArchitecture == null)
                {
                    belongedArchitecture = Session.Current.Scenario.Architectures.GetValueOrDefault(belongedArchitectureID);
                }
                return belongedArchitecture;
            }
            set
            {
                belongedArchitecture = value;
                belongedArchitectureID = value?.ID ?? -1;
            }
        }

        public int Tiredness { get; set; }

        public int Merit
        {
            get
            {
                return this.Kind.Merit * 2000 + this.Experience * 3 + (this.FollowedLeaderID >= 0 ? 1000 : this.LeaderExperience) * 3;
            }
        }

        public bool IsTransport => Kind.IsTransport;

        public void ApplyFollowedLeader(Troop troop)
        {
            if (this.FollowedLeader == troop.Leader)
            {
                troop.RateOfOffence += Session.Parameters.FollowedLeaderOffenceRateIncrement;
                troop.RateOfDefence += Session.Parameters.FollowedLeaderDefenceRateIncrement;
            }
        }

        public static Military Create(Architecture architecture, MilitaryKind kind)
        {
            var military = new Military
            {
                ID = Session.Current.Scenario.Militaries.GetNewId(),
                KindID = kind.ID,
                Name = kind.RecruitLimit == 1 ? kind.Name : $"{kind.Name}队",
            };
            
            architecture.AddMilitary(military);
            architecture.BelongedFaction.AddMilitary(military);
            Session.Current.Scenario.Militaries.Add(military.ID, military);
            architecture.DecreaseFund((int) (kind.CreateCost * kind.GetRateOfNewMilitary(architecture)));
            if (kind.IsTransport)
            {
                military.Quantity = kind.MaxScale;
                military.Morale = military.MoraleCeiling;
                military.Combativity = military.CombativityCeiling;
            }
            military.YearCreated = Session.Current.Scenario.Date.Year;
            return military;
        }

        public int DecreaseCombativity(int value)
        {
            var decrement = Math.Min(Combativity, value);

            Combativity -= decrement;

            return decrement;
        }

        public void DecreaseInjuryQuantity(int decrement)
        {
            InjuryQuantity -= decrement;

            InjuryQuantity = Math.Max(InjuryQuantity, 0);
        }

        public int DecreaseMorale(int value)
        {
            var decrement = Math.Min(Morale, value);
          
            Morale -= decrement;

            return decrement;
        }

        public bool DecreaseQuantity(int decrement)
        {
            this.Quantity -= decrement;
            if (this.Quantity <= 0)
            {
                this.Quantity = 0;
                return true;
            }
            return false;
        }

        public int IncreaseCombativity(int value)
        {
            var increment = Math.Min(CombativityCeiling - Combativity, value);

            Combativity += increment;

            return increment;
        }

        public void IncreaseExperience(int increment)
        {
            float expRate = Session.Current.Scenario.IsPlayer(this.BelongedFaction)
                ? 1f
                : GameObjects.FactionDetail.FactionScaleHelper.GetEffectiveAIArmyExpRate(this.BelongedFaction);
            if (this.ShelledMilitary == null)
            {
                this.experience += increment * expRate;
                if (this.experience > Session.GlobalVariables.MaxMilitaryExperience)
                {
                    this.experience = Session.GlobalVariables.MaxMilitaryExperience;
                }
            }
            else
            {
                this.ShelledMilitary.experience += increment * expRate;
                if (this.ShelledMilitary.experience > Session.GlobalVariables.MaxMilitaryExperience)
                {
                    this.ShelledMilitary.experience = Session.GlobalVariables.MaxMilitaryExperience;
                }
            }
        }

        public void IncreaseInjuryQuantity(int increment)
        {
            if (increment > 0)
            {
                InjuryQuantity += increment;
            }
        }

        public bool IncreaseLeaderExperience(int increment)
        {
            if (this.LeaderID != this.FollowedLeaderID)
            {
                this.LeaderExperience += increment;
                if (this.LeaderExperience >= 0x3e8)
                {
                    this.LeaderExperience = 0;
                    this.FollowedLeader = this.Leader;
                    return true;
                }
            }
            return false;
        }

        public int IncreaseMorale(int value)
        {
            var increment = Math.Min(MoraleCeiling - Morale, value);

            Morale += increment;

            return increment;
        }

        public bool IncreaseQuantity(int increment)
        {
            this.Quantity += increment;
            if (this.Quantity >= this.Kind.MaxScale)
            {
                this.Quantity = this.Kind.MaxScale;
                return true;
            }
            return false;
        }

        public bool IncreaseQuantity(int increment, int morale, int combativity, int experience, int leaderExperience)
        {
            if (increment > 0)
            {
                this.Morale = ((this.Quantity * this.Morale) + (increment * morale)) / (increment + this.Quantity);
                this.Combativity = ((this.Quantity * this.Combativity) + (increment * combativity)) / (increment + this.Quantity);
                this.Experience = ((this.Quantity * this.Experience) + (increment * experience)) / (increment + this.Quantity);
                this.LeaderExperience = ((this.Quantity * this.LeaderExperience) + (increment * leaderExperience)) / (increment + this.Quantity);
            }
            return this.IncreaseQuantity(increment);
        }

        public bool IsFollowedLeader(Person person)
        {
            return person.ID == FollowedLeaderID;
        }

        public void ModifyAreaByTerrainAdaptablity(GameArea area)
        {
            // 行动力
            int movability = Kind.Movability;

            for (int i = area.Count - 1; i >= 0; i--)
            {
                var point = area[i];
                var architecture = Session.Current.Scenario.GetArchitectureByPosition(point);
                var terrainKind = Session.Current.Scenario.GetTerrainKindByPosition(point);

                if ((architecture == null || BelongedFaction != architecture.BelongedFaction) && Kind.GetTerrainAdaptability(terrainKind) > movability)
                {
                    area.Area.RemoveAt(i);
                } 
                else if (Session.Current.Scenario.GetWaterPositionMapCost(Kind, point) >= 3500)
                {
                    area.Area.RemoveAt(i);
                }
            }
        }

        public void Recovery(int multiple)
        {
            if (this.InjuryQuantity > 0)
            {
                int decrement = (this.Kind.MinScale * multiple) / 2;
                if (decrement > this.InjuryQuantity)
                {
                    decrement = this.InjuryQuantity;
                }
                this.DecreaseInjuryQuantity(decrement);
                this.IncreaseQuantity(decrement);
            }
        }

        public int LoseInjuredTroop(float rate)
        {
            if (this.InjuryQuantity > 0)
            {
                int decrement = (int)(this.Kind.MinScale * rate);
                if (decrement > this.InjuryQuantity)
                {
                    decrement = this.InjuryQuantity;
                }
                this.DecreaseInjuryQuantity(decrement);
                //this.IncreaseQuantity(decrement);
                return decrement;
            }
            return 0;
        }

        public int Recovery(float rate)
        {
            if (this.InjuryQuantity > 0)
            {
                int decrement = (int) (this.Kind.MinScale * rate);
                if (decrement > this.InjuryQuantity)
                {
                    decrement = this.InjuryQuantity;
                }
                this.DecreaseInjuryQuantity(decrement);
                this.IncreaseQuantity(decrement);
                return decrement;
            }
            return 0;
        }

        public void SetShelledMilitary(Military military)
        {
            if (this.ShelledMilitary != null)
            {
                this.ShelledMilitary.ShellingMilitary = null;
            }
            this.ShelledMilitary = military;
            if (military != null)
            {
                military.ShellingMilitary = this;
            }
        }

        public static Military SimCreate(Architecture architecture, MilitaryKind kind)
        {
            var military = new Military
            {
                ID = Session.Current.Scenario.Militaries.GetNewId(),
                KindID = kind.ID,
                Name = kind.RecruitLimit == 1 ? kind.Name : $"{kind.Name}队",
            };
            
            return military;
        }

        public void SimulateSetLeader(Person person)
        {
            if (person != null)
            {
                if (this.ShelledMilitary == null)
                {
                    this.leader = person;
                    LeaderID = person.ID;
                }
                else
                {
                    this.ShelledMilitary.leader = person;
                    this.ShelledMilitary.LeaderID = person.ID;
                }
            }
        }

        public void StopRecruitment()
        {
            if (this.RecruitmentPerson != null)
            {
                this.RecruitmentPerson.WorkKind = ArchitectureWorkKind.无;
            }
            if (this.RecruitmentPerson != null) // 需要重复检查一遍，因为上面可能将this.RecruitmentPerson变null了
            {
                this.RecruitmentPerson.RecruitmentMilitary = null;
                this.RecruitmentPerson = null;
            }
        }

        public override string ToString() => $"{Name} {Kind.Name} {Quantity}";

        public int Combativity
        {
            get => ShelledMilitary?.Combativity ?? combativity;
            set
            {
                if (ShelledMilitary == null)
                {
                    combativity = value;
                }
                else
                {
                    ShelledMilitary.Combativity = value;
                }
            }
        }

        public int CombativityCeiling
        {
            get
            {
                if (this.ShelledMilitary == null)
                {
                    if (this.BelongedFaction != null)
                    {
                        return (100 + this.BelongedFaction.IncrementOfCombativityCeiling);
                    }
                }
                else if (this.ShelledMilitary.BelongedFaction != null)
                {
                    return (100 + this.ShelledMilitary.BelongedFaction.IncrementOfCombativityCeiling);
                }
                return 100;
            }
        }

        public int Defence
        {
            get
            {
                return (int) ((this.Kind.Defence + (this.Kind.DefencePerScale * this.Scales)) + (this.Kind.DefencePer100Experience * (Math.Sqrt(this.Experience) / 10)));
            }
        }

        public int Experience
        {
            get => ShelledMilitary?.Experience ?? (int)experience;
            set
            {
                if (ShelledMilitary == null)
                {
                    experience = value;
                }
                else
                {
                    ShelledMilitary.Experience = value;
                }
            }
        }

        public string ExperienceWithLimit => CanLevelUp ? $"{Experience}/{Kind.LevelUpExperience}" : Experience.ToString();

        public Person FollowedLeader
        {
            get
            {
                if (this.ShelledMilitary == null)
                {
                    if (this.followedLeader == null)
                    {
                        this.followedLeader = Session.Current.Scenario.AllPersons.GetValueOrDefault(FollowedLeaderID);
                    }
                    return this.followedLeader;
                }
                return this.ShelledMilitary.FollowedLeader;
            }
            set
            {
                if (this.ShelledMilitary == null)
                {
                    this.followedLeader = value;
                    FollowedLeaderID = followedLeader?.ID ?? -1;
                }
                else
                {
                    this.ShelledMilitary.FollowedLeader = value;
                }
            }
        }

        /// <summary>
        /// 追随将领ID
        /// </summary>
        public int FollowedLeaderID { get; set; } = -1;

        public string FollowedLeaderName => FollowedLeader?.Name ?? "----";

        /// <summary>
        /// 野外每回合耗粮（野外月耗 = 4 × 驻城月耗，标准 3 天/回合（10 回合/月）下每回合 = 0.4 × 驻城月耗，再按 DayInTurn 等比例折算）
        /// </summary>
        public int FoodCostPerDay
        {
            get
            {
                var foodKind = IsDeployed ? (RealMilitaryKind ?? Kind) : Kind;
                if (foodKind == null || TotalQuantity <= 0) return 0;
                int foodPer1000 = foodKind.EffectiveFoodPer1000Soldiers;
                if (foodPer1000 <= 0) return 0;
                int dayInTurn = Math.Max(1, Session.Parameters.DayInTurn);
                return Math.Max(1, (int)Math.Round(foodPer1000 * (TotalQuantity / 1000.0) * 0.4 * (dayInTurn / 3.0)));
            }
        }

        /// <summary>
        /// 驻城常态月耗粮：
        /// 优先按兵种配置的 FoodPer1000Soldiers（每千兵驻城月耗粮）线性计算；
        /// 若旧版数据包或 MOD 未配置（默认 -1），则由 EffectiveFoodPer1000Soldiers 按 FoodPerSoldier × 2500 回退。
        /// </summary>
        public int GarrisonFoodCostPerMonth
        {
            get
            {
                var baseKind = Kind;
                var foodKind = RealMilitaryKind ?? baseKind;
                if (IsTransport || foodKind == null || TotalQuantity <= 0) return 0;
                int foodPer1000 = foodKind.EffectiveFoodPer1000Soldiers;
                if (foodPer1000 <= 0) return 0;
                return Math.Max(1, (int)Math.Round(foodPer1000 * (TotalQuantity / 1000.0)));
            }
        }

        /// <summary>
        /// 驻城常态月军饷：
        /// 优先按兵种配置的 FundPer1000Soldiers（每千兵驻城月饷）直接线性计算，与新编费用 CreateCost 解耦；
        /// 若旧版数据包或 MOD 未配置（默认 -1），则由 EffectiveFundPer1000Soldiers 回退至历史兼容公式。
        /// </summary>
        public int GarrisonFundCostPerMonth
        {
            get
            {
                var baseKind = Kind;
                var upkeepKind = RealMilitaryKind ?? baseKind;
                if (upkeepKind == null || TotalQuantity <= 0) return 0;
                int fundPer1000 = upkeepKind.EffectiveFundPer1000Soldiers;
                if (fundPer1000 <= 0) return 0;
                return Math.Max(1, (int)Math.Round(fundPer1000 * (TotalQuantity / 1000.0)));
            }
        }

        /// <summary>
        /// 出征野外月军费（为驻城常态月军饷的 1.5 倍，模拟行军补给与战时加饷；运输兵与无耗兵种不计）
        /// </summary>
        public int CampaignFundCostPerMonth => (int)Math.Round(GarrisonFundCostPerMonth * 1.5, MidpointRounding.AwayFromZero);

        public int FoodMax => FoodCostPerDay * RationDays;

        public int InjuryChance => ShelledMilitary?.InjuryChance ?? Kind.InjuryChance;

        public int InjuryQuantity
        {
            get
            {
                if (this.ShelledMilitary == null)
                {
                    return this.injuryQuantity;
                }
                return this.ShelledMilitary.InjuryQuantity;
            }
            set
            {
                if (ShelledMilitary == null)
                {
                    injuryQuantity = value;
                }
                else
                {
                    ShelledMilitary.InjuryQuantity = value;
                }
               
                injuryQuantity = Math.Max(injuryQuantity, 0);
            }
        }

        public MilitaryKind ActiveLandKind
        {
            get
            {
                var allMilitaryKinds = Session.Current.Scenario.GameCommonData.AllMilitaryKinds;

                if (kind == null && allMilitaryKinds.TryGetValue(kindID, out var militaryKind))
                {
                    kind = militaryKind;
                }

                if (IsDeployed && allMilitaryKinds.TryGetValue(DeployedKindId, out var deployedKind))
                {
                    return deployedKind;
                }

                return kind;
            }
        }

        public MilitaryKind Kind  //小写为真实值，大写转换为运兵船或工兵展开态时改变为表现值
        {
            get
            {
                var allMilitaryKinds = Session.Current.Scenario.GameCommonData.AllMilitaryKinds;

                if (kind == null && allMilitaryKinds.TryGetValue(kindID, out var militaryKind))
                {
                    kind = militaryKind;
                }

                if (IsDeployed && allMilitaryKinds.TryGetValue(DeployedKindId, out var deployedKind))
                {
                    return deployedKind;
                }

                if (BelongedArchitecture == null && bushiShuijunBingqieChuyuShuiyu() && allMilitaryKinds.TryGetValue(28, out militaryKind))
                {
                    return militaryKind;
                }

                return kind;
            }
            set
            {
                kind = value;
                kindID = value?.ID ?? -1;
            }
        }

        public int KindID   //小写为真实值，大写转换为运兵船或工兵展开态时改变为表现值
        {
            get
            {
                if (IsDeployed) return DeployedKindId;

                if (BelongedArchitecture == null && bushiShuijunBingqieChuyuShuiyu()) return 28;
                
                return kindID;
            }
            set
            {
                kindID = value;

                if (Session.Current.Scenario.GameCommonData.AllMilitaryKinds.TryGetValue(kindID, out var militaryKind))
                {
                    kind = militaryKind;
                }
            }
        }

        public int RealKindID => kindID;

        public MilitaryKind RealMilitaryKind => kind;

        public string RealKind
        {
            get
            {
                if (this.ShelledMilitary == null)  //没包裹军队
                {
                    return this.kind.Name;
                }
                else   //包裹军队，部队改为进入水中自动切换运兵船之后已经没有这种情况，保留代码是为了和以前的存档兼容。
                {
                    return this.ShelledMilitary.kind.Name;
                }
            }
        }

        public bool bushiShuijunBingqieChuyuShuiyu(Point position)
        {
            var result = Session.GlobalVariables.LandArmyCanGoDownWater 
                         && kind != null 
                         && kind.Type != MilitaryType.Navy 
                         && Session.Current.Scenario.GetTerrainKindByPosition(position) == TerrainKind.Water;
            
            return result;
        }

        public bool bushiShuijunBingqieChuyuShuiyu()
        {
            return bushiShuijunBingqieChuyuShuiyu(Position);
        }

        public string KindString => Kind.Name;

        public int LeaderFightingForce => leader?.FightingForce ?? 0;

        public Person Leader
        {
            get
            {
                if (this.ShelledMilitary == null)
                {
                    if (this.leader == null)
                    {
                        this.leader = Session.Current.Scenario.AllPersons.GetValueOrDefault(LeaderID);
                    }
                    return this.leader;
                }
                return this.ShelledMilitary.Leader;
            }
            set
            {
                if (this.ShelledMilitary == null)
                {
                    this.leader = value;
                    if (this.leader != null)
                    {
                        if (LeaderID != this.leader.ID)
                        {
                            this.LeaderExperience = 0;
                            LeaderID = this.leader.ID;
                        }
                    }
                    else
                    {
                        LeaderID = -1;
                    }
                }
                else
                {
                    this.ShelledMilitary.Leader = value;
                }
            }
        }

        public int LeaderExperience
        {
            get => ShelledMilitary?.LeaderExperience ?? leaderExperience;
            set
            {
                if (ShelledMilitary == null)
                {
                    leaderExperience = value;
                }
                else
                {
                    ShelledMilitary.LeaderExperience = value;
                }
            }
        }

        public int RecruitmentPersonID { get; set; }

        /// <summary>
        /// 队长ID
        /// </summary>
        public int LeaderID { get; set; } = -1;

        public string LeaderName
        {
            get
            {
                if (this.ShelledMilitary == null)
                {
                    if (this.Leader == null)
                    {
                        return "----";
                    }
                    return this.Leader.Name;
                }
                if (this.ShelledMilitary.Leader == null)
                {
                    return "----";
                }
                return this.ShelledMilitary.Leader.Name;
            }
        }

        public string LocationString => BelongedArchitecture?.Name 
                                        ?? BelongedTroop?.DisplayName
                                        ?? ShellingMilitary?.LocationString
                                        ?? "----";

        public int MaxRecruitmentWeighing => Kind.MaxScale * (Kind.PointsPerSoldier + 1);

        public int MaxTrainingWeighing => Kind.MaxScale * MoraleCeiling * CombativityCeiling;

        /// <summary>
        /// 士气
        /// </summary>
        public int Morale
        {
            get
            {
                morale = Math.Min(morale, MoraleCeiling);

                return ShelledMilitary?.Morale ?? morale;
            }
            set
            {
                if (ShelledMilitary == null)
                {
                    morale = value;
                }
                else
                {
                    ShelledMilitary.Morale = value;
                }
            }
        }

        public int EncourageMoraleCeiling => 100;

        public int MoraleCeiling => BelongedTroop != null && BelongedArchitecture == null ? 120 : 100;

        public int Offence
        {
            get
            {
                return (int) ((this.Kind.Offence + (this.Kind.OffencePerScale * this.Scales)) + (this.Kind.OffencePer100Experience * (Math.Sqrt(this.Experience) / 10)));
            }
        }

        public Point Position => BelongedTroop?.Position 
                                 ?? belongedArchitecture?.Position
                                 ?? ShelledMilitary?.Position
                                 ?? Point.Zero;

        /// <summary>
        /// 人数
        /// </summary>
        public int Quantity
        {
            get => ShelledMilitary?.Quantity ?? quantity;
            set
            {
                if (ShelledMilitary == null)
                {
                    quantity = value;
                }
                else
                {
                    ShelledMilitary.Quantity = value;
                }
            }
        }

        public int RationDays => IsDeployed && RealMilitaryKind != null ? RealMilitaryKind.RationDays : Kind.RationDays;

        public int zijinzuidazhi => (RealMilitaryKind ?? Kind)?.zijinshangxian ?? 0;

        public Person RecruitmentPerson { get; set; }

        public string RecruitmentString
        {
            get
            {
                if (BelongedArchitecture != null && RecruitmentPerson != null)
                {
                    return RecruitmentPerson.Name;
                }

                return "----";
            }
        }

        public int RecruitmentWeighing => Quantity;

        public int Scales
        {
            get
            {
                if (Kind == null || Kind.MinScale <= 0) return 0;
                int effectiveQuantity = IsDeployed ? Math.Min(Quantity, Kind.MaxScale) : Quantity;
                return effectiveQuantity / Kind.MinScale;
            }
        }

        public int TotalQuantity => Quantity + InjuryQuantity;

        public string TrainingString
        {
            get
            {
                if (this.Morale >= this.MoraleCeiling && this.Combativity >= this.CombativityCeiling)
                {
                    return "√";
                }
                else if (this.BelongedArchitecture != null && BelongedArchitecture.GetTrainingPersons().Count > 0)
                {
                    return "↑";
                }
                else
                {
                    return "----";
                }
            }
        }

        public int TrainingWeighing => (Kind.MaxScale - Scales) * Morale * Combativity;

        public int Weighing
        {
            get
            {
                return ((Offence + Defence) * (((Kind.ViewRadius + (Kind.FireDamageRate >= 1.5 ? -1 : 0)) + (Kind.ObliqueView ? 1 : 0)) + (Kind.RecruitLimit <= 10 ? 1 : 0)));
            }
        }

        public string BuchongZhuangtai
        {
            get
            {
                if (TotalQuantity >= Kind.MaxScale)
                {
                    return "√";
                }
                else if (BelongedArchitecture != null && RecruitmentPerson != null)
                {
                    return "↑";
                }
                else
                {
                    return "";
                }
            }
        }

        public string YijingXunlianHao
        {
            get
            {
                if (Morale >= MoraleCeiling && Combativity >= CombativityCeiling)
                {
                    return "√";
                }
                else if (BelongedArchitecture != null && BelongedArchitecture.GetTrainingPersons().Count > 0)
                {
                    return "↑";
                }
                else
                {
                    return "";
                }
            }
        }

        public int RecoverCost
        {
            get
            {
                if (BelongedFaction == null) return 0;

                int leaderExperience = FollowedLeader != null ? 1000 : LeaderExperience;
                
                int result = (int)(RealMilitaryKind.CreateCost + Experience * 5 + leaderExperience / 1000.0 * 5000);
                if (!BelongedFaction.AvailableMilitaryKinds.ContainsKey(RealMilitaryKind.ID) || RealMilitaryKind.RecruitLimit == 1)
                {
                    result *= 2;
                }
                return result;
            }
        }

        public double RetreatScale
        {
            get
            {
                // 限制精锐保编撤退线在 30% 以内，避免高阶兵种刚打掉半血就撤退或必须 75% 满员才肯出征
                double retreatScaleRatio = Math.Min(0.30, RecoverCost / 85000.0);
                return RealMilitaryKind.MaxScale / RealMilitaryKind.MinScale * retreatScaleRatio;
            }
        }

        public bool IsFewScaleNeedRetreat
        {
            get
            {
                if (BelongedFaction == null || IsTransport) return false;

                if (IsShell)
                {
                    return Quantity / RealMilitaryKind.MinScale < RetreatScale;
                }
                else
                {
                    return Scales < RetreatScale;
                }
            }
        }

        public bool FollowedLeaderAvailable
        {
            get
            {
                if (BelongedArchitecture == null) return false;

                var persons = BelongedArchitecture.GetPersonsExcludeNvGuan();

                return (persons.Contains(FollowedLeader) || (BelongedTroop != null && !BelongedTroop.Destroyed && BelongedTroop.Leader == FollowedLeader)) 
                        && FollowedLeader != null && FollowedLeader.Status == PersonStatus.Normal;
            }
        }

        public bool LeaderAvailable
        {
            get
            {
                if (BelongedArchitecture == null) return false;

                var persons = BelongedArchitecture.GetPersonsExcludeNvGuan();

                return (persons.Contains(Leader) || (BelongedTroop != null && !BelongedTroop.Destroyed && BelongedTroop.Leader == leader)) 
                       && Leader != null && Leader.Status == PersonStatus.Normal;
            }
        }

        public bool AllPersonsAvailable
        {
            get
            {
                if (BelongedTroop != null) return true;

                if (BelongedArchitecture == null) return false;

                if (Leader == null) return false;

                foreach (var person in Leader.PreferredTroopPersons)
                {
                    if (!BelongedArchitecture.Persons.Contains(person))
                    {
                        return false;
                    }
                }
                return true;
            }
        }

        public int FightingForce
        {
            get
            {
                double influenceValue = 0;
                foreach (var influence in Kind.Influences)
                {
                    influenceValue += influence.AIPersonValue;
                }
                return (int) (this.Offence + this.Defence + influenceValue * 2);
            }
        }

        public float FireDamageRate => Kind.FireDamageRate;

        public bool AirOffence => Kind.AirOffence;

        public float ArchitectureCounterDamageRate => Kind.ArchitectureCounterDamageRate;

        public float ArchitectureDamageRate => Kind.ArchitectureDamageRate;

        public bool ArrowOffence => Kind.ArrowOffence;

        public string ArrowOffenceString => StaticMethods.ToMark(Kind.ArrowOffence);

        public TroopAttackDefaultKind AttackDefaultKind => Kind.AttackDefaultKind;

        public TroopAttackTargetKind AttackTargetKind => Kind.AttackTargetKind;

        public bool BeCountered => Kind.BeCountered;

        public string BeCounteredString => StaticMethods.ToMark(Kind.BeCountered);

        public bool CanLevelUp => Kind.CanLevelUp;

        public string CanLevelUpString => StaticMethods.ToMark(Kind.CanLevelUp);

        public TroopCastDefaultKind CastDefaultKind => Kind.CastDefaultKind;

        public TroopCastTargetKind CastTargetKind => Kind.CastTargetKind;

        public int CliffAdaptability => Kind.CliffAdaptability;

        public float CliffRate => Kind.CliffRate;

        public bool ContactOffence => Kind.ContactOffence;

        public string ContactOffenceString => StaticMethods.ToMark(Kind.ContactOffence);

        public bool CounterOffence => Kind.CounterOffence;

        public string CounterOffenceString => StaticMethods.ToMark(Kind.CounterOffence);

        public bool CreateBesideWater => Kind.CreateBesideWater;

        public string CreateBesideWaterString => StaticMethods.ToMark(Kind.CreateBesideWater);

        public int CreateCost => Kind.CreateCost;

        public int CreateTechnology => Kind.CreateTechnology;

        public string Description => Kind.Description;

        public int DesertAdaptability => Kind.DesertAdaptability;

        public float DesertRate => Kind.DesertRate;

        public int FoodPerSoldier => Kind.FoodPerSoldier;

        public int FoodPer1000Soldiers => Kind.EffectiveFoodPer1000Soldiers;

        public int FundPer1000Soldiers => Kind.EffectiveFundPer1000Soldiers;

        public int ForrestAdaptability => Kind.ForrestAdaptability;

        public float ForrestRate => Kind.ForrestRate;

        public int GrasslandAdaptability => Kind.GrasslandAdaptability;

        public float GrasslandRate => Kind.GrasslandRate;

        public int InfluenceCount => Kind.Influences.Count;

        public bool IsShell => Kind.IsShell;

        public string IsShellString => StaticMethods.ToMark(Kind.IsShell);

        public int LevelUpExperience => Kind.LevelUpExperience;

        public int MarshAdaptability => Kind.MarshAdaptability;

        public float MarshRate => Kind.MarshRate;

        public int MaxScale => Kind.MaxScale;

        public int MinScale => Kind.MinScale;

        public int MountainAdaptability => Kind.MountainAdaptability;

        public float MountainRate => Kind.MountainRate;

        public int Movability => Kind.Movability;

        public bool ObliqueOffence => Kind.ObliqueOffence;

        public string ObliqueOffenceString => StaticMethods.ToMark(Kind.ObliqueOffence);

        public bool ObliqueStratagem => Kind.ObliqueStratagem;

        public string ObliqueStratagemString => StaticMethods.ToMark(Kind.ObliqueStratagem);

        public bool ObliqueView => Kind.ObliqueView;

        public string ObliqueViewString => StaticMethods.ToMark(Kind.ObliqueView);

        public bool OffenceOnlyBeforeMove => Kind.OffenceOnlyBeforeMove;

        public string OffenceOnlyBeforeMoveString => StaticMethods.ToMark(Kind.OffenceOnlyBeforeMove);

        public int OffenceRadius => Kind.OffenceRadius;

        public int OneAdaptabilityKind => Kind.OneAdaptabilityKind;

        public int PlainAdaptability => Kind.PlainAdaptability;

        public float PlainRate => Kind.PlainRate;

        public int PointsPerSoldier => Kind.PointsPerSoldier;

        public int RidgeAdaptability => Kind.RidgeAdaptability;

        public float RidgeRate => Kind.RidgeRate;

        public int Speed => Kind.Speed;

        public int StratagemRadius => Kind.StratagemRadius;

        public int TitleInfluence => Kind.TitleInfluence;

        public MilitaryType Type => Kind.Type;

        public int RecruitLimit => Kind.RecruitLimit;

        public int ViewRadius => Kind.ViewRadius;

        public int WastelandAdaptability => Kind.WastelandAdaptability;

        public float WastelandRate => Kind.WastelandRate;

        public int WaterAdaptability => Kind.WaterAdaptability;

        public float WaterRate => Kind.WaterRate;

        public int MorphToKindId => Kind.MorphToKindId;

        public Architecture TargetArchitecture
        {
            get
            {
                if (TargetArchitectureID == -1) return null;
                
                if (this.targetArchitecture == null)
                {
                    this.targetArchitecture = Session.Current.Scenario.Architectures.GetValueOrDefault(TargetArchitectureID);
                }
                return this.targetArchitecture;
            }
            set
            {
                if (this.targetArchitecture == null && value == null && TargetArchitectureID == -1) return;
                this.targetArchitecture = value;
                
                if (value != null)
                {
                    TargetArchitectureID = value.ID;
                }
                else
                {
                    TargetArchitectureID = -1;
                }
            }
        }

        /// <summary>
        /// 目标建筑
        /// </summary>
        public int TargetArchitectureID { get; set; } = -1;

        public string TargetArchitectureString => TargetArchitecture?.Name ?? "----";

        public Architecture StartingArchitecture
        {
            get
            {
                if (StartingArchitectureID == -1) return null;

                if (this.startingArchitecture == null)
                {
                    this.startingArchitecture = Session.Current.Scenario.Architectures.GetValueOrDefault(StartingArchitectureID);
                }
                return this.startingArchitecture;
            }
            set
            {
                if (this.startingArchitecture == null && value == null && StartingArchitectureID == -1) return;
                this.startingArchitecture = value;
                StartingArchitectureID = value?.ID ?? -1;
            }
        }

        /// <summary>
        /// 出发建筑
        /// </summary>
        public int StartingArchitectureID { get; set; }

        public string StartingArchitectureString => StartingArchitecture?.Name ?? "----";
        
        /// <summary>
        /// 到达时间
        /// </summary>
        public int ArrivingDays { get; set; }

        public string Travel => ArrivingDays > 0 ? $"{ArrivingDays * Session.Parameters.DayInTurn}天" : "----";

        public int ServedYears
        {
            get
            {
                int year = Session.Current.Scenario.Date.Year - YearCreated;
                int sinceBeginning = Session.Current.Scenario.DaySince / 360;
                return Math.Min(year, sinceBeginning);
            }
        }

        public int TransferDays(double distance)
        {
            return (int) Math.Ceiling(distance / Movability * 6);
        }

        public int TransferFundCost(double distance)
        {
            return (int)(distance * 10);
        }

        public int TransferFoodCost(double distance)
        {
            return TransferDays(distance) * FoodCostPerDay;
        }
    }
}