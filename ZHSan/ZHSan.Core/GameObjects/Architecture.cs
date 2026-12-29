using GameGlobal;
using GameManager;
using GameObjects.Animations;
using GameObjects.ArchitectureDetail;
using GameObjects.Conditions;
using GameObjects.FactionDetail;
using GameObjects.Influences;
using GameObjects.MapDetail;
using GameObjects.PersonDetail;
using GameObjects.TroopDetail;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Text;
using System.Linq;
using GameEvents;
using Serilog;
using System.Reflection;
using GameEnums;
using GameDatas;
using Extensions;
using System.Reflection.Metadata;

namespace GameObjects
{
    [DataContract]
    public partial class Architecture : GameObject
    {
        /// <summary>
        /// 事件管理器
        /// </summary>
        private EventManager eventManager = EventManager.Instance;

        private static ILogger logger;

        private static int CompareSimulatedTroops(Troop x, Troop y, bool useFightingForce)
        {
            if (ReferenceEquals(x, y)) return 0;
            if (x == null) return 1;
            if (y == null) return -1;

            int scoreX = useFightingForce ? x.FightingForce : x.SimulatingFightingForce;
            int scoreY = useFightingForce ? y.FightingForce : y.SimulatingFightingForce;
            int cmp = scoreY.CompareTo(scoreX);
            if (cmp != 0) return cmp;

            int leaderX = x.Leader?.FightingForce ?? 0;
            int leaderY = y.Leader?.FightingForce ?? 0;
            cmp = leaderY.CompareTo(leaderX);
            if (cmp != 0) return cmp;

            cmp = (x.Army?.ID ?? -1).CompareTo(y.Army?.ID ?? -1);
            if (cmp != 0) return cmp;

            cmp = (x.Leader?.ID ?? -1).CompareTo(y.Leader?.ID ?? -1);
            if (cmp != 0) return cmp;

            return System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(x)
                .CompareTo(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(y));
        }

        class SimulatingFightingForceComparer : IComparer<Troop>
        {
            public int Compare(Troop x, Troop y)
            {
                return CompareSimulatedTroops(x, y, false);
            }
        }

        class FightingForceComparer : IComparer<Troop>
        {
            public int Compare(Troop x, Troop y)
            {
                return CompareSimulatedTroops(x, y, true);
            }
        }

        public void Init()
        {
            eventManager = EventManager.Instance;

            logger = Log.ForContext<Architecture>();

            privateMilitaryKinds = new();

            AIAllLinkNodes = new Dictionary<int, LinkNode>();

            AILinkProcedureDetails = new Queue<AILinkProcedureDetail>();

            actuallyUnreachableArch = new HashSet<Architecture>();

            IncrementNumberList = new CombatNumberItemList(CombatNumberDirection.上);

            DecrementNumberList = new CombatNumberItemList(CombatNumberDirection.下);

            PopulationPacks = new List<PopulationPack>();
            MilitaryPopulationPacks = new List<PopulationPack>();

            RoutewayDestinationArchitectures = new Dictionary<int, Architecture>();
            RoutewayProcedures = new Queue<RoutewayProcedureDetail>();

            Routeways = new();

            linkNodeRouteway = new Dictionary<LinkNode, Routeway>();

            //MayorID = -1;
            //buildingFacility = -1;
            PathRoutewayID = -1;

            pathFinder = new RoutewayPathFinder();

            CombativityOfRecruitment = 50;
            MoraleOfRecruitment = 50;

            DayLearnTitleDay = Session.Parameters.LearnTitleDays;

            MultipleOfRecovery = 1;
            MultipleOfTraining = 1;

            RateOfClearField = 1;
            RateOfConvincePerson = 1;
            RateOfDestroyArchitecture = 1;
            RateOfFacilityEnduranceDown = 1;
            RateOfFoodReduceRate = 1;
            RateOfGossipArchitecture = 1;
            RateOfHirePerson = 1;
            RateOfInstigateArchitecture = 1;
            RateOfJailBreakArchitecture = 1;
            RateOfNewBubingMilitaryFundCost = 1;
            RateOfNewNubingMilitaryFundCost = 1;
            RateOfNewQibingMilitaryFundCost = 1;
            RateOfNewQixieMilitaryFundCost = 1;
            RateOfNewShuijunMilitaryFundCost = 1;
            RateOfpublic = 1;
            RateOfRewardPerson = 1;
            RateOfRoutewayBuildFundCost = 1;

            disasterChanceDecrease = new Dictionary<int, int>();
            disasterChanceIncrease = new Dictionary<int, int>();
            disasterDamageRateDecrease = new Dictionary<int, float>();

        }

        // public int[] preferredOfficialTypes = {100, 100, 100, 100, 60, 100, 1, 250, 250, 39 };

        public Architecture(ArchitectureConfig config)
        {
            ID = config.Id;
            Name = config.Name;
            TodayPersonArriveNote = config.TodayPersonArriveNote;
            CaptionID = config.CaptionId;
            HasManualHire = config.HasManualHire;
            AILandLinksString = config.AILandLinksString;
            AIWaterLinksString = config.AIWaterLinksString;
            ArchitectureAreaString = config.ArchitectureAreaString;
            CharacteristicsString = config.CharacteristicsString;
            ResourceKindsString = config.ResourceKindsString;
            DefensiveLegionID = config.DefensiveLegionId;
            FacilitiesString = config.FacilitiesString;
            FundPacksString = config.FundPacksString;
            FoodPacksString = config.FoodPacksString;
            InformationsString = config.InformationsString;
            StateID = config.StateId;
            MilitariesString = config.MilitariesString;
            PlanArchitectureID = config.PlanArchitectureId;
            PlanFacilityKindID = config.PlanFacilityKindId;
            PopulationPacksString = config.PopulationPacksString;
            MilitaryPopulationPacksString = config.MilitaryPopulationPacksString;
            RecentlyAttacked = config.RecentlyAttacked;
            RecentlyHit = config.RecentlyHit;
            RecentlyBreaked = config.RecentlyBreaked;
            RobberTroopID = config.RobberTroopId;
            TransferFoodArchitectureID = config.TransferFoodArchitectureId;
            TroopershipAvailable = config.TroopershipAvailable;
            captiveLoyaltyFall = config.CaptiveLoyaltyFall?.ToList() ?? new List<KeyValuePair<int, int>>();
            noFundToSustainFacility = config.NoFundToSustainFacility;
            SuspendTroopTransfer = config.SuspendTroopTransfer;
            MayorOnDutyDays = config.MayorOnDutyDays;
            OldFactionName = config.OldFactionName;
            MilitaryPopulation = config.MilitaryPopulation;
            CaptivesString = config.CaptivesString;
            PersonsString = config.PersonsString;
            MovingPersonsString = config.MovingPersonsString;
            NoFactionPersonsString = config.NoFactionPersonsString;
            NoFactionMovingPersonsString = config.NoFactionMovingPersonsString;
            feiziliebiaoString = config.ConcubineString;
            Agriculture = config.Agriculture;
            AutoHiring = config.AutoHiring;
            AutoRewarding = config.AutoRewarding;
            AutoSearching = config.AutoSearching;
            AutoZhaoXian = config.AutoZhaoXian;
            AutoWorking = config.AutoWorking;
            AutoRecruiting = config.AutoRecruiting;
            BuildingDaysLeft = config.BuildingDaysLeft;
            BuildingFacility = config.BuildingFacility;
            UpgradingFacilityId = config.UpgradingFacilityId;
            Commerce = config.Commerce;
            Domination = config.Domination;
            Endurance = config.Endurance;
            FacilityEnabled = config.FacilityEnabled;
            Food = config.Food;
            Fund = config.Fund;
            HireFinished = config.HireFinished;
            IsStrategicCenter = config.IsStrategicCenter;
            KindId = config.KindId;
            Morale = config.Morale;
            Population = config.Population;
            Technology = config.Technology;
            TerritoryInfluence = config.TerritoryInfluence;
            youzainan = config.HasDisaster;
            huangdisuozai = config.HasEmperor;
            MayorID = config.MayorId;
            CivilDeputyID = config.CivilDeputyId;
            CivilDeputyOnDutyDays = config.CivilDeputyOnDutyDays;
            MilitaryDeputyID = config.MilitaryDeputyId;
            MilitaryDeputyOnDutyDays = config.MilitaryDeputyOnDutyDays;
            LastOfficeReviewDay = config.LastOfficeReviewDay;
            FeastCooldownDays = config.FeastCooldownDays;
            EmergencyRepairCooldownDays = config.EmergencyRepairCooldownDays;
        }

        public ArchitectureConfig ToConfig()
        {
            return new ArchitectureConfig
            {
                Id = ID,
                Name = Name,
                TodayPersonArriveNote = TodayPersonArriveNote,
                CaptionId = CaptionID,
                HasManualHire = HasManualHire,
                AILandLinksString = AILandLinksString,
                AIWaterLinksString = AIWaterLinksString,
                ArchitectureAreaString = ArchitectureAreaString,
                CharacteristicsString = CharacteristicsString,
                ResourceKindsString = ResourceKindsString,
                DefensiveLegionId = DefensiveLegionID,
                FacilitiesString = FacilitiesString,
                FundPacksString = FundPacksString,
                FoodPacksString = FoodPacksString,
                InformationsString = InformationsString,
                StateId = StateID,
                MilitariesString = MilitariesString,
                PlanArchitectureId = PlanArchitectureID,
                PlanFacilityKindId = PlanFacilityKindID,
                PopulationPacksString = PopulationPacksString,
                MilitaryPopulationPacksString = MilitaryPopulationPacksString,
                RecentlyAttacked = RecentlyAttacked,
                RecentlyHit = RecentlyHit,
                RecentlyBreaked = RecentlyBreaked,
                RobberTroopId = RobberTroopID,
                TransferFoodArchitectureId = TransferFoodArchitectureID,
                TroopershipAvailable = TroopershipAvailable,
                CaptiveLoyaltyFall = captiveLoyaltyFall.ToList(),
                NoFundToSustainFacility = noFundToSustainFacility,
                SuspendTroopTransfer = SuspendTroopTransfer,
                MayorOnDutyDays = MayorOnDutyDays,
                OldFactionName = OldFactionName,
                MilitaryPopulation = MilitaryPopulation,
                CaptivesString = CaptivesString,
                PersonsString = PersonsString,
                MovingPersonsString = MovingPersonsString,
                NoFactionPersonsString = NoFactionPersonsString,
                NoFactionMovingPersonsString = NoFactionMovingPersonsString,
                ConcubineString = feiziliebiaoString,
                Agriculture = Agriculture,
                AutoHiring = AutoHiring,
                AutoRewarding = AutoRewarding,
                AutoSearching = AutoSearching,
                AutoZhaoXian = AutoZhaoXian,
                AutoWorking = AutoWorking,
                AutoRecruiting = AutoRecruiting,
                BuildingDaysLeft = BuildingDaysLeft,
                BuildingFacility = BuildingFacility,
                UpgradingFacilityId = UpgradingFacilityId,
                Commerce = Commerce,
                Domination = Domination,
                Endurance = Endurance,
                FacilityEnabled = FacilityEnabled,
                Food = Food,
                Fund = Fund,
                HireFinished = HireFinished,
                IsStrategicCenter = IsStrategicCenter,
                KindId = KindId,
                Morale = Morale,
                Population = Population,
                Technology = Technology,
                TerritoryInfluence = TerritoryInfluence,
                HasDisaster = youzainan,
                HasEmperor = huangdisuozai,
                MayorId = MayorID,
                CivilDeputyId = CivilDeputyID,
                CivilDeputyOnDutyDays = CivilDeputyOnDutyDays,
                MilitaryDeputyId = MilitaryDeputyID,
                MilitaryDeputyOnDutyDays = MilitaryDeputyOnDutyDays,
                LastOfficeReviewDay = LastOfficeReviewDay,
                FeastCooldownDays = FeastCooldownDays,
                EmergencyRepairCooldownDays = EmergencyRepairCooldownDays,
            };
        }




        [DataMember]
        public bool TodayPersonArriveNote = false;

        [DataMember]
        public int CaptionID = 0;
        //private bool shoudongluyongshibai=false;

        [DataMember]
        public bool HasManualHire = false;

        public Dictionary<int, LinkNode> AIAllLinkNodes = new Dictionary<int, LinkNode>();

        [DataMember]
        public string AILandLinksString;

        [DataMember]
        public string AIWaterLinksString;

        [DataMember]
        public string ArchitectureAreaString { get; set; }

        public bool AutoRefillFoodInLongViewArea;
        private GameArea baseFoodSurplyArea;

        public int ChanceDecrementOfCriticalStrike = 0;

        public Faction BelongedFaction = null;

        public Section BelongedSection = null;

        public List<Architecture> AILandLinks { get; set; } = new();

        private Queue<AILinkProcedureDetail> AILinkProcedureDetails = new Queue<AILinkProcedureDetail>();

        public List<Architecture> AIWaterLinks { get; set; } = new();

        public GameArea ArchitectureArea { get; set; } = new();

        public HashSet<Architecture> actuallyUnreachableArch = new HashSet<Architecture>();

        public CombatNumberItemList IncrementNumberList = new CombatNumberItemList(CombatNumberDirection.上);

        public CombatNumberItemList DecrementNumberList = new CombatNumberItemList(CombatNumberDirection.下);

        /// <summary>
        /// 特征
        /// </summary>
        public Dictionary<int, Influence> Characteristics { get; set; } = new();

        /// <summary>
        /// 资源
        /// </summary>
        public Dictionary<int, ResourceKind> ResourceKinds { get; set; } = new();

        public List<Architecture> ClosestArchitectures;

        public List<Facility> Facilities { get; set; } = new();

        public List<FundPack> FundPacks { get; set; } = new();

        public List<FoodPack> FoodPacks { get; set; } = new();

        public List<PopulationPack> PopulationPacks { get; set; } = new();


        public List<Military> Militaries { get; set; } = new();

        /// <summary>
        /// 情报
        /// </summary>
        public List<Information> Informations { get; set; } = new();

        [DataMember]
        public string CharacteristicsString { get; set; }

        [DataMember]
        public string ResourceKindsString { get; set; }

        [DataMember]
        public int FeastCooldownDays { get; set; }

        [DataMember]
        public int EmergencyRepairCooldownDays { get; set; }

        public int CombativityOfRecruitment = 50;
        
        public bool CriticalHostile;
        public bool DayAvoidInfluenceByBattle;
        public bool DayAvoidInternalDecrementOnBattle;
        public bool DayAvoidPopulationEscape;
        public int DayLearnTitleDay = Session.Parameters.LearnTitleDays;
        public bool DayLocationLoyaltyNoChange;
        public float DayRateIncrementOfInternal;

        //[DataMember]
        public Legion DefensiveLegion;
        [DataMember]
        public int DefensiveLegionID;

        [DataMember]
        public string FacilitiesString { get; set; }

        public bool FrontLine;

        [DataMember]
        public string FundPacksString { get; set; }

        [DataMember]
        public string FoodPacksString { get; set; }

        public bool HostileLine;

        public int IncrementOfAgricultureCeiling;
        public int IncrementOfAgriculturePerDay;
        public int IncrementOfCombativityInViewArea;
        public int IncrementOfCommerceCeiling;
        public int IncrementOfCommercePerDay;
        public int IncrementOfDominationPerDay;
        public int IncrementOfEnduranceCeiling;
        public int IncrementOfDominationCeiling;
        public int IncrementOfMoraleCeiling;
        public int IncrementOfEndurancePerDay;
        public int IncrementOfFacilityPositionCount;
        public int IncrementOfFactionReputationPerDay;
        public int IncrementOfFactionTechniquePointPerDay;
        public int IncrementOfMonthFood;
        public int IncrementOfMonthFund;
        public int IncrementOfMoralePerDay;
        public int IncrementOfTechnologyCeiling;
        public int IncrementOfTechnologyPerDay;
        public int IncrementOfViewRadius;
        public long IncrementOfFundCeiling = 0;
        public long IncrementOfFoodCeiling = 0;

        [DataMember]
        public string InformationsString { get; set; }
        public bool JustAttacked = false;
        private ArchitectureKind _architectureKind;

        /// <summary>
        /// 建筑类型
        /// </summary>
        public ArchitectureKind Kind
        {
            get => _architectureKind;
            set => _architectureKind = value;
        }

        [DataMember]
        public int StateID { get; set; }

        public State LocationState;

        private GameArea longViewArea = null;

        [DataMember]
        public string MilitariesString { get; set; }

        public int MoraleOfRecruitment = 50;
        public float MultipleOfRecovery = 1;
        public float MultipleOfTraining = 1;

        public bool NoCounterStrikeInArchitecture;
        public bool orientationFrontLine;


        private int PathRoutewayID = -1;

        public Architecture PlanArchitecture;

        [DataMember]
        public int PlanArchitectureID;

        public FacilityKindLevel PlanFacilityKind;

        [DataMember]
        public int PlanFacilityKindID;

        public int PlanUpgradeFacilityId = -1;

        [DataMember]
        public string PopulationPacksString { get; set; }

        [DataMember]
        public string MilitaryPopulationPacksString { get; set; }
        
        public List<PopulationPack> MilitaryPopulationPacks = new List<PopulationPack>();

        private Dictionary<int, MilitaryKind> privateMilitaryKinds = new();

        public float RateIncrementOfPopulationCeiling;
        public float RateIncrementOfMonthFood;
        public float RateIncrementOfMonthFund;
        public float RateIncrementOfNewBubingTroopDefence;
        public float RateIncrementOfNewBubingTroopOffence;
        public float RateIncrementOfNewNubingTroopDefence;
        public float RateIncrementOfNewNubingTroopOffence;
        public float RateIncrementOfNewQibingTroopDefence;
        public float RateIncrementOfNewQibingTroopOffence;
        public float RateIncrementOfNewQixieTroopDefence;
        public float RateIncrementOfNewQixieTroopOffence;
        public float RateIncrementOfNewShuijunTroopDefence;
        public float RateIncrementOfNewShuijunTroopOffence;
        public double RateIncrementOfPopulationDevelop;
        public float RateOfClearField = 1f;
        public float RateOfConvincePerson = 1f;
        public float RateOfDestroyArchitecture = 1f;
        public float RateOfFacilityEnduranceDown = 1f;
        public float RateOfFoodReduceRate = 1f;
        public float RateOfGossipArchitecture = 1f;
        public float RateOfJailBreakArchitecture = 1f;
        public float RateOfHirePerson = 1f;
        public float RateOfInstigateArchitecture = 1f;
        public float RateOfpublic = 1f;
        public float RateOfNewBubingMilitaryFundCost = 1f;
        public float RateOfNewNubingMilitaryFundCost = 1f;
        public float RateOfNewQibingMilitaryFundCost = 1f;
        public float RateOfNewQixieMilitaryFundCost = 1f;
        public float RateOfNewShuijunMilitaryFundCost = 1f;
        public float RateOfRewardPerson = 1f;
        public float RateOfRoutewayBuildFundCost = 1f;
        // public float RateOfSpyArchitecture = 1f;
        [DataMember]
        public int RecentlyAttacked;
        [DataMember]
        public int RecentlyHit;
        [DataMember]
        public int RecentlyBreaked;

        public Troop RobberTroop;

        [DataMember]
        public int RobberTroopID;

        private Dictionary<int, Architecture> RoutewayDestinationArchitectures = new Dictionary<int, Architecture>();
        private Queue<RoutewayProcedureDetail> RoutewayProcedures = new Queue<RoutewayProcedureDetail>();

        public List<Routeway> Routeways = new();

        private bool showNumber;
       // public List<SpyPack> SpyPacks = new List<SpyPack>();
        private float surplusRate;
        //public SpyMessage TodayNewMilitarySpyMessage;
        // public SpyMessage TodayNewTroopSpyMessage;

        public int TotalStoredForce;
        public int TotalFriendlyForce;
        public int TotalHostileForce;
        public bool HasStoredForceCommander;

        public Architecture TransferFoodArchitecture;

        [DataMember]
        public int TransferFoodArchitectureID;

        public Architecture TransferFundArchitecture;
        [DataMember]
        public int TransferFundArchitectureID;
        [DataMember]
        public bool TroopershipAvailable;
        private GameArea viewArea = null;
        [DataMember]
        public zainanlei zainan = new zainanlei();
        public PlatformTexture CaptionTexture;

        public bool noFactionFrontline;
        public int captureChance;
        public int noEscapeChance;
        [DataMember]
        public List<KeyValuePair<int, int>> captiveLoyaltyFall = new List<KeyValuePair<int, int>>();
        [DataMember]
        public bool noFundToSustainFacility;
        public int facilityEnduranceIncrease;
        public Dictionary<int, int> disasterChanceDecrease = new Dictionary<int, int>();
        public Dictionary<int, int> disasterChanceIncrease = new Dictionary<int, int>();
        public Dictionary<int, float> disasterDamageRateDecrease = new Dictionary<int, float>();
        public float militaryPopulationRateIncrease;
        public float enduranceDecreaseRateDrop;

        public bool hostileTroopInViewLastDay = false;
        [DataMember]
        public int SuspendTroopTransfer;
        public bool withoutTruceFrontline;
        public bool PotentialFrontLine;
        public bool IsActiveFrontLine => this.withoutTruceFrontline || this.orientationFrontLine || this.RecentlyAttacked > 0;
        public float ExperienceRate;
        public int InfluenceIncrementOfLoyalty;
        public int CommandExperienceIncrease { get; set; }
        public int StrengthExperienceIncrease { get; set; }
        public int IntelligenceExperienceIncrease { get; set; }
        public int PoliticsExperienceIncrease { get; set; }
        public int GlamourExperienceIncrease { get; set; }
        public int ReputationIncrease { get; set; }
        public float TroopTransportDayRate { get; set; }
        public float TroopTransportFundRate { get; set; }
        public float TroopTransportFoodRate { get; set; }

        public List<Architecture> AIBattlingArchitectures { get; set; }

        [DataMember]
        public int MayorOnDutyDays {get;set;}

        public float CommandTrainingFacilityRate { get; set; }
        public float StrengthTrainingFacilityRate { get; set; }
        public float IntelligenceTrainingFacilityRate { get; set; }
        public float PoliticsTrainingFacilityRate { get; set; }
        public float GlamourTrainingFacilityRate { get; set; }
        public float InfantryTrainingFacilityRate { get; set; }
        public float CavalryTrainingFacilityRate { get; set; }
        public float BowmanTrainingFacilityRate { get; set; }
        public float NavalTrainingFacilityRate { get; set; }
        public float SiegeTrainingFacilityRate { get; set; }

        // public OngoingBattle Battle { get; set; }

        private string oldFactionName = "";
        [DataMember]
        public string OldFactionName
        {
            get
            {
                if (string.IsNullOrEmpty(oldFactionName))
                {
                    return BelongedFaction?.Name ?? "";
                }
                return oldFactionName;
            }
            set
            {
                oldFactionName = value;
            }
        }
        public float facilityConstructionTimeRateDecrease = 0;

        public event MilitaryCreate OnMilitaryCreate;

        public List<Captive> Captives
        {
            get
            {
                var captives = Session.Current.Scenario.GetCaptiveList(this);

                // 禁止俘虏自势力武将
                foreach (var captive in captives) 
                {
                    if (captive.CaptiveFaction == captive.BelongedFaction)
                    {
                        captive.CaptivePerson.SetBelongedCaptive(null, PersonStatus.Normal);
                    }
                }

                return captives;
            }
        }

        public List<Captive> GetCaptives()
        {
            var captives = Session.Current.Scenario.GetCaptiveList(this);

            // 禁止俘虏自势力武将
            foreach (var captive in captives) 
            {
                if (captive.CaptiveFaction == captive.BelongedFaction)
                {
                    captive.CaptivePerson.SetBelongedCaptive(null, PersonStatus.Normal);
                }
            }

            return captives;
        }

        public List<Person> AllPersonAndChildren
        {
            get
            {
                var result = new HashSet<Person>();

                foreach (var person in Session.Current.Scenario.GetPersonList(this))
                {
                    result.Add(person);
                    foreach (var children in person.ChildrenList)
                    {
                        result.Add(children);
                    }
                }

                foreach (var person in Session.Current.Scenario.GetMovingPersonList(this))
                {
                    result.Add(person);
                    foreach (var children in person.ChildrenList)
                    {
                        result.Add(children);
                    }
                }

                foreach (var person in Session.Current.Scenario.GetNoFactionPersonList(this))
                {
                    result.Add(person);
                    foreach (var children in person.ChildrenList)
                    {
                        result.Add(children);
                    }
                }

                foreach (var person in Session.Current.Scenario.GetNoFactionMovingPersonList(this))
                {
                    result.Add(person);
                    foreach (var children in person.ChildrenList)
                    {
                        result.Add(children);
                    }
                }

                foreach (var captive in GetCaptives())
                {
                    result.Add(captive.CaptivePerson);
                }

                foreach (var concubine in GetConcubines())
                {
                    result.Add(concubine);
                    foreach (var children in concubine.ChildrenList)
                    {
                        result.Add(children);
                    }
                }

                return result.ToList();
            }
        }

        public List<Person> PersonAndChildren
        {
            get
            {
                var result = new HashSet<Person>();

                foreach (var person in Session.Current.Scenario.GetPersonList(this))
                {
                    result.Add(person);
                    foreach (var children in person.ChildrenList)
                    {
                        result.Add(children);
                    }
                }

                foreach (var person in GetConcubines())
                {
                    result.Add(person);
                }

                return result.ToList();
            }
        }

        public List<Person> Children
        {
            get
            {
                var result = new HashSet<Person>();

                foreach (var person in Session.Current.Scenario.GetPersonList(this))
                {
                    foreach (var children in person.ChildrenList)
                    {
                        result.Add(children);
                    }
                }
                
                return result.ToList();
            }
        }

        public List<Person> Persons
        {
            get
            {
                var result = new List<Person>();
                
                foreach(Person person in Session.Current.Scenario.GetPersonList(this))
                {
                    result.Add(person);
                }

                return result;
            }
        }

        public List<Person> GetPersonsExcludeNvGuan()
        {
            var result = new List<Person>();
            var persons = Session.Current.Scenario.GetPersonList(this);
            
            foreach (Person person in persons)
            {
                if (!person.NvGuan && !person.IsDiplomaticHostage)
                {
                    result.Add(person);
                }
            }
            return result;
        }

        public List<Person> GetNvGuans()
        {
            var result = new List<Person>();

            foreach (Person person in Session.Current.Scenario.GetPersonList(this))
            {
                if (person.NvGuan)
                {
                    result.Add(person);
                }
            }

            return result;
        }

        public List<Person> GetPromotableNvGuans()
        {
            var result = new List<Person>();

            foreach (Person person in Session.Current.Scenario.GetPersonList(this))
            {
                if (person.NvGuanPromotable)
                {
                    result.Add(person);
                }
            }

            return result;
        }

        public bool PromoteNvGuanAvail() => GetPromotableNvGuans().Count > 0;

        public List<Person> MovablePersons => GetPersonsExcludeNvGuan();

        /// <summary>
        /// 城内及调动途中可承担军事/征兵/调动工作的有效武将数（排除女官与外交人质）
        /// </summary>
        public int EffectiveMilitaryPersonCount
        {
            get
            {
                int count = 0;
                var persons = Session.Current.Scenario.GetPersonListInternal(this);
                if (persons != null)
                {
                    for (int i = 0; i < persons.Count; i++)
                    {
                        var p = persons[i];
                        if (p != null && !p.NvGuan && !p.IsDiplomaticHostage)
                        {
                            count++;
                        }
                    }
                }
                var moving = Session.Current.Scenario.GetMovingPersonListInternal(this);
                if (moving != null)
                {
                    for (int i = 0; i < moving.Count; i++)
                    {
                        var p = moving[i];
                        if (p != null && !p.NvGuan && !p.IsDiplomaticHostage)
                        {
                            count++;
                        }
                    }
                }
                return count;
            }
        }

        public List<Person> GetMovingPersons()
        {
            var result = new List<Person>();
            var persons = Session.Current.Scenario.GetMovingPersonList(this);

            foreach (Person person in persons)
            {
                result.Add(person);
            }

            return result;
        }

        public List<Person> GetNoFactionPersons()
        {
            var result = new List<Person>();
            var persons = Session.Current.Scenario.GetNoFactionPersonList(this);

            foreach (Person person in persons)
            {
                result.Add(person);
            }

            return result;
        }

        public List<Person> GetNoFactionMovingPersons()
        {
            var result = new List<Person>();
            var persons = Session.Current.Scenario.GetNoFactionMovingPersonList(this);

            foreach (Person person in persons)
            {
                result.Add(person);
            }

            return result;
        }

        public List<Person> GetConcubines()
        {
            var result = new List<Person>();

            foreach (Person person in Session.Current.Scenario.GetPrincessPersonList(this))
            {
                result.Add(person);
            }
            
            return result;
        }

        public List<Person> GetDisasterPersons()
        {
            var result = new List<Person>();

            foreach (Person person in Session.Current.Scenario.GetZhenzaiPersonList(this))
            {
                result.Add(person);
            }
            
            return result;
        }

        public List<Person> GetAgriculturePersons()
        {
            var result = new List<Person>();

            foreach (Person person in Session.Current.Scenario.GetAgriculturePersonList(this))
            {
                result.Add(person);
            }

            return result;
        }

        public List<Person> GetCommercePersons()
        {
            var result = new List<Person>();

            foreach (Person person in Session.Current.Scenario.GetCommercePersonList(this))
            {
                result.Add(person);
            }

            return result;
        }

        public List<Person> GetTechnologyPersons()
        {
            var result = new List<Person>();

            foreach (Person person in Session.Current.Scenario.GetTechnologyPersonList(this))
            {
                result.Add(person);
            }

            return result;
        }

        public List<Person> GetDomintaionPersons()
        {
            var result = new List<Person>();

            foreach (Person person in Session.Current.Scenario.GetDomintaionPersonList(this))
            {
                result.Add(person);
            }

            return result;
        }

        public List<Person> GetMoralePersons()
        {
            var result = new List<Person>();

            foreach (Person person in Session.Current.Scenario.GetMoralePersonList(this))
            {
                result.Add(person);
            }

            return result;
        }

        public List<Person> GetEndurancePersons()
        {
            var result = new List<Person>();

            foreach (Person person in Session.Current.Scenario.GetEndurancePersonList(this))
            {
                result.Add(person);
            }

            return result;
        }

        public List<Person> GetTrainingPersons()
        {
            var result = new List<Person>();

            foreach (Person person in Session.Current.Scenario.GetTrainingPersonList(this))
            {
                result.Add(person);
            }

            return result;
        }

        public List<Person> GetDiplomaticPersons()
        {
            var result = new List<Person>();

            foreach (var person in Session.Current.Scenario.AllPersons.Values)
            {
                if (person.Status == PersonStatus.Normal
                    && person.LocationArchitecture == this
                    && person.LocationTroop == null
                    && !BelongedFaction.GetMayors().Contains(person))
                {
                    result.Add(person);
                }
            }

            return result;
        }

        public List<Military> ZhengzaiBuchongDeBiandui()
        {
            var result = new List<Military>();

            foreach (var military in Militaries)
            {
                if (military.RecruitmentPerson != null)
                {
                    result.Add(military);
                }
            }
            return result;
        }

        [DataMember]
        public int MilitaryPopulation { get; set; }

        private void AddAllAILink(int level, int levelMax, Architecture root, List<Architecture> path)
        {
            path.Add(root);
            if (root != this)
            {
                double num = 0.0;
                for (int i = 1; i < path.Count; i++)
                {
                    num += Session.Current.Scenario.GetDistance(path[i - 1].ArchitectureArea, path[i].ArchitectureArea);
                }
                if (!this.AIAllLinkNodes.ContainsKey(root.ID))
                {
                    LinkNode node = new LinkNode();
                    node.A = root;
                    node.Level = level;
                    foreach (Architecture architecture in path)
                    {
                        node.Path.Add(architecture);
                    }
                    node.Distance = num;
                    this.AIAllLinkNodes.Add(root.ID, node);
                }
                else if ((this.AIAllLinkNodes[root.ID].Level == level) && (this.AIAllLinkNodes[root.ID].Distance > num))
                {
                    this.AIAllLinkNodes[root.ID].Distance = num;
                    this.AIAllLinkNodes[root.ID].Path.Clear();
                    foreach (Architecture architecture in path)
                    {
                        this.AIAllLinkNodes[root.ID].Path.Add(architecture);
                    }
                }
                else if (this.AIAllLinkNodes[root.ID].Level > level)
                {
                    this.AIAllLinkNodes[root.ID].Level = level;
                    this.AIAllLinkNodes[root.ID].Path.Clear();
                    foreach (Architecture architecture in path)
                    {
                        this.AIAllLinkNodes[root.ID].Path.Add(architecture);
                    }
                }
            }
            if (level < levelMax)
            {
                foreach (var architecture in root.GetAILinks())
                {
                    this.AILinkProcedureDetails.Enqueue(new AILinkProcedureDetail(level + 1, architecture, path));
                }
            }
        }

        public string BuildingFacilityName
        {
            get
            {
                if (!Session.Current.Scenario.GameCommonData.AllFacilityKindLevels.TryGetValue(BuildingFacility, out var facilityLevel))
                {
                    return "——";
                }
                return facilityLevel.Level > 1 ? $"{facilityLevel.Name} Lv{facilityLevel.Level}" : facilityLevel.Name;
            }
        }

        public string SheshiMiaoshu
        {
            get
            {
                if (Session.Current.Scenario.GameCommonData.AllFacilityKindLevels.TryGetValue(BuildingFacility, out var facilityLevel))
                {
                    return facilityLevel.Level > 1 ? $"{facilityLevel.Name} Lv{facilityLevel.Level}" : facilityLevel.Name;
                }
                else if (FacilityPositionCount > 0 && FacilityPositionLeft <= 0)
                {
                    return "已建满";
                }
                else
                {
                    return FacilityPositionString;
                }
            }
        }

        public void AddBaseSupplyingArchitecture()
        {
            foreach (Point point in this.BaseFoodSurplyArea.Area)
            {
                if (!Session.Current.Scenario.PositionOutOfRange(point))
                {
                    Session.Current.Scenario.MapTileData[point.X, point.Y].AddSupplyingArchitecture(this);
                }
            }
        }

        private void AddCloseRoutewayDestinationArchitectures(Architecture a, float previousrate)
        {
            foreach (Routeway routeway in a.Routeways)
            {
                float minRate = 1f;
                if ((routeway.EndArchitecture != null) && routeway.IsActiveInArea(routeway.EndArchitecture.GetRoutewayStartArea(), out minRate))
                {
                    float rate = previousrate * (1f - (minRate * this.BelongedFaction.RateOfFoodTransportBetweenArchitectures));
                    if (rate > routeway.EndArchitecture.surplusRate)
                    {
                        routeway.EndArchitecture.surplusRate = rate;
                        routeway.EndArchitecture.PathRoutewayID = routeway.ID;
                        if (!this.RoutewayDestinationArchitectures.ContainsKey(routeway.EndArchitecture.ID))
                        {
                            this.RoutewayDestinationArchitectures.Add(routeway.EndArchitecture.ID, routeway.EndArchitecture);
                        }
                        this.RoutewayProcedures.Enqueue(new RoutewayProcedureDetail(routeway.EndArchitecture, rate));
                    }
                }
            }
        }

        public void AddFundPack(int fund, int days, int sourceArchitectureId = -1)
        {
            if (fund > 0)
            {
                FundPacks.Add(new FundPack(fund, days, sourceArchitectureId));
            }
        }

        public void AddFoodPack(int food, int days, int sourceArchitectureId = -1)
        {
            if (food > 0)
            {
                FoodPacks.Add(new FoodPack(food, days, sourceArchitectureId));
            }
        }

        /*
        private void AddMessageToTodayMilitaryScaleSpyMessage(Military m)
        {
            this.CreateMilitaryScaleSpyMessage(m);
        }

        private void AddMessageToTodayNewMilitarySpyMessage(Military m)
        {
            if (this.TodayNewMilitarySpyMessage == null)
            {
                this.TodayNewMilitarySpyMessage = this.CreateNewMilitarySpyMessage(m);
            }
            else
            {
                this.TodayNewMilitarySpyMessage.Message3 = this.TodayNewMilitarySpyMessage.Message3 + "," + m.Name;
            }
        }

        private void AddMessageToTodayNewTroopSpyMessage(Troop t, bool hand)
        {
            if (this.TodayNewTroopSpyMessage == null)
            {
                this.TodayNewTroopSpyMessage = this.CreateNewTroopSpyMessage(t, hand);
            }
            else
            {
                this.TodayNewTroopSpyMessage.Message3 = this.TodayNewTroopSpyMessage.Message3 + "," + t.DisplayName;
            }
        }
        */

        public void InitMilitaries(List<Military> militaries)
        {
            foreach (var military in militaries)
            {
                military.BelongedArchitecture = this;
            }
            Militaries = militaries;
        }

        public void AddMilitary(Military military)
        {
            if (military == null) return;
            if (!Militaries.Contains(military))
            {
                Militaries.Add(military);
            }
            military.BelongedArchitecture = this;
            if (BelongedFaction != null)
            {
                military.BelongedFaction = BelongedFaction;
            }
        }

        private List<Person> SelectSubOfficersToTroop(Troop troop)
        {
            var leader = troop.Leader;
            var result = new List<Person>
            {
                leader
            };
            if (leader == null) return result;

            var movables = MovablePersons;
            int unusedCount = 0;
            foreach (var p in movables)
            {
                if (p != null && p != leader && !p.Selected && p.WaitForFeiZi == null && !troop.Persons.Contains(p))
                {
                    unusedCount++;
                }
            }
            if (unusedCount == 0) return result;

            int remainingMils = Math.Max(1, MilitaryCount);
            // 城内富余武将越多越倾向给主力配齐 1~2 名副将，但绝不把本应独立带兵的名将全部吸干
            int maxSubs = unusedCount >= remainingMils + 2 ? 2 : 1;

            int RelationWithLeader(Person p) => p.GetRelation(leader) + leader.GetRelation(p);

            bool IsEligibleSub(Person p)
            {
                if (p == null || p == leader || p.Selected || p.WaitForFeiZi != null) return false;
                if (troop.Persons.Contains(p) || result.Contains(p)) return false;
                if (p.HasLeaderValidTitle) return false;
                if (p.FightingForce >= leader.FightingForce) return false;
                // 过滤高疲劳武将，避免把本应回城休整的疲劳将领继续塞进副将栏拖垮能力
                if (p.TooTiredToBattle || p.Tiredness >= 55) return false;
                // 严禁把与主将交恶的武将塞进同一支部队（负关系在攻防公式中按 4 倍扣减）
                if (RelationWithLeader(p) < -150) return false;
                return true;
            }

            // 1) 优先补谋略短板（择优挑选谋略+关系综合最优者，避免被敌计略控死）
            if (result.Count - 1 < maxSubs && troop.TroopIntelligence < 80 - leader.Calmness && leader.Character.IntelligenceRate >= 0.75f)
            {
                Person bestInt = null;
                double bestScore = double.MinValue;
                foreach (var p in movables)
                {
                    if (!IsEligibleSub(p)) continue;
                    if (p.Intelligence < 75 - leader.Calmness || p.Intelligence - troop.TroopIntelligence < 10) continue;
                    if (p.Strength >= troop.TroopStrength && p.Command >= troop.TroopCommand) continue;
                    int rel = RelationWithLeader(p);
                    double score = (p.Intelligence - troop.TroopIntelligence) * 6.0 + rel / 20.0 + (p.HasSubofficerValidTitle ? 30.0 : 0.0);
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestInt = p;
                    }
                }
                if (bestInt != null)
                {
                    bestInt.Selected = true;
                    result.Add(bestInt);
                }
            }

            // 2) 综合打分选拔 1~2 名高协同副将：亲密关系（最高+20%攻防）、配偶、亲近补武/统短板、副将称号
            while (result.Count - 1 < maxSubs)
            {
                Person bestSub = null;
                double bestScore = 35.0; // 需要达到实质增益门槛才编入副将，避免浪费人手

                foreach (var p in movables)
                {
                    if (!IsEligibleSub(p)) continue;
                    // 若城里武将紧缺，不要把可独立领军的 75+ 统武强将当副将消耗掉
                    if (unusedCount <= remainingMils + 1 && (p.Command >= 75 || p.Strength >= 78)) continue;

                    int rel = RelationWithLeader(p);
                    double score = 0.0;

                    if (p == leader.Spouse) score += 95.0;
                    if (rel > 0) score += Math.Min(180.0, rel / 18.0);

                    bool veryClose = p.IsVeryCloseTo(leader);
                    bool close = veryClose || p.Closes(leader);
                    if (close)
                    {
                        double transfer = veryClose ? 1.0 : 0.5;
                        if (troop.TroopStrength < 82 && p.Strength > troop.TroopStrength + 6)
                        {
                            score += (p.Strength - troop.TroopStrength) * transfer * 5.0;
                        }
                        if (troop.TroopCommand < 82 && p.Command > troop.TroopCommand + 6)
                        {
                            score += (p.Command - troop.TroopCommand) * transfer * 5.0;
                        }
                    }

                    if (p.HasSubofficerValidTitle)
                    {
                        score += 45.0 + Math.Min(40.0, p.SubFightingForce / 1500.0);
                    }
                    else if (unusedCount >= remainingMils + 2 && p.SubFightingForce >= leader.FightingForce * 0.35)
                    {
                        score += 25.0 + Math.Min(30.0, p.SubFightingForce / 2000.0);
                    }

                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestSub = p;
                    }
                }

                if (bestSub == null) break;
                bestSub.Selected = true;
                result.Add(bestSub);
                unusedCount--;
            }
            /*
            foreach (Person person in this.MovablePersons)
            {
                if (person.WaitForFeiZi != null) continue;
                if ((!person.Selected && !t.Persons.HasGameObject(person)) && ((person.FightingForce < t.Leader.FightingForce) && !person.HasLeaderValidTitle))
                {
                    int incrementPerDayOfCombativity = t.IncrementPerDayOfCombativity;
                    bool immunityOfCaptive = t.ImmunityOfCaptive;
                    int routIncrementOfCombativity = t.RoutIncrementOfCombativity;
                    int attackDecrementOfCombativity = t.AttackDecrementOfCombativity;
                    int count = t.CombatMethods.Count;
                    int chanceIncrementOfCriticalStrike = t.ChanceIncrementOfCriticalStrike;
                    int chanceDecrementOfCriticalStrike = t.ChanceDecrementOfCriticalStrike;
                    int chanceIncrementOfChaosAfterCriticalStrike = t.ChanceIncrementOfChaosAfterCriticalStrike;
                    int avoidSurroundedChance = t.AvoidSurroundedChance;
                    int chaosAfterSurroundAttackChance = t.ChaosAfterSurroundAttackChance;
                    int chanceIncrementOfStratagem = t.ChanceIncrementOfStratagem;
                    int chanceDecrementOfStratagem = t.ChanceDecrementOfStratagem;
                    int chanceIncrementOfChaosAfterStratagem = t.ChanceIncrementOfChaosAfterStratagem;
                    foreach (Skill s in person.Skills.GetSkillList())
                    {
                        s.Influences.PurifyInfluence(this, Applier.Skill, s.ID);
                    }
                    foreach (Title i in person.Titles)
                    {
                        i.Influences.PurifyInfluence(this, Applier.Title, i.ID);
                    }
                    person.ApplySkills(false);
                    person.ApplyTitles(false);
                    if (((((((t.IncrementPerDayOfCombativity > incrementPerDayOfCombativity) || (t.ImmunityOfCaptive != immunityOfCaptive)) || ((t.RoutIncrementOfCombativity > routIncrementOfCombativity) || (t.AttackDecrementOfCombativity > attackDecrementOfCombativity))) || ((t.CombatMethods.Count > count) || (((t.TroopStrength >= 70) && (t.ChanceIncrementOfCriticalStrike > chanceIncrementOfCriticalStrike)) && (t.ChanceIncrementOfCriticalStrike <= 50)))) || (((((t.TroopCommand >= 70) && (t.ChanceDecrementOfCriticalStrike > chanceDecrementOfCriticalStrike)) && (t.ChanceDecrementOfCriticalStrike <= 50)) || (((t.ChanceIncrementOfCriticalStrike >= 10) && (t.ChanceIncrementOfChaosAfterCriticalStrike > chanceIncrementOfChaosAfterCriticalStrike)) && (t.ChanceIncrementOfChaosAfterCriticalStrike <= 100))) || (((t.AvoidSurroundedChance <= 80) && (t.AvoidSurroundedChance > avoidSurroundedChance)) || ((t.ChaosAfterSurroundAttackChance <= 20) && (t.ChaosAfterSurroundAttackChance > chaosAfterSurroundAttackChance))))) || ((((t.TroopIntelligence >= 70) && (t.ChanceIncrementOfStratagem > chanceIncrementOfStratagem)) && (t.ChanceIncrementOfStratagem <= 30)) || (((t.TroopIntelligence >= 70) && (t.ChanceDecrementOfStratagem > chanceDecrementOfStratagem)) && (t.ChanceDecrementOfStratagem <= 30)))) || (((t.TroopIntelligence >= 0x55) && (t.ChanceIncrementOfChaosAfterStratagem > chanceIncrementOfChaosAfterStratagem)) && (t.ChanceIncrementOfChaosAfterStratagem <= 100)))
                    {
                        person.Selected = true;
                        result.Add(person);
                        personCnt++;
                    }
                }
                if (personCnt >= 5) break;
            }
            */
            return result;
        }

        public void AddPopulationPack(int days, int population)
        {
            PopulationPacks.Add(new PopulationPack(days, population));
        }

        public void AddMilitaryPopulationPack(int days, int population)
        {
            MilitaryPopulationPacks.Add(new PopulationPack(days, population));
        }

        /*
        public void AddSpyPack(Person person, int days)
        {
            SpyPack item = new SpyPack(person, days);
            this.SpyPacks.Add(item);
        }
        */

        public bool AgricultureAvail()
        {
            return (_architectureKind.HasAgriculture && this.HasPerson());
        }

        private void RoutewayAI()
        {
            if (GameObject.Random(10) != 0) return;

            var toRemove = new List<Routeway>();
            foreach (Routeway routeway in Routeways)
            {
                if (!routeway.IsInUsing)
                {
                    toRemove.Add(routeway);
                }
            }

            foreach (Routeway routeway in toRemove)
            {
                RemoveRoutewayToArchitecture(routeway.DestinationArchitecture);
            }
        }

        public void AI()
        {
            //this.PlayAIZhaoXian();
            this.PrepareAI();
            this.AIExpand();
            this.AIExecute();
            this.RoutewayAI();
            this.AITreasure();
            this.AITrade();
            this.AIMilitary();
           // this.DiplomaticRelationAI();
            this.AICampaign();
            this.OutsideTacticsAI();
            this.AIWork(false);
            this.InsideTacticsAI();
            this.AIFacility();
            this.AIExpand();
            this.AIWartimeSpending();
            this.AIDiplomaticTactics();

            ExtensionInterface.call("AIArchitecture", new Object[] { Session.Current.Scenario, this });
        }

        private void AIExpand()
        {
            if (this.ExpandAvail())
            {
                int tributeReserve = this.ExpectedTributeExpense;
                if (tributeReserve > 0 && this.Fund - this.ExpandFund() < tributeReserve)
                {
                    return;
                }
                this.Expand();
            }
        }

        private void AIExecute()
        {
            if (Session.Current.Scenario.IsPlayer(this.BelongedFaction)) return;
            if (Session.GlobalVariables.AIExecutionRate <= 0) return;

            //AI for executing officers. High ambition and low personal loyalty leads to higher chance of execution (rate lower => higher chance)
            int uncruelty = this.BelongedFaction.Leader.Uncruelty;
            if (uncruelty > Session.Parameters.AIExecuteMaxUncreulty) return;

            //int leaderExecutionRate = uncruelty <= 2 ? 5 : uncruelty * uncruelty * uncruelty * 2;
            //int leaderExecutionRate = uncruelty * uncruelty * uncruelty * 4;
            foreach (Captive i in this.Captives)
            {
                bool cannotRecruit = !i.CaptivePerson.RecruitableBy(this.BelongedFaction, (int)((uncruelty - 2) * Session.Parameters.AIExecutePersonIdealToleranceMultiply))
                    || this.BelongedFaction.Leader.Hates(i.CaptivePerson)
                    || i.CaptivePerson.Hates(this.BelongedFaction.Leader);
                if (!cannotRecruit) continue;

                int merit = Math.Max(1, i.CaptivePerson.Merit);
                double meritFactor = Session.GlobalVariables.AIExecuteBetterOfficer ? 100000.0 / merit : merit / 100000.0;
                // 保留异族更倾向处斩义理>=2俘虏的设定，但按统一公式给 5 倍权重并受 AIExecutionRate 控制，取代原硬编码每回合 10%
                double alienMultiplier = (this.BelongedFaction.IsAlien && i.CaptivePerson.PersonalLoyalty >= 2) ? 5.0 : 1.0;
                int executionDenom = Math.Max(1, (int)(uncruelty * uncruelty * meritFactor * (100.0 / Session.GlobalVariables.AIExecutionRate) / alienMultiplier));

                if (GameObject.Random(executionDenom) == 0)  //处斩几率修改系数就可以，可设为小数
                {
                    if (!this.BelongedFaction.Leader.HasStrainTo(i.CaptivePerson))
                    {
                        if (!this.BelongedFaction.Leader.Sex && this.BelongedFaction.IsPersonForHouGong(i.CaptivePerson, true))
                        {
                            this.BelongedFaction.AIActuallyMakeMarriage(this.BelongedFaction.Leader, i.CaptivePerson);   
                        }
                        else
                        {
                            Session.MainGame.mainGameScreen.OnExecute(this.BelongedFaction.Leader, i.CaptivePerson);
                            i.CaptivePerson.execute(this.BelongedFaction);
                        }

                        break;
                    }
                }
            }
            /*foreach (Person i in this.Persons)
            {
                if (!i.RecruitableBy(this.BelongedFaction) &&
                    GameObject.Random((int)(leaderExecutionRate / 2 * (100000.0 / i.Merit))) == 0)
                {
                    i.execute(this.BelongedFaction.Leader);
                    break;
                }
            }*/
        }

        /// <summary>
        /// 前线可征兵城池是否兵力薄弱（尚未凑足基本防卫部队）
        /// </summary>
        private bool IsFrontlineUnderGarrisoned()
        {
            return _architectureKind.HasPopulation
                && (FrontLine || HostileLine || CriticalHostile)
                && (EffectiveMilitaryCount < 2 || ArmyScale < FewArmyScale || ArmyQuantity < 6000);
        }

        /// <summary>
        /// AI 建造/升级设施后必须保留的最低资金底线，避免把城池现金打空导致无法编兵/补充/内政
        /// </summary>
        private int GetAIFacilityFundReserve(FacilityKindLevel candidateLevel)
        {
            int baseReserve = Math.Max(0, EnoughFund);
            if (candidateLevel != null && candidateLevel.IsBasicOffice)
            {
                return Math.Min(baseReserve, 1500);
            }

            int reserve = baseReserve;
            bool isEconomic = candidateLevel != null && candidateLevel.IsEconomic;
            if (!isEconomic)
            {
                if (IsFrontlineUnderGarrisoned())
                {
                    reserve += 10000;
                }
                else if (FrontLine || HostileLine)
                {
                    reserve += 3500;
                }
            }

            // 若本城正被势力规划为二级/高级扩建目标，预留扩建资金避免被普通设施花光
            if (BelongedFaction != null
                && BelongedFaction.PlanExpandArchitecture == this
                && CanExpandExceptFund())
            {
                reserve += ExpandFund();
            }
            return reserve;
        }

        /// <summary>
        /// 判断当前是否仍有可立即兴建或原地升级的非大型经济/钱粮设施（用于避免赤字前线城卡死在第一阶段）
        /// </summary>
        private bool HasBuildableNonMajorEconomyFacility()
        {
            var commonData = Session.Current.Scenario.GameCommonData;
            int posLeft = FacilityPositionLeft;

            foreach (var facility in Facilities)
            {
                var nextLevel = facility.NextLevel;
                if (nextLevel == null || nextLevel.IsExtension || nextLevel.IsMajorFacility) continue;
                if (nextLevel.AIBuildStage != FacilityBuildStage.Economy) continue;
                if (!nextLevel.CanUpgrade(this, facility)) continue;
                if (GetUpgradeExtraSpace(facility, nextLevel) <= posLeft)
                {
                    return true;
                }
            }

            foreach (var item in commonData.GroupedFacilityKindLevels)
            {
                var firstLevel = item.Value.FirstOrDefault();
                if (firstLevel == null || firstLevel.IsExtension || firstLevel.IsMajorFacility) continue;
                if (firstLevel.AIBuildStage != FacilityBuildStage.Economy) continue;
                if (!firstLevel.CanBuild(this, isUpgrade: false)) continue;
                if (firstLevel.PositionOccupied <= posLeft)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 检测本城在规则上是否具备修建基础钱粮设施的条件（不写死城池类型 ID：关城等无法建农田/市集/渔港的架构自动返回 false）
        /// </summary>
        private bool HasPotentialBasicEconomyCapability()
        {
            if (!_architectureKind.HasAgriculture && !_architectureKind.HasCommerce) return false;
            var commonData = Session.Current.Scenario.GameCommonData;
            foreach (var item in commonData.GroupedFacilityKindLevels)
            {
                var firstLevel = item.Value.FirstOrDefault();
                if (firstLevel == null) continue;
                // 若本城可建根基治所（如普通城池尚未造治所），则仍具备完整经济发育潜力
                if (firstLevel.IsBasicOffice && Condition.CheckConditionList(firstLevel.Conditions, this))
                {
                    return true;
                }
                if (firstLevel.IsExtension || firstLevel.IsMajorFacility) continue;
                if (!firstLevel.IsEconomic) continue;
                if (firstLevel.FacilityType != FacilityType.General) continue;
                if (firstLevel.PositionOccupied > FacilityPositionCount) continue;
                if (Condition.CheckConditionList(firstLevel.Conditions, this))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 计算城池当前的设施发育阶段：先出钱粮（hasEconBase）-> 后出兵/城防（hasMilBase）-> 再搞高级与大型设施
        /// </summary>
        private void EvaluateAIFacilityBuildStages(bool expectedNetFundNonNeg, bool foodIncomeEnough, out bool hasEconBase, out bool hasMilBase)
        {
            bool hasProfitFac = false;
            bool hasFoodFac = false;
            bool hasMilCore = false;

            for (int i = 0; i < Facilities.Count; i++)
            {
                var kl = Facilities[i]?.KindLevel;
                if (kl == null) continue;
                if (kl.IsProfitable) hasProfitFac = true;
                if (kl.IsFoodProducing) hasFoodFac = true;
                if (kl.IsCoreMilitaryAnchor) hasMilCore = true;
            }

            if (!HasPotentialBasicEconomyCapability() && !hasProfitFac && !hasFoodFac)
            {
                // 关城/关隘/军营等无法修建通用经济设施的据点，自动跳过第一阶段进入军事城防阶段
                hasEconBase = true;
            }
            else
            {
                bool hasCoreEconFacilities = (!_architectureKind.HasCommerce || hasProfitFac)
                    && (!_architectureKind.HasAgriculture || hasFoodFac);
                if (!hasCoreEconFacilities)
                {
                    hasEconBase = false;
                }
                else if (expectedNetFundNonNeg && foodIncomeEnough)
                {
                    hasEconBase = true;
                }
                else
                {
                    // 已建成基础钱粮设施但因驻军开销仍处于赤字时，仅当还能继续补经济设施时留在第一阶段，避免死锁
                    hasEconBase = !HasBuildableNonMajorEconomyFacility();
                }
            }

            // 小空间据点若剩余空间已不足以再放下任何非扩展核心军事设施且不能拆除，放行至高级/增筑阶段避免死锁；
            // 纯经济型安全后方城（非活跃前线、非募兵枢纽、非军事专精）无需强行先建军营即可升级治所与耐久设施
            var facCfg = FactionScaleHelper.FacilityAI;
            bool isPureEconRear = facCfg.RearPureEconSkipMilGate
                && !IsActiveFrontLine
                && !HasHostileTroopsInView()
                && !PotentialFrontLine
                && !IsBigRecruitmentHub
                && !HasMilitarySpecialty;
            bool hasSpaceForCoreMil = FacilityPositionLeft >= 2 || BelongedSection?.AIDetail?.AllowFacilityRemoval == true;
            hasMilBase = hasMilCore || isPureEconRear || !hasSpaceForCoreMil;
        }

        /// <summary>
        /// 大型/奇观/昂贵设施的势力级统筹门禁（全参数走 FactionBalance.json 的 AIStrategy.Facility 配置）
        /// </summary>
        internal bool CanAIBuildMajorFacility(FacilityKindLevel level, int fundCost, int baseReserve)
        {
            if (level == null || BelongedFaction == null) return false;
            if (HasHostileTroopsInView() || RecentlyAttacked > 0 || IsFrontlineUnderGarrisoned()) return false;

            var cfg = FactionScaleHelper.FacilityAI;

            // 城池增筑等人口上限增筑：仅在人口接近当前上限时考虑
            if (level.IsPopulationExpansion)
            {
                int popCeiling = PopulationCeiling;
                if (popCeiling <= 0 || Population < (int)(popCeiling * cfg.PopulationExpansionMinFillRatio))
                {
                    return false;
                }
            }

            // 本城必须现款直接够付且付后仍有充足缓冲（禁止为大型设施跨月锁钱）
            int cityBuffer = baseReserve + Math.Max(cfg.MajorCityMinExtraBuffer, baseReserve);
            if (Fund - fundCost < cityBuffer) return false;

            long factionTotalFund = 0;
            int archCount = 0;
            int activeFrontCount = 0;
            int underGarrisonedFrontCount = 0;

            foreach (var arch in BelongedFaction.Architectures)
            {
                if (arch == null || arch.Abandoned) continue;
                archCount++;
                factionTotalFund += arch.Fund;

                bool isArchFront = arch.IsActiveFrontLine || arch.HasHostileTroopsInView() || arch.RecentlyAttacked > 0;
                if (isArchFront)
                {
                    activeFrontCount++;
                    if (arch.IsFrontlineUnderGarrisoned())
                    {
                        underGarrisonedFrontCount++;
                    }
                }

                // 任意活跃前线或大城募兵枢纽资金跌破安全底线时，全势力暂缓大型设施建设
                if ((isArchFront || arch.IsBigRecruitmentHub) && arch.Fund + arch.FundInPack < arch.EnoughFund)
                {
                    return false;
                }
            }

            long minFactionFund = (long)(fundCost * cfg.MajorFactionCostMultiplier) + (long)archCount * cfg.MajorFactionPerCityReserve;
            if (factionTotalFund < minFactionFund) return false;

            if (activeFrontCount > 0 && underGarrisonedFrontCount > (int)(activeFrontCount * cfg.MajorMaxUnderGarrisonedFrontShare))
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// 检查新增非经济设施的月维护费是否仍在城池财政承载范围内
        /// </summary>
        private bool CanAffordNonEconomicFacilityMaintenance(int deltaMaintenance)
        {
            if (deltaMaintenance <= 0) return true;
            if (HasDisabledFacilities) return false;

            int nextMaint = (deltaMaintenance + FacilityMaintenanceCost) * 30;
            if (_architectureKind.HasCommerce)
            {
                int baseFundIncome = ExpectedFundWithoutAIBonus;
                int maxNonEconMaint = Math.Max(360, (int)(baseFundIncome * 0.35));
                int minNetFundAfter = Math.Max(500, (int)(baseFundIncome * 0.20));
                return nextMaint <= maxNonEconMaint
                    && ExpectedNetFund - deltaMaintenance * 30 >= minNetFundAfter;
            }

            return nextMaint <= 360 && IsFundAbundant;
        }

        private bool AIExtension(bool hasEconBase, bool hasMilBase)
        {
            if (BuildingFacility >= 0 || BelongedFaction == null) return false;

            var commonData = Session.Current.Scenario.GameCommonData;
            bool frontlineUnderGarrisoned = IsFrontlineUnderGarrisoned();
            int baseReserve = Math.Max(0, EnoughFund);
            int factionTechPoint = BelongedFaction.TechniquePoint + BelongedFaction.TechniquePointForFacility;

            // 先检查已有增筑设施是否可升级（常规行政升级如治所→郡府在完成经济基础后即可推进；大型增筑还需满足军事基础与势力级统筹门禁）
            if (hasEconBase && (!frontlineUnderGarrisoned || IsFundAbundant))
            {
                foreach (var facility in StaticMethods.GetRandomList(Facilities))
                {
                    var nextLevel = facility.NextLevel;
                    if (nextLevel == null || !nextLevel.IsExtension || !nextLevel.CanUpgrade(this, facility)) continue;
                    if (!hasMilBase && !nextLevel.IsNonMajorAdminExtension) continue;

                    int extraSpace = GetUpgradeExtraSpace(facility, nextLevel);
                    if (extraSpace > FacilityPositionLeft) continue;

                    var fundCost = GetFacilityFundCost(nextLevel);
                    var pointCost = GetFacilityPointCost(nextLevel);
                    var days = Math.Max(1, GetFacilityDays(nextLevel));
                    int reserve = GetAIFacilityFundReserve(nextLevel);

                    if (nextLevel.IsMajorFacility)
                    {
                        if (CanAIBuildMajorFacility(nextLevel, fundCost, baseReserve)
                            && Fund - fundCost >= reserve
                            && factionTechPoint >= pointCost)
                        {
                            BelongedFaction.DepositTechniquePointForFacility(pointCost);
                            BeginToUpgradeFacility(facility, nextLevel);
                            return true;
                        }
                        continue;
                    }

                    if (Fund - fundCost >= reserve && factionTechPoint >= pointCost)
                    {
                        BelongedFaction.DepositTechniquePointForFacility(pointCost);
                        BeginToUpgradeFacility(facility, nextLevel);
                        return true;
                    }
                    else if (!frontlineUnderGarrisoned && ExpectedFund != 0 && (fundCost - (Fund - reserve)) / ExpectedFund + 1 <= days / 15)
                    {
                        if (GameObject.GetChance(33) && (factionTechPoint < pointCost))
                        {
                            BelongedFaction.SaveTechniquePointForFacility(pointCost / days);
                        }
                        PlanFacilityKind = nextLevel;
                        PlanUpgradeFacilityId = facility.ID;
                        return true;
                    }
                }
            }

            var allFacilityKinds = commonData.AllFacilityKinds.Values.ToList();
            foreach (var kind in StaticMethods.GetRandomList(allFacilityKinds))
            {
                var facilityKindLevels = commonData.GroupedFacilityKindLevels.GetValueOrDefault(kind.ID);
                var facilityLevel = facilityKindLevels?.FirstOrDefault();

                if (facilityLevel == null || !facilityLevel.IsExtension || !facilityLevel.CanBuild(this, isUpgrade: false)) continue;

                bool isBasicOffice = facilityLevel.IsBasicOffice;
                if (!isBasicOffice && (!hasEconBase || !hasMilBase)) continue;
                if (frontlineUnderGarrisoned && !isBasicOffice && !IsFundAbundant) continue;

                if (facilityLevel.PositionOccupied > FacilityPositionLeft) continue;

                var fundCost = GetFacilityFundCost(facilityLevel);
                var pointCost = GetFacilityPointCost(facilityLevel);
                var days = Math.Max(1, GetFacilityDays(facilityLevel));
                int reserve = GetAIFacilityFundReserve(facilityLevel);

                if (facilityLevel.IsMajorFacility)
                {
                    if (CanAIBuildMajorFacility(facilityLevel, fundCost, baseReserve)
                        && Fund - fundCost >= reserve
                        && factionTechPoint >= pointCost)
                    {
                        BelongedFaction.DepositTechniquePointForFacility(pointCost);
                        BeginToBuildAFacility(facilityLevel);
                        return true;
                    }
                    continue;
                }

                if (Fund - fundCost >= reserve && factionTechPoint >= pointCost)
                {
                    BelongedFaction.DepositTechniquePointForFacility(pointCost);
                    BeginToBuildAFacility(facilityLevel);
                    return true;
                }
                else if ((!frontlineUnderGarrisoned || isBasicOffice) && ExpectedFund != 0 && (fundCost - (Fund - reserve)) / ExpectedFund + 1 <= days / 15)
                {
                    if (GameObject.GetChance(33) && (factionTechPoint < pointCost))
                    {
                        BelongedFaction.SaveTechniquePointForFacility(pointCost / days);
                    }
                    PlanFacilityKind = facilityLevel;
                    PlanUpgradeFacilityId = -1;
                    return true;
                }
            }

            return false;
        }

        private void AIFacility()
        {
            if ((PlanArchitecture == null || GameObject.GetChance(10)) && BuildingFacility < 0 && FacilityPositionCount > 0)
            {
                if (PlanFacilityKind != null && BelongedFaction != null)
                {
                    bool isBasicOffice = PlanFacilityKind.IsBasicOffice;
                    Facility existingPlanTarget = PlanUpgradeFacilityId >= 0
                        ? Facilities.FirstOrDefault(x => x.ID == PlanUpgradeFacilityId)
                        : null;
                    int planDeltaMaint = existingPlanTarget != null
                        ? Math.Max(0, PlanFacilityKind.MaintenanceCost - existingPlanTarget.MaintenanceCost)
                        : PlanFacilityKind.MaintenanceCost;

                    // 清理不合时宜的旧规划（特别是读档遗留的大型设施规划，绝不允许其跨月锁钱或拖垮势力）
                    if (PlanFacilityKind.IsMajorFacility)
                    {
                        int planFundCost = GetFacilityFundCost(PlanFacilityKind);
                        int planPointCost = GetFacilityPointCost(PlanFacilityKind);
                        int planReserve = GetAIFacilityFundReserve(PlanFacilityKind);
                        int factionTechPoint = BelongedFaction.TechniquePoint + BelongedFaction.TechniquePointForFacility;
                        if (!CanAIBuildMajorFacility(PlanFacilityKind, planFundCost, Math.Max(0, EnoughFund))
                            || Fund - planFundCost < planReserve
                            || factionTechPoint < planPointCost)
                        {
                            ClearPlanFacility();
                        }
                    }
                    else if (!PlanFacilityKind.IsEconomic && !isBasicOffice
                        && (IsFrontlineUnderGarrisoned() || !CanAffordNonEconomicFacilityMaintenance(planDeltaMaint)))
                    {
                        ClearPlanFacility();
                    }
                }

                if (PlanFacilityKind != null && BelongedFaction != null)
                {
                    var fundCost = GetFacilityFundCost(PlanFacilityKind);
                    var pointCost = GetFacilityPointCost(PlanFacilityKind);
                    var planDays = Math.Max(1, GetFacilityDays(PlanFacilityKind));
                    var factionTechiquePoint = BelongedFaction.TechniquePoint + BelongedFaction.TechniquePointForFacility;
                    int fundReserve = GetAIFacilityFundReserve(PlanFacilityKind);

                    if (PlanUpgradeFacilityId >= 0)
                    {
                        var planTarget = Facilities.FirstOrDefault(x => x.ID == PlanUpgradeFacilityId);
                        int extraSpace = planTarget != null ? GetUpgradeExtraSpace(planTarget, PlanFacilityKind) : int.MaxValue;
                        if (planTarget != null
                            && planTarget.NextLevel == PlanFacilityKind
                            && Technology >= PlanFacilityKind.TechnologyNeeded
                            && extraSpace <= FacilityPositionLeft
                            && Condition.CheckConditionList(PlanFacilityKind.Conditions, this))
                        {
                            if (Fund - fundCost >= fundReserve && factionTechiquePoint >= pointCost)
                            {
                                BelongedFaction.DepositTechniquePointForFacility(pointCost);
                                BeginToUpgradeFacility(planTarget, PlanFacilityKind);
                                ClearPlanFacility();
                            }
                            else if (GameObject.GetChance(33) && factionTechiquePoint < pointCost)
                            {
                                BelongedFaction.SaveTechniquePointForFacility(pointCost / planDays);
                            }
                        }
                        else
                        {
                            ClearPlanFacility();
                        }
                    }
                    else
                    {
                        var spaceNeeded = GetFacilityPositionDelta(PlanFacilityKind);
                        if (Technology >= PlanFacilityKind.TechnologyNeeded && spaceNeeded <= FacilityPositionLeft && Condition.CheckConditionList(PlanFacilityKind.Conditions, this))
                        {
                            if (Fund - fundCost >= fundReserve && factionTechiquePoint >= pointCost)
                            {
                                BelongedFaction.DepositTechniquePointForFacility(pointCost);
                                BeginToBuildAFacility(PlanFacilityKind);
                                ClearPlanFacility();
                            }
                            else if (GameObject.GetChance(33) && factionTechiquePoint < pointCost)
                            {
                                BelongedFaction.SaveTechniquePointForFacility(pointCost / planDays);
                            }
                        }
                        else
                        {
                            ClearPlanFacility();
                        }
                    }
                }
                else
                {
                    int snapExpectedNetFund = ExpectedNetFund;
                    bool snapIsFoodIncomeEnough = IsFoodIncomeEnough;
                    EvaluateAIFacilityBuildStages(snapExpectedNetFund >= 0, snapIsFoodIncomeEnough, out bool hasEconBase, out bool hasMilBase);

                    if (AIExtension(hasEconBase, hasMilBase)) return;

                    // 拆除无用设施
                    if (BelongedSection != null && BelongedSection.AIDetail != null && BelongedSection.AIDetail.AllowFacilityRemoval)
                    {
                        Facility facilityToRemove = null;
                        foreach (var facility in Facilities)
                        {
                            float value = facility.AiValue(this);
                            foreach (var weight in facility.AIBuildConditionWeight)
                            {
                                if (weight.Key.CheckCondition(this))
                                {
                                    value *= weight.Value;
                                }
                            }

                            // TODO：后宫相关设施都设置为不可拆除还需判断rongna==0？
                            if (value < 0 && CanRemoveFacility(facility) && facility.rongna == 0)
                            {
                                facilityToRemove = facility;
                                break;
                            }
                        }

                        if (facilityToRemove != null)
                        {
                            DemolishFacility(facilityToRemove);
                        }
                    }

                    // 如果资金不足以维持，或已陷入财政赤字且非经济设施维护费超标，则拆除低价值非经济设施止血
                    if (BelongedSection?.AIDetail?.AllowFacilityRemoval == true)
                    {
                        var facilityCost = FacilityMaintenanceCost * 30 + 100;
                        int baseFundIncome = _architectureKind.HasCommerce ? ExpectedFundWithoutAIBonus : 0;
                        int maxNonEconMaint = Math.Max(360, (int)(baseFundIncome * 0.35));
                        bool overAbsoluteIncome = facilityCost > ExpectedFund;
                        bool deficitWithBloatedMaint = _architectureKind.HasCommerce
                            && ExpectedNetFund < 0
                            && !IsFundAbundant
                            && FacilityMaintenanceCost * 30 > maxNonEconMaint;

                        bool hasDisabled = HasDisabledFacilities;
                        if (overAbsoluteIncome || deficitWithBloatedMaint || hasDisabled)
                        {
                            var facilityToRemove = new List<Facility>();
                            // 优先拆除已因缺费停用的低价值非经济设施，避免无谓拖垮财政
                            var sortedByAiValue = Facilities
                                .OrderBy(x => IsFacilityEffectivelyEnabled(x) ? 1 : 0)
                                .ThenBy(x => x.AiValue(this))
                                .ToList();
                            int currentMaint = FacilityMaintenanceCost * 30;
                            int currentNetFund = ExpectedNetFund;

                            foreach (var facility in sortedByAiValue)
                            {
                                if (CanRemoveFacility(facility)
                                    && !(facility.KindLevel?.IsEconomic ?? facility.IsProfitable)
                                    && facility.MaintenanceCost > 0
                                    && facility.rongna == 0)
                                {
                                    bool wasDisabled = !IsFacilityEffectivelyEnabled(facility);
                                    facilityToRemove.Add(facility);
                                    int saved = facility.MaintenanceCost * 30;
                                    facilityCost -= saved;
                                    currentMaint -= saved;
                                    currentNetFund += saved;

                                    bool absoluteOk = facilityCost <= ExpectedFund;
                                    bool deficitOk = !deficitWithBloatedMaint || currentNetFund >= 0 || currentMaint <= maxNonEconMaint;
                                    bool disabledOk = !hasDisabled || (currentNetFund >= 0 && !wasDisabled);
                                    if (absoluteOk && deficitOk && disabledOk) break;
                                }
                            }

                            DemolishFacility(facilityToRemove);
                        }
                    }

                    // 选择新建设施或升级已有设施
                    double maxValue = double.MinValue;
                    FacilityKindLevel toBuild = null;
                    Facility toUpgrade = null;
                    var toDestroy = new List<Facility>();
                    var realToDestroy = new List<Facility>();

                    var commonData = Session.Current.Scenario.GameCommonData;

                    // 快照评估期间不会变化的本城财政与设施状态，避免每个候选重复计算维护费、通商 BFS、视野敌军等
                    int snapMaintCost = FacilityMaintenanceCost;
                    int snapExpectedFund = ExpectedFund;
                    int snapExpectedFundNoAI = ExpectedFundWithoutAIBonus;
                    snapExpectedNetFund = ExpectedNetFund;
                    int snapBaseFundReserve = Math.Max(0, EnoughFund);
                    int snapFactionTechPoint = BelongedFaction != null
                        ? BelongedFaction.TechniquePoint + BelongedFaction.TechniquePointForFacility
                        : 0;
                    bool snapIsFundAbundant = IsFundAbundant;
                    bool snapIsFundIncomeEnough = IsFundIncomeEnough;
                    snapIsFoodIncomeEnough = IsFoodIncomeEnough;
                    bool snapFrontlineUnderGarrisoned = IsFrontlineUnderGarrisoned();
                    bool snapFrontOrHostile = FrontLine || HostileLine;
                    bool snapIsActiveFront = IsActiveFrontLine || HasHostileTroopsInView();
                    bool snapIsSafeRear = !snapIsActiveFront && !PotentialFrontLine;
                    bool snapIsRecruitHub = IsBigRecruitmentHub;
                    bool snapIsLv2Dev = IsCandidateForLv2Development();
                    bool snapIsCoreOrKeyCity = snapIsActiveFront || IsRegionCore || IsStrategicCenter || IsStateAdmin || this == BelongedFaction?.Capital;
                    bool snapHasCashSurplus = snapIsFundAbundant || (Fund - snapBaseFundReserve >= 18000 && snapExpectedNetFund > 1500);
                    int snapPositionLeft = FacilityPositionLeft;
                    int snapMaxFacilityPosition = -1;
                    List<(Facility Facility, float Value, bool IsEconomic, int KindCount)> snapRemovable = null;
                    EvaluateAIFacilityBuildStages(snapExpectedNetFund >= 0, snapIsFoodIncomeEnough, out hasEconBase, out hasMilBase);

                    var facCfg = FactionScaleHelper.FacilityAI;

                    // 按城池定位（前线要塞 / 大城募兵枢纽 / 后方发育城）区分设施权重（全部走配置表驱动）
                    float GetRoleMultiplierSnapshot(FacilityKindLevel level)
                    {
                        if (level == null) return 1f;
                        bool isCoreEcon = level.IsCoreEconBundle;
                        bool isDurabilityRepair = level.IsDurabilityRepairFacility;
                        bool isCityWall = level.IsCityWallFacility && !level.IsMajorFacility;
                        bool hasEconOrGrowth = level.IsEconomic || isCoreEcon || level.HasAnyInfluenceKind(facCfg.EconOrGrowthInfluenceIds);
                        bool hasRecruitOrTrain = level.HasAnyInfluenceKind(facCfg.RecruitOrTrainInfluenceIds);
                        bool hasFrontlineCombatBuff = level.HasAnyInfluenceKind(facCfg.FrontlineCombatBuffInfluenceIds);
                        bool hasFrontlineDefense = level.HasAnyInfluenceKind(facCfg.FrontlineDefenseInfluenceIds);

                        float mult = 1f;
                        if (isCoreEcon)
                        {
                            mult *= facCfg.CoreEconBundleBoost;
                        }

                        if (snapIsActiveFront)
                        {
                            if (hasFrontlineCombatBuff) mult *= facCfg.ActiveFrontCombatBuffMult;
                            else if (hasFrontlineDefense) mult *= facCfg.ActiveFrontDefenseMult;
                            else if (hasRecruitOrTrain) mult *= facCfg.ActiveFrontRecruitMult;
                        }
                        else if (snapIsRecruitHub)
                        {
                            if (hasRecruitOrTrain) mult *= facCfg.RecruitHubRecruitMult;
                            if (hasEconOrGrowth) mult *= facCfg.RecruitHubEconMult;
                            if (snapIsSafeRear && (hasFrontlineDefense || hasFrontlineCombatBuff) && !hasEconOrGrowth && !hasRecruitOrTrain && !isDurabilityRepair && !isCityWall)
                            {
                                mult *= facCfg.SafeRearDefensePenaltyMult;
                            }
                        }
                        else if (snapIsSafeRear)
                        {
                            if (hasEconOrGrowth) mult *= snapIsLv2Dev ? facCfg.SafeRearLv2DevEconMult : facCfg.SafeRearEconMult;
                            else if (hasRecruitOrTrain) mult *= facCfg.SafeRearRecruitMult;
                            if ((hasFrontlineDefense || hasFrontlineCombatBuff) && !hasEconOrGrowth && !hasRecruitOrTrain && !isDurabilityRepair && !isCityWall)
                            {
                                mult *= facCfg.SafeRearDefensePenaltyMult;
                            }
                        }
                        else
                        {
                            if (hasEconOrGrowth) mult *= snapIsLv2Dev ? facCfg.DefaultLv2DevEconMult : facCfg.DefaultEconMult;
                            if (hasRecruitOrTrain || hasFrontlineCombatBuff) mult *= facCfg.DefaultMilitaryMult;
                        }

                        // 资金盈余时，优先补建修复耐久/兴建提速类（如郡司空）及核心城池/前线零维护城墙（如土城）
                        if (hasEconBase && snapHasCashSurplus)
                        {
                            if (isDurabilityRepair)
                            {
                                mult *= facCfg.SurplusDurabilityRepairBoost;
                            }
                            if (isCityWall && snapIsCoreOrKeyCity)
                            {
                                mult *= facCfg.CoreCityWallSurplusBoost;
                            }
                        }
                        else if (!snapHasCashSurplus && isCityWall && !snapIsActiveFront)
                        {
                            mult *= 0.65f;
                        }

                        // 后方城池压制高维护费、非经济、非募兵、非城防/耐久的杂项设施（如酒馆/郡狱/鼓楼）
                        if (snapIsSafeRear && !isCoreEcon && !hasRecruitOrTrain && !isDurabilityRepair && !isCityWall && level.MaintenanceCost > 0)
                        {
                            mult *= facCfg.RearLowValueFacilityPenalty;
                        }

                        // 叠加城池特质专精导向与配置表按 KindId 自定义权重倍率
                        if (HasAgriSpecialty && (level.IsFoodProducing || level.HasAnyInfluenceKind(facCfg.EconomySupportInfluenceIds))) mult *= facCfg.AgriSpecialtyMult;
                        if (HasCommerceSpecialty && level.IsProfitable) mult *= facCfg.CommerceSpecialtyMult;
                        if (HasMilitarySpecialty && (hasRecruitOrTrain || hasFrontlineCombatBuff)) mult *= facCfg.MilitarySpecialtyMult;
                        mult *= level.ConfiguredWeightMultiplier;

                        if (mult < facCfg.RoleMultiplierMin) mult = facCfg.RoleMultiplierMin;
                        else if (mult > facCfg.RoleMultiplierMax) mult = facCfg.RoleMultiplierMax;
                        return mult;
                    }

                    bool CanAffordNonEconSnapshot(int deltaMaintenance)
                    {
                        if (deltaMaintenance <= 0) return true;
                        int nextMaint = (deltaMaintenance + snapMaintCost) * 30;
                        if (_architectureKind.HasCommerce)
                        {
                            int maxNonEconMaint = Math.Max(360, (int)(snapExpectedFundNoAI * 0.35));
                            int minNetFundAfter = Math.Max(500, (int)(snapExpectedFundNoAI * 0.20));
                            return nextMaint <= maxNonEconMaint
                                && snapExpectedNetFund - deltaMaintenance * 30 >= minNetFundAfter;
                        }
                        return nextMaint <= 360 && snapIsFundAbundant;
                    }

                    int GetReserveSnapshot(FacilityKindLevel candidateLevel)
                    {
                        if (candidateLevel != null && candidateLevel.IsBasicOffice)
                        {
                            return Math.Min(snapBaseFundReserve, 1500);
                        }
                        int reserve = snapBaseFundReserve;
                        bool isEconomic = candidateLevel != null && candidateLevel.IsEconomic;
                        if (!isEconomic)
                        {
                            if (snapFrontlineUnderGarrisoned) reserve += 10000;
                            else if (snapFrontOrHostile) reserve += 3500;
                        }
                        if (BelongedFaction != null
                            && BelongedFaction.PlanExpandArchitecture == this
                            && CanExpandExceptFund())
                        {
                            reserve += ExpandFund();
                        }
                        return reserve;
                    }

                    void EvaluateCandidate(FacilityKindLevel candidateLevel, Facility upgradeTarget)
                    {
                        var buildStage = candidateLevel.AIBuildStage;
                        bool isBasicOffice = candidateLevel.IsBasicOffice;
                        bool isEconomic = candidateLevel.IsEconomic || candidateLevel.IsCoreEconBundle;

                        // 三阶段建设顺序：1. 先出钱粮 -> 2. 后出兵/城防 -> 3. 再搞进阶功能与大型设施
                        if (buildStage == FacilityBuildStage.Major)
                        {
                            if (!hasEconBase || !hasMilBase) return;
                        }
                        else if (!hasEconBase)
                        {
                            bool emergencyAllowed = (snapIsActiveFront || RecentlyAttacked > 0 || snapFrontlineUnderGarrisoned)
                                && candidateLevel.IsEmergencyDefenseOrBarracks;
                            if (buildStage != FacilityBuildStage.Root
                                && buildStage != FacilityBuildStage.Economy
                                && !emergencyAllowed)
                            {
                                return;
                            }
                        }
                        else if (!hasMilBase)
                        {
                            if (buildStage != FacilityBuildStage.Root
                                && buildStage != FacilityBuildStage.Economy
                                && buildStage != FacilityBuildStage.MilitaryDefense)
                            {
                                return;
                            }
                        }

                        int deltaMaintenance = upgradeTarget != null
                            ? Math.Max(0, candidateLevel.MaintenanceCost - upgradeTarget.MaintenanceCost)
                            : candidateLevel.MaintenanceCost;

                        if (!isEconomic)
                        {
                            if (!CanAffordNonEconSnapshot(deltaMaintenance)) return;
                        }
                        else if (!candidateLevel.IsProfitable && (deltaMaintenance + snapMaintCost) * 30 > snapExpectedFund)
                        {
                            return;
                        }

                        if (snapFrontlineUnderGarrisoned && !isEconomic && !isBasicOffice)
                        {
                            if (!snapIsFundIncomeEnough || !snapIsFoodIncomeEnough) return;
                        }

                        if (snapExpectedFund == 0) return;

                        int fundCost = GetFacilityFundCost(candidateLevel);
                        int fundReserve = GetReserveSnapshot(candidateLevel);
                        int cashDeficit = Math.Max(0, fundCost - (Fund - fundReserve));
                        int estWaitMonths = 0;

                        if (candidateLevel.IsMajorFacility)
                        {
                            // 大型/奇观设施严禁跨月规划攒钱，必须现款与全势力统筹门禁同步满足
                            if (cashDeficit > 0) return;
                            if (snapFactionTechPoint < GetFacilityPointCost(candidateLevel)) return;
                            if (!CanAIBuildMajorFacility(candidateLevel, fundCost, snapBaseFundReserve)) return;
                        }
                        else if (cashDeficit > 0)
                        {
                            // 非大型设施（如二级市集/良田/军营/城墙）允许短期跨月规划攒钱，避免中等造价升级永远卡死
                            if (!isEconomic && !isBasicOffice && snapFrontlineUnderGarrisoned) return;
                            if (snapExpectedNetFund <= 0) return;

                            int maxWaitMonths = buildStage <= FacilityBuildStage.MilitaryDefense
                                ? facCfg.MaxPlanWaitMonthsEconMil
                                : facCfg.MaxPlanWaitMonthsAdvanced;
                            int monthlySave = Math.Max(snapExpectedNetFund, snapExpectedFund / 2);
                            if (monthlySave <= 0) return;
                            estWaitMonths = (cashDeficit + monthlySave - 1) / monthlySave;
                            if (estWaitMonths > maxWaitMonths) return;
                        }

                        float value = candidateLevel.AiValue(this, forExisting: upgradeTarget != null);
                        foreach (var (condition, weight) in candidateLevel.AIBuildConditionWeight)
                        {
                            if (condition.CheckCondition(this))
                            {
                                value *= weight;
                            }
                        }
                        value *= GetRoleMultiplierSnapshot(candidateLevel);

                        // 经济成型后、核心军事设施尚未补齐前，提高核心军营/兵种营/城防权重，快速完成“后出兵”阶段
                        if (hasEconBase && !hasMilBase && candidateLevel.IsCoreMilitaryAnchor)
                        {
                            value *= facCfg.CoreMilitaryAnchorStage2Boost;
                        }

                        int neededSpace = upgradeTarget != null
                            ? GetUpgradeExtraSpace(upgradeTarget, candidateLevel)
                            : candidateLevel.PositionOccupied;

                        if (upgradeTarget != null)
                        {
                            float existingVal = upgradeTarget.AiValue(this);
                            foreach (var (condition, weight) in upgradeTarget.AIBuildConditionWeight)
                            {
                                if (condition.CheckCondition(this))
                                {
                                    existingVal *= weight;
                                }
                            }
                            if (upgradeTarget.KindLevel != null)
                            {
                                existingVal *= GetRoleMultiplierSnapshot(upgradeTarget.KindLevel);
                            }
                            if (value <= existingVal) return;
                            float gain = value - Math.Max(0f, existingVal) * 0.55f;
                            value = neededSpace == 0 ? gain * 1.15f : gain;

                            // 鼓励 AI 像玩家一样优先把草市→市集(Lv2)、农田→良田(Lv2)、渔港→商港升级起来做强造血引擎
                            if (isEconomic && !candidateLevel.IsMajorFacility)
                            {
                                value *= facCfg.EconomicUpgradePriorityBoost;
                            }
                        }

                        if (estWaitMonths > 0)
                        {
                            value /= (1.0f + 0.12f * estWaitMonths);
                        }

                        if (snapFrontlineUnderGarrisoned && !isEconomic && !isBasicOffice)
                        {
                            value *= 0.35f;
                        }

                        if (value <= 0) return;

                        int fundMonthToWait = estWaitMonths;
                        if (!(value > maxValue && GameObject.GetChance(Math.Clamp((int)(100 - fundMonthToWait * Session.Parameters.AIFacilityFundMonthWaitParam), 15, 100))))
                        {
                            return;
                        }

                        if (snapPositionLeft < neededSpace)
                        {
                            if (snapMaxFacilityPosition < 0)
                            {
                                snapMaxFacilityPosition = GetMaxPositionOccupied();
                            }

                            if (BelongedSection != null && BelongedSection.AIDetail != null && BelongedSection.AIDetail.AllowFacilityRemoval && snapPositionLeft < snapMaxFacilityPosition)
                            {
                                if (snapRemovable == null)
                                {
                                    snapRemovable = new List<(Facility, float, bool, int)>();
                                    foreach (var f in Facilities)
                                    {
                                        if (!CanRemoveFacility(f) || (f.rongna != 0 && f.Influences.Count == 0)) continue;
                                        float existingVal = f.AiValue(this);
                                        foreach (var (cond, w) in f.AIBuildConditionWeight)
                                        {
                                            if (cond.CheckCondition(this))
                                            {
                                                existingVal *= w;
                                            }
                                        }
                                        if (f.KindLevel != null)
                                        {
                                            existingVal *= GetRoleMultiplierSnapshot(f.KindLevel);
                                        }
                                        bool fEcon = f.KindLevel?.IsEconomic ?? f.IsProfitable;
                                        int kindCnt = fEcon ? GetFacilityKindCount(f.KindID, includeBuilding: false) : 0;
                                        snapRemovable.Add((f, existingVal, fEcon, kindCnt));
                                    }
                                    snapRemovable.Sort((a, b) => a.Value.CompareTo(b.Value));
                                }

                                int fpl = snapPositionLeft;
                                toDestroy.Clear();

                                for (int i = 0; i < snapRemovable.Count; i++)
                                {
                                    var entry = snapRemovable[i];
                                    if (entry.Facility == upgradeTarget) continue;
                                    if (!isEconomic && entry.IsEconomic && entry.KindCount <= 1) continue;

                                    if (value > entry.Value * Session.Parameters.AIFacilityDestroyValueRate)
                                    {
                                        toDestroy.Add(entry.Facility);
                                        fpl += entry.Facility.PositionOccupied;
                                        if (fpl >= neededSpace)
                                        {
                                            break;
                                        }
                                    }
                                }

                                if (fpl >= neededSpace)
                                {
                                    maxValue = value;
                                    toBuild = candidateLevel;
                                    toUpgrade = upgradeTarget;
                                    realToDestroy = new List<Facility>(toDestroy);
                                }
                            }
                        }
                        else
                        {
                            maxValue = value;
                            toBuild = candidateLevel;
                            toUpgrade = upgradeTarget;
                            realToDestroy.Clear();
                        }
                    }

                    foreach (var item in commonData.GroupedFacilityKindLevels)
                    {
                        var facilityLevel = item.Value.FirstOrDefault();

                        if (facilityLevel == null) continue;

                        if (facilityLevel.IsExtension || !facilityLevel.CanBuild(this, isUpgrade: false) || (facilityLevel.ConcubineCapacity > 0 && facilityLevel.Influences.Count == 0)) continue;

                        EvaluateCandidate(facilityLevel, null);
                    }

                    // 同步评估已有设施的升级候选
                    foreach (var facility in Facilities)
                    {
                        var nextLevel = facility.NextLevel;
                        if (nextLevel == null) continue;

                        if (nextLevel.IsExtension || !nextLevel.CanUpgrade(this, facility) || (nextLevel.ConcubineCapacity > 0 && nextLevel.Influences.Count == 0)) continue;

                        EvaluateCandidate(nextLevel, facility);
                    }

                    if (toBuild != null)
                    {
                        var toBuildFundCost = GetFacilityFundCost(toBuild);
                        var toBuildPointCost = GetFacilityPointCost(toBuild);
                        int toBuildFundReserve = GetAIFacilityFundReserve(toBuild);
                        int neededSpace = toUpgrade != null
                            ? GetUpgradeExtraSpace(toUpgrade, toBuild)
                            : toBuild.PositionOccupied;
                        bool canStartNow = BelongedFaction != null
                            && Fund - toBuildFundCost >= toBuildFundReserve
                            && BelongedFaction.TechniquePoint + BelongedFaction.TechniquePointForFacility >= toBuildPointCost;

                        if (canStartNow)
                        {
                            // 确认现款与技巧都已足够真正动工，再拆除旧设施腾空间
                            DemolishFacility(realToDestroy);
                            if (neededSpace <= FacilityPositionLeft)
                            {
                                BelongedFaction.DepositTechniquePointForFacility(toBuildPointCost);
                                if (toUpgrade != null)
                                {
                                    BeginToUpgradeFacility(toUpgrade, toBuild);
                                }
                                else
                                {
                                    BeginToBuildAFacility(toBuild);
                                }
                            }
                        }
                        else if (!toBuild.IsMajorFacility && realToDestroy.Count == 0 && neededSpace <= FacilityPositionLeft)
                        {
                            PlanFacilityKind = toBuild;
                            PlanUpgradeFacilityId = toUpgrade?.ID ?? -1;
                            var planDays = Math.Max(1, GetFacilityDays(PlanFacilityKind));
                            if (BelongedFaction != null && GameObject.GetChance(33) && BelongedFaction.TechniquePoint + BelongedFaction.TechniquePointForFacility < toBuildPointCost)
                            {
                                BelongedFaction.SaveTechniquePointForFacility(toBuildPointCost / planDays);
                            }
                        }
                    }
                    /*List<FacilityKind> list3 = new List<FacilityKind>();
                    int facilityPositionLeft = this.FacilityPositionLeft;
                    int iD = 10;
                    int num3 = 0;
                    foreach (FacilityKind kind in Session.Current.Scenario.GameCommonData.AllFacilityKinds.FacilityKinds.Values)
                    {
                        if (((kind.ID > iD) && ((kind.ID / 10) == 1)) && (kind.TechnologyNeeded < this.Technology))
                        {
                            iD = kind.ID;
                        }
                        if (((kind.ID > num3) && ((kind.ID / 10) == 0)) && (kind.TechnologyNeeded < this.Technology))
                        {
                            num3 = kind.ID;
                        }
                    }
                    foreach (FacilityKind kind in Session.Current.Scenario.GameCommonData.AllFacilityKinds.FacilityKinds.Values)
                    {
                        if (((kind.rongna > 0) || (((kind.ID / 10) == 0) && (kind.ID != num3))) || (((kind.ID / 10) == 1) && (kind.ID != iD)))
                        {
                            continue;
                        }
                        if ((((!kind.PopulationRelated || _architectureKind.HasPopulation) && ((this.Technology >= kind.TechnologyNeeded) && (facilityPositionLeft >= kind.PositionOccupied)))
                            && ((!kind.UniqueInArchitecture || !this.ArchitectureHasFacilityKind(kind.ID)) && (!kind.UniqueInFaction || !this.FactionHasFacilityKind(kind.ID))))
                            && ((kind.FrontLine && ((this.HostileLine || (this.FrontLine && GameObject.Chance(50))) || (!this.FrontLine && GameObject.Chance(10)))) || (!kind.FrontLine && ((!this.FrontLine || (!this.HostileLine && GameObject.Chance(50))) || (this.HostileLine && GameObject.Chance(5))))))
                        {
                            list.Add(kind);
                            if ((this.Fund >= kind.FundCost) && ((this.BelongedFaction.TechniquePoint + this.BelongedFaction.TechniquePointForFacility) >= kind.PointCost))
                            {
                                list2.Add(kind);
                            }
                        }
                    }
                    if (facilityPositionLeft <= 0)
                    {
                        foreach (Facility facility in this.Facilities)
                        {
                            if ((((this.Technology > facility.TechnologyNeeded) && this.FacilityIsPossibleOverTechnology(facility.TechnologyNeeded))
                                && ((this.Fund > (facility.FundCost * 10)) && (this.BelongedFaction.TechniquePoint > (facility.PointCost * 10))))
                                && (GameObject.Random(facility.Days * facility.PositionOccupied) < 20)
                                && !facility.Kind.bukechaichu)
                            {
                                if (list.IndexOf(facility.Kind) >= 0)
                                {
                                    continue;
                                }
                                list3.Add(facility.Kind);
                                
                                DemolishFacility(facility);
                            }
                        }
                        if (list3.Count == 0)
                        {
                            return;
                        }
                        facilityPositionLeft = this.FacilityPositionLeft;
                    }
                    if (list2.Count > 0)
                    {
                        FacilityKind facilityKind = list2[GameObject.Random(list2.Count)];
                        this.BelongedFaction.DepositTechniquePointForFacility(facilityKind.PointCost);
                        this.BeginToBuildAFacility(facilityKind);
                    }
                    else if (list.Count > 0)
                    {
                        this.PlanFacilityKind = list[GameObject.Random(list.Count)];
                        if (GameObject.Chance(0x21) && ((this.BelongedFaction.TechniquePoint + this.BelongedFaction.TechniquePointForFacility) < this.PlanFacilityKind.PointCost))
                        {
                            this.BelongedFaction.SaveTechniquePointForFacility(this.PlanFacilityKind.PointCost / this.PlanFacilityKind.Days);
                        }
                    }*/
                }
            }
        }

        /// <summary>
        /// 获取设施最大占用位置
        /// </summary>
        /// <returns></returns>
        private int GetMaxPositionOccupied()
        {
            var maxPositionOccupied = 0;

            foreach (var facilityLevel in Session.Current.Scenario.GameCommonData.AllFacilityKindLevels.Values)
            {
                if (facilityLevel == null) continue;

                maxPositionOccupied = Math.Max(maxPositionOccupied, facilityLevel.PositionOccupied);
            }

            return maxPositionOccupied;
        }

        public bool HasUntrainedMilitary
        {
            get
            {
                foreach (var m in Militaries)
                {
                    if (m != null && !m.IsTransport && m.Quantity > 0 && (m.Morale < 80 || m.Combativity < 80))
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        public bool IsBigRecruitmentHub => _architectureKind.HasPopulation
            && (Population >= 120000 || MilitaryPopulation >= 25000 || JianzhuGuimo >= 5);

        public bool IsMegaRecruitmentHub => _architectureKind.HasPopulation
            && (Population >= 250000 || MilitaryPopulation >= 50000 || JianzhuGuimo >= 5);

        public bool HasBorderWithPlayerHostile()
        {
            if (BelongedFaction == null) return false;
            foreach (var arch in GetAILinks())
            {
                if (arch.BelongedFaction != null
                    && Session.Current.Scenario.IsPlayer(arch.BelongedFaction)
                    && IsArchitectureHostileWithoutTruce(arch))
                {
                    return true;
                }
            }
            return false;
        }

        public int GetShortestHostileTruceDays()
        {
            if (BelongedFaction == null) return int.MaxValue;
            int shortest = int.MaxValue;
            foreach (var arch in GetAILinks())
            {
                if (arch.BelongedFaction == null || arch.BelongedFaction == BelongedFaction) continue;
                if (!IsArchitectureHostile(arch)) continue;

                if (IsArchitectureHostileWithoutTruce(arch))
                {
                    return 0;
                }

                int truce = Session.Current.Scenario.GetDiplomaticRelationTruce(BelongedFaction.ID, arch.BelongedFaction.ID);
                if (truce > 0 && truce < shortest)
                {
                    shortest = truce;
                }
            }
            return shortest;
        }

        public double GetInternalDevelopmentMinRatio()
        {
            double minRatio = 1.0;
            if (_architectureKind.HasAgriculture && AgricultureCeiling > 0)
                minRatio = Math.Min(minRatio, (double)Agriculture / AgricultureCeiling);
            if (_architectureKind.HasCommerce && CommerceCeiling > 0)
                minRatio = Math.Min(minRatio, (double)Commerce / CommerceCeiling);
            if (_architectureKind.HasTechnology && TechnologyCeiling > 0)
                minRatio = Math.Min(minRatio, (double)Technology / TechnologyCeiling);
            if (_architectureKind.HasDomination && DominationCeiling > 0)
                minRatio = Math.Min(minRatio, (double)Domination / DominationCeiling);
            if (_architectureKind.HasMorale && MoraleCeiling > 0)
                minRatio = Math.Min(minRatio, (double)Morale / MoraleCeiling);
            if (_architectureKind.HasEndurance && EnduranceCeiling > 0)
                minRatio = Math.Min(minRatio, (double)Endurance / EnduranceCeiling);
            return minRatio;
        }

        public bool HasCharacteristicInfluenceKind(int kindId)
        {
            if (Characteristics == null || Characteristics.Count == 0) return false;
            foreach (var inf in Characteristics.Values)
            {
                if (inf?.Kind != null && inf.Kind.ID == kindId) return true;
            }
            return false;
        }

        public bool HasAgriSpecialty => HasCharacteristicInfluenceKind(1000)
            || HasCharacteristicInfluenceKind(3010)
            || HasCharacteristicInfluenceKind(3030)
            || HasCharacteristicInfluenceKind(3200)
            || HasCharacteristicInfluenceKind(3400);

        public bool HasCommerceSpecialty => HasCharacteristicInfluenceKind(1001)
            || HasCharacteristicInfluenceKind(3000)
            || HasCharacteristicInfluenceKind(3020)
            || HasCharacteristicInfluenceKind(3210);

        public bool HasMilitarySpecialty => HasCharacteristicInfluenceKind(1100)
            || HasCharacteristicInfluenceKind(1120)
            || HasCharacteristicInfluenceKind(1200)
            || HasCharacteristicInfluenceKind(1300)
            || HasCharacteristicInfluenceKind(3100);

        public bool HasTechSpecialty => HasCharacteristicInfluenceKind(1002)
            || HasCharacteristicInfluenceKind(3220);

        public bool HasFortressSpecialty => HasCharacteristicInfluenceKind(1003)
            || HasCharacteristicInfluenceKind(3250)
            || HasCharacteristicInfluenceKind(6470);

        public bool IsMetropolisOrCore => _architectureKind.Expandable >= 8
            || JianzhuGuimo >= 9
            || IsStrategicCenter
            || (LocationState != null && LocationState.StateAdmin == this)
            || (LocationState?.LinkedRegion != null && LocationState.LinkedRegion.RegionCore == this);

        public bool HasAnyEconomicOrMilitarySpecialty => IsMetropolisOrCore
            || HasAgriSpecialty
            || HasCommerceSpecialty
            || HasMilitarySpecialty
            || HasTechSpecialty;

        /// <summary>
        /// 边远贫瘠地域城池（按 ArchitectureKinds 配置的基础农商总值 <= 500 自动识别，不硬编码城池种类 ID）
        /// </summary>
        public bool IsFrontierBarrenRegion => _architectureKind.HasPopulation
            && _architectureKind.HasAgriculture
            && _architectureKind.HasCommerce
            && (_architectureKind.AgricultureBase + _architectureKind.CommerceBase <= 500)
            && !HasAgriSpecialty && !HasCommerceSpecialty && !IsMetropolisOrCore;

        public List<string> GetCitySpecializationTags()
        {
            var tags = new List<string>();
            if (IsMetropolisOrCore) tags.Add("名城大都");
            if (HasAgriSpecialty) tags.Add("粮仓重镇");
            if (HasCommerceSpecialty) tags.Add("商贸重镇");
            if (HasMilitarySpecialty) tags.Add("军工重镇");
            if (HasTechSpecialty) tags.Add("学术重镇");
            if (tags.Count == 0 && HasFortressSpecialty) tags.Add("边防要塞");
            if (tags.Count == 0 && _architectureKind.HasPopulation) tags.Add(IsFrontierBarrenRegion ? "边陲县城" : "普通县城");
            return tags;
        }

        private double GetCeilingGuimoUnits(bool hasMatchingSpecialty)
        {
            int guimo = this.JianzhuGuimo;
            if (guimo <= 1) return 0.0;
            if (guimo <= 3) return hasMatchingSpecialty ? 1.6 : 1.0;
            if (guimo <= 5) return hasMatchingSpecialty ? 3.2 : 1.8;
            return hasMatchingSpecialty ? Math.Min(10.0, guimo - 1) : Math.Min(6.5, (guimo - 1) * 0.65);
        }

        public bool IsCandidateForLv2Development()
        {
            if (BelongedFaction == null || BelongedFaction.IsAlien) return false;
            if (Session.Current.Scenario.ScenarioMap.UseSimpleArchImages) return false;
            if (this.JianzhuGuimo != 1 || _architectureKind.Expandable < this.JianzhuGuimo) return false;
            int minPop = this.HasAnyEconomicOrMilitarySpecialty ? 50000 : 120000;
            if (this.Population < minPop || this.HasHostileTroopsInView() || this.RecentlyAttacked > 0) return false;

            var expandPoints = this.ExpandPoint();
            if (expandPoints == null || expandPoints.Count == 0) return false;
            foreach (Point point in expandPoints)
            {
                if (Session.Current.Scenario.PositionOutOfRange(point)) return false;
                var terrain = Session.Current.Scenario.GetTerrainDetailByPosition(point);
                if (terrain == null || !terrain.CanExtendInto) return false;
            }
            return true;
        }

        public bool CanExpandExceptFund()
        {
            if (Session.Current.Scenario.ScenarioMap.UseSimpleArchImages) return false;
            if (_architectureKind.Expandable < this.JianzhuGuimo) return false;
            if (this.ExpandFund() <= 0) return false;
            if (this.JianzhuGuimo == 1 && !this.HasAnyEconomicOrMilitarySpecialty && this.Population < 120000) return false;

            var expandPoints = this.ExpandPoint();
            if (expandPoints == null || expandPoints.Count == 0) return false;
            foreach (Point point in expandPoints)
            {
                if (Session.Current.Scenario.PositionOutOfRange(point)) return false;
                var terrainKindByPosition = Session.Current.Scenario.GetTerrainDetailByPosition(point);
                if (terrainKindByPosition == null || !terrainKindByPosition.CanExtendInto) return false;
            }
            if (this.HasHostileTroopsInView()) return false;

            var allConditions = Session.Current.Scenario.GameCommonData.AllConditions;
            var conditions = new List<Condition>();
            for (int i = 0; i < Session.Parameters.ExpandConditions.Count; i++)
            {
                if (allConditions.TryGetValue(Session.Parameters.ExpandConditions[i], out var condition))
                {
                    conditions.Add(condition);
                }
            }

            return Condition.CheckConditionList(conditions, this);
        }

        public int EnoughPeople
        {
            get
            {
                int effectiveFund = Math.Max(this.Fund + this.FundInPack, this.ExpectedFund);
                int fundSupport = Math.Max(1, (effectiveFund - this.ExpectedSalary) / Math.Max(1, Session.Parameters.InternalFundCost * 30));
                if (this.BelongedFaction != null && !Session.Current.Scenario.IsPlayer(this.BelongedFaction) && this.IsActiveFrontLine)
                {
                    fundSupport = Math.Max(fundSupport, Math.Max(4, this.EffectiveMilitaryCount * 2));
                }

                int develop = Math.Max((this.AgricultureCeiling - this.Agriculture) / 80,
                    Math.Max((this.CommerceCeiling - this.Commerce) / 80,
                    Math.Max((this.TechnologyCeiling - this.Technology) / 80,
                    Math.Max((this.EnduranceCeiling - this.Endurance) / 80,
                    Math.Max((this.MoraleCeiling - this.Morale) / 80,
                    (this.DominationCeiling - this.Domination) / 25)))));

                if (this.Population >= 50000 && _architectureKind.Expandable >= this.JianzhuGuimo && !this.IsVeryGood())
                {
                    develop = Math.Max(develop, 3);
                }

                int frontLine = (this.withoutTruceFrontline || this.noFactionFrontline || this.orientationFrontLine)
                    ? Math.Max(3, this.EffectiveMilitaryCount * 2)
                    : 0;

                int recruitHub = 0;
                if (_architectureKind.HasPopulation)
                {
                    if (this.IsMegaRecruitmentHub) recruitHub = 4;
                    else if (this.IsBigRecruitmentHub) recruitHub = 3;
                }

                int need = Math.Max(Math.Max(develop, frontLine), recruitHub);
                return Math.Max(0, Math.Min(this.MaxSupportableTroop, Math.Min(need, fundSupport)));
            }
        }

        public bool Abandoned
        {
            get
            {
                if (!HasHostileTroopsInView() && Endurance >= 30) return false;

                // 最后一座城无处可撤，弃城只会白白解散守军（WithdrawPerson 也不会撤人）
                if (BelongedFaction == null || BelongedFaction.ArchitectureCount <= 1) return false;

                // 城里没有武将时 TotalStoredForce 为 0，视野里出现一支敌军就会把整城兵马解散；城防还在就先守着
                if (!HasStoredForceCommander && MilitaryCount > 0 && Endurance >= 30) return false;

                if (Endurance >= 30)
                {
                    // 已派出守军在城外迎战，就先打着，不在背后把城里的兵解散
                    if (DefensiveLegion != null && DefensiveLegion.Troops.Count > 0) return false;

                    // 城防还在时，敌军要远强于守军（3 倍）才弃城；否则先出城迎击，城防快破了再按 1 倍判断
                    return TotalHostileForce > (TotalFriendlyForce + TotalStoredForce) * 3L;
                }

                return TotalHostileForce > (TotalFriendlyForce + TotalStoredForce);
            }
        }

        public int TroopReserveScale
        {
            get
            {
                Person leader = this.BelongedFaction.Leader;
                int reserve = (int)(((leader.Calmness - leader.Braveness) * Session.Parameters.AIBackendArmyReserveCalmBraveDifferenceMultiply +
                    (5 - (int)leader.Ambition) * Session.Parameters.AIBackendArmyReserveAmbitionMultiply)
                    * Session.Parameters.AIBackendArmyReserveMultiply + Session.Parameters.AIBackendArmyReserveAdd);

                return reserve;
            }
        }

        public bool HasEnoughTroopReserve => ArmyScale >= TroopReserveScale;

        public void WithdrawPerson()
        {
            if (BelongedFaction.ArchitectureCount <= 1) return;

            var list = MovablePersons;
            if (list.Count > 1)
            {
                list.Sort((a, b) => a.FightingForce.CompareTo(b.FightingForce));
            }
            Architecture capital = this.BelongedFaction.Capital;
            var otherArchitectureList = GetOtherArchitectureList();
            if (capital == this)
            {
                if (otherArchitectureList.Count > 1)
                {
                    otherArchitectureList.Sort((a, b) => a.ArmyScaleWeighing.CompareTo(b.ArmyScaleWeighing));
                    capital = otherArchitectureList[0];
                }
            }

            var otherArch = GetOtherArchitectureList();
            var dest = StaticMethods.GetRandomItem(otherArch);
            double minDist = double.MaxValue;
            foreach (var architecture in otherArchitectureList)
            {
                double distance = Session.Current.Scenario.GetDistance(Position, architecture.Position);
                if (distance < minDist && !architecture.Abandoned)
                {
                    minDist = distance;
                    dest = architecture;
                }
            }

            for (int i = 0; i < list.Count; ++i) 
            { 
                Person p = list[i] as Person;
                if (!p.HasFollowingArmy && !p.HasLeadingArmy)
                {
                    p.WaitForFeiZi = null;
                    p.MoveToArchitecture(dest);
                    foreach (Person q in p.AvailableVeryClosePersons)
                    {
                        if (q != null && q.LocationArchitecture != null && q.LocationArchitecture != dest && q.LocationTroop == null)
                        {
                            q.MoveToArchitecture(dest);
                        }
                    }
                }
            }
        }

        public bool HasEnoughPeople => PersonCount + MovingPersonCount >= EnoughPeople;

        public bool CallResource(Architecture src, int fund, int food)
        {
            if (fund == 0 && food == 0) return false;

            int actualTransferFood = food;
            int actualTransferFund = fund;

            src.DecreaseFood(food);
            src.DecreaseFund(fund);

            if (food > 100)
            {
                this.AddFoodPack((int) (food / Session.Current.Scenario.GetResourceConsumptionRate(src, this)), Session.Current.Scenario.GetTransferFundDays(src, this), src.ID);
            }
            if (fund > 100)
            {
                this.AddFundPack((int) (fund / Session.Current.Scenario.GetResourceConsumptionRate(src, this)), Session.Current.Scenario.GetTransferFundDays(src, this), src.ID);
            }

            return true;
        }

        public int CallMilitary(Architecture src, int scale)
        {
            return CallMilitary(src, scale, 0, false);
        }

        public int CallMilitary(Architecture src, int scale, int srcKeepScale, bool urgent)
        {
            return CallMilitary(src, scale, srcKeepScale, urgent, false);
        }

        public int CallMilitary(Architecture src, int scale, int srcKeepScale, bool urgent, bool urgentFrontlineReinforce)
        {
            if (src == null || src == this || scale <= 0 || src.MilitaryCount == 0 || src.IsSurrounded() || this.IsSurrounded())
            {
                return 0;
            }

            var candidates = new List<Military>();
            bool srcIsActiveFront = src.IsActiveFrontLine || src.HasHostileTroopsInView();
            bool srcIsSecondary = BelongedFaction != null && BelongedFaction.IsSecondaryFrontline(src);
            bool srcIsSafeRear = !srcIsActiveFront && !src.PotentialFrontLine && !src.FrontLine;
            var milCfg = FactionScaleHelper.MilitaryAI;
            var mayors = BelongedFaction?.GetMayors();

            foreach (var military in src.Militaries)
            {
                if (military == null || military.IsTransport) continue;
                if (military.Scales < military.MaxScale && IsTroopExceedsLimit) continue;
                if (!src.CanTransferMilitaryTo(military, this, urgent)) continue;

                // 非城下急救（!urgent）时，后方城池优先把编队补充到满编/近满编再往前线输送；
                // 但若目标城是直面主敌/玩家且严重缺兵的重压前线（urgentFrontlineReinforce），允许将门槛下调至 UrgentFrontlineMinTransferFillRate 先驰援（仍优先挑满编高的整编）
                if (!urgent && (!srcIsActiveFront || srcIsSecondary) && military.Kind != null && military.Kind.MaxScale > 0)
                {
                    float fillRate = (float)military.Quantity / military.Kind.MaxScale;
                    bool srcCanFillFurther = src._architectureKind.HasPopulation
                        && military.Quantity < military.Kind.MaxScale
                        && src.MilitaryPopulation >= military.Kind.MinScale
                        && src.Population > src.RecruitmentPopulationBoundary
                        && src.EffectiveMilitaryPersonCount > 0;

                    if (urgentFrontlineReinforce)
                    {
                        float minUrgentFill = Math.Min(milCfg.UrgentFrontlineMinTransferFillRate, milCfg.RearMinTransferFillRate);
                        if (srcCanFillFurther && fillRate < minUrgentFill) continue;
                        if (!srcCanFillFurther && fillRate < milCfg.MinNormalTransferFillRate && military.Scales < 15) continue;
                    }
                    else if (srcCanFillFurther)
                    {
                        float requiredFill = srcIsSafeRear
                            ? milCfg.SafeRearMinTransferFillRate
                            : milCfg.RearMinTransferFillRate;
                        if (fillRate < requiredFill) continue;
                    }
                    else if (fillRate < milCfg.MinNormalTransferFillRate && military.Scales < 20)
                    {
                        continue;
                    }
                }

                if (military.FollowedLeader != null)
                {
                    if (srcIsActiveFront) continue;
                    var fl = military.FollowedLeader;
                    if (fl.LocationTroop != null || (mayors != null && mayors.Contains(fl))) continue;
                }

                candidates.Add(military);
            }

            if (candidates.Count == 0)
            {
                return 0;
            }

            // 优先调拨满编率高、规模大、阶位强的主力整编，避免把残编先运出去；
            // 若目标前线正面对高耐久城防且缺少工兵营，而来源城为后方富余城，优先把闲置工兵营前调
            bool destNeedsEngineer = this.NeedsSiegeForAdjacentEnemy()
                && !src.NeedsSiegeForAdjacentEnemy()
                && !srcIsActiveFront;
            candidates.Sort((a, b) =>
            {
                if (destNeedsEngineer)
                {
                    bool engA = a.IsEngineerUnit && a.Scales >= 8;
                    bool engB = b.IsEngineerUnit && b.Scales >= 8;
                    int engCmp = engB.CompareTo(engA);
                    if (engCmp != 0) return engCmp;
                }
                float fillA = a.Kind != null && a.Kind.MaxScale > 0 ? (float)a.Quantity / a.Kind.MaxScale : 0f;
                float fillB = b.Kind != null && b.Kind.MaxScale > 0 ? (float)b.Quantity / b.Kind.MaxScale : 0f;
                bool fullA = fillA >= 0.85f;
                bool fullB = fillB >= 0.85f;
                int fullCmp = fullB.CompareTo(fullA);
                if (fullCmp != 0) return fullCmp;
                int cmp = b.Scales.CompareTo(a.Scales);
                if (cmp != 0) return cmp;
                return b.FightingForce.CompareTo(a.FightingForce);
            });

            int transferredScale = 0;
            int remainingSrcScale = src.ArmyScale;

            foreach (var military in candidates)
            {
                int mScale = military.Scales;
                if (mScale <= 0) continue;

                // 保证来源城不会因调兵跌破底线；后方/潜在前线/次要战区只要当前高于留守线，允许整支主力编队调出
                if (srcKeepScale > 0 && remainingSrcScale - mScale < srcKeepScale)
                {
                    if (srcIsActiveFront && !srcIsSecondary)
                    {
                        continue;
                    }

                    bool allowWholeUnit = remainingSrcScale > srcKeepScale
                        && (urgent || remainingSrcScale - mScale >= srcKeepScale / 2);
                    if (!allowWholeUnit)
                    {
                        continue;
                    }
                }

                // 允许单支完整编队适度超出缺口上限，避免 50 规模满编被 15~35 的缺口卡死
                if (transferredScale > 0 && transferredScale + mScale > scale + 25)
                {
                    continue;
                }

                if (src.TryTransferMilitary(military, this, urgent))
                {
                    transferredScale += mScale;
                    remainingSrcScale -= mScale;

                    if (transferredScale >= scale)
                    {
                        break;
                    }
                }
            }

            return transferredScale;
        }

        /*
        public int CallTroop(Architecture src, int scale)
        {
            MilitaryList leaderlessArmies = new MilitaryList();
            int transferredScale = 0;

            foreach (Military i in src.Militaries)
            {
                if ((i.FollowedLeader == null || i.Leader == null) && !i.IsTransport)
                {
                    leaderlessArmies.Add(i);
                }
            }

            foreach (Military i in leaderlessArmies.GetRandomList())
            {
                if (i.Scales + transferredScale <= scale)
                {
                   // Military transfer = src.TransferMilitary(i, this);
                    Troop built = src.BuildTroopForTransfer(i, this);
                    if (built == null) return transferredScale;

                    transferredScale += i.Scales;
                    if (transferredScale >= scale) return transferredScale;
                }
            }

            /*if (transferredScale < scale)
            {
                foreach (Military i in src.Militaries.GetRandomList())
                {
                    if (i.IsTransport) continue;
                    if (i.Scales <= transferredScale)
                    {
                        if (src.Persons.HasGameObject(i.Leader) || src.Persons.HasGameObject(i.FollowedLeader))
                        {
                            transferredScale += i.Scales;
                            src.BuildTroopForTransfer(i, this);
                            if (transferredScale >= scale) return transferredScale;
                        }
                        else
                        {
                            Person armyLeader = i.FollowedLeader != null ? i.FollowedLeader : i.Leader;
                            if (armyLeader != null && !armyLeader.IsCaptive && armyLeader.LocationArchitecture != null
                                && armyLeader.Status == PersonStatus.Normal
                                &&
                                (!Session.Current.Scenario.IsPlayer(this.BelongedFaction) || armyLeader.LocationArchitecture.BelongedSection == this.BelongedSection))
                            {
                                armyLeader.MoveToArchitecture(this);
                            }
                        }
                    }
                }
            }

            this.SuspendTroopTransfer = 30;

            return transferredScale;
        }*/

        public int CallPeople(Architecture src, int cnt)
        {
            if (src == null || cnt <= 0) return 0;

            var list = src.MovablePersons;
            bool destUrgent = this.HasHostileTroopsInView() || this.RecentlyAttacked > 0;
            bool destNeedsCombat = this.IsActiveFrontLine || destUrgent;
            bool srcIsActiveFront = src.IsActiveFrontLine || src.HasHostileTroopsInView() || src.RecentlyAttacked > 0;
            bool srcIsPriorityFront = BelongedFaction != null && BelongedFaction.IsPriorityFrontline(src);
            bool destIsPriorityFront = BelongedFaction != null && BelongedFaction.IsPriorityFrontline(this);
            bool srcIsSecondaryFront = BelongedFaction != null && BelongedFaction.IsSecondaryFrontline(src);
            var theaterCfg = FactionScaleHelper.TheaterAI;
            var protectedOfficers = BelongedFaction?.GetProtectedCityOfficers();

            int GetOfficePriority(Person x)
            {
                if (x == null) return 3;
                if (x == src.Mayor) return 2;
                if (x == src.CivilDeputy || x == src.MilitaryDeputy) return 1;
                return 0;
            }

            if (list.Count > 1)
            {
                if (destNeedsCombat)
                {
                    list.Sort((a, b) =>
                    {
                        // 始终优先抽调非在任地方官，避免城内尚有闲员时频繁拔走主官/佐官
                        int officeCmp = GetOfficePriority(a).CompareTo(GetOfficePriority(b));
                        if (officeCmp != 0) return officeCmp;
                        return b.FightingForce.CompareTo(a.FightingForce);
                    });
                }
                else
                {
                    // 后方/内政/募兵大城优先调入高内政/魅力且非一线猛将型人物，避免把前线名将抽回后方
                    list.Sort((a, b) =>
                    {
                        int officeCmp = GetOfficePriority(a).CompareTo(GetOfficePriority(b));
                        if (officeCmp != 0) return officeCmp;
                        int scoreA = (a.Politics + a.Intelligence + a.Glamour) * 2 - (a.Command + a.Strength);
                        int scoreB = (b.Politics + b.Intelligence + b.Glamour) * 2 - (b.Command + b.Strength);
                        int cmp = scoreB.CompareTo(scoreA);
                        return cmp != 0 ? cmp : b.Merit.CompareTo(a.Merit);
                    });
                }
            }

            var rot = CityOfficeSettings.AIRotation;
            int mayorMinTransferDays = Math.Max(90, rot.GovernorTenureProtectionDays / 2);
            int deputyMinTransferDays = Math.Max(90, rot.DeputyTenureProtectionDays / 2);

            int num2 = 0;
            int called = 0;
            while (called < cnt && num2 < list.Count)
            {
                Person p = list[num2];
                num2++;
                if (p == null || p.Status != PersonStatus.Normal || p.LocationArchitecture != src || p.DontMoveMeUnlessIMust)
                {
                    continue;
                }

                // 不从活跃前线把高统武主力将领调回后方；也不允许次要战区把主敌/玩家重战区的一线猛将反向抽走
                if (!destNeedsCombat && srcIsActiveFront && (p.Command >= 70 || p.Strength >= 70 || p.FightingForce >= 30000))
                {
                    continue;
                }
                if (theaterCfg.ProtectMajorFrontlineStars && srcIsPriorityFront && !destIsPriorityFront
                    && BelongedFaction != null && BelongedFaction.IsTopCombatOrStrategistStar(p))
                {
                    continue;
                }

                // 保护在任主官：非前线绝不挖走；主战区之间不拆东墙补西墙；
                // 后方或次要战区的一线名将任期达标且留有替补时，允许抽调支援主敌/玩家重战区
                bool allowOfficerFromSrc = !srcIsActiveFront || (srcIsSecondaryFront && destIsPriorityFront);
                if (p == src.Mayor)
                {
                    if (!destNeedsCombat || !allowOfficerFromSrc || !IsFrontlineCombatOrStrategist(p))
                    {
                        continue;
                    }

                    bool urgentRescue = destUrgent
                        && (this.EffectiveMilitaryPersonCount < 4)
                        && (src.MayorOnDutyDays >= 60 || !src.RequiresGovernor);
                    int reqDays = srcIsSecondaryFront ? Math.Max(30, theaterCfg.SecondaryOfficerSwapMinTenureDays) : mayorMinTransferDays;
                    bool regularFrontlineTransfer = src.RequiresGovernor
                        ? (src.MayorOnDutyDays >= reqDays && src.GetPersonsExcludeNvGuan().Count >= (srcIsSecondaryFront ? 2 : 3))
                        : (src.MayorOnDutyDays >= Math.Min(90, reqDays));

                    if (!urgentRescue && !regularFrontlineTransfer)
                    {
                        continue;
                    }
                }
                else if (p == src.CivilDeputy || p == src.MilitaryDeputy)
                {
                    if (!destNeedsCombat || !allowOfficerFromSrc || !IsFrontlineCombatOrStrategist(p))
                    {
                        continue;
                    }
                    int deputyDays = p == src.CivilDeputy ? src.CivilDeputyOnDutyDays : src.MilitaryDeputyOnDutyDays;
                    int reqDays = srcIsSecondaryFront ? Math.Max(30, theaterCfg.SecondaryOfficerSwapMinTenureDays) : deputyMinTransferDays;
                    if (!destUrgent && deputyDays < reqDays)
                    {
                        continue;
                    }
                }

                p.MoveToArchitecture(this);
                called++;
                foreach (Person q in p.AvailableVeryClosePersons)
                {
                    if (q != null
                        && q.Status == PersonStatus.Normal
                        && q.LocationArchitecture != null
                        && q.LocationArchitecture != this
                        && q.LocationTroop == null
                        && !q.NvGuan
                        && !q.IsDiplomaticHostage
                        && !q.DontMoveMeUnlessIMust
                        && (protectedOfficers == null || !protectedOfficers.Contains(q)))
                    {
                        q.MoveToArchitecture(this);
                        called++;
                    }
                }
            }
            return called;
        }

        public void WithdrawResources()
        {
            if (!this.TransferFoodAvail() || !this.TransferFundAvail()) return;

            int transferFood = Math.Max(0, this.Food - this.EnoughFood);
            int transferFund = Math.Max(0, this.Fund - this.EnoughFund);

            foreach (LinkNode n in this.AIAllLinkNodes.Values)
            {
                if (n.A.BelongedFaction != this.BelongedFaction) continue;

                int toTransferFood = Math.Max(0, Math.Min(transferFood, (int)(n.A.FoodCeiling * 4L / 5L) - n.A.Food));
                int toTransferFund = transferFund;

                transferFood -= toTransferFood;
                transferFund -= toTransferFund;
                n.A.CallResource(this, toTransferFund, toTransferFood);

                if (transferFund <= 0 && transferFood <= 0)
                {
                    return;
                }
            }

            foreach (Architecture a in this.BelongedFaction.Architectures)
            {
                int toTransferFood = Math.Max(0, Math.Min(transferFood, (int)(a.FoodCeiling * 4L / 5L) - a.Food));
                int toTransferFund = transferFund;

                transferFood -= toTransferFood;
                transferFund -= toTransferFund;
                a.CallResource(this, toTransferFund, toTransferFood);

                if (transferFund <= 0 && transferFood <= 0)
                {
                    return;
                }
            }

        }

        public bool IsNetLosingPopulation
        {
            get
            {
                return this.RecentlyAttacked <= 0 && this.PopulationDevelopingRate < 0;
            }
        }

        private bool AdjacentToHostileByWater
        {
            get
            {
                if (this.BelongedFaction == null) return true;
                foreach (Architecture i in AIWaterLinks)
                {
                    if (i.BelongedFaction == null || !this.BelongedFaction.IsFriendly(i.BelongedFaction))
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        private int GetMilitaryRecruitmentFundCost(Military military)
        {
            if (military?.Kind == null) return int.MaxValue;
            return Session.Parameters.RecruitmentFundCost * this.AreaCount * (this.CanRecruitMilitary(military.Kind) ? 1 : 10);
        }

        private bool CanActuallyRecruitMilitaryNow(Military military)
        {
            if (military?.Kind == null) return false;
            if (military.Quantity >= military.Kind.MaxScale || military.InjuryQuantity > 0) return false;
            if (this.MilitaryPopulation < military.Kind.MinScale) return false;
            if (this.Fund < GetMilitaryRecruitmentFundCost(military)) return false;
            if (military.Kind.PointsPerSoldier > 0)
            {
                if (BelongedFaction == null) return false;
                long availableTp = (long)BelongedFaction.TechniquePoint + BelongedFaction.TechniquePointForTechnique;
                if (availableTp < military.Kind.PointsPerSoldier) return false;
            }
            return true;
        }

        private void AutoRecruit(bool forPlayer = false)
        {
            // 若本城正准备扩建为二级/高级城池且资金已攒过半，避免征兵把统治/民心打穿 80% 扩建门槛
            if (!forPlayer
                && !HasHostileTroopsInView()
                && RecentlyAttacked <= 0
                && BelongedFaction != null
                && BelongedFaction.PlanExpandArchitecture == this
                && Fund + FundInPack >= ExpandFund() * 0.6
                && ((_architectureKind.HasDomination && Domination <= DominationCeiling * 0.84)
                    || (_architectureKind.HasMorale && Morale <= MoraleCeiling * 0.84)))
            {
                foreach (var military in Militaries)
                {
                    military.StopRecruitment();
                }
                return;
            }

            if (RecruitmentAvail() && Fund > 500 && (IsFundEnough || HasHostileTroopsInView()))
            {
                var militaries = GetRecruitmentMilitaryList()
                    .Where(CanActuallyRecruitMilitaryNow)
                    .ToList();
                if (militaries.Count == 0)
                {
                    foreach (var military in Militaries)
                    {
                        military.StopRecruitment();
                    }
                    return;
                }
                var recruitableSet = new HashSet<Military>(militaries);
                foreach (var military in Militaries)
                {
                    if (!recruitableSet.Contains(military))
                    {
                        military.StopRecruitment();
                    }
                }
                militaries.Sort((a, b) => b.Merit.CompareTo(a.Merit));

                var persons = GetPersonsExcludeNvGuan();
                persons.Sort((a, b) => b.RecruitmentAbility.CompareTo(a.RecruitmentAbility));

                int maxRecruiters = persons.Count;
                if (!forPlayer && persons.Count >= 2)
                {
                    bool canRepairWall = _architectureKind.HasEndurance
                        && Endurance < EnduranceCeiling
                        && (Endurance > 0 || !HasContactHostileTroop(BelongedFaction));
                    bool criticalWall = canRepairWall
                        && Endurance < Math.Min(EnduranceCeiling, Math.Max(150 * AreaCount, (int)(EnduranceCeiling * 0.25)));
                    bool lowWall = canRepairWall
                        && Endurance < Math.Min(EnduranceCeiling, Math.Max(200 * AreaCount, (int)(EnduranceCeiling * 0.35)));

                    if (!HasHostileTroopsInView() && RecentlyAttacked <= 0)
                    {
                        // 为 AI 城池保留至少 1 名武将继续练兵、修城防或恢复民心/统治/推进内政，避免全体征兵导致城防荒废或部队士气停在 50 运不出去
                        bool needReserveForTrainOrOrder = HasUntrainedMilitary
                            || lowWall
                            || (_architectureKind.HasDomination && Domination < 75)
                            || (_architectureKind.HasMorale && Morale < 250)
                            || (IsCandidateForLv2Development() && !IsVeryGood());
                        if (needReserveForTrainOrOrder)
                        {
                            int reserveSlots = (persons.Count >= 4 && HasUntrainedMilitary && criticalWall) ? 2 : 1;
                            maxRecruiters = Math.Max(1, persons.Count - reserveSlots);
                        }
                    }
                    else if (criticalWall)
                    {
                        // 临战或刚受攻且城防危急时，保留 1 名修城人手，避免全体拉去补兵导致破城
                        maxRecruiters = Math.Max(1, persons.Count - 1);
                    }
                }

                int recruitCount = Math.Min(militaries.Count, maxRecruiters);

                if (MilitaryPopulation < 10 && recruitCount > 0)
                {
                    recruitCount = 1;
                }

                // 若保留了练兵/修城位，优先跳过已分配给训练或耐久的武将
                int assigned = 0;
                for (int pass = 0; pass < 2 && assigned < recruitCount; pass++)
                {
                    foreach (var person in persons)
                    {
                        if (assigned >= recruitCount) break;
                        if (person.WorkKind == ArchitectureWorkKind.补充) continue;
                        if (pass == 0 && !forPlayer
                            && (person.WorkKind == ArchitectureWorkKind.训练 || person.WorkKind == ArchitectureWorkKind.耐久)
                            && persons.Count > recruitCount)
                        {
                            continue;
                        }
                        person.RecruitMilitary(militaries[assigned]);
                        assigned++;
                    }
                }
            }
            else
            {
                foreach (var military in Militaries)
                {
                    military.StopRecruitment();
                }
            }
        }

        public void WithdrawMilitaries()
        {
            foreach (var military in Militaries.ToList())
            {
                DisbandMilitary(military);
            }
        }

        private static bool IsBasicLowTierKind(MilitaryKind mk)
        {
            return mk != null
                && !mk.IsTransport
                && mk.Type != MilitaryType.Navy
                && mk.Type != MilitaryType.SiegeEquipment
                && mk.Merit < FactionScaleHelper.MilitaryAI.HighTierMeritThreshold;
        }

        /// <summary>
        /// 检测本城是否已具备技术与条件解锁高阶/精锐陆战兵种，且现款或在 WaitForHighTierMaxMonths 月内即可买得起（避免后方抢建白板低阶兵）
        /// </summary>
        private bool HasUnlockableHighTierWaitCandidate()
        {
            if (BelongedFaction == null) return false;
            var milCfg = FactionScaleHelper.MilitaryAI;
            int maxBudget = Fund + (int)(Math.Max(0, ExpectedNetFund) * Math.Max(0f, milCfg.WaitForHighTierMaxMonths));

            bool CheckKind(MilitaryKind mk)
            {
                if (mk == null || mk.IsShell || !IsKindLinkCompatible(mk)) return false;
                if (mk.Type == MilitaryType.Navy || mk.Type == MilitaryType.SiegeEquipment) return false;
                if (mk.Merit < milCfg.HighTierMeritThreshold) return false;
                if (Technology < mk.CreateTechnology) return false;
                if (mk.CreateBesideWater && !IsBesideWater) return false;
                if (BelongedFaction.IsMilitaryKindOverLimit(mk.ID)) return false;
                if (!mk.CheckConditions(this)) return false;

                int cost = (int)(mk.CreateCost * mk.GetRateOfNewMilitary(this));
                return cost > 0 && cost <= maxBudget;
            }

            foreach (var mk in privateMilitaryKinds.Values)
            {
                if (CheckKind(mk)) return true;
            }
            foreach (var mk in BelongedFaction.AvailableMilitaryKinds.Values)
            {
                if (CheckKind(mk)) return true;
            }
            return false;
        }

        private bool IsKindLinkCompatible(MilitaryKind mk)
        {
            if (mk == null || mk.IsTransport) return false;
            if (mk.Type == MilitaryType.Navy && this.AIWaterLinks.Count == 0) return false;
            if (mk.Type != MilitaryType.Navy && this.AILandLinks.Count == 0) return false;
            return true;
        }

        private bool HasCreatableEliteMilitaryKind()
        {
            if (BelongedFaction == null) return false;
            int highTierMin = FactionScaleHelper.MilitaryAI.HighTierMeritThreshold;

            foreach (var mk in privateMilitaryKinds.Values)
            {
                if (IsKindLinkCompatible(mk)
                    && mk.Type != MilitaryType.Navy
                    && mk.Type != MilitaryType.SiegeEquipment
                    && mk.Merit >= highTierMin
                    && mk.CreateAvail(this))
                {
                    return true;
                }
            }

            foreach (var mk in BelongedFaction.AvailableMilitaryKinds.Values)
            {
                if (IsKindLinkCompatible(mk)
                    && mk.Type != MilitaryType.Navy
                    && mk.Type != MilitaryType.SiegeEquipment
                    && mk.Merit >= highTierMin
                    && mk.CreateAvail(this))
                {
                    return true;
                }
            }

            return false;
        }

        public int GetDesiredPrivateEliteFund()
        {
            if (BelongedFaction == null || !_architectureKind.HasPopulation || Population <= RecruitmentPopulationBoundary)
            {
                return 0;
            }

            int minCost = int.MaxValue;
            foreach (var mk in privateMilitaryKinds.Values)
            {
                if (mk == null || mk.IsShell || !IsKindLinkCompatible(mk)) continue;
                if (mk.Type == MilitaryType.Navy || mk.Type == MilitaryType.SiegeEquipment) continue;
                if (mk.Merit < 80) continue;
                if (BelongedFaction.IsMilitaryKindOverLimit(mk.ID)) continue;
                if (mk.RecruitLimit > 15 && EffectiveMilitaryCount >= 3) continue;
                if (Technology < mk.CreateTechnology) continue;
                if (mk.CreateBesideWater && !IsBesideWater) continue;
                if (!mk.CheckConditions(this)) continue;

                int cost = (int)(mk.CreateCost * mk.GetRateOfNewMilitary(this));
                if (cost > 0 && cost < minCost)
                {
                    minCost = cost;
                }
            }

            return minCost == int.MaxValue ? 0 : minCost;
        }

        private bool IsFactionOverMilitaryCap()
        {
            if (BelongedFaction == null || BelongedFaction.IsAlien) return false;

            int factionCombatCount = 0;
            foreach (var military in BelongedFaction.Militaries)
            {
                if (!military.IsTransport)
                {
                    factionCombatCount++;
                }
            }

            float perOfficer = Math.Clamp(FactionScaleHelper.MilitaryAI.MaxFactionSquadsPerOfficer, 0.4f, 1.5f);
            int maxRecommendedSquads = Math.Max(4, (int)(BelongedFaction.PersonCount * perOfficer));
            return factionCombatCount >= maxRecommendedSquads;
        }

        private bool ShouldRestrictBasicMilitaryCreation(bool recentlyAttacked, int unfullArmyCount, int unfullArmyCountThreshold = 1)
        {
            if (recentlyAttacked || this.HasHostileTroopsInView())
            {
                return false;
            }

            var milCfg = FactionScaleHelper.MilitaryAI;
            bool isSafeRear = !IsActiveFrontLine && !FrontLine && !HostileLine;

            if (this.EffectiveMilitaryCount == 0)
            {
                // 和平后方城若已解锁高阶/精锐兵种且短期内买得起，禁止抢建白板低阶兵，改为攒一两月直接出高阶主力
                if (isSafeRear && HasUnlockableHighTierWaitCandidate())
                {
                    return true;
                }
                return false;
            }

            if (IsFactionOverMilitaryCap())
            {
                return true;
            }

            // 已具备可建/短期可建高阶兵种时，非危急状态下优先出高阶兵，不再无休止复制白板低阶队
            if (HasUnlockableHighTierWaitCandidate() && !IsFrontlineUnderGarrisoned())
            {
                return true;
            }

            // 已有编队未达到推荐平均满编率前，先专心把现有部队补到满编，不再新开低阶残编
            int combatCount = 0;
            float totalFillRate = 0f;
            foreach (var military in Militaries)
            {
                if (military.IsTransport || military.Kind == null || military.Kind.MaxScale <= 0) continue;
                combatCount++;
                totalFillRate += (float)military.Quantity / military.Kind.MaxScale;
            }

            if (combatCount > 0 && (unfullArmyCount >= 1 || (totalFillRate / combatCount) < milCfg.RestrictBasicMinAvgFillRate))
            {
                return true;
            }

            return false;
        }

        private int GetReservedPlanTechniqueFund()
        {
            if (BelongedFaction == null
                || BelongedFaction.PlanTechniqueArchitecture != this
                || BelongedFaction.PlanTechnique == null)
            {
                return 0;
            }

            if (BelongedFaction.Reputation < BelongedFaction.getTechniqueActualReputation(BelongedFaction.PlanTechnique)
                || BelongedFaction.TechniquePoint + BelongedFaction.TechniquePointForTechnique < BelongedFaction.getTechniqueActualPointCost(BelongedFaction.PlanTechnique))
            {
                return 0;
            }

            return BelongedFaction.getTechniqueActualFundCost(BelongedFaction.PlanTechnique);
        }

        private bool IsBlockedByPlanTechnique(int extraFundCost = 0, bool checkTechniquePoint = false)
        {
            int reservedFund = GetReservedPlanTechniqueFund();
            if (reservedFund <= 0)
            {
                return false;
            }

            if (this.Fund - extraFundCost < reservedFund)
            {
                return true;
            }

            if (checkTechniquePoint && BelongedFaction != null && BelongedFaction.PlanTechnique != null)
            {
                int reservedPoint = BelongedFaction.getTechniqueActualPointCost(BelongedFaction.PlanTechnique);
                if (BelongedFaction.TechniquePoint + BelongedFaction.TechniquePointForTechnique < reservedPoint + 5000)
                {
                    return true;
                }
            }

            return false;
        }

        private void AIRecruitMilitary()
        {
            bool flag2 = RecentlyAttacked > 0;
            if (!flag2 && !HasHostileTroopsInView()
                && BelongedFaction != null
                && BelongedFaction.PlanExpandArchitecture == this
                && CanExpandExceptFund()
                && Fund >= ExpandFund() / 2)
            {
                return;
            }

            float strategyRate = 1 + (int)BelongedFaction.Leader.StrategyTendency * 0.5f;
            float recruitmentPopulation = RecruitmentPopulationBoundary * strategyRate + GameObject.Random(RecruitmentPopulationBoundary);
            bool frontlineLowPopAllowed = (IsActiveFrontLine || HasHostileTroopsInView())
                && MilitaryPopulation >= 1500
                && Population >= 5000
                && (EffectiveMilitaryCount < 2 || ArmyScale < Math.Max(FewArmyScale, ActiveMaxEnemyScale / 2));

            if ((_architectureKind.HasPopulation && (flag2 || !IsBlockedByPlanTechnique()))
                && (flag2 || frontlineLowPopAllowed || Population > recruitmentPopulation))
            {
                int unfullArmyCount = 0;
                int unfullNavalArmyCount = 0;

                foreach (var military in Militaries)
                {
                    var militaryKind = military.Kind;
                    float scale = militaryKind.MaxScale / militaryKind.MinScale * 0.75f;

                    if (military.Scales < scale && !military.IsTransport)
                    {
                        unfullArmyCount++;
                        if (militaryKind.Type == MilitaryType.Navy)
                        {
                            unfullNavalArmyCount++;
                        }
                    }
                }

                bool hasCreatableElite = HasCreatableEliteMilitaryKind();
                bool factionHasActiveWar = BelongedFaction != null && BelongedFaction.HasActiveWarFrontline();

                int effectiveMilPersons = this.EffectiveMilitaryPersonCount;
                int unfullArmyCountThreshold;
                if (this.IsFoodAbundant && this.IsFundAbundant)
                {
                    unfullArmyCountThreshold = Math.Min((this.MilitaryPopulation) * (this.BelongedFaction.Leader.Ambition + 1) / Session.Parameters.AINewMilitaryPopulationThresholdDivide + 1,
                        effectiveMilPersons * (this.BelongedFaction.Leader.Ambition + 1) / Session.Parameters.AINewMilitaryPersonThresholdDivide + 1);
                }
                else
                {
                    unfullArmyCountThreshold = 1;
                }

                // 战时大后方募兵基地与高威胁前线：仅当全势力未超编且现有编队已接近满编（>=60%）时，才允许并行扩编第 2~3 支编队
                float avgFillHere = 1f;
                int combatHere = 0;
                if (Militaries.Count > 0)
                {
                    float sumFill = 0f;
                    foreach (var m in Militaries)
                    {
                        if (m == null || m.IsTransport || m.Kind == null || m.Kind.MaxScale <= 0) continue;
                        combatHere++;
                        sumFill += (float)m.Quantity / m.Kind.MaxScale;
                    }
                    if (combatHere > 0) avgFillHere = sumFill / combatHere;
                }

                bool highCapacityHub = (IsBigRecruitmentHub && factionHasActiveWar)
                    || (IsActiveFrontLine && ActiveMaxEnemyScale > ArmyScale);
                if (highCapacityHub && !IsFactionOverMilitaryCap() && (combatHere == 0 || avgFillHere >= 0.60f)
                    && IsFoodEnough && IsFundEnough && MilitaryPopulation >= 15000 && effectiveMilPersons >= 3)
                {
                    int parallelCap = Math.Min(3, Math.Max(2, Math.Min(MilitaryPopulation / 15000, effectiveMilPersons - 1)));
                    unfullArmyCountThreshold = Math.Max(unfullArmyCountThreshold, parallelCap);
                }
                else if (!flag2 && !hasCreatableElite && unfullArmyCountThreshold > 1)
                {
                    unfullArmyCountThreshold = 1;
                }

                if (hasCreatableElite && !IsFactionOverMilitaryCap() && (combatHere == 0 || avgFillHere >= 0.60f)
                    && unfullArmyCount >= unfullArmyCountThreshold && unfullArmyCount <= 1)
                {
                    unfullArmyCountThreshold = unfullArmyCount + 1;
                }

                bool allowBasic = !ShouldRestrictBasicMilitaryCreation(flag2, unfullArmyCount, unfullArmyCountThreshold);

                if (unfullArmyCount < unfullArmyCountThreshold)
                {
                    // 前线空虚城池保留最低限度防卫编队权限，避免因前期维护费超标陷入“没兵→不招兵”死锁
                    bool frontlineNeedsBasicDefense = (IsActiveFrontLine || FrontLine || HostileLine || CriticalHostile)
                        && (EffectiveMilitaryCount < 2 || ArmyScale < Math.Min(Math.Max(FewArmyScale, ActiveMaxEnemyScale / 2), 80))
                        && Food >= 50000
                        && Fund >= 1000;

                    // 非紧急战时，若非活跃前线/募兵枢纽且城池陷入粮草或资金净赤字且库存不充裕，则暂缓扩编新部队以免拖垮经济
                    bool canRelyOnStockpileAndLogistics = (IsActiveFrontLine || IsBigRecruitmentHub) && IsFoodEnough && IsFundEnough;
                    if (!flag2 && !HasHostileTroopsInView() && !frontlineNeedsBasicDefense && !canRelyOnStockpileAndLogistics
                        && ((!IsFoodIncomeEnough && !IsFoodAbundant) || (!IsFundIncomeEnough && !IsFundAbundant)))
                    {
                        unfullArmyCountThreshold = 0;
                    }
                }

                if (unfullArmyCount < unfullArmyCountThreshold)
                {
                    if (this.AIWaterLinks.Count > 0 && this.IsBesideWater && this.HasShuijunMilitaryKind() && 
                        (this.EffectiveMilitaryCount == 0 || GameObject.GetChance((int)(100 - this.ShuijunMilitaryCount / (double)this.EffectiveMilitaryCount * 100))))
                    {
                        this.AIRecruitment(true, false, allowBasic);
                    }
                    else if (this.AILandLinks.Count <= 0)
                    {
                        this.AIRecruitment(true, false, allowBasic);
                    }
                    else
                    {
                        int siegeCount = 0;
                        foreach (var military in Militaries)
                        {
                            if (military.Kind.Type == MilitaryType.SiegeEquipment)
                            {
                                siegeCount++;
                            }
                        }

                        int desiredSiege = GetDesiredAISiegeCount();
                        bool siege = siegeCount < desiredSiege;

                        AIRecruitment(false, siege, allowBasic);
                    }
                }
            }

            //disband unused transports except one
            var militaryList = new List<Military>();
            foreach (var military in Militaries)
            {
                if (military.IsTransport)
                {
                    militaryList.Add(military);
                }
            }

            if (militaryList.Count > 1)
            {
                Military minTroop = null;
                int min = int.MaxValue;
                foreach (var m in militaryList)
                {
                    if (m.Quantity < min)
                    {
                        min = m.Quantity;
                        minTroop = m;
                    }
                }
                DisbandMilitary(minTroop);
            }
        }

        private void ConvinceNoFactionAI()
        {
            if (HasPerson() && IsFundEnough && HasNoFactionPerson() && !HasHostileTroopsInView())
            {
                var convincers = GetPersonsExcludeNvGuan();
                convincers.Sort((a, b) => b.ConvinceAbility.CompareTo(a.ConvinceAbility));

                var convinced = GetNoFactionPersons();
                convinced.Sort((a, b) => b.Merit.CompareTo(a.Merit));

                foreach (var person in convinced)
                {
                    foreach (var convincer in convincers)
                    {
                        if (convincer.CanConvinceChance(person) > 10 && convincer.Status == PersonStatus.Normal)
                        {
                            convincer.OutsideDestination = ArchitectureArea.Centre;
                            convincer.GoForConvince(person);
                            break;
                        }
                    }
                }
            }
        }

        private void ConvinceCaptivesAI(Architecture architecture2)
        {
            if (this.BelongedFaction == null) return;
            if (this.HasHostileTroopsInView()) return;

            var convincers = GetPersonsExcludeNvGuan();
            convincers.Sort((a, b) => b.ConvinceAbility.CompareTo(a.ConvinceAbility));

            var convinced = architecture2.GetCaptives();
            convinced.Sort((a, b) => b.Merit.CompareTo(a.Merit));

            foreach (var captive in convinced)
            {
                foreach (var convincer in convincers)
                {
                    if (convincer.CanConvinceChance(captive.CaptivePerson) > 20 && convincer.Status == PersonStatus.Normal)
                    {
                        convincer.OutsideDestination = ArchitectureArea.Centre;
                        convincer.GoForConvince(captive.CaptivePerson);
                        break;
                    }
                }
            }
        }

        private List<Architecture> GettingInformationArchitectures()
        {
            if (BelongedFaction == null) return new List<Architecture>();

            return BelongedFaction.GettingInformationArchitectures();
        }

        private void OutsideTacticsAI()
        {
            ConvinceNoFactionAI();

            if (this.PlanArchitecture == null && this.RecentlyAttacked <= 0 && this.HasPerson() && this.IsFundEnough)
            {
                Architecture architecture2;
                int diplomaticRelation;
                Person firstHalfPerson;

                var unknownArch = new List<Architecture>();
                var knownArch = new List<Architecture>();

                foreach (Architecture architecture in GetClosestArchitectures(20, 40))
                {
                    if (!this.BelongedFaction.IsArchitectureKnown(architecture))
                    {
                        unknownArch.Add(architecture);
                    }
                    else
                    {
                        knownArch.Add(architecture);
                    }
                }
                /*
                if (this.BelongedSection != null && (unknownArch.Count > 0) && this.BelongedSection.AIDetail.AllowInvestigateTactics)
                {
                    if (unknownArch.Count > 1)
                    {
                        unknownArch.PropertyName = "Population";
                        unknownArch.IsNumber = true;
                        unknownArch.ReSort();
                    }
                    if ((((this.RecentlyAttacked <= 0) && (GameObject.Random(40) < GameObject.Random(unknownArch.Count))) && GameObject.Chance(20)) && this.InformationAvail())
                    {
                        architecture2 = unknownArch[GameObject.Random(unknownArch.Count / 2)] as Architecture;
                        List<Architecture> gettingInformation = GettingInformationArchitectures();
                        if (!this.BelongedFaction.IsArchitectureKnown(architecture2) && architecture2.BelongedFaction != null && !this.IsFriendly(architecture2.BelongedFaction) && !gettingInformation.Contains(architecture2))
                        {
                            diplomaticRelation = Session.Current.Scenario.GetDiplomaticRelation(this.BelongedFaction.ID, architecture2.BelongedFaction.ID);
                            if (((diplomaticRelation >= 0) && (GameObject.Random(diplomaticRelation + 200) <= GameObject.Random(50))) || ((diplomaticRelation < 0) && (GameObject.Random(Math.Abs(diplomaticRelation) + 100) >= GameObject.Random(100))))
                            {
                                firstHalfPerson = this.GetFirstHalfPerson("InformationAbility");
                                if ((((firstHalfPerson != null) && (!this.HasFollowedLeaderMilitary(firstHalfPerson) || GameObject.Chance(10))) && (GameObject.Random(firstHalfPerson.NonFightingNumber) > GameObject.Random(firstHalfPerson.FightingNumber))) && (GameObject.Random(firstHalfPerson.FightingNumber) < 100))
                                {
                                    firstHalfPerson.CurrentInformationKind = this.GetFirstHalfInformationKind();
                                    if (firstHalfPerson.CurrentInformationKind != null)
                                    {
                                        firstHalfPerson.GoForInformation(Session.Current.Scenario.GetClosestPoint(architecture2.ArchitectureArea, this.Position));
                                    }
                                }
                            }
                        }
                    }
                }
                */

                if (!Session.Current.Scenario.IsPlayer(BelongedFaction))
                {
                    if (BelongedSection != null 
                        && knownArch.Count > 0 
                        && PlanArchitecture == null 
                        && BelongedSection.AIDetail.AllowPersonTactics)
                    {
                        if (knownArch.Count > 1)
                        {
                            knownArch.Sort((a, b) => a.PersonCount.CompareTo(b.PersonCount));
                        }

                        int tacticsReserve = EnoughFund + Math.Max(0, FactionScaleHelper.EconomyAI.TacticsMinSurplusBuffer);
                        if (PlanFacilityKind != null && !PlanFacilityKind.IsMajorFacility)
                        {
                            tacticsReserve += Math.Min(GetFacilityFundCost(PlanFacilityKind), FactionScaleHelper.FacilityAI.NonMajorPlanFundReserveCap);
                        }

                        if (HasPerson()
                            && Fund >= tacticsReserve + GossipArchitectureFund
                            && GameObject.Random(Fund) >= GossipArchitectureFund
                            && GameObject.GetChance(50))
                        {
                            var list3 = new List<Architecture>();
                            foreach (var architecture in knownArch)
                            {
                                if (architecture.BelongedFaction != BelongedFaction && architecture.BelongedFaction != null)
                                {
                                    list3.Add(architecture);
                                }
                            }

                            if (list3.Count > 0)
                            {
                                architecture2 = list3[GameObject.Random(list3.Count / 2)] as Architecture;
                                if (GameObject.GetChance(100 - architecture2.noEscapeChance * 2))
                                {
                                    if (!IsFriendly(architecture2.BelongedFaction))
                                    {
                                        diplomaticRelation = Session.Current.Scenario.GetDiplomaticRelation(this.BelongedFaction.ID, architecture2.BelongedFaction.ID);
                                        if (((diplomaticRelation >= 0) && (GameObject.Random(diplomaticRelation + 200) <= GameObject.Random(50))) || ((diplomaticRelation < 0) && (GameObject.Random(Math.Abs(diplomaticRelation) + 100) >= GameObject.Random(100))))
                                        {
                                            firstHalfPerson = GetFirstHalfPerson(x => x.GossipAbility);
                                            if (firstHalfPerson != null && !firstHalfPerson.HasLeadingArmy &&
                                                firstHalfPerson.NonFightingNumber > firstHalfPerson.FightingNumber &&
                                                firstHalfPerson.FightingNumber < 350 && firstHalfPerson != this.BelongedFaction.Leader &&
                                                (firstHalfPerson != firstHalfPerson.BelongedFaction.Leader || firstHalfPerson.ImmunityOfCaptive) &&
                                                GameObject.Random(architecture2.GetGossipablePersonCount() + 4) >= 4
                                                && GameObject.Random(firstHalfPerson.GossipAbility) >= 200
                                                && GameObject.GetChance(100 - architecture2.captureChance * (firstHalfPerson.Sex != architecture2.BelongedFaction.Leader.Sex ? 2 : 1)))
                                            {
                                                firstHalfPerson.GoForGossip(Session.Current.Scenario.GetClosestPoint(architecture2.ArchitectureArea, this.Position));
                                            }
                                        }
                                    }
                                }
                            }
                        }

                        if (HasPerson()
                            && Fund >= tacticsReserve + ConvincePersonFund
                            && GameObject.Random(Fund) >= ConvincePersonFund
                            && GameObject.GetChance(50)
                            && BelongedSection.AIDetail.AllowPersonTactics)
                        {
                            var list4 = new List<Architecture>();
                            foreach (var architecture in knownArch)
                            {
                                if (architecture.BelongedFaction != BelongedFaction 
                                    && architecture.BelongedFaction != null 
                                    && architecture.HasPerson())
                                {
                                    list4.Add(architecture);
                                }
                            }

                            foreach (var architecture in BelongedFaction.Architectures)
                            {
                                if (architecture.HasCaptive())
                                {
                                    list4.Add(architecture);
                                }
                            }

                            if (list4.Count > 0)
                            {
                                architecture2 = StaticMethods.GetRandomItem(list4);
                                if (architecture2.BelongedFaction == this.BelongedFaction)
                                {
                                    ConvinceCaptivesAI(architecture2);
                                }
                                else if (!this.IsFriendly(architecture2.BelongedFaction) || GameObject.GetChance(50))
                                {
                                    diplomaticRelation = Session.Current.Scenario.GetDiplomaticRelation(this.BelongedFaction.ID, architecture2.BelongedFaction.ID);
                                    if (((diplomaticRelation >= 0) && (GameObject.Random(diplomaticRelation + 50) <= GameObject.Random(50))) || (diplomaticRelation < 0))
                                    {
                                        Person extremeLoyaltyPerson = architecture2.GetLowestLoyaltyPersonRecruitable();
                                        if ((extremeLoyaltyPerson != null) && ((extremeLoyaltyPerson.Loyalty < 100) && (extremeLoyaltyPerson.BelongedFaction != null)) && (extremeLoyaltyPerson != extremeLoyaltyPerson.BelongedFaction.Leader))
                                        {
                                            firstHalfPerson = GetFirstHalfPerson(x => x.ConvinceAbility);
                                            if (firstHalfPerson != null)
                                            {
                                                foreach (var p in architecture2.GetPersonsExcludeNvGuan())
                                                {
                                                    if (firstHalfPerson.CanConvinceChance(p) > 20)
                                                    {
                                                        if (firstHalfPerson != null && !firstHalfPerson.HasLeadingArmy &&
                                                            firstHalfPerson.NonFightingNumber > firstHalfPerson.FightingNumber &&
                                                             firstHalfPerson.FightingNumber < 350 && firstHalfPerson != this.BelongedFaction.Leader &&
                                                            (firstHalfPerson != firstHalfPerson.BelongedFaction.Leader || firstHalfPerson.ImmunityOfCaptive)
                                                             && GameObject.GetChance(100 - architecture2.captureChance * (firstHalfPerson.Sex != architecture2.BelongedFaction.Leader.Sex ? 2 : 1)))
                                                        {
                                                            firstHalfPerson.OutsideDestination = this.ArchitectureArea.Centre;
                                                            firstHalfPerson.GoForConvince(p);
                                                            break;
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }

                        if (HasPerson()
                            && Fund >= tacticsReserve + JailBreakArchitectureFund
                            && GameObject.Random(Fund) >= JailBreakArchitectureFund
                            && GameObject.GetChance(50) && JailBreakAvail()
                            && BelongedSection.AIDetail.AllowPersonTactics)
                        {
                            var a = new List<Architecture>();
                            foreach (var architecture in Session.Current.Scenario.Architectures.Values)
                            {
                                if (architecture.HasFactionCaptive(BelongedFaction) && knownArch.Contains(architecture))
                                {
                                    a.Add(architecture);
                                }
                            }

                            if (a.Count > 0)
                            {
                                var target = StaticMethods.GetRandomItem(a);
                                if (GameObject.GetChance(100 - target.noEscapeChance * 2))
                                {
                                    int totalCaptiveValue = 0;
                                    foreach (Captive c in target.Captives)
                                    {
                                        if (c.CaptiveFaction == this.BelongedFaction)
                                        {
                                            totalCaptiveValue += c.AIWantsTheCaptive;
                                        }
                                    }
                                    if (GameObject.Random(totalCaptiveValue) > GameObject.Random(100000))
                                    {
                                        firstHalfPerson = GetFirstHalfPerson(x => x.JailBreakAbility);
                                        if (firstHalfPerson != null && !firstHalfPerson.HasLeadingArmy &&
                                                firstHalfPerson.NonFightingNumber > firstHalfPerson.FightingNumber &&
                                                 firstHalfPerson.FightingNumber < 350 && firstHalfPerson != this.BelongedFaction.Leader &&
                                                (firstHalfPerson != firstHalfPerson.BelongedFaction.Leader || firstHalfPerson.ImmunityOfCaptive)
                                                 && GameObject.GetChance(100 - target.captureChance * (firstHalfPerson.Sex != target.BelongedFaction.Leader.Sex ? 2 : 1)))
                                        {
                                            firstHalfPerson.GoForJailBreak(Session.Current.Scenario.GetClosestPoint(target.ArchitectureArea, this.Position));
                                        }
                                    }
                                }
                            }
                        }
                        if (HasPerson() 
                            && GameObject.GetChance(50) 
                            && AssassinateAvail() 
                            && BelongedSection.AIDetail.AllowPersonTactics)
                        {
                            if (knownArch.Count > 0)
                            {
                                var target = StaticMethods.GetRandomItem(knownArch);
                                if (target.BelongedFaction != null || this.BelongedFaction.IsAlien)
                                {
                                    if (target.BelongedFaction != null && target.BelongedFaction != BelongedFaction)
                                    {
                                        diplomaticRelation = Session.Current.Scenario.GetDiplomaticRelation(BelongedFaction.ID, target.BelongedFaction.ID);
                                    }
                                    else
                                    {
                                        diplomaticRelation = -1000;
                                    }
                                    if (((diplomaticRelation >= 0) && (GameObject.Random(diplomaticRelation + 400) <= GameObject.Random(50))) || (diplomaticRelation < 0))
                                    {
                                        firstHalfPerson = GetFirstHalfPerson(x => x.AssassinateAbility);
                                        if (firstHalfPerson != null && firstHalfPerson.PersonalLoyalty < 4)
                                        {
                                            foreach (var p in target.GetAssassinatePersonTarget(BelongedFaction))
                                            {
                                                int targetDef;
                                                if (p.Status == PersonStatus.Normal)
                                                {
                                                    targetDef = target.DefendAssassinateAbility;
                                                }
                                                else
                                                {
                                                    targetDef = p.AssassinateAbility;
                                                }
                                                if (firstHalfPerson.CanConvinceChance(p) <= 20 && firstHalfPerson.AssassinateAbility > targetDef)
                                                {
                                                    if (target.BelongedFaction == this.BelongedFaction)
                                                    {
                                                        firstHalfPerson.OutsideDestination = this.ArchitectureArea.Centre;
                                                        firstHalfPerson.GoForAssassinate(p);
                                                        break;
                                                    }
                                                    else if (firstHalfPerson != null &&
                                                             !firstHalfPerson.HasLeadingArmy &&
                                                             p.BelongedFaction == null &&
                                                             firstHalfPerson.CanConvinceChance(p) <= 10 &&
                                                             p.Sex != firstHalfPerson.BelongedFaction.Leader.Sex)
                                                    {
                                                        firstHalfPerson.OutsideDestination = target.ArchitectureArea.Centre;
                                                        firstHalfPerson.GoForAssassinate(p);
                                                        break;
                                                    }
                                                    else if (firstHalfPerson != null && !firstHalfPerson.HasLeadingArmy &&
                                                           firstHalfPerson.NonFightingNumber > firstHalfPerson.FightingNumber &&
                                                            firstHalfPerson.FightingNumber < 350 && firstHalfPerson != this.BelongedFaction.Leader &&
                                                            firstHalfPerson.AssassinateAbility > targetDef * 2 &&
                                                           (firstHalfPerson != firstHalfPerson.BelongedFaction.Leader || firstHalfPerson.ImmunityOfCaptive)
                                                            && GameObject.GetChance(100 - target.captureChance * (target.BelongedFaction != null && firstHalfPerson.Sex != target.BelongedFaction.Leader.Sex ? 2 : 1)))
                                                    {
                                                        firstHalfPerson.OutsideDestination = target.ArchitectureArea.Centre;
                                                        firstHalfPerson.GoForAssassinate(p);
                                                        break;
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }

                }
            }

            var toRemove = new List<Information>();
            int dayCost = InformationDayCost;

            foreach (var information in Informations)
            {
                var stop = true;
                var daysStarted = information.DaysStarted;
                var points = information.Area.Area;

                if (daysStarted <= 3 * Session.Parameters.DayInTurn)
                {
                    stop = false;
                }
                else if (daysStarted < GameObject.Random(10) + 30 && IsFundIncomeEnough && IsFundEnough && dayCost < 500)
                {
                    foreach (var point in points)
                    {
                        var architecture = Session.Current.Scenario.GetArchitectureByPosition(point);
                        if (architecture != null && !IsFriendly(architecture.BelongedFaction))
                        {
                            stop = false;
                            break;
                        }
                    }
                }

                if (stop)
                {
                    var hasEnemy = false;
                    var hasOwn = false;
                    foreach (var point in points)
                    {
                        var troop = Session.Current.Scenario.GetTroopByPosition(point);

                        if (troop != null && !IsFriendly(troop.BelongedFaction))
                        {
                            hasEnemy = true;
                        }
                        if (troop != null && troop.BelongedFaction == BelongedFaction)
                        {
                            hasOwn = true;
                        }
                        if (hasEnemy && hasOwn)
                        {
                            stop = false;
                            break;
                        }
                    }
                }

                if (stop && PlanArchitecture != null)
                {
                    foreach (var point in points)
                    {
                        var architecture = Session.Current.Scenario.GetArchitectureByPosition(point);
                        if (architecture == PlanArchitecture)
                        {
                            stop = false;
                            break;
                        }
                    }
                }

                if (!stop)
                {
                    foreach (var othreInfo in Informations)
                    {
                        if (information == othreInfo) continue;

                        if (othreInfo.Position == information.Position && othreInfo.Radius >= information.Radius && othreInfo.DayCost < information.DayCost)
                        {
                            stop = true;
                            break;
                        }
                    }
                }

                if (stop)
                {
                    toRemove.Add(information);
                    dayCost -= information.DayCost;
                }
            }
            RemoveInformations(toRemove);
        }

        /// <summary>
        /// 移除情报
        /// </summary>
        /// <param name="informations"></param>
        private void RemoveInformations(List<Information> informations)
        {
            foreach (var information in informations)
            {
                information.Purify();
                RemoveInformation(information);
                Session.Current.Scenario.Informations.Remove(information.ID);
            }
        }

        public bool IsArchitectureHostileWithoutTruce(Architecture architecture)
        {
            if (!IsArchitectureHostile(architecture)) return false;

            if (Session.Current.Scenario.TryGetDiplomaticRelation(BelongedFaction.ID, architecture.BelongedFaction.ID, out var relation))
            {
                if (relation.IsAlliance || relation.IsNonAggression || relation.AllowsMilitaryPassage || relation.HasVassal)
                {
                    return false;
                }
                return relation.Truce <= 60;
            }

            return true;
        }

        public bool IsArchitectureHostile(Architecture a)
        {
            if (a.BelongedFaction == null || this.BelongedFaction == null) return false;
            int n = (Session.Current.Scenario.GetDiplomaticRelation(this.BelongedFaction.ID, a.BelongedFaction.ID) + a.BelongedFaction.ArchitectureTotalSize) - this.BelongedFaction.ArchitectureTotalSize;
            return n < 0;
        }

        public bool IsArchitectureCriticalHostile(Architecture a)
        {
            if (a.BelongedFaction == null || this.BelongedFaction == null) return false;
            int n = (Session.Current.Scenario.GetDiplomaticRelation(this.BelongedFaction.ID, a.BelongedFaction.ID) + a.BelongedFaction.ArchitectureTotalSize) - this.BelongedFaction.ArchitectureTotalSize;
            return n < -200;
        }

        public int ActiveMaxEnemyScale
        {
            get
            {
                int maxScale = 0;
                if (BelongedFaction == null) return 0;
                foreach (LinkNode i in this.AIAllLinkNodes.Values)
                {
                    if (i.Level > 1) break;
                    if (this.IsArchitectureHostileWithoutTruce(i.A))
                    {
                        int s = i.A.ArmyScale;
                        if (s > maxScale)
                        {
                            maxScale = s;
                        }
                    }
                }
                return maxScale;
            }
        }

        public int ActiveTotalEnemyScale
        {
            get
            {
                int totalScale = 0;
                if (BelongedFaction == null) return 0;
                foreach (LinkNode i in this.AIAllLinkNodes.Values)
                {
                    if (i.Level > 1) break;
                    if (this.IsArchitectureHostileWithoutTruce(i.A))
                    {
                        totalScale += i.A.ArmyScale;
                    }
                }
                return totalScale;
            }
        }

        public int HostileScale
        {
            get
            {
                int activeResult = 0;
                int trucedResult = 0;
                if (BelongedFaction == null) return 0;
                foreach (LinkNode i in this.AIAllLinkNodes.Values)
                {
                    if (i.Level > 1) break;
                    if (!this.IsArchitectureHostile(i.A)) continue;

                    if (this.IsArchitectureHostileWithoutTruce(i.A))
                    {
                        activeResult += i.A.ArmyScale;
                    }
                    else
                    {
                        int truce = Session.Current.Scenario.GetDiplomaticRelationTruce(BelongedFaction.ID, i.A.BelongedFaction.ID);
                        if (truce > 0 && truce <= 120)
                        {
                            trucedResult += i.A.ArmyScale / 4;
                        }
                    }
                }
                if (HasHostileTroopsInView())
                {
                    foreach (var troop in GetHostileTroopsInView())
                    {
                        if (troop?.Army != null)
                        {
                            activeResult += troop.Army.Scales;
                        }
                    }
                }
                return activeResult * 2 + trucedResult;
            }
        }

        public int OrientationScale
        {
            get
            {
                int result = 0;
                foreach (LinkNode i in this.AIAllLinkNodes.Values)
                {
                    if (this.BelongedSection.OrientationFaction == i.A.BelongedFaction && i.Level <= 1)
                    {
                        result += i.A.ArmyScale;
                    }
                }
                return result * 2;
            }
        }

        private List<Person> GetFirstHalfPersonList(IComparer<Person> comparer)
        {
            var result = new List<Person>();

            var personCount = Persons.Count;

            if (personCount <= 0) return result;

            foreach (Person person in Persons)
            {
                result.Add(person);
            }

            if (personCount <= 1) return result;

            result.Sort(comparer);
            int half = personCount / 2;

            return result.GetRange(0, half);
        }

        private void AIAutoSearch()
        {
            if (HasHostileTroopsInView()) return;

            foreach (var person in GetPersonsExcludeNvGuan())
            {
                if (person.WorkKind == ArchitectureWorkKind.无 && person.Tiredness <= 0)
                {
                    person.GoForSearch();
                }
            }
        }
        /*
        private void AIAutoZhaoXian()
        {
            if (Session.Current.Scenario.IsPlayer(this.BelongedFaction))
            {


                    if (GameObject.Chance(10)  && !this.HasEnoughPeople && this.AutoCreatePersonAvail())
                    {
                        this.AutoCreatePerson();
                    }

            }
        }*/

        public void AICampaign()
        {
            this.DefensiveCampaign(null);
            this.OffensiveCampaign();
        }

        private Point? GetRandomStartingPosition(Troop troop)
        {
            var points = new List<Point>();
            var allAvailableArea = GetAllAvailableArea();
            
            foreach (var point in allAvailableArea.Area)
            {
                if ((Session.Current.Scenario.GetArchitectureByPosition(point) == this && Session.Current.Scenario.GetTroopByPosition(point) == null) || troop.IsMovableOnPosition(point))
                {
                    points.Add(point);
                }
            }

            return points.Count == 0 ? null : StaticMethods.GetRandomItem(points);
        }

        private Point? GetRandomStartingPosition(Military military)
        {
            var allAvailableArea = GetAllAvailableArea();
            military.ModifyAreaByTerrainAdaptablity(allAvailableArea);

            var points = allAvailableArea.Area;

            return  points.Count == 0 ? null : StaticMethods.GetRandomItem(points);
        }

        /*
        public Troop BuildTransportTroop(Architecture destination, Military military, int food, int fund)
        {
            Troop troop;
            int min = int.MaxValue;
            PersonList leader = new PersonList();
            foreach (Person p in this.Persons)
            {
                if (p.Merit < min && p.Tiredness < 30 && p.InjureRate >= 1 && p.Loyalty > 80 &&
                    (this.HasHostileTroopsInView() || isPersonAllowedIntoTroop(p, military, false)))
                {
                    leader.Clear();
                    leader.Add(p);
                    min = p.Merit;
                }
            }
            if (leader.Count <= 0) return null;
            troop = Troop.CreateSimulateTroop(leader, military, this.Position);
            Point? nullable = this.GetRandomStartingPosition(troop);
            if (!nullable.HasValue)
            {
                return null;
            }
            troop.Destroy(true, false);
            troop = this.CreateTroop(leader, leader[0] as Person, military, food, nullable.Value);
            troop.WillArchitecture = destination;
            troop.zijin = fund;
            this.Fund -= fund;
            Legion legion = this.BelongedFaction.GetLegion(destination);
            if (legion == null)
            {
                legion = this.CreateOffensiveLegion(destination);
            }
            legion.AddTroop(troop);
            this.PostCreateTroop(troop, false);
            return troop;
        }
        */

        private void GetEnemyLandUnitMix(out int enemyInf, out int enemyCav, out int enemyBow)
        {
            enemyInf = 0;
            enemyCav = 0;
            enemyBow = 0;
            if (this.BelongedFaction == null) return;

            bool sampledDirect = false;
            if (this.AIAllLinkNodes != null)
            {
                foreach (var node in this.AIAllLinkNodes.Values)
                {
                    if (node == null || node.Level != 1 || node.A == null) continue;
                    var ef = node.A.BelongedFaction;
                    if (ef == null || ef == this.BelongedFaction || this.BelongedFaction.IsFriendly(ef)) continue;
                    sampledDirect = true;
                    foreach (var m in node.A.Militaries)
                    {
                        if (m?.Kind == null) continue;
                        switch (m.Kind.Type)
                        {
                            case MilitaryType.Infantry: enemyInf += m.Quantity; break;
                            case MilitaryType.Cavalry: enemyCav += m.Quantity; break;
                            case MilitaryType.Crossbow: enemyBow += m.Quantity; break;
                        }
                    }
                }
            }

            // 后方大城无直接敌邻时，参考本势力主要敌对势力的前线兵种结构
            if (!sampledDirect && this.BelongedFaction.MainEnemyFaction != null)
            {
                var mainEnemy = this.BelongedFaction.MainEnemyFaction;
                int sampledArchs = 0;
                foreach (var arch in mainEnemy.Architectures)
                {
                    if (arch == null || !arch.IsActiveFrontLine) continue;
                    sampledArchs++;
                    foreach (var m in arch.Militaries)
                    {
                        if (m?.Kind == null) continue;
                        switch (m.Kind.Type)
                        {
                            case MilitaryType.Infantry: enemyInf += m.Quantity; break;
                            case MilitaryType.Cavalry: enemyCav += m.Quantity; break;
                            case MilitaryType.Crossbow: enemyBow += m.Quantity; break;
                        }
                    }
                    if (sampledArchs >= 4) break;
                }
            }
        }

        private float GetUnitKindMatchAndCounterMultiplier(MilitaryKind mk, Person preferredLeader, int enemyInf, int enemyCav, int enemyBow, int ownInf, int ownCav, int ownBow, int ownSiege)
        {
            if (mk == null) return 1f;
            float mult = 1f;

            // 1. 武将特长/兵种称号匹配
            if (preferredLeader != null)
            {
                if (preferredLeader.HasMilitaryKindTitle(mk) || preferredLeader.UniqueMilitaryKinds.Contains(mk))
                {
                    mult *= 2.2f;
                }
                else if (preferredLeader.HasMilitaryTypeTitle(mk.Type))
                {
                    mult *= 1.5f;
                }

                if (mk.Type == MilitaryType.Cavalry && preferredLeader.Strength >= 80) mult *= 1.15f;
                else if (mk.Type == MilitaryType.Crossbow && (preferredLeader.Intelligence >= 75 || preferredLeader.Command >= 80)) mult *= 1.10f;
                else if (mk.Type == MilitaryType.Infantry && preferredLeader.Command >= 80) mult *= 1.10f;
            }
            else
            {
                int kindSpecialists = 0;
                int typeSpecialists = 0;
                bool hasUniqueOwner = false;
                var stationed = this.GetPersonsExcludeNvGuan();
                for (int i = 0; i < stationed.Count; i++)
                {
                    var p = stationed[i];
                    if (p == null || p.LocationTroop != null) continue;
                    if (p.Command < 60 && p.Strength < 60 && p.Intelligence < 75 && !p.HasLeaderValidTitle) continue;
                    if (p.UniqueMilitaryKinds.Contains(mk)) hasUniqueOwner = true;
                    if (p.HasMilitaryKindTitle(mk)) kindSpecialists++;
                    else if (p.HasMilitaryTypeTitle(mk.Type)) typeSpecialists++;
                }

                int existingSameKind = 0;
                int existingSameType = 0;
                foreach (var m in this.Militaries)
                {
                    if (m?.Kind == null) continue;
                    if (m.Kind.ID == mk.ID) existingSameKind++;
                    if (m.Kind.Type == mk.Type) existingSameType++;
                }

                if (hasUniqueOwner && existingSameKind == 0) mult *= 2.0f;
                else if (kindSpecialists > existingSameKind) mult *= 1.75f;
                else if (kindSpecialists > 0) mult *= 1.25f;
                else if (typeSpecialists > existingSameType) mult *= 1.35f;
                else if (typeSpecialists > 0) mult *= 1.15f;
            }

            // 2. 针对邻近敌军（或主攻方向）兵种构成的克制加权
            int enemyTotal = enemyInf + enemyCav + enemyBow;
            if (enemyTotal >= 20000)
            {
                float infRatio = (float)enemyInf / enemyTotal;
                float cavRatio = (float)enemyCav / enemyTotal;
                float bowRatio = (float)enemyBow / enemyTotal;

                if (infRatio >= 0.50f)
                {
                    if (mk.Type == MilitaryType.Crossbow) mult *= 1.30f;
                    else if (mk.Type == MilitaryType.SiegeEquipment) mult *= 1.15f;
                }
                if (cavRatio >= 0.35f)
                {
                    if (mk.Type == MilitaryType.Infantry) mult *= 1.30f;
                    else if (mk.Type == MilitaryType.Crossbow) mult *= 1.15f;
                }
                if (bowRatio >= 0.35f)
                {
                    if (mk.Type == MilitaryType.Cavalry) mult *= 1.30f;
                    else if (mk.Type == MilitaryType.Infantry) mult *= 1.10f;
                }
            }

            // 3. 本城陆军合成编成兜底：避免全纯一兵种或器械过剩，并结合邻敌城耐久决定工兵营需求
            int ownLandTotal = ownInf + ownCav + ownBow + ownSiege;
            int desiredSiege = GetDesiredAISiegeCount();
            int maxEnemyEndurance = GetMaxAdjacentHostileEndurance();
            if (mk.Type == MilitaryType.SiegeEquipment)
            {
                if (ownSiege < desiredSiege && maxEnemyEndurance >= 550)
                {
                    mult *= 1.65f;
                }
                else if (ownSiege >= desiredSiege)
                {
                    mult *= 0.25f;
                }
            }
            else if (ownLandTotal >= 3 && mk.Type != MilitaryType.Navy)
            {
                if (mk.Type == MilitaryType.Infantry && ownInf == 0) mult *= 1.40f;
                else if (mk.Type == MilitaryType.Crossbow && ownBow == 0) mult *= 1.35f;
                else if (mk.Type == MilitaryType.Cavalry && ownCav == 0 && ownLandTotal >= 4) mult *= 1.20f;
            }

            return mult;
        }

        /// <summary>
        /// 获取本城计划进攻目标及直连邻接敌城中的最高城防耐久（用于决定是否需要针对性编组工兵营/破城器械）
        /// </summary>
        private int GetMaxAdjacentHostileEndurance()
        {
            int maxEnd = 0;
            if (PlanArchitecture != null && PlanArchitecture.BelongedFaction != null && !IsFriendly(PlanArchitecture.BelongedFaction))
            {
                maxEnd = Math.Max(maxEnd, PlanArchitecture.Endurance);
            }
            foreach (LinkNode node in AIAllLinkNodes.Values)
            {
                if (node.Level > 1) break;
                var a = node.A;
                if (a == null || a.BelongedFaction == null || IsFriendly(a.BelongedFaction)) continue;
                if (a.Endurance > maxEnd)
                {
                    maxEnd = a.Endurance;
                }
            }
            return maxEnd;
        }

        /// <summary>
        /// 判定本势力当前是否具备战地打造至少一种攻城器械（冲车/井栏/投石/霹雳车）的技术或科技条件
        /// </summary>
        private bool CanFactionConstructSiegeEngine()
        {
            if (BelongedFaction == null) return false;
            if (BelongedFaction.HasTechnique(33) || BelongedFaction.HasTechnique(35) || BelongedFaction.HasTechnique(37))
            {
                return true;
            }
            if (Technology >= 200) return true;
            foreach (var a in BelongedFaction.Architectures)
            {
                if (a != null && a.Technology >= 200) return true;
            }
            return false;
        }

        /// <summary>
        /// 因地制宜计算本城应保有的攻城器械/工兵营编制数：
        /// - 直面高耐久城防（城墙/名城/雄关，耐久≥550）的前线城池只要有 2 队以上战斗主力就优先配 1 队（耐久≥1100 且主力≥5 队可配 2 队）；
        /// - 面对普通敌城仅在主力≥4 队时按需配 1 队；
        /// - 安全后方城池不盲目按比例堆砌工兵营（仅器械坊重镇在主力≥4 队时可备 1 队供前调）。
        /// </summary>
        private int GetDesiredAISiegeCount()
        {
            if (BelongedFaction == null || !CanFactionConstructSiegeEngine()) return 0;

            int combatLandCount = 0;
            foreach (var m in Militaries)
            {
                if (m?.Kind == null || m.IsTransport) continue;
                if (m.Kind.Type != MilitaryType.Navy && m.Kind.Type != MilitaryType.SiegeEquipment)
                {
                    combatLandCount++;
                }
            }

            int maxEnemyEndurance = GetMaxAdjacentHostileEndurance();
            bool isFront = IsActiveFrontLine || FrontLine || HostileLine || PotentialFrontLine || PlanArchitecture != null;

            if (maxEnemyEndurance >= 1100)
            {
                if (combatLandCount >= 5) return 2;
                if (combatLandCount >= 2) return 1;
                return 0;
            }
            if (maxEnemyEndurance >= 550)
            {
                return combatLandCount >= 2 ? 1 : 0;
            }
            if (isFront)
            {
                if (maxEnemyEndurance >= 320)
                {
                    return combatLandCount >= 4 ? 1 : 0;
                }
                return combatLandCount >= 6 ? 1 : 0;
            }

            // 安全后方仅在建有器械坊类设施且已有一定驻军时预备 1 队工兵营供前线调拨
            return (SiegeTrainingFacilityRate > 0f && combatLandCount >= 4) ? 1 : 0;
        }

        /// <summary>
        /// 本城是否直面高耐久敌城且当前缺乏攻城工兵营
        /// </summary>
        private bool NeedsSiegeForAdjacentEnemy()
        {
            if (GetMaxAdjacentHostileEndurance() < 550 || !CanFactionConstructSiegeEngine()) return false;
            int ownSiege = 0;
            foreach (var m in Militaries)
            {
                if (m?.Kind != null && m.Kind.Type == MilitaryType.SiegeEquipment) ownSiege++;
            }
            return ownSiege < GetDesiredAISiegeCount();
        }

        private void AIMilitary()
        {
            var levelUpList = GetLevelUpMilitaryList();
            if (levelUpList.Count > 0)
            {
                GetEnemyLandUnitMix(out int enemyInf, out int enemyCav, out int enemyBow);
                int ownInf = 0, ownCav = 0, ownBow = 0, ownSiege = 0;
                foreach (var m in this.Militaries)
                {
                    if (m?.Kind == null) continue;
                    switch (m.Kind.Type)
                    {
                        case MilitaryType.Infantry: ownInf++; break;
                        case MilitaryType.Cavalry: ownCav++; break;
                        case MilitaryType.Crossbow: ownBow++; break;
                        case MilitaryType.SiegeEquipment: ownSiege++; break;
                    }
                }

                foreach (var military in levelUpList)
                {
                    List<MilitaryKind> candidates = military.Kind.GetLevelUpKinds(this);
                    Dictionary<MilitaryKind, float> upgradable = new Dictionary<MilitaryKind, float>();
                    foreach (MilitaryKind mk in candidates)
                    {
                        if (military.Kind.LevelUpAvail(this) && mk.CheckConditions(this))
                        {
                            float weight = 1;
                            foreach (KeyValuePair<Condition, float> c in mk.AIUpgradeArchitectureConditionWeight)
                            {
                                if (c.Key.CheckCondition(this))
                                {
                                    weight *= c.Value;
                                }
                            }
                            if (military.Leader != null)
                            {
                                foreach (KeyValuePair<Condition, float> c in mk.AIUpgradeLeaderConditionWeight)
                                {
                                    if (c.Key.CheckCondition(military.Leader))
                                    {
                                        weight *= c.Value;
                                    }
                                }
                            }
                            weight *= Math.Max(1, mk.Merit);
                            weight *= GetUnitKindMatchAndCounterMultiplier(mk, military.Leader, enemyInf, enemyCav, enemyBow, ownInf, ownCav, ownBow, ownSiege);
                            upgradable.Add(mk, weight);
                        }
                    }

                    if (upgradable.Count > 0)
                    {
                        this.LevelUpMilitary(military, GameObject.WeightedRandom(upgradable));
                    }
                }
            }

            bool merged = false;

            var mergerMilitaries = GetMergeMilitaryList();
            mergerMilitaries.Sort((a, b) =>
            {
                int cmp = b.Experience.CompareTo(a.Experience);
                if (cmp != 0) return cmp;
                cmp = b.LeaderFightingForce.CompareTo(a.LeaderFightingForce);
                if (cmp != 0) return cmp;
                return b.Quantity.CompareTo(a.Quantity);
            });
            
            foreach (var military in mergerMilitaries)
            {
                var militaries = GetBeMergedMilitaryList(military);
                militaries.Sort((a, b) =>
                {
                    int cmp = a.Experience.CompareTo(b.Experience);
                    if (cmp != 0) return cmp;
                    cmp = a.LeaderFightingForce.CompareTo(b.LeaderFightingForce);
                    if (cmp != 0) return cmp;
                    return a.Quantity.CompareTo(b.Quantity);
                });

                // 优先完全合并以精简编队数量
                foreach (var otherMilitary in militaries)
                {
                    if (otherMilitary.FollowedLeaderID >= 0 && otherMilitary.FollowedLeaderID != military.FollowedLeaderID) continue;
                    if (otherMilitary.Experience > military.Experience && otherMilitary.Quantity > military.Quantity) continue;

                    int delta = military.Quantity + otherMilitary.Quantity - military.Kind.MaxScale;
                    if (delta > 0) continue;

                    int leaderExperience = otherMilitary.LeaderID == military.LeaderID ? otherMilitary.LeaderExperience : 0;
                    military.IncreaseQuantity(otherMilitary.Quantity, otherMilitary.Morale, otherMilitary.Combativity, otherMilitary.Experience, leaderExperience);

                    otherMilitary.StopRecruitment();
                    RemoveMilitary(otherMilitary);
                    BelongedFaction.RemoveMilitary(otherMilitary);
                    Session.Current.Scenario.Militaries.Remove(otherMilitary.ID);
                    merged = true;
                    break;
                }

                if (merged) break;

                // 无法完全合并时，允许将低经验残队部分并入主力队以先凑出满编
                foreach (var otherMilitary in militaries)
                {
                    if (otherMilitary.Quantity <= 0) continue;
                    if (otherMilitary.FollowedLeaderID >= 0 && otherMilitary.FollowedLeaderID != military.FollowedLeaderID) continue;
                    if (otherMilitary.Experience > military.Experience) continue;

                    int transferQty = Math.Min(otherMilitary.Quantity, military.Kind.MaxScale - military.Quantity);
                    if (transferQty <= 0) continue;

                    int leaderExperience = otherMilitary.LeaderID == military.LeaderID ? otherMilitary.LeaderExperience : 0;
                    military.IncreaseQuantity(transferQty, otherMilitary.Morale, otherMilitary.Combativity, otherMilitary.Experience, leaderExperience);

                    if (transferQty >= otherMilitary.Quantity)
                    {
                        otherMilitary.StopRecruitment();
                        RemoveMilitary(otherMilitary);
                        BelongedFaction.RemoveMilitary(otherMilitary);
                        Session.Current.Scenario.Militaries.Remove(otherMilitary.ID);
                    }
                    else
                    {
                        otherMilitary.DecreaseQuantity(transferQty);
                    }
                    merged = true;
                    break;
                }

                if (merged) break;
            }

            // 汰旧换新：和平期清理无经验残编 T1 杂兵，腾出兵役与名额
            if (!merged
                && BelongedFaction != null
                && !BelongedFaction.IsAlien
                && !Session.Current.Scenario.IsPlayer(BelongedFaction)
                && _architectureKind.HasPopulation
                && !HasHostileTroopsInView()
                && RecentlyAttacked <= 0
                && EffectiveMilitaryCount > 1)
            {
                bool shouldTrimLowTier = HasCreatableEliteMilitaryKind()
                    || EffectiveMilitaryCount >= 3
                    || IsFactionOverMilitaryCap();
                int currentYear = Session.Current.Scenario.Date.Year;

                Military toDisband = null;
                foreach (var military in Militaries)
                {
                    if (!IsBasicLowTierKind(military.Kind)) continue;
                    if (military.Experience > 0 || military.InjuryQuantity > 0) continue;
                    if (military.FollowedLeaderID >= 0 || military.RecruitmentPerson != null) continue;

                    bool staleEmpty = military.Quantity == 0 && military.YearCreated < currentYear;
                    bool lowResidual = shouldTrimLowTier && military.Quantity > 0 && military.Quantity < military.Kind.MaxScale * 0.2f;
                    if (!staleEmpty && !lowResidual) continue;

                    if (toDisband == null || military.Quantity < toDisband.Quantity)
                    {
                        toDisband = military;
                    }
                }

                if (toDisband != null)
                {
                    DisbandMilitary(toDisband);
                }
            }
        }

        public bool CanTransferMilitaryTo(Military military, Architecture destination, bool urgent = false)
        {
            if (military == null || destination == null || destination == this || MilitaryCount == 0) return false;
            if (military.BelongedArchitecture != this) return false;
            if (IsSurrounded() || destination.IsSurrounded()) return false;

            int minScale = urgent ? 4 : 6;
            int minMorale = urgent ? 60 : 75;
            int minCombativity = urgent ? 60 : 75;

            if (military.Scales < minScale
                || military.Morale < minMorale
                || military.Combativity < minCombativity
                || military.InjuryQuantity >= military.Kind.MinScale
                || military.IsFewScaleNeedRetreat
                || !military.Kind.Movable
                || military.IsDeployed
                || TroopDetail.EngineerBlueprint.IsFieldConstructOnlyKind(military.RealKindID)
                || military.Kind.Type == MilitaryType.Navy)
            {
                return false;
            }

            double distance = (double)Session.Current.Scenario.GetDistance(this.ArchitectureArea, destination.ArchitectureArea);
            int fundCost = Math.Max(0, (int)(military.TransferFundCost(distance) * (1 - this.TroopTransportFundRate)));
            int foodCost = Math.Max(0, (int)(military.TransferFoodCost(distance) * (1 - this.TroopTransportFoodRate)));

            return this.Fund >= fundCost && this.Food >= foodCost;
        }

        // 运兵无需武将来运
        public void TransferMilitary(Military military, Architecture destination)
        {
            TryTransferMilitary(military, destination, urgent: false);
        }

        public bool TryTransferMilitary(Military military, Architecture destination, bool urgent = false)
        {
            if (!CanTransferMilitaryTo(military, destination, urgent)) return false;

            double distance = (double)Session.Current.Scenario.GetDistance(this.ArchitectureArea, destination.ArchitectureArea);
            int fundCost = Math.Max(0, (int)(military.TransferFundCost(distance) * (1 - this.TroopTransportFundRate)));
            int foodCost = Math.Max(0, (int)(military.TransferFoodCost(distance) * (1 - this.TroopTransportFoodRate)));
            if (this.Fund < fundCost || this.Food < foodCost) return false;

            this.DecreaseFund(fundCost);
            this.DecreaseFood(foodCost);
            military.StopRecruitment();
            military.StartingArchitecture = this;
            military.TargetArchitecture = destination;
            military.ArrivingDays = Math.Max(1, (int)(military.TransferDays(distance) * (1 - this.TroopTransportDayRate)));
            this.RemoveMilitary(military);
            this.BelongedFaction.TransferingMilitaries.Add(military);

            var persons = new List<Person>();
            var personsExcludeNvGuan = GetPersonsExcludeNvGuan();
            var mayors = BelongedFaction.GetMayors();
            var followedLeader = military.FollowedLeader;
            var leader = military.Leader;

            if (followedLeader != null
                && personsExcludeNvGuan.Contains(followedLeader)
                && followedLeader.WaitForFeiZi == null
                && followedLeader.LocationTroop == null
                && !mayors.Contains(followedLeader))
            {
                persons.Add(followedLeader);
            }

            if (leader != null
                && leader != followedLeader
                && military.LeaderExperience >= 10
                && (leader.Strength >= 80 || leader.Command >= 80 || leader.HasLeaderValidTitle)
                && personsExcludeNvGuan.Contains(leader)
                && leader.WaitForFeiZi == null
                && leader.LocationTroop == null
                && !mayors.Contains(leader))
            {
                persons.Add(leader);
            }

            foreach (var person in persons)
            {
                person.MoveToArchitecture(destination);
            }

            return true;
        }

        private void AIRecruitment(bool water, bool siege, bool allowBasic = true)
        {
            if (Session.Current.Scenario.IsPlayer(this.BelongedFaction) && this.BelongedSection != null  && this.BelongedSection.AIDetail .AutoRun && !this.BelongedSection.AIDetail.AllowNewMilitary) return;

            if (this.Population > 0 && (this.IsFundEnough || this.HasHostileTroopsInView()))
            {
                MilitaryKind current;

                Dictionary<MilitaryKind, float> list = new Dictionary<MilitaryKind, float>();
                var list2 = new List<MilitaryKind>();
                Dictionary<MilitaryKind, float> allMilitaries = new Dictionary<MilitaryKind, float>();
                var allMilitaries2 = new List<MilitaryKind>();

                int reservedTechFund = this.RecentlyAttacked > 0 || this.HasHostileTroopsInView() ? 0 : GetReservedPlanTechniqueFund();
                int reservedTributeFund = this.RecentlyAttacked > 0 || this.HasHostileTroopsInView() ? 0 : this.ExpectedTributeExpense;
                int reservedCreateFloor = reservedTechFund + reservedTributeFund;
                var newMilitaryKinds = GetNewMilitaryKinds();

                GetEnemyLandUnitMix(out int enemyInf, out int enemyCav, out int enemyBow);
                int ownInf = 0, ownCav = 0, ownBow = 0, ownSiege = 0;
                foreach (var m in this.Militaries)
                {
                    if (m?.Kind == null) continue;
                    switch (m.Kind.Type)
                    {
                        case MilitaryType.Infantry: ownInf++; break;
                        case MilitaryType.Cavalry: ownCav++; break;
                        case MilitaryType.Crossbow: ownBow++; break;
                        case MilitaryType.SiegeEquipment: ownSiege++; break;
                    }
                }

                var milCfg = FactionScaleHelper.MilitaryAI;
                bool hasHighTierPreferred = false;
                foreach (var mk in newMilitaryKinds.Values)
                {
                    if (mk.IsTransport) continue;
                    if (mk.Type == MilitaryType.Navy && this.AIWaterLinks.Count == 0) continue;
                    if (mk.Type != MilitaryType.Navy && this.AILandLinks.Count == 0) continue;
                    if (reservedCreateFloor > 0 && this.Fund - (int)(mk.CreateCost * mk.GetRateOfNewMilitary(this)) < reservedCreateFloor) continue;
                    bool matchesFilter = ((water && mk.Type == MilitaryType.Navy) || (!water && mk.Type != MilitaryType.Navy))
                        && ((siege && mk.Type == MilitaryType.SiegeEquipment) || (!siege && mk.Type != MilitaryType.SiegeEquipment));
                    if (matchesFilter && mk.Merit >= milCfg.HighTierMeritThreshold)
                    {
                        hasHighTierPreferred = true;
                        break;
                    }
                }

                foreach (var mk in newMilitaryKinds.Values)
                {
                    current = mk;
                    if (current.IsTransport) continue;
                    if (!allowBasic && IsBasicLowTierKind(current)) continue;
                    if (current.Type == MilitaryType.Navy && this.AIWaterLinks.Count == 0) continue;
                    if (current.Type != MilitaryType.Navy && this.AILandLinks.Count == 0) continue;
                    if (reservedCreateFloor > 0 && this.Fund - (int)(current.CreateCost * current.GetRateOfNewMilitary(this)) < reservedCreateFloor) continue;

                    float weight = 1;
                    foreach (KeyValuePair<Condition, float> c in current.AICreateArchitectureConditionWeight)
                    {
                        if (c.Key.CheckCondition(this))
                        {
                            weight *= c.Value;
                        }
                    }
                    weight *= (float)Math.Pow(Math.Max(1, current.Merit), Math.Clamp(milCfg.MilitaryMeritWeightExponent, 0.5f, 3.0f));
                    if (hasHighTierPreferred && IsBasicLowTierKind(current))
                    {
                        weight *= Math.Clamp(milCfg.BasicUnitWeightPenaltyWhenHighTierAvail, 0.05f, 1.0f);
                    }
                    weight *= GetUnitKindMatchAndCounterMultiplier(current, null, enemyInf, enemyCav, enemyBow, ownInf, ownCav, ownBow, ownSiege);

                    if (((water && current.Type == MilitaryType.Navy) || (!water && current.Type != MilitaryType.Navy))
                        && ((siege && current.Type == MilitaryType.SiegeEquipment) || (!siege && current.Type != MilitaryType.SiegeEquipment)))
                    {
                        list2.Add(current);
                        list[current] = weight;
                    }
                    allMilitaries2.Add(current);
                    allMilitaries[current] = weight;
                }

                if (list.Count > 0)
                {
                    current = GameObject.WeightedRandom(list);
                    this.CreateMilitary(current.findSuccessorCreatable(list2, newMilitaryKinds));
                }
                else if (allMilitaries.Count > 0)
                {
                    current = GameObject.WeightedRandom(allMilitaries);
                    this.CreateMilitary(current.findSuccessorCreatable(allMilitaries2, newMilitaryKinds));
                }
                /*if (GameObject.Chance(90))
                {
                    list.PropertyName = "Merit";
                    list.IsNumber = true;
                    list.ReSort();
                    int maxValue = list.Count / 2;
                    if (list.Count > 1)
                    {
                        for (int i = maxValue; i < list.Count; i++)
                        {
                            if ((list[i] as MilitaryKind).Merit == (list[i - 1] as MilitaryKind).Merit)
                            {
                                maxValue++;
                            }
                        }
                    }
                    current = list[GameObject.Random(maxValue)] as MilitaryKind;
                    if ((!this.ValueWater || (current.Type == MilitaryType.Navy)) || GameObject.Chance(20))
                    {
                        this.CreateMilitary(current);
                    }
                }
                else
                {
                    current = list[GameObject.Random(list.Count)] as MilitaryKind;
                    if ((!this.ValueWater || (current.Type == MilitaryType.Navy)) || GameObject.Chance(20))
                    {
                        this.CreateMilitary(current);
                    }
                }*/
            }
        }



        public bool CompletelyDeveloped
        {
            get
            {
                return (this.Agriculture >= this.AgricultureCeiling && this.Commerce >= this.CommerceCeiling && this.Technology >= this.TechnologyCeiling &&
                    this.Domination >= this.DominationCeiling && this.Endurance >= this.EnduranceCeiling && this.Morale >= this.MoraleCeiling);
            }
        }



        private void AITrade()
        {
            if ((Session.Current.Scenario.Date.Day % Session.Parameters.AITradePeriod) <= Session.Current.Scenario.Parameters.DayInTurn)
            {
                GameSeason season = Session.Current.Scenario.Date.Season;
                bool isHarvestSeason = season == GameSeason.Summer || season == GameSeason.Autumn;
                bool isLeanSeason = season == GameSeason.Winter || season == GameSeason.Spring;
                bool traded = false;

                if (this.BuyFoodAvail())
                {
                    int buyMultiple = Math.Max(1, this.CurrentBuyFoodMultiple);
                    int maxBuyableFund = this.Food < this.FoodCeiling
                        ? (int)Math.Clamp(((long)this.FoodCeiling - this.Food) / buyMultiple, 0L, int.MaxValue)
                        : 0;

                    int spendFund = 0;
                    if (!this.IsFoodEnough && this.Fund > this.EnoughFund * 2)
                    {
                        spendFund = Math.Min(this.Fund - this.EnoughFund * 2, maxBuyableFund);
                    }
                    else if (isHarvestSeason && !this.IsFoodAbundant && this.Fund > this.AbundantFund * 2)
                    {
                        spendFund = Math.Min(this.Fund - this.AbundantFund * 2, maxBuyableFund);
                    }
                    else if (isHarvestSeason && this.Fund >= this.FundCeiling / 2 && this.Food < this.FoodCeiling / 2)
                    {
                        spendFund = Math.Min(this.Fund - this.FundCeiling / 2, maxBuyableFund);
                    }

                    if (spendFund > 0
                        && BelongedFaction != null
                        && BelongedFaction.PlanExpandArchitecture == this
                        && CanExpandExceptFund())
                    {
                        spendFund = Math.Min(spendFund, Math.Max(0, this.Fund - this.ExpandFund()));
                    }

                    if (spendFund > 0)
                    {
                        this.BuyFood(spendFund);
                        traded = true;
                    }
                }

                if (!traded && this.SellFoodAvail())
                {
                    var econCfg = FactionScaleHelper.EconomyAI;
                    int sellDivisor = Math.Max(1, this.CurrentSellFoodDivisor);
                    int sellFood = 0;

                    int emergencyFundTrigger = Math.Max(300, (int)(this.EnoughFund * Math.Clamp(econCfg.EmergencyFoodSaleTriggerRatio, 0.1f, 1.0f)));
                    if (this.Fund < emergencyFundTrigger && this.Food > this.EnoughFood * 2)
                    {
                        // 仅当现金真跌破紧急底线才卖粮救急，且单次最多动用少量超额余粮，避免按 230:1 贱卖数百万粮草
                        int targetFund = (int)Math.Ceiling(this.EnoughFund * econCfg.EmergencyFoodSaleFundBufferRatio);
                        int needFund = Math.Max(1, targetFund - this.Fund);
                        long neededFood = (long)needFund * sellDivisor;
                        long maxAvail = Math.Max(0L, (long)this.Food - (long)this.EnoughFood * 2L);
                        long cappedAvail = Math.Max(sellDivisor, (long)(maxAvail * Math.Clamp(econCfg.EmergencyFoodSaleMaxSurplusShare, 0.05f, 1.0f)));
                        sellFood = (int)Math.Min(Math.Min(maxAvail, cappedAvail), Math.Min(neededFood, int.MaxValue));
                    }
                    else if (isLeanSeason && !this.IsFundAbundant && this.Food > this.AbundantFood * 2)
                    {
                        int needFund = Math.Max(0, this.AbundantFund - this.Fund);
                        long neededFood = (long)needFund * sellDivisor;
                        long surplus = Math.Max(0L, (long)this.Food - (long)this.AbundantFood * 2L);
                        long cappedSurplus = (long)(surplus * Math.Clamp(econCfg.LeanSeasonFoodSaleMaxShare, 0.05f, 1.0f));
                        sellFood = (int)Math.Min(cappedSurplus, Math.Min(neededFood, int.MaxValue));
                    }
                    else if (isLeanSeason && this.Fund < this.FundCeiling / 2 && this.Food >= this.FoodCeiling / 2)
                    {
                        long surplus = Math.Max(0L, (long)this.Food - this.FoodCeiling / 2L);
                        sellFood = (int)Math.Min((long)(surplus * Math.Clamp(econCfg.LeanSeasonFoodSaleMaxShare, 0.05f, 1.0f)), int.MaxValue);
                    }
                    else if (this.Food > this.FoodCeiling && this.Food > this.AbundantFood * 2)
                    {
                        sellFood = Math.Min(this.Food - this.FoodCeiling, this.Food - this.AbundantFood * 2);
                    }

                    if (sellFood >= sellDivisor)
                    {
                        this.SellFood(sellFood);
                    }
                }
            }
        }

        private void AITreasure()
        {
            if (GameObject.GetChance(Session.Parameters.AITreasureChance) && !Session.Current.Scenario.IsPlayer(this.BelongedFaction))
            {
                /*if (this.HasTreasureToConfiscate())
                {
                    foreach (Person person in this.Persons.GetList())
                    {
                        if (((person != this.BelongedFaction.Leader) && (person.TreasureCount > 0)) && ((person.TreasureCount > Session.Parameters.AITreasureCountMax) ||
                            ((((person.PersonalTitle == null) && GameObject.Chance(50)) || (((person.PersonalTitle != null) && (person.PersonalTitle.Level * Session.Parameters.AITreasureCountCappedTitleLevelMultiply + Session.Parameters.AITreasureCountCappedTitleLevelAdd <= person.TreasureCount)) && GameObject.Chance(25)))
                            && ((person.CombatTitle == null) || (((person.CombatTitle != null) && (person.CombatTitle.Level * Session.Parameters.AITreasureCountCappedTitleLevelMultiply + Session.Parameters.AITreasureCountCappedTitleLevelAdd <= person.TreasureCount)) && GameObject.Chance(50))))))
                        {
                            foreach (Treasure treasure in person.Treasures.GetRandomList())
                            {
                                person.ConfiscatedTreasure(treasure);
                                this.BelongedFaction.Leader.ReceiveTreasure(treasure);
                                break;
                            }
                        }
                    }
                }*/
                if (((this.BelongedFaction.Leader != null) && (this.BelongedFaction.Leader.TreasureCount > Session.Parameters.AITreasureCountMax)) && this.HasTreasureToAward())
                {
                    var list = Persons.ToList();
                    list.Sort((a, b) => b.FightingForce.CompareTo(a.FightingForce));

                    float mulitply = Session.Parameters.AITreasureCountCappedTitleLevelMultiply;
                    float add = Session.Parameters.AITreasureCountCappedTitleLevelAdd;

                    foreach (var person in list)
                    {
                        if (person == BelongedFaction.Leader || person.TreasureCount != 0) continue;

                        if (person.TreasureCount < person.TotalTitleLevel * mulitply + add)
                        {
                            foreach (var treasure in StaticMethods.GetRandomList(BelongedFaction.Leader.Treasures))
                            {
                                if (treasure.Worth < Session.Parameters.AIGiveTreasureMaxWorth)
                                {
                                    BelongedFaction.Leader.LoseTreasure(treasure);
                                    person.AwardedTreasure(treasure);
                                    break;
                                }
                            }
                            return;
                        }
                    }
                }
            }
        }
        /*
        private void AIWork()
        {
            this.AIAutoHire();
            this.StopAllWork();
            if (((this.PlanArchitecture == null) || GameObject.Chance(10)) && this.HasPerson())
            {
                int num;
                this.ReSortAllWeighingList();
                bool isFundAbundant = this.IsFundAbundant;
                if (this.Fund < ((100 * this.AreaCount) + ((30 - Session.Current.Scenario.Date.Day) * this.FacilityMaintenanceCost)))
                {
                    MilitaryList trainingMilitaryList = this.GetTrainingMilitaryList();
                    if (trainingMilitaryList.Count > 0)
                    {
                        trainingMilitaryList.IsNumber = true;
                        trainingMilitaryList.PropertyName = "Weighing";
                        trainingMilitaryList.ReSort();
                        GameObjectList maxObjects = this.trainingPersons.GetMaxObjects(trainingMilitaryList.Count);
                        for (num = 0; num < maxObjects.Count; num++)
                        {
                            this.AddPersonToTrainingWork(maxObjects[num] as Person, trainingMilitaryList[num] as Military);
                        }
                    }
                    int num2 = 0;
                    if ((GameObject.Chance(50) && _architectureKind.HasDomination) && (this.Domination < (this.DominationCeiling * 0.8)))
                    {
                        num2++;
                    }
                    if ((GameObject.Chance(50) && _architectureKind.HasEndurance) && (this.Endurance < (this.EnduranceCeiling * 0.2f)))
                    {
                        num2++;
                    }
                    if ((GameObject.Chance(50) && _architectureKind.HasMorale) && (this.Morale < Session.Parameters.RecruitmentMorale))
                    {
                        num2++;
                    }
                    if (num2 > 0)
                    {
                        for (num = 0; num < (this.Persons.Count - trainingMilitaryList.Count); num += num2)
                        {
                            foreach (Person person in this.dominationPersons)
                            {
                                if (person.WorkKind == ArchitectureWorkKind.无)
                                {
                                    this.AddPersonToDominationWorkingList(person);
                                    break;
                                }
                            }
                            foreach (Person person in this.endurancePersons)
                            {
                                if (person.WorkKind == ArchitectureWorkKind.无)
                                {
                                    this.AddPersonToEnduranceWorkingList(person);
                                    break;
                                }
                            }
                            foreach (Person person in this.moralePersons)
                            {
                                if (person.WorkKind == ArchitectureWorkKind.无)
                                {
                                    this.AddPersonToMoraleWorkingList(person);
                                    break;
                                }
                            }
                        }
                    }
                }
                else if ((GameObject.Chance(20) || !this.HasBuildingRouteway) || this.IsFundEnough)
                {
                    float num3;
                    bool flag2 = this.RecentlyAttacked > 0;
                    WorkRateList list3 = new WorkRateList();
                    if ((flag2 || (this.BelongedFaction.PlanTechniqueArchitecture != this)) || GameObject.Chance(20))
                    {
                        if (!flag2 || !GameObject.Chance(80))
                        {
                            if (_architectureKind.HasAgriculture && (this.Agriculture < this.AgricultureCeiling))
                            {
                                if (this.BelongedSection.AIDetail.ValueAgriculture)
                                {
                                    list3.AddWorkRate(new WorkRate((((float) this.Agriculture) / 4f) / ((float) this.AgricultureCeiling), ArchitectureWorkKind.农业));
                                }
                                else
                                {
                                    list3.AddWorkRate(new WorkRate(((float) this.Agriculture) / ((float) this.AgricultureCeiling), ArchitectureWorkKind.农业));
                                }
                            }
                            if (_architectureKind.HasCommerce && (this.Commerce < this.CommerceCeiling))
                            {
                                if (this.BelongedSection.AIDetail.ValueCommerce)
                                {
                                    list3.AddWorkRate(new WorkRate((((float) this.Commerce) / 4f) / ((float) this.CommerceCeiling), ArchitectureWorkKind.商业));
                                }
                                else
                                {
                                    list3.AddWorkRate(new WorkRate(((float) this.Commerce) / ((float) this.CommerceCeiling), ArchitectureWorkKind.商业));
                                }
                            }
                            if (_architectureKind.HasTechnology && (this.Technology < this.TechnologyCeiling))
                            {
                                if (this.BelongedSection.AIDetail.ValueTechnology || (GameObject.Chance(50) && (this.IsStateAdmin || this.IsRegionCore)))
                                {
                                    list3.AddWorkRate(new WorkRate((((float) this.Technology) / 4f) / ((float) this.TechnologyCeiling), ArchitectureWorkKind.技术));
                                }
                                else
                                {
                                    list3.AddWorkRate(new WorkRate(((float) this.Technology) / ((float) this.TechnologyCeiling), ArchitectureWorkKind.技术));
                                }
                            }
                        }
                        if (_architectureKind.HasDomination && (this.Domination < this.DominationCeiling))
                        {
                            if (this.BelongedSection.AIDetail.ValueDomination)
                            {
                                list3.AddWorkRate(new WorkRate(((((float) this.Domination) / 5f) / 4f) / ((float) this.DominationCeiling), ArchitectureWorkKind.统治));
                            }
                            else
                            {
                                list3.AddWorkRate(new WorkRate((((float) this.Domination) / 5f) / ((float) this.DominationCeiling), ArchitectureWorkKind.统治));
                            }
                        }
                        if (_architectureKind.HasMorale && (this.Morale < this.MoraleCeiling))
                        {
                            if (this.BelongedSection.AIDetail.ValueMorale)
                            {
                                list3.AddWorkRate(new WorkRate((((float) this.Morale) / 4f) / ((float) this.MoraleCeiling), ArchitectureWorkKind.民心));
                            }
                            else
                            {
                                list3.AddWorkRate(new WorkRate(((float) this.Morale) / ((float) this.MoraleCeiling), ArchitectureWorkKind.民心));
                            }
                        }
                        if (_architectureKind.HasEndurance && (this.Endurance < this.EnduranceCeiling))
                        {
                            if (this.BelongedSection.AIDetail.ValueEndurance)
                            {
                                list3.AddWorkRate(new WorkRate((((float) this.Endurance) / 4f) / ((float) this.EnduranceCeiling), ArchitectureWorkKind.耐久));
                            }
                            else
                            {
                                list3.AddWorkRate(new WorkRate(((float) this.Endurance) / ((float) this.EnduranceCeiling), ArchitectureWorkKind.耐久));
                            }
                        }
                    }
                    MilitaryList list4 = this.GetTrainingMilitaryList();
                    if (list4.Count > 0)
                    {
                        if (flag2)
                        {
                            list3.AddWorkRate(new WorkRate(0f, ArchitectureWorkKind.训练));
                        }
                        else
                        {
                            num3 = 0f;
                            foreach (Military military in list4)
                            {
                                num3 += ((float) military.TrainingWeighing) / ((float) military.MaxTrainingWeighing);
                            }
                            num3 /= (float) list4.Count;
                            if (this.BelongedSection.AIDetail.ValueTraining)
                            {
                                list3.AddWorkRate(new WorkRate(num3 / 4f, ArchitectureWorkKind.训练));
                            }
                            else
                            {
                                list3.AddWorkRate(new WorkRate(num3, ArchitectureWorkKind.训练));
                            }
                        }
                    }
                    MilitaryList recruitmentMilitaryList = null;
                    if (((flag2 || (this.BelongedFaction.PlanTechniqueArchitecture != this)) && _architectureKind.HasPopulation) && ((flag2 || (GameObject.Random(GameObject.Square(((int) this.BelongedFaction.Leader.StrategyTendency) + 1)) == 0)) && this.RecruitmentAvail()))
                    {
                        recruitmentMilitaryList = this.GetRecruitmentMilitaryList();
                        if ((this.ArmyScale < this.FewArmyScale) && flag2)
                        {
                            list3.AddWorkRate(new WorkRate(0f, ArchitectureWorkKind.补充));
                        }
                        else if (((this.ArmyScale < this.FewArmyScale) && ((this.BelongedSection.AIDetail.ValueRecruitment && GameObject.Chance(20)) || GameObject.Chance(5))) && this.IsFoodAbundant)
                        {
                            list3.AddWorkRate(new WorkRate(0f, ArchitectureWorkKind.补充));
                        }
                        else if ((((GameObject.Chance(1) || (this.BelongedSection.AIDetail.ValueRecruitment && GameObject.Chance(5))) && ((this.ArmyScale >= this.LargeArmyScale) && this.IsFoodAbundant)) || ((((this.ArmyScale < this.LargeArmyScale) && this.IsFoodEnough) && (((this.IsImportant || (this.AreaCount > 2)) && (this.Population > _architectureKind.PopulationBoundary)) || (((this.AreaCount <= 2) && !this.IsImportant) && (this.Population > (this.RecruitmentPopulationBoundary / 2))))) && ((this.BelongedSection.AIDetail.ValueRecruitment && GameObject.Chance(60)) || GameObject.Chance(15)))) && (GameObject.Random(Enum.GetNames(typeof(PersonStrategyTendency)).Length) >=(int) this.BelongedFaction.Leader.StrategyTendency))
                        {
                            num3 = 0f;
                            foreach (Military military in recruitmentMilitaryList)
                            {
                                num3 += ((float) military.RecruitmentWeighing) / ((float) military.MaxRecruitmentWeighing);
                            }
                            num3 /= (float) recruitmentMilitaryList.Count;
                            if (this.BelongedSection.AIDetail.ValueRecruitment)
                            {
                                list3.AddWorkRate(new WorkRate(num3 / 4f, ArchitectureWorkKind.补充));
                            }
                            else
                            {
                                list3.AddWorkRate(new WorkRate(num3, ArchitectureWorkKind.补充));
                            }
                        }
                    }
                    if (list3.Count > 0)
                    {
                        for (num = 0; num < this.Persons.Count; num += list3.Count)
                        {
                            foreach (WorkRate rate in list3.RateList)
                            {
                                switch (rate.workKind)
                                {
                                    case ArchitectureWorkKind.农业:
                                        foreach (Person person in this.agriculturePersons)
                                        {
                                            if ((person.WorkKind == ArchitectureWorkKind.无) && (isFundAbundant || (person.AgricultureAbility >= (120 + (this.AreaCount * 5)))))
                                            {
                                                this.AddPersonToAgricultureWorkingList(person);
                                                break;
                                            }
                                        }
                                        break;

                                    case ArchitectureWorkKind.商业:
                                        foreach (Person person in this.commercePersons)
                                        {
                                            if ((person.WorkKind == ArchitectureWorkKind.无) && (isFundAbundant || (person.CommerceAbility >= (120 + (this.AreaCount * 5)))))
                                            {
                                                this.AddPersonToCommerceWorkingList(person);
                                                break;
                                            }
                                        }
                                        break;

                                    case ArchitectureWorkKind.技术:
                                        foreach (Person person in this.technologyPersons)
                                        {
                                            if ((person.WorkKind == ArchitectureWorkKind.无) && (isFundAbundant || (person.TechnologyAbility >= (120 + (this.AreaCount * 5)))))
                                            {
                                                this.AddPersonToTechnologyWorkingList(person);
                                                break;
                                            }
                                        }
                                        break;

                                    case ArchitectureWorkKind.统治:
                                        foreach (Person person in this.dominationPersons)
                                        {
                                            if ((person.WorkKind == ArchitectureWorkKind.无) && (isFundAbundant || (person.DominationAbility >= (120 + (this.AreaCount * 5)))))
                                            {
                                                this.AddPersonToDominationWorkingList(person);
                                                break;
                                            }
                                        }
                                        break;

                                    case ArchitectureWorkKind.民心:
                                        foreach (Person person in this.moralePersons)
                                        {
                                            if ((person.WorkKind == ArchitectureWorkKind.无) && (isFundAbundant || (person.MoraleAbility >= (120 + (this.AreaCount * 5)))))
                                            {
                                                this.AddPersonToMoraleWorkingList(person);
                                                break;
                                            }
                                        }
                                        break;

                                    case ArchitectureWorkKind.耐久:
                                        foreach (Person person in this.endurancePersons)
                                        {
                                            if ((person.WorkKind == ArchitectureWorkKind.无) && (isFundAbundant || (person.EnduranceAbility >= (120 + (this.AreaCount * 5)))))
                                            {
                                                this.AddPersonToEnduranceWorkingList(person);
                                                break;
                                            }
                                        }
                                        break;

                                    case ArchitectureWorkKind.训练:
                                        foreach (Person person in this.trainingPersons)
                                        {
                                            if (person.WorkKind == ArchitectureWorkKind.无)
                                            {
                                                foreach (Military military in list4.GetRandomList())
                                                {
                                                    if (military.RecruitmentPersonID < 0)
                                                    {
                                                        this.AddPersonToTrainingWork(person, military);
                                                        break;
                                                    }
                                                }
                                                break;
                                            }
                                        }
                                        break;

                                    case ArchitectureWorkKind.补充:
                                        foreach (Person person in this.recruitmentPersons)
                                        {
                                            if ((person.WorkKind == ArchitectureWorkKind.无) && (isFundAbundant || (person.RecruitmentAbility >= 120)))
                                            {
                                                if (recruitmentMilitaryList != null)
                                                {
                                                    foreach (Military military in recruitmentMilitaryList.GetRandomList())
                                                    {
                                                        if (military.TrainingPersonID < 0)
                                                        {
                                                            this.AddPersonToRecuitmentWork(person, military);
                                                            break;
                                                        }
                                                    }
                                                }
                                                break;
                                            }
                                        }
                                        break;
                                }
                            }
                        }
                    }
                    if (_architectureKind.HasPopulation && (flag2 || (this.BelongedFaction.PlanTechniqueArchitecture != this)))
                    {
                        if (((!flag2 && !this.BelongedSection.AIDetail.ValueNewMilitary) && !GameObject.Chance(10)) || (this.ArmyScale >= this.LargeArmyScale))
                        {
                            MilitaryList list6 = new MilitaryList();
                            foreach (Military military in this.Militaries)
                            {
                                if ((((military.Scales < 15) && (military.Quantity > 0)) && (military.Morale < (military.MoraleCeiling / 2))) && ((military.Kind.PointsPerSoldier <= 1) && (this.BelongedFaction.TechniquePoint > (military.Quantity * (military.Kind.PointsPerSoldier + 1)))))
                                {
                                    list6.Add(military);
                                }
                            }
                            foreach (Military military in list6)
                            {
                                this.DisbandMilitary(military);
                            }
                        }
                        else if (((this.Population > this.RecruitmentPopulationBoundary) || flag2) || ((this.Population >= 10000) && GameObject.Chance(5)))
                        {
                            bool flag3 = true;
                            foreach (Military military in this.Militaries)
                            {
                                if (military.Scales < 15)
                                {
                                    flag3 = false;
                                    break;
                                }
                            }
                            if (flag3)
                            {
                                this.AIRecruitment(false);
                            }
                            else if ((this.ValueWater && !this.HasShuijun()) && this.HasShuijunMilitaryKind())
                            {
                                this.AIRecruitment(true);
                            }
                        }
                    }
                }
            }
        }

        */

        public void AllEnter()
        {
            foreach (Point point in this.GetAllContactArea().Area)
            {
                Troop troopByPosition = Session.Current.Scenario.GetTroopByPosition(point);
                if (((troopByPosition != null) && (troopByPosition.BelongedFaction == this.BelongedFaction)) && troopByPosition.CanMoveAndEnterAnyway())
                {
                    troopByPosition.Enter(this);
                }
            }
        }

        public bool AllEnterAvail()
        {
            foreach (Point point in this.GetAllContactArea().Area)
            {
                Troop troopByPosition = Session.Current.Scenario.GetTroopByPosition(point);
                if (((troopByPosition != null) && (troopByPosition.BelongedFaction == this.BelongedFaction)) && troopByPosition.CanMoveAndEnterAnyway())
                {
                    return true;
                }
            }
            return false;
        }

        public void PurifyFactionInfluences()
        {
            if (BelongedFaction == null) return;

            foreach (var technique in BelongedFaction.AvailableTechniques.Values)
            {
                Influence.PurifyInfluenceList(technique.Influences, this, Applier.Technique, technique.ID);
            }
        }

        public void ApplyFactionInfluences()
        {
            if (BelongedFaction == null) return;

            foreach (var technique in BelongedFaction.AvailableTechniques.Values)
            {
                Influence.ApplyInfluenceList(technique.Influences, this, Applier.Technique, technique.ID);
            }
        }

        public void ApplyInfluences()
        {
            // 兼容旧存档/旧剧本：未显式记录单设施 Enabled 时，免费设施默认启用，收费设施继承旧城池 FacilityEnabled
            foreach (Facility facility in Facilities)
            {
                if (!facility.HasExplicitEnabledState)
                {
                    facility.Enabled = facility.MaintenanceCost <= 0 || this.FacilityEnabled;
                    facility.HasExplicitEnabledState = true;
                }
                else if (facility.MaintenanceCost <= 0)
                {
                    facility.Enabled = true;
                }
            }
            SyncFacilityEnabledFlag();

            Influence.ApplyInfluenceList(Characteristics.Values, this, Applier.Characteristics, 0);
            ApplyFacilityInfluences(false);
        }

        public void ApplyFacilityInfluences(bool skipNoCostFacility)
        {
            foreach (Facility facility in Facilities)
            {
                if (!skipNoCostFacility || facility.MaintenanceCost > 0)
                {
                    if (IsFacilityEffectivelyEnabled(facility))
                    {
                        Influence.ApplyInfluenceList(facility.Influences, this, Applier.Facility, facility.ID);
                    }
                }
            }
        }

        /// <summary>
        /// 获取某种类设施总数
        /// </summary>
        /// <param name="facilityKindId">设施种类Id</param>
        /// <param name="includeBuilding">包含在建设施</param>
        /// <returns></returns>
        public int GetFacilityKindCount(int facilityKindId, bool includeBuilding = true)
        {
            var count = Facilities.Count(x => x.KindID == facilityKindId);

            if (includeBuilding && UpgradingFacilityId < 0 && Session.Current.Scenario.GameCommonData.AllFacilityKindLevels.TryGetValue(BuildingFacility, out var facilityLevel))
            {
                // 原地升级不增加该种类设施数量
                bool isInPlaceUpgrade = facilityLevel.IsUpgrade && FindUpgradeSourceFacility(facilityLevel) != null;
                if (!isInPlaceUpgrade && facilityLevel.KindId == facilityKindId)
                {
                    count += 1;
                }
            }

            return count;
        }

        #region  建筑详情ArchitectureDetail

        public Facility GetFacilityByKindId(int kindId)
        {
            var facility = Facilities.FirstOrDefault(x => x.KindID == kindId);

            return facility;
        }

        /// <summary>
        /// 获取设施列表
        /// </summary>
        /// <param name="kindId"></param>
        /// <returns></returns>
        public List<Facility> GetFacilities(int kindId)
        {
            return Facilities.Where(x => x.KindID == kindId).ToList();
        }

        public string GetFacilityDescriptionForKind(int facilityKindId)
        {
            var facility = Facilities.FirstOrDefault(x => x.KindID == facilityKindId);

            return facility?.Description ?? "";
        }

        public bool HasTheFacilityForKind(int kindId)
        {
            return Facilities.Any(x => x.KindID == kindId);
        }

        #endregion

        public string ArmyQuantityInInformationLevel(InformationLevel level)
        {
            switch (level)
            {
                case InformationLevel.Unknown:
                    return "----";

                case InformationLevel.None:
                    return "----";

                case InformationLevel.Low:
                    return StaticMethods.GetNumberStringByGranularity(this.ArmyQuantity, 0x2710);

                case InformationLevel.Medium:
                    return StaticMethods.GetNumberStringByGranularity(this.ArmyQuantity, 0x1388);

                case InformationLevel.High:
                    return StaticMethods.GetNumberStringByGranularity(this.ArmyQuantity, 0x3e8);

                case InformationLevel.Full:
                    return this.ArmyQuantity.ToString();
            }
            return "----";
        }

        private void AutoDecrement()
        {
            /*if (!(((this.BelongedFaction == null) || (this.RecentlyAttacked <= 0)) || this.DayAvoidInternalDecrementOnBattle))
            {
                int maxValue = (this.RecentlyAttacked / 2) + 1;
                this.DecreaseAgriculture(GameObject.Random(maxValue));
                this.DecreaseCommerce(GameObject.Random(maxValue));
                this.DecreaseTechnology(GameObject.Random(maxValue));
                this.DecreaseMorale(GameObject.Random(maxValue));
            }*/
        }

        public bool AutoHiringAvail()
        {
            return ((this.BelongedSection.AIDetail == null) || !this.BelongedSection.AIDetail.AutoRun);
        }

        private void AutoIncrement()
        {
            if (this.IncrementOfAgriculturePerDay > 0)
            {
                this.IncreaseAgriculture(this.IncrementOfAgriculturePerDay);
            }
            if (this.IncrementOfCommercePerDay > 0)
            {
                this.IncreaseCommerce(this.IncrementOfCommercePerDay);
            }
            if (this.IncrementOfTechnologyPerDay > 0)
            {
                this.IncreaseTechnology(this.IncrementOfTechnologyPerDay);
            }
            if (this.IncrementOfDominationPerDay > 0)
            {
                this.IncreaseDomination(this.IncrementOfDominationPerDay);
            }
            if (this.IncrementOfMoralePerDay > 0)
            {
                this.IncreaseMorale(this.IncrementOfMoralePerDay);
            }
            if ((this.IncrementOfEndurancePerDay > 0) && !((this.Endurance <= 0) && this.HasContactHostileTroop(this.BelongedFaction)))
            {
                this.IncreaseEndurance(this.IncrementOfEndurancePerDay);
            }
            if ((this.IncrementOfFactionReputationPerDay > 0) && (this.BelongedFaction != null))
            {
                this.BelongedFaction.IncreaseReputation(this.IncrementOfFactionReputationPerDay);
            }
            if ((this.IncrementOfFactionTechniquePointPerDay > 0) && (this.BelongedFaction != null))
            {
                this.BelongedFaction.IncreaseTechniquePoint(this.IncrementOfFactionTechniquePointPerDay);
            }
            if ((this.EffectiveTechnology > 0) && (this.BelongedFaction != null))
            {
                this.BelongedFaction.IncreaseTechniquePoint(this.EffectiveTechnology / 5);
            }
            if ((this.BelongedFaction == null) && ((this.RecentlyAttacked <= 0) && !this.HasHostileTroopsInArchitecture()))
            {
                if (this.Endurance < (50 * this.AreaCount))
                {
                    this.Endurance++;
                }
                if (this.Domination < 30)
                {
                    this.Domination++;
                }
            }
        }

        public bool AutoRewardingAvail()
        {
            return ((this.BelongedSection.AIDetail == null) || !this.BelongedSection.AIDetail.AutoRun);
        }

        public bool AutoSearchingAvail()
        {
            return ((this.BelongedSection.AIDetail == null) || !this.BelongedSection.AIDetail.AutoRun);
        }

        /*
        public bool AutoZhaoXianAvail()
        {
            if (Session.Current.Scenario.IsPlayer(this.BelongedFaction) && !this.BelongedSection.AIDetail.AutoRun)
            {
                return true;
            }
            return false;
        }
        */
        public bool AutoWorkingAvail()
        {
            return BelongedSection.AIDetail == null || !BelongedSection.AIDetail.AutoRun;
        }

        public bool AutoRecruitingAvail()
        {
            return BelongedSection.AIDetail == null || !BelongedSection.AIDetail.AutoRun;
        }

        private bool HasPalaceImperialSealDiscount(FacilityKindLevel facilityLevel)
        {
            if (facilityLevel == null || facilityLevel.KindId != 200 || BelongedFaction == null)
                return false;

            var seal = Session.Current.Scenario.Treasures.GetValueOrDefault(3214);
            return seal != null && BelongedFaction.Persons.Any(p => p.Treasures.Contains(seal));
        }

        private static bool IsGoldDiscountFacility(FacilityKindLevel facilityLevel)
        {
            if (facilityLevel == null) return false;
            return facilityLevel.KindId == 200 || facilityLevel.KindId == 64 || facilityLevel.KindId == 205
                || facilityLevel.KindId == 202 || facilityLevel.KindId == 22;
        }

        public bool HasGoldWonderDiscount(FacilityKindLevel facilityLevel)
        {
            if (!IsGoldDiscountFacility(facilityLevel)) return false;
            if (FactionDetail.ResourceTradeHelper.ArchitectureHasDevelopedResource(this, 4)) return true;
            return BelongedFaction != null && FactionDetail.ResourceTradeHelper.FactionHasResource(BelongedFaction, 4);
        }

        public int GetFacilityFundCost(FacilityKindLevel facilityLevel)
        {
            if (facilityLevel == null) return 0;
            int cost = HasPalaceImperialSealDiscount(facilityLevel) ? facilityLevel.FundCost / 2 : facilityLevel.FundCost;
            if (HasGoldWonderDiscount(facilityLevel))
            {
                cost = (int)Math.Round(cost * 0.75);
            }
            return cost;
        }

        public int GetFacilityPointCost(FacilityKindLevel facilityLevel)
        {
            if (facilityLevel == null) return 0;
            return HasPalaceImperialSealDiscount(facilityLevel) ? facilityLevel.PointCost / 2 : facilityLevel.PointCost;
        }

        public int GetFacilityDays(FacilityKindLevel facilityLevel)
        {
            if (facilityLevel == null) return 1;
            var baseDays = HasPalaceImperialSealDiscount(facilityLevel)
                ? Math.Max(1, facilityLevel.Days / 2)
                : facilityLevel.Days;
            if (HasGoldWonderDiscount(facilityLevel))
            {
                baseDays = Math.Max(1, (int)Math.Round(baseDays * 0.8));
            }
            return Math.Max(1, (int)(baseDays * (1 - facilityConstructionTimeRateDecrease)));
        }

        /// <summary>
        /// 查找可被指定高等级设施原地升级的现有低一级设施
        /// </summary>
        public Facility FindUpgradeSourceFacility(FacilityKindLevel nextLevel)
        {
            if (nextLevel == null || nextLevel.Level <= 1) return null;
            return Facilities.FirstOrDefault(f => f.KindID == nextLevel.KindId && f.Level == nextLevel.Level - 1);
        }

        /// <summary>
        /// 计算建造或原地升级该设施所需的增量空间
        /// </summary>
        public int GetFacilityPositionDelta(FacilityKindLevel facilityLevel)
        {
            if (facilityLevel == null) return 0;
            if (facilityLevel.IsUpgrade)
            {
                var prev = FindUpgradeSourceFacility(facilityLevel);
                if (prev != null)
                {
                    return Math.Max(0, facilityLevel.PositionOccupied - prev.PositionOccupied);
                }
            }
            return facilityLevel.PositionOccupied;
        }

        /// <summary>
        /// 获取指定已建设施的下一等级配置（无更高一级时返回 null）
        /// </summary>
        public FacilityKindLevel GetNextFacilityLevel(Facility facility)
        {
            return facility?.NextLevel;
        }

        /// <summary>
        /// 检查指定已建设施是否可原地升级，并返回下一级与不可升级原因
        /// </summary>
        public bool CanUpgradeFacility(Facility facility, out FacilityKindLevel nextLevel, out string reason)
        {
            nextLevel = facility?.NextLevel;
            if (nextLevel == null)
            {
                reason = "已达最高等级";
                return false;
            }
            if (BuildingFacility >= 0)
            {
                reason = "正在建造设施";
                return false;
            }
            if (nextLevel.PositionOccupied > 0 && FacilityPositionCount == 0)
            {
                reason = "城池无设施空间";
                return false;
            }
            if (nextLevel.TechnologyNeeded > Technology)
            {
                reason = $"技术不足（需{nextLevel.TechnologyNeeded}）";
                return false;
            }
            if (!Condition.CheckConditionList(nextLevel.Conditions, this))
            {
                reason = string.IsNullOrEmpty(nextLevel.ConditionString) ? "前置条件未满足" : $"条件不足：{nextLevel.ConditionString}";
                return false;
            }
            int deltaPos = GetUpgradeExtraSpace(facility, nextLevel);
            if (deltaPos > FacilityPositionLeft)
            {
                reason = $"剩余空间不足（需+{deltaPos}格）";
                return false;
            }
            int fundCost = GetFacilityFundCost(nextLevel);
            if (Fund < fundCost)
            {
                reason = $"资金不足（需{fundCost:#,0}）";
                return false;
            }
            int pointCost = GetFacilityPointCost(nextLevel);
            var faction = BelongedFaction;
            var factionPoint = faction != null ? faction.TechniquePoint + faction.TechniquePointForFacility + faction.TechniquePointForTechnique : 0;
            if (pointCost > factionPoint)
            {
                reason = $"技巧不足（需{pointCost:#,0}）";
                return false;
            }

            reason = "";
            return true;
        }

        /// <summary>
        /// 获取当前城池所有可立即原地升级的下一级设施列表
        /// </summary>
        public List<FacilityKindLevel> GetUpgradeableFacilities()
        {
            var result = new List<FacilityKindLevel>();
            var seen = new HashSet<int>();

            foreach (var facility in Facilities)
            {
                if (CanUpgradeFacility(facility, out var nextLevel, out _) && seen.Add(nextLevel.Id))
                {
                    if (BelongedFaction != null && !BelongedFaction.hougongValid && nextLevel.ConcubineCapacity > 0 && nextLevel.Influences.Count == 0)
                        continue;

                    result.Add(nextLevel);
                }
            }

            return result;
        }

        public void BeginToBuildAFacility(FacilityKindLevel facilityLevel)
        {
            if (facilityLevel == null) return;

            // 兼容右键菜单等仅传入升级后等级的入口，自动绑定到对应的低一级设施
            if (facilityLevel.IsUpgrade)
            {
                var upgradeSource = FindUpgradeSourceFacility(facilityLevel);
                if (upgradeSource != null)
                {
                    BeginToUpgradeFacility(upgradeSource, facilityLevel);
                    return;
                }
            }

            var fundCost = GetFacilityFundCost(facilityLevel);
            var pointCost = GetFacilityPointCost(facilityLevel);

            UpgradingFacilityId = -1;
            BuildingFacility = facilityLevel.Id;
            BuildingDaysLeft = GetFacilityDays(facilityLevel);
            DecreaseFund(fundCost);

            if (BelongedFaction.TechniquePoint < pointCost)
            {
                BelongedFaction.DepositTechniquePointForFacility(pointCost - BelongedFaction.TechniquePoint);
                if (BelongedFaction.TechniquePoint < pointCost)
                {
                    BelongedFaction.DepositTechniquePointForTechnique(pointCost - BelongedFaction.TechniquePoint);
                }
            }
            BelongedFaction.DecreaseTechniquePoint(pointCost);
            /*
            if (this.HasSpy)
            {
                this.CreateNewFacilitySpyMessage(facilityKind);
            }
             */
            PlanFacilityKind = null;
            PlanFacilityKindID = -1;
            PlanUpgradeFacilityId = -1;
            ExtensionInterface.call("StartBuildFacility", new Object[] { Session.Current.Scenario, this, facilityLevel });
        }

        public int GetUpgradeExtraSpace(Facility facility, FacilityKindLevel nextLevel)
        {
            if (facility == null || nextLevel == null) return 0;
            return Math.Max(0, nextLevel.PositionOccupied - facility.PositionOccupied);
        }

        public bool CanUpgradeFacility(Facility facility)
        {
            if (BuildingFacility >= 0 || facility == null || !Facilities.Contains(facility)) return false;
            var nextLevel = facility.NextLevel;
            if (nextLevel == null) return false;
            int extraSpace = GetUpgradeExtraSpace(facility, nextLevel);
            return nextLevel.CanUpgrade(this, facility)
                && Fund >= GetFacilityFundCost(nextLevel)
                && FacilityPositionLeft >= extraSpace;
        }

        public void BeginToUpgradeFacility(Facility facility, FacilityKindLevel nextLevel = null)
        {
            if (facility == null || !Facilities.Contains(facility)) return;
            nextLevel ??= facility.NextLevel;
            if (nextLevel == null) return;

            var fundCost = GetFacilityFundCost(nextLevel);
            var pointCost = GetFacilityPointCost(nextLevel);

            UpgradingFacilityId = facility.ID;
            BuildingFacility = nextLevel.Id;
            BuildingDaysLeft = GetFacilityDays(nextLevel);
            DecreaseFund(fundCost);

            if (BelongedFaction.TechniquePoint < pointCost)
            {
                BelongedFaction.DepositTechniquePointForFacility(pointCost - BelongedFaction.TechniquePoint);
                if (BelongedFaction.TechniquePoint < pointCost)
                {
                    BelongedFaction.DepositTechniquePointForTechnique(pointCost - BelongedFaction.TechniquePoint);
                }
            }
            BelongedFaction.DecreaseTechniquePoint(pointCost);

            PlanFacilityKind = null;
            PlanFacilityKindID = -1;
            PlanUpgradeFacilityId = -1;
            ExtensionInterface.call("StartBuildFacility", new Object[] { Session.Current.Scenario, this, nextLevel });
        }

        public void StopBuildingFacility()
        {
            if (Session.Current.Scenario.GameCommonData.AllFacilityKindLevels.TryGetValue(BuildingFacility, out var facilityLevel))
            {
                var totalDays = Math.Max(1, facilityLevel.Days);
                var fund = (int)(GetFacilityFundCost(facilityLevel) * 0.5 * BuildingDaysLeft / totalDays);
                IncreaseFund(fund);
                BuildingFacility = -1;
                BuildingDaysLeft = 0;
                UpgradingFacilityId = -1;
            }
        }

        /// <summary>
        /// 建造或完工原地升级设施
        /// </summary>
        /// <param name="facilityLevel"></param>
        public void BuildFacility(FacilityKindLevel facilityLevel)
        {
            if (facilityLevel.IsUpgrade)
            {
                var target = FindUpgradeSourceFacility(facilityLevel);
                if (target != null)
                {
                    UpgradeFacility(target, facilityLevel);
                    return;
                }
            }

            var facilityFactory = new FacilityFactory();
            var facility = facilityFactory.Create(facilityLevel);
            facility.Enabled = true;

            Facilities.Add(facility);

            Session.Current.Scenario.Facilities.Add(facility.ID, facility);
            if (IsFacilityEffectivelyEnabled(facility))
            {
                Influence.ApplyInfluenceList(facility.Influences, this, Applier.Facility, facility.ID);
            }
            SyncFacilityEnabledFlag();
            InvalidateExpectedResourceCaches();
            
            eventManager.Publish(new FacilityCompletedEvent(this, facility));
            ExtensionInterface.call("BuiltFacility", new Object[] { Session.Current.Scenario, this, facilityLevel });
        }

        /// <summary>
        /// 完成设施升级：先移除旧等级影响，替换等级后再施加新等级影响
        /// </summary>
        public void UpgradeFacility(Facility facility, FacilityKindLevel nextLevel)
        {
            if (facility == null || nextLevel == null) return;

            int oldAgrCeiling = this.AgricultureCeiling;
            int oldComCeiling = this.CommerceCeiling;
            int oldTechCeiling = this.TechnologyCeiling;
            int oldDomCeiling = this.DominationCeiling;
            int oldMorCeiling = this.MoraleCeiling;
            int oldEndCeiling = this.EnduranceCeiling;

            // Purify 内部通过 HashSet.Remove 判重，无条件调用可避免状态异常时漏清旧影响
            Influence.PurifyInfluenceList(facility.Influences, this, Applier.Facility, facility.ID);

            facility.UpgradeTo(nextLevel);
            facility.Enabled = true;

            if (IsFacilityEffectivelyEnabled(facility))
            {
                Influence.ApplyInfluenceList(facility.Influences, this, Applier.Facility, facility.ID);
            }

            SyncFacilityEnabledFlag();
            ClampStatsForCeilingDrop(oldAgrCeiling, oldComCeiling, oldTechCeiling, oldDomCeiling, oldMorCeiling, oldEndCeiling);
            InvalidateExpectedResourceCaches();

            eventManager.Publish(new FacilityCompletedEvent(this, facility));
            ExtensionInterface.call("BuiltFacility", new Object[] { Session.Current.Scenario, this, nextLevel });
        }

        public bool BuildFacilityAvail()
        {
            return BuildingFacility < 0 && GetBuildableFacilities().Count > 0;
        }

        public bool StopBuildingFacilityAvail()
        {
            return BuildingFacility >= 0;
        }

        /// <summary>
        /// 设施急建（立即完工）所需加急资金：按原造价 × 1.5 × 剩余工期比例计算，最低 3,000
        /// </summary>
        public int GetRushBuildFacilityFundCost()
        {
            if (BuildingFacility < 0 || BuildingDaysLeft <= 0) return 0;
            if (!Session.Current.Scenario.GameCommonData.AllFacilityKindLevels.TryGetValue(BuildingFacility, out var facilityLevel))
            {
                return 0;
            }
            int totalDays = Math.Max(1, GetFacilityDays(facilityLevel));
            int baseCost = Math.Max(3000, GetFacilityFundCost(facilityLevel));
            double ratio = Math.Clamp((double)BuildingDaysLeft / totalDays, 0.1, 1.0);
            int raw = (int)Math.Ceiling(baseCost * 1.5 * ratio);
            return Math.Max(3000, ((raw + 99) / 100) * 100);
        }

        public bool RushBuildFacilityAvail()
        {
            int cost = GetRushBuildFacilityFundCost();
            return BuildingFacility >= 0 && BuildingDaysLeft > 0 && cost > 0 && Fund >= cost;
        }

        /// <summary>
        /// 砸重金督造，使当前在建/升级中的设施立即完工
        /// </summary>
        public bool ExecuteRushBuildFacility(out string facilityName, out int spentFund)
        {
            facilityName = BuildingFacilityName;
            spentFund = GetRushBuildFacilityFundCost();
            if (!RushBuildFacilityAvail()) return false;

            DecreaseFund(spentFund);
            // 置为 1 后走标准完工检查，确保新建/升级的事件、影响与扩展钩子完全一致
            BuildingDaysLeft = 1;
            CheckBuildingFacility();
            return true;
        }

        /// <summary>
        /// 战时犒赏三军所需资金与粮草（按城内作战编队与兵力规模阶梯计算，构成大额战时钱粮出口）
        /// </summary>
        public void GetWartimeFeastCost(out int fundCost, out int foodCost, out int combatSquads, out int totalSoldiers)
        {
            combatSquads = 0;
            totalSoldiers = 0;
            foreach (var m in Militaries)
            {
                if (m == null || m.IsTransport || (m.Quantity <= 0 && m.InjuryQuantity <= 0)) continue;
                combatSquads++;
                totalSoldiers += m.TotalQuantity;
            }

            if (combatSquads > 0)
            {
                int rawFund = 3000 + combatSquads * 1200 + (int)(totalSoldiers * 0.15);
                int rawFood = (int)(totalSoldiers * 1.2);
                fundCost = ((rawFund + 99) / 100) * 100;
                foodCost = Math.Max(5000, ((rawFood + 999) / 1000) * 1000);
            }
            else if (Persons.Count > 0)
            {
                fundCost = Math.Max(2000, Persons.Count * 500);
                foodCost = Math.Max(5000, Persons.Count * 2000);
            }
            else
            {
                fundCost = 0;
                foodCost = 0;
            }
        }

        public bool WartimeFeastAvail()
        {
            if (BelongedFaction == null || FeastCooldownDays > 0) return false;
            GetWartimeFeastCost(out int fundCost, out int foodCost, out int combatSquads, out _);
            if (combatSquads == 0 && Persons.Count == 0) return false;
            return Fund >= fundCost && Food >= foodCost;
        }

        public bool HasTeaMedicineAccess()
        {
            if (FactionDetail.ResourceTradeHelper.ArchitectureHasDevelopedResource(this, 6)) return true;
            return BelongedFaction != null && FactionDetail.ResourceTradeHelper.FactionHasResource(BelongedFaction, 6);
        }

        public float GetWartimeFeastHealRate() => HasTeaMedicineAccess() ? 0.50f : 0.30f;

        /// <summary>
        /// 执行战时犒赏：大额消耗钱粮，城内作战编队士气/战意 +20、疲劳 -15、伤兵立愈 30%（势力拥有茶药时提升至 50%），武将忠诚 +5，民心 +10（每城冷却 30 天）
        /// </summary>
        public bool ExecuteWartimeFeast(out int spentFund, out int spentFood, out int healedSoldiers)
        {
            spentFund = 0;
            spentFood = 0;
            healedSoldiers = 0;
            if (!WartimeFeastAvail()) return false;

            GetWartimeFeastCost(out spentFund, out spentFood, out _, out _);
            DecreaseFund(spentFund);
            DecreaseFood(spentFood);
            FeastCooldownDays = 30;
            float healRate = GetWartimeFeastHealRate();

            foreach (var m in Militaries)
            {
                if (m == null || m.IsTransport) continue;
                if (m.Quantity > 0)
                {
                    m.IncreaseMorale(20);
                    m.IncreaseCombativity(20);
                    m.Tiredness = Math.Max(0, m.Tiredness - 15);
                }
                if (m.InjuryQuantity > 0 && m.Quantity < m.Kind.MaxScale)
                {
                    int heal = Math.Min((int)Math.Ceiling(m.InjuryQuantity * healRate), m.Kind.MaxScale - m.Quantity);
                    if (heal > 0)
                    {
                        m.DecreaseInjuryQuantity(heal);
                        m.IncreaseQuantity(heal);
                        healedSoldiers += heal;
                    }
                }
            }

            foreach (var p in Persons)
            {
                if (p != null && !p.IsFactionLeader)
                {
                    p.TempLoyaltyChange = Math.Min(p.TempLoyaltyChange + 5, 20);
                }
            }

            if (_architectureKind.HasMorale)
            {
                IncreaseMorale(10);
            }
            return true;
        }

        /// <summary>
        /// 紧急抢修城防：单次恢复最多 1/3 耐久上限（至少 200 点，不超过缺口），每点耐久耗资 40，冷却 30 天
        /// </summary>
        public void GetEmergencyRepairCost(out int restoreAmount, out int fundCost)
        {
            if (!_architectureKind.HasEndurance || Endurance >= EnduranceCeiling)
            {
                restoreAmount = 0;
                fundCost = 0;
                return;
            }
            int missing = EnduranceCeiling - Endurance;
            restoreAmount = Math.Min(missing, Math.Max(200, EnduranceCeiling / 3));
            int rawFund = Math.Max(4000, restoreAmount * 40);
            fundCost = ((rawFund + 99) / 100) * 100;
        }

        public bool EmergencyRepairAvail()
        {
            if (BelongedFaction == null || !_architectureKind.HasEndurance || EmergencyRepairCooldownDays > 0 || Endurance >= EnduranceCeiling)
            {
                return false;
            }
            GetEmergencyRepairCost(out int restoreAmount, out int fundCost);
            return restoreAmount > 0 && Fund >= fundCost;
        }

        public bool ExecuteEmergencyRepair(out int restored, out int spentFund)
        {
            restored = 0;
            spentFund = 0;
            if (!EmergencyRepairAvail()) return false;

            GetEmergencyRepairCost(out restored, out spentFund);
            DecreaseFund(spentFund);
            IncreaseEndurance(restored);
            EmergencyRepairCooldownDays = 30;
            return true;
        }

        /// <summary>
        /// AI 战时/富余资金消费决策：前线紧急抢修城防、临战犒赏三军、富余现金加急完工
        /// </summary>
        private void AIWartimeSpending()
        {
            if (BelongedFaction == null || BelongedFaction.IsAlien) return;

            bool underThreat = HasHostileTroopsInView();
            bool wallCritical = Endurance < EnduranceCeiling * 0.25 || Endurance <= 150;
            bool wallInDanger = Endurance < EnduranceCeiling * 0.45 || Endurance <= 250;
            bool frontlineExposed = IsActiveFrontLine || FrontLine || HostileLine || RecentlyAttacked > 0;
            if (EmergencyRepairAvail())
            {
                GetEmergencyRepairCost(out _, out int repairCost);
                bool shouldRepair = false;
                if (underThreat && wallCritical)
                {
                    // 敌军压境且城防危急：保城优先，只留少量维持缓冲即可抢修，不再被设施/科技预算卡死
                    int emergencyBuffer = Math.Min(EnoughFund / 2, FacilityMaintenanceCost * 15 + 1500);
                    shouldRepair = Fund >= emergencyBuffer + repairCost;
                }
                else if (underThreat && wallInDanger)
                {
                    shouldRepair = Fund >= EnoughFund + repairCost;
                }
                else if (frontlineExposed && (Endurance < EnduranceCeiling * 0.20 || Endurance <= 120))
                {
                    // 前线新占或战损极低耐久城池：在留足 EnoughFund 的前提下可主动抢修脱险
                    shouldRepair = Fund >= EnoughFund + repairCost;
                }
                else if ((Endurance < EnduranceCeiling * 0.20 || Endurance <= 100) && Fund >= AbundantFund + repairCost)
                {
                    // 后方资金充裕且城防极低（如刚占领的无将空城）时可用富余资金抢修
                    shouldRepair = true;
                }

                if (shouldRepair)
                {
                    ExecuteEmergencyRepair(out _, out _);
                }
            }

            if ((underThreat || CriticalHostile) && WartimeFeastAvail())
            {
                bool needsBoost = Militaries.Any(m => !m.IsTransport && m.Quantity > 0 && (m.Morale < 80 || m.Combativity < 80 || m.InjuryQuantity >= 1000));
                if (needsBoost)
                {
                    GetWartimeFeastCost(out int feastFund, out int feastFood, out _, out _);
                    if (Fund >= EnoughFund + feastFund * 2 && Food >= EnoughFood + feastFood * 2)
                    {
                        ExecuteWartimeFeast(out _, out _, out _);
                    }
                }
            }

            if (RushBuildFacilityAvail())
            {
                int rushCost = GetRushBuildFacilityFundCost();
                bool urgentFrontline = underThreat && Fund >= EnoughFund + rushCost * 2;
                bool richSurplus = Fund >= AbundantFund + rushCost * 2 && Fund >= 180000;
                if (urgentFrontline || richSurplus)
                {
                    ExecuteRushBuildFacility(out _, out _);
                }
            }
        }

        private struct CreateTroopInfo
        {
            public List<Person> candidates;
            public Person leader;
            public Military military;
            public Point position;
        }

        private bool BuildOffensiveTroop(Architecture destination, LinkKind linkkind, bool offensive, int reserve)
        {
            Troop troop;
            if (linkkind == LinkKind.None)
            {
                return false;
            }

            SortedBoundedSet<Troop> list = new SortedBoundedSet<Troop>(Session.Parameters.MaxAITroopCountCandidates, new SimulatingFightingForceComparer());

            ClearPersonsSelected();

            var militaries = Militaries;
            militaries.Sort((a, b) => b.Merit.CompareTo(a.Merit));

            bool targetIsEmpty = destination != null && destination.BelongedFaction == null;
            float offensiveMinFill = FactionScaleHelper.MilitaryAI.OffensiveMinFillRate;
            bool canStillRecruitHere = _architectureKind.HasPopulation && Population > RecruitmentPopulationBoundary && EffectiveMilitaryPersonCount > 0;
            //Label_0309:
            foreach (var military in militaries)
            {
                double minCampaignScales = targetIsEmpty ? Math.Max(4.0, military.RetreatScale) : Math.Max(6.0, military.RetreatScale * 1.35);
                if (military.Scales < minCampaignScales) continue;
                if (offensive && !targetIsEmpty && military.Kind != null && military.Kind.MaxScale > 0)
                {
                    float fillRate = (float)military.Quantity / military.Kind.MaxScale;
                    if (canStillRecruitHere && MilitaryPopulation >= military.Kind.MinScale && fillRate < offensiveMinFill)
                    {
                        continue;
                    }
                }
                if (offensive && !targetIsEmpty && military.Tiredness >= 55) continue;
                if (!military.Kind.Movable) continue;
                if (military.IsTransport) continue; //never deal with transports in this function

                bool movable = false;
                foreach (var point in ArchitectureArea.GetContactArea().Area)
                {
                    if (ArchitectureArea.Area.Contains(point)) continue;
                    if (military.Kind.IsMovableOnPosition(point))
                    {
                        movable = true;
                    }
                }
                if (!movable) continue;

                switch (linkkind)
                {
                    case LinkKind.Land:
                        {
                            if (military.Kind.Type != MilitaryType.Navy)
                            {
                                break;
                            }
                            continue;
                        }
                    case LinkKind.Water:
                        {
                            //if ((military.Kind.Type == MilitaryType.Navy) || (this.ValueWater && (!offensive || ((military.Quantity >= 0x1f40) && (GameObject.Random(military.Kind.Merit) <= 0)))))
                            if (Session.GlobalVariables.LandArmyCanGoDownWater)
                            {
                                if (!offensive || (military.KindID != 28 && !military.IsTransport))
                                {
                                    break;
                                }
                            }
                            else
                            {
                                if (military.Kind.Type == MilitaryType.Navy)
                                {
                                    break;
                                }
                            }
                            continue;
                        }
                }
                int maxAcceptableInjury = Math.Max(military.Kind.MinScale * 3, military.Quantity / 5);
                int minReadyMorale = targetIsEmpty ? 60 : 70;
                int minReadyCombativity = targetIsEmpty ? 60 : 70;
                if ((((military.Scales > (targetIsEmpty ? 3 : 5)) && (military.Morale >= minReadyMorale)) && (military.Combativity >= minReadyCombativity)) && (military.InjuryQuantity <= maxAcceptableInjury)
                    && (!offensive ||
                    (military.Merit > 0)
                    )) //do not use transport teams to attack
                {
                    var candidates = AISelectPersonIntoTroop(this, military, true);
                    int minForce = targetIsEmpty ? 5000 : 8500;
                    foreach (var t in candidates)
                    {
                        if (t.FightingForce < minForce && offensive)
                        {
                            t.Destroy(true, false);
                            continue;
                        }
                        Troop removed;
                        list.Add(t, out removed);
                        if (removed != null)
                        {
                            removed.Destroy(true, false);
                        }
                    }
                }
            }

            List<CreateTroopInfo> willCreate = new List<CreateTroopInfo>();
            HashSet<Person> selectedPersons = new HashSet<Person>();
            HashSet<Military> selectedMilitaries = new HashSet<Military>();
            HashSet<Point> takenPosition = new HashSet<Point>();
            bool ranOutOfArea = false;

            Legion existingOffLegion = this.BelongedFaction?.GetLegion(destination);
            bool existingHasCombatEscort = existingOffLegion != null
                && existingOffLegion.Kind == LegionKind.Offensive
                && existingOffLegion.Troops.Any(t => !t.Destroyed && t.Army != null && t.Army.Kind.Type != MilitaryType.SiegeEquipment);

            // 混合兵种编成排序：优先确保步/盾抗线 + 弓/弩输出 + 骑兵侧翼 + 攻城器械（按目标城防耐久度决定优先级）配齐，再按战力补满
            var orderedList = new List<Troop>();
            // 模拟部队未分配正式 ID（均为 0），GameObject.Equals 按 ID 判等，必须按引用去重否则会全部碰撞坍缩为 1 支
            var pickedSet = new HashSet<Troop>(ReferenceEqualityComparer.Instance);
            var pickedLeaders = new HashSet<Person>();
            bool highEnduranceTarget = destination != null && destination.Endurance >= 550;
            bool wantSiege = destination != null && destination.Endurance >= 280;

            void PickFirstByType(MilitaryType mType)
            {
                Troop fallback = null;
                foreach (Troop t in list)
                {
                    if (pickedSet.Contains(t)) continue;
                    if (t.Army?.Kind?.Type != mType) continue;
                    Person tLeader = t.Candidates != null && t.Candidates.Count > 0 ? t.Candidates[0] as Person : t.Leader;
                    if (tLeader == null || !pickedLeaders.Contains(tLeader))
                    {
                        orderedList.Add(t);
                        pickedSet.Add(t);
                        if (tLeader != null) pickedLeaders.Add(tLeader);
                        return;
                    }
                    if (fallback == null)
                    {
                        fallback = t;
                    }
                }
                if (fallback != null)
                {
                    orderedList.Add(fallback);
                    pickedSet.Add(fallback);
                }
            }

            if (linkkind == LinkKind.Water)
            {
                PickFirstByType(MilitaryType.Navy);
                PickFirstByType(MilitaryType.Crossbow);
                PickFirstByType(MilitaryType.Infantry);
            }
            else
            {
                PickFirstByType(MilitaryType.Infantry);
                PickFirstByType(MilitaryType.Crossbow);
                PickFirstByType(MilitaryType.Cavalry);
                if (wantSiege && (orderedList.Count > 0 || existingHasCombatEscort))
                {
                    PickFirstByType(MilitaryType.SiegeEquipment);
                }
            }
            foreach (Troop t in list)
            {
                if (!pickedSet.Contains(t))
                {
                    orderedList.Add(t);
                }
            }

            int combatSelected = 0;
            int siegeSelected = 0;
            int dispatchedScale = 0;
            int simulatedFund = this.Fund;
            int emptyTargetCap = targetIsEmpty ? Math.Max(45, (destination?.Endurance ?? 300) / 10 + 15) : int.MaxValue;

            foreach (Troop troop2 in orderedList)
            {
                if (this.ArmyScale < reserve && (!targetIsEmpty || willCreate.Count > 0)) break;
                // 抢占空城时派出足额轻装/主力编队即可，避免把紧邻强敌的前线驻军倾巢抽空
                if (targetIsEmpty && willCreate.Count >= 1)
                {
                    if (dispatchedScale >= emptyTargetCap || willCreate.Count >= 2) break;
                    if (reserve > 0 && this.ArmyScale - dispatchedScale - troop2.Army.Scales < reserve) break;
                }
                bool personAlreadyOut = false;
                foreach (Person p in troop2.Candidates)
                {
                    if (selectedPersons.Contains(p))
                    {
                        personAlreadyOut = true;
                        break;
                    }
                }
                if (personAlreadyOut) continue;
                if (selectedMilitaries.Contains(troop2.Army)) continue;

                bool isSiege = troop2.Army?.Kind?.Type == MilitaryType.SiegeEquipment;
                int plannedEngineerFund = 0;
                if (isSiege)
                {
                    if (!wantSiege) continue;
                    int escortCount = combatSelected + (existingHasCombatEscort ? 2 : 0);
                    int maxSiegeHere = (destination != null && destination.Endurance >= 1100 && escortCount >= 3)
                        ? 2
                        : Math.Max(1, escortCount / 2);
                    if (escortCount == 0 || siegeSelected >= maxSiegeHere)
                    {
                        continue;
                    }
                    if (troop2.IsEngineerUnit)
                    {
                        plannedEngineerFund = EngineerBlueprint.EstimateAIFundAllocation(this, troop2, offensive: true, simulatedFund, highEnduranceTarget: highEnduranceTarget);
                        if (plannedEngineerFund <= 0)
                        {
                            continue;
                        }
                    }
                }

                GameArea allAvailableArea = this.GetAllAvailableArea(false);
                GameArea sourceArea = new GameArea();
                foreach (Point point in allAvailableArea.Area)
                {
                    if (!takenPosition.Contains(point) && troop2.IsMovableOnPosition(point))
                    {
                        sourceArea.Area.Add(point);
                    }
                }
                if (sourceArea.Count == 0)
                {
                    ranOutOfArea = true;
                    break;
                }
                // 按兵种站位挑选出城格：步/骑前排靠向目标方向，工兵营/器械与远程靠后侧出城，避免工兵营一开始就抢跑在前
                Point position;
                if (destination != null)
                {
                    bool placeBehind = isSiege || troop2.Army?.Kind?.Type == MilitaryType.Crossbow;
                    Point bestPos = sourceArea[0];
                    double bestDist = placeBehind ? double.MinValue : double.MaxValue;
                    for (int pi = 0; pi < sourceArea.Count; pi++)
                    {
                        Point cand = sourceArea[pi];
                        double d = Session.Current.Scenario.GetDistance(cand, destination.ArchitectureArea);
                        if (placeBehind ? (d > bestDist) : (d < bestDist))
                        {
                            bestDist = d;
                            bestPos = cand;
                        }
                    }
                    position = bestPos;
                }
                else
                {
                    position = sourceArea[GameObject.Random(sourceArea.Count)];
                }

                Person leader = troop2.Candidates[0] as Person;
                leader.Selected = true;
                var candidates = SelectSubOfficersToTroop(troop2);

                CreateTroopInfo info = new CreateTroopInfo();
                info.candidates = candidates;
                info.leader = leader;
                info.military = troop2.Army;
                info.position = position;
                willCreate.Add(info);

                if (isSiege) siegeSelected++;
                else combatSelected++;
                if (plannedEngineerFund > 0)
                {
                    simulatedFund = Math.Max(0, simulatedFund - plannedEngineerFund);
                }
                dispatchedScale += troop2.Army.Scales;

                foreach (var person in candidates)
                {
                    selectedPersons.Add(person);
                }
                selectedMilitaries.Add(troop2.Army);
                takenPosition.Add(position);
            }

            // 禁止在无友军护卫时派出纯攻城器械裸奔送死
            if (willCreate.Count > 0 && combatSelected == 0 && !existingHasCombatEscort)
            {
                foreach (CreateTroopInfo info in willCreate)
                {
                    foreach (var person in info.candidates)
                    {
                        person.Selected = false;
                    }
                }
                willCreate.Clear();
            }

            bool hasCreatedTroop = false;
            if (willCreate.Count > 0)
            {
                long willCreateScale = 0;
                long destScale = 0;
                if (!ranOutOfArea && willCreate.Count < 4)
                {
                    foreach (CreateTroopInfo info in willCreate)
                    {
                        willCreateScale += info.military.FightingForce;
                    }

                    // 若本势力已有进攻军团正在攻打同一目标，计入友军军团战力，允许邻城协同夹击
                    Legion activeLegion = this.BelongedFaction?.GetLegion(destination);
                    if (activeLegion != null && activeLegion.Kind == LegionKind.Offensive)
                    {
                        foreach (Troop t in activeLegion.Troops)
                        {
                            if (!t.Destroyed && t.Army != null)
                            {
                                willCreateScale += t.Army.FightingForce;
                            }
                        }
                    }

                    var destMilitary = destination.Militaries;
                    destMilitary.Sort((a, b) => b.FightingForce.CompareTo(a.FightingForce));

                    var personsCount = destination.GetPersonsExcludeNvGuan().Count;
                    
                    int count = 0;
                    foreach (var military in destMilitary)
                    {
                        if (count >= personsCount) break;

                        destScale += military.FightingForce;
                        count++;
                    }
                }

                double requiredForceRatio = 0.88;
                if (destination != null)
                {
                    if (destination.Endurance <= 180 || (destination.EnduranceCeiling > 0 && destination.Endurance <= destination.EnduranceCeiling * 0.40))
                    {
                        requiredForceRatio = 0.72;
                    }
                    else if (BelongedFaction != null && destination.BelongedFaction != null
                        && (BelongedFaction.ArchitectureCount >= 8 || destination.BelongedFaction == BelongedFaction.MainEnemyFaction || BelongedFaction.HasJointCampaignAgainst(destination.BelongedFaction)))
                    {
                        requiredForceRatio = 0.82;
                    }
                }

                if (willCreateScale >= (long)(destScale * requiredForceRatio) || ranOutOfArea || willCreate.Count >= 4)
                {
                    foreach (CreateTroopInfo info in willCreate)
                    {
                        troop = this.CreateTroop(info.candidates, info.leader, info.military, -1, info.position);
                        this.AllocateAIEngineerFund(troop, offensive: true, highEnduranceTarget: highEnduranceTarget);
                        troop.WillArchitecture = destination;
                        Legion legion = this.BelongedFaction.GetLegion(destination);
                        if (legion == null)
                        {
                            legion = this.CreateOffensiveLegion(destination);
                        }
                        legion.AddTroop(troop);
                        //this.PostCreateTroop(troop, false);
                        hasCreatedTroop = true;
                    }
                }

            }
            foreach (CreateTroopInfo info in willCreate)
            {
                foreach (var person in info.candidates)
                {
                    person.Selected = false;
                }
            }
            ClearPersonsSelected();
            foreach (Troop t in list)
            {
                t.Destroy(true, false);
            }
            return hasCreatedTroop;
        }

        /// <summary>
        /// AI 派出工兵营出征时自动从本城拨付随身军资
        /// </summary>
        private void AllocateAIEngineerFund(Troop troop, bool offensive, bool highEnduranceTarget = false)
        {
            if (troop == null || !troop.IsEngineerUnit || troop.Army == null) return;

            int alloc = EngineerBlueprint.EstimateAIFundAllocation(this, troop, offensive, highEnduranceTarget: highEnduranceTarget);
            if (alloc > 0)
            {
                troop.zijin = alloc;
                this.DecreaseFund(alloc);
            }
        }

        public bool IsSelfFoodEnoughForOffensive(LinkNode node, Routeway routeway)
        {
            var militaries = Militaries;
            militaries.Sort((a, b) => b.FoodCostPerDay.CompareTo(a.FoodCostPerDay));
            
            int personsCount = 0;
            foreach (var person in GetPersonsExcludeNvGuan())
            {
                if (person.Command >= 40)
                {
                    personsCount++;
                }
            }

            double consumptionRate = Session.Current.Scenario.GetDistance(ArchitectureArea, node.A.ArchitectureArea) / 50.0 + 1;
            switch (node.Kind)
            {
                case LinkKind.None:
                    return false;

                case LinkKind.Land:
                    {
                        int crop = 0;
                        int troopCnt = 0;
                        foreach (var m in militaries)
                        {
                            if ((((m.Scales >= 3) && (m.Morale >= 80)) && (m.Combativity >= 80)) && (m.InjuryQuantity < m.Kind.MinScale) && m.Kind.Type != MilitaryType.Navy)
                            {
                                crop += m.FoodCostPerDay;
                                troopCnt++;
                                if (troopCnt >= personsCount) break;
                            }
                        }
                        return (this.Food >= crop * consumptionRate * 1.1);
                    }

                case LinkKind.Water:
                    {
                        int crop = 0;
                        int troopCnt = 0;
                        foreach (var m in militaries)
                        {
                            if ((((m.Scales >= 3) && (m.Morale >= 80)) && (m.Combativity >= 80)) && (m.InjuryQuantity < m.Kind.MinScale) && m.Kind.Type == MilitaryType.Navy)
                            {
                                crop += m.FoodCostPerDay;
                                troopCnt++;
                                if (troopCnt >= personsCount) break;
                            }
                        }
                        return (this.Food >= crop * consumptionRate * 1.1);
                    }

                case LinkKind.Both:
                    {
                        int crop = 0;
                        int troopCnt = 0;
                        foreach (var m in militaries)
                        {
                            if ((((m.Scales >= 3) && (m.Morale >= 80)) && (m.Combativity >= 80)) && (m.InjuryQuantity < m.Kind.MinScale))
                            {
                                crop += m.FoodCostPerDay;
                                troopCnt++;
                                if (troopCnt >= personsCount) break;
                            }
                        }

                        return (this.Food >= crop * consumptionRate * 1.1);
                    }
            }
            return false;
        }

        public Routeway BuildRouteway(LinkNode node, bool hasEnd)
        {
            Point key = new Point(base.ID, node.A.ID);
            if (!this.BelongedFaction.ClosedRouteways.ContainsKey(key))
            {
                Point? nullable;
                Point? nullable2;
                Session.Current.Scenario.GetClosestPointsBetweenTwoAreas(this.GetRoutewayStartPoints(), node.A.GetAIRoutewayEndPoints(this, false), out nullable, out nullable2);
                if (nullable.HasValue && nullable2.HasValue)
                {
                    this.BelongedFaction.RoutewayPathBuilder.MultipleWaterCost = false;
                    this.BelongedFaction.RoutewayPathBuilder.MustUseWater = node.Kind == LinkKind.Water;
                    if (this.BelongedFaction.RoutewayPathAvail(nullable.Value, nullable2.Value, hasEnd))
                    {
                        Routeway routeway = this.CreateRouteway(this.BelongedFaction.GetCurrentRoutewayPath());
                        routeway.DestinationArchitecture = node.A;
                        if (hasEnd)
                        {
                            routeway.EndArchitecture = node.A;
                        }
                        return routeway;
                    }
                    this.BelongedFaction.ClosedRouteways.Add(new Point(base.ID, node.A.ID), null);
                }
            }
            return null;
        }

        public Routeway BuildShortestRouteway(Architecture des, bool noWater)
        {
            Point? nullable;
            Point? nullable2;
            if (!noWater)
            {
                Point key = new Point(base.ID, des.ID);
                if (this.BelongedFaction.ClosedRouteways.ContainsKey(key))
                {
                    return null;
                }
            }
            Session.Current.Scenario.GetClosestPointsBetweenTwoAreas(this.GetRoutewayStartPoints(), des.GetRoutewayStartPoints(), out nullable, out nullable2);
            if (nullable.HasValue && nullable2.HasValue)
            {
                this.BelongedFaction.RoutewayPathBuilder.MultipleWaterCost = noWater;
                if (this.BelongedFaction.RoutewayPathAvail(nullable.Value, nullable2.Value, true))
                {
                    Routeway routeway = this.CreateRouteway(this.BelongedFaction.GetCurrentRoutewayPath());
                    routeway.DestinationArchitecture = des;
                    routeway.EndArchitecture = des;
                    return routeway;
                }
                if (!noWater)
                {
                    this.BelongedFaction.ClosedRouteways.Add(new Point(base.ID, des.ID), null);
                }
            }
            return null;
        }

        public Routeway BuildShortestRouteway(Point point, bool noWater)
        {
            Point closestPoint = Session.Current.Scenario.GetClosestPoint(this.GetRoutewayStartPoints(), point);
            this.BelongedFaction.RoutewayPathBuilder.MultipleWaterCost = noWater;
            if (this.BelongedFaction.RoutewayPathAvail(closestPoint, point, true))
            {
                return this.CreateRouteway(this.BelongedFaction.GetCurrentRoutewayPath());
            }
            return null;
        }

        /// <summary>
        /// 买粮生效农业门槛（兼容旧存档默认的 500，同时允许更低参数配置）
        /// </summary>
        public int EffectiveBuyFoodAgriculture => Math.Min(Session.Parameters.BuyFoodAgriculture, 150);

        /// <summary>
        /// 卖粮生效商业门槛（兼容旧存档默认的 500，同时允许更低参数配置）
        /// </summary>
        public int EffectiveSellFoodCommerce => Math.Min(Session.Parameters.SellFoodCommerce, 150);

        /// <summary>
        /// 当前季节买粮汇率（1 资金可购得粮草数）：秋收最便宜，冬春紧缺时溢价购粮
        /// </summary>
        public int CurrentBuyFoodMultiple
        {
            get
            {
                double mult = Session.Current.Scenario.Date.Season switch
                {
                    GameSeason.Autumn => 1.10,
                    GameSeason.Summer => 1.00,
                    GameSeason.Spring => 0.80,
                    GameSeason.Winter => 0.70,
                    _ => 1.00
                };
                return Math.Max(1, (int)Math.Round(Session.Parameters.FundToFoodMultiple * mult));
            }
        }

        /// <summary>
        /// 当前季节卖粮汇率（多少粮草兑换 1 资金）：冬春粮贵卖价高，秋收粮贱卖价低；保底不低于买价 2 倍杜绝套利
        /// </summary>
        public int CurrentSellFoodDivisor
        {
            get
            {
                double mult = Session.Current.Scenario.Date.Season switch
                {
                    GameSeason.Winter => 0.75,
                    GameSeason.Spring => 0.85,
                    GameSeason.Summer => 1.00,
                    GameSeason.Autumn => 1.15,
                    _ => 1.00
                };
                int divisor = Math.Max(1, (int)Math.Round(Session.Parameters.FoodToFundDivisor * mult));
                return Math.Max(divisor, CurrentBuyFoodMultiple * 2);
            }
        }

        public void BuyFood(int spendFund)
        {
            if (spendFund <= 0) return;
            this.DecreaseFund(spendFund);
            var gainedFood = (int)Math.Clamp((long)spendFund * CurrentBuyFoodMultiple, 0L, int.MaxValue);
            this.IncreaseFood(gainedFood);
            ExtensionInterface.call("BuyFood", new Object[] { Session.Current.Scenario, this });
        }

        public bool BuyFoodAvail()
        {
            return _architectureKind.HasAgriculture
                && Agriculture >= EffectiveBuyFoodAgriculture
                && this.Fund > 0
                && this.Food < int.MaxValue;
        }

        public bool CampaignAvail()
        {
            if (GetPersonsExcludeNvGuan().Count == 0) return false;

            foreach (var military in Militaries)
            {
                if (military.Quantity > 0 && military.Morale > 0 && GetMilitaryCampaignArea(military).Count > 0)
                {
                    return true;
                }
            }
            
            return false;
        }

        public bool ChangeCapitalAvail()
        {
            return this.BelongedFaction != null && this.BelongedFaction.ArchitectureCount > 1 && this.IsCapital && this.Fund >= this.ChangeCapitalCost && this.BelongedFaction.Leader.Status != PersonStatus.Captive;
        }

        public bool AppointMayorAvail() //任命县令
        {
            if (BelongedFaction != null && BelongedFaction.Leader.BelongedCaptive == null && MayorID == -1  && _architectureKind.ID != 4)
            {
                var isPlayer = Session.Current.Scenario.IsPlayer(BelongedFaction);

                if ((isPlayer && GetMayorCandicates().Count > 0) || (!isPlayer && GetAIMayorCandicates().Count > 0))
                {
                    return true;
                }
            }
            return false;
        }

        public bool RecallMayorAvail() //罢免县令
        {
            if (this.BelongedFaction != null && this.Mayor != null)
            {
                return true;
            }
            return false;
        }

        /// <summary>
        /// 罢免县令（若玩家未先派亲信压阵便强行罢免高危实权主官，可能触发削藩逼反检定）
        /// </summary>
        public void RecallMayor()
        {
            var curMayor = Mayor;
            if (curMayor != null && GameObjects.FactionDetail.FactionRebellionHelper.TryTriggerAbruptRemovalMutiny(Session.Current?.Scenario, curMayor, this))
            {
                return;
            }
            foreach (Person person in BelongedFaction.Persons)
            {
                if (person.ID == MayorID)
                {
                    Mayor = null;
                }
            }
        }

        public List<Person> AssassinatablePersons(Faction faction)
        {
            var result = new List<Person>();

            result.AddRange(GetNoFactionPersons());

            if (BelongedFaction != null && !BelongedFaction.IsFriendly(faction))
            {
                result.AddRange(MovablePersons);
            }
            
            return result;
        }

        public List<Person> GetMayorCandicates()
        {
            var result = new List<Person>() ;

            foreach (var person in GetPersonsExcludeNvGuan())
            {
                if (person != BelongedFaction.Leader && Mayor != person)
                {
                    result.Add(person);
                }
            }

            return result;
        }

        public List<Person> GetAIMayorCandicates()
        {
            var result = new List<Person>();

            foreach (var person in GetMayorCandicates())
            {
                result.Add(person);
            }

            result.Sort((a, b) => ScoreGovernorCandidate(b).CompareTo(ScoreGovernorCandidate(a)));

            return result;
        }

        public void AppointMayor(Person Person, bool notify = true)
        {
            if (Person != null)
            {
                var prevMayor = Mayor;
                if (prevMayor != null && prevMayor != Person
                    && GameObjects.FactionDetail.FactionRebellionHelper.TryTriggerAbruptRemovalMutiny(Session.Current?.Scenario, prevMayor, this))
                {
                    return;
                }
                ClearOfficerFromDeputies(Person);
                if (MayorID != Person.ID)
                {
                    Mayor = Person;
                }
            }
            ExpectedFoodCache = -1;
            ExpectedFundCache = -1;
            if (Person != null && this.BelongedFaction?.Leader != null)
            {
                Session.Current.Scenario.YearTable.addAppointMayorEntry(Session.Current.Scenario.Date, Person, this.BelongedFaction.Leader, this);
                if (notify)
                {
                    eventManager.Publish(new AppointMayorEvent(BelongedFaction.Leader, Person));
                }
            }
        }

        public bool SelectPrinceAvail()
        {
            if (BelongedFaction != null 
                && BelongedFaction.Leader.BelongedCaptive == null 
                && BelongedFaction.PrinceID == -1
                && Fund >= Session.Parameters.SelectPrinceCost
                && BelongedFaction.Leader.ChildrenCanBeSelectedAsPrince().Count > 0)
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        /// <summary>
        /// 立储
        /// </summary>
        /// <param name="Person"></param>
        public void SelectPrince(Person Person)
        {
            Session.Current.Scenario.YearTable.addSelectPrinceEntry(Session.Current.Scenario.Date, Person, BelongedFaction.Leader);
            eventManager.Publish(new SelectPrinceEvent(BelongedFaction.Leader, Person));
        }

        public bool BecomeEmperorLegallyAvail()
        {
            return this.BelongedFaction.BecomeEmperorLegallyAvail();
        }

        public bool CanZhaoXian()
        {
            if (BelongedFaction != null
                && Session.GlobalVariables.ZhaoXianSuccessRate > 0
                && Session.Current.Scenario.Date.Month == 3
                && BelongedFaction.ZhaoxianFailureCount < 1
                && BelongedFaction != null
                && BelongedFaction.Leader.Status != PersonStatus.Captive
                && Session.Current.Scenario.OfficerCount < Session.Current.Scenario.OfficerLimit)
            {
                if (AvailGeneratorTypeList().Count > 0 ) return true;
            }

            return false;
        }

        public List<PersonGeneratorType> AvailGeneratorTypeList()
        {
            var result = new List<PersonGeneratorType>();

            foreach (var type in Session.Current.Scenario.GameCommonData.AllPersonGeneratorTypes.Values)
            {
                if (Fund >= type.CostFund && BelongedFaction.GetGeneratorPersonCount(type) < type.FactionLimit)
                {
                    result.Add(type);
                }
            }

            return result;
        }

        private bool IsChanceOfGeneratingOfficer(int factionPersonCount, bool isAI, PersonGeneratorType preferredType)
        {
            float coef = isAI ? Session.Parameters.AIExtraPerson : 1;
            if (coef <= 0)
            {
                return false ;
            }

            float result = GameObject.Random((int)(10000 * Math.Pow(factionPersonCount, Session.Parameters.SearchPersonArchitectureCountPower) / Person.CreatePersonFactor));
            float target = Session.GlobalVariables.ZhaoXianSuccessRate * coef * preferredType.GenerationChance;
            return result < target;
        }

        public void DoZhaoXian(PersonGeneratorType preferredType)
        {
            bool isAI = !Session.Current.Scenario.IsPlayer(this.BelongedFaction);

            if (!IsChanceOfGeneratingOfficer(this.BelongedFaction.PersonCount,isAI,preferredType))
            {
                if (!isAI)
                {
                    Session.MainGame.mainGameScreen.xianshishijiantupian(this.BelongedFaction.Leader, this.Name, "ZhaoXianFailed", "ZhaoXian.jpg", "ZhaoXianFailed", true);
                }
                this.BelongedFaction.ZhaoxianFailureCount++;
                return ;
            }

           // PersonGeneratorType type = new PersonGeneratorType();
            //type.ID = preferredType;
            PersonGenerateParam param = new PersonGenerateParam(this,this.BelongedFaction.Leader, true,preferredType ,isAI);
            Person r = Person.createPerson(param, true);
            if (this.BelongedFaction.IsAlien && r.PersonalLoyalty >= 2)
            {
                r.PersonalLoyalty = GameObject.Random(0, 1);
            }
            r.Ideal = (this.BelongedFaction.Leader.Ideal + GameObject.Random(r.IdealTendency.Offset * 2 + 1) - r.IdealTendency.Offset) % 150;
            this.ZhaoXian(r);
            this.BelongedFaction.YearOfficialLimit++;
            preferredType.TypeCount++;
            this.BelongedFaction.GetGeneratorPersonCount(preferredType);
            this.BelongedFaction.IncrementGeneratorCount(preferredType);
            //this.BelongedFaction.ZongShu[preferredType.ID]++;

            this.DecreaseFund(preferredType.CostFund);

        }

        public void GenerateOfficer(PersonGeneratorType preferredType, bool success) //事件专用
        {
            PersonGenerateParam param = new PersonGenerateParam(this, this.BelongedFaction.Leader, true, preferredType, false);
            Person r = Person.createPerson(param, true);
            //this.ZhaoXian(r);
            this.DecreaseFund(preferredType.CostFund);
        }

        /// <summary>
        /// 招贤
        /// </summary>
        /// <param name="person"></param>
        public void ZhaoXian(Person person)
        {
            Session.Current.Scenario.YearTable.addZhaoXianEntry(Session.Current.Scenario.Date, person, this.BelongedFaction.Leader);
            eventManager.Publish(new ZhaoXianEvent(BelongedFaction.Leader, person));
        }

        /*
        public int CreatePersonCost
        {
            get
            {
                if (this.BelongedFaction.PersonCount <= 5)
                {
                    return 5000;
                }
                else if (this.BelongedFaction.PersonCount > 5 && this.BelongedFaction.PersonCount <= 10)
                {
                    return 10000;
                }
                else
                {
                    return (this.BelongedFaction.SelfOfficerCount * 1000 + 10000);
                }
            }
        }

        /*
        public bool DengYongAvail()
        {
            if (this.BelongedFaction != null && this.NoFactionOfficerCount > 0)
            {
                foreach (Person person in this.NoFactionOfficers)
                {
                    if (this.Fund > person.UntiredMerit)
                    {
                        return true;
                    }
                }

            }
            return false;
        }


        */

        public bool DismissOfficerAvail() => BelongedFaction != null && NoFactionOfficerCount > 0;

        /// <summary>
        /// 遣散野武将
        /// </summary>
        public void DismissOfficer()
        {
            foreach (var person in GetNoFactionOfficers())
            {
                person.Alive = false;
                person.Status = PersonStatus.None;
                Session.Current.Scenario.AllPersons.Remove(person.ID);
                //this.NoFactionOfficers.Remove(person);
            }
        }

        /// <summary>
        /// 在野武将列表
        /// </summary>
        public List<Person> GetNoFactionOfficers()
        {
            var result = new List<Person>();

            foreach (var person in GetNoFactionPersons())
            {
                if (person.ID >= 25000)
                {
                    result.Add(person);
                }
            }

            return result;
        }

        public int NoFactionOfficerCount => GetNoFactionOfficers().Count;

        /// <summary>
        /// 可任命的官员
        /// </summary>
        /// <returns></returns>
        public List<Person> GetAppointableOfficials()
        {
            var result = new List<Person>();

            foreach (var person in GetPersonsExcludeNvGuan())
            {
                if (person != BelongedFaction.Leader && person.GetAppointableTitleList().Count > 0)
                {
                    result.Add(person);
                }
            }
            return result;
        }

        public bool CanAppoint()
        {
            return BelongedFaction != null && GetAppointableOfficials().Count > 0;
        }

        /// <summary>
        /// 可罢免的人
        /// </summary>
        /// <returns></returns>
        public List<Person> GetRecallableOfficers()
        {
            var result = new List<Person>();

            foreach (var person in GetPersonsExcludeNvGuan())
            {
                if (person != BelongedFaction.Leader && person.RecallableTitleList().Count > 0)
                {
                    result.Add(person);
                }
            }

            return result;
        }

        public bool RecallOfficerAvail()
        {
            return BelongedFaction != null && GetRecallableOfficers().Count > 0;
        }

        public bool SelfBecomeEmperorAvail()
        {
            return BelongedFaction.SelfBecomeEmperorAvail();
        }

        public void ChangeFaction(Faction faction)
        {
            this.ResetAuto();
            this.ClearPlanFacility();
            if ((faction != null) && Session.Current.Scenario.IsPlayer(faction))
            {
                this.AutoHiring = true;
                this.AutoRewarding = true;

            }
            if ((faction != null) && (this.BelongedFaction != null))
            {
                var oldFaction = this.BelongedFaction;
                // 转交城池前解除旧军区归属，避免双方军区同时保留该城。
                oldFaction.RemoveArchitectureFromSections(this);
                this.BelongedSection = null;
                oldFaction.Architectures.Remove(this);
                oldFaction.RemoveArchitectureKnownData(this);
                if (oldFaction.CapitalID == this.ID)
                {
                    oldFaction.EnsureValidCapital(exclude: this);
                }
                if (!Session.Current.Scenario.IsPlayer(this.BelongedFaction))
                {
                    this.ClearRouteways();
                }
                else
                {
                    foreach (Routeway routeway in Routeways)
                    {
                        BelongedFaction.RemoveRouteway(routeway);
                    }
                }

                foreach (var military in Militaries)
                {
                    BelongedFaction.RemoveMilitary(military);
                }
                this.PurifyFactionInfluences();
                this.BelongedFaction = null;
                faction.AddArchitecture(this);
                faction.AddArchitectureKnownData(this);

                foreach (var captive in GetCaptives())
                {
                    if (captive.CaptiveFaction == faction)
                    {
                        captive.CaptivePerson.SetBelongedCaptive(null, PersonStatus.Normal);
                    }
                }

                foreach (var person in Persons)
                {
                    person.StripIneligibleOfficesForFaction(faction);
                }
                foreach (var person in GetMovingPersons())
                {
                    person.StripIneligibleOfficesForFaction(faction);
                }

                foreach (var military in Militaries)
                {
                    faction.AddMilitary(military);
                }
                foreach (Routeway routeway in Routeways)
                {
                    faction.AddRouteway(routeway);
                }
                var section = faction.GetSectionForReceivedArchitecture();
                section.AddArchitecture(this);
                section.RefreshSectionName();
                faction.ClearSectionOrientationTo(this);
                this.ApplyFactionInfluences();
            }
            if (faction != null)
            {
                //this.jianzhuqizi.qizidezi.Text = faction.ToString().Substring(0, 1);
            }
        }

        private void CheckAmbushTroop(Point p)
        {
            Troop troopByPosition = Session.Current.Scenario.GetTroopByPosition(p);
            if (((troopByPosition != null) && (troopByPosition.Status == TroopStatus.Ambushing)) && !this.IsFriendlyWithoutTruce(troopByPosition.BelongedFaction))
            {
                this.DetectAmbush(troopByPosition, this.BelongedFaction.GetKnownAreaData(p));
            }
        }

        private void CheckBuildingFacility()
        {
            if (BuildingDaysLeft <= 0) return;
            
            BuildingDaysLeft -= 1;
            if (BuildingDaysLeft <= 0 && Session.Current.Scenario.GameCommonData.AllFacilityKindLevels.TryGetValue(BuildingFacility, out var facilityLevel))
            {
                if (UpgradingFacilityId >= 0)
                {
                    var target = Facilities.FirstOrDefault(x => x.ID == UpgradingFacilityId);
                    UpgradingFacilityId = -1;
                    BuildingFacility = -1;
                    if (target != null)
                    {
                        UpgradeFacility(target, facilityLevel);
                    }
                }
                else
                {
                    BuildingFacility = -1;
                    BuildFacility(facilityLevel);
                }
            }
        }

        public LinkKind CheckCampaignable(LinkNode node)
        {
            bool flag = true;
            bool flag2 = true;
            for (int i = 1; i < node.Path.Count; i++)
            {
                flag = flag && node.Path[i - 1].IsLandLink(node.Path[i]);
                flag2 = flag2 && node.Path[i - 1].IsWaterLink(node.Path[i]);
            }
            if (flag && flag2)
            {
                return LinkKind.Both;
            }
            if (flag)
            {
                return LinkKind.Land;
            }
            if (flag2)
            {
                return LinkKind.Water;
            }
            return LinkKind.None;
        }

        public void CheckIsFrontLine()
        {
            if (this.BelongedFaction == null) return;
            this.FrontLine = false;
            this.HostileLine = false;
            this.CriticalHostile = false;
            this.noFactionFrontline = false;
            this.orientationFrontLine = false;
            this.withoutTruceFrontline = false;
            this.PotentialFrontLine = false;
            this.BelongedFaction.RoutewayPathBuilder.ConsumptionMax = 0.35f;
            foreach (var architecture in GetAILinks())
            {
                if (this.IsFriendlyWithoutTruce(architecture.BelongedFaction))
                {
                    continue;
                }
                if (architecture.BelongedFaction == null)
                {
                    noFactionFrontline = true;
                    continue;
                }
                this.FrontLine = true;
                if (this.IsArchitectureHostile(architecture))
                {
                    if (this.IsArchitectureHostileWithoutTruce(architecture))
                    {
                        this.withoutTruceFrontline = true;
                        this.HostileLine = true;
                        if (this.IsArchitectureCriticalHostile(architecture))
                        {
                            this.CriticalHostile = true;
                        }
                    }
                    else
                    {
                        // 处于停战/互不侵犯等长期条约中的敌对边界视为潜在前线
                        this.PotentialFrontLine = true;
                    }
                }
                if (this.BelongedSection != null && this.BelongedSection.OrientationFaction == architecture.BelongedFaction)
                {
                    this.orientationFrontLine = true;
                }
            }
            this.BelongedFaction.RoutewayPathBuilder.ConsumptionMax = 0.7f;
        }

        /// <summary>
        /// 二次判定潜在前线（二线城池）：紧邻己方活跃前线或战区城池的后方城池
        /// </summary>
        public void CheckIsPotentialFrontLine()
        {
            if (this.BelongedFaction == null) return;
            if (this.withoutTruceFrontline || this.orientationFrontLine)
            {
                this.PotentialFrontLine = false;
                return;
            }

            foreach (var architecture in GetAILinks())
            {
                if (architecture.BelongedFaction == this.BelongedFaction
                    && (architecture.withoutTruceFrontline
                        || architecture.orientationFrontLine
                        || architecture.RecentlyAttacked > 0
                        || architecture.HasHostileTroopsInView()))
                {
                    this.PotentialFrontLine = true;
                    return;
                }
            }
        }

        private void RefreshNeutralBuilding()
        {
            if (_architectureKind.ID == 250)
            {
                Endurance += 50;
                Domination += 5;
                Morale += 10;
                BelongedFaction = null;

                int tirednessDecrease = Session.GlobalVariables.TroopTirednessDecrease;

                foreach (var troop in Session.Current.Scenario.Troops.Values)
                {
                    if (troop.BelongedFaction != null && ViewArea.HasPoint(troop.Position))
                    {
                        if (troop.Army.Tiredness > 0)
                        {
                            troop.Army.Tiredness -= tirednessDecrease;
                        }

                        if (troop.Morale < 100)
                        {
                            troop.Morale += 10;
                        }

                        if (troop.Combativity < 100)
                        {
                            troop.Combativity += 10;
                        }
                    }
                    if (troop.Army.Tiredness < 0)
                    {
                        troop.Army.Tiredness = 0;
                    }
                }
            }
        }

        private void CheckRobberTroop()
        {
            if (RobberTroop != null && RobberTroop.BelongedFaction != null)
            {
                RobberTroop = null;
                RobberTroopID = -1;
            }

            if (BelongedFaction != null)
            {
                if (RobberTroop != null && RobberTroop.RecentlyFighting <= 0)
                {
                    RobberTroop.Destroy(true, true);
                    Session.Current.Scenario.Militaries.Remove(RobberTroop.Army.ID);
                    Session.Current.Scenario.Troops.Remove(RobberTroop.ID);
                    RobberTroop = null;
                }
            }
            else if (RobberTroop == null)
            {
                if (JustAttacked && Endurance > 0 && !HasHostileTroopsInArchitecture())
                {
                    var orientations = new List<Point>();
                    foreach (var troop in GetHostileTroopsInView())
                    {
                        orientations.Add(troop.Position);
                    }

                    var position = Session.Current.Scenario.GetClosestPosition(ArchitectureArea.Area, orientations);
                    CreateRobberTroop(position.Value);
                }
            }
            else if (RecentlyAttacked <= 0 && RobberTroop.RecentlyFighting <= 0 && !HasHostileTroopsInView())
            {
                RobberTroop.Destroy(true, true);
                Session.Current.Scenario.Militaries.Remove(RobberTroop.Army.ID);
                Session.Current.Scenario.Troops.Remove(RobberTroop.ID);
                RobberTroop = null;
            }
        }

        private void AlienTroopGain()
        {
            if (BelongedFaction != null && BelongedFaction.IsAlien && BelongedFaction.Capital == this && !IsSurrounded())
            {
                // 异族首都编队日常整备：自然恢复士气与战意至可出征/运兵水平（兼容旧存档中已卡在0士气的部队）
                const int alienPassiveCap = 85;
                var militaries = new List<Military>();
                foreach (var military in Militaries)
                {
                    if (!military.IsTransport)
                    {
                        if (military.Morale < alienPassiveCap)
                        {
                            military.IncreaseMorale(Math.Min(2, alienPassiveCap - military.Morale));
                        }
                        if (military.Combativity < alienPassiveCap)
                        {
                            military.IncreaseCombativity(Math.Min(2, alienPassiveCap - military.Combativity));
                        }
                    }

                    if (military.Quantity < military.Kind.MaxScale)
                    {
                        militaries.Add(military);
                    }
                }

                Military targetMilitary = null;
                if (militaries.Count > 0)
                {
                    targetMilitary = StaticMethods.GetRandomItem(militaries);
                }
                else
                {
                    // 限制异族首都无限堆队，并遵守兵种编队上限
                    int maxCapitalSquads = Math.Max(6, BelongedFaction.PersonCount + 4);
                    if (EffectiveMilitaryCount < maxCapitalSquads)
                    {
                        var creatableKinds = new List<MilitaryKind>();
                        foreach (var mk in BelongedFaction.GetMilitaryKinds())
                        {
                            if (mk == null || mk.IsTransport || mk.IsShell) continue;
                            if (!BelongedFaction.IsMilitaryKindOverLimit(mk.ID))
                            {
                                creatableKinds.Add(mk);
                            }
                        }

                        if (creatableKinds.Count > 0)
                        {
                            targetMilitary = CreateMilitary(StaticMethods.GetRandomItem(creatableKinds));
                        }
                    }
                }

                if (targetMilitary != null)
                {
                    int gain = (int)(Session.Parameters.AlienTroopGain * Session.Parameters.AIRecruitmentSpeedRate);
                    int actualGain = Math.Min(gain, targetMilitary.Kind.MaxScale - targetMilitary.Quantity);
                    if (actualGain > 0)
                    {
                        int alienMorale = Math.Max(this.MoraleOfRecruitment, 65);
                        int alienCombativity = Math.Max(this.CombativityOfRecruitment, 65);
                        targetMilitary.IncreaseQuantity(actualGain, alienMorale, alienCombativity, 0, 0);
                    }
                }
            }
        }

        /// <summary>
        /// 把正运往这座城的钱粮改送原势力离这里最近的城，路上要多走两城之间的路程。原势力没有别的城时什么也不做
        /// </summary>
        private void RedirectIncomingPacks(Faction oldFaction)
        {
            if (this.FundPacks.Count == 0 && this.FoodPacks.Count == 0) return;

            Architecture nearest = null;
            int nearestDays = int.MaxValue;
            foreach (var a in oldFaction.Architectures)
            {
                if (a == this) continue;

                int days = Session.Current.Scenario.GetTransferFundDays(this, a);
                if (days < nearestDays)
                {
                    nearest = a;
                    nearestDays = days;
                }
            }
            if (nearest == null) return;

            nearestDays = Math.Max(1, nearestDays);
            foreach (var pack in this.FundPacks)
            {
                nearest.AddFundPack(pack.Fund, pack.Days + nearestDays, pack.SourceArchitectureID >= 0 ? pack.SourceArchitectureID : this.ID);
            }
            foreach (var pack in this.FoodPacks)
            {
                nearest.AddFoodPack(pack.Food, pack.Days + nearestDays, pack.SourceArchitectureID >= 0 ? pack.SourceArchitectureID : this.ID);
            }
        }

        public void ClearFundPacks()
        {
            FundPacks.Clear();
        }

        public void ClearFoodPacks()
        {
            FoodPacks.Clear();
        }

        public void ClearPopulationPacks()
        {
            PopulationPacks.Clear();
        }

        /// <summary>
        /// 清除粮道
        /// </summary>
        public void ClearRouteways()
        {
            if (BelongedFaction != null)
            {
                foreach (Architecture architecture in BelongedFaction.Architectures)
                {
                    if (architecture == this) continue;
                    
                    foreach (Routeway routeway in architecture.HasRoutewayList(this))
                    {
                        routeway.RemoveAfterClose = true;
                    }
                }
            }

            foreach (Routeway routeway in Routeways.ToList())
            {
                Session.Current.Scenario.RemoveRouteway(routeway);
            }
            Routeways.Clear();
        }

        /*
        public void ClearSpyPacks()
        {
            this.SpyPacks.Clear();
        }
        */

        private void ClearWork()
        {
            if (this.Agriculture >= this.AgricultureCeiling)
            {
                foreach (var person in GetAgriculturePersons())
                {
                    person.WorkKind = ArchitectureWorkKind.无;
                }
            }
            if (this.Commerce >= this.CommerceCeiling)
            {
                foreach (var person in GetCommercePersons())
                {
                    person.WorkKind = ArchitectureWorkKind.无;
                }
            }
            if (this.Technology >= this.TechnologyCeiling)
            {
                foreach (var person in GetTechnologyPersons())
                {
                    person.WorkKind = ArchitectureWorkKind.无;
                }
            }

            if (this.Domination >= this.DominationCeiling)
            {
                foreach (var person in GetDomintaionPersons())
                {
                    //this.RemovePersonFromWorkingList(person);
                    person.WorkKind = ArchitectureWorkKind.无;
                }
            }


            if (this.Morale >= this.MoraleCeiling)
            {
                foreach (var person in GetMoralePersons())
                {
                    person.WorkKind = ArchitectureWorkKind.无;
                }
            }
            if (this.Endurance >= this.EnduranceCeiling)
            {
                foreach (var person in GetEndurancePersons())
                {
                    person.WorkKind = ArchitectureWorkKind.无;
                }
            }

            foreach (var military in Militaries)
            {
                if (military.Quantity >= military.Kind.MaxScale || Domination < 50 || Morale < 100)
                {
                    military.StopRecruitment();
                }
            }

            if (suoyouJunduiDouYijingXunlianHao())
            {
                foreach (var person in GetTrainingPersons())
                {
                    person.WorkKind = ArchitectureWorkKind.无;
                }
            }

        }
        private bool suoyouJunduiDouYijingXunlianHao()
        {
            bool JunduiDouYijingXunlianHao = true;
            foreach (var military in Militaries)
            {
                if (military.Quantity > 0 && (military.Morale < military.MoraleCeiling || military.Combativity < military.CombativityCeiling))
                {
                    JunduiDouYijingXunlianHao = false;
                    break;
                }
            }
            return JunduiDouYijingXunlianHao;
        }

        /// <summary>
        /// 关闭所有粮道
        /// </summary>
        public void CloseAllRouteways()
        {
            foreach (Routeway routeway in Routeways.ToList())
            {
                routeway.Close();
            }
        }

        public bool CommerceAvail()
        {
            return (_architectureKind.HasCommerce && this.HasPerson());
        }

        public bool ConvincePersonAvail()
        {
            return ((this.HasPerson() && (this.Fund >= this.ConvincePersonFund)) && (this.GetConvincePersonArchitectureArea().Count > 0));
        }

        public Legion CreateDefensiveLegion()
        {
            DefensiveLegion = new Legion
            {
                ID = Session.Current.Scenario.Legions.GetNewId(),
                Kind = LegionKind.Defensive,
                StartArchitecture = this,
                WillArchitecture = this,
            };

            Session.Current.Scenario.Legions.Add(DefensiveLegion.ID, DefensiveLegion);
            BelongedFaction.AddLegion(DefensiveLegion);

            return DefensiveLegion;
        }

        /*
        private SpyMessage CreateHireNewPersonSpyMessage(Person person)
        {
            SpyMessage message = new SpyMessage();
            message.Scenario = Session.Current.Scenario;
            message.ID = message.Scenario.SpyMessages.GetFreeGameObjectID();
            message.Kind = SpyMessageKind.HireNewPerson;
            message.MessageFaction = this.BelongedFaction;
            message.MessageArchitecture = this;
            message.Message1 = this.BelongedFaction.Name;
            message.Message2 = base.Name;
            message.Message3 = person.Name;
            message.Message4 = Session.Current.Scenario.Date.ToDateString();
            message.Scenario.SpyMessages.AddMessageWithEvent(message);
            foreach (SpyPack pack in this.SpyPacks)
            {
                int singleWayDays = Session.Current.Scenario.GetSingleWayDays(pack.SpyPerson.Position, this.ArchitectureArea);
                message.AddPersonPack(pack.SpyPerson, singleWayDays);
            }
            return message;
        }*/

        public Military CreateMilitary(MilitaryKind mk)
        {
            Military military = Military.Create(this, mk);
            if (this.OnMilitaryCreate != null)
            {
                this.OnMilitaryCreate(this, military);
            }
            /*
            if (this.HasSpy)
            {
                this.AddMessageToTodayNewMilitarySpyMessage(military);
            }
            */
            return military;
        }
        /*
        private SpyMessage CreateMilitaryScaleSpyMessage(Military m)
        {
            SpyMessage message = new SpyMessage();
            message.Scenario = Session.Current.Scenario;
            message.ID = message.Scenario.SpyMessages.GetFreeGameObjectID();
            message.Kind = SpyMessageKind.MilitaryScale;
            message.MessageFaction = this.BelongedFaction;
            message.MessageArchitecture = this;
            message.Message1 = this.BelongedFaction.Name;
            message.Message2 = base.Name;
            message.Message3 = m.Name;
            message.Message4 = Session.Current.Scenario.Date.ToDateString();
            message.Message5 = (m.Scales * m.Kind.MinScale).ToString();
            message.Scenario.SpyMessages.AddMessageWithEvent(message);
            foreach (SpyPack pack in this.SpyPacks)
            {
                int singleWayDays = Session.Current.Scenario.GetSingleWayDays(pack.SpyPerson.Position, this.ArchitectureArea);
                message.AddPersonPack(pack.SpyPerson, singleWayDays);
            }
            return message;
        }

        private SpyMessage CreateNewFacilitySpyMessage(FacilityKind fk)
        {
            SpyMessage message = new SpyMessage();
            message.Scenario = Session.Current.Scenario;
            message.ID = message.Scenario.SpyMessages.GetFreeGameObjectID();
            message.Kind = SpyMessageKind.NewFacility;
            message.MessageFaction = this.BelongedFaction;
            message.MessageArchitecture = this;
            message.Message1 = this.BelongedFaction.Name;
            message.Message2 = base.Name;
            message.Message3 = fk.Name;
            message.Message4 = Session.Current.Scenario.Date.ToDateString();
            message.Scenario.SpyMessages.AddMessageWithEvent(message);
            foreach (SpyPack pack in this.SpyPacks)
            {
                int singleWayDays = Session.Current.Scenario.GetSingleWayDays(pack.SpyPerson.Position, this.ArchitectureArea);
                message.AddPersonPack(pack.SpyPerson, singleWayDays);
            }
            return message;
        }

        private SpyMessage CreateNewMilitarySpyMessage(Military m)
        {
            SpyMessage message = new SpyMessage();
            message.Scenario = Session.Current.Scenario;
            message.ID = message.Scenario.SpyMessages.GetFreeGameObjectID();
            message.Kind = SpyMessageKind.NewMilitary;
            message.MessageFaction = this.BelongedFaction;
            message.MessageArchitecture = this;
            message.Message1 = this.BelongedFaction.Name;
            message.Message2 = base.Name;
            message.Message3 = m.Name;
            message.Message4 = Session.Current.Scenario.Date.ToDateString();
            message.Scenario.SpyMessages.AddMessageWithEvent(message);
            foreach (SpyPack pack in this.SpyPacks)
            {
                int singleWayDays = Session.Current.Scenario.GetSingleWayDays(pack.SpyPerson.Position, this.ArchitectureArea);
                message.AddPersonPack(pack.SpyPerson, singleWayDays);
            }
            return message;
        }

        private SpyMessage CreateNewTroopSpyMessage(Troop t, bool hand)
        {
            SpyMessage message = new SpyMessage();
            message.Scenario = Session.Current.Scenario;
            message.ID = message.Scenario.SpyMessages.GetFreeGameObjectID();
            message.Kind = SpyMessageKind.NewTroop;
            message.MessageFaction = this.BelongedFaction;
            message.MessageArchitecture = this;
            message.Message1 = this.BelongedFaction.Name;
            message.Message2 = base.Name;
            message.Message3 = t.DisplayName;
            message.Message4 = Session.Current.Scenario.Date.ToDateString();
            if (hand)
            {
                message.Message5 = "不明";
            }
            else
            {
                message.Message5 = (t.WillArchitecture != null) ? t.WillArchitecture.Name : "不明";
            }
            message.Scenario.SpyMessages.AddMessageWithEvent(message);
            foreach (SpyPack pack in this.SpyPacks)
            {
                int singleWayDays = Session.Current.Scenario.GetSingleWayDays(pack.SpyPerson.Position, this.ArchitectureArea);
                message.AddPersonPack(pack.SpyPerson, singleWayDays);
            }
            return message;
        }
        */

        public Legion CreateOffensiveLegion(Architecture willArchitecture)
        {
            var legion = new Legion
            {
                ID = Session.Current.Scenario.Legions.GetNewId(),
                Kind = LegionKind.Offensive,
                StartArchitecture = this,
                WillArchitecture = willArchitecture,
            };
            
            Session.Current.Scenario.Legions.Add(legion.ID, legion);
            BelongedFaction.AddLegion(legion);

            if (AIAllLinkNodes.TryGetValue(willArchitecture.ID, out var node))
            {
                legion.PreferredRouteway = GetRouteway(node, false);
            }
            return legion;
        }

        /// <summary>
        /// 创建贼兵
        /// </summary>
        /// <param name="position"></param>
        public void CreateRobberTroop(Point position)
        {
            if (Session.Current.Scenario.GameCommonData.AllMilitaryKinds.TryGetValue(21, out var militaryKind))
            {
                var military = new Military
                {
                    ID = Session.Current.Scenario.Militaries.GetNewId(),
                };
                Session.Current.Scenario.Militaries.Add(military.ID, military);

                var quantity = (militaryKind.MinScale + Population / 100) * (AreaCount / 2 + 2);

                military.Kind = militaryKind;
                military.Name = militaryKind.Name;
                military.Morale = military.MoraleCeiling;
                military.Combativity = military.CombativityCeiling;
                military.Quantity = Math.Min(quantity, militaryKind.MaxScale);

                var person = Session.Current.Scenario.AllPersons.GetValueOrDefault(7108);
                var persons = new List<Person> { person };

                Troop troop = CreateTroop(persons, person, military, 0, position);
                troop.WillArchitecture = this;
                RobberTroop = troop;
                ExtensionInterface.call("CreateRobberTroop", new Object[] { Session.Current.Scenario, this, troop });
            }
        }

        /// <summary>
        /// 创建粮道
        /// </summary>
        /// <param name="p"></param>
        /// <returns></returns>
        public Routeway CreateRouteway(Point p)
        {
            if (Session.Current.Scenario.GetTerrainDetailByPosition(p) != null)
            {
                Routeway routeway = new Routeway();
                routeway.ID = Session.Current.Scenario.Routeways.GetNewId();
                
                BelongedFaction.AddRouteway(routeway);
                routeway.StartArchitecture = this;
                Routeways.Add(routeway);
                Session.Current.Scenario.Routeways.Add(routeway.ID, routeway);
                routeway.Extend(p);

                var routewayArchitecturesByPosition = Session.Current.Scenario.GetRoutewayArchitecturesByPosition(routeway, p);
                if (routewayArchitecturesByPosition.Count > 0)
                {
                    routewayArchitecturesByPosition.Sort((a, b) => a.Food.CompareTo(b.Food));
                    routeway.EndArchitecture = routewayArchitecturesByPosition[0];
                    routeway.DestinationArchitecture = routeway.EndArchitecture;
                }
                ExtensionInterface.call("CreateRouteway", new Object[] { Session.Current.Scenario, this, routeway });
                return routeway;
            }
            return null;
        }

        /// <summary>
        /// 创建粮道
        /// </summary>
        /// <param name="pointlist"></param>
        /// <returns></returns>
        // 不登记到剧本的粮道用的ID，从-2往下取，-1留作“没有粮道”
        private static int unregisteredRoutewayId = -1;

        public Routeway CreateRouteway(List<Point> pointlist)
        {
            int num2;
            Routeway routeway = new Routeway();
            if (Session.GlobalVariables.LiangdaoXitong)
            {
                routeway.ID = Session.Current.Scenario.Routeways.GetNewId();
                Session.Current.Scenario.Routeways.Add(routeway.ID, routeway);
                BelongedFaction.AddRouteway(routeway);
            }
            else
            {
                // 粮道系统关闭时粮道不登记到剧本，GetNewId每次都取到同一个ID。GameObject按ID判断相等，
                // 同ID的粮道从列表里删一条会删成另一条，留下点已清空的粮道，AI出征取LastPoint时空引用。这里用负数ID各不相同
                routeway.ID = --unregisteredRoutewayId;
                routeway.BelongedFaction = this.BelongedFaction;
            }
            routeway.StartArchitecture = this;
            Routeways.Add(routeway);
            GameArea routewayStartPoints = this.GetRoutewayStartPoints();
            int num = 0;
            for (num2 = 0; num2 < pointlist.Count; num2++)
            {
                if (routewayStartPoints.HasPoint(pointlist[num2]))
                {
                    num = num2;
                }
            }
            for (num2 = num; num2 < pointlist.Count; num2++)
            {
                routeway.Extend(pointlist[num2]);
            }
            ExtensionInterface.call("CreateRouteway", new Object[] { Session.Current.Scenario, this, routeway });
            return routeway;
        }

        public Troop CreateTroop(List<Person> persons, Person leader, Military military, int food, Point position)
        {
            return Troop.Create(this, persons, leader, military, food, position);
        }

        public bool CurrentPlayerOwned()
        {
            return ((Session.GlobalVariables.SkyEye && this.HasFaction()) || (this.HasFaction() && (Session.Current.Scenario.NoCurrentPlayer || (this.BelongedFaction == Session.Current.Scenario.CurrentPlayer))));
        }

        public void DamageByGossip(int damage)
        {
            foreach (Person person in this.Persons)
            {
                if (person != this.BelongedFaction.Leader)
                {
                    if (person.TempLoyaltyChange > -20)
                    {
                        person.TempLoyaltyChange -= (StaticMethods.GetRandomValue((int)(damage * (int)(Enum.GetNames(typeof(PersonLoyalty)).Length - person.PersonalLoyalty) * (Math.Min(person.Loyalty, 100) / 100.0)), 100));
                    }
                }
            }
            ExtensionInterface.call("GossipDamage", new Object[] { Session.Current.Scenario, this, damage });
        }

        public void checkEvent()
        {
            var list = Session.Current.Scenario.AllEvents.Values.ToList();
            list.Sort((a, b) => b.ID.CompareTo(a.ID));

            foreach (Event e in list)
            {
                if (e.checkConditions(this))
                {
                    if (!Session.Current.Scenario.EventsToApply.ContainsKey(e))
                    {
                        Session.Current.Scenario.EventsToApply.Add(e, this);
                        e.ApplyEventDialogs(this, Session.MainGame.mainGameScreen);
                    }
                    if (!Session.Current.Scenario.YesEventsToApply.ContainsKey(e) && (e.yesEffect.Count > 0 || e.yesArchitectureEffect.Count > 0))
                    {
                        Session.Current.Scenario.YesEventsToApply.Add(e, this);
                    }
                    if (!Session.Current.Scenario.NoEventsToApply.ContainsKey(e) && (e.noEffect.Count > 0 || e.noArchitectureEffect.Count > 0))
                    {
                        Session.Current.Scenario.NoEventsToApply.Add(e, this);
                    }
                    /*
                    if (!Session.Current.Scenario.YesArchiEventsToApply.ContainsKey(e))
                    {
                        Session.Current.Scenario.YesArchiEventsToApply.Add(e, this);
                        e.ApplyEventDialogs(this);
                    }
                    if (!Session.Current.Scenario.NoArchiEventsToApply.ContainsKey(e))
                    {
                        Session.Current.Scenario.NoArchiEventsToApply.Add(e, this);
                        e.ApplyEventDialogs(this);
                    }*/
                }
            }
        }

        private void PersonExperienceIncrease()
        {
            foreach (Person p in this.Persons)
            {
                p.CommandExperience += this.CommandExperienceIncrease;
                p.StrengthExperience += this.StrengthExperienceIncrease;
                p.IntelligenceExperience += this.IntelligenceExperienceIncrease;
                p.PoliticsExperience += this.PoliticsExperienceIncrease;
                p.GlamourExperience += this.GlamourExperienceIncrease;
                p.Reputation += this.ReputationIncrease;
            }
        }

        public void DayEvent()
        {
            this.RefreshNeutralBuilding(); //  加buff中立建筑
            this.FundPacksDayEvent();
            this.FoodPacksDayEvent();
            this.PopulationPacksDayEvent();
            //this.SpyPacksDayEvent();
            this.characteristicsDoWork();
            this.InformationDayEvent();
            this.HandleFacilities();
            this.ViewAreaEvent();
            this.StrategicCenterEffect();
            this.AutoDecrement();
            this.AutoIncrement();
            this.Sourrounded();
            this.ResetDayInfluence();
            this.CheckRobberTroop();
            this.AlienTroopGain();
            this.PopulationEscapeEvent();
            this.FoodReduce();
            this.RestEvent();
            this.zainanshijian();
            this.captiveEscape();
            this.PersonExperienceIncrease();
            this.checkEvent();
            this.JustAttacked = false;
            ExpectedFoodCache = -1;
            ExpectedFundCache = -1;
            this.SuspendTroopTransfer--;
            if (this.FeastCooldownDays > 0)
            {
                this.FeastCooldownDays = Math.Max(0, this.FeastCooldownDays - Session.Parameters.DayInTurn);
            }
            if (this.EmergencyRepairCooldownDays > 0)
            {
                this.EmergencyRepairCooldownDays = Math.Max(0, this.EmergencyRepairCooldownDays - Session.Parameters.DayInTurn);
            }

            if (this.Mayor != null)
            {
                this.MayorOnDutyDays += Session.Parameters.DayInTurn;
            }
            if (this.CivilDeputy != null)
            {
                this.CivilDeputyOnDutyDays += Session.Parameters.DayInTurn;
            }
            if (this.MilitaryDeputy != null)
            {
                this.MilitaryDeputyOnDutyDays += Session.Parameters.DayInTurn;
            }

            this.resolveAIQuickBattle();
        }

        private void resolveAIQuickBattle()
        {
            foreach (var a in AIBattlingArchitectures.ToList())
            {
                // 旧存档可能有重复或失效的目标，前面已结束过的不再处理
                if (a == null)
                {
                    AIBattlingArchitectures.RemoveAll(x => x == null);
                    continue;
                }
                if (!AIBattlingArchitectures.Contains(a)) continue;

                // 目标已归己方，或双方已结盟、停战，交回正常 AI
                if (BelongedFaction == null || BelongedFaction.IsFriendly(a.BelongedFaction))
                {
                    endAIQuickBattle(a);
                    continue;
                }

                bool playerKnown = false;
                foreach (Faction f in Session.Current.Scenario.PlayerFactions)
                {
                    if (f.IsArchitectureKnown(this) || f.IsArchitectureKnown(a))
                    {
                        playerKnown = true;
                        break;
                    }
                }
                if (playerKnown)
                {
                    endAIQuickBattle(a);
                    continue;
                }

                // offensive troop，预备兵力不足时只是不再增兵，已出战的部队继续打
                int reserve = this.getArmyReserveForOffensive();
                if (this.ArmyScale >= reserve)
                {
                    LinkKind linkKind = AIWaterLinks.Contains(a) && !AILandLinks.Contains(a) ? LinkKind.Water : LinkKind.Land;
                    this.BuildOffensiveTroop(a, linkKind, true, reserve);
                }

                Legion legion = BelongedFaction.GetLegion(a);
                if (legion == null || legion.Troops.Count == 0)
                {
                    endAIQuickBattle(a);
                    continue;
                }

                foreach (Troop t in legion.Troops)
                {
                    t.TargetArchitecture = null;
                    t.WillArchitecture = null;
                    t.QuickBattling = true;
                    a.TotalHostileForce += t.FightingForce;
                }

                if (a.BelongedFaction != null)
                {
                    // defensive troop，新出战部队的战力已在 DefensiveCampaign 里计入
                    a.DefensiveCampaign(legion.Troops);

                    if (a.DefensiveLegion != null)
                    {
                        foreach (Troop t in a.DefensiveLegion.Troops)
                        {
                            t.QuickBattling = true;
                        }
                    }
                }

                // fight，部队溃败或入城都会从军团移除，遍历时要用副本
                if (a.DefensiveLegion != null)
                {
                    foreach (var troop in a.DefensiveLegion.Troops.ToList())
                    {
                        if (troop.Destroyed || troop.Status == TroopStatus.Chaos || legion.Troops.Count == 0) continue;

                        troop.AttackTroop(StaticMethods.GetRandomItem(legion.Troops));
                        troop.ApplyDamageList();
                    }
                }

                bool occupied = false;
                foreach (var troop in legion.Troops.ToList())
                {
                    if (troop.Destroyed || troop.Status == TroopStatus.Chaos) continue;

                    if (a.Endurance > 0)
                    {
                        troop.AttackArchitecture(a);
                        troop.ApplyDamageList();
                        if (a.Endurance <= 0)
                        {
                            break;
                        }
                    }
                    else if (a.DefensiveLegion != null && a.DefensiveLegion.Troops.Count > 0)
                    {
                        troop.AttackTroop(StaticMethods.GetRandomItem(a.DefensiveLegion.Troops));
                        troop.ApplyDamageList();
                    }
                    else
                    {
                        troop.Position = a.ArchitectureArea.Centre;
                        troop.BelongedFaction = BelongedFaction;
                        troop.Occupy();

                        foreach (Troop u in legion.Troops.ToList())
                        {
                            if (u.Destroyed) continue;

                            u.Position = a.ArchitectureArea.Centre;
                            u.Enter(a);
                        }
                        occupied = true;
                        break;
                    }
                }

                if (occupied || legion.Troops.Count == 0)
                {
                    endAIQuickBattle(a);
                    continue;
                }

                int i = 0;
                var personCount = GetPersonsExcludeNvGuan().Count;
                var militaryCount = Militaries.Count;
                float architectureDamageRate = Session.Parameters.ArchitectureDamageRate;

                foreach (var military in Militaries)
                {
                    if (personCount <= i) break;

                    var kind = military.Kind;
                    int chance = (kind.OffenceRadius + 1) * (kind.OffenceRadius + 1) * 100 / militaryCount;

                    if (GameObject.GetChance(chance))
                    {
                        a.Endurance = Math.Max(0, a.Endurance - Math.Max(1, (int)(military.Offence / 4 * kind.ArchitectureDamageRate * architectureDamageRate)));

                        if (a.Endurance <= 0) break;
                    }
                    i++;
                }
            }
        }

        /// <summary>
        /// 结束对目标的简易战斗。QuickBattling 的部队不会执行 AI，结束时必须放开，否则会一直停在原地
        /// </summary>
        private void endAIQuickBattle(Architecture a)
        {
            Legion legion = BelongedFaction?.GetLegion(a);
            if (legion != null)
            {
                foreach (Troop t in legion.Troops)
                {
                    t.TargetArchitecture = a;
                    t.WillArchitecture = a;
                    t.QuickBattling = false;
                    a.TotalHostileForce = Math.Max(0, a.TotalHostileForce - t.FightingForce);
                }
            }
            if (a.DefensiveLegion != null)
            {
                foreach (Troop t in a.DefensiveLegion.Troops)
                {
                    t.QuickBattling = false;
                }
            }
            AIBattlingArchitectures.RemoveAll(x => x == a);
        }

        private void RestEvent()
        {
            int tirednessDecrease = Session.GlobalVariables.TirednessDecrease;
            foreach (var military in Militaries)
            {
                int tiredness = military.Tiredness;
                if (tiredness > 0)
                {
                    tiredness -= tirednessDecrease;

                    military.Tiredness = Math.Max(tiredness, 0);
                }
            }
            foreach (Person p in Persons)
            {
                if (p.Tiredness > 0)
                {
                    p.Tiredness -= tirednessDecrease;
                    if (p.Tiredness < 0) p.Tiredness = 0;
                }
            }
            foreach (var person in GetMovingPersons())
            {
                if (person.Tiredness > 0 && person.OutsideTask == OutsideTaskKind.宠幸)
                {
                    person.Tiredness -= tirednessDecrease;
                    person.Tiredness = Math.Max(person.Tiredness, 0);
                }
            }
            foreach (Captive c in this.Captives)
            {
                if (c.CaptivePerson.Tiredness > 0)
                {
                    c.CaptivePerson.Tiredness -= tirednessDecrease;
                    if (c.CaptivePerson.Tiredness < 0) c.CaptivePerson.Tiredness = 0;
                }
            }

            foreach (var person in GetConcubines())
            {
                if (person.Tiredness > 0)
                {
                    person.Tiredness -= tirednessDecrease;

                    person.Tiredness = Math.Max(person.Tiredness, 0);
                }
            }
        }

        private void captiveEscape()
        {
            var captives = GetCaptives();
            foreach (var p in StaticMethods.GetRandomList(captives))
            {
                if (GameObject.Random(5) == 0 && !GameObject.GetChance(p.CaptivePerson.PersonalLoyalty * 25))
                {
                    if (p.CaptiveFaction != null)
                    {
                        bool pass = true;
                        if (p.CaptivePerson.HasStrainTo(p.CaptiveFaction.Leader) && GameObject.GetChance(33))
                        {
                            pass = false;
                        }
                        if (p.CaptivePerson.HasCloseStrainTo(p.CaptiveFaction.Leader) && GameObject.GetChance(67))
                        {
                            pass = false;
                        }
                        if (p.CaptivePerson.IsCloseTo(p.CaptiveFaction.Leader) && GameObject.GetChance(33))
                        {
                            pass = false;
                        }
                        if (p.CaptivePerson.IsVeryCloseTo(p.CaptiveFaction.Leader) && GameObject.GetChance(67))
                        {
                            pass = false;
                        }
                        if (p.CaptivePerson.Hates(p.CaptiveFaction.Leader))
                        {
                            pass = true;
                        }
                        if (pass)
                        {
                            p.CaptivePerson.TempLoyaltyChange--;
                        }
                    }
                    else
                    {
                        p.CaptivePerson.TempLoyaltyChange--;
                    }
                }
                if (GameObject.Random((this.Domination * 10 + this.Morale) * 20) + 200 <= GameObject.Random(p.CaptivePerson.CaptiveAbility))
                {
                    if (!GameObject.GetChance(noEscapeChance) || GameObject.GetChance(p.CaptivePerson.captiveEscapeChance))
                    {
                        p.CaptiveEscape();
                    }
                }
                if (p.CaptivePerson.ArrivingDays > 0 && (GameObject.GetChance(p.CaptivePerson.JailBreakAbility / 100) || GameObject.GetChance(p.CaptivePerson.captiveEscapeChance)))
                {
                    p.CaptiveEscape();
                }
            }
        }

        public void tingzhizhenzai()
        {
            foreach (var person in GetDisasterPersons())
            {
                person.WorkKind = ArchitectureWorkKind.无;
            }
        }

        /// <summary>
        /// 灾难事件
        /// </summary>
        private void zainanshijian()
        {
            var dayInTurn = Session.Parameters.DayInTurn;

            if (Session.Current.Scenario.DaySince < 720 * dayInTurn) return;

            if (youzainan)
            {
                //this.DecreaseFood(GetDisasterPersons().Count * 3000);
                DecreaseFund(GetDisasterPersons().Count * InternalFundCost);
                zhixingzainanshanghai();

                //this.zainan.shengyutianshu--;
                //this.zainan.shengyutianshu -= this.zhenzaijianshaotianshu();

                zainan.shengyutianshu -= dayInTurn;
                zainan.shengyutianshu -= zhenzaijianshaotianshu() * dayInTurn;

                if (zainan.shengyutianshu <= 0)
                {
                    youzainan = false;
                    tingzhizhenzai();
                }

                if (Food <= 0 || Fund <= 0)
                {
                    tingzhizhenzai();
                }
            }
            else
            {
                if (StaticMethods.Random(Session.GlobalVariables.zainanfashengjilv) == 0 && _architectureKind.CountToMerit)
                {
                    var allDisasterKinds = Session.Current.Scenario.GameCommonData.AllDisasterKinds;

                    int kindID = StaticMethods.Random(allDisasterKinds.Count);

                    bool doDisaster = true;
                    if (disasterChanceDecrease.ContainsKey(kindID))
                    {
                        if (GameObject.GetChance(disasterChanceDecrease[kindID]))
                        {
                            doDisaster = false;
                        }
                    }
                    if (disasterChanceIncrease.ContainsKey(kindID))
                    {
                        if (GameObject.GetChance(disasterChanceIncrease[kindID]))
                        {
                            doDisaster = true;
                        }
                    }

                    if (doDisaster && allDisasterKinds.TryGetValue(kindID, out var disasterKind))
                    {
                        zainan.DisasterKind = disasterKind;
                        zainan.shengyutianshu = disasterKind.MinDuration + StaticMethods.Random(disasterKind.MaxDuration - disasterKind.MinDuration);
                        youzainan = true;

                        ExtensionInterface.call("DisasterHappened", new Object[] { Session.Current.Scenario, this, zainan });

                        //发生灾难时不能补充
                        foreach (var military in Militaries)
                        {
                            military.StopRecruitment();
                        }

                        eventManager.Publish(new DisasterOccurredEvent(this, disasterKind.ID));
                    }
                }
            }
        }

        /// <summary>
        /// 赈灾减少天数
        /// </summary>
        /// <returns></returns>
        private int zhenzaijianshaotianshu()
        {
            int disasterRelief = 0;
            foreach (var person in GetDisasterPersons())
            {
                disasterRelief += person.zhenzaiAbility;
            }

            int extraProb = (int)((disasterRelief % 3000) / 30.0f);
            int extraDay = GameObject.GetChance(extraProb) ? 1 : 0;

            return disasterRelief / 3000 + extraDay;
        }

        /// <summary>
        /// 减灾系数
        /// </summary>
        /// <returns></returns>
        private float GetDisasterReductionRate()
        {
            var disasterRelief = 0;
            foreach (var person in GetDisasterPersons())
            {
                disasterRelief += person.zhenzaiAbility;
            }

            var rate = 500.0f / disasterRelief;
            rate = Math.Clamp(rate, 0.01f, 1f);
            return rate;
        }

        private void zhixingzainanshanghai()
        {
            var disasterId = zainan.ID;

            float rate = 1f;
            if (disasterDamageRateDecrease.TryGetValue(disasterId, out var val))
            {
                var reduction = val > 1f ? val / 100f : val;
                rate = Math.Max(0f, rate - reduction);
            }

            var disasterKind = zainan.DisasterKind;
            var disasterReductionRate = GetDisasterReductionRate();

            DecreasePopulation((int)(disasterKind.PopulationDamage * disasterReductionRate * rate));
            DecreaseDomination((int)(disasterKind.DominationDamage * rate));
            this.xiajiangnaijiu((int)(disasterKind.EnduranceDamage * rate));
            this.DecreaseAgriculture((int)(disasterKind.AgricultureDamage * rate));
            this.DecreaseCommerce((int)(disasterKind.CommerceDamage * rate));
            this.DecreaseTechnology((int)(disasterKind.TechnologyDamage * rate));
            this.DecreaseMorale((int)(disasterKind.MoraleDamage * disasterReductionRate * rate));
            this.DecreaseFood((int)(disasterKind.FoodDamage * disasterReductionRate * rate));
            this.DecreaseFund((int)(disasterKind.FundDamage * disasterReductionRate * rate));
            if (disasterKind.TroopDamage > 0)
            {
                foreach (var m in Militaries)
                {
                    int loseTroop = Math.Min(m.Quantity, (int)(disasterKind.TroopDamage * disasterReductionRate * rate));
                    m.DecreaseQuantity(loseTroop);
                    m.IncreaseInjuryQuantity(loseTroop * m.Kind.InjuryChance / 100);
                    m.DecreaseMorale(loseTroop / 100);
                    m.DecreaseCombativity(loseTroop / 100);
                }
            }
            if (disasterKind.OfficerDamage > 0)
            {
                foreach (Person p in Persons)
                {
                    while (GameObject.GetChance(disasterKind.OfficerDamage))
                    {
                        p.InjureRate *= 0.85f;
                        Session.MainGame.mainGameScreen.OnOfficerSick(p);
                        if (p.InjureRate < 0.05 && Session.GlobalVariables.OfficerDieInBattleRate > 0)
                        {
                            p.ToDeath(null, this.BelongedFaction);
                        }
                    }
                }
            }
        }

        public void DecreaseAgriculture(int decrement)
        {
            Agriculture -= decrement;
            Agriculture = Math.Max(Agriculture, 0);
        }

        public void DecreaseCommerce(int decrement)
        {
            Commerce -= decrement;
            Commerce = Math.Max(Commerce, 0);
        }

        public int DecreaseDomination(int decrement)
        {
            if (Domination > decrement)
            {
                Domination -= decrement;
                return decrement;
            }
            else
            {
                Domination = 0;
                return Domination;
            }
        }

        public void xiajiangnaijiu(int decrement)  //灾难下降耐久
        {
            this.Endurance -= decrement;
            if (this.Endurance < 0)
            {
                this.Endurance = 0;
            }
        }

        public int DecreaseEndurance(int decrement)
        {
            SetRecentlyAttacked();

            // 城墙已破时不再扣耐久，也不重复触发破城状态
            if (Endurance <= 0) return 0;

            var realDecrement = 0;
            if (Endurance > decrement)
            {
                Endurance -= decrement;
                realDecrement = decrement;
            }
            else
            {
                // 先记下剩余耐久再清零，破城这一击也要扣设施耐久
                realDecrement = Endurance;
                Endurance = 0;
                RecentlyBreaked = 30;
                WallStateChange();
            }

            DecreaseFacilityEndurance(realDecrement);
            return realDecrement;
        }

        /// <summary>
        /// 降低设施耐久
        /// </summary>
        /// <param name="decrement"></param>
        public void DecreaseFacilityEndurance(int decrement)
        {
            if (decrement > 0)
            {
                var facilityToRemove = new List<Facility>();
                var mitigatedDecrement = (int)(decrement * RateOfFacilityEnduranceDown);

                foreach (Facility facility in Facilities)
                {
                    if (CanRemoveFacility(facility))
                        facility.DecreaseEndurance(mitigatedDecrement);

                    // 设施耐久低于0则拆除
                    if (facility.Endurance <= 0)
                        facilityToRemove.Add(facility);
                }

                DemolishFacility(facilityToRemove);
            }
        }

        public void DecreaseFood(int decrement)
        {
            Food -= decrement;

            Food = Math.Max(Food, 0);
        }

        public void DecreaseFund(int decrement)
        {
            Fund -= decrement;

            Fund = Math.Max(Fund, 0);
        }

        public void DecreaseMorale(int decrement)
        {
            this.Morale -= decrement;
            if (this.Morale < 0)
            {
                this.Morale = 0;
            }
        }

        public int DecreasePopulation(int value)
        {
            var decrement = Math.Min(Population, value);

            Population -= decrement;

            return decrement;
        }

        public int DecreaseMilitaryPopulation(int value)
        {
            var decrement = Math.Min(MilitaryPopulation, value);

            MilitaryPopulation -= decrement;

            return decrement;
        }


        public void DecreaseTechnology(int decrement)
        {
            this.Technology -= decrement;
            if (this.Technology < 0)
            {
                this.Technology = 0;
            }
        }

        private void ClearPersonsSelected()
        {
            foreach (var person in Persons)
            {
                person.Selected = false;
            }
        }

        private List<Person> AISelectPersonIntoTroop_inner(Person leader, bool markSelected = true)
        {
            if (markSelected)
            {
                leader.Selected = true;
            }

            var result = new List<Person>
            {
                leader
            };
            
            return result;
        }

        private bool isPersonAllowedIntoTroop(Person person, Military military, bool offensive)
        {
            if (person.LocationArchitecture != this) return false;

            if (offensive)
            {
                // 进攻出征严格控制疲劳上限，避免武将连轴转把疲劳滚雪球打到 80~110 导致属性腰斩
                if (person.TooTiredToBattle || person.Tiredness >= 50) return false;
                if (person.Tiredness >= 30 && GameObject.Random(Math.Max(2, (60 - person.Tiredness) / 6)) == 0) return false;
                if (person.Command < military.Kind.MinCommand) return false;
            }
            else
            {
                // 守城时平时拒派高疲劳将领，留给轮换休整；城墙危急时放宽至 90 以下，超过 90 优先让城内更清醒将领顶上（实在无人则由兜底逻辑托底）
                bool inCrisis = Endurance <= EnduranceCeiling * 0.4f || Endurance <= 150;
                if (!inCrisis && (person.TooTiredToBattle || person.Tiredness >= 65)) return false;
                if (inCrisis && person.Tiredness >= 90) return false;
                if (!inCrisis && person.Command < military.Kind.MinCommand) return false;
            }

            foreach (KeyValuePair<Condition, float> c in military.Kind.AILeaderConditionWeight)
            {
                if (c.Key.CheckCondition(person) && c.Value <= 0)
                {
                    return false;
                }
            }
            return true;
        }

        private List<Troop> AISelectPersonIntoTroop(Architecture from, Military military, bool offensive)
        {
            var result = new List<Troop>();
            var addedLeaders = new HashSet<Person>();

            var followedLeader = military.FollowedLeader;
            var leader = military.Leader;
            var allPersons = from.GetPersonsExcludeNvGuan();

            // 模拟阶段不提前把武将标成 Selected，避免某支编队被淘汰或排名靠后时把全城强将永久锁死
            if (followedLeader != null 
                && allPersons.Contains(followedLeader) 
                && followedLeader.LocationTroop == null
                && !followedLeader.Selected
                && from.isPersonAllowedIntoTroop(followedLeader, military, offensive))
            {
                var persons = AISelectPersonIntoTroop_inner(followedLeader, false);
                result.Add(Troop.CreateSimulateTroop(persons, military, from.Position));
                addedLeaders.Add(followedLeader);
            }
            else if (leader != null 
                     && military.LeaderExperience >= 10 
                     && (leader.Strength >= 80 || leader.Command >= 80 || leader.HasLeaderValidTitle)
                     && allPersons.Contains(leader) 
                     && leader.LocationTroop == null 
                     && !leader.Selected
                     && from.isPersonAllowedIntoTroop(leader, military, offensive))
            {
                var persons = AISelectPersonIntoTroop_inner(leader, false);
                result.Add(Troop.CreateSimulateTroop(persons, military, from.Position));
                addedLeaders.Add(leader);
            }

            var personsSorted = allPersons;
            // 结合当前疲劳状态排序，自然实现武将轮休，避免反复只抽同一名高疲劳猛将
            double EffectiveLeaderScore(Person p)
            {
                double freshMult = p.Tiredness <= 20 ? 1.0 : Math.Max(0.40, 1.0 - (p.Tiredness - 20) * 0.009);
                return p.FightingForce * freshMult;
            }
            personsSorted.Sort((a, b) => EffectiveLeaderScore(b).CompareTo(EffectiveLeaderScore(a)));

            bool defendInCrisis = !offensive && (from.Endurance <= from.EnduranceCeiling * 0.4f || from.Endurance <= 150);
            int maxGeneralCandidates = Math.Max(6, from.MilitaryCount + 3);
            int generalCandidatesAdded = 0;

            foreach (var person in personsSorted)
            {
                if (person.Selected || person.LocationTroop != null || addedLeaders.Contains(person)) continue;
                if (!from.isPersonAllowedIntoTroop(person, military, offensive)) continue;

                bool hasSpecialtyTitle = person.HasMilitaryKindTitle(military.Kind) || person.HasMilitaryTypeTitle(military.Kind.Type);
                if (!hasSpecialtyTitle && generalCandidatesAdded >= maxGeneralCandidates) continue;

                bool canLeadKind = !offensive
                    || hasSpecialtyTitle
                    || (from.BelongedFaction.AvailableMilitaryKinds.ContainsKey(military.KindID) && military.Kind.RecruitLimit > 10)
                    || person.FightingForce >= Session.Parameters.AIUniqueTroopFightingForceThreshold
                    || defendInCrisis;

                if (canLeadKind)
                {
                    var selectedPersons = AISelectPersonIntoTroop_inner(person, false);
                    result.Add(Troop.CreateSimulateTroop(selectedPersons, military, from.Position));
                    addedLeaders.Add(person);
                    if (!hasSpecialtyTitle)
                    {
                        generalCandidatesAdded++;
                    }
                }
            }

            // 危急守城若按常规条件一个将都挑不出，放开兜底确保有将可派
            if (result.Count == 0 && !offensive)
            {
                foreach (var person in personsSorted)
                {
                    if (person.Selected || person.LocationTroop != null || person.LocationArchitecture != from) continue;
                    var selectedPersons = AISelectPersonIntoTroop_inner(person, false);
                    result.Add(Troop.CreateSimulateTroop(selectedPersons, military, from.Position));
                    break;
                }
            }

            return result;
        }

        private bool HasNeighborReinforcements()
        {
            bool inCrisis = Endurance <= EnduranceCeiling * 0.4f || Endurance <= 150;
            int minMorale = inCrisis ? 50 : 65;
            int minScales = inCrisis ? 6 : 8;
            int maxTiredness = inCrisis ? 75 : 60;
            bool targetIsVital = IsCapital || huangdisuozai || IsStateAdmin || IsMetropolisOrCore;
            bool targetIsMinorCamp = _architectureKind.ID == 4
                || (!_architectureKind.HasAgriculture && !_architectureKind.HasCommerce && EnduranceCeiling < 800);

            long potentialReinforceForce = 0;

            foreach (LinkNode node in this.AIAllLinkNodes.Values)
            {
                if (node.Level > 1) break;

                var arch = node.A;
                if (arch.actuallyUnreachableArch.Contains(this)) continue;
                if (BelongedFaction != arch.BelongedFaction
                    || !arch.HasPerson()
                    || arch.BelongedSection?.AIDetail == null
                    || !arch.BelongedSection.AIDetail.AutoRun)
                {
                    continue;
                }
                if (arch.TotalHostileForce > arch.TotalFriendlyForce) continue;

                int availableOfficers = arch.GetPersonsExcludeNvGuan().Count(p => p != null && p.LocationTroop == null && !p.TooTiredToBattle && p.Tiredness < 55);
                if (availableOfficers <= 0) continue;

                int neighborCombatCount = arch.Militaries.Count(m => m != null && !m.IsTransport && !m.IsFewScaleNeedRetreat && m.Scales >= 5);
                int neighborKeepCount = (!targetIsVital && (arch.FrontLine || arch.HostileLine)) ? 1 : 0;
                int maxSend = Math.Min(availableOfficers, Math.Max(0, neighborCombatCount - neighborKeepCount));
                if (maxSend <= 0) continue;

                int counted = 0;
                foreach (var military in arch.Militaries)
                {
                    if (counted >= maxSend) break;
                    if (military.IsFewScaleNeedRetreat || military.IsTransport) continue;
                    if (military.Tiredness >= maxTiredness) continue;
                    if (this.isArmyNavigableTo(node, military)
                        && military.Morale >= minMorale
                        && military.InjuryQuantity < military.Kind.MinScale
                        && military.Scales >= minScales
                        && arch.Food >= military.FoodCostPerDay * 3)
                    {
                        potentialReinforceForce += military.FightingForce;
                        counted++;
                    }
                }
            }

            if (potentialReinforceForce <= 0) return false;
            double minRescueRatio = targetIsVital ? 0.55 : (targetIsMinorCamp ? 0.85 : 0.72);
            return this.TotalFriendlyForce + potentialReinforceForce >= (long)(this.TotalHostileForce * minRescueRatio * 0.85);
        }

        private void DefensiveCampaign(List<Troop> quickBattleList)
        {
            DateTime beforeStart = DateTime.UtcNow;

            var orientations = new List<Point>();
            var hostileTroopsInView = new List<Troop>();

            if (quickBattleList == null)
            {
                hostileTroopsInView = GetHostileTroopsInView();
                if (hostileTroopsInView.Count <= 0) return;
            }
            else
            {
                hostileTroopsInView = quickBattleList;
            }

            foreach (var troop in hostileTroopsInView)
            {
                orientations.Add(troop.Position);
            }

            if (HasPerson() && HasCampaignableMilitary() && GetAllAvailableArea().Count != 0)
            {
                if (hostileTroopsInView.Count > 0)
                {
                    var troops = GetFriendlyTroopsInView();
                    int troopSent = 0;
                    int militaryCount = MilitaryCount;

                    int opFactor = 2;
                    if (Food > AbundantFood)
                    {
                        opFactor = 5;
                    }
                    else if (Food < EnoughFood)
                    {
                        opFactor = 1;
                    }

                    bool inCrisis = Endurance <= EnduranceCeiling * 0.4f || Endurance <= 150;
                    if (inCrisis || TotalFriendlyForce <= TotalHostileForce * opFactor || troops.Count < 4)
                    {
                        Troop troop2;
                        SortedBoundedSet<Troop> list4 = new SortedBoundedSet<Troop>(Session.Parameters.MaxAITroopCountCandidates, new FightingForceComparer());
                        bool isBesideWater = this.IsBesideWater;

                        ClearPersonsSelected();

                        var sortedMilitaries = Militaries.ToList();
                        sortedMilitaries.Sort((a, b) => b.FightingForce.CompareTo(a.FightingForce));

                        foreach (var military in sortedMilitaries)
                        {
                            if (military.IsTransport || military.Quantity <= 0) continue;
                            if (!inCrisis && military.IsFewScaleNeedRetreat && military.Scales < 5) continue;
                            if (!inCrisis && military.Tiredness >= 65) continue;

                            bool moraleOk = inCrisis ? military.Morale > 15 : military.Morale > 30;
                            bool injuryOk = inCrisis || military.InjuryQuantity < military.Quantity;
                            bool scaleOk = inCrisis || military.Kind.AirOffence || military.Scales >= 2;
                            if ((isBesideWater || (military.Kind.Type != MilitaryType.Navy)) && scaleOk && moraleOk && injuryOk)
                            {
                                var candidates = AISelectPersonIntoTroop(this, military, false);
                                foreach (Troop t in candidates)
                                {
                                    if (t.IsEngineerUnit && EngineerBlueprint.EstimateAIFundAllocation(this, t, offensive: false) <= 0)
                                    {
                                        t.Destroy(true, false);
                                        continue;
                                    }
                                    if (!inCrisis && t.FightingForce < 3000 && t.FightingForce < (this.TotalHostileForce * opFactor - this.TotalFriendlyForce) / 25)
                                    {
                                        t.Destroy(true, false);
                                        continue;
                                    }
                                    if (!inCrisis && t.Army.Scales < 3)
                                    {
                                        t.Destroy(true, false);
                                        continue;
                                    }
                                    if (t.FoodCostPerDay * 3 > this.Food)
                                    {
                                        t.Destroy(true, false);
                                        continue;
                                    }

                                    Troop removed;
                                    list4.Add(t, out removed);
                                    if (removed != null)
                                    {
                                        removed.Destroy(true, false);
                                    }
                                }
                            }
                        }

                        if (list4.Count > 0)
                        {
                            // 评估固守待援：城墙尚稳且敌强我弱时，若有援军在途或邻城可援，先依托城墙固守，避免零星出城送死
                            bool holdBehindWalls = false;
                            if (!inCrisis && quickBattleList == null && TotalHostileForce > 0)
                            {
                                long nearbyFriendlyForce = 0;
                                foreach (var point in ViewArea.Area)
                                {
                                    var friendly = Session.Current.Scenario.GetTroopByPosition(point);
                                    if (friendly != null && friendly.IsFriendly(BelongedFaction))
                                    {
                                        nearbyFriendlyForce += friendly.FightingForce;
                                    }
                                }

                                long incomingReinforcementForce = 0;
                                if (DefensiveLegion != null)
                                {
                                    foreach (var friendly in DefensiveLegion.Troops)
                                    {
                                        if (!ViewArea.HasPoint(friendly.Position))
                                        {
                                            incomingReinforcementForce += friendly.FightingForce;
                                        }
                                    }
                                }

                                long plannedOwnForce = 0;
                                var previewPersons = new HashSet<Person>();
                                var previewMilitaries = new HashSet<Military>();
                                foreach (Troop troop in list4)
                                {
                                    if (previewMilitaries.Contains(troop.Army)) continue;
                                    bool used = false;
                                    foreach (Person p in troop.Candidates)
                                    {
                                        if (p.LocationTroop != null || previewPersons.Contains(p))
                                        {
                                            used = true;
                                            break;
                                        }
                                    }
                                    if (used) continue;

                                    previewMilitaries.Add(troop.Army);
                                    foreach (Person p in troop.Candidates)
                                    {
                                        previewPersons.Add(p);
                                    }
                                    plannedOwnForce += troop.FightingForce;
                                }

                                bool hasReinforcementHope = incomingReinforcementForce > 0 || HasNeighborReinforcements();
                                long immediateForce = nearbyFriendlyForce + plannedOwnForce;

                                if (hasReinforcementHope && immediateForce < TotalHostileForce * 0.75)
                                {
                                    // 有援军可等且当下硬拼处于劣势：先固守待援，等援军抵达近视野后再内外夹击
                                    holdBehindWalls = true;
                                }
                                else if (!hasReinforcementHope && Endurance > EnduranceCeiling * 0.6f && immediateForce < TotalHostileForce * 0.4)
                                {
                                    // 孤城无援但敌我悬殊、城墙还很厚：先借城墙消耗敌军，不急着送死
                                    holdBehindWalls = true;
                                }
                            }

                            if (!holdBehindWalls)
                            {
                                foreach (Troop troop in list4)
                                {
                                    bool personAlreadyOut = false;
                                    foreach (Person p in troop.Candidates)
                                    {
                                        if (p.LocationTroop != null)
                                        {
                                            personAlreadyOut = true;
                                            break;
                                        }
                                    }
                                    if (personAlreadyOut) continue;
                                    bool militaryOut = true;
                                    foreach (var military in Militaries)
                                    {
                                        if (troop.Army == military)
                                        {
                                            militaryOut = false;
                                            break;
                                        }
                                    }
                                    if (militaryOut) continue;

                                    Point? nullable = this.GetCampaignPosition(troop, orientations, troop.Army.Scales > 0);
                                    if (!nullable.HasValue)
                                    {
                                        if (GetAllAvailableArea().Count == 0)
                                        {
                                            break;
                                        }
                                        continue;
                                    }

                                    Person leader = troop.Candidates[0] as Person;
                                    leader.Selected = true;
                                    var candidates = SelectSubOfficersToTroop(troop);

                                    troop2 = this.CreateTroop(candidates, leader, troop.Army, -1, nullable.Value);
                                    this.AllocateAIEngineerFund(troop2, offensive: false);
                                    foreach (var person in candidates)
                                    {
                                        person.Selected = false;
                                    }
                                    troop2.WillArchitecture = this;
                                    if (this.DefensiveLegion == null)
                                    {
                                        this.CreateDefensiveLegion();
                                    }
                                    this.DefensiveLegion.AddTroop(troop2);
                                    //this.PostCreateTroop(troop2, false);
                                    this.TotalFriendlyForce += troop2.FightingForce;
                                    troopSent++;

                                    if (this.TotalFriendlyForce > this.TotalHostileForce * opFactor && troops.Count + troopSent >= 4)
                                    {
                                        break;
                                    }
                                }
                            }

                            foreach (Troop t in list4)
                            {
                                t.Destroy(true, false);
                            }
                        }

                        ClearPersonsSelected();
                    }
                }
            }
            else if (!HasPerson() && HasCampaignableMilitary())
            {
                int totalHostilePersonCount = 0;
                foreach (Troop troop in this.GetHostileTroopsInView())
                {
                    totalHostilePersonCount += troop.PersonCount;
                }
                int send = totalHostilePersonCount / 2;
                foreach (Architecture a in this.BelongedSection.Architectures)
                {
                    if (a == this) continue;
                    if (a.HasHostileTroopsInView()) continue;

                    if (a.PersonCount <= send) continue;

                    this.CallPeople(a, send);

                }
            }

            //not enough defensive troop, call for reinforcements!!
            bool defInCrisis = Endurance <= EnduranceCeiling * 0.4f || Endurance <= 150;
            float wallLossRatio = EnduranceCeiling > 0 ? Math.Max(0f, (EnduranceCeiling * 0.6f - this.Endurance) / EnduranceCeiling) : 0f;
            float rate = Math.Max(1.35f, 1.35f + wallLossRatio);
            int minReinforceMorale = defInCrisis ? 50 : 65;
            int minReinforceScales = defInCrisis ? 6 : 8;
            int maxReinforceTiredness = defInCrisis ? 75 : 60;
            bool targetIsVital = IsCapital || huangdisuozai || IsStateAdmin || IsMetropolisOrCore;
            bool targetIsMinorCamp = _architectureKind.ID == 4
                || (!_architectureKind.HasAgriculture && !_architectureKind.HasCommerce && EnduranceCeiling < 800);

            if (quickBattleList == null && this.TotalFriendlyForce < this.TotalHostileForce * rate)
            {
                // 第一阶段：跨全部邻城汇总可派出的有效援军并做全局胜算评估，避免明知兵力悬殊还零星派几百上千残兵去送人头
                var plannedReinforcements = new List<(Architecture arch, Troop simTroop, int plannedFund)>();
                var allTempSupportTroops = new List<Troop>();
                long plannedForceSum = 0;
                long neededForce = (long)(this.TotalHostileForce * rate) - this.TotalFriendlyForce;
                int plannedCombatCount = 0;
                bool existingHasCombat = this.DefensiveLegion != null
                    && this.DefensiveLegion.Troops.Any(t => !t.Destroyed && t.Army != null && t.Army.Kind.Type != MilitaryType.SiegeEquipment);

                foreach (LinkNode i in this.AIAllLinkNodes.Values)
                {
                    if (i.Level > 1) break;
                    if (plannedForceSum >= neededForce) break;

                    var architecture = i.A;

                    if (architecture.actuallyUnreachableArch.Contains(this)) continue;

                    if (BelongedFaction != architecture.BelongedFaction
                        || !architecture.HasPerson()
                        || architecture.BelongedSection?.AIDetail == null
                        || !architecture.BelongedSection.AIDetail.AutoRun
                        || architecture.TotalHostileForce > architecture.TotalFriendlyForce)
                    {
                        continue;
                    }

                    // 城墙濒危且当前守军极弱时，过远邻城赶到前城池已破，不再徒劳远调送兵
                    double rescueDist = Session.Current.Scenario.GetDistance(architecture.ArchitectureArea, this.ArchitectureArea);
                    if (this.Endurance <= 100 && this.TotalFriendlyForce < this.TotalHostileForce * 0.35 && rescueDist > 14.0)
                    {
                        continue;
                    }

                    // 邻城自身处于敌对前线且兵力单薄时，非救都城/名城/州治不抽空最后 1 队守军
                    int neighborCombatCount = architecture.Militaries.Count(m => m != null && !m.IsTransport && !m.IsFewScaleNeedRetreat && m.Scales >= 5);
                    int neighborKeepCount = (!targetIsVital && (architecture.FrontLine || architecture.HostileLine)) ? 1 : 0;
                    int neighborMaxSend = Math.Max(0, neighborCombatCount - neighborKeepCount);
                    if (neighborMaxSend <= 0) continue;

                    SortedBoundedSet<Troop> supportList = new SortedBoundedSet<Troop>(Session.Parameters.MaxAITroopCountCandidates, new FightingForceComparer());
                    architecture.ClearPersonsSelected();

                    var sortedSupportMilitaries = architecture.Militaries.ToList();
                    sortedSupportMilitaries.Sort((a, b) => b.FightingForce.CompareTo(a.FightingForce));

                    foreach (var military in sortedSupportMilitaries)
                    {
                        if (military.IsFewScaleNeedRetreat || military.IsTransport) continue;
                        if (military.Tiredness >= maxReinforceTiredness) continue;
                        if (military.Scales < minReinforceScales) continue;

                        if (this.isArmyNavigableTo(i, military) && (military.Morale >= minReinforceMorale) && (military.InjuryQuantity < military.Kind.MinScale))
                        {
                            var candidates = architecture.AISelectPersonIntoTroop(architecture, military, true);
                            foreach (var t in candidates)
                            {
                                // 实兵规模与战力双门槛（原 && 条件允许顶级名将带几百残兵绕过门槛送死）
                                if (t.FightingForce < 10000 || t.Army.Scales < minReinforceScales)
                                {
                                    t.Destroy(true, false);
                                    continue;
                                }
                                if (t.FoodCostPerDay * 3 > architecture.Food)
                                {
                                    t.Destroy(true, false);
                                    continue;
                                }
                                if (t.IsEngineerUnit && EngineerBlueprint.EstimateAIFundAllocation(architecture, t, offensive: false) <= 0)
                                {
                                    t.Destroy(true, false);
                                    continue;
                                }

                                Troop removed;
                                supportList.Add(t, out removed);
                                if (removed != null)
                                {
                                    removed.Destroy(true, false);
                                }
                            }
                        }
                    }

                    if (supportList.Count > 0)
                    {
                        var usedPersons = new HashSet<Person>();
                        var usedMilitaries = new HashSet<Military>();
                        int sentFromNeighbor = 0;
                        int simNeighborFund = architecture.Fund;

                        foreach (Troop troop in supportList)
                        {
                            allTempSupportTroops.Add(troop);
                            if (plannedForceSum >= neededForce || sentFromNeighbor >= neighborMaxSend) continue;

                            bool personAlreadyOut = false;
                            foreach (Person p in troop.Candidates)
                            {
                                if (p.LocationTroop != null || usedPersons.Contains(p))
                                {
                                    personAlreadyOut = true;
                                    break;
                                }
                            }
                            if (personAlreadyOut) continue;
                            if (usedMilitaries.Contains(troop.Army) || !architecture.Militaries.Contains(troop.Army)) continue;

                            bool isSiege = troop.Army?.Kind?.Type == MilitaryType.SiegeEquipment;
                            int engFund = 0;
                            if (isSiege)
                            {
                                if (plannedCombatCount == 0 && !existingHasCombat) continue;
                                if (troop.IsEngineerUnit)
                                {
                                    engFund = EngineerBlueprint.EstimateAIFundAllocation(architecture, troop, offensive: false, simNeighborFund);
                                    if (engFund <= 0) continue;
                                }
                            }

                            usedMilitaries.Add(troop.Army);
                            foreach (Person p in troop.Candidates)
                            {
                                usedPersons.Add(p);
                            }
                            if (engFund > 0) simNeighborFund = Math.Max(0, simNeighborFund - engFund);
                            if (!isSiege) plannedCombatCount++;

                            plannedReinforcements.Add((architecture, troop, engFund));
                            plannedForceSum += troop.FightingForce;
                            sentFromNeighbor++;
                        }
                    }

                    architecture.ClearPersonsSelected();
                }

                // 第二阶段：止损门禁——若已投入/在途友军 + 全部可派邻城援军 + 守城可用战力仍显著打不过敌军，果断止损不添油送死
                long projectedFriendlyForce = this.TotalFriendlyForce + plannedForceSum;
                if (this.Endurance > 150 && this.HasPerson())
                {
                    // 若城内仍有整编守军正依托城墙固守待援，计入可协同夹击的约 75% 战力
                    long ownReadyForce = 0;
                    int ownReadyCap = this.GetPersonsExcludeNvGuan().Count;
                    int ownCnt = 0;
                    foreach (var m in this.Militaries)
                    {
                        if (ownCnt >= ownReadyCap) break;
                        if (m == null || m.IsTransport || m.Scales < 5 || m.Morale < 35) continue;
                        ownReadyForce += m.FightingForce;
                        ownCnt++;
                    }
                    projectedFriendlyForce += (long)(ownReadyForce * 0.75);
                }

                double minRescueRatio = targetIsVital ? 0.55 : (targetIsMinorCamp ? 0.85 : 0.72);
                bool rescueWorthwhile = plannedReinforcements.Count > 0
                    && plannedCombatCount + (existingHasCombat ? 1 : 0) > 0
                    && projectedFriendlyForce >= (long)(this.TotalHostileForce * minRescueRatio);

                if (rescueWorthwhile)
                {
                    foreach (var (architecture, troop, _) in plannedReinforcements)
                    {
                        if (this.TotalFriendlyForce >= this.TotalHostileForce * rate) break;

                        bool personAlreadyOut = false;
                        foreach (Person p in troop.Candidates)
                        {
                            if (p.LocationTroop != null)
                            {
                                personAlreadyOut = true;
                                break;
                            }
                        }
                        if (personAlreadyOut) continue;
                        if (!architecture.Militaries.Contains(troop.Army)) continue;

                        Point? nullable = architecture.GetCampaignPosition(troop, orientations, troop.Army.Scales > 0);
                        if (!nullable.HasValue) continue;

                        var leader = troop.Candidates[0];
                        leader.Selected = true;
                        var candidates = architecture.SelectSubOfficersToTroop(troop);
                        Troop troop2 = architecture.CreateTroop(candidates, leader, troop.Army, -1, nullable.Value);
                        architecture.AllocateAIEngineerFund(troop2, offensive: false);
                        foreach (var person in candidates)
                        {
                            person.Selected = false;
                        }
                        troop2.WillArchitecture = this;
                        if (this.DefensiveLegion == null)
                        {
                            this.CreateDefensiveLegion();
                        }
                        this.DefensiveLegion.AddTroop(troop2);
                        this.TotalFriendlyForce += troop2.FightingForce;
                    }
                }

                foreach (Troop t in allTempSupportTroops)
                {
                    t.Destroy(true, false);
                }
            }
        }

        private bool isArmyNavigableTo(LinkKind kind, Military military)
        {
            return Session.GlobalVariables.LandArmyCanGoDownWater ||
                ((kind == LinkKind.Land && military.Kind.Type != MilitaryType.Navy) || (kind == LinkKind.Water && military.Kind.Type == MilitaryType.Navy) || kind == LinkKind.Both);
        }

        private bool isArmyNavigableTo(LinkNode targetNode, Military military)
        {
            return Session.GlobalVariables.LandArmyCanGoDownWater ||
                ((targetNode.Kind == LinkKind.Land && military.Kind.Type != MilitaryType.Navy) || (targetNode.Kind == LinkKind.Water && military.Kind.Type == MilitaryType.Navy) || targetNode.Kind == LinkKind.Both);
        }

        /// <summary>
        /// 拆除所有粮道
        /// </summary>
        public void DemolishAllRouteways()
        {
            foreach (Routeway routeway in Routeways.ToList())
            {
                Session.Current.Scenario.RemoveRouteway(routeway);
            }
        }

        /// <summary>
        /// 上限下降后将当前内政与城防数值即时收敛到新上限
        /// </summary>
        private void ClampInternalStatsToCeilings()
        {
            if (this.Agriculture > this.AgricultureCeiling) this.Agriculture = this.AgricultureCeiling;
            if (this.Commerce > this.CommerceCeiling) this.Commerce = this.CommerceCeiling;
            if (this.Technology > this.TechnologyCeiling) this.Technology = this.TechnologyCeiling;
            if (this.Domination > this.DominationCeiling) this.Domination = this.DominationCeiling;
            if (this.Morale > this.MoraleCeiling) this.Morale = this.MoraleCeiling;
            if (this.Endurance > this.EnduranceCeiling) this.Endurance = this.EnduranceCeiling;
        }

        /// <summary>
        /// 仅对因拆除/替换设施而实际下降的那部分上限做扣减，避免拆无关建筑时误砍其他停用设施正在缓慢回落的属性
        /// </summary>
        private void ClampStatsForCeilingDrop(int oldAgr, int oldCom, int oldTech, int oldDom, int oldMor, int oldEnd)
        {
            if (this.AgricultureCeiling < oldAgr && this.Agriculture > this.AgricultureCeiling)
            {
                this.Agriculture = Math.Max(this.AgricultureCeiling, this.Agriculture - (oldAgr - this.AgricultureCeiling));
            }
            if (this.CommerceCeiling < oldCom && this.Commerce > this.CommerceCeiling)
            {
                this.Commerce = Math.Max(this.CommerceCeiling, this.Commerce - (oldCom - this.CommerceCeiling));
            }
            if (this.TechnologyCeiling < oldTech && this.Technology > this.TechnologyCeiling)
            {
                this.Technology = Math.Max(this.TechnologyCeiling, this.Technology - (oldTech - this.TechnologyCeiling));
            }
            if (this.DominationCeiling < oldDom && this.Domination > this.DominationCeiling)
            {
                this.Domination = Math.Max(this.DominationCeiling, this.Domination - (oldDom - this.DominationCeiling));
            }
            if (this.MoraleCeiling < oldMor && this.Morale > this.MoraleCeiling)
            {
                this.Morale = Math.Max(this.MoraleCeiling, this.Morale - (oldMor - this.MoraleCeiling));
            }
            if (this.EnduranceCeiling < oldEnd && this.Endurance > this.EnduranceCeiling)
            {
                this.Endurance = Math.Max(this.EnduranceCeiling, this.Endurance - (oldEnd - this.EnduranceCeiling));
            }
        }

        private void InvalidateExpectedResourceCaches()
        {
            ExpectedFoodCache = -1;
            ExpectedFundCache = -1;
        }

        /// <summary>
        /// 拆除设施
        /// </summary>
        /// <param name="facility"></param>
        public void DemolishFacility(Facility facility)
        {
            if (facility == null) return;

            int oldAgrCeiling = this.AgricultureCeiling;
            int oldComCeiling = this.CommerceCeiling;
            int oldTechCeiling = this.TechnologyCeiling;
            int oldDomCeiling = this.DominationCeiling;
            int oldMorCeiling = this.MoraleCeiling;
            int oldEndCeiling = this.EnduranceCeiling;

            // 无条件消除影响（内部通过 HashSet.Remove 判重，不会重复扣减，避免状态不同步时残留影响）
            Influence.PurifyInfluenceList(facility.Influences, this, Applier.Facility, facility.ID);

            Facilities.Remove(facility);
            Session.Current.Scenario.Facilities.Remove(facility.ID);

            if (facility.ID == UpgradingFacilityId)
            {
                BuildingFacility = -1;
                BuildingDaysLeft = 0;
                UpgradingFacilityId = -1;
            }

            SyncFacilityEnabledFlag();
            ClampStatsForCeilingDrop(oldAgrCeiling, oldComCeiling, oldTechCeiling, oldDomCeiling, oldMorCeiling, oldEndCeiling);
            InvalidateExpectedResourceCaches();

            ExtensionInterface.call("FacilityDemolished", new Object[] { Session.Current.Scenario, this, facility });
        }

        /// <summary>
        /// 批量拆除设施
        /// </summary>
        /// <param name="facilities"></param>
        public void DemolishFacility(List<Facility> facilities)
        {
            foreach (var facility in facilities)
            {
                DemolishFacility(facility);
            }
        }

        public bool DestroyAvail()
        {
            return ((this.MovablePersons.Count > 0 && (this.Fund >= this.DestroyArchitectureFund)) && (this.GetDestroyArchitectureArea().Count > 0));
        }

        public bool DetailAvail()
        {
            return (Session.GlobalVariables.SkyEye || this.CurrentPlayerOwned());
        }

        private void DetectAmbush(Troop troop, InformationLevel level)
        {
            int chance = 40 - troop.Leader.Calmness;
            if (level <= InformationLevel.Medium)
            {
                if (troop.OnlyBeDetectedByHighLevelInformation)
                {
                    return;
                }
            }
            else
            {
                chance *= 3;
            }
            if (GameObject.GetChance(chance))
            {
                troop.AmbushDetected(troop);
            }
        }

        private void DetectAmbushTroop()
        {
            if (this.BelongedFaction != null)
            {
                GameArea longViewArea = this.LongViewArea;
                foreach (Point point in longViewArea.Area)
                {
                    this.CheckAmbushTroop(point);
                }
            }
        }

        /// <summary>
        /// 将内政随机产出折算回 1 格小城等价的武将成长单位，消除“大城格数越多、内政分母越大导致武将种田经验反倒腰斩”的倒挂
        /// </summary>
        private int GetNormalizedInternalExpUnit(int randomValue)
        {
            if (randomValue <= 0) return 0;
            if (this.AreaCount <= 1) return randomValue;
            return StaticMethods.GetRandomValue(randomValue * (500 + (150 * (this.AreaCount - 1))), 500);
        }

        private void DevelopAgriculture()
        {
            if (this.Agriculture < this.AgricultureCeiling)
            {
                foreach (var person in GetAgriculturePersons())
                {
                    if (!person.InternalNoFundNeeded)
                    {
                        if (this.Fund < this.InternalFundCost)
                        {
                            continue;
                        }
                        this.DecreaseFund(this.InternalFundCost);
                    }
                    int randomValue = StaticMethods.GetRandomValue((int)((person.AgricultureAbility * this.CurrentRateOfInternal) * Session.Parameters.InternalRate), 500 + (150 * (this.AreaCount - 1)));
                    if (randomValue > 0)
                    {
                        int expUnit = GetNormalizedInternalExpUnit(randomValue);
                        person.AddInternalExperience(expUnit * 2);
                        person.AddPoliticsExperience(expUnit * 2);
                        person.AddGlamourExperience(expUnit * 2);
                        person.IncreaseReputation(expUnit * 4);
                        person.IncreaseOfficerMerit(expUnit * 4);
                        if (GameObject.Random(360 / Session.Current.Scenario.Parameters.DayInTurn) == 0)
                        {
                            person.IncreaseKarma(1);
                        }
                        this.BelongedFaction.IncreaseReputation(randomValue * person.MultipleOfAgricultureReputation);
                        this.BelongedFaction.IncreaseTechniquePoint((randomValue * person.MultipleOfAgricultureTechniquePoint) * 100);
                        this.IncreaseAgriculture(randomValue);
                    }
                }
            }
        }

        private void DevelopArmy()
        {
            foreach (var military in Militaries)
            {
                military.Recovery(MultipleOfRecovery);

                RecruitmentMilitary(military);
            }
            TrainMilitary();
        }

        private void DevelopCommerce()
        {
            if (this.Commerce < this.CommerceCeiling)
            {
                foreach (var person in GetCommercePersons())
                {
                    if (!person.InternalNoFundNeeded)
                    {
                        if (this.Fund < this.InternalFundCost)
                        {
                            continue;
                        }
                        this.DecreaseFund(this.InternalFundCost);
                    }
                    int randomValue = StaticMethods.GetRandomValue((int)((person.CommerceAbility * this.CurrentRateOfInternal) * Session.Parameters.InternalRate), 500 + (150 * (this.AreaCount - 1)));
                    if (randomValue > 0)
                    {
                        int expUnit = GetNormalizedInternalExpUnit(randomValue);
                        person.AddInternalExperience(expUnit * 2);
                        person.AddIntelligenceExperience(expUnit);
                        person.AddPoliticsExperience(expUnit * 2);
                        person.AddGlamourExperience(expUnit);
                        person.IncreaseReputation(expUnit * 4);
                        person.IncreaseOfficerMerit(expUnit * 4);
                        if (GameObject.Random(540 / Session.Current.Scenario.Parameters.DayInTurn) == 0)
                        {
                            person.IncreaseKarma(1);
                        }
                        this.BelongedFaction.IncreaseReputation(randomValue * person.MultipleOfCommerceReputation);
                        this.BelongedFaction.IncreaseTechniquePoint((randomValue * person.MultipleOfCommerceTechniquePoint) * 100);
                        this.IncreaseCommerce(randomValue);
                    }
                }
            }
        }

        public void DevelopDay()
        {
            if (_architectureKind.HasAgriculture)
            {
                this.DevelopAgriculture();
            }
            if (_architectureKind.HasCommerce)
            {
                this.DevelopCommerce();
            }
            if (_architectureKind.HasTechnology)
            {
                this.DevelopTechnology();
            }
            if (_architectureKind.HasDomination)
            {
                this.DevelopDomination();
            }
            if (_architectureKind.HasMorale)
            {
                this.DevelopMorale();
            }
            if (_architectureKind.HasEndurance)
            {
                this.DevelopEndurance();
            }
            if (_architectureKind.HasPopulation)
            {
                this.DevelopPopulation();
            }
            this.DevelopArmy();
            this.ClearWork();
        }

        public void DevelopDayNoFaction()
        {
            this.DevelopPopulation();
        }

        private void DevelopDomination()
        {
            if (this.Domination < this.DominationCeiling)
            {
                foreach (var person in GetDomintaionPersons())
                {
                    if (!person.InternalNoFundNeeded)
                    {
                        if (this.Fund < this.InternalFundCost)
                        {
                            continue;
                        }
                        this.DecreaseFund(this.InternalFundCost);
                    }
                    int randomValue = StaticMethods.GetRandomValue((int)((person.DominationAbility * this.CurrentRateOfInternal) * Session.Parameters.InternalRate), 500 + (150 * (this.AreaCount - 1)));
                    if (randomValue > 0)
                    {
                        int expUnit = GetNormalizedInternalExpUnit(randomValue);
                        person.AddInternalExperience(expUnit * 2);
                        person.AddStrengthExperience(expUnit * 2);
                        person.AddCommandExperience(expUnit);
                        person.AddGlamourExperience(expUnit);
                        person.IncreaseReputation(expUnit * 4);
                        person.IncreaseOfficerMerit(expUnit * 4);
                        if (GameObject.Random((190 - person.PersonalLoyalty * 10) / Session.Current.Scenario.Parameters.DayInTurn) == 0)
                        {
                            person.IncreaseKarma(1);
                        }
                        else if (GameObject.Random((160 + person.PersonalLoyalty * person.PersonalLoyalty * 20) / Session.Current.Scenario.Parameters.DayInTurn) == 0)
                        {
                            person.DecreaseKarma(1);
                        }
                        this.BelongedFaction.IncreaseReputation(randomValue * person.MultipleOfDominationReputation);
                        this.BelongedFaction.IncreaseTechniquePoint((randomValue * person.MultipleOfDominationTechniquePoint) * 100);
                        this.IncreaseDomination(randomValue);
                    }
                }
            }
        }

        private void DevelopEndurance()
        {
            if ((this.Endurance < this.EnduranceCeiling) && ((this.Endurance != 0) || !this.HasContactHostileTroop(this.BelongedFaction)))
            {
                foreach (var person in GetEndurancePersons())
                {
                    if (!person.InternalNoFundNeeded)
                    {
                        if (this.Fund < this.InternalFundCost)
                        {
                            continue;
                        }
                        this.DecreaseFund(this.InternalFundCost);
                    }
                    float endurOfficeMult = 1f + this.GetMilitaryDeputyEnduranceBonus();
                    int randomValue = StaticMethods.GetRandomValue((int)((person.EnduranceAbility * this.CurrentRateOfInternal * endurOfficeMult) * Session.Parameters.InternalRate), 500 + (150 * (this.AreaCount - 1)));
                    if (this.IsSurrounded()) { randomValue = randomValue / 10; }
                    if (randomValue > 0)
                    {
                        int expUnit = GetNormalizedInternalExpUnit(randomValue);
                        person.AddInternalExperience(expUnit * 2);
                        person.AddStrengthExperience(expUnit);
                        person.AddCommandExperience(expUnit);
                        person.AddIntelligenceExperience(expUnit);
                        person.AddPoliticsExperience(expUnit);
                        person.IncreaseReputation(expUnit * 4);
                        person.IncreaseOfficerMerit(expUnit * 4);
                        this.BelongedFaction.IncreaseReputation(randomValue * person.MultipleOfEnduranceReputation);
                        this.BelongedFaction.IncreaseTechniquePoint((randomValue * person.MultipleOfEnduranceTechniquePoint) * 100);
                        this.IncreaseEndurance(randomValue);
                    }
                }
            }
        }

        public void DevelopFood()
        {
            this.IncreaseFood(this.ExpectedFood);
        }

        public void DevelopFund()
        {
            this.IncreaseFund(this.ExpectedFund);
        }

        public int ExpectedSalary
        {
            get
            {
                if (BelongedFaction == null || BelongedFaction.IsAlien) return 0;
                var sum = 0;
                foreach (Person p in Persons)
                {
                    sum += p.Salary;
                }

                return sum;
            }
        }

        public int ExpectedGarrisonFood
        {
            get
            {
                if (BelongedFaction == null || BelongedFaction.IsAlien) return 0;
                long sum = 0;
                foreach (var military in Militaries)
                {
                    sum += military.GarrisonFoodCostPerMonth;
                }
                return (int)Math.Clamp(sum, 0L, int.MaxValue);
            }
        }

        public int ExpectedGarrisonFund
        {
            get
            {
                if (BelongedFaction == null || BelongedFaction.IsAlien) return 0;
                long sum = 0;
                foreach (var military in Militaries)
                {
                    sum += military.GarrisonFundCostPerMonth;
                }
                return (int)Math.Clamp(sum, 0L, int.MaxValue);
            }
        }

        /// <summary>
        /// 归属本城供养的出征部队列表（优先由出发城供养；若出发城已失守则转由势力都城承接）
        /// </summary>
        public List<Troop> GetSupportedCampaignTroops()
        {
            var result = new List<Troop>();
            if (BelongedFaction == null || BelongedFaction.IsAlien) return result;

            bool isCapital = BelongedFaction.Capital == this;
            foreach (var troop in BelongedFaction.Troops)
            {
                if (troop == null || troop.Destroyed || troop.Army == null) continue;
                if (troop.Army.CampaignFundCostPerMonth <= 0) continue;

                var home = troop.StartingArchitecture;
                bool homeOwned = home != null && home.BelongedFaction == BelongedFaction;
                if ((homeOwned && home == this) || (!homeOwned && isCapital))
                {
                    result.Add(troop);
                }
            }
            return result;
        }

        public int ExpectedCampaignFund
        {
            get
            {
                if (BelongedFaction == null || BelongedFaction.IsAlien) return 0;
                long sum = 0;
                bool isCapital = BelongedFaction.Capital == this;
                foreach (var troop in BelongedFaction.Troops)
                {
                    if (troop == null || troop.Destroyed || troop.Army == null) continue;
                    int cost = troop.Army.CampaignFundCostPerMonth;
                    if (cost <= 0) continue;

                    var home = troop.StartingArchitecture;
                    bool homeOwned = home != null && home.BelongedFaction == BelongedFaction;
                    if ((homeOwned && home == this) || (!homeOwned && isCapital))
                    {
                        sum += cost;
                    }
                }
                return (int)Math.Clamp(sum, 0L, int.MaxValue);
            }
        }

        /// <summary>
        /// 城池与本势力都城的直线行政距离（格数），都城自身为 0
        /// </summary>
        public double AdminDistanceToCapital
        {
            get
            {
                if (BelongedFaction == null || BelongedFaction.Capital == null || BelongedFaction.Capital == this)
                {
                    return 0;
                }
                return Session.Current.Scenario.GetDistance(this.ArchitectureArea, BelongedFaction.Capital.ArchitectureArea);
            }
        }

        /// <summary>
        /// 计算行政距离治理成本率及各项减免明细：
        /// 势力城池 <= 2、异族、无商业据点或京畿免征半径内免征；
        /// 超出免征半径后每 10 格 +1.5%（封顶 AdminDistanceMaxRate），受州治所(-35%)、同大区(-20%)、县令政治(最高-30%)减免。
        /// </summary>
        public void GetAdminCostBreakdown(
            out double distance,
            out float rawRate,
            out bool hasStateAdminDiscount,
            out bool sameRegionDiscount,
            out float mayorDiscount,
            out float finalRate)
        {
            distance = AdminDistanceToCapital;
            rawRate = 0f;
            hasStateAdminDiscount = false;
            sameRegionDiscount = false;
            mayorDiscount = 0f;
            finalRate = 0f;

            if (BelongedFaction == null || BelongedFaction.IsAlien || BelongedFaction.Capital == null || BelongedFaction.Capital == this)
            {
                return;
            }
            if (BelongedFaction.ArchitectureCount <= 2 || !_architectureKind.HasCommerce)
            {
                return;
            }
            float maxRate = FactionScaleHelper.GetEffectiveAdminMaxRate();
            if (maxRate <= 0f)
            {
                return;
            }

            int freeRadius = FactionScaleHelper.GetEffectiveAdminFreeRadius();
            double excess = distance - freeRadius;
            if (excess <= 0)
            {
                return;
            }

            rawRate = (float)Math.Min(maxRate, (excess / 10.0) * 0.015);
            float rate = rawRate;

            var sc = CityOfficeSettings.StateControl;
            if (LocationState?.StateAdmin != null
                && (LocationState.StateAdmin == this
                    || (LocationState.StateAdmin.StateAdminEffectAvail() && IsFriendlyWithoutTruce(LocationState.StateAdmin.BelongedFaction))))
            {
                Faction ctrlFaction = LocationState.StateAdmin.BelongedFaction;
                GetStateControlInfo(ctrlFaction, out _, out _, out float stateCtrlFactor);
                float friendScale = ctrlFaction == BelongedFaction ? 1.0f : 0.5f;
                float govQuality = LocationState.StateAdmin.GetStateGovernorQualityFactor();
                float stateDisc = Math.Clamp(sc.BaseStateAdminDiscount * stateCtrlFactor * govQuality * friendScale, 0f, sc.BaseStateAdminDiscount);
                if (stateDisc > 0.005f)
                {
                    hasStateAdminDiscount = true;
                    rate *= (1f - stateDisc);
                }
            }

            if (LocationState?.LinkedRegion != null
                && BelongedFaction.Capital.LocationState?.LinkedRegion == LocationState.LinkedRegion)
            {
                sameRegionDiscount = true;
                rate *= 0.80f;
            }

            float localGovDiscount = 0f;
            var effGov = EffectiveGovernor;
            if (effGov != null && effGov.Politics > 50)
            {
                float cap = OfficeTierConfig.AdminDiscountCap;
                float rankMult = GetGovernorRankEfficiencyMultiplier(effGov);
                localGovDiscount = (float)Math.Clamp(((effGov.Politics - 50) / 150.0) * cap / 0.30 * rankMult, 0.0, cap);
            }
            if (CivilDeputy != null && CivilDeputy.Status != PersonStatus.Captive && CivilDeputy.Politics > 50)
            {
                float cCap = CityOfficeSettings.CivilDeputy.AdminDiscountMax;
                localGovDiscount += (float)Math.Clamp(((CivilDeputy.Politics - 50) / 50.0) * cCap * Math.Max(0.25f, CivilDeputyOnDutyFactor), 0.0, cCap);
            }
            GetStateGovernorAura(out _, out float stateGovExtraDisc, out _, out _);
            localGovDiscount += stateGovExtraDisc;
            mayorDiscount = Math.Clamp(localGovDiscount, 0f, 0.50f);
            if (mayorDiscount > 0.001f)
            {
                rate *= (1f - mayorDiscount);
            }

            finalRate = Math.Clamp(rate, 0f, maxRate);
        }

        public float AdminCostRate
        {
            get
            {
                GetAdminCostBreakdown(out _, out _, out _, out _, out _, out float finalRate);
                return finalRate;
            }
        }

        /// <summary>
        /// 城池每月行政距离治理成本（按商业月收入比例折算，避免远疆小城刚性破产）
        /// </summary>
        public int ExpectedAdminCost
        {
            get
            {
                if (!_architectureKind.HasCommerce) return 0;
                float rate = AdminCostRate;
                if (rate <= 0f) return 0;
                return (int)Math.Round(ExpectedFund * rate);
            }
        }

        /// <summary>
        /// 本城作为都城时，每月预计入账的势力地域物产通商资金红利
        /// </summary>
        public int ExpectedTradeIncome
        {
            get
            {
                if (BelongedFaction == null || BelongedFaction.Capital != this) return 0;
                return ResourceTradeHelper.GetFactionMonthlyTradeFundOnly(BelongedFaction);
            }
        }

        /// <summary>
        /// 本城作为都城时，每月预计入账的势力地域物产通商粮草红利
        /// </summary>
        public int ExpectedTradeFoodIncome
        {
            get
            {
                if (BelongedFaction == null || BelongedFaction.Capital != this) return 0;
                return ResourceTradeHelper.GetFactionMonthlyTradeFoodOnly(BelongedFaction);
            }
        }

        /// <summary>
        /// 本城作为都城时，每月初需对外缴纳的外交定期贡赋总额
        /// </summary>
        public int ExpectedTributeExpense
        {
            get
            {
                if (BelongedFaction == null || BelongedFaction.Capital != this) return 0;
                return DiplomacyTreatyHelper.GetMonthlyTributeExpense(BelongedFaction);
            }
        }

        /// <summary>
        /// 本城作为都城时，每月初预计收取的外交定期贡赋总额（因存在对方违约可能，不直接计入常规月净收入）
        /// </summary>
        public int ExpectedTributeIncome
        {
            get
            {
                if (BelongedFaction == null || BelongedFaction.Capital != this) return 0;
                return DiplomacyTreatyHelper.GetMonthlyTributeIncome(BelongedFaction);
            }
        }

        /// <summary>
        /// 城池每月固定财政支出（设施维持 + 粮道维持 + 驻军月饷 + 出征月饷 + 武将月俸 + 行政距离治理成本 + 定期贡赋）
        /// </summary>
        public int ExpectedMonthlyFundExpense
        {
            get
            {
                long sum = (long)FacilityMaintenanceCost * 30
                    + (long)RoutewayActiveCost * 30
                    + ExpectedGarrisonFund
                    + ExpectedCampaignFund
                    + ExpectedSalary
                    + ExpectedAdminCost
                    + ExpectedTributeExpense;
                return (int)Math.Clamp(sum, 0L, int.MaxValue);
            }
        }

        public int ExpectedNetFund => (_architectureKind.HasCommerce ? ExpectedFund : 0) + ExpectedTradeIncome - ExpectedMonthlyFundExpense;

        public int ExpectedNetFood => (_architectureKind.HasAgriculture ? ExpectedFood : 0) + ExpectedTradeFoodIncome - ExpectedGarrisonFood;

        public void PayAdminCost()
        {
            int need = ExpectedAdminCost;
            if (need <= 0) return;

            if (Fund >= need)
            {
                DecreaseFund(need);
            }
            else
            {
                double shortageRatio = 1.0 - (double)Math.Max(0, Fund) / need;
                if (Fund > 0)
                {
                    DecreaseFund(Fund);
                }
                if (_architectureKind.HasDomination)
                {
                    int domLoss = Math.Clamp((int)Math.Ceiling(shortageRatio * 3), 1, 3);
                    DecreaseDomination(domLoss);
                }
            }
        }

        public void PayGarrisonUpkeep()
        {
            if (BelongedFaction == null || BelongedFaction.IsAlien || Militaries.Count == 0) return;

            int needFood = ExpectedGarrisonFood;
            if (needFood > 0)
            {
                if (Food >= needFood)
                {
                    DecreaseFood(needFood);
                }
                else
                {
                    double shortageRatio = 1.0 - (double)Math.Max(0, Food) / needFood;
                    if (Food > 0)
                    {
                        DecreaseFood(Food);
                    }

                    int moraleLoss = Math.Clamp((int)Math.Ceiling(shortageRatio * 10), 2, 10);
                    foreach (var military in Militaries)
                    {
                        if (military.GarrisonFoodCostPerMonth <= 0) continue;
                        military.DecreaseMorale(moraleLoss);
                        // 持续缺粮且士气低迷时小幅逃兵（保留最低编制不直接删编队）
                        if (military.Morale < 30 && military.Quantity > military.Kind.MinScale)
                        {
                            int desert = Math.Max(1, (int)(military.Quantity * (0.02 + 0.03 * shortageRatio)));
                            int maxLoss = military.Quantity - military.Kind.MinScale;
                            military.DecreaseQuantity(Math.Min(desert, maxLoss));
                        }
                    }
                }
            }

            int needFund = ExpectedGarrisonFund;
            if (needFund > 0)
            {
                if (Fund >= needFund)
                {
                    DecreaseFund(needFund);
                }
                else
                {
                    double shortageRatio = 1.0 - (double)Math.Max(0, Fund) / needFund;
                    if (Fund > 0)
                    {
                        DecreaseFund(Fund);
                    }

                    int moraleLoss = Math.Clamp((int)Math.Ceiling(shortageRatio * 8), 2, 8);
                    foreach (var military in Militaries)
                    {
                        if (military.GarrisonFundCostPerMonth <= 0) continue;
                        military.DecreaseMorale(moraleLoss);
                    }
                }
            }
        }

        /// <summary>
        /// 结算本城供养的出征部队月度军费（出发城余额不足时由都城国库兜底，仍欠饷则小幅降士气）
        /// </summary>
        public void PayCampaignUpkeep()
        {
            if (BelongedFaction == null || BelongedFaction.IsAlien) return;

            var campaignTroops = GetSupportedCampaignTroops();
            if (campaignTroops.Count == 0) return;

            long needLong = 0;
            foreach (var troop in campaignTroops)
            {
                needLong += troop.Army.CampaignFundCostPerMonth;
            }
            int needFund = (int)Math.Clamp(needLong, 0L, int.MaxValue);
            if (needFund <= 0) return;

            int paid = 0;
            if (Fund > 0)
            {
                int take = Math.Min(Fund, needFund);
                DecreaseFund(take);
                paid += take;
            }

            if (paid < needFund
                && BelongedFaction.Capital != null
                && BelongedFaction.Capital != this
                && BelongedFaction.Capital.BelongedFaction == BelongedFaction
                && BelongedFaction.Capital.Fund > 0)
            {
                int takeCapital = Math.Min(BelongedFaction.Capital.Fund, needFund - paid);
                BelongedFaction.Capital.DecreaseFund(takeCapital);
                paid += takeCapital;
            }

            if (paid < needFund)
            {
                double shortageRatio = 1.0 - (double)paid / needFund;
                int moraleLoss = Math.Clamp((int)Math.Ceiling(shortageRatio * 6), 2, 6);
                foreach (var troop in campaignTroops)
                {
                    if (!troop.Destroyed)
                    {
                        troop.DecreaseMorale(moraleLoss);
                    }
                }
            }
        }

        public void PaySalary()
        {
            if (BelongedFaction == null || BelongedFaction.IsAlien) return;
            float lossRate = Session.Parameters.SalaryLoyaltyLoss;

            foreach (var person in StaticMethods.GetRandomList(Persons))
            {
                int salary = person.Salary;
                if (salary <= 0) continue;

                if (Fund >= salary)
                {
                    DecreaseFund(salary);
                    person.Fund += salary;
                }
                else
                {
                    person.TempLoyaltyChange -= Math.Clamp((int)Math.Ceiling(salary * lossRate), 1, 10);
                }
            }
        }

        public void DevelopMilitaryPopulation()
        {
            if (this.BelongedFaction == null || !_architectureKind.HasPopulation) return;
            if (this.Population <= 1000 || this.youzainan || this.RecentlyAttacked > 0 || this.HasHostileTroopsInView()) return;

            var milCfg = FactionScaleHelper.MilitaryAI;
            bool isSafeRear = !this.IsActiveFrontLine && !this.FrontLine && !this.HostileLine && !this.PotentialFrontLine;

            // 和平季度由现有适龄人口温和转为预备兵役：基础目标走配置（常规 15%，和平后方额外 +5% 方便练满编），叠加将军府/预备兵役特技加成
            float bonusRate = this.militaryPopulationRateIncrease > 1f
                ? this.militaryPopulationRateIncrease / 100f
                : Math.Max(0f, this.militaryPopulationRateIncrease);
            float baseRatio = milCfg.SeasonalMilPopBaseRatio + (isSafeRear ? milCfg.SafeRearBonusMilPopRatio : 0f);
            float targetRatio = Math.Clamp(baseRatio + bonusRate, baseRatio, milCfg.SeasonalMilPopMaxRatio);
            int targetMilPop = Math.Min(this.Population, (int)(this.Population * targetRatio));
            if (this.MilitaryPopulation >= targetMilPop) return;

            // 统治与民心越高，每季按缺口比例补充越顺畅，不额外扣减总人口
            float domFactor = this.DominationCeiling > 0
                ? Math.Clamp((float)this.Domination / this.DominationCeiling, 0f, 1f)
                : 0.5f;
            float moraleFactor = this.MoraleCeiling > 0
                ? Math.Clamp((float)this.Morale / this.MoraleCeiling, 0f, 1f)
                : 0.5f;
            float orderFactor = Math.Clamp(0.35f + 0.65f * (domFactor * 0.5f + moraleFactor * 0.5f), 0.35f, 1.0f);

            float reloadParam = Math.Clamp((float)Session.Parameters.MilitaryPopulationReloadQuantity, 0.2f, 3.0f);
            int deficit = targetMilPop - this.MilitaryPopulation;
            int gain = (int)Math.Round(deficit * milCfg.SeasonalMilPopRecoveryRate * orderFactor * reloadParam);
            if (gain <= 0) gain = 1;
            gain = Math.Min(gain, deficit);

            this.IncreaseMilitaryPopulation(gain);
        }

        private void DevelopMonth()
        {
            if (this.BelongedFaction != null)
            {
                if (_architectureKind.HasAgriculture)
                {
                    this.DevelopFood();
                }
                if (_architectureKind.HasCommerce)
                {
                    this.DevelopFund();
                }
                this.PayAdminCost();
                this.PayFacilityMaintenanceMonthly();
                this.PayGarrisonUpkeep();
                this.PayCampaignUpkeep();
                this.PaySalary();
                this.TryCraftTreasureByFacilities();
            }

        }

        private void DevelopMorale()
        {
            if (this.Morale < this.MoraleCeiling)
            {
                foreach (var person in GetMoralePersons())
                {
                    if (!person.InternalNoFundNeeded)
                    {
                        if (this.Fund < this.InternalFundCost)
                        {
                            continue;
                        }
                        this.DecreaseFund(this.InternalFundCost);
                    }
                    int randomValue = StaticMethods.GetRandomValue((int)((person.MoraleAbility * this.CurrentRateOfInternal) * Session.Parameters.InternalRate), 500 + (150 * (this.AreaCount - 1)));
                    if (randomValue > 0)
                    {
                        int expUnit = GetNormalizedInternalExpUnit(randomValue);
                        person.AddInternalExperience(expUnit * 2);
                        person.AddCommandExperience(expUnit);
                        person.AddPoliticsExperience(expUnit);
                        person.AddGlamourExperience(expUnit * 2);
                        person.IncreaseReputation(expUnit * 4);
                        person.IncreaseOfficerMerit(expUnit * 4);
                        if (GameObject.Random((190 - person.PersonalLoyalty * 10) / Session.Current.Scenario.Parameters.DayInTurn) == 0)
                        {
                            person.IncreaseKarma(1);
                        }
                        else if (GameObject.Random((160 + person.PersonalLoyalty * person.PersonalLoyalty * 20) / Session.Current.Scenario.Parameters.DayInTurn) == 0)
                        {
                            person.DecreaseKarma(1);
                        }
                        this.BelongedFaction.IncreaseReputation(randomValue * person.MultipleOfMoraleReputation);
                        this.BelongedFaction.IncreaseTechniquePoint((randomValue * person.MultipleOfMoraleTechniquePoint) * 100);
                        this.IncreaseMorale(randomValue);
                    }
                }
            }
        }

        private void DevelopPopulation()
        {
            double populationDevelopingRate = this.PopulationDevelopingRate;
            if (populationDevelopingRate != 0.0)
            {
                double effectiveRate = populationDevelopingRate;
                int ceiling = Math.Max(1, this.PopulationCeiling);
                if (effectiveRate > 0.0)
                {
                    // 接近人口上限（>75%）时按逻辑斯蒂拥挤曲线温和减速（最低保留 45% 增速）
                    double fillRatio = (double)this.Population / ceiling;
                    if (fillRatio > 0.75)
                    {
                        double drag = Math.Clamp(1.0 - (fillRatio - 0.75) * 2.2, 0.45, 1.0);
                        effectiveRate *= drag;
                    }
                }

                // 以实际人口为主体（72% 实际人口 + 28% 受限承接上限），修复原版按人口上限暴涨导致 AI 堆扩建/坊市增速失真的问题
                double cappedCeilingPull = Math.Min((double)ceiling, this.Population * 1.8 + 30000.0);
                int growthBase = Math.Max(1000 * this.AreaCount, (int)Math.Round(this.Population * 0.72 + cappedCeilingPull * 0.28));
                int divisor = (int)(1.0 / effectiveRate);
                int pop = divisor != 0 ? StaticMethods.GetBigRandomValue(growthBase, divisor) : 0;
                this.IncreasePopulation(pop);

                float mPop;
                if (this.Population > 500000)
                {
                    mPop = pop / 4;
                }
                else
                {
                    mPop = (int)(pop * (0.25 + (500000 - this.Population) / 500000.0 * 0.25) * Session.Parameters.MilitaryPopulationReloadQuantity);
                }
                this.IncreaseMilitaryPopulation((int)mPop);
                if (GameObject.GetChance((int)((mPop - (int)mPop) * 100)))
                {
                    this.IncreaseMilitaryPopulation(1);
                }
            }
        }

        public void DevelopSeason()
        {
            if (this.BelongedFaction != null)
            {

                if (_architectureKind.HasPopulation || _architectureKind.HasMorale)
                {
                    this.DevelopMilitaryPopulation();
                }
            }
        }

        private void DevelopTechnology()
        {
            if (this.Technology < this.TechnologyCeiling)
            {
                foreach (var person in GetTechnologyPersons())
                {
                    if (!person.InternalNoFundNeeded)
                    {
                        if (this.Fund < this.InternalFundCost)
                        {
                            continue;
                        }
                        this.DecreaseFund(this.InternalFundCost);
                    }
                    int randomValue = StaticMethods.GetRandomValue((int)((person.TechnologyAbility * this.CurrentRateOfInternal) * Session.Parameters.InternalRate), 500 + (150 * (this.AreaCount - 1)));
                    if (randomValue > 0)
                    {
                        int expUnit = GetNormalizedInternalExpUnit(randomValue);
                        person.AddInternalExperience(expUnit * 2);
                        person.AddIntelligenceExperience(expUnit * 2);
                        person.AddPoliticsExperience(expUnit * 2);
                        person.IncreaseReputation(expUnit * 4);
                        person.IncreaseOfficerMerit(expUnit * 4);
                        if (GameObject.Random(450 / Session.Current.Scenario.Parameters.DayInTurn) == 0)
                        {
                            person.IncreaseKarma(1);
                        }
                        this.BelongedFaction.IncreaseReputation(randomValue * person.MultipleOfTechnologyReputation);
                        this.BelongedFaction.IncreaseTechniquePoint((randomValue * person.MultipleOfTechnologyTechniquePoint) * 100);
                        this.IncreaseTechnology(randomValue);
                    }
                }
            }
        }

        public void DevelopYear()
        {
        }

        private void AIDiplomaticTactics()
        {
           // this.AIQuanXiang();
            this.AICede();
        }

        private void AICede()
        {
            return;
#pragma warning disable CS0162 // Unreachable code detected
            if (!this.HasHostileTroopsInView()) return;
#pragma warning restore CS0162 // Unreachable code detected

            if (this.MovablePersons.Count > 0)
            {
                var hostileTroopInView = GetHostileTroopsInView();
                var friendlyTroopsInView = GetFriendlyTroopsInView();
                int hostileFightingForce = 0;
                int friendlyFightingForce = 0;

                foreach (var troop in hostileTroopInView)
                {
                    hostileFightingForce += troop.FightingForce;
                }
                foreach (var troop in friendlyTroopsInView)
                {
                    friendlyFightingForce += troop.FightingForce;
                }

                if (hostileFightingForce > friendlyFightingForce * (BelongedFaction.Leader.PersonalLoyalty + 1) 
                    && GameObject.GetChance(40 - BelongedFaction.Leader.PersonalLoyalty * 10))
                {
                    var person = StaticMethods.GetRandomItem(MovablePersons);
                    var diplomaticRelations = GetCedeDiplomaticRelationList();

                    person.GoToCedeDiplomatic(StaticMethods.GetRandomItem(diplomaticRelations));
                }
            }
        }


        /*
        private void AIQuanXiang()
        {
            if (Session.Current.Scenario.IsPlayer(this.BelongedFaction)) return;

            if (!Session.GlobalVariables.PermitQuanXiang) return;

            if (!GameObject.Chance(50)) return ;

            if (this.QuanXiangDiplomaticRelationAvail())
            {
                PersonList pl = new PersonList();
                DiplomaticRelationDisplay display = this.GetAIQuanXiangDiplomaticRelationList()[GameObject.Random(this.GetAIQuanXiangDiplomaticRelationList().Count)] as DiplomaticRelationDisplay;
                foreach (Person person in this.MovablePersons)
                {
                    if (person.Loyalty >= 100 && person.WorkKind == ArchitectureWorkKind.无
                        && person.Intelligence >= 60 && person.Politics >= 60)
                    {
                        pl.Add(person);
                    }
                }

                if (pl.Count > 1)
                {
                    foreach (Person p in pl)
                    {
                        if (this.Fund >= 50000)
                        {
                            this.Fund -= 50000;

                            p.GoToQuanXiangDiplomatic(display);
                        }
                        //throw new Exception("劝降目标势力" + display.FactionName + "劝降武将" + p.Name + p.ID );
                    }
                }

            }
        }*/

        /*
        private void DiplomaticRelationAI()
        {
            if (((this.PlanArchitecture == null) || GameObject.Chance(10)) && (this.BelongedFaction != null))
            {
            }
        }*/

        public bool DisbandAvail() => Militaries.Count > 0 && _architectureKind.HasPopulation;

        public void DisbandMilitary(Military military)
        {
            if (!military.IsTransport)
            {
                IncreasePopulation(military.Quantity);
                IncreaseMilitaryPopulation(military.Quantity);
            }

            RemoveMilitary(military);
            BelongedFaction.RemoveMilitary(military);
            Session.Current.Scenario.Militaries.Remove(military.ID);

            ExtensionInterface.call("DisbandMilitary", new Object[] { Session.Current.Scenario, this, military });
        }

        public bool DisbandSectionAvail() => BelongedFaction.SectionCount > 1;

        public bool DominationAvail() => _architectureKind.HasDomination && HasPerson();

        public string DominationInInformationLevel(InformationLevel level)
        {
            switch (level)
            {
                case InformationLevel.Unknown:
                    return "----";

                case InformationLevel.None:
                    return "----";

                case InformationLevel.Low:
                    return StaticMethods.GetNumberStringByGranularity(this.Domination, 20);

                case InformationLevel.Medium:
                    return StaticMethods.GetNumberStringByGranularity(this.Domination, 10);

                case InformationLevel.High:
                    return StaticMethods.GetNumberStringByGranularity(this.Domination, 5);

                case InformationLevel.Full:
                    return this.Domination.ToString();
            }
            return "----";
        }

        public bool EnduranceAvail()
        {
            return (_architectureKind.HasEndurance && this.HasPerson());
        }

        public string EnduranceInInformationLevel(InformationLevel level)
        {
            switch (level)
            {
                case InformationLevel.Unknown:
                    return "----";

                case InformationLevel.None:
                    return "----";

                case InformationLevel.Low:
                    return StaticMethods.GetNumberStringByGranularity(this.Endurance, 500);

                case InformationLevel.Medium:
                    return StaticMethods.GetNumberStringByGranularity(this.Endurance, 200);

                case InformationLevel.High:
                    return StaticMethods.GetNumberStringByGranularity(this.Endurance, 100);

                case InformationLevel.Full:
                    return this.Endurance.ToString();
            }
            return "----";
        }

        private void FacilityDoWork()
        {
            foreach (var facility in Facilities)
            {
                if (IsFacilityEffectivelyEnabled(facility))
                {
                    facility.DoWork(this);
                }
            }
        }

        /// <summary>
        /// 单设施维持优先级（数值越小越优先保活）：治所根基 -> 商税盈利 -> 农粮与经济配套 -> 城防/修缮/增筑 -> 常规军政 -> 大型高耗奇观
        /// </summary>
        private static int GetFacilityUpkeepTier(Facility facility)
        {
            var level = facility?.KindLevel;
            if (level == null) return 4;
            if (facility.KindID == 0 || level.IsBasicOffice || level.AIBuildStage == FacilityBuildStage.Root)
            {
                return 0;
            }
            if (level.IsProfitable)
            {
                return 1;
            }
            if (level.IsEconomic || level.IsCoreEconBundle || level.AIBuildStage == FacilityBuildStage.Economy)
            {
                return 2;
            }
            if (level.IsCityWallFacility || level.IsDurabilityRepairFacility || level.IsPopulationExpansion || level.IsNonMajorAdminExtension)
            {
                return 3;
            }
            if (level.IsMajorFacility || level.AIBuildStage == FacilityBuildStage.Major)
            {
                return 5;
            }
            return 4;
        }

        private bool SetFacilityEnabled(Facility facility, bool enabled)
        {
            if (facility == null) return false;
            if (facility.MaintenanceCost <= 0 || noFundToSustainFacility)
            {
                enabled = true;
            }

            bool changed = facility.Enabled != enabled;
            facility.Enabled = enabled;
            facility.HasExplicitEnabledState = true;

            if (changed)
            {
                if (enabled)
                {
                    Influence.ApplyInfluenceList(facility.Influences, this, Applier.Facility, facility.ID);
                }
                else
                {
                    Influence.PurifyInfluenceList(facility.Influences, this, Applier.Facility, facility.ID);
                }
            }

            return changed;
        }

        private void SyncFacilityEnabledFlag()
        {
            this.FacilityEnabled = !HasDisabledFacilities;
        }

        /// <summary>
        /// 月度设施维持费结算：发完月税收后按优先级逐座支付，优先保障治所与经济设施，无力负担的高消耗设施单独停用，不再瞬间硬砍已开发属性
        /// </summary>
        private void PayFacilityMaintenanceMonthly()
        {
            if (Facilities.Count == 0 && GetPrincessDailyMaintenanceCost() <= 0)
            {
                this.FacilityEnabled = true;
                return;
            }

            if (noFundToSustainFacility)
            {
                bool anyChanged = false;
                foreach (var facility in Facilities)
                {
                    if (SetFacilityEnabled(facility, true))
                    {
                        anyChanged = true;
                    }
                }
                SyncFacilityEnabledFlag();
                if (anyChanged)
                {
                    InvalidateExpectedResourceCaches();
                }
                return;
            }

            var paidFacilities = new List<Facility>();
            bool stateChanged = false;
            foreach (var facility in Facilities)
            {
                if (facility.MaintenanceCost <= 0)
                {
                    if (SetFacilityEnabled(facility, true))
                    {
                        stateChanged = true;
                    }
                }
                else
                {
                    paidFacilities.Add(facility);
                }
            }

            paidFacilities.Sort((a, b) =>
            {
                int tierCmp = GetFacilityUpkeepTier(a).CompareTo(GetFacilityUpkeepTier(b));
                if (tierCmp != 0) return tierCmp;
                int costCmp = a.MaintenanceCost.CompareTo(b.MaintenanceCost);
                if (costCmp != 0) return costCmp;
                int enabledCmp = (b.Enabled ? 1 : 0).CompareTo(a.Enabled ? 1 : 0);
                if (enabledCmp != 0) return enabledCmp;
                return a.ID.CompareTo(b.ID);
            });

            int princessMonthlyCost = GetPrincessDailyMaintenanceCost() * 30;
            bool princessPaid = princessMonthlyCost <= 0;
            var newlyDisabled = new List<Facility>();
            var allDisabled = new List<Facility>();

            foreach (var facility in paidFacilities)
            {
                int tier = GetFacilityUpkeepTier(facility);
                if (!princessPaid && tier >= 3)
                {
                    int take = Math.Min(this.Fund, princessMonthlyCost);
                    if (take > 0)
                    {
                        this.DecreaseFund(take);
                    }
                    princessPaid = true;
                }

                int monthlyCost = facility.MaintenanceCost * 30;
                if (this.Fund >= monthlyCost)
                {
                    this.DecreaseFund(monthlyCost);
                    if (SetFacilityEnabled(facility, true))
                    {
                        stateChanged = true;
                    }
                }
                else
                {
                    bool wasEnabled = facility.Enabled;
                    if (SetFacilityEnabled(facility, false))
                    {
                        stateChanged = true;
                    }
                    if (wasEnabled)
                    {
                        newlyDisabled.Add(facility);
                    }
                    allDisabled.Add(facility);
                }
            }

            if (!princessPaid && princessMonthlyCost > 0)
            {
                int take = Math.Min(this.Fund, princessMonthlyCost);
                if (take > 0)
                {
                    this.DecreaseFund(take);
                }
            }

            SyncFacilityEnabledFlag();
            if (stateChanged)
            {
                InvalidateExpectedResourceCaches();
            }

            if (allDisabled.Count > 0
                && BelongedFaction != null
                && Session.Current.Scenario.IsCurrentPlayer(BelongedFaction)
                && (newlyDisabled.Count > 0 || !(BelongedSection?.AIDetail?.AutoRun == true)))
            {
                int monthlyShortfall = 0;
                for (int i = 0; i < allDisabled.Count; i++)
                {
                    monthlyShortfall += allDisabled[i].MaintenanceCost * 30;
                }
                eventManager.Publish(new FacilityDisabledByUpkeepEvent(this, allDisabled, monthlyShortfall));
            }
        }

        /// <summary>
        /// 月中补足资金后自动恢复停用设施（要求余额足够覆盖整月维持费以防月末反复闪断，实际按本月剩余天数折算扣费）
        /// </summary>
        private void TryRecoverDisabledFacilitiesDaily()
        {
            if (BelongedFaction == null || !HasDisabledFacilities) return;

            if (noFundToSustainFacility)
            {
                bool any = false;
                foreach (var facility in Facilities)
                {
                    if (SetFacilityEnabled(facility, true))
                    {
                        any = true;
                    }
                }
                SyncFacilityEnabledFlag();
                if (any)
                {
                    InvalidateExpectedResourceCaches();
                }
                return;
            }

            var date = Session.Current.Scenario.Date;
            int dayInTurn = Math.Max(1, Session.Parameters.DayInTurn);
            // 月末当日紧接着就会走 MonthEvent 整月结算，不重复按余日扣费
            if (date.Day >= 30 - dayInTurn + 1) return;

            int remainingDays = Math.Clamp(30 - date.Day + 1, dayInTurn, 30);
            var disabledPaid = new List<Facility>();
            foreach (var facility in Facilities)
            {
                if (!facility.Enabled && facility.MaintenanceCost > 0)
                {
                    disabledPaid.Add(facility);
                }
            }
            if (disabledPaid.Count == 0) return;

            disabledPaid.Sort((a, b) =>
            {
                int tierCmp = GetFacilityUpkeepTier(a).CompareTo(GetFacilityUpkeepTier(b));
                if (tierCmp != 0) return tierCmp;
                int costCmp = a.MaintenanceCost.CompareTo(b.MaintenanceCost);
                if (costCmp != 0) return costCmp;
                return a.ID.CompareTo(b.ID);
            });

            bool recoveredAny = false;
            foreach (var facility in disabledPaid)
            {
                int fullMonthCost = facility.MaintenanceCost * 30;
                if (this.Fund < fullMonthCost) continue;

                int proRatedCost = facility.MaintenanceCost * remainingDays;
                this.DecreaseFund(proRatedCost);
                if (SetFacilityEnabled(facility, true))
                {
                    recoveredAny = true;
                }
            }

            if (recoveredAny)
            {
                SyncFacilityEnabledFlag();
                InvalidateExpectedResourceCaches();
            }
        }

        private static int DecayOverflow(int current, int ceiling, double decayRate)
        {
            if (ceiling < 0 || current <= ceiling) return current;
            int overflow = current - ceiling;
            int loss = Math.Max(1, (int)Math.Ceiling(overflow * decayRate));
            return Math.Max(ceiling, current - loss);
        }

        /// <summary>
        /// 设施停用导致上限降低时，超出当前上限的内政、城防与人口按日温和回落（约 2%/日，月累计约 45%），避免断钱瞬间清空多年开发成果
        /// </summary>
        private void DecayInternalStatOverflows()
        {
            int dayInTurn = Math.Max(1, Session.Parameters.DayInTurn);
            double decayRate = 1.0 - Math.Pow(1.0 - 0.02, dayInTurn);
            bool economyChanged = false;

            if (_architectureKind.HasAgriculture && this.Agriculture > this.AgricultureCeiling)
            {
                this.Agriculture = DecayOverflow(this.Agriculture, this.AgricultureCeiling, decayRate);
                economyChanged = true;
            }
            if (_architectureKind.HasCommerce && this.Commerce > this.CommerceCeiling)
            {
                this.Commerce = DecayOverflow(this.Commerce, this.CommerceCeiling, decayRate);
                economyChanged = true;
            }
            if (_architectureKind.HasTechnology && this.Technology > this.TechnologyCeiling)
            {
                this.Technology = DecayOverflow(this.Technology, this.TechnologyCeiling, decayRate);
            }
            if (_architectureKind.HasDomination && this.Domination > this.DominationCeiling)
            {
                this.Domination = DecayOverflow(this.Domination, this.DominationCeiling, decayRate);
            }
            if (_architectureKind.HasMorale && this.Morale > this.MoraleCeiling)
            {
                this.Morale = DecayOverflow(this.Morale, this.MoraleCeiling, decayRate);
            }
            if (_architectureKind.HasEndurance && this.Endurance > this.EnduranceCeiling)
            {
                this.Endurance = DecayOverflow(this.Endurance, this.EnduranceCeiling, decayRate);
            }
            if (HasDisabledFacilities && _architectureKind.HasPopulation && this.PopulationCeiling > 0 && this.Population > this.PopulationCeiling)
            {
                this.Population = DecayOverflow(this.Population, this.PopulationCeiling, decayRate);
                if (this.MilitaryPopulation > this.Population)
                {
                    this.MilitaryPopulation = this.Population;
                }
                economyChanged = true;
            }

            if (economyChanged)
            {
                InvalidateExpectedResourceCaches();
            }
        }

        /// <summary>
        /// 恢复设施耐久（按单设施启用状态独立判定）
        /// </summary>
        private void RecoverFacilityEndurance()
        {
            foreach (var facility in Facilities)
            {
                if (IsFacilityEffectivelyEnabled(facility))
                {
                    facility.RecoverEndurance(facilityEnduranceIncrease);
                }
            }
        }

        public bool FactionHasCaptive() => BelongedFaction?.HasCaptive() ?? false;

        public bool FactionHasSelfCaptive() => BelongedFaction?.HasSelfCaptive() ?? false;

        public bool FindRouteway(LinkNode node, bool hasEnd, out float rate)
        {
            rate = 1f;
            Point key = new Point(base.ID, node.A.ID);
            if (!this.BelongedFaction.ClosedRouteways.ContainsKey(key))
            {
                Point? nullable;
                Point? nullable2;
                Session.Current.Scenario.GetClosestPointsBetweenTwoAreas(this.GetRoutewayStartPoints(), node.A.GetAIRoutewayEndPoints(this, false), out nullable, out nullable2);
                if (nullable.HasValue && nullable2.HasValue)
                {
                    this.BelongedFaction.RoutewayPathBuilder.MultipleWaterCost = node.Kind == LinkKind.Land;
                    if (this.BelongedFaction.RoutewayPathAvail(nullable.Value, nullable2.Value, hasEnd))
                    {
                        rate = this.BelongedFaction.RoutewayPathBuilder.PathConsumptionRate;
                        return true;
                    }
                }
            }
            return false;
        }

        public void FoodReduce()
        {
            var value = FoodOverflowReducePerTurn;
            if (value > 0)
            {
                DecreaseFood(value);
            }
        }

        public void FundPacksDayEvent()
        {
            for (var i = FundPacks.Count - 1; i >= 0; i--)
            {
                var fundPack = FundPacks[i];

                if (fundPack.Days <= 1 && IsSurrounded()) continue;

                fundPack.Days--;
                if (fundPack.Days <= 0)
                {
                    IncreaseFund(fundPack.Fund);
                    FundPacks.RemoveAt(i);
                }
            }
        }

        public void FoodPacksDayEvent()
        {
            for (var i = FoodPacks.Count - 1; i >= 0; i--)
            {
                var foodPack = FoodPacks[i];

                if (foodPack.Days <= 1 && IsSurrounded()) continue;

                foodPack.Days--;
                if (foodPack.Days <= 0)
                {
                    IncreaseFood(foodPack.Food);
                    FoodPacks.RemoveAt(i);
                }
            }
        }

        public void GenerateAllAILinkNodes(int levelMax)
        {
            AILinkProcedureDetails.Clear();
            AIAllLinkNodes.Clear();

            var path = new List<Architecture>();
            AILinkProcedureDetails.Enqueue(new AILinkProcedureDetail(0, this, path));
            while (this.AILinkProcedureDetails.Count > 0)
            {
                AILinkProcedureDetail detail = this.AILinkProcedureDetails.Dequeue();
                this.AddAllAILink(detail.Level, levelMax, detail.A, detail.Path);
            }
            foreach (LinkNode node in this.AIAllLinkNodes.Values)
            {
                node.Kind = this.CheckCampaignable(node);
            }
        }

        public List<Architecture> GetAILinks()
        {
            return AILandLinks.Concat(AIWaterLinks).DistinctBy(architecture => architecture.ID).ToList();
        }

        public List<Architecture> GetAILinks(int level)
        {
            var result = new List<Architecture>();
            foreach (LinkNode node in AIAllLinkNodes.Values)
            {
                if (node.Level <= level)
                {
                    result.Add(node.A);
                }
            }

            return result;
        }

        public GameArea GetAIRoutewayEndPoints(Architecture a, bool nowater)
        {
            GameArea area = new GameArea();
            if (!this.IsFriendly(a.BelongedFaction))
            {
                foreach (Point point in this.ContactArea.Area)
                {
                    if (a.IsRoutewayPossible(point) && (!nowater || (Session.Current.Scenario.GetTerrainKindByPosition(point) != TerrainKind.Water)))
                    {
                        area.AddPoint(point);
                    }
                }
            }
            if (area.Count == 0)
            {
                foreach (Point point in this.GetRoutewayStartArea().Area)
                {
                    if (a.IsRoutewayPossible(point) && (!nowater || (Session.Current.Scenario.GetTerrainKindByPosition(point) != TerrainKind.Water)))
                    {
                        area.AddPoint(point);
                    }
                }
            }
            if (area.Count == 0)
            {
                foreach (Point point in this.LongViewArea.Area)
                {
                    if (a.IsRoutewayPossible(point))
                    {
                        area.AddPoint(point);
                    }
                }
            }
            return area;
        }

        /// <summary>
        /// 获取所有可用区域
        /// </summary>
        /// <param name="Square"></param>
        /// <returns></returns>
        public GameArea GetAllAvailableArea(bool Square = false)
        {
            var area = new GameArea();

            foreach (var point in ContactArea.Area)
            {
                if (!Session.Current.Scenario.IsPositionEmpty(point)) continue;

                var terrain = Session.Current.Scenario.GetTerrainDetailByPosition(point);

                if (terrain != null && terrain.RoutewayConsumptionRate < 1)
                {
                    area.AddPoint(point);
                }
            }

            foreach (var point in ArchitectureArea.Area)
            {
                if (Session.Current.Scenario.PositionIsTroop(point)) continue;

                var terrain = Session.Current.Scenario.GetTerrainDetailByPosition(point);

                if (terrain != null && terrain.RoutewayConsumptionRate < 1)
                {
                    area.AddPoint(point);
                }
            }

            return area;
        }

        public GameArea GetAllContactArea()
        {
            GameArea area = new GameArea();
            foreach (Point point in this.ContactArea.Area)
            {
                area.AddPoint(point);
            }
            foreach (Point point in this.ArchitectureArea.Area)
            {
                area.AddPoint(point);
            }
            return area;
        }

        /// <summary>
        /// 获取建筑内所有人物（含移动人物）
        /// </summary>
        /// <returns></returns>
        public List<Person> GetAllPersons()
        {
            var result = new List<Person>();

            foreach (Person person in Persons)
            {
                result.Add(person);
            }

            result.AddRange(GetMovingPersons());

            return result;
        }

        public GameArea GetAvailableContactArea(bool Square)
        {
            GameArea area = new GameArea();
            foreach (Point point in this.ContactArea.Area)
            {
                if (Session.Current.Scenario.IsPositionEmpty(point))
                {
                    area.AddPoint(point);
                }
            }
            if (area.Count > 0)
            {
                return area;
            }
            return null;
        }

        public List<Military> GetBeMergedMilitaryList(Military military)
        {
            var result = new List<Military>();

            foreach (var otherMilitary in Militaries)
            {
                if (otherMilitary != military
                    && otherMilitary.Kind.Equals(military.Kind)
                    && otherMilitary.Quantity < otherMilitary.Kind.MaxScale
                    && otherMilitary.InjuryQuantity == 0)
                {
                    result.Add(otherMilitary);
                }
            }
            return result;
        }

        /// <summary>
        /// 获取可建造设施列表（包含可新建的 L1 设施与可原地升级的下一级设施）
        /// </summary>
        /// <returns></returns>
        public List<FacilityKindLevel> GetBuildableFacilities()
        {
            var result = new List<FacilityKindLevel>();

            var commonData = Session.Current.Scenario.GameCommonData;

            foreach (var item in commonData.GroupedFacilityKindLevels)
            {
                var facilityLevel = item.Value.FirstOrDefault();

                if (facilityLevel == null) continue;

                if (BelongedFaction != null && !BelongedFaction.hougongValid && facilityLevel.ConcubineCapacity > 0 && facilityLevel.Influences.Count == 0) continue;

                if (facilityLevel.CanBuild(this, isUpgrade: false) && Fund >= GetFacilityFundCost(facilityLevel) && FacilityPositionLeft >= facilityLevel.PositionOccupied)
                {
                    result.Add(facilityLevel);
                }
            }

            foreach (var upgradeLevel in GetUpgradeableFacilities())
            {
                result.Add(upgradeLevel);
            }

            return result;
        }

        public List<Military> GetCampaignMilitaryList()
        {
            var result = new List<Military>();

            foreach (var military in Militaries)
            {
                if (military.Quantity > 0 && military.Morale > 0)
                {
                    result.Add(military);
                }
            }
            return result;
        }

        public Point? GetCampaignPosition(Troop troop, List<Point> orientations, bool close)
        {
            var points = new List<Point>();
            var allAvailableArea = GetAllAvailableArea();

            foreach (var point in allAvailableArea.Area)
            {
                if ((Session.Current.Scenario.GetArchitectureByPosition(point) == this || troop.IsMovableOnPosition(point)) && Session.Current.Scenario.GetTroopByPosition(point) == null)
                {
                    points.Add(point);
                }
            }

            var highestFightingForceArea = troop.GetHighestFightingForceArea(points);
            if (highestFightingForceArea.Count > 0)
            {
                return close ? Session.Current.Scenario.GetClosestPosition(highestFightingForceArea, orientations)
                             : Session.Current.Scenario.GetFarthestPosition(highestFightingForceArea, orientations);
            }
            return null;
        }

        public List<Architecture> GetChangeCapitalArchitectureList()
        {
            var result = new List<Architecture>();

            if (BelongedFaction == null) return result;

            foreach (var architecture in BelongedFaction.Architectures)
            {
                if (architecture != this)
                {
                    result.Add(architecture);
                }
            }

            return result;
        }

        public void GetClosestArchitectures()
        {
            var architectures = new List<Architecture>();
            foreach (var architecture in Session.Current.Scenario.Architectures.Values)
            {
                if (architecture != this)
                {
                    architectures.Add(architecture);
                }
            }

            ClosestArchitectures = architectures;
            
            QuickSortArchitecturesDistance(architectures, 0, architectures.Count - 1);
        }

        public List<Architecture> GetClosestArchitectures(int count, double maxDistance)
        {
            if (ClosestArchitectures == null)
            {
                GetClosestArchitectures();
            }

            var result = new List<Architecture>();

            count = Math.Min(count, ClosestArchitectures.Count);

            for (int i = 0; i < count; i++)
            {
                var architecture = ClosestArchitectures[i] as Architecture;
                if (Session.Current.Scenario.GetDistance(ArchitectureArea, architecture.ArchitectureArea) <= maxDistance)
                {
                    result.Add(architecture);
                }
                else
                {
                    break;
                }
            }

            if (result.Count == 0)
            {
                result.Add(ClosestArchitectures[0] as Architecture);
            }

            return result;
        }

        public List<Architecture> GetClosestArchitectures(int count)
        {
            return GetClosestArchitectures(count, double.MaxValue);
        }

        public Routeway GetConnectedRouteway(Architecture end)
        {
            foreach (Routeway routeway in Routeways)
            {
                if (routeway.EndArchitecture == end && routeway.IsActive)
                {
                    return routeway;
                }
            }

            return null;
        }
        
        public List<Person> GetConvinceDestinationPersons(Faction faction)
        {
            var result = new List<Person>();

            if (BelongedFaction == faction)
            {
                foreach (var captive in Captives)
                {
                    result.Add(captive.CaptivePerson);
                }
            }
            else
            {
                foreach (var person in GetPersonsExcludeNvGuan())
                {
                    result.Add(person);
                }
            }

            result.AddRange(GetNoFactionPersons());

            return result;
        }

        public bool CanMoveFeizi()
        {
            if (BelongedFaction == null || GetMovableConcubines().Count <= 0) return false;
            //if (this.HasHostileTroopsInView()) return false;

            foreach (var architecture in BelongedFaction.Architectures)
            {
                if (architecture != this 
                    && !architecture.HasHostileTroopsInView() 
                    && (architecture.Meinvkongjian > architecture.GetConcubines().Count || architecture.BelongedFaction.IsAlien))
                {
                    return true;
                }
            }

            return false;
        }

        public GameArea GetFeiziTransferArchitectureArea()
        {
            var area = new GameArea();

            foreach (var architecture in BelongedFaction.Architectures)
            {
                if (architecture == this) continue;

                if (architecture.Meinvkongjian <= architecture.GetConcubines().Count && !architecture.BelongedFaction.IsAlien) continue;

                foreach (var point in architecture.ArchitectureArea.Area)
                {
                    area.AddPoint(point);
                }
            }

            return area;
        }

        public List<Person> GetReleasableConcubines()
        {
            var result = new List<Person>();

            foreach (var person in GetConcubines())
            {
                if (!BelongedFaction.Leader.suoshurenwuList.Contains(person))
                {
                    result.Add(person);
                }
            }

            return result;
        }

        public bool HaveReleasableFeizis() => GetReleasableConcubines().Count > 0;

        /// <summary>
        /// 俘虏可移动
        /// </summary>
        /// <returns></returns>
        public bool MoveCaptiveAvail()
        {
            if (GetMovableCaptives().Count <= 0) return false;

            foreach (var architecture in BelongedFaction.Architectures)
            {
                if (architecture != this)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 俘虏列表
        /// </summary>
        public List<Person> GetMovableCaptives()
        {
            var result = new List<Person>();

            if (HasHostileTroopsInView()) return result;

            foreach (var captive in Captives)
            {
                if (captive.CaptivePerson.ArrivingDays <= 0)
                {
                    result.Add(captive.CaptivePerson);
                }
            }

            return result;
        }

        /// <summary>
        /// 俘虏可移动
        /// </summary>
        /// <returns></returns>
        public GameArea GetCaptiveTransferArchitectureArea() //
        {
            GameArea area = new GameArea();

            foreach (Architecture architecture in this.BelongedFaction.Architectures)
            {
                if (architecture == this || architecture.HasHostileTroopsInView()) continue;

                foreach (var point in architecture.ArchitectureArea.Area)
                {
                    area.AddPoint(point);
                }
            }

            return area;
        }

        // 运输编队
        public bool TransferMilitaryAvail()  
        {
            if (BelongedFaction == null || movableMilitaries.Count <= 0 || HasHostileTroopsInView()) return false;

            foreach (var architecture in BelongedFaction.Architectures)
            {
                if (architecture != this)
                {
                    return true;
                }
            }
            return false;
        }

        public List<Military> movableMilitaries
        {
            get
            {
                var result = new List<Military>();

                foreach (var military in Militaries)
                {
                    if (!military.Kind.IsTransport
                        && military.Quantity > 0
                        && military.Kind.Movable
                        && !military.IsDeployed
                        && !TroopDetail.EngineerBlueprint.IsFieldConstructOnlyKind(military.RealKindID))
                    {
                        result.Add(military);
                    }
                }
                return result;
            }
        }
        /*
        public GameArea GetMilitaryTransferArchitectureArea()
        {
            GameArea area = new GameArea();

            foreach (Architecture architecture in this.BelongedFaction.Architectures)
            {

                if (architecture == this)
                {
                    continue;
                }


                foreach (Point point in architecture.ArchitectureArea.Area)
                {
                    area.AddPoint(point);
                }


            }
            return area;
        }
        */
        public GameArea GetPersonTransferArchitectureArea()
        {
            var area = new GameArea();

            foreach (Architecture architecture in BelongedFaction.Architectures)
            {
                if (architecture == this) continue;

                foreach (var point in architecture.ArchitectureArea.Area)
                {
                    area.AddPoint(point);
                }
            }
            return area;
        }


        public GameArea GetConvincePersonArchitectureArea()
        {
            var area = new GameArea();
            //Label_0121:
            foreach (var architecture in Session.Current.Scenario.Architectures.Values)
            {
                if (architecture.BelongedFaction == BelongedFaction)
                {
                    if (!architecture.HasCaptive() && !architecture.HasNoFactionPerson())
                    {
                        //goto Label_0121;
                        continue;
                    }
                    foreach (Point point in architecture.ArchitectureArea.Area)
                    {
                        area.AddPoint(point);
                    }
                }
                else
                {
                    if ((!architecture.HasPerson() && !architecture.HasNoFactionPerson()) || !this.BelongedFaction.IsArchitectureKnown(architecture))
                    {
                        continue;
                    }
                    foreach (var point in architecture.ArchitectureArea.Area)
                    {
                        area.AddPoint(point);
                    }
                }
            }
            return area;
        }

        public GameArea GetDestroyArchitectureArea()
        {
            var area = new GameArea();

            foreach (var architecture in Session.Current.Scenario.Architectures.Values)
            {
                if (!IsFriendly(architecture.BelongedFaction) && architecture.BelongedFaction != null)
                {
                    foreach (var point in architecture.ArchitectureArea.Area)
                    {
                        area.AddPoint(point);
                    }
                }
            }
            return area;
        }

        public int GetDistanceFromFaction(Faction faction)
        {
            if ((faction == null) || (faction.ArchitectureCount == 0))
            {
                return 0;
            }
            if (this.BelongedFaction == faction)
            {
                return 0;
            }
            if (ClosestArchitectures == null)
            {
                GetClosestArchitectures();
            }
            int num = 0;
            for (int i = 0; i < this.ClosestArchitectures.Count; i++)
            {
                if ((this.ClosestArchitectures[i] as Architecture).BelongedFaction == faction)
                {
                    num += (i * (this.ClosestArchitectures[i] as Architecture).Population) / 0x2710;
                }
            }
            if (this.BelongedFaction != null)
            {
                int diplomaticRelation = Session.Current.Scenario.GetDiplomaticRelation(this.BelongedFaction.ID, faction.ID);
                if (diplomaticRelation <= -200)
                {
                    num /= 4;
                }
                else if (diplomaticRelation < 0)
                {
                    num /= 1;
                }
            }
            return (num / faction.ArchitectureCount);
        }

        public int GetDistanceFromSection(Section section)
        {
            if ((section == null) || (section.ArchitectureCount == 0))
            {
                return 0;
            }
            if (this.BelongedSection == section)
            {
                return 0;
            }
            int num = 0;
            foreach (Architecture architecture in section.Architectures)
            {
                LinkNode node = null;
                this.AIAllLinkNodes.TryGetValue(architecture.ID, out node);
                if (node != null)
                {
                    num += (int)(node.Level * node.Distance);
                }
                else
                {
                    num += 0x3e8;
                }
                num -= architecture.Population / 0x2710;
            }
            return (num / section.ArchitectureCount);
        }

        public Routeway GetExistingRouteway(Architecture destination)
        {
            foreach (Routeway routeway in Routeways)
            {
                if (routeway.DestinationArchitecture == destination)
                {
                    return routeway;
                }
            }

            return null;
        }

        public Captive GetLowestLoyaltyCaptiveRecruitable()
        {
            int lowestLoyalty = int.MaxValue;
            Captive target = null;

            var captives = GetCaptives();
            foreach (var c in StaticMethods.GetRandomList(captives))
            {
                int idealOffset = Person.GetIdealOffset(c.CaptivePerson, BelongedFaction.Leader);

                if ((!Session.GlobalVariables.IdealTendencyValid || (idealOffset <= c.CaptivePerson.IdealTendency.Offset + (double)BelongedFaction.Reputation / Session.Current.Scenario.Parameters.MaxReputationForRecruit * 75))
                    && (!c.CaptivePerson.Hates(BelongedFaction.Leader)) && (!BelongedFaction.IsAlien || c.CaptivePerson.PersonalLoyalty < 2))
                {
                    if (c.CaptivePerson.Loyalty < lowestLoyalty)
                    {
                        target = c;
                        lowestLoyalty = c.CaptivePerson.Loyalty;
                    }
                }
            }

            return target;
        }

        public Person GetLowestLoyaltyPersonRecruitable()
        {
            int lowestLoyalty = int.MaxValue;
            Person target = null;
            var reputationOffset = (double)(BelongedFaction.Reputation / Session.Current.Scenario.Parameters.MaxReputationForRecruit * 75);

            var persons = StaticMethods.GetRandomList(GetPersonsExcludeNvGuan());
            foreach (var person in persons)
            {
                int idealOffset = Person.GetIdealOffset(person, BelongedFaction.Leader);

                if ((!Session.GlobalVariables.IdealTendencyValid || idealOffset <= person.IdealTendency.Offset + reputationOffset)
                    && !person.Hates(BelongedFaction.Leader) 
                    && (!BelongedFaction.IsAlien || person.PersonalLoyalty < 2) 
                    && (!person.ProhibitedFactionID.ContainsValue(BelongedFaction.ID)) 
                    && person.GetRelation(person.VeryClosePersonInArchitecture) < 500)
                {
                    if (person.Loyalty < lowestLoyalty)
                    {
                        target = person;
                        lowestLoyalty = person.Loyalty;
                    }
                }
            }

            return target;
        }

        public Person GetExtremeLoyaltyPerson(bool low)
        {
            return low ? Persons.MinBy(x => x.Loyalty) : Persons.MaxBy(x => x.Loyalty);
        }

        public Person GetExtremePersonFromWorkingList(ArchitectureWorkKind workKind, bool highest)  //大概是选择在冒泡小窗口说话的人
        {
            var agricultureWorkingPersons = new List<Person>();
            switch (workKind)
            {
                case ArchitectureWorkKind.赈灾:
                    agricultureWorkingPersons = GetDisasterPersons();
                    break;
                case ArchitectureWorkKind.训练:
                    agricultureWorkingPersons = GetTrainingPersons();
                    break;
                case ArchitectureWorkKind.农业:
                    agricultureWorkingPersons = GetAgriculturePersons();
                    break;

                case ArchitectureWorkKind.商业:
                    agricultureWorkingPersons = GetCommercePersons();
                    break;

                case ArchitectureWorkKind.技术:
                    agricultureWorkingPersons = GetTechnologyPersons();
                    break;

                case ArchitectureWorkKind.统治:
                    agricultureWorkingPersons = GetDomintaionPersons();
                    break;

                case ArchitectureWorkKind.民心:
                    agricultureWorkingPersons = GetMoralePersons();
                    break;

                case ArchitectureWorkKind.耐久:
                    agricultureWorkingPersons = GetEndurancePersons();
                    break;

                default:
                    return null;
            }

            if (agricultureWorkingPersons.Count <= 1) return agricultureWorkingPersons.FirstOrDefault();

            int num2;
            int num3;
            int workAbility;
            if (highest)
            {
                int num = 0;
                num2 = 0;
                for (num3 = 0; num3 < agricultureWorkingPersons.Count; num3++)
                {
                    workAbility = agricultureWorkingPersons[num3].GetWorkAbility(workKind);
                    if (workAbility > num)
                    {
                        num = workAbility;
                        num2 = num3;
                    }
                }
                return agricultureWorkingPersons[num2];
            }
            int num5 = 0x7fffffff;
            num2 = 0;
            for (num3 = 0; num3 < agricultureWorkingPersons.Count; num3++)
            {
                workAbility = agricultureWorkingPersons[num3].GetWorkAbility(workKind);
                if (workAbility < num5)
                {
                    num5 = workAbility;
                    num2 = num3;
                }
            }
            return agricultureWorkingPersons[num2];
        }

        /// <summary>
        /// 获取可用情报列表
        /// </summary>
        /// <returns></returns>
        public List<InformationKind> GetAvailInformationKindList()
        {
            var availKinds = new List<InformationKind>();
            foreach (var informationKind in Session.Current.Scenario.GameCommonData.AllInformationKinds.Values)
            {
                if (Fund >= informationKind.CostFund)
                {
                    availKinds.Add(informationKind);
                }
            }

            return availKinds;
        }

        public InformationKind GetFirstHalfInformationKind()
        {
            return GetFirstHalfInformationKind(false);
        }

        public InformationKind GetFirstHalfInformationKind(bool forOffensiveRecon)
        {
            bool isAI = BelongedFaction != null && !Session.Current.Scenario.IsPlayer(BelongedFaction);
            var econCfg = FactionScaleHelper.EconomyAI;
            int maxAllowedMonthlyInfoCost = isAI
                ? Math.Max(300, (int)(ExpectedFund * Math.Clamp(econCfg.MaxInfoMonthlyFundShare, 0.01f, 0.50f)))
                : int.MaxValue;
            if (isAI && !forOffensiveRecon)
            {
                if (econCfg.MaxFactionAIInformations <= 0
                    || !IsFundAbundant
                    || InformationDayCost * 30 >= maxAllowedMonthlyInfoCost
                    || BelongedFaction.InformationCount >= econCfg.MaxFactionAIInformations)
                {
                    return null;
                }
                long factionFund = 0;
                foreach (var a in BelongedFaction.Architectures)
                {
                    if (a != null && !a.Abandoned) factionFund += a.Fund;
                }
                if (factionFund < econCfg.InfoRichFactionMinFund)
                {
                    return null;
                }
            }

            var availKinds = new List<InformationKind>();
            foreach (var informationKind in Session.Current.Scenario.GameCommonData.AllInformationKinds.Values)
            {
                if (informationKind.CostFund > Fund) continue;
                if (isAI)
                {
                    if (forOffensiveRecon)
                    {
                        // 战前临时侦察只需承担数天情报费，保留基本运转底线即可，不受“25万富裕门槛/闲置月费上限”卡死
                        int minReserve = Math.Min(EnoughFund, 3000);
                        if (Fund - informationKind.CostFund * 4 < minReserve) continue;
                    }
                    else
                    {
                        if (Fund - informationKind.CostFund < EnoughFund || informationKind.CostFund * 30 > maxAllowedMonthlyInfoCost) continue;
                    }
                }

                if (forOffensiveRecon || informationKind.Level <= InformationLevel.Medium || GameObject.GetChance(20))
                {
                    availKinds.Add(informationKind);
                }
            }

            var count = availKinds.Count;

            if (count == 0) return null;

            if (isAI && forOffensiveRecon)
            {
                // 战前侦察优先选用成本最低的情报网，用完即撤，避免无效烧钱
                availKinds.Sort((x, y) => x.CostFund.CompareTo(y.CostFund));
                return availKinds[0];
            }

            var index = StaticMethods.Random(count / 2);

            availKinds.Sort((x, y) => x.FightingWeighing.CompareTo(y.FightingWeighing));

            return availKinds[index];
        }

        private Person GetFirstHalfPerson(Func<Person, IComparable> keySelectors)
        {
            var list = MovablePersons;
            var count = list.Count;

            if (count == 0) return null;

            if (list.Count > 1)
            {
                list.Sort((a, b) => keySelectors(a).CompareTo(keySelectors(b)));
            }
            
            return list[StaticMethods.Random(list.Count / 2)];
        }

        public int GetFriendlyTroopFightingForceInView()
        {
            int num = 0;
            foreach (Point point in this.LongViewArea.Area)
            {
                Troop troopByPosition = Session.Current.Scenario.GetTroopByPosition(point);
                if (((troopByPosition != null) && (troopByPosition.BelongedFaction != null)) && this.BelongedFaction.IsFriendly(troopByPosition.BelongedFaction))
                {
                    num += troopByPosition.FightingForce;
                }
            }
            return num;
        }

        public List<Troop> GetFriendlyTroopsInView()
        {
            var result = new List<Troop>();

            foreach (var point in LongViewArea.Area)
            {
                var troop = Session.Current.Scenario.GetTroopByPosition(point);
                if (troop != null && troop.IsFriendly(BelongedFaction))
                {
                    result.Add(troop);
                }
            }

            return result;
        }

        public int GetGossipablePersonCount()
        {
            int num = 0;
            foreach (var person in GetPersonsExcludeNvGuan())
            {
                if ((person.Loyalty <= 100) && (person != this.BelongedFaction.Leader))
                {
                    num++;
                }
            }
            return num;
        }

        public GameArea GetGossipArchitectureArea()
        {
            GameArea area = new GameArea();
            foreach (var architecture in Session.Current.Scenario.Architectures.Values)
            {
                if ((((architecture.BelongedFaction != null) && !this.IsFriendly(architecture.BelongedFaction)) && architecture.HasPerson()) && this.BelongedFaction.IsArchitectureKnown(architecture))
                {
                    foreach (var point in architecture.ArchitectureArea.Area)
                    {
                        area.AddPoint(point);
                    }
                }
            }
            return area;
        }

        public int DefendAssassinateAbility
        {
            get
            {
                int targetAbility = 0;
                foreach (var p in GetPersonsExcludeNvGuan())
                {
                    if (p.AssassinateAbility > targetAbility)
                    {
                        targetAbility = p.AssassinateAbility;
                    }
                }

                return targetAbility;
            }
        }

        public List<Person> GetAssassinatePersonTarget(Faction from)
        {
            return AssassinatablePersons(from);
        }

        public GameArea GetAssassinateArchitectureArea(Faction from)
        {
            GameArea area = new GameArea();
            foreach (var architecture in Session.Current.Scenario.Architectures.Values)
            {
                if (architecture.BelongedFaction != null &&
                    (architecture.AssassinatablePersons(from).Count > 0) && this.BelongedFaction.IsArchitectureKnown(architecture))
                {
                    foreach (var point in architecture.ArchitectureArea.Area)
                    {
                        area.AddPoint(point);
                    }
                }
            }
            return area;
        }

        public GameArea GetJailBreakArchitectureArea()
        {
            GameArea area = new GameArea();
            foreach (var architecture in Session.Current.Scenario.Architectures.Values)
            {
                if (architecture.BelongedFaction != null && !this.IsFriendly(architecture.BelongedFaction) && architecture.HasFactionCaptive(this.BelongedFaction))
                {
                    foreach (var point in architecture.ArchitectureArea.Area)
                    {
                        area.AddPoint(point);
                    }
                }
            }
            return area;
        }

        /// <summary>
        /// 获取视野内的敌方部队
        /// </summary>
        /// <returns></returns>
        public List<Troop> GetHostileTroopsInView()
        {
            var viewArea = ViewArea;
            if (Endurance < EnduranceCeiling / 2)
            {
                viewArea = this.LongViewArea;
            }

            var list = new List<Troop>();
            foreach (var point in viewArea.Area)
            {
                var troop = Session.Current.Scenario.GetTroopByPosition(point);

                if (troop == null) continue;

                if (!troop.IsFriendly(BelongedFaction) && troop.Status != TroopStatus.Ambushing)
                {
                    int days = 2;

                    if (BelongedFaction != null && troop.BelongedFaction != null && RecentlyAttacked <= 0 && Session.Current.Scenario.GetDiplomaticRelation(BelongedFaction.ID, troop.BelongedFaction.ID) >= 0)
                    {
                        days = 0;
                    }
                    if (troop.DaysToReachPosition(Session.Current.Scenario.GetClosestPoint(ArchitectureArea, troop.Position), days))
                    {
                        list.Add(troop);
                    }
                }
            }
            return list;
        }


        public bool FindHostileTroopInView()
        {
            foreach (var point in LongViewArea.Area)
            {
                var troop = Session.Current.Scenario.GetTroopByPosition(point);
                if (troop != null && !troop.IsTransport && !troop.IsFriendly(BelongedFaction) && troop.Status != TroopStatus.Ambushing)
                {
                    return true;
                }
            }
            return false;
        }

        public GameArea GetInstigateArchitectureArea()
        {
            var area = new GameArea();
            foreach (var architecture in Session.Current.Scenario.Architectures.Values)
            {
                if (architecture.Kind.HasDomination && !IsFriendly(architecture.BelongedFaction) && architecture.BelongedFaction != null)
                {
                    foreach (var point in architecture.ArchitectureArea.Area)
                    {
                        area.AddPoint(point);
                    }
                }
            }
            return area;
        }

        public List<Military> GetLevelUpMilitaryList()
        {
            var result = new List<Military>();
            var canLevelUp = new Dictionary<MilitaryKind, bool>();

            foreach (var military in Militaries)
            {
                bool hasLevelupable = false;
                var kind = military.Kind;

                foreach (int id in kind.LevelUpKindID)
                {
                    bool flag = false;
                    if (canLevelUp.ContainsKey(kind))
                    {
                        flag = canLevelUp[kind];
                    }
                    else
                    {
                        flag = kind.LevelUpAvail(this);
                        canLevelUp[kind] = flag;
                    }
                    if (flag)
                    {
                        hasLevelupable = true;
                        break;
                    }
                }

                if (military.InjuryQuantity == 0 
                    && military.Kind != null 
                    && military.Kind.CanLevelUp 
                    && military.Experience >= military.Kind.LevelUpExperience
                    && hasLevelupable)
                {
                    military.BelongedFaction = BelongedFaction;
                    result.Add(military);
                }
            }
            return result;
        }

        public List<Military> GetMergeMilitaryList()
        {
            var result = new List<Military>();

            foreach (var military in Militaries)
            {
                if (military.Quantity == military.Kind.MaxScale || military.InjuryQuantity > 0) continue;

                foreach (var otherMilitary in Militaries)
                {
                    if (military != otherMilitary 
                        && military.Kind.Equals(otherMilitary.Kind)
                        && otherMilitary.Quantity < otherMilitary.Kind.MaxScale
                        && otherMilitary.InjuryQuantity == 0)
                    {
                        result.Add(military);
                        break;
                    }
                }
            }

            return result;
        }

        public GameArea GetMilitaryCampaignArea(Military military)
        {
            GameArea allAvailableArea = this.GetAllAvailableArea(false);
            military.ModifyAreaByTerrainAdaptablity(allAvailableArea);
            return allAvailableArea;
        }

        #region 兵种种类

        public bool AddMilitaryKind(int kindId)
        {
            if (Session.Current.Scenario.GameCommonData.AllMilitaryKinds.TryGetValue(kindId, out var militaryKind))
            {
                return privateMilitaryKinds.TryAdd(kindId, militaryKind);
            }

            return false;
        }
        
        public bool RemoveMilitaryKind(int kindId)
        {
            return privateMilitaryKinds.Remove(kindId);
        }

        public List<MilitaryKind> GetUpgradableMilitaryKinds(Military military)
        {
            var militaryKinds = Session.Current.Scenario.GameCommonData.AllMilitaryKinds;

            var upgradableMilitaryKinds = new List<MilitaryKind>();
            foreach (int kindId in military.Kind.LevelUpKindID)
            {
                if (!BelongedFaction.IsMilitaryKindOverLimit(kindId, military.RealKindID)
                    && militaryKinds.TryGetValue(kindId, out var militaryKind)
                    && militaryKind.CheckConditions(this))
                {
                    upgradableMilitaryKinds.Add(militaryKind);
                }
            }

            return upgradableMilitaryKinds;
        }

        private bool HasHorseAccessForRegularCavalry()
        {
            if (FactionDetail.ResourceTradeHelper.ArchitectureHasDevelopedResource(this, 9))
            {
                return true;
            }
            return BelongedFaction != null
                && FactionDetail.ResourceTradeHelper.FactionHasResource(BelongedFaction, 9);
        }

        public Dictionary<int, MilitaryKind> GetNewMilitaryKinds()
        {
            var availableMilitaryKinds = new Dictionary<int, MilitaryKind>();

            foreach (var (key, kind) in BelongedFaction.AvailableMilitaryKinds)
            {
                if (kind.CreateAvail(this))
                {
                    availableMilitaryKinds.TryAdd(key, kind);
                }
            }

            foreach (var (key, kind) in privateMilitaryKinds)
            {
                if (kind.CreateAvail(this))
                {
                    availableMilitaryKinds.TryAdd(key, kind);
                }
            }

            // 本城或势力内任一城已开发良马(9)资源设施（牧马场/御马苑）时，全势力解锁低价正规骑兵(ID=2)
            // 随后的同名去重会自动隐藏高价骑兵(ID=3)
            if (HasHorseAccessForRegularCavalry()
                && Session.Current.Scenario.GameCommonData.AllMilitaryKinds.TryGetValue(2, out var regularCavalry)
                && regularCavalry.CreateAvail(this))
            {
                availableMilitaryKinds.TryAdd(2, regularCavalry);
            }

            // 同名同类型兵种（例如全势力高价骑兵 ID=3 与低价骑兵 ID=2）同时存在时，仅保留更低价/更高阶版本
            RemoveSupersededDuplicateKinds(availableMilitaryKinds);

            return availableMilitaryKinds;
        }

        private void RemoveSupersededDuplicateKinds(Dictionary<int, MilitaryKind> kinds)
        {
            if (kinds == null || kinds.Count <= 1) return;

            var bestByNameType = new Dictionary<(string Name, MilitaryType Type), MilitaryKind>();
            var toRemove = new List<int>();

            foreach (var kind in kinds.Values)
            {
                var key = (kind.Name ?? string.Empty, kind.Type);
                if (!bestByNameType.TryGetValue(key, out var existing))
                {
                    bestByNameType[key] = kind;
                    continue;
                }

                bool kindBetter = IsBetterSameNameKind(kind, existing);
                if (kindBetter)
                {
                    toRemove.Add(existing.ID);
                    bestByNameType[key] = kind;
                }
                else
                {
                    toRemove.Add(kind.ID);
                }
            }

            foreach (int id in toRemove)
            {
                kinds.Remove(id);
            }
        }

        private bool IsBetterSameNameKind(MilitaryKind candidate, MilitaryKind existing)
        {
            float candCost = candidate.CreateCost * candidate.GetRateOfNewMilitary(this);
            float existCost = existing.CreateCost * existing.GetRateOfNewMilitary(this);
            if (Math.Abs(candCost - existCost) > 0.01f)
            {
                return candCost < existCost;
            }
            if (candidate.Merit != existing.Merit)
            {
                return candidate.Merit > existing.Merit;
            }
            return candidate.ID < existing.ID;
        }

        #endregion

        public List<Architecture> GetOtherArchitectureList()
        {
            var result = new List<Architecture>();

            if (Session.Current.Scenario.IsPlayer(BelongedFaction) && BelongedSection != null)
            {
                foreach (var architecture in BelongedSection.Architectures)
                {
                    if (architecture != this)
                    {
                        result.Add(architecture);
                    }
                }
            }

            if (result.Count == 0 && BelongedFaction != null)
            {
                foreach (var architecture in BelongedFaction.Architectures)
                {
                    if (architecture != this)
                    {
                        result.Add(architecture);
                    }
                }
            }

            return result;
        }


        public List<Architecture> jingongjianzhuliebiao()
        {
            var result = new List<Architecture>();

            if (Session.Current.Scenario.youhuangdi())
            {
                result.Add(Session.Current.Scenario.huangdisuozaijianzhu());
            }
            return result;
        }

        /// <summary>
        /// 可召集的人
        /// </summary>
        /// <returns></returns>
        public List<Person> GetConvenePersons()
        {
            var result = new List<Person>();

            foreach (var architecture in BelongedFaction.Architectures)
            {
                if (architecture != this)
                {
                    result.AddRange(architecture.MovablePersons);
                }
            }

            return result;
        }

        public List<Person> GetPersonsExceptLeader()
        {
            var result = new List<Person>();

            if (BelongedFaction == null) return result;

            var leader = BelongedFaction.Leader;

            foreach (Person person in Persons)
            {
                if (person != leader)
                {
                    result.Add(person);
                }
            }
            
            return result;
        }

        public List<Person> GetStudySkillPersons()
        {
            var result = new List<Person>();

            foreach (Person person in Persons)
            {
                if (person.HasLearnableSkill)
                {
                    result.Add(person);
                }
            }

            return result;
        }

        public List<Person> GetStudyStuntPersons()
        {
            var result = new List<Person>();

            foreach (Person person in Persons)
            {
                if (person.HasLearnableStunt)
                {
                    result.Add(person);
                }
            }

            return result;
        }

        public List<Person> GetStudyTitlePersons()
        {
            var result = new List<Person>();

            foreach (Person person in Persons)
            {
                if (person.HasLearnableTitle)
                {
                    result.Add(person);
                }
            }

            return result;
        }

        public GameArea GetRealTroopEnterableArea(Troop troop)
        {
            GameArea area = new GameArea();
            foreach (Point point in this.GetTroopEnterableArea(troop).Area)
            {
                //if (!Session.Current.Scenario.PositionIsTroop(point))
                //{
                area.AddPoint(point);
                //}
            }
            return area;
        }

        public List<Military> GetRecruitmentMilitaryList()
        {
            var result = new List<Military>();

            foreach (var military in Militaries)
            {
                if (military.Quantity < military.Kind.MaxScale && military.InjuryQuantity == 0)
                {
                    result.Add(military);
                }
            }
            return result;
        }

        public List<Captive> GetRedeemCaptiveList()
        {
            var result = new List<Captive>();

            foreach (var captive in BelongedFaction.SelfCaptives)
            {
                if (captive.RansomArriveDays == 0 && captive.Ransom <= Fund && captive.BelongedFaction != null)
                {
                    result.Add(captive);
                }
            }
            return result;
        }

        public int GetRelationUnderZeroTroopFightingForceInView(out float rationRate)
        {
            int num = 0;
            rationRate = 0f;
            int num2 = 0;
            foreach (Point point in this.LongViewArea.Area)
            {
                Troop troopByPosition = Session.Current.Scenario.GetTroopByPosition(point);
                if (((troopByPosition != null) && (troopByPosition.BelongedFaction != null)) && (Session.Current.Scenario.GetDiplomaticRelation(this.BelongedFaction.ID, troopByPosition.BelongedFaction.ID) < 0))
                {
                    rationRate += ((float)troopByPosition.RationDaysLeft) / ((float)troopByPosition.RationDays);
                    num2++;
                    num += troopByPosition.FightingForce;
                }
            }
            if (num2 > 1)
            {
                rationRate /= (float)num2;
            }
            return num;
        }

        private List<DiplomaticRelation> GetDiplomaticRelations()
        {
            var result = Session.Current.Scenario.GetDiplomaticRelationListByFactionID(BelongedFaction.ID);

            return result;
        }

        /// <summary>
        /// 解盟
        /// </summary>
        /// <returns></returns>
        public List<DiplomaticRelation> GetResetDiplomaticRelationList()
        {
            var result = new List<DiplomaticRelation>();

            if (BelongedFaction == null) return result;

            foreach (var diplomaticRelation in GetDiplomaticRelations())
            {
                if (diplomaticRelation.IsAlliance
                    && diplomaticRelation.RelationFaction1 != null
                    && diplomaticRelation.RelationFaction2 != null)
                {
                    result.Add(diplomaticRelation);
                }
            }

            return result;
        }

        /// <summary>
        /// 亲善
        /// </summary>
        /// <returns></returns>
        public List<DiplomaticRelation> GetEnhanceDiplomaticRelationList()
        {
            var result = new List<DiplomaticRelation>();

            if (BelongedFaction == null) return result;

            foreach (var diplomaticRelation in GetDiplomaticRelations())
            {
                if (diplomaticRelation.RelationFaction1 != null && diplomaticRelation.RelationFaction2 != null)
                {
                    result.Add(diplomaticRelation);
                }
            }

            return result;
        }

        /// <summary>
        /// 结盟
        /// </summary>
        /// <returns></returns>
        public List<DiplomaticRelation> GetAllyDiplomaticRelationList()
        {
            var result = new List<DiplomaticRelation>();

            if (BelongedFaction == null) return result;

            foreach (var diplomaticRelation in GetDiplomaticRelations())
            {
                if (!diplomaticRelation.IsAlliance
                    && diplomaticRelation.AllianceCooldown == 0
                    && diplomaticRelation.Relation >= DiplomacyEvaluator.AllyRelation
                    && diplomaticRelation.RelationFaction1 != null
                    && diplomaticRelation.RelationFaction2 != null)
                {
                    result.Add(diplomaticRelation);
                }
            }

            return result;
        }

        /// <summary>
        /// 停战
        /// </summary>
        /// <returns></returns>
        public List<DiplomaticRelation> GetTruceDiplomaticRelationList()
        {
            var result = new List<DiplomaticRelation>();

            if (BelongedFaction == null) return result;
            
            foreach (var diplomaticRelation in GetDiplomaticRelations())
            {
                if (diplomaticRelation.RelationFaction1 != null 
                    && diplomaticRelation.RelationFaction2 != null 
                    && diplomaticRelation.Truce < 1)
                {
                    result.Add(diplomaticRelation);
                }
            }

            return result;
        }

        /// <summary>
        /// 劝降
        /// </summary>
        /// <returns></returns>
        public List<DiplomaticRelation> GetQuanXiangDiplomaticRelationList()
        {
            var result = new List<DiplomaticRelation>();

            if (BelongedFaction == null || !Session.Current.Scenario.IsPlayer(BelongedFaction)) return result;

            var adjacentFactions = BelongedFaction.GetPersuadableFactions();

            foreach (var diplomaticRelation in GetDiplomaticRelations())
            {
                var faction1 = diplomaticRelation.RelationFaction1;
                var faction2 = diplomaticRelation.RelationFaction2;

                if (!diplomaticRelation.IsAlliance && faction1 != null && faction2 != null
                    && (adjacentFactions.Contains(faction1) || adjacentFactions.Contains(faction2)))
                {
                    result.Add(diplomaticRelation);
                }
            }

            return result;
        }
        /*
        private GameObjectList AIQuanXiangDiplomaticRelationList = new GameObjectList ();
        public GameObjectList GetAIQuanXiangDiplomaticRelationList()
        {
            this.AIQuanXiangDiplomaticRelationList.Clear();
            if (this.BelongedFaction != null && !Session.Current.Scenario.IsPlayer(this.BelongedFaction))
            {
                foreach (DiplomaticRelationDisplay display in Session.Current.Scenario.DiplomaticRelations.GetDiplomaticRelationDisplayListByFactionID(this.BelongedFaction.ID))
                {
                    if (display.Relation < Session.GlobalVariables.FriendlyDiplomacyThreshold && (display.LinkedFaction1 != null) && (display.LinkedFaction2 != null)
                          && (this.BelongedFaction.AdjecentFactionList.GameObjects.Contains(display.LinkedFaction2) || this.BelongedFaction.AdjecentFactionList.GameObjects.Contains(display.LinkedFaction1)))
                    {

                        //foreach (Faction f in this.BelongedFaction.AdjecentFactionList)
                        {
                            //if (this.BelongedFaction.Reputation > f.Reputation  && this.BelongedFaction.Army != 0 && this.BelongedFaction.Army >= f.Army * 5)
                            {
                                this.AIQuanXiangDiplomaticRelationList.Add(display);
                            }
                        }
                    }

                }
            }
            return this.AIQuanXiangDiplomaticRelationList;
        }
        */

        /// <summary>
        /// 声讨
        /// </summary>
        /// <returns></returns>
        public List<DiplomaticRelation> GetDenounceDiplomaticRelationList()
        {
            var result = new List<DiplomaticRelation>();

            if (BelongedFaction == null) return result;

            foreach (var diplomaticRelation in GetDiplomaticRelations())
            {
                if (!diplomaticRelation.IsAlliance
                    && diplomaticRelation.RelationFaction1 != null
                    && diplomaticRelation.RelationFaction2 != null)
                {
                    result.Add(diplomaticRelation);
                }
            }

            return result;
        }

        public List<Person> GetRewardPersons()
        {
            var result = new List<Person>();

            foreach (Person person in Persons)
            {
                if (!person.RewardFinished && person.Loyalty < 100 && person != BelongedFaction.Leader)
                {
                    result.Add(person);
                }
            }
            return result;
        }

        public Routeway GetRouteway(LinkNode node, bool hasEnd)
        {
            Architecture architecture = node.A;

            foreach (Routeway routeway in Routeways)
            {
                if (routeway.DestinationArchitecture == architecture && (!hasEnd || routeway.EndArchitecture == architecture))
                {
                    return routeway;
                }
            }
            return BuildRouteway(node, hasEnd);
        }

        public List<Architecture> GetRoutewayDestinationArchitectureList()
        {
            RoutewayDestinationArchitectures.Clear();
            RoutewayProcedures.Clear();

            foreach (var architecture in BelongedFaction.Architectures)
            {
                architecture.surplusRate = 0f;
                architecture.PathRoutewayID = -1;
            }

            surplusRate = 1f;
            RoutewayProcedures.Enqueue(new RoutewayProcedureDetail(this, 1f));
            while (RoutewayProcedures.Count > 0)
            {
                RoutewayProcedureDetail detail = RoutewayProcedures.Dequeue();
                AddCloseRoutewayDestinationArchitectures(detail.Start, detail.PreviousRate);
            }
            
            return RoutewayDestinationArchitectures.Values.ToList();
        }

        public GameArea GetRoutewayStartArea()
        {
            return GetAllContactArea().GetContactArea();
        }

        public GameArea GetRoutewayStartPoints()
        {
            GameArea area = new GameArea();
            foreach (Point point in this.GetRoutewayStartArea().Area)
            {
                if (this.IsRoutewayPossible(point))
                {
                    area.AddPoint(point);
                }
            }
            if (area.Count == 0)
            {
                foreach (Point point in this.ContactArea.Area)
                {
                    if (this.IsRoutewayPossible(point))
                    {
                        area.AddPoint(point);
                    }
                }
            }
            if (area.Count == 0)
            {
                foreach (Point point in this.LongViewArea.Area)
                {
                    if (this.IsRoutewayPossible(point))
                    {
                        area.AddPoint(point);
                    }
                }
            }
            return area;
        }

        public List<Military> GetShelledMilitaryList(MilitaryType militaryType)
        {
            var result = new List<Military>();

            foreach (var military in Militaries)
            {
                if (military.Quantity > 0 && military.Morale > 0 && military.Kind.Type != militaryType)
                {
                    result.Add(military);
                }
            }
            return result;
        }

        /*
        public GameArea GetSpyArchitectureArea()
        {
            GameArea area = new GameArea();
            foreach (Architecture architecture in Session.Current.Scenario.Architectures)
            {
                if ((architecture.BelongedFaction != null) && (architecture.BelongedFaction != this.BelongedFaction))
                {
                    foreach (Point point in architecture.ArchitectureArea.Area)
                    {
                        area.AddPoint(point);
                    }
                }
            }
            return area;
        }
         */

        public List<Military> GetTrainingMilitaryList()
        {
            var result = new List<Military>();

            foreach (var military in Militaries)
            {
                if (military.Quantity > 0 && (military.Morale < military.MoraleCeiling || military.Combativity < military.CombativityCeiling))
                {
                    result.Add(military);
                }
            }
            return result;
        }

        public List<Architecture> GetTransferArchitectureList()
        {
            var result = new List<Architecture>();

            if (BelongedFaction == null) return result;
            
            foreach (var architecture in BelongedFaction.Architectures)
            {
                if (architecture != this)
                {
                    result.Add(architecture);
                }
            }

            return result;
        }

        public GameArea GetTroopEnterableArea(Troop troop)
        {
            GameArea area = new GameArea();
            foreach (Point point in this.ArchitectureArea.Area)
            {
                if (Session.Current.Scenario.GetWaterPositionMapCost(troop.Army.Kind, point) < 3500)
                {
                    area.AddPoint(point);
                }
            }
            foreach (Point point in this.ContactArea.Area)
            {
                if (troop.IsMovableOnPosition(point) && (Session.Current.Scenario.GetWaterPositionMapCost(troop.Army.Kind, point) < 3500))
                {
                    area.AddPoint(point);
                }
            }
            return area;
        }

        public bool GossipAvail()
        {
            return ((this.MovablePersons.Count > 0 && (this.Fund >= this.GossipArchitectureFund)) && (this.GetGossipArchitectureArea().Count > 0));
        }

        public bool JailBreakAvail()
        {
            return ((this.MovablePersons.Count > 0 && (this.Fund >= this.JailBreakArchitectureFund)) && (this.GetJailBreakArchitectureArea().Count > 0));
        }

        public bool AssassinateAvail() => MovablePersons.Count > 0 && GetAssassinateArchitectureArea(BelongedFaction).Count > 0;

        private void characteristicsDoWork()
        {
            foreach (var influence in Characteristics.Values)
            {
                influence.DoWork(this);
            }
        }

        private void HandleFacilities()
        {
            this.CheckBuildingFacility();
            this.TryRecoverDisabledFacilitiesDaily();
            this.RecoverFacilityEndurance();
            this.FacilityDoWork();
            this.DecayInternalStatOverflows();
        }

        public bool HasAnyPerson() => Persons.Count > 0 || GetMovingPersons().Count > 0;

        public bool HasCampaignableMilitary()
        {
            foreach (var military in Militaries)
            {
                if (!military.IsTransport && military.Quantity > 0 && military.Morale > 0)
                {
                    return true;
                }
            }
            return false;
        }

        public bool HasCaptive() => CaptiveCount > 0;

        public bool HasFactionCaptive(Faction f)
        {
            foreach (Captive c in this.Captives)
            {
                if (c.CaptiveFaction == f)
                {
                    return true;
                }
            }
            return false;
        }

        private bool HasCloserOffensiveArchitecture(LinkNode node, out Architecture closer)
        {
            closer = null;
            foreach (Architecture architecture in this.BelongedFaction.Architectures)
            {
                if (architecture != this)
                {
                    LinkNode node2 = null;
                    architecture.AIAllLinkNodes.TryGetValue(node.A.ID, out node2);
                    if (((node2 != null) && (node2.Level < node.Level)) && (node2.Kind != LinkKind.None))
                    {
                        closer = architecture;
                        return true;
                    }
                }
            }
            return false;
        }

        public bool HasContactHostileTroop(Faction faction)
        {
            foreach (Point point in this.GetAllContactArea().Area)
            {
                Troop troopByPosition = Session.Current.Scenario.GetTroopByPosition(point);
                if ((troopByPosition != null) && !troopByPosition.IsFriendly(faction))
                {
                    return true;
                }
            }
            return false;
        }

        public bool HasEnoughForceOffensiveMilitary()
        {
            foreach (var military in Militaries)
            {
                if (IsOffensiveMilitary(military) && military.Scales >= 30)
                {
                    return true;
                }
            }
            return false;
        }

        public bool HasExperiencedLeaderMilitary(Person person)
        {
            foreach (var military in Militaries)
            {
                if (military.Leader == person && military.LeaderExperience >= 200)
                {
                    return true;
                }
            }
            return false;
        }
        public bool HasPrincess() => GetConcubines().Count > 0;

        public bool HasLandLink()
        {
            return (this.AILandLinks.Count > 0);
        }

        public bool HasWaterLink()
        {
            return (this.AIWaterLinks.Count > 0);
        }

        public bool HasFacility()
        {
            return (this.FacilityCount > 0);
        }
        
        public bool HasFaction()
        {
            return (this.BelongedFaction != null);
        }

        public bool ArchitectureEditMode()
        {
            return true;
        }

        public bool HasFactionInClose(Faction faction, int level)
        {
            foreach (LinkNode node in this.AIAllLinkNodes.Values)
            {
                if (node.Level > level)
                {
                    return false;
                }
                if (node.A.BelongedFaction == faction)
                {
                    return true;
                }
            }
            return false;
        }

        /*
        public bool HasFactionSpy(Faction faction)
        {
            foreach (SpyPack pack in this.SpyPacks)
            {
                if (pack.SpyPerson.BelongedFaction == faction)
                {
                    return true;
                }
            }
            return false;
        }
        */

        public bool HasFollowedLeaderMilitary(Person person)
        {
            foreach (var military in Militaries)
            {
                if (military.FollowedLeader == person)
                {
                    return true;
                }
            }
            return false;
        }

        private bool HasHostileArchitectureOnPath(LinkNode node)
        {
            foreach (Architecture architecture in node.Path)
            {
                if (((architecture != this) && (architecture != node.A))
                    && !((architecture.BelongedFaction == null)
                        || this.IsFriendlyWithoutTruce(architecture.BelongedFaction)
                        || (this.BelongedFaction != null && this.BelongedFaction.HasMilitaryPassage(architecture.BelongedFaction))))
                {
                    return true;
                }
            }
            return false;
        }

        public bool HasHostileTroopsInArchitecture()
        {
            foreach (Point point in this.ArchitectureArea.Area)
            {
                Troop troopByPosition = Session.Current.Scenario.GetTroopByPosition(point);
                if ((troopByPosition != null) && !troopByPosition.IsFriendly(this.BelongedFaction))
                {
                    return true;
                }
            }
            return false;
        }

        public bool HasOwnFactionTroopsInArchitecture()
        {
            foreach (Point point in this.ArchitectureArea.Area)
            {
                Troop troopByPosition = Session.Current.Scenario.GetTroopByPosition(point);
                if ((troopByPosition != null) && troopByPosition.BelongedFaction == this.BelongedFaction)
                {
                    return true;
                }
            }
            return false;
        }

        public void ResetLandLink(List<Architecture> architectures)
        {
            foreach (Architecture architecture in AILandLinks)
            {
                architecture.AILandLinks.Remove(this);
            }
            AILandLinks.Clear();
            foreach (var architecture in architectures)
            {
                if (architecture != null)
                {
                    AILandLinks.Add(architecture);
                }
            }
            foreach (Architecture architecture in AILandLinks)
            {
                architecture.AILandLinks.Add(this);
            }
        }

        public void ResetWaterLink(List<Architecture> architectures)
        {
            foreach (Architecture architecture in this.AIWaterLinks)
            {
                architecture.AIWaterLinks.Remove(this);
            }
            AIWaterLinks.Clear();
            foreach (var architecture in architectures)
            {
                if (architecture != null)
                {
                    AIWaterLinks.Add(architecture);
                }
            }
            foreach (Architecture architecture in AIWaterLinks)
            {
                architecture.AIWaterLinks.Add(this);
            }
        }

        public bool HasHostileTroopsInView()
        {
            if (Session.GlobalVariables.AIQuickBattle)
            {
                foreach (var architecture in Session.Current.Scenario.Architectures.Values)
                {
                    if (architecture.AIBattlingArchitectures.Contains(this))
                    {
                        return true;
                    }
                }
            }

            if (Session.Current.Scenario.Troops.Count == 0)
            {
                return false;
            }

            GameArea viewArea = this.ViewArea;
            if ((this.RecentlyAttacked > 0) || (this.ArmyScale > this.NormalArmyScale))
            {
                viewArea = this.LongViewArea;
            }
            foreach (Point point in viewArea.Area)
            {
                Troop troopByPosition = Session.Current.Scenario.GetTroopByPosition(point);
                if ((troopByPosition != null) && (!troopByPosition.IsFriendly(this.BelongedFaction) && (troopByPosition.Status != TroopStatus.Ambushing)))
                {
                    return true;
                }
            }
            return false;
        }

        public bool HasOwnFactionTroopsInView()
        {
            if (Session.GlobalVariables.AIQuickBattle)
            {
                foreach (var architecture in Session.Current.Scenario.Architectures.Values)
                {
                    if (architecture.AIBattlingArchitectures.Contains(this))
                    {
                        return true;
                    }
                }
            }

            GameArea viewArea = this.LongViewArea;
            foreach (Point point in viewArea.Area)
            {
                Troop troopByPosition = Session.Current.Scenario.GetTroopByPosition(point);
                if (troopByPosition != null && troopByPosition.BelongedFaction == this.BelongedFaction)
                {
                    return true;
                }
            }
            return false;
        }

        public bool HasMilitary() => Militaries.Count > 0;

        public bool HasMovingPerson() => GetMovingPersons().Count > 0;

        public bool HasNoFactionPerson() => NoFactionPersonCount > 0;

        public bool HasOffensiveMilitary()
        {
            foreach (var military in Militaries)
            {
                if (IsOffensiveMilitary(military))
                {
                    return true;
                }
            }
            return false;
        }

        public bool HasOffensiveSectionInClose(out Section section, int level)
        {
            section = null;
            foreach (LinkNode node in this.AIAllLinkNodes.Values)
            {
                if (node.Level > level)
                {
                    return false;
                }
                if (((node.A.BelongedSection != null) && (node.A.BelongedSection.BelongedFaction == this.BelongedFaction)) && node.A.BelongedSection.AIDetail.ValueOffensiveCampaign)
                {
                    section = node.A.BelongedSection;
                    return true;
                }
            }
            return false;
        }

        public bool HasPerson()
        {
            return (this.Persons.Count > 0);
        }

        public bool HasRelationUnderZeroHostileTroopsInView()
        {
            if (this.BelongedFaction != null)
            {
                GameArea viewArea = this.ViewArea;
                if (_architectureKind.HasLongView && (this.ArmyScale < this.NormalArmyScale))
                {
                    viewArea = this.LongViewArea;
                }
                foreach (Point point in viewArea.Area)
                {
                    Troop troopByPosition = Session.Current.Scenario.GetTroopByPosition(point);
                    if ((((troopByPosition != null) && (troopByPosition.BelongedFaction != null)) && (troopByPosition.Status != TroopStatus.Ambushing)) && (Session.Current.Scenario.GetDiplomaticRelation(this.BelongedFaction.ID, troopByPosition.BelongedFaction.ID) < 0))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public bool HasRouteway(Architecture destination)
        {
            foreach (Routeway routeway in Routeways)
            {
                if (routeway.DestinationArchitecture == destination)
                {
                    return true;
                }
            }

            return false;
        }

        public bool HasRouteway(LinkNode node, bool hasEnd)
        {
            float rate = 1f;
            Architecture architecture = node.A;

            foreach (Routeway routeway in Routeways)
            {
                if ((routeway.DestinationArchitecture == architecture && (!hasEnd || routeway.EndArchitecture == architecture)) && routeway.LastPoint.ConsumptionRate <= BelongedFaction.RoutewayPathBuilder.ConsumptionMax)
                {
                    return true;
                }
            }

            return FindRouteway(node, hasEnd, out rate);
        }

        public bool HasRouteway(LinkNode node, bool hasEnd, out float rate)
        {
            Architecture architecture = node.A;

            foreach (Routeway routeway in Routeways)
            {
                if ((routeway.DestinationArchitecture == architecture && (!hasEnd || routeway.EndArchitecture == architecture)) && routeway.LastPoint.ConsumptionRate <= BelongedFaction.RoutewayPathBuilder.ConsumptionMax)
                {
                    rate = routeway.LastPoint.ConsumptionRate;
                    return true;
                }
            }

            return FindRouteway(node, hasEnd, out rate);
        }

        public List<Routeway> HasRoutewayList(Architecture destination)
            => Routeways.Where(x => x.DestinationArchitecture == destination).ToList();

        public bool HasInformation() => Informations.Count > 0;

        public bool FactionHasInformation() => BelongedFaction?.HasInformation() ?? false;

        public int ShuijunMilitaryCount
        {
            get
            {
                int num = 0;
                foreach (var military in Militaries)
                {
                    if (military.Kind.Type == MilitaryType.Navy)
                    {
                        num++;
                    }
                }
                return num;
            }
        }

        public bool HasShuijun()
        {
            return ShuijunMilitaryCount > 0;
        }

        public bool HasShuijunMilitaryKind()
        {
            foreach (var kind in BelongedFaction.AvailableMilitaryKinds.Values)
            {
                if (kind.Type == MilitaryType.Navy && !kind.IsTransport && kind.ID != 28)
                {
                    return true;
                }
            }
            foreach (var kind in privateMilitaryKinds.Values)
            {
                if (kind.Type == MilitaryType.Navy && !kind.IsTransport && kind.ID != 28)
                {
                    return true;
                }
            }
            return false;
        }

        public bool HasMarriageToMake()
        {
            var persons = GetMarryablePersons();

            return persons.Count > 0;
        }

        public bool HasMarriageToMake2() => MakeMarryablePersons2().Count > 0;

        public bool HasChildrenToTrain()
        {
            return this.BelongedFaction.Leader.TrainableChildren.Count > 0;
        }

        public bool HasUnavailablePerson(List<Person> personList)
        {
            foreach (var person in personList)
            {
                if (person.LocationArchitecture == null)
                {
                    return true;
                }
            }
            return false;
        }

        public bool HasWorkingPerson()
        {
            foreach (Person person in this.Persons)
            {
                if (person.WorkKind != ArchitectureWorkKind.无)
                {
                    return true;
                }
            }
            return false;
        }

        public bool HigtViewTroop(Troop troop)
        {
            return (this.ViewArea.HasPoint(troop.Position) && (((this.BelongedFaction != null) && this.IsFriendly(troop.BelongedFaction)) || (troop.Status != TroopStatus.Ambushing)));
        }

        public void IncreaseAgriculture(int increment)
        {
            if (this.AgricultureCeiling == 0) return;
            if (increment > 0 && this.Agriculture >= this.AgricultureCeiling)
            {
                return;
            }
            if (increment <= 0)
            {
                this.Agriculture = Math.Max(0, this.Agriculture + increment);
                return;
            }
            float actualIncrement = increment * (1 - (float)this.Agriculture / this.AgricultureCeiling);
            this.Agriculture += (int)Math.Floor(actualIncrement);
            if (GameObject.Random(1000000) < (actualIncrement - Math.Floor(actualIncrement)) * 1000000)
            {
                this.Agriculture++;
            }

            if (this.Agriculture > this.AgricultureCeiling)
            {
                this.Agriculture = this.AgricultureCeiling;
            }
        }

        public void IncreaseCommerce(int increment)
        {
            if (this.CommerceCeiling == 0) return;
            if (increment > 0 && this.Commerce >= this.CommerceCeiling)
            {
                return;
            }
            if (increment <= 0)
            {
                this.Commerce = Math.Max(0, this.Commerce + increment);
                return;
            }
            float actualIncrement = increment * (1 - (float)this.Commerce / this.CommerceCeiling);
            this.Commerce += (int)Math.Floor(actualIncrement);
            if (GameObject.Random(1000000) < (actualIncrement - Math.Floor(actualIncrement)) * 1000000)
            {
                this.Commerce++;
            }

            if (this.Commerce > this.CommerceCeiling)
            {
                this.Commerce = this.CommerceCeiling;
            }
        }

        public int IncreaseDomination(int increment)
        {
            if (this.DominationCeiling == 0) return 0;
            int old = this.Domination;
            if (increment > 0 && this.Domination >= this.DominationCeiling)
            {
                return 0;
            }
            if (increment <= 0)
            {
                this.Domination = Math.Max(0, this.Domination + increment);
                return this.Domination - old;
            }

            float actualIncrement = increment * (1 - (float)this.Domination / this.DominationCeiling);
            this.Domination += (int)Math.Floor(actualIncrement);
            if (GameObject.Random(1000000) < (actualIncrement - Math.Floor(actualIncrement)) * 1000000)
            {
                this.Domination++;
            }

            if (this.Domination > this.DominationCeiling)
            {
                this.Domination = this.DominationCeiling;
            }

            return this.Domination - old;
        }

        public int IncreaseEndurance(int increment)
        {
            if (increment <= 0)
            {
                return 0;
            }
            if (this.EnduranceCeiling == 0) return 0;

            int old = this.Endurance;
            if (this.Endurance >= this.EnduranceCeiling)
            {
                return 0;
            }

            float actualIncrement = increment * (1 - (float)this.Endurance / this.EnduranceCeiling);
            this.Endurance += (int)Math.Floor(actualIncrement);
            if (GameObject.Random(1000000) < (actualIncrement - Math.Floor(actualIncrement)) * 1000000)
            {
                this.Endurance++;
            }

            if (this.Endurance > this.EnduranceCeiling)
            {
                this.Endurance = this.EnduranceCeiling;
            }

            if (this.Endurance == 0)
            {
                this.WallStateChange();
            }

            return this.Endurance - old;
        }

        public void IncreaseFood(int increment)
        {
            var original = Food;
            Food = (int)Math.Clamp((long)Food + increment, 0L, int.MaxValue);
            increment = Food - original;
            this.IncrementNumberList.AddNumber(increment, CombatNumberKind.粮草, this.Position);
            this.ShowNumber = true;
        }

        public void IncreaseFund(int increment)
        {
            var original = Fund;
            Fund = (int)Math.Clamp((long)Fund + increment, 0L, int.MaxValue);
            var delta = Fund - original;

            IncrementNumberList.AddNumber(delta, CombatNumberKind.资金, Position);
            ShowNumber = true;
        }

        public void IncreaseMilitaryPopulation(int increment)
        {
            if (increment > 0)
            {
                if (MilitaryPopulation >= PopulationCeiling) return;
                MilitaryPopulation = Math.Min(PopulationCeiling, MilitaryPopulation + increment);
            }
            else
            {
                MilitaryPopulation = Math.Max(0, MilitaryPopulation + increment);
            }
        }

        public void IncreaseMorale(int increment)
        {
            if (this.MoraleCeiling == 0) return;
            if (increment > 0 && this.Morale >= this.MoraleCeiling)
            {
                return;
            }
            if (increment <= 0)
            {
                this.Morale = Math.Max(0, this.Morale + increment);
                return;
            }
            float actualIncrement = increment * (1 - (float)this.Morale / this.MoraleCeiling);
            this.Morale += (int)Math.Floor(actualIncrement);
            if (GameObject.Random(1000000) < (actualIncrement - Math.Floor(actualIncrement)) * 1000000)
            {
                this.Morale++;
            }

            if (this.Morale > this.MoraleCeiling)
            {
                this.Morale = this.MoraleCeiling;
            }
        }

        public int IncreasePopulation(int value)
        {
            if (PopulationCeiling == 0) return 0;
            if (value > 0 && Population >= PopulationCeiling) return 0;

            var oldPopulation = Population;

            if (value > 0)
            {
                Population = Math.Min(PopulationCeiling, Population + value);
            }
            else
            {
                Population = Math.Max(0, Population + value);
            }

            return Population - oldPopulation;
        }

        public void IncreaseTechnology(int increment)
        {
            if (this.TechnologyCeiling == 0) return;
            if (increment > 0 && this.Technology >= this.TechnologyCeiling)
            {
                return;
            }
            if (increment <= 0)
            {
                this.Technology = Math.Max(0, this.Technology + increment);
                return;
            }
            float actualIncrement = increment * (1 - (float)this.Technology / this.TechnologyCeiling);
            this.Technology += (int)Math.Floor(actualIncrement);
            if (GameObject.Random(1000000) < (actualIncrement - Math.Floor(actualIncrement)) * 1000000)
            {
                this.Technology++;
            }

            if (this.Technology > this.TechnologyCeiling)
            {
                this.Technology = this.TechnologyCeiling;
            }
        }

        private void IncreaseViewAreaCombativity()
        {
            if (this.IncrementOfCombativityInViewArea > 0)
            {
                foreach (Point point in this.ViewArea.Area)
                {
                    Troop troopByPosition = Session.Current.Scenario.GetTroopByPosition(point);
                    if ((troopByPosition != null) && this.IsFriendlyWithoutTruce(troopByPosition.BelongedFaction))
                    {
                        troopByPosition.IncreaseCombativity(this.IncrementOfCombativityInViewArea);
                    }
                }
            }
        }

        public bool InformationAvail()
        {
            if (MovablePersons.Count > 0)
            {
                foreach (var informationKind in Session.Current.Scenario.GameCommonData.AllInformationKinds.Values)
                {
                    if (informationKind.CostFund <= Fund) return true;
                }
            }
            
            if (!Session.Current.Scenario.IsPlayer(BelongedFaction ) && BelongedFaction.PersonCount == 1) return false;
           
            return false;
        }

        public bool StopInformationAvail() => Informations.Count > 0;

        public int InformationDayCost => Informations.Sum(x => x.DayCost);

        public string InformationCostString => $"{InformationDayCost * 30}/月";

        public void RemoveAllInformations()
        {
            RemoveInformations(Informations.ToList());
        }

        private bool IsInformationProtectedForCampaign(Information inf)
        {
            if (inf == null || inf.Area == null || BelongedFaction == null) return false;

            int dayInTurn = Math.Max(1, Session.Parameters.DayInTurn);
            int maxCampaignReconDays = Math.Max(15, 4 * dayInTurn);
            if (inf.DaysStarted > maxCampaignReconDays) return false;

            var scenario = Session.Current.Scenario;
            bool hasOwnTroop = false;
            bool hasEnemyTroop = false;

            foreach (var point in inf.Area.Area)
            {
                var arch = scenario.GetArchitectureByPosition(point);
                if (arch != null)
                {
                    if (PlanArchitecture != null && arch == PlanArchitecture)
                    {
                        return true;
                    }
                    var legion = BelongedFaction.GetLegion(arch);
                    if (legion != null && legion.Kind == LegionKind.Offensive && legion.Troops.Count > 0)
                    {
                        return true;
                    }
                }

                if (inf.DaysStarted <= 2 * dayInTurn && (!hasOwnTroop || !hasEnemyTroop))
                {
                    var troop = scenario.GetTroopByPosition(point);
                    if (troop != null)
                    {
                        if (troop.BelongedFaction == BelongedFaction) hasOwnTroop = true;
                        else if (!IsFriendly(troop.BelongedFaction)) hasEnemyTroop = true;
                        if (hasOwnTroop && hasEnemyTroop) return true;
                    }
                }
            }

            return false;
        }

        private void InformationDayEvent()
        {
            // AI 城池严格按配置控费与限额，避免像旧版一样单城情报网每月烧掉上万资金拖垮财政；
            // 但豁免正在支撑 PlanArchitecture 出征侦察或活跃进攻军团的短期情报网，用完即裁撤
            if (Informations.Count > 0 && BelongedFaction != null && !Session.Current.Scenario.IsPlayer(BelongedFaction))
            {
                var econCfg = FactionScaleHelper.EconomyAI;
                int maxMonthlyInfoCost = Math.Max(300, (int)(ExpectedFund * Math.Clamp(econCfg.MaxInfoMonthlyFundShare, 0.01f, 0.50f)));
                bool canPrune = econCfg.PruneInfoEvenIfAbundant || !IsFundAbundant;
                if (canPrune)
                {
                    long factionFund = 0;
                    foreach (var a in BelongedFaction.Architectures)
                    {
                        if (a != null && !a.Abandoned) factionFund += a.Fund;
                    }
                    bool factionNotRich = factionFund < econCfg.InfoRichFactionMinFund;
                    while (Informations.Count > 0
                        && (factionNotRich
                            || BelongedFaction.InformationCount > econCfg.MaxFactionAIInformations
                            || InformationDayCost * 30 > maxMonthlyInfoCost))
                    {
                        Information costliest = null;
                        for (int i = 0; i < Informations.Count; i++)
                        {
                            var inf = Informations[i];
                            if (IsInformationProtectedForCampaign(inf)) continue;
                            if (costliest == null || inf.DayCost > costliest.DayCost)
                            {
                                costliest = inf;
                            }
                        }
                        if (costliest == null) break;
                        RemoveInformations(new List<Information> { costliest });
                    }
                }
            }

            int cost = this.InformationDayCost;
            if (this.Fund >= cost)
            {
                this.DecreaseFund(cost);
            }
            else
            {
                this.RemoveAllInformations();
            }
            //foreach (Information information in this.Informations)
            //{
            //    information.CheckAmbushTroop();
            //    information.DaysStarted++;
            //}
        }

        private void InsideTacticsAI()
        {
            //if (((this.PlanArchitecture == null) || GameObject.Chance(10)) && this.HasPerson())
            if (this.HasPerson())
            {
                if (((this.RecentlyAttacked <= 0) && (this.PlanArchitecture == null)) && !this.HasHostileTroopsInView())
                {
                    //Label_0221:
                    foreach (var person in Persons.ToList())
                    {
                        if (((!withoutTruceFrontline || !GameObject.GetChance(5)) && !GameObject.GetChance(20)) || (GameObject.Random(Session.Current.Scenario.Date.Day) < GameObject.Random(30)))
                        {
                            continue;
                        }
                        if (GameObject.GetChance(100 - Session.Parameters.AutoLearnSkillSuccessRate * Session.Parameters.LearnSkillDays) && person.HasLearnableSkill)
                        {
                            person.GoForStudySkill();
                        }
                        else if (GameObject.GetChance(50))
                        {
                            List<Title> higherLevelLearnableTitle = person.HigherLevelLearnableTitle;
                            if (higherLevelLearnableTitle.Count > 0)
                            {
                                person.GoForStudyTitle(higherLevelLearnableTitle[GameObject.Random(higherLevelLearnableTitle.Count)]);
                            }
                        }
                        else
                        {
                            foreach (var stunt in StaticMethods.GetRandomList(Session.Current.Scenario.GameCommonData.AllStunts.Values.ToList()))
                            {
                                if (!person.HasStunt(stunt.ID) && stunt.IsLearnable(person) &&
                                    GameObject.GetChance(100 - Session.Parameters.AutoLearnStuntSuccessRate * Session.Parameters.LearnStuntDays))
                                {
                                    person.GoForStudyStunt(stunt);
                                    break;
                                }
                            }
                        }
                    }

                    foreach (var person in GetPersonsExcludeNvGuan())
                    {
                        if (person.ReturnedDaySince < 3) continue;
                        if (Fund < Session.Parameters.InternalFundCost
                            || (person.WaitForFeiZi == null
                                && person.WorkKind == ArchitectureWorkKind.无
                                && !person.HasFollowingArmy && !person.HasEffectiveLeadingArmy
                                && (!withoutTruceFrontline || GameObject.Random(person.FightingNumber) < 100)))
                        {
                            if (person.Tiredness <= 0)
                            {
                                person.GoForSearch();
                            }
                        }
                    }
                }
            }
        }

        public bool InstigateAvail()
        {
            return ((this.MovablePersons.Count > 0 && (this.Fund >= this.InstigateArchitectureFund)) && (this.GetInstigateArchitectureArea().Count > 0));
        }

        public bool IsCaptiveInArchitecture(Captive captive)
        {
            return Captives.Contains(captive);
        }

        public bool IsFriendly(Faction faction)
        {
            return (BelongedFaction == faction || (BelongedFaction != null && BelongedFaction.IsFriendly(faction)));
        }

        public bool IsFriendlyWithoutTruce(Faction faction)
        {
            if (BelongedFaction == faction) return true;

            return BelongedFaction != null && BelongedFaction.IsFriendlyWithoutTruce(faction);
        }

        public bool IsFull()
        {
            return (((((this.Agriculture >= this.AgricultureCeiling) && (this.Commerce >= this.CommerceCeiling)) && ((this.Technology >= this.TechnologyCeiling) && (this.Domination >= this.DominationCeiling))) && (this.Morale >= this.MoraleCeiling)) && (this.Endurance >= this.EnduranceCeiling));
        }

        public bool IsGood()
        {
            return (((((this.Agriculture >= (this.AgricultureCeiling * 0.5)) && (this.Commerce >= (this.CommerceCeiling * 0.5))) && ((this.Technology >= (this.TechnologyCeiling * 0.5)) && (this.Domination >= (this.DominationCeiling * 0.7)))) && (this.Morale >= (this.MoraleCeiling * 0.5))) && (this.Endurance >= (this.EnduranceCeiling * 0.5)));
        }

        public bool IsVeryGood()
        {
            return (((((this.Agriculture >= (this.AgricultureCeiling * 0.8)) && (this.Commerce >= (this.CommerceCeiling * 0.8))) && ((this.Technology >= (this.TechnologyCeiling * 0.8)) && (this.Domination >= (this.DominationCeiling * 0.8)))) && (this.Morale >= (this.MoraleCeiling * 0.8))) && (this.Endurance >= (this.EnduranceCeiling * 0.8)));
        }

        public bool IsHostile(Faction faction)
        {
            return (BelongedFaction != null && BelongedFaction.IsHostile(faction));
        }

        public bool IsLandLink(Architecture architecture) => AILandLinks.Contains(architecture);

        public bool IsMilitaryUnavailable(Military military)
        {
            return (military.BelongedArchitecture == null);
        }

        public bool IsNodeFoodEnough(LinkNode node, Routeway routeway)
        {
            switch (node.Kind)
            {
                case LinkKind.None:
                    return false;

                case LinkKind.Land:
                    return (((node.A.Food * (1f - routeway.LastPoint.ConsumptionRate)) * Session.Current.Scenario.Date.GetFoodRateBySeason(Session.Current.Scenario.Date.GetSeason(routeway.Length))) >= (node.A.FoodCostPerDayOfLandMilitaries * ((routeway.Length + 6) - (node.A.LandArmyScale / 8))));

                case LinkKind.Water:
                    return (((node.A.Food * (1f - routeway.LastPoint.ConsumptionRate)) * Session.Current.Scenario.Date.GetFoodRateBySeason(Session.Current.Scenario.Date.GetSeason(routeway.Length))) >= (node.A.FoodCostPerDayOfWaterMilitaries * ((routeway.Length + 6) - (node.A.WaterArmyScale / 8))));

                case LinkKind.Both:
                    return (((node.A.Food * (1f - routeway.LastPoint.ConsumptionRate)) * Session.Current.Scenario.Date.GetFoodRateBySeason(Session.Current.Scenario.Date.GetSeason(routeway.Length))) >= (node.A.FoodCostPerDayOfAllMilitaries * ((routeway.Length + 6) - (node.A.ArmyScale / 8))));
            }
            return false;
        }

        public bool IsNodeHelpArmyEnough(LinkNode node)
        {
            switch (node.Kind)
            {
                case LinkKind.None:
                    return false;

                case LinkKind.Land:
                    return ((!node.A.IsImportant && (node.A.LandArmyScale >= node.A.FewArmyScale)) || (node.A.LandArmyScale >= node.A.NormalArmyScale));

                case LinkKind.Water:
                    return ((!node.A.IsImportant && (node.A.WaterArmyScale >= node.A.FewArmyScale)) || (node.A.WaterArmyScale >= node.A.NormalArmyScale));

                case LinkKind.Both:
                    return ((!node.A.IsImportant && (node.A.ArmyScale >= node.A.FewArmyScale)) || (node.A.ArmyScale >= node.A.NormalArmyScale));
            }
            return false;
        }

        public bool IsOffensiveMilitary(Military m)
        {
            return ((((m.Scales >= 3) && (m.Morale >= 80)) && (m.Combativity >= 80)) && (m.InjuryQuantity <= m.Kind.MinScale) && (m.Scales >= m.RetreatScale * 1.5));
        }

        public int OffensiveMilitaryCount() => Militaries.Count(x => IsOffensiveMilitary(x));

        public bool IsOK()
        {
            return (((((this.Agriculture >= (this.AgricultureCeiling * 0.45)) && (this.Commerce >= (this.CommerceCeiling * 0.45))) && ((this.Technology >= (this.TechnologyCeiling * 0.45)) && (this.Domination >= (this.DominationCeiling * 0.7)))) && (this.Morale >= (this.MoraleCeiling * 0.45))) && (this.Endurance >= (this.EnduranceCeiling * 0.4)));
        }

        public bool IsRoutewayPossible(Point p)
        {
            if (Session.Current.Scenario.GetArchitectureByPosition(p) != null)
            {
                return false;
            }
            TerrainDetail terrainDetailByPosition = Session.Current.Scenario.GetTerrainDetailByPosition(p);
            return ((terrainDetailByPosition != null) && ((this.BelongedFaction == null) || ((this.BelongedFaction.RoutewayWorkForce >= terrainDetailByPosition.RoutewayBuildWorkCost) && (terrainDetailByPosition.RoutewayConsumptionRate < 1f))));
        }

        public bool IsSelfFoodEnough(LinkNode node, Routeway routeway)
        {
            //if (routeway.LastPoint != null)   //临时加上，避免跳出
            {
                switch (node.Kind)
                {
                    case LinkKind.None:
                        return false;

                    case LinkKind.Land:
                        return (((this.Food * (1f - routeway.LastPoint.ConsumptionRate)) * Session.Current.Scenario.Date.GetFoodRateBySeason(Session.Current.Scenario.Date.GetSeason(routeway.Length))) >= (this.FoodCostPerDayOfLandMilitaries * ((routeway.Length + 6) - (this.LandArmyScale / 8))));

                    case LinkKind.Water:
                        return (((this.Food * (1f - routeway.LastPoint.ConsumptionRate)) * Session.Current.Scenario.Date.GetFoodRateBySeason(Session.Current.Scenario.Date.GetSeason(routeway.Length))) >= (this.FoodCostPerDayOfWaterMilitaries * ((routeway.Length + 6) - (this.WaterArmyScale / 8))));

                    case LinkKind.Both:
                        return (((this.Food * (1f - routeway.LastPoint.ConsumptionRate)) * Session.Current.Scenario.Date.GetFoodRateBySeason(Session.Current.Scenario.Date.GetSeason(routeway.Length))) >= (this.FoodCostPerDayOfAllMilitaries * ((routeway.Length + 6) - (this.ArmyScale / 8))));
                }
            }
            return false;
        }

        public bool IsSelfHelpArmyEnough(LinkNode node)
        {
            switch (node.Kind)
            {
                case LinkKind.None:
                    return false;

                case LinkKind.Land:
                    return ((!this.IsImportant && (this.LandArmyScale >= this.FewArmyScale)) || (this.LandArmyScale >= this.NormalArmyScale));

                case LinkKind.Water:
                    return ((!this.IsImportant && (this.WaterArmyScale >= this.FewArmyScale)) || (this.WaterArmyScale >= this.NormalArmyScale));

                case LinkKind.Both:
                    return ((!this.IsImportant && (this.ArmyScale >= this.FewArmyScale)) || (this.ArmyScale >= this.NormalArmyScale));
            }
            return false;
        }

        public bool IsSelfMoveArmyEnough(LinkNode node)
        {
            switch (node.Kind)
            {
                case LinkKind.None:
                    return false;

                case LinkKind.Land:
                    return (((((this.IsImportant && (this.HostileLine || this.withoutTruceFrontline)) && (this.LandArmyScale > this.LargeArmyScale)) || (((this.IsImportant && !this.withoutTruceFrontline) && (this.LandArmyScale > this.NormalArmyScale)) || ((!this.IsImportant && this.HostileLine) && (this.LandArmyScale > this.LargeArmyScale)))) || ((!this.IsImportant && this.withoutTruceFrontline) && (this.LandArmyScale > this.NormalArmyScale))) || ((!this.IsImportant && !this.withoutTruceFrontline) && (this.LandArmyScale > this.FewArmyScale)));

                case LinkKind.Water:
                    return (((((this.IsImportant && (this.HostileLine || this.withoutTruceFrontline)) && (this.WaterArmyScale > this.LargeArmyScale)) || (((this.IsImportant && !this.withoutTruceFrontline) && (this.WaterArmyScale > this.NormalArmyScale)) || ((!this.IsImportant && this.HostileLine) && (this.WaterArmyScale > this.LargeArmyScale)))) || ((!this.IsImportant && this.withoutTruceFrontline) && (this.WaterArmyScale > this.NormalArmyScale))) || ((!this.IsImportant && !this.withoutTruceFrontline) && (this.WaterArmyScale > this.FewArmyScale)));

                case LinkKind.Both:
                    return (((((this.IsImportant && (this.HostileLine || this.withoutTruceFrontline)) && (this.ArmyScale > this.LargeArmyScale)) || (((this.IsImportant && !this.withoutTruceFrontline) && (this.ArmyScale > this.NormalArmyScale)) || ((!this.IsImportant && this.HostileLine) && (this.ArmyScale > this.LargeArmyScale)))) || ((!this.IsImportant && this.withoutTruceFrontline) && (this.ArmyScale > this.NormalArmyScale))) || ((!this.IsImportant && !this.withoutTruceFrontline) && (this.ArmyScale > this.FewArmyScale)));
            }
            return false;
        }

        public bool IsSelfOffensiveArmyEnough(LinkNode node)
        {
            switch (node.Kind)
            {
                case LinkKind.None:
                    return false;

                case LinkKind.Land:
                    return (((!Session.Current.Scenario.IsPlayer(node.A.BelongedFaction) && this.LandArmyScale > this.LargeArmyScale) || (node.A.IsImportant && (this.LandArmyScale > node.A.ArmyScale))) || (!node.A.IsImportant && ((this.LandArmyScale * 2) > (node.A.ArmyScale * 3))));

                case LinkKind.Water:
                    return (((!Session.Current.Scenario.IsPlayer(node.A.BelongedFaction) && this.WaterArmyScale > this.LargeArmyScale) || (node.A.IsImportant && (this.WaterArmyScale > node.A.ArmyScale))) || (!node.A.IsImportant && ((this.WaterArmyScale * 2) > (node.A.ArmyScale * 3))));

                case LinkKind.Both:
                    return (((!Session.Current.Scenario.IsPlayer(node.A.BelongedFaction) && this.ArmyScale > this.LargeArmyScale) || (node.A.IsImportant && (this.ArmyScale > node.A.ArmyScale))) || ((!node.A.IsImportant && (this.ArmyScale > this.NormalArmyScale)) && ((this.ArmyScale * 2) > (node.A.ArmyScale * 3))));
            }
            return false;
        }

        public bool IsViewing(Point position)
        {
            return this.LongViewArea.HasPoint(position);
        }

        public bool IsWaterLink(Architecture architecture) => AIWaterLinks.Contains(architecture);

        public bool LevelUpAvail() => GetLevelUpMilitaryList().Count > 0;

        public void LevelUpMilitary(Military m, MilitaryKind militaryKind)
        {
            if ((militaryKind != null) && (m.Kind.LevelUpAvail(this)))
            {
                //this.BelongedFaction.MorphMilitary(m.Kind, militaryKind);
                int num = (m.Quantity * militaryKind.MinScale) / m.Kind.MinScale;
                int num2 = ((m.Experience - m.Kind.LevelUpExperience) * militaryKind.MinScale) / m.Kind.MinScale;
                this.IncreasePopulation(m.Quantity - num);
                this.IncreaseMilitaryPopulation(m.Quantity - num);
                m.Kind = militaryKind;
                m.Quantity = num;
                m.Experience = num2;
                m.Name = m.Kind.Name + "队";
                ExtensionInterface.call("LevelUpMilitary", new Object[] { Session.Current.Scenario, this, m });
            }
        }

        private int RoutewayPathBuilder_OnGetCost(Point position, out float consumptionRate)
        {
            GameArea singleton = new GameArea();
            singleton.AddPoint(position);
            singleton.Centre = position;

            consumptionRate = 0f;
            if (!Session.Current.Scenario.PositionOutOfRange(position))
            {
                int dist = (int)Math.Ceiling(Math.Min(Math.Min(Session.Current.Scenario.GetDistance(singleton, this.pathFinder.startingArchitecture.ArchitectureArea),
                    Session.Current.Scenario.GetDistance(singleton, this.pathFinder.targetArchitecture.ArchitectureArea)), 20));
                if (dist > 4)
                {
                    for (int i = -dist; i <= dist; ++i)
                    {
                        for (int j = Math.Abs(i) - dist; j <= dist - Math.Abs(i); ++j)
                        {
                            Point loc = new Point(position.X + i, position.Y + j);
                            Architecture landedArch = Session.Current.Scenario.GetArchitectureByPosition(loc);

                            if (landedArch != null && landedArch != this.pathFinder.startingArchitecture && landedArch != this.pathFinder.targetArchitecture)
                            {
                                return 1000;
                            }
                        }
                    }
                }

                TerrainDetail terrainDetailByPositionNoCheck = Session.Current.Scenario.GetTerrainDetailByPositionNoCheck(position);
                if (terrainDetailByPositionNoCheck != null)
                {
                    Architecture landedArch = Session.Current.Scenario.GetArchitectureByPosition(position);
                    if (landedArch != null && landedArch != this.pathFinder.startingArchitecture && landedArch != this.pathFinder.targetArchitecture)
                    {
                        return 1000;
                    }
                    else if (landedArch == null)
                    {
                        if (this.pathFinder.MultipleWaterCost && !Session.Current.Scenario.IsWaterPositionRoutewayable(position))
                        {
                            return 1000;
                        }
                        if (this.pathFinder.MustUseWater && (terrainDetailByPositionNoCheck.ID != 6))
                        {
                            return 1000;
                        }
                        else if (!terrainDetailByPositionNoCheck.TroopPassable)
                        {
                            return 1000;
                        }
                    }

                    return 1;
                }
            }
            return 1000;
        }

        private int RoutewayPathBuilder_OnGetPenalizedCost(Point position)
        {
            return 0;
        }

        public void FindLinks(List<Architecture> allArch)
        {
            pathFinder.OnGetCost += new RoutewayPathFinder.GetCost(RoutewayPathBuilder_OnGetCost);
            pathFinder.OnGetPenalizedCost += new RoutewayPathFinder.GetPenalizedCost(RoutewayPathBuilder_OnGetPenalizedCost);
            FindLandLinks(allArch, 50);
            FindWaterLinks(allArch, 50);
        }

        private GameArea GetLandTroopMovableArea()
        {
            GameArea a = new GameArea();
            foreach (Point i in this.ArchitectureArea.Area)
            {
                if (Session.Current.Scenario.GetTerrainDetailByPositionNoCheck(i).ID != 6)
                {
                    a.AddPoint(i);
                }
                else
                {
                    TerrainKind t1 = Session.Current.Scenario.GetTerrainKindByPosition(new Point(i.X - 1, i.Y));
                    TerrainKind t2 = Session.Current.Scenario.GetTerrainKindByPosition(new Point(i.X + 1, i.Y));
                    TerrainKind t3 = Session.Current.Scenario.GetTerrainKindByPosition(new Point(i.X, i.Y - 1));
                    TerrainKind t4 = Session.Current.Scenario.GetTerrainKindByPosition(new Point(i.X, i.Y + 1));
                    if (t1 != TerrainKind.Water && t1 != TerrainKind.None)
                    {
                        a.AddPoint(i);
                    }
                    else if (t2 != TerrainKind.Water && t2 != TerrainKind.None)
                    {
                        a.AddPoint(i);
                    }
                    else if (t3 != TerrainKind.Water && t3 != TerrainKind.None)
                    {
                        a.AddPoint(i);
                    }
                    else if (t4 != TerrainKind.Water && t4 != TerrainKind.None)
                    {
                        a.AddPoint(i);
                    }
                }
            }
            return a;
        }

        private GameArea GetWaterTroopMovableArea()
        {
            return this.ArchitectureArea;
        }

        private RoutewayPathFinder pathFinder = new RoutewayPathFinder();
        private void FindLandLinks(List<Architecture> allArch, int maxDistance)
        {
            foreach (var i in allArch)
            {
                if (i == this) continue;
                if (i.AILandLinks.Contains(this)) continue;
                if (Session.Current.Scenario.GetSimpleDistance(i.Position, this.Position) < maxDistance)
                {
                    pathFinder.ConsumptionMax = 0.7f;
                    pathFinder.startingArchitecture = this;
                    pathFinder.targetArchitecture = i;
                    pathFinder.MultipleWaterCost = !Session.GlobalVariables.LandArmyCanGoDownWater;
                    pathFinder.MustUseWater = false;
                    Point? p1;
                    Point? p2;
                    Session.Current.Scenario.GetClosestPointsBetweenTwoAreas(this.GetLandTroopMovableArea(), i.GetLandTroopMovableArea(), out p1, out p2);
                    if (p1.HasValue && p2.HasValue)
                    {
                        if (pathFinder.GetPath(p1.Value, p2.Value, true))
                        {
                            this.AILandLinks.Add(i);
                            i.AILandLinks.Add(this);
                        }
                    }
                }
            }
        }

        private void FindWaterLinks(List<Architecture> allArch, int maxDistance)
        {
            if (!this.IsBesideWater) return;
            foreach (var i in allArch)
            {
                if (i == this) continue;
                if (!i.IsBesideWater) continue;
                if (i.AIWaterLinks.Contains(this)) continue;
                pathFinder.startingArchitecture = this;
                pathFinder.targetArchitecture = i;
                pathFinder.MultipleWaterCost = false;
                pathFinder.MustUseWater = true;
                if (Session.Current.Scenario.GetSimpleDistance(i.Position, this.Position) < maxDistance)
                {
                    pathFinder.ConsumptionMax = 0.7f;
                    Point? p1;
                    Point? p2;
                    Session.Current.Scenario.GetClosestPointsBetweenTwoAreas(this.GetWaterTroopMovableArea(), i.GetWaterTroopMovableArea(), out p1, out p2);
                    if (p1.HasValue && p2.HasValue)
                    {
                        if (pathFinder.GetPath(p1.Value, p2.Value, true))
                        {
                            this.AIWaterLinks.Add(i);
                            i.AIWaterLinks.Add(this);
                        }
                    }
                }
            }
        }

        public void LoadFromString(GameArea gameArea, string dataString)
        {
            char[] separator = new char[] { ' ', '\n', '\r', '\t' };
            string[] strArray = dataString.Split(separator, StringSplitOptions.RemoveEmptyEntries);
            gameArea.Area.Clear();
            int minX = 10000, minY = 10000, maxX = -10000, maxY = -10000, x, y;
            for (int i = 0; i < strArray.Length; i += 2)
            {
                x = int.Parse(strArray[i]);
                y = int.Parse(strArray[i + 1]);
                gameArea.Area.Add(new Microsoft.Xna.Framework.Point(x, y));
                if (x < minX)
                    minX = x;
                if (x > maxX)
                    maxX = x;
                if (y < minY)
                    minY = y;
                if (y > maxY)
                    maxY = y;
            }
            gameArea.Centre = new Point((minX + maxX) / 2, (minY + maxY) / 2);
        }

        [DataMember]
        public string CaptivesString { get; set; }

        /// <summary>
        /// 初始化资金包（兼容旧格式 "fund days" 与新格式 "fund:days:sourceId"）
        /// </summary>
        /// <param name="data"></param>
        public void InitFundPacks()
        {
            var result = new List<FundPack>();
            if (string.IsNullOrWhiteSpace(FundPacksString))
            {
                FundPacks = result;
                return;
            }
            var strArray = FundPacksString.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);

            for (int i = 0; i < strArray.Length;)
            {
                if (strArray[i].Contains(':'))
                {
                    var parts = strArray[i].Split(':');
                    if (parts.Length >= 2 && int.TryParse(parts[0], out int fund) && int.TryParse(parts[1], out int days))
                    {
                        int sourceId = parts.Length >= 3 && int.TryParse(parts[2], out int sid) ? sid : -1;
                        result.Add(new FundPack(fund, days, sourceId));
                    }
                    i += 1;
                }
                else if (i + 1 < strArray.Length)
                {
                    var fund = int.Parse(strArray[i]);
                    var days = int.Parse(strArray[i + 1]);
                    result.Add(new FundPack(fund, days));
                    i += 2;
                }
                else
                {
                    break;
                }
            }

            FundPacks = result;
        }

        /// <summary>
        /// 初始化粮草包（兼容旧格式 "food days" 与新格式 "food:days:sourceId"）
        /// </summary>
        public void InitFoodPacks()
        {
            var result = new List<FoodPack>();
            if (string.IsNullOrWhiteSpace(FoodPacksString))
            {
                FoodPacks = result;
                return;
            }
            var strArray = FoodPacksString.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);

            for (int i = 0; i < strArray.Length;)
            {
                if (strArray[i].Contains(':'))
                {
                    var parts = strArray[i].Split(':');
                    if (parts.Length >= 2 && int.TryParse(parts[0], out int food) && int.TryParse(parts[1], out int days))
                    {
                        int sourceId = parts.Length >= 3 && int.TryParse(parts[2], out int sid) ? sid : -1;
                        result.Add(new FoodPack(food, days, sourceId));
                    }
                    i += 1;
                }
                else if (i + 1 < strArray.Length)
                {
                    var food = int.Parse(strArray[i]);
                    var days = int.Parse(strArray[i + 1]);
                    result.Add(new FoodPack(food, days));
                    i += 2;
                }
                else
                {
                    break;
                }
            }

            FoodPacks = result;
        }

        /// <summary>
        /// 初始化人口包
        /// </summary>
        public void InitPoplationPacks()
        {
            var result = new List<PopulationPack>();

            var strArray = PopulationPacksString.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);

            for (int i = 0; i < strArray.Length; i += 2)
            {
                var days = int.Parse(strArray[i]);
                var population = int.Parse(strArray[i + 1]);

                result.Add(new PopulationPack(days, population));
            }

            PopulationPacks = result; 
        }

        [DataMember]
        public string PersonsString { get; set; }

        [DataMember]
        public string MovingPersonsString { get; set; }

        [DataMember]
        public string NoFactionPersonsString { get; set; }

        [DataMember]
        public string NoFactionMovingPersonsString { get; set; }

        [DataMember]
        public string feiziliebiaoString { get; set; }

        public List<string> LoadPersonsFromString(Dictionary<int, Person> persons, string dataString, PersonStatus status)
        {
            if (string.IsNullOrEmpty(dataString)) return new List<string>();

            List<string> errorMsg = new List<string>();
            char[] separator = new char[] { ' ', '\n', '\r', '\t' };
            string[] strArray = dataString.Split(separator, StringSplitOptions.RemoveEmptyEntries);
            try
            {
                foreach (string str in strArray)
                {
                    Person t = persons[int.Parse(str)];
                    if (t != null && !Session.Current.Scenario.IsInCaptiveList(t.ID))
                    {
                        t.LocationArchitecture = this;
                        t.LocationTroop = null;
                        t.Status = status;
                        if (status == PersonStatus.Moving || status == PersonStatus.NoFactionMoving)
                        {
                            t.TargetArchitecture = this;
                        }
                    }
                    else if (t == null)
                    {
                        errorMsg.Add("人物ID" + str + "不存在");
                    }
                    else
                    {
                        errorMsg.Add("人物ID" + str + "已成為俘虜，不能出現在城池武將列表中");
                    }
                }
            }
            catch
            {
                errorMsg.Add("人物列表一栏应为半型空格分隔的人物ID");
            }
            return errorMsg;
        }

        public List<string> LoadMilitaryPopulationPacksFromString(string dataString)
        {
            if (dataString == null) return new List<string>();

            List<string> errorMsg = new List<string>();
            char[] separator = new char[] { ' ', '\n', '\r', '\t' };
            string[] strArray = dataString.Split(separator, StringSplitOptions.RemoveEmptyEntries);
            this.MilitaryPopulationPacks.Clear();
            try
            {
                for (int i = 0; i < strArray.Length; i += 2)
                {
                    this.MilitaryPopulationPacks.Add(new PopulationPack(int.Parse(strArray[i]), int.Parse(strArray[i + 1])));
                }
            }
            catch
            {
                errorMsg.Add("人口包應為半型空格分隔的數字，糧草、日數相間");
            }
            return errorMsg;
        }

        /*
        public void LoadSpyPacksFromString(string dataString)
        {
            char[] separator = new char[] { ' ', '\n', '\r', '\t' };
            string[] strArray = dataString.Split(separator, StringSplitOptions.RemoveEmptyEntries);
            this.SpyPacks.Clear();
            for (int i = 0; i < strArray.Length; i += 2)
            {
                Person gameObject = Session.Current.Scenario.Persons.GetGameObject(int.Parse(strArray[i])) as Person;
                if (gameObject != null)
                {
                    this.SpyPacks.Add(new SpyPack(gameObject, int.Parse(strArray[i + 1])));
                }
            }
        }
        */

        public bool MergeAvail()
        {
            foreach (var military in Militaries)
            {
                if (military.Quantity == military.Kind.MaxScale || military.InjuryQuantity > 0) continue;

                foreach (var otherMilitary in Militaries)
                {
                    if (military != otherMilitary 
                        && military.Kind.Equals(otherMilitary.Kind)
                        && otherMilitary.Quantity < otherMilitary.Kind.MaxScale
                        && otherMilitary.InjuryQuantity == 0)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public void MonthEvent()
        {
            this.DevelopMonth();
            this.ApplyCityOfficeGrowthMonthly();
            this.CheckIsFrontLine();
        }

        public bool MoraleAvail()
        {
            return (_architectureKind.HasMorale && this.HasPerson());
        }

        public bool NewMilitaryAvail()
        {
            if (this.BelongedFaction != null)
            {
                if (!_architectureKind.HasPopulation)
                {
                    return false;
                }
                if (GetNewMilitaryKinds().Count > 0)
                {
                    return true;
                }
                if (this.BelongedFaction.MilitaryCount > this.BelongedFaction.CityTotalSize * Session.GlobalVariables.FactionMilitaryLimt + 1)
                {
                    return false;
                }
            }
            return false;
        }

        public bool NewSectionAvail()
        {
            return (this.BelongedFaction.ArchitectureCount > 1);
        }

        public int connectedToFactionArchitectureCount(Faction faction)
        {
            var num = 0;
            foreach (var architecture in GetAILinks())
            {
                if (architecture.BelongedFaction == faction)
                {
                    num++;
                }
            }
            return num;
        }

        public int connectedNotToFactionArchitectureCount(Faction faction)
        {
            var num = 0;
            foreach (var architecture in GetAILinks())
            {
                if (architecture.BelongedFaction != faction)
                {
                    num++;
                }
            }
            return num;
        }

        private int AttackableLandArmyScale
        {
            get
            {
                int scales = 0;
                int troopCount = 0;
                int personCount = GetPersonsExcludeNvGuan().Count;

                foreach (var military in Militaries)
                {
                    if (military.Kind.Type != MilitaryType.Navy)
                    {
                        scales += military.Scales;
                        troopCount++;

                        if (troopCount >= personCount) break;
                    }
                }

                return scales;
            }
        }

        private int AttackableWaterArmyScale
        {
            get
            {
                int scales = 0;
                int troopCount = 0;
                int personCount = GetPersonsExcludeNvGuan().Count;

                foreach (var military in this.Militaries)
                {
                    int rate = military.Kind.Type == MilitaryType.Navy ? 1 : 2;
                    scales += military.Scales / rate;
                    troopCount++;

                    if (troopCount >= personCount) break;
                }

                return scales;
            }
        }

        private long EstimatedIdleFightingForce()
        {
            var targetPersons = GetPersonsExcludeNvGuan();
            targetPersons.Sort((a, b) => b.FightingForce.CompareTo(a.FightingForce));

            var targetMilitaries = Militaries;
            targetMilitaries.Sort((a, b) => b.KindMerit.CompareTo(a.KindMerit));

            long result = 0;
            for (int i = 0; i < targetPersons.Count && i < targetMilitaries.Count; ++i)
            {
                result += targetPersons[i].FightingForce * targetMilitaries[i].KindMerit;
            }
            return result;
        }

        private bool HasFriendlyOffensiveLegionOnNeighbor()
        {
            if (BelongedFaction == null) return false;
            foreach (LinkNode node in this.AIAllLinkNodes.Values)
            {
                if (node.Level > 1) break;
                if (node.A == null || this.IsFriendly(node.A.BelongedFaction)) continue;
                Legion legion = BelongedFaction.GetLegion(node.A);
                if (legion != null && legion.Kind == LegionKind.Offensive && legion.Troops.Count > 0)
                {
                    return true;
                }
            }
            return false;
        }

        private bool IsStrongExpansionFaction()
        {
            return BelongedFaction != null
                && !BelongedFaction.IsAlien
                && !Session.Current.Scenario.IsPlayer(BelongedFaction)
                && BelongedFaction.ArchitectureCount >= 8;
        }

        private int GetTargetOffensiveReserve(int reserveBase, Architecture target)
        {
            if (target == null) return reserveBase;
            if (target.BelongedFaction == null)
            {
                // 占领空城仅需保留半数警戒兵力，避免因邻国存在而永远放弃扩张空地
                return reserveBase / 2;
            }
            int effectiveBase = reserveBase;
            if (BelongedFaction != null)
            {
                bool isMainOrJoint = target.BelongedFaction == BelongedFaction.MainEnemyFaction
                    || BelongedFaction.HasJointCampaignAgainst(target.BelongedFaction);
                bool overwhelmingPower = BelongedFaction.Power >= target.BelongedFaction.Power * 1.8;
                if (isMainOrJoint || overwhelmingPower)
                {
                    effectiveBase = (int)(reserveBase * 0.75);
                }
            }
            return Math.Max(0, effectiveBase - target.ArmyScale);
        }

        private int getArmyScaleRequiredForAttack(LinkNode wayToTarget)
        {
            var leader = BelongedFaction.Leader;
            var architecture = wayToTarget.A;
            var faction = architecture.BelongedFaction;

            // 若本势力已有进攻军团正在攻打此目标，折算友军已在途战力，支持多城协同反攻
            int existingLegionScale = 0;
            long existingLegionIdleForce = 0;
            Legion existingLegion = BelongedFaction?.GetLegion(architecture);
            if (existingLegion != null && existingLegion.Kind == LegionKind.Offensive)
            {
                foreach (Troop t in existingLegion.Troops)
                {
                    if (!t.Destroyed && t.Army != null)
                    {
                        existingLegionScale += t.Army.Scales;
                        long leaderFF = t.Leader != null ? t.Leader.FightingForce : 10000;
                        existingLegionIdleForce += leaderFF * Math.Max(1, t.Army.KindMerit);
                    }
                }
            }

            // 空城无守军反击，只需足以破城墙即可快速拓地
            if (faction == null)
            {
                int emptyReq = Math.Clamp(architecture.ArmyScale + architecture.Endurance / 40, 8, 22);
                if (existingLegionScale > 0)
                {
                    emptyReq = Math.Max(6, emptyReq - existingLegionScale / 2);
                }
                return emptyReq;
            }

            float totalScale = 0;
            int targetPersonCount = architecture.PersonCount;
            targetPersonCount = Math.Min(faction.PersonCount, (int)(targetPersonCount + architecture.Endurance / Session.Current.Scenario.Parameters.ArchitectureDamageRate * 25));
            int count = 0;
            foreach (var military in architecture.Militaries)
            {
                if (count > targetPersonCount) break;

                totalScale += military.Scales;
                count++;
            }

            double rawForceRatio = (double)architecture.EstimatedIdleFightingForce() / (EstimatedIdleFightingForce() + existingLegionIdleForce + 1);
            double clampedForceRatio = Math.Clamp(rawForceRatio, 0.55, 1.55);
            totalScale = (int)(totalScale * clampedForceRatio);

            if (Session.Current.Scenario.IsPlayer(faction))
            {
                totalScale = (int)(totalScale * Session.Parameters.AIOffensiveCampaignRequiredScaleFactor);
            }

            bool hasSiegeSupport = Militaries.Any(m => m != null && !m.IsTransport && m.Scales >= 6 && m.Kind.Type == MilitaryType.SiegeEquipment);
            int enduranceScale = Math.Min(45, architecture.Endurance / 30);
            if (hasSiegeSupport)
            {
                enduranceScale = (int)(enduranceScale * 0.8);
            }

            int personalityBias = (int)(Session.Parameters.AIOffendDefendTroopAdd + (leader.Calmness - leader.Braveness + (3 - (int)leader.Ambition) * 2) * Session.Parameters.AIOffendDefendTroopMultiply);
            int required = Math.Max(10, (int)(totalScale + enduranceScale + personalityBias));

            // 强劲大势力（志在统一）或主攻/共讨方向适当压低保守冗余，鼓励主动破局
            bool isMainOrJoint = faction == BelongedFaction.MainEnemyFaction || BelongedFaction.HasJointCampaignAgainst(faction);
            if (IsStrongExpansionFaction() && (BelongedFaction.Power >= faction.Power * 1.35 || isMainOrJoint))
            {
                required = Math.Max(10, (int)(required * 0.85f));
            }
            else if (isMainOrJoint)
            {
                required = Math.Max(10, (int)(required * 0.92f));
            }

            if (existingLegionScale > 0)
            {
                int floor = Math.Min(22, Math.Max(8, architecture.ArmyScale / 4));
                required = Math.Max(floor, required - (int)(existingLegionScale * 0.80f));
            }

            return required;
        }

        private int getArmyReserveForOffensive()
        {
            int totalThreat = 0;
            int maxThreat = 0;
            int playerMaxThreat = 0;
            int playerTotalThreat = 0;
            foreach (LinkNode i in this.AIAllLinkNodes.Values)
            {
                if (i.Level > 1) break;
                if (i.A.BelongedFaction != null && this.IsArchitectureHostileWithoutTruce(i.A))
                {
                    int threat = (i.Kind == LinkKind.Land ? i.A.AttackableLandArmyScale : i.A.AttackableWaterArmyScale);
                    if (threat > maxThreat)
                    {
                        maxThreat = threat;
                        if (Session.Current.Scenario.IsPlayer(i.A.BelongedFaction))
                        {
                            playerMaxThreat = threat;
                        }
                    }
                    totalThreat += threat;
                    if (Session.Current.Scenario.IsPlayer(i.A.BelongedFaction))
                    {
                        playerTotalThreat += threat;
                    }
                }
            }
            int reserve;
            if (Session.GlobalVariables.PinPointAtPlayer && this.BelongedSection.AIDetail.OrientationKind == SectionOrientationKind.Faction &&
                    Session.Current.Scenario.IsPlayer(this.BelongedSection.OrientationFaction))
            {
                maxThreat = playerMaxThreat;
                totalThreat = playerTotalThreat;
            }
            Person leader = this.BelongedFaction.Leader;
            double reserveRate = Math.Clamp(0.55 + (leader.Calmness - leader.Braveness) * 0.06, 0.25, 0.85);
            if (IsStrongExpansionFaction() && !this.HasHostileTroopsInView())
            {
                // 大势力拥有纵深和后方增援能力，前线不再把重兵死锁在守城预备上
                reserveRate *= 0.75;
            }
            if (leader.Braveness >= 5 || leader.Calmness <= 5)
            {
                reserve = (int)(maxThreat * reserveRate);
            }
            else
            {
                reserve = (int)(totalThreat / 2.0 * reserveRate);
            }

            return reserve;
        }

        public void RemoveRoutewayToArchitecture(Architecture architecture)
        {
            Routeway toRemove = Routeways.FirstOrDefault(x => x.DestinationArchitecture == architecture);

            if (toRemove == null) return;
            
            toRemove.RemoveAfterClose = true;
            toRemove.Close();
        }

        private bool ignoreReserve = false;
        private Dictionary<LinkNode, Routeway> linkNodeRouteway = new Dictionary<LinkNode, Routeway>();
        private void OffensiveCampaign()
        {
            DateTime beforeStart = DateTime.UtcNow;

            Person leader = this.BelongedFaction.Leader;
            int reserveBase = this.getArmyReserveForOffensive();
            var theaterCfg = FactionScaleHelper.TheaterAI;
            bool isAiFaction = this.BelongedFaction != null && !this.BelongedFaction.IsAlien && !Session.Current.Scenario.IsPlayer(this.BelongedFaction);
            bool isPriorityFront = isAiFaction && this.BelongedFaction.IsPriorityFrontline(this);
            bool isSecondaryFront = isAiFaction && this.BelongedFaction.IsSecondaryFrontline(this);
            bool blockMajorDiversion = isPriorityFront
                && this.ArmyScale < Math.Max(35, (int)(this.ActiveMaxEnemyScale * theaterCfg.BlockMajorFrontDiversionRatio));
            bool throttleSecondaryOffense = isSecondaryFront && this.BelongedFaction.IsMajorTheaterPressured();

            bool IsSideTargetDisallowed(Architecture targetArch)
            {
                if (targetArch == null) return false;
                var tf = targetArch.BelongedFaction;
                bool isMainOrPlayer = tf != null && (tf == this.BelongedFaction.MainEnemyFaction || Session.Current.Scenario.IsPlayer(tf));
                if (blockMajorDiversion && !isMainOrPlayer)
                {
                    return true;
                }
                if (throttleSecondaryOffense && !isMainOrPlayer)
                {
                    // 主战区吃紧时，次要战区仅允许在绝对盈余时顺手占空城，禁止向次要敌国大规模派兵消耗顶级名将与兵力
                    if (tf != null) return true;
                    if (this.ArmyScale < 45) return true;
                }
                return false;
            }

            if (this.PlanArchitecture != null && IsSideTargetDisallowed(this.PlanArchitecture))
            {
                this.RemoveRoutewayToArchitecture(this.PlanArchitecture);
                this.PlanArchitecture = null;
            }

            if (this.actuallyUnreachableArch.Contains(this.PlanArchitecture))
            {
                this.RemoveRoutewayToArchitecture(this.PlanArchitecture);
                this.PlanArchitecture = null;
            }

            if (this.BelongedSection != null && !this.BelongedSection.AIDetail.AllowOffensiveCampaign)
            {
                this.RemoveRoutewayToArchitecture(this.PlanArchitecture);
                this.PlanArchitecture = null;
            }
            else if (!this.HasPerson())
            {
                this.RemoveRoutewayToArchitecture(this.PlanArchitecture);
                this.PlanArchitecture = null;
            }
            else if (this.PlanArchitecture != null && this.IsFriendly(this.PlanArchitecture.BelongedFaction))
            {
                this.RemoveRoutewayToArchitecture(this.PlanArchitecture);
                this.PlanArchitecture = null;
            }
            else if ((this.PlanArchitecture != null)
                || (((this.IsGood()
                        || (this.noFactionFrontline && this.ArmyScale >= 25)
                        || (this.IsActiveFrontLine && (this.ArmyScale >= 55 || this.HasFriendlyOffensiveLegionOnNeighbor()))
                        || (this.IsStrongExpansionFaction() && (this.FrontLine || this.noFactionFrontline) && this.ArmyScale >= 50)
                        || GameObject.GetChance((int)((GameObject.Square((int)leader.Ambition) + 1.5) * Session.Parameters.AIAttackChanceIfUnfull)))
                    && (this.Domination >= this.DominationCeiling * ((this.IsActiveFrontLine || this.noFactionFrontline || this.IsStrongExpansionFaction()) && this.ArmyScale >= 25 ? 0.45 : 0.6) || this.Population <= _architectureKind.PopulationBoundary / 2))))
            {
                Architecture target = this.PlanArchitecture;
                LinkNode wayToTarget = null;
                if (target == null)
                {
                    ignoreReserve = false;
                    //choose target
                    int maxWeight = int.MinValue;
                    LinkNode maxNode = null;
                    bool bestIgnoreReserve = false;
                    int maxLevel = 1;
                    foreach (LinkNode i in this.AIAllLinkNodes.Values)
                    {
                        if (i.Level > maxLevel && maxNode != null)
                        {
                            break;
                        }
                        else if (i.Level > maxLevel)
                        {
                            maxLevel++;
                        }

                        if (this.actuallyUnreachableArch.Contains(i.A))
                        {
                            continue;
                        }
                        if (this.IsFriendly(i.A.BelongedFaction) || i.Kind == LinkKind.None)
                        {
                            continue;
                        }
                        if (IsSideTargetDisallowed(i.A))
                        {
                            continue;
                        }
                        if (GameObject.GetChance(Session.Parameters.AIObeyStrategyTendencyChance) && this.BelongedFaction.Leader.StrategyTendency == PersonStrategyTendency.统一地区 && i.A.LocationState.LinkedRegion != this.LocationState.LinkedRegion)
                        {
                            continue;
                        }
                        if (GameObject.GetChance(Session.Parameters.AIObeyStrategyTendencyChance) && this.BelongedFaction.Leader.StrategyTendency == PersonStrategyTendency.统一州 && i.A.LocationState != this.LocationState)
                        {
                            continue;
                        }
                        if (GameObject.GetChance(Session.Parameters.AIObeyStrategyTendencyChance) && this.BelongedFaction.Leader.StrategyTendency == PersonStrategyTendency.维持现状)
                        {
                            continue;
                        }
                        if (this.actuallyUnreachableArch.Contains(i.A))
                        {
                            continue;
                        }
                        if (i.A.BelongedFaction != null && i.A.BelongedFaction.ArchitectureCount > 1 && i.A.connectedNotToFactionArchitectureCount(this.BelongedFaction) > 0)
                        {
                            if (this.BelongedSection.AIDetail.OrientationKind == SectionOrientationKind.Section)
                            {
                                continue;
                            }
                            if (this.BelongedSection.AIDetail.OrientationKind == SectionOrientationKind.Faction)
                            {
                                if (this.BelongedSection.OrientationFaction != i.A.BelongedFaction)
                                {
                                    continue;
                                }
                            }
                            if (this.BelongedSection.AIDetail.OrientationKind == SectionOrientationKind.State)
                            {
                                if (this.BelongedSection.OrientationState != i.A.LocationState)
                                {
                                    continue;
                                }
                            }
                            if (this.BelongedSection.AIDetail.OrientationKind == SectionOrientationKind.Architecture)
                            {
                                if (this.BelongedSection.OrientationArchitecture != i.A)
                                {
                                    continue;
                                }
                            }
                            if (this.BelongedSection.AIDetail.OrientationKind == SectionOrientationKind.None)
                            {
                                bool bypassMercyCheck = this.BelongedFaction != null && i.A.BelongedFaction != null
                                    && (i.A.BelongedFaction == this.BelongedFaction.MainEnemyFaction
                                        || this.BelongedFaction.HasJointCampaignAgainst(i.A.BelongedFaction)
                                        || (this.BelongedFaction.ArchitectureCount >= 10 && this.BelongedFaction.Power >= i.A.BelongedFaction.Power * 1.4));
                                if (i.A.BelongedFaction != null && !bypassMercyCheck)
                                {
                                    // Uncruelty 越高越仁慈（范围约 2~10）：越仁慈则越低的正向好感就会抑制先手开战，高野心枭雄仅对高好感止步
                                    int mercyRelationThreshold = Math.Max(30, (11 - leader.Uncruelty) * Session.Parameters.AIOffendMaxDiplomaticRelationMultiply);
                                    int skipRoll = Math.Max(10, leader.Uncruelty * leader.Uncruelty * 6);
                                    if (Session.Current.Scenario.GetDiplomaticRelation(this.BelongedFaction.ID, i.A.BelongedFaction.ID) >= mercyRelationThreshold
                                        && GameObject.Random(skipRoll) > 0)
                                    {
                                        continue;
                                    }
                                }
                            }
                        }

                        int reserve = this.GetTargetOffensiveReserve(reserveBase, i.A);
                        int armyScaleRequiredForAttack = (int) (this.getArmyScaleRequiredForAttack(i));
                        int armyScaleHere = (i.Kind == LinkKind.Land ? this.LandArmyScale : (this.WaterArmyScale + this.LandArmyScale / 2));
                        bool candidateIgnoreReserve = false;
                        Legion existingTargetLegion = this.BelongedFaction?.GetLegion(i.A);
                        bool hasActiveOffensiveLegion = existingTargetLegion != null && existingTargetLegion.Kind == LegionKind.Offensive && existingTargetLegion.Troops.Count > 0;
                        if (hasActiveOffensiveLegion && armyScaleHere >= armyScaleRequiredForAttack + reserve / 2)
                        {
                            candidateIgnoreReserve = true;
                        }
                        if (i.A.BelongedFaction == null && armyScaleHere >= Math.Max(armyScaleRequiredForAttack, 22))
                        {
                            // 抢占空城允许在留守门槛外优先评估，具体派兵量由 BuildOffensiveTroop 控制以兼顾防守
                            candidateIgnoreReserve = true;
                        }
                        if ((this.ArmyScale > this.MaxSupportableTroopScale) && GameObject.Random(12 * Math.Max(1, 5 - this.BelongedFaction.Leader.Ambition)) == 0)
                        {
                            candidateIgnoreReserve = true;
                        }
                        if ((armyScaleHere < armyScaleRequiredForAttack + reserve) && !candidateIgnoreReserve)
                        {
                            if ((GameObject.Random((5 - (int)leader.Ambition) * Session.Parameters.AIOffendIgnoreReserveProbAmbitionMultiply - Session.Parameters.AIOffendIgnoreReserveProbAmbitionAdd) == 0 &&
                                (GameObject.Random((leader.Calmness - leader.Braveness) * Session.Parameters.AIOffendIgnoreReserveProbBCDiffMultiply + Session.Parameters.AIOffendIgnoreReserveProbBCDiffAdd)) == 0) &&
                                (GameObject.GetChance((int)(((double)armyScaleHere / Math.Max(1, i.A.ArmyScale) - Session.Parameters.AIOffendIgnoreReserveChanceTroopRatioAdd) * Session.Parameters.AIOffendIgnoreReserveChanceTroopRatioMultiply))))
                            {
                                if (armyScaleHere >= armyScaleRequiredForAttack)
                                {
                                    candidateIgnoreReserve = true;
                                }
                                else
                                {
                                    continue;
                                }
                            }
                            else if ((Session.GlobalVariables.PopulationRecruitmentLimit && (this.ArmyQuantity > this.Population)) || this.Population <= 0 ||
                                !_architectureKind.HasPopulation || !_architectureKind.HasMorale)
                            {
                                if (armyScaleHere >= armyScaleRequiredForAttack)
                                {
                                    candidateIgnoreReserve = true;
                                }
                                else
                                {
                                    continue;
                                }
                            }
                            else
                            {
                                continue;
                            }
                        }

                        Routeway rw;
                        if (!linkNodeRouteway.TryGetValue(i, out rw))
                        {
                            rw = this.GetRouteway(i, true);
                            linkNodeRouteway.Add(i, rw);
                        }

                        if (rw == null)
                        {
                            continue;
                        }

                        Architecture bypass = rw.ByPassHostileArchitecture;
                        LinkNode candidate = i;
                        if (bypass != null)
                        {
                            foreach (LinkNode j in this.AIAllLinkNodes.Values)
                            {
                                if (j.Level > maxLevel)
                                {
                                    break;
                                }
                                if (j.A == bypass)
                                {
                                    candidate = j;
                                }
                            }
                        }
                        if (!IsSelfFoodEnoughForOffensive(i, rw) && !this.IsFoodTwiceAbundant)
                        {
                            continue;
                        }

                        if (candidate == null) continue;

                        int weight = 1000 + (candidate.Kind == LinkKind.Land ? this.LandArmyScale : this.WaterArmyScale) - candidate.A.ArmyScale;
                        weight += weight / 10 * (candidate.A.connectedToFactionArchitectureCount(this.BelongedFaction) - candidate.A.connectedNotToFactionArchitectureCount(this.BelongedFaction));
                        if (candidate.A.BelongedFaction != null && this.BelongedFaction != null)
                        {
                            if (this.BelongedFaction.HasJointCampaignAgainst(candidate.A.BelongedFaction))
                            {
                                weight += 3000;
                            }
                            if (candidate.A.BelongedFaction == this.BelongedFaction.MainEnemyFaction)
                            {
                                weight += 1800;
                            }
                            // 顺手拔除仅剩 1~2 城或兵力极薄弱的接壤敌城，避免长期残留孤岛
                            if (candidate.A.BelongedFaction.ArchitectureCount <= 2 && candidate.A.ArmyScale <= Math.Max(30, armyScaleHere / 2))
                            {
                                weight += 900;
                            }
                        }
                        else if (candidate.A.BelongedFaction == null)
                        {
                            // 优先抢占接壤空城，加速前期开荒与补全疆域
                            weight += 1400;
                        }
                        if (candidate.A.LocationState != null && candidate.A.LocationState.LinkedRegion != null && candidate.A.IsRegionCore)
                        {
                            weight += 1200;
                        }
                        if (this.BelongedFaction != null)
                        {
                            Legion candLegion = this.BelongedFaction.GetLegion(candidate.A);
                            if (candLegion != null && candLegion.Kind == LegionKind.Offensive && candLegion.Troops.Count > 0)
                            {
                                weight += 2500;
                            }
                            else if (this.BelongedFaction.Architectures.Any(other => other != this && other.PlanArchitecture == candidate.A))
                            {
                                weight += 1200;
                            }
                        }
                        if (candidate.A.RecentlyAttacked > 0 || (candidate.A.EnduranceCeiling > 0 && candidate.A.Endurance < candidate.A.EnduranceCeiling * 0.6))
                        {
                            weight += 800;
                        }
                        if (i.A.IsImportant)
                        {
                            weight = weight * 3 / 2;
                        }
                        if (i.A.PopulationCeiling > 0 && this.PopulationCeiling > 0)
                        {
                            weight = (int)(weight * ((double)(candidate.A.Population - this.Population) / this.PopulationCeiling / 2 + 0.5));
                        }
                        else
                        {
                            if (i.A.PopulationCeiling <= 0)
                            {
                                weight /= 3;
                            }
                        }
                        if (weight > maxWeight)
                        {
                            maxWeight = weight;
                            maxNode = candidate;
                            bestIgnoreReserve = candidateIgnoreReserve;
                        }
                    }
                    wayToTarget = maxNode;
                    ignoreReserve = bestIgnoreReserve;
                }
                else
                {
                    //get way to target
                    this.AIAllLinkNodes.TryGetValue(this.PlanArchitecture.ID, out wayToTarget);
                }
                if (wayToTarget != null)
                {
                    int reserve = this.GetTargetOffensiveReserve(reserveBase, wayToTarget.A);
                    int armyScaleRequiredForAttack = (int)(this.getArmyScaleRequiredForAttack(wayToTarget));
                    int armyScaleHere = (wayToTarget.Kind == LinkKind.Land ? this.LandArmyScale : (this.WaterArmyScale + this.LandArmyScale / 2));

                    if (armyScaleHere < armyScaleRequiredForAttack)
                    {
                        this.PlanArchitecture = null;
                        return;
                    }

                    if (this.BelongedFaction.IsArchitectureKnown(wayToTarget.A))
                    {
                            Routeway routeway = this.GetRouteway(wayToTarget, true);

                            if (routeway == null)
                            {
                                this.PlanArchitecture = null;
                            }
                            else
                            {
                                Architecture bypass = routeway.ByPassHostileArchitecture;
                                if (bypass != null)
                                {
                                    this.PlanArchitecture = bypass;
                                }
                                else if (Session.GlobalVariables.LiangdaoXitong && (routeway.LastPoint.BuildFundCost * (4 + ((wayToTarget.A.AreaCount >= 4) ? 2 : 0))) > this.Fund)
                                {
                                    routeway.Building = false;
                                    this.PlanArchitecture = wayToTarget.A;
                                }
                                else
                                {
                                    double foodRateBySeason = Session.Current.Scenario.Date.GetFoodRateBySeason(Session.Current.Scenario.Date.GetSeason(routeway.Length));
                                    if (!(((this.Food * foodRateBySeason) >= (this.FoodCeiling / 3)) || this.IsSelfFoodEnoughForOffensive(wayToTarget, routeway)))
                                    {
                                        routeway.Building = false;
                                        this.PlanArchitecture = wayToTarget.A;
                                    }
                                    else if (Session.GlobalVariables.LiangdaoXitong && (routeway.LastPoint.ConsumptionRate >= 0.1f) && (((int)(routeway.Length * (routeway.LastPoint.ConsumptionRate + 0.2f))) > routeway.LastActivePointIndex))
                                    {
                                        routeway.Building = true;
                                        this.PlanArchitecture = wayToTarget.A;
                                    }
                                    else
                                    {
                                        if (!routeway.IsActive)
                                        {
                                            routeway.Building = true;
                                        }

                                        bool playerKnown = false;
                                        foreach (Faction f in Session.Current.Scenario.PlayerFactions)
                                        {
                                            if (f.IsArchitectureKnown(this) || f.IsArchitectureKnown(wayToTarget.A))
                                            {
                                                playerKnown = true;
                                            }
                                        }

                                        if (Session.GlobalVariables.AIQuickBattle && !playerKnown)
                                        {
                                            if (!this.AIBattlingArchitectures.Contains(wayToTarget.A))
                                            {
                                                this.AIBattlingArchitectures.Add(wayToTarget.A);
                                            }
                                            this.PlanArchitecture = null;
                                        }
                                        else
                                        {

                                            int effectiveReserve = (ignoreReserve && wayToTarget.A.BelongedFaction != null) ? 0 : reserve;
                                            bool hasCreatedTroop = this.BuildOffensiveTroop(wayToTarget.A, wayToTarget.Kind, true, effectiveReserve);
                                            if (armyScaleHere <= effectiveReserve || !hasCreatedTroop)
                                            {
                                                this.PlanArchitecture = null;
                                            }
                                        }
                                    }
                                }
                            }
                    }
                    else if (GettingInformationArchitectures().Contains(wayToTarget.A))
                    {
                        this.PlanArchitecture = wayToTarget.A;
                    }
                    else if (this.InformationAvail())
                    {
                        Routeway routeway = this.GetRouteway(wayToTarget, true);
                        bool routewayFundOk = routeway != null
                            && (!Session.GlobalVariables.LiangdaoXitong
                                || (routeway.LastPoint.BuildFundCost * (4 + ((wayToTarget.A.AreaCount >= 4) ? 2 : 0))) <= this.Fund);
                        if (routeway == null)
                        {
                            this.PlanArchitecture = null;
                        }
                        else if (routewayFundOk)
                        {
                            double foodRateBySeason = Session.Current.Scenario.Date.GetFoodRateBySeason(Session.Current.Scenario.Date.GetSeason(routeway.Length));
                            if (((this.Food * foodRateBySeason) >= (this.FoodCeiling / 3)) || this.IsSelfFoodEnoughForOffensive(wayToTarget, routeway))
                            {
                                Person firstHalfPerson = GetFirstHalfPerson(x => x.InformationAbility);
                                if (firstHalfPerson != null && firstHalfPerson.LocationArchitecture != null)
                                {
                                    var informationKind = GetFirstHalfInformationKind(forOffensiveRecon: true);
                                    firstHalfPerson.InformationKindID = informationKind?.ID ?? -1;

                                    if (informationKind != null)
                                    {
                                        this.PlanArchitecture = wayToTarget.A;
                                        firstHalfPerson.GoForInformation(Session.Current.Scenario.GetClosestPoint(wayToTarget.A.ArchitectureArea, this.Position));
                                    }
                                    else
                                    {
                                        this.PlanArchitecture = null;
                                    }
                                }
                                else
                                {
                                    this.PlanArchitecture = null;
                                }
                            }
                        }
                    }
                    else
                    {
                        this.PlanArchitecture = null;
                    }

                }
            }
        }

        public bool PersonConveneAvail()
        {
            if (BelongedFaction == null) return false;
            
            int num = 0;
            foreach (var architecture in BelongedFaction.Architectures)
            {
                if (architecture != this)
                {
                    num += architecture.GetPersonsExcludeNvGuan().Count;
                }
            }
            return (num > 0);
        }

        public bool PersonStudySkillAvail()
        {
            foreach (Person person in Persons)
            {
                if (person.HasLearnableSkill)
                {
                    return true;
                }
            }
            return false;
        }

        public bool PersonStudyStuntAvail()
        {
            foreach (Person person in Persons)
            {
                if (person.HasLearnableStunt)
                {
                    return true;
                }
            }
            return false;
        }

        public bool PersonStudyTitleAvail()
        {
            foreach (Person person in Persons)
            {
                if (person.HasLearnableTitle)
                {
                    return true;
                }
            }
            return false;
        }

        public bool PersonTransferAvail()
        {
            return ((this.BelongedFaction != null) && ((this.MovablePersons.Count > 0) && (this.BelongedFaction.ArchitectureCount > 1)));
        }

        public bool TransportAvailable()
        {
            return this.BelongedFaction != null && (this.Fund > 0 || this.Food > 0) && this.BelongedFaction.ArchitectureCount > 1;
        }

        public void PlayerAISearch() => AIAutoSearch();

        public void PlayerAIWork() => AIWork(true);

        public void PlayerAIRecruit() => AutoRecruit(forPlayer: true);

        public void PlayerAIHire()
        {
            if (ConvincePersonAvail())
            {
                if (GetNoFactionPersons().Count > 0)
                {
                    ConvinceNoFactionAI();
                }

                if (Captives.Count > 0)
                {
                    ConvinceCaptivesAI(this);
                }
            }
        }

        public void PlayerAutoAI()
        {
            if (this.AutoWorking)
            {
                this.PlayerAIWork();
            }
            if (this.AutoRecruiting)
            {
                this.PlayerAIRecruit();
            }
            if (this.AutoHiring)
            {
                this.PlayerAIHire();
            }
            if (this.AutoSearching)
            {
                this.PlayerAISearch();
            }
           /* if (this.AutoZhaoXian)
            {
                this.PlayAIZhaoXian();
            }*/
        }

        public void callReturnedOfficerToWork()
        {
            bool sectionAutoRun = this.BelongedSection?.AIDetail?.AutoRun == true;
            if (this.AutoWorking || sectionAutoRun)
            {
                if (sectionAutoRun)
                {
                    this.AIWork(false);
                }
                else
                {
                    this.PlayerAIWork();
                    if (this.AutoRecruiting)
                    {
                        this.PlayerAIRecruit();
                    }
                }
            }
            if (this.AutoSearching)
            {
                this.PlayerAISearch();
            }

        }

        private void PopulationEscapeEvent()
        {
            if ((((!this.DayAvoidPopulationEscape && _architectureKind.HasPopulation) && ((this.Domination < this.DominationCeiling) && (this.RecentlyAttacked > 0))) && ((this.Population > (0x3e8 * this.AreaCount)) && (this.Morale < this.MoraleCeiling))) && (GameObject.Random(((int)Math.Pow((double)(this.Domination + this.Morale), 2.0)) + 0x3e8) < GameObject.Random(0x3e8)))
            {
                int num = 0;
                int maxValue = this.Population / 100;

                var architectures = StaticMethods.GetRandomList(GetAILinks());
            
                foreach (var architecture in architectures)
                {
                    if (architecture.Kind.HasPopulation)
                    {
                        //architecture.AddPopulationPack((int)(Session.Current.Scenario.GetDistance(this.ArchitectureArea, architecture.ArchitectureArea) / 2.0), 1 + GameObject.Random(maxValue));
                        architecture.AddPopulationPack((int)(Session.Current.Scenario.GetDistance(this.ArchitectureArea, architecture.ArchitectureArea) / 2.0) * Session.Parameters.DayInTurn, 1 + GameObject.Random(maxValue));
                        num++;
                    }
                    if (num >= 100)
                    {
                        break;
                    }
                }
                if (num > 0)
                {
                    int decrement = maxValue * num;
                    int militaryPopDecrement = (int) (decrement * ((float)MilitaryPopulation / Population));
                    this.DecreasePopulation(decrement);
                    this.DecreaseMilitaryPopulation(militaryPopDecrement);
                    ExtensionInterface.call("PopulationEscape", new Object[] { Session.Current.Scenario, this, decrement });
                    
                    eventManager.Publish(new PopulationEscapeEvent(this, decrement));
                }
            }
        }

        public string PopulationInInformationLevel(InformationLevel level)
        {
            switch (level)
            {
                case InformationLevel.Unknown:
                    return "----";

                case InformationLevel.None:
                    return "----";

                case InformationLevel.Low:
                    return StaticMethods.GetNumberStringByGranularity(this.Population, 0x186a0);

                case InformationLevel.Medium:
                    return StaticMethods.GetNumberStringByGranularity(this.Population, 0xc350);

                case InformationLevel.High:
                    return StaticMethods.GetNumberStringByGranularity(this.Population, 0x2710);

                case InformationLevel.Full:
                    return this.Population.ToString();
            }
            return "----";
        }

        public string MilitaryPopulationInInformationLevel(InformationLevel level)
        {
            switch (level)
            {
                case InformationLevel.Unknown:
                    return "----";

                case InformationLevel.None:
                    return "----";

                case InformationLevel.Low:
                    return StaticMethods.GetNumberStringByGranularity(this.MilitaryPopulation, 0x186a0);

                case InformationLevel.Medium:
                    return StaticMethods.GetNumberStringByGranularity(this.MilitaryPopulation, 0xc350);

                case InformationLevel.High:
                    return StaticMethods.GetNumberStringByGranularity(this.MilitaryPopulation, 0x2710);

                case InformationLevel.Full:
                    return this.MilitaryPopulation.ToString();
            }
            return "----";
        }


        public void PopulationPacksDayEvent()
        {
            var dayInTurn = Session.Parameters.DayInTurn;

            for (var i = PopulationPacks.Count - 1; i >= 0; i--)
            {
                var populationPack = PopulationPacks[i];

                // 资金和粮草不是扣除dayInTurn
                populationPack.Days -= dayInTurn;
                if (PopulationPacks[i].Days <= 0)
                {
                    ReceivePopulation(this.PopulationPacks[i].Population);
                    PopulationPacks.RemoveAt(i);
                }
            }

            for (int i = MilitaryPopulationPacks.Count - 1; i >= 0; i--)
            {
                PopulationPack local1 = this.MilitaryPopulationPacks[i];
                //local1.Days--;
                local1.Days -= Session.Parameters.DayInTurn;
                if (this.MilitaryPopulationPacks[i].Days <= 0)
                {
                    this.ReceivePopulation(this.MilitaryPopulationPacks[i].Population);
                    this.ReceiveMilitaryPopulation(this.MilitaryPopulationPacks[i].Population);
                    this.MilitaryPopulationPacks.RemoveAt(i);
                }
            }
        }

        /*
        public void PostCreateTroop(Troop troop, bool hand)
        {
            if ((this.BelongedFaction != null) && this.HasSpy)
            {
                this.AddMessageToTodayNewTroopSpyMessage(troop, hand);
            }
        }
        */

        private void PrepareAI()
        {
            TotalHostileForce = 0;
            TotalFriendlyForce = 0;

            foreach (var troop in GetHostileTroopsInView())
            {
                TotalHostileForce += troop.FightingForce;
            }

            var friendlyTroops = new HashSet<Troop>();
            if (DefensiveLegion != null)
            {
                foreach (var troop in DefensiveLegion.Troops)
                {
                    friendlyTroops.Add(troop);
                }
            }
            foreach (var point in ViewArea.Area)
            {
                var troop = Session.Current.Scenario.GetTroopByPosition(point);
                if (troop != null && troop.IsFriendly(BelongedFaction))
                {
                    friendlyTroops.Add(troop);
                }
            }
            foreach (var troop in friendlyTroops)
            {
                TotalFriendlyForce += troop.FightingForce;
            }

            TotalStoredForce = 0;

            var persons = GetPersonsExcludeNvGuan();
            HasStoredForceCommander = persons.Count > 0;
            if (persons.Count > 0) 
            {
                int num = 0;
                int fightingMerit = 0;
                persons.Sort((a, b) => b.FightingForce.CompareTo(a.FightingForce));

                foreach (var person in persons)
                {
                    num++;
                    fightingMerit += person.FightingForce;
                    if (num > 5 || num > MilitaryCount) break;
                }

                int avgFightingMerit = fightingMerit / num;
                foreach (var military in Militaries)
                {
                    if (military.IsTransport) continue;

                    // 编队攻防只随规模缓慢增长，几乎不看兵数；按兵数加权，2500 人为 1 倍，每多 5000 人多 1 倍
                    double quantityFactor = 0.5 + military.Quantity / 5000.0;
                    TotalStoredForce += (int)(((military.Offence + military.Defence) * military.Morale / 100.0 + military.Combativity / 4) * fightingMerit / 100 * quantityFactor);
                }
            }
        }

        public void PurifyFacilityInfluences()
        {
            foreach (var facility in Facilities)
            {
                if (facility.MaintenanceCost > 0)
                {
                    facility.Enabled = false;
                    facility.HasExplicitEnabledState = true;
                    Influence.PurifyInfluenceList(facility.Influences, this, Applier.Facility, facility.ID);
                }
            }
            SyncFacilityEnabledFlag();
        }

        private void QuickSortArchitecturesDistance(List<Architecture> architectures, int begin, int end)
        {
            if (begin >= end) return;

            int num = QuickSortPartitionArchitecturesDistance(architectures, begin, end);
            if (begin < num - 1)
            {
                QuickSortArchitecturesDistance(architectures, begin, num - 1);
            }

            if (num + 1 < end)
            {
                QuickSortArchitecturesDistance(architectures, num + 1, end);
            }
        }

        private int QuickSortPartitionArchitecturesDistance(List<Architecture> architectures, int begin, int end)
        {
            var architecture = architectures[begin];
            int simpleDistance = Session.Current.Scenario.GetSimpleDistance(architecture.Position, this.Position);
            int num2 = begin;

            while (begin < end)
            {
                int num3 = Session.Current.Scenario.GetSimpleDistance(architectures[end].Position, this.Position);
                while ((begin < end) && (num3 >= simpleDistance))
                {
                    end--;
                    num3 = Session.Current.Scenario.GetSimpleDistance(architectures[end].Position, this.Position);
                }
                if (begin >= end)
                {
                    return begin;
                }
                QuickSortSwapArchitectureDistance(architectures, begin, end);
                begin++;
                for (num3 = Session.Current.Scenario.GetSimpleDistance(architectures[begin].Position, this.Position); (begin < end) && (num3 <= simpleDistance); num3 = Session.Current.Scenario.GetSimpleDistance(architectures[begin].Position, Position))
                {
                    begin++;
                }
                if (begin >= end)
                {
                    return begin;
                }
                QuickSortSwapArchitectureDistance(architectures, begin, end);
                end--;
            }
            return begin;
        }

        private void QuickSortSwapArchitectureDistance(List<Architecture> List, int i, int j)
        {
            var swap = List[i];
            List[i] = List[j];
            List[j] = swap;
        }

        public ArchitectureDamage ReceiveAttackDamage(ArchitectureDamage receivedDamage)
        {
            if (receivedDamage.Damage > 0)
            {
                int maxValue = 2 + (receivedDamage.Damage / 5);
                this.DecreaseAgriculture(GameObject.Random(maxValue));
                this.DecreaseCommerce(GameObject.Random(maxValue));
                this.DecreaseTechnology(GameObject.Random(maxValue));
                this.DecreaseMorale(GameObject.Random(maxValue));
                ExtensionInterface.call("ArchitectureReceiveDamage", new Object[] { Session.Current.Scenario, this, receivedDamage });
            }
            return receivedDamage;
        }

        private void ReceivePopulation(int quantity)
        {
            int population = this.Population;
            quantity = this.IncreasePopulation(quantity);
            if (quantity > 0)
            {
                if (this.BelongedFaction != null)
                {
                    float decrease = this.Domination - ((float) this.Domination * population) / this.Population;
                    if (decrease > 1)
                    {
                        this.Domination -= (int) decrease;
                        decrease -= (int)decrease;
                    }
                    if (GameObject.GetChance((int) (decrease * 100)))
                    {
                        this.Domination--;
                    }

                    decrease = this.Morale - ((float)this.Morale * population) / this.Population;
                    if (decrease > 1)
                    {
                        this.Morale -= (int)decrease;
                        decrease -= (int)decrease;
                    }
                    if (GameObject.GetChance((int)(decrease * 100)))
                    {
                        this.Morale--;
                    }
                }
                
                eventManager.Publish(new PopulationEnterEvent(this, quantity));
                ExtensionInterface.call("ReceivePopulation", new Object[] { Session.Current.Scenario, this, quantity });
            }
        }

        private void ReceiveMilitaryPopulation(int quantity)
        {
            this.ReceivePopulation(quantity);
            this.IncreaseMilitaryPopulation(quantity);
        }

        public bool RecruitmentAvail()
        {
            if (this.HasPerson())
            {
                if (this.youzainan)
                {
                    return false;
                }
                if (!_architectureKind.HasPopulation || !_architectureKind.HasMorale)
                {
                    return false;
                }
                if (Session.GlobalVariables.PopulationRecruitmentLimit && (this.ArmyQuantity > this.Population))
                {
                    return false;
                }
                if (this.BelongedFaction != null && this.BelongedFaction.Army > (long)(this.BelongedFaction.Population * Session.Current.Scenario.Parameters.MilitaryPopulationCap)) //势力兵力超过上限时，不能补充,原有参数替换成在主菜单设置可调的参数
                {
                    return false;
                }
                if (this.Population <= 0 || this.MilitaryPopulation <= 0)
                {
                    return false;
                }
                if (this.Domination < Session.Parameters.RecruitmentDomination)
                {
                    return false;
                }
                if (this.Morale < Session.Parameters.RecruitmentMorale)
                {
                    return false;
                }

                foreach (var military in Militaries)
                {
                    if (military.Quantity < military.Kind.MaxScale && military.InjuryQuantity == 0)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private bool CanRecruitLowerMilitary_r(MilitaryKind mk)
        {
            if (mk == null || this.BelongedFaction == null)
            {
                return false;
            }

            var factionKinds = this.BelongedFaction.AvailableMilitaryKinds;
            if (factionKinds.ContainsKey(mk.ID) || privateMilitaryKinds.ContainsKey(mk.ID))
            {
                return true;
            }

            bool hasRegularCavalry = HasHorseAccessForRegularCavalry();
            if (mk.ID == 2 && hasRegularCavalry)
            {
                return true;
            }

            // 沿兵种升级链（LevelUpKindID）检查：由本势力/本城可编兵种升级而来的高阶常规兵种视为本系兵种，不收 10 倍外编惩罚费
            var allKinds = Session.Current?.Scenario?.GameCommonData?.AllMilitaryKinds;
            if (allKinds == null)
            {
                return false;
            }

            var visited = new HashSet<int>();
            var queue = new Queue<MilitaryKind>();

            void EnqueueSeed(MilitaryKind seed)
            {
                if (seed != null && visited.Add(seed.ID))
                {
                    queue.Enqueue(seed);
                }
            }

            foreach (var kind in factionKinds.Values)
            {
                EnqueueSeed(kind);
            }
            foreach (var kind in privateMilitaryKinds.Values)
            {
                EnqueueSeed(kind);
            }
            if (hasRegularCavalry && allKinds.TryGetValue(2, out var regularCavalry))
            {
                EnqueueSeed(regularCavalry);
            }

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                if (current.LevelUpKindID == null) continue;
                foreach (int nextId in current.LevelUpKindID)
                {
                    if (nextId == mk.ID)
                    {
                        return true;
                    }
                    if (visited.Add(nextId) && allKinds.TryGetValue(nextId, out var nextKind))
                    {
                        queue.Enqueue(nextKind);
                    }
                }
            }
            return false;
        }

        public bool CanRecruitMilitary(MilitaryKind mk)
        {
            return CanRecruitLowerMilitary_r(mk);
        }

        private void RecruitmentMilitary(Military military)
        {
            // 兵役不足一个最小编制时暂停补充（不扣资金、统治、民心），保留补充任务，等兵役积累后继续
            if (military.RecruitmentPerson != null && military.Quantity < military.Kind.MaxScale && this.MilitaryPopulation < military.Kind.MinScale)
            {
                return;
            }

            int recruitFundCost = GetMilitaryRecruitmentFundCost(military);
            if ((((this.MilitaryPopulation != 0) && (this.Population != 0) && (!Session.GlobalVariables.PopulationRecruitmentLimit
                || (this.ArmyQuantity <= this.Population))) && (this.Fund >= recruitFundCost)
                && (this.Domination >= Session.Parameters.RecruitmentDomination) && ((this.Morale >= Session.Parameters.RecruitmentMorale)
                && ((military.RecruitmentPerson != null) && (military.RecruitmentPerson.BelongedFaction != null)
                && military.Quantity < military.Kind.MaxScale) && military.BelongedFaction != null)))
            {

                int randomValue = StaticMethods.GetRandomValue((int)((military.RecruitmentPerson.RecruitmentAbility * military.Kind.MinScale) * Session.Parameters.RecruitmentRate), 0x7d0);
                randomValue = (int)((float)randomValue * Math.Min(1.0f, ((float)this.Population * Session.Current.Scenario.Parameters.RecruitPopualationDecreaseRate / Math.Max(1, this.ArmyQuantity))));
                int populationDecrement;

                if ((randomValue + military.Quantity) > military.Kind.MaxScale)
                {
                    randomValue = military.Kind.MaxScale - military.Quantity;
                }
                if (military.Kind.PointsPerSoldier > 0 && (randomValue * military.Kind.PointsPerSoldier) > military.BelongedFaction.TechniquePoint)
                {
                    int neededPoints = randomValue * military.Kind.PointsPerSoldier;
                    int deficit = neededPoints - military.BelongedFaction.TechniquePoint;
                    if (deficit > 0 && military.BelongedFaction.TechniquePointForTechnique > 0)
                    {
                        military.BelongedFaction.DepositTechniquePointForTechnique(deficit);
                    }
                    randomValue = military.BelongedFaction.TechniquePoint / military.Kind.PointsPerSoldier;
                }
                populationDecrement = randomValue;
                if (!Session.Current.Scenario.IsPlayer(this.BelongedFaction))
                {
                    randomValue = (int)(randomValue * FactionScaleHelper.GetEffectiveAIRecruitRate(this.BelongedFaction));
                }
                if (randomValue > 0)
                {
                    this.DecreaseFund(recruitFundCost);
                    if (populationDecrement > this.MilitaryPopulation)
                    {
                        populationDecrement = this.MilitaryPopulation;
                        randomValue = populationDecrement;
                    }
                    if (populationDecrement > this.Population)
                    {
                        populationDecrement = this.Population;
                        randomValue = populationDecrement;
                    }
                    this.DecreaseMilitaryPopulation(populationDecrement);
                    this.DecreasePopulation(populationDecrement);

                    int scales = military.Scales;
                    military.IncreaseQuantity(randomValue, this.MoraleOfRecruitment, this.CombativityOfRecruitment, 0, 0);
                    /*
                    if (this.HasSpy && ((military.Scales / 10) > (scales / 10)))
                    {
                        this.AddMessageToTodayMilitaryScaleSpyMessage(military);
                    }
                    */
                    if (this.Population < this.RecruitmentPopulationBoundary)
                    {
                        this.DecreaseDomination(GameObject.Random(6));
                        this.DecreaseMorale(GameObject.Random(6) * 2);
                    }
                    else
                    {
                        this.DecreaseDomination(GameObject.Random(2));
                        this.DecreaseMorale(GameObject.Random(2) * 2);
                    }
                    this.BelongedFaction.DecreaseTechniquePoint(randomValue * military.Kind.PointsPerSoldier);
                    int increment = StaticMethods.GetRandomValue(randomValue * 10, military.Kind.MinScale);
                    if (increment > 0)
                    {
                        military.RecruitmentPerson.AddRecruitmentExperience(increment);
                        military.RecruitmentPerson.AddCommandExperience(increment / 2);
                        military.RecruitmentPerson.AddGlamourExperience(increment / 2);
                        military.RecruitmentPerson.IncreaseReputation(increment * 4);
                        military.RecruitmentPerson.IncreaseOfficerMerit(increment * 4);
                        military.RecruitmentPerson.BelongedFaction.IncreaseReputation(increment * 2);
                        military.RecruitmentPerson.BelongedFaction.IncreaseTechniquePoint(increment * 100);
                    }
                }

            }
            else
            {
                if (military.RecruitmentPerson != null)
                {
                    military.StopRecruitment();
                }
            }
        }

        public void RecruitmentMilitary(Military military, float scale)
        {

            if ((((this.MilitaryPopulation != 0) && (this.Population != 0) && (!Session.GlobalVariables.PopulationRecruitmentLimit || (this.ArmyQuantity <= this.Population))) && ((this.Domination >= Session.Parameters.RecruitmentDomination) && (this.Morale >= Session.Parameters.RecruitmentMorale))) && (military.Quantity < military.Kind.MaxScale))
            {
                int decrement = (int)(military.Kind.MinScale * scale);
                int populationDecrement;
                if ((decrement + military.Quantity) > military.Kind.MaxScale)
                {
                    decrement = military.Kind.MaxScale - military.Quantity;
                }
                if (military.Kind.PointsPerSoldier > 0 && (decrement * military.Kind.PointsPerSoldier) > military.BelongedFaction.TechniquePoint)
                {
                    int neededPoints = decrement * military.Kind.PointsPerSoldier;
                    int deficit = neededPoints - military.BelongedFaction.TechniquePoint;
                    if (deficit > 0 && military.BelongedFaction.TechniquePointForTechnique > 0)
                    {
                        military.BelongedFaction.DepositTechniquePointForTechnique(deficit);
                    }
                    decrement = military.BelongedFaction.TechniquePoint / military.Kind.PointsPerSoldier;
                }
                populationDecrement = decrement;
                if (!Session.Current.Scenario.IsPlayer(this.BelongedFaction))
                {
                    decrement = (int)(decrement * FactionScaleHelper.GetEffectiveAIRecruitRate(this.BelongedFaction));
                }
                if (decrement > 0)
                {
                    if (populationDecrement > this.MilitaryPopulation)
                    {
                        populationDecrement = this.MilitaryPopulation;
                        decrement = populationDecrement;
                    }
                    if (populationDecrement > this.Population)
                    {
                        populationDecrement = this.Population;
                        decrement = populationDecrement;
                    }
                    this.DecreaseMilitaryPopulation(populationDecrement);
                    this.DecreasePopulation(populationDecrement);
                    int scales = military.Scales;
                    military.IncreaseQuantity(decrement, this.MoraleOfRecruitment, this.CombativityOfRecruitment, 0, 0);
                    /*
                    if (this.HasSpy && ((military.Scales / 10) > (scales / 10)))
                    {
                        this.AddMessageToTodayMilitaryScaleSpyMessage(military);
                    }
                    */
                    if (this.Population < this.RecruitmentPopulationBoundary)
                    {
                        this.DecreaseDomination(GameObject.Random(6));
                        this.DecreaseMorale(GameObject.Random(6) * 2);
                    }
                    else
                    {
                        this.DecreaseDomination(GameObject.Random(2));
                        this.DecreaseMorale(GameObject.Random(2) * 2);
                    }
                    this.BelongedFaction.DecreaseTechniquePoint(decrement * military.Kind.PointsPerSoldier);
                    int randomValue = StaticMethods.GetRandomValue(decrement * 10, military.Kind.MinScale);
                    if (randomValue > 0)
                    {
                        military.BelongedFaction.IncreaseReputation(randomValue * 2);
                        military.BelongedFaction.IncreaseTechniquePoint(randomValue * 100);
                    }
                }

            }
        }

        public bool RedeemAvail()
        {
            if (this.FactionHasSelfCaptive())
            {
                return this.GetRedeemCaptiveList().Count > 0;
            }
            return false;
        }

        public void RefreshViewArea()
        {
            if (!Session.Current.Scenario.Preparing)
            {
                foreach (Point point in this.ViewArea.Area)
                {
                    if (!Session.Current.Scenario.PositionOutOfRange(point))
                    {
                        Session.Current.Scenario.MapTileData[point.X, point.Y].RemoveHighViewingArchitecture(this);
                    }
                }
                foreach (Point point in this.LongViewArea.Area)
                {
                    if (!Session.Current.Scenario.PositionOutOfRange(point))
                    {
                        Session.Current.Scenario.MapTileData[point.X, point.Y].RemoveViewingArchitecture(this);
                    }
                }
            }
            this.ViewArea = null;
            this.LongViewArea = null;
            foreach (Point point in this.ViewArea.Area)
            {
                if (!Session.Current.Scenario.PositionOutOfRange(point))
                {
                    Session.Current.Scenario.MapTileData[point.X, point.Y].AddHighViewingArchitecture(this);
                }
            }
            foreach (Point point in this.LongViewArea.Area)
            {
                if (!Session.Current.Scenario.PositionOutOfRange(point))
                {
                    Session.Current.Scenario.MapTileData[point.X, point.Y].AddViewingArchitecture(this);
                }
            }
        }

        public bool RegionCoreEffectAvail()
        {
            return (_architectureKind.HasTechnology && (this.Technology >= ((int)(this.TechnologyCeiling * 0.8))));
        }

        public bool RegroupSectionAvail() => BelongedFaction.SectionCount > 0;
        

        private void ReleaseAllCaptive()
        {
            if (!HasCaptive()) return;
            
            var persons = new List<Person>();

            foreach (var captive in GetCaptives())
            {
                var captivePerson = captive.CaptivePerson;

                if (captivePerson != null 
                    && captive.CaptiveFaction != null 
                    && captive.CaptiveFaction.Capital != null)
                {
                    var architecture = captive.CaptiveFaction.Capital;
                    captivePerson.SetBelongedCaptive(null, PersonStatus.Normal);
                    captivePerson.MoveToArchitecture(architecture);

                    persons.Add(captivePerson);
                }
            }

            if (persons.Count > 0)
            {
                eventManager.Publish(new ReleaseCaptiveEvent(this, persons));
            }
        }

        public bool ReleaseCaptiveAvail() => BelongedFaction.CaptiveCount > 0;

        public void RemoveBaseSupplyingArchitecture()
        {
            var scenario = Session.Current.Scenario;
            var mapTileData = scenario.MapTileData;

            foreach (var point in BaseFoodSurplyArea.Area)
            {
                if (scenario.PositionOutOfRange(point)) continue;
                
                mapTileData[point.X, point.Y].RemoveSupplyingArchitecture(this);
            }
        }

        public void RemoveInactiveRouteways()
        {
            foreach (Routeway routeway in Routeways.ToList())
            {
                if (!routeway.Building && routeway.LastActivePointIndex < 0)
                {
                    Session.Current.Scenario.RemoveRouteway(routeway);
                }
            }
        }

        public void RemoveMilitary(Military military)
        {
            Militaries.Remove(military);
            military.StopRecruitment();
            military.BelongedArchitecture = null;
        }

        public void RemovePopulationPack(PopulationPack populationPack)
        {
            PopulationPacks.Remove(populationPack);
        }

        /*
        public void RemoveSpyPack(SpyPack sp)
        {
            this.SpyPacks.Remove(sp);
        }
        */

        private void ResetAuto()
        {
            this.AutoHiring = false;
            this.AutoRewarding = false;
            this.AutoWorking = false;
            this.AutoSearching = false;
           // this.AutoZhaoXian = false;
        }

        private void ResetDayInfluence()
        {
            if (this.RecentlyAttacked > 0)
            {
                this.RecentlyAttacked--;
            }
            if (this.RecentlyBreaked > 0)
            {
                this.RecentlyBreaked--;
            }
            if (this.RecentlyHit > 0)
            {
                this.RecentlyHit--;
            }
        }

        /// <summary>
        /// 外交面板的入口。只要有别的势力就能打开，每种外交方式能不能用在面板里再判断
        /// </summary>
        /// <returns></returns>
        public bool DiplomaticAvail()
        {
            return GetEnhanceDiplomaticRelationList().Count > 0;
        }

        public bool ResetDiplomaticRelationAvail()
        {
            if (this.BelongedFaction == null)
            {
                return false;
            }
            return (this.HasFriendlyDiplomaticRelation && (this.BelongedFaction.TroopCountExcludeTransport == 0));
        }

        public bool AllyDiplomaticRelationAvail()
        {
            if (BelongedFaction == null) return false;

            return Fund > 20000 && GetPersonsExcludeNvGuan().Count > 0 && GetAllyDiplomaticRelationList().Count > 0;
        }

        public bool EnhanceDiplomaticRelationAvail()
        {
            if (BelongedFaction == null) return false;

            return Fund > 10000 && GetPersonsExcludeNvGuan().Count > 0;
        }

        /// <summary>
        /// 割地
        /// </summary>
        /// <returns></returns>
        public List<DiplomaticRelation> GetCedeDiplomaticRelationList()
        {
            var result = new List<DiplomaticRelation>();

            if (BelongedFaction == null) return result;
            
            foreach (var diplomaticRelation in GetDiplomaticRelations())
            {
                if (diplomaticRelation.RelationFaction1 != null && diplomaticRelation.RelationFaction2 != null)
                {
                    result.Add(diplomaticRelation);
                }
            }

            return result;
        }

        public bool CedeDiplomaticRelationAvail() //割地
        {
            if (this.BelongedFaction == null)
            {
                return false;
            }

            return (this.BelongedFaction.ArchitectureCount > 1 && this.MovablePersons.Count > 0);
        }


        public bool QuanXiangDiplomaticRelationAvail()
        {
            if (!Session.GlobalVariables.PermitQuanXiang || BelongedFaction == null) return false;

            bool isPlayer = Session.Current.Scenario.IsPlayer(BelongedFaction);
            var relations = GetQuanXiangDiplomaticRelationList();

            foreach (var diplomaticRelation in GetDiplomaticRelations())
            {
                if (!diplomaticRelation.IsAlliance
                    && Fund > DiplomacyEvaluator.PersuadeFee
                    && MovablePersons.Count > 0
                    && isPlayer
                    && relations.Count > 0)
                {
                    return true;
                }
            }

            return false;
        }

        public bool TruceDiplomaticRelationAvail()
        {
            if (BelongedFaction == null) return false;

            return  Fund > 50000 && GetPersonsExcludeNvGuan().Count > 0;
        }

        public bool DenounceDiplomaticRelationAvail()
        {
            if (BelongedFaction == null) return false;

            foreach (var diplomaticRelation in GetDiplomaticRelations())
            {
                if (!diplomaticRelation.IsAlliance && Fund > DiplomacyEvaluator.DenounceFee)
                {
                    return true;
                }
            }

            return false;
        }


        public void ResetFaction(Faction faction)
        {
            Faction oldFaction = this.BelongedFaction;
            this.ResetAuto();
            this.ClearPlanFacility();
            this.SuspendTroopTransfer = 0;
            if ((faction != null) && Session.Current.Scenario.IsPlayer(faction))
            {
                this.AutoHiring = true;
                this.AutoRewarding = true;

            }
            if (this.BelongedFaction != null && this.BelongedFaction != faction)
            {
                // 城被别的势力夺走时，正运来的钱粮改送原势力最近的城；势力解散（faction为null）时就没了
                if (faction != null)
                {
                    this.RedirectIncomingPacks(oldFaction);
                }
                ClearFundPacks();
                this.ClearFoodPacks();
                this.ClearRouteways();
                this.ReleaseAllCaptive();
                this.PurifyFactionInfluences();
                this.BelongedFaction.RemoveArchitectureFromSections(this);
                this.BelongedSection = null;
                this.DefensiveLegion = null;
                if (this == this.BelongedFaction.Capital || this.BelongedFaction.ArchitectureCount <= 1)
                {
                    Person leader = this.BelongedFaction.Leader;
                    foreach (var person2 in this.Persons.ToList())
                    {
                        Session.Current.Scenario.YearTable.addBecomeNoFactionDueToDestructionEntry(Session.Current.Scenario.Date, person2, this.BelongedFaction);
                        person2.Status = PersonStatus.NoFaction;
                        person2.LocationArchitecture = this;
                        if (leader == person2)
                        {
                            person2.Reputation = (int)(person2.Reputation * 0.6);
                        }
                        else
                        {
                            person2.Reputation = (int)(person2.Reputation * 0.95);
                        }

                        int hateDays = (int)((Math.Pow(5, person2.PersonalLoyalty - 2) * 10 + GameObject.Random(20) - 30) * Session.GlobalVariables.ProhibitFactionAgainstDestroyer);
                        if (hateDays > 0 && faction != null) // 君主死亡无继承人时faction为null，没有可记恨的势力
                        {
                            if (person2.ProhibitedFactionID.ContainsKey(faction.ID))
                            {
                                person2.ProhibitedFactionID[faction.ID] += hateDays;
                            }
                            else
                            {
                                person2.ProhibitedFactionID.Add(faction.ID, hateDays);
                            }
                        }
                    }

                    foreach (var person2 in GetMovingPersons())
                    {
                        Session.Current.Scenario.YearTable.addBecomeNoFactionDueToDestructionEntry(Session.Current.Scenario.Date, person2, this.BelongedFaction);
                        person2.OutsideTask = OutsideTaskKind.无;
                        person2.TaskDays = 0;
                        person2.Status = PersonStatus.NoFactionMoving;

                        person2.LocationArchitecture = this;
                        person2.TargetArchitecture = null;

                        if (leader == person2)
                        {
                            person2.Reputation = (int)(person2.Reputation * 0.6);
                        }
                        else
                        {
                            person2.Reputation = (int)(person2.Reputation * 0.95);
                        }

                        int hateDays = (int)(Math.Pow(5, person2.PersonalLoyalty - 2) * 10 + GameObject.Random(20) - 10);
                        if (hateDays > 0 && faction != null) // 君主死亡无继承人时faction为null，没有可记恨的势力
                        {
                            if (person2.ProhibitedFactionID.ContainsKey(faction.ID))
                            {
                                person2.ProhibitedFactionID[faction.ID] += hateDays;
                            }
                            else
                            {
                                person2.ProhibitedFactionID.Add(faction.ID, hateDays);
                            }
                        }
                    }

                    //if ((leader.LocationTroop == null) || leader.IsCaptive)
                    {
                        var list = BelongedFaction.Troops.ToList();
                        foreach (var troop in list)
                        {
                            troop.FactionDestroy();
                        }

                        if (faction != null)
                        {
                            faction.CheckLeaderDeath(leader);
                        }
                        this.BelongedFaction.Destroy();

                    }
                    this.BelongedFaction.Capital = null;
                }
                else
                {
                    Architecture retreatCapital = this.BelongedFaction.EnsureValidCapital(exclude: this);
                    if (retreatCapital != null)
                    {
                        foreach (var person in this.Persons.ToList())
                        {
                            if (person.LocationArchitecture == this)
                            {
                                person.MoveToArchitecture(retreatCapital, this.Position, true, true, null);
                            }
                        }

                        foreach (var movingPerson in GetMovingPersons().ToList())
                        {
                            if (movingPerson.LocationArchitecture == this)
                            {
                                movingPerson.MoveToArchitecture(retreatCapital, Position, true, true, null);
                            }
                        }
                        foreach (var military in BelongedFaction.TransferingMilitaries.ToList())
                        {
                            if (military.TargetArchitecture == this)
                            {
                                TransferMilitary(military, retreatCapital);
                            }
                        }
                    }
                }
                if (this.BelongedFaction != null)
                {
                    this.BelongedFaction.RemoveArchitectureMilitaries(this);
                    this.BelongedFaction.RemoveArchitectureKnownData(this);
                    this.BelongedFaction.RemoveArchitecture(this);
                }
                if (faction != null)
                {
                    faction.AddArchitecture(this);
                    this.ApplyFactionInfluences();
                    faction.AddArchitectureMilitaries(Militaries);
                }
                else
                {
                    this.BelongedFaction = null;
                }
            }
            else if (faction != null)
            {
                faction.AddArchitecture(this);
                this.ApplyFactionInfluences();
                faction.AddArchitectureMilitaries(Militaries);
            }

            if (faction != null)
            {
                faction.ClearSectionOrientationTo(this);
                //this.jianzhuqizi.qizidezi.Text = faction.ToString().Substring(0, 1);
            }

            foreach (var architecture in Session.Current.Scenario.Architectures.Values)
            {
                architecture.RefreshViewArea();
            }

            foreach (var troop in Session.Current.Scenario.Troops.Values)
            {
                troop.RefreshViewArchitectureRelatedArea();
            }

            AIBattlingArchitectures.Clear();
            foreach (LinkNode i in this.AIAllLinkNodes.Values)
            {
                i.A.CheckIsFrontLine();
                if (i.Level <= 2)
                {
                    i.A.SuspendTroopTransfer = 0;
                }
            }
            this.CheckIsFrontLine();
            foreach (LinkNode i in this.AIAllLinkNodes.Values)
            {
                i.A.CheckIsPotentialFrontLine();
            }
            this.CheckIsPotentialFrontLine();
            ExtensionInterface.call("ArchitectureResetFaction", new Object[] { Session.Current.Scenario, this, oldFaction });
        }

        private void ReSortAllWeighingList(List<Person> zhenzaiPersons, List<Person> agriculturePersons, List<Person> commercePersons,
            List<Person> technologyPersons, List<Person> dominationPersons, List<Person> moralePersons, List<Person> endurancePersons,
            List<Person> recruitmentPersons, List<Person> trainingPersons, List<Military> weighingMilitaries)
        {
            var persons = Persons;

            zhenzaiPersons.Clear();
            if (kezhenzai())
            {
                foreach (Person person in persons)
                {
                    zhenzaiPersons.Add(person);
                }
                zhenzaiPersons.Sort((a, b) => b.zhenzaiWeighing.CompareTo(a.zhenzaiWeighing));
            }

            agriculturePersons.Clear();
            if (_architectureKind.HasAgriculture)
            {
                foreach (Person person in persons)
                {
                    agriculturePersons.Add(person);
                }
                agriculturePersons.Sort((a, b) => b.AgricultureWeighing.CompareTo(a.AgricultureWeighing));
            }

            commercePersons.Clear();
            if (_architectureKind.HasCommerce)
            {
                foreach (Person person in Persons)
                {
                    commercePersons.Add(person);
                }
                commercePersons.Sort((a, b) => b.CommerceWeighing.CompareTo(a.CommerceWeighing));
            }

            technologyPersons.Clear();
            if (_architectureKind.HasTechnology)
            {
                foreach (Person person in persons)
                {
                    technologyPersons.Add(person);
                }
                technologyPersons.Sort((a, b) => b.TechnologyWeighing.CompareTo(a.TechnologyWeighing));
            }

            dominationPersons.Clear();
            if (_architectureKind.HasDomination)
            {
                foreach (Person person in persons)
                {
                    dominationPersons.Add(person);
                }
                dominationPersons.Sort((a, b) => b.DominationWeighing.CompareTo(a.DominationWeighing));
            }

            moralePersons.Clear();
            if (_architectureKind.HasMorale)
            {
                foreach (Person person in persons)
                {
                    moralePersons.Add(person);
                }
                moralePersons.Sort((a, b) => b.MoraleWeighing.CompareTo(a.MoraleWeighing));
            }

            endurancePersons.Clear();
            if (_architectureKind.HasEndurance)
            {
                foreach (Person person in persons)
                {
                    endurancePersons.Add(person);
                }
                endurancePersons.Sort((a, b) => b.EnduranceWeighing.CompareTo(a.EnduranceWeighing));
            }

            trainingPersons.Clear();
            foreach (Person person in persons)
            {
                trainingPersons.Add(person);
            }
            trainingPersons.Sort((a, b) => b.TrainingWeighing.CompareTo(a.TrainingWeighing));

            recruitmentPersons.Clear();
            foreach (Person person in persons)
            {
                recruitmentPersons.Add(person);
            }
            recruitmentPersons.Sort((a, b) => b.RecruitmentWeighing.CompareTo(a.RecruitmentWeighing));

            foreach (var military in Militaries)
            {
                weighingMilitaries.Add(military);
            }

            weighingMilitaries.Sort((a, b) => b.Weighing.CompareTo(a.Weighing));
        }

        public bool RoutewayAvail()
        {
            if (!CaiyongLiangdaoXitong()) return false;

            foreach (var point in GetRoutewayStartArea().Area)
            {
                if (IsRoutewayPossible(point))
                {
                    return true;
                }
            }

            return false;
        }

        public bool CaiyongLiangdaoXitong() => Session.GlobalVariables.LiangdaoXitong;

        public string SaveFundPacksToString()
        {
            return string.Join(" ", FundPacks.Select(x => x.SourceArchitectureID >= 0 ? $"{x.Fund}:{x.Days}:{x.SourceArchitectureID}" : $"{x.Fund} {x.Days}"));
        }

        public string SaveFoodPacksToString()
        {
            return string.Join(" ", FoodPacks.Select(x => x.SourceArchitectureID >= 0 ? $"{x.Food}:{x.Days}:{x.SourceArchitectureID}" : $"{x.Food} {x.Days}"));
        }

        public string SavePopulationPacksToString()
        {
            return string.Join(" ", PopulationPacks.Select(x => $"{x.Days} {x.Population}"));
        }

        /*
        public string SaveSpyPacksToString()
        {
            StringBuilder builder = new StringBuilder();
            foreach (SpyPack pack in this.SpyPacks)
            {
                builder.Append(string.Concat(new object[] { pack.SpyPerson.ID, " ", pack.Days, " " }));
            }
            return builder.ToString();
        }
        */

        public bool SearchAvail()
        {
            return this.HasPerson();
        }

        public void SellFood(int spendFood)
        {
            if (spendFood <= 0) return;
            int divisor = CurrentSellFoodDivisor;
            int gainedFund = spendFood / divisor;
            if (gainedFund <= 0) return;
            this.DecreaseFood(gainedFund * divisor);
            this.IncreaseFund(gainedFund);
            ExtensionInterface.call("SellFood", new Object[] { Session.Current.Scenario, this });
        }

        public bool SellFoodAvail()
        {
            return _architectureKind.HasCommerce
                && this.Commerce >= EffectiveSellFoodCommerce
                && this.Food > 0
                && this.Fund < int.MaxValue;
        }

        public void SetLongViewArea(GameArea area)
        {
            this.longViewArea = area;
        }

        public void SetRecentlyAttacked()
        {
            if (this.RecentlyAttacked <= 0)
            {
                ExtensionInterface.call("ArchitectureBeingAttacked", new Object[] { Session.Current.Scenario, this });
                this.JustAttacked = true;
                /*
                if (this.BelongedFaction != null)
                {
                    this.BelongedFaction.StopToControl = true;
                }
                if (this.OnBeginRecentlyAttacked != null)
                {
                    this.OnBeginRecentlyAttacked(this);
                }
                */

            }
            this.RecentlyAttacked = 10;
            this.RecentlyHit = 10;
            //this.AttackedReminder();
        }

        public void SetViewArea(GameArea area)
        {
            this.viewArea = area;
        }

        private void Sourrounded()
        {
            if (((this.BelongedFaction != null) && (this.Endurance > 0)) && _architectureKind.HasDomination)
            {
                int num = 0;
                foreach (Point point in this.ContactArea.Area)
                {
                    Troop troopByPosition = Session.Current.Scenario.GetTroopByPosition(point);
                    if (!((troopByPosition == null) || this.IsFriendlyWithoutTruce(troopByPosition.BelongedFaction)))
                    {
                        num++;
                    }
                }
                if (num > this.AreaCount)
                {
                    int decrement = (num - this.AreaCount) * Session.Parameters.SurroundArchitectureDominationUnit;
                    decrement = this.DecreaseDomination(decrement);
                    ExtensionInterface.call("ArchitectureSurrounded", new Object[] { Session.Current.Scenario, this });
                    if (decrement > 0)
                    {
                        this.DecrementNumberList.AddNumber(decrement, CombatNumberKind.士气, this.Position);
                    }
                }
            }
        }

        /// <summary>
        /// 被包围
        /// </summary>
        /// <returns></returns>
        public bool IsSurrounded()
        {
            var contactAreaPoint = ContactArea.Area;
            
            if (BelongedFaction != null && Endurance > 0)
            {
                var num = GetSurroundingEnemyTroopCount(contactAreaPoint);

                if (num > AreaCount) return true;
            }

            if (Endurance <= 0)
            {
                if (IsSurroundedByTroops(contactAreaPoint)) return true;

                if (IsSurroundedByTroops(ArchitectureArea.Area)) return true;
            }

            return false;
        }

        /// <summary>
        /// 被部队包围
        /// </summary>
        /// <param name="points"></param>
        /// <returns></returns>
        private bool IsSurroundedByTroops(List<Point> points)
        {
            var scenario = Session.Current.Scenario;

            foreach (var point in points)
            {
                var troop = scenario.GetTroopByPosition(point);

                if (troop != null && !IsFriendlyWithoutTruce(troop.BelongedFaction)) return true;
            }

            return false;
        }

        /// <summary>
        /// 获取包围的敌方部队数量
        /// </summary>
        /// <param name="points"></param>
        /// <returns></returns>
        private int GetSurroundingEnemyTroopCount(List<Point> points)
        {
            var scenario = Session.Current.Scenario;

            var num = 0;
            foreach (var point in points)
            {
                var troop = scenario.GetTroopByPosition(point);

                if (troop != null && !IsFriendlyWithoutTruce(troop.BelongedFaction))
                {
                    num++;
                }
            }

            return num;
        }

        /*
        public bool SpyAvail()
        {
            return ((this.HasPerson() && (this.Fund >= this.SpyArchitectureFund)) && (this.GetSpyArchitectureArea().Count > 0));
        }


        public void SpyPacksDayEvent()
        {
            this.TodayNewMilitarySpyMessage = null;
            this.TodayNewTroopSpyMessage = null;
            for (int i = this.SpyPacks.Count - 1; i >= 0; i--)
            {
                SpyPack local1 = this.SpyPacks[i];
                local1.Days--;
                if ((this.SpyPacks[i].Days <= 0) || ((this.SpyPacks[i].SpyPerson != null) && (this.SpyPacks[i].SpyPerson.BelongedFaction == this.BelongedFaction)))
                {
                    this.SpyPacks.RemoveAt(i);
                }
            }
        }
        */

        public bool StateAdminEffectAvail()
        {
            return (_architectureKind != null && _architectureKind.HasTechnology && (this.Technology >= ((int)(this.TechnologyCeiling * 0.5))));
        }

        private void StopAllWork()
        {
            foreach (Person person in Persons)
            {
                person.WorkKind = ArchitectureWorkKind.无;
            }
        }

        private void StopCostFundWork()
        {
            foreach (Person person in Persons)
            {
                if (person.WorkKind != ArchitectureWorkKind.无 && person.WorkKind != ArchitectureWorkKind.训练)
                {
                    person.WorkKind = ArchitectureWorkKind.无;
                }
            }
        }

        private void StrategicCenterEffect()
        {
            if ((this.BelongedFaction != null) && this.IsStrategicCenter)
            {
                foreach (Point point in this.LongViewArea.Area)
                {
                    Troop troopByPosition = Session.Current.Scenario.GetTroopByPosition(point);
                    if (troopByPosition != null)
                    {
                        if (this.IsFriendlyWithoutTruce(troopByPosition.BelongedFaction))
                        {
                            troopByPosition.IncreaseCombativity(5);
                        }
                        else
                        {
                            troopByPosition.DecreaseCombativity(10);
                        }
                    }
                }
                //if (Session.Current.Scenario.Date.Day == 30)
                if (GameObject.Random(30 / Session.Parameters.DayInTurn) == 0)
                {
                    var aILinks = GetAILinks();
                    aILinks.Add(this);
                    foreach (var architecture in aILinks)
                    {
                        if (this.IsFriendlyWithoutTruce(architecture.BelongedFaction))
                        {
                            if (architecture.Kind.HasDomination)
                            {
                                int number = architecture.IncreaseDomination(20);
                                if (number > 0)
                                {
                                    architecture.IncrementNumberList.AddNumber(number, CombatNumberKind.士气, architecture.Position);
                                }
                            }
                        }
                        else if (this.IsHostile(architecture.BelongedFaction) && architecture.Kind.HasDomination)
                        {
                            int num2 = architecture.DecreaseDomination(10);
                            if (num2 > 0)
                            {
                                architecture.DecrementNumberList.AddNumber(num2, CombatNumberKind.士气, architecture.Position);
                            }
                        }
                    }
                }
            }
        }

        private int TargetingTroopCount(Architecture architecture)
        {
            var num = 0;
            foreach (Troop troop in BelongedFaction.Troops)
            {
                if (troop.WillArchitecture == architecture)
                {
                    num++;
                }
            }
            return num;
        }

        public bool TechnologyAvail()
        {
            return (_architectureKind.HasTechnology && this.HasPerson());
        }

        public override string ToString()
        {
            return string.Concat(new object[] { base.Name, "  ", this.KindString, "  ", this.FactionString, "  ", this.Persons.Count, "人" });
        }

        public bool TrainingAvail()
        {
            if (!HasPerson()) return false;
            
            foreach (var military in Militaries)
            {
                if (military.Quantity > 0 && (military.Morale < military.MoraleCeiling || military.Combativity < military.CombativityCeiling))
                {
                    return true;
                }
            }

            return false;
        }

        private void TrainMilitary()  //训练编队
        {
            int meiXunlianHaoDeBianduiShu;
            meiXunlianHaoDeBianduiShu = this.MeiXunlianHaoDeBianduiShu();
            if (meiXunlianHaoDeBianduiShu == 0)
            {
                return;
            }
            int zongXunlianNengli = 0;
            int pingjunXunlianNengli;
            foreach (var person in GetTrainingPersons())
            {
                zongXunlianNengli += person.TrainingAbility;
            }
            pingjunXunlianNengli = zongXunlianNengli / meiXunlianHaoDeBianduiShu;

            if (pingjunXunlianNengli > 0)
            {
                foreach (var military in Militaries)
                {
                    var trainingPersons = GetTrainingPersons();

                    if (military.Morale < military.MoraleCeiling)
                    {
                        float milOfficeMult = 1f + this.GetMilitaryOfficeTrainingBonus();
                        int randomValue = StaticMethods.GetRandomValue((int)((pingjunXunlianNengli * this.MultipleOfTraining * milOfficeMult) * Session.Parameters.TrainingRate), 200 + (10 * (military.Scales + military.InjuryQuantity / military.Kind.MinScale)));
                        if (randomValue > 0)
                        {
                            if (!Session.Current.Scenario.IsPlayer(this.BelongedFaction))
                            {
                                randomValue = (int)(randomValue * FactionScaleHelper.GetEffectiveAITrainRate(this.BelongedFaction));
                            }

                            var needRemoval = new List<Person>();
                            foreach (Person person in trainingPersons)
                            {
                                if (person.BelongedFaction == null)
                                {
                                    needRemoval.Add(person);
                                }
                                else
                                {
                                    // 修复多人练兵整数除法归零问题：按无偏随机分摊经验，避免 2~3 人合练经验直接截断为 0
                                    int shareExp = StaticMethods.GetRandomValue(randomValue, trainingPersons.Count);
                                    if (shareExp > 0)
                                    {
                                        person.AddCommandExperience(shareExp * 2);
                                        person.IncreaseReputation(shareExp * 3);
                                        person.IncreaseOfficerMerit(shareExp * 3);
                                        person.BelongedFaction.IncreaseReputation(shareExp * 2);
                                        person.BelongedFaction.IncreaseTechniquePoint(shareExp * 50);
                                    }
                                }
                            }

                            // TODO: 移除训练人员？
                            // foreach (var p in needRemoval)
                            // {
                            //     this.TrainingWorkingPersons.Remove(p);
                            // }
                            military.IncreaseMorale(randomValue);
                        }
                    }
                    
                    if (military != null && military.Combativity < military.CombativityCeiling && trainingPersons.Count > 0)
                    {
                        float milOfficeMult = 1f + this.GetMilitaryOfficeTrainingBonus();
                        int increment = StaticMethods.GetRandomValue((int)((pingjunXunlianNengli * this.MultipleOfTraining * milOfficeMult) * Session.Parameters.TrainingRate), 50 + (5 * (military.Scales + military.InjuryQuantity / military.Kind.MinScale)));
                        if (increment > 0)
                        {
                            if (!Session.Current.Scenario.IsPlayer(this.BelongedFaction))
                            {
                                increment = (int)(increment * FactionScaleHelper.GetEffectiveAITrainRate(this.BelongedFaction));
                            }
                            List<Person> needRemoval = new List<Person>();
                            foreach (var person in trainingPersons)
                            {
                                if (person.BelongedFaction == null)
                                {
                                    needRemoval.Add(person);
                                }
                                else
                                {
                                    int shareExp = StaticMethods.GetRandomValue(increment, trainingPersons.Count);
                                    if (shareExp > 0)
                                    {
                                        person.AddStrengthExperience(shareExp);
                                        person.AddCommandExperience(StaticMethods.GetRandomValue(shareExp, 2));
                                        person.IncreaseReputation(shareExp);
                                        person.IncreaseOfficerMerit(shareExp);
                                        person.BelongedFaction.IncreaseTechniquePoint(shareExp * 20);
                                    }
                                }
                            }

                            // TODO: 移除训练人员？
                            // foreach (Person p in needRemoval)
                            // {
                            //     this.TrainingWorkingPersons.Remove(p);
                            // }
                            military.IncreaseCombativity(increment);
                        }
                    }

                }

            }
        }


        public bool TransferFoodAvail()
        {
            if (this.IsSurrounded()) return false;
            return ((this.Fund > 0) && (this.GetOtherArchitectureList().Count > 0));
        }

        public bool TransferFundAvail()
        {
            if (this.IsSurrounded()) return false;
            return ((this.Fund > 0) && (this.GetOtherArchitectureList().Count > 0));
        }

        public bool TroopershipAvail()
        {
            if (Session.Current.Scenario.GameCommonData.AllMilitaryKinds.ContainsKey(28)
                && GetPersonsExcludeNvGuan().Count > 0 
                && Militaries.Count > 0 
                && IsBesideWater 
                && !Session.GlobalVariables.LandArmyCanGoDownWater)
            {
                foreach (var military in Militaries)
                {
                    if (military.Quantity > 0 
                        && military.Morale > 0 
                        && military.Kind.Type != MilitaryType.Navy 
                        && GetMilitaryCampaignArea(military).Count > 0)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private void ViewAreaEvent()
        {
            this.DetectAmbushTroop();
            this.IncreaseViewAreaCombativity();
        }

        public bool ViewTroop(Troop troop)
        {
            return (this.LongViewArea.HasPoint(troop.Position) && (((this.BelongedFaction != null) && this.IsFriendly(troop.BelongedFaction)) || (troop.Status != TroopStatus.Ambushing)));
        }

        public void WallStateChange()
        {
            foreach (var troop in Session.Current.Scenario.Troops.Values)
            {
                if (!IsFriendly(troop.BelongedFaction))
                {
                    troop.RefreshViewArchitectureRelatedArea();
                }
            }
        }

        private void YearEnd()
        {
        }

        public void YearEvent()
        {
            this.YearEnd();
        }

        /// <summary>
        /// 获取可结婚人物
        /// </summary>
        /// <returns></returns>
        public List<Person> GetMarryablePersons()
        {
            var result = new List<Person>();

            if (Fund < Session.Parameters.MakeMarriageCost) return result;

            foreach (Person person in Persons)
            {
                if (person.MakeMarryable().Count > 0)
                {
                    result.Add(person);
                }
            }

            return result;
        }

        /// <summary>
        /// 可以纳妾的男武将列表
        /// </summary>
        /// <returns></returns>
        public List<Person> MakeMarryablePersons2()
        {
            var result = new List<Person>();

            if (Fund < Session.Parameters.MakeMarriageCost) return result;

            foreach (Person person in Persons)
            {
                if (!person.Sex && person.MakeMarryable2(true).Count > 0)
                {
                    result.Add(person);
                }
            }
            return result;
        }

        public int AbundantFood
        {
            get
            {
                int num = 0;
                foreach (var legion in BelongedFaction?.Legions ?? Enumerable.Empty<Legion>())
                {
                    if (legion.Kind == LegionKind.Defensive)
                    {
                        if (legion == DefensiveLegion)
                        {
                            num += legion.FoodCostPerDay * 20;
                        }
                    }
                    else if (legion.Kind == LegionKind.Offensive && legion.PreferredRouteway != null && legion.PreferredRouteway.StartArchitecture == this)
                    {
                        num += legion.FoodCostPerDay * 20;
                    }
                }
                // 野外 1 个月 = 10 × FoodCostPerDay，驻城常态月耗 = 2.5 × FoodCostPerDay；按 2.4 个月野战 / 6 个月驻城作充裕线
                int factor = HasHostileTroopsInView() ? 45 : 24;
                int baseReserve = (int)(Math.Sqrt((double)this.Population) * 200.0);
                int num2 = Math.Max(baseReserve + this.FoodCostPerDayOfAllMilitaries * factor + num, this.ExpectedGarrisonFood * 6 + num);
                if (!this.HostileLine)
                {
                    num2 /= 2;
                }
                if (!this.withoutTruceFrontline && !this.PotentialFrontLine)
                {
                    num2 /= 2;
                }
                return num2;
            }
        }

        public int AbundantFund
        {
            get
            {
                int num = this.FacilityMaintenanceCost * 60;
                num += this.RoutewayActiveCost * 60;
                num += this.PersonCount * Session.Parameters.InternalFundCost * 30;
                num += (this.BelongedFaction.BecomeEmperorLegallyAvail() || this.BelongedFaction.SelfBecomeEmperorAvail()) && this.BelongedFaction.Capital == this ? 100000 : 0;
                num += this.BelongedFaction.Leader.WaitForFeiZi != null ? Session.Parameters.NafeiCost : 0;
                num += this.ExpectedSalary * 2;
                num += this.ExpectedGarrisonFund * 2;
                num += this.ExpectedCampaignFund * 2;
                num += this.ExpectedAdminCost * 2;
                num += this.ExpectedTributeExpense * 2;
                num += (int)(Math.Sqrt(this.Population) * 8.0);
                if (this.withoutTruceFrontline)
                {
                    num += this.Population / 50;
                }
                // 避免超大势力（如 50+ 城）因称帝贡献门槛 500 万把都城百万资金彻底锁死不外调
                num += this.BelongedFaction.Capital == this ? Math.Min(Math.Max(0, this.BelongedFaction.FundToAdvance), 80000) : 0;
                num += this.InformationDayCost * 15;
                bool reserveAIPlans = !this.IsPlayerManualArchitecture;
                // 仅为非大型规划设施预留建造成本（上限走配置 NonMajorPlanFundReserveCap），保护城池攒钱升二级经济/军事设施而不锁死全势力大额资金
                num += (!reserveAIPlans || this.PlanFacilityKind == null || this.PlanFacilityKind.IsMajorFacility)
                    ? 0
                    : Math.Min(this.PlanFacilityKind.FundCost, FactionScaleHelper.FacilityAI.NonMajorPlanFundReserveCap);
                num += (reserveAIPlans && this.BelongedFaction != null && this.BelongedFaction.PlanTechniqueArchitecture == this && this.BelongedFaction.PlanTechnique != null)
                    ? this.BelongedFaction.getTechniqueActualFundCost(this.BelongedFaction.PlanTechnique)
                    : 0;
                return num;
            }
        }

        [DataMember]
        public int Agriculture { get; set; }

        /// <summary>
        /// 农业最大值
        /// </summary>
        public int AgricultureCeiling
        {
            get
            {
                if (!_architectureKind.HasAgriculture) return 0;
                double units = GetCeilingGuimoUnits(HasAgriSpecialty || IsMetropolisOrCore);
                return (int)Math.Round(_architectureKind.AgricultureBase + _architectureKind.AgricultureUnit * units) + this.IncrementOfAgricultureCeiling;
            }
        }

        public string AgricultureString => $"{Agriculture}/{AgricultureCeiling}";

        public string AILandLinksDisplayString
        {
            get
            {
                StringBuilder builder = new StringBuilder();
                foreach (Architecture architecture in this.AILandLinks)
                {
                    builder.Append(architecture.Name + " ");
                }
                return builder.ToString();
            }
        }

        public string AIWaterLinksDisplayString
        {
            get
            {
                StringBuilder builder = new StringBuilder();
                foreach (Architecture architecture in this.AIWaterLinks)
                {
                    builder.Append(architecture.Name + " ");
                }
                return builder.ToString();
            }
        }

        public int AreaCount
        {
            get
            {
                //return this.ArchitectureArea.Count;
                return 1;

            }
        }

        public int JianzhuGuimo => ArchitectureArea.Count;

        public int ArmyQuantity
        {
            get
            {
                int num = 0;
                foreach (var military in Militaries)
                {
                    num += military.Quantity;
                }
                return num;
            }
        }

        public int ArmyScale
        {
            get
            {
                if (BelongedFaction != null)
                {
                    int num = 0;
                    foreach (var military in Militaries)
                    {
                        num += military.Scales;
                    }
                    return num;
                }

                return AreaCount * 5 + Population / 5000;
            }
        }

        public int InverseArmyScaleWeighing
        {
            get
            {
                return (int)((10000.0 / this.ArmyScale) * (((((((this.IsCapital ? 2 : 1) + (this.IsStateAdmin ? 1 : 0)) + (this.IsRegionCore ? 1 : 0)) + (this.IsStrategicCenter ? 1 : 0)) + (this.withoutTruceFrontline ? 2 : 0)) + (this.HostileLine ? 2 : 0)) + (this.CriticalHostile ? 3 : 0)));
            }
        }

        public int ArmyScaleWeighing
        {
            get
            {
                return ((this.ArmyScale + 10) * (((((((this.IsCapital ? 2 : 1) + (this.IsStateAdmin ? 1 : 0)) + (this.IsRegionCore ? 1 : 0)) + (this.IsStrategicCenter ? 1 : 0)) + (this.withoutTruceFrontline ? 2 : 0)) + (this.HostileLine ? 2 : 0)) + (this.CriticalHostile ? 3 : 0)));
            }
        }

        [DataMember]
        public bool AutoHiring { get; set; }

        [DataMember]
        public bool AutoRewarding { get; set; }

        [DataMember]
        public bool AutoSearching { get; set; }

        [DataMember]
        public bool AutoZhaoXian { get; set; }

        [DataMember]
        public bool AutoWorking { get; set; }

        [DataMember]
        public bool AutoRecruiting { get; set; }

        public GameArea BaseFoodSurplyArea
        {
            get
            {
                if (this.baseFoodSurplyArea == null)
                {
                    this.baseFoodSurplyArea = this.LongViewArea;
                    /*this.baseFoodSurplyArea = new GameArea();
                    foreach (Point point in this.ArchitectureArea.GetContactArea(true).Area)
                    {
                        this.baseFoodSurplyArea.AddPoint(point);
                    }
                    foreach (Point point in this.ArchitectureArea.Area)
                    {
                        this.baseFoodSurplyArea.AddPoint(point);
                    }
                    return this.baseFoodSurplyArea;*/
                }
                return this.baseFoodSurplyArea;
            }
            set
            {
                this.baseFoodSurplyArea = value;
            }

        }

        [DataMember]
        public int BuildingDaysLeft { get; set; }

        public int BuildingDaysLeftText => BuildingDaysLeft * Session.Parameters.DayInTurn;

        [DataMember]
        public int BuildingFacility { get; set; }

        [DataMember]
        public int UpgradingFacilityId { get; set; } = -1;

        public bool IsUpgradingFacility => BuildingFacility >= 0 && UpgradingFacilityId >= 0;

        public int CaptiveCount => Captives.Count;

        public int ChangeCapitalCost => Session.Parameters.ChangeCapitalCost * AreaCount;

        [DataMember]
        public int Commerce { get; set; }

        /// <summary>
        /// 商业最大值
        /// </summary>
        public int CommerceCeiling
        {
            get
            {
                if (!_architectureKind.HasCommerce) return 0;
                double units = GetCeilingGuimoUnits(HasCommerceSpecialty || IsMetropolisOrCore);
                return (int)Math.Round(_architectureKind.CommerceBase + _architectureKind.CommerceUnit * units) + this.IncrementOfCommerceCeiling;
            }
        }

        public string CommerceString => $"{Commerce}/{CommerceCeiling}";

        private GameArea contactArea;
        public GameArea ContactArea
        {
            get
            {
                return contactArea ??= ArchitectureArea.GetContactArea();
            }
            set
            {
                contactArea = value;
            }
        }

        public int ConvincePersonFund => (int)(Session.Parameters.ConvincePersonCost * RateOfConvincePerson);

        public int ConvincePersonMaxCount
        {
            get
            {
                if (this.ConvincePersonFund == 0) return int.MaxValue;
                return (this.Fund / this.ConvincePersonFund);
            }
        }

        public float CurrentRateOfInternal
        {
            get
            {
                var tierCfg = OfficeTierConfig;
                float mayorRate = 0f;
                float leaderRate = 0f;
                float deputyRate = 0f;

                var effGov = EffectiveGovernor;
                if (effGov != null)
                {
                    float baseGov = ((float)effGov.Politics / 100f + (float)effGov.Intelligence / 100f) / 2f;
                    float ramp = GovernorOnDutyFactor;
                    float rankMult = GetGovernorRankEfficiencyMultiplier(effGov);
                    mayorRate = baseGov * ramp * tierCfg.InternalRateScale * rankMult;
                }

                if (this.CivilDeputy != null && this.CivilDeputy.Status != PersonStatus.Captive)
                {
                    float baseDep = ((float)this.CivilDeputy.Politics / 100f + (float)this.CivilDeputy.Intelligence / 100f) / 2f;
                    deputyRate = baseDep * Math.Max(0.25f, CivilDeputyOnDutyFactor) * CityOfficeSettings.CivilDeputy.InternalRateMax;
                }

                if (this.BelongedFaction != null && this.BelongedFaction.Leader != null && this.BelongedFaction.Leader.Status != PersonStatus.Captive)
                {
                    leaderRate = (((float)this.BelongedFaction.Leader.Politics / 100f + (float)this.BelongedFaction.Leader.Intelligence / 100f) / 2f) * 0.15f;
                }

                GetStateGovernorAura(out float stateInternalAura, out _, out _, out _);
                GetCommanderyControlInfo(this.BelongedFaction, out _, out _, out _, out float cmdCtrlFactor);
                float cmdInternalBonus = CityOfficeSettings.StateControl.CommanderyFullInternalBonus * cmdCtrlFactor;

                float total = this.RateOfpublic + this.DayRateIncrementOfInternal + mayorRate + deputyRate + leaderRate + stateInternalAura + cmdInternalBonus;
                if (IsMissingRequiredGovernor)
                {
                    total *= tierCfg.NoGovernorInternalMultiplier;
                }
                return Math.Max(0.15f, total);
            }
        }

        public float CurrentSurplusRate => surplusRate;

        public int DestroyArchitectureFund
        {
            get
            {
                return (int)(Session.Parameters.DestroyArchitectureCost * this.RateOfDestroyArchitecture);
            }
        }

        public int DestroyPersonMaxCount
        {
            get
            {
                if (this.DestroyArchitectureFund == 0) return int.MaxValue;
                return (this.Fund / this.DestroyArchitectureFund);
            }
        }
        [DataMember]
        public int Domination { get; set; }

        /// <summary>
        /// 统治最大值
        /// </summary>
        public int DominationCeiling
        {
            get
            {
                return _architectureKind.HasDomination ? (_architectureKind.DominationBase + (_architectureKind.DominationUnit * (this.JianzhuGuimo - 1)) + this.IncrementOfDominationCeiling) : 0;
            }
        }

        public string DominationString => $"{Domination}/{DominationCeiling}";
        
        [DataMember]
        public int Endurance { get; set; }

        /// <summary>
        /// 耐力最大值
        /// </summary>
        public int EnduranceCeiling
        {
            get
            {
                return _architectureKind.HasEndurance ? ((_architectureKind.EnduranceBase + (_architectureKind.EnduranceUnit * (this.JianzhuGuimo - 1))) + this.IncrementOfEnduranceCeiling) : 0;
            }
        }

        public string EnduranceString => $"{Endurance}/{EnduranceCeiling}";

        public int EnoughFood
        {
            get
            {
                int num = 0;
                foreach (var legion in BelongedFaction?.Legions ?? Enumerable.Empty<Legion>())
                {
                    if (legion.Kind == LegionKind.Defensive)
                    {
                        if (legion == this.DefensiveLegion)
                        {
                            num += legion.FoodCostPerDay * 10;
                        }
                    }
                    else if (legion.Kind == LegionKind.Offensive && legion.PreferredRouteway != null && legion.PreferredRouteway.StartArchitecture == this)
                    {
                        num += legion.FoodCostPerDay * 10;
                    }
                }
                int factor = HasHostileTroopsInView() ? 25 : 10;

                int num2 = this.FoodCostPerDayOfAllMilitaries * factor + num;

                return Math.Max(num2, this.ExpectedGarrisonFood * 3);
            }
        }

        public void ClearPlanFacility()
        {
            this.PlanFacilityKind = null;
            this.PlanFacilityKindID = -1;
            this.PlanUpgradeFacilityId = -1;
        }

        private bool IsPlayerManualArchitecture =>
            this.BelongedFaction != null
            && Session.Current?.Scenario?.IsPlayer(this.BelongedFaction) == true
            && this.BelongedSection?.AIDetail != null
            && !this.BelongedSection.AIDetail.AutoRun;

        public int EnoughFund
        {
            get
            {
                int num = this.FacilityMaintenanceCost * 30;
                num += this.RoutewayActiveCost * 30;
                num += this.InformationDayCost * 15;
                // EnoughFund 仅反映城池日常运转与军费保底线，不再计入 PlanFacilityKind.FundCost，避免规划贵重设施误判“缺钱”导致停招兵、抛粮和锁钱
                bool reserveAIPlans = !this.IsPlayerManualArchitecture;
                num += (reserveAIPlans && this.BelongedFaction != null && this.BelongedFaction.PlanTechniqueArchitecture == this && this.BelongedFaction.PlanTechnique != null)
                    ? this.BelongedFaction.getTechniqueActualFundCost(this.BelongedFaction.PlanTechnique)
                    : 0;
                num += this.PersonCount * this.InternalFundCost * 30;
                num += this.ExpectedGarrisonFund;
                num += this.ExpectedCampaignFund;
                num += this.ExpectedSalary;
                num += this.ExpectedAdminCost;
                num += this.ExpectedTributeExpense;
                return num;
            }
        }

        public bool IsFoodIncomeEnough
        {
            get
            {
                int foodIncome = _architectureKind.HasAgriculture ? this.ExpectedFood : 0;
                return foodIncome >= Math.Max(this.ExpectedGarrisonFood, this.EnoughFood / 8);
            }
        }

        public bool IsFoodIncomeEnoughWithoutAIBonus
        {
            get
            {
                int foodIncome = _architectureKind.HasAgriculture ? this.ExpectedFoodWithoutAIBonus : 0;
                return foodIncome >= Math.Max(this.ExpectedGarrisonFood, this.EnoughFood / 8);
            }
        }

        public bool IsFundIncomeEnough
        {
            get
            {
                int fundIncome = _architectureKind.HasCommerce ? this.ExpectedFund : 0;
                return fundIncome >= this.ExpectedMonthlyFundExpense + this.PersonCount * this.InternalFundCost * 30;
            }
        }

        public bool IsFundIncomeEnoughWithoutAIBonus
        {
            get
            {
                int fundIncome = _architectureKind.HasCommerce ? this.ExpectedFundWithoutAIBonus : 0;
                return fundIncome >= this.ExpectedMonthlyFundExpense + this.PersonCount * this.InternalFundCost * 30;
            }
        }

        /// <summary>
        /// 剥离 AI 资源倍率后的月预期粮草（用于 AI 经济设施需求评估，避免高倍率掩盖基础供粮不足）
        /// </summary>
        public int ExpectedFoodWithoutAIBonus
        {
            get
            {
                float effFoodRate = FactionScaleHelper.GetEffectiveAIFoodRate(this.BelongedFaction);
                if (Session.Current.Scenario.HasAIResourceBonus(this.BelongedSection) && effFoodRate > 1f)
                {
                    return Math.Max(3500, (int)((this.ExpectedFood - 3500) / effFoodRate) + 3500);
                }
                return this.ExpectedFood;
            }
        }

        /// <summary>
        /// 剥离 AI 资源倍率后的月预期资金（用于 AI 维护费负担与经济设施需求评估，避免高倍率稀释维护惩罚）
        /// </summary>
        public int ExpectedFundWithoutAIBonus
        {
            get
            {
                float effFundRate = FactionScaleHelper.GetEffectiveAIFundRate(this.BelongedFaction);
                if (Session.Current.Scenario.HasAIResourceBonus(this.BelongedSection) && effFundRate > 1f)
                {
                    return Math.Max(200, (int)((this.ExpectedFund - 200) / effFundRate) + 200);
                }
                return this.ExpectedFund;
            }
        }
      

        private int ExpectedFoodCache = -1;
        public int ExpectedFood
        {
            get
            {
                if (ExpectedFoodCache > 0)
                {
                    return ExpectedFoodCache;
                }
                // 城池产粮纯由人口、农业开发度、已建设施（如 Lv3 渠田）、实权官与州郡掌控共同决定，不再白送静态定位系数
                // 设施停用期间超出新上限的农业与人口不计入超额产出，防止故意断钱白嫖收益
                int effectiveAgriculture = this.EffectiveAgriculture;
                int effectivePop = (HasDisabledFacilities && this.PopulationCeiling > 0)
                    ? Math.Min(this.Population, this.PopulationCeiling)
                    : this.Population;
                int num = effectiveAgriculture + ((int)((Math.Pow((double)effectivePop, 0.30) * Math.Pow((double)effectiveAgriculture, 0.68)) * 58.0));
                num += this.IncrementOfMonthFood;
                num += (int)(this.RateIncrementOfMonthFood * num);
                float officeFoodBonus = this.GetCityOfficeOutputBonus(isFood: true);
                if (officeFoodBonus > 0.001f)
                {
                    num += (int)(num * officeFoodBonus);
                }
                num = (int)(num * Session.Current.Scenario.Date.GetFoodRateBySeason(Session.Current.Scenario.Date.Season));
                float stateFoodDelta = this.GetEffectiveStateIncomeDelta(out _, out _, out _, out _, out _);
                if (Math.Abs(stateFoodDelta) > 0.001f)
                {
                    num += (int)(num * stateFoodDelta);
                }
                this.GetCommanderyControlInfo(this.BelongedFaction, out _, out _, out _, out float cmdFoodFactor);
                if (cmdFoodFactor > 0.001f)
                {
                    num += (int)(num * CityOfficeSettings.StateControl.CommanderyFullIncomeBonus * cmdFoodFactor);
                }

                if (this.BelongedFaction != null)
                {
                    num = (int)(num * this.BelongedFaction.InternalSurplusRate);
                }
                num = (int)(num * Session.Parameters.FoodRate);
                if (Session.Current.Scenario.HasAIResourceBonus(this.BelongedSection))
                {
                    num = (int)(num * FactionScaleHelper.GetEffectiveAIFoodRate(this.BelongedFaction));
                }
                if (Session.GlobalVariables.MultipleResource)
                {
                    num *= 2;
                }
                num += 3500;
                ExpectedFoodCache = num;
                return num;
            }
        }

        public string ExpectedFoodString
        {
            get
            {
                return (this.ExpectedFood + "/月");
            }
        }

        private int ExpectedFundCache = -1;
        public int ExpectedFund
        {
            get
            {
                if (ExpectedFundCache > 0)
                {
                    return ExpectedFundCache;
                }
                // 城池资金纯由人口、商业开发度、已建设施（如 Lv3 商行）、实权官与州郡掌控共同决定，不再白送静态定位系数
                // 设施停用期间超出新上限的商业与人口不计入超额产出，防止故意断钱白嫖收益
                int effectiveCommerce = this.EffectiveCommerce;
                int effectivePop = (HasDisabledFacilities && this.PopulationCeiling > 0)
                    ? Math.Min(this.Population, this.PopulationCeiling)
                    : this.Population;
                int num = effectiveCommerce + ((int)((Math.Pow((double)effectivePop, 0.42) * Math.Pow((double)effectiveCommerce, 0.54)) * 0.80));
                num += this.IncrementOfMonthFund;
                num += (int)(this.RateIncrementOfMonthFund * num);
                float officeFundBonus = this.GetCityOfficeOutputBonus(isFood: false);
                if (officeFundBonus > 0.001f)
                {
                    num += (int)(num * officeFundBonus);
                }
                float stateFundDelta = this.GetEffectiveStateIncomeDelta(out _, out _, out _, out _, out _);
                if (Math.Abs(stateFundDelta) > 0.001f)
                {
                    num += (int)(num * stateFundDelta);
                }
                this.GetCommanderyControlInfo(this.BelongedFaction, out _, out _, out _, out float cmdFundFactor);
                if (cmdFundFactor > 0.001f)
                {
                    num += (int)(num * CityOfficeSettings.StateControl.CommanderyFullIncomeBonus * cmdFundFactor);
                }
                if (this.BelongedFaction != null)
                {
                    num = (int)(num * this.BelongedFaction.InternalSurplusRate);
                }
                num = (int)(num * Session.Parameters.FundRate);
                if (Session.Current.Scenario.HasAIResourceBonus(this.BelongedSection))
                {
                    num = (int)(num * FactionScaleHelper.GetEffectiveAIFundRate(this.BelongedFaction));
                }
                if (Session.GlobalVariables.MultipleResource)
                {
                    num *= 2;
                }
                num += 200;
                ExpectedFundCache = num;
                return num;
            }
        }

        public string ExpectedFundString
        {
            get
            {
                return (this.ExpectedFund + "/月");
            }
        }

        public int EffectiveAgriculture => Math.Max(0, Math.Min(this.Agriculture, this.AgricultureCeiling));

        public int EffectiveCommerce => Math.Max(0, Math.Min(this.Commerce, this.CommerceCeiling));

        public int EffectiveTechnology => Math.Max(0, Math.Min(this.Technology, this.TechnologyCeiling));

        public int EffectiveDomination => Math.Max(0, Math.Min(this.Domination, this.DominationCeiling));

        public int EffectiveMorale => Math.Max(0, Math.Min(this.Morale, this.MoraleCeiling));

        public int EffectiveEndurance => Math.Max(0, Math.Min(this.Endurance, this.EnduranceCeiling));

        public int FacilityCount => Facilities.Count;
        
        [DataMember]
        public bool FacilityEnabled { get; set; }

        public bool IsFacilityEffectivelyEnabled(Facility facility)
        {
            return facility != null && (facility.Enabled || facility.MaintenanceCost <= 0 || noFundToSustainFacility);
        }

        public int PaidFacilityCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Facilities.Count; i++)
                {
                    if (Facilities[i].MaintenanceCost > 0) count++;
                }
                return count;
            }
        }

        public int DisabledFacilityCount
        {
            get
            {
                if (noFundToSustainFacility) return 0;
                int count = 0;
                for (int i = 0; i < Facilities.Count; i++)
                {
                    if (!Facilities[i].Enabled && Facilities[i].MaintenanceCost > 0) count++;
                }
                return count;
            }
        }

        public bool HasDisabledFacilities => DisabledFacilityCount > 0;

        public int DisabledFacilityMonthlyCost
        {
            get
            {
                if (noFundToSustainFacility) return 0;
                int sum = 0;
                for (int i = 0; i < Facilities.Count; i++)
                {
                    if (!Facilities[i].Enabled && Facilities[i].MaintenanceCost > 0)
                    {
                        sum += Facilities[i].MaintenanceCost * 30;
                    }
                }
                return sum;
            }
        }

        public string FacilityEnabledString
        {
            get
            {
                int disabled = DisabledFacilityCount;
                if (disabled == 0) return StaticMethods.ToMark(true);
                int paid = PaidFacilityCount;
                if (disabled < paid) return $"部分({paid - disabled}/{paid})";
                return StaticMethods.ToMark(false);
            }
        }

        private int GetPrincessDailyMaintenanceCost()
        {
            var princessCount = Session.Current.Scenario.GetPrincessPersonCount(this);
            if (princessCount > 0 && (BelongedFaction == null || !BelongedFaction.IsAlien))
            {
                return princessCount * Session.Parameters.PrincessMaintainenceCost;
            }
            return 0;
        }

        // 设施维持费用
        public int FacilityMaintenanceCost
        {
            get
            {
                int num = 0;
                foreach (Facility facility in Facilities)
                {
                    num += facility.MaintenanceCost;
                }

                // 添加妃子的维持费用
                num += GetPrincessDailyMaintenanceCost();

                return num;
            }
        }

        public string FacilityMaintenanceCostString => $"{FacilityMaintenanceCost * 30}/月";

        /// <summary>
        /// 总设施空间（保留 1 格城原始空间兼容存量存档；二扩普通城仅温和扩容 +1.5 单位，逼出城池定位取舍；名城与都城保有更高容量）
        /// </summary>
        public int FacilityPositionCount
        {
            get
            {
                int unit = _architectureKind.FacilityPositionUnit;
                if (unit <= 0) return 0;
                int guimo = this.JianzhuGuimo;
                int inc = Math.Max(0, this.IncrementOfFacilityPositionCount);
                double guimoFactor;
                if (guimo <= 3)
                {
                    guimoFactor = guimo;
                }
                else if (guimo <= 5)
                {
                    guimoFactor = _architectureKind.Expandable >= 8 ? 4.5 : (IsMetropolisOrCore ? 3.5 : 2.5);
                }
                else
                {
                    guimoFactor = 8.5;
                }
                return Math.Max(unit, (int)Math.Round(unit * (guimoFactor + inc)));
            }
        }
      
        /// <summary>
        /// 剩余设施空间
        /// </summary>
        public int FacilityPositionLeft
        {
            get
            {
                var positionOccupied = 0;

                // 已建完的设施空间
                foreach (var facility in Facilities)
                {
                    positionOccupied += facility.PositionOccupied;
                }

                // 在建或升级中的设施占用空间（原地升级仅计增量空间，避免与原设施重复扣减）
                if (Session.Current.Scenario.GameCommonData.AllFacilityKindLevels.TryGetValue(BuildingFacility, out var facilityLevel))
                {
                    if (UpgradingFacilityId >= 0)
                    {
                        var upgrading = Facilities.FirstOrDefault(x => x.ID == UpgradingFacilityId);
                        if (upgrading != null)
                        {
                            positionOccupied += GetUpgradeExtraSpace(upgrading, facilityLevel);
                        }
                    }
                    else
                    {
                        positionOccupied += GetFacilityPositionDelta(facilityLevel);
                    }
                }

                return FacilityPositionCount - positionOccupied;
            }
        }

        public string FacilityPositionString => $"{FacilityPositionCount - FacilityPositionLeft}/{FacilityPositionCount}";

        public bool FactionAutoRefuse => BelongedFaction?.AutoRefuse ?? false;

        public string FactionInternalSurplusRatePercentString
        {
            get
            {
                if (BelongedFaction != null)
                {
                    return StaticMethods.GetPercentString(BelongedFaction.InternalSurplusRate, 3);
                }

                return "----";
            }
        }

        public string FactionString => BelongedFaction?.Name ?? "----";

        public int FewArmyScale => 10 + 2 * AreaCount;

        [DataMember]
        public int Food { get; set; }

        /// <summary>
        /// 粮草最大值
        /// </summary>
        // 增筑可重复叠加，先用 long 计算，避免粮仓上限溢出为负数。
        public int FoodCeiling => (int)Math.Clamp((long)_architectureKind.FoodMaxUnit * JianzhuGuimo + IncrementOfFoodCeiling, 0L, int.MaxValue);

        public int FoodCostPerDayOfAllMilitaries
        {
            get
            {
                int num = 0;
                foreach (var military in Militaries)
                {
                    num += military.FoodCostPerDay;
                }
                return num;
            }
        }

        public int MaxSupportableTroopScale
        {
            get
            {
                if (Session.GlobalVariables.PopulationRecruitmentLimit && Session.Current.Scenario.GameCommonData.AllMilitaryKinds.TryGetValue(0, out var militaryKind))
                {
                    return Population / (militaryKind.MaxScale / militaryKind.MinScale);
                }
                int cost = this.FoodCostPerDayOfAllMilitaries * 60;
                if (cost < this.FoodCeiling * 0.9)
                {
                    return int.MaxValue;
                }
                return (int)((this.FoodCeiling / (double)cost) * this.ArmyScale);
            }
        }

        public List<Military> GetTransferingMilitaries()
        {
            var result = new List<Military>();

            if (BelongedFaction == null) return result;

            foreach (var military in BelongedFaction.TransferingMilitaries)
            {
                if (military.TargetArchitecture == this)
                {
                    result.Add(military);
                }
            }

            return result;
        }

        public int TransferingMilitariesScale => GetTransferingMilitaries().Sum(x => x.Scales);

        public bool IsTroopExceedsLimit
        {
            get
            {
                if (Session.GlobalVariables.PopulationRecruitmentLimit)
                {
                    return Population < ArmyQuantity + TransferingMilitariesScale;
                }

                return false;
            }
        }

        public int MaxSupportableTroop
        {
            get
            {
                if (Session.GlobalVariables.PopulationRecruitmentLimit && Session.Current.Scenario.GameCommonData.AllMilitaryKinds.TryGetValue(0, out var militaryKind))
                {
                    return Population / militaryKind.MaxScale;
                }
                int cost = this.FoodCostPerDayOfAllMilitaries * 60;
                if (cost < this.FoodCeiling * 0.9)
                {
                    return int.MaxValue;
                }
                return (int)((FoodCeiling / (double)cost) * Militaries.Count);
            }
        }

        public int FoodCostPerDayOfLandMilitaries
        {
            get
            {
                int num = 0;
                foreach (var military in Militaries)
                {
                    if (military.Kind.Type != MilitaryType.Navy)
                    {
                        num += military.FoodCostPerDay;
                    }
                }
                return num;
            }
        }

        public int FoodCostPerDayOfWaterMilitaries
        {
            get
            {
                int num = 0;
                foreach (var military in Militaries)
                {
                    if (military.Kind.Type == MilitaryType.Navy)
                    {
                        num += military.FoodCostPerDay;
                    }
                }
                return num;
            }
        }

        /// <summary>
        /// 超出粮仓容量的露天囤粮数
        /// </summary>
        public int FoodOverflow => Math.Max(0, Food - FoodCeiling);

        /// <summary>
        /// 超仓粮草每回合衰减率（仓内不腐损，仅超仓部分按此比例损耗）
        /// </summary>
        public float FoodReduceDayRate
        {
            get
            {
                return 0.01f * Math.Clamp(this.RateOfFoodReduceRate, 0.1f, 1f);
            }
        }

        /// <summary>
        /// 当前每回合因超仓损失的粮草量（未超仓时为 0）
        /// </summary>
        public int FoodOverflowReducePerTurn
        {
            get
            {
                var overflow = FoodOverflow;
                if (overflow <= 0) return 0;
                return Math.Max(1, (int)Math.Ceiling(overflow * FoodReduceDayRate));
            }
        }

        public string FoodReduceDayRateString
        {
            get
            {
                var loss = FoodOverflowReducePerTurn;
                return loss > 0 ? $"-{loss:#,0}/回合" : "0/回合";
            }
        }
        [DataMember]
        public int Fund { get; set; }

        /// <summary>
        /// 资金参考库容（资金不再按此硬截断，仅作 AI 调度与评估参考）
        /// </summary>
        public int FundCeiling => (int)Math.Clamp((long)_architectureKind.FundMaxUnit * this.JianzhuGuimo + this.IncrementOfFundCeiling, 0L, int.MaxValue);

        public int FundInPack
        {
            get
            {
                var num = 0;
                foreach (var fundPack in FundPacks)
                {
                    num += fundPack.Fund;
                }
                return num;
            }
        }

        public int FoodInPack
        {
            get
            {
                var num = 0;
                foreach (var foodPack in FoodPacks)
                {
                    num += foodPack.Food;
                }
                return num;
            }
        }

        public string FundPackString
        {
            get
            {
                var dayInTurn = Session.Current.Scenario.Parameters.DayInTurn;

                return string.Join("  ", FundPacks.OrderBy(x => x.Days).Select(x => FormatPackItem(x.Fund, x.Days * dayInTurn, x.SourceArchitectureID)));
            }
        }

        public string FoodPackString
        {
            get
            {
                var dayInTurn = Session.Current.Scenario.Parameters.DayInTurn;

                return string.Join("  ", FoodPacks.OrderBy(x => x.Days).Select(x => FormatPackItem(x.Food, x.Days * dayInTurn, x.SourceArchitectureID)));
            }
        }

        private static string FormatPackItem(int amount, int days, int sourceArchitectureId)
        {
            if (sourceArchitectureId >= 0 && Session.Current.Scenario.Architectures.TryGetValue(sourceArchitectureId, out var src))
            {
                return $"{amount:#,0} / {days}天（自{src.Name}）";
            }
            return $"{amount:#,0} / {days}天";
        }

        public int GossipArchitectureFund => (int)(Session.Parameters.GossipArchitectureCost * RateOfGossipArchitecture);

        public int JailBreakArchitectureFund => (int)(Session.Parameters.JailBreakArchitectureCost * RateOfJailBreakArchitecture);

        public int GossipPersonMaxCount
        {
            get
            {
                if (this.GossipArchitectureFund == 0) return int.MaxValue;
                return (this.Fund / this.GossipArchitectureFund);
            }
        }

        public int JailBreakPersonMaxCount
        {
            get
            {
                if (this.JailBreakArchitectureFund == 0) return int.MaxValue;
                return (this.Fund / this.JailBreakArchitectureFund);
            }
        }

        public bool HasBuildingRouteway => Routeways.Any(x => x.Building);

        public bool HasDefensiveLegion => DefensiveLegion != null;

        public bool HasFriendlyDiplomaticRelation => BelongedFaction?.HasFriendlyDiplomaticRelation ?? false;

        private bool HasHirablePerson => GetNoFactionPersons().Any(x => x.IsHirable(BelongedFaction));

        /*
        public bool HasSpy
        {
            get
            {
                return (this.SpyPacks.Count > 0);
            }
        }
        */

        private int HirablePersonCount => GetNoFactionPersons().Count(x => x.IsHirable(BelongedFaction));
        
        [DataMember]
        public bool HireFinished { get; set; }

        public int InstigateArchitectureFund => (int)(Session.Parameters.InstigateArchitectureCost * RateOfInstigateArchitecture);

        public int InstigatePersonMaxCount
        {
            get
            {
                if (this.InstigateArchitectureFund == 0) return int.MaxValue;
                return (this.Fund / this.InstigateArchitectureFund);
            }
        }

        public int InternalFundCost => Session.Parameters.InternalFundCost * AreaCount;

        public bool IsBesideWater
        {
            get
            {
                foreach (var point in ArchitectureArea.GetContactArea().Area)
                {
                    if (!Session.Current.Scenario.PositionOutOfRange(point) && (Session.Current.Scenario.ScenarioMap.MapData[point.X, point.Y] == 6))
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        public bool IsCapital
        {
            get
            {
                return ((this.BelongedFaction != null) && (this.BelongedFaction.Capital == this));
            }
        }

        public bool IsFoodAbundant
        {
            get
            {
                return ((this.Food >= this.FoodCeiling) || (this.Food + this.FoodInPack >= this.AbundantFood));
            }
        }

        public bool IsFoodEnough
        {
            get
            {
                return ((this.Food >= this.FoodCeiling) || (this.Food + this.FoodInPack >= this.EnoughFood));
            }
        }

        public bool IsFoodTwiceAbundant
        {
            get
            {
                return ((this.Food >= this.FoodCeiling) || (this.Food + this.FoodInPack > (this.AbundantFood * 2)));
            }
        }

        public bool IsFundAbundant
        {
            get
            {
                return (long)this.Fund + this.FundInPack >= this.AbundantFund;
            }
        }

        public bool IsFundEnough
        {
            get
            {
                return (long)this.Fund + this.FundInPack >= this.EnoughFund;
            }
        }

        public bool IsImportant => IsCapital || IsStrategicCenter || IsStateAdmin || IsRegionCore || huangdisuozai;

        public bool IsRegionCore => LocationState.LinkedRegion.RegionCore == this;

        public bool IsStateAdmin => LocationState.StateAdmin == this;
        
        [DataMember]
        public bool IsStrategicCenter { get; set; }

        public string IsStrategicCenterString => StaticMethods.ToMark(IsStrategicCenter);

        [DataMember]
        public int KindId { get; set; }

        public string KindString => _architectureKind.Name;

        public int LandArmyScale
        {
            get
            {
                if (BelongedFaction != null)
                {
                    int num = 0;
                    foreach (var military in Militaries)
                    {
                        if (military.Kind.Type != MilitaryType.Navy)
                        {
                            num += military.Scales;
                        }
                    }
                    return num;
                }
                return AreaCount * 5 + Population / 5000;
            }
        }

        public int LargeArmyScale => 40 + 10 * AreaCount;

        public GameArea LongViewArea
        {
            get
            {
                if (!_architectureKind.HasLongView)
                {
                    return this.ViewArea;
                }
                if (this.longViewArea != null)
                {
                    return this.longViewArea;
                }
                return (this.longViewArea = GameArea.GetAreaFromArea(this.ArchitectureArea, this.LongViewDistance, _architectureKind.HasObliqueView, this.BelongedFaction));
            }
            set
            {
                this.longViewArea = value;
            }
        }

        public int LongViewDistance => ViewDistance * 2;

        public int MilitaryCount => Militaries.Count;

        public int EffectiveMilitaryCount
        {
            get
            {
                int num = 0;
                foreach (var military in Militaries)
                {
                    if (!military.IsTransport)
                    {
                        num++;
                    }
                }
                return num;
            }
        }

        /// <summary>
        /// 民心
        /// </summary>
        [DataMember]
        public int Morale { get; set; }

        /// <summary>
        /// 民心最大值
        /// </summary>
        public int MoraleCeiling
        {
            get
            {
                return _architectureKind.HasMorale ? (_architectureKind.MoraleBase + (_architectureKind.MoraleUnit * (this.JianzhuGuimo - 1)) + this.IncrementOfMoraleCeiling) : 0;
            }
        }

        public string MoraleString => $"{Morale}/{MoraleCeiling}";

        public string FrontLineString => StaticMethods.ToMark(FrontLine);

        public int MovingPersonCount => Session.Current.Scenario.GetMovingPersonCount(this);

        public int NoFactionPersonCount => Session.Current.Scenario.GetNoFactionPersonCount(this);

        public int NormalArmyScale => 20 + 5 * AreaCount;

        public double PDRAgricultureFix
        {
            get
            {
                if (this.Agriculture >= ((int)(this.AgricultureCeiling * 0.6)))
                {
                    return 2E-05;
                }
                if (this.Agriculture < ((int)(this.AgricultureCeiling * 0.3)))
                {
                    return -2E-05;
                }
                return 0.0;
            }
        }

        public double PDRCommerceFix
        {
            get
            {
                if (this.Commerce >= ((int)(this.CommerceCeiling * 0.6)))
                {
                    return 2E-05;
                }
                if (this.Commerce < ((int)(this.CommerceCeiling * 0.3)))
                {
                    return -2E-05;
                }
                return 0.0;
            }
        }

        public double PDRDominationFix
        {
            get
            {
                if (this.Domination >= ((int)(this.DominationCeiling * 0.8)))
                {
                    return 2E-05;
                }
                if (this.Domination < ((int)(this.DominationCeiling * 0.2)))
                {
                    return -0.0001;
                }
                if (this.Domination < ((int)(this.DominationCeiling * 0.5)))
                {
                    return -2E-05;
                }
                return 0.0;
            }
        }

        public double PDRMoraleFix
        {
            get
            {
                if (this.Morale >= ((int)(this.MoraleCeiling * 0.6)))
                {
                    return 2E-05;
                }
                if (this.Morale < ((int)(this.MoraleCeiling * 0.1)))
                {
                    return -0.0001;
                }
                if (this.Morale < ((int)(this.MoraleCeiling * 0.3)))
                {
                    return -2E-05;
                }
                return 0.0;
            }
        }

        public int PersonCount => Session.Current.Scenario.GetPersonCount(this);

        /// <summary>
        /// 人口
        /// </summary>
        [DataMember]
        public int Population { get; set; }

        public int PopulationCeiling
        {
            get
            {
                return (int)((_architectureKind.PopulationBase + (_architectureKind.PopulationUnit * (this.JianzhuGuimo - 1))) * (1 + this.RateIncrementOfPopulationCeiling));
            }
        }

        /// <summary>
        /// 经边际递减与上限收敛后的设施/特性人口增长加成（超过 6e-5 部分折算 40%，封顶 11e-5）
        /// </summary>
        public double EffectiveFacilityPopulationDevelopRate
        {
            get
            {
                double raw = this.RateIncrementOfPopulationDevelop;
                if (raw <= 0.00006) return raw;
                return Math.Min(0.00011, 0.00006 + (raw - 0.00006) * 0.4);
            }
        }

        public double PopulationDevelopingRate
        {
            get
            {
                double num = Math.Round((double)(((((Session.Parameters.DefaultPopulationDevelopingRate + this.PDRAgricultureFix) + this.PDRCommerceFix) + this.PDRDominationFix) + this.PDRMoraleFix) + this.EffectiveFacilityPopulationDevelopRate), 6);
                if (!((this.RecentlyHit <= 0) || this.DayAvoidInfluenceByBattle))
                {
                    num += -0.00030000000000000003;
                }

                return num * Session.Parameters.PopulationDevelopingRate;
            }
        }

        public double PopulationDevelopingRateString
        {
            get
            {
                return Math.Round((double)(this.PopulationDevelopingRate / 0.0001), 3);
            }
        }

        public Point Position => ArchitectureArea.TopLeft;

        public int RecruitmentPopulationBoundary
        {
            get
            {
                // return (_architectureKind.PopulationBoundary * this.AreaCount);
                return (_architectureKind.PopulationBoundary);
            }
        }

        public string RegionEffectString
        {
            get
            {
                if ((this.LocationState.LinkedRegion.RegionCore != null) && this.LocationState.LinkedRegion.RegionCore.RegionCoreEffectAvail())
                {
                    if (this.LocationState.LinkedRegion.RegionCore.IsFriendlyWithoutTruce(this.BelongedFaction))
                    {
                        return "正面";
                    }
                    if (this.LocationState.LinkedRegion.RegionCore.IsHostile(this.BelongedFaction))
                    {
                        return "负面";
                    }
                }
                return "----";
            }
        }

        public string RegionString => LocationState.LinkedRegionString;

        public int RewardPersonFund
        {
            get
            {
                return (int)(Session.Parameters.RewardPersonCost * this.RateOfRewardPerson);
            }
        }

        public int RewardPersonMaxCount
        {
            get
            {
                if (this.RewardPersonFund == 0) return int.MaxValue;
                return (this.Fund / this.RewardPersonFund);
            }
        }

        public int RoutewayActiveCost => Routeways.Sum(x => x.LastActivePoint?.ActiveFundCost ?? 0);

        public string RoutewayActiveCostString => $"{RoutewayActiveCost * 30}/月";

        public string SectionString => BelongedSection?.Name ?? "----";
        
        public bool ShowNumber
        {
            get
            {
                return this.showNumber;
            }
            set
            {
                this.showNumber = value;
                if (!value && this.IncrementNumberList != null && this.DecrementNumberList != null)
                {
                    this.IncrementNumberList.Clear();
                    this.DecrementNumberList.Clear();
                }
            }
        }

        /*
        public int SpyArchitectureFund
        {
            get
            {
                return (int)(Session.Parameters.SendSpyCost * this.RateOfSpyArchitecture);
            }
        }

        public int SpyPersonMaxCount
        {
            get
            {
                if (this.SpyArchitectureFund == 0) return int.MaxValue;
                return (this.Fund / this.SpyArchitectureFund);
            }
        }
        */

        public string StateEffectString
        {
            get
            {
                float delta = GetEffectiveStateIncomeDelta(out int owned, out int total, out float ctrl, out _, out bool hostile);
                if (Math.Abs(delta) < 0.005f) return "----";
                int pct = (int)Math.Round(delta * 100f);
                if (!hostile)
                {
                    return owned >= total && total > 0 ? $"全州+{pct}%" : $"正面+{pct}%({owned}/{total}城)";
                }
                return $"敌制{pct}%({owned}/{total}城)";
            }
        }

        public string StateString => LocationState.Name;

        /// <summary>
        /// 科技
        /// </summary>
        [DataMember]
        public int Technology { get; set; }

        /// <summary>
        /// 辖区影响力（百分比），由TerritoryCalculator更新，0表示尚未计算
        /// </summary>
        public int TerritoryInfluence { get; set; }

        /// <summary>
        /// 技术最大值
        /// </summary>
        public int TechnologyCeiling
        {
            get
            {
                if (!_architectureKind.HasTechnology) return 0;
                double units = GetCeilingGuimoUnits(HasTechSpecialty || IsMetropolisOrCore);
                return (int)Math.Round(_architectureKind.TechnologyBase + _architectureKind.TechnologyUnit * units) + this.IncrementOfTechnologyCeiling;
            }
        }

        public string TechnologyString => $"{Technology}/{TechnologyCeiling}";

        public PlatformTexture Texture => _architectureKind.Texture;

        public int TransferFoodArchitectureCount
        {
            get
            {
                var num = 0;
                foreach (Architecture architecture in BelongedFaction.Architectures)
                {
                    if (architecture != this && architecture.TransferFoodArchitecture == this)
                    {
                        num++;
                    }
                }

                return num;
            }
        }

        public int UnitPopulation => Population / AreaCount;
        

        public bool ValueWater
        {
            get
            {
                return (_architectureKind.HasHarbor || this.TroopershipAvailable);
            }
        }

        public int VeryFewArmyScale
        {
            get
            {
                return (5 + this.AreaCount);
            }
        }

        public GameArea ViewArea
        {
            get
            {
                if (viewArea == null)
                {
                    var hasOblique = _architectureKind?.HasObliqueView ?? false;

                    viewArea = GameArea.GetAreaFromArea(this.ArchitectureArea, this.ViewDistance, hasOblique, this.BelongedFaction);
                }

                return viewArea;
            }
            set
            {
                this.viewArea = value;
            }
        }

        public int ViewDistance
        {
            get
            {
                return _architectureKind.ViewDistance + (this.AreaCount / _architectureKind.ViewDistanceIncrementDivisor) + this.IncrementOfViewRadius;
            }
        }

        public int WaterArmyScale
        {
            get
            {
                if (BelongedFaction != null)
                {
                    int num = 0;
                    foreach (var military in Militaries)
                    {
                        if (military.Kind.Type == MilitaryType.Navy && !military.IsTransport)
                        {
                            num += military.Scales;
                        }
                        else if (ValueWater)
                        {
                            num += military.Quantity / 0x7d0;
                        }
                    }
                    return num;
                }
                return ((this.AreaCount * 5) + ((this.Population / 0x2710) / 2));
            }
        }

        private class AILinkProcedureDetail
        {
            public Architecture A;
            public int Level;
            public List<Architecture> Path = new List<Architecture>();

            public AILinkProcedureDetail(int level, Architecture a, List<Architecture> path)
            {
                this.Level = level;
                this.A = a;
                foreach (Architecture architecture in path)
                {
                    this.Path.Add(architecture);
                }
            }
        }
        /*
        public FreeText jianzhubiaoti
        {
            get;
            set;
        }
        */
        //[DataMember]
        public qizi jianzhuqizi { get; set; }

        [DataMember]
        public bool youzainan { get; set; }

        public string zainanming => youzainan ? zainan.DisasterKind.Name : "——";

        public string zainanshengyutianshu => youzainan ? (zainan.shengyutianshu * Session.Parameters.DayInTurn).ToString() : "——";

        public bool kezhenzai()
        {
            return youzainan && Fund > 0 && Food > 0 && HasPerson();
        }

        public bool kenafei()
        {
            if (BelongedFaction != null && !BelongedFaction.hougongValid) return false;

            bool enable = GetFemaleWarriors().Count > 0 
                && (Fund >= Session.Parameters.NafeiCost || BelongedFaction.IsAlien) 
                && (Meinvkongjian > GetConcubines().Count || BelongedFaction.IsAlien)
                && Persons.Contains(BelongedFaction.Leader);

            return enable;
        }

        public bool kejinhougong()
        {
            var enable = GetNotPregnantConcubines().Count != 0 
                && Persons.Contains(BelongedFaction.Leader) 
                && !BelongedFaction.Leader.huaiyun;

            return enable;
        }


        public int ExpandFund()
        {
            if (this.JianzhuGuimo == 1)
            {
                return this.HasAnyEconomicOrMilitarySpecialty ? 100000 : 150000;
            }
            else if (this.JianzhuGuimo >= 4)
            {
                return 200000;
            }
            else
            {
                return 0;
            }
        }
        public List<Point> ExpandPoint()
        {
            List<Point> xinjiadedian = new List<Point>();
            if (this.JianzhuGuimo == 1)
            {

                if (!Setting.Current.MOD.Contains("Qinghuai")) 
                {
                    xinjiadedian.Add(new Point(zhongxindian.X - 1, zhongxindian.Y));
                    xinjiadedian.Add(new Point(zhongxindian.X + 1, zhongxindian.Y));
                    xinjiadedian.Add(new Point(zhongxindian.X, zhongxindian.Y - 1));
                    xinjiadedian.Add(new Point(zhongxindian.X, zhongxindian.Y + 1));
                }
                else
                {
                    xinjiadedian.Add(new Point(this.zhongxindian.X + 1, this.zhongxindian.Y + 1));
                    xinjiadedian.Add(new Point(this.zhongxindian.X + 1, this.zhongxindian.Y));
                    xinjiadedian.Add(new Point(this.zhongxindian.X, this.zhongxindian.Y + 1));

                }

            }
            else if(this.JianzhuGuimo == 4)
            {
                xinjiadedian.Add(new Point(this.zhongxindian.X, this.zhongxindian.Y - 1));
                xinjiadedian.Add(new Point(this.zhongxindian.X - 1, this.zhongxindian.Y - 1));
                xinjiadedian.Add(new Point(this.zhongxindian.X - 1, this.zhongxindian.Y + 1));
                xinjiadedian.Add(new Point(this.zhongxindian.X - 1, this.zhongxindian.Y));
                xinjiadedian.Add(new Point(this.zhongxindian.X + 1, this.zhongxindian.Y - 1));               
            }
            else if (this.JianzhuGuimo == 5)
            {

                xinjiadedian.Add(new Point(zhongxindian.X - 2, zhongxindian.Y));
                xinjiadedian.Add(new Point(zhongxindian.X + 2, zhongxindian.Y));
                xinjiadedian.Add(new Point(zhongxindian.X, zhongxindian.Y - 2));
                xinjiadedian.Add(new Point(zhongxindian.X, zhongxindian.Y + 2));
                xinjiadedian.Add(new Point(zhongxindian.X - 1, zhongxindian.Y - 1));
                xinjiadedian.Add(new Point(zhongxindian.X - 1, zhongxindian.Y + 1));
                xinjiadedian.Add(new Point(zhongxindian.X + 1, zhongxindian.Y - 1));
                xinjiadedian.Add(new Point(zhongxindian.X + 1, zhongxindian.Y + 1));
            }
            else
            {
                return null;
            }
            return xinjiadedian;
        }

        public bool ExpandAvail()
        {
            if (this.Fund < this.ExpandFund()) return false;
            return CanExpandExceptFund();
        }

        public void Expand()
        {
            this.Fund -= this.ExpandFund();
            foreach (Point point in this.ExpandPoint())
            {
                this.ArchitectureArea.AddPoint(point);
            }


            ContactArea = ArchitectureArea.GetContactArea();
            this.ViewArea = GameArea.GetAreaFromArea(this.ArchitectureArea, this.ViewDistance, _architectureKind.HasObliqueView, this.BelongedFaction);
            this.LongViewArea = GameArea.GetAreaFromArea(this.ArchitectureArea, this.LongViewDistance, _architectureKind.HasObliqueView, this.BelongedFaction);
            this.BaseFoodSurplyArea = this.LongViewArea;

            foreach (Point point in this.ArchitectureArea.Area)
            {
                Session.Current.Scenario.MapTileData[point.X, point.Y].TileArchitecture = this;
                Session.Current.Scenario.MapTileData[point.X, point.Y].OwnerArchitecture = this;
            }

            Session.Current.Scenario.SetMapTileArchitecture(this);

            this.ViewArea = null;
            this.LongViewArea = null;
            if (!Session.Current.Scenario.Preparing)
            {
                foreach (var architecture2 in Session.Current.Scenario.Architectures.Values)
                {
                    architecture2.RefreshViewArea();
                }

                foreach (var troop in Session.Current.Scenario.Troops.Values)
                {
                    troop.RefreshViewArchitectureRelatedArea();
                }
            }
            if (this.AutoRefillFoodInLongViewArea)
            {
                foreach (Point point in this.LongViewArea.Area)
                {
                    if (!Session.Current.Scenario.PositionOutOfRange(point))
                    {
                        Session.Current.Scenario.MapTileData[point.X, point.Y].AddSupplyingArchitecture(this);
                    }
                }
            }
            this.BelongedFaction.AddArchitectureKnownData(this);
        }

        public List<Person> GetNotPregnantConcubines()
        {
            var result = new List<Person>();
            var leader = BelongedFaction?.Leader;
            if (leader == null) return result;

            foreach (var person in GetConcubines())
            {
                if (!person.faxianhuaiyun 
                    && leader.isLegalFeiZiExcludeAge(person) 
                    && person.ArrivingDays <= 0)
                {
                    result.Add(person);
                }
                    
            }

            foreach (var person in GetNvGuans())
            {
                if (!person.faxianhuaiyun 
                    && leader.isLegalFeiZi(person) 
                    && person.Spouse == leader 
                    && person.ArrivingDays <= 0)
                {
                    result.Add(person);
                }
                    
            }

            return result;
        }

        public List<Person> GetMovableConcubines()
        {
            var result = new List<Person>();

            foreach (var person in GetConcubines())
            {
                if (person.ArrivingDays <= 0)
                {
                    result.Add(person);
                }
            }

            return result;
        }

        /*
        private bool younvxingwujiang()
        {
            foreach (Person person in this.Persons)
            {
                if (person.Sex != person.BelongedFaction.Leader.Sex)
                {
                    return true;
                }
            }
            return false;
        }
        */

        /// <summary>
        /// 女性武将
        /// </summary>
        /// <returns></returns>
        public List<Person> GetFemaleWarriors()
        {
            var result = new List<Person>();

            foreach (Person person in Persons)
            {
                if (person.ArrivingDays > 0 || person.IsFactionLeader) continue;

                if (BelongedFaction.Leader.isLegalFeiZi(person, true) || (BelongedFaction.IsAlien && BelongedFaction.Leader.isLegalFeiZiExcludeAge(person)))
                {
                    result.Add(person);
                }
            }

            foreach (var captive in Captives)
            {
                var person = captive.CaptivePerson;

                if (person.ArrivingDays > 0 || person.IsFactionLeader) continue;

                if (BelongedFaction.Leader.isLegalFeiZiExcludeAge(person))
                {
                    result.Add(person);
                }
            }

            return result;
        }

        /// <summary>
        /// 可流放或处死的人物
        /// </summary>
        /// <returns></returns>
        public List<Person> CanKilledPersons()
        {
            var result = new List<Person>();
            
            foreach (Person person in Persons)
            {
                if (person.ID != BelongedFaction.LeaderID)
                {
                    result.Add(person);
                }
            }

            return result;
        }

        public List<Person> CanKilledCaptives()
        {
            var result = new List<Person>();

            foreach (Captive captive in Captives)
            {
                result.Add(captive.CaptivePerson);
            }

            return result;
        }

        public bool PrincessChangeLeader(bool byOccupy, Faction capturer, Person p)
        {
            bool result = false;
            if (p.Spouse != null)
            {
                if (p.Spouse.Spouse == p)
                {
                    p.Spouse.Spouse = null;
                }
                p.Spouse = null;
            }
            if (capturer.Leader.isLegalFeiZiExcludeAge(p) && capturer.hougongValid)
             {
                if (byOccupy)
                {
                    Session.Current.Scenario.YearTable.addChangeFactionPrincessEntry(Session.Current.Scenario.Date, p, capturer);
                }
                if (p.Spouse != null && this.BelongedFaction != null)
                {
                    p.Spouse.AddHated(this.BelongedFaction.Leader, -200 * p.Spouse.PersonalLoyalty * p.Spouse.PersonalLoyalty);
                }
                result = true;
             }
             else
             {
                p.Status = PersonStatus.Normal;
                p.StripIneligibleOfficesForFaction(capturer);
                if (byOccupy)
                {
                    Session.Current.Scenario.YearTable.addOutOfPrincessEntry(Session.Current.Scenario.Date, p, capturer);
                }
                else
                {
                    Session.Current.Scenario.YearTable.addOutOfPrincessByLeaderDeathEntry(Session.Current.Scenario.Date, p, capturer);
                }
            }
            return result;
        }

        public int Meinvkongjian => Facilities.Sum(x => x.rongna);

        public string meinvkongjianzifu => $"{GetConcubines().Count}/{Meinvkongjian}";

        public bool CanRemoveFacility(Facility facility)
        {
            if (facility.IsDemolishable || facility.ID == UpgradingFacilityId) return false;
            // 兼容未绑定 UpgradingFacilityId 的原地升级：正在作为唯一前置设施升级时禁止拆除
            if (UpgradingFacilityId < 0
                && Session.Current.Scenario.GameCommonData.AllFacilityKindLevels.TryGetValue(BuildingFacility, out var buildingLevel)
                && buildingLevel.IsUpgrade
                && buildingLevel.KindId == facility.KindID
                && buildingLevel.Level - 1 == facility.Level
                && Facilities.Count(f => f.KindID == facility.KindID && f.Level == facility.Level) <= 1)
            {
                return false;
            }
            // if (this.Meinvkongjian - GetConcubines().Count < f.Kind.rongna && this.BelongedFaction != null && !this.BelongedFaction.IsAlien) return false;
            return true;
        }

        /// <summary>
        /// 获取可拆除设施列表
        /// </summary>
        /// <returns></returns>
        public List<Facility> GetCanRemoveFacilities() => Facilities.Where(CanRemoveFacility).ToList();

        /// <summary>
        /// 是否有可拆除的设施（ContextMenuData.xml中“拆除”菜单项按此方法名反射调用，不可改名）
        /// </summary>
        public bool HaskechaichuFacility() => Facilities.Any(CanRemoveFacility);

        /// <summary>
        /// 获取设施列表
        /// </summary>
        /// <returns></returns>
        public List<Facility> GetFacilityList() => Facilities;

        public List<Person> GetPregnantConcubines()
        {
            var result = new List<Person>();

            foreach (var person in GetConcubines())
            {
                if (person.huaiyun)
                {
                    result.Add(person);
                }
            }

            return result;
        }

        /// <summary>
        /// 皇帝所在
        /// </summary>
        [DataMember]
        public bool huangdisuozai { get; set; }

        public bool kejingongzijin()
        {
            return Session.Current.Scenario.Date.Month == 3 && Session.Current.Scenario.youhuangdi() && Fund > 0;
        }

        public bool KillPersonAvail()
        {
            var leaderCount = Persons.Contains(BelongedFaction.Leader) ? 1 : 0;

            return PersonCount - leaderCount > 0;
        }

        public bool kejingongliangcao()
        {
            return Session.Current.Scenario.Date.Month == 3 && Session.Current.Scenario.youhuangdi() && Food > 0;
        }

        /// <summary>
        /// 中心点
        /// </summary>
        public Point zhongxindian
        {
            get
            {
                int xzonghe = 0;
                int yzonghe = 0;
                int xpingjunzhi;
                int ypingjunzhi;
                foreach (Point p in this.ArchitectureArea.Area)
                {
                    xzonghe += p.X;
                    yzonghe += p.Y;
                }
                xpingjunzhi = xzonghe / this.JianzhuGuimo;
                ypingjunzhi = yzonghe / this.JianzhuGuimo;
                foreach (Point p in this.ArchitectureArea.Area)
                {
                    if (p.X == xpingjunzhi && p.Y == ypingjunzhi)
                    {
                        return p;
                    }
                }
                return this.ArchitectureArea.Area[0];
            }
        }

        /// <summary>
        /// 顶点
        /// </summary>
        public Point dingdian
        {
            get
            {
                Point zuishangmiandedian = this.ArchitectureArea.Area[0];
                foreach (Point p in this.ArchitectureArea.Area)
                {
                    if (p.Y < zuishangmiandedian.Y)
                    {
                        zuishangmiandedian = p;
                    }
                }

                if (_architectureKind != null && _architectureKind.ID == 2)  //如果是关隘
                {
                    if (this.JianzhuGuimo == 1)
                    {
                        return zuishangmiandedian;
                    }
                    if (this.ArchitectureArea.Area[0].X == this.ArchitectureArea.Area[1].X)
                    {
                        return zuishangmiandedian;
                    }
                    else
                    {
                        return this.zhongxindian;
                    }

                }

                return zuishangmiandedian;
            }
        }

        public int IdlingPersonCount
        {
            get
            {
                int result = 0;
                foreach (Person person in this.Persons)
                {
                    if (person.WorkKind == ArchitectureWorkKind.无)
                    {
                        result++;
                    }
                }
                return result;
            }
        }

        public String yocelanPersonString => $"{IdlingPersonCount}/{PersonCount}";

        private Person mayor = null;

        /// <summary>
        /// 县令
        /// </summary>
        public Person Mayor
        {
            get
            {
                if (MayorID == -1) return null;

                if (mayor == null)
                {
                    mayor = Session.Current.Scenario.AllPersons.GetValueOrDefault(MayorID);
                }

                if (mayor != null && BelongedFaction != null && 
                    (mayor == BelongedFaction.Leader 
                    || !mayor.Alive 
                    || !mayor.Available 
                    || mayor.BelongedFaction != BelongedFaction 
                    || mayor.BelongedFaction == null 
                    || (mayor.LocationArchitecture != this && mayor.LocationTroop == null)))
                {
                    Mayor = null;
                }

                return mayor;
            }
            set
            {
                if (value != null)
                {
                    ClearOfficerFromDeputies(value);
                }
                mayor = value;
                MayorID = value?.ID ?? -1;
                MayorOnDutyDays = 0;
                ExpectedFoodCache = -1;
                ExpectedFundCache = -1;
            }
        }

        /// <summary>
        /// 县令Id
        /// </summary>
        [DataMember]
        public int MayorID { get; set; }

        public string MayorName => Mayor?.Name ?? "----";

        public Person Advisor
        {
            get
            {
                var sorted = GetPersonsExcludeNvGuan();

                if (sorted.Count == 0) return null;

                sorted.Sort((a, b) => b.Intelligence.CompareTo(a.Intelligence));

                var cropped = new List<Person>();
                foreach (var person in sorted)
                {
                    if (person.Intelligence >= 70)
                    {
                        cropped.Add(person);
                    }
                }

                if (cropped.Count == 0) return null;

                return cropped[GameObject.Random(cropped.Count / 5)];
            }
        }

        private int MeiXunlianHaoDeBianduiShu()
        {
            var num = 0;
            foreach (Military military in Militaries)
            {
                if (military.Morale < military.MoraleCeiling || military.Combativity < military.CombativityCeiling)
                {
                    num++;
                }
            }
            return num;
        }

        public List<Architecture> ArchitectureListWithoutSelf()
        {
            var result = new List<Architecture>();
            foreach (var architecture in Session.Current.Scenario.Architectures.Values)
            {
                if (architecture != this)
                {
                    result.Add(architecture);
                }
            }

            return result;
        }

        public void AddInformation(Information information)
        {
            Informations.Add(information);
            information.BelongedArchitecture = this;
        }

        public void RemoveInformation(Information information)
        {
            Informations.Remove(information);
            information.BelongedArchitecture = null;
        }

        public delegate void MilitaryCreate(Architecture architecture, Military military);

        [StructLayout(LayoutKind.Sequential)]
        private struct RoutewayProcedureDetail
        {
            public Architecture Start;
            public float PreviousRate;
            public RoutewayProcedureDetail(Architecture a, float rate)
            {
                this.Start = a;
                this.PreviousRate = rate;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct WorkRate
        {
            public float rate;
            public ArchitectureWorkKind workKind;
            public WorkRate(float r, ArchitectureWorkKind k)
            {
                this.rate = r;
                this.workKind = k;
            }
        }

        public class WorkRateList
        {
            public List<Architecture.WorkRate> RateList = new List<Architecture.WorkRate>();

            public void AddWorkRate(Architecture.WorkRate wr)
            {
                for (int i = 0; i < this.RateList.Count; i++)
                {
                    if (wr.rate <= this.RateList[i].rate)
                    {
                        this.RateList.Insert(i, wr);
                        return;
                    }
                }
                this.RateList.Add(wr);
            }

            public int Count => RateList.Count;
        }

        public float InfluenceKindValue(int id)
        {
            float result = 0;
            foreach (var influence in Session.Current.Scenario.GameCommonData.AllInfluences.Values)
            {
                if (influence.KindId == id)
                {
                    foreach (ApplyArchitecture j in influence.ApplyArchitectures)
                    {
                        if (j.arch == this)
                        {
                            result += influence.GetFloatParam();
                        }
                    }
                }
            }
            return result;
        }

        public Person GetMaxFightingForcePerson()
        {
            int temp = 0;
            Person person = new Person();
            foreach (var p in GetPersonsExcludeNvGuan())
            {
                if(p.FightingForce>temp)
                {
                    person = p;
                }
            }
            return person;
        }

        /**
         *  public float CommandTrainingFacilityRate { get; set; }
        public float StrengthTrainingFacilityRate { get; set; }
        public float IntelligenceTrainingFacilityRate { get; set; }
        public float PoliticsTrainingFacilityRate { get; set; }
        public float GlamourTrainingFacilityRate { get; set; }
        public float InfantryTrainingFacilityRate { get; set; }
        public float CavalryTrainingFacilityRate { get; set; }
        public float BowmanTrainingFacilityRate { get; set; }
        public float NavalTrainingFacilityRate { get; set; }
        public float SiegeTrainingFacilityRate { get; set; }
*/
        public void FacilityTrainCommand(Person p)
        {
            if (CommandTrainingFacilityRate > 0 && p.Fund >= Session.Parameters.TrainAbilityCost)
            {
                p.Fund -= Session.Parameters.TrainAbilityCost;
                p.Tiredness += Session.Parameters.TrainAbilityTiredness;
                p.CommandExperience += (int) (Session.Parameters.TrainAbilityAmount * CommandTrainingFacilityRate * GameObject.Random(90, 110) / 100f);
            }
        }

        public void FacilityTrainStrength(Person p)
        {
            if (StrengthTrainingFacilityRate > 0 && p.Fund >= Session.Parameters.TrainAbilityCost)
            {
                p.Fund -= Session.Parameters.TrainAbilityCost;
                p.Tiredness += Session.Parameters.TrainAbilityTiredness;
                p.StrengthExperience += (int)(Session.Parameters.TrainAbilityAmount * StrengthTrainingFacilityRate * GameObject.Random(90, 110) / 100f);
            }
        }

        public void FacilityTrainIntelligence(Person p)
        {
            if (IntelligenceTrainingFacilityRate > 0 && p.Fund >= Session.Parameters.TrainAbilityCost)
            {
                p.Fund -= Session.Parameters.TrainAbilityCost;
                p.Tiredness += Session.Parameters.TrainAbilityTiredness;
                p.IntelligenceExperience += (int)(Session.Parameters.TrainAbilityAmount * IntelligenceTrainingFacilityRate * GameObject.Random(90, 110) / 100f);
            }
        }

        public void FacilityTrainPolitics(Person p)
        {
            if (PoliticsTrainingFacilityRate > 0 && p.Fund >= Session.Parameters.TrainAbilityCost)
            {
                p.Fund -= Session.Parameters.TrainAbilityCost;
                p.Tiredness += Session.Parameters.TrainAbilityTiredness;
                p.PoliticsExperience += (int)(Session.Parameters.TrainAbilityAmount * PoliticsTrainingFacilityRate * GameObject.Random(90, 110) / 100f);
            }
        }

        public void FacilityTrainGlamour(Person p)
        {
            if (GlamourTrainingFacilityRate > 0 && p.Fund >= Session.Parameters.TrainAbilityCost)
            {
                p.Fund -= Session.Parameters.TrainAbilityCost;
                p.Tiredness += Session.Parameters.TrainAbilityTiredness;
                p.GlamourExperience += (int)(Session.Parameters.TrainAbilityAmount * GlamourTrainingFacilityRate * GameObject.Random(90, 110) / 100f);
            }
        }

        public void FacilityTrainInfantry(Person p)
        {
            if (InfantryTrainingFacilityRate > 0 && p.Fund >= Session.Parameters.TrainAbilityCost)
            {
                p.Fund -= Session.Parameters.TrainAbilityCost;
                p.Tiredness += Session.Parameters.TrainAbilityTiredness;
                p.BubingExperience += (int)(Session.Parameters.TrainAbilityAmount * InfantryTrainingFacilityRate * GameObject.Random(90, 110) / 100f);
            }
        }

        public void FacilityTrainCavalry(Person p)
        {
            if (CavalryTrainingFacilityRate > 0 && p.Fund >= Session.Parameters.TrainAbilityCost)
            {
                p.Fund -= Session.Parameters.TrainAbilityCost;
                p.Tiredness += Session.Parameters.TrainAbilityTiredness;
                p.QibingExperience += (int)(Session.Parameters.TrainAbilityAmount * CavalryTrainingFacilityRate * GameObject.Random(90, 110) / 100f);
            }
        }

        public void FacilityTrainBowman(Person p)
        {
            if (BowmanTrainingFacilityRate > 0 && p.Fund >= Session.Parameters.TrainAbilityCost)
            {
                p.Fund -= Session.Parameters.TrainAbilityCost;
                p.Tiredness += Session.Parameters.TrainAbilityTiredness;
                p.NubingExperience += (int)(Session.Parameters.TrainAbilityAmount * BowmanTrainingFacilityRate * GameObject.Random(90, 110) / 100f);
            }
        }

        public void FacilityTrainSiege(Person p)
        {
            if (SiegeTrainingFacilityRate > 0 && p.Fund >= Session.Parameters.TrainAbilityCost)
            {
                p.Fund -= Session.Parameters.TrainAbilityCost;
                p.Tiredness += Session.Parameters.TrainAbilityTiredness;
                p.QixieExperience += (int)(Session.Parameters.TrainAbilityAmount * SiegeTrainingFacilityRate * GameObject.Random(90, 110) / 100f);
            }
        }

        public void FacilityTrainNaval(Person p)
        {
            if (NavalTrainingFacilityRate > 0 && p.Fund >= Session.Parameters.TrainAbilityCost)
            {
                p.Fund -= Session.Parameters.TrainAbilityCost;
                p.Tiredness += Session.Parameters.TrainAbilityTiredness;
                p.ShuijunExperience += (int)(Session.Parameters.TrainAbilityAmount * NavalTrainingFacilityRate * GameObject.Random(90, 110) / 100f);
            }
        }

        public void GoToPub(Person p)
        {
            if (HasPub())
            {
                int pubCost = GetPubCost();
                if (p.Fund < pubCost) return;
                p.Fund -= pubCost;

                p.GlamourExperience += GameObject.Random(20, 30);

                var candidates = new List<Person>();
                foreach (Person person in Persons)
                {
                    candidates.Add(person);
                }
                candidates.AddRange(GetNoFactionPersons());

                var dict = new Dictionary<Person, float>();
                foreach (Person q in candidates)
                {
                    if (q == p) break;
                    dict[q] = Person.GetIdealAttraction(q, p);
                }
                dict.SortByDictValueDesc();
                
                int invited = 0;
                var invitees = new List<Person>();
                foreach (Person p2 in candidates)
                {
                    if (GameObject.GetChance(p2.GetRelation(p) / 60 + 10))
                    {
                        p.AdjustRelation(p2, 3, 0);
                        p2.AdjustRelation(p, 3, 0);
                        invited++;
                        invitees.Add(p2);
                        if (invited > 3) break;
                    }
                }

                // 宴请事件
                eventManager.Publish(new EntertainEvent(p, invitees));
            }
        }

        private const int FacilityTreasureCraftMonthlyChance = 5;   // 每座宝物设施每月打造概率（5%，偏稀缺）
        private const int FacilityTreasureCostMultiplier = 4;       // 城池打造费用倍率（按宝物设定基准费×4，避免低买高卖刷钱）
        private const int FacilityTreasureBaseSafetyFund = 20000;   // 城池打造宝物最低资金安全线
        private const int FacilityTreasureFrontlineBuffer = 10000;  // 临敌前线城池额外资金安全线
        private const int LeaderCraftedTreasureCap = 6;             // 君主宝库未分配打造宝物上限
        private const int FactionCraftedTreasureMinCap = 6;         // 全势力打造宝物总量下限
        private const int FactionCraftedTreasureMaxCap = 24;        // 全势力打造宝物总量上限
        private const int CraftedTreasureMaxInfluences = 3;         // 打造宝物最多词条数

        public List<Facility> GetAvailableCreateTreasureFacilities()
        {
            const int kindId = 3530;
            var result = new List<Facility>();

            foreach (var facility in Facilities)
            {
                if (!IsFacilityEffectivelyEnabled(facility))
                {
                    continue;
                }

                foreach (var influence in facility.Influences)
                {
                    if (influence.KindId == kindId)
                    {
                        result.Add(facility);
                        break;
                    }
                }
            }

            return result;
        }

        private static int GetFacilityTreasureCraftCost(TreasureCreationSetting setting)
        {
            return Math.Max(4000, setting.Cost * FacilityTreasureCostMultiplier);
        }

        private int GetTreasureCraftSafetyFund()
        {
            int safetyFund = Math.Max(FacilityTreasureBaseSafetyFund, EnoughFund + ExpectedSalary * 3);
            if (withoutTruceFrontline)
            {
                safetyFund += FacilityTreasureFrontlineBuffer;
            }
            return safetyFund;
        }

        private static int CountFactionCraftedTreasures(Faction faction)
        {
            int count = 0;
            foreach (var treasure in Session.Current.Scenario.Treasures.Values)
            {
                if (treasure.Durability > 0 && treasure.BelongedPerson != null && treasure.BelongedPerson.BelongedFaction == faction)
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>
        /// 月度宝物设施打造判定：多城独立判定，受城池资金安全线、君主未分配库存上限与全势力总量上限控制；
        /// 打造费用由城池资金扣除，成品带耐久损耗并归入君主宝库（势力宝物）。
        /// </summary>
        private void TryCraftTreasureByFacilities()
        {
            if (BelongedFaction == null || BelongedFaction.Leader == null || !BelongedFaction.Leader.Alive || BelongedFaction.IsAlien)
            {
                return;
            }

            var facilities = GetAvailableCreateTreasureFacilities();
            if (facilities.Count == 0)
            {
                return;
            }

            int safetyFund = GetTreasureCraftSafetyFund();
            if (Fund <= safetyFund)
            {
                return;
            }

            var leader = BelongedFaction.Leader;
            int leaderCraftedCount = 0;
            foreach (var t in leader.Treasures)
            {
                if (t.Durability > 0)
                {
                    leaderCraftedCount++;
                }
            }
            if (leaderCraftedCount >= LeaderCraftedTreasureCap)
            {
                return;
            }

            int factionCraftedCap = Math.Clamp(BelongedFaction.PersonCount / 3, FactionCraftedTreasureMinCap, FactionCraftedTreasureMaxCap);
            if (CountFactionCraftedTreasures(BelongedFaction) >= factionCraftedCap)
            {
                return;
            }

            // 同城每座宝物设施各自独立掷概率，但每城每月最多产出一件
            foreach (var facility in StaticMethods.GetRandomList(facilities))
            {
                if (!GameObject.GetChance(FacilityTreasureCraftMonthlyChance))
                {
                    continue;
                }

                if (CraftTreasureFromFacility(facility, safetyFund))
                {
                    return;
                }
            }
        }

        private bool CraftTreasureFromFacility(Facility facility, int safetyFund)
        {
            var leader = BelongedFaction.Leader;
            var candidates = new HashSet<TreasureCreationSetting>();

            foreach (var influence in facility.Influences)
            {
                if (influence.KindId == 3530
                    && Session.Current.Scenario.GameCommonData.AllTreasureCreationSettings.TryGetValue(influence.GetIntParam(), out var setting))
                {
                    if (Fund >= safetyFund + GetFacilityTreasureCraftCost(setting))
                    {
                        candidates.Add(setting);
                    }
                }
            }

            if (candidates.Count == 0)
            {
                return false;
            }

            // 优先打造君主宝库中持有最少的宝物组，避免重复堆叠同一类别
            int minOwnedInGroup = int.MaxValue;
            var preferred = new List<TreasureCreationSetting>();
            foreach (var setting in candidates)
            {
                int owned = 0;
                foreach (var t in leader.Treasures)
                {
                    if (t.Durability > 0 && t.TreasureGroup == setting.TreasureGroup)
                    {
                        owned++;
                    }
                }

                if (owned < minOwnedInGroup)
                {
                    minOwnedInGroup = owned;
                    preferred.Clear();
                    preferred.Add(setting);
                }
                else if (owned == minOwnedInGroup)
                {
                    preferred.Add(setting);
                }
            }

            var selectedSetting = preferred[GameObject.Random(preferred.Count)];
            int craftCost = GetFacilityTreasureCraftCost(selectedSetting);
            DecreaseFund(craftCost);

            var treasure = new Treasure();
            treasure.TreasureGroup = selectedSetting.TreasureGroup;
            treasure.AppearYear = Session.Current.Scenario.Date.Year;
            treasure.Available = true;

            int maxInfluences = Math.Min(CraftedTreasureMaxInfluences, selectedSetting.EligibleInfluenceIDs?.Count ?? 0);
            if (maxInfluences > 0)
            {
                int attempts = 0;
                do
                {
                    var randomIndex = GameObject.Random(selectedSetting.EligibleInfluenceIDs.Count);
                    var influenceId = selectedSetting.EligibleInfluenceIDs[randomIndex];

                    if (Session.Current.Scenario.GameCommonData.AllInfluences.TryGetValue(influenceId, out var influence))
                    {
                        treasure.Influences.TryAdd(influenceId, influence);
                    }
                    attempts++;
                } while (treasure.Influences.Count < maxInfluences && attempts < maxInfluences * 2 && GameObject.GetChance(45));
            }
            treasure.InfluencesString = StaticMethods.SaveIdToString(treasure.Influences.Values);

            if (selectedSetting.PicIDs != null && selectedSetting.PicIDs.Count > 0)
            {
                treasure.Pic = selectedSetting.PicIDs[GameObject.Random(selectedSetting.PicIDs.Count)];
            }

            // 卖价为 Worth * 1000，确保低于城池打造费用，防止倒卖刷钱
            int baseWorth = Math.Max(4, craftCost / 2000);
            int maxWorth = Math.Max(baseWorth, craftCost / 1000 - 2);
            treasure.Worth = Math.Min(maxWorth, baseWorth + Math.Max(0, treasure.Influences.Count - 1));

            // 保留约 4.5~5.5 年的耐久损耗
            treasure.Durability = GameObject.Random(360) + 1620;

            treasure.Name = Name + selectedSetting.Name;
            treasure.Description = $"【打造】{selectedSetting.Name} {treasure.AppearYear}年由{Name}{facility.Name}打造。";
            treasure.ID = Session.Current.Scenario.Treasures.GetNewId();

            Session.Current.Scenario.Treasures.Add(treasure.ID, treasure);
            leader.ReceiveTreasure(treasure);
            eventManager.Publish(new FacilityCraftedTreasureEvent(this, facility, treasure));
            return true;
        }

        #region 宝物

        /// <summary>
        /// 势力内是否有宝物
        /// </summary>
        /// <returns></returns>
        public bool FactionHasTreasure()
        {
            if (this.BelongedFaction != null)
            {
                foreach (Person person in this.BelongedFaction.Persons)
                {
                    if (person.TreasureCount > 0)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// 建筑内是否有宝物
        /// </summary>
        /// <returns></returns>
        public bool HasTreasure()
        {
            foreach (var person in GetAllPersons())
            {
                if (person.TreasureCount > 0)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 建筑内是否有可授予的宝物
        /// </summary>
        /// <returns></returns>
        public bool HasTreasureToAward()
        {
            if ((this.BelongedFaction != null) && (this.BelongedFaction.Leader != null))
            {
                if (this.BelongedFaction.PersonCount <= 1)
                {
                    return false;
                }
                return this.BelongedFaction.Leader.TreasureCount > 0;
            }
            return false;
        }

        /// <summary>
        /// 建筑内是否有可没收的宝物
        /// </summary>
        /// <returns></returns>
        public bool HasTreasureToConfiscate()
        {
            if (BelongedFaction != null && BelongedFaction.Leader != null)
            {
                return BelongedFaction.GetAllTreasuresExceptLeader().Count > 0;
            }
            
            return false;
        }

        /// <summary>
        /// 获取君主宝物列表
        /// </summary>
        /// <returns></returns>
        public List<Treasure> GetTreasureListOfLeader()
        {
            var result = new List<Treasure>();

            if (BelongedFaction != null)
            {
                result = BelongedFaction.Leader.Treasures;
            }

            return result;
        }

        /// <summary>
        /// 获取建筑内所有宝物
        /// </summary>
        /// <returns></returns>
        public List<Treasure> GetAllTreasureInArchitecture()
        {
            var result = new List<Treasure>();

            foreach (var person in GetAllPersons())
            {
                result.AddRange(person.Treasures);
            }

            return result;
        }

        /// <summary>
        /// 获取建筑内所有宝物（君主除外）
        /// </summary>
        /// <returns></returns>
        public List<Treasure> GetAllTreasureInArchitectureExceptLeader()
        {
            var result = new List<Treasure>();

            if (BelongedFaction == null) return result;

            foreach (Person person in Persons)
            {
                if (person != BelongedFaction.Leader)
                {
                    result.AddRange(person.Treasures);
                }
            }

            return result;
        }

        /// <summary>
        /// 获取势力内所有宝物
        /// </summary>
        /// <returns></returns>
        public List<Treasure> GetAllTreasureInFaction()
        {
            var result = new List<Treasure>();

            if (BelongedFaction != null)
            {
                foreach (Person person in BelongedFaction.Persons)
                {
                    result.AddRange(person.Treasures);
                }
            }

            return result;
        }

        public bool HasPub()
        {
            var kindId = 3520;

            foreach (var facility in Facilities)
            {
                foreach (var influence in facility.Influences)
                {
                    if (influence.KindId == kindId) return true;
                }
            }

            return false;
        }

        public int GetPubCost()
        {
            var kindId = 3520;
            var cost = int.MaxValue;

            foreach (var facility in Facilities)
            {
                foreach (var influence in facility.Influences)
                {
                    if (influence.KindId != kindId) continue;

                    var thisCost = influence.GetIntParam();

                    cost = Math.Min(thisCost, cost);
                }
            }

            return cost;
        }

        #endregion
    }
}
