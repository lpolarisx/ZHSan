using Extensions;
using GameDatas;
using GameEnums;
using GameEvents;
using GameGlobal;
using GameManager;
using GameObjects.Animations;
using GameObjects.Conditions;
using GameObjects.FactionDetail;
using GameObjects.Influences;
using GameObjects.PersonDetail;
using GameObjects.TroopDetail;
using Microsoft.Xna.Framework;
using Platforms;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using Tools;

namespace GameObjects
{
    [DataContract]
    public class Person : GameObject
    {
        private EventManager eventManager = EventManager.Instance;

        private int maxExperience = Session.GlobalVariables.maxExperience;

        [DataMember]
        public bool huaiyun = false;
        [DataMember]
        public bool shoudongsousuo = false;
        [DataMember]
        public int huaiyuntianshu = -1;
        [DataMember]
        public bool ManualStudy = false;

        [DataMember]
        public bool faxianhuaiyun = false;
        [DataMember]
        public int suoshurenwu = -1;

        [DataMember]
        public int princessTakerID = -1;
        
        public List<Person> suoshurenwuList { get; set; } = new();

        //private float baseImpactRate;//已经没用了
        private int braveness;
        private float bubingExperience;
        private int calmness;

        public void Init()
        {
            eventManager = EventManager.Instance;

            // 初始化临时状态
            if (statusEffects != null) 
            {
                foreach (var key in statusEffects.Keys)
                {
                    ApplyStatusEffects(key);
                }
            }
            else 
            {
                statusEffects = new Dictionary<int, int>();
            }

            suoshurenwuList = new();

            if (JoinFactionID == null)
            {
                JoinFactionID = new List<int>();
            }

            if (ProhibitedFactionID == null)
            {
                ProhibitedFactionID = new Dictionary<int, int>();
            }

            Treasures = new();

            RealTitles = new List<Title>();

            relations = new Dictionary<Person, int>();

            effectiveTreasures = new Dictionary<int, Treasure>();

            DayLearnTitleDay = Session.Parameters.LearnTitleDays;

            InfluenceRateOfCommand = 1.0f;
            InfluenceRateOfStrength = 1.0f;
            InfluenceRateOfIntelligence = 1.0f;
            InfluenceRateOfPolitics = 1.0f;
            InfluenceRateOfGlamour = 1.0f;

            MultipleOfAgricultureReputation = 1;
            MultipleOfAgricultureTechniquePoint = 1;
            MultipleOfCommerceReputation = 1;
            MultipleOfCommerceTechniquePoint = 1;
            MultipleOfDominationReputation = 1;
            MultipleOfDominationTechniquePoint = 1;
            MultipleOfEnduranceReputation = 1;
            MultipleOfEnduranceTechniquePoint = 1;
            MultipleOfMoraleReputation = 1;
            MultipleOfMoraleTechniquePoint = 1;
            MultipleOfRecruitmentReputation = 1;
            MultipleOfRecruitmentTechniquePoint = 1;
            MultipleOfTacticsReputation = 1;
            MultipleOfTacticsTechniquePoint = 1;
            MultipleOfTechnologyReputation = 1;
            MultipleOfTechnologyTechniquePoint = 1;
            MultipleOfTrainingReputation = 1;
            MultipleOfTrainingTechniquePoint = 1;

            maxChildren = 1;

            CommandDecrease = new List<KeyValuePair<int, int>>();
            CommandIncrease = new List<KeyValuePair<int, int>>();
            StrengthDecrease = new List<KeyValuePair<int, int>>();
            StrengthIncrease = new List<KeyValuePair<int, int>>();
            IntelligenceDecrease = new List<KeyValuePair<int, int>>();
            IntelligenceIncrease = new List<KeyValuePair<int, int>>();
            PoliticsDecrease = new List<KeyValuePair<int, int>>();
            PoliticsIncrease = new List<KeyValuePair<int, int>>();
            GlamourDecrease = new List<KeyValuePair<int, int>>();
            GlamourIncrease = new List<KeyValuePair<int, int>>();
            ReputationDecrease = new List<KeyValuePair<int, int>>();
            ReputationIncrease = new List<KeyValuePair<int, int>>();
            LoseSkill = new List<KeyValuePair<int, int>>();

            maxExperience = Session.GlobalVariables.maxExperience;
        }

        public Person() {}

        public Person(PersonConfig config)
        {
            ID = config.Id;
            huaiyun = config.huaiyun;
            shoudongsousuo = config.shoudongsousuo;
            huaiyuntianshu = config.huaiyuntianshu;
            ManualStudy = config.ManualStudy;
            faxianhuaiyun = config.faxianhuaiyun;
            suoshurenwu = config.suoshurenwu;
            princessTakerID = config.princessTakerID;
            PCharacter = config.PCharacter;
            ConvincingPersonID = config.ConvincingPersonID;
            OldWorkKind = config.OldWorkKind;
            firstPreferred = config.firstPreferred;
            RewardFinished = config.RewardFinished;
            SkillsString = config.SkillsString;
            StuntsString = config.StuntsString;
            StudyingStuntString = config.StudyingStuntString;
            RealTitlesString = config.RealTitlesString;
            PersonalTitleString = config.PersonalTitleString;
            CombatTitleString = config.CombatTitleString;
            StudyingTitleString = config.StudyingTitleString;
            UniqueMilitaryKindsString = config.UniqueMilitaryKindsString;
            UniqueTitlesString = config.UniqueTitlesString;
            WaitForFeiZiPeriod = config.WaitForFeiZiPeriod;
            waitForFeiziId = config.waitForFeiziId;
            Immortal = config.Immortal;
            BattleSelfDamage = config.BattleSelfDamage;
            IsGeneratedChildren = config.IsGeneratedChildren;
            StrengthPotential = config.StrengthPotential;
            CommandPotential = config.CommandPotential;
            IntelligencePotential = config.IntelligencePotential;
            PoliticsPotential = config.PoliticsPotential;
            GlamourPotential = config.GlamourPotential;
            TrainPolicyIDString = config.TrainPolicyIDString;
            Tags = config.Tags;
            TempLoyaltyChange = config.TempLoyaltyChange;
            TreasureAwardRewardCooldownDays = config.TreasureAwardRewardCooldownDays;
            wasMayor = config.wasMayor;
            DaySinceAvailable = config.DaySinceAvailable;
            NvGuan = config.NvGuan;
            Karma = config.Karma;
            Fund = config.Fund;
            InjureRate = config.InjureRate;
            preferredTroopPersonsString = config.preferredTroopPersonsString;
            OfficerMerit = config.OfficerMerit;
            Tiredness = config.Tiredness;
            YearJoin = config.YearJoin;
            TroopDamageDealt = config.TroopDamageDealt;
            TroopBeDamageDealt = config.TroopBeDamageDealt;
            ArchitectureDamageDealt = config.ArchitectureDamageDealt;
            RebelCount = config.RebelCount;
            ExecuteCount = config.ExecuteCount;
            OfficerKillCount = config.OfficerKillCount;
            FleeCount = config.FleeCount;
            HeldCaptiveCount = config.HeldCaptiveCount;
            CaptiveCount = config.CaptiveCount;
            StratagemSuccessCount = config.StratagemSuccessCount;
            StratagemFailCount = config.StratagemFailCount;
            StratagemBeSuccessCount = config.StratagemBeSuccessCount;
            StratagemBeFailCount = config.StratagemBeFailCount;
            LastOutsideTask = config.LastOutsideTask;
            ReturnedDaySince = config.ReturnedDaySince;
            // NumberOfChildren = config.NumberOfChildren;
            Alive = config.Alive;
            Ambition = config.Ambition;
            ArrivingDays = config.ArrivingDays;
            Available = config.Available;
            AvailableLocation = config.AvailableLocation;
            BaseCommand = config.BaseCommand;
            BaseGlamour = config.BaseGlamour;
            BaseIntelligence = config.BaseIntelligence;
            BasePolitics = config.BasePolitics;
            BaseStrength = config.BaseStrength;
            BornRegion = config.BornRegion;
            BaseBraveness = config.BaseBraveness;
            BubingExperience = config.BubingExperience;
            CalledName = config.CalledName;
            BaseCalmness = config.BaseCalmness;
            CommandExperience = config.CommandExperience;
            DeadReason = config.DeadReason;
            Generation = config.Generation;
            GivenName = config.GivenName;
            GlamourExperience = config.GlamourExperience;
            Ideal = config.Ideal;
            IdealTendencyIDString = config.IdealTendencyIDString;
            InformationKindID = config.InformationKindID;
            IntelligenceExperience = config.IntelligenceExperience;
            InternalExperience = config.InternalExperience;
            LeaderPossibility = config.LeaderPossibility;
            NubingExperience = config.NubingExperience;
            JoinFactionID = config.JoinFactionID;
            ProhibitedFactionID = config.ProhibitedFactionID ?? new();
            OutsideDestination = config.OutsideDestination;
            OutsideTask = config.OutsideTask;
            DiplomaticTargetFactionID = config.DiplomaticTargetFactionID;
            DiplomacyDeal = config.DiplomacyDeal;
            PersonalLoyalty = config.PersonalLoyalty;
            PictureIndex = config.PictureIndex;
            PoliticsExperience = config.PoliticsExperience;
            QibingExperience = config.QibingExperience;
            QixieExperience = config.QixieExperience;
            Qualification = config.Qualification;
            Reputation = config.Reputation;
            RoutCount = config.RoutCount;
            RoutedCount = config.RoutedCount;
            Sex = config.Sex;
            ShuijunExperience = config.ShuijunExperience;
            Strain = config.Strain;
            StratagemExperience = config.StratagemExperience;
            StrategyTendency = config.StrategyTendency;
            StrengthExperience = config.StrengthExperience;
            SurName = config.SurName;
            TacticsExperience = config.TacticsExperience;
            TaskDays = config.TaskDays;
            ValuationOnGovernment = config.ValuationOnGovernment;
            WorkKind = config.WorkKind;
            YearAvailable = config.YearAvailable;
            YearBorn = config.YearBorn;
            YearDead = config.YearDead;
            BelongedPersonName = config.BelongedPersonName;
            statusEffects = config.StatusEffects;
        }
        
        public PersonConfig ToConfig()
        {
            return new PersonConfig
            {
                Id = ID,
                Name = Name,
                huaiyun = huaiyun,
                shoudongsousuo = shoudongsousuo,
                huaiyuntianshu = huaiyuntianshu,
                ManualStudy = ManualStudy,
                faxianhuaiyun = faxianhuaiyun,
                suoshurenwu = suoshurenwu,
                princessTakerID = princessTakerID,
                PCharacter = PCharacter,
                ConvincingPersonID = ConvincingPersonID,
                OldWorkKind = OldWorkKind,
                firstPreferred = firstPreferred,
                RewardFinished = RewardFinished,
                SkillsString = SkillsString,
                StuntsString = StuntsString,
                StudyingStuntString = StudyingStuntString,
                RealTitlesString = RealTitlesString,
                PersonalTitleString = PersonalTitleString,
                CombatTitleString = CombatTitleString,
                StudyingTitleString = StudyingTitleString,
                UniqueMilitaryKindsString = UniqueMilitaryKindsString,
                UniqueTitlesString = UniqueTitlesString,
                WaitForFeiZiPeriod = WaitForFeiZiPeriod,
                waitForFeiziId = waitForFeiziId,
                Immortal = Immortal,
                BattleSelfDamage = BattleSelfDamage,
                IsGeneratedChildren = IsGeneratedChildren,
                StrengthPotential = StrengthPotential,
                CommandPotential = CommandPotential,
                IntelligencePotential = IntelligencePotential,
                PoliticsPotential = PoliticsPotential,
                GlamourPotential = GlamourPotential,
                TrainPolicyIDString = TrainPolicyIDString,
                Tags = Tags,
                TempLoyaltyChange = TempLoyaltyChange,
                TreasureAwardRewardCooldownDays = TreasureAwardRewardCooldownDays,
                wasMayor = wasMayor,
                DaySinceAvailable = DaySinceAvailable,
                NvGuan = NvGuan,
                Karma = Karma,
                Fund = Fund,
                InjureRate = InjureRate,
                preferredTroopPersonsString = preferredTroopPersonsString,
                OfficerMerit = OfficerMerit,
                Tiredness = Tiredness,
                YearJoin = YearJoin,
                TroopDamageDealt = TroopDamageDealt,
                TroopBeDamageDealt = TroopBeDamageDealt,
                ArchitectureDamageDealt = ArchitectureDamageDealt,
                RebelCount = RebelCount,
                ExecuteCount = ExecuteCount,
                OfficerKillCount = OfficerKillCount,
                FleeCount = FleeCount,
                HeldCaptiveCount = HeldCaptiveCount,
                CaptiveCount = CaptiveCount,
                StratagemSuccessCount = StratagemSuccessCount,
                StratagemFailCount = StratagemFailCount,
                StratagemBeSuccessCount = StratagemBeSuccessCount,
                StratagemBeFailCount = StratagemBeFailCount,
                LastOutsideTask = LastOutsideTask,
                ReturnedDaySince = ReturnedDaySince,
                NumberOfChildren = NumberOfChildren,
                Alive = Alive,
                Ambition = Ambition,
                ArrivingDays = ArrivingDays,
                Available = Available,
                AvailableLocation = AvailableLocation,
                BaseCommand = BaseCommand,
                BaseGlamour = BaseGlamour,
                BaseIntelligence = BaseIntelligence,
                BasePolitics = BasePolitics,
                BaseStrength = BaseStrength,
                BornRegion = BornRegion,
                BaseBraveness = BaseBraveness,
                BubingExperience = BubingExperience,
                CalledName = CalledName,
                BaseCalmness = BaseCalmness,
                CommandExperience = CommandExperience,
                DeadReason = DeadReason,
                Generation = Generation,
                GivenName = GivenName,
                GlamourExperience = GlamourExperience,
                Ideal = Ideal,
                IdealTendencyIDString = IdealTendencyIDString,
                InformationKindID = InformationKindID,
                IntelligenceExperience = IntelligenceExperience,
                InternalExperience = InternalExperience,
                LeaderPossibility = LeaderPossibility,
                NubingExperience = NubingExperience,
                JoinFactionID = JoinFactionID,
                ProhibitedFactionID = ProhibitedFactionID,
                OutsideDestination = OutsideDestination,
                OutsideTask = OutsideTask,
                DiplomaticTargetFactionID = DiplomaticTargetFactionID,
                DiplomacyDeal = DiplomacyDeal,
                PersonalLoyalty = PersonalLoyalty,
                PictureIndex = PictureIndex,
                PoliticsExperience = PoliticsExperience,
                QibingExperience = QibingExperience,
                QixieExperience = QixieExperience,
                Qualification = Qualification,
                Reputation = Reputation,
                RoutCount = RoutCount,
                RoutedCount = RoutedCount,
                Sex = Sex,
                ShuijunExperience = ShuijunExperience,
                Strain = Strain,
                StratagemExperience = StratagemExperience,
                StrategyTendency = StrategyTendency,
                StrengthExperience = StrengthExperience,
                SurName = SurName,
                TacticsExperience = TacticsExperience,
                TaskDays = TaskDays,
                ValuationOnGovernment = ValuationOnGovernment,
                WorkKind = WorkKind,
                YearAvailable = YearAvailable,
                YearBorn = YearBorn,
                YearDead = YearDead,
                BelongedPersonName = BelongedPersonName,
                StatusEffects = statusEffects,
            };
        }

        public int ChanceOfNoCapture;

        [DataMember]
        public int PCharacter { get; set; }

        public CharacterKind Character;

        private List<Person> closePersons = new();
        
        public Person ConvincingPerson;

        [DataMember]
        public int ConvincingPersonID;
        public bool DayAvoidInfluenceByBattle;
        public bool DayAvoidInternalDecrementOnBattle;
        public bool DayAvoidPopulationEscape;
        public int DayLearnTitleDay = 90;
        public bool DayLocationLoyaltyNoChange;
        public float DayRateIncrementOfpublic = 0f;

       // private PersonForm form;//已无用
        private float glamourExperience;
        private List<Person> hatedPersons = new();
        private int ideal;

        public IdealTendencyKind IdealTendency;

        public bool ImmunityOfCaptive;
        public bool ImmunityOfDieInBattle;
#pragma warning disable CS0649 // Field 'Person.impactRateOfBadForm' is never assigned to, and will always have its default value 0
       // private float impactRateOfBadForm;//已无用
#pragma warning restore CS0649 // Field 'Person.impactRateOfBadForm' is never assigned to, and will always have its default value 0
      //  private float impactRateOfGoodForm;//已无用

        public int IncrementOfAgricultureAbility;
        public int IncrementOfChallengeWinningChance;
        public int IncrementOfCommerceAbility;
        public int IncrementOfControversyWinningChance;
        public int IncrementOfDominationAbility;
        public int IncrementOfEnduranceAbility;
        public int IncrementOfMoraleAbility;
        public int IncrementOfRecruitmentAbility;
        public int IncrementOfSpyDays;
        public int IncrementOfTechnologyAbility;
        public int IncrementOfTrainingAbility;
        public bool InevitableSuccessOfConvince;
        public bool InevitableSuccessOfDestroy;
        public bool InevitableSuccessOfGossip;
        public bool InevitableSuccessOfInstigate;
        public bool InevitableSuccessOfSearch;
        public bool InevitableSuccessOfSpy;
        public bool InevitableSuccessOfJailBreak;
        public int InfluenceIncrementOfCommand;
        public int InfluenceIncrementOfGlamour;
        public int InfluenceIncrementOfIntelligence;
        public int InfluenceIncrementOfPolitics;
        public int InfluenceIncrementOfStrength;
        public int InfluenceIncrementOfReputation;
        public int InfluenceIncrementOfLoyalty;
       // public float InfluenceRateOfBadForm;已无用
        public float InfluenceRateOfCommand = 1f;
        public float InfluenceRateOfGlamour = 1f;
        // public float InfluenceRateOfGoodForm;已无用
        public float InfluenceRateOfIntelligence = 1f;
        public float InfluenceRateOfPolitics = 1f;
        public float InfluenceRateOfStrength = 1f;
        private float intelligenceExperience;
        private float internalExperience;
        public bool InternalNoFundNeeded;

        public int MonthIncrementOfFactionReputation = 0;
        public int MonthIncrementOfTechniquePoint = 0;
        public int MultipleOfAgricultureReputation = 1;
        public int MultipleOfAgricultureTechniquePoint = 1;
        public int MultipleOfCommerceReputation = 1;
        public int MultipleOfCommerceTechniquePoint = 1;
        public int MultipleOfDominationReputation = 1;
        public int MultipleOfDominationTechniquePoint = 1;
        public int MultipleOfEnduranceReputation = 1;
        public int MultipleOfEnduranceTechniquePoint = 1;
        public int MultipleOfMoraleReputation = 1;
        public int MultipleOfMoraleTechniquePoint = 1;
        public int MultipleOfRecruitmentReputation = 1;
        public int MultipleOfRecruitmentTechniquePoint = 1;
        public int MultipleOfTacticsReputation = 1;
        public int MultipleOfTacticsTechniquePoint = 1;
        public int MultipleOfTechnologyReputation = 1;
        public int MultipleOfTechnologyTechniquePoint = 1;
        public int MultipleOfTrainingReputation = 1;
        public int MultipleOfTrainingTechniquePoint = 1;

        private float nubingExperience;

        [DataMember]
        public ArchitectureWorkKind OldWorkKind = ArchitectureWorkKind.无;

        [DataMember]
        public ArchitectureWorkKind firstPreferred = ArchitectureWorkKind.无;

        public Biography PersonBiography;

        private float politicsExperience;
        private float qibingExperience;
        private float qixieExperience;

        public int RadiusIncrementOfInformation;
        public float RateIncrementOfAgricultureAbility;
        public float RateIncrementOfCommerceAbility;
        public float RateIncrementOfConvince;
        public float RateIncrementOfDestroy;
        public float RateIncrementOfDominationAbility;
        public float RateIncrementOfEnduranceAbility;
        public float RateIncrementOfGossip;
        public float RateIncrementOfInstigate;
        public float RateIncrementOfJailBreakAbility;
        public float RateIncrementOfMoraleAbility;
        public float RateIncrementOfRecruitmentAbility;
        public float RateIncrementOfSearch;
        public float RateIncrementOfTechnologyAbility;
        public float RateIncrementOfTrainingAbility;

        private Military recruitmentMilitary;

        [DataMember]
        public bool RewardFinished;

        private float shuijunExperience;

        [DataMember]
        public string SkillsString { get; set; }
        
        public Dictionary<int, Skill> Skills = new();

        private float stratagemExperience;
        private PersonStrategyTendency strategyTendency;
        private float strengthExperience;
        
        public Stunt StudyingStunt;
        
        public Title StudyingTitle;
        
        public Person marriageGranter;

        [DataMember]
        public string StuntsString { get; set; }

        [DataMember]
        public int StudyingStuntString { get; set; }        

        /// <summary>
        /// 特技
        /// </summary>
        public Dictionary<int, Stunt> Stunts { get; set; } = new();

        private float tacticsExperience;

        public Architecture TargetArchitecture;

        public List<Treasure> Treasures { get; set; } = new();

        private ArchitectureWorkKind workKind = ArchitectureWorkKind.无;

        private Dictionary<Person, int> relations = new Dictionary<Person, int>();

        [DataMember]
        public string RealTitlesString { get; set; }

        [DataMember]
        public int PersonalTitleString { get; set; }

        [DataMember]
        public int CombatTitleString { get; set; }

        [DataMember]
        public int StudyingTitleString { get; set; }

        public List<Title> RealTitles { get; set; } = new();

        public List<MilitaryKind> UniqueMilitaryKinds { get; set; } = new();

        public List<Title> UniqueTitles { get; set; } = new();

        //public List<Title> RealGuanzhis = new List<Title>();
        // public TitleTable Guanzhis = new TitleTable();

        [DataMember]
        public string UniqueMilitaryKindsString { get; set; }

        [DataMember]
        public string UniqueTitlesString { get; set; }

        private PersonStatus status;

        private Person waitForFeiZi = null;

        [DataMember]
        public int WaitForFeiZiPeriod { get; set; }

        [DataMember]
        public int waitForFeiziId;

        public float ExperienceRate;
        public int CommandExperienceIncrease { get; set; }
        public int StrengthExperienceIncrease { get; set; }
        public int IntelligenceExperienceIncrease { get; set; }
        public int PoliticsExperienceIncrease { get; set; }
        public int GlamourExperienceIncrease { get; set; }
        public int ReputationDayIncrease { get; set; }
        public float MovementDaysBonus { get; set; }
        public int ConvinceIdealSkip { get; set; }
        public int LongetivityIncreaseByInfluence { get; set; }

        [DataMember]
        public bool Immortal { get; set; }

        //public OngoingBattle Battle { get; set; }
        [DataMember]
        public int BattleSelfDamage { get; set; }

        [DataMember]
        public bool IsGeneratedChildren { get; set; }

        /// <summary>
        /// 武学潜质
        /// </summary>
        [DataMember]
        public int StrengthPotential { get; set; }
        [DataMember]
        public int CommandPotential { get; set; }
        [DataMember]
        public int IntelligencePotential { get; set; }
        [DataMember]
        public int PoliticsPotential { get; set; }
        [DataMember]
        public int GlamourPotential { get; set; }

        [DataMember]
        public int TrainPolicyIDString { get; set; }

        public TrainPolicy TrainPolicy { get; set; }

        [DataMember]
        public String Tags {get; set;}
        [DataMember]
        public int TempLoyaltyChange = 0;
        [DataMember]
        public int TreasureAwardRewardCooldownDays { get; set; }
        [DataMember]
        public bool wasMayor = false;

        [DataMember]
        public int DaySinceAvailable = 0;

        [DataMember]
        public bool NvGuan { get; set; }

        /// <summary>
        /// 善名
        /// </summary>
        [DataMember]
        public int Karma { get; set; }

        [DataMember]
        public int Fund { get; set; }

        //[DataMember]
        public Captive BelongedCaptive { get; set; }

        public void SetBelongedCaptive(Captive captive, PersonStatus status)
        {
            if (captive == null)
                Session.Current.Scenario.captiveData.Remove(this.BelongedCaptive);
            else
                Session.Current.Scenario.captiveData.Add(captive);

            BelongedCaptive = captive;
            Status = captive == null ? status : PersonStatus.Captive;
        }

        /// <summary>
        /// 是否为盗贼
        /// </summary>
        private bool IsThief => ID == 7108;

        private float injureRate = 1.0f;

        /// <summary>
        /// 负伤
        /// </summary>
        [DataMember]
        public float InjureRate
        {
            get
            {
                if (!IsThief)
                {
                    return injureRate;
                }

                return 1;
            }
            set
            {
                if (!IsThief)
                {
                    injureRate = value;
                }

                injureRate = Math.Max(injureRate, 0);
            }
        }

        public float OldInjureRate { get; set; } = 0.1f;

        public int captiveEscapeChance;
        public int pregnantChance;
        public int childrenAbilityIncrease;
        public int childrenSkillChanceIncrease;
        public int childrenStuntChanceIncrease;
        public int childrenTitleChanceIncrease;
        public int childrenReputationIncrease;
        public int childrenLoyalty;
        public int childrenLoyaltyRate;
        public int multipleChildrenRate;
        public int maxChildren = 1;
        public int chanceTirednessStopIncrease;
        public int bravenessIncrease;
        public int calmnessIncrease;

        public List<Person> PreferredTroopPersons { get; set; } = new();

        [DataMember]
        public string preferredTroopPersonsString { get; set; }

        public Troop LocationTroop { get; set; }

        public Architecture LocationArchitecture { get; set; }

        //private Dictionary<int, Treasure> effectiveTreasures = new Dictionary<int, Treasure>();
        public Dictionary<int, Treasure> effectiveTreasures = new Dictionary<int, Treasure>();

        [DataMember]
        public int OfficerMerit { get; set; }

        private int tiredness;

        [DataMember]
        public int Tiredness
        {
            get
            {
                if (!this.Alive)
                {
                    return 0;
                }
                if (this.Identity() != 0)
                {
                    return tiredness;
                }
                return 0;
            }
            set
            {
                if (this.Identity() != 0)
                {
                    tiredness = value;
                }
            }
        }

        public int HasHorse()
        {
            foreach (var treasure in Treasures)
            {
                if (treasure.Influences.Values.Any(x => x.Kind.ID == 5110))
                {
                    return treasure.ID;
                }
            }
            return -1;
        }

        private Person princessTaker;
        public Person PrincessTaker
        {
            get
            {
                if (princessTaker == null)
                {
                    princessTaker = Session.Current.Scenario.AllPersons.GetValueOrDefault(princessTakerID);
                }
                return princessTaker;
            }
            set
            {
                princessTaker = value;
                princessTakerID = value.ID;
            }
        }

        //以下添加20170226
        //↓获取某类的宝物中最大价值物品的ID
        public int IDforMaxTreasureGroupValue(int id)
        {
            int num = 0;
            int idnum = 0;
            foreach (var t in Treasures)
            {
                if (t.TreasureGroup == id)
                {
                    if (num < t.Worth)
                    {
                        num = t.Worth;
                        idnum = t.ID;
                    }
                    else if ((num == t.Worth && idnum < t.ID))
                    {
                        num = t.Worth;
                        idnum = t.ID;
                    }
                }
            }
            return idnum;

        }
        //↓获取最大价值宝物名称
        public string TreasureNameforGroup(int id)
        {
            foreach (var t in Treasures)
            {
                if (t.TreasureGroup == id)
                {
                    if (t.ID == IDforMaxTreasureGroupValue(id))
                    {
                        return t.Name;
                    }
                }
            }
            return "无";
        }
        //↓获取最大价值宝物价值
        public int TreasureWorthforGroup(int id)
        {
            foreach (var t in Treasures)
            {
                if (t.TreasureGroup == id)
                {
                    if (t.ID == IDforMaxTreasureGroupValue(id))
                    {
                        return t.Worth;
                    }
                }
            }
            return -1;
        }
        //↓获取最大价值宝物介绍
        public string TreasureDescriptionforGroup(int id)
        {
            foreach (var t in Treasures)
            {
                if (t.TreasureGroup == id)
                {
                    if (t.ID == IDforMaxTreasureGroupValue(id))
                    {
                        return t.Description;
                    }
                }
            }
            return "无";
        }
        //↓获取最大价值宝物图片
        public PlatformTexture TreasurePictureforGroup(int id)
        {
            foreach (var t in Treasures)
            {
                if (t.TreasureGroup == id)
                {
                    if (t.ID == IDforMaxTreasureGroupValue(id))
                    {

                        return t.Picture;
                    }
                }
            }
            return null;
        }
        //↓判定是否拥有某类的宝物
        public bool HasTreasureforGroup(int id)
        {
            foreach (var t in Treasures)
            {
                if (t.TreasureGroup == id)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 获取人物某类宝物
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public List<Treasure> TreasureListforGroup(int id)
        {
            var result = new List<Treasure>();

            foreach (var treasure in Treasures)
            {
                if (treasure.TreasureGroup == id)
                {
                    result.Add(treasure);
                }
            }

            return result;
        }
        public List<Treasure> AllEffectiveTreasures
        {
            get
            {
                List<Treasure> list = new List<Treasure>();
                foreach (Treasure treasure in this.effectiveTreasures.Values)
                {
                    list.Add(treasure);
                }
                return list;
            }
        }
        
        /// <summary>
        /// 获取人物某类称号的名称
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public string TitleNameforGroup(int id)
        {
            foreach (var t in Titles)
            {
                if (t.KindId == id)
                {
                    return t.Name;
                }
            }

            return "无";
        }


        /// <summary>
        /// 获取人物某类称号的称号种类
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public string TitleKindforGroup(int id)
        {
            foreach (var t in Titles)
            {
                if (t.KindId == id)
                {
                    return t.KindName;
                }
            }

            return "无";
        }
        

        /// <summary>
        /// 获取人物某类称号的称号等级
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public int TitleLevelforGroup(int id)
        {
            foreach (var t in Titles)
            {
                if (t.KindId == id)
                {
                    return t.Level;
                }
            }

            return -1;
        }
        

        /// <summary>
        /// 获取人物某类称号的称号说明
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public string TitleDescriptionforGroup(int id)
        {
            foreach (var t in Titles)
            {
                if (t.KindId == id)
                {
                    return t.Description;
                }
            }
            return "无";
        }


        /// <summary>
        /// 判定是否拥有某类称号
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public bool HasTitleforGroup(int id)
        {
            foreach (var t in Titles)
            {
                if (t.KindId == id)
                {
                    return true;
                }
            }
            return false;
        }


        /// <summary>
        /// 获取人物某类特技的名称
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public string StuntNameforGroup(int id)
        {
            if (Stunts.TryGetValue(id, out var stunt))
            {
                return stunt.Name;
            }

            return "无";
        }

        /// <summary>
        /// 获取人物某类特技的消耗
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public int StuntCombativityforGroup(int id)
        {
            if (Stunts.TryGetValue(id, out var stunt))
            {
                return stunt.Combativity;
            }

            return -1;
        }

        /// <summary>
        /// 获取人物某类特技的持久
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public int StuntPeriodforGroup(int id)
        {
            if (Stunts.TryGetValue(id, out var stunt))
            {
                return stunt.Period;
            }

            return -1;
        }

        /// <summary>
        /// 获取人物某类特技的使用说明
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public string StuntDescriptionforGroup(int id)
        {
            if (Stunts.TryGetValue(id, out var stunt))
            {
                return stunt.CastConditionString;
            }
            
            return "无";
        }

        /// <summary>
        /// 判定是否拥有某特技
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public bool HasStuntforGroup(int id)
        {
            return Stunts.ContainsKey(id);
        }
        
        /// <summary>
        /// 获取人物某技能的名称
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public string SkillNameforGroup(int id)
        {
            if (Skills.TryGetValue(id, out var skill))
            {
                return skill.Name;
            }

            return "无";
        }
        
        /// <summary>
        /// 获取人物某技能的技能种类
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public string SkillKindforGroup(int id)
        {
            if (Skills.TryGetValue(id, out var skill) && skill.Combat)
            {
                return "战斗";
            }

            return "非战斗";
        }
        
        /// <summary>
        /// 获取人物某类技能的等级
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public int SkillLevelforGroup(int id)
        {
            if (Skills.TryGetValue(id, out var skill))
            {
                return skill.Level;
            }

            return -1;
        }
        
        /// <summary>
        /// 获取人物某类技能的技能说明
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public string SkillDescriptionforGroup(int id)
        {
            if (Skills.TryGetValue(id, out var skill))
            {
                return skill.Description;
            }
            
            return "无";
        }
        
        public bool CanOwnTitleByAge(Title t)
        {
            if (!Session.GlobalVariables.EnableAgeAbilityFactor) return true;
            if (t == null) return true;
	        if (this.Trainable) return true;
	        if (this.Age >= Session.GlobalVariables.ChildrenAvailableAge) return true;
            if (this.IsGeneratedChildren) return true;
	    
            return (this.ID * 953
                    + (this.Name.Length > 0 ? this.Name[0] : 753) * 866
                    + (this.Name.Length > 1 ? this.Name[1] : 125) * 539
                    + t.ID * 829
                    + (t.Description.Length > 0 ? t.Description[0] : 850) * 750
                    ) % 15 < this.Age
                    && (this.Age > t.Level * 3 || this.Age >= 15);
        }

        public List<Title> Titles
        {
            get
            {
                List<Title> result = new List<Title>();
                foreach (Title t in this.RealTitles)
                {
                    if (!Session.GlobalVariables.EnableAgeAbilityFactor || this.CanOwnTitleByAge(t))
                    {
                        result.Add(t);
                    }
                }
                return result;
            }
        }
        /*
        public List<Guanzhi> Guanzhis
        {
            get
            {
                List<Guanzhi> result = new List<Guanzhi>();
                foreach (Guanzhi g in this.RealGuanzhis)
                {
                    result.Add(g);
                }
                return result;
            }
        }
        */
         
        public int TotalTitleLevel
        {
            get
            {
                var num = 0;
                foreach (var title in Titles)
                {
                    num += title.Level;
                }
                return num;
            }
        }
        /*
        public Guanzhi getGuanzhiOfKind(GuanzhiKind kind)
        {
            foreach (Guanzhi g in this.Guanzhis)
            {
                if (g.Kind == kind)
                {
                    return g;
                }
            }
            return null;
        }
        */

        public Title GetTitleOfKind(int kindId)
        {
            foreach (var t in Titles)
            {
                if (t.KindId == kindId)
                {
                    return t;
                }
            }
            
            return null;
        }

        [DataMember]
        public int YearJoin { get; set; }
        [DataMember]
        public int TroopDamageDealt { get; set; }
        [DataMember]
        public int TroopBeDamageDealt { get; set; }
        [DataMember]
        public int ArchitectureDamageDealt { get; set; }
        [DataMember]
        public int RebelCount { get; set; }
        [DataMember]
        public int ExecuteCount { get; set; }
        [DataMember]
        public int OfficerKillCount { get; set; }
        [DataMember]
        public int FleeCount { get; set; }
        [DataMember]
        public int HeldCaptiveCount { get; set; }
        [DataMember]
        public int CaptiveCount { get; set; }
        [DataMember]
        public int StratagemSuccessCount { get; set; }
        [DataMember]
        public int StratagemFailCount { get; set; }
        [DataMember]
        public int StratagemBeSuccessCount { get; set; }
        [DataMember]
        public int StratagemBeFailCount { get; set; }

        private int agricultureAbility = 0; // 缓存这几个变量
        private int commerceAbility = 0;
        private int technologyAbility = 0;
        private int moraleAbility = 0;
        private int dominationAbility = 0;
        private int enduranceAbility = 0;
        private int trainingAbility = 0;

        public List<KeyValuePair<int, int>> CommandDecrease = new List<KeyValuePair<int, int>>();
        public List<KeyValuePair<int, int>> CommandIncrease = new List<KeyValuePair<int, int>>();
        public List<KeyValuePair<int, int>> StrengthDecrease = new List<KeyValuePair<int, int>>();
        public List<KeyValuePair<int, int>> StrengthIncrease = new List<KeyValuePair<int, int>>();
        public List<KeyValuePair<int, int>> IntelligenceDecrease = new List<KeyValuePair<int, int>>();
        public List<KeyValuePair<int, int>> IntelligenceIncrease = new List<KeyValuePair<int, int>>();
        public List<KeyValuePair<int, int>> PoliticsDecrease = new List<KeyValuePair<int, int>>();
        public List<KeyValuePair<int, int>> PoliticsIncrease = new List<KeyValuePair<int, int>>();
        public List<KeyValuePair<int, int>> GlamourDecrease = new List<KeyValuePair<int, int>>();
        public List<KeyValuePair<int, int>> GlamourIncrease = new List<KeyValuePair<int, int>>();
        public List<KeyValuePair<int, int>> ReputationDecrease = new List<KeyValuePair<int, int>>();
        public List<KeyValuePair<int, int>> ReputationIncrease = new List<KeyValuePair<int, int>>();
        public List<KeyValuePair<int, int>> LoseSkill = new List<KeyValuePair<int, int>>();

        [DataMember]
        public OutsideTaskKind LastOutsideTask { get; set; } = OutsideTaskKind.无;

        [DataMember]
        public int ReturnedDaySince { get; set; }

        public int ServedYears
        {
            get
            {
                if (this.Status != PersonStatus.Normal && this.Status != PersonStatus.Moving) return 0;
                int year = Session.Current.Scenario.Date.Year - this.YearJoin;
                int sinceBeginning = Session.Current.Scenario.DaySince / 360;
                return Math.Min(year, sinceBeginning);
            }
        }

        public PersonStatus Status
        {
            get
            {
                return status;
            }
            set
            {
                if (value == PersonStatus.Moving && LocationTroop != null)
                {
                    LocationTroop = null;
                }

                if (value != PersonStatus.Normal)
                {
                    if (RecruitmentMilitary != null)
                    {
                        RecruitmentMilitary.StopRecruitment();
                    }
                    WorkKind = ArchitectureWorkKind.无;
                }

                if (value != PersonStatus.Normal && status == PersonStatus.Normal && OutsideTask == OutsideTaskKind.无)
                {
                    PurifySkills();
                    PurifyTitles();
                    PurifyAllTreasures();
                    PurifyArchitectureInfluence();
                    PurifyFactionInfluence();
                }
                else if (value == PersonStatus.Normal && status == PersonStatus.Moving && OutsideTask == OutsideTaskKind.无)
                {
                    ApplySkills();
                    ApplyTitles();
                    ApplyAllTreasures();
                    ApplyArchitectureInfluence();
                    ApplyFactionInfluence();
                }

                if (Session.Current.Scenario != null)
                {
                    Session.Current.Scenario.ClearPersonWorkCache();
                    Session.Current.Scenario.ClearPersonStatusCache();
                }
                status = value;

                if (Session.Current != null && !Session.Current.IsWorking
                    && (value == PersonStatus.NoFaction || value == PersonStatus.NoFactionMoving))
                {
                    this.StripIneligibleOfficesForFaction(null, stripAllOfficialPosts: true, checkQuota: false);
                }
            }
        }

        public Faction BelongedFaction
        {
            get
            {
                if ((this.Status == PersonStatus.Normal || this.Status == PersonStatus.Moving) && this.LocationArchitecture != null)
                {
                    return this.LocationArchitecture.BelongedFaction;
                }
                else if (this.Status == PersonStatus.Normal && this.LocationTroop != null)
                {
                    return this.LocationTroop.BelongedFaction;
                }
                else if (this.Status == PersonStatus.Captive && this.BelongedCaptive != null)
                {
                    return this.BelongedCaptive.CaptiveFaction;
                }
                return null;
            }
        }

        public Faction BelongedFactionWithPrincess
        {
            get
            {
                if ((this.Status == PersonStatus.Normal || this.Status == PersonStatus.Moving || this.Status == PersonStatus.Princess) && this.LocationArchitecture != null)
                {
                    return this.LocationArchitecture.BelongedFaction;
                }
                else if (this.Status == PersonStatus.Normal && this.LocationTroop != null)
                {
                    return this.LocationTroop.BelongedFaction;
                }
                else if (this.Status == PersonStatus.Captive && this.BelongedCaptive != null)
                {
                    return this.BelongedCaptive.CaptiveFaction;
                }
                return null;
            }
        }

        public Person WaitForFeiZi
        {
            get
            {
                return waitForFeiZi;
            }
            set
            {
                waitForFeiZi = value;
                waitForFeiziId = value?.ID ?? -1;
                WaitForFeiZiPeriod = 30;
            }
        }

        private void updateDayCounters()
        {
            //waitForFeiZiPeriod--;
            WaitForFeiZiPeriod -= Session.Parameters.DayInTurn;
            if (WaitForFeiZiPeriod < 0)
            {
                WaitForFeiZi = null;
            }
            //ReturnedDaySince++;
            ReturnedDaySince += Session.Parameters.DayInTurn;
            if (TreasureAwardRewardCooldownDays > 0)
            {
                TreasureAwardRewardCooldownDays = Math.Max(0, TreasureAwardRewardCooldownDays - Session.Parameters.DayInTurn);
            }
        } 

        /*
        public List<string> LoadGuanzhiFromString(String s, TitleTable allTitles)
        {
            List<string> errorMsg = new List<string>();
            char[] separator = new char[] { ' ', '\n', '\r', '\t' };
            string[] strArray = s.Split(separator, StringSplitOptions.RemoveEmptyEntries);
            Title guanzhi = null ;
            try
            {
                for (int i = 0; i < strArray.Length; i++)
                {
                    if (allTitles.Titles.TryGetValue(int.Parse(strArray[i]), out title))
                    {
                        this.RealGuanzhis.Add(guanzhi);
                    }
                    else
                    {
                        errorMsg.Add("官职ID" + strArray[i] + "不存在");
                    }
                }
            }
            catch
            {
                errorMsg.Add("官职一栏应为半型空格分隔的官职ID");
            }
            return errorMsg;
        }
        
        public String SaveGuanzhiToString()
        {
            String s = "";
            foreach (Guanzhi  g in this.RealGuanzhis)
            {
                s += g.ID + " ";
            }
            return s;
        }
        */

        public double TirednessFactor
        {
            get
            {
                return Math.Max(0.2, Math.Min(1, (210 - Tiredness) / 180.0));
            }
        }

        public void PromoteFromNvGuan()
        {
            NvGuan = false;
        }

        public bool NvGuanPromotable
        {
            get
            {
                return NvGuan && (suoshurenwuList.Count == 0 || (suoshurenwuList.Count == 1 && suoshurenwuList[0] == Spouse)) && 
                    // 登场一年内可提拔；年龄有效时未满16岁的也可提拔
                    (DaySinceAvailable < 360 || (Session.Current.Scenario.GlobalVariables.PersonNaturalDeath == true && Age < 16));
            }
        }

        public void AddBubingExperience(int increment)
        {
            this.bubingExperience += (increment * Session.Parameters.ArmyExperienceRate * (1 + ExperienceRate)
                * (this.LocationArchitecture == null ? 1 : 1 + this.LocationArchitecture.ExperienceRate)
                * (this.LocationTroop == null ? 1 : 1 + this.LocationTroop.ExperienceRate))
                * (Session.Current.Scenario.IsPlayer(this.BelongedFaction) ? 1 : Session.Parameters.AIOfficerExperienceRate);
            if (this.bubingExperience > maxExperience)
            {
                this.bubingExperience = maxExperience;
            }
        }

        public void AddCommandExperience(int value)
        {
            if (value <= 0) return;

            var architectureRate = (LocationArchitecture?.ExperienceRate ?? 0) + 1;
            var troopRate = (LocationTroop?.ExperienceRate ?? 0) + 1;
            var officeerRate = Session.Current.Scenario.IsPlayer(BelongedFaction) ? 1 : Session.Parameters.AIOfficerExperienceRate;

            var increment = value * Session.Parameters.AbilityExperienceRate * (1 + ExperienceRate) * architectureRate * troopRate * officeerRate;
            CommandExperience += (int)increment;
            
            CommandExperience = Math.Min(CommandExperience, maxExperience);
        }

        public void AddGlamourExperience(int increment)
        {
            if (increment > 0)
            {
                this.glamourExperience += (increment * Session.Parameters.AbilityExperienceRate * (1 + ExperienceRate)
                    * (this.LocationArchitecture == null ? 1 : 1 + this.LocationArchitecture.ExperienceRate)
                    * (this.LocationTroop == null ? 1 : 1 + this.LocationTroop.ExperienceRate))
                * (Session.Current.Scenario.IsPlayer(this.BelongedFaction) ? 1 : Session.Parameters.AIOfficerExperienceRate);
                if (this.glamourExperience > maxExperience)
                {
                    this.glamourExperience = maxExperience;
                }
            }
        }

        public void AddIntelligenceExperience(int increment)
        {
            if (increment > 0)
            {
                this.intelligenceExperience += (increment * Session.Parameters.AbilityExperienceRate * (1 + ExperienceRate)
                    * (this.LocationArchitecture == null ? 1 : 1 + this.LocationArchitecture.ExperienceRate)
                    * (this.LocationTroop == null ? 1 : 1 + this.LocationTroop.ExperienceRate))
                * (Session.Current.Scenario.IsPlayer(this.BelongedFaction) ? 1 : Session.Parameters.AIOfficerExperienceRate);
                if (this.intelligenceExperience > maxExperience)
                {
                    this.intelligenceExperience = maxExperience;
                }
            }
        }

        public void AddInternalExperience(int increment)
        {
            this.internalExperience += (increment * Session.Parameters.InternalExperienceRate * (1 + ExperienceRate)
                    * (this.LocationArchitecture == null ? 1 : 1 + this.LocationArchitecture.ExperienceRate)
                    * (this.LocationTroop == null ? 1 : 1 + this.LocationTroop.ExperienceRate))
                * (Session.Current.Scenario.IsPlayer(this.BelongedFaction) ? 1 : Session.Parameters.AIOfficerExperienceRate);
            if (this.internalExperience > maxExperience)
            {
                this.internalExperience = maxExperience;
            }
        }

        public void AddNubingExperience(int increment)
        {
            this.nubingExperience += (increment * Session.Parameters.ArmyExperienceRate * (1 + ExperienceRate)
                    * (this.LocationArchitecture == null ? 1 : 1 + this.LocationArchitecture.ExperienceRate)
                    * (this.LocationTroop == null ? 1 : 1 + this.LocationTroop.ExperienceRate))
                * (Session.Current.Scenario.IsPlayer(this.BelongedFaction) ? 1 : Session.Parameters.AIOfficerExperienceRate);
            if (this.nubingExperience > maxExperience)
            {
                this.nubingExperience = maxExperience;
            }
        }

        public void AddPoliticsExperience(int increment)
        {
            if (increment > 0)
            {
                this.politicsExperience += (increment * Session.Parameters.AbilityExperienceRate * (1 + ExperienceRate)
                    * (this.LocationArchitecture == null ? 1 : 1 + this.LocationArchitecture.ExperienceRate)
                    * (this.LocationTroop == null ? 1 : 1 + this.LocationTroop.ExperienceRate))
                * (Session.Current.Scenario.IsPlayer(this.BelongedFaction) ? 1 : Session.Parameters.AIOfficerExperienceRate);
                if (this.politicsExperience > maxExperience)
                {
                    this.politicsExperience = maxExperience;
                }
            }
        }

        public void AddQibingExperience(int increment)
        {
            this.qibingExperience += (increment * Session.Parameters.ArmyExperienceRate * (1 + ExperienceRate)
                    * (this.LocationArchitecture == null ? 1 : 1 + this.LocationArchitecture.ExperienceRate)
                    * (this.LocationTroop == null ? 1 : 1 + this.LocationTroop.ExperienceRate))
                * (Session.Current.Scenario.IsPlayer(this.BelongedFaction) ? 1 : Session.Parameters.AIOfficerExperienceRate);
            if (this.qibingExperience > maxExperience)
            {
                this.qibingExperience = maxExperience;
            }
        }

        public void AddQixieExperience(int increment)
        {
            this.qixieExperience += (increment * Session.Parameters.ArmyExperienceRate * (1 + ExperienceRate)
                    * (this.LocationArchitecture == null ? 1 : 1 + this.LocationArchitecture.ExperienceRate)
                    * (this.LocationTroop == null ? 1 : 1 + this.LocationTroop.ExperienceRate))
                * (Session.Current.Scenario.IsPlayer(this.BelongedFaction) ? 1 : Session.Parameters.AIOfficerExperienceRate);
            if (this.qixieExperience > maxExperience)
            {
                this.qixieExperience = maxExperience;
            }
        }

        public void AddShuijunExperience(int increment)
        {
            this.shuijunExperience += (increment * Session.Parameters.ArmyExperienceRate * (1 + ExperienceRate)
                    * (this.LocationArchitecture == null ? 1 : 1 + this.LocationArchitecture.ExperienceRate)
                    * (this.LocationTroop == null ? 1 : 1 + this.LocationTroop.ExperienceRate))
                * (Session.Current.Scenario.IsPlayer(this.BelongedFaction) ? 1 : Session.Parameters.AIOfficerExperienceRate);
            if (this.shuijunExperience > maxExperience)
            {
                this.shuijunExperience = maxExperience;
            }
        }

        public void AddStratagemExperience(int increment)
        {
            this.stratagemExperience += (increment * Session.Parameters.ArmyExperienceRate * (1 + ExperienceRate)
                    * (this.LocationArchitecture == null ? 1 : 1 + this.LocationArchitecture.ExperienceRate)
                    * (this.LocationTroop == null ? 1 : 1 + this.LocationTroop.ExperienceRate))
                * (Session.Current.Scenario.IsPlayer(this.BelongedFaction) ? 1 : Session.Parameters.AIOfficerExperienceRate);
            if (this.stratagemExperience > maxExperience)
            {
                this.stratagemExperience = maxExperience;
            }
        }

        public void AddStrengthExperience(int increment)
        {
            if (increment > 0)
            {
                this.strengthExperience += (int)(increment * Session.Parameters.AbilityExperienceRate * (1 + ExperienceRate)
                    * (this.LocationArchitecture == null ? 1 : 1 + this.LocationArchitecture.ExperienceRate)
                    * (this.LocationTroop == null ? 1 : 1 + this.LocationTroop.ExperienceRate))
                * (Session.Current.Scenario.IsPlayer(this.BelongedFaction) ? 1 : Session.Parameters.AIOfficerExperienceRate);
                if (this.strengthExperience > maxExperience)
                {
                    this.strengthExperience = maxExperience;
                }
            }
        }

        public bool AddTacticsExperience(int increment)
        {
            this.tacticsExperience += (increment * Session.Parameters.ArmyExperienceRate * (1 + ExperienceRate)
                    * (this.LocationArchitecture == null ? 1 : 1 + this.LocationArchitecture.ExperienceRate)
                    * (this.LocationTroop == null ? 1 : 1 + this.LocationTroop.ExperienceRate))
                * (Session.Current.Scenario.IsPlayer(this.BelongedFaction) ? 1 : Session.Parameters.AIOfficerExperienceRate);
            if (this.tacticsExperience > maxExperience)
            {
                this.tacticsExperience = maxExperience;
            }
            return true;
        }

        public void AddRecruitmentExperience(int increment)
        {
            if (this.RecruitmentMilitary != null)
            {
                switch (this.RecruitmentMilitary.Kind.Type)
                {
                    case MilitaryType.Infantry:
                        this.AddBubingExperience(increment);
                        break;

                    case MilitaryType.Crossbow:
                        this.AddNubingExperience(increment);
                        break;

                    case MilitaryType.Cavalry:
                        this.AddQibingExperience(increment);
                        break;

                    case MilitaryType.Navy:
                        this.AddShuijunExperience(increment);
                        break;

                    case MilitaryType.SiegeEquipment:
                        this.AddQixieExperience(increment);
                        break;
                }
            }
        }

        public void ApplySkills()
        {
            foreach (var skill in Skills.Values)
            {
                Influence.ApplyInfluenceListToPerson(skill.Influences.Values, this, Applier.Skill, skill.ID);
            }
        }

        public void PurifySkills()
        {
            foreach (var skill in Skills.Values)
            {
                Influence.PurifyInfluenceList(skill.Influences.Values, this, Applier.Skill, skill.ID);
            }
        }

        public void ApplyStunts()
        {
            if (LocationTroop != null && LocationTroop.Leader == this)
            {
                LocationTroop.Stunts.Clear();

                foreach (var stunt in Stunts.Values)
                {
                    LocationTroop.AddStunt(stunt);
                }
            }
        }

        public void ApplyInfluence()
        {
            ApplyTitles();
            ApplySkills();
            ApplyStunts();
            ApplyAllTreasures();
        }

        public void ApplyTitles()
        {
            foreach (var title in Titles)
            {
                Influence.ApplyInfluenceListToPerson(title.Influences.Values, this, Applier.Title, title.ID);
            }
        }

        public void PurifyTitles()
        {
            foreach (var title in Titles)
            {
                Influence.PurifyInfluenceList(title.Influences.Values, this, Applier.Title, title.ID);
            }
        }

        public void PurifyTreasure(Treasure treasure)
        {
            PurifyTreasureSkipSubstitute(treasure);

            Treasure substitute = null;
            foreach (var t in Treasures)
            {
                if (t.TreasureGroup == treasure.TreasureGroup)
                {
                    if (substitute == null)
                    {
                        substitute = t;
                    } 
                    else if (t.Worth > substitute.Worth || (t.Worth == substitute.Worth && t.ID < substitute.ID))
                    {
                        substitute = t;
                    }
                }
            }
            if (substitute != null)
            {
                ApplyTreasure(substitute);
            }
        }

        private void PurifyTreasureSkipSubstitute(Treasure treasure)
        {
            Influence.PurifyInfluenceList(treasure.Influences.Values, this, Applier.Treasure, treasure.TreasureGroup);
            effectiveTreasures.Remove(treasure.TreasureGroup);
        }

        public void PurifyAllTreasures()
        {
            // removing all treasures, do not need to care about treasure group stacking
            foreach (var treasure in Treasures)
            {
                Influence.PurifyInfluenceList(treasure.Influences.Values, this, Applier.Treasure, treasure.TreasureGroup);
                effectiveTreasures.Remove(treasure.TreasureGroup);
            }
        }

        public void ApplyTreasure(Treasure treasure)
        {
            if (effectiveTreasures.ContainsKey(treasure.TreasureGroup))
            {
                Treasure old = effectiveTreasures[treasure.TreasureGroup];
                if (treasure.Worth > old.Worth || (treasure.Worth == old.Worth && treasure.ID < old.ID))
                {
                    this.PurifyTreasureSkipSubstitute(effectiveTreasures[treasure.TreasureGroup]);
                }
                else
                {
                    return;
                }
            }

            Influence.ApplyInfluenceListToPerson(treasure.Influences.Values, this, Applier.Treasure, treasure.TreasureGroup);
            effectiveTreasures.Add(treasure.TreasureGroup, treasure);
        }

        public void ApplyAllTreasures()
        {
            foreach (var treasure in Treasures)
            {
                ApplyTreasure(treasure);
            }
        }

        public bool BeAvailable()
        {
            // 根据Id获取建筑
            var architecture = Session.Current.Scenario.Architectures.GetValueOrDefault(AvailableLocation);

            // 无对应建筑则获取随机建筑
            if (architecture == null)
            {
                var randomArchitecture = StaticMethods.GetRandomItem(Session.Current.Scenario.Architectures.Values.ToList());

                architecture = randomArchitecture;
                AvailableLocation = randomArchitecture.ID;
            }

            if (architecture == null) return false;

            if (IsGeneratedChildren)
            {
                PersonBiography.Brief += Person.GenerateBiography(this);

                var baseReputation = Math.Min(200000, Father.Reputation + Mother.Reputation);
                var reputationRate = GameObject.Random(100) / 100 * 0.05 + 0.025;
                var baseReputationIncrease = Father.childrenReputationIncrease + Mother.childrenReputationIncrease;
                Reputation = (int)(baseReputation * reputationRate) + baseReputationIncrease;

                var baseKarma = Math.Max(-2000, Math.Min(500, Father.Karma + Mother.Karma));
                var karmaRate = GameObject.Random(100) / 100 * 0.2 + 0.1;

                Karma = (int)(baseKarma * karmaRate);
            }

            if (NvGuan)
            {
                var follower = NvGuanFollower(true, null);
                if (follower != null)
                {
                    MoveToArchitecture(follower.BelongedArchitecture);
                }
            }

            IsGeneratedChildren = false;
            ExtensionInterface.call("PersonBecomeAvailable", new Object[] { Session.Current.Scenario, this });
            Session.Current.Scenario.PreparedAvailablePersons.Add(this);
            return true;
        }

        public void ChangeFaction(Faction faction)
        {
            this.Status = PersonStatus.Normal;
            this.YearJoin = Session.Current.Scenario.Date.Year;
            this.TempLoyaltyChange = 0;
            this.StripIneligibleOfficesForFaction(faction, stripAllOfficialPosts: true, checkQuota: true);
        }

        public static int ChanlengeWinningChance(Person source, Person destination)
        {
            var num = 0;
            if (source.Strength >= destination.Strength)
            {
                num = ((50 + ((int)Math.Round(Math.Pow((double)(source.Strength - destination.Strength), 2.0), 3))) + source.IncrementOfChallengeWinningChance) - destination.IncrementOfChallengeWinningChance;
            }
            else
            {
                num = ((50 - ((int)Math.Round(Math.Pow((double)(destination.Strength - source.Strength), 2.0), 3))) + source.IncrementOfChallengeWinningChance) - destination.IncrementOfChallengeWinningChance;
            }

            num = Math.Clamp(num, 0, 100);

            return num;
        }

        public Architecture BelongedArchitecture
        {
            get
            {
                if (this.IsCaptive)
                {
                    if (this.BelongedCaptive.CaptiveFaction != null)
                    {
                        return this.BelongedCaptive.CaptiveFaction.Capital;
                    }
                    else
                    {
                        return this.BelongedCaptive.LocationArchitecture;
                    }
                    
                }
                    

                if (this.LocationArchitecture != null)
                {
                    return this.LocationArchitecture;
                }
                if (this.TargetArchitecture != null)
                {
                    return this.TargetArchitecture;
                }
                if (this.LocationTroop != null)
                {
                    return this.LocationTroop.StartingArchitecture;
                }
                return null;
            }
        }

        private int ClosePersonKilledReaction
        {
            get
            {
                int[] reaction = { 0, 2, 4, 3, 1 };
                if (this.PersonalLoyalty < 0) return reaction[0];
                if (this.PersonalLoyalty > 4) return reaction[4];

                return reaction[this.PersonalLoyalty];
            }
        }

        public void KilledInBattle(Troop killingTroop, Person killer)
        {
            killingTroop.Army.OfficerKillCount++;
            killer.OfficerKillCount++;
            Session.Current.Scenario.YearTable.addKilledInBattleEntry(Session.Current.Scenario.Date, killer, this);

            foreach (var p in Session.Current.Scenario.AllPersons.Values)
            {
                // person close to killed one may hate killer
                if (p == this) continue;
                if (p == killer) continue;
                if (p.HasCloseStrainTo(killer)) continue;
                if (p.IsCloseTo(killer)) continue;
                if (p.Hates(killer)) continue;
                if (p.Hates(this)) continue;
                if (p.IsVeryCloseTo(this))
                {
                    p.AddHated(killer, -500 * p.PersonalLoyalty * p.PersonalLoyalty);
                }
                if (p.HasCloseStrainTo(this))
                {
                    int hateChance = this.ClosePersonKilledReaction * 25;
                    if (GameObject.GetChance(hateChance))
                    {
                        p.AddHated(killer, -500 * p.PersonalLoyalty * p.PersonalLoyalty);
                    }
                }
                if (killer.BelongedFaction != null)
                {
                    foreach (var treasure in Treasures.ToList())
                    {
                        this.LoseTreasure(treasure);
                        killer.BelongedFaction.Leader.ReceiveTreasure(treasure);
                    }
                }
            }

            this.ToDeath(killer, this.BelongedFaction, recordGenericDeath: false);
        }

        public void KilledInBattle(Troop killer)
        {
            Person kill = GameObject.GetChance(70) ? killer.Leader : killer.Persons.MaxBy(x => x.Strength);

            KilledInBattle(killer, kill);
        }

        public void ToDeath(Person killerInBattle, Faction oldFaction, bool recordGenericDeath = true)
        {
            if (!this.Alive) return;

            this.AbandonNegotiation();

            Architecture locationArchitecture;
            Troop locationTroop = null;
            GameObjects.Faction belongedFaction = oldFaction;

            if (recordGenericDeath)
            {
                Session.Current.Scenario.YearTable.addPersonDeathEntry(Session.Current.Scenario.Date, this);
            }

            int deathLocation = 0;
            if (this.LocationTroop != null)
            {
                locationTroop = this.LocationTroop;
                locationArchitecture = this.LocationTroop.StartingArchitecture;
                deathLocation = 2;
                if (!locationTroop.Destroyed)
                {
                    locationTroop.Persons.Remove(this);
                    this.LocationTroop = null;
                    locationTroop.RefreshAfterLosePerson();
                }

            }
            else if (this.LocationArchitecture != null)
            {
                locationArchitecture = this.LocationArchitecture;
                deathLocation = 1;
            }
            else
            {
                deathLocation = 3;
                locationArchitecture = null;
                if(this.ArrivingDays > 0) this.ArrivingDays = 0;

                if (this.TaskDays > 0) this.TaskDays = 0;

                if (this.WorkKind != ArchitectureWorkKind.无) this.WorkKind = ArchitectureWorkKind.无;

                if (this.RecruitmentMilitary != null)
                {
                    this.RecruitmentMilitary.StopRecruitment();
                }

               // throw new Exception("try to kill person onway");
            }

            var loyalty = Session.Current.Scenario.GlobalVariables.KeepSpousePersonalLoyalty;

            foreach (var person in Session.Current.Scenario.AllPersons.Values)
            {
                if (person.Spouse == this)
                {
                    if (!person.Sex || person.PersonalLoyalty < loyalty)
                    {
                        person.Spouse = null;
                    }
                }
            }
            this.Spouse = null;

            this.Alive = false;  //死亡
            this.YearDead = Session.Current.Scenario.Date.Year;
            if (killerInBattle != null)
            {
                this.DeadReason = PersonDeadReason.被杀死;
            }
            this.SetBelongedCaptive(null, PersonStatus.None);
            this.LocationArchitecture = null;
            
            if (locationArchitecture != null && deathLocation == 1)
            {
                eventManager.Publish(new DeathEvent(this, killerInBattle, locationArchitecture, null));
            }
            else if (locationTroop != null && deathLocation == 2)
            {
                eventManager.Publish(new DeathEvent(this, killerInBattle, null, locationTroop));
            }
            else if (locationArchitecture == null && deathLocation == 3)
            {
                eventManager.Publish(new DeathEvent(this, killerInBattle, null, null));
            }

            if (belongedFaction != null && this == belongedFaction.Leader)
            {
                string name = belongedFaction.Name;
                Session.Current.Scenario.YearTable.addKingDeathEntry(Session.Current.Scenario.Date, this, belongedFaction);
                GameObjects.Faction faction2 = belongedFaction.ChangeLeaderAfterLeaderDeath();
                if (faction2 != null)
                {
                    if (belongedFaction == faction2)
                    {
                        bool changeName = false;
                        if ((name == this.Name) && (belongedFaction.Leader.Ambition >= (int)PersonAmbition.普通))
                        {
                            belongedFaction.Name = belongedFaction.Leader.Name;
                            changeName = true;
                        }
                        eventManager.Publish(new DeathChangeLeaderEvent(belongedFaction, belongedFaction.Leader, changeName, name));
                    }
                    
                    eventManager.Publish(new DeathChangeFactionEvent(this, faction2.Leader, name));
                }
                else
                {
                    foreach (var architecture in belongedFaction.Architectures.ToList())
                    {
                        architecture.ResetFaction(null);
                    }
                    belongedFaction.Destroy();
                }
            }
            else
            {

                Treasure baowu;

                while (Treasures.Count > 0)
                {
                    baowu = Treasures[0];
                    LoseTreasure(baowu);
                    baowu.Available = false;
                    baowu.HidePlace = locationArchitecture;
                }
            }

            ExtensionInterface.call("PersonDie", new Object[] { Session.Current.Scenario, this });
        }

        public int EstimatedLongetivity
        {
            get
            {
                return this.YearBorn + 18 + this.PersonalLoyalty * 8 - this.Ambition * 8 + this.Intelligence / 4 + this.Strength / 4;
            }
        }

        private void CheckDeath()
        {
            if (!this.Immortal && Session.GlobalVariables.PersonNaturalDeath == true && this.LocationArchitecture != null && this.Alive)
            {
                int yearDead;
                if (this.DeadReason == PersonDeadReason.自然死亡)
                {
                    yearDead = this.YearDead;
                }
                else
                {
                    if (Session.GlobalVariables.FixedUnnaturalDeathAge <= 0)
                    {
                        yearDead = Math.Max(this.YearDead, this.EstimatedLongetivity);
                    }
                    else
                    {
                        yearDead = Math.Max(this.YearDead, this.YearBorn + Session.GlobalVariables.FixedUnnaturalDeathAge);
                    }
                }
                yearDead += this.LongetivityIncreaseByInfluence;

                if (Session.Current.Scenario.Date.Year < this.YearDead && 
                    GameObject.Random((this.YearDead - Session.Current.Scenario.Date.Year) * (100 + this.Strength) / Session.Parameters.DayInTurn) == 0)
                {
                    this.InjureRate -= 0.1f;
                    Session.MainGame.mainGameScreen.OnOfficerSick(this);
                }
                else if (Session.Current.Scenario.Date.Year >= yearDead)
                {
                    //if (this.DeadReason == PersonDeadReason.被杀死 && GameObject.Random(30) == 0)
                    if (this.DeadReason == PersonDeadReason.被杀死 && GameObject.Random(30 / Session.Parameters.DayInTurn) == 0)
                    {
                        this.InjureRate -= (Session.Current.Scenario.Date.Year - yearDead + 1) * 0.1f;
                    }
                    //else if (this.DeadReason == PersonDeadReason.郁郁而终 && GameObject.Random(30) == 0 &&
                    else if (this.DeadReason == PersonDeadReason.郁郁而终 && GameObject.Random(30 / Session.Parameters.DayInTurn) == 0 &&
                        (this.BelongedFaction == null || this.Status == PersonStatus.Captive || this.BelongedFaction.ArchitectureTotalSize <= 8))
                    {
                        this.InjureRate -= (Session.Current.Scenario.Date.Year - yearDead + 1) * 0.1f;
                    }
                    //else if (this.DeadReason == PersonDeadReason.操劳过度 && GameObject.Random(30) == 0 &&
                    else if (this.DeadReason == PersonDeadReason.操劳过度 && GameObject.Random(30 / Session.Parameters.DayInTurn) == 0 &&
                        this.InternalExperience + this.StratagemExperience + this.TacticsExperience
                        + this.BubingExperience + this.QibingExperience + this.NubingExperience + this.ShuijunExperience + this.QixieExperience >= 30000)
                    {
                        this.InjureRate -= (Session.Current.Scenario.Date.Year - yearDead + 1) * 0.1f;
                    }
                    //else if (this.DeadReason == PersonDeadReason.自然死亡 && GameObject.Random(20) == 0)
                    else if (this.DeadReason == PersonDeadReason.自然死亡 && GameObject.Random(30 / Session.Parameters.DayInTurn) == 0)
                    {
                        this.InjureRate -= (Session.Current.Scenario.Date.Year - yearDead + 1) * 0.1f;
                    }
                    else if (GameObject.Random(90 / Session.Parameters.DayInTurn) == 0)
                    //else if (GameObject.Random(90) == 0)
                    {
                        this.InjureRate -= (Session.Current.Scenario.Date.Year - yearDead + 1) * 0.1f;
                    }

                    if (this.InjureRate <= 0.05)
                    {
                        if (this.DeadReason == PersonDeadReason.被杀死)
                        {
                            this.DeadReason = PersonDeadReason.自然死亡;
                        }
                        this.ToDeath(null, this.BelongedFaction);
                    }
                    else
                    {
                        Session.MainGame.mainGameScreen.OnOfficerSick(this);
                    }
                }
                
            }

        }

        public Troop BelongedTroop
        {
            get
            {
                foreach (var troop in Session.Current.Scenario.Troops.Values)
                {
                    if (troop.Persons.Contains(this))
                    {
                        return troop;
                    }
                }
                return null;
            }
        }

        public void ApplyFactionInfluence()
        {
            foreach (var t in BelongedFaction?.AvailableTechniques.Values)
            {
                foreach (var influence in t.Influences)
                {
                    var type = influence.Kind.Type;

                    if (type == InfluenceType.Combat || type == InfluenceType.ArchitectureCombat)
                    {
                        Troop a = this.LocationTroop;
                        if (a != null && a.Leader == this)
                        {
                            influence.ApplyInfluence(a, Applier.Technique, t.ID);
                        }
                    }

                    if (type == InfluenceType.Person || type == InfluenceType.Faction || type == InfluenceType.Exclusive)
                    {
                        influence.ApplyInfluence(this, Applier.Technique, t.ID);
                    }
                }
            }
        }

        public void PurifyFactionInfluence()
        {
            if (BelongedFaction == null) return;

            foreach (var t in BelongedFaction.AvailableTechniques.Values)
            {
                foreach (var influence in t.Influences)
                {
                    var type = influence.Kind.Type;

                    if (type == InfluenceType.Combat || type == InfluenceType.ArchitectureCombat)
                    {
                        Troop a = this.LocationTroop;
                        if (a != null && a.Leader == this)
                        {
                            influence.PurifyInfluence(a, Applier.Technique, t.ID);
                        }
                    }

                    if (type == InfluenceType.Person || type == InfluenceType.Faction || type == InfluenceType.Prerequisite)
                    {
                        influence.PurifyInfluence(this, Applier.Technique, t.ID);
                    }
                }
            }
        }

        public void ApplyArchitectureInfluence()
        {
            if (this.LocationArchitecture != null && this.Status == PersonStatus.Normal)
            {
                foreach (var influence in LocationArchitecture.Characteristics.Values)
                {
                    var type = influence.Kind.Type;

                    if (type == InfluenceType.Combat || type == InfluenceType.ArchitectureCombat)
                    {
                        Troop a = this.LocationTroop;
                        if (a != null && a.Leader == this)
                        {
                            influence.ApplyInfluence(a, GameObjects.Influences.Applier.Characteristics, 0);
                        }
                    }

                    if (type == InfluenceType.Person || type == InfluenceType.Faction || type == InfluenceType.Exclusive)
                    {
                        influence.ApplyInfluence(this, GameObjects.Influences.Applier.Characteristics, 0);
                    }
                }
            }
        }

        public void PurifyArchitectureInfluence()
        {
            if (this.LocationArchitecture != null && this.Status == PersonStatus.Normal)
            {
                foreach (var influence in LocationArchitecture.Characteristics.Values)
                {
                    var type = influence.Kind.Type;

                    if (type == InfluenceType.Combat || type == InfluenceType.ArchitectureCombat)
                    {
                        Troop a = this.LocationTroop;
                        if (a != null && a.Leader == this)
                        {
                            influence.PurifyInfluence(a, GameObjects.Influences.Applier.Characteristics, 0);
                        }
                    }

                    if (type == InfluenceType.Person || type == InfluenceType.Faction || type == InfluenceType.Prerequisite)
                    {
                        influence.PurifyInfluence(this, GameObjects.Influences.Applier.Characteristics, 0);
                    }
                }
            }
        }

        #region 宝物

        private const int TreasureAwardRewardCooldown = 90;
        private const int MaxTreasureAwardTempLoyalty = 20;
        private const int MinTreasureConfiscateTempLoyalty = -200;

        /// <summary>
        /// 授予宝物
        /// </summary>
        /// <param name="treasure"></param>
        public void AwardedTreasure(Treasure treasure)
        {
            if (treasure == null) return;

            ReceiveTreasure(treasure);

            Person leader = BelongedFaction?.Leader;
            bool isEffective = effectiveTreasures.TryGetValue(treasure.TreasureGroup, out var active) && active == treasure;
            if (isEffective && leader != null && leader != this && TreasureAwardRewardCooldownDays <= 0)
            {
                int worth = Math.Max(0, treasure.Worth);
                AdjustRelation(leader, worth / 15f, 1f);

                int loyaltyBonus = Math.Clamp(worth / 15, 1, 5);
                if (TempLoyaltyChange < MaxTreasureAwardTempLoyalty)
                {
                    TempLoyaltyChange = Math.Min(MaxTreasureAwardTempLoyalty, TempLoyaltyChange + loyaltyBonus);
                }

                TreasureAwardRewardCooldownDays = TreasureAwardRewardCooldown;
            }

            if (leader != null && leader != this && treasure.Worth >= 70)
            {
                Session.Current?.Scenario?.YearTable?.addAwardTreasureEntry(Session.Current.Scenario.Date, this, leader, treasure);
            }

            eventManager.Publish(new AwardedTreasureEvent(this, treasure));
        }

        /// <summary>
        /// 没收宝物
        /// </summary>
        /// <param name="treasure"></param>
        public void ConfiscatedTreasure(Treasure treasure)
        {
            if (treasure == null) return;

            bool wasEffective = effectiveTreasures.TryGetValue(treasure.TreasureGroup, out var active) && active == treasure;
            Person leader = BelongedFaction?.Leader;
            if (leader != null && leader != this)
            {
                int worth = Math.Max(0, treasure.Worth);
                int loyaltyLoss;
                if (wasEffective)
                {
                    AdjustRelation(leader, -worth / 6f, -Math.Max(5f, worth / 2f));
                    loyaltyLoss = Math.Clamp(worth / 10, 2, 10);
                }
                else
                {
                    AdjustRelation(leader, -worth / 12f, -Math.Max(2f, worth / 4f));
                    loyaltyLoss = Math.Clamp(worth / 20, 1, 5);
                }

                if (TempLoyaltyChange > MinTreasureConfiscateTempLoyalty)
                {
                    TempLoyaltyChange = Math.Max(MinTreasureConfiscateTempLoyalty, TempLoyaltyChange - loyaltyLoss);
                }

                TreasureAwardRewardCooldownDays = Math.Max(TreasureAwardRewardCooldownDays, TreasureAwardRewardCooldown);
            }

            LoseTreasure(treasure);

            eventManager.Publish(new ConfiscatedTreasureEvent(this, treasure));

            ExtensionInterface.call("ConfiscatedTreasure", new Object[] { Session.Current.Scenario, this });
        }

        #endregion

        public static int ControversyWinningChance(Person source, Person destination)
        {
            int num = 0;
            int controversyAbility = source.ControversyAbility;
            int num3 = destination.ControversyAbility;
            num = (((50 + controversyAbility) - num3) + source.IncrementOfControversyWinningChance) - destination.IncrementOfControversyWinningChance;
            if (num > 100)
            {
                return 100;
            }
            if (num < 0)
            {
                return 0;
            }
            return num;
        }

        public void RecoverFromInjury()
        {
            //int chance = this.Strength + 10;
            int chance = this.Strength / 2 + 5;

            if (this.LocationArchitecture != null)
            {
                if (this.Spouse != null && this.Spouse.LocationArchitecture == this.LocationArchitecture)
                {
                    chance *= 2;
                }
                
                chance = (int)(chance * this.LocationArchitecture.MultipleOfRecovery);
            }

            if (this.InjureRate < 1 && GameObject.GetChance(chance))
            {
                //this.InjureRate += (GameObject.Random(30) + 1) / 1000.0f;
                this.InjureRate += (GameObject.Random(30) + 1) / 1000.0f * Session.Parameters.DayInTurn;
                if (this.InjureRate > 1)
                {
                    this.InjureRate = 1;
                    Session.MainGame.mainGameScreen.OnOfficerRecovered(this);
                }
            }
        }

        public void DayEvent()
        {
            this.CheckDeath();
            if (this.Alive)
            {
                this.RecoverFromInjury();
                this.LeaveFaction();
                this.NoFactionMove();
                this.LoyaltyChange();
                this.ProgressArrivingDays();
                this.huaiyunshijian();
                this.updateDayCounters();
                this.createRelations();
                this.ArchitectureFacilityEvent();

                DailyStatusEffectDecay();

                if (this.ProhibitedFactionID.Count > 0)
                {
                    List<int> toRemove = null;
                    foreach (var i in new List<int>(this.ProhibitedFactionID.Keys))
                    {
                        int left = this.ProhibitedFactionID[i] - Session.Parameters.DayInTurn;
                        this.ProhibitedFactionID[i] = left;
                        if (left <= 0)
                        {
                            toRemove ??= new List<int>();
                            toRemove.Add(i);
                        }
                    }
                    if (toRemove != null)
                    {
                        for (int idx = 0; idx < toRemove.Count; idx++)
                        {
                            this.ProhibitedFactionID.Remove(toRemove[idx]);
                        }
                    }
                }
            }

            if (this.Available)
            {
                DaySinceAvailable += Session.Parameters.DayInTurn;
            }

            CommandExperience += CommandExperienceIncrease;
            this.StrengthExperience += this.StrengthExperienceIncrease;
            this.IntelligenceExperience += this.IntelligenceExperienceIncrease;
            this.PoliticsExperience += this.PoliticsExperienceIncrease;
            this.GlamourExperience += this.GlamourExperienceIncrease;
            this.Reputation += this.ReputationDayIncrease;

            agricultureAbility = 0;
            commerceAbility = 0;
            technologyAbility = 0;
            moraleAbility = 0;
            dominationAbility = 0;
            enduranceAbility = 0;
            trainingAbility = 0;
            higherLevelLearnableTitle = null;
        }

        private void AutoLearnEvent()
        {
            if (this.Alive && this.BelongedFactionWithPrincess != null)
            {
                if (this.OutsideTask != OutsideTaskKind.技能)
                {
                    this.AutoLearnSkill();
                }
                if (this.OutsideTask != OutsideTaskKind.特技)
                {
                    this.AutoLearnStunt();
                }
            }
        }

        // 自然领悟按每月固定 50% 判定，不受每回合天数影响（配置 <=0 关闭，>=100 必成）
        private const int MonthlyAutoLearnSuccessRate = 50;

        private static bool CheckMonthlyAutoLearnChance(int configuredRate)
        {
            if (configuredRate <= 0) return false;
            if (configuredRate >= 100) return true;
            return GameObject.GetChance(MonthlyAutoLearnSuccessRate);
        }

        private void AutoLearnSkill()
        {
            List<string> learnedSkills = null;
            foreach (var skill in Session.Current.Scenario.GameCommonData.AllSkills.Values)
            {
                if (!HasSkill(skill.ID) && skill.CanLearn(this) && CheckMonthlyAutoLearnChance(Session.Parameters.AutoLearnSkillSuccessRate))
                {
                    if (AddSkill(skill))
                    {
                        Influence.ApplyInfluenceListToPerson(skill.Influences.Values, this, Applier.Skill, skill.ID);
                        learnedSkills ??= new List<string>();
                        learnedSkills.Add(skill.Name);
                    }
                }
            }
            if (learnedSkills != null)
            {
                Session.Current.Scenario.YearTable.addLearnedSkillEntry(Session.Current.Scenario.Date, this, learnedSkills);
            }
        }

        private void AutoLearnStunt()
        {
            List<string> learnedStunts = null;
            foreach (var stunt in Session.Current.Scenario.GameCommonData.AllStunts.Values)
            {
                if (!HasStunt(stunt.ID) && stunt.IsLearnable(this) && CheckMonthlyAutoLearnChance(Session.Parameters.AutoLearnStuntSuccessRate))
                {
                    AddStunt(stunt);
                    Influence.ApplyInfluenceListToPerson(stunt.Influences.Values, this, Applier.Stunt, stunt.ID);
                    learnedStunts ??= new List<string>();
                    learnedStunts.Add(stunt.Name);
                }
            }
            if (learnedStunts != null)
            {
                Session.Current.Scenario.YearTable.addLearnedStuntEntry(Session.Current.Scenario.Date, this, learnedStunts);
            }
        }

        /// <summary>
        /// 结婚对象
        /// </summary>
        /// <param name="sameLocation"></param>
        /// <returns></returns>
        public List<Person> MakeMarryable(bool sameLocation = true)
        {
            return MakeMarryableCore(sameLocation, null);
        }

        internal List<Person> MakeMarryableInFaction(List<Person> factionPersons)
        {
            return MakeMarryableCore(false, factionPersons);
        }

        private List<Person> MakeMarryableCore(bool sameLocation, List<Person> preloadedFactionPersons)
        {
            var result = new List<Person>();

            if (sameLocation && LocationArchitecture == null) return result;

            if (Spouse != null)
            {
                if ((!sameLocation || Spouse.LocationArchitecture == LocationArchitecture) && Spouse.Spouse == null)
                {
                    result.Add(Spouse);
                }
                return result;
            }

            List<Person> candidates;
            if (sameLocation)
            {
                candidates = LocationArchitecture.Persons;
            }
            else if (preloadedFactionPersons != null)
            {
                candidates = preloadedFactionPersons;
            }
            else if (BelongedFaction != null)
            {
                candidates = BelongedFaction.Persons;
            }
            else
            {
                return result;
            }
            
            // 理想类型差值上限
            int marrrigeIdealLimit = Session.Parameters.MakeMarrigeIdealLimit;
            foreach (var person in candidates)
            {
                if (person == this) continue;

                if (person.isLegalFeiZi(this) 
                    && isLegalFeiZi(person) 
                    && GetIdealOffset(person, this) <= marrrigeIdealLimit
                    && !person.Hates(this) 
                    && !Hates(person) 
                    && person.Spouse == null)
                {
                    result.Add(person);
                }

                if (person.Spouse == this)
                {
                    result.Add(person);
                }
            }

            return result;
        }

        /// <summary>
        /// 纳妾对象
        /// </summary>
        /// <param name="sameLocation"></param>
        /// <returns></returns>
        public List<Person> MakeMarryable2(bool sameLocation = true)
        {
            return MakeMarryable2Core(sameLocation, null, null);
        }

        private List<Person> MakeMarryable2Core(bool sameLocation, List<Person> preloadedFactionPersons, List<Captive> preloadedFactionCaptives)
        {
            var result = new List<Person>();

            if (sameLocation && LocationArchitecture == null) return result;

            int marrigeIdealLimit = Session.Parameters.MakeMarrigeIdealLimit;

            List<Person> candidates = null;
            List<Captive> captives = null;

            if (sameLocation)
            {
                candidates = LocationArchitecture.Persons;
                captives = LocationArchitecture.Captives;
            }
            else if (BelongedFaction != null)
            {
                candidates = preloadedFactionPersons ?? BelongedFaction.Persons;
                captives = preloadedFactionCaptives ?? BelongedFaction.Captives;
            }

            if (candidates != null)
            {
                foreach (var person in candidates)
                {
                    if (person.Sex 
                        && person.isLegalFeiZi(this) 
                        && isLegalFeiZi(person) 
                        && person.Spouse == null 
                        && GetIdealOffset(person, this) <= marrigeIdealLimit
                        && !person.Hates(this) 
                        && !Hates(person))
                    {
                        result.Add(person);
                    }
                }
            }

            if (captives != null)
            {
                foreach (var captive in captives)
                {
                    var person = captive.CaptivePerson;
                    if (person.Sex && person.isLegalFeiZi(this) && isLegalFeiZi(person))
                    {
                        result.Add(person);
                    }
                }
            }

            return result;
        }

        public string MakeMarryableList
        {
            get
            {
                var persons = MakeAnyMarryableInFaction()
                    .OrderByDescending(p => p.Merit)
                    .Take(5);

                return string.Join(" ", persons.Select(p => p.Name)) + (persons.Any() ? " " : "");
            }
        }

        public List<Person> MakeAnyMarryableInFaction()
        {
            var result = MakeMarryable(false);
            var list = MakeMarryable2(false);
            result.AddRange(list);

            return result;
        }

        internal List<Person> MakeAnyMarryableInFaction(List<Person> factionPersons, List<Captive> factionCaptives)
        {
            var result = MakeMarryableCore(false, factionPersons);
            var list = MakeMarryable2Core(false, factionPersons, factionCaptives);
            result.AddRange(list);

            return result;
        }

        public void Marry(Person p, Person maker)
        {
            if (!(this.Spouse == p || p.Spouse == this))
            {
                this.LocationArchitecture.DecreaseFund(Session.Parameters.MakeMarriageCost);
            }

            bool forced = p.IsCaptive;
            if (forced)
            {
                p.SetBelongedCaptive(null, PersonStatus.Normal);
                p.ChangeFaction(this.BelongedFaction);
                if (p.Sex)
                {
                    p.NvGuan = true;
                }

                p.AdjustRelation(maker, 0, Math.Max(0, -100 * (p.PersonalLoyalty - 1) * (p.PersonalLoyalty - 1)));
                maker.DecreaseKarma(1 + p.PersonalLoyalty + Math.Max(0, p.Karma / 5));

                foreach (var otherPerson in Session.Current.Scenario.AllPersons.Values)
                {
                    if (otherPerson == p || otherPerson == maker) continue;

                    if (otherPerson.IsVeryCloseTo(p))
                    {
                        otherPerson.AdjustRelation(maker, 0, -50 * otherPerson.PersonalLoyalty * otherPerson.PersonalLoyalty);
                    }

                    if (otherPerson.HasCloseStrainTo(p))
                    {
                        otherPerson.AdjustRelation(maker, 0, -50 * otherPerson.PersonalLoyalty * otherPerson.PersonalLoyalty);
                    }
                }
            }

            makeHateCausedByAffair(this, p, maker, false, forced);
            if (this.Spouse == null)
            {
                this.Spouse = p;
            }
            p.Spouse = this;

            this.AdjustRelation(p, 25f, -5);
            p.AdjustRelation(this, 25f, -5);

            this.marriageGranter = maker;

            Session.Current.Scenario.YearTable.addCreateSpouseEntry(Session.Current.Scenario.Date, this, p);
            Session.MainGame.mainGameScreen.MakeMarriage(this, p);
        }

        private void createRelations()
        {
            //if (this.LocationArchitecture != null && GameObject.Random(60) == 0)
            if (this.LocationArchitecture != null && GameObject.Random(60 / Session.Parameters.DayInTurn) == 0)
            {
                foreach (KeyValuePair<Person, int> i in this.relations)
                {
                    if (i.Value >= Session.Parameters.VeryCloseThreshold / 2 && i.Key.GetRelation(this) >= Session.Parameters.VeryCloseThreshold / 2 && i.Key.BelongedFactionWithPrincess == this.BelongedFactionWithPrincess
                         && !this.HasStrainTo(i.Key) && !this.IsVeryCloseTo(i.Key)
                        && (!((bool)Session.GlobalVariables.PersonNaturalDeath) || (Math.Abs(this.Age - i.Key.Age) <= 40 && this.Age <= (50 + (this.Sex ? 0 : 10)) && i.Key.Age <= (50 + (i.Key.Sex ? 0 : 10))
                            && this.Age >= 16 && i.Key.Age >= 16))
                            && this.LocationArchitecture == i.Key.LocationArchitecture)
                    {
                        if (this.Sex == i.Key.Sex)
                        {
                            bool legal = true;

                            foreach (var brother in i.Key.Brothers)
                            {
                                if (HasStrainTo(brother) || IsVeryCloseTo(brother))
                                {
                                    legal = false;
                                    break;
                                }
                            }

                            foreach (var brother in Brothers)
                            {
                                if (i.Key.HasStrainTo(brother) || i.Key.IsVeryCloseTo(brother))
                                {
                                    legal = false;
                                    break;
                                }
                            }

                            if (legal && this.Brothers.Count <= 2 && i.Key.Brothers.Count <= 2)
                            {
                                if (this.Brothers.Count == 0)
                                {
                                    this.Brothers.Add(this);
                                }
                                if (i.Key.Brothers.Count == 0)
                                {
                                    i.Key.Brothers.Add(i.Key);
                                }
                                this.Brothers.Add(i.Key);
                                i.Key.Brothers.Add(this);
                                if (this.Sex)
                                {
                                    Session.Current.Scenario.YearTable.addCreateSisterEntry(Session.Current.Scenario.Date, this, i.Key);
                                    eventManager.Publish(new CreateSisterEvent(this, i.Key));
                                }
                                else
                                {
                                    Session.Current.Scenario.YearTable.addCreateBrotherEntry(Session.Current.Scenario.Date, this, i.Key);
                                    eventManager.Publish(new CreateBrotherEvent(this, i.Key));
                                }
                            }
                        }
                        else
                        {
                            bool valid = false;
                            if (this.Spouse == null && i.Key.Spouse == null)
                            {
                                valid = true;
                            }
                            if (Session.Current.Scenario.GlobalVariables.AutoMultipleMarriage || i.Key.Status == PersonStatus.Princess)
                            {
                                if (!this.Sex && this.Spouse != null && i.Key.Spouse == null && !i.Key.Hates(this.Spouse) && !this.Spouse.Hates(i.Key))
                                {
                                    valid = true;
                                }
                            }
                            if (valid)
                            {
                                if (this.isLegalFeiZi(i.Key) && i.Key.isLegalFeiZi(this))
                                {
                                    if (this.Spouse == null && i.Key.Status != PersonStatus.Princess)
                                    {
                                        this.Spouse = i.Key;
                                    }
                                    if (i.Key.Spouse == null && this.Status != PersonStatus.Princess)
                                    {
                                        i.Key.Spouse = this;
                                    }

                                    if (Spouse != null && !Spouse.suoshurenwuList.Contains(i.Key))
                                    {
                                        Spouse.suoshurenwuList.Add(i.Key);
                                    }
                                    if (Spouse != null && !i.Key.suoshurenwuList.Contains(Spouse))
                                    {
                                        i.Key.suoshurenwuList.Add(Spouse);
                                    }

                                    Session.Current.Scenario.YearTable.addCreateSpouseEntry(Session.Current.Scenario.Date, this, i.Key);
                                    eventManager.Publish(new CreateSpouseEvent(this, i.Key));
                                }
                            }
                        }
                    }
                }
            }
        }

        private void huaiyunshijian()
        {
            if (this.huaiyuntianshu < -1)
            {
                //this.huaiyuntianshu++;
                this.huaiyuntianshu += Session.Parameters.DayInTurn;
            }
            else
            {
                if (this.huaiyun)
                {
                    //this.huaiyuntianshu++;
                    this.huaiyuntianshu += Session.Parameters.DayInTurn;
                    //if (this.huaiyuntianshu == 30)
                    if (GameObject.GetChance((this.huaiyuntianshu - 20) * 5) && !this.faxianhuaiyun)
                    {
                        ExtensionInterface.call("FoundPregnant", new Object[] { Session.Current.Scenario, this });
                        this.faxianhuaiyun = true;
                        if (this.BelongedFaction != null && this == this.BelongedFaction.Leader)  //女君主自己怀孕
                        {
                            Session.MainGame.mainGameScreen.selfFoundPregnant(this);
                        }
                        else
                        {
                            if (this.Status == PersonStatus.Princess && (this.BelongedFactionWithPrincess != null && !this.Hates(this.BelongedFactionWithPrincess.Leader)))
                            {
                                Session.MainGame.mainGameScreen.faxianhuaiyun(this);
                            }
                            else
                            {
                                Person reporter;
                                if (this.BelongedArchitecture != null)
                                {
                                    reporter = this.BelongedArchitecture.Advisor;
                                    if (reporter != null && (reporter != this || (reporter == this && reporter.Spouse == reporter.BelongedFaction.Leader)))
                                    {
                                        Session.MainGame.mainGameScreen.coupleFoundPregnant(this, reporter);
                                    }
                                }

                            }
                        }

                        var person = Session.Current.Scenario.AllPersons.GetValueOrDefault(suoshurenwu);

                        if (Status != PersonStatus.Princess || !WillHateIfChongxing)
                        {
                            AdjustRelation(person, 2f, -10);
                            person.AdjustRelation(this, 2f, -10);

                            if (LocationArchitecture == person.LocationArchitecture)
                            {
                                AdjustRelation(person, 4f, 0);
                                person.AdjustRelation(this, 4f, 0);
                            }
                        }
                    }
                    else if (GameObject.GetChance((this.huaiyuntianshu - 290) * 5))
                    {
                        Person haizifuqin = new Person();
                        Person haizi = new Person();
                        this.huaiyun = false;
                        this.faxianhuaiyun = false;
                        this.huaiyuntianshu = -GameObject.Random(20) - 50;

                        if (this.suoshurenwu == -1)
                        {
                            if (this.BelongedFaction != null)
                            {
                                this.suoshurenwu = this.BelongedFaction.LeaderID;
                            }
                            else
                            {
                                return;
                            }
                        }
                        haizifuqin = Session.Current.Scenario.AllPersons.GetValueOrDefault(suoshurenwu);

                        if (haizifuqin != null)
                        {
                            int count = 0;
                            do
                            {
                                var origChildren = haizifuqin.meichushengdehaiziliebiao();
                                if (origChildren.Count > 0 && Session.GlobalVariables.BornHistoricalChildren)
                                {
                                    haizi = origChildren[0];

                                    int ageDeath = haizi.YearDead - haizi.YearBorn;
                                    haizi.YearBorn = Session.Current.Scenario.Date.Year;
                                    haizi.YearAvailable = haizi.YearBorn + Session.GlobalVariables.ChildrenAvailableAge;
                                    haizi.YearDead = haizi.YearBorn + ageDeath;

                                    haizi.Father = Sex ? haizifuqin : this;
                                    haizi.Mother= Sex ? this : haizifuqin;

                                    haizi.muqinyingxiangnengli(this);
                                }
                                else
                                {
                                    haizi = Person.createChildren(Session.Current.Scenario.AllPersons.GetValueOrDefault(suoshurenwu), this);
                                }

                                if (haizi.BaseCommand < 1) haizi.BaseCommand = 1;
                                if (haizi.BaseStrength < 1) haizi.BaseStrength = 1;
                                if (haizi.BaseIntelligence < 1) haizi.BaseIntelligence = 1;
                                if (haizi.BasePolitics < 1) haizi.BasePolitics = 1;
                                if (haizi.BaseGlamour < 1) haizi.BaseGlamour = 1;

                                Session.Current.Scenario.YearTable.addChildrenBornEntry(Session.Current.Scenario.Date, haizifuqin, this, haizi);

                                haizifuqin.TextResultString = haizi.Name;
                                //haizi.AvailableLocation = this.BelongedTroop != null ? this.BelongedTroop.StartingArchitecture.ID : this.BelongedArchitecture.ID;
                                if (this.BelongedFaction != null)
                                {
                                    haizi.AvailableLocation = this.BelongedFaction.Capital.ID;

                                }
                                else if (this.BelongedTroop != null)
                                {
                                    haizi.AvailableLocation = this.BelongedTroop.StartingArchitecture.ID;
                                }
                                else if (this.BelongedArchitecture != null)
                                {
                                    haizi.AvailableLocation = this.BelongedArchitecture.ID;
                                }

                                Session.MainGame.mainGameScreen.xiaohaichusheng(haizi.Father, haizi.Mother, haizi);

                                // 列表是首次访问时才统计的，还没统计过就不用加，否则之后统计时会重复，读档后直接加还会空引用
                                haizifuqin.childrenList?.Add(haizi);

                                childrenList?.Add(haizi);

                                if (!((bool)Session.GlobalVariables.PersonNaturalDeath) || Session.GlobalVariables.ChildrenAvailableAge <= 0)
                                {
                                    Session.Current.Scenario.haizichusheng(haizi, haizifuqin, this, origChildren.Count > 0);
                                }

                                if (this.Status != PersonStatus.Princess || !this.WillHateIfChongxing)
                                {
                                    this.AdjustRelation(haizifuqin, 6f, -5);
                                    haizifuqin.AdjustRelation(this, 6f, -5);

                                    if (this.LocationArchitecture == haizifuqin.LocationArchitecture)
                                    {
                                        this.AdjustRelation(haizifuqin, 6f, 0);
                                        haizifuqin.AdjustRelation(this, 6f, 0);
                                    }
                                }

                                if (this.Father != null)
                                {
                                    this.Father.IncreaseReputation(haizi.Sex ? 150 : 200);
                                }
                                if (this.Mother != null)
                                {
                                    this.Mother.IncreaseReputation(haizi.Sex ? 200 : 300);
                                }

                                count++;
                            } while ((GameObject.GetChance(haizifuqin.multipleChildrenRate) || GameObject.GetChance(this.multipleChildrenRate) || GameObject.GetChance(1)) && count <= haizifuqin.maxChildren + this.maxChildren);

                            haizifuqin.suoshurenwu = -1;
                        }

                        this.suoshurenwu = -1;

                    }
                }
                else if (this.Spouse != null && !this.huaiyun && !this.Spouse.huaiyun && Session.GlobalVariables.getChildrenRate > 0 &&
                    this.SameLocationAs(this.Spouse) && 
                    (this.Status == PersonStatus.Normal || this.OutsideTask == OutsideTaskKind.宠幸) && 
                    (this.Spouse.Status == PersonStatus.Normal || this.Spouse.OutsideTask == OutsideTaskKind.宠幸) &&
                    this.isLegalFeiZiExcludeAge(this.Spouse) && this.Spouse.isLegalFeiZiExcludeAge(this) &&
                    this.NumberOfChildren < Session.GlobalVariables.OfficerChildrenLimit &&
                    this.Spouse.NumberOfChildren < Session.GlobalVariables.OfficerChildrenLimit)
                {
                    float relationFactor = this.PregnancyRate(this.Spouse);
                    if (this.Status == PersonStatus.Princess || this.Spouse.Status == PersonStatus.Princess)
                    {
                        relationFactor *= 4;
                    }
                    else if (!this.NvGuan && !this.Spouse.NvGuan)
                    {
                        relationFactor /= 2f;
                    }

                    if (relationFactor > 0 && GameObject.Random((int)
                        (30000.0f / Session.GlobalVariables.getChildrenRate * 20 / Session.Parameters.DayInTurn / relationFactor / (Session.Current.Scenario.IsPlayer(this.BelongedFaction) ? 1 : Session.Parameters.AIExtraPerson))) == 0)
                    {
                        this.suoshurenwu = this.Spouse.ID;
                        this.Spouse.suoshurenwu = this.ID;
                        if (this.Sex)
                        {
                            this.huaiyun = true;
                            this.huaiyuntianshu = 0;
                        }
                        else
                        {
                            this.Spouse.huaiyun = true;
                            this.Spouse.huaiyuntianshu = 0;
                        }
                    }
                } 
                else if (this.Status == PersonStatus.Princess && this.BelongedFactionWithPrincess != null && 
                    this.BelongedFactionWithPrincess.Leader.LocationArchitecture == this.BelongedArchitecture
                    && !this.huaiyun && !this.BelongedFactionWithPrincess.Leader.huaiyun && Session.GlobalVariables.getChildrenRate > 0 &&
                    this.isLegalFeiZiExcludeAge(this.BelongedFactionWithPrincess.Leader) && this.BelongedFactionWithPrincess.Leader.isLegalFeiZiExcludeAge(this) &&
                    this.NumberOfChildren < Session.GlobalVariables.OfficerChildrenLimit &&
                    this.BelongedFactionWithPrincess.Leader.NumberOfChildren < Session.GlobalVariables.OfficerChildrenLimit)
                {
                    if (suoshurenwuList.Contains(BelongedFactionWithPrincess.Leader) && BelongedFactionWithPrincess.Leader.suoshurenwuList.Contains(this))
                    {
                        float relationFactor = this.PregnancyRate(this.BelongedFactionWithPrincess.Leader) * 4;

                        if (relationFactor > 0 && GameObject.Random((int)
                            (30000.0f / Session.GlobalVariables.getChildrenRate * 20 / Session.Parameters.DayInTurn / relationFactor / (Session.Current.Scenario.IsPlayer(this.BelongedFaction) ? 1 : Session.Parameters.AIExtraPerson))) == 0)
                        {
                            this.suoshurenwu = this.BelongedFactionWithPrincess.Leader.ID;
                            this.BelongedFactionWithPrincess.Leader.suoshurenwu = this.ID;
                            if (this.Sex)
                            {
                                this.huaiyun = true;
                                this.huaiyuntianshu = 0;
                            }
                            else
                            {
                                this.BelongedFactionWithPrincess.Leader.huaiyun = true;
                                this.BelongedFactionWithPrincess.Leader.huaiyuntianshu = 0;
                            }
                        }
                    }
                }
            }
        }

        public float PregnancyRate(Person q)
        {
            float extraRate = 1;
            extraRate *= 1 + this.pregnantChance / 100.0f + q.pregnantChance / 100.0f;

            if (this.Closes(q))
            {
                extraRate += 0.1f;
            }
            if (q.Closes(this))
            {
                extraRate += 0.1f;
            }
            if (q.Ideal == this.Ideal)
            {
                extraRate += 0.2f;
            }
            if (this.Spouse == q || q.Spouse == this)
            {
                extraRate += 1.6f;
            }
            extraRate += Math.Max(Session.Parameters.HateThreshold, q.GetRelation(this)) * 0.0001f * Math.Max(1, 
                (float) Session.Parameters.MaxRelation / (Session.Parameters.MaxRelation + Session.Parameters.VeryCloseThreshold - Math.Max(0, q.GetRelation(this))));
            extraRate += Math.Max(Session.Parameters.HateThreshold, this.GetRelation(q)) * 0.0001f * Math.Max(1, 
                (float) Session.Parameters.MaxRelation / (Session.Parameters.MaxRelation + Session.Parameters.VeryCloseThreshold - Math.Max(0, this.GetRelation(q))));

            if (this.Age > 40 && this.Sex)
            {
                extraRate *= 1 - (this.Age - 40) / 10.0f;
            }
            else if (!this.Sex && this.Age > 55)
            {
                extraRate *= 1.0f / ((this.Age - 55) / 10f + 1);
            }
            if (q.Age > 40 && q.Sex)
            {
                extraRate *= 1 - (q.Age - 40) / 10.0f;
            }
            else if (!q.Sex && q.Age > 55)
            {
                extraRate *= 1.0f / ((q.Age - 55) / 10f + 1);
            }
            if (this.Age < 16)
            {
                extraRate *= 0.25f * (this.Age - 12);
            }
            if (q.Age < 16)
            {
                extraRate *= 0.25f * (q.Age - 12);
            }

            extraRate *= Person.CreatePersonFactor;

            return extraRate;
        }

        public int Uncruelty
        {
            get
            {
                return Enum.GetNames(typeof(PersonAmbition)).Length - (int)this.Ambition + (int)this.PersonalLoyalty + 1;
            }
        }
        /*
        public int NumberOfChildren
        {
            get
            {
                int cnt = 0;
                foreach (Person p in Session.Current.Scenario.Persons)
                {
                    if ((p.Father == this || p.Mother == this) && (((p.Available || p.YearBorn <= Session.Current.Scenario.Date.Year) && p.Alive) || (p.Available && !p.Alive)))
                    {
                        cnt++;
                    }
                }
                return cnt;
            }
        }
        */

        private List<Person> childrenList = null;

        public List<Person> ChildrenList
        {
            get
            {
                if (childrenList == null)
                {
                    var year = Session.Current.Scenario.Date.Year;
                    childrenList = new();

                    foreach (var person in Session.Current.Scenario.AllPersons.Values)
                    {
                        if ((person.Father == this || person.Mother == this) 
                            && person.Age >= 0 
                            && (person.Available || (person.YearBorn <= year && person.Alive)))
                        {
                            childrenList.Add(person);
                        }
                    }
                }

                return childrenList;
            }
        }

        [DataMember]
        public int NumberOfChildren => ChildrenList.Count;

        public int NumberOfMaleChildren
        {
            get
            {
                int cnt = 0;
                foreach (Person p in this.ChildrenList)
                { 
                    if (!p.Sex)
                    {
                        cnt++;
                    }
                }
                return cnt;
            }
        }

        public void DoJailBreak()
        {
            OutsideTask = OutsideTaskKind.无;

            if (BelongedFaction == null) return;
            
            var architecture = Session.Current.Scenario.GetArchitectureByPosition(OutsideDestination.Value);
            if (architecture == null || architecture.BelongedFaction == null) return;

            bool success = false;
            bool attempted = false;
            var candidates = new List<Captive>();

            foreach (Captive captive in architecture.Captives)
            {
                if (captive.CaptiveFaction == BelongedFaction)
                {
                    attempted = true;
                    candidates.Add(captive);
                }
            }

            if (candidates.Count > 0)
            {
                Captive c = (Captive)architecture.Captives[GameObject.Random(architecture.Captives.Count)];

                int architectureRate = (architecture.Domination * 10 + architecture.Morale) * 2;
                int captiveRate = JailBreakAbility + c.CaptivePerson.CaptiveAbility;

                if (InevitableSuccessOfJailBreak || GameObject.Random(architectureRate) + 300 <= GameObject.Random(captiveRate))
                {
                    if (!GameObject.GetChance(architecture.noEscapeChance) || GameObject.GetChance(c.CaptivePerson.captiveEscapeChance))
                    {
                        c.CaptivePerson.AdjustRelation(this, 6f, 0);
                        c.CaptivePerson.AdjustRelation(BelongedFaction.Leader, 2f, 0);
                        architecture.BelongedFaction.Leader.AdjustRelation(this, -4f, -2);
                        architecture.BelongedFaction.Leader.AdjustRelation(this.BelongedFaction.Leader, -2f, -1);

                        success = true;
                        this.AddStrengthExperience(10);
                        this.AddIntelligenceExperience(10);
                        this.AddTacticsExperience(60);
                        this.IncreaseReputation(20);
                        this.IncreaseOfficerMerit(20);
                        this.BelongedFaction.IncreaseReputation(10 * this.MultipleOfTacticsReputation);
                        this.BelongedFaction.IncreaseTechniquePoint((10 * this.MultipleOfTacticsTechniquePoint) * 100);
                        ExtensionInterface.call("DoJailBreakSuccess", new Object[] { Session.Current.Scenario, this, c });
                        
                        eventManager.Publish(new JailBreakSuccessedEvent(this, c));
                        c.CaptiveEscapeNoHint();
                    }
                }
            }


            if (!success)
            {
                eventManager.Publish(new JailBreakFailedEvent(this, architecture));
            }
            if (attempted && architecture.BelongedFaction != BelongedFaction)
            {
                CheckCapturedByArchitecture(architecture);
            }
        }

        public void DoAssassinate()
        {
            this.OutsideTask = OutsideTaskKind.无;
            if (this.ConvincingPerson != null && this.ConvincingPerson.BelongedArchitecture != null)
            {
                if (this.ConvincingPerson.BelongedFaction == this.BelongedFaction) return;

                Architecture architectureByPosition = Session.Current.Scenario.GetArchitectureByPosition(this.OutsideDestination.Value);
                if (architectureByPosition != null && (this.ConvincingPerson.Status == PersonStatus.Normal || this.ConvincingPerson.Status == PersonStatus.NoFaction))
                {
                    float diff;
                    if (this.ConvincingPerson.Status == PersonStatus.Normal)
                    {
                        diff = GameObject.Random(this.AssassinateAbility) - GameObject.Random(architectureByPosition.DefendAssassinateAbility) * 1.5f;
                    }
                    else
                    {
                        diff = GameObject.Random(this.AssassinateAbility) - GameObject.Random(this.ConvincingPerson.AssassinateAbility) * 1.5f;
                    }
                    if (diff > 0)
                    {
                        this.ConvincingPerson.InjureRate -= diff / 1000.0f;
                        if (this.ConvincingPerson.InjureRate < 0.05 && Session.GlobalVariables.OfficerDieInBattleRate > 0 && !this.ConvincingPerson.ImmunityOfDieInBattle)
                        {
                            architectureByPosition.BelongedFaction?.Leader.AdjustRelation(this, -60f, -20);
                            architectureByPosition.BelongedFaction?.Leader.AdjustRelation(this.BelongedFaction.Leader, -15f, -5);

                            this.AddStrengthExperience(30);
                            this.AddIntelligenceExperience(30);
                            this.AddTacticsExperience(180);
                            this.BelongedFaction.IncreaseTechniquePoint(30 * this.MultipleOfTacticsTechniquePoint * 100);

                            this.ConvincingPerson.illegallyKilled(this.BelongedFaction, this, this.ConvincingPerson.BelongedCaptive?.CaptiveFaction);

                            Session.MainGame.mainGameScreen.PersonAssassinateSuccessKilled(this, this.ConvincingPerson, architectureByPosition);

                            ExtensionInterface.call("Assassinated", new Object[] { Session.Current.Scenario, this, this.ConvincingPerson });

                            Session.Current.Scenario.YearTable.addAssassinateEntry(Session.Current.Scenario.Date, this, this.ConvincingPerson);
                            // 刺杀已有专门的记录文本，不传 killer 且不再重复追加通用辞世条目
                            this.ConvincingPerson.DeadReason = PersonDeadReason.被杀死;
                            this.ConvincingPerson.ToDeath(null, this.ConvincingPerson.BelongedFaction, recordGenericDeath: false);
                        }
                        else if (this.ConvincingPerson.InjureRate < 0.009 * this.Strength && 
                            GameObject.GetChance(this.Strength + this.Intelligence - this.ConvincingPerson.Strength - this.ConvincingPerson.Intelligence) && 
                            (architectureByPosition.BelongedFaction == null || GameObject.GetChance(100 - (architectureByPosition.Morale / 10))) &&
                            !this.ConvincingPerson.ImmunityOfCaptive)
                        {
                            if (architectureByPosition.BelongedFaction != this.BelongedFaction && architectureByPosition.BelongedFaction != null)
                            {
                                architectureByPosition.BelongedFaction.Leader.AdjustRelation(this, -45f, -15);
                                architectureByPosition.BelongedFaction.Leader.AdjustRelation(this.BelongedFaction.Leader, -8f, -4);
                            }

                            this.AddStrengthExperience(30);
                            this.AddIntelligenceExperience(30);
                            this.AddTacticsExperience(180);
                            this.BelongedFaction.IncreaseTechniquePoint(30 * this.MultipleOfTacticsTechniquePoint * 100);

                            Captive captive = Captive.Create(this.ConvincingPerson, this.BelongedFaction);
                            this.ConvincingPerson.Status = PersonStatus.Captive;
                            foreach (var treasure in ConvincingPerson.Treasures.ToList())
                            {
                                this.ConvincingPerson.LoseTreasure(treasure);
                                this.BelongedFaction.Leader.ReceiveTreasure(treasure);
                            }
                            this.ConvincingPerson.LocationArchitecture = this.LocationArchitecture;

                            Session.MainGame.mainGameScreen.PersonAssassinateSuccessCaptured(this, this.ConvincingPerson, architectureByPosition);
                        }
                        else
                        {
                            this.ConvincingPerson.AdjustRelation(this, -diff / 3.0f, -10);
                            if (this.ConvincingPerson.BelongedFaction != null)
                            {
                                this.ConvincingPerson.BelongedFaction.Leader.AdjustRelation(this, -15f, -5);
                                this.ConvincingPerson.BelongedFaction.Leader.AdjustRelation(this.BelongedFaction.Leader, -6f, -2);
                            }

                            this.AddStrengthExperience(10);
                            this.AddIntelligenceExperience(10);
                            this.AddTacticsExperience(60);
                            this.BelongedFaction.IncreaseTechniquePoint(10 * this.MultipleOfTacticsTechniquePoint * 100);

                            this.LoseReputationBy(0.005f * this.ConvincingPerson.PersonalLoyalty);
                            this.DecreaseKarma(Math.Max(1, this.ConvincingPerson.Karma / 5));

                            Session.MainGame.mainGameScreen.PersonAssassinateSuccess(this, this.ConvincingPerson, architectureByPosition);
                        }
                    }
                    else
                    {
                        if (diff < -200)
                        {
                            this.InjureRate -= (-diff - 200) / 1000.0f;
                            if (this.InjureRate < 0.05 && Session.GlobalVariables.OfficerDieInBattleRate > 0)
                            {
                                architectureByPosition.BelongedFaction?.Leader.AdjustRelation(this.BelongedFaction.Leader, -15f, -5);

                                ExtensionInterface.call("Assassinated", new Object[] { Session.Current.Scenario, this, this.ConvincingPerson });

                                Session.Current.Scenario.YearTable.addReverseAssassinateEntry(Session.Current.Scenario.Date, this, this.ConvincingPerson);
                                this.DeadReason = PersonDeadReason.被杀死;
                                this.ToDeath(null, this.BelongedFaction, recordGenericDeath: false);

                                Session.MainGame.mainGameScreen.PersonAssassinateFailedKilled(this, this.ConvincingPerson, architectureByPosition);
                            }
                        }

                        this.LoseReputationBy(0.005f * this.ConvincingPerson.PersonalLoyalty);
                        this.DecreaseKarma(Math.Max(1, this.ConvincingPerson.Karma / 5));

                        if (this.Alive)
                        {
                            Session.MainGame.mainGameScreen.PersonAssassinateFailed(this, this.ConvincingPerson, architectureByPosition);
                        }
                    }

                    if (!CheckCapturedByArchitecture(architectureByPosition))
                    {
                        if (!CheckCapturedByArchitecture(architectureByPosition))
                        {
                            CheckCapturedByArchitecture(architectureByPosition);
                        }
                    }
                }
            }
        }

        public Person VeryClosePersonInArchitecture
        {
            get
            {
                int maxRel = int.MinValue;
                Person closest = null;
                if (this.BelongedArchitecture != null)
                {
                    foreach (Person p in this.BelongedArchitecture.Persons)
                    {
                        if (this.IsVeryCloseTo(p))
                        {
                            if (this.GetRelation(p) > maxRel)
                            {
                                maxRel = this.GetRelation(p);
                                closest = p;
                            }
                        }
                    }

                    foreach (var person in BelongedArchitecture.GetMovingPersons())
                    {
                        if (IsVeryCloseTo(person))
                        {
                            int relation = GetRelation(person);
                            if (relation > maxRel)
                            {
                                maxRel = relation;
                                closest = person;
                            }
                        }
                    }
                }
                return closest;
            }
        }

        public List<Person> VeryClosePersons
        {
            get
            {
                var result = new List<Person>();

                if (Spouse != null)
                {
                    result.Add(Spouse);
                }
                foreach (Person p in Brothers)
                {
                    result.Add(p);
                }
                return result;
            }
        }

        public bool IsFactionLeader => Session.Current.Scenario.Factions.Values.Any(f => !f.Destroyed && f.LeaderID == ID);

        public bool CanConvince(Person target)
        {
            bool ConvinceSuccess;
            Architecture architectureByPosition = target.BelongedArchitecture;
            if (target.IsCaptive)
            {
                architectureByPosition = target.BelongedCaptive.LocationArchitecture;
            }

            if (architectureByPosition == null) return false;

            if (target.IsFactionLeader) return false;

            int idealOffset = Person.GetIdealOffset(target, this.BelongedFaction.Leader) - this.ConvinceIdealSkip;

            ConvinceSuccess =
                    (
             ((target.IsCaptive && architectureByPosition.IsCaptiveInArchitecture(target.BelongedCaptive))
             || (target.LocationArchitecture == architectureByPosition))
             && (
             (
                 ((target.BelongedFaction == null) || (this.BelongedFaction != target.BelongedFaction))

             )
             && (target.BelongedFaction == null || (target != target.BelongedFaction.Leader) && (target.Loyalty < 100))))
             && (!target.Hates(this.BelongedFaction.Leader))
             && (!Session.GlobalVariables.IdealTendencyValid || (idealOffset <= target.IdealTendency.Offset + (double)this.BelongedFaction.Reputation / Session.Current.Scenario.Parameters.MaxReputationForRecruit * 75))
             && (this.ConvinceAbility - (target.Loyalty * 4) - ((int)target.PersonalLoyalty * 25) + Person.GetIdealAttraction(target, this) * 8 + Person.GetIdealAttraction(this.BelongedFaction.Leader, target) * 8 > 0);

            if (target.BelongedFaction != null)
            {
                int thr = (4 - target.PersonalLoyalty) * 25;
                if (!target.IsCaptive)
                {
                    thr -= 10;
                }
                ConvinceSuccess &= target.Loyalty < thr;
            }

            ConvinceSuccess |= !Session.Current.Scenario.IsPlayer(this.BelongedFaction) && Session.Current.Scenario.IsPlayer(target.BelongedFaction) &&
                Session.GlobalVariables.AIAutoTakePlayerCaptives && target.IsCaptive &&
                (!Session.GlobalVariables.AIAutoTakePlayerCaptiveOnlyUnfull || target.Loyalty < 100);
            
            ConvinceSuccess = ConvinceSuccess && (!this.BelongedFaction.IsAlien || (int)target.PersonalLoyalty < 2 || target.HasStrainTo(this.BelongedFaction.Leader));  //异族只能说服义理为2以下的武将。

            // prohibitedFactionID overrides all.
            if (target.ProhibitedFactionID.ContainsKey(this.BelongedFaction.ID))
            {
                ConvinceSuccess = false;
            }

            //这样配偶和义兄可以无视一切条件强登被登用武将 (当是君主的配偶或者义兄弟)
            ConvinceSuccess |= target.IsVeryCloseTo(this);

            ConvinceSuccess |= target.IsCloseTo(this) && target.BelongedFaction == null;
            
            return ConvinceSuccess;
        }

        public int CanConvinceChance(Person target)
        {
            if (!CanConvince(target)) return 0;
            Person closest = target.VeryClosePersonInArchitecture;

            return (int)
                (this.ConvinceAbility - (target.Loyalty * 4) - ((int)target.PersonalLoyalty * 25) +
                Person.GetIdealAttraction(this, target) * 8 + Person.GetIdealAttraction(this.BelongedFaction.Leader, target) * 8) / 3 
                + (target.GetRelation(closest) / 5)
                + 1;
        }


        public void DoConvince()
        {
            this.OutsideTask = OutsideTaskKind.无;
            if (this.ConvincingPerson != null && this.BelongedFaction != null)
            {
                Architecture architectureByPosition = Session.Current.Scenario.GetArchitectureByPosition(this.OutsideDestination.Value);
                if ((architectureByPosition != null) && (
                    (this.ConvincingPerson.IsCaptive || this.ConvincingPerson.Status == PersonStatus.NoFaction || (architectureByPosition.BelongedFaction != this.BelongedFaction))))
                {
                    bool ConvinceSuccess = this.CanConvince(this.ConvincingPerson);

                    if (ConvinceSuccess)
                    {
                        ConvinceSuccess = GameObject.GetChance(this.CanConvinceChance(this.ConvincingPerson));
                    }

                    if (ConvinceSuccess)
                    {
                        this.ConvincePersonSuccess(this.ConvincingPerson);
                    }
                    else
                    {
                        if (this.ConvincingPerson.BelongedFaction != null && this.ConvincingPerson.TempLoyaltyChange < 10) {
                            this.ConvincingPerson.TempLoyaltyChange += GameObject.Random(1, 2);
                        }
                        ExtensionInterface.call("DoConvinceFail", new Object[] { Session.Current.Scenario, this });

                        eventManager.Publish(new ConvinceFailedEvent(this, ConvincingPerson));
                    }

                    if (architectureByPosition.BelongedFaction != this.BelongedFaction)
                    {
                        CheckCapturedByArchitecture(architectureByPosition);
                    }
                }
            }
        }

        public void ConvincePersonSuccess(Person person)
        {
            //盗贼不能说服武将
            if (BelongedFaction == null || person.IsFactionLeader) return;

            GameObjects.Faction belongedFaction = null;
            if (person.BelongedFaction != null && this.BelongedFaction != null)
            {
                if (person.ProhibitedFactionID.ContainsKey(person.BelongedFaction.ID))
                {
                    person.ProhibitedFactionID.Remove(person.BelongedFaction.ID);
                }
                person.ProhibitedFactionID.Add(person.BelongedFaction.ID, 90);

                foreach (Person p in person.BelongedFaction.Persons)
                {
                    if (p == person.BelongedFaction.Leader)
                    {
                        p.AdjustRelation(person, -30f - p.PersonalLoyalty * 3f, -8);
                        person.AdjustRelation(p, -6f, -2);
                        p.AdjustRelation(this, -15f, -4);
                        p.AdjustRelation(this.BelongedFaction.Leader, -4f, -1);
                    }
                    else
                    {
                        p.AdjustRelation(person, -12f - p.PersonalLoyalty, -4);
                    }
                }

                belongedFaction = person.BelongedFaction;
                Session.Current.Scenario.ChangeDiplomaticRelation(this.BelongedFaction.ID, person.BelongedFaction.ID, -10);
                if (person.BelongedFaction.Leader.HasStrainTo(person))
                {
                    Session.Current.Scenario.ChangeDiplomaticRelation(this.BelongedFaction.ID, person.BelongedFaction.ID, -10);
                }
                if (person.BelongedFaction.Leader.HasCloseStrainTo(person))
                {
                    Session.Current.Scenario.ChangeDiplomaticRelation(this.BelongedFaction.ID, person.BelongedFaction.ID, -10);
                }
                person.RebelCount++;
                person.Reputation = (int)(person.Reputation * 0.9);
                person.DecreaseKarma(3);
                if (GameObject.GetChance(5))
                {
                    this.DecreaseKarma(1);
                }
            }
            if (this.BelongedFaction != null)
            {
                if (person.BelongedFaction != null)
                {
                    Session.Current.Scenario.YearTable.addChangeFactionEntry(Session.Current.Scenario.Date, person, this, belongedFaction, this.BelongedFaction);
                }
                else
                {
                    Session.Current.Scenario.YearTable.addJoinFactionEntry(Session.Current.Scenario.Date, person, this, this.BelongedFaction);
                }
            }

            person.OfficerMerit = (int)(person.OfficerMerit * 0.2);

            Architecture from = null;
            if (person.IsCaptive)
            {
                from = person.BelongedCaptive.LocationArchitecture;
                person.SetBelongedCaptive(null, PersonStatus.Normal);
            }
            else if (person.LocationTroop != null)
            {
                from = person.LocationTroop.StartingArchitecture;
            }
            else
            {
                from = person.LocationArchitecture;
            }

            person.ChangeFaction(this.BelongedFaction);

            if (person.LocationTroop != null)  //单挑中说服敌人
            {
                this.ConvincePersonInTroop(person);
            }
            else if (from == null)
            {
                person.MoveToArchitecture(this.TargetArchitecture, null, false, true, null);
            }
            else
            {
                person.MoveToArchitecture(this.TargetArchitecture, from.ArchitectureArea.Area[0], false, true, null);

            }
            if (person.LocationTroop == null)  //随部队归降的仍在部队里，BelongedFaction取自部队
            {
                person.Status = PersonStatus.Moving;
            }
            /*if (!(flag || (person.LocationArchitecture == null)))
            {
                person.LocationArchitecture.RemovePerson(person);
            }*/
            this.AddGlamourExperience(40);
            this.IncreaseReputation(40);
            this.IncreaseOfficerMerit(40);
            this.BelongedFaction.IncreaseReputation(20 * this.MultipleOfTacticsReputation);
            this.BelongedFaction.IncreaseTechniquePoint((20 * this.MultipleOfTacticsTechniquePoint) * 100);

            ExtensionInterface.call("DoConvinceSuccess", new Object[] { Session.Current.Scenario, this });
            
            eventManager.Publish(new ConvinceSuccessedEvent(this, person, belongedFaction));
        }

        /// <summary>
        /// 部队不止一人时，被说服者离队前往说服者部队的出发城池，部队另选领队；只有一人时整支部队归降，目标跟随说服者部队
        /// </summary>
        private void ConvincePersonInTroop(Person person)
        {
            Troop locationTroop = person.LocationTroop;
            Architecture destination = this.ConvinceDestination();

            if (locationTroop.PersonCount >= 2)
            {
                if (!locationTroop.Destroyed)
                {
                    locationTroop.Persons.Remove(person);
                    person.LocationTroop = null;
                    locationTroop.RefreshAfterLosePerson();
                    person.MoveToArchitecture(destination, locationTroop.Position);

                }
                else
                {
                    person.LocationTroop = null;
                    person.MoveToArchitecture(destination, null);

                }
            }
            else
            {
                if (!locationTroop.Destroyed)
                {
                    locationTroop.DefectTo(this.BelongedFaction, destination, this.LocationTroop);
                }
            }
        }

        /// <summary>
        /// 说服者部队的出发城池；不在部队里或出发城池已失守时取都城
        /// </summary>
        private Architecture ConvinceDestination()
        {
            Architecture starting = this.LocationTroop?.StartingArchitecture;
            return starting != null && starting.BelongedFaction == this.BelongedFaction ? starting : this.BelongedFaction.Capital;
        }

        public void DoDestroy()
        {
            OutsideTask = OutsideTaskKind.无;
            Architecture architecture = Session.Current.Scenario.GetArchitectureByPosition(OutsideDestination.Value);
            if (architecture != null)
            {
                if (architecture.BelongedFaction != null && architecture.BelongedFaction != BelongedFaction)
                {
                    architecture.BelongedFaction.Leader.AdjustRelation(this, -6f, -2);
                    architecture.BelongedFaction.Leader.AdjustRelation(BelongedFaction.Leader, -3f, -1);
                    if (architecture.Endurance > 0 && (InevitableSuccessOfDestroy || GameObject.Random(architecture.Domination * 8) < GameObject.Random(DestroyAbility)))
                    {
                        int randomValue = StaticMethods.GetRandomValue(DestroyAbility, 12);
                        randomValue = architecture.DecreaseEndurance(randomValue);
                        int increment = randomValue / 4;
                        this.AddTacticsExperience(increment * 6);
                        this.AddIntelligenceExperience(increment);
                        this.AddStrengthExperience(increment / 2);
                        this.AddCommandExperience(increment / 2);
                        if (GameObject.GetChance(10))
                        {
                            DecreaseKarma(1);
                        }

                        BelongedFaction.IncreaseTechniquePoint((increment * MultipleOfTacticsTechniquePoint) * 100);
                        if (architecture.BelongedFaction != null)
                        {
                            Session.Current.Scenario.ChangeDiplomaticRelation(this.BelongedFaction.ID, architecture.BelongedFaction.ID, -5);
                        }
                        
                        eventManager.Publish(new DestroySuccessedEvent(this, architecture, randomValue));
                        architecture.DecrementNumberList.AddNumber(randomValue, CombatNumberKind.人数, architecture.Position);
                        ExtensionInterface.call("DoDestroySuccess", new Object[] { Session.Current.Scenario, this, randomValue });
                    }
                    else
                    {
                        ExtensionInterface.call("DoDestroyFail", new Object[] { Session.Current.Scenario, this });
                        eventManager.Publish(new DestroyFailedEvent(this, architecture));
                    }
                    CheckCapturedByArchitecture(architecture);
                }
                
                ExtensionInterface.call("DoDestroyFail", new Object[] { Session.Current.Scenario, this });
                eventManager.Publish(new DestroyFailedEvent(this, architecture));
            }
        }

        public void DoHouGong()
        {
            this.OutsideTask = OutsideTaskKind.无;

        }

        public void DoGossip()
        {
            this.OutsideTask = OutsideTaskKind.无;
            Architecture architectureByPosition = Session.Current.Scenario.GetArchitectureByPosition(this.OutsideDestination.Value);
            if (architectureByPosition != null)
            {
                if ((architectureByPosition.BelongedFaction != null) && (this.BelongedFaction != architectureByPosition.BelongedFaction))
                {
                    architectureByPosition.BelongedFaction.Leader.AdjustRelation(this, -6f, -2);
                    architectureByPosition.BelongedFaction.Leader.AdjustRelation(this.BelongedFaction.Leader, -2f, -1);
                    if (this.InevitableSuccessOfGossip || (GameObject.Random(architectureByPosition.Domination * 5) < GameObject.Random(this.GossipAbility)))
                    {
                        architectureByPosition.DamageByGossip(this.GossipAbility);
                        this.AddTacticsExperience(60);
                        this.AddPoliticsExperience(10);
                        this.AddGlamourExperience(10);
                        if (GameObject.GetChance(10))
                        {
                            this.DecreaseKarma(1);
                        }
                        this.BelongedFaction.IncreaseTechniquePoint((10 * this.MultipleOfTacticsTechniquePoint) * 100);
                        if (architectureByPosition.BelongedFaction != null)
                        {
                            Session.Current.Scenario.ChangeDiplomaticRelation(this.BelongedFaction.ID, architectureByPosition.BelongedFaction.ID, -5);
                        }
                        ExtensionInterface.call("DoGossipSuccess", new Object[] { Session.Current.Scenario, this });
                        eventManager.Publish(new GossipSuccessedEvent(this, architectureByPosition));
                    }
                    else
                    {
                        ExtensionInterface.call("DoGossipFail", new Object[] { Session.Current.Scenario, this });
                        eventManager.Publish(new GossipFailedEvent(this, architectureByPosition));
                    }
                    CheckCapturedByArchitecture(architectureByPosition);
                }
                else
                {
                    ExtensionInterface.call("DoGossipFail", new Object[] { Session.Current.Scenario, this });
                    eventManager.Publish(new GossipFailedEvent(this, architectureByPosition));
                }
            }
        }

        public void DoInformation()
        {
            if (this.CurrentInformationKind != null && (!Session.Current.Scenario.IsPlayer(this.BelongedFaction) || (this.InformationAbility > 90 && GameObject.Random(280) < this.InformationAbility)))
            {
                var information = new Information
                {
                    ID = Session.Current.Scenario.Informations.GetNewId(),
                    Level = CurrentInformationKind.Level,
                    Oblique = CurrentInformationKind.Oblique,
                    Radius = CurrentInformationKind.Radius + RadiusIncrementOfInformation + (InformationAbility + GameObject.Random(100) - 50) / 200,
                    Position = OutsideDestination.Value,
                    DayCost = (int)(240.0 / InformationAbility * CurrentInformationKind.CostFund * Math.Max(1.0, Session.Current.Scenario.GetDistance(OutsideDestination.Value, BelongedArchitecture.Position) / 20.0))
                };

                Session.Current.Scenario.Informations.Add(information.ID, information);
                BelongedArchitecture.AddInformation(information);

                information.Apply();
                this.BelongedArchitecture.DecreaseFund(information.DayCost);

                InformationKindID = -1;
                this.OutsideTask = OutsideTaskKind.无;

                int increment = (int)(((int)information.Level - 2) * (information.Radius + (information.Oblique ? 1 : 0)));
                this.AddTacticsExperience(increment * 6);
                this.AddIntelligenceExperience(increment);
                this.IncreaseReputation(increment * 2);
                this.IncreaseOfficerMerit(increment * 2);
                this.BelongedFaction.IncreaseReputation(increment * this.MultipleOfTacticsReputation);
                this.BelongedFaction.IncreaseTechniquePoint((increment * this.MultipleOfTacticsTechniquePoint) * 100);
                ExtensionInterface.call("DoInformationSuccess", new Object[] { Session.Current.Scenario, this, information });
                eventManager.Publish(new InformationAcquisitionSuccessedEvent(this, information));

            }
            else
            {
                if (CurrentInformationKind != null)
                {
                    int obliqueValue = CurrentInformationKind.Oblique ? 1 : 0;
                    int increment = ((int)CurrentInformationKind.Level - 2) * (CurrentInformationKind.Radius + obliqueValue);

                    AddTacticsExperience(increment * 6);
                    AddIntelligenceExperience(increment);

                    InformationKindID = -1;
                }
                this.OutsideTask = OutsideTaskKind.无;
                ExtensionInterface.call("DoInformationFail", new Object[] { Session.Current.Scenario, this });
                
                eventManager.Publish(new InformationAcquisitionFailedEvent(this));
            }

        }

        public void DoInstigate()
        {
            this.OutsideTask = OutsideTaskKind.无;
            Architecture architectureByPosition = Session.Current.Scenario.GetArchitectureByPosition(this.OutsideDestination.Value);
            if (architectureByPosition != null)
            {
                if (architectureByPosition.BelongedFaction != null && architectureByPosition.BelongedFaction != this.BelongedFaction)
                {
                    architectureByPosition.BelongedFaction.Leader.AdjustRelation(this, -6f, -2);
                    architectureByPosition.BelongedFaction.Leader.AdjustRelation(this.BelongedFaction.Leader, -2f, -1);
                    if ((architectureByPosition.Domination > 0) && (this.InevitableSuccessOfInstigate || (GameObject.Random((architectureByPosition.Morale * 2) + 200) < GameObject.Random(this.InstigateAbility))))
                    {
                        int randomValue = StaticMethods.GetRandomValue(this.InstigateAbility, 60);
                        randomValue = architectureByPosition.DecreaseDomination(randomValue);
                        int increment = randomValue / 1;
                        this.AddTacticsExperience(increment * 6);
                        this.AddIntelligenceExperience(increment);
                        this.AddGlamourExperience(increment);
                        if (GameObject.GetChance(10))
                        {
                            this.DecreaseKarma(1);
                        }
                        this.BelongedFaction.IncreaseTechniquePoint((increment * this.MultipleOfTacticsTechniquePoint) * 100);
                        if (architectureByPosition.BelongedFaction != null)
                        {
                            Session.Current.Scenario.ChangeDiplomaticRelation(this.BelongedFaction.ID, architectureByPosition.BelongedFaction.ID, -5);
                        }
                        
                        eventManager.Publish(new InstigateSuccessedEvent(this, architectureByPosition, randomValue));

                        architectureByPosition.DecrementNumberList.AddNumber(randomValue, CombatNumberKind.士气, architectureByPosition.Position);
                        ExtensionInterface.call("DoInstigateSuccess", new Object[] { Session.Current.Scenario, this, randomValue });
                    }
                    else
                    {
                        ExtensionInterface.call("DoinstigateFail", new Object[] { Session.Current.Scenario, this });
                        eventManager.Publish(new InstigateFailedEvent(this, architectureByPosition));
                    }
                    CheckCapturedByArchitecture(architectureByPosition);
                }
                else
                {
                    ExtensionInterface.call("DoinstigateFail", new Object[] { Session.Current.Scenario, this });
                    eventManager.Publish(new InstigateFailedEvent(this, architectureByPosition));
                }
            }
        }

        public void DoEnhanceDiplomatic()
        {
            /*
            亲善
            势力间友好度上升=(c*20+max(执行武将政治-执行武将和目标势力君主的相性差/2,0)+100)/10
            系数c取决于执行武将和目标势力君主的关系，两者是义兄弟、配偶或者是目标君主的亲爱武将取2，是目标君主的厌恶武将取-1，否则取1
            如果难度为上级，则效果*0.8；如果难度为超级，则效果为*0.7 (这个部分可调整)
            执行武将名声+50，政治经验+5
            */
            this.OutsideTask = OutsideTaskKind.无;
            this.TargetArchitecture = Session.Current.Scenario.GetArchitectureByPosition(this.OutsideDestination.Value);
            this.OutsideDestination = null;
            if ((this.BelongedFaction != null) && (this.TargetArchitecture.BelongedFaction != null))
            {
                if (!this.TargetArchitecture.BelongedFaction.Leader.Hates(this))
                {
                    this.TargetArchitecture.BelongedFaction.Leader.AdjustRelation(this, 6f, 2);
                }
                if (!this.Hates(this.TargetArchitecture.BelongedFaction.Leader))
                {
                    this.AdjustRelation(this.TargetArchitecture.BelongedFaction.Leader, 6f, 2);
                }
                if (!this.TargetArchitecture.BelongedFaction.Leader.Hates(this.BelongedFaction.Leader))
                {
                    this.TargetArchitecture.BelongedFaction.Leader.AdjustRelation(this.BelongedFaction.Leader, 6f, 2);
                }
                //int g = (5 + (int)(5 * this.Glamour / 100));
                int c = 2;
                if (this.TargetArchitecture.BelongedFaction.Leader.IsCloseTo(this))
                {
                    c = 3;
                }
                if (this.TargetArchitecture.BelongedFaction.Leader.Hates(this))
                {
                    c = -2;
                }
                int g = (((c * 10 + Math.Max((Politics - GetIdealOffset(this, this.TargetArchitecture.BelongedFaction.Leader) / 2), 0)) + 100) / 10);
                int cd = Session.Current.Scenario.GetDiplomaticRelation(this.BelongedFaction.ID, this.TargetArchitecture.BelongedFaction.ID);
                if (cd < 500 && cd + g > 500)
                {
                    g = Math.Max(0, 500 - cd);
                }
                Session.Current.Scenario.ChangeDiplomaticRelation(this.BelongedFaction.ID, this.TargetArchitecture.BelongedFaction.ID, g);
                this.TargetArchitecture.Fund += 10000;
                Session.MainGame.mainGameScreen.xianshishijiantupian(this, this.BelongedFaction.Leader.Name, TextMessageKind.EnhanceDiplomaticRelation, "EnhaneceDiplomaticRelation", "EnhaneceDiplomaticRelation.jpg", "EnhaneceDiplomaticRelation", this.TargetArchitecture.BelongedFaction.Name, true);
                this.TargetArchitecture = this.LocationArchitecture;
                this.AddPoliticsExperience(5);
                this.IncreaseReputation(50);
                this.IncreaseKarma(1);
                this.IncreaseOfficerMerit(50);
            }
        }

        public void DoAllyDiplomatic()
        {
            /*
            同盟
        a、判定值=（金钱/150+执行武将政治-执行武将和目标势力君主的相性差/5+c*10）*t
        b、判定
        如果执行武将没有论客特技，且为执行势力君主为目标势力君主的厌恶武将，则必失败被捕
        如果判定值> 180，则成功
        否则执行武将有论客特技或者判定值>(80-势力间友好度)*2，则失败
        否则失败被捕（注：游戏中的实际效果和失败相同）
        c、结果
        1、成功
        势力间友好度+36 (大于300)
        执行武将功绩+500，政治经验+5
        势力技术点:50
        2、失败
        势力间友好度-10
        执行武将功绩+50，政治经验+1
        3、失败被捕（注：实际效果和失败相同）
            */
            this.OutsideTask = OutsideTaskKind.无;
            this.TargetArchitecture = Session.Current.Scenario.GetArchitectureByPosition(this.OutsideDestination.Value);
            this.OutsideDestination = null;
            if ((this.BelongedFaction != null) && (this.TargetArchitecture.BelongedFaction != null))
            {
                int c = 2;
                if (this.TargetArchitecture.BelongedFaction.Leader.IsCloseTo(this))
                {
                    c = 3;
                }
                if (this.TargetArchitecture.BelongedFaction.Leader.Hates(this))
                {
                    c = -2;
                }
                int g = (c * 10 + (20000 / 150) + Politics - GetIdealOffset(this, this.TargetArchitecture.BelongedFaction.Leader) / 5);
                int cd = Session.Current.Scenario.GetDiplomaticRelation(this.BelongedFaction.ID, this.TargetArchitecture.BelongedFaction.ID);
                if (g > 180)
                {
                    this.TargetArchitecture.BelongedFaction.Leader.AdjustRelation(this, 12f, 4);
                    this.AdjustRelation(this.TargetArchitecture.BelongedFaction.Leader, 12f, 4);
                    this.TargetArchitecture.BelongedFaction.Leader.AdjustRelation(this.BelongedFaction.Leader, 18f, 6);
                    this.BelongedFaction.Leader.AdjustRelation(this.TargetArchitecture.BelongedFaction.Leader, 18f, 6);

                    Session.Current.Scenario.ChangeDiplomaticRelation(this.BelongedFaction.ID, this.TargetArchitecture.BelongedFaction.ID, 36);
                    if (Session.Current.Scenario.TryGetDiplomaticRelation(this.BelongedFaction.ID, this.TargetArchitecture.BelongedFaction.ID, out var allyRel))
                    {
                        allyRel.AllianceMonths = Math.Max(allyRel.AllianceMonths, 12);
                        Session.Current.Scenario.AddDiplomacyRecord(this.BelongedFaction, this.TargetArchitecture.BelongedFaction, "Alliance",
                            $"{this.BelongedFaction.Name}与{this.TargetArchitecture.BelongedFaction.Name}缔结12个月军事同盟。");
                    }
                    this.TargetArchitecture.Fund += 20000;
                    Session.MainGame.mainGameScreen.xianshishijiantupian(this, this.BelongedFaction.Leader.Name, TextMessageKind.CreateAlly, "AllyDiplomaticRelation", "AllyDiplomaticRelation.jpg", "AllyDiplomaticRelation", this.TargetArchitecture.BelongedFaction.Name, true);
                    this.AddPoliticsExperience(50);
                    this.IncreaseKarma(10);
                    this.BelongedFaction.Leader.IncreaseKarma(10);
                    this.TargetArchitecture.BelongedFaction.Leader.IncreaseKarma(10);
                    this.IncreaseReputation(1000);
                    this.BelongedFaction.Leader.IncreaseReputation(1000);
                    this.TargetArchitecture.BelongedFaction.Leader.IncreaseReputation(1000);
                    this.IncreaseOfficerMerit(1000);
                    this.TargetArchitecture = this.LocationArchitecture;
                }
                else
                {
                    this.TargetArchitecture.BelongedFaction.Leader.AdjustRelation(this, -6f, -2);
                    this.AdjustRelation(this.TargetArchitecture.BelongedFaction.Leader, -6f, -2);
                    this.TargetArchitecture.BelongedFaction.Leader.AdjustRelation(this.BelongedFaction.Leader, -9f, -3);
                    this.BelongedFaction.Leader.AdjustRelation(this.TargetArchitecture.BelongedFaction.Leader, -9f, -3);

                    Session.Current.Scenario.ChangeDiplomaticRelation(this.BelongedFaction.ID, this.TargetArchitecture.BelongedFaction.ID, -10);
                    this.BelongedArchitecture.Fund += 20000;
                    Session.MainGame.mainGameScreen.xianshishijiantupian(this, this.BelongedFaction.Leader.Name, TextMessageKind.CreateAllyFailed, "AllyDiplomaticRelationFailed", "chuzhan.jpg", "BreakDiplomaticRelation", this.TargetArchitecture.BelongedFaction.Name, true);
                    this.TargetArchitecture = this.LocationArchitecture;
                    this.AddPoliticsExperience(1);
                    this.IncreaseReputation(50);
                    this.IncreaseKarma(1);
                    this.IncreaseOfficerMerit(50);
                }
            }
        }

        private bool CedeSuccess(Faction sourceFaction, Faction targetFaction, Person shizhe)
        {
            if (sourceFaction == null || targetFaction == null) return false;

            if (sourceFaction.ArchitectureCount < 2) return false;

            if (sourceFaction == targetFaction) return false;

            return true;

        }

        public void DoCedeDiplomatic() //割地
        {
            this.OutsideTask = OutsideTaskKind.无;
            this.TargetArchitecture = Session.Current.Scenario.GetArchitectureByPosition(this.OutsideDestination.Value);
            Faction targetFaction = this.TargetArchitecture.BelongedFaction;
            this.OutsideDestination = null;

            Architecture a = this.BelongedFaction.GetCedeArchitecture(targetFaction, this.BelongedArchitecture);

            if (a != null && CedeSuccess(this.BelongedFaction, targetFaction, this))
            {
                AfterCede(this.BelongedFaction, targetFaction, a, this);
            }
            this.TargetArchitecture = this.LocationArchitecture;
        }

        private static void AfterCede(Faction sourceFaction, Faction targetFaction, Architecture a, Person shizhe)
        {
            Session.MainGame.mainGameScreen.xianshishijiantupian(shizhe, a.Name, TextMessageKind.Cede, "CedeDiplomaticRelation", "TruceDiplomaticRelation.jpg", "TruceDiplomaticRelation", targetFaction.Name, true);

            sourceFaction.CedeArchitecture(a, targetFaction);

            //停战1年
            if (Session.Current.Scenario.GetDiplomaticRelationTruce(sourceFaction.ID, targetFaction.ID) < 360)
            {
                Session.Current.Scenario.SetDiplomaticRelationTruce(sourceFaction.ID, targetFaction.ID, 360);
            }

            shizhe.TargetArchitecture = shizhe.LocationArchitecture;
            shizhe.AddPoliticsExperience(50);
            shizhe.IncreaseReputation(500);
            shizhe.IncreaseOfficerMerit(20);
        }

        /// <summary>
        /// 谈判使者到达对方都城，按谈好的条款交割。途中情况有变、条款已无法履行时作罢，带去的钱粮退回
        /// </summary>
        public void DoNegotiation()
        {
            this.OutsideTask = OutsideTaskKind.无;
            this.TargetArchitecture = Session.Current.Scenario.GetArchitectureByPosition(this.OutsideDestination.Value);
            this.OutsideDestination = null;

            // 随行的使者没带条款，到了就回来。提议方或接受方已经灭亡时deal也为null，无从交割，提议方还在就把钱粮退回去
            DiplomacyDeal deal = this.DiplomacyDeal == null ? null : FactionDetail.DiplomacyDeal.FromConfig(this.DiplomacyDeal, this);
            if (deal == null)
            {
                this.AbandonNegotiation();
                this.TargetArchitecture = this.LocationArchitecture;
                return;
            }
            this.DiplomacyDeal = null;

            string reason = deal.Source != this.BelongedFaction ? "使者已非本势力之人。" : deal.GetInvalidReason(true);
            if (reason != null)
            {
                deal.RefundSource();
                Session.MainGame.mainGameScreen.xianshishijiantupian(this, reason, "NegotiationVoided", "chuzhan.jpg", "BreakDiplomaticRelation", deal.Target.Name, false);
            }
            else
            {
                string result = deal.Execute(true);
                Session.MainGame.mainGameScreen.xianshishijiantupian(this, result, "NegotiationConcluded", "AllyDiplomaticRelation.jpg", "TruceDiplomaticRelation", deal.Target.Name, true);
            }
            this.TargetArchitecture = this.LocationArchitecture;
        }

        // 谈判没能交割就作罢（目的地易主、使者途中身亡或离开势力），带去的钱粮退回
        private void AbandonNegotiation()
        {
            if (this.DiplomacyDeal != null)
            {
                FactionDetail.DiplomacyDeal.RefundSource(this.DiplomacyDeal);
                this.DiplomacyDeal = null;
            }
        }

        public void DoQuanXiangDiplomatic()
        {
            /*
          劝降
          a、判定成功条件：劝降势力声望>被劝降势力声望；劝降势力兵力大于0且为被劝降势力兵力的五倍；GameObjects.Chance(100-被劝降势力君主义理*25）；与被劝降势力接壤
          GameObjects.Chance(100-被劝降势力君主义理*25），如果被劝降势力君主义理为0，则概率为百分百 ，如此类推。   

          b、判定
          如果执行武将为目标势力君主的厌恶武将，则必失败；

          g = (c * 10 + 执行武将说服能力 + （执行武将政治+智谋）* 冷静度 - (执行武将与被劝降势力君主相性差 * 20 + （被劝降势力君主智谋+政治）*2));
          g > 0，则劝降成功

          c、结果
          1、成功

          执行武将名声+500，政治经验+50

         2、失败
         势力间友好度-100
         执行武将名声+50，政治经验+10
          */
            this.OutsideTask = OutsideTaskKind.无;
            this.TargetArchitecture = Session.Current.Scenario.GetArchitectureByPosition(this.OutsideDestination.Value);
            Faction targetFaction = this.TargetArchitecture.BelongedFaction;
            this.OutsideDestination = null;

            if (QuanXiangChance(this.BelongedFaction, targetFaction, this))
            {
                QuanXiangSuccess(this.BelongedFaction, targetFaction, this);

            }
            else
            {
               QuanXiangFailed(this.BelongedFaction, targetFaction, this);
               return;
            }
            
        }

        private  bool QuanXiangChance(Faction sourceFaction, Faction targetFaction, Person shizhe)
        {
            if (sourceFaction == null || targetFaction == null) return false;

            if (targetFaction == sourceFaction) return false;

            if (DiplomacyEvaluator.GetPersuadeBlocker(sourceFaction, targetFaction, shizhe) != null) return false;

            //提高劝降几率
            if (!GameObject.GetChance(30)) return false;

            //野心越高越不容易投降
            if (targetFaction.Leader.Ambition > -1 && !GameObject.GetChance((100 / (targetFaction.Leader.Ambition + 1)))) return false;

            //城池数量越多越不容易投降
            return GameObject.Random(targetFaction.ArchitectureCount) == 0;
        }

        private static void QuanXiangSuccess(Faction sourceFaction, Faction targetFaction, Person shizhe)
        {
            sourceFaction.Leader.AdjustRelation(targetFaction.Leader, 18f, 6);

            //势力合并
            Session.MainGame.mainGameScreen.xianshishijiantupian(shizhe, sourceFaction.Leader.Name, TextMessageKind.QuanXiang, "QuanXiangDiplomaticRelation", "QuanXiangDiplomaticRelation.jpg", "shilimiewang", targetFaction.Name, true);

            Session.Current.Scenario.YearTable.addChangeFactionEntry(Session.Current.Scenario.Date, targetFaction, sourceFaction);
            Session.Current.Scenario.AddDiplomacyRecord(sourceFaction, targetFaction, "Surrender",
                $"{sourceFaction.Name}遣使{shizhe.Name}劝降成功，{targetFaction.Name}举国归附！");

            var rebelCandidates = targetFaction.Persons.ToList();

            targetFaction.ChangeFaction(sourceFaction);
            
            targetFaction.AfterChangeLeader(sourceFaction, rebelCandidates, targetFaction.Leader, sourceFaction.Leader, isFactionMerge: true);
                
            foreach (var treasure in targetFaction.Leader.Treasures.ToList())
            {
                targetFaction.Leader.LoseTreasure(treasure);
                sourceFaction.Leader.ReceiveTreasure(treasure);

            }
            shizhe.TargetArchitecture = shizhe.LocationArchitecture;
            shizhe.AddPoliticsExperience(50);
            shizhe.IncreaseReputation(500);
            shizhe.IncreaseOfficerMerit(500);
        }

        private static void QuanXiangFailed(Faction sourceFaction, Faction targetFaction, Person shizhe)
        {
            sourceFaction.Leader.AdjustRelation(targetFaction.Leader, -18f, -6);
            targetFaction.Leader.AdjustRelation(sourceFaction.Leader, -18f, -6);

            Session.Current.Scenario.ChangeDiplomaticRelation(sourceFaction.ID, targetFaction.ID, -100);
            shizhe.BelongedArchitecture.Fund += 20000;
            shizhe.TargetArchitecture.Fund += 30000;
            if (Session.Current.Scenario.IsPlayer(shizhe.BelongedFaction))
            {
                Session.MainGame.mainGameScreen.xianshishijiantupian(shizhe, sourceFaction.Leader.Name, TextMessageKind.QuanXiangFailed, "QuanXiangDiplomaticRelationFailed", "BreakDiplomaticRelation.jpg", "BreakDiplomaticRelation", targetFaction.Name, true);
            }
            shizhe.TargetArchitecture = shizhe.LocationArchitecture;
            shizhe.AddPoliticsExperience(10);
            shizhe.IncreaseReputation(50);
            shizhe.IncreaseOfficerMerit(50);
        }
        
      

      public void DoTruceDiplomatic()
      {
          /*
          停战协定
          a、判定值=（金钱/400+执行武将政治-执行武将和目标势力君主的相性差/5+c）*t
              系数c取决于执行武将和目标势力君主的关系，两者是义兄弟、配偶或者是目标君主的亲爱武将取20，是目标君主的厌恶武将取-15，否则取10
              t为难度系数，初级上级超级分别为1.0、0.8、0.7
          b、判定
              如果判定值>(80+停战期间/2-势力间友好度/4)，成功
              否则执行武将有论客特技或者判定值>(70+停战期间/2-势力间友好度/4)，则失败
              否则失败被捕（注：游戏中的实际效果和失败相同）
          c、结果
              1、成功
                  执行武将功绩+500，政治经验+5
                  势力技术点:+30
              2、失败
                  势力间友好度-10
                  执行武将功绩+50，政治经验+1
              3、失败被捕（注：实际效果和失败相同）
          */
            this.OutsideTask = OutsideTaskKind.无;
            this.TargetArchitecture = Session.Current.Scenario.GetArchitectureByPosition(this.OutsideDestination.Value);
            this.OutsideDestination = null;
            if ((this.BelongedFaction != null) && (this.TargetArchitecture.BelongedFaction != null))
            {
                int c = 2;
                if (this.TargetArchitecture.BelongedFaction.Leader.IsCloseTo(this))
                {
                    c = 4;
                }
                if (this.TargetArchitecture.BelongedFaction.Leader.Hates(this))
                {
                    c = -3;
                }
                int g = (c * 5 + 50000 / 400 + Politics - GetIdealOffset(this, this.TargetArchitecture.BelongedFaction.Leader) / 5);
                int cd = Session.Current.Scenario.GetDiplomaticRelation(this.BelongedFaction.ID, this.TargetArchitecture.BelongedFaction.ID);
                if (g > (80 - cd / 4))
                {
                    this.TargetArchitecture.BelongedFaction.Leader.AdjustRelation(this, 6f, 2);
                    this.AdjustRelation(this.TargetArchitecture.BelongedFaction.Leader, 6f, 2);
                    this.TargetArchitecture.BelongedFaction.Leader.AdjustRelation(this.BelongedFaction.Leader, 6f, 2);
                    this.BelongedFaction.Leader.AdjustRelation(this.TargetArchitecture.BelongedFaction.Leader, 6f, 2);

                    int di = 10;
                    if (cd + di > 290)
                    {
                        di = 290 - cd;
                    }
                    if (di < 0)
                    {
                        di = 0;
                    }
                    Session.Current.Scenario.ChangeDiplomaticRelation(this.BelongedFaction.ID, this.TargetArchitecture.BelongedFaction.ID, di);
                    this.TargetArchitecture.Fund += 50000;
                    Session.MainGame.mainGameScreen.xianshishijiantupian(this, this.BelongedFaction.Leader.Name, TextMessageKind.Truce, "TruceDiplomaticRelation", "TruceDiplomaticRelation.jpg", "TruceDiplomaticRelation", this.TargetArchitecture.BelongedFaction.Name, true);
                    //设置停战
                    Session.Current.Scenario.SetDiplomaticRelationTruce(this.BelongedFaction.ID, this.TargetArchitecture.BelongedFaction.ID, 30);
                    this.AddPoliticsExperience(5);
                    this.IncreaseReputation(500);
                    this.BelongedFaction.Leader.IncreaseReputation(500);
                    this.TargetArchitecture.BelongedFaction.Leader.IncreaseReputation(500);
                    this.IncreaseKarma(5);
                    this.BelongedFaction.Leader.IncreaseKarma(5);
                    this.TargetArchitecture.BelongedFaction.Leader.IncreaseKarma(5);
                    this.IncreaseOfficerMerit(500);
                    this.TargetArchitecture = this.LocationArchitecture;
                }
                else
                {
                    this.TargetArchitecture.BelongedFaction.Leader.AdjustRelation(this, -6f, -2);
                    this.AdjustRelation(this.TargetArchitecture.BelongedFaction.Leader, -6f, -2);
                    this.TargetArchitecture.BelongedFaction.Leader.AdjustRelation(this.BelongedFaction.Leader, -12f, -4);
                    this.BelongedFaction.Leader.AdjustRelation(this.TargetArchitecture.BelongedFaction.Leader, -12f, -4);

                    Session.Current.Scenario.ChangeDiplomaticRelation(this.BelongedFaction.ID, this.TargetArchitecture.BelongedFaction.ID, -10);
                    this.BelongedArchitecture.Fund += 30000;
                    this.TargetArchitecture.Fund += 20000;
                    Session.MainGame.mainGameScreen.xianshishijiantupian(this, this.BelongedFaction.Leader.Name, TextMessageKind.TruceFailed, "TruceDiplomaticRelationFailed", "chuzhan.jpg", "BreakDiplomaticRelation", this.TargetArchitecture.BelongedFaction.Name, true);
                    this.TargetArchitecture = this.LocationArchitecture;
                    this.AddPoliticsExperience(1);
                    this.IncreaseReputation(50);
                    this.IncreaseOfficerMerit(50);
                }
            }
        }

        private void DoOutsideTask()
        {
            switch (this.OutsideTask)
            {
                case OutsideTaskKind.说服:
                    this.DoConvince();
                    break;

                case OutsideTaskKind.情报:
                    this.DoInformation();
                    break;
                    /*
                case OutsideTaskKind.间谍:
                    this.DoSpy();
                    break;
                    */
                case OutsideTaskKind.破坏:
                    this.DoDestroy();
                    break;

                case OutsideTaskKind.煽动:
                    this.DoInstigate();
                    break;

                case OutsideTaskKind.流言:
                    this.DoGossip();
                    break;

                case OutsideTaskKind.搜索:
                    this.DoSearch();
                    break;

                case OutsideTaskKind.技能:
                    this.DoStudySkill();
                    break;

                case OutsideTaskKind.称号:
                    this.DoStudyTitle();
                    break;

                case OutsideTaskKind.特技:
                    this.DoStudyStunt();
                    break;

                case OutsideTaskKind.宠幸:
                    this.DoHouGong();
                    break;

                case OutsideTaskKind.亲善:
                    if (!this.CancelDiplomaticTaskIfTargetLost(10000)) this.DoEnhanceDiplomatic();
                    break;

                case OutsideTaskKind.结盟:
                    if (!this.CancelDiplomaticTaskIfTargetLost(20000)) this.DoAllyDiplomatic();
                    break;

                case OutsideTaskKind.停战:
                    if (!this.CancelDiplomaticTaskIfTargetLost(50000)) this.DoTruceDiplomatic();
                    break;

                case OutsideTaskKind.劫狱:
                    this.DoJailBreak();
                    break;

                case OutsideTaskKind.暗杀:
                    this.DoAssassinate();
                    break;

                case OutsideTaskKind.劝降:
                    if (!this.CancelDiplomaticTaskIfTargetLost(50000)) this.DoQuanXiangDiplomatic();
                    break ;

                case OutsideTaskKind.割地:
                    if (!this.CancelDiplomaticTaskIfTargetLost(0)) this.DoCedeDiplomatic();
                    break;

                case OutsideTaskKind.谈判:
                    if (this.CancelDiplomaticTaskIfTargetLost(0))
                    {
                        this.AbandonNegotiation();
                    }
                    else
                    {
                        this.DoNegotiation();
                    }
                    break;
            }
        }

        // 使者到达时目的地已不属于出发时的目标势力（易主或成为空城）：任务作废，费用退回出发城池
        private bool CancelDiplomaticTaskIfTargetLost(int refund)
        {
            int targetFactionID = this.DiplomaticTargetFactionID;
            this.DiplomaticTargetFactionID = -1;

            Faction currentFaction = null;
            if (this.OutsideDestination.HasValue)
            {
                currentFaction = Session.Current.Scenario.GetArchitectureByPosition(this.OutsideDestination.Value)?.BelongedFaction;
            }

            // 旧存档中在途的使者没有记录目标势力，只要目的地有主就照常执行
            if (currentFaction != null && (targetFactionID < 0 || currentFaction.ID == targetFactionID)) return false;

            this.OutsideTask = OutsideTaskKind.无;
            this.OutsideDestination = null;
            this.TargetArchitecture = this.LocationArchitecture;
            if (this.BelongedArchitecture != null)
            {
                this.BelongedArchitecture.Fund += refund;
            }

            return true;
        }

        

        public void DoSearch()
        {
            this.OutsideTask = OutsideTaskKind.无;
            if ((this.TargetArchitecture != null) && (this.TargetArchitecture.BelongedFaction == this.BelongedFaction))
            {
                SearchResultPack pack = new SearchResultPack();
                bool flag = false;
#pragma warning disable CS0219 // The variable 'flag2' is assigned but its value is never used
                bool flag2 = false;
#pragma warning restore CS0219 // The variable 'flag2' is assigned but its value is never used
                bool flag3 = false;
                bool flag4 = false;
                if (this.InevitableSuccessOfSearch)
                {
                    pack.Result = (SearchResult)(GameObject.Random(Enum.GetNames(typeof(SearchResult)).Length - 1) + 1);
                }
                else
                {
                    pack.Result = (SearchResult)GameObject.Random(Enum.GetNames(typeof(SearchResult)).Length);
                }
                switch (pack.Result)
                {
                    case SearchResult.资金:
                        flag = this.DoSearchFund(pack);
                        break;

                    case SearchResult.粮草:
                        flag = this.DoSearchFood(pack);
                        break;

                    case SearchResult.技巧:
                        flag = this.DoSearchTechnique(pack);
                        break;
                        /*
                    case SearchResult.间谍:
                        flag = this.DoSearchSpy(pack);
                        flag2 = flag;
                        break;
                        */
                    case SearchResult.隐士:
                        flag = this.DoSearchPerson(pack);
                        flag3 = flag;
                        break;

                    case SearchResult.宝物:
                        flag = this.DoSearchTreasure(pack);
                        flag4 = flag;
                        break;
                }
                if (!flag && this.InevitableSuccessOfSearch)
                {
                    switch (GameObject.Random(3))
                    {
                        case 0:
                            pack.Result = SearchResult.资金;
                            flag = this.DoSearchFund(pack);
                            break;

                        case 1:
                            pack.Result = SearchResult.粮草;
                            flag = this.DoSearchFood(pack);
                            break;

                        case 2:
                            pack.Result = SearchResult.技巧;
                            flag = this.DoSearchTechnique(pack);
                            break;
                    }
                }
                if (flag)
                {
                    this.AddTacticsExperience(60);
                    this.AddIntelligenceExperience(5);
                    this.AddPoliticsExperience(5);
                    this.AddGlamourExperience(10);
                    this.IncreaseReputation(20);
                    this.IncreaseOfficerMerit(20);
                    this.BelongedFaction.IncreaseReputation(10 * this.MultipleOfTacticsReputation);
                    this.BelongedFaction.IncreaseTechniquePoint((10 * this.MultipleOfTacticsTechniquePoint) * 100);
                }
                else
                {
                    pack.Result = SearchResult.无;
                }
                eventManager.Publish(new SearchFinishedEvent(this, TargetArchitecture, pack));
                ExtensionInterface.call("DoSearch", new Object[] { Session.Current.Scenario, this, pack });
            }
        }

        private bool DoSearchFood(SearchResultPack pack)
        {
            if (this.InevitableSuccessOfSearch || (GameObject.Random(this.TargetArchitecture.Morale + this.SearchAbility) >= GameObject.Random(0x3e8)))
            {
                pack.Number = this.SearchAbility * 20;
                pack.Number = (pack.Number / 2) + GameObject.Random(pack.Number);
                this.TargetArchitecture.IncreaseFood(pack.Number);
                return true;
            }
            return false;
        }

        private bool DoSearchFund(SearchResultPack pack)
        {
            if (this.InevitableSuccessOfSearch || (GameObject.Random(this.TargetArchitecture.Morale + this.SearchAbility) >= GameObject.Random(0x3e8)))
            {
                pack.Number = StaticMethods.GetRandomValue(this.SearchAbility, 2);
                pack.Number = (pack.Number / 2) + GameObject.Random(pack.Number);
                this.TargetArchitecture.IncreaseFund(pack.Number);
                return true;
            }
            return false;
        }

        private bool DoSearchPerson(SearchResultPack pack)
        {
            if (this.InevitableSuccessOfSearch || (GameObject.Random(this.TargetArchitecture.Morale + this.SearchAbility) >= GameObject.Random(0x3e8)))
            {
                foreach (var person in Session.Current.Scenario.AllPersons.Values)
                {
                    if (((((!person.Available && person.Alive) && (person.YearAvailable <= Session.Current.Scenario.Date.Year)) && GameObject.GetChance(20)) && (person.AvailableLocation == this.TargetArchitecture.ID)) && ((((((Session.GlobalVariables.CommonPersonAvailable && (person.ID >= 0)) && (person.ID <= 0x1b57)) || ((Session.GlobalVariables.AdditionalPersonAvailable && (person.ID >= 0x1f40)) && (person.ID <= 0x2327))) || ((Session.GlobalVariables.PlayerPersonAvailable && (person.ID >= 0x2328)) && (person.ID <= 0x270f))) && !Session.Current.Scenario.PreparedAvailablePersons.Contains(person)) && person.BeAvailable()))
                    {
                        pack.FoundPerson = person;
                        return true;
                    }
                }

                if (GameObject.Random((this.BelongedFaction.PersonCount - 50) / 50) == 0)
                {
                    if (GameObject.Random((int)(10000 * Math.Pow(this.BelongedFaction.PersonCount, Session.Parameters.SearchPersonArchitectureCountPower) / Person.CreatePersonFactor)) <
                        Session.GlobalVariables.CreateRandomOfficerChance * 100)
                    { 
                        pack.FoundPerson = Person.createPerson(this.TargetArchitecture, this, true, false);
                        pack.FoundPerson.Ideal = (this.BelongedFaction.Leader.Ideal + GameObject.Random(pack.FoundPerson.IdealTendency.Offset * 2 + 1) - pack.FoundPerson.IdealTendency.Offset) % 150;
                        return true;
                    }
                    else if (!Session.Current.Scenario.IsPlayer(this.BelongedFaction) &&
                        GameObject.Random((int)(10000 * Math.Pow(this.BelongedFaction.PersonCount, Session.Parameters.SearchPersonArchitectureCountPower) / Person.CreatePersonFactor)) <
                        Session.GlobalVariables.CreateRandomOfficerChance * 100 * (Session.Parameters.AIExtraPerson - 1))
                    {
                        pack.FoundPerson = Person.createPerson(this.TargetArchitecture, this, true, true);

                        IdealTendencyKind minIdeal = null;
                        foreach (var idealTendencyKind in Session.Current.Scenario.GameCommonData.AllIdealTendencyKinds.Values)
                        {
                            if (minIdeal == null || idealTendencyKind.Offset < minIdeal.Offset)
                            {
                                minIdeal = idealTendencyKind;
                            }
                        }

                        pack.FoundPerson.IdealTendency = minIdeal;
                        pack.FoundPerson.Ideal = (this.BelongedFaction.Leader.Ideal + GameObject.Random(minIdeal.Offset * 2 + 1) - minIdeal.Offset) % 150;

                        return true;
                    }
                }
                    
            }
            return false;
        }

        /*
        private bool DoSearchSpy(SearchResultPack pack)
        {
            if (this.TargetArchitecture.HasSpy && (this.InevitableSuccessOfSearch || (GameObject.Random(this.SearchAbility + 500) > 500)))
            {
                SpyPack sp = this.TargetArchitecture.SpyPacks[GameObject.Random(this.TargetArchitecture.SpyPacks.Count)];
                if (sp.SpyPerson.BelongedFaction != this.BelongedFaction)
                {
                    if (sp.SpyPerson.BelongedFaction != null)
                    {
                        Session.Current.Scenario.ChangeDiplomaticRelation(this.BelongedFaction.ID, sp.SpyPerson.BelongedFaction.ID, -10);
                    }
                    
                    eventManager.Publish(new SpierFoundEvent(this, sp.SpyPerson));
                    pack.FoundPerson = sp.SpyPerson;
                }
                this.TargetArchitecture.RemoveSpyPack(sp);
                return true;
            }
            return false;
        }
        */

        private bool DoSearchTechnique(SearchResultPack pack)
        {
            if (this.InevitableSuccessOfSearch || (GameObject.Random(this.TargetArchitecture.Morale + this.SearchAbility) >= GameObject.Random(0x3e8)))
            {
                pack.Number = this.SearchAbility * 2;
                pack.Number = (pack.Number / 2) + GameObject.Random(pack.Number);
                return true;
            }
            return false;
        }

        private bool DoSearchTreasure(SearchResultPack pack)
        {
            if (this.InevitableSuccessOfSearch || (GameObject.Random(this.TargetArchitecture.Morale + this.SearchAbility) >= GameObject.Random(0x3e8)))
            {
                foreach (var treasure in StaticMethods.GetRandomList(Session.Current.Scenario.Treasures.Values.ToList()))
                {
                    if (((!treasure.Available && (treasure.BelongedPerson == null)) && (treasure.HidePlace == this.TargetArchitecture || treasure.HidePlace == null)) && (treasure.AppearYear <= Session.Current.Scenario.Date.Year))
                    {
                        if (GameObject.Random(treasure.Worth) <= GameObject.Random(Session.Parameters.FindTreasureChance))
                        {
                            treasure.Available = true;
                            //this.ReceiveTreasure(treasure);
                            BelongedFaction.Leader.ReceiveTreasure(treasure);
                            eventManager.Publish(new TreasureFoundEvent(this, treasure));
                        }
                        break;
                    }
                }
            }
            return false;
        }

        /*
        public void DoSpy()
        {
            this.OutsideTask = OutsideTaskKind.无;
            Architecture architectureByPosition = Session.Current.Scenario.GetArchitectureByPosition(this.OutsideDestination.Value);
            if (architectureByPosition != null)
            {
                if ((architectureByPosition.BelongedFaction != null) && (this.BelongedFaction != architectureByPosition.BelongedFaction))
                {
                    if (this.InevitableSuccessOfSpy || (GameObject.Random((architectureByPosition.Domination * (20 - architectureByPosition.AreaCount)) - architectureByPosition.Commerce) < this.SpyAbility))
                    {
                        architectureByPosition.AddSpyPack(this, this.SpyDays);
                        this.AddTacticsExperience(60);
                        this.AddIntelligenceExperience(10);
                        this.AddStrengthExperience(5);
                        this.AddGlamourExperience(5);
                        this.IncreaseReputation(20);
                        this.BelongedFaction.IncreaseReputation(10 * this.MultipleOfTacticsReputation);
                        this.BelongedFaction.IncreaseTechniquePoint((10 * this.MultipleOfTacticsTechniquePoint) * 100);
                        ExtensionInterface.call("DoSpySuccess", new Object[] { Session.Current.Scenario, this, this.SpyDays });
                        eventManager.Publish(new SpyingSuccessedEvent(this, architectureByPosition));
                    }
                    else
                    {
                        ExtensionInterface.call("DoSpyFail", new Object[] { Session.Current.Scenario, this });
                        eventManager.Publish(new SypingFailedEvent(this, architectureByPosition));
                    }
                }
                else
                {
                    ExtensionInterface.call("DoSpyFail", new Object[] { Session.Current.Scenario, this });
                    eventManager.Publish(new SypingFailedEvent(this, architectureByPosition));
                }
            }
        }
        */

        public int zhenzaiWeighing
        {
            get
            {
                return zhenzaiAbility;
            }
        }
        public bool CheckCapturedByArchitecture(Architecture a)
        {
            bool captured = false;
            if (a.BelongedFaction != null && a.BelongedFaction != this.BelongedFaction)
            {
                ApplySkills();
                ApplyTitles();
                ApplyAllTreasures();
                if (!this.ImmunityOfCaptive && 
                    (GameObject.Random(a.Domination * 10 + a.Morale) + 200 > GameObject.Random(this.CaptiveAbility) * 60 
                    || GameObject.GetChance((int) (a.captureChance * (Session.Current.Scenario.IsPlayer(a.BelongedFaction) ? 1 : Session.Parameters.AIExtraPerson)))))
                {
                    this.ArrivingDays = 0;
                    this.TargetArchitecture = null;
                    this.TaskDays = 0;
                    this.OutsideTask = OutsideTaskKind.无;
                    Captive captive = Captive.Create(this, a.BelongedFaction);
                    this.Status = PersonStatus.Captive;
                    foreach (var treasure in Treasures.ToList())
                    {
                        this.LoseTreasure(treasure);
                        a.BelongedFaction.Leader.ReceiveTreasure(treasure);
                    }
                    this.LocationArchitecture = a;
                    ExtensionInterface.call("CapturedByArchitecture", new Object[] { Session.Current.Scenario, this, a });
                    
                    eventManager.Publish(new CapturedByArchitectureEvent(this, a));
                    captured = true;
                }
                PurifySkills();
                PurifyTitles();
                PurifyAllTreasures();
            }
            return captured;

        }

        public int StudyableSkillCount
        {
            get
            {
                int result = 0;
                foreach (var skill in Session.Current.Scenario.GameCommonData.AllSkills.Values)
                {
                    if (!HasSkill(skill.ID) && skill.CanLearn(this))
                    {
                        result++;
                    }
                }
                return result;
            }
        }

        public int StudyableStuntCount
        {
            get
            {
                int result = 0;
                foreach (var stunt in Session.Current.Scenario.GameCommonData.AllStunts.Values)
                {
                    if (!HasStunt(stunt.ID)&& stunt.IsLearnable(this))
                    {
                        result++;
                    }
                }
                return result;
            }
        }

        public string TitleNames => string.Join(" ", Titles.Select(x => x.Name));

        public string TitleDetailedNames => string.Join(" ", Titles.Select(x => x.DetailedName));

        public int StudyableTitleCount => GetStudyTitleList().Count;

        public int StudyableHigherLevelTitleCount => HigherLevelLearnableTitle.Count;

        public String StudyableHigherLevelTitle
        {
            get
            {
                Dictionary<TitleKind, int> title = new Dictionary<TitleKind, int>();
                foreach (var candidate in Session.Current.Scenario.GameCommonData.AllTitles.Values)
                {
                    HashSet<TitleKind> hasKind = new HashSet<TitleKind>();
                    foreach (Title t in this.Titles)
                    {
                        if (t.Kind.Equals(candidate.Kind) && candidate.Level > t.Level && candidate.CanLearn(this))
                        {
                            if (title.ContainsKey(candidate.Kind))
                            {
                                title[candidate.Kind]++;
                            }
                            else
                            {
                                title.Add(candidate.Kind, 1);
                            }
                        }
                        hasKind.Add(t.Kind);
                    }
                    if (!hasKind.Contains(candidate.Kind) && candidate.CanLearn(this))
                    {
                        if (title.ContainsKey(candidate.Kind))
                        {
                            title[candidate.Kind]++;
                        }
                        else
                        {
                            title.Add(candidate.Kind, 1);
                        }
                    }
                }

                String s = "";
                foreach (KeyValuePair<TitleKind, int> i in title)
                {
                    s += i.Key.Name + i.Value + "個";
                }
                return s;
            }
        }

        public void DoStudySkill()
        {
            OutsideTask = OutsideTaskKind.无;

            int num = 0;
            string skillString = "";
            List<string> learnedSkills = null;
            foreach (var skill in Session.Current.Scenario.GameCommonData.AllSkills.Values)
            {
                if (!HasSkill(skill.ID) && skill.CanLearn(this) && GameObject.Random((skill.Level * 2) + 8) >= ((skill.Level + num) * 2 - Session.Parameters.LearnSkillSuccessRate))
                {
                    if (AddSkill(skill))
                    {
                        Influence.ApplyInfluenceListToPerson(skill.Influences.Values, this, Applier.Skill, skill.ID);
                        skillString = skillString + "•" + skill.Name;
                        learnedSkills ??= new List<string>();
                        learnedSkills.Add(skill.Name);
                        num++;
                        ExtensionInterface.call("StudySkill", new Object[] { Session.Current.Scenario, this, skill });
                    }
                }
            }

            if (learnedSkills != null)
            {
                Session.Current.Scenario.YearTable.addLearnedSkillEntry(Session.Current.Scenario.Date, this, learnedSkills);
            }

            if (ManualStudy && num > 0)
            {
                eventManager.Publish(new StudySkillFinishedEvent(this, skillString, true));
            }
            
            ManualStudy = false;
        }

        public void DoStudyStunt()
        {
            OutsideTask = OutsideTaskKind.无;
            if (StudyingStunt != null)
            {
                bool result = false;
                if (GameObject.GetChance(Session.Parameters.LearnStuntSuccessRate))
                {
                    if (!HasStunt(StudyingStunt.ID))
                    {
                        AddStunt(StudyingStunt);
                        Session.Current.Scenario.YearTable.addLearnedStuntEntry(Session.Current.Scenario.Date, this, new[] { StudyingStunt.Name });
                    }
                    ExtensionInterface.call("StudyStuntSuccess", new Object[] { Session.Current.Scenario, this, this.StudyingStunt });
                    result = true;
                }
                else
                {
                    ExtensionInterface.call("StudyStuntFail", new Object[] { Session.Current.Scenario, this, this.StudyingStunt });
                }

                if (ManualStudy && result)
                {
                    eventManager.Publish(new StudyStuntFinishedEvent(this, StudyingStunt, result));
                }
                StudyingStunt = null;
            }
            ManualStudy = false;
        }
        
        public bool HasHigherLevelTitle(Title title)
        {
            var titles = RealTitles;
            for (int i = 0; i < titles.Count; i++)
            {
                var item = titles[i];
                bool sameTrack = title.IsOfficialPost ? item.IsOfficialPost : item.Kind.Equals(title.Kind);
                if (sameTrack && item.Level >= title.Level)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 添加称号
        /// </summary>
        /// <param name="title"></param>
        public void AddTitle(Title title)
        {
            RealTitles.Add(title);
            Influence.ApplyInfluenceListToPerson(title.Influences.Values, this, Applier.Title, title.ID);
        }

        /// <summary>
        /// 移除称号
        /// </summary>
        /// <param name="title"></param>
        public void RemoveTitle(Title title)
        {
            Influence.PurifyInfluenceList(title.Influences.Values, this, Applier.Title, title.ID);
            RealTitles.Remove(title);
        }

        /// <summary>
        /// 移除同类称号（武官与文官实职互斥，授新职时一并卸去旧实职）
        /// </summary>
        private void RemoveConflictingTitles(Title newTitle)
        {
            foreach (var title in RealTitles.ToList())
            {
                bool conflict = newTitle.IsOfficialPost
                    ? title.IsOfficialPost
                    : title.KindId == newTitle.KindId;
                if (conflict)
                {
                    RemoveTitle(title);
                }
            }
        }

        /// <summary>
        /// 武将投奔/转入新势力、离任在野或成为君主时，自动卸去不合新势力门槛/编制的官职、爵位与女官
        /// </summary>
        public void StripIneligibleOfficesForFaction(Faction faction, bool stripAllOfficialPosts = false, bool checkQuota = true)
        {
            for (int i = RealTitles.Count - 1; i >= 0; i--)
            {
                var title = RealTitles[i];
                if (title == null || !title.IsSalariedOffice) continue;

                if (stripAllOfficialPosts && title.IsOfficialPost)
                {
                    RemoveTitle(title);
                    continue;
                }

                bool eligible = checkQuota
                    ? title.IsSalariedOfficeWithinFactionQuota(this, faction)
                    : title.IsSalariedOfficeEligibleForFaction(this, faction);
                if (!eligible)
                {
                    RemoveTitle(title);
                }
            }
        }
        
        /// <summary>
        /// 学习称号
        /// </summary>
        /// <param name="title"></param>
        public void LearnTitle(Title title)
        {
            RemoveConflictingTitles(title);

            AddTitle(title);

            Session.Current.Scenario.YearTable.addObtainedTitleEntry(Session.Current.Scenario.Date, this, title);
        }

        /// <summary>
        /// 失去称号
        /// </summary>
        public void LoseTitle()
        {
            foreach (var title in RealTitles.ToList())
            {
                if (title.WillLose(this))
                {
                    RemoveTitle(title);
                }
            }
        }

        /// <summary>
        /// 授予称号
        /// </summary>
        /// <param name="title"></param>
        public void AwardTitle(Title title)
        {
            RemoveConflictingTitles(title);

            AddTitle(title);

            Session.Current.Scenario.YearTable.addAwardTitleEntry(Session.Current.Scenario.Date, this, title);

            if (Session.Current.Scenario.IsPlayer(BelongedFaction))
            {
                Session.MainGame.mainGameScreen.xianshishijiantupian(BelongedFaction.Leader, Name, "AwardTitle", "AwardTitle.jpg", "AwardTitle", title.Name, true);
            }
        }

        public void DoStudyTitle()
        {
            OutsideTask = OutsideTaskKind.无;

            if (StudyingTitle == null) return;

            bool result = true;

            if (GameObject.Random((this.StudyingTitle.Level * 2) + 8) + this.StudyingTitle.Kind.SuccessRate >= (this.StudyingTitle.Level * 2 - Session.Parameters.LearnTitleSuccessRate))
            {
                PurifyTitles();

                foreach (Title t in this.RealTitles)
                {
                    if (t.Kind.ID == this.StudyingTitle.Kind.ID)
                    {
                        Influence.PurifyInfluenceList(t.Influences.Values, this, Applier.Title, t.ID);
                        this.RealTitles.Remove(t);
                        break;
                    }

                }
                RealTitles.Add(this.StudyingTitle);
                Influence.ApplyInfluenceListToPerson(StudyingTitle.Influences.Values, this, Applier.Title, StudyingTitle.ID);

                Session.Current.Scenario.YearTable.addObtainedTitleEntry(Session.Current.Scenario.Date, this, this.StudyingTitle);

                ExtensionInterface.call("StudyTitleSuccess", new Object[] { Session.Current.Scenario, this, this.StudyingTitle });
            }
            else
            {
                result = false;
                ExtensionInterface.call("StudyTitleFail", new Object[] { Session.Current.Scenario, this, this.StudyingTitle });
            }

            if (ManualStudy)
            {
                eventManager.Publish(new StudyTitleFinishedEvent(this, StudyingTitle, result));
            }

            StudyingTitle = null;
            ManualStudy = false;
        }

        public List<Faction> GetHirableFactionList()
        {
            var result = new List<Faction>();

            foreach (var faction in Session.Current.Scenario.Factions.Values)
            {
                if (IsHirable(faction))
                {
                    result.Add(faction);
                }
            }
            return result;
        }

        public static float GetIdealAttraction(Person target, Person src)
        {
            return GetIdealAttraction(target, src, 1.0f);
        }

        public static float GetIdealAttraction(Person target, Person src, float idealFactor)
        {
            float v = 0;
            v += (-Person.GetIdealOffset(target, src) * 0.6f + src.IdealTendency.Offset * 0.2f + target.IdealTendency.Offset * 0.2f) * idealFactor;
            v += target.Glamour / 5.0f - 10.0f;
            v -= Math.Abs(target.Karma - src.Karma) / 2.5f;
            v += (float) (Math.Sign(target.Karma) * Math.Sqrt(Math.Abs(target.Karma)));

            if (Session.Current.Scenario.huangdisuozaijianzhu() != null)
            {
                v -= (Math.Abs(target.ValuationOnGovernment - src.ValuationOnGovernment) - 1) * 5;
            }
            switch (src.Qualification)
            {
                case PersonQualification.义理:
                    v += (target.PersonalLoyalty - 2) * 10;
                    break;
                case PersonQualification.功绩:
                    v += Math.Max(-20, Math.Min(20, (target.OfficerMerit - src.OfficerMerit) / 750.0f));
                    break;
                case PersonQualification.名声:
                    v += Math.Max(-20, Math.Min(20, (target.Reputation - src.Reputation) / 1000.0f));
                    break;
                case PersonQualification.能力:
                    v += Math.Max(-20, Math.Min(20, (target.UnalteredUntiredMerit - src.UnalteredUntiredMerit) / 7500.0f));
                    break;
                case PersonQualification.任意:
                    break;
            }

            if (src.Ideal == target.Ideal)
            {
                v += 2;
            }
            if (!src.Hates(target))
            {
                if (src.Closes(target))
                {
                    v += 10;
                }
                if (src.HasStrainTo(target))
                {
                    v += 5;
                }
                if (src.HasCloseStrainTo(target))
                {
                    v += 20;
                }
                if (src.Spouse == target)
                {
                    v += 20;
                }
                if (src.Brothers.Contains(target))
                {
                    v += 40;
                }
            } 
            else
            {
                v -= 50;
            }

            return v;
        }

        public static int GetIdealOffset(Person p1, Person p2)
        {
            var num = Math.Abs(p1.Ideal - p2.Ideal);

            if (num > 75)
            {
                num = Math.Abs(150 - num);
            }

            return num;
        }

        public bool YoukenengChuangjianXinShili()
        {
            if (IsCaptive || LocationArchitecture == null ||
                (Status != PersonStatus.Normal && Status != PersonStatus.NoFaction && Status != PersonStatus.Moving))
            {
                return false;
            }

            if (this.BelongedFaction == null)
            {

                return true;
            }
            else
            {
                if (this == this.BelongedFaction.Leader) return false;

                if (this.Hates(this.BelongedFaction.Leader)) return true;

                if (this.Father == this.BelongedFaction.Leader) return false;  //隐含父亲活着，下同。
                if (this.Mother == this.BelongedFaction.Leader) return false;
                if (this.IsCloseTo(this.BelongedFaction.Leader)) return false;
                if (this.Strain == this.BelongedFaction.Leader.Strain) return false;  //同一血缘不能独立，孙子不能从爷爷手下独立。
                return true;
            }

        }

        public List<Skill> GetStudySkillList() =>
            Session.Current.Scenario.GameCommonData.AllSkills.Values
                .Where(skill => !HasSkill(skill.ID) && skill.CanLearn(this))
                .ToList();

        public List<Stunt> GetStudyStuntList() =>
            Session.Current.Scenario.GameCommonData.AllStunts.Values
                .Where(stunt => !HasStunt(stunt.ID) && stunt.IsLearnable(this))
                .ToList();

        public List<Title> GetTitleList() => Titles.ToList();

        public List<Title> GetStudyTitleList() =>
            Session.Current.Scenario.GetStudyableTitles()
                .Where(title => !RealTitles.Contains(title) && title.CanLearn(this))
                .ToList();

        /// <summary>
        /// 可封官列表
        /// </summary>
        public List<Title> GetAppointableTitleList() =>
            Session.Current.Scenario.GameCommonData.AllTitles.Values
                .Where(title => !RealTitles.Contains(title) && !HasHigherLevelTitle(title) && title.ManualAward && title.CanLearn(this, true))
                .ToList();

        public List<Title> RecallableTitleList() =>
            Titles.Where(title => title.Kind.Recallable).ToList();

        public List<PersonRelationValue> GetPersonRelationList()
        {
            var result = new List<PersonRelationValue>();
            foreach (var (person, val) in relations) 
            {
                if (person.Alive && person.Available)
                {
                    result.Add(new PersonRelationValue(this, person, val));
                }
            }

            return result;
        }

        public int GetWorkAbility(ArchitectureWorkKind workKind)
        {
            switch (workKind)
            {
                case ArchitectureWorkKind.无:
                    return 0;

                case ArchitectureWorkKind.赈灾:
                    return this.zhenzaiAbility;

                case ArchitectureWorkKind.农业:
                    return this.AgricultureAbility;

                case ArchitectureWorkKind.商业:
                    return this.CommerceAbility;

                case ArchitectureWorkKind.技术:
                    return this.TechnologyAbility;

                case ArchitectureWorkKind.统治:
                    return this.DominationAbility;

                case ArchitectureWorkKind.民心:
                    return this.MoraleAbility;

                case ArchitectureWorkKind.耐久:
                    return this.EnduranceAbility;

                case ArchitectureWorkKind.训练:
                    return this.TrainingAbility;
            }
            return 0;
        }

        public void GoForConvince(Person person)
        {
            if (this.LocationArchitecture != null && this.Status == PersonStatus.Normal) 
            {
                this.OutsideTask = OutsideTaskKind.说服;
                this.ConvincingPerson = person;
                this.LocationArchitecture.DecreaseFund(this.LocationArchitecture.ConvincePersonFund);
                this.GoToDestinationAndReturn(this.OutsideDestination.Value);
                this.TaskDays = (this.ArrivingDays + 1) / 2;
                ExtensionInterface.call("GoForConvince", new Object[] { Session.Current.Scenario, this, person });
            }
        }
        /*
        public void GoForQxuanXiang(Person person)
        {
            if (this.LocationArchitecture != null && this.Status == PersonStatus.Normal) 
            {
                OutsideTask = OutsideTaskKind .劝降;
                this.ConvincingPerson = person;
                this.LocationArchitecture.DecreaseFund(10000);
                this.GoToDestinationAndReturn(this.OutsideDestination.Value);
                this.TaskDays = (this.ArrivingDays + 1) / 2;
                ExtensionInterface.call("GoForQuanXiang", new Object[] { Session.Current.Scenario, this, person });
            }
        }
        */

 

        public void GoForDestroy(Point position)
        {
            if (this.LocationArchitecture != null && this.Status == PersonStatus.Normal)
            {
                this.OutsideTask = OutsideTaskKind.破坏;
                this.OutsideDestination = new Point?(position);
                this.LocationArchitecture.DecreaseFund(this.LocationArchitecture.DestroyArchitectureFund);
                this.GoToDestinationAndReturn(position);
                this.TaskDays = (this.ArrivingDays + 1) / 2;
                ExtensionInterface.call("GoForDestroy", new Object[] { Session.Current.Scenario, this, position });
            }
        }

        public void GoForGossip(Point position)
        {
            if (this.LocationArchitecture != null && this.Status == PersonStatus.Normal)
            {
                this.OutsideTask = OutsideTaskKind.流言;
                this.OutsideDestination = new Point?(position);
                this.LocationArchitecture.DecreaseFund(this.LocationArchitecture.GossipArchitectureFund);
                this.GoToDestinationAndReturn(position);
                this.TaskDays = (this.ArrivingDays + 1) / 2;
                ExtensionInterface.call("GoForGossip", new Object[] { Session.Current.Scenario, this, position });
            }
        }

        public void GoForInformation(Point position)
        {
            if (this.LocationArchitecture != null && this.Status == PersonStatus.Normal)
            {
                this.OutsideTask = OutsideTaskKind.情报;
                this.OutsideDestination = new Point?(position);
                this.GoToDestinationAndReturn(position);
                this.TaskDays = this.ArrivingDays;
                ExtensionInterface.call("GoForInformation", new Object[] { Session.Current.Scenario, this, position });
            }
        }

        public void GoForJailBreak(Point position)
        {
            if (this.LocationArchitecture != null && this.Status == PersonStatus.Normal)
            {
                this.OutsideTask = OutsideTaskKind.劫狱;
                this.OutsideDestination = new Point?(position);
                this.LocationArchitecture.DecreaseFund(this.LocationArchitecture.JailBreakArchitectureFund);
                this.GoToDestinationAndReturn(position);
                this.TaskDays = (this.ArrivingDays + 1) / 2;
                ExtensionInterface.call("GoForJailBreak", new Object[] { Session.Current.Scenario, this, position });
            }
        }

        public void GoForInstigate(Point position)
        {
            if (this.LocationArchitecture != null && this.Status == PersonStatus.Normal)
            {
                this.OutsideTask = OutsideTaskKind.煽动;
                this.OutsideDestination = new Point?(position);
                this.LocationArchitecture.DecreaseFund(this.LocationArchitecture.InstigateArchitectureFund);
                this.GoToDestinationAndReturn(position);
                this.TaskDays = (this.ArrivingDays + 1) / 2;
                ExtensionInterface.call("GoForInstigate", new Object[] { Session.Current.Scenario, this, position });
            }
        }

        public void GoForSearch()
        {
            if (this.LocationArchitecture != null && this.Status == PersonStatus.Normal)
            {
                this.OutsideTask = OutsideTaskKind.搜索;
                this.TargetArchitecture = this.LocationArchitecture;
                this.ArrivingDays = Math.Max(1, Session.Parameters.SearchDays) / Session.Parameters.DayInTurn + 1;
                this.TaskDays = this.ArrivingDays;
                this.Status = PersonStatus.Moving;
                ExtensionInterface.call("GoForSearch", new Object[] { Session.Current.Scenario, this });
            }
        }

        public void GoForAssassinate(Person person)
        {
            if (this.LocationArchitecture != null && this.Status == PersonStatus.Normal)
            {
                this.OutsideTask = OutsideTaskKind.暗杀;
                this.ConvincingPerson = person;
                this.GoToDestinationAndReturn(this.OutsideDestination.Value);
                this.TaskDays = (this.ArrivingDays + 1) / 2;
                ExtensionInterface.call("GoForAssassinate", new Object[] { Session.Current.Scenario, this });
            }
        }

        public void shoudongjinxingsousuo()
        {
            this.shoudongsousuo = true;
            this.GoForSearch();
        }

        /*
        public void GoForSpy(Point position)
        {
            if (this.LocationArchitecture != null && this.Status == PersonStatus.Normal)
            {
                this.OutsideTask = OutsideTaskKind.间谍;
                this.OutsideDestination = new Point?(position);
                this.LocationArchitecture.DecreaseFund(this.LocationArchitecture.SpyArchitectureFund);
                this.GoToDestinationAndReturn(position);
                this.TaskDays = (this.ArrivingDays + 1) / 2;
                ExtensionInterface.call("GoForSpy", new Object[] { Session.Current.Scenario, this, position });
            }
        }
        */

        public void GoForStudySkill()
        {
            if (this.LocationArchitecture != null && this.Status == PersonStatus.Normal)
            {
                this.OutsideTask = OutsideTaskKind.技能;
                this.TargetArchitecture = this.LocationArchitecture;
                this.ArrivingDays = Math.Max(1, Session.Parameters.LearnSkillDays);
                this.Status = PersonStatus.Moving;
                this.TaskDays = this.ArrivingDays;
                ExtensionInterface.call("GoForStudySkill", new Object[] { Session.Current.Scenario, this });
            }
        }

        public void GoForStudyStunt(Stunt desStunt)
        {
            if (this.LocationArchitecture != null && this.Status == PersonStatus.Normal)
            {
                this.OutsideTask = OutsideTaskKind.特技;
                this.StudyingStunt = desStunt;
                this.TargetArchitecture = this.LocationArchitecture;
                this.ArrivingDays = Math.Max(1, Session.Parameters.LearnStuntDays);
                this.Status = PersonStatus.Moving;
                this.TaskDays = this.ArrivingDays;
                ExtensionInterface.call("GoForStudyStunt", new Object[] { Session.Current.Scenario, this });
            }
        }

        public void GoForStudyTitle(Title desTitle)
        {
            if (this.LocationArchitecture != null && this.Status == PersonStatus.Normal)
            {
                this.OutsideTask = OutsideTaskKind.称号;
                this.StudyingTitle = desTitle;
                this.TargetArchitecture = this.LocationArchitecture;
                this.ArrivingDays = Math.Max(1,
                    Math.Min(this.LocationArchitecture.DayLearnTitleDay, desTitle.Kind.StudyDay));
                this.Status = PersonStatus.Moving;
                this.TaskDays = this.ArrivingDays;
                ExtensionInterface.call("GoForStudyTitle", new Object[] { Session.Current.Scenario, this });
            }
        }

        private void GoToDestinationAndReturn(Point destination)
        {
            this.TargetArchitecture = this.LocationArchitecture;
            this.ArrivingDays = Session.Current.Scenario.GetReturnDays(destination, this.TargetArchitecture.ArchitectureArea);
            this.Status = PersonStatus.Moving;
        }

        /*
        private void HandleSpyMessage(SpyMessage sm)
        {
            if (sm.Kind == SpyMessageKind.NewTroop)
            {
            }
        }
        */

        public void IncreaseKarma(int v)
        {
            float increase = v * ((100 - Math.Abs(this.Karma)) / 100.0f);
            this.Karma = this.Karma + (int)increase + (GameObject.GetChance((int)((increase - (int)increase) * 100)) ? 1 : 0);
        }

        public void DecreaseKarma(int v)
        {
            float decrease = v * ((100 - Math.Abs(Math.Min(0, this.Karma))) / 100.0f);
            this.Karma = this.Karma - (int)decrease - (GameObject.GetChance((int)((decrease - (int)decrease) * 100)) ? 1 : 0);
        }

        public void DecreaseReputation(int value)
        {
            Reputation -= value;

            Reputation = Math.Max(Reputation, 0);
        }

        public bool IncreaseReputation(int value)
        {
            Reputation += value;
            return true;
        }

        public bool IncreaseOfficerMerit(int value)
        {
            OfficerMerit += value;
            return true;
        }

        public bool DecreaseOfficerMerit(int value)
        {
            OfficerMerit -= value;
            
            OfficerMerit = Math.Max(OfficerMerit, 0);

            return true;
        }

        public bool LoseReputationBy(float rate)
        {
            if (this.BelongedFaction != null)
            {
                this.BelongedFaction.Reputation = (int)(this.BelongedFaction.Reputation * (1 - rate));
            }
            Reputation = (int)(Reputation * (1 - rate));
            return true;
        }

        public void IncreaseTechniquePoint(int increment)
        {
            if (this.BelongedFaction != null)
            {
                this.BelongedFaction.IncreaseTechniquePoint(increment);
            }
        }

        public bool IsHirable(Faction faction)
        {
            var leader = faction.Leader;

            if (leader == null || Hates(leader)) return false;

            if (!Session.GlobalVariables.IdealTendencyValid || IdealTendency == null) return true;

            if (IsWithinIdealOffset(leader)) return true;

            // 本势力不满足偏移条件时，检查是否存在其他更合适的势力
            foreach (var otherFaction in Session.Current.Scenario.Factions.Values)
            {
                if (otherFaction != faction && otherFaction.Leader != null && IsWithinIdealOffset(otherFaction.Leader))
                {
                    return false;
                }
            }

            return true;
        }

        private bool IsWithinIdealOffset(Person leader)
        {
            return GetIdealOffset(this, leader) <= IdealTendency.Offset;
        }

        public void Killed()   //现在用PlayerKillLeader代替，应该没有使用
        {
            if (LocationArchitecture != null && !IsCaptive && BelongedFaction == null)
            {
                eventManager.Publish(new BeKilledEvent(this, LocationArchitecture));

                Alive = false;
                YearDead = Session.Current.Scenario.Date.Year;
                DeadReason = PersonDeadReason.被杀死;
                ArrivingDays = 0;
                Status = PersonStatus.None;
                LocationArchitecture = null;
            }
            else if (TargetArchitecture != null && BelongedFaction == null)
            {
                eventManager.Publish(new BeKilledEvent(this, TargetArchitecture));
                
                Alive = false;
                YearDead = Session.Current.Scenario.Date.Year;
                DeadReason = PersonDeadReason.被杀死;
                ArrivingDays = 0;
                status = PersonStatus.None;
                Session.Current.Scenario.AvailablePersons.Remove(ID);
            }
        }

        public void PlayerKillLeader()
        {
            this.execute(Session.Current.Scenario.CurrentPlayer);
        }

        private void illegallyKilled(Faction executingFaction, Person killer, Faction captiveFaction)
        {
            killer.ExecuteCount++;

            // 俘虏状态在调用前已被清除，原势力需由调用方传入
            if (captiveFaction != null && captiveFaction != executingFaction && captiveFaction.Leader != null) // 斩有势力的俘虏
            {
                Session.Current.Scenario.ChangeDiplomaticRelation(captiveFaction.ID, executingFaction.ID, -10);
                if (captiveFaction.Leader.HasStrainTo(this))
                {
                    Session.Current.Scenario.ChangeDiplomaticRelation(captiveFaction.ID, executingFaction.ID, -10);
                }
                if (captiveFaction.Leader.HasCloseStrainTo(this))
                {
                    Session.Current.Scenario.ChangeDiplomaticRelation(captiveFaction.ID, executingFaction.ID, -10);
                    Session.Current.Scenario.SetDiplomaticRelationIfHigher(captiveFaction.ID, executingFaction.ID, 0);
                }
                if (this == captiveFaction.Leader)
                {
                    Session.Current.Scenario.ChangeDiplomaticRelation(captiveFaction.ID, executingFaction.ID, -1000);
                    Session.Current.Scenario.SetDiplomaticRelationIfHigher(captiveFaction.ID, executingFaction.ID, -1000);
                }
            }

            foreach (var p in Session.Current.Scenario.AllPersons.Values)
            {
                if (p == this) continue;
                if (p == killer) continue;
                if (p.IsVeryCloseTo(this))
                {
                    p.AddHated(killer, -500 * p.PersonalLoyalty * p.PersonalLoyalty);
                }
                if (p.HasCloseStrainTo(this))
                {
                    // person close to killed one hates executor
                    p.AddHated(killer, -500 * p.PersonalLoyalty * p.PersonalLoyalty);

                    // person close to killed one may also hate executor's close persons
                    foreach (var q in Session.Current.Scenario.AllPersons.Values)
                    {
                        if (p == q || q == this || q == killer) continue;
                        if (q.HasCloseStrainTo(killer))
                        {
                            p.AddHated(q, -200 * p.PersonalLoyalty * p.PersonalLoyalty);
                        }
                    }
                }
            }

            /*
            if (!executingFaction.IsAlien)
            {
                killer.LoseReputationBy(0.02f * this.PersonalLoyalty);
            }

            killer.DecreaseKarma(1 + this.PersonalLoyalty + Math.Max(0, this.Karma / 5));
            killer.BelongedFaction.Leader.DecreaseKarma(1 + this.PersonalLoyalty + Math.Max(0, this.Karma / 5));
            */
        }

        public void execute(Faction executingFaction)
        {
            Faction old = null;

            if (this.BelongedCaptive != null)
            {
                old = this.BelongedCaptive.CaptiveFaction;
                this.BelongedCaptive.Clear();
            }

            Person executor = executingFaction.Leader;

            this.illegallyKilled(executingFaction, executor, old);

            ExtensionInterface.call("Executed", new Object[] { Session.Current.Scenario, this, executingFaction });

            Session.Current.Scenario.YearTable.addExecuteEntry(Session.Current.Scenario.Date, executor, this, old);
            this.DeadReason = PersonDeadReason.被杀死;
            this.ToDeath(null, old, recordGenericDeath: false);
        }
        /*
        private void LeaveFaction()
        {
            if (GameObject.Chance(20) && ((((this.LocationArchitecture != null) && (this.BelongedFaction != null)) && (this.BelongedFaction.Leader != this)) && !this.IsCaptive))
            {
                if ((this.Loyalty < 50) && (GameObject.Random(this.Loyalty * (1 + (int)this.PersonalLoyalty)) <= GameObject.Random(5)))
                {
                    this.LeaveToNoFaction();
                }
                else if (((Session.GlobalVariables.IdealTendencyValid && (this.IdealTendency != null)) && (this.IdealTendency.Offset <= 1)) && (this.BelongedFaction.Leader != null))
                {
                    int idealOffset = GetIdealOffset(this, this.BelongedFaction.Leader);
                    if (idealOffset > this.IdealTendency.Offset)
                    {
                        GameObjectList list = new GameObjectList();
                        foreach (GameObjects.Faction faction in Session.Current.Scenario.Factions)
                        {
                            if (((faction != this.BelongedFaction) && (faction.Leader != null)) && (GetIdealOffset(this, faction.Leader) <= this.IdealTendency.Offset))
                            {
                                list.Add(faction);
                            }
                        }
                        if (list.Count > 0)
                        {
                            GameObjects.Faction faction2 = list[GameObject.Random(list.Count)] as GameObjects.Faction;
                            if ((faction2.Capital != null) && ((((this.PersonalLoyalty < PersonLoyalty.很高) || ((this.Father >= 0) && (this.Father == faction2.Leader.ID))) || ((this.Brother >= 0) && (this.Brother == faction2.Leader.ID))) || (idealOffset > 10)))
                            {
                                this.LeaveToNoFaction();
                                this.MoveToArchitecture(faction2.Capital);
                                //this.LocationArchitecture.RemoveNoFactionPerson(this);
                            }
                        }
                    }
                }
            }
        }
        */

        public void LeaveFaction()
        {
            Faction oldFaction = this.BelongedFaction;
            
            if (this.BelongedFaction != null && this.BelongedFaction.Leader == this) return;
            
            if (GameObject.GetChance(20) && this.LocationArchitecture != null && this.Status == PersonStatus.Normal && this.BelongedFaction != null && this.BelongedFaction.Leader != this && !this.IsCaptive && !this.NvGuan)
            {
                if ((this.Loyalty < 50) && GameObject.GetChance(100 - this.Loyalty * 2) && (GameObject.Random(this.Loyalty * (1 + (int)this.PersonalLoyalty)) <= GameObject.Random(5)))
                {
                    this.LeaveToNoFaction();
                    var architectures = Session.Current.Scenario.Architectures.Values.ToList();
                    Architecture a;
                    int tries = 0;
                    do
                    {
                        a = StaticMethods.GetRandomItem(architectures);
                        tries++;
                    } while (a.BelongedFaction == oldFaction && tries <= 10);
                    this.MoveToArchitecture(a, null, false, false, oldFaction);
                    ExtensionInterface.call("LeaveFaction", new Object[] { Session.Current.Scenario, this });
                }
                /*else if (((Session.GlobalVariables.IdealTendencyValid && (this.IdealTendency != null)) && (this.IdealTendency.Offset <= 1)) && (this.BelongedFaction.Leader != null))
                {
                    int idealOffset = GetIdealOffset(this, this.BelongedFaction.Leader);
                    if (idealOffset > this.IdealTendency.Offset + (double) this.BelongedFaction.Reputation / this.BelongedFaction.MaxPossibleReputation * 75)
                    {
                        GameObjectList list = new GameObjectList();
                        foreach (GameObjects.Faction faction in Session.Current.Scenario.Factions)
                        {
                            if (((faction != this.BelongedFaction) && (faction.Leader != null)) && (GetIdealOffset(this, faction.Leader) <= this.IdealTendency.Offset)
                                && !this.HatedPersons.Contains(faction.LeaderID))
                            {
                                list.Add(faction);
                            }
                        }
                        if (list.Count > 0)
                        {
                            GameObjects.Faction faction2 = list[GameObject.Random(list.Count)] as GameObjects.Faction;
                            if ((faction2.Capital != null) && ((((this.PersonalLoyalty < (int) PersonLoyalty.很高) || ((this.Father >= 0) && (this.Father == faction2.Leader.ID))) || ((this.Brother >= 0) && (this.Brother == faction2.Leader.Brother))) || (idealOffset > 10)))
                            {
                                this.LeaveToNoFaction();
                                this.MoveToArchitecture(faction2.Capital);
                                ExtensionInterface.call("LeaveFaction", new Object[] { Session.Current.Scenario, this });
                                //this.LocationArchitecture.RemoveNoFactionPerson(this);
                                //Session.Current.Scenario.detectDuplication();
                            }
                        }
                    }
                }*/
            }
        }

        /// <summary>
        /// 下野
        /// </summary>
        public void LeaveToNoFaction()
        {
            Architecture locationArchitecture = LocationArchitecture;

            Faction oldFaction = BelongedFaction;

            // 若不在禁止名单，则拉黑一段时间
            ProhibitedFactionID.TryAdd(oldFaction.ID, 90);

            // 君主与本人互相恶化关系
            Person leader = oldFaction.Leader;
            if (leader != null)
            {
                leader.AdjustRelation(this, -10f - leader.PersonalLoyalty, -4);
                AdjustRelation(leader, -6f, -2);
            }

            // 其他人物与本人的恶化关系
            foreach (var other in BelongedFaction.Persons)
            {
                if (other != leader)
                {
                    other.AdjustRelation(this, -6f - other.PersonalLoyalty * 0.5f, -2);
                }
            }

            OfficerMerit = (int)(OfficerMerit * OfficerMeritRetentionRatio);

            // 处理本人跟随者：清空出使任务，写入编年史
            var personAndFollwers = NvGuanFollowed(oldFaction, false);
            personAndFollwers.Add(this);

            ClearOutsideTaskAndRecordNoFaction(personAndFollwers, oldFaction);

            eventManager.Publish(new LeaveEvent(this, locationArchitecture));
        }

        // 拉黑一年
        private const int ExileDays = 360;

        // 离开势力的军功衰减率
        private const float OfficerMeritRetentionRatio = 0.2f;

        /// <summary>
        /// 流放
        /// </summary>
        public void ExileToNoFaction()
        {
            Faction oldFaction = BelongedFaction;

            // 若已在禁止名单中，先移除，避免下面 Add 时重复
            ProhibitedFactionID.Remove(oldFaction.ID);

            // 君主与本人互相恶化关系
            Person leader = oldFaction.Leader;
            if (leader != null)
            {
                leader.AdjustRelation(this, -10f - leader.PersonalLoyalty, -4);
                AdjustRelation(leader, -20f - leader.PersonalLoyalty * 2f, -8);
            }

            // 军功削减
            OfficerMerit = (int)(OfficerMerit * OfficerMeritRetentionRatio);

            // 拉黑该势力一段时间，状态改为无势力
            ProhibitedFactionID.Add(oldFaction.ID, ExileDays);
            Status = PersonStatus.NoFaction;

            // 处理跟随者：清空出使任务，写入编年史
            var followers = NvGuanFollowed(oldFaction, false);
            ClearOutsideTaskAndRecordNoFaction(followers, oldFaction);
        }

        /// <summary>
        /// 清空该人物的外出任务状态，并记录"变为无势力"编年史条目。
        /// </summary>
        private static void ClearOutsideTaskAndRecordNoFaction(Person person, Faction oldFaction)
        {
            person.AbandonNegotiation();

            if (person.TargetArchitecture != null)
            {
                person.TargetArchitecture = null;
                person.ArrivingDays = 0;
                person.TaskDays = 0;
                person.OutsideTask = OutsideTaskKind.无;
            }

            Session.Current.Scenario.YearTable.addBecomeNoFactionEntry(
                Session.Current.Scenario.Date, person, oldFaction);
            person.Status = PersonStatus.NoFaction;
        }

        /// <summary>
        /// 批量处理：清空外出任务状态并记录编年史。
        /// </summary>
        private static void ClearOutsideTaskAndRecordNoFaction(IEnumerable<Person> persons, Faction oldFaction)
        {
            foreach (Person person in persons)
            {
                ClearOutsideTaskAndRecordNoFaction(person, oldFaction);
            }
        }

        public void LoseTreasure(Treasure treasure)
        {
            Treasures.Remove(treasure);
            PurifyTreasure(treasure);
            treasure.BelongedPerson = null;
        }

        public void LoseTreasureList(List<Treasure> treasures)
        {
            foreach (var treasure in treasures)
            {
                Treasures.Remove(treasure);
                PurifyTreasure(treasure);
                treasure.BelongedPerson = null;
            }
        }

        public bool WillLoseLoyalty
        {
            get
            {
                if (this.PersonalLoyalty >= 4) return false;
                return true;
            }
        }

        public bool WillLoseLoyaltyWhenHeldCaptive
        {
            get
            {
                return WillLoseLoyalty || (this.BelongedCaptive != null && this.BelongedCaptive.LocationArchitecture.captiveLoyaltyFall.Count > 0);
            }
        }

        private void LoyaltyChange()
        {
            if (this.Status != PersonStatus.Captive)
            {
                if (TempLoyaltyChange > 0)
                {
                    if (GameObject.GetChance((13 - this.Uncruelty) * 5))
                    {
                        TempLoyaltyChange--;
                    }
                }
                else if (TempLoyaltyChange < 0)
                {
                    if (GameObject.GetChance(this.Uncruelty * 5))
                    {
                        TempLoyaltyChange++;
                    }
                }
            }
            else
            {
                if (this.BelongedCaptive?.LocationArchitecture != null)
                {
                    foreach (KeyValuePair<int, int> i in this.BelongedCaptive.LocationArchitecture.captiveLoyaltyFall)
                    {
                        if (this.Loyalty < i.Key)
                        {
                            TempLoyaltyChange -= i.Value;
                        }
                    }
                }
            }
        }

        private bool MeetAvailableCondition()
        {
            return ((((this.Alive && !this.Available) && (this.YearAvailable <= Session.Current.Scenario.Date.Year)) && ((((Session.GlobalVariables.CommonPersonAvailable && (base.ID >= 0)) && (base.ID <= 6999)) || ((Session.GlobalVariables.AdditionalPersonAvailable && (base.ID >= 8000)) && (base.ID <= 8999))) || ((Session.GlobalVariables.PlayerPersonAvailable && (base.ID >= 9000))))) && !Session.Current.Scenario.PreparedAvailablePersons.Contains(this));
        }

        public void AdjustIdealToFactionLeader(int diff)
        {
            if (this.BelongedFactionWithPrincess == null) return;
            if (diff == 0) return;

            if (diff > 75)
            {
                diff = 75;
            }

            int oldDiff = Person.GetIdealOffset(this, this.BelongedFactionWithPrincess.Leader);
            int newValue = this.Ideal;

            int targetIdeal = this.BelongedFactionWithPrincess.Leader.Ideal;

            if (this.Ideal == targetIdeal)
            {
                return;
            }
             if (this.ideal <= 1 && targetIdeal > 75)//修正相性为0和极端
            {
                this.ideal = 150;return;
            }
            if ((this.ideal == 150||this.ideal==0) && targetIdeal < 75)
            {
                this.ideal = 1;return;
            }
            else
            {
                int opposite = (targetIdeal + 75) % 150;
                if (this.Ideal == opposite|| Math.Abs(this.Ideal-targetIdeal)==75)//修正相性为0和极端
                {
                    newValue += diff * (GameObject.GetChance(50) ? 1 : -1);
                }
                else if (opposite < targetIdeal)
                {
                    if (opposite < this.Ideal && this.Ideal < targetIdeal)
                    {
                        newValue += Math.Min(oldDiff, diff);
                    }
                    else
                    {
                        newValue -= Math.Min(oldDiff, diff);
                    }
                }
                else
                {
                    if (targetIdeal < this.Ideal && this.Ideal < opposite)
                    {
                        newValue -= Math.Min(oldDiff, diff);
                    }
                    else
                    {
                        newValue += Math.Min(oldDiff, diff);
                    }
                }
            }

            this.Ideal = (newValue + 150) % 150;
        }

        private void AdjustIdeal()
        {
            if (this.BelongedFactionWithPrincess != null)
            {
                if (this.Status == PersonStatus.Captive)
                {
                    if (GameObject.GetChance((10 - this.Uncruelty) * 10))
                    {
                        this.AdjustIdealToFactionLeader(-1);
                    }
                }
                else
                {
                    if (GameObject.GetChance(this.IdealTendency.Offset / 4))
                    {
                        this.AdjustIdealToFactionLeader(1);
                    }
                }

            }
        }

        public void MonthEvent()
        {
            if ((this.MonthIncrementOfTechniquePoint > 0) && (this.BelongedFaction != null))
            {
                this.BelongedFaction.IncreaseTechniquePoint(this.MonthIncrementOfTechniquePoint);
            }
            if ((this.MonthIncrementOfFactionReputation > 0) && (this.BelongedFaction != null))
            {
                this.BelongedFaction.IncreaseReputation(this.MonthIncrementOfFactionReputation);
            }
            this.AdjustIdeal();
            this.AutoLearnEvent();
        }

        public void resetPreferredWorkkind(bool[] need)
        {
            this.firstPreferred = ArchitectureWorkKind.无;
            int firstAbility = 0;
            int agricultureAbility = (need[0] ? this.AgricultureAbility : -2);
            int commerceAbility = (need[1] ? this.CommerceAbility : -2);
            int technologyAbility = (need[2] ? this.TechnologyAbility : -2);
            int dominationAbility = (need[3] ? this.DominationAbility : -2);
            int moraleAbility = (need[4] ? this.MoraleAbility : -2);
            int enduranceAbility = (need[5] ? this.EnduranceAbility : -2);
            int trainingAbility = (need[6] ? this.TrainingAbility : -2);

            if (agricultureAbility > firstAbility)
            {
                this.firstPreferred = ArchitectureWorkKind.农业;
                firstAbility = agricultureAbility;
            }
            if (commerceAbility > firstAbility)
            {
                this.firstPreferred = ArchitectureWorkKind.商业;
                firstAbility = commerceAbility;
            }
            if (technologyAbility > firstAbility)
            {
                this.firstPreferred = ArchitectureWorkKind.技术;
                firstAbility = technologyAbility;
            }
            if (dominationAbility > firstAbility)
            {
                this.firstPreferred = ArchitectureWorkKind.统治;
                firstAbility = dominationAbility;
            }
            if (moraleAbility > firstAbility)
            {
                this.firstPreferred = ArchitectureWorkKind.民心;
                firstAbility = moraleAbility;
            }
            if (enduranceAbility > firstAbility)
            {
                this.firstPreferred = ArchitectureWorkKind.耐久;
                firstAbility = enduranceAbility;
            }
            if (trainingAbility > firstAbility)
            {
                this.firstPreferred = ArchitectureWorkKind.训练;
                firstAbility = trainingAbility;
            }
        }

        /*
        public void MoveToArchitecture(Architecture a)
        {
            if (this.LocationArchitecture != a)
            {
                Point position = this.Position;
                Architecture targetArchitecture = this.TargetArchitecture;
                this.TargetArchitecture = a;
                if (this.LocationArchitecture != null)
                {
                    this.ArrivingDays = (int) Math.Ceiling((double) (Session.Current.Scenario.GetDistance(this.LocationArchitecture.ArchitectureArea, a.ArchitectureArea) / 10.0));
                }
                else if (targetArchitecture != null)
                {
                    this.ArrivingDays += (int) Math.Ceiling((double) (Session.Current.Scenario.GetDistance(targetArchitecture.ArchitectureArea, a.ArchitectureArea) / 10.0));
                    if ((((this.OutsideTask == OutsideTaskKind.情报) || (this.OutsideTask == OutsideTaskKind.搜索)) || (this.OutsideTask == OutsideTaskKind.技能)) || (this.OutsideTask == OutsideTaskKind.称号))
                    {
                        this.TaskDays = this.ArrivingDays;
                    }
                }
                else
                {
                    this.ArrivingDays = (int) Math.Ceiling((double) (Session.Current.Scenario.GetDistance(position, Session.Current.Scenario.GetClosestPoint(a.ArchitectureArea, position)) / 10.0));
                }
                if (this.ArrivingDays == 0)
                {
                    this.ArrivingDays = 1;
                }
            }
            else
            {
                this.TargetArchitecture = a;
                this.ArrivingDays = 1;
            }
            if (this.TargetArchitecture != null)
            {
                if (this.BelongedFaction != null)
                {
                    if (this.LocationArchitecture != null)
                    {
                        this.LocationArchitecture.RemovePerson(this);
                    }
                    this.TargetArchitecture.MovingPersons.Add(this);

                }
                else
                {
                    if (this.LocationArchitecture != null)
                    {
                        this.LocationArchitecture.RemoveNoFactionPerson(this);
                    }
                    this.TargetArchitecture.NoFactionMovingPersons.Add(this);
                }

            }
        }
        */

        public Person NvGuanFollower(bool includeFallback, Faction oldFaction)
        {
            if (Spouse != null 
                && !Spouse.NvGuan 
                && (Spouse.BelongedFaction == BelongedFaction || oldFaction == BelongedFaction) 
                && (Spouse.Status == PersonStatus.Normal || Spouse.Status == PersonStatus.Moving))
            {
                return Spouse;
            }
            else if (Father != null 
                    && !Father.NvGuan 
                    && (Father.BelongedFaction == BelongedFaction || oldFaction == BelongedFaction) 
                    && (Father.Status == PersonStatus.Normal || Father.Status == PersonStatus.Moving))
            {
                return this.Father;
            } 
            else
            {
                var strain = new List<Person>();
                if (BelongedFaction != null)
                {
                    foreach (var person in BelongedFaction.Persons)
                    {
                        if (this == person) continue;

                        if (HasStrainTo(person))
                        {
                            strain.Add(person);
                        }
                    }
                    strain.Sort((a, b) => b.Age.CompareTo(a.Age));
                    
                    foreach (var person in strain)
                    {
                        if (person.BelongedFaction == BelongedFaction 
                            && !person.NvGuan 
                            && (person.Status == PersonStatus.Normal || person.Status == PersonStatus.Moving))
                        {
                            return person;
                        }
                    }
                }
            }

            if (includeFallback && BelongedFaction != null && BelongedFaction.Leader.NvGuan != true)
            {
                return BelongedFaction.Leader;
            }
            else
            {
                return null;
            }
        }

        private List<Person> NvGuanFollowed(Faction oldFaction, bool includeFallback = true)
        {
            var factionPersons = new List<Person>();

            if (BelongedFaction != null) 
            {
                factionPersons.AddRange(BelongedFaction.Persons);
            }

            if (oldFaction != null)
            {
                factionPersons.AddRange(oldFaction.Persons);
            }
            
            var result = new List<Person>();
            foreach (var person in factionPersons)
            {
                if (person.NvGuan && !person.IsFactionLeader && person.NvGuanFollower(includeFallback, oldFaction) == this)
                {
                    result.Add(person);
                }
            }

            return result;
        }

        public void MoveToArchitecture(Architecture a)
        {
            this.MoveToArchitecture(a, null, false, false, null);
        }

        public void MoveToArchitecture(Architecture a, Point? startingPoint)
        {
            this.MoveToArchitecture(a, startingPoint, false, false, null);
        }

        public void MoveToArchitecture(Architecture a, Point? startingPoint, bool removeFromTroop, bool moveFollower, Faction oldFaction)
        {
            Architecture targetArchitecture = this.TargetArchitecture;

            if (a == null) return;

            if (this.BelongedFaction != null && this.BelongedFaction.Leader == this &&
                a.BelongedFaction != this.BelongedFaction)
            {
                int z = 0;
                z++;
                return;
            }
            
            if (!moveFollower && NvGuan) return;

            if (this.Status == PersonStatus.Captive || this.Status == PersonStatus.Princess) return;

            if (this.LocationTroop != null && !this.LocationTroop.Destroyed && !removeFromTroop) return;

            if (this.LocationArchitecture != a || startingPoint != null)
            {
                // 玩家在未先派亲信压阵时直接调离驻守边镇/外城的高危实权武将，触发削藩逼反检定
                if (!removeFromTroop && !moveFollower && !startingPoint.HasValue && oldFaction == null
                    && this.LocationArchitecture != null && this.LocationArchitecture != a
                    && GameObjects.FactionDetail.FactionRebellionHelper.TryTriggerAbruptRemovalMutiny(Session.Current?.Scenario, this, this.LocationArchitecture))
                {
                    return;
                }

                this.wasMayor = this.LocationArchitecture != null && this.LocationArchitecture.Mayor == this;

                Point position = this.Position;
                this.TargetArchitecture = a;
                if (startingPoint.HasValue)
                {
                    //this.ArrivingDays = (int)Math.Ceiling((double)(Session.Current.Scenario.GetDistance(startingPoint.Value, a.ArchitectureArea) / 10.0));
                    this.ArrivingDays = (int)Math.Ceiling((double)(Session.Current.Scenario.GetDistance(startingPoint.Value, a.ArchitectureArea) / 10.0));
                }
                else if (this.LocationArchitecture != null)
                {
                    //this.ArrivingDays = (int)Math.Ceiling((double)(Session.Current.Scenario.GetDistance(this.LocationArchitecture.ArchitectureArea, a.ArchitectureArea) / 10.0));
                    this.ArrivingDays = (int)Math.Ceiling((double)(Session.Current.Scenario.GetDistance(this.LocationArchitecture.ArchitectureArea, a.ArchitectureArea) / 10.0));
                }
                else if (targetArchitecture != null)
                {
                    //this.ArrivingDays += (int)Math.Ceiling((double)(Session.Current.Scenario.GetDistance(targetArchitecture.ArchitectureArea, a.ArchitectureArea) / 10.0));
                    this.ArrivingDays += (int)Math.Ceiling((double)(Session.Current.Scenario.GetDistance(targetArchitecture.ArchitectureArea, a.ArchitectureArea) / 10.0));
                    if ((((this.OutsideTask == OutsideTaskKind.情报) || (this.OutsideTask == OutsideTaskKind.搜索)) || (this.OutsideTask == OutsideTaskKind.技能)) || (this.OutsideTask == OutsideTaskKind.称号))
                    {
                        this.TaskDays = this.ArrivingDays;
                    }
                }
                else if (a.ArchitectureArea != null)
                {
                    //this.ArrivingDays = (int)Math.Ceiling((double)(Session.Current.Scenario.GetDistance(position, a.ArchitectureArea.Centre) / 10.0));
                    this.ArrivingDays = (int)Math.Ceiling((double)(Session.Current.Scenario.GetDistance(position, a.ArchitectureArea.Centre) / 10.0));
                }
                if (this.ArrivingDays == 0)
                {
                    this.ArrivingDays = 1;
                }
            }
            else
            {
                this.TargetArchitecture = a;
                this.ArrivingDays = 1;
            }

            //this.ArrivingDays = (int) (this.ArrivingDays * (1 - MovementDaysBonus));
            //this.ArrivingDays = Math.Max(1, this.ArrivingDays);
            this.ArrivingDays = (int)(this.ArrivingDays * (1 - MovementDaysBonus));
            this.ArrivingDays = Math.Max(1, this.ArrivingDays);

            if (this.TargetArchitecture != null)
            {
                if (this.Status != PersonStatus.Princess && this.Status != PersonStatus.Captive)
                {
                    this.WorkKind = ArchitectureWorkKind.无;

                    if (this.BelongedArchitecture != null)
                    {
                        if (this.BelongedArchitecture.Mayor == this)
                        {
                            this.BelongedArchitecture.Mayor = null;
                        }
                        this.BelongedArchitecture.ClearOfficerFromDeputies(this);
                    }

                    if (this.BelongedFaction != null)
                    {
                        this.Status = PersonStatus.Moving;
                    }
                    else
                    {
                        this.Status = PersonStatus.NoFactionMoving;
                    }
                }
                else
                {
                    Session.Current.Scenario.ClearPersonStatusCache();
                }

                this.LocationArchitecture = this.TargetArchitecture;
            }

            foreach (var person in NvGuanFollowed(oldFaction))
            {
                if (person != this)
                {
                    person.MoveToArchitecture(a, startingPoint, removeFromTroop, true, oldFaction);
                }
            }
        }

        /// <summary>
        /// 转移妃子、俘虏：MoveToArchitecture 不移动这两类人，这里直接改所在地，到达天数按路程算
        /// </summary>
        public void RelocateToArchitecture(Architecture a)
        {
            double distance = Session.Current.Scenario.GetDistance(this.LocationArchitecture.ArchitectureArea, a.ArchitectureArea);
            this.ArrivingDays = Math.Max(1, (int)Math.Ceiling(distance / 10.0));
            this.TargetArchitecture = null;
            this.LocationArchitecture = a;
            Session.Current.Scenario.ClearPersonStatusCache();
        }

        public void RecallFollowingNvGuans()
        {
            foreach (var person in NvGuanFollowed(null))
            {
                if (person != this && person.BelongedArchitecture != BelongedArchitecture)
                {
                    person.MoveToArchitecture(this.BelongedArchitecture, null, false, true, null);
                }
            }
        }

        public bool GoToCedeDiplomatic(DiplomaticRelation relation) //割地
        {
            if (relation == null) return false;

            Faction targetFaction = relation.GetDiplomaticFaction(this.BelongedFaction.ID);

            if (targetFaction == null) return false;
            //bool isAI = !Session.Current.Scenario.IsPlayer(this.BelongedFaction);
            //bool isPlayer = Session.Current.Scenario.IsPlayer(targetFaction);
            //if (isAI && isPlayer) return;
            //Architecture targetArchitecture = targetFaction.Leader.BelongedArchitecture;
            Architecture targetArchitecture = targetFaction.Capital;


            if (targetArchitecture == null)
            {
                Session.MainGame.mainGameScreen.xianshishijiantupian(this, this.BelongedFaction.Leader.Name, TextMessageKind.QuanXiang, "QuanXiangDiplomaticRelation", "TruceDiplomaticRelation.jpg", "TruceDiplomaticRelation", "啊，出错了!", true);
                return false;
            }

            if (this.LocationArchitecture != targetArchitecture)
            {
                OutsideDestination = targetArchitecture.Position;
                Point position = this.BelongedArchitecture.Position;
                this.TargetArchitecture = targetArchitecture;

                //this.TaskDays = (int)Math.Ceiling((double)(Session.Current.Scenario.GetDistance(position, targetArchitecture.Position) / 10.0));
                this.TaskDays = (int)Math.Ceiling((double)(Session.Current.Scenario.GetDistance(position, targetArchitecture.Position) / 10.0)) * Session.Parameters.DayInTurn;

                if (TaskDays == 0)
                {
                    TaskDays = 1;
                }

                ArrivingDays = this.TaskDays * 2;

                this.LocationArchitecture = this.BelongedArchitecture;
                this.WorkKind = ArchitectureWorkKind.无;
                this.OutsideTask = OutsideTaskKind.割地;
                this.DiplomaticTargetFactionID = targetFaction.ID;
                Session.MainGame.mainGameScreen.renwukaishitishi(this, this.TargetArchitecture);

                if (this.BelongedFaction != null)
                {
                    this.Status = PersonStatus.Moving;
                }
                else
                {
                    this.Status = PersonStatus.NoFactionMoving;
                }
                return true;
            }

            return false;
        }

        /// <summary>
        /// 出使对方都城谈判。主使带着谈成的条款，提议方的钱粮在出发时扣下由主使带去；随行的使者只是同去同回
        /// </summary>
        public bool GoToNegotiation(DiplomacyDeal deal, bool lead)
        {
            Architecture targetArchitecture = deal.Target.Capital;
            if (targetArchitecture == null || this.LocationArchitecture == targetArchitecture) return false;

            OutsideDestination = targetArchitecture.Position;
            this.TargetArchitecture = targetArchitecture;
            // 与停战使者一样计算路程
            this.TaskDays = FactionDetail.DiplomacyDeal.EstimateTravelDays(this.BelongedArchitecture, deal.Target);
            ArrivingDays = this.TaskDays * 2;
            this.LocationArchitecture = this.BelongedArchitecture;
            this.WorkKind = ArchitectureWorkKind.无;
            this.OutsideTask = OutsideTaskKind.谈判;
            this.DiplomaticTargetFactionID = deal.Target.ID;
            if (lead)
            {
                deal.PaySource();
                this.DiplomacyDeal = deal.ToConfig();
            }
            else
            {
                this.DiplomacyDeal = null;
            }
            Session.MainGame.mainGameScreen.renwukaishitishi(this, this.TargetArchitecture);
            this.Status = PersonStatus.Moving;
            return true;
        }

        public bool GoToQuanXiangDiplomatic(DiplomaticRelation relation) //劝降
        {
            if (relation == null) return false;

            Faction targetFaction = relation.GetDiplomaticFaction(this.BelongedFaction.ID);

            if (targetFaction == null) return false;
            bool isAI = !Session.Current.Scenario.IsPlayer(this.BelongedFaction);
            bool isPlayer = Session.Current.Scenario.IsPlayer (targetFaction);
            if (isAI && isPlayer ) return false;
            //Architecture targetArchitecture = targetFaction.Leader.BelongedArchitecture;
            Architecture targetArchitecture = targetFaction.Capital;

            
            if (targetArchitecture == null)
            {
                Session.MainGame.mainGameScreen.xianshishijiantupian(this, this.BelongedFaction.Leader.Name, TextMessageKind.QuanXiang, "QuanXiangDiplomaticRelation", "TruceDiplomaticRelation.jpg", "TruceDiplomaticRelation", "啊，出错了!", true);
                return false;
            }

            if (this.LocationArchitecture != targetArchitecture)
            {
                OutsideDestination = targetArchitecture.Position;
                Point position = this.BelongedArchitecture.Position;
                this.TargetArchitecture = targetArchitecture;

                this.TaskDays = (int)Math.Ceiling((double)(Session.Current.Scenario.GetDistance(position, targetArchitecture.Position) / 10.0));

                TaskDays = Math.Clamp(TaskDays, 1, 5);

                ArrivingDays = TaskDays * 2;
                
                this.LocationArchitecture = this.BelongedArchitecture;
                this.WorkKind = ArchitectureWorkKind.无;
                this.OutsideTask = OutsideTaskKind.劝降;
                this.DiplomaticTargetFactionID = targetFaction.ID;
                Session.MainGame.mainGameScreen.renwukaishitishi(this, this.TargetArchitecture);
             
               if (this.BelongedFaction != null)
                {
                    this.Status = PersonStatus.Moving;
                }
                else
                {
                    this.Status = PersonStatus.NoFactionMoving;
                }
                return true;
            }

            return false;
        }



        public bool GoToDiplomatic(DiplomaticRelation relation)
        {
            if (relation == null) return false;

            Faction targetFaction = relation.GetDiplomaticFaction(this.BelongedFaction.ID);

            if (targetFaction == null) return false;
            //Architecture targetArchitecture = targetFaction.Leader.BelongedArchitecture;
            Architecture targetArchitecture = targetFaction.Capital;

            if (targetArchitecture == null)
            {
                Session.MainGame.mainGameScreen.xianshishijiantupian(this, this.BelongedFaction.Leader.Name, TextMessageKind.EnhanceDiplomaticRelation, "EnhaneceDiplomaticRelation", "EnhaneceDiplomaticRelation.jpg", "EnhaneceDiplomaticRelation", "啊，出错了!", true);
                return false;
            }

            if (this.LocationArchitecture != targetArchitecture)
            {
                OutsideDestination = targetArchitecture.Position;
                Point position = this.BelongedArchitecture.Position;
                this.TargetArchitecture = targetArchitecture;

                //this.TaskDays = (int)Math.Ceiling((double)(Session.Current.Scenario.GetDistance(position, targetArchitecture.Position) / 10.0));
                this.TaskDays = (int)Math.Ceiling((double)(Session.Current.Scenario.GetDistance(position, targetArchitecture.Position) / 10.0)) * Session.Parameters.DayInTurn;

                TaskDays = Math.Clamp(TaskDays, 1, 5);

                ArrivingDays = TaskDays * 2;

                this.LocationArchitecture = this.BelongedArchitecture;
                this.WorkKind = ArchitectureWorkKind.无;
                this.OutsideTask = OutsideTaskKind.亲善;
                this.DiplomaticTargetFactionID = targetFaction.ID;
                Session.MainGame.mainGameScreen.renwukaishitishi(this, this.TargetArchitecture);
                if (this.BelongedFaction != null)
                {
                    this.Status = PersonStatus.Moving;
                }
                else
                {
                    this.Status = PersonStatus.NoFactionMoving;
                }
                return true;
            }

            return false;
        }

        public bool GoToTruceDiplomatic(DiplomaticRelation relation)
        {
            if (relation == null) return false;

            Faction targetFaction = relation.GetDiplomaticFaction(this.BelongedFaction.ID);

            if (targetFaction == null) return false;
            Architecture targetArchitecture = targetFaction.Capital;

            if (targetArchitecture == null)
            {
                Session.MainGame.mainGameScreen.xianshishijiantupian(this, this.BelongedFaction.Leader.Name, TextMessageKind.Truce, "TruceDiplomaticRelation", "TruceDiplomaticRelation.jpg", "TruceDiplomaticRelation", "啊，出错了!", true);
                return false;
            }

            if (this.LocationArchitecture != targetArchitecture)
            {
                OutsideDestination = targetArchitecture.Position;
                Point position = this.BelongedArchitecture.Position;
                this.TargetArchitecture = targetArchitecture;

                //this.TaskDays = (int)Math.Ceiling((double)(Session.Current.Scenario.GetDistance(position, targetArchitecture.Position) / 10.0));
                this.TaskDays = (int)Math.Ceiling((double)(Session.Current.Scenario.GetDistance(position, targetArchitecture.Position) / 10.0)) * Session.Parameters.DayInTurn;

                TaskDays = Math.Clamp(TaskDays, 1, 5);

                ArrivingDays = TaskDays * 2;

                this.LocationArchitecture = this.BelongedArchitecture;
                this.WorkKind = ArchitectureWorkKind.无;
                this.OutsideTask = OutsideTaskKind.停战;
                this.DiplomaticTargetFactionID = targetFaction.ID;
                Session.MainGame.mainGameScreen.renwukaishitishi(this, this.TargetArchitecture);
                if (this.BelongedFaction != null)
                {
                    this.Status = PersonStatus.Moving;
                }
                else
                {
                    this.Status = PersonStatus.NoFactionMoving;
                }

                return true;
            }

            return false;
        }

        public bool GoToAllyDiplomatic(DiplomaticRelation relation)
        {
            if (relation == null) return false;

            Faction targetFaction = relation.GetDiplomaticFaction(this.BelongedFaction.ID);

            if (targetFaction == null) return false;
            //Architecture targetArchitecture = targetFaction.Leader.BelongedArchitecture;
            Architecture targetArchitecture = targetFaction.Capital;

            if (targetArchitecture == null)
            {
                Session.MainGame.mainGameScreen.xianshishijiantupian(this, this.BelongedFaction.Leader.Name, TextMessageKind.EnhanceDiplomaticRelation, "EnhaneceDiplomaticRelation", "EnhaneceDiplomaticRelation.jpg", "EnhaneceDiplomaticRelation", "啊，出错了!", true);
                return false;
            }

            if (this.LocationArchitecture != targetArchitecture)
            {
                OutsideDestination = targetArchitecture.Position;
                Point position = this.BelongedArchitecture.Position;
                this.TargetArchitecture = targetArchitecture;

                //this.TaskDays = (int)Math.Ceiling((double)(Session.Current.Scenario.GetDistance(position, targetArchitecture.Position) / 10.0));
                this.TaskDays = (int)Math.Ceiling((double)(Session.Current.Scenario.GetDistance(position, targetArchitecture.Position) / 10.0)) * Session.Parameters.DayInTurn;

                TaskDays = Math.Clamp(TaskDays, 1, 5);

                ArrivingDays = TaskDays * 2;

                this.LocationArchitecture = this.BelongedArchitecture;
                this.WorkKind = ArchitectureWorkKind.无;
                this.OutsideTask = OutsideTaskKind.结盟;
                this.DiplomaticTargetFactionID = targetFaction.ID;
                Session.MainGame.mainGameScreen.renwukaishitishi(this, this.TargetArchitecture);
                if (this.BelongedFaction != null)
                {
                    this.Status = PersonStatus.Moving;
                }
                else
                {
                    this.Status = PersonStatus.NoFactionMoving;
                }

                return true;
            }

            return false;
        }

        public void NoFactionMove()
        {
            if (this.BelongedFaction == null && this.ArrivingDays == 0 && this.LocationArchitecture != null && this.Status == PersonStatus.NoFaction 
                && !this.IsCaptive && GameObject.GetChance((2 + (int)this.Ambition) + (this.LeaderPossibility ? 10 : 0)) && this.Status != PersonStatus.Princess
                )
            {
                if (GameObject.GetChance(50 + (this.LeaderPossibility ? 10 : 0)))
                {
                    var hirableFactionList = GetHirableFactionList();
                    if (hirableFactionList.Count > 0)
                    {
                        var faction = StaticMethods.GetRandomItem(hirableFactionList);
                        if (faction.Leader != null && GetIdealOffset(faction.Leader, this) <= 10 
                            && faction.Capital != null && faction.Capital != LocationArchitecture)
                        {
                            MoveToArchitecture(faction.Capital);
                            //this.LocationArchitecture.RemoveNoFactionPerson(this);
                        }
                    }
                    else if (this.LeaderPossibility)
                    {
                        var list2 = new List<Architecture>();

                        foreach (var architecture in LocationArchitecture.GetClosestArchitectures(40, 80))
                        {
                            if (architecture.BelongedFaction == null && architecture.RecentlyAttacked <= 0)
                            {
                                list2.Add(architecture);
                            }
                        }
                        
                        if (list2.Count > 0)
                        {
                            list2.Sort((a, b) => b.UnitPopulation.CompareTo(a.UnitPopulation));
                            var a = list2[GameObject.Random(list2.Count / 2)];
                            MoveToArchitecture(a);
                            //this.LocationArchitecture.RemoveNoFactionPerson(this);
                        }
                    }
                }
                else
                {
                    if (LocationArchitecture.ClosestArchitectures == null)
                    {
                        LocationArchitecture.GetClosestArchitectures();
                    }

                    if (LocationArchitecture.ClosestArchitectures.Count > 0)
                    {
                        int maxValue = Math.Min(20, LocationArchitecture.ClosestArchitectures.Count);
                        maxValue = GameObject.Random(maxValue);

                        MoveToArchitecture(LocationArchitecture.ClosestArchitectures[maxValue]);
                        //this.LocationArchitecture.RemoveNoFactionPerson(this);
                    }
                }
            }
        }

        public void PreDayEvent()
        {
            this.SetDayInfluence();
        }

        private void ProgressArrivingDays()
        {
            LastOutsideTask = OutsideTask;
            if (this.TaskDays > 0)
            {
                //this.TaskDays--;
                //if ((this.TaskDays == 0) && (this.OutsideTask != OutsideTaskKind.无))
                this.TaskDays -= 1;
                if ((this.TaskDays <= 0) && (this.OutsideTask != OutsideTaskKind.无))
                {
                    if (this.BelongedFaction != null)
                    {
                        this.DoOutsideTask();
                    }
                    else
                    {
                        this.Status = PersonStatus.NoFaction;
                        this.TargetArchitecture = null;
                    }
                }
            }
            if (this.ArrivingDays > 0)
            {
                //this.ArrivingDays--;
                //if ((this.ArrivingDays == 0) && (this.TargetArchitecture != null) && this.Status != PersonStatus.Princess)
                this.ArrivingDays -= 1;
                if ((this.ArrivingDays <= 0) && (this.TargetArchitecture != null) && this.Status != PersonStatus.Princess)
                {
                    this.ReturnedDaySince = 0;
                    if (this.BelongedFaction != null)
                    {
                        if (this.TargetArchitecture.BelongedFaction == this.BelongedFaction)
                        {
                            this.Status = PersonStatus.Normal;
                            if (Session.Current.Scenario.IsCurrentPlayer(this.BelongedFaction) && this.TargetArchitecture.TodayPersonArriveNote == false
                                && this.TargetArchitecture.BelongedSection != null && this.TargetArchitecture.BelongedSection.AIDetail.ID == 0)
                            {
                                this.TargetArchitecture.TodayPersonArriveNote = true;
                                Session.MainGame.mainGameScreen.renwudaodatishi(this, this.TargetArchitecture);
                            }
                            if (this.TargetArchitecture.Mayor == null
                                && this.wasMayor
                                && this.TargetArchitecture.BelongedFaction == this.BelongedFaction
                                && this.TargetArchitecture.OfficeTier >= 0
                                && !this.TargetArchitecture.IsMonarchInCity
                                && this != this.BelongedFaction.Leader)
                            {
                                this.TargetArchitecture.Mayor = this;
                                this.TargetArchitecture.LastOfficeReviewDay = Session.Current.Scenario.Date.DayIndex;
                            }
                            this.wasMayor = false;

                            this.TargetArchitecture = null;
                        }
                        else if (this.TargetArchitecture.BelongedFaction != this.BelongedFaction && this.Status == PersonStatus .Captive) //转移俘虏
                        {
                            
                            this.TargetArchitecture.TodayPersonArriveNote = true;
                            this.TargetArchitecture = null;
                        }
                        else if (this.BelongedFaction.Capital != null)
                        {
                            this.MoveToArchitecture(this.BelongedFaction.Capital);
                        }
                        else   //这种情况在现在的程序中应该不会出现。
                        {
                            this.Status = PersonStatus.NoFaction;
                            this.TargetArchitecture = null;
                        }

                    }
                    else if (this.BelongedFaction == null && this.Status == PersonStatus.Captive) //转移俘虏
                    {
                        
                        this.TargetArchitecture.TodayPersonArriveNote = true;
                        this.TargetArchitecture = null;
                    }
                    else
                    {
                        this.Status = PersonStatus.NoFaction;
                        Session.MainGame.mainGameScreen.NoFactionPersonArrivesAtArchitecture(this, this.TargetArchitecture);
                        this.TargetArchitecture = null;
                    }
                    ExtensionInterface.call("ArrivedAtArchitecture", new Object[] { Session.Current.Scenario, this, this.TargetArchitecture });
                }
                if ((this.ArrivingDays <= 0) && (this.TargetArchitecture == null) && (this.LocationArchitecture != null) && (this.Status == PersonStatus.NoFactionMoving))
                {
                    this.Status = PersonStatus.NoFaction;
                    Session.MainGame.mainGameScreen.NoFactionPersonArrivesAtArchitecture(this, this.LocationArchitecture);
                    ExtensionInterface.call("ArrivedAtArchitecture", new Object[] { Session.Current.Scenario, this, this.LocationArchitecture });
                }
            }
        }

        public void ReceiveTreasure(Treasure treasure)
        {
            Treasures.Add(treasure);
            treasure.BelongedPerson = this;
            ApplyTreasure(treasure);
        }

        public void ReceiveTreasureList(List<Treasure> treasures)
        {
            foreach (var treasure in treasures)
            {
                Treasures.Add(treasure);
                treasure.BelongedPerson = this;
                ApplyTreasure(treasure);
            }
        }

        public void SeasonEvent()
        {
        }

        private void SetDayInfluence()
        {
            this.RewardFinished = false;
        }
        /*
        public void ShowPersonMessage(PersonMessage personMessage)
        {
            bool flag = true;
            if ((this.BelongedFaction != null) && (personMessage is SpyMessage))
            {
                SpyMessage sm = personMessage as SpyMessage;
                Point key = new Point(sm.MessageArchitecture.ID, (int)sm.Kind);
                if (!this.BelongedFaction.SpyMessageCloseList.ContainsKey(key))
                {
                    this.HandleSpyMessage(sm);
                    this.BelongedFaction.SpyMessageCloseList.Add(key, null);
                }
                else
                {
                    flag = false;
                }
            }
            if (flag)
            {
                eventManager.Publish(new ShowMessageEvent(this, personMessage));
            }
        }
        */
         
        public override string ToString()
        {
            return (this.NormalName + " 势力：" + this.Faction + " 所在：" + this.Location);
        }

        public void TryToBeAvailable()
        {
            if (GameObject.GetChance(20) && this.MeetAvailableCondition())
            {
                this.BeAvailable();
            }
        }

        public int Age
        {
            get
            {
                if (!Immortal && Session.GlobalVariables.PersonNaturalDeath == true && Session.Current.Scenario != null && Session.Current.Scenario.Date != null)
                {
                    return Session.Current.Scenario.Date.Year - YearBorn;
                }
                else
                {
                    return 30;
                }
            }
        }

        public string DisplayedAge
        {
            get
            {
                return Session.GlobalVariables.PersonNaturalDeath == true && !this.Immortal ? (Session.Current.Scenario.Date.Year - YearBorn).ToString() : "--";
            }
        }

        public int AgricultureAbility
        {
            get
            {
                if (agricultureAbility > 0) return agricultureAbility;
                agricultureAbility = (int)((this.BaseAgricultureAbility + this.IncrementOfAgricultureAbility) * (1f + this.RateIncrementOfAgricultureAbility));
                return agricultureAbility;
            }
        }

        public int zhenzaiAbility
        {
            get
            {
                return this.Intelligence + 2 * this.Politics;
            }
        }

        public int AgricultureWeighing
        {
            get
            {
                return ((this.AgricultureAbility * (this.MultipleOfAgricultureReputation + this.MultipleOfAgricultureTechniquePoint)) * (1 + (this.InternalNoFundNeeded ? 1 : 0)));
            }
        }

        /// <summary>
        /// 是否活着
        /// </summary>
        [DataMember]
        public bool Alive { get; set; }

        public int AllSkillMerit
        {
            get
            {
                int num = 0;
                foreach (var skill in Skills.Values)
                {
                    num += 5 * skill.Level;
                }
                return num;
            }
        }

        /// <summary>
        /// 野心
        /// </summary>
        [DataMember]
        public int Ambition { get; set; }

        [DataMember]
        public int ArrivingDays { get; set; }

        public int AssassinateAbility
        {
            get
            {
                return this.Strength * 2 + this.Intelligence * 2 + this.Calmness * 20 + this.Braveness * 20;
            }
        }

        /// <summary>
        /// 已出场
        /// </summary>
        [DataMember]
        public bool Available { get; set; }

        [DataMember]
        public int AvailableLocation { get; set; }

        public int AbilitySum
        {
            get
            {
                return this.Command + this.Strength + this.Intelligence + this.Politics + this.Glamour;
            }
        }

        // precomputed values of y = 1.12 / (1+ 69.06e^(-0.428x))
        private static readonly float[] AGE_FACTORS = { 0.0160f, 0.0243f, 0.0369f, 0.0557f, 0.0832f, 0.1227f, 0.1779f, 0.2516f, 0.3446f, 0.4541f, 0.5726f, 0.6900f, 0.7965f, 0.8856f, 0.9552f };
        // 死亡人物展示能力时忽略伤病折扣，保留原始伤病数据供存档使用。
        private float AbilityInjuryFactor => Alive ? InjureRate : 1f;

        private float AbilityAgeFactor
        {
            get
            {
                if (!Session.GlobalVariables.EnableAgeAbilityFactor) return 1;
                if (!this.Alive) return 1;
		        if (this.Trainable) return 1;
                if (this.IsGeneratedChildren) return 1;

                float factor = 1;
                if (this.Age < 0 && !this.IsGeneratedChildren)
                {
                    factor = AGE_FACTORS[0];
                }
                else if (this.Age < Session.GlobalVariables.ChildrenAvailableAge && this.Age < 15 && !this.IsGeneratedChildren)
                {
                    factor = AGE_FACTORS[this.Age];
                }
                else if (this.Age > 60)
                {
                    factor = Math.Max(0.2f, -0.016f * this.Age + 1.96f);
                }

                return factor;
            }
        }

        private float huaiyunAbilityFactor
        {
            get
            {
                if (this.huaiyun)
                {
                    return Math.Min(1, (360 - this.huaiyuntianshu) / 90.0f);
                }
                if (this.huaiyuntianshu < -1)
                {
                    return Math.Min(1, 1 + this.huaiyuntianshu / 180.0f);
                }

                return 1;
            }
        }

        private float huaiyunStrengthFactor
        {
            get
            {
                if (this.huaiyun)
                {
                    return Math.Min(1, (360 - this.huaiyuntianshu) / 180.0f);
                }
                if (this.huaiyuntianshu < -1)
                {
                    return Math.Min(1, 1 + this.huaiyuntianshu / 90.0f);
                }

                return 1;
            }
        }

        private int BaseAgricultureAbility
        {
            get
            {
                return (2 * (this.Politics + this.Glamour));
            }
        }

        public int InheritableCommand => IsGeneratedChildren ? CommandPotential : Command;

        public int InheritableStrength => IsGeneratedChildren ? StrengthPotential : BaseStrength;

        public int InheritableIntelligence => IsGeneratedChildren ? IntelligencePotential : BaseIntelligence;

        public int InheritablePolitics => IsGeneratedChildren ? PoliticsPotential : BasePolitics;

        public int InheritableGlamour => IsGeneratedChildren ? GlamourPotential : BaseGlamour;

        [DataMember]
        public int BaseCommand { get; set; }

        private int BaseCommerceAbility => Intelligence + 2 * Politics + Glamour;

        private int BaseDominationAbility => 2 * Strength + Command + Glamour;

        private int BaseEnduranceAbility => Strength + Command + Intelligence + Politics;

        [DataMember]
        public int BaseGlamour { get; set; }
        //已经没用了
      /*  [DataMember]
        public float BaseImpactRate
        {
            get
            {
                return this.baseImpactRate;
            }
            set
            {
                this.baseImpactRate = value;
            }
        }*/

        [DataMember]
        public int BaseIntelligence { get; set; }

        private int BaseMoraleAbility => Command + Politics + 2 * Glamour;

        [DataMember]
        public int BasePolitics { get; set; }

        private int BaseRecruitmentAbility
        {
            get
            {
                return ((2 * this.Command) + (2 * this.Glamour));
            }
        }

        [DataMember]
        public int BaseStrength { get; set; }

        private int BaseTechnologyAbility
        {
            get
            {
                return (2 * (this.Intelligence + this.Politics));
            }
        }

        private int BaseTrainingAbility
        {
            get
            {
                return ((2 * this.Strength) + (2 * this.Command));
            }
        }

        [DataMember]
        public PersonBornRegion BornRegion { get; set; }

        [DataMember]
        public int BaseBraveness
        {
            get
            {
                return this.braveness;
            }
            set
            {
                this.braveness = value;
            }
        }

        public int Braveness
        {
            get
            {
                return (int)((this.braveness + this.bravenessIncrease) * this.AbilityAgeFactor * this.AbilityInjuryFactor);
            }
            set
            {
                this.braveness = value;
            }
        }

        public List<Person> Brothers { get; set; } = new();

        public string BrotherName => StaticMethods.SaveNameToString(Brothers);

        [DataMember]
        public int BubingExperience
        {
            get
            {
                return (int)(this.bubingExperience);
            }
            set
            {
                this.bubingExperience = value;
            }
        }

        [DataMember]
        public string CalledName { get; set; }

        [DataMember]
        public int BaseCalmness
        {
            get
            {
                return this.calmness;
            }
            set
            {
                this.calmness = value;
            }
        }

        public int Calmness
        {
            get
            {
                return (int)((this.calmness + this.calmnessIncrease) * this.AbilityAgeFactor * this.AbilityInjuryFactor);
            }
            set
            {
                this.calmness = value;
            }
        }

        public int CaptiveAbility
        {
            get
            {
                return (((this.Strength * 3) + (this.Intelligence * 3)) + ((this.Braveness + this.Calmness) * 20));
            }
        }

        public string CharacterString
        {
            get
            {
                return this.Character.Name;
            }
        }

        public string CloseName => string.IsNullOrEmpty(CalledName) ? NormalName : CalledName;

        public string ClosePersonsName => StaticMethods.SaveNameToString(closePersons);

        public int MilitaryTypeSkillMerit(MilitaryType kind)
        {
            int result = 0;
            foreach (var skill in Skills.Values)
            {
                if (skill.Combat && (skill.MilitaryTypeOnly == kind || skill.MilitaryTypeOnly == MilitaryType.Other))
                {
                    result += 5 * skill.Level;
                }
            }
            return result;
        }

        public int MilitaryTypeStuntMerit(MilitaryType kind)
        {
            int result = 0;
            foreach (var stunt in Stunts.Values)
            {
                if (stunt.MilitaryTypeOnly == kind || stunt.MilitaryTypeOnly == MilitaryType.Other)
                {
                    result += 30;
                }
            }
            return result;
        }

        public bool HasMilitaryKindTitle(MilitaryKind kind)
        {
            foreach (Title t in this.Titles)
            {
                if (t.MilitaryKindOnly == kind.ID)
                {
                    return true;
                }
            }
            return false;
        }

        public bool HasMilitaryTypeTitle(MilitaryType kind)
        {
            foreach (Title t in this.Titles)
            {
                if (t.MilitaryTypeOnly == kind || t.MilitaryTypeOnly == MilitaryType.Other)
                {
                    return true;
                }
            }
            return false;
        }

        public int CombatSkillMerit
        {
            get
            {
                int num = 0;
                foreach (var skill in Skills.Values)
                {
                    if (skill.Combat)
                    {
                        num += skill.Merit;
                    }
                }
                return num;
            }
        }

        public int SubOfficerSkillMerit
        {
            get
            {
                int num = 0;
                foreach (var skill in Skills.Values)
                {
                    if (skill.Combat)
                    {
                        num += skill.SubOfficerMerit;
                    }
                }
                return num;
            }
        }

        public int Command => NormalCommand;

        [DataMember]
        public int CommandExperience { get; set; }

        public int CommandFromExperience => ExpAddMthd(CommandExperience, BaseCommand);

        public int CommandLevelUpNeedExp => AttrLevelUpNeedExp(CommandExperience, BaseCommand); 

        public int CommandIncludingExperience => BaseCommand + CommandFromExperience;

        public int CommerceAbility
        {
            get
            {
                if (commerceAbility > 0) return commerceAbility;
                commerceAbility = (int)((this.BaseCommerceAbility + this.IncrementOfCommerceAbility) * (1f + this.RateIncrementOfCommerceAbility));
                return commerceAbility;
            }
        }

        public int CommerceWeighing
        {
            get
            {
                return ((this.CommerceAbility * (this.MultipleOfCommerceReputation + this.MultipleOfCommerceTechniquePoint)) * (1 + (this.InternalNoFundNeeded ? 1 : 0)));
            }
        }

        public int ControversyAbility => Intelligence + Glamour;

        public int ConvinceAbility
        {
            get
            {
                return (int)((this.Glamour * 4) * (1f + this.RateIncrementOfConvince));
            }
        }

        public void SetInformationKind(InformationKind informationKind)
        {
            InformationKindID = informationKind?.ID ?? -1;
        }

        public InformationKind CurrentInformationKind => Session.Current.Scenario.GameCommonData.AllInformationKinds.GetValueOrDefault(InformationKindID);

        [DataMember]
        public PersonDeadReason DeadReason { get; set; }

        public int DestroyAbility
        {
            get
            {
                return (int)(((this.Strength + this.Command) + (this.Intelligence * 2)) * (1f + this.RateIncrementOfDestroy));
            }
        }

        public int DominationAbility
        {
            get
            {
                if (dominationAbility > 0) return dominationAbility;
                dominationAbility = (int)((this.BaseDominationAbility + this.IncrementOfDominationAbility) * (1f + this.RateIncrementOfDominationAbility));
                return dominationAbility;
            }
        }

        public int DominationWeighing
        {
            get
            {
                return ((this.DominationAbility * (this.MultipleOfDominationReputation + this.MultipleOfDominationTechniquePoint)) * (1 + (this.InternalNoFundNeeded ? 1 : 0)));
            }
        }

        public int EnduranceAbility
        {
            get
            {
                if (enduranceAbility > 0) return enduranceAbility;
                enduranceAbility = (int)((this.BaseEnduranceAbility + this.IncrementOfEnduranceAbility) * (1f + this.RateIncrementOfEnduranceAbility));
                return enduranceAbility;
            }
        }

        public int EnduranceWeighing
        {
            get
            {
                return ((this.EnduranceAbility * (this.MultipleOfEnduranceReputation + this.MultipleOfEnduranceTechniquePoint)) * (1 + (this.InternalNoFundNeeded ? 1 : 0)));
            }
        }

        public string Faction => BelongedFaction?.Name ?? "----";

        public Person Father { get; set; }

        public List<Person> GetSiblings()
        {
            var result = new List<Person>();

            foreach (var person in Session.Current.Scenario.AllPersons.Values)
            {
                if ((person.Father == Father && person.Father != null) || (person.Mother == Mother && person.Mother != null))
                {
                    result.Add(person);
                }
            }

            result.Sort((a, b) => b.Age.CompareTo(a.Age));
            return result;
        }

        public int TitleMerit
        {
            get
            {
                int result = 0;
                foreach (Title t in this.Titles)
                {
                    result += t.Merit;
                }
                return result;
            }
        }

        public int TitleFightingMerit
        {
            get
            {
                int result = 0;
                foreach (Title t in this.Titles)
                {
                    result += t.FightingMerit;
                }
                return result;
            }
        }

        public int TitleSubofficerMerit
        {
            get
            {
                int result = 0;
                foreach (Title t in this.Titles)
                {
                    result += t.SubOfficerMerit;
                }
                return result;
            }
        }

        public int TitleInheritableMerit
        {
            get
            {
                int result = 0;
                var allTitles = Session.Current.Scenario.GameCommonData.AllTitles.Values;
                foreach (Title t in this.Titles)
                {
                    if (t.Kind.IsInheritable(allTitles))
                    {
                        result += t.Merit;
                    }
                }
                return result;
            }
        }

        public int FightingForce
        {
            get
            {
                return (int)(
                    (this.Strength * (1 - Session.GlobalVariables.LeadershipOffenceRate) + this.Command * (Session.GlobalVariables.LeadershipOffenceRate + 1)
                    + (this.Intelligence * 0.5)) *
                    (100 + this.TitleFightingMerit
                    + this.TreasureMerit + this.CombatSkillMerit + Math.Pow(Stunts.Count, 0.3) * 30));
            }
        }

        public int SubFightingForce
        {
            get
            {
                return (int)((this.Strength * 0.25 + this.Command * 0.25 + this.Intelligence * 2.5) *
                    (100 + this.TitleSubofficerMerit
                    + this.TreasureMerit + this.SubOfficerSkillMerit));
            }
        }

        public int FightingNumber
        {
            get
            {
                return (((this.Strength * 2) + (this.Command * 2)) + this.Intelligence);
            }
        }

      /*  [DataMember]//已无用
        public PersonForm Form
        {
            get
            {
                return this.form;
            }
            set
            {
                this.form = value;
            }
        }

        public float FormRate
        {
            get
            {
                switch (this.form)
                {
                    case PersonForm.好:
                        return (1f + this.ImpactRateOfGoodForm);

                    case PersonForm.中:
                        return 1f;

                    case PersonForm.差:
                        return (1f - this.ImpactRateOfBadForm);
                }
                return 1f;
            }
        }*/

        [DataMember]
        public int Generation { get; set; }

        [DataMember]
        public string GivenName { get; set; }

        public int Glamour => NormalGlamour;

        [DataMember]
        public int GlamourExperience
        {
            get
            {
                return (int)(this.glamourExperience);
            }
            set
            {
                this.glamourExperience = value;
            }
        }

        public int GlamourLevelUpNeedExp
        {
            get
            {
                return this.AttrLevelUpNeedExp(this.GlamourExperience, this.BaseGlamour); 
            }
        }

        public int GlamourFromExperience
        {
            get
            {
                //return (int)Math.Pow(this.GlamourExperience / 0x3e8, 0.9);
                return this.ExpAddMthd(GlamourExperience, this.BaseGlamour);
            }
        }

        public int GlamourIncludingExperience
        {
            get
            {
                return (this.BaseGlamour + this.GlamourFromExperience);
            }
        }

        public int GossipAbility
        {
            get
            {
                return (int)(((this.Politics * 2) + (this.Glamour * 2)) * (1f + this.RateIncrementOfGossip));
            }
        }

        public int JailBreakAbility
        {
            get
            {
                return (int)(this.CaptiveAbility * (1f + this.RateIncrementOfJailBreakAbility));
            }
        }

        public bool HasLeaderValidTitle
        {
            get
            {
                foreach (var title in Titles)
                {
                    foreach(var influence in title.Influences.Values)
                    {
                        if (influence.TroopLeaderValid) return true;
                    }
                }
                return false;
            }
        }

        public bool HasSubofficerValidTitle
        {
            get
            {
                foreach (Title t in this.Titles)
                {
                    foreach (var influence in t.Influences.Values)
                    {
                        if (influence.Kind.Type == InfluenceType.Combat || influence.Kind.Type == InfluenceType.ArchitectureCombat)
                        {
                            return true;
                        }
                    }
                }
                return false;
            }
        }

        /*
        public bool HasGuanzhi()
        {
            return this.Guanzhis.Count > 0;
        }
        */

        public bool HasTitle()
        {
           /* if (this.Titles.Count > 0)
            {
                return true;
            }
            return false;
            */
            return this.Titles != null;
        }

        public bool HasSkill(int id)
        {
            return Skills.ContainsKey(id);
        }

        public bool HasStunt(int id)
        {
            return Stunts.ContainsKey(id);
        }

        public void AddStunt(Stunt stunt)
        {
            Stunts.TryAdd(stunt.ID, stunt);
        }

        public String TitleName(int kind)
        {
            foreach (Title t in this.Titles)
            {
                if (t.Kind.ID == kind)
                {
                    return t.Level + "级「" + t.Name + "」";
                }
            }
            return "";
        }
        /*
        public String GuanzhiName(int kind)
        {
            foreach (Guanzhi g in this.Guanzhis)
            {
                if (g.Kind.ID == kind)
                {
                    return g.Level + "级「" + g.Name + "」";
                }
            }
            return "";
        }
        */

        public String StudyableSkillList
        {
            get
            {
                var skills = GetStudySkillList();
                return skills.Count + "个：" + string.Join("、", skills.Select(s => s.Name));
            }
        }

        public String StudyableStuntList
        {
            get
            {
                var stunts = GetStudyStuntList();
                return stunts.Count + "个：" + string.Join("、", stunts.Select(s => s.Name));
            }
        }

        public bool HasLearnableSkill
        {
            get
            {
                if (Session.Current.Scenario.GameCommonData.AllSkills.Count > this.SkillCount)
                {
                    foreach (var skill in Session.Current.Scenario.GameCommonData.AllSkills.Values)
                    {
                        if (!HasSkill(skill.ID) && skill.CanLearn(this))
                        {
                            return true;
                        }
                    }
                }
                return false;
            }
        }

        public bool HasLearnableStunt
        {
            get
            {
                foreach (var stunt in Session.Current.Scenario.GameCommonData.AllStunts.Values)
                {
                    if (!HasStunt(stunt.ID) && stunt.IsLearnable(this))
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public bool HasLearnableTitle
        {
            get
            {
                var studyable = Session.Current.Scenario.GetStudyableTitles();
                for (int i = 0; i < studyable.Count; i++)
                {
                    var title = studyable[i];
                    if (!RealTitles.Contains(title) && title.CanLearn(this))
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        private List<Title> higherLevelLearnableTitle = null;
        public List<Title> HigherLevelLearnableTitle
        {
            get
            {
                if (higherLevelLearnableTitle != null)
                {
                    return higherLevelLearnableTitle;
                }
                var result = new List<Title>();
                var minOwnedLevelByKind = new Dictionary<TitleKind, int>();
                foreach (Title t in this.Titles)
                {
                    if (!minOwnedLevelByKind.TryGetValue(t.Kind, out int cur) || t.Level < cur)
                    {
                        minOwnedLevelByKind[t.Kind] = t.Level;
                    }
                }

                var studyable = Session.Current.Scenario.GetStudyableTitles();
                for (int i = 0; i < studyable.Count; i++)
                {
                    var candidate = studyable[i];
                    if (!minOwnedLevelByKind.TryGetValue(candidate.Kind, out int ownedMinLevel) || candidate.Level > ownedMinLevel)
                    {
                        if (candidate.CanLearn(this))
                        {
                            result.Add(candidate);
                        }
                    }
                }
                higherLevelLearnableTitle = result;
                return result;
            }
        }

        [DataMember]
        public int Ideal
        {
            get
            {
                return ideal;
            }
            set
            {
                ideal = Math.Clamp(value, 0, 150);;
            }
        }

        [DataMember]
        public int IdealTendencyIDString { get; set; }

        public string IdealTendencyString => IdealTendency?.Name ?? "----";

      /*  [DataMember]//已无用
        public float ImpactRateOfBadForm
        {
            get
            {
                return (this.impactRateOfBadForm + (this.BaseImpactRate * this.InfluenceRateOfBadForm));
            }
            set
            {
                this.impactRateOfGoodForm = value;
            }
        }

        [DataMember]
        public float ImpactRateOfGoodForm
        {
            get
            {
                return (this.impactRateOfGoodForm + (this.BaseImpactRate * this.InfluenceRateOfGoodForm));
            }
            set
            {
                this.impactRateOfGoodForm = value;
            }
        }*/

        public int InformationAbility
        {
            get
            {
                //return this.RadiusIncrementOfInformation;
                return ((this.Intelligence * 2) + this.Glamour);

            }
        }

        [DataMember]
        public int InformationKindID { get; set; }

        public int InstigateAbility
        {
            get
            {
                return (int)(((this.Intelligence * 2) + (this.Glamour * 2)) * (1f + this.RateIncrementOfInstigate));
            }
        }

        public int Intelligence => NormalIntelligence;

        [DataMember]
        public int IntelligenceExperience
        {
            get
            {
                return (int)(this.intelligenceExperience);
            }
            set
            {
                this.intelligenceExperience = value;
            }
        }

        public int IntelligenceFromExperience
        {
            get
            {
                //return (int) Math.Pow(this.IntelligenceExperience / 0x3e8, 0.9);
                return this.ExpAddMthd(IntelligenceExperience, this.BaseIntelligence);
            }
        }

        public int IntelligenceIncludingExperience
        {
            get
            {
                return (this.BaseIntelligence + this.IntelligenceFromExperience);
            }
        }

        public int IntelligenceLevelUpNeedExp
        {
            get
            {
                return this.AttrLevelUpNeedExp(this.IntelligenceExperience, this.BaseIntelligence);
            }
        }

        [DataMember]
        public int InternalExperience
        {
            get
            {
                return (int)(this.internalExperience);
            }
            set
            {
                this.internalExperience = value;
            }
        }

        public bool IsCaptive => BelongedCaptive != null;

        [DataMember]
        public bool LeaderPossibility { get; set; }

        public bool SameLocationAs(Person person)
        {
            var result = (LocationArchitecture != null && LocationArchitecture == person.LocationArchitecture) 
                         || (LocationTroop != null && LocationTroop == person.LocationTroop) 
                         || (Status == PersonStatus.Princess && BelongedArchitecture == person.LocationArchitecture) 
                         || (person.Status == PersonStatus.Princess && person.BelongedArchitecture == LocationArchitecture);

            return result;
        }

        public string Location
        {
            get
            {
                if (this.IsCaptive)
                {
                    return "俘虏";
                }
                if (this.LocationArchitecture != null)
                {
                    return this.LocationArchitecture.Name;
                }
                if (this.TargetArchitecture != null)
                {
                    return this.TargetArchitecture.Name;
                }
                if (this.LocationTroop != null)
                {
                    return this.LocationTroop.DisplayName;
                }
                return "----";
            }
        }

        public int Loyalty
        {
            get
            {
                if (this.BelongedFaction != null)
                {
                    if (this == this.BelongedFaction.Leader) return 999;

                    if (this.NvGuan && this.NvGuanFollower(false, null)?.BelongedFaction == this.BelongedFaction) return 999;

                    float v = 100;

                    if (this.Status == PersonStatus.Captive)
                    {
                        v -= (4 - this.PersonalLoyalty) * 5;
                    }

                    v += (this.PersonalLoyalty - 2) * 15;
                    v -= (this.Ambition - 2) * 5;

                    if (Session.Current.Scenario.GameCommonData.AllOfficialTitleKinds.TryGetValue(BelongedFaction.guanjue, out var officialTitleKind))
                    {
                        v += officialTitleKind.Loyalty;
                    }

                    v += Math.Min(20, this.ServedYears / 2);

                    if (this.LocationArchitecture != null)
                    {
                        v += this.LocationArchitecture.InfluenceIncrementOfLoyalty;
                    }

                    if (this.BelongedFaction.Leader != null)
                    {
                        if (this.BelongedFaction.Leader.Status == PersonStatus.Captive)
                        {
                            v -= 10 + (4 - this.PersonalLoyalty);
                        }
                        else
                        {
                            v += (this.BelongedFaction.Leader.Glamour - 50) / 50 * 10;
                        }
                        v += Person.GetIdealAttraction(this.BelongedFaction.Leader, this, 0.5f);
                    }
                    if (this.BelongedArchitecture != null)
                    {
                        if (this.BelongedArchitecture.Mayor != null)
                        {
                            if (this.BelongedArchitecture.Mayor.Status == PersonStatus.Captive)
                            {
                                v -= 5 + (4 - this.PersonalLoyalty) / 2;
                            }
                            else
                            {
                                v += (int)((this.BelongedArchitecture.Mayor.Glamour - 50) / 50.0f * 5 * this.BelongedArchitecture.GovernorOnDutyFactor);
                            }
                        }
                        else if (this.BelongedArchitecture.IsMissingRequiredGovernor)
                        {
                            v -= this.BelongedArchitecture.OfficeTierConfig.NoGovernorLoyaltyPenalty;
                        }

                        this.BelongedArchitecture.GetStateGovernorAura(out _, out _, out int stateLoyaltyAura, out _);
                        v += stateLoyaltyAura;
                    }

                    v += this.MaxTreasureValue / 4.0f;

                    if (this.BelongedArchitecture != null)
                    {
                        if (this.BelongedArchitecture.Mayor == this)
                        {
                            v += this.Ambition * 3;
                        }
                        else if (this.BelongedArchitecture.CivilDeputy == this)
                        {
                            v += (int)Math.Round(this.Ambition * Architecture.CityOfficeSettings.CivilDeputy.AmbitionLoyaltyMultiplier);
                        }
                        else if (this.BelongedArchitecture.MilitaryDeputy == this)
                        {
                            v += (int)Math.Round(this.Ambition * Architecture.CityOfficeSettings.MilitaryDeputy.AmbitionLoyaltyMultiplier);
                        }
                    }

                    if (this.PersonalLoyalty >= 2 && this.BelongedFaction.IsAlien)
                    {
                        v -= (this.PersonalLoyalty - 1) * 10;
                    }

                    if (this.marriageGranter == this.BelongedFaction.Leader && this.Spouse != null)
                    {
                        if (this.Spouse.HasStrainTo(this.BelongedFaction.Leader))
                        {
                            v += 10;
                        }
                        if (this.Spouse.HasCloseStrainTo(this.BelongedFaction.Leader))
                        {
                            v += 10;
                        }
                    }

                    if (this.Spouse != null && this.Spouse.BelongedFaction == this.BelongedFaction)
                    {
                        v += 10;
                    }

                    foreach (var brother in Brothers)
                    {
                        if (brother.BelongedFaction == BelongedFaction)
                        {
                            v += 10;
                        }
                    }
                   
                    if (this.Father != null && this.Father.BelongedFactionWithPrincess == this.BelongedFactionWithPrincess)
                    {
                        v += this.Father.childrenLoyalty;
                    }
                    if (this.Mother != null && this.Mother.BelongedFactionWithPrincess == this.BelongedFactionWithPrincess)
                    {
                        v += this.Mother.childrenLoyalty;
                    }

                    if (this.Hates(this.BelongedFaction.Leader))
                    {
                        v -= 100;
                    }
                    else if (this.Closes(this.BelongedFaction.Leader))
                    {
                        v += 10;
                    }
                    else if (Brothers.Contains(BelongedFaction.Leader))
                    {
                        v += 50;
                    }

                    v += Math.Max(-200, TempLoyaltyChange);

                    v = Math.Max(0, v);

                    return (int) v;
                }
                return 0;
            }
        }

        public int Merit
        {
            get
            {
                return (int)((this.Strength + this.Command + this.Intelligence + this.Politics + this.Glamour) *
                    (100 + this.TitleMerit + this.AllSkillMerit + this.TreasureMerit + Math.Pow(Stunts.Count, 0.3) * 30));
            }
        }

        public int UnalteredUntiredMerit
        {
            get
            {
                return (this.UntiredStrength + this.UntiredCommand + this.UntiredIntelligence + this.UntiredPolitics + this.UntiredGlamour) *
                        (100 + this.TitleInheritableMerit + this.AllSkillMerit);
            }
        }


        public int UntiredMerit
        {
            get
            {
                if (this.BelongedFaction != null && this == this.BelongedFaction.Leader) //君身价公式
                {
                    return ((this.UntiredStrength + this.UntiredCommand + this.UntiredIntelligence + this.UntiredPolitics + this.UntiredGlamour) *
                    (100 + this.TitleInheritableMerit + this.AllSkillMerit)) * 2;
                }
                else if (this.BelongedFaction != null && this == this.BelongedFaction.Prince) //储君身价公式
                {
                    return ((this.UntiredStrength + this.UntiredCommand + this.UntiredIntelligence + this.UntiredPolitics + this.UntiredGlamour) *
                    (100 + this.TitleInheritableMerit + this.AllSkillMerit)) * 3 / 2;
                }
                else
                {

                    return (this.UntiredStrength + this.UntiredCommand + this.UntiredIntelligence + this.UntiredPolitics + this.UntiredGlamour) *
                        (100 + this.TitleInheritableMerit + this.AllSkillMerit);
                }
            }
        }

        public int MoraleAbility
        {
            get
            {
                if (moraleAbility > 0) return moraleAbility;
                moraleAbility = (int)((this.BaseMoraleAbility + this.IncrementOfMoraleAbility) * (1f + this.RateIncrementOfMoraleAbility));
                return moraleAbility;
            }
        }

        public int MoraleWeighing
        {
            get
            {
                return ((this.MoraleAbility * (this.MultipleOfMoraleReputation + this.MultipleOfMoraleTechniquePoint)) * (1 + (this.InternalNoFundNeeded ? 1 : 0)));
            }
        }

        public Person Mother { get; set; }

        public new string Name => NormalName;

        public int NonFightingNumber => Intelligence + Politics * 2 + Glamour * 2;

        public int NormalAgricultureAbility
        {
            get
            {
                return (int)(((2 * (this.NormalPolitics + this.NormalGlamour)) + this.IncrementOfAgricultureAbility) * (1f + this.RateIncrementOfAgricultureAbility));
            }
        }

        private double TirednessRate => TirednessFactor * AbilityAgeFactor * RelationAbilityFactor * huaiyunAbilityFactor * AbilityInjuryFactor;

        public int NormalCommand
        {
            get
            {
                var command = (CommandIncludingExperience + InfluenceIncrementOfCommand) * InfluenceRateOfCommand;
                command = Math.Min(command, Session.GlobalVariables.MaxAbility);
                return (int)(command * TirednessRate);
            }
        }

        public int UntiredCommand
        {
            get
            {
                var command = (CommandIncludingExperience + InfluenceIncrementOfCommand) * InfluenceRateOfCommand;
                command = Math.Min(command, Session.GlobalVariables.MaxAbility);
                return (int)(command * AbilityAgeFactor);
            }
        }

        public int NormalCommerceAbility
        {
            get
            {
                return (int)((((this.NormalIntelligence + (2 * this.NormalPolitics)) + this.NormalGlamour) + this.IncrementOfCommerceAbility) * (1f + this.RateIncrementOfCommerceAbility));
            }
        }

        public int NormalDominationAbility
        {
            get
            {
                return (int)(((((2 * this.NormalStrength) + this.NormalCommand) + this.NormalGlamour) + this.IncrementOfDominationAbility) * (1f + this.RateIncrementOfDominationAbility));
            }
        }

        public int NormalEnduranceAbility
        {
            get
            {
                return (int)(((((this.NormalStrength + this.NormalCommand) + this.NormalIntelligence) + this.NormalPolitics) + this.IncrementOfEnduranceAbility) * (1f + this.RateIncrementOfEnduranceAbility));
            }
        }

        public int NormalGlamour
        {
            get
            {
                return (int)(Math.Min((int)((this.GlamourIncludingExperience + this.InfluenceIncrementOfGlamour) * this.InfluenceRateOfGlamour), Session.GlobalVariables.MaxAbility) * this.TirednessFactor * this.AbilityAgeFactor * this.RelationAbilityFactor * this.huaiyunAbilityFactor * this.AbilityInjuryFactor);
            }
        }

        public int UntiredGlamour
        {
            get
            {
                return (int)(Math.Min((int)((this.GlamourIncludingExperience + this.InfluenceIncrementOfGlamour) * this.InfluenceRateOfGlamour), Session.GlobalVariables.MaxAbility) * this.AbilityAgeFactor);
            }
        }

        public int NormalIntelligence
        {
            get
            {
                return (int)(Math.Min((int)((this.IntelligenceIncludingExperience + this.InfluenceIncrementOfIntelligence) * this.InfluenceRateOfIntelligence), Session.GlobalVariables.MaxAbility) * this.TirednessFactor * this.AbilityAgeFactor * this.RelationAbilityFactor * this.huaiyunAbilityFactor * this.AbilityInjuryFactor);
            }
        }

        public int UntiredIntelligence
        {
            get
            {
                return (int)(Math.Min((int)((this.IntelligenceIncludingExperience + this.InfluenceIncrementOfIntelligence) * this.InfluenceRateOfIntelligence), Session.GlobalVariables.MaxAbility) * this.AbilityAgeFactor);
            }
        }

        public int NormalMoraleAbility
        {
            get
            {
                return (int)((((this.NormalCommand + this.NormalPolitics) + (2 * this.NormalGlamour)) + this.IncrementOfMoraleAbility) * (1f + this.RateIncrementOfMoraleAbility));
            }
        }

        public string NormalName => SurName + GivenName;

        public int NormalPolitics
        {
            get
            {
                var politics = (PoliticsIncludingExperience + InfluenceIncrementOfPolitics) * InfluenceRateOfPolitics;

                politics = Math.Min(politics, Session.GlobalVariables.MaxAbility);

                return (int)(politics * TirednessFactor * AbilityAgeFactor * RelationAbilityFactor * huaiyunAbilityFactor * AbilityInjuryFactor);
            }
        }

        public int UntiredPolitics
        {
            get
            {
                return (int)(Math.Min((int)((this.PoliticsIncludingExperience + this.InfluenceIncrementOfPolitics) * this.InfluenceRateOfPolitics), Session.GlobalVariables.MaxAbility) * this.AbilityAgeFactor);
            }
        }

        public int NormalRecruitmentAbility
        {
            get
            {
                return (int)((((2 * this.NormalCommand) + (2 * this.NormalGlamour)) + this.IncrementOfRecruitmentAbility) * (1f + this.RateIncrementOfRecruitmentAbility));
            }
        }

        public int NormalStrength
        {
            get
            {
                var strength = (StrengthIncludingExperience + InfluenceIncrementOfStrength) * InfluenceRateOfStrength;

                strength = Math.Min(strength, Session.GlobalVariables.MaxAbility);

                return (int)(strength * TirednessFactor * AbilityAgeFactor * RelationAbilityFactor * huaiyunStrengthFactor * AbilityInjuryFactor);
            }
        }

        //[Breamask]单挑用的武力数值，不含有义兄弟加成RelationAbilityFactor
        public int ChallengeStrength
        {
            get
            {
                return (int)(Math.Min((int)((this.StrengthIncludingExperience + this.InfluenceIncrementOfStrength) * this.InfluenceRateOfStrength), Session.GlobalVariables.MaxAbility) * this.TirednessFactor * this.AbilityAgeFactor * this.huaiyunStrengthFactor * this.AbilityInjuryFactor);
            }
        }


        public int UntiredStrength
        {
            get
            {
                var strength = (StrengthIncludingExperience + InfluenceIncrementOfStrength) * InfluenceRateOfStrength;

                strength = Math.Min(strength, Session.GlobalVariables.MaxAbility);

                return (int)(strength * AbilityAgeFactor);
            }
        }

        public int NormalTechnologyAbility
        {
            get
            {
                return (int)(((2 * (this.NormalIntelligence + this.NormalPolitics)) + this.IncrementOfTechnologyAbility) * (1f + this.RateIncrementOfTechnologyAbility));
            }
        }

        public int NormalTrainingAbility
        {
            get
            {
                return (int)((((2 * this.NormalStrength) + (2 * this.NormalCommand)) + this.IncrementOfTrainingAbility) * (1f + this.RateIncrementOfTrainingAbility));
            }
        }

        [DataMember]
        public int NubingExperience
        {
            get
            {
                return (int)(this.nubingExperience);
            }
            set
            {
                this.nubingExperience = value;
            }
        }

        [DataMember]
        public List<int> JoinFactionID { get; set; }

        [DataMember]
        public Dictionary<int, int> ProhibitedFactionID { get; set; } = new();

        [DataMember]
        public Point? OutsideDestination { get; set; }

        [DataMember]
        public OutsideTaskKind OutsideTask { get; set; }

        // 外交任务出发时的目标势力ID，到达时用于判断目的地是否已易主；-1表示未记录
        [DataMember]
        public int DiplomaticTargetFactionID { get; set; } = -1;

        // 谈判使者带着的已谈成条款，到达对方都城时交割；不在谈判途中为null
        public DiplomacyDealConfig DiplomacyDeal { get; set; }

        public string OutsideTaskDaysString => TaskDays > 0 ? $"{TaskDays * Session.Parameters.DayInTurn}天" : "----";

        public string OutsideTaskString => OutsideTask != OutsideTaskKind.无 ? OutsideTask.ToString() : "----";

        [DataMember]
        public int PersonalLoyalty { get; set; }

        /// <summary>
        /// 获取默认头像
        /// </summary>
        /// <returns></returns>
        public PortraitDefaultType GetPortraitDefaultType()
        {
            // 女性
            if (Sex) return PortraitDefaultType.Female;
            
            // 文官 or 武官
            if (BaseIntelligence + BasePolitics > BaseStrength + BaseCommand)
            {
                return PortraitDefaultType.Civilian;
            }
            else
            {
                return PortraitDefaultType.Military;
            }
        }

        [DataMember]
        public int PictureIndex { get; set; }

        public int Politics => NormalPolitics;

        [DataMember]
        public int PoliticsExperience
        {
            get
            {
                return (int)(this.politicsExperience);
            }
            set
            {
                this.politicsExperience = value;
            }
        }

        public int PoliticsFromExperience
        {
            get
            {
                //return (int)Math.Pow(this.PoliticsExperience / 0x3e8, 0.9);
                return this.ExpAddMthd(PoliticsExperience, this.BasePolitics);
            }
        }

        public int PoliticsIncludingExperience => BasePolitics + PoliticsFromExperience;

        public int PoliticsLevelUpNeedExp => AttrLevelUpNeedExp(PoliticsExperience, BasePolitics);

        //public Texture2D Portrait
        //{
        //    get
        //    {
        //        Texture2D result = Session.Current.Scenario.GetPortrait(this.PictureIndex);
        //        if (this.Age >= 50)
        //        {
        //            result = Session.Current.Scenario.GetPortrait(this.PictureIndex + 0.5f);
        //        }

        //        if (this.Age <= 20)
        //        {
        //            result = Session.Current.Scenario.GetPortrait(this.PictureIndex + 0.2f);
        //        }
        //        return result == null ? Session.Current.Scenario.GetPortrait(9999) : result;
        //    }
        //}

        public Point Position
        {
            get
            {
                if (this.IsCaptive)
                {
                    if (this.BelongedCaptive.LocationArchitecture != null)
                    {
                        return this.BelongedCaptive.LocationArchitecture.Position;
                    }
                    if (this.BelongedCaptive.LocationTroop != null)
                    {
                        return this.BelongedCaptive.LocationTroop.Position;
                    }
                    return this.BelongedCaptive.BelongedFaction.Capital.Position;
                }
                if (this.LocationTroop != null)
                {
                    return this.LocationTroop.Position;
                }
                if (this.LocationArchitecture != null)
                {
                    return this.LocationArchitecture.Position;
                }
                if (this.TargetArchitecture != null)
                {
                    return this.TargetArchitecture.Position;
                }
                if (this.Father != null)
                {
                    return this.Father.Position;
                }
                if (this.Mother != null)
                {
                    return this.Mother.Position;
                }
                return Point.Zero;
            }
        }

        [DataMember]
        public int QibingExperience
        {
            get
            {
                return (int)(this.qibingExperience);
            }
            set
            {
                this.qibingExperience = value;
            }
        }

        [DataMember]
        public int QixieExperience
        {
            get
            {
                return (int)(this.qixieExperience);
            }
            set
            {
                this.qixieExperience = value;
            }
        }

        [DataMember]
        public PersonQualification Qualification { get; set; }

        public string RealDestinationString => LocationTroop?.RealDestinationString ?? "----";

        public int RecruitmentAbility
        {
            get
            {
                return (int)((BaseRecruitmentAbility + IncrementOfRecruitmentAbility) * (1 + RateIncrementOfRecruitmentAbility));
            }
        }

        public void RecruitMilitary(Military m)
        {
            
            if (this.recruitmentMilitary != null)
            {
                this.recruitmentMilitary.StopRecruitment();
            }
            m.StopRecruitment();
            this.WorkKind = ArchitectureWorkKind.补充;
            this.RecruitmentMilitary = m;
            m.RecruitmentPerson = this;
        }

        public Military RecruitmentMilitary
        {
            get
            {
                return this.recruitmentMilitary;
            }
            set
            {
                if (value != null && value.RecruitmentPerson != null)
                {
                    value.RecruitmentPerson.WorkKind = ArchitectureWorkKind.无;
                }
                this.recruitmentMilitary = value;
            }
        }

        public int RecruitmentWeighing
        {
            get
            {
                return (this.RecruitmentAbility * (this.MultipleOfRecruitmentReputation + this.MultipleOfRecruitmentTechniquePoint));
            }
        }

        /// <summary>
        /// 名声
        /// </summary>
        [DataMember]
        public int Reputation { get; set; }

        public string RespectfulName => string.IsNullOrEmpty(CalledName) ? NormalName : SurName + CalledName;

        [DataMember]
        public int RoutCount { get; set; }

        [DataMember]
        public int RoutedCount { get; set; }

        public int SearchAbility
        {
            get
            {
                return (int)(((Intelligence + Politics) + Glamour * 2) * (1 + RateIncrementOfSearch));
            }
        }

        public string SectionString
        {
            get
            {
                if (this.BelongedFaction != null)
                {
                    if (this.IsCaptive)
                    {
                        return "----";
                    }
                    if (this.LocationArchitecture != null)
                    {
                        return this.LocationArchitecture.SectionString;
                    }
                    if (this.TargetArchitecture != null)
                    {
                        return this.TargetArchitecture.SectionString;
                    }
                    if (this.LocationTroop != null)
                    {
                        if ((this.LocationTroop.StartingArchitecture != null) && (this.LocationTroop.StartingArchitecture.BelongedFaction == this.BelongedFaction))
                        {
                            return this.LocationTroop.StartingArchitecture.SectionString;
                        }
                        return "----";
                    }
                }
                return "----";
            }
        }

        [DataMember]
        public bool Sex { get; set; }

        public string SexString => Sex ? "女" : "男";

        [DataMember]
        public int ShuijunExperience
        {
            get
            {
                return (int)(this.shuijunExperience);
            }
            set
            {
                this.shuijunExperience = value;
            }
        }

        public int SkillCount => Skills.Count;

        //public Texture2D SmallPortrait
        //{
        //    get
        //    {
        //        Texture2D result = Session.Current.Scenario.GetSmallPortrait(this.PictureIndex);
        //        if (this.Age >= 50)
        //        {
        //            result = Session.Current.Scenario.GetSmallPortrait(this.PictureIndex + 0.5f);
        //        }
        //        if (this.Age <= 20)
        //        {
        //            result = Session.Current.Scenario.GetSmallPortrait(this.PictureIndex + 0.2f);
        //        }
        //        return result == null ? Session.Current.Scenario.GetSmallPortrait(9999) : result;
        //    }
        //}

        //public Texture2D TroopPortrait
        //{
        //    get
        //    {
        //        Texture2D result = Session.Current.Scenario.GetTroopPortrait(this.PictureIndex);
        //        if (this.Age >= 50)
        //        {
        //            result = Session.Current.Scenario.GetTroopPortrait(this.PictureIndex + 0.5f);
        //        }
        //        if (this.Age <= 20)
        //        {
        //            result = Session.Current.Scenario.GetTroopPortrait(this.PictureIndex + 0.2f);
        //        }
        //        return result == null ? Session.Current.Scenario.GetTroopPortrait(9999) : result;
        //    }
        //}

        //public Texture2D FullPortrait
        //{
        //    get
        //    {
        //        Texture2D result = Session.Current.Scenario.GetFullPortrait(this.PictureIndex);
        //        if (this.Age >= 50)
        //        {
        //            result = Session.Current.Scenario.GetFullPortrait(this.PictureIndex + 0.5f);
        //        }
        //        if (this.Age <= 20)
        //        {
        //            result = Session.Current.Scenario.GetFullPortrait(this.PictureIndex + 0.2f);
        //        }
        //        return result == null ? Session.Current.Scenario.GetFullPortrait(9999) : result;
        //    }
        //}

        /// <summary>
        /// 配偶
        /// </summary>
        public Person Spouse { get; set; }

        public int SpyAbility => Strength + Intelligence * 2 + Glamour;

        public int SpyDays => IncrementOfSpyDays + 80 + SpyAbility / 10;

        /// <summary>
        /// 血缘
        /// </summary>
        [DataMember]
        public int Strain { get; set; }

        [DataMember]
        public int StratagemExperience
        {
            get
            {
                return (int)(this.stratagemExperience);
            }
            set
            {
                this.stratagemExperience = value;
            }
        }

        [DataMember]
        public PersonStrategyTendency StrategyTendency
        {
            get
            {
                return Session.GlobalVariables.IgnoreStrategyTendency ? PersonStrategyTendency.统一全国 : this.strategyTendency;
            }
            set
            {
                this.strategyTendency = value;
            }
        }

        public int Strength => NormalStrength;

        [DataMember]
        public int StrengthExperience
        {
            get
            {
                return (int)(this.strengthExperience);
            }
            set
            {
                this.strengthExperience = value;
            }
        }

        public int StrengthFromExperience
        {
            get
            {
                //return  (int) Math.Pow(this.StrengthExperience / 0x3e8, 0.9);
                return this.ExpAddMthd(StrengthExperience, this.BaseStrength);
            }
        }

        public int StrengthIncludingExperience => BaseStrength + StrengthFromExperience;

        public int StrengthLevelUpNeedExp
        {
            get
            {
                return this.AttrLevelUpNeedExp(this.StrengthExperience, this.BaseStrength); 
            }
        }

        private int ExpAddMthd(int ExperienceNow, int BaseAttribute)
        {
            int num = 0;
            while (true)
            {
                int diff = BaseAttribute + num - 50;
                int cost = diff * diff + 10 * BaseAttribute + 500;

                if (ExperienceNow < cost)
                    break;

                ExperienceNow -= cost;
                BaseAttribute++;
                num++;
            }
            return num;
        }

        private int AttrLevelUpNeedExp(int ExperienceNow, int BaseAttribute)
        {
            // 每级消耗要和ExpAddMthd保持一致，否则显示的升级经验和实际升级对不上
            int num = 0;
            int remaining = ExperienceNow;
            while (true)
            {
                int diff = BaseAttribute + num - 50;
                int cost = diff * diff + 10 * BaseAttribute + 500;

                if (remaining < cost)
                    return ExperienceNow - remaining + cost;

                remaining -= cost;
                BaseAttribute++;
                num++;
            }
        }


        [DataMember]
        public string SurName { get; set; }

        [DataMember]
        public int TacticsExperience
        {
            get
            {
                return (int)(this.tacticsExperience);
            }
            set
            {
                this.tacticsExperience = value;
            }
        }

        public string TargetString => LocationTroop?.TargetString ?? "----";

        [DataMember]
        public int TaskDays { get; set; }

        public int TechnologyAbility
        {
            get
            {
                if (technologyAbility > 0) return technologyAbility;
                technologyAbility = (int)((this.BaseTechnologyAbility + this.IncrementOfTechnologyAbility) * (1f + this.RateIncrementOfTechnologyAbility));
                return technologyAbility;
            }
        }

        public int TechnologyWeighing
        {
            get
            {
                return ((this.TechnologyAbility * (this.MultipleOfTechnologyReputation + this.MultipleOfTechnologyTechniquePoint)) * (1 + (this.InternalNoFundNeeded ? 1 : 0)));
            }
        }

        public int TrainingAbility
        {
            get
            {
                if (trainingAbility > 0) return trainingAbility;
                trainingAbility = (int)((this.BaseTrainingAbility + this.IncrementOfTrainingAbility) * (1f + this.RateIncrementOfTrainingAbility));
                return trainingAbility;
            }
        }

        public int TrainingWeighing => TrainingAbility * (MultipleOfTrainingReputation + MultipleOfTrainingTechniquePoint);

        public string Travel
        {
            get
            {
                if (this.ArrivingDays > 0)
                {
                    return (this.ArrivingDays * Session.Parameters.DayInTurn + "天");
                }
                return "----";
            }
        }

        public int TreasureCount => Treasures.Count;

        public int EffectiveTreasureCount => effectiveTreasures.Values.Count;

        public int TitleCount => Titles.Count;

        //以上添加
        public int MaxTreasureValue
        {
            get
            {
                int num = 0;
                foreach (Treasure treasure in this.effectiveTreasures.Values)
                {
                    if (num < treasure.Worth)
                    {
                        num = treasure.Worth;
                    }
                }
                return num;
            }
        }


        public int TreasureMerit
        {
            get
            {
                int num = 0;
                foreach (Treasure treasure in this.effectiveTreasures.Values)
                {
                    num += treasure.Worth;
                }
                return num;
            }
        }

        [DataMember]
        public PersonValuationOnGovernment ValuationOnGovernment { get; set; }

        public float WinningRate
        {
            get
            {
                var count = RoutCount + RoutedCount;
                return count == 0 ? 0 : RoutCount / count;
            }
        }

        public int WorkAbility => GetWorkAbility(WorkKind);

        [DataMember]
        public ArchitectureWorkKind WorkKind
        {
            get
            {
                return this.workKind;
            }
            set
            {
                if (this.workKind == value) return;
                if (this.workKind == ArchitectureWorkKind.补充 && value != ArchitectureWorkKind.补充 && this.recruitmentMilitary != null)
                {
                    this.recruitmentMilitary.RecruitmentPerson = null;
                    this.recruitmentMilitary = null;
                }
                if (Session.Current.Scenario != null)
                {
                    Session.Current.Scenario.ClearPersonWorkCache();
                }
                this.workKind = value;
            }
        }

        public bool IsDiplomaticHostage => Session.Current?.Scenario?.IsDiplomaticHostage(this.ID) ?? false;

        public Faction DiplomaticHostageHolder => Session.Current?.Scenario?.GetDiplomaticHostageHolder(this.ID);

        public string WorkKindString
        {
            get
            {
                if (this.IsDiplomaticHostage)
                {
                    Faction holder = this.DiplomaticHostageHolder;
                    return holder != null ? "质于" + holder.Name : "为质中";
                }
                if (this.WorkKind != ArchitectureWorkKind.无)
                {
                    return this.WorkKind.ToString();
                }
                return "----";
            }
        }

        [DataMember]
        public int YearAvailable { get; set; }

        [DataMember]
        public int YearBorn { get; set; }

        [DataMember]
        public int YearDead { get; set; }

        public List<Person> ChildrenCanBeSelectedAsPrince()
        {
            var result = new List<Person>();
            foreach (var person in Session.Current.Scenario.AllPersons.Values)
            {
                if (person.Alive 
                    && person.Available 
                    && person.BelongedCaptive == null 
                    && person.Sex == false 
                    && person.BelongedFaction == BelongedFaction 
                    && person.BelongedFaction != null 
                    && this == person.Father)
                {
                    result.Add(person);
                }
            }

            result.Sort((a, b) => a.Merit.CompareTo(b.Merit));
            return result;

        }

        public List<Person> meichushengdehaiziliebiao()
        {
            var year = Session.Current.Scenario.Date.Year;
            var result = new List<Person>();
            foreach (var person in Session.Current.Scenario.AllPersons.Values)
            {
                if (person.Alive && !person.Available && person.Father == this && person.YearBorn > year)
                {
                    result.Add(person);
                }
            }

            result.Sort((a, b) => a.YearBorn.CompareTo(b.YearBorn));
            return result;
        }

        public string FatherName => Father?.Name ?? "----";

        public string MotherName => Mother?.Name ?? "----";

        public string SpouseName => Spouse?.Name ?? "----";

        ////以下添加20170226
        ////获取亲人小头像        
        //public Texture2D FatherSmallPortrait
        //{
        //    get
        //    {
        //        if (Father == null) return null;
        //        return Father.SmallPortrait;
        //    }
        //}
        //public Texture2D MotherSmallPortrait
        //{
        //    get
        //    {
        //        if (Mother == null) return null;
        //        return Mother.SmallPortrait;
        //    }
        //}
        //public Texture2D SpouseSmallPortrait
        //{
        //    get
        //    {
        //        if (Spouse == null) return null;
        //        return Spouse.SmallPortrait;
        //    }
        //}
        ////以上添加

        public bool RecruitableBy(Faction f, int idealLeniency)
        {
            if (IsFactionLeader) return false;

            int idealOffset = Person.GetIdealOffset(this, f.Leader);
            //义兄弟或者配偶直接登用。(当前判断是和所在势力的君主)
            if (this.IsVeryCloseTo(f.Leader))
            {
                return true;
            }

            if (this.Hates(f.Leader))
            {
                return false;
            }
            if (Session.GlobalVariables.IdealTendencyValid && idealOffset > this.IdealTendency.Offset + (double)f.Reputation / Session.Current.Scenario.Parameters.MaxReputationForRecruit * 75 + idealLeniency)
            {
                return false;
            }
            if (this.Loyalty > 100 && this.BelongedFaction != f)
            {
                return false;
            }
            if (this.IsCaptive && this.BelongedFaction != null && this == this.BelongedFaction.Leader)
            {
                return false;
            }
            if (this.PersonalLoyalty >= 2 && f.IsAlien)
            {
                return false;
            }
            if (this.ProhibitedFactionID.ContainsKey(f.ID))
            {
                return false;
            }
            return true;
        }

        public void muqinyingxiangnengli(Person muqin)
        {
            this.BaseStrength = (int)(this.BaseStrength * 0.9 + muqin.BaseStrength * 0.1);
            this.BaseStrength += GameObject.Random(3) * (GameObject.Random(2) == 0 ? 1 : -1);

            this.BaseCommand = (int)(this.BaseCommand * 0.9 + muqin.BaseCommand * 0.1);
            this.BaseCommand += GameObject.Random(3) * (GameObject.Random(2) == 0 ? 1 : -1);

            this.BaseIntelligence = (int)(this.BaseIntelligence * 0.9 + muqin.BaseIntelligence * 0.1);
            this.BaseIntelligence += GameObject.Random(3) * (GameObject.Random(2) == 0 ? 1 : -1);

            this.BasePolitics = (int)(this.BasePolitics * 0.9 + muqin.BasePolitics * 0.1);
            this.BasePolitics += GameObject.Random(3) * (GameObject.Random(2) == 0 ? 1 : -1);

            this.BaseGlamour = (int)(this.BaseGlamour * 0.9 + muqin.BaseGlamour * 0.1);
            this.BaseGlamour += GameObject.Random(3) * (GameObject.Random(2) == 0 ? 1 : -1);

            if (!Session.GlobalVariables.createChildrenIgnoreLimit)
            {
                if (this.BaseStrength > 100) this.BaseStrength = 100;
                if (this.BaseStrength < 0) this.BaseStrength = 0;
                if (this.BaseCommand > 100) this.BaseCommand = 100;
                if (this.BaseCommand < 0) this.BaseCommand = 0;
                if (this.BaseIntelligence > 100) this.BaseIntelligence = 100;
                if (this.BaseIntelligence < 0) this.BaseIntelligence = 0;
                if (this.BasePolitics > 100) this.BasePolitics = 100;
                if (this.BasePolitics < 0) this.BasePolitics = 0;
                if (this.BaseGlamour > 100) this.BaseGlamour = 100;
                if (this.BaseGlamour < 0) this.BaseGlamour = 0;
            }
        }

        private static List<String> readTextList(String fileName)
        {
            var lines = Platform.Current.LoadTexts(fileName);

            var result = lines.NullToEmptyList();
            //TextReader tr = new StreamReader(fileName);
            //List<String> result = new List<String>();
            //while (tr.Peek() >= 0)
            //{
            //    result.Add(tr.ReadLine());
            //}
            return result;
        }

        public static List<int> readNumberList(String fileName)
        {
            var lines = Platform.Current.LoadTexts(fileName).NullToEmptyList();

            var result = new List<int>();

            foreach(var line in lines)
            {
                int value;
                if (int.TryParse(line.NullToStringTrim(), out value))
                {
                    result.Add(value);
                }
            }

            //TextReader tr = new StreamReader(fileName);
            //List<int> result = new List<int>();
            //while (tr.Peek() >= 0)
            //{
            //    result.Add(int.Parse(tr.ReadLine()));
            //}
            return result;
        }

        private static void setNewOfficerFace(Person r)
        {
            List<int> pictureList;
            if (r.Sex)
            {
                if (r.BaseCommand + r.BaseStrength > r.BaseIntelligence + r.BasePolitics)
                {
                    pictureList = Person.readNumberList("Content/Data/femalefaceM.txt");
                }
                else
                {
                    pictureList = Person.readNumberList("Content/Data/femalefaceA.txt");
                }
            }
            else
            {
                if (r.BaseCommand < 50 && r.BaseStrength < 50 && r.BaseIntelligence < 50 && r.BasePolitics < 50 && r.BaseGlamour < 50)
                {
                    pictureList = Person.readNumberList("Content/Data/malefaceU.txt");
                }
                else if (r.BaseCommand + r.BaseStrength > r.BaseIntelligence + r.BasePolitics)
                {
                    pictureList = Person.readNumberList("Content/Data/malefaceM.txt");
                }
                else
                {
                    pictureList = Person.readNumberList("Content/Data/maleFaceA.txt");
                }
            }
            r.PictureIndex = pictureList[GameObject.Random(pictureList.Count)];
        }

        private static String GenerateBiography(Person r)
        {
            var biography = "";

            List<String> adjectives = new List<String>();
            List<String> suffixes = new List<String>();
            int strength, command, intelligence, politics, glamour, braveness, calmness, personalLoyalty, ambition;
            strength = command = intelligence = politics = glamour = braveness = calmness = personalLoyalty = ambition = 0;
            foreach (var b in Session.Current.Scenario.GameCommonData.AllBiographyAdjectives)
            {
                if (b.Male && r.Sex)
                {
                    continue;
                }
                if (b.Female && !r.Sex)
                {
                    continue;
                }

                if ((b.Strength == 0 || (b.Strength > strength && r.BaseStrength >= b.Strength)) &&
                    (b.Command == 0 || (b.Command > command && r.BaseCommand >= b.Command)) &&
                    (b.Intelligence == 0 || (b.Intelligence > intelligence && r.BaseIntelligence >= b.Intelligence)) &&
                    (b.Politics == 0 || (b.Politics > politics && r.BasePolitics >= b.Politics)) &&
                    (b.Glamour == 0 || (b.Glamour > glamour && r.BaseGlamour >= b.Glamour)) &&
                    (b.Braveness == 0 || (b.Braveness > braveness && r.BaseBraveness >= b.Braveness)) &&
                    (b.Calmness == 0 || (b.Calmness > calmness && r.BaseCalmness >= b.Calmness)) &&
                    (b.PersonalLoyalty == 0 || (b.PersonalLoyalty > personalLoyalty && r.PersonalLoyalty >= b.PersonalLoyalty)) &&
                    (b.Ambition == 0 || (b.Ambition > ambition && r.Ambition >= b.Ambition))
                    )
                {
                    strength = b.Strength;
                    command = b.Command;
                    intelligence = b.Intelligence;
                    politics = b.Politics;
                    glamour = b.Glamour;
                    braveness = b.Braveness;
                    calmness = b.Calmness;
                    personalLoyalty = b.PersonalLoyalty;
                    ambition = b.Ambition;

                    if (b.Text.Count > 0)
                    {
                        adjectives.Add(b.Text[GameObject.Random(b.Text.Count)]);
                    }
                    if (b.SuffixText.Count > 0)
                    {
                        suffixes.Add(b.SuffixText[GameObject.Random(b.SuffixText.Count)]);
                    }
                }
            }
            if (adjectives.Count > 0)
            {
                foreach (String s in adjectives)
                {
                    biography += s + "，";
                }
                biography = biography.Substring(0, biography.Length - 1);
                if (adjectives.Count > 0)
                {
                    biography += "的" + (suffixes.Count > 0 ? suffixes[GameObject.Random(suffixes.Count)] : "将领");
                }
                biography += "。";
            }

            return biography;
        }

        //private enum OfficerType { GENERAL, BRAVE, ADVISOR, POLITICIAN, INTEL_GENERAL, EMPEROR, ALL_ROUNDER, NORMAL_ADVISOR, CHEAP, NORMAL_GENERAL };

        private static PersonGeneratorType generatePersonType()
        {
            var gernrateType = new PersonGeneratorType();
            
            //int[] weights = new int[10];
            Dictionary<int, int> weights = new Dictionary<int, int>();

            foreach (var type in Session.Current.Scenario.GameCommonData.AllPersonGeneratorTypes.Values)
            {
                weights[type.ID] = type.GenerationChance;
            }

            int total = 0;
            foreach (int i in weights.Values)
            {
                total += i;
            }

            int officerType = 0;
            int typeInt = GameObject.Random(total);
            int typeSum = 0;
            foreach (KeyValuePair<int, int> p in weights)
            {
                typeSum += p.Value;
                if (typeInt < typeSum)
                {
                    officerType = p.Key;
                    break;
                }
            }
            gernrateType.ID = officerType;

            return gernrateType;
        }

        public static float CreatePersonFactor
        {
            get
            {
                return Math.Min(1f, Session.Current.Scenario.Parameters.PersonCapFalldown / Math.Max(1, Session.Current.Scenario.AvailablePersons.Count - Session.Current.Scenario.Parameters.PersonCap - 1));
            }
        }

        /// <summary>
        /// 生成武将的ID，从 GeneratedPersonIDStart 开始找第一个空位。
        /// 野武将的判定依据是 ID >= GeneratedPersonIDStart，所以生成出来的人物必须落在这个区间，
        /// 否则招贤上限（OfficerLimit）统计不到，会变成无上限生成。
        /// </summary>
        public const int GeneratedPersonIDStart = 25000;

        private static int GeneratePersonID()
        {
            var used = new HashSet<int>();
            foreach (var person in Session.Current.Scenario.AllPersons.Values)
            {
                used.Add(person.ID);
            }

            int id = GeneratedPersonIDStart;
            while (used.Contains(id))
            {
                id++;
            }

            return id;
        }

        public static Person createPerson(Architecture foundLocation, Person finder, bool inGame, bool autoJoin)
        {
            return createPerson(foundLocation, finder, inGame, generatePersonType(), autoJoin);
        }

        public static Person createPerson(PersonGenerateParam param, bool autoJoin)
        {
            return createPerson(param.FoundLocation, param.Finder, param.InGame, param.PreferredType, autoJoin);
        }

        private static Person createPerson(Architecture foundLocation, Person finder, bool inGame, PersonGeneratorType preferredType, bool autoJoin)
        {

            Person r = new Person
            {
                ID = GeneratePersonID(),
            };

            PersonGeneratorSetting options = HandlePersonRelation(foundLocation, ref finder, r);

            var typeId = preferredType.ID;
       
            var titleChance = HandlePersonGeneratorType(inGame, typeId, r, options);

            HandleName(r);

            HandleIdeal(foundLocation, r);

            HandlePersonCharacter(r, typeId);

            HandleSkill(r, typeId);

            HandleStunt(r, typeId);

            HandleTitle(r, typeId, titleChance);

            HandleBiography(foundLocation, finder, r);

            HandleStatus(foundLocation, autoJoin, r);

            return r;
        }

        private static void HandlePersonCharacter(Person person, int officerType)
        {
            person.BornRegion = (PersonBornRegion)StaticMethods.Random(Enum.GetNames(typeof(PersonBornRegion)).Length);

            var chances = new Dictionary<int, int>();
            var allCharacterKinds = Session.Current.Scenario.GameCommonData.AllCharacterKinds;

            foreach (var (key, characterKind) in allCharacterKinds)
            {
                chances.Add(key, characterKind.GenerationChance[officerType]);
            }

            int sum = 0;
            foreach (int i in chances.Values)
            {
                sum += i;
            }

            var randomChance = StaticMethods.Random(sum);
            var totalChance = 0;

            foreach (var item in chances)
            {
                totalChance += item.Value;

                if (randomChance < totalChance)
                {
                    person.Character = allCharacterKinds[item.Key];
                    break;
                }
            }
        }

        private static void HandleIdeal(Architecture foundLocation, Person r)
        {
            if ((Session.Current.Scenario.IsPlayer(foundLocation.BelongedFaction) && Session.GlobalVariables.PlayerZhaoxianFixIdeal) ||
                (!Session.Current.Scenario.IsPlayer(foundLocation.BelongedFaction) && Session.GlobalVariables.AIZhaoxianFixIdeal))
            {
                IdealTendencyKind minIdeal = null;
                foreach (var idealTendencyKind in Session.Current.Scenario.GameCommonData.AllIdealTendencyKinds.Values)
                {
                    if (minIdeal == null || idealTendencyKind.Offset < minIdeal.Offset)
                    {
                        minIdeal = idealTendencyKind;
                    }
                }

                r.IdealTendency = minIdeal;
                r.Ideal = (foundLocation.BelongedFaction.Leader.Ideal + GameObject.Random(minIdeal.Offset * 2 + 1) - minIdeal.Offset) % 150;


            }
            else
            {
                r.Ideal = GameObject.Random(150);
            }
        }

        private static int HandlePersonGeneratorType(bool inGame, int type, Person person, PersonGeneratorSetting options)
        {
            if (!Session.Current.Scenario.GameCommonData.AllPersonGeneratorTypes.TryGetValue(type, out var typeParam)) return 0;

            var sex = false;
            if (typeParam.GenderFix == -1)
            {
                sex = false;
            }
            else if (typeParam.GenderFix == 1)
            {
                sex = true;
            }
            else
            {
                sex = GameObject.GetChance(options.FemaleChance) ? true : false;
            }
            
            person.Sex = sex;
            person.BaseCommand = GameObject.RandomGaussianRange(typeParam.CommandLo, typeParam.CommandHi);
            person.BaseStrength = GameObject.RandomGaussianRange(typeParam.StrengthLo, typeParam.StrengthHi);
            person.BaseIntelligence = GameObject.RandomGaussianRange(typeParam.IntelligenceLo, typeParam.IntelligenceHi);
            person.BasePolitics = GameObject.RandomGaussianRange(typeParam.PoliticsLo, typeParam.PoliticsHi);
            person.BaseGlamour = GameObject.RandomGaussianRange(typeParam.GlamourLo, typeParam.GlamourHi);
            person.Braveness = GameObject.RandomGaussianRange(typeParam.BraveLo, typeParam.BraveHi);
            person.Calmness = GameObject.RandomGaussianRange(typeParam.CalmnessLo, typeParam.CalmnessHi);
            person.PersonalLoyalty = GameObject.RandomGaussianRange(typeParam.PersonalLoyaltyLo, typeParam.PersonalLoyaltyHi);
            person.Ambition = GameObject.RandomGaussianRange(typeParam.AmbitionLo, typeParam.AmbitionHi);

            var abilityFactor = Session.GlobalVariables.CreatedOfficerAbilityFactor;
            if (typeParam.AffectedByRateParameter || abilityFactor > 1)
            {
                person.BaseCommand = (int)(person.BaseCommand * abilityFactor);
                person.BaseStrength = (int)(person.BaseStrength * abilityFactor);
                person.BaseIntelligence = (int)(person.BaseIntelligence * abilityFactor);
                person.BasePolitics = (int)(person.BasePolitics * abilityFactor);
                person.BaseGlamour = (int)(person.BaseGlamour * abilityFactor);
            }

            // 虽然设置值，但是无法读取
            // if (person.BaseCommand < 1) person.Command = 1;
            // if (person.BaseStrength < 1) person.Strength = 1;
            // if (person.BaseIntelligence < 1) person.Intelligence = 1;
            // if (person.BasePolitics < 1) person.Politics = 1;
            // if (person.BaseGlamour < 1) person.Glamour = 1;

            setNewOfficerFace(person);

            person.YearBorn = Session.Current.Scenario.Date.Year + GameObject.Random(options.BornLo, options.BornHi);
            person.YearAvailable = Session.Current.Scenario.Date.Year + (inGame ? 0 : GameObject.Random(options.DebutLo, options.DebutHi));
            person.YearDead = Math.Max(person.YearBorn + GameObject.Random(options.DieLo, options.DieHi), Session.Current.Scenario.Date.Year + options.DebutAtLeast);

            person.Reputation = GameObject.Random(51) * 100;

            person.Qualification = (PersonQualification)GameObject.Random(Enum.GetNames(typeof(PersonQualification)).Length);
            person.ValuationOnGovernment = (PersonValuationOnGovernment)GameObject.Random(Enum.GetNames(typeof(PersonValuationOnGovernment)).Length);
            person.StrategyTendency = (PersonStrategyTendency)GameObject.Random(Enum.GetNames(typeof(PersonStrategyTendency)).Length);
            person.IdealTendency = StaticMethods.GetRandomItem(Session.Current.Scenario.GameCommonData.AllIdealTendencyKinds.Values.ToList());

            return typeParam.TitleChance;
        }

        private static void HandleName(Person r)
        {
            List<String> surnameList = Person.readTextList("Content/Data/surname.txt");
            r.SurName = surnameList[GameObject.Random(surnameList.Count)];
            List<String> givenNameList = r.Sex ? Person.readTextList("Content/Data/femalegivenname.txt") : Person.readTextList("Content/Data/malegivenname.txt");
            r.GivenName = givenNameList[GameObject.Random(givenNameList.Count)];
            if (r.GivenName.Length <= 1 && GameObject.GetChance(r.Sex ? 90 : 10))
            {
                String s;
                int tries = 0;
                do
                {
                    s = givenNameList[GameObject.Random(givenNameList.Count)];
                    tries++;
                } while (s.Length > 1 && tries < 100);
                r.GivenName += s;
            }
            r.CalledName = "";
        }

        private static PersonGeneratorSetting HandlePersonRelation(Architecture foundLocation, ref Person finder, Person r)
        {
            r.Father = null;
            r.Mother = null;
            r.Generation = 1;
            r.Strain = r.ID;
            if (foundLocation.BelongedFaction != null)
            {
                finder = foundLocation.BelongedFaction.Leader;
            }

            PersonGeneratorSetting options = Session.Current.Scenario.GameCommonData.PersonGeneratorSetting;

            return options;
        }

        private static void HandleStatus(Architecture foundLocation, bool autoJoin, Person r)
        {
            r.Alive = true;
            r.Available = true;
            r.LocationArchitecture = foundLocation;
            if (autoJoin)
            {
                r.Status = PersonStatus.Normal;
            }
            else
            {
                r.Status = PersonStatus.NoFaction;
            }
            r.YearJoin = Session.Current.Scenario.Date.Year;

            if (r.Sex)
            {
                r.NvGuan = true;
                if (autoJoin)
                {
                    r.MoveToArchitecture(r.NvGuanFollower(true, null).BelongedArchitecture);
                }
            }

            Session.Current.Scenario.AllPersons.Add(r.ID, r);
            Session.Current.Scenario.AvailablePersons.TryAdd(r.ID, r);
            Session.Current.Scenario.ClearPersonStatusCache();

            ExtensionInterface.call("CreatePerson", new Object[] { Session.Current.Scenario, r });
        }

        private static void HandleBiography(Architecture foundLocation, Person finder, Person r)
        {
            String biography = "";
            if (foundLocation != null && finder != null)
            {
                biography += "于" + Session.Current.Scenario.Date.Year + "年" + Session.Current.Scenario.Date.Month + "月在" + foundLocation.Name + "被" + finder.Name + "发掘成才。";
            }

            biography += Person.GenerateBiography(r);

            var bio = new Biography
            {
                ID = r.ID,
                Brief = biography,
                FactionColor = 52,
            };
            bio.AddBasicMilitaryKinds();
            Session.Current.Scenario.AllBiographies.Add(bio.ID, bio);

            r.PersonBiography = bio;
        }

        private static void HandleTitle(Person r, int officerType, int titleChance)
        {
            if (GameObject.GetChance(titleChance))
            {
                foreach (var (kindId, titles) in Title.GetKindTitleDictionary())
                {
                    var chances = new Dictionary<Title, float>();

                    foreach (var t in titles)
                    {
                        if (t.CanBeChosenForGenerated(r))
                        {
                            chances.Add(t, t.GenerationChance[(int)officerType]);
                        }
                    }

                    if (chances.Count > 0)
                    {
                        r.RealTitles.Add(GameObject.WeightedRandom(chances));
                    }
                }
            }
        }

        private static void HandleStunt(Person r, int officerType)
        {
            foreach (var s in Session.Current.Scenario.GameCommonData.AllStunts.Values)
            {
                if (s.CanBeChosenForGenerated())
                {
                    int chance = s.GenerationChance[(int)officerType];
                    chance = (int)(chance * Math.Max(0, s.GetRelatedAbility(r) - 50) / 10.0 + 1);
                    if (GameObject.Random(1000) <= chance)
                    {
                        r.AddStunt(s);
                    }
                }
            }
        }

        private static void HandleSkill(Person r, int officerType)
        {
            foreach (var s in Session.Current.Scenario.GameCommonData.AllSkills.Values)
            {
                if (s.CanBeChosenForGenerated(r))
                {
                    int chance = s.GenerationChance[(int)officerType];
                    chance = (int)(chance * (Math.Max(0, s.GetRelatedAbility(r) - 50) / 10.0 + 1));
                    if (GameObject.GetChance(chance))
                    {
                        r.AddSkill(s);
                    }
                }
            }
        }

        
        public static Person createChildren(Person father, Person mother)
        {
            Person r = HandleChildrenId(father);

            if (Session.GlobalVariables.PersonNaturalDeath == true)
            {
                HandleChildrenRelation(father, mother, r);

                HandleChildrenName(father, r);

                HandleChildrenType(father, mother, r);
                r.CommandPotential = r.BaseCommand;
                r.StrengthPotential = r.BaseStrength;
                r.IntelligencePotential = r.BaseIntelligence;
                r.PoliticsPotential = r.BasePolitics;
                r.GlamourPotential = r.BaseGlamour;
                r.BaseCommand = 1;
                r.BaseStrength = 1;
                r.BaseIntelligence = 1;
                r.BasePolitics = 1;
                r.BaseGlamour = 1;

                HandleChildrenStatus(father, r);

                HandleChildrenProperty(father, mother, r);

                AdjustChildrenIdeal(father, mother, r);

                HandleChildrenCharacter(father, mother, r);
               
                Architecture bornArch = HandleChildrenRegion(father, mother, r);

                HandleChildrenBiography(father, mother, r, bornArch, false);

                HandleChildrenFaction(father, mother, r);

                r.IsGeneratedChildren = true;

                if (Session.Current.Scenario.GameCommonData.AllTrainPolicies.TryGetValue(1, out var trainPolicy))
                {
                    r.TrainPolicy = trainPolicy;
                }
            }
            else
            {
                HandleChildrenRelation(father, mother, r);

                HandleChildrenName(father, r);

                HandleChildrenType(father, mother, r);

                HandleChildrenStatus(father, r);

                HandleChildrenProperty(father, mother, r);

                AdjustChildrenIdeal(father, mother, r);

                Architecture bornArch = HandleChildrenRegion(father, mother, r);

                HandleChildrenCharacter(father, mother, r);

                HandleChildrenSkill(father, mother, r);

                HandleChildrenStunt(father, mother, r);

                HandleChildrenTitle(father, mother, r);

                HandleChildrenBiography(father, mother, r, bornArch);

                /*r.LocationArchitecture = father.BelongedArchitecture; //mother has no location arch!
                r.BelongedFaction = r.BelongedArchitecture.BelongedFaction;
                r.Available = true;*/
                HandleChildrenFaction(father, mother, r);

                AdjustChildrenRelation(father, mother, r);
            }

            return r;
        }

        private static void AdjustChildrenRelation(Person father, Person mother, Person person)
        {
            var chance = person.PersonalLoyalty * 25;

            foreach (var closePerson in mother.GetClosePersons())
            {
                if (GameObject.GetChance(chance))
                {
                    person.AddClose(closePerson);
                }
            }

            foreach (Person hatedPerson in mother.GetHatedPersons())
            {
                if (!GameObject.GetChance(chance) && !person.IsCloseTo(hatedPerson))
                {
                    person.AddHated(hatedPerson);
                }
            }

            foreach (var closePerson in father.GetClosePersons())
            {
                if (GameObject.GetChance(chance))
                {
                    person.AddClose(closePerson);
                }
            }

            foreach (Person hatedPerson in father.GetHatedPersons())
            {
                if (!GameObject.GetChance(chance) && !person.IsCloseTo(hatedPerson))
                {
                    person.AddHated(hatedPerson);
                }
            }

            int parentChance = person.PersonalLoyalty * 50;

            if (GameObject.GetChance(parentChance))
            {
                person.AddClose(person.Father);
            }

            if (GameObject.GetChance(parentChance))
            {
                person.AddClose(person.Mother);
            }

            int brotherChance = person.PersonalLoyalty * 20;

            foreach (Person brother in father.ChildrenList)
            {
                if (GameObject.GetChance(brotherChance))
                {
                    person.AddClose(brother);
                }
            }

            foreach (Person brother in mother.ChildrenList)
            {
                if (GameObject.GetChance(brotherChance))
                {
                    person.AddClose(brother);
                }
            }

            ExtensionInterface.call("CreateChildren", new Object[] { Session.Current.Scenario, person });
        }

        private static void HandleChildrenFaction(Person father, Person mother, Person r)
        {
            r.Alive = true;
            r.JoinFactionID = new List<int>();
            if (father.BelongedFaction != null)
            {
                r.JoinFactionID.Add(father.BelongedFaction.ID);
            }
            if (mother.BelongedFaction != null)
            {
                r.JoinFactionID.Add(mother.BelongedFaction.ID);
            }

            Session.Current.Scenario.AllPersons.Add(r.ID, r);
            
        }

        private static void HandleChildrenBiography(Person father, Person mother, Person r, Architecture bornArch, bool generateAbilityBiography = true)
        {
            String biography = "";
            int fatherChildCount = father.NumberOfChildren;
            int motherChildCount = mother.NumberOfChildren;
            String[] order = new String[] { "长", "次", "三", "四", "五", "六", "七", "八" };
            biography += r.Father.Name + "之" + (fatherChildCount > 7 ? "" : order[fatherChildCount]) + (r.Sex ? "女" : "子") + "，" +
                r.Mother.Name + "之" + (motherChildCount > 7 ? "" : order[motherChildCount]) + (r.Sex ? "女" : "子") + "。" +
                "在" + Session.Current.Scenario.Date.Year + "年" + Session.Current.Scenario.Date.Month + "月于" + (bornArch == null ? "" : bornArch.Name) + "出生。";

            Person root = father;
            while (root.Father != null)
            {
                root = root.Father;
            }
            if (root != father)
            {
                biography += root.Name + "的后代。";
            }

            if (generateAbilityBiography)
            {
                biography += Person.GenerateBiography(r);
            }

            Biography bio = new Biography();
            bio.Brief = biography;
            bio.ID = r.ID;

            var fatherBio = Session.Current.Scenario.AllBiographies.GetValueOrDefault(father.ID);
            if (fatherBio != null)
            {
                bio.FactionColor = fatherBio.FactionColor;
                bio.MilitaryKinds = fatherBio.MilitaryKinds;
            }
            else
            {
                bio.FactionColor = 52;
                bio.AddBasicMilitaryKinds();
            }
            Session.Current.Scenario.AllBiographies.Add(bio.ID, bio);
            r.PersonBiography = bio;
        }

        private static void HandleChildrenTitle(Person father, Person mother, Person r)
        {
            foreach (var (kindId, titles) in Title.GetKindTitleDictionary())
            {
                Title ft = father.GetTitleOfKind(kindId);
                Title mt = mother.GetTitleOfKind(kindId);
                int levelTendency = (((ft == null ? 0 : ft.Level) + (mt == null ? 0 : mt.Level)) / 2)
                    + father.childrenTitleChanceIncrease + mother.childrenTitleChanceIncrease;

                if (ft != null && GameObject.GetChance(ft.InheritChance) && ft.CheckLimit(father))
                {
                    r.RealTitles.Add(ft);
                }
                else if (mt != null && GameObject.GetChance(mt.InheritChance) && mt.CheckLimit(mother))
                {
                    r.RealTitles.Add(mt);
                }
                else
                {
                    int targetLevel = levelTendency + GameObject.Random(3) - 1;
                    if (targetLevel <= 0) continue;

                    List<Title> candidates = new List<Title>();
                    List<Title> lesserCandidates = new List<Title>();
                    List<Title> leastCandidates = new List<Title>();

                    foreach (var t in titles)
                    {
                        if (t.Level == targetLevel && t.CanBeBorn(r))
                        {
                            candidates.Add(t);
                        }
                        else if ((t.Level + 1 == targetLevel || t.Level - 1 == targetLevel) && t.CanBeBorn(r))
                        {
                            lesserCandidates.Add(t);
                        }
                        else if (t.Level < targetLevel && t.CanBeBorn(r))
                        {
                            leastCandidates.Add(t);
                        }
                    }

                    if (candidates.Count > 0)
                    {
                        r.RealTitles.Add(candidates[GameObject.Random(candidates.Count)]);
                    }
                    else if (lesserCandidates.Count > 0)
                    {
                        r.RealTitles.Add(lesserCandidates[GameObject.Random(lesserCandidates.Count)]);
                    }
                    else if (leastCandidates.Count > 0)
                    {
                        r.RealTitles.Add(leastCandidates[GameObject.Random(lesserCandidates.Count)]);
                    }
                }
            }
        }

        private static void HandleChildrenStunt(Person father, Person mother, Person r)
        {
            foreach (var i in father.Stunts.Values)
            {
                if (GameObject.GetChance(50 + father.childrenStuntChanceIncrease) && i.CanBeBorn(r))
                {
                    r.AddStunt(i);
                }
            }
            foreach (var i in mother.Stunts.Values)
            {
                if (GameObject.GetChance(50 + mother.childrenStuntChanceIncrease) && i.CanBeBorn(r))
                {
                    r.AddStunt(i);
                }
            }
            foreach (var i in Session.Current.Scenario.GameCommonData.AllStunts.Values)
            {
                if ((GameObject.Random(Session.Current.Scenario.GameCommonData.AllStunts.Count * 2) == 0 ||
                    GameObject.GetChance(father.childrenStuntChanceIncrease + mother.childrenStuntChanceIncrease)) && i.CanBeBorn(r))
                {
                    if (Condition.CheckPersonalityCondition(i.LearnConditions, r))
                    {
                        r.AddStunt(i);
                    }
                }
            }
        }

        private static void HandleChildrenSkill(Person father, Person mother, Person r)
        {
            foreach (var i in father.Skills.Values)
            {
                if (GameObject.GetChance(50 + father.childrenSkillChanceIncrease) && i.CanBeBorn(r))
                {
                    r.AddSkill(i);
                }
            }
            foreach (var i in mother.Skills.Values)
            {
                if (GameObject.GetChance(50 + mother.childrenSkillChanceIncrease) && i.CanBeBorn(r))
                {
                    r.AddSkill(i);
                }
            }

            var allSkillCount = Session.Current.Scenario.GameCommonData.AllSkills.Count;
            foreach (var i in Session.Current.Scenario.GameCommonData.AllSkills.Values)
            {
                if (((GameObject.Random(allSkillCount / 2) == 0 && GameObject.Random(i.Level * i.Level / 2 + i.Level) == 0)
                    ||
                    GameObject.GetChance(father.childrenSkillChanceIncrease + mother.childrenSkillChanceIncrease)) && i.CanBeBorn(r))
                {
                    r.AddSkill(i);
                }
            }
        }

        private static void HandleChildrenCharacter(Person father, Person mother, Person r)
        {
            var characterKind = StaticMethods.GetRandomItem(Session.Current.Scenario.GameCommonData.AllCharacterKinds.Values.ToList());

            r.Character = GetChance(84) ? (GetChance(50) ? father.Character : mother.Character) : characterKind;
        }

        private static Architecture HandleChildrenRegion(Person father, Person mother, Person r)
        {
            Architecture bornArch = mother.BelongedArchitecture != null ? mother.BelongedArchitecture : father.BelongedArchitecture;

            try //best-effort approach for getting PersonBornRegion
            {
                r.BornRegion = (PersonBornRegion)Enum.Parse(typeof(PersonBornRegion), bornArch.LocationState.Name); //mother has no locationarch...
            }
            catch (Exception)
            {
                r.BornRegion = (PersonBornRegion)GameObject.Random(Enum.GetNames(typeof(PersonBornRegion)).Length);
            }
            return bornArch;
        }

        private static void AdjustChildrenIdeal(Person father, Person mother, Person r)
        {
            r.IdealTendency = GameObject.GetChance(84) ? (GameObject.GetChance(50) ? father.IdealTendency : mother.IdealTendency) : StaticMethods.GetRandomItem(Session.Current.Scenario.GameCommonData.AllIdealTendencyKinds.Values.ToList());
            if (father.BelongedFaction != null || mother.BelongedFaction != null)
            {
                Person leader = father.BelongedFaction == null ? mother.BelongedFaction.Leader : father.BelongedFaction.Leader;
                if (r.IdealTendency.Offset < Person.GetIdealOffset(r, leader))
                {
                    if (leader.IdealTendency.Offset >= 0)
                    {
                        r.Ideal = leader.Ideal + GameObject.Random(r.IdealTendency.Offset * 2 + 1) - r.IdealTendency.Offset;
                        r.Ideal = (r.Ideal + 150) % 150;
                    }
                    else
                    {
                        r.Ideal = leader.Ideal;
                    }
                }
            }
        }

        private static void HandleChildrenProperty(Person father, Person mother, Person r)
        {
            r.Ideal = GameObject.GetChance(50) ? father.Ideal + GameObject.Random(10) - 5 : mother.Ideal + GameObject.Random(10) - 5;
            r.Ideal = (r.Ideal + 150) % 150;

            r.Reputation = (int)(Math.Min(200000, father.Reputation + mother.Reputation) * (GameObject.Random(100) / 100.0 * 0.05 + 0.025)) + father.childrenReputationIncrease + mother.childrenReputationIncrease;
            r.Karma = (int)(Math.Max(-2000, Math.Min(500, father.Karma + mother.Karma)) * (GameObject.Random(100) / 100.0 * 0.2 + 0.1));

            r.PersonalLoyalty = (GameObject.GetChance(50) ? father.PersonalLoyalty : mother.PersonalLoyalty) + GameObject.Random(3) - 1;
            if (r.PersonalLoyalty < 0) r.PersonalLoyalty = 0;
            if ((int)r.PersonalLoyalty > Enum.GetNames(typeof(PersonLoyalty)).Length) r.PersonalLoyalty = Enum.GetNames(typeof(PersonLoyalty)).Length;

            r.Ambition = (GameObject.GetChance(50) ? father.Ambition : mother.Ambition) + GameObject.Random(3) - 1;
            if (r.Ambition < 0) r.Ambition = 0;
            if ((int)r.Ambition > Enum.GetNames(typeof(PersonAmbition)).Length) r.Ambition = Enum.GetNames(typeof(PersonAmbition)).Length;

            r.Qualification = GameObject.GetChance(84) ? (GameObject.GetChance(50) ? father.Qualification : mother.Qualification) : (PersonQualification)GameObject.Random(Enum.GetNames(typeof(PersonQualification)).Length);

            r.Braveness = (GameObject.GetChance(50) ? father.BaseBraveness : mother.BaseBraveness) + GameObject.Random(5) - 2;
            if (r.BaseBraveness < 1) r.Braveness = 1;
            if (r.BaseBraveness > 10 && !Session.GlobalVariables.createChildrenIgnoreLimit) r.Braveness = 10;

            r.Calmness = (GameObject.GetChance(50) ? father.BaseCalmness : mother.BaseCalmness) + GameObject.Random(5) - 2;
            if (r.BaseCalmness < 1) r.Calmness = 1;
            if (r.BaseCalmness > 10 && !Session.GlobalVariables.createChildrenIgnoreLimit) r.Calmness = 10;

            r.ValuationOnGovernment = (GameObject.GetChance(50) ? father.ValuationOnGovernment : mother.ValuationOnGovernment);

            r.StrategyTendency = (GameObject.GetChance(50) ? father.StrategyTendency : mother.StrategyTendency);
        }

        private static void HandleChildrenStatus(Person father, Person r)
        {
            r.YearBorn = Session.Current.Scenario.Date.Year;
            r.YearAvailable = Session.Current.Scenario.Date.Year + Session.GlobalVariables.ChildrenAvailableAge;
            r.YearDead = r.YearBorn + GameObject.Random(Session.Current.Scenario.GameCommonData.PersonGeneratorSetting.DieLo, Session.Current.Scenario.GameCommonData.PersonGeneratorSetting.DieHi);
            if (r.YearDead - r.YearAvailable < Session.Current.Scenario.GameCommonData.PersonGeneratorSetting.DebutAtLeast)
            {
                r.YearDead = r.YearAvailable + Session.Current.Scenario.GameCommonData.PersonGeneratorSetting.DebutAtLeast;
            }

            if (r.Spouse != null && Session.GlobalVariables.PersonNaturalDeath == true && Math.Abs(r.Spouse.YearBorn - r.YearBorn) > 25)
            {
                r.Spouse.Spouse = null;
                r.Spouse = null;
            }
        }

        private static void HandleChildrenType(Person father, Person mother, Person r)
        {
            int var = 5; //variance / maximum divert from parent ability
            r.BaseCommand = GameObject.Random(Math.Abs(father.InheritableCommand - mother.InheritableCommand) + 2 * var + 1) + Math.Min(father.InheritableCommand, mother.InheritableCommand) - var + father.childrenAbilityIncrease + mother.childrenAbilityIncrease;
            r.BaseStrength = GameObject.Random(Math.Abs(father.InheritableStrength - mother.InheritableStrength) + 2 * var + 1) + Math.Min(father.InheritableStrength, mother.InheritableStrength) - var + father.childrenAbilityIncrease + mother.childrenAbilityIncrease;
            r.BaseIntelligence = GameObject.Random(Math.Abs(father.InheritableIntelligence - mother.InheritableIntelligence) + 2 * var + 1) + Math.Min(father.InheritableIntelligence, mother.InheritableIntelligence) - var + father.childrenAbilityIncrease + mother.childrenAbilityIncrease;
            r.BasePolitics = GameObject.Random(Math.Abs(father.InheritablePolitics - mother.InheritablePolitics) + 2 * var + 1) + Math.Min(father.InheritablePolitics, mother.InheritablePolitics) - var + father.childrenAbilityIncrease + mother.childrenAbilityIncrease;
            r.BaseGlamour = GameObject.Random(Math.Abs(father.InheritableGlamour - mother.InheritableGlamour) + 2 * var + 1) + Math.Min(father.InheritableGlamour, mother.InheritableGlamour) - var + father.childrenAbilityIncrease + mother.childrenAbilityIncrease;

            r.BaseCommand = (int) (r.BaseCommand * Session.GlobalVariables.ChildrenAbilityFactor);
            r.BaseStrength = (int)(r.BaseStrength * Session.GlobalVariables.ChildrenAbilityFactor);
            r.BaseIntelligence = (int)(r.BaseIntelligence * Session.GlobalVariables.ChildrenAbilityFactor);
            r.BasePolitics = (int)(r.BasePolitics * Session.GlobalVariables.ChildrenAbilityFactor);
            r.BaseGlamour = (int)(r.BaseGlamour * Session.GlobalVariables.ChildrenAbilityFactor);

            if (!Session.GlobalVariables.createChildrenIgnoreLimit)
            {
                if (r.BaseStrength > 100) r.BaseStrength = 100;
                if (r.BaseStrength < 0) r.BaseStrength = 0;
                if (r.BaseCommand > 100) r.BaseCommand = 100;
                if (r.BaseCommand < 0) r.BaseCommand = 0;
                if (r.BaseIntelligence > 100) r.BaseIntelligence = 100;
                if (r.BaseIntelligence < 0) r.BaseIntelligence = 0;
                if (r.BasePolitics > 100) r.BasePolitics = 100;
                if (r.BasePolitics < 0) r.BasePolitics = 0;
                if (r.BaseGlamour > 100) r.BaseGlamour = 100;
                if (r.BaseGlamour < 0) r.BaseGlamour = 0;
            }

            setNewOfficerFace(r);
        }

        private static void HandleChildrenName(Person father, Person r)
        {
            r.SurName = father.SurName;
            List<String> givenNameList = r.Sex ? Person.readTextList("Content/Data/femalegivenname.txt") : Person.readTextList("Content/Data/malegivenname.txt");
            r.GivenName = givenNameList[GameObject.Random(givenNameList.Count)];
            if (r.GivenName.Length <= 1 && GameObject.GetChance(r.Sex ? 90 : 10))
            {
                String s;
                int tries = 0;
                do
                {
                    s = givenNameList[GameObject.Random(givenNameList.Count)];
                    tries++;
                } while (s.Length > 1 && tries < 100);
                r.GivenName += s;
            }
            r.CalledName = "";
        }

        private static void HandleChildrenRelation(Person father, Person mother, Person r)
        {
            r.Father = father;
            r.Mother = mother;
            r.Generation = father.Generation + 1;
            r.Strain = father.Strain;

            r.Sex = GameObject.GetChance(Session.Current.Scenario.GameCommonData.PersonGeneratorSetting.ChildrenFemaleChance) ? true : false;
        }

        private static Person HandleChildrenId(Person father)
        {
            Person r = new Person();

            //look for empty id
            int id = 5000;
            var persons = Session.Current.Scenario.AllPersons.Values.ToList();
            persons.Sort((a, b) => a.ID.CompareTo(b.ID));
       
            foreach (var p in persons)
            {
                if (p.ID == id)
                {
                    id++;
                    if (id >= 7000 && id < 10000)
                    {
                        id = 10000;
                    }
                }
                else if (p.ID > id)
                {
                    break;
                }
            }
            r.ID = id;
            return r;
        }

        public bool IsCloseTo(Person p)
        {
            return this.IsVeryCloseTo(p) || this.Closes(p);
        }

        public bool IsVeryCloseTo(Person person)
        {
            return Spouse == person || Brothers.Contains(person);
        }

        public List<Person> AvailableVeryClosePersons
        {
            get
            {
                var result = new List<Person>();
                if (BelongedFaction == null || BelongedArchitecture == null)
                {
                    return result;
                }

                bool isPlayerFaction = Session.Current.Scenario.IsPlayer(BelongedFaction);

                bool CanInclude(Person target)
                {
                    return target != null
                        && target.Status == PersonStatus.Normal
                        && target.LocationArchitecture != null
                        && target.LocationTroop == null
                        && !target.NvGuan
                        && !target.IsDiplomaticHostage
                        && target.BelongedFaction == BelongedFaction
                        && !(isPlayerFaction && target.LocationArchitecture.BelongedSection != BelongedArchitecture.BelongedSection);
                }

                if (CanInclude(Spouse))
                {
                    result.Add(Spouse);
                }

                foreach (var brother in Brothers)
                {
                    if (CanInclude(brother))
                    {
                        result.Add(brother);
                    }
                }

                return result;
            }
        }

        public bool DontMoveMeUnlessIMust
        {
            get
            {
                return HasFollowingArmy 
                    || HasLeadingArmy 
                    || WaitForFeiZi != null 
                    || (BelongedFaction != null
                        && this == BelongedFaction.Leader
                        && LocationArchitecture != null
                        && LocationArchitecture.GetNotPregnantConcubines().Count > 0);
            }
        }

        /// <summary>
        /// 直系血缘
        /// </summary>
        /// <param name="b"></param>
        /// <returns></returns>
        public bool HasCloseStrainTo(Person person)
        {
            // 为父母
            if (Father == person || Mother == person) return true;

            // 为兄弟姐妹
            if ((Father != null && Father == person.Father) || (Mother != null && Mother == person.Mother)) return true;

            // 为子女
            if (person.Father == this || person.Mother == this) return true;

            return false;
        }

        public bool HasLooseStrainTo(Person b)
        {
            if (b == null) return false;
            if (HasCloseStrainTo(b)) return true;
            if (HasMotherStrainTo(b)) return true;

            if (this == b.Father?.Father) return true;
            if (this == b.Father?.Mother) return true;
            if (this == b.Mother?.Father) return true;
            if (this == b.Mother?.Mother) return true;
            if (b == this.Father?.Father) return true;
            if (b == this.Father?.Mother) return true;
            if (b == this.Mother?.Father) return true;
            if (b == this.Mother?.Mother) return true;

            if (this.Father != null && this.Father == b.Father?.Father) return true;
            if (this.Father != null && this.Father == b.Father?.Mother) return true;
            if (this.Father != null && this.Father == b.Mother?.Father) return true;
            if (this.Father != null && this.Father == b.Mother?.Mother) return true;
            if (this.Mother != null && this.Mother == b.Father?.Father) return true;
            if (this.Mother != null && this.Mother == b.Father?.Mother) return true;
            if (this.Mother != null && this.Mother == b.Mother?.Father) return true;
            if (this.Mother != null && this.Mother == b.Mother?.Mother) return true;

            if (b.Father != null && b.Father == this.Father?.Father) return true;
            if (b.Father != null && b.Father == this.Father?.Mother) return true;
            if (b.Father != null && b.Father == this.Mother?.Father) return true;
            if (b.Father != null && b.Father == this.Mother?.Mother) return true;
            if (b.Mother != null && b.Mother == this.Father?.Father) return true;
            if (b.Mother != null && b.Mother == this.Father?.Mother) return true;
            if (b.Mother != null && b.Mother == this.Mother?.Father) return true;
            if (b.Mother != null && b.Mother == this.Mother?.Mother) return true;

            return false;
        }

        public bool HasStrainTo(Person person)
        {
            if (person == null) return false;
            if (HasCloseStrainTo(person)) return true;

            return HasMotherStrainTo(person);
        }

        public bool HasMotherStrainTo(Person person)
        {
            if (person == null) return false;

            if (Strain >= 0 && Strain == person.Strain) return true;

            if (Mother != null && Mother.Strain >= 0 && Mother.Strain == person.Strain) return true;

            if (person.Mother != null && person.Mother.Strain >= 0 && person.Mother.Strain == Strain) return true;

            if (Mother != null && person.Mother != null && Mother.Strain >= 0 && Mother.Strain == person.Mother.Strain) return true;

            return false;
        }

        public bool isLegalFeiZi(Person b, bool princess = false)
        {
            if (this == b) return false;

            if (this.Sex == b.Sex) return false;

            if (Session.GlobalVariables.PersonNaturalDeath == true)
            {
                if ((b.Age < 16 || this.Age < 16)) return false;

                if (b.Sex && b.Age >= 50) return false;

                if (this.Sex && this.Age >= 50) return false;
            }

            if (this.HasLooseStrainTo(b)) return false;

            return true;
        }

        public bool isLegalFeiZiExcludeAge(Person b)
        {
            if (this == b) return false;

            if (this.Sex == b.Sex) return false;
            
            if (this.HasLooseStrainTo(b)) return false;

            return true;
        }

        public Person XuanZeMeiNv(Person nvren)
        {
            if (nvren == null || nvren.IsFactionLeader) return null;

            Person tookSpouse = null;
            Person leader = this.LocationArchitecture.BelongedFaction.Leader;

            if (!this.LocationArchitecture.BelongedFaction.IsAlien)
            {
                nvren.LocationArchitecture.DecreaseFund(Session.Parameters.NafeiCost);
            }

            bool addHate = false;
            if (nvren.Status == PersonStatus.Captive)
            {
                nvren.SetBelongedCaptive(null, PersonStatus.Normal);
                nvren.ChangeFaction(this.BelongedFaction);
                addHate = true;
            }
            else if (nvren.Status == PersonStatus.NoFaction)
            {
                addHate = true;
            }

            nvren.Status = PersonStatus.Princess;
            nvren.workKind = ArchitectureWorkKind.无;
            if (nvren.Sex)
            {
                nvren.NvGuan = true;
            }

            nvren.PrincessTaker = this.BelongedFactionWithPrincess.Leader;

            nvren.LocationTroop = null;
            nvren.TargetArchitecture = null;

            makeHateCausedByAffair(leader, nvren, leader, false, addHate);

            if (nvren.Spouse != null)
            {
                Person p = null;
                foreach (Person person in Session.Current.Scenario.AllPersons.Values)
                {
                    if (person == nvren.Spouse)
                    {
                        p = person;
                        break;
                    }
                }

                if ((p != null) && p.ID != nvren.LocationArchitecture.BelongedFaction.LeaderID)
                {
                    if (p.Alive)
                    {
                        tookSpouse = p;
                        this.LoseReputationBy(0.05f);

                        this.DecreaseKarma(1 + p.PersonalLoyalty + Math.Max(0, p.Karma / 5));

                        p.AddHated(this.BelongedFaction.Leader, -200 * p.PersonalLoyalty * p.PersonalLoyalty);
                    }
                }
            }// end if (this.CurrentPerson.Spouse != -1)

            if (nvren.Spouse != null && nvren.Spouse != leader)
            {
                if (nvren.Spouse.Spouse == nvren && (nvren.Spouse.PersonalLoyalty < Session.Current.Scenario.GlobalVariables.KeepSpousePersonalLoyalty || !nvren.Spouse.Sex))
                {
                    nvren.Spouse.Spouse = null;
                }
                if (nvren.PersonalLoyalty < Session.Current.Scenario.GlobalVariables.KeepSpousePersonalLoyalty)
                {
                    nvren.Spouse = null;
                }
            }

            Session.Current.Scenario.YearTable.addBecomePrincessEntry(Session.Current.Scenario.Date, nvren, this);

            ExtensionInterface.call("TakeToHouGong", new Object[] { Session.Current.Scenario, this, nvren });

            return tookSpouse;
        }

        public void GoForHouGong(Person nvren)
        {
            if (this.LocationArchitecture != null && this.Status == PersonStatus.Normal)
            {
                int houGongDays = nvren.Glamour / 4 + GameObject.Random(6) + 10;
                if (houGongDays > 30)
                {
                    houGongDays = GameObject.Random(10) + 30;
                }
                houGongDays /= 2;

                var all = new List<Person>();
                all.Add(nvren);

                foreach (Person q in all)
                {
                    if (((q.Sex && q.huaiyuntianshu >= -1) || (this.Sex && this.huaiyuntianshu >= -1)) &&
                        this.NumberOfChildren < Session.GlobalVariables.OfficerChildrenLimit && q.NumberOfChildren < Session.GlobalVariables.OfficerChildrenLimit)
                    {
                        float extraRate = q.PregnancyRate(this);

                        var rate = nvren.Status == PersonStatus.Princess ? Session.GlobalVariables.hougongGetChildrenRate : Session.GlobalVariables.getChildrenRate / 2;
                        float pregnantChance = rate / 200.0f * (Session.Current.Scenario.IsPlayer(this.BelongedFaction) ? 1 : Session.Parameters.AIExtraPerson);
                        pregnantChance *= houGongDays * extraRate;

                        if (GameObject.GetChance(Math.Max((int)pregnantChance, Session.Parameters.MinPregnantProb))
                            && !q.huaiyun && !this.huaiyun && this.isLegalFeiZiExcludeAge(q) &&
                            (this.LocationArchitecture.BelongedFaction.Leader.meichushengdehaiziliebiao().Count - LocationArchitecture.GetPregnantConcubines().Count > 0 || Session.GlobalVariables.createChildren))
                        {
                            q.suoshurenwu = this.ID;
                            this.suoshurenwu = q.ID;
                            if (q.Sex)
                            {
                                q.huaiyun = true;
                                q.huaiyuntianshu = -GameObject.Random(houGongDays);
                            }
                            else
                            {
                                this.huaiyun = true;
                                this.huaiyuntianshu = -GameObject.Random(houGongDays);
                            }
                        }
                    }

                    if (!q.WillHateIfChongxing)
                    {
                        this.AdjustRelation(q, houGongDays / 1.5f * (this.Glamour / 100.0f), 0);
                        q.AdjustRelation(this, houGongDays / 1.5f * (this.Glamour / 100.0f), 0);
                    }

                    if (!q.Hates(this) && !this.Hates(q))
                    {
                        if (GameObject.Random(2500 / (this.GlamourExperience + 1)) == 0)
                        {
                            q.AddGlamourExperience(GameObject.Random(houGongDays) + 1);
                        }
                        this.AddGlamourExperience(houGongDays);
                        q.AddGlamourExperience(houGongDays);
                        q.IncreaseReputation(houGongDays * 2);
                    }

                    if (this.huaiyun) break;
                }

                float factor = Session.Current.Scenario.Parameters.HougongRelationHateFactor;
                foreach (var p in BelongedFaction.GetFactionConcubines())
                {
                    if (((Session.GlobalVariables.PersonNaturalDeath == true && p.Age >= 40) || 
                        (p.WillHateIfChongxing || p.Spouse == p.BelongedFactionWithPrincess.Leader)) && !p.Hates(this))
                    {
                        factor *= 0.9f + (100 - p.Glamour) * 0.001f - (p.Age - 40) * 0.01f;
                    }
                }

                foreach (var p in BelongedFaction.GetFactionConcubines())
                {
                    if (p == nvren) continue;
                    if (p.faxianhuaiyun || this.faxianhuaiyun) continue;
                    if (((Session.GlobalVariables.PersonNaturalDeath == true && p.Age >= 50) ||
                        (p.WillHateIfChongxing || p.Spouse == p.BelongedFactionWithPrincess.Leader)) && !p.Hates(this)) continue;

                    p.AdjustRelation(this, -houGongDays / 30.0f * (4 - p.PersonalLoyalty) * factor * (Math.Min(10, 50 - p.Age) / 10.0f), -2);
                    p.AdjustRelation(nvren, -houGongDays / 30.0f * (4 - p.PersonalLoyalty) * factor * (Math.Min(10, 50 - p.Age) / 10.0f), -2);
                }

                makeHateCausedByAffair(this, nvren, this, false, false);

                if (GameObject.GetChance(20) && nvren.GetRelation(this) >= Session.Parameters.VeryCloseThreshold && nvren.Spouse == null && 
                    this.isLegalFeiZi(nvren, true) && nvren.isLegalFeiZi(this, true) && !this.Hates(nvren))
                {
                    nvren.Spouse = this;

                    Session.Current.Scenario.YearTable.addCreateSpouseEntry(Session.Current.Scenario.Date, this, nvren);
                    eventManager.Publish(new CreateSpouseEvent(this, nvren));
                }

                this.OutsideTask = OutsideTaskKind.宠幸;
                this.TargetArchitecture = this.LocationArchitecture;
                this.ArrivingDays = houGongDays / Session.Parameters.DayInTurn + 1;
                this.Status = PersonStatus.Moving;
                this.TaskDays = this.ArrivingDays;

                if (nvren.Status != PersonStatus.Princess)
                {
                    nvren.OutsideTask = OutsideTaskKind.宠幸;
                    nvren.TargetArchitecture = this.LocationArchitecture;
                    nvren.ArrivingDays = houGongDays / Session.Parameters.DayInTurn + 1;
                    nvren.Status = PersonStatus.Moving;
                    nvren.TaskDays = this.ArrivingDays;
                }

                ExtensionInterface.call("GoForHouGong", new Object[] { Session.Current.Scenario, this, nvren });
            }
        }

        public bool WillHateIfChongxing
        {
            get
            {
                return (this.Spouse != null && (this.PersonalLoyalty >= 4 || (this.PersonalLoyalty >= 2 && this.Spouse.Alive))) && (this.BelongedFactionWithPrincess == null || this.Spouse != this.BelongedFactionWithPrincess.Leader);
            }
        }

        /// <summary>
        /// TODO: 一直返回空字典
        /// </summary>
        /// <param name="p"></param>
        /// <param name="q"></param>
        /// <param name="causer"></param>
        /// <param name="pForced"></param>
        /// <param name="qForced"></param>
        /// <returns></returns>
        public static Dictionary<Person, List<Person>> willHateCausedByAffair(Person p, Person q, Person causer, bool pForced, bool qForced)
        {
            var result = new Dictionary<Person, List<Person>>();

            if (pForced)
            {
                p.AdjustRelation(causer, 0, Math.Max(0, -100 * (p.PersonalLoyalty - 1) * (p.PersonalLoyalty - 1)));
                causer.DecreaseKarma(1 + p.PersonalLoyalty + Math.Max(0, p.Karma / 5));

                foreach (var t in Session.Current.Scenario.AllPersons.Values)
                {
                    if (t == p) continue;
                    if (t == causer) continue;
                    if (t.IsVeryCloseTo(p))
                    {
                        t.AdjustRelation(causer, 0, -50 * p.PersonalLoyalty * p.PersonalLoyalty);
                    }
                    if (t.HasCloseStrainTo(p))
                    {
                        t.AdjustRelation(causer, 0, -50 * p.PersonalLoyalty * p.PersonalLoyalty);
                    }
                }
            }
            if (qForced)
            {
                q.AdjustRelation(causer, 0, Math.Max(0, -100 * (q.PersonalLoyalty - 1) * (q.PersonalLoyalty - 1)));
                causer.DecreaseKarma(1 + q.PersonalLoyalty + Math.Max(0, q.Karma / 5));

                foreach (var t in Session.Current.Scenario.AllPersons.Values)
                {
                    if (t == q) continue;
                    if (t == causer) continue;
                    if (t.IsVeryCloseTo(q))
                    {
                        t.AdjustRelation(causer, 0, -50 * q.PersonalLoyalty * q.PersonalLoyalty);
                    }
                    if (t.HasCloseStrainTo(q))
                    {
                        t.AdjustRelation(causer, 0, -50 * q.PersonalLoyalty * q.PersonalLoyalty);
                    }
                }
            }

            return result;
        }

        public void makeHateCausedByAffair(Person p, Person q, Person causer, bool pForced, bool qForced)
        {
            var personDict = Person.willHateCausedByAffair(p, q, causer, pForced, qForced);
            foreach (var (person, candidates) in personDict)
            {
                foreach (var other in candidates)
                {
                    person.AddHated(other, -100 * person.PersonalLoyalty * person.PersonalLoyalty);
                }
            }

            if (!p.suoshurenwuList.Contains(q))
            {
                p.suoshurenwuList.Add(q);
            }

            if (!q.suoshurenwuList.Contains(p))
            {
                q.suoshurenwuList.Add(p);
            }
        }

        public void feiziRelease()
        {
            if (this.Status == PersonStatus.Princess)
            {
                this.Status = PersonStatus.Normal;
                Captive captive = Captive.Create(this, null);
                /*
                if (!this.Hates(this.BelongedFaction.Leader) && this.Spouse != null && this.Spouse != this.BelongedFaction.Leader)
                {
                    this.AdjustRelation(this.BelongedFaction.Leader, 20, 5);
                    this.Spouse.AdjustRelation(this.BelongedFaction.Leader, 20, 5);

                    this.BelongedFaction.Leader.IncreaseReputation(300);
                }
                */
                Session.Current.Scenario.YearTable.addReleaseFromPrincessEntry(Session.Current.Scenario.Date, this, this.BelongedFaction.Leader);
                captive.TransformToNoFactionCaptive();
            }
        }

        public String FoundPregnantString
        {
            get
            {
                return faxianhuaiyun ? "○" : "×";
            }
        }

        public String OfficerString
        {
            get
            {
                if (this.ID >= 25000)
                {
                    return "○";
                }
                return "×";
            }
        }

        public int PregnantDayForShowing
        {
            get
            {
                return faxianhuaiyun ? (huaiyuntianshu < 30 ? 1 : huaiyuntianshu / 30) : 0;
            }
        }

        public List<Military> LeadingArmies
        {
            get
            {
                var result = new List<Military>();

                if (LocationArchitecture == null) return result;

                foreach (var military in LocationArchitecture.Militaries)
                {
                    if ((military.FollowedLeader == this || (military.Leader == this && military.Experience > 10)) && !military.IsTransport)
                    {
                        result.Add(military);
                    }
                }

                return result;
            }
        }

        public bool HasFollowingArmy
        {
            get
            {
                if (this.LocationArchitecture != null)
                {
                    foreach (Military i in this.LocationArchitecture.Militaries)
                    {
                        if (i.FollowedLeader == this && !i.IsTransport)
                        {
                            return true;
                        }
                    }
                }
                else if (this.LocationTroop != null)
                {
                    if (this.LocationTroop.Army != null && this.LocationTroop.Army.FollowedLeader == this)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        public bool HasEffectiveLeadingArmy
        {
            get
            {
                if (this.LocationArchitecture != null)
                {
                    foreach (Military i in this.LocationArchitecture.Militaries)
                    {
                        if ((i.Leader == this && i.Experience > 10 && !i.IsTransport) || i.FollowedLeader == this)
                        {
                            return true;
                        }
                    }
                }
                else if (this.LocationTroop != null)
                {
                    if (this.LocationTroop.Army != null && (this.LocationTroop.Army.Experience > 10 || this.LocationTroop.Army.FollowedLeader == this))
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        public bool HasLeadingArmy
        {
            get
            {
                if (this.LocationArchitecture != null)
                {
                    foreach (Military i in this.LocationArchitecture.Militaries)
                    {
                        if ((i.Leader == this || i.FollowedLeader == this) && !i.IsTransport)
                        {
                            return true;
                        }
                    }
                }
                else if (this.LocationTroop != null)
                {
                    if (this.LocationTroop.Leader == this)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        public bool IsCivil()
        {
            if (this.BaseStrength > 70)
            {
                return false;
            }
            if (this.BaseIntelligence > 60 && this.BaseIntelligence - this.BaseStrength > 20)
            {
                return true;
            }
            else
            {
                return false;
            }

        }

        public bool IsBeingTroopPerson
        {
            get
            {
                if (LocationArchitecture != null)
                {
                    var persons = LocationArchitecture.GetPersonsExcludeNvGuan();
                    foreach (var person in persons)
                    {
                        if (person.PreferredTroopPersons.Contains(this) && person.HasLeadingArmy)
                        {
                            return true;
                        }
                    }
                }
                else if (this.LocationTroop != null)
                {
                    if (this.LocationTroop.Army.Leader != this)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        public bool TooTiredToBattle
        {
            get
            {
                // 疲劳超过 30 即按 (210-Tiredness)/180 衰减全属性；上限封顶 80，防止高勇猛名将持续打到疲劳 110+ 能力腰斩仍不休整
                int tiredThreshold = Math.Min(80, 52 + this.Braveness * 3);
                return this.Tiredness > tiredThreshold || this.InjureRate < Math.Max(0.3, 0.8 - this.Braveness * 0.05);
            }
        }

        public int Identity()
        {
            if (ID == 7108)  //盗贼
            {
                return 0;
            }
            else if (BelongedFaction != null && this == BelongedFaction.Leader)  //君主
            {
                return 2;
            }
            else  //普通武将
            {
                return 1;
            }
        }

        public float RelationAbilityFactor
        {
            get
            {
                if (LocationTroop == null || LocationArchitecture != null) return 1f;

                float rate = 1f;
                float closeRate = Session.Parameters.VeryCloseAbilityRate;
                int closeThreshold = Session.Parameters.VeryCloseThreshold;

                foreach (Person p in LocationTroop.Persons)
                {
                    if (p == this) continue;
                    float r = 1.0f;

                    if (Brothers.Contains(p))
                    {
                        r = (float) ((closeRate - 1) * Math.Sqrt((float)GetRelation(p) / closeThreshold) + 1);
                    }

                    if (!this.Hates(p) && !p.Hates(this))
                    {
                        if (this.Father == p || this.Mother == p)
                        {
                            r = Session.Parameters.CloseAbilityRate;
                        }
                        else if (this == p.Father || this == p.Mother)
                        {
                            r = Session.Parameters.CloseAbilityRate;
                        }
                        else if (this.Father != null && this.Mother != null && p.Father != null && p.Mother != null &&
                          this.Father == p.Father && this.Mother == p.Mother)
                        {
                            r = Session.Parameters.CloseAbilityRate;
                        }
                    }
                    if (r > rate)
                    {
                        rate = r;
                    }
                }
                return rate;
            }
        }

        public bool Closes(Person person) => closePersons.Contains(person);

        public bool Hates(Person person) => hatedPersons.Contains(person);

        public void AddHated(Person person)
        {
            AddHated(person, -500);
        }

        public void AddHated(Person person, int relation)
        {
            if (person != null && person != this && !Hates(person))
            { 
                hatedPersons.Add(person);
                EnsureRelationAtMost(person, relation);
                EnsureRelationAtMost(person, Session.Parameters.HateThreshold);
            }
        }

        /// <summary>
        /// 添加亲密人物
        /// </summary>
        /// <param name="person"></param>
        public void AddClose(Person person)
        {
            if (person != null && person != this && !Closes(person))
            {
                closePersons.Add(person);
                EnsureRelationAtLeast(person, Session.Parameters.CloseThreshold);
            }
        }

        /// <summary>
        /// 移除亲密人物
        /// </summary>
        /// <param name="person"></param>
        public void RemoveClose(Person person)
        {
            closePersons.Remove(person);
            EnsureRelationAtMost(person, Session.Parameters.CloseThreshold / 2);
        }

        public void RemoveHated(Person p)
        {
            hatedPersons.Remove(p);
            EnsureRelationAtLeast(p, Session.Parameters.HateThreshold / 2);
        }

        public List<Person> GetClosePersons()
        {
            return closePersons.ToList();
        }

        public List<Person> GetHatedPersons()
        {
            return hatedPersons.ToList();
        }

        public int RelationToLeader => BelongedFactionWithPrincess == null ? 0 : GetRelation(BelongedFactionWithPrincess.Leader);
        

        public Dictionary<Person, int> GetRelations() => Session.GlobalVariables.EnablePersonRelations ? new Dictionary<Person, int>(relations) : new Dictionary<Person, int>();

        /// <summary>
        /// 获取某种类称号
        /// </summary>
        /// <param name="kindId"></param>
        /// <returns></returns>
        public Title GetTitleByKind(int kindId)
        {
            foreach (var title in Titles)
            {
                if (title.KindId == kindId)
                {
                    return title;
                }
            }

            return null;
        }

        /// <summary>
        /// 获取人物关系值
        /// </summary>
        /// <param name="person"></param>
        /// <returns></returns>
        public int GetRelation(Person person)
        {
            if (!Session.GlobalVariables.EnablePersonRelations || person == null) return 0;

            return relations.GetValueOrDefault(person);
        }

        internal void CopyRelationsTo(List<KeyValuePair<Person, int>> buffer)
        {
            buffer.Clear();
            if (!Session.GlobalVariables.EnablePersonRelations || relations.Count == 0) return;
            foreach (var kv in relations)
            {
                buffer.Add(kv);
            }
        }

        /// <summary>
        /// 设置人物关系值
        /// </summary>
        /// <param name="person"></param>
        /// <param name="value"></param>
        public void SetRelation(Person person, int value)
        {
            if (!Session.GlobalVariables.EnablePersonRelations || this == person) return;

            // value为0移除关系
            if (value == 0)
            {
                relations.Remove(person);
            }
            else
            {
                relations[person] = value;
            }
        }

        public Dictionary<Person, int> GetAllRelations()
        {
            return new Dictionary<Person, int>(relations);
        }

        /// <summary>
        /// 调整关系
        /// </summary>
        /// <param name="p"></param>
        /// <param name="factor"></param>
        /// <param name="adjust"></param>
        public void AdjustRelation(Person p, float factor, float adjust)
        {
            if (!Session.GlobalVariables.EnablePersonRelations) return;
            if (this == p || p == null) return;
            float val;

            float offset = Math.Max(0, Math.Min(75, 37.5f - Person.GetIdealAttraction(p, this) / 2));

            if (factor > 0)
            {
                val = (int)(Math.Max(0, 75 - offset) * 30 * factor / 75 + adjust);
            }
            else
            {
                val = (int)(offset * 30 * factor / 75 + adjust);
            }
            if (val != 0)
            {
                if (this.relations.ContainsKey(p))
                {
                    float actualVal;
                    if (this.relations[p] > 0)
                    {
                        actualVal = val * ((float) Session.Parameters.MaxRelation - this.relations[p]) / Session.Parameters.MaxRelation * 2;
                    }
                    else
                    {
                        actualVal = val;
                    }
                    this.relations[p] = (int)(this.relations[p] + actualVal);
                    if (this.relations[p] > Session.Parameters.MaxRelation)
                    {
                        this.relations[p] = Session.Parameters.MaxRelation;
                    }
                }
                else
                {
                    this.relations.Add(p, (int) val);
                }
            }
            else
            {
                return;
            }

            if (this.relations.ContainsKey(p))
            {
                if (this.relations[p] <= Session.Parameters.HateThreshold && !this.Hates(p))
                {
                    this.AddHated(p);
                }
                if (this.relations[p] >= Session.Parameters.HateThreshold / 2 && this.Hates(p))
                {
                    this.RemoveHated(p);
                }
                if (this.relations[p] <= Session.Parameters.CloseThreshold / 2 && this.Closes(p))
                {
                    this.RemoveClose(p);
                }
                if (this.relations[p] >= Session.Parameters.CloseThreshold && !this.Closes(p))
                {
                    this.AddClose(p);
                }
            }
        }

        public void EnsureRelationAtMost(Person p, int val)
        {
            if (!Session.GlobalVariables.EnablePersonRelations) return;
            if (this.relations.ContainsKey(p))
            {
                if (this.relations[p] > val)
                {
                    this.relations[p] = val;
                }
            }
            else
            {
                this.relations[p] = val;
            }
        }

        public void EnsureRelationAtLeast(Person person, int value)
        {
            if (!Session.GlobalVariables.EnablePersonRelations) return;

            if (relations.ContainsKey(person))
            {
                relations[person] = Math.Max(relations[person], value);
            }
            else
            {
                relations[person] = value;
            }
        }

        private class PersonSpecialRelationComparer : Comparer<KeyValuePair<int, Person>>
        {
            public override int Compare(KeyValuePair<int, Person> x, KeyValuePair<int, Person> y)
            {
                return Comparer<int>.Default.Compare(x.Key, y.Key);
            }
        }

        public String PersonSpecialRelationString
        {
            get
            {
                String s = "";

                List<KeyValuePair<int, Person>> reverseRel = new List<KeyValuePair<int, Person>>();
                foreach (KeyValuePair<Person, int> pr in this.relations)
                {
                    reverseRel.Add(new KeyValuePair<int, Person>(pr.Value, pr.Key));
                }
                reverseRel.Sort(new PersonSpecialRelationComparer());

                int shown = 0;
                foreach (KeyValuePair<int, Person> pr in reverseRel)
                {
                    if (pr.Key < -100 && shown < 3)
                    {
                        if (pr.Value.Alive && pr.Value.Available)
                        {
                            s += pr.Value.Name + ":" + pr.Key + " ";
                            shown++;
                        }
                    }
                    else break;
                }

                shown = 0;
                reverseRel.Reverse();

                foreach (KeyValuePair<int, Person> pr in reverseRel)
                {
                    if (pr.Key > 100 && shown < 5)
                    {
                        if (pr.Value.Alive && pr.Value.Available)
                        {
                            s += pr.Value.Name + ":" + pr.Key + " ";
                            shown++;
                        }
                    }
                    else break;
                }

                return s;
            }
        }
        //以下添加20170226
        public String PersonSpecialRelationString1
        {
            get
            {
                String s = "";

                List<KeyValuePair<int, Person>> reverseRel = new List<KeyValuePair<int, Person>>();
                foreach (KeyValuePair<Person, int> pr in this.relations)
                {
                    reverseRel.Add(new KeyValuePair<int, Person>(pr.Value, pr.Key));
                }
                reverseRel.Sort(new PersonSpecialRelationComparer());

                int shown = 0;
                foreach (KeyValuePair<int, Person> pr in reverseRel)
                {
                    if (pr.Key < -100 && shown < 6)
                    {
                        if (pr.Value.Alive && pr.Value.Available)
                        {
                            s += pr.Value.Name + ":" + pr.Key + " ";
                            shown++;
                        }
                    }
                    else break;
                }
                return s;
            }
        }
        public String PersonSpecialRelationString2
        {
            get
            {
                String s = "";

                List<KeyValuePair<int, Person>> reverseRel = new List<KeyValuePair<int, Person>>();
                foreach (KeyValuePair<Person, int> pr in this.relations)
                {
                    reverseRel.Add(new KeyValuePair<int, Person>(pr.Value, pr.Key));
                }
                reverseRel.Sort(new PersonSpecialRelationComparer());

                int shown = 0;
                reverseRel.Reverse();
                foreach (KeyValuePair<int, Person> pr in reverseRel)
                {
                    if (pr.Key > 100 && shown < 6)
                    {
                        if (pr.Value.Alive && pr.Value.Available)
                        {
                            s += pr.Value.Name + ":" + pr.Key + " ";
                            shown++;
                        }
                    }
                    else break;
                }
                return s;
            }
        }
        //以上添加
        public static String GetInjuryString(float rate)
        {
            if (rate >= 1)
            {
                return "健康";
            }
            else if (rate >= 0.7)
            {
                return "轻伤";
            }
            else if (rate >= 0.3)
            {
                return "重伤";
            }
            else
            {
                return "濒危";
            }
        }

        public String InjuryString
        {
            get
            {
                return GetInjuryString(this.InjureRate);
            }
        }

        public bool HasInfluenceKind(int id)
        {
            foreach (var influence in Session.Current.Scenario.GameCommonData.AllInfluences.Values)
            {
                if (influence.Kind.ID == id)
                {
                    foreach (ApplyPerson j in influence.ApplyPersons)
                    {
                        if (j.person == this)
                        {
                            return true;
                        }
                    }
                }
            }
            return false;
        }
        
      

        public float InfluenceKindValueByTreasure(int id)
        {
            float result = 0;
            foreach (var influence in Session.Current.Scenario.GameCommonData.AllInfluences.Values)
            {
                if (influence.Kind.ID == id)
                {
                    foreach (ApplyPerson j in influence.ApplyPersons)
                    {
                        if (j.person == this && j.applier == Applier.Treasure)
                        {
                            result += influence.GetFloatParam();
                        }
                    }
                }
            }
            return result;
        }

        public Person BelongedPerson { get; set; }

        [DataMember]
        public string BelongedPersonName { get; set; }

        // BelongedPerson?.Name ?? "----";

        public bool IsValidTeacher(Person person)
        {
            return Alive && Status != PersonStatus.Captive && this != person && Age >= 12 && !person.Hates(this) && !Hates(person);
        }

        public bool Trainable
        {
            get
            {
                return this.IsGeneratedChildren && this.Alive && this.Age >= 4 && !(this.Available && this.Age >= 12);
            }
        }

        public List<Person> TrainableChildren
        {
            get
            {
                var result = new List<Person>();

                foreach (var children in ChildrenList)
                {
                    if (children.Trainable)
                    {
                        result.Add(children);
                    }
                }
                return result;
            }
        }
        
        public string TrainPolicyString => (Trainable ? TrainPolicy?.Name : null) ?? "----";

        /// <summary>
        /// 当前担任的地方实权官职头衔（如“长安都尹”“许昌太守”“洛阳别驾”；未任地方官则为空串）
        /// </summary>
        public string LocalOfficeTitle => (LocationArchitecture ?? BelongedArchitecture)?.GetLocalOfficeTitleForPerson(this) ?? "";

        public int Salary
        {
            get
            {
                if (Status != PersonStatus.Normal || BelongedFaction == null || BelongedFaction.IsAlien || BelongedFaction.Leader == this)
                {
                    return 0;
                }

                // 白身基础俸禄（生活津贴）
                int salary = Math.Max(20, Session.Parameters.OfficerBaseSalary * 2);

                // 担任城池实权地方官（主官/文武佐官）的职务津贴（按城池级别配置）
                if (LocationArchitecture != null)
                {
                    salary += LocationArchitecture.GetOfficeSalaryAllowance(this);
                }

                // 俸禄严格与所任官职/爵位/女官匹配，个人称号与合称不计月俸
                foreach (Title title in Titles)
                {
                    if (title != null && title.IsSalariedOffice)
                    {
                        salary += Math.Max(0, title.FundForHolder);
                    }
                }

                return salary;
            }
        }

        public void ArchitectureFacilityEvent()
        {
            if (Fund >= Session.Parameters.TrainAbilityCost && LocationArchitecture != null && GameObject.Random(5) == 0)
            {
                var priorities = new Dictionary<string, float> {
                    { "command",  LocationArchitecture.CommandTrainingFacilityRate > 0 && Tiredness < 5 ? Command * 10000 / (CommandExperience + 1000) : 0 },
                    { "strength", LocationArchitecture.StrengthTrainingFacilityRate > 0 && Tiredness < 5 ? Strength * 10000 / (StrengthExperience + 1000) : 0 },
                    { "intelligence", LocationArchitecture.IntelligenceTrainingFacilityRate > 0 && Tiredness < 5 ? Intelligence * 10000 / (IntelligenceExperience + 1000) : 0 },
                    { "politics", LocationArchitecture.PoliticsTrainingFacilityRate > 0 && Tiredness < 5 ? Politics * 10000 / (PoliticsExperience + 1000) : 0 },
                    { "glamour", LocationArchitecture.GlamourTrainingFacilityRate > 0 && Tiredness < 5 ? Glamour * 10000 / (GlamourExperience + 1000) : 0 },
                    { "infantry", LocationArchitecture.InfantryTrainingFacilityRate > 0 && Tiredness < 5 ? Command * 10000 / (BubingExperience + 1000) : 0 },
                    { "cavalry", LocationArchitecture.CavalryTrainingFacilityRate > 0 && Tiredness < 5 ? Command * 10000 / (QibingExperience + 1000) : 0 },
                    { "bowman", LocationArchitecture.BowmanTrainingFacilityRate > 0 && Tiredness < 5 ? Command * 10000 / (NubingExperience + 1000) : 0 },
                    { "naval", LocationArchitecture.NavalTrainingFacilityRate > 0 && Tiredness < 5 ? Command * 10000 / (ShuijunExperience + 1000) : 0 },
                    { "siege", LocationArchitecture.SiegeTrainingFacilityRate > 0 && Tiredness < 5 ? Command * 10000 / (QixieExperience + 1000) : 0 },
                    { "pub", LocationArchitecture.HasPub() ? 10 : 0 }
                };

                string selected = WeightedRandom(priorities);

                switch (selected)
                {
                    case "command": LocationArchitecture.FacilityTrainCommand(this); break;
                    case "strength": LocationArchitecture.FacilityTrainStrength(this); break;
                    case "intelligence": LocationArchitecture.FacilityTrainIntelligence(this); break;
                    case "politics": LocationArchitecture.FacilityTrainPolitics(this); break;
                    case "glamour": LocationArchitecture.FacilityTrainGlamour(this); break;
                    case "infantry": LocationArchitecture.FacilityTrainInfantry(this); break;
                    case "cavalry": LocationArchitecture.FacilityTrainCavalry(this); break;
                    case "bowman": LocationArchitecture.FacilityTrainBowman(this); break;
                    case "naval": LocationArchitecture.FacilityTrainNaval(this); break;
                    case "siege": LocationArchitecture.FacilityTrainSiege(this); break;
                    case "pub": LocationArchitecture.GoToPub(this); break;
                }
            }
        }

        /// <summary>
        /// 临时状态
        /// </summary>
        [DataMember]
        private Dictionary<int, int> statusEffects = new();

        /// <summary>
        /// 获取临时状态列表
        /// </summary>
        /// <returns></returns>
        public List<string> GetStatusEffects()
        {
            var result = new List<string>();
            foreach (var key in statusEffects.Keys)
            {
                if (CommonData.Current.AllStatusEffects.TryGetValue(key, out var statusEffect))
                {
                    result.Add(statusEffect.Name);
                }
            }

            return result;
        }

        /// <summary>
        /// 喝酒
        /// </summary>
        public void Drink()
        {
            var drinkStatus = Session.Current.Scenario.GameCommonData.AllStatusEffects.Values.FirstOrDefault(x => x.StatusType == (int)StatusType.Drink);

            var key = drinkStatus.ID;
            var value = drinkStatus.Duration;

            if (statusEffects.ContainsKey(key))
            {
                statusEffects[key] += value;
            }
            else
            {
                statusEffects.Add(key, value);

                ApplyStatusEffects(key);
            }
        }

        /// <summary>
        /// 每日临时状态衰减
        /// </summary>
        public void DailyStatusEffectDecay()
        {
            if (statusEffects == null) return;

            // ToList用于复制key
            foreach (var key in statusEffects.Keys.ToList())
            {
                statusEffects[key]--;

                if (statusEffects[key] <= 0)
                {
                    statusEffects.Remove(key);

                    PurifyStatusEffects(key);
                }
            }
        }

        /// <summary>
        /// 应用临时状态影响
        /// </summary>
        /// <param name="statusEffect"></param>
        public void ApplyStatusEffects(int statusEffectId)
        {
            if (Session.Current.Scenario.GameCommonData.AllStatusEffects.TryGetValue(statusEffectId, out var statusEffect))
            {
                Influence.ApplyInfluenceListToPerson(statusEffect.Influences, this, Applier.StatusEffect, statusEffect.ID);
            }
        }

        /// <summary>
        /// 清除临时状态影响
        /// </summary>
        /// <param name="statusEffectId"></param>
        public void PurifyStatusEffects(int statusEffectId) 
        {
            // TODO: 用Table替换
            if (Session.Current.Scenario.GameCommonData.AllStatusEffects.TryGetValue(statusEffectId, out var statusEffect))
            {
                Influence.PurifyInfluenceList(statusEffect.Influences, this, Applier.StatusEffect, statusEffect.ID);
            }
        }

        /// <summary>
        /// 添加技能
        /// </summary>
        /// <param name="skill"></param>
        /// <returns></returns>
        public bool AddSkill(Skill skill)
        {
            return Skills.TryAdd(skill.ID, skill);
        }
    }
}