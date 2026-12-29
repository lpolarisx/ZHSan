using GameGlobal;
using GameObjects.Animations;
using GameObjects.Influences;
using GameObjects.Conditions;
using GameObjects.MapDetail;
using GameObjects.PersonDetail;
using GameObjects.TroopDetail;
using GameObjects.FactionDetail;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Diagnostics;
using System.Runtime.Serialization;
using GameManager;
using Platforms;
using System.Linq;
using GameEnums;
using Extensions;
using GameDatas;
using GameEvents;

namespace GameObjects
{
    [DataContract]
    public class Troop : GameObject
    {
        private EventManager eventManager = EventManager.Instance;

        public void Init()
        {
            eventManager = EventManager.Instance;

            weizhixulie = new int[] { 0, 1, -1, 2, -2, 3, -3, 4 };

            ArchitectureDamageList = new List<ArchitectureDamage>();

            AreaStratagemTroops = new();

            EnterList = new();

            EventInfluences = new();

            moveFrameIndex = 0;

            moveStayCount = 0;

            pathFinder = new TroopPathFinder(this);

            simplepathFinder = new TierPathFinder();

            TroopDamageList = new List<TroopDamage>();

            friendlyTroopsInView = new();
            hostileTroopsInView = new();

            persons = new();

            InfluencesApplying = new List<Influence>();

            Stunts = new();

            BaseRateOfQibingDamage = 1;

            DecrementNumberList = new CombatNumberItemList(CombatNumberDirection.下);
            IncrementNumberList = new CombatNumberItemList(CombatNumberDirection.下);

            DefenceRateOnSubdueBubing = 1;
            DefenceRateOnSubdueNubing = 1;
            DefenceRateOnSubdueQibing = 1;
            DefenceRateOnSubdueQixie = 1;
            DefenceRateOnSubdueShuijun = 1;

            OffenceRateOnSubdueBubing = 1;
            OffenceRateOnSubdueNubing = 1;
            OffenceRateOnSubdueQibing = 1;
            OffenceRateOnSubdueQixie = 1;
            OffenceRateOnSubdueShuijun = 1;

            MoraleChangeRateOnOutOfFood = 1;

            MultipleOfArmyExperience = 1;
            MultipleOfCombatTechniquePoint = 1;
            MultipleOfDefenceOnArchitecture = 1;
            MultipleOfLeaderExperience = 1;
            MultipleOfStratagemTechniquePoint = 1;

            RateOfBoost = 1;
            RateOfCriticalArchitectureDamage = 1;
            RateOfCriticalDamageReceived = 1;
            RateOfDefence = 1;
            RateOfFireDamage = 1;
            RateOfFireProtection = 1;
            RateOfGongxin = 1;
            RateOfInjuryOnCriticalStrike = 1;
            RateOfMovability = 1;
            RateOfOffence = 1;
            RateOfQibingDamage = 1;

            StuntArchitectureDamageRate = 1;

            TempRateOfDefence = 1;
            TempRateOfOffence = 1;

            attackInjuryRate = 1;

            targetTroop = Session.Current.Scenario.Troops.GetValueOrDefault(targetTroopID);
            targetArchitecture = Session.Current.Scenario.Architectures.GetValueOrDefault(targetArchitectureID);
        }

        private int[] weizhixulie = { 0, 1, -1, 2, -2, 3, -3, 4 };
        private int weizhijishu = 0;
        private int yuanmubiaofangxiang = 0;
        private int chongshemubiaofangxiang = 0;

        [DataMember]
        public bool chongshemubiaoweizhibiaoji { get; set; }

        [DataMember]
        public Point minglingweizhi { get; set; }

        private TroopAction action;
        private int antiCriticalStrikeChance;
        private int antiStratagemChanceIncrement;

        private List<ArchitectureDamage> ArchitectureDamageList = new List<ArchitectureDamage>();

        public int AreaAttackRadius;
        public int AreaStratagemRadius;

        public List<Troop> AreaStratagemTroops { get; set; } = new();

        private Military army;

        public int AroundAttackRadius;
        public bool AttackAllOffenceArea;
        public int AttackDecrementOfCombativity;

        public List<Troop> AttackedTroopList = new();

        public bool AttackEveryAround;
        public bool AttackStarted;
        private int avoidSurroundedChance;
        public Person BackupArmyLeader;
        public int BackupArmyLeaderExperience;
        public int BackupArmyLeaderID;
        public int BaseAreaAttackRadius;
        public int BaseAroundAttackRadius;
        public bool BaseAttackAllOffenceArea;
        public bool BaseAttackEveryAround;
        public int BaseChanceOfOnFire;
        public int BaseDefenceConsidered = 0;
        public bool BaseNoAccidentalInjury;
        public bool BaseNoCounterAttack;
        public bool BasePierceAttack;
        public float BaseRateOfQibingDamage = 1f;
        private GameArea baseViewArea = null;
        public Faction BelongedFaction = null;
        public Legion BelongedLegion;
        public bool CanAttackAfterRout;
        private bool usedExtraAttackAfterRoutThisTurn;
        private bool inCurrentQueueTurn;
        private bool actedThisTurn;
        public int ChanceDecrementOfCriticalStrike;
        public int ChanceDecrementOfCriticalStrikeByViewArea;
        public int ChanceDecrementOfCriticalStrikeInViewArea;
        public int ChanceDecrementOfStratagem;
        public int ChanceDecrementOfStratagemByViewArea;
        public int ChanceDecrementOfStratagemInViewArea;
        public int ChanceIncrementOfChaosAfterCriticalStrike;
        public int ChanceIncrementOfChaosAfterStratagem;
        public int ChanceIncrementOfCriticalStrike;
        public int ChanceIncrementOfCriticalStrikeByViewArea;
        public int ChanceIncrementOfCriticalStrikeInViewArea;
        public int ChanceIncrementOfStratagem;
        public int ChanceIncrementOfStratagemByViewArea;
        public int ChanceIncrementOfStratagemInViewArea;
        public int ChanceOfBlockArrowAttack;
        public int ChanceOfBlockAttack;
        public int ChanceOfChaosAttack;
        public int ChanceOfDoubleDamage;
        public int ChanceOfFixDefenceAttack;
        public int ChanceOfHalfDamage;
        public int ChanceOfMustCriticalStrike;
        public int ChanceOfOnFire;
        public int ChanceOfTrippleDamage;
        private int chaosAfterCriticalStrikeChance;
        private int chaosAfterStratagemSuccessChance;
        private int chaosAfterSurroundAttackChance;
        public bool ChaosLastOneDay;
        public int CombativityDecrementOnPower;
        public int CombativityDecrementPerDayByViewArea;
        public int CombativityDecrementPerDayInViewArea;
        public int CombativityIncrementPerDayByViewArea;
        public int CombativityIncrementPerDayInViewArea;
        public bool CombativityNoChanceAfterAttacked;
        public bool CombatMethodApplied;

        public Dictionary<int, CombatMethod> CombatMethods { get; set; } = new();

        public string CombatMethodsString { get; set; }

        private GameArea contactArea = null;

        public int ContactFriendlyTroopCount;
        public int ContactHostileTroopCount;
        public bool ContactingWillArchitecture;

        public int CounterAttackDecrementOfCombativity;
        public int CriticalChanceIncrementOfCliff;
        public int CriticalChanceIncrementOfDesert;
        public int CriticalChanceIncrementOfForrest;
        public int CriticalChanceIncrementOfGrassland;
        public int CriticalChanceIncrementOfMarsh;
        public int CriticalChanceIncrementOfMountain;
        public int CriticalChanceIncrementOfPlain;
        public int CriticalChanceIncrementOfRidge;
        private int CriticalChanceIncrementOfTerrain = 0;
        public int CriticalChanceIncrementOfWasteland;
        public int CriticalChanceIncrementOfWater;
        private int criticalStrikeChance;
        private CombatMethod currentCombatMethod;
        //private Person CurrentDestinationChallengePerson;
        private Person CurrentDestinationControversyPerson;
        public OutburstKind CurrentOutburstKind;
        private List<Point> CurrentPath;
        //private Person CurrentSourceChallengePerson;
        private Person CurrentSourceControversyPerson;
        private Stratagem currentStratagem;

        [DataMember]
        public int CurrentStuntIDString { get; set; }

        public Stunt CurrentStunt;
        private int currentTileAnimationIndex;
        [DataMember]
        public TileAnimationKind CurrentTileAnimationKind { get; set; } = TileAnimationKind.无;
        private int currentTileStayIndex;
        private int currentTroopAnimationIndex;
        private int currentTroopStayIndex;
        public bool LoyaltyNoChange;
        public CombatNumberItemList DecrementNumberList = new CombatNumberItemList(CombatNumberDirection.下);
        public int DecrementOfCliffAdaptability;
        public int DecrementOfCombatMethodCombativityConsuming;
        public int DecrementOfDesertAdaptability;
        public int DecrementOfForrestAdaptability;
        public int DecrementOfGrasslandAdaptability;
        public int DecrementOfMarshAdaptability;
        public int DecrementOfMountainAdaptability;
        public int DecrementOfPlainAdaptability;
        public int DecrementOfRidgeAdaptability;
        public int DecrementOfStratagemCombativityConsuming;
        public int DecrementOfWastelandAdaptability;
        public int DecrementOfWaterAdaptability;
        public int DecrementPerDayOfCombativity;
        private int defence;
        public int DefenceConsidered = 0;
        public bool DefenceNoChangeOnChaos;
        public float DefenceRateDecrementByViewArea;
        public float DefenceRateDecrementInViewArea;
        public float DefenceRateIncrementByViewArea;
        public float DefenceRateIncrementInViewArea;
        public float DefenceRateOnSubdueBubing = 1f;
        public float DefenceRateOnSubdueNubing = 1f;
        public float DefenceRateOnSubdueQibing = 1f;
        public float DefenceRateOnSubdueQixie = 1f;
        public float DefenceRateOnSubdueShuijun = 1f;
        private Point destination;

        [DataMember]
        public bool Destroyed { get; set; }
        private double DistanceToWillArchitecture;

        public int DominationDecrementOfCriticalStrike;

        [DataMember]
        public TroopEffect Effect { get; set; }
        private int effectTileAnimationIndex;
        private int effectTileStayIndex;
        public bool EnableOneAdaptablility;
        public List<Architecture> EnterList = new();

        [DataMember]
        public string EventInfluencesString { get; set; }

        public List<Influence> EventInfluences = new();

        internal Dictionary<int, int> LastTroopEventDay { get; } = new();
        internal int LastAnyTroopEventDay { get; set; } = int.MinValue;

        [DataMember]
        public List<Point> FirstTierPath { get; set; }

        [DataMember]
        public FriendlyActionKind FriendlyAction = FriendlyActionKind.Ignore;
        [DataMember]
        public bool HasPath { get; set; }
        private bool HasSupply;
        [DataMember]
        public bool HasToDoCombatAction { get; set; }

        public bool HighLevelInformationOnInvestigate;
        public bool HighLevelInformationOnScout;
        [DataMember]
        public HostileActionKind HostileAction { get; set; } = HostileActionKind.EvadeEffect;

        public bool ImmunityOfCaptive;
        public bool ImmunityOfDieInBattle;
        public float IncrementDefenceRate; //名声防御加成系数
        public CombatNumberItemList IncrementNumberList = new CombatNumberItemList(CombatNumberDirection.上);

        public int IncrementOfAvoidSurroundedChance;
        public int IncrementOfRumourDay;
        public int IncrementOfAttractDay;
        public int IncrementOfChaosAfterSurroundAttackChance;
        public int IncrementOfChaosDay;
        public float IncrementOffenceRate; //名声攻击加成系数
        public int IncrementOfInjuryRate;
        public int IncrementOfInvestigateRadius;
        public int IncrementOfMovability;
        public int IncrementOfRationDays;
        public int IncrementOfStratagemRadius;
        public int IncrementPerDayOfCombativity;
        public bool InevitableAttractOnLowerIntelligence;
        public bool InevitableRumourOnLowerIntelligence;
        public bool InevitableChaosOnWaylay;
        public bool InevitableGongxinOnLowerIntelligence;
        public bool InevitableHuogongOnLowerIntelligence;
        public bool InevitableRaoluanOnLowerIntelligence;
        public bool InevitableStratagemOnLowerIntelligence;
        public float InjuryRecoveryPerDayRate;
        public bool InvincibleAttract;
        public bool InvincibleRumour;
        public bool InvincibleGongxin;
        public bool InvincibleHuogong;
        public bool InvincibleRaoluan;
        public bool InvincibleStratagemFromLowerIntelligence;

        public Person Leader = null;

        public bool LowerLevelInformationWhileInvestigated;

        public float MoraleChangeRateOnOutOfFood = 1f;
        public int MoraleDecrementOfCriticalStrike;
        public int MoraleDecrementOnPrestige;
        public int MoraleDownOfAttack;
        public bool MoraleNoChanceAfterAttacked;
        public int MovabilityLeft;
        [DataMember]
        public List<Point> MoveAnimationFrames { get; set; } = new List<Point>();
        private int moveFrameIndex = 0;
        private int moveStayCount = 0;
        public float MultipleOfArmyExperience = 1;
        public float MultipleOfCombatTechniquePoint = 1;
        public float MultipleOfDefenceOnArchitecture = 1;
        public float MultipleOfLeaderExperience = 1;
        public float MultipleOfStratagemTechniquePoint = 1;
        public bool NeverBeIntoChaos;
        public bool NeverBeIntoChaosWhileWaylay;
        public bool NoAccidentalInjury;
        public bool NoCounterAttack;
        public bool NotAfraidOfFire;

        private int offence;
        private GameArea offenceArea = null;
        private bool OffenceOnlyBeforeMoveFlag;
        public float OffenceRateDecrementByViewArea;
        public float OffenceRateDecrementInViewArea;
        public float OffenceRateIncrementByViewArea;
        public float OffenceRateIncrementInViewArea;
        public float OffenceRateOnSubdueBubing = 1f;
        public float OffenceRateOnSubdueNubing = 1f;
        public float OffenceRateOnSubdueQibing = 1f;
        public float OffenceRateOnSubdueQixie = 1f;
        public float OffenceRateOnSubdueShuijun = 1f;
        public bool OffencingWillArchitecture;
        public bool OnlyBeDetectedByHighLevelInformation;

        public Architecture OrientationArchitecture;
        [DataMember]
        public Point OrientationPosition { get; set; }

        public Troop OrientationTroop;
        public Troop StratagemTargetTroop;
        public Troop DeepChaosTargetTroop;
        [DataMember]
        public int OutburstDefenceMultiple { get; set; } = 1;
        [DataMember]
        public bool OutburstNeverBeIntoChaos { get; set; }
        [DataMember]
        public int OutburstOffenceMultiple { get; set; } = 1;
        [DataMember]
        public bool OutburstPreventCriticalStrike { get; set; }

        public TroopPathFinder pathFinder;

        public bool PierceAttack;
        private Point position;
        private TroopPreAction preAction;
        [DataMember]
        public Point PreviousPosition { get; set; }
        public bool ProhibitAllAction;
        public bool ProhibitCombatMethod;
        public bool ProhibitStratagem;
        [DataMember]
        public bool QueueEnded { get; set; }
        public float RateIncrementOfRateOnWater = 0f;
        public float RateIncrementOfTerrainRateOnCliff = 0f;
        public float RateIncrementOfTerrainRateOnDesert = 0f;
        public float RateIncrementOfTerrainRateOnForrest = 0f;
        public float RateIncrementOfTerrainRateOnGrassland = 0f;
        public float RateIncrementOfTerrainRateOnMarsh = 0f;
        public float RateIncrementOfTerrainRateOnMountain = 0f;
        public float RateIncrementOfTerrainRateOnPlain = 0f;
        public float RateIncrementOfTerrainRateOnRidge = 0f;
        public float RateIncrementOfTerrainRateOnWasteland = 0f;
        public float RateIncrementOfTerrainRateOnWater = 0f;
        public float RateOfBoost = 1f;
        public float RateOfCriticalArchitectureDamage = 1f;
        public float RateOfCriticalDamageReceived = 1f;
        public float RateOfDefence = 1f;
        public float RateOfFireDamage = 1f;
        public float RateOfFireProtection;
        public float RateOfGongxin = 1f;
        public float RateOfInjuryOnCriticalStrike = 1f;
        public float RateOfMovability = 1f;
        public float RateOfOffence = 1f;
        public float RateOfQibingDamage = 1f;

        private Point realDestination;
        [DataMember]
        public int RecentlyFighting { get; set; }
        public int RoutIncrementOfCombativity;
        public bool ScatteredShootingOblique;
        [DataMember]
        public List<Point> SecondTierPath { get; set; }
        private bool showNumber;
        [DataMember]
        public bool ShowPath { get; set; }
        private TierPathFinder simplepathFinder = new TierPathFinder();
        [DataMember]
        public bool Simulating { get; set; }
        //[DataMember]
        public CombatMethod SimulatingCombatMethod;
        private string SoundFileLocation;

        [DataMember]
        public int StartingArchitectureString { get; set; }

        public Architecture StartingArchitecture;

        [DataMember]
        public TroopStatus TroopStatus
        {
            get
            {
                return status;
            }
            set
            {
                SetStatus(value);
            }
        }

        private TroopStatus status;
        private int statusTileAnimationIndex;
        private int statusTileStayIndex;
        private int stoppedTroopAnimationIndex;
        private int stoppedTroopStayIndex;
        private bool StratagemApplyed;
        private GameArea stratagemArea = null;
        private int stratagemChanceIncrement;
        public float StuntArchitectureDamageRate = 1f;
        public int StuntAttackRadius;
        public bool StuntAvoidSurround;
        public bool StuntCanAttackAfterRout;
        public int StuntDayDecrementOfAttack;
        [DataMember]
        public bool StuntMustSurround { get; set; }
        public bool StuntRecoverFromChaos;

        /// <summary>
        /// 特技
        /// </summary>
        public Dictionary<int, Stunt> Stunts { get; set; } = new();

        private int stuntTileAnimationIndex;
        private int stuntTileStayIndex;
        public bool Surrounding;
        private Architecture targetArchitecture;
        [DataMember]
        private int targetArchitectureID = -1;
        private Troop targetTroop;
        [DataMember]
        private int targetTroopID = -1;
        private Point? TempDestination;
        public float TempRateOfDefence = 1f;
        public float TempRateOfOffence = 1f;
        private float terrainRate = 1f;
        [DataMember]
        public List<Point> ThirdTierPath { get; set; }
        private int troopCommand;
        private List<TroopDamage> TroopDamageList = new List<TroopDamage>();
        private int troopIntelligence;
        private int troopStrength;
        public bool troopChallengeCommand = false;
        public bool ChallengedInThisAttack = false;  //本次攻击已发生过单挑
        private GameArea viewArea = null;

        public int ViewingCliffFriendlyTroopCount;
        public int ViewingCliffHostileTroopCount;
        public int ViewingDesertFriendlyTroopCount;
        public int ViewingDesertHostileTroopCount;
        public int ViewingForestFriendlyTroopCount;
        public int ViewingForestHostileTroopCount;
        public int ViewingFriendlyTroopCount;
        public int ViewingGrasslandFriendlyTroopCount;
        public int ViewingGrasslandHostileTroopCount;
        public int ViewingHostileTroopCount;
        public int ViewingMarshFriendlyTroopCount;
        public int ViewingMarshHostileTroopCount;
        public int ViewingMountainFriendlyTroopCount;
        public int ViewingMountainHostileTroopCount;
        public int ViewingPlainFriendlyTroopCount;
        public int ViewingPlainHostileTroopCount;
        public int ViewingRidgeFriendlyTroopCount;
        public int ViewingRidgeHostileTroopCount;
        public int ViewingWastelandFriendlyTroopCount;
        public int ViewingWastelandHostileTroopCount;
        public int ViewingWaterFriendlyTroopCount;
        public int ViewingWaterHostileTroopCount;
        public bool ViewingWillArchitecture;
        public bool WaitForDeepChaos;
        private int waitForDeepChaosFrameCount;
        public bool WaitOnce = false;
        private Architecture willArchitecture;
        [DataMember]
        private int willArchitectureID = -1;
        private Troop willTroop;
        [DataMember]
        private int willTroopID = -1;

        public bool YesOrNoOfObliqueOffence;
        public bool YesOrNoOfObliqueStratagem;
        public bool YesOrNoOfObliqueView;
        public int stealTreasureRate;
        public float attackInjuryRate = 1;
        public int chanceTirednessStopIncrease;
        public float reduceInjuredOnAttack = 0;
        public float reduceInjuredOnCritical = 0;
        public float StealTroop = 0;
        public float StealInjured = 0;
        public int TirednessIncreaseOnAttack = 0;
        public int TirednessIncreaseOnCritical = 0;
        public int StealFood = 0;

        public int stratagemTirednessIncrease;
        public int stratagemStealTroop;
        public int stratagemStealInjury;
        public int stratagemMoraleDecrease;
        public int stratagemCombativityDecrease;
        public int stratagemTroopDecrease;
        public int stratagemInjuryDecrease;
        public int stratagemLoyaltyDecrease;
        public int stratagemStealFood;

        public int TirednessDecreaseChanceByViewArea;
        public int TirednessDecreaseChanceInViewArea;
        public int TirednessIncreaseChanceByViewArea;
        public int TirednessIncreaseChanceInViewArea;
        public int InjuryRecoverByViewArea;
        public int InjuryRecoverInViewArea;
        public int InjuryLostByViewArea;
        public int InjuryLostInViewArea;
        public int TroopRecoverByViewArea;
        public int TroopRecoverInViewArea;
        public int TroopLostByViewArea;
        public int TroopLostInViewArea;
        public int MoraleIncreaseByViewArea;
        public int MoraleIncreaseInViewArea;
        public int MoraleDecreaseByViewArea;
        public int MoraleDecreaseInViewArea;
        public int ChaosRecoverByViewArea;
        public int ChaosRecoverInViewArea;
        public int ChaosByViewArea;
        public int ChaosInViewArea;

        public float ExperienceRate;

        public int CommandExperienceIncrease { get; set; }
        public int StrengthExperienceIncrease { get; set; }
        public int IntelligenceExperienceIncrease { get; set; }
        public int PoliticsExperienceIncrease { get; set; }
        public int GlamourExperienceIncrease { get; set; }
        public int ReputationIncrease { get; set; }

        public int ViewRangeIncreaseByInfluence { get; set; }
        public int AttackRangeIncreaseByInfluence { get; set; }
        public float InCityOffenseRate { get; set; }
        public int IncrementPerDayOfMorale { get; set; }
        public int IncrementOfStuntDay { get; set; }
        public int IncrementOfSpeed { get; set; }

        public int MovabilityByViewArea;
        public int SpeedByViewArea;

        public int MovabilityIncreaseInViewArea;
        public int MovabilityDecreaseInViewArea;
        public int SpeedIncreaseInViewArea;
        public int SpeedDecreaseInViewArea;

        private List<Troop> friendlyTroopsInView = new();
        private List<Troop> hostileTroopsInView = new();

        [DataMember]
        public bool QuickBattling { get; set; }

        private int tiredness;

        public Troop(TroopConfig config) : this()
        {
            ID = config.Id;
            LeaderIDString = config.LeaderId;
            Controllable = config.Controllable;
            Status = config.Status;
            Direction = config.Direction;
            Auto = config.Auto;
            Food = config.Food;
            StartingArchitectureString = config.StartingArchitectureString;
            PersonsString = config.PersonsString;
            position = config.Position;
            destination = config.Destination;
            realDestination = config.RealDestination;
            FirstTierPath = config.FirstTierPath;
            SecondTierPath = config.SecondTierPath;
            ThirdTierPath = config.ThirdTierPath;
            FirstIndex = config.FirstIndex;
            SecondIndex = config.SecondIndex;
            ThirdIndex = config.ThirdIndex;
            MilitaryID = config.MilitaryID;
            CastDefaultKind = config.CastDefaultKind;
            CastTargetKind = config.CastTargetKind;
            AttackDefaultKind = config.AttackDefaultKind;
            AttackTargetKind = config.AttackTargetKind;
            TargetTroopID = config.TargetTroopID;
            TargetArchitectureID = config.TargetArchitectureID;
            WillTroopID = config.WillTroopID;
            WillArchitectureID = config.WillArchitectureID;
            CurrentCombatMethodID = config.CurrentCombatMethodID;
            CurrentStratagemID = config.CurrentStratagemID;
            SelfCastPosition = config.SelfCastPosition;
            ChaosDayLeft = config.ChaosDayLeft;
            CutRoutewayDays = config.CutRoutewayDays;
            CaptivesString = config.CaptivesString;
            RecentlyFighting = config.RecentlyFighting;
            TechnologyIncrement = config.TechnologyIncrement;
            EventInfluencesString = config.EventInfluencesString;
            CurrentStuntIDString = config.CurrentStuntIDString;
            StuntDayLeft = config.StuntDayLeft;
            zijin = config.Fund;
            mingling = config.Order;
            ManualControl = config.ManualControl;
            ForceTroopTargetId = config.ForceTroopTargetId;
            QuickBattling = config.QuickBattling;
            AllowedStrategems = config.AllowedStrategems;
            captureChance = config.CaptureChance;
            chongshemubiaoweizhibiaoji = config.IsTargetPositionReset;
            CurrentTileAnimationKind = config.CurrentTileAnimationKind;
            Destroyed = config.Destroyed;
            Effect = config.Effect;
            FriendlyAction = config.FriendlyAction;
            HasPath = config.HasPath;
            HasToDoCombatAction = config.HasToDoCombatAction;
            HostileAction = config.HostileAction;
            minglingweizhi = config.OrderPosition;
            Morale = config.Morale;
            MoveAnimationFrames = config.MoveAnimationFrames;
            Moved = config.Moved;
            OperationDone = config.OperationDone;
            OrientationPosition = config.OrientationPosition;
            OutburstDefenceMultiple = config.OutburstDefenceMultiple;
            OutburstNeverBeIntoChaos = config.OutburstNeverBeIntoChaos;
            OutburstOffenceMultiple = config.OutburstOffenceMultiple;
            OutburstPreventCriticalStrike = config.OutburstPreventCriticalStrike;
            PreAction = config.PreAction;
            PreviousPosition = config.PreviousPosition;
            Quantity = config.Quantity;
            QueueEnded = config.QueueEnded;
            ShowPath = config.ShowPath;
            Simulating = config.Simulating;
            StepNotFinished = config.StepNotFinished;
            WaitForDeepChaosFrameCount = config.WaitForDeepChaosFrameCount;
            TroopStatus = config.TroopStatus;
            StuntMustSurround = config.StuntMustSurround;
            // targetArchitectureID = config.targetArchitectureID;
            // targetTroopID = config.targetTroopID;
            // willArchitectureID = config.willArchitectureID;
            // willTroopID = config.willTroopID;
            AutoCombatMethodID = config.AutoCombatMethodID;
            LastCombatMethodID = config.LastCombatMethodID;
            ConstructingKindId = config.ConstructingKindId;
            ConstructDaysLeft = config.ConstructDaysLeft;
            ConstructTotalDays = config.ConstructTotalDays;
            ConstructFundSpent = config.ConstructFundSpent;
        }


        public TroopConfig ToConfig()
        {
            return new TroopConfig
            {
                Id = ID,
                LeaderId = LeaderIDString,
                Controllable = Controllable,
                Status = Status,
                Direction = Direction,
                Auto = Auto,
                Food = Food,
                StartingArchitectureString = StartingArchitectureString,
                PersonsString = PersonsString,
                Position = Position,
                Destination = Destination,
                RealDestination = RealDestination,
                FirstTierPath = FirstTierPath,
                SecondTierPath = SecondTierPath,
                ThirdTierPath = ThirdTierPath,
                FirstIndex = FirstIndex,
                SecondIndex = SecondIndex,
                ThirdIndex = ThirdIndex,
                MilitaryID = MilitaryID,
                CastDefaultKind = CastDefaultKind,
                CastTargetKind = CastTargetKind,
                AttackDefaultKind = AttackDefaultKind,
                AttackTargetKind = AttackTargetKind,
                TargetTroopID = TargetTroopID,
                TargetArchitectureID = TargetArchitectureID,
                WillTroopID = WillTroopID,
                WillArchitectureID = WillArchitectureID,
                CurrentCombatMethodID = CurrentCombatMethodID,
                CurrentStratagemID = CurrentStratagemID,
                SelfCastPosition = SelfCastPosition,
                ChaosDayLeft = ChaosDayLeft,
                CutRoutewayDays = CutRoutewayDays,
                CaptivesString = CaptivesString,
                RecentlyFighting = RecentlyFighting,
                TechnologyIncrement = TechnologyIncrement,
                EventInfluencesString = EventInfluencesString,
                CurrentStuntIDString = CurrentStuntIDString,
                StuntDayLeft = StuntDayLeft,
                Fund = zijin,
                Order = mingling,
                ManualControl = ManualControl,
                ForceTroopTargetId = ForceTroopTargetId,
                QuickBattling = QuickBattling,
                AllowedStrategems = AllowedStrategems,
                CaptureChance = captureChance,
                IsTargetPositionReset = chongshemubiaoweizhibiaoji,
                CurrentTileAnimationKind = CurrentTileAnimationKind,
                Destroyed = Destroyed,
                Effect = Effect,
                FriendlyAction = FriendlyAction,
                HasPath = HasPath,
                HasToDoCombatAction = HasToDoCombatAction,
                HostileAction = HostileAction,
                OrderPosition = minglingweizhi,
                Morale = Morale,
                MoveAnimationFrames = MoveAnimationFrames,
                Moved = Moved,
                OperationDone = OperationDone,
                OrientationPosition = OrientationPosition,
                OutburstDefenceMultiple = OutburstDefenceMultiple,
                OutburstNeverBeIntoChaos = OutburstNeverBeIntoChaos,
                OutburstOffenceMultiple = OutburstOffenceMultiple,
                OutburstPreventCriticalStrike = OutburstPreventCriticalStrike,
                PreAction = PreAction,
                PreviousPosition = PreviousPosition,
                Quantity = Quantity,
                QueueEnded = QueueEnded,
                ShowPath = ShowPath,
                Simulating = Simulating,
                StepNotFinished = StepNotFinished,
                WaitForDeepChaosFrameCount = WaitForDeepChaosFrameCount,
                TroopStatus = TroopStatus,
                StuntMustSurround = StuntMustSurround,
                // targetArchitectureID = targetArchitectureID,
                // targetTroopID = targetTroopID,
                // willArchitectureID = willArchitectureID,
                // willTroopID = willTroopID,
                AutoCombatMethodID = AutoCombatMethodID,
                LastCombatMethodID = LastCombatMethodID,
                ConstructingKindId = ConstructingKindId,
                ConstructDaysLeft = ConstructDaysLeft,
                ConstructTotalDays = ConstructTotalDays,
                ConstructFundSpent = ConstructFundSpent,
            };
        }

        [DataMember]
        public int ConstructingKindId { get; set; } = -1;

        [DataMember]
        public int ConstructDaysLeft { get; set; }

        [DataMember]
        public int ConstructTotalDays { get; set; }

        [DataMember]
        public int ConstructFundSpent { get; set; }

        public bool IsEngineerUnit => Army != null && Army.IsEngineerUnit;

        public bool IsConstructing => ConstructingKindId > 0 && ConstructDaysLeft > 0;

        public bool IsDeployedEngineer => IsEngineerUnit && Army.IsDeployed;

        public string ConstructingKindName =>
            IsConstructing && Session.Current.Scenario.GameCommonData.AllMilitaryKinds.TryGetValue(ConstructingKindId, out var mk)
                ? mk.Name
                : string.Empty;

        public Troop ForceTroopTarget => Session.Current.Scenario.Troops.GetValueOrDefault(ForceTroopTargetId);

        [DataMember]
        public int ForceTroopTargetId { get; set; }

        [DataMember]
        public bool ManualControl { get; set; }

        [DataMember]
        public string PersonsString { get; set; }

        [DataMember]
        public int LeaderIDString { get; set; }

        private List<Person> persons = new();

        [DataMember]
        public List<int> AllowedStrategems { get; set; } = new List<int>();

        [DataMember]
        public int captureChance { get; set; }

        public List<Influence> InfluencesApplying = new List<Influence>();

        public List<Person> Candidates;

        public Troop()
        {
            pathFinder = new TroopPathFinder(this);
            simplepathFinder.OnGetCost += new TierPathFinder.GetCost(simplepathFinder_OnGetCost);
        }

        public List<Person> Persons
        {
            //get
            //{
            //    PersonList result = new PersonList();
            //    foreach (Person i in Session.Current.Scenario.Persons)
            //    {
            //        if (i.Status == PersonStatus.Normal && i.LocationTroop == this)
            //        {
            //            result.Add(i);
            //        }
            //    }
            //    return result;
            //}
            get
            {
                return persons;
            }
        }

        [DataMember]
        public string CaptivesString { get; set; }

        public List<Captive> Captives
        {
            get
            {
                var result = new List<Captive>();
                var captives = Session.Current.Scenario.GetCaptives();

                foreach (var captive in captives)
                {
                    if (captive.LocationTroop == this)
                    {
                        result.Add(captive);
                    }
                }
                return result;
            }
        }

        public bool IsTransport => Army.IsTransport;

        private void AddAreaInfluences(Point p)
        {
            if (this.OffenceRateIncrementInViewArea > 0f)
            {
                Session.Current.Scenario.AddPositionAreaInfluence(this, p, AreaInfluenceKind.友军攻击力增加, 0, this.OffenceRateIncrementInViewArea);
            }
            if (this.OffenceRateDecrementInViewArea > 0f)
            {
                Session.Current.Scenario.AddPositionAreaInfluence(this, p, AreaInfluenceKind.敌军攻击力减少, 0, this.OffenceRateDecrementInViewArea);
            }
            if (this.DefenceRateIncrementInViewArea > 0f)
            {
                Session.Current.Scenario.AddPositionAreaInfluence(this, p, AreaInfluenceKind.友军防御力增加, 0, this.DefenceRateIncrementInViewArea);
            }
            if (this.DefenceRateDecrementInViewArea > 0f)
            {
                Session.Current.Scenario.AddPositionAreaInfluence(this, p, AreaInfluenceKind.敌军防御力减少, 0, this.DefenceRateDecrementInViewArea);
            }
            if (this.ChanceIncrementOfCriticalStrikeInViewArea > 0)
            {
                Session.Current.Scenario.AddPositionAreaInfluence(this, p, AreaInfluenceKind.友军暴击几率增加, this.ChanceIncrementOfCriticalStrikeInViewArea, 0f);
            }
            if (this.ChanceDecrementOfCriticalStrikeInViewArea > 0)
            {
                Session.Current.Scenario.AddPositionAreaInfluence(this, p, AreaInfluenceKind.友军暴击抵抗几率增加, this.ChanceDecrementOfCriticalStrikeInViewArea, 0f);
            }
            if (this.ChanceIncrementOfStratagemInViewArea > 0)
            {
                Session.Current.Scenario.AddPositionAreaInfluence(this, p, AreaInfluenceKind.友军计略成功几率增加, this.ChanceIncrementOfStratagemInViewArea, 0f);
            }
            if (this.ChanceDecrementOfStratagemInViewArea > 0)
            {
                Session.Current.Scenario.AddPositionAreaInfluence(this, p, AreaInfluenceKind.友军计略抵抗几率增加, this.ChanceDecrementOfStratagemInViewArea, 0f);
            }
            if (this.CombativityIncrementPerDayInViewArea > 0)
            {
                Session.Current.Scenario.AddPositionAreaInfluence(this, p, AreaInfluenceKind.友军战意每天增加, this.CombativityIncrementPerDayInViewArea, 0f);
            }
            if (this.CombativityDecrementPerDayInViewArea > 0)
            {
                Session.Current.Scenario.AddPositionAreaInfluence(this, p, AreaInfluenceKind.敌军战意每天减少, this.CombativityDecrementPerDayInViewArea, 0f);
            }
            if (this.TirednessIncreaseChanceInViewArea > 0)
            {
                Session.Current.Scenario.AddPositionAreaInfluence(this, p, AreaInfluenceKind.hostileTirednessIncrease, this.TirednessIncreaseChanceInViewArea, 0f);
            }
            if (this.TirednessDecreaseChanceInViewArea > 0)
            {
                Session.Current.Scenario.AddPositionAreaInfluence(this, p, AreaInfluenceKind.friendlyTirednessDecrease, this.TirednessDecreaseChanceInViewArea, 0f);
            }
            if (this.InjuryRecoverInViewArea > 0)
            {
                Session.Current.Scenario.AddPositionAreaInfluence(this, p, AreaInfluenceKind.friendlyRecoverInjury, this.InjuryRecoverInViewArea, 0f);
            }
            if (this.InjuryLostInViewArea > 0)
            {
                Session.Current.Scenario.AddPositionAreaInfluence(this, p, AreaInfluenceKind.hostileLoseInjury, this.InjuryLostInViewArea, 0f);
            }
            if (this.TroopRecoverInViewArea > 0)
            {
                Session.Current.Scenario.AddPositionAreaInfluence(this, p, AreaInfluenceKind.friendlyTroopIncrease, this.TroopRecoverInViewArea, 0f);
            }
            if (this.TroopLostInViewArea > 0)
            {
                Session.Current.Scenario.AddPositionAreaInfluence(this, p, AreaInfluenceKind.hostileTroopDecrease, this.TroopLostInViewArea, 0f);
            }
            if (this.MoraleIncreaseInViewArea > 0)
            {
                Session.Current.Scenario.AddPositionAreaInfluence(this, p, AreaInfluenceKind.friendlyMoraleIncrease, this.MoraleIncreaseInViewArea, 0f);
            }
            if (this.MoraleDecreaseInViewArea > 0)
            {
                Session.Current.Scenario.AddPositionAreaInfluence(this, p, AreaInfluenceKind.hostileMoraleDecrease, this.MoraleDecreaseInViewArea, 0f);
            }
            if (this.ChaosRecoverInViewArea > 0)
            {
                Session.Current.Scenario.AddPositionAreaInfluence(this, p, AreaInfluenceKind.friendlyRecoverChaos, this.ChaosRecoverInViewArea, 0f);
            }
            if (this.ChaosInViewArea > 0)
            {
                Session.Current.Scenario.AddPositionAreaInfluence(this, p, AreaInfluenceKind.hostileChaos, this.ChaosInViewArea, 0f);
            }
            if (this.MovabilityIncreaseInViewArea > 0)
            {
                Session.Current.Scenario.AddPositionAreaInfluence(this, p, AreaInfluenceKind.friendlyMovabilityIncrease, this.MovabilityIncreaseInViewArea, 0f);
            }
            if (this.MovabilityDecreaseInViewArea > 0)
            {
                Session.Current.Scenario.AddPositionAreaInfluence(this, p, AreaInfluenceKind.hostileMovabilityDecrease, this.MovabilityDecreaseInViewArea, 0f);
            }
            if (this.SpeedIncreaseInViewArea > 0)
            {
                Session.Current.Scenario.AddPositionAreaInfluence(this, p, AreaInfluenceKind.friendlySpeedIncrease, this.SpeedIncreaseInViewArea, 0f);
            }
            if (this.SpeedDecreaseInViewArea > 0)
            {
                Session.Current.Scenario.AddPositionAreaInfluence(this, p, AreaInfluenceKind.hostileSpeedDecrease, this.SpeedDecreaseInViewArea, 0f);
            }


            Troop troopByPositionNoCheck = Session.Current.Scenario.GetTroopByPositionNoCheck(p);
            if (troopByPositionNoCheck != null)
            {
                troopByPositionNoCheck.RefreshDataOfAreaInfluence();
            }
        }

        public void AddCaptive(Captive captive)
        {
            var captivePerson = captive.CaptivePerson;

            if (captivePerson == null) return;

            captivePerson.LocationTroop = this;
            captivePerson.LocationArchitecture = null;
            Session.Current.Scenario.ClearPersonStatusCache();
            if (BelongedFaction != null)
            {
                foreach (var treasure in captivePerson.Treasures.ToList())
                {
                    captivePerson.LoseTreasure(treasure);
                    BelongedFaction.Leader.ReceiveTreasure(treasure);
                }
            }
        }

        private string getSoundPath(Animation a)
        {
            if ((Setting.Current.GlobalVariables.TroopVoice)&&(Session.MainGame.mainGameScreen.mainMapLayer.TileInScreen(this.Position) && (((Session.GlobalVariables.SkyEye || Session.Current.Scenario.NoCurrentPlayer) || Session.Current.Scenario.CurrentPlayer.IsFriendlyWithoutTruce(this.BelongedFaction)) || Session.Current.Scenario.CurrentPlayer.IsPositionKnown(this.Position))))
            {
                if (Directory.Exists("Content/Sound/Animation/Person/" + this.Leader.ID))
                {
                    string[] files = Directory.GetFiles("Content/Sound/Animation/Person/" + this.Leader.ID, a.Name + "*.wav");
                    if (files.Count() > 0)
                    {
                        return "Content/Sound/Animation/Person/" + this.Leader.ID + "/" + a.Name + GameObject.Random(1, files.Count()) + ".wav";
                    }
                    else
                    {
                        return this.Leader.Sex ? "Content/Sound/Animation/Female/" + a.Name : "Content/Sound/Animation/Male/" + a.Name;
                    }
                }
                else
                {
                    return this.Leader.Sex ? "Content/Sound/Animation/Female/" + a.Name : "Content/Sound/Animation/Male/" + a.Name;
                }
            }
            else
            {
                return "";
            }
        }

        private const string SoundRoot = "Content/Sound/Animation/";
        private static string GetSoundPath(Troop t, Animation a)
        {
            string personDir = SoundRoot + "Person/" + t.Leader.ID;

            if (Directory.Exists(personDir))
            {
                int count = Directory.GetFiles(personDir, a.Name + "*.wav").Length;
                if (count > 0)
                {
                    return personDir + "/" + a.Name + GameObject.Random(1, count) + ".wav";
                }
            }
            
            string genderDir = t.Leader.Sex ? "Female/" : "Male/";
            return SoundRoot + genderDir + a.Name + ".wav";
        }

        private void AddCastAnimation(Troop troop, bool sound)
        {
            if (CurrentStratagem.AnimationKind == TileAnimationKind.无)
                return;
            
            TileAnimation animation = Session.Current.Scenario.GeneratorOfTileAnimation.AddTileAnimation(CurrentStratagem.AnimationKind, troop.Position, false);

            if (animation == null || !sound)
                return;

            TryToPlaySound(Position, getSoundPath(animation.LinkedAnimation));
        }

        private void AddzhanfaAnimation(Troop troop, bool sound)
        {
            if (CurrentCombatMethod.AnimationKind == TileAnimationKind.无)
                return;

            TileAnimation animation = Session.Current.Scenario.GeneratorOfTileAnimation.AddTileAnimation(CurrentCombatMethod.AnimationKind, troop.Position, false);

            if (animation == null || !sound || PreAction == TroopPreAction.CriticalHit)
                return;

            TryToPlaySound(Position, getSoundPath(animation.LinkedAnimation));
        }

        private void AddSelfzhanfaAnimation()
        {
            if (CurrentCombatMethod.AnimationKind == TileAnimationKind.无)
                return;
            
            TileAnimation animation = Session.Current.Scenario.GeneratorOfTileAnimation.AddTileAnimation(CurrentCombatMethod.AnimationKind, Position, false);

            if (animation == null || PreAction == TroopPreAction.CriticalHit)
                return;

            TryToPlaySound(Position, getSoundPath(animation.LinkedAnimation));
        }

        public void AddMoveAnimationIndex(int steps)
        {
            if (Action != TroopAction.Move) 
                return;
            
            moveFrameIndex += steps;
            if (moveFrameIndex >= Session.GlobalVariables.TroopMoveFrameCount)
            {
                moveFrameIndex = 0;
                Action = TroopAction.Stop;
            }
        }

        public void AddRoutCount()
        {
            var yearTables = Session.Current.Scenario.YearTable;
            var date = Session.Current.Scenario.Date;

            foreach (var person in Persons)
            {
                if (person == Leader)
                {
                    person.RoutCount++;
                    yearTables.addDefeatedManyTroopsEntry(date, person, person.RoutCount);
                }
            }

            Army.RoutCount++;
        }

        public void AddRoutedCount()
        {
            if (IsTransport) return;
            
            foreach (var person in Persons)
            {
                person.RoutedCount++;
            }
        }

        private void AddSelfCastAnimation()
        {
            if (CurrentStratagem.AnimationKind == TileAnimationKind.无) 
                return;
            
            TileAnimation animation = Session.Current.Scenario.GeneratorOfTileAnimation.AddTileAnimation(CurrentStratagem.AnimationKind, SelfCastPosition, false);

            if (animation == null)
                return;
            
            TryToPlaySound(Position, getSoundPath(animation.LinkedAnimation));
        }

        public void AI()
        {
            if (BelongedLegion == null && BelongedFaction != null)
            {
                BelongedLegion = BelongedFaction.GetLegion(WillArchitecture == null ? StartingArchitecture : WillArchitecture);
            }

            if (ControlAvail() && !Destroyed && !ManualControl && !IsConstructing)
            {
                if (!IsRobber && BelongedLegion != null)
                {
                    PrepareAI();
                    PreActionAI();
                }
                WillAI();
                if (!IsRobber && BelongedLegion != null)
                {
                    PostActionAI();
                }
            }
            ExtensionInterface.call("TroopAI", new Object[] { Session.Current.Scenario, this });
        }

        private bool AIResetDestination()
        {
            CreditPack moveCreditByPosition;
            double num4;
            double distance;

            if (this.Destroyed) return false;

            if (this.QuickBattling) return false;

            if (this.willArchitectureID < 0)
            {
                this.GoBack();
                return false;
            }
            List<Troop> hostileTroopList = new List<Troop>();
            List<Troop> friendlyTroopList = new List<Troop>();
            if (!this.IsRobber)
            {
                //ensure troops won't get stuck forever
                if (stuckPosition == new Point(-1, -1) || (this.HasHostileArchitectureInView() && this.TargetArchitecture != null) ||
                    this.HasHostileTroopInView()
                    || (this.WillArchitecture.BelongedFaction != this.BelongedFaction && this.WillArchitecture.LongViewArea.Area.Contains(this.position)))
                {
                    stuckPosition = this.Position;
                }
                else
                {
                    if (this.Position == stuckPosition)
                    {
                        stuckedFor++;
                        if (stuckedFor >= 3)
                        {
                            if (stuckedFor >= 5)
                            {
                                this.RealDestination = new Point(stuckPosition.X + Random(5) - 2, stuckPosition.Y + Random(5) - 2);
                                this.AttackTargetKind = TroopAttackTargetKind.NoCounterattackDefault;
                                return false;
                            }
                            else
                            {
                                this.GoBack();
                                this.AttackTargetKind = TroopAttackTargetKind.NoCounterattackDefault;
                                return false;
                            }
                        }
                    }
                    else
                    {
                        stuckPosition = this.Position;
                        stuckedFor = 0;
                    }
                }
                //retreat if the target no longer belong to us and this is a transportation troop.
                if (this.WillArchitecture.BelongedFaction != this.BelongedFaction && this.Army.Kind.IsTransport)
                {
                    this.GoBack();
                    this.AttackTargetKind = TroopAttackTargetKind.NoCounterattackDefault;
                    return false;
                }
                //retreat if target has too much food that further transfer will overflow its granary, for transport troop
                if (((long)this.WillArchitecture.Food + this.Food > this.WillArchitecture.FoodCeiling) &&
                    this.Army.Kind.IsTransport && !this.StartingArchitecture.HasHostileTroopsInView())
                {
                    this.GoBack();
                    this.AttackTargetKind = TroopAttackTargetKind.NoCounterattackDefault;
                    return false;
                }
                bool targetCityCracking = this.BelongedLegion != null
                    && this.BelongedLegion.Kind == LegionKind.Offensive
                    && this.WillArchitecture != null
                    && this.WillArchitecture.BelongedFaction != this.BelongedFaction
                    && (this.WillArchitecture.Endurance <= 180
                        || (this.WillArchitecture.EnduranceCeiling > 0 && this.WillArchitecture.Endurance <= this.WillArchitecture.EnduranceCeiling * 0.30f));

                // 攻城即将破城时不因中等损兵/士气下滑临阵退缩，鼓励一波打穿
                bool severeCondition = targetCityCracking
                    ? (this.Morale < 25 || (this.Army.Scales <= 2 && !this.IsTransport))
                    : ((this.InjuryQuantity > this.Quantity * 1.15) || (this.Morale < 35)
                        || (this.Army.Scales <= 3 && !this.IsTransport && this.BelongedLegion != null && this.BelongedLegion.Kind == LegionKind.Offensive));
                if (GameObject.GetChance(75 + (this.Leader.Calmness * 2)) && severeCondition)
                {
                    this.GoBack();
                    if (GameObject.GetChance(50))
                    {
                        this.AttackTargetKind = TroopAttackTargetKind.NoCounterattack;
                    }
                    else
                    {
                        this.AttackTargetKind = TroopAttackTargetKind.NoCounterattackDefault;
                    }
                    return false;
                }
                //retreat if the enemy base has > 30 endurance, morale <= 75, and routeway not started or don't have enough food
                if (this.BelongedFaction != null && this.BelongedLegion != null)
                {
                    if ((((this.WillArchitecture.Endurance >= 30) && (this.WillArchitecture.BelongedFaction != this.BelongedFaction))
                        && (this.Morale <= 75))
                        && (((this.BelongedLegion.PreferredRouteway != null) && (this.BelongedLegion.PreferredRouteway.LastActivePointIndex < 0)) ||
                            (((this.BelongedLegion.PreferredRouteway != null) && (this.BelongedLegion.PreferredRouteway.LastActivePoint != null)) &&
                                !this.BelongedLegion.PreferredRouteway.IsEnough(this.BelongedLegion.PreferredRouteway.LastActivePoint.ConsumptionRate, this.FoodCostPerDay))))
                    {
                        this.GoBack();
                        if (GameObject.GetChance(50))
                        {
                            this.AttackTargetKind = TroopAttackTargetKind.NoCounterattack;
                        }
                        else
                        {
                            this.AttackTargetKind = TroopAttackTargetKind.NoCounterattackDefault;
                        }
                        return false;
                    }
                }
                //retreat if run out of crop
                if (this.BelongedLegion != null)
                {
                    if (this.Food < this.FoodCostPerDay && !this.StartingArchitecture.IsFoodEnough &&
                        (this.BelongedLegion.Kind == LegionKind.Offensive ||
                        (this.Morale <= 40 && this.BelongedLegion.Kind == LegionKind.Defensive && this.StartingArchitecture.Endurance > 30)))
                    {
                        this.GoBack();
                        this.AttackTargetKind = TroopAttackTargetKind.NoCounterattackDefault;
                        this.WillTroop = null;
                        this.TargetTroop = null;
                        this.TargetArchitecture = null;
                        return false;
                    }
                }
                //earlier retreat if losing this troop is costly
                var defendArch = this.WillArchitecture ?? this.StartingArchitecture;
                bool defendInCrisis = defendArch != null && (defendArch.Endurance <= defendArch.EnduranceCeiling * 0.4f || defendArch.Endurance <= 150);
                bool shouldEarlyRetreat = this.BelongedLegion != null && this.BelongedLegion.Kind == LegionKind.Defensive
                    ? (this.Army.Scales <= 1 || (this.Army.Scales < 3 && !defendInCrisis))
                    : (this.Army.IsFewScaleNeedRetreat && (!targetCityCracking || this.Army.Scales <= 3));
                if (shouldEarlyRetreat)
                {
                    this.GoBack();
                    this.AttackTargetKind = TroopAttackTargetKind.NoCounterattackDefault;

                    return false;
                }
                //retreat if the other base become friendly and this legion is meant to be offensive
                if (this.BelongedLegion != null)
                {
                    if (!(this.IsFriendly(this.WillArchitecture.BelongedFaction) || (this.BelongedLegion.Kind != LegionKind.Defensive)))
                    {
                        this.GoBack();
                        this.AttackTargetKind = TroopAttackTargetKind.NoCounterattackDefault;
                        return false;
                    }
                }
                //if
                //1. 10 + calmness chance, and
                //2. has hostile troop in view, and
                //3. the target arch does not belong to own faction, and
                //4. the target arch cannot see this troop
                //then retreat
                /*if (!(((!GameObject.Chance(10 + this.Leader.Calmness) || !this.HasHostileTroopInView())
                    || (this.WillArchitecture.BelongedFaction == this.BelongedFaction)) || this.WillArchitecture.ViewTroop(this)))
                {
                    this.AttackTargetKind = TroopAttackTargetKind.NoCounterattackDefault;
                    return false;
                }*/
                //if
                //the target arch is not belong to own faction, and is friendly, and has hostile troops in view
                //then retreat
                if (!(((this.WillArchitecture.BelongedFaction == this.BelongedFaction) ||
                    !this.IsFriendly(this.WillArchitecture.BelongedFaction)) || this.WillArchitecture.HasHostileTroopsInView()))
                {
                    this.AttackTargetKind = TroopAttackTargetKind.NoCounterattackDefault;
                    this.GoBack();
                    return false;
                }
                //retreat if the starting arch is under attack and cannot resist such attack, and enemy city does not seem to fall
                if (this.BelongedLegion != null)
                {
                    if (StartingArchitecture.TotalHostileForce > StartingArchitecture.TotalFriendlyForce * 1.2 
                        && BelongedLegion.Kind == LegionKind.Offensive 
                        && !StartingArchitecture.GetFriendlyTroopsInView().Contains(this) 
                        && (WillArchitecture.Endurance >= 120 || StartingArchitecture.Endurance <= 50) 
                        && !IsTransport)
                    {
                        AttackTargetKind = TroopAttackTargetKind.NoCounterattackDefault;
                        GoBack();
                        return false;
                    }
                }
                // 武将或编队高疲劳时主动轮换撤回休整，防止持续作战导致疲劳飙到 90~110+、能力腰斩与严重致乱
                bool capitalDesperateStand = this.BelongedLegion != null
                    && this.BelongedLegion.Kind == LegionKind.Defensive
                    && this.WillArchitecture != null
                    && this.WillArchitecture == this.BelongedFaction?.Capital
                    && defendInCrisis;
                if (!targetCityCracking && !capitalDesperateStand && !this.IsTransport)
                {
                    int leaderTired = this.Leader?.Tiredness ?? 0;
                    int armyTired = this.Army?.Tiredness ?? 0;
                    int maxCoreTired = Math.Max(leaderTired, armyTired);
                    int fatigueRetreatChance = 0;
                    if (maxCoreTired >= 95)
                    {
                        fatigueRetreatChance = 100;
                    }
                    else if (maxCoreTired >= 85)
                    {
                        fatigueRetreatChance = 80;
                    }
                    else if (maxCoreTired >= 72 || (this.Leader != null && this.Leader.TooTiredToBattle))
                    {
                        fatigueRetreatChance = 45;
                    }
                    else
                    {
                        foreach (Person p in this.Persons)
                        {
                            if (p != null && (p.TooTiredToBattle || p.Tiredness >= 80))
                            {
                                fatigueRetreatChance = 25;
                                break;
                            }
                        }
                    }

                    if (fatigueRetreatChance > 0 && GameObject.GetChance(fatigueRetreatChance))
                    {
                        this.AttackTargetKind = TroopAttackTargetKind.NoCounterattackDefault;
                        this.GoBack();
                        return false;
                    }
                }
                //retreat if we were outnumbered, in an offensive or doomed cross-city rescue
                int friendlyFightingForce = 0;
                int hostileFightingForce = 0;
                foreach (Point i in this.ViewArea.Area)
                {
                    Troop t = Session.Current.Scenario.GetTroopByPosition(i);
                    if (t != null)
                    {
                        if (!this.BelongedFaction.IsFriendly(t.BelongedFaction))
                        {
                            hostileFightingForce += t.FightingForce;
                            hostileTroopList.Add(t);
                        }
                        else if (t.BelongedFaction == this.BelongedFaction)
                        {
                            friendlyTroopList.Add(t); // 只包括当前视野内的同一势力部队，不包括同一军团但不在视野内的部队
                        }
                    }
                }
                if (!targetCityCracking && this.BelongedLegion != null && this.BelongedLegion.Kind == LegionKind.Offensive && this.Army.KindID != 29)
                {
                    foreach (Troop i in this.BelongedLegion.Troops)
                    {
                        friendlyFightingForce += i.FightingForce;
                    }
                    float hostileToFriendlyRatio = (float)hostileFightingForce / Math.Max(1, friendlyFightingForce);
                    if (hostileToFriendlyRatio > 1.25f &&
                        GameObject.GetChance((int)((hostileToFriendlyRatio - 1.20f) * 10)) &&
                        (GameObject.GetChance((int)((this.Leader.Calmness - this.Leader.Braveness + 10) * 3 * hostileToFriendlyRatio)) &&
                        (GameObject.GetChance((int)(((this.Experience + (this.Army.FollowedLeader != null ? 1000 : this.Army.LeaderExperience)) / 2000 + 10) * hostileToFriendlyRatio))) ||
                            !BelongedFaction.AvailableMilitaryKinds.ContainsKey(Army.Kind.ID)))
                    {
                        this.AttackTargetKind = TroopAttackTargetKind.NoCounterattackDefault;
                        this.GoBack();
                        return false;
                    }
                }
                // 跨城援军在途或接敌时若发现敌军压倒性优势（非保卫都城），及时止损撤回出发城，不再硬闯送死
                if (this.BelongedLegion != null
                    && this.BelongedLegion.Kind == LegionKind.Defensive
                    && !this.IsTransport
                    && this.WillArchitecture != null
                    && this.WillArchitecture != this.StartingArchitecture
                    && this.WillArchitecture != this.BelongedFaction?.Capital)
                {
                    long defFriendlyForce = 0;
                    var countedFriendlies = new HashSet<Troop>();
                    foreach (Troop ft in this.BelongedLegion.Troops)
                    {
                        if (ft != null && !ft.Destroyed && countedFriendlies.Add(ft))
                        {
                            defFriendlyForce += ft.FightingForce;
                        }
                    }
                    foreach (Troop ft in friendlyTroopList)
                    {
                        if (ft != null && !ft.Destroyed && countedFriendlies.Add(ft))
                        {
                            defFriendlyForce += ft.FightingForce;
                        }
                    }
                    long effectiveHostileForce = hostileFightingForce;
                    if (this.WillArchitecture.HasHostileTroopsInView() && this.WillArchitecture.TotalHostileForce > effectiveHostileForce)
                    {
                        effectiveHostileForce = this.WillArchitecture.TotalHostileForce;
                    }
                    if (effectiveHostileForce > 0
                        && (effectiveHostileForce > defFriendlyForce * 2.2
                            || (effectiveHostileForce > defFriendlyForce * 1.75 && this.Army.Scales < 15)))
                    {
                        this.AttackTargetKind = TroopAttackTargetKind.NoCounterattackDefault;
                        this.GoBack();
                        return false;
                    }
                }
                // 未展开的工兵营严禁脱离主力裸奔或冲在步骑大部队最前面送死；接近敌城后寻找主力身后的安全构筑格等待展开器械
                if (this.IsEngineerUnit
                    && !this.IsDeployedEngineer
                    && this.BelongedLegion != null
                    && this.WillArchitecture != null
                    && this.WillArchitecture != this.StartingArchitecture
                    && this.BelongedLegion.EvaluateEngineerEscortState(this, out bool engHasEscort, out bool engAheadOfVanguard, out Troop engFallbackEscort))
                {
                    if (!engHasEscort)
                    {
                        if (this.HasHostileTroopInView() || this.DistanceToWillArchitecture <= 8.0)
                        {
                            this.AttackTargetKind = TroopAttackTargetKind.NoCounterattackDefault;
                            this.GoBack();
                            return false;
                        }
                    }
                    else if (engAheadOfVanguard)
                    {
                        this.TargetTroop = null;
                        this.TargetArchitecture = null;
                        this.AttackTargetKind = TroopAttackTargetKind.NoCounterattackDefault;
                        // 若有主力确实落在我们身后，回撤向其靠拢；否则原地待命让前排主力先越过我们推进
                        if (engFallbackEscort != null)
                        {
                            double distToFallback = Session.Current.Scenario.GetDistance(this.Position, engFallbackEscort.Position);
                            this.RealDestination = (distToFallback >= 2.0 || this.HasHostileTroopInView())
                                ? engFallbackEscort.Position
                                : this.Position;
                        }
                        else if (this.HasHostileTroopInView() && this.StartingArchitecture != null)
                        {
                            this.RealDestination = Session.Current.Scenario.GetClosestPoint(this.StartingArchitecture.ArchitectureArea, this.Position);
                        }
                        else
                        {
                            this.RealDestination = this.Position;
                        }
                        this.stuckPosition = this.Position;
                        this.stuckedFor = 0;
                        return true;
                    }
                    else if (!this.IsFriendly(this.WillArchitecture.BelongedFaction)
                        && (this.HasHostileTroopInView() || this.DistanceToWillArchitecture <= EngineerBlueprint.SiegeMaxEnemyArchDistance + 2))
                    {
                        // 已有主力挡在前排且临近攻城区域：直接选一个距离敌城 2~4 格、不贴敌脸且受友军掩护的安全格，供后续 EngineerMorphAI 现造器械
                        Point? safeSiegeTile = this.FindSafeEngineerStagingPosition(this.WillArchitecture);
                        if (safeSiegeTile.HasValue)
                        {
                            this.TargetTroop = null;
                            this.TargetArchitecture = null;
                            this.AttackTargetKind = TroopAttackTargetKind.NoCounterattackDefault;
                            this.RealDestination = safeSiegeTile.Value;
                            if (safeSiegeTile.Value == this.Position)
                            {
                                this.stuckPosition = this.Position;
                                this.stuckedFor = 0;
                            }
                            return true;
                        }
                    }
                }
                if (this.Army.KindID == 29 || (!this.ViewingWillArchitecture && !this.HasHostileTroopInView()))
                {
                    this.TargetTroop = null;
                    if (this.TargetArchitecture != null && this.TargetArchitecture.BelongedFaction != this.BelongedFaction)
                    {
                        this.TargetArchitecture = null;
                    }
                    // 进攻军团先头部队到达敌城外围时短暂集结待命，等待慢速步兵/器械/邻城合围大军汇合
                    if (!this.IsTransport && this.BelongedLegion != null && this.BelongedLegion.ShouldTroopWaitForRally(this))
                    {
                        this.RealDestination = this.Position;
                        this.stuckPosition = this.Position;
                        this.stuckedFor = 0;
                        return true;
                    }
                    Point newRealDestination = Session.Current.Scenario.GetClosestPoint(this.WillArchitecture.ArchitectureArea, this.Position);
                    int oldDistance = Session.Current.Scenario.GetSimpleDistance(this.position, this.RealDestination);
                    int newDistance = Session.Current.Scenario.GetSimpleDistance(this.position, newRealDestination);
                    if (!this.WillArchitecture.ArchitectureArea.HasPoint(this.RealDestination) || oldDistance - newDistance >= 1 || oldDistance == 0)
                        this.RealDestination = newRealDestination;
                    return true; // 运输队或者没看到敌人就不需要计算后面的一大堆东西了
                }
                this.CallTacticsHelp();
                this.CallRoutewayHelp();
            }
            List<CreditPack> list = new List<CreditPack>();
            int credit = 0;
            bool flag = false;
            bool hasTargetTroopFlag = false;
            bool hasUnAttackableTroop = false;
            GameArea dayArea = new GameArea(this.ViewArea);
            if (this.BelongedLegion != null && this.BelongedLegion.Kind == LegionKind.Defensive)
            {
                var dayAreaSet = new HashSet<Point>(dayArea.Area);
                foreach (Point p in this.StartingArchitecture.LongViewArea.Area)
                {
                    if (dayAreaSet.Add(p))
                    {
                        dayArea.AddPoint(p);
                    }
                }
            }
            /*GameArea dayArea = this.GetDayArea(1);
            if (dayArea.Count <= 10)
            {
                if (this.ViewArea.Count > 10)
                {
                    dayArea = this.ViewArea;
                }
                else
                {
                    dayArea = this.GetDayArea(2);
                    dayArea.AddPoint(this.Position);
                }
            }
            else
            {
                dayArea.AddPoint(this.Position);
            }*/

            // legion did not see will arch, do not see an enemy
            /*if (!this.IsRobber && !this.ViewingWillArchitecture && this.Army.Kind.Type != MilitaryType.Navy && this.Morale > 0x4b && this.BelongedLegion.Kind == LegionKind.Offensive &&
                this.WillArchitecture.BelongedFaction != this.BelongedFaction && !this.HasHostileTroopInView() && !this.BelongedLegion.HasTroopViewingWillArchitecture &&
                this.WillArchitecture.BelongedFaction != null)
            {
                foreach (Point point in dayArea.Area)
                {
                    moveCreditByPosition = this.GetMoveCreditByPosition(point);
                    if (moveCreditByPosition != null)
                    {
                        list.Add(moveCreditByPosition);
                        if (moveCreditByPosition.Credit > credit)
                        {
                            credit = moveCreditByPosition.Credit;
                        }
                    }
                }
            }*/
            this.OffenceOnlyBeforeMoveFlag = false;

            if (this.BelongedLegion != null && this.BelongedLegion.PreferredRouteway != null &&
                !this.BelongedLegion.PreferredRouteway.Developing && this.BelongedLegion.PreferredRouteway.LastPoint != null
                && this.BelongedLegion.PreferredRouteway.LastPoint.Index < this.BelongedLegion.PreferredRouteway.RoutePoints.Count - 1)
            {
                if (this.CurrentCombatMethod == null)
                {
                    this.AttackDefaultKind = TroopAttackDefaultKind.WeakestDefense;
                    this.AttackTargetKind = TroopAttackTargetKind.TargetDefault;
                }
                if (this.CurrentStratagem == null)
                {
                    this.CastTargetKind = TroopCastTargetKind.SpecificDefault;
                }
                this.RealDestination = this.BelongedLegion.PreferredRouteway.LastPoint.Position;
                return true;
            }

            HashSet<Point> takenPositions = (this.BelongedLegion != null && this.BelongedLegion.TakenPositions.Count > 0)
                ? new HashSet<Point>(this.BelongedLegion.TakenPositions)
                : null;
            Dictionary<Point, CreditPack> positionCredits = this.OffenceOnlyBeforeMove
                ? new Dictionary<Point, CreditPack>(dayArea.Area.Count)
                : null;

            foreach (Point point in dayArea.Area)
            {
                if (takenPositions == null || !takenPositions.Contains(point))
                {
                    moveCreditByPosition = this.GetCreditByPosition(point);
                    if (positionCredits != null)
                    {
                        positionCredits[point] = moveCreditByPosition;
                    }
                    if (!hasTargetTroopFlag)
                    {
                        hasTargetTroopFlag = moveCreditByPosition.TargetTroop != null;
                    }
                    if (!hasUnAttackableTroop)
                    {
                        hasUnAttackableTroop = moveCreditByPosition.HasUnAttackableTroop;
                    }
                    if (moveCreditByPosition.Credit >= credit)
                    {
                        list.Add(moveCreditByPosition);
                        credit = moveCreditByPosition.Credit;
                    }
                }
            }
            Point? nullable = null;
            Point? nullable2 = null;
            Session.Current.Scenario.GetClosestPointsBetweenTwoAreas(dayArea, this.WillArchitecture.ArchitectureArea, out nullable, out nullable2);
            if ((this.CurrentStunt != null) || (StaticMethods.Random(Stunts.Count + 3) < 3))
            {
                if (hasTargetTroopFlag && ((credit < 500) || (GameObject.GetChance(this.Combativity) && GameObject.GetChance(90))))
                {
                    foreach (var method in CombatMethods.Values)
                    {
                        if (!this.HasCombatMethod(method.ID))
                        {
                            continue;
                        }
                        if (method.SimulateApply(this))
                        {
                            this.SimulatingCombatMethod = method;
                            this.RefreshAllData();
                            foreach (Troop troop in hostileTroopList)
                            {
                                Point point = troop.Position;
                                if (((!nullable.HasValue || hasTargetTroopFlag) || (nullable.Value == point)) && (takenPositions == null || !takenPositions.Contains(point)))
                                {
                                    moveCreditByPosition = GetCreditByPosition(point);
                                    foreach (KeyValuePair<Condition, float> weight in method.AIConditionWeightSelf)
                                    {
                                        if (weight.Key.CheckCondition(this))
                                        {
                                            moveCreditByPosition.Credit = (int) (moveCreditByPosition.Credit * weight.Value);
                                        }
                                    }
                                    foreach (KeyValuePair<Condition, float> weight in method.AIConditionWeightEnemy)
                                    {
                                        if (weight.Key.CheckCondition(troop))
                                        {
                                            moveCreditByPosition.Credit = (int)(moveCreditByPosition.Credit * weight.Value);
                                        }
                                    }

                                    moveCreditByPosition.CurrentCombatMethod = method;
                                    moveCreditByPosition.Credit -= method.Combativity;
                                    if (moveCreditByPosition.Credit >= credit)
                                    {
                                        list.Add(moveCreditByPosition);
                                        credit = moveCreditByPosition.Credit;
                                    }
                                }
                            }
                            method.SimulatePurify(this);
                            this.RefreshAllData();
                        }
                    }
                }
                if ((((this.Morale <= 90) || hasTargetTroopFlag) || ((hasUnAttackableTroop || GameObject.GetChance(10)) || this.HasHostileArchitectureInView())) && ((credit < 500) || (GameObject.GetChance(this.Combativity) && GameObject.GetChance(30))))
                {
                    foreach (var stratagem in Session.Current.Scenario.GameCommonData.AllStratagems.Values)
                    {
                        if (this.HasStratagem(stratagem.ID))
                        {

                            if (stratagem.Self)
                            {
                                moveCreditByPosition = this.GetSelfStratagemCredit(stratagem);

                                foreach (KeyValuePair<Condition, float> weight in stratagem.AIConditionWeightSelf)
                                {
                                    if (weight.Key.CheckCondition(this))
                                    {
                                        moveCreditByPosition.Credit = (int)(moveCreditByPosition.Credit * weight.Value);
                                    }
                                }

                                moveCreditByPosition.Credit -= stratagem.Combativity;
                                if (moveCreditByPosition.Credit >= credit)
                                {
                                    list.Add(moveCreditByPosition);
                                    credit = moveCreditByPosition.Credit;
                                    flag = true;
                                }
                            }
                            else
                            {
                                this.SetCurrentStratagem(stratagem);
                                if (stratagem.Friendly)
                                {
                                    foreach (Troop troop in friendlyTroopList)
                                    {
                                        moveCreditByPosition = this.GetStratagemCreditByPosition(stratagem, troop);

                                        foreach (KeyValuePair<Condition, float> weight in stratagem.AIConditionWeightSelf)
                                        {
                                            if (weight.Key.CheckCondition(this))
                                            {
                                                moveCreditByPosition.Credit = (int)(moveCreditByPosition.Credit * weight.Value);
                                            }
                                        }
                                        foreach (KeyValuePair<Condition, float> weight in stratagem.AIConditionWeightEnemy)
                                        {
                                            if (weight.Key.CheckCondition(troop))
                                            {
                                                moveCreditByPosition.Credit = (int)(moveCreditByPosition.Credit * weight.Value);
                                            }
                                        }

                                        moveCreditByPosition.Credit -= stratagem.Combativity;
                                        if (moveCreditByPosition.Credit >= credit)
                                        {
                                            list.Add(moveCreditByPosition);
                                            credit = moveCreditByPosition.Credit;
                                            flag = true;
                                        }
                                    }
                                }
                                else
                                {
                                    foreach (Troop troop in hostileTroopList)
                                    {

                                        moveCreditByPosition = this.GetStratagemCreditByPosition(stratagem, troop);

                                        foreach (KeyValuePair<Condition, float> weight in stratagem.AIConditionWeightSelf)
                                        {
                                            if (weight.Key.CheckCondition(this))
                                            {
                                                moveCreditByPosition.Credit = (int)(moveCreditByPosition.Credit * weight.Value);
                                            }
                                        }
                                        foreach (KeyValuePair<Condition, float> weight in stratagem.AIConditionWeightEnemy)
                                        {
                                            if (weight.Key.CheckCondition(troop))
                                            {
                                                moveCreditByPosition.Credit = (int)(moveCreditByPosition.Credit * weight.Value);
                                            }
                                        }

                                        moveCreditByPosition.Credit -= stratagem.Combativity;
                                        if (moveCreditByPosition.Credit >= credit)
                                        {
                                            list.Add(moveCreditByPosition);
                                            credit = moveCreditByPosition.Credit;
                                            flag = true;
                                        }
                                    }
                                }
                                this.SetCurrentStratagem(null);
                            }
                        }
                    }
                }
            }
            if (this.OffenceOnlyBeforeMove && ((credit <= 0) || ((credit < 100) && GameObject.GetChance(100 - credit))))
            {
                this.OffenceOnlyBeforeMoveFlag = true;
                foreach (Point point in dayArea.Area)
                {
                    if (takenPositions == null || !takenPositions.Contains(point))
                    {
                        moveCreditByPosition = (positionCredits != null && positionCredits.TryGetValue(point, out var cachedCredit))
                            ? cachedCredit
                            : this.GetCreditByPosition(point);
                        list.Add(moveCreditByPosition);
                        hasTargetTroopFlag = moveCreditByPosition.TargetTroop != null;
                        hasUnAttackableTroop = moveCreditByPosition.HasUnAttackableTroop;
                        if (moveCreditByPosition.Credit > credit)
                        {
                            credit = moveCreditByPosition.Credit;
                        }
                    }
                }
            }
            if (credit < 0)
            {
                this.AttackTargetKind = TroopAttackTargetKind.AttackAndDefenseWeakDefault;
                this.TargetTroop = null;
                this.TargetArchitecture = null;
                return false;
            }
            List<CreditPack> list2 = new List<CreditPack>();
            foreach (CreditPack pack2 in list)
            {
                if (pack2.Credit == credit)
                {
                    list2.Add(pack2);
                }
            }
            CreditPack pack3 = null;
            List<CreditPack> list3 = new List<CreditPack>();
            if (this.Army.Kind.AirOffence || flag || (this.IsEngineerUnit && !this.IsDeployedEngineer))
            {
                double maxValue = double.MinValue;
                foreach (CreditPack pack2 in list2)
                {
                    if (pack2.Distance > maxValue)
                    {
                        maxValue = pack2.Distance;
                        list3.Clear();
                        list3.Add(pack2);
                    }
                    else if (pack2.Distance == maxValue)
                    {
                        list3.Add(pack2);
                    }
                }
            }
            else
            {
                double minValue = double.MaxValue;
                foreach (CreditPack pack2 in list2)
                {
                    if (pack2.Distance < minValue)
                    {
                        minValue = pack2.Distance;
                        list3.Clear();
                        list3.Add(pack2);
                    }
                    else if (pack2.Distance == minValue)
                    {
                        list3.Add(pack2);
                    }
                }
            }
            if (this.BelongedLegion == null || this.BelongedLegion.Kind == LegionKind.Offensive) // 当军团为进攻时在价值一样时选择最远的点
            {
                num4 = double.MinValue;
                foreach (CreditPack pack2 in list3)
                {
                    distance = Session.Current.Scenario.GetDistance(this.Position, pack2.Position);
                    if ((distance > num4) || (GameObject.Random(list3.Count) == 0))
                    {
                        num4 = distance;
                        pack3 = pack2;
                    }
                }
            }
            else // 当军团为防守时在价值一样时选择最近的点
            {
                num4 = double.MaxValue;
                foreach (CreditPack pack2 in list3)
                {
                    distance = Session.Current.Scenario.GetDistance(this.Position, pack2.Position);
                    if ((distance < num4) || (GameObject.Random(list3.Count) == 0))
                    {
                        num4 = distance;
                        pack3 = pack2;
                    }
                }
            }
            if (pack3 == null)
            {
                this.AttackTargetKind = TroopAttackTargetKind.NoCounterattackDefault;
                this.GoBack();
                return false;
            }
            if (this.BelongedLegion != null)
            {
                this.BelongedLegion.TakenPositions.Add(pack3.Position);
            }
            if (pack3.CurrentCombatMethod != null)
            {
                this.SetCurrentCombatMethod(pack3.CurrentCombatMethod);
            }
            else if (pack3.CurrentStratagem != null)
            {
                this.SetCurrentStratagem(pack3.CurrentStratagem);
                if (pack3.CurrentStratagem.Self)
                {
                    this.SelfCastPosition = pack3.SelfCastPosition;
                }
            }
            if (pack3.TargetTroop != null)
            {
                if (this.CurrentCombatMethod == null)
                {
                    this.AttackDefaultKind = TroopAttackDefaultKind.WeakestDefense;
                    this.AttackTargetKind = TroopAttackTargetKind.TargetDefault;
                }
                if (this.CurrentStratagem == null)
                {
                    this.CastTargetKind = TroopCastTargetKind.SpecificDefault;
                }
                this.TargetTroop = pack3.TargetTroop;
                this.TargetArchitecture = null;
            }
            else if (pack3.TargetArchitecture != null)
            {
                this.AttackDefaultKind = TroopAttackDefaultKind.LowestEndurance;
                this.AttackTargetKind = TroopAttackTargetKind.TargetDefault;
                this.CastTargetKind = TroopCastTargetKind.IntelligenceLowDefault;
                this.TargetTroop = null;
                this.TargetArchitecture = pack3.TargetArchitecture;
            }
            else
            {
                this.AttackDefaultKind = TroopAttackDefaultKind.WeakestDefense;
                this.AttackTargetKind = TroopAttackTargetKind.NoCounterattackDefault;
                this.CastTargetKind = TroopCastTargetKind.IntelligenceLowDefault;
                this.TargetTroop = null;
                this.TargetArchitecture = null;
            }
            if (this.TargetTroop == null && this.TargetArchitecture == null)
            {
                Point newRealDestination = Session.Current.Scenario.GetClosestPoint(this.WillArchitecture.ArchitectureArea, this.Position);
                int oldDistance = Session.Current.Scenario.GetSimpleDistance(this.position, this.RealDestination);
                int newDistance = Session.Current.Scenario.GetSimpleDistance(this.position, newRealDestination);
                if (!this.WillArchitecture.ArchitectureArea.HasPoint(this.RealDestination) || oldDistance - newDistance >= 1 || oldDistance == 0)
                    this.RealDestination = newRealDestination;
            }
            else
            {
                this.RealDestination = pack3.Position;
            }
            return true;
        }

        public bool AmbushAvail(int id)
        {
            if (Status != TroopStatus.Ambushing)
            {
                if (ProhibitAllAction || ProhibitStratagem) return false;

                if (Session.Current.Scenario.GameCommonData.AllStratagems.TryGetValue(id, out var stratagem))
                {
                    if (stratagem.Combativity <= (this.Combativity + this.DecrementOfStratagemCombativityConsuming))
                    {
                        switch (Session.Current.Scenario.GetTerrainKindByPosition(this.Position))
                        {
                            case TerrainKind.Forrest:
                            case TerrainKind.Mountain:
                                {
                                    if (Session.Current.Scenario.GetArchitectureByPosition(this.Position) != null)
                                    {
                                        return false;
                                    }
                                    GameArea area = GameArea.GetViewArea(this.Position, (3 > this.ViewRadius) ? this.ViewRadius : 3, false, null);
                                    foreach (Point point in area.Area)
                                    {
                                        if (((this.BelongedFaction == null) && this.ViewArea.HasPoint(point)) || ((this.BelongedFaction != null) && !this.BelongedFaction.IsPositionKnown(point)))
                                        {
                                            continue;
                                        }
                                        Troop troopByPosition = Session.Current.Scenario.GetTroopByPosition(point);
                                        if ((troopByPosition != null) && !(this.IsFriendly(troopByPosition.BelongedFaction) || (troopByPosition.Status == TroopStatus.Ambushing)))
                                        {
                                            return false;
                                        }
                                        Architecture architectureByPosition = Session.Current.Scenario.GetArchitectureByPosition(point);
                                        if (((architectureByPosition != null) && (architectureByPosition.BelongedFaction != null)) && !this.IsFriendly(architectureByPosition.BelongedFaction))
                                        {
                                            return false;
                                        }
                                    }
                                    return true;
                                }
                        }
                    }
                    return false;
                }
            }
            return false;
        }

        public void AmbushDetected(Troop troop)
        {
            troop.Status = TroopStatus.Normal;
            troop.OperationDone = true;
            troop.MovabilityLeft = -1;

            Troop attacker = this != troop ? this : null;

            eventManager.Publish(new DiscoverAmbushEvent(attacker, troop));

            ExtensionInterface.call("AmbushDetected", new Object[] { Session.Current.Scenario, this, troop });
        }

        private void ApplyAreaInfluences(Point p)
        {
            if (Session.Current.Scenario.MapTileData[p.X, p.Y].AreaInfluenceList != null)
            {
                foreach (AreaInfluenceData data in Session.Current.Scenario.MapTileData[p.X, p.Y].AreaInfluenceList)
                {
                    data.ApplyAreaInfluence(this);
                }
            }
        }

        public void ApplyCurrentStunt()
        {
            if (this.CurrentStunt != null)
            {
                this.CurrentStunt.Apply(this);
                this.StuntDayLeft += this.IncrementOfStuntDay;
                
                eventManager.Publish(new ApplyStuntEvent(this, CurrentStunt));
            }
        }
        /*
        private void SetOngoingBattle(Troop other, int selfDamage)
        {
            OngoingBattle ob;
            if (this.Leader.Battle != null && other.Leader.Battle != null)
            {
                ob = this.Leader.Battle;

                PersonList allOtherPersons = other.Leader.Battle.Persons;
                foreach (Person p in allOtherPersons)
                {
                    p.Battle = ob;
                }
            }
            else if (this.Leader.Battle != null)
            {
                ob = this.Leader.Battle;
                foreach (Person p in other.Persons)
                {
                    p.Battle = ob;
                }
            }
            else if (other.Leader.Battle != null)
            {
                ob = other.Leader.Battle;
                foreach (Person p in this.Persons)
                {
                    p.Battle = ob;
                }
            }
            else
            {
                ob = new OngoingBattle();
                ob.ID = Session.Current.Scenario.AllOngoingBattles.GetFreeGameObjectID();
                ob.StartYear = Session.Current.Scenario.Date.Year;
                ob.StartMonth = Session.Current.Scenario.Date.Month;
                ob.StartDay = Session.Current.Scenario.Date.Day;
                ob.CalmDay = 0;
                ob.Scenario = Session.Current.Scenario;

                int distance = int.MaxValue;
                Architecture nearest = null;
                foreach (Architecture a in Session.Current.Scenario.Architectures)
                {
                    int d = Session.Current.Scenario.GetSimpleDistance(this.Position, a.ArchitectureArea.TopLeft);
                    if (d < distance)
                    {
                        nearest = a;
                        distance = d;
                    }
                }

                ob.Skirmish = distance > 10;

                if (nearest.Battle != null)
                {
                    ob = nearest.Battle;
                }
                else
                {
                    nearest.Battle = ob;
                    foreach (Person p in this.Persons)
                    {
                        p.Battle = ob;
                        p.BattleSelfDamage = 0;
                    }
                    foreach (Person p in other.Persons)
                    {
                        p.Battle = ob;
                        p.BattleSelfDamage = 0;
                    }

                    Session.Current.Scenario.AllOngoingBattles.Add(ob);
                }
            }

            foreach (Person p in this.Persons)
            {
                p.BattleSelfDamage += selfDamage;
            }
            ob.CalmDay = 0;
        }

        private void SetOngoingBattle(Architecture other, int selfDamage)
        {
            OngoingBattle ob;
            if (this.Leader.Battle != null && other.Battle != null)
            {
                ob = this.Leader.Battle;

                PersonList allOtherPersons = other.Battle.Persons;
                foreach (Person p in allOtherPersons)
                {
                    p.Battle = ob;
                }
                other.Battle = ob;
            }
            else if (this.Leader.Battle != null)
            {
                ob = this.Leader.Battle;
                other.Battle = ob;
            }
            else if (other.Battle != null)
            {
                ob = other.Battle;
                foreach (Person p in this.Persons)
                {
                    p.Battle = ob;
                }
            }
            else
            {
                ob = new OngoingBattle();
                ob.ID = Session.Current.Scenario.AllOngoingBattles.GetFreeGameObjectID();
                ob.StartYear = Session.Current.Scenario.Date.Year;
                ob.StartMonth = Session.Current.Scenario.Date.Month;
                ob.StartDay = Session.Current.Scenario.Date.Day;
                ob.CalmDay = 0;
                ob.Skirmish = false;
                ob.Scenario = Session.Current.Scenario;

                other.Battle = ob;
                foreach (Person p in this.Persons)
                {
                    p.Battle = ob;
                    p.BattleSelfDamage = 0;
                }

                Session.Current.Scenario.AllOngoingBattles.Add(ob);
            }

            foreach (Person p in this.Persons)
            {
                p.BattleSelfDamage += selfDamage;
            }
            ob.Skirmish = false;
            ob.CalmDay = 0;
        }
        */
        // 是否有伤害或计略效果尚未结算（在SetNotShowing或动画结束时结算）
        public bool HasPendingEffect => TroopDamageList.Count > 0 || ArchitectureDamageList.Count > 0
            || (CurrentStratagem != null && StratagemApplyed) || WaitForDeepChaos;

        public void ApplyDamageList()
        {
            foreach (TroopDamage damage in this.TroopDamageList)
            {
                //damage.SourceTroop.SetOngoingBattle(damage.DestinationTroop, damage.CounterDamage);
               // damage.DestinationTroop.SetOngoingBattle(damage.SourceTroop, damage.Damage);
                this.HandleTroopDamage(damage);
            }
            this.TroopDamageList.Clear();
            foreach (ArchitectureDamage damage2 in this.ArchitectureDamageList)
            {
                //damage2.SourceTroop.SetOngoingBattle(damage2.DestinationArchitecture, damage2.CounterDamage);
                this.HandleArchitectureDamage(damage2);
            }
            this.ArchitectureDamageList.Clear();
        }

        public void ApplyEventEffectInfluences()
        {
            foreach (var influence in EventInfluences)
            {
                influence.ApplyInfluence(this, Applier.Event, 0);
            }
        }
        
        /// <summary>
        /// 攻心
        /// </summary>
        /// <param name="troop"></param>
        /// <param name="baseDecrement"></param>
        public void ApplyGongxin(Troop troop, int baseDecrement)
        {
            troop.DecreaseMorale(this.GenerateMoraleDecrement(baseDecrement));
            CheckTroopRout(this, troop);

            if (!IsFriendly(troop.BelongedFaction) && GameObject.GetChance(20))
            {
                Person maxControversyAbilityPerson = Persons.MaxBy(x => x.ControversyAbility);
                Person destination = troop.Persons.MaxBy(x => x.ControversyAbility);

                if (maxControversyAbilityPerson != null && destination != null && GameObject.Random(GameObject.Square(destination.Braveness)) < GameObject.Random(0x19))
                {
                    int chance = Person.ControversyWinningChance(maxControversyAbilityPerson, destination);
                    if ((maxControversyAbilityPerson.Character.ControversyChance + chance) >= 60)
                    {
                        bool win = GameObject.GetChance(chance);
                        if (win)
                        {
                            IncreaseCombativity(30);
                            troop.DecreaseCombativity(30);
                        }
                        else
                        {
                            DecreaseCombativity(30);
                            troop.IncreaseCombativity(30);
                        }

                        CurrentSourceControversyPerson = maxControversyAbilityPerson;
                        CurrentDestinationControversyPerson = destination;

                        eventManager.Publish(new PersonControversyEvent(win, this, CurrentSourceControversyPerson, troop, CurrentDestinationControversyPerson));
                    }
                }
            }
            ExtensionInterface.call("BeGongXin", new Object[] { Session.Current.Scenario, this, troop, baseDecrement });
        }

        private void ClearPendingStratagem()
        {
            this.StratagemApplyed = false;
            this.StratagemTargetTroop = null;
            this.AreaStratagemTroops.Clear();
            this.WaitForDeepChaos = false;
            this.waitForDeepChaosFrameCount = 0;
            this.DeepChaosTargetTroop = null;
        }

        private void ApplyStratagemEffect()
        {
            if (this.StratagemApplyed)
            {
                if (this.CurrentStratagem != null)
                {
                    this.CurrentStratagem.Apply(this);
                }
                this.StratagemApplyed = false;
                this.StratagemTargetTroop = null;
                AreaStratagemTroops.Clear();
            }
            else if (this.WaitForDeepChaos)
            {
                var target = this.DeepChaosTargetTroop;
                this.WaitForDeepChaos = false;
                this.DeepChaosTargetTroop = null;
                this.waitForDeepChaosFrameCount = 0;
                if (this.Status != TroopStatus.Chaos && target != null && !target.Destroyed && !this.IsFriendly(target.BelongedFaction))
                {
                    target.SetChaos(this.GenerateCastChaosDay(2));
                }
            }
        }

        private void ApplyStuntInfluences()
        {
            if (CurrentStunt != null && StuntDayLeft > 0)
            {
                foreach (var influence in CurrentStunt.Influences.Values)
                {
                    influence.ApplyInfluence(Leader, Applier.Stunt, 0);
                }
            }
        }

        public void AttackArchitecture(Architecture architecture)
        {
            if (architecture != null)
            {
                this.ChallengedInThisAttack = false;
                ArchitectureDamage damage = architecture.ReceiveAttackDamage(this.SendAttackDamage(architecture));
                this.StartAttackArchitecture(architecture, damage);
                if ((this.BaseAroundAttackRadius > 0) || (this.AroundAttackRadius > 0))
                {
                    int radius = Math.Max(this.BaseAroundAttackRadius, this.AroundAttackRadius);
                    foreach (Troop troop in this.GetAreaAttackTroops(this.Position, radius, true))
                    {
                         if ((troop != this) && (!this.TroopNoAccidentalInjury || !this.IsFriendly(troop.BelongedFaction))&& !AttackedTroopList.Contains(troop))//修正攻击所有相邻部队和AttackEveryAround同时存在会无限攻击城池上的部队
                        {
                            TroopDamage damage2 = troop.ReceiveAttackDamage(this.SendAttackDamage(troop, false, true));
                            this.StartAttackTroop(troop, damage2, true);
                        }
                    }
                }
            }
            ExtensionInterface.call("AttackArchitecture", new Object[] { Session.Current.Scenario, this, architecture });
        }

        public void AttackTroop(Troop troop)
        {
            //if (this.AutoCombatMethodID != -1)
            //{
            //    this.CurrentStratagem = null;
            //    this.CurrentCombatMethod = Session.Current.Scenario.GameCommonData.AllCombatMethods.GetCombatMethod(this.AutoCombatMethodID);
            //    this.CurrentCombatMethod.Apply(this);
            //    this.RefreshAllData();
            //}
            if (troop != null)
            {
                this.ChallengedInThisAttack = false;
                var splashHitTroops = new HashSet<Troop> { this, troop };
                TroopDamage damage2;
                TroopDamage damage = troop.ReceiveAttackDamage(this.SendAttackDamage(troop, false, false));
                if ((!damage.Waylay && !damage.AntiCounterAttack) && this.CounterAttackAvail(troop))
                {
                    damage2 = this.ReceiveAttackDamage(troop.SendAttackDamage(this, true, false));
                    damage.BeCountered = true;
                    damage.CounterDamage = damage2.Damage;
                    damage.CounterInjury = damage2.Injury;
                    damage.CounterCombativityDown = damage2.CounterCombativityDown;
                }
                if (this.PierceAttack || this.BasePierceAttack)
                {
                    foreach (Troop troop2 in this.GetTroopsBetween(troop))
                    {
                        if (splashHitTroops.Add(troop2) && (!this.TroopNoAccidentalInjury || !this.IsFriendly(troop2.BelongedFaction)))
                        {
                            damage2 = troop2.ReceiveAttackDamage(this.SendAttackDamage(troop2, false, true));
                            this.StartAttackTroop(troop2, damage2, true);
                        }
                    }
                }
                if (((this.AreaAttackRadius > 0) || (this.BaseAreaAttackRadius > 0)) || (this.StuntAttackRadius > 0))
                {
                    int radius = (this.AreaAttackRadius > this.BaseAreaAttackRadius) ? this.AreaAttackRadius : this.BaseAreaAttackRadius;
                    radius = (this.StuntAttackRadius > radius) ? this.StuntAttackRadius : radius;
                    foreach (Troop troop2 in this.GetAreaAttackTroops(troop.Position, radius, this.ScatteredShootingOblique))
                    {
                        if (splashHitTroops.Add(troop2) && (!this.TroopNoAccidentalInjury || !this.IsFriendly(troop2.BelongedFaction)))
                        {
                            damage2 = troop2.ReceiveAttackDamage(this.SendAttackDamage(troop2, false, true));
                            this.StartAttackTroop(troop2, damage2, true);
                        }
                    }
                }
                if ((this.BaseAroundAttackRadius > 0) || (this.AroundAttackRadius > 0))
                {
                    int radius = Math.Max(this.BaseAroundAttackRadius, this.AroundAttackRadius);
                    foreach (Troop troop2 in this.GetAreaAttackTroops(this.Position, radius, true))
                    {
                        if (splashHitTroops.Add(troop2) && (!this.TroopNoAccidentalInjury || !this.IsFriendly(troop2.BelongedFaction)))
                        {
                            damage2 = troop2.ReceiveAttackDamage(this.SendAttackDamage(troop2, false, true));
                            this.StartAttackTroop(troop2, damage2, true);
                        }
                    }
                }
                if (this.BaseAttackAllOffenceArea || this.AttackAllOffenceArea)
                {
                    foreach (var troop2 in GetAllOffenceAreaTroops(Position))
                    {
                        if (splashHitTroops.Add(troop2) && (!TroopNoAccidentalInjury || !IsFriendly(troop2.BelongedFaction)))
                        {
                            damage2 = troop2.ReceiveAttackDamage(SendAttackDamage(troop2, false, true));
                            StartAttackTroop(troop2, damage2, true);
                        }
                    }
                }
                this.StartAttackTroop(troop, damage, false);
            }
            ExtensionInterface.call("AttackTroop", new Object[] { Session.Current.Scenario, this, troop });
        }

        public bool AutoAvail()
        {
            return ((((this.StartingArchitecture == null) && (this.BelongedFaction != null)) || ((this.StartingArchitecture != null) && (this.StartingArchitecture.BelongedFaction != this.BelongedFaction))) || ((((this.StartingArchitecture != null) && (this.StartingArchitecture.BelongedFaction == this.BelongedFaction)) && ((this.StartingArchitecture.BelongedSection != null) && (this.StartingArchitecture.BelongedSection.AIDetail != null))) && !this.StartingArchitecture.BelongedSection.AIDetail.AutoRun));
        }

        private void BeAngry()
        {
            this.OutburstOffenceMultiple = 2;
            this.OutburstNeverBeIntoChaos = true;
            this.CurrentOutburstKind = OutburstKind.愤怒;

            eventManager.Publish(new OutburstEvent(this, CurrentOutburstKind));
            ExtensionInterface.call("BeAngry", new Object[] { Session.Current.Scenario, this });
        }

        private void BeQuiet()
        {
            this.OutburstDefenceMultiple = 2;
            this.OutburstPreventCriticalStrike = true;
            this.CurrentOutburstKind = OutburstKind.沉静;

            eventManager.Publish(new OutburstEvent(this, CurrentOutburstKind));
            ExtensionInterface.call("BeQuiet", new Object[] { Session.Current.Scenario, this });
        }

        public void BeRouted()
        {
            if (this.BelongedFaction == null)
            {
                Architecture startingArchitecture = this.StartingArchitecture;
                Troop orientationTroop = this.OrientationTroop;
                this.Destroy(true, true);
                if (startingArchitecture != null && startingArchitecture.RobberTroop == this)  //盗贼队
                {
                    startingArchitecture.RobberTroop = null;
                    startingArchitecture.RobberTroopID = -1;
                }
                if (orientationTroop != null)
                {
                    if (!orientationTroop.Destroyed
                        && orientationTroop.Status != TroopStatus.Chaos
                        && !orientationTroop.ProhibitAllAction
                        && !orientationTroop.IsConstructing
                        && orientationTroop.CanAttackAfterRout
                        && !orientationTroop.usedExtraAttackAfterRoutThisTurn)
                    {
                        orientationTroop.usedExtraAttackAfterRoutThisTurn = true;
                        orientationTroop.OperationDone = false;
                    }
                    else
                    {
                        orientationTroop.OperationDone = true;
                    }
                }
            }
            else
            {
                foreach (Point p in this.BaseViewArea.Area)
                {
                    Troop t = Session.Current.Scenario.GetTroopByPosition(p);
                    if (t != null)
                    {
                        if (this.BelongedFaction == t.BelongedFaction)
                        {
                            if (t.Morale > 0)
                            {
                                t.Morale -= (int)((12 - (t.Leader.Command / 10)) * Session.Current.Scenario.Parameters.TroopMoraleChange);
                                if (t != this)
                                {
                                    CheckTroopRout(t);
                                }
                            }
                        }
                        else
                        {
                            t.Morale += (int) (t.Leader.Command / 20 * Session.Current.Scenario.Parameters.TroopMoraleChange);
                        }

                    }
                }

                foreach (Person p in Persons)
                {
                    p.TempLoyaltyChange -= Math.Max(1, p.Ambition * 2 - p.PersonalLoyalty + 1);
                }

                if (IsTransport && WillArchitecture != null)
                {
                    WillArchitecture.SuspendTroopTransfer = 0;
                }
                bool flag = false;
                Faction f = this.BelongedFaction;
                Architecture starting = this.StartingArchitecture;

                var personList = persons.ToList();
                // GameObjectList persons = this.persons.GetList();
                this.persons.Clear();
                this.Destroy(true, true);

                float factor = -2f / Math.Max(1, personList.Count);

                foreach (var person in personList)
                {
                    foreach (var other in personList)
                    {
                        if (person == other) continue;

                        person.AdjustRelation(other, factor, -6);
                    }
                }

                foreach (var person in personList)
                {
                    Point from = Position;

                    if ((starting == null || f != starting.BelongedFaction) && f.Capital != null)
                    {
                        starting = f.Capital;
                    }

                    if (starting != null)
                    {
                        person.LocationArchitecture = starting;
                        person.MoveToArchitecture(starting, from);
                    }

                    person.LocationTroop = null;

                    int reputation = Leader == person ? 50 : 30;
                    person.DecreaseReputation(reputation);
                }

                if (flag)
                {
                    var list = new List<Troop>();
                    foreach (var troop in BelongedFaction.Troops)
                    {
                        if (troop != this)
                        {
                            list.Add(troop);
                        }
                    }

                    foreach (var troop in list)
                    {
                        troop.FactionDestroy();
                    }
                    this.BelongedFaction.Destroy();
                }
                if (this.OrientationTroop != null && !this.OrientationTroop.Destroyed
                    && this.OrientationTroop.Status != TroopStatus.Chaos
                    && !this.OrientationTroop.ProhibitAllAction
                    && !this.OrientationTroop.IsConstructing)
                {
                    bool canExtra = (this.OrientationTroop.CanAttackAfterRout || this.OrientationTroop.StuntCanAttackAfterRout)
                        && !this.OrientationTroop.usedExtraAttackAfterRoutThisTurn;
                    if (canExtra)
                    {
                        this.OrientationTroop.usedExtraAttackAfterRoutThisTurn = true;
                        this.OrientationTroop.OperationDone = false;
                    }
                    else
                    {
                        this.OrientationTroop.OperationDone = true;
                    }
                    if (!(this.OrientationTroop.OperationDone || this.OrientationTroop.QueueEnded))
                    {
                        OrientationTroop.AttackedTroopList.Clear();
                    }
                }
                else if (this.OrientationTroop != null)
                {
                    this.OrientationTroop.OperationDone = true;
                }
            }
            ExtensionInterface.call("BeRouted", new Object[] { Session.Current.Scenario, this });
        }

        private Point getClosestPointOnPath(List<Point> p, out int index)
        {
            Point result = p[0];
            index = 0;
            int shortest = int.MaxValue;
            for (int i = 0; i < p.Count; ++i)
            {
                int distance = Session.Current.Scenario.GetSimpleDistance(this.Position, p[i]) - i;
                if (distance <= shortest)
                {
                    result = p[i];
                    index = i;
                    shortest = distance;
                }
            }
            return result;
        }

        private bool ConstructTruePath(List<Point> reference, MilitaryKind kind)
        {
            int minDistance = int.MaxValue;
            Point closestPoint = reference[0];

            // find and go to reference path
            List<Point> onReference = new List<Point>(reference);
            int i = 0;
            foreach (Point p in reference)
            {
                int distance = Session.Current.Scenario.GetSimpleDistance(this.Position, p);
                if (distance < minDistance)
                {
                    minDistance = distance;
                    closestPoint = p;
                    onReference.RemoveRange(0, i + 1);
                    i = 0;
                }
                else
                {
                    i++;
                }
            }

            // create path from here to reference path
            List<Point> section;
            if (minDistance > 0)
            {
                this.pathFinder.GetFirstTierPath(this.Position, closestPoint, kind);
                if (this.FirstTierPath == null) return false;
                section = new List<Point>(this.FirstTierPath);
                section.AddRange(onReference);
            }
            else
            {
                section = new List<Point>();
                section.Add(this.Position);
                section.AddRange(onReference);
            }

            // create path from end of reference path to destination
            if (section[section.Count - 1] != this.Destination)
            {
                this.pathFinder.GetFirstTierPath(section[section.Count - 1], this.Destination, kind);
                if (this.FirstTierPath == null) return false;
                section.RemoveAt(section.Count - 1);
                this.FirstTierPath.InsertRange(0, section);
            }
            else
            {
                this.FirstTierPath = section;
            }

            this.FirstIndex = 0;

            this.SecondTierPath = null;
            this.ThirdTierPath = null;
            this.SecondIndex = 0;
            this.ThirdIndex = 0;

            return true;

        }

        private int cannotFindRouteRounds = 0;
        private bool BuildThreeTierPath(MilitaryKind kind)
        {
            if (this.Destroyed) return false;

            bool path = false;
            if (!this.HasPath)
            {
                if (this.BelongedFaction != null && !Session.Current.Scenario.IsPlayer(this.BelongedFaction) && this.TargetArchitecture == null && !this.IsViewingWillArchitecture() &&
                    this.TargetTroop == null && this.BelongedLegion != null && this.BelongedLegion.Kind == LegionKind.Offensive)
                {
                    MilitaryKind trueKind = this.Army.KindID == 28 ? this.Army.RealMilitaryKind : this.Army.Kind;
                    List<Point> refPath = null;
                    bool aapUsable = this.StartingArchitecture.GetAllContactArea().Area.Contains(this.Position);
                    if (aapUsable && Session.Current.Scenario.pathCache.ContainsKey(new PathCacheKey(this.StartingArchitecture, this.WillArchitecture, trueKind)))
                    {
                        refPath = Session.Current.Scenario.pathCache[new PathCacheKey(this.StartingArchitecture, this.WillArchitecture, trueKind)];
                    }
                    if (refPath != null && refPath.Count > 0 && aapUsable)
                    {
                        path = ConstructTruePath(refPath, kind);
                    }
                    else if (refPath == null && (this.StartingArchitecture != this.WillArchitecture || !aapUsable))
                    {
                        Point? p1;
                        Point? p2;
                        // 出发建筑的点应该包括建筑邻近的点
                        GameArea startingArea = new GameArea();
                        foreach (Point p in this.StartingArchitecture.ContactArea.Area)
                            startingArea.AddPoint(p);
                        foreach (Point p in this.StartingArchitecture.ArchitectureArea.Area)
                            startingArea.AddPoint(p);
                        startingArea.Centre = this.StartingArchitecture.ArchitectureArea.Centre;

                        GameArea willArea = new GameArea();
                        foreach (Point p in this.WillArchitecture.ArchitectureArea.Area)
                            willArea.AddPoint(p);
                        willArea.Centre = this.WillArchitecture.ArchitectureArea.Centre;

                        Session.Current.Scenario.GetClosestPointsBetweenTwoAreas(startingArea, willArea, out p1, out p2);
                        if (p1.HasValue && p2.HasValue)
                        {
                            bool ftPath = this.pathFinder.GetFirstTierPath(p1.Value, p2.Value, kind);
                            if (ftPath)
                            {
                                if (this.FirstTierPath != null && this.FirstTierPath.Count > 0)
                                {
                                    // 去除多余的点
                                    int i = 0;
                                    while (startingArea.HasPoint(this.FirstTierPath[i]))
                                    {
                                        i++;
                                        if (i >= this.FirstTierPath.Count)
                                        {
                                            i = this.FirstTierPath.Count - 1;
                                            break;
                                        }
                                    }
                                    this.FirstTierPath.RemoveRange(0, i);
                                    i = this.FirstTierPath.Count - 1;
                                    while (willArea.HasPoint(this.FirstTierPath[i]))
                                    {
                                        i--;
                                        if (i < 0)
                                        {
                                            i = 0;
                                            break;
                                        }
                                    }
                                    this.FirstTierPath.RemoveRange(i + 1, this.FirstTierPath.Count - i - 1);

                                    if (aapUsable)
                                    {
                                        Session.Current.Scenario.pathCache[new PathCacheKey(this.StartingArchitecture, this.WillArchitecture, this.Army.Kind)] = this.FirstTierPath;
                                    }
                                    path = ConstructTruePath(this.FirstTierPath, kind);
                                }
                                else
                                {
                                    if (aapUsable)
                                    {
                                        Session.Current.Scenario.pathCache[new PathCacheKey(this.StartingArchitecture, this.WillArchitecture, this.Army.Kind)] = new List<Point>();
                                    }
                                }
                            }
                        }
                    }
                    else if (refPath == null || refPath.Count == 0)
                    {
                        if (this.Army.Kind.Movability > new List<int>(this.Army.Kind.Adaptabilities).Min())
                        {
                            this.StartingArchitecture.actuallyUnreachableArch.Add(this.WillArchitecture);
                        }
                        this.GoBack();
                        return false;
                    }
                }

                if (!path)
                {
                    this.EnableOneAdaptablility = true;
                    bool flag2 = false;
                    if ((this.BelongedFaction != null) && !GameObject.GetChance(0x21))
                    {
                        flag2 = true;
                        foreach (Troop troop in this.BelongedFaction.Troops)
                        {
                            if (!((troop == this) || troop.Destroyed))
                            {
                                Session.Current.Scenario.SetPenalizedMapDataByPosition(troop.Position, this.RealMovability);
                            }
                        }
                    }
                    path = this.pathFinder.GetPath(this.Position, this.Destination, kind);
                    if ((this.BelongedFaction != null) && flag2)
                    {
                        foreach (Troop troop in this.BelongedFaction.Troops)
                        {
                            if (!((troop == this) || troop.Destroyed))
                            {
                                Session.Current.Scenario.ClearPenalizedMapDataByPosition(troop.Position);
                            }
                        }
                    }
                    this.EnableOneAdaptablility = false;
                    if ((this.ThirdTierPath != null) && (this.SecondTierPath == null))
                    {
                        if (!path)
                        {
                            path = this.pathFinder.GetSecondTierPath(this.Position, this.GetSecondTierDestinationFromThirdTier(kind), kind);
                        }
                        else
                        {
                            this.pathFinder.GetSecondTierPath(this.Position, this.GetSecondTierDestinationFromThirdTier(kind), kind);
                        }
                    }
                    if ((this.SecondTierPath != null) && (this.FirstTierPath == null))
                    {
                        if (!path)
                        {
                            path = this.pathFinder.GetFirstTierPath(this.Position, this.GetFirstTierDestinationFromSecondTier(kind), kind);
                        }
                        else
                        {
                            this.pathFinder.GetFirstTierPath(this.Position, this.GetFirstTierDestinationFromSecondTier(kind), kind);
                        }
                    }
                }
                if (this.FirstTierPath != null)
                {
                    if (this.FirstTierPath.Count > 1)
                    {
                        this.HasPath = true;
                    }
                    cannotFindRouteRounds = 0;
                    return path;
                }
                if (this.Status != TroopStatus.Normal)
                {
                    cannotFindRouteRounds = 0;
                    return path;
                }
                if (((((this.BelongedFaction != null) && (this.BelongedLegion != null)) && ((this.BelongedLegion.Kind == LegionKind.Offensive) && (this.StartingArchitecture != null))) &&
                    (this.StartingArchitecture.BelongedFaction == this.BelongedFaction)) && this.StartingArchitecture.ViewTroop(this) && (this.BelongedLegion.Troops.Count == 1))
                {
                    Routeway existingRouteway = this.StartingArchitecture.GetExistingRouteway(this.BelongedLegion.WillArchitecture);
                    if (existingRouteway != null)
                    {
                        Session.Current.Scenario.RemoveRouteway(existingRouteway);
                    }
                    Point key = new Point(this.StartingArchitecture.ID, this.BelongedLegion.WillArchitecture.ID);
                    if (!this.BelongedFaction.ClosedRouteways.ContainsKey(key))
                    {
                        this.BelongedFaction.ClosedRouteways.Add(key, null);
                    }
                }
                if (this.CanEnter() && this.Army.Kind.Movability > 1 && this.realDestination == this.Destination)//this.realDestination == this.Destination经过自己方城取消自动进入
                {
                    this.Enter();
                    cannotFindRouteRounds = 0;
                    return path;
                }
                if (cannotFindRouteRounds > 5)
                {
                    this.GoBack();
                }
                else
                {
                    cannotFindRouteRounds++;
                }

                eventManager.Publish(new PathNotFoundEvent(this));
            }
            return path;
        }

        public void BurntBySpreadFire()
        {
            eventManager.Publish(new SpreadBurntEvent(this));
        }

        private void CallDestroy()
        {
            if (WillArchitecture.Endurance < WillArchitecture.EnduranceCeiling * 0.1) return;

            Person current;
            var list = new List<Person>();

            foreach (var node in WillArchitecture.AIAllLinkNodes.Values)
            {
                var nodeA = node.A;

                if (nodeA.BelongedFaction == BelongedFaction 
                    && nodeA.Fund >= nodeA.DestroyArchitectureFund 
                    && nodeA.BelongedSection != null 
                    && nodeA.BelongedSection.AIDetail.AllowOffensiveTactics 
                    && nodeA.RecentlyAttacked <= 0)
                {
                    //using (IEnumerator enumerator2 = node.A.Persons.GetEnumerator())
                    IEnumerator enumerator2 = nodeA.MovablePersons.GetEnumerator();
                    {
                        while (enumerator2.MoveNext())
                        {
                            current = (Person)enumerator2.Current;
                            list.Add(current);
                        }
                    }

                    if (list.Count >= 10)
                    {
                        break;
                    }
                }
            }

            if (list.Count == 0) return;

            if (list.Count > 1)
            {
                list.Sort((a, b) => b.DestroyAbility.CompareTo(a.DestroyAbility));
            }

            current = list[GameObject.Random(list.Count / 2)] as Person;
            if (GameObject.GetChance(GameObject.Random(current.DestroyAbility - 150)) && (GameObject.Random(current.NonFightingNumber) > GameObject.Random(current.FightingNumber)))
            {
                current.GoForDestroy(WillArchitecture.Position);
            }
        }

        private void CallInformation()
        {
            this.BelongedLegion.CallInformation();
        }

        private void CallInstigate()
        {
            if (!GameObject.GetChance(100 - WillArchitecture.noEscapeChance * 2)) return;
            if (WillArchitecture.Endurance < WillArchitecture.EnduranceCeiling * 0.2) return;

            var candidates = CollectInstigateCandidates();
            if (candidates.Count == 0) return;

            candidates.Sort((a, b) => b.InstigateAbility.CompareTo(a.InstigateAbility));

            // Pick randomly from the top half by instigate ability
            var person = candidates[GameObject.Random(Math.Max(1, candidates.Count / 2))];

            if (CanInstigate(person))
            {
                person.GoForInstigate(WillArchitecture.Position);
            }
        }

        private List<Person> CollectInstigateCandidates()
        {
            const int MaxCandidates = 10;
            var result = new List<Person>();

            foreach (var link in WillArchitecture.AIAllLinkNodes.Values)
            {
                var arch = link.A;

                // 港口的军区有可能丢失，这样避免跳出
                if (arch.BelongedFaction == null) continue;
                if (!IsValidInstigateSource(arch)) continue;

                foreach (Person p in arch.MovablePersons)
                {
                    result.Add(p);
                }

                if (result.Count >= MaxCandidates) break;
            }

            return result;
        }

        private bool IsValidInstigateSource(Architecture arch)
        {
            return arch.BelongedFaction == BelongedFaction
                && arch.Fund >= arch.InstigateArchitectureFund
                && arch.BelongedSection.AIDetail.AllowOffensiveTactics
                && arch.RecentlyAttacked <= 0;
        }

        private static bool CanInstigate(Person person)
        {
            return GameObject.GetChance(GameObject.Random(person.InstigateAbility - 150))
                && GameObject.Random(person.NonFightingNumber) > GameObject.Random(person.FightingNumber);
        }

        private void CallRoutewayHelp()
        {
            if (this.BelongedFaction == null || this.BelongedLegion == null) return;
            if (!this.IsFriendlyWithoutTruce(this.BelongedLegion.WillArchitecture.BelongedFaction) && ((this.BelongedLegion.PreferredRouteway != null) && (this.BelongedLegion.PreferredRouteway.BelongedFaction != null)))
            {
                Architecture destinationArchitecture = this.BelongedLegion.PreferredRouteway.DestinationArchitecture;
                if (((destinationArchitecture != null) && (destinationArchitecture.BelongedFaction != this.BelongedFaction)) && this.IsBaseViewingArchitecture(destinationArchitecture))
                {
                    Point? routewayWaterOrientation;
                    if ((this.Army.Kind.Type == MilitaryType.Navy) && destinationArchitecture.IsBesideWater)
                    {
                        routewayWaterOrientation = this.GetRoutewayWaterOrientation(this.BelongedLegion.PreferredRouteway, destinationArchitecture);
                        if (routewayWaterOrientation.HasValue)
                        {
                            this.BelongedLegion.PreferredRouteway.ExtendTo(routewayWaterOrientation.Value);
                        }
                    }
                    else if (destinationArchitecture.AreaCount >= 4)
                    {
                        routewayWaterOrientation = this.GetRoutewayNormalOrientation(this.BelongedLegion.PreferredRouteway, destinationArchitecture);
                        if (routewayWaterOrientation.HasValue)
                        {
                            this.BelongedLegion.PreferredRouteway.ExtendTo(routewayWaterOrientation.Value);
                        }
                    }
                }
            }
        }

        private void CallTacticsHelp()
        {
            if (this.BelongedFaction == null || this.BelongedLegion == null || this.BelongedLegion.BelongedFaction == null) return;
            if (((this.WillArchitecture.BelongedFaction != null) && !this.IsFriendlyWithoutTruce(this.WillArchitecture.BelongedFaction)) && (Session.Current.Scenario.GetDistance(this.Position, this.WillArchitecture.Position) <= 10.0))
            {
                if (this.BelongedFaction.IsArchitectureKnown(this.WillArchitecture) || GameObject.GetChance(0x21))
                {
                    if (GameObject.GetChance(15))
                    {
                        if (this.WillArchitecture.Kind.HasDomination)
                        {
                            if (this.WillArchitecture.Domination >= (this.WillArchitecture.DominationCeiling * 0.8))
                            {
                                if ((this.WillArchitecture.Morale >= (this.WillArchitecture.MoraleCeiling * 0.6)) || (this.WillArchitecture.Endurance < (this.WillArchitecture.EnduranceCeiling * 0.2)))
                                {
                                    this.CallDestroy();
                                }
                                else
                                {
                                    this.CallInstigate();
                                }
                            }
                            else if (this.WillArchitecture.Domination >= (this.WillArchitecture.DominationCeiling * 0.5))
                            {
                                if ((this.WillArchitecture.Morale >= (this.WillArchitecture.MoraleCeiling * 0.3)) || (this.WillArchitecture.Endurance < (this.WillArchitecture.EnduranceCeiling * 0.2)))
                                {
                                    this.CallDestroy();
                                }
                                else
                                {
                                    this.CallInstigate();
                                }
                            }
                            else
                            {
                                this.CallInstigate();
                            }
                        }
                        else
                        {
                            this.CallDestroy();
                        }
                    }
                }
                else
                {
                    if (this.BelongedFaction != null && !this.BelongedFaction.GettingInformationArchitectures().Contains(this.WillArchitecture))
                    {
                        this.CallInformation();
                    }
                }
            }
        }

        public bool CanAttack(Troop troop)
        {
            if (troop.IsInArchitecture)
            {
                return (this.AirOffence && this.OffenceArea.HasPoint(troop.Position));
            }
            return this.OffenceArea.HasPoint(troop.Position);
        }

        public bool CanAttack(Architecture architecture)
        {
            foreach (Point p in architecture.ArchitectureArea.Area) {
                if (this.OffenceArea.HasPoint(p))
                {
                    return true;
                }
            }
            return false;
        }

        public bool CanStratagem(Troop troop)
        {
            return this.StratagemArea.HasPoint(troop.Position);
        }

        public bool CancelCombatMethodAvail()
        {
            return ((this.CurrentCombatMethod != null) && !this.CombatMethodApplied);
        }

        public bool CancelStratagemAvail()
        {
            return ((this.Status == TroopStatus.Ambushing) || ((this.CurrentStratagem != null) && !this.StratagemApplyed));
        }

        public bool CancelStuntAvail()
        {
            return ((this.CurrentStunt != null) && (this.StuntDayLeft == 0));
        }

        public bool CanEnter()
        {
            if (IsRobber || !CanMoveAndEnterAnyway()) return false;
            
            EnterList.Clear();

            foreach (var architecture in Session.Current.Scenario.GetHighViewingArchitecturesByPosition(Position))
            {
                if (architecture.BelongedFaction == BelongedFaction && architecture.GetTroopEnterableArea(this).HasPoint(Position))
                {
                    EnterList.Add(architecture);
                }
            }
            return (EnterList.Count > 0);
        }

        public bool ArrivedAtWillArchitecture()
        {
            if (this.IsRobber)
            {
                return false;
            }
            if (!this.CanMoveAndEnterAnyway())
            {
                return false;
            }
            if (this.BelongedLegion != null && this.BelongedLegion.Kind == LegionKind.Defensive && this.WillArchitecture.HasHostileTroopsInView() && !this.IsTransport)
            {
                return false;
            }
            if (this.WillArchitecture.BelongedFaction != this.BelongedFaction && this.WillArchitecture.Endurance > 0)
            {
                return false;
            }
            if (this.HasHostileTroopInView() && !this.IsTransport)
            {
                return false;
            }
            //停战退兵
            if (this.BelongedFaction.IsFriendly(this.WillArchitecture.BelongedFaction) && this.BelongedFaction != this.WillArchitecture.BelongedFaction)
            {
                return false;
            }

            if (Session.Current.Scenario.GetArchitectureByPositionNoCheck(this.Position) == this.WillArchitecture)
            {
                return true;
            }
            if (Session.Current.Scenario.GetArchitectureByPosition(new Point(this.Position.X - 1, this.Position.Y)) == this.WillArchitecture)
            {
                return true;
            }
            if (Session.Current.Scenario.GetArchitectureByPosition(new Point(this.Position.X + 1, this.Position.Y)) == this.WillArchitecture)
            {
                return true;
            }
            if (Session.Current.Scenario.GetArchitectureByPosition(new Point(this.Position.X, this.Position.Y - 1)) == this.WillArchitecture)
            {
                return true;
            }
            if (Session.Current.Scenario.GetArchitectureByPosition(new Point(this.Position.X, this.Position.Y + 1)) == this.WillArchitecture)
            {
                return true;
            }
            return false;
        }

        public bool Canrucheng()
        {
            if (this.IsRobber || this.IsConstructing)
            {
                return false;
            }
            if (this.IsDeployedEngineer && EngineerBlueprint.IsFieldFortificationKind(this.Army.DeployedKindId))
            {
                return false;
            }
            if (!this.CanMoveAndEnterAnyway())
            {
                return false;
            }

            return (this.BelongedFaction.ArchitectureCount > 0);
        }

        public bool CanOccupy()
        {
            if (!this.IsRobber)
            {
                if (!this.ControlAvail())
                {
                    return false;
                }
                Architecture architectureByPositionNoCheck = Session.Current.Scenario.GetArchitectureByPositionNoCheck(this.Position);
                if (architectureByPositionNoCheck != null)
                {
                    return (!architectureByPositionNoCheck.IsFriendly(this.BelongedFaction) && !architectureByPositionNoCheck.HasContactHostileTroop(this.BelongedFaction));
                }
            }
            return false;
        }

        private void CastTroop(Troop troop)
        {
            if (troop != null)
            {
                if (this.AreaStratagemRadius > 0)
                {
                    foreach (Troop troop2 in this.GetAreaCastTroops(troop.Position, this.AreaStratagemRadius, false))
                    {
                        if ((troop2 != troop) && (troop2 != this))
                        {
                            AreaStratagemTroops.Add(troop2);
                        }
                    }
                }
                this.StartCastTroop(troop);
            }
        }

        public void ChangeFaction(Faction faction)
        {
            var oldFaction = this.BelongedFaction;
            if ((faction != null) && (this.BelongedFaction != null))
            {
                if (this.BelongedLegion != null && this.BelongedLegion.BelongedFaction != null && this.BelongedLegion.BelongedFaction != faction)
                {
                    this.BelongedLegion.BelongedFaction.RemoveLegion(this.BelongedLegion);
                    faction.AddLegion(this.BelongedLegion);
                    if ((this.BelongedLegion.Kind == LegionKind.Offensive) && (this.BelongedLegion.WillArchitecture.BelongedFaction == faction))
                    {
                        this.BelongedLegion.Kind = LegionKind.Defensive;
                    }
                }
                this.BelongedFaction.Troops.Remove(this);
                this.BelongedFaction.RemoveTroopKnownAreaData(this);
                this.BelongedFaction.RemoveMilitary(this.Army);
                this.BelongedFaction = null;
                faction.AddTroop(this);
                faction.AddTroopKnownAreaData(this);

                foreach (var captive in Captives)
                {
                    if (captive.CaptiveFaction == faction)
                    {
                        captive.CaptivePerson.SetBelongedCaptive(null, PersonStatus.Normal);
                        captive.CaptivePerson.MoveToArchitecture(captive.CaptiveFaction.Capital, Position, true, false, oldFaction);
                        // Session.Current.Scenario.Captives.Remove(captive);
                    }
                }

                faction.AddMilitary(Army);
                foreach (var person in Persons)
                {
                    person.StripIneligibleOfficesForFaction(faction);
                }
                RefreshWithPersonList(Persons);
            }
        }

        /// <summary>
        /// 整支部队归降时，不愿跟随而离去的士兵比例
        /// </summary>
        const float DefectQuantityLossRate = 0.2f;

        /// <summary>
        /// 整支部队归降时下降的士气
        /// </summary>
        const int DefectMoraleLoss = 20;

        /// <summary>
        /// 整支部队归降：脱离原军团，出发城池改为starting，加入follow所在军团并沿用它的行动目标，本回合不再行动。部分士兵离去，士气下降
        /// </summary>
        /// <param name="follow">说服者所在部队，已不在部队里时为null，归降部队原地待命</param>
        public void DefectTo(Faction faction, Architecture starting, Troop follow)
        {
            this.BelongedLegion?.RemoveTroop(this);  //否则ChangeFaction会把整个军团带过去
            this.ChangeFaction(faction);

            if (starting != null)
            {
                this.StartingArchitecture = starting;
            }

            if (follow != null)
            {
                follow.BelongedLegion?.AddTroop(this);
                this.WillArchitecture = follow.WillArchitecture;
                this.TargetArchitecture = follow.TargetArchitecture;
                this.TargetTroop = follow.TargetTroop == this ? null : follow.TargetTroop;
                //follow正站着不动或正冲着自己来时原地待命，不去挤它的位置
                this.RealDestination = follow.RealDestination == follow.Position || follow.TargetTroop == this ? this.Position : follow.RealDestination;
                this.mingling = follow.mingling;
                this.ManualControl = follow.ManualControl;
            }
            else
            {
                this.WillArchitecture = this.StartingArchitecture;
                this.TargetArchitecture = null;
                this.TargetTroop = null;
                this.RealDestination = this.Position;
                this.ManualControl = false;
            }

            this.MovabilityLeft = -1;
            this.OperationDone = true;

            this.DecreaseQuantity((int)(this.Quantity * DefectQuantityLossRate));
            this.DecreaseMorale(DefectMoraleLoss);
        }

        public void ChangeCombativity(int offset)
        {
            if (offset > 0)
            {
                IncreaseCombativity(offset);
            }
            else if (offset < 0)
            {
                DecreaseCombativity(Math.Abs(offset));
            }
        }

        public void ChangeMorale(int offset)
        {
            if (offset > 0)
            {
                this.IncreaseMorale(offset);
                if (this.PreAction == TroopPreAction.None)
                {
                    this.PreAction = TroopPreAction.Inspire;
                }
            }
            else if (offset < 0)
            {
                this.DecreaseMorale(Math.Abs(offset));
            }
        }

        private void CheckCaptiveBeforeRout(Troop enemy)
        {
            if (!CanCapture(enemy)) return;

            var captured = new List<Person>();

            float extra = (!Session.Current.Scenario.IsPlayer(BelongedFaction) && Session.Current.Scenario.IsPlayer(enemy.BelongedFaction))
                          ? Session.Parameters.AIExtraPerson
                          : 1;
            int chance = (int)(captureChance * extra);

            foreach (Person person in enemy.Persons)
            {
                if (person.ImmunityOfCaptive) continue;

                if ((!GameObject.GetChance(person.ChanceOfNoCapture) && GameObject.Random(CaptiveAblility) > GameObject.Random(person.CaptiveAbility + 200))
                    || GameObject.GetChance(chance))
                {
                    captured.Add(person);
                }
            }

            // 调整俘虏与部队人物的关系
            if (captured.Count > 0)
            {
                float negativeFactor = -4f / Math.Max(1, persons.Count);

                foreach (var person in captured)
                {
                    CatchCaptiveFromTroop(person);

                    AdjustRelationWithAll(person, negativeFactor, -6);

                    ExtensionInterface.call("CapturedByTroop", new Object[] { Session.Current.Scenario, this, person });
                }
                
                eventManager.Publish(new GetNewCaptiveEvent(this, captured));
            }

            //调整己方人物关系
            float factor = 2f / Math.Max(1, persons.Count);

            foreach (Person person in Persons)
            {
                AdjustRelationWithAll(person, factor, 3);
            }
        }

        /// <summary>
        /// 敌方部队人员是否可被俘虏
        /// </summary>
        /// <param name="enemy"></param>
        /// <returns></returns>
        private bool CanCapture(Troop enemy)
        {
            return BelongedFaction != null 
                   && enemy.BelongedFaction != null 
                   && !enemy.ImmunityOfCaptive 
                   && BelongedFaction != enemy.BelongedFaction 
                   && !enemy.IsInArchitecture;
        }

        /// <summary>
        /// 调整跟部队内所有人物的关系
        /// </summary>
        /// <param name="person"></param>
        /// <param name="factor"></param>
        /// <param name="adjust"></param>
        private void AdjustRelationWithAll(Person person, float factor, int adjust)
        {
            foreach (Person other in Persons)
            {
                if (person == other) continue;

                person.AdjustRelation(other, factor, adjust);
            }
        }

        public void CatchCaptiveFromTroop(Person person)
        {
            person.BelongedTroop.persons.Remove(person);
            Captive captive = Captive.Create(person, this.BelongedFaction);
            if (captive != null)
            {
                captive.CaptivePerson.AdjustRelation(this.Leader, -1f, -2);
                this.AddCaptive(captive);
            }
            person.LocationTroop = this;

            this.Leader.CaptiveCount++;
            this.Army.CaptiveCount++;
        }

        /// <summary>
        /// 占领时检查俘虏
        /// </summary>
        /// <param name="a"></param>
        private void CheckCaptiveOnOccupy(Architecture architecture)
        {
            if (BelongedFaction == null || architecture.BelongedFaction == null) return;

            var captured = new List<Person>();

            float extra = (!Session.Current.Scenario.IsPlayer(BelongedFaction) && Session.Current.Scenario.IsPlayer(architecture.BelongedFaction))
                          ? Session.Parameters.AIExtraPerson
                          : 1;
            int chance = (int)(captureChance * extra);

            foreach (Person person in architecture.Persons)
            {
                if (person.ImmunityOfCaptive) continue;

                if ((!GameObject.GetChance(person.ChanceOfNoCapture) && GameObject.Random(CaptiveAblility) > GameObject.Random(person.CaptiveAbility + 200))
                    || GameObject.GetChance(chance))
                {
                    captured.Add(person);
                }
            }

            if (captured.Count > 0)
            {
                foreach (var person in captured)
                {
                    var captive = Captive.Create(person, BelongedFaction);
                    if (captive != null)
                    {
                        captive.CaptivePerson.AdjustRelation(Leader, -1f, -2);
                        AddCaptive(captive);
                    }
                    person.LocationArchitecture = null;
                    person.LocationTroop = this;

                    Leader.CaptiveCount++;
                    Army.CaptiveCount++;

                    ExtensionInterface.call("CapturedByTroopOccupy", new Object[] { Session.Current.Scenario, this, person });
                }

                eventManager.Publish(new GetNewCaptiveEvent(this, captured));
            }
        }

        private void CheckCurrentPosition()
        {
            if (Session.Current.Scenario.FirePositions.Contains(Position))
            {
                ReceiveFireDamage(Session.Parameters.FireDamageScale * Session.Current.Scenario.GetTerrainDetailByPositionNoCheck(Position).FireDamageRate);
            }
        }

        private bool CheckPositionRouteway()
        {
            foreach (Routeway routeway in Session.Current.Scenario.GetActiveRoutewayListByPosition(this.Position))
            {
                if (!this.IsFriendlyWithoutTruce(routeway.BelongedFaction))
                {
                    return true;
                }
            }
            return false;
        }

        private bool CheckReLaunchPathFinder(MilitaryKind kind)
        {
            bool secondTierPath = false;
            if (((((this.SecondTierPath != null) && (this.ThirdTierPath != null)) && (this.SecondTierPath.Count > 0)) && ((this.Movability == this.MovabilityLeft) && (this.SecondTierPath[this.SecondTierPath.Count - 1] != GetSecondTierCoordinate(this.Destination)))) && ReLaunchSecondPathFinder(this.Position, this.GetCentrePointInThirdTierPosition(this.ThirdTierPath[this.ThirdIndex])))
            {
                if (!secondTierPath)
                {
                    secondTierPath = this.pathFinder.GetSecondTierPath(this.Position, this.GetSecondTierDestinationFromThirdTier(kind), kind);
                }
                else
                {
                    this.pathFinder.GetSecondTierPath(this.Position, this.GetSecondTierDestinationFromThirdTier(kind), kind);
                }
            }
            if (((((this.FirstTierPath != null) && (this.SecondTierPath != null)) && (this.FirstTierPath.Count > 0)) && ((this.Movability == this.MovabilityLeft) && (this.FirstTierPath[this.FirstTierPath.Count - 1] != this.Destination))) && ReLaunchFirstPathFinder(this.Position, this.GetCentrePointInSecondTierPosition(this.SecondTierPath[this.SecondIndex])))
            {
                if (!secondTierPath)
                {
                    return this.pathFinder.GetFirstTierPath(this.Position, this.GetFirstTierDestinationFromSecondTier(kind), kind);
                }
                this.pathFinder.GetFirstTierPath(this.Position, this.GetFirstTierDestinationFromSecondTier(kind), kind);
            }
            return secondTierPath;
        }

        public void RefreshAfterLosePerson()
        {
            if (Destroyed) return;

            if (PersonCount == 0)
            {
                //CheckTroopRout(this);
            }
            else
            {
                RefreshWithPersonList(Persons);
            }
        }

        public void ChangeLeader()
        {
            Person leader = PersonCount == 1 ? Persons[0] : Persons.MaxBy(x => x.Strength);
            SetLeader(leader);
        }

        public static void CheckTroopRout(Troop receiving)
        {
            if (!receiving.Destroyed && ((receiving.Quantity <= 0) || (receiving.Morale <= 0) || receiving.PersonCount == 0))
            {
                EventManager.Instance.Publish(new RoutedEvent(null, receiving));

                TileAnimation animation = Session.Current.Scenario.GeneratorOfTileAnimation.AddTileAnimation(TileAnimationKind.被击破, receiving.Position, false);
                if (animation != null)
                {
                    receiving.TryToPlaySound(receiving.Position, GetSoundPath(receiving, animation.LinkedAnimation));
                }
                if (receiving.BelongedFaction != null)
                {
                    receiving.IncreaseRoutExperience(false);
                    receiving.AddRoutedCount();
                    receiving.ReleaseCaptiveBeforeBeRouted();
                }
                Session.MainGame.mainGameScreen.OnTroopRout(null, receiving);
                receiving.BeRouted();
            }
        }

        public static void CheckTroopRout(Troop sending, Troop receiving)
        {
            if (!receiving.Destroyed && ((receiving.Quantity <= 0) || (receiving.Morale <= 0) || receiving.PersonCount == 0))
            {
                Faction belongedFaction = null;
                Person leader = null;
                if (receiving.BelongedFaction != null)
                {
                    belongedFaction = receiving.BelongedFaction;
                    leader = belongedFaction.Leader;
                }

                EventManager.Instance.Publish(new RoutEvent(sending, receiving));

                EventManager.Instance.Publish(new RoutedEvent(receiving, sending));

                GameObjects.Animations.TileAnimation animation = Session.Current.Scenario.GeneratorOfTileAnimation.AddTileAnimation(TileAnimationKind.被击破, receiving.Position, false);
                if (animation != null)
                {
                    receiving.TryToPlaySound(receiving.Position, GetSoundPath(receiving, animation.LinkedAnimation));
                }
                if ((sending.BelongedFaction != null) && (belongedFaction != null))
                {
                    Session.Current.Scenario.ChangeDiplomaticRelation(sending.BelongedFaction.ID, receiving.BelongedFaction.ID, -10);
                    Session.Current.Scenario.ReflectDiplomaticRelations(sending.BelongedFaction.ID, receiving.BelongedFaction.ID, -10);
                }
                foreach (Point a in receiving.ViewArea.Area)
                {
                    Troop t = Session.Current.Scenario.GetTroopByPositionNoCheck(a);
                    if (t != null)
                    {
                        if (t.BelongedFaction == receiving.BelongedFaction)
                        {
                            t.DecreaseMorale(10 - (t.Leader.Command / 20));
                        }
                        else if (t.BelongedFaction == sending.BelongedFaction)
                        {
                            t.IncreaseMorale(t.Leader.Command / 20 + 5);
                        }
                    }
                }
                foreach (Person p in sending.persons)
                {
                    if (sending.Leader == p)
                    {
                        p.IncreaseReputation(75);
                        p.IncreaseOfficerMerit(75);
                    }
                    else
                    {
                        p.IncreaseReputation(50);
                        p.IncreaseOfficerMerit(50);
                    }
                }
                if (sending.BelongedFaction != null)
                {
                    sending.IncreaseRoutExperience(true);
                    sending.AddRoutCount();
                    foreach (var troop in sending.friendlyTroopsInView)
                    {
                        if (troop == sending) continue;

                        foreach (Person p in troop.persons)
                        {
                            foreach (Person q in sending.persons)
                            {
                                if (GameObject.GetChance((p.Uncruelty * 5 + q.Glamour / 2) / 2))
                                {
                                    p.AdjustRelation(q, 1f / Math.Max(1, sending.persons.Count), 2);
                                }
                            }
                        }
                    }
                    foreach (Troop t in sending.hostileTroopsInView)
                    {
                        if (t == sending) continue;
                        foreach (Person p in t.persons)
                        {
                            foreach (Person q in sending.persons)
                            {
                                if (GameObject.GetChance(((5 - p.PersonalLoyalty) * 10 - q.Glamour / 2) / 2))
                                {
                                    p.AdjustRelation(q, -1f / Math.Max(1, sending.persons.Count), -2);
                                }
                            }
                        }
                    }
                    foreach (Person p in sending.persons)
                    {
                        foreach (Person q in sending.persons)
                        {
                            if (p == q) continue;
                            if (GameObject.GetChance(p.Uncruelty * 5 + q.Glamour / 2))
                            {
                                p.AdjustRelation(q, 2f / Math.Max(1, sending.persons.Count), 3);
                            }
                        }
                    }
                }

                if (GameObject.GetChance(sending.stealTreasureRate) && sending.BelongedFaction != null)
                {
                    foreach (var person in StaticMethods.GetRandomList(receiving.Persons))
                    {
                        if (person.TreasureCount > 0)
                        {
                            Treasure treasure = StaticMethods.GetRandomItem(person.Treasures);
                            person.LoseTreasure(treasure);
                            sending.BelongedFaction.Leader.ReceiveTreasure(treasure);
                            break;
                        }
                    }
                }

                if (belongedFaction != null)
                {
                    if (receiving.zijin > 0 && sending != null && sending.BelongedFaction != null && sending.BelongedFaction != belongedFaction)
                    {
                        int lootFund = (int)(receiving.zijin * EngineerBlueprint.RoutLootFundRate);
                        if (lootFund > 0)
                        {
                            int troopCap = sending.Army != null ? Math.Max(0, sending.Army.zijinzuidazhi - sending.zijin) : 0;
                            int toTroop = Math.Min(lootFund, troopCap);
                            sending.zijin += toTroop;
                            int toArch = lootFund - toTroop;
                            if (toArch > 0)
                            {
                                var targetArch = sending.StartingArchitecture != null && sending.StartingArchitecture.BelongedFaction == sending.BelongedFaction
                                    ? sending.StartingArchitecture
                                    : sending.BelongedFaction.Capital;
                                targetArch?.IncreaseFund(toArch);
                            }
                        }
                        receiving.zijin = 0;
                    }

                    receiving.IncreaseRoutExperience(false);
                    receiving.AddRoutedCount();
                    receiving.ReleaseCaptiveBeforeBeRouted();
                    if (sending.BelongedFaction != null)
                    {
                        sending.CheckCaptiveBeforeRout(receiving);
                    }
                }
                Architecture oldLandedArch = Session.Current.Scenario.GetArchitectureByPosition(receiving.Position);
                if (sending.Army.Kind.ArchitectureCounterDamageRate <= 0 && oldLandedArch != null && !sending.BelongedFaction.IsFriendly(oldLandedArch.BelongedFaction))
                {
                    sending.TargetArchitecture = oldLandedArch;
                }

                foreach (Person p in sending.Persons)
                {
                    foreach (KeyValuePair<int, int> i in p.CommandDecrease)
                    {
                        if (GameObject.GetChance(i.Key))
                        {
                            receiving.Leader.BaseCommand -= i.Value;
                        }
                    }
                    foreach (KeyValuePair<int, int> i in p.StrengthDecrease)
                    {
                        if (GameObject.GetChance(i.Key))
                        {
                            receiving.Leader.BaseStrength -= i.Value;
                        }
                    }
                    foreach (KeyValuePair<int, int> i in p.IntelligenceDecrease)
                    {
                        if (GameObject.GetChance(i.Key))
                        {
                            receiving.Leader.BaseIntelligence -= i.Value;
                        }
                    }
                    foreach (KeyValuePair<int, int> i in p.PoliticsDecrease)
                    {
                        if (GameObject.GetChance(i.Key))
                        {
                            receiving.Leader.BasePolitics -= i.Value;
                        }
                    }
                    foreach (KeyValuePair<int, int> i in p.GlamourDecrease)
                    {
                        if (GameObject.GetChance(i.Key))
                        {
                            receiving.Leader.BaseGlamour -= i.Value;
                        }
                    }
                    foreach (KeyValuePair<int, int> i in p.ReputationDecrease)
                    {
                        if (GameObject.GetChance(i.Key))
                        {
                            receiving.Leader.Reputation -= i.Value;
                        }
                    }
                    foreach (KeyValuePair<int, int> i in p.LoseSkill)
                    {
                        if (GameObject.GetChance(i.Key))
                        {
                            for (int si = 0; si < i.Value; ++si)
                            {
                                if (receiving.Leader.Skills.Count > 0)
                                {
                                    receiving.Leader.Skills.Remove(GameObject.Random(receiving.Leader.Skills.Count));
                                }
                            }
                        }
                    }
                    foreach (KeyValuePair<int, int> i in p.CommandIncrease)
                    {
                        if (GameObject.GetChance(i.Key))
                        {
                            p.BaseCommand += i.Value;
                        }
                    }
                    foreach (KeyValuePair<int, int> i in p.StrengthIncrease)
                    {
                        if (GameObject.GetChance(i.Key))
                        {
                            p.BaseStrength += i.Value;
                        }
                    }
                    foreach (KeyValuePair<int, int> i in p.IntelligenceIncrease)
                    {
                        if (GameObject.GetChance(i.Key))
                        {
                            p.BaseIntelligence += i.Value;
                        }
                    }
                    foreach (KeyValuePair<int, int> i in p.PoliticsIncrease)
                    {
                        if (GameObject.GetChance(i.Key))
                        {
                            p.BasePolitics += i.Value;
                        }
                    }
                    foreach (KeyValuePair<int, int> i in p.GlamourIncrease)
                    {
                        if (GameObject.GetChance(i.Key))
                        {
                            p.BaseGlamour += i.Value;
                        }
                    }
                    foreach (KeyValuePair<int, int> i in p.ReputationIncrease)
                    {
                        if (GameObject.GetChance(i.Key))
                        {
                            p.Reputation += i.Value;
                        }
                    }
                }

                if (receiving.BelongedFaction != null)
                {
                    foreach (var troop in receiving.friendlyTroopsInView)
                    {
                        if (troop == receiving) continue;

                        foreach (Person p in troop.persons)
                        {
                            foreach (Person q in receiving.persons)
                            {
                                if (GameObject.GetChance(((5 - p.PersonalLoyalty) * 10 - q.Glamour / 2) / 2))
                                {
                                    p.AdjustRelation(q, -1f / Math.Max(1, sending.persons.Count), -2);
                                }
                            }
                        }
                    }
                    foreach (Person p in receiving.persons)
                    {
                        foreach (Person q in receiving.persons)
                        {
                            if (p == q) continue;
                            if (GameObject.GetChance(((5 - p.PersonalLoyalty) * 10 - q.Glamour / 2)))
                            {
                                p.AdjustRelation(q, -2f / Math.Max(1, sending.persons.Count), -3);
                            }

                        }
                    }
                    foreach (Person p in receiving.persons)
                    {
                        foreach (Person q in sending.persons)
                        {
                            if (p == q) continue;
                            if (GameObject.GetChance(((5 - p.PersonalLoyalty) * 10 - q.Glamour / 2)))
                            {
                                p.AdjustRelation(q, -2f / Math.Max(1, sending.persons.Count), -3);
                            }
                        }
                    }
                }
                Session.MainGame.mainGameScreen.OnTroopRout(sending, receiving);
                receiving.BeRouted();
                if (sending.Combativity < sending.Army.CombativityCeiling)
                {
                    sending.IncreaseCombativity(10 + sending.RoutIncrementOfCombativity);
                    if (sending.PreAction == TroopPreAction.None)
                    {
                        sending.PreAction = TroopPreAction.Inspire;
                    }
                }
                if (sending.Morale < sending.Army.MoraleCeiling)
                {
                    sending.IncreaseMorale(5);
                    if (sending.PreAction == TroopPreAction.None)
                    {
                        sending.PreAction = TroopPreAction.Inspire;
                    }
                }
            }
        }

        public void ClearFirstTierPath()
        {
            this.FirstTierPath = null;
            this.FirstIndex = 0;
        }

        public void ClearSecondTierPath()
        {
            this.SecondTierPath = null;
            this.SecondIndex = 0;
        }

        public void ClearThirdTierPath()
        {
            this.ThirdTierPath = null;
            this.ThirdIndex = 0;
        }

        public string CombativityInInformationLevel(InformationLevel level)
        {
            switch (level)
            {
                case InformationLevel.Unknown:
                    return "----";

                case InformationLevel.None:
                    return "----";

                case InformationLevel.Low:
                    return StaticMethods.GetNumberStringByGranularity(this.Combativity, 20);

                case InformationLevel.Medium:
                    return StaticMethods.GetNumberStringByGranularity(this.Combativity, 10);

                case InformationLevel.High:
                    return StaticMethods.GetNumberStringByGranularity(this.Combativity, 5);

                case InformationLevel.Full:
                    return this.Combativity.ToString();
            }
            return "----";
        }

        public bool CombatMethodAvail() => Status == TroopStatus.Normal && !SelectedAttack && !IsConstructing;

        public bool StrategemAvail() => Status == TroopStatus.Normal && !SelectedAttack && !IsConstructing;

        public bool CanMoveAnyway() => Status != TroopStatus.Chaos && Controllable && !IsConstructing;

        public bool CanMoveAndEnterAnyway() => Status != TroopStatus.Chaos && status != TroopStatus.Attract && Controllable;

        public bool ControlAvail() => Status != TroopStatus.Chaos && Status != TroopStatus.Attract && status != TroopStatus.Rumour && Controllable;

        public bool CounterAttackAvailFromAnyPosition(Troop troop)
        {
            return !troop.Destroyed && troop.Status != TroopStatus.Chaos && troop.CounterOffence && BeCountered && (troop.Offence > 0) && !BaseNoCounterAttack && !NoCounterAttack;
        }

        public bool CounterAttackAvail(Troop troop)
        {
            return CounterAttackAvailFromAnyPosition(troop) && troop.OffenceArea.HasPoint(Position);
        }

        public bool CounterAttackAvail(Troop troop, Point position)
        {
            return CounterAttackAvailFromAnyPosition(troop) && troop.OffenceArea.HasPoint(position);
        }

        public static Troop Create(Architecture from, List<Person> persons, Person leader, Military military, int food, Point position)
        {
            Troop troop = new Troop();
            troop.destination = position;
            troop.realDestination = position;
            troop.StartingArchitecture = from;
            troop.ID = Session.Current.Scenario.Troops.GetNewId();
            foreach (var p in persons)
            {
                troop.persons.Add(p);
                p.LocationTroop = troop;
                if (p.LocationArchitecture != null)
                {
                    p.LocationArchitecture = null;
                    p.OldWorkKind = p.WorkKind;
                    p.WorkKind = ArchitectureWorkKind.无;
                }
            }
            troop.SetLeader(leader);
            if (from.BelongedFaction != null)
            {
                from.BelongedFaction.AddTroop(troop);
                troop.TechnologyIncrement = from.Technology / 50;
                if (military.ShelledMilitary == null)
                {
                    from.RemoveMilitary(military);
                }
                else
                {
                    from.RemoveMilitary(military.ShelledMilitary);
                    Session.Current.Scenario.Militaries.Add(military.ID, military);
                }
            }
            troop.Army = military;
            if (food < 0)
            {
                if (from.Food > (6 * military.FoodMax))
                {
                    troop.Food = military.FoodMax;
                }
                else if (from.Food > (3 * military.FoodMax))
                {
                    troop.Food = military.FoodCostPerDay * ((int)Math.Ceiling((double)(((float)military.RationDays) / 2f)));
                }
                else if (from.Food > military.FoodMax)
                {
                    troop.Food = military.FoodCostPerDay * (1 + (military.RationDays / 4));
                }
                else if (from.Food > (military.FoodCostPerDay * (1 + (military.RationDays / 6))))
                {
                    troop.Food = military.FoodCostPerDay * (1 + (military.RationDays / 6));
                }
                else if (from.Food > military.FoodCostPerDay)
                {
                    troop.Food = military.FoodCostPerDay;
                }
                else
                {
                    troop.Food = 0;
                }
            }
            else
            {
                troop.Food = food;
            }
            if (troop.Food > 0)
            {
                from.DecreaseFood(troop.Food);
            }
            troop.InitializePosition(position);
            Session.Current.Scenario.SetMapTileTroop(troop);
            Session.Current.Scenario.Troops.Add(troop.ID, troop);
            
            EventManager.Instance.Publish(new TroopCreateEvent(troop));
            Session.Current.Scenario.ClearPersonStatusCache();
            //troop.Persons.ApplyInfluences();
            troop.RefreshAllData();
            ExtensionInterface.call("CreateTroop", new Object[] { Session.Current.Scenario, troop });
            foreach (Person p in troop.persons)
            {
                p.BelongedPerson = p == troop.Leader ? null : troop.Leader;
            }
            return troop;
        }

        public static Troop CreateSimulateTroop(List<Person> persons, Military military, Point startPosition)
        {
            var troop = new Troop { Simulating = true };
            if (military != null)
            {
                troop.BelongedFaction = military.BelongedFaction;
                troop.StartingArchitecture = military.BelongedArchitecture;
                if (military.BelongedArchitecture != null)
                {
                    troop.TechnologyIncrement = military.BelongedArchitecture.Technology / 50;
                }
            }
            
            if (persons != null && persons.Count > 0)
            {
                foreach (var person in persons)
                {
                    person.LocationTroop = troop;
                    troop.persons.Add(person);
                }
                troop.SetLeader(persons[0]);
                troop.BackupArmyLeaderID = military.Leader?.ID ?? -1;
                troop.BackupArmyLeaderExperience = military.LeaderExperience;
                troop.BackupArmyLeader = military.Leader;
                troop.Army = military;
                troop.SimulateInitializePosition(startPosition);
            }
            troop.Simulating = false;
            troop.Candidates = persons;

            if (persons != null)
            {
                foreach (var person in persons)
                {
                    person.LocationTroop = null;
                }
            }
            // 清空模拟部队的 persons，避免后续 Destroy(true, false) 误把已实际出征的武将重置回城
            troop.persons.Clear();
            if (military != null)
            {
                military.Leader = troop.BackupArmyLeader;
                military.LeaderExperience = troop.BackupArmyLeaderExperience;
                military.LeaderID = troop.BackupArmyLeaderID;
            }
            return troop;
        }

        public static Troop CreateSimulateTroop(Architecture architecture, List<Person> persons, Person Leader, Military military, int rationdays, Point startPosition)
        {
            var candidates = new List<Person>();
            foreach (Person person in persons)
            {
                candidates.Add(person);
            }

            Troop troop = new Troop();
            Session.Current.Scenario = Session.Current.Scenario;
            troop.BelongedFaction = architecture.BelongedFaction;
            troop.Simulating = true;
            troop.TechnologyIncrement = architecture.Technology / 50;
            troop.StartingArchitecture = architecture;
            if (persons.Count > 0)
            {
                foreach (Person person in persons)
                {
                    person.LocationTroop = troop;
                    troop.persons.Add(person);
                }
                troop.SetLeader(Leader);
            }
            if (military != null)
            {
                troop.BackupArmyLeaderID = (military.Leader != null) ? military.Leader.ID : -1;
                troop.BackupArmyLeaderExperience = military.LeaderExperience;
                troop.BackupArmyLeader = military.Leader;
                troop.Army = military;
                troop.Food = military.FoodCostPerDay * rationdays;
            }
            if (persons.Count > 0)
            {
                troop.SimulateInitializePosition(startPosition);
            }
            troop.Simulating = false;
            troop.Candidates = candidates;
            foreach (var person in candidates)
            {
                person.LocationTroop = null;
            }
            
            if (military != null)
            {
                military.Leader = troop.BackupArmyLeader;
                military.LeaderExperience = troop.BackupArmyLeaderExperience;
                military.LeaderID = troop.BackupArmyLeaderID;
            }
            return troop;
        }

        private void CutPositionRouteway()
        {
            bool success = false;
            foreach (Routeway routeway in Session.Current.Scenario.GetActiveRoutewayListByPosition(this.Position))
            {
                if (!this.IsFriendly(routeway.BelongedFaction))
                {
                    int num = routeway.ShrinkAt(this.Position);
                    Session.Current.Scenario.ChangeDiplomaticRelation(this.BelongedFaction.ID, routeway.BelongedFaction.ID, -10);
                    this.BelongedFaction.IncreaseTechniquePoint(num * 0x3e8);
                    this.BelongedFaction.IncreaseReputation(num * 5);
                    foreach (Person person in this.Persons)
                    {
                        person.AddStrengthExperience(num * 5);
                        person.AddCommandExperience(num * 5);
                        person.AddIntelligenceExperience(num * 5);
                        if (person == this.Leader)
                        {
                            person.IncreaseReputation((num * 5) * 2);
                            person.IncreaseOfficerMerit(num * 5 * 2);
                        }
                        else
                        {
                            person.IncreaseReputation(num * 5);
                            person.IncreaseOfficerMerit(num * 5);
                        }
                    }
                    success = true;
                    if (this.Combativity < this.Army.CombativityCeiling)
                    {
                        this.IncreaseCombativity(10);
                        if (this.PreAction == TroopPreAction.None)
                        {
                            this.PreAction = TroopPreAction.Inspire;
                        }
                    }
                    if (this.Morale < this.Army.MoraleCeiling)
                    {
                        this.IncreaseMorale(10);
                        if (this.PreAction == TroopPreAction.None)
                        {
                            this.PreAction = TroopPreAction.Inspire;
                        }
                    }
                    int increment = this.FoodMax - this.Food;
                    if (increment > 0)
                    {
                        float num3 = 1f - routeway.GetPoint(this.Position).ConsumptionRate;
                        if (num3 > 0f)
                        {
                            if ((routeway.StartArchitecture.Food * num3) >= increment)
                            {
                                this.IncreaseFood(increment);
                                routeway.StartArchitecture.DecreaseFood((int)(((float)increment) / num3));
                            }
                            else
                            {
                                this.IncreaseFood((int)(routeway.StartArchitecture.Food * num3));
                                routeway.StartArchitecture.Food = 0;
                            }
                            if (this.PreAction == TroopPreAction.None)
                            {
                                this.PreAction = TroopPreAction.Inspire;
                            }
                        }
                    }
                }
            }
            ExtensionInterface.call("CutRouteway", new Object[] { Session.Current.Scenario, this });

            eventManager.Publish(new CutRoutewayResultEvent(this, success));
        }

        public void CutRouteway()
        {
            CutRoutewayDays = CutRoutewayDaysNeeded;
            Controllable = false;
            Operated = true;
            
            eventManager.Publish(new CutRoutewayEvent(this, CutRoutewayDays));
        }

        public bool CutRoutewayAvail()
        {
            if (!Session.GlobalVariables.LiangdaoXitong) 
                return false;

            if (BelongedFaction.GetKnownAreaData(Position) < Session.GlobalVariables.ScoutRoutewayInformationLevel)
                return false;

            foreach (Routeway routeway in Session.Current.Scenario.GetActiveRoutewayListByPosition(Position))
            {
                if (!IsFriendly(routeway.BelongedFaction))
                    return true;
            }

            return false;
        }

        private Point stuckPosition = new Point(-1, -1);
        private int stuckedFor = 0;
        public void DayEvent()
        {
            this.usedExtraAttackAfterRoutThisTurn = false;
            if (this.mingling != "Enter" && this.mingling != "Attack")
            {
                this.mingling = "";
            }
            if (this.Morale <= 0)
            {
                CheckTroopRout(this);
            }
            else
            {
                if (!GameObject.GetChance(this.chanceTirednessStopIncrease))
                {
                    this.Army.Tiredness += Session.GlobalVariables.TirednessIncrease;
                }
                foreach (Person p in this.Persons)
                {
                    if (!GameObject.GetChance(p.chanceTirednessStopIncrease) && !GameObject.GetChance(this.chanceTirednessStopIncrease) && !this.IsRobber)
                    {
                        p.Tiredness += Session.GlobalVariables.TirednessIncrease;
                    }
                }

                foreach (Person p in this.Persons)
                {
                    p.CommandExperience += this.CommandExperienceIncrease;
                    p.StrengthExperience += this.StrengthExperienceIncrease;
                    p.IntelligenceExperience += this.IntelligenceExperienceIncrease;
                    p.PoliticsExperience += this.PoliticsExperienceIncrease;
                    p.GlamourExperience += this.GlamourExperienceIncrease;
                    p.Reputation += this.ReputationIncrease;
                }

                if (this.BelongedFaction != null)
                {
                    this.ViewingWillArchitecture = this.IsViewingWillArchitecture();
                    this.ContactingWillArchitecture = this.IsContactingWillArchitecture();
                    this.OffencingWillArchitecture = this.IsOffencingWillArchitecture();
                    ContactHostileTroopCount = GetContactHostileTroops().Count;
                    ContactFriendlyTroopCount = GetContactFriendlyTroops().Count;
                    this.SetFriendlyTroopsInView();
                    this.SetHostileTroopsInView();
                }
                if (this.StartingArchitecture != null)
                {
                }
                if ((this.IncrementPerDayOfCombativity + this.CombativityIncrementPerDayByViewArea) > 0)
                {
                    this.IncreaseCombativity(this.IncrementPerDayOfCombativity + this.CombativityIncrementPerDayByViewArea);
                }
                if ((this.DecrementPerDayOfCombativity + this.CombativityDecrementPerDayByViewArea) > 0)
                {
                    this.DecreaseCombativity(this.DecrementPerDayOfCombativity + this.CombativityDecrementPerDayByViewArea);
                }
                if (GameObject.GetChance(this.TirednessIncreaseChanceByViewArea))
                {
                    this.Army.Tiredness += 1;
                    foreach (Person p in this.Persons)
                    {
                        p.Tiredness += 1;
                    }
                }
                if (GameObject.GetChance(this.TirednessDecreaseChanceByViewArea) && this.Army.Tiredness > 0)
                {
                    this.Army.Tiredness -= 1;
                    foreach (Person p in this.Persons)
                    {
                        p.Tiredness -= 1;
                    }
                }
                if (this.InjuryLostByViewArea > 0)
                {
                    this.DecreaseInjuryQuantity(this.InjuryLostByViewArea);
                }
                if (this.TroopRecoverByViewArea > 0)
                {
                    this.IncreaseQuantity(this.TroopRecoverByViewArea);
                }
                if (this.TroopLostByViewArea > 0)
                {
                    this.DecreaseQuantity(this.TroopRecoverByViewArea);
                }
                if (this.MoraleIncreaseByViewArea + this.IncrementPerDayOfMorale > 0)
                {
                    this.IncreaseMorale(this.MoraleIncreaseByViewArea + this.IncrementPerDayOfMorale);
                }
                if (this.MoraleDecreaseByViewArea > 0)
                {
                    this.DecreaseMorale(this.MoraleDecreaseByViewArea);
                }

                int moraleRate = 1;
                foreach (Point p in this.BaseViewArea.Area)
                {
                    Architecture a = Session.Current.Scenario.GetArchitectureByPositionNoCheck(p);
                    if (a != null && a.Endurance > 0 && a.BelongedFaction == this.BelongedFaction)
                    {
                        moraleRate = 2;
                    }
                }
                Architecture a2 = Session.Current.Scenario.GetArchitectureByPositionNoCheck(this.Position);
                if (a2 != null && a2.Endurance > 0 && a2.BelongedFaction == this.BelongedFaction)
                {
                    moraleRate = 3;
                }

                if (this.Army.Leader != null)
                {
                    if (this.Tiredness <= 20)
                    {
                        this.IncreaseMorale(((GameObject.GetChance(this.Army.Leader.Command) ? 1 : 0) + (GameObject.GetChance(this.Army.Leader.Command) ? 1 : 0)) * moraleRate);
                    }
                    else if (this.Tiredness <= 40)
                    {
                        this.IncreaseMorale((GameObject.GetChance(this.Army.Leader.Command) ? 1 : 0) * moraleRate);
                    }
                    else if (this.Tiredness > 60)
                    {
                        // 己方城池附近士气下降减缓
                        int moraleDecrease = ((this.Tiredness - 30) / 30 + (GameObject.GetChance(this.Army.Leader.Command) ? 1 : 0)) / moraleRate;
                        if (moraleDecrease > 0)
                        {
                            this.DecreaseMorale(moraleDecrease);
                        }
                    }
                }

                if ((this.InjuryRecoveryPerDayRate > 0f || this.InjuryRecoverByViewArea > 0) && (this.InjuryQuantity > 0))
                {
                    int number = this.Army.Recovery(this.InjuryRecoveryPerDayRate + this.InjuryRecoverByViewArea);
                    if (number > 0)
                    {
                        this.RefreshOffence();
                        this.RefreshDefence();
                        this.IncrementNumberList.AddNumber(number, CombatNumberKind.人数, this.Position);
                        this.ShowNumber = true;
                    }
                }
                if (this.ChaosDayLeft > 0)
                {
                    this.ChaosDayLeft--;
                    if ((this.ChaosDayLeft == 0) || this.StuntRecoverFromChaos)
                    {
                        this.SetRecoverFromChaos();
                    }
                }

                if (this.ChaosDayLeft > 0 && GameObject.GetChance(this.ChaosRecoverByViewArea))
                {
                    this.SetRecoverFromChaos();
                }
                if (GameObject.GetChance(this.ChaosByViewArea))
                {
                    this.SetChaos(1 + GameObject.Random(2));
                }

                if (Session.Current.Scenario.FirePositions.Contains(Position))
                {
                    SetOnFire(Session.Parameters.FireDamageScale * Session.Current.Scenario.GetTerrainDetailByPositionNoCheck(Position).FireDamageRate);
                }
                if (this.IsConstructing)
                {
                    if (this.Status == TroopStatus.Chaos)
                    {
                        this.Operated = true;
                        this.OperationDone = true;
                    }
                    else
                    {
                        this.ConstructDaysLeft--;
                        if (this.ConstructDaysLeft <= 0)
                        {
                            this.CompleteEngineerConstruction();
                        }
                        else
                        {
                            this.Operated = true;
                            this.OperationDone = true;
                        }
                    }
                }
                else
                {
                    this.CheckAutoDismantleSiegeEngine();
                }
                if (this.CutRoutewayDays > 0)
                {
                    this.CutRoutewayDays--;
                    if (this.CutRoutewayDays == 0)
                    {
                        this.CutPositionRouteway();
                    }
                    else if (this.CheckPositionRouteway())
                    {
                        this.Controllable = false;
                        this.Operated = true;
                    }
                    else
                    {
                        CutRoutewayDays = 0;
                        eventManager.Publish(new CutRoutewayResultEvent(this, false));
                    }
                }
                if (this.Food >= this.FoodCostPerDay)
                {
                    this.Food -= this.FoodCostPerDay;
                    this.RefillFood();

                }
                else
                {
                    this.RefillFood();

                    if (this.Food < this.FoodCostPerDay)
                    {
                        this.Food = 0;
                        if (this.RecentlyFighting > 0)
                        {
                            this.DecreaseCombativity(10);
                            this.DecreaseMorale((int)(10f * this.MoraleChangeRateOnOutOfFood));
                        }
                        else
                        {
                            this.DecreaseCombativity(5);
                            this.DecreaseMorale(5);
                        }
                        this.DecreaseQuantity(this.Quantity / 10);
                        CheckTroopRout(this);
                    }
                    else
                    {
                        this.Food -= this.FoodCostPerDay;
                    }
                }

                if (this.BelongedFaction != null)
                {
                    var troopEventDict = Session.Current.Scenario.TroopEventsToApply;

                    foreach (var troopEvent in Session.Current.Scenario.TroopEvents.Values)
                    {
                        if (!troopEvent.CheckTroop(this)) continue;
                        
                        if (!troopEventDict.ContainsKey(troopEvent))
                        {
                            troopEventDict.Add(troopEvent, new List<Troop>());
                        }
                        
                        troopEventDict[troopEvent].Add(this);

                        troopEvent.ApplyEventDialogs(this);
                        // 单支部队同一回合最多触发一条战斗事件，避免连续弹窗和效果叠爆
                        break;
                    }
                }

                if ((this.CurrentStunt != null) && (this.StuntDayLeft > 0))
                {
                    this.StuntDayLeft--;
                    if (this.StuntDayLeft == 0)
                    {
                        this.CurrentStunt.Purify(this);
                        this.CurrentStunt = null;
                        this.RefreshAllData();
                    }
                }

                if (Session.Current.Scenario.IsPlayer(this.BelongedFaction) && this.TargetTroop == null && this.TargetArchitecture == null
                    && this.Position.Equals(this.Destination)
                    && this.Status == TroopStatus.Normal && this.WillArchitecture == this.StartingArchitecture
                    && !this.HasHostileTroopInView() && !this.HasHostileArchitectureInView() && !Session.GlobalVariables.SkyEyeSimpleNotification)//暂时用简讯开关决定部队无目标后是否回城
                {
                    this.Destination = Session.Current.Scenario.GetClosestPoint(this.StartingArchitecture.ArchitectureArea, this.Position);
                    this.TargetArchitecture = this.StartingArchitecture;
                    this.mingling = "Enter";
                }
                {
                    Architecture a = Session.Current.Scenario.GetArchitectureByPositionNoCheck(this.Position);
                    if (a != null && a.BelongedFaction != this.BelongedFaction)
                    {
                        a.Agriculture = (int)(a.Agriculture * 0.95);
                        a.Commerce = (int)(a.Commerce * 0.95);
                        a.Technology = (int)(a.Technology * 0.95);
                        a.Domination = (int)(a.Domination * 0.95);
                        a.Morale = (int)(a.Morale * 0.9);
                    }
                }

                this.DrawSelected = false;
            }
        }

        private void RefillFood()
        {
            if (Session.GlobalVariables.LiangdaoXitong == true)
            {
                RefillFoodByRouteway();
            }
            else
            {
                RefillFoodByStartArchitecture();
            }

            RefillFoodByArchitecture();
        }

        public bool DaysToReachPosition(Point position, int days)
        {
            this.MovabilityLeft = this.Movability;
            List<Point> firstTierSimulatePath = this.pathFinder.GetFirstTierSimulatePath(this.Position, position, this.Army.Kind);
            Point currentPosition = this.Position;
            int dayCount = 0;
            if (firstTierSimulatePath != null)
            {
                int offenceRadius = this.OffenceRadius;
                bool obliqueOffence = this.ObliqueOffence;
                foreach (Point point2 in firstTierSimulatePath)
                {
                    int dx = Math.Abs(point2.X - position.X);
                    int dy = Math.Abs(point2.Y - position.Y);
                    bool inRange = obliqueOffence ? (dx <= offenceRadius && dy <= offenceRadius) : (dx + dy <= offenceRadius);
                    if (inRange && this.GetOffenceArea(point2).HasPoint(position))
                    {
                        return (dayCount <= days);
                    }
                    if (days == 0)
                    {
                        return false;
                    }
                    if (dayCount > days)
                    {
                        return false;
                    }
                    if (point2 == this.Position)
                    {
                        dayCount++;
                    }
                    else if (point2 != position)
                    {
                        int num = this.NextPositionCost(currentPosition, point2, this.Army.Kind);
                        this.MovabilityLeft -= num;
                        if (this.MovabilityLeft <= 0)
                        {
                            dayCount++;
                            this.MovabilityLeft = this.Movability;
                        }
                    }
                }
            }
            return (dayCount <= days);
        }

        public void DecreaseCombativity(int decrement)
        {
            decrement = Army.DecreaseCombativity(decrement);

            if (decrement < 0)
                return;
            
            DecrementNumberList.AddNumber(decrement, CombatNumberKind.战意, Position);
            ShowNumber = true;
        }

        public void DecreaseInjuryQuantity(int decrement)
        {
            Army.DecreaseInjuryQuantity(decrement);
        }

        public void DecreaseMorale(int decrement)
        {
            decrement = Army.DecreaseMorale(decrement);

            if (decrement < 0)
                return;

            RefreshOffence();
            RefreshDefence();
            DecrementNumberList.AddNumber(decrement, CombatNumberKind.士气, Position);
            ShowNumber = true;
        }

        public void DecreaseQuantity(int decrement)
        {
            if (decrement == 0) 
                return;

            int quantity = Math.Min(Army.Quantity, decrement);
            Army.DecreaseQuantity(quantity);

            if (quantity > 0)
            {
                RefreshOffence();
                RefreshDefence();
                Food = Math.Min(Food, FoodMax);
            }

            DecrementNumberList.AddNumber(quantity, CombatNumberKind.人数, Position);
            ShowNumber = true;

            if (decrement < 0)
                return;

            float injury = InjuryChance / 100.0f;
            float moraleFactor = Math.Max(0.1f, Math.Min(1, (100 - Morale) / 100.0f));
            int days = (int)(Session.Current.Scenario.GetDistance(Position, StartingArchitecture.ArchitectureArea) / 2.0) * Session.Parameters.DayInTurn;
            int returned = (int)(decrement * (1 - injury) * injury * moraleFactor);

            StartingArchitecture.AddMilitaryPopulationPack(days, returned);
        }

        public void Destroy(bool removeReferences, bool removeArmy)
        {
            Destroy(removeReferences, removeArmy, false);
        }

        public void Destroy(bool removeReferences, bool removeArmy, bool skipViewArea)
        {
            this.Destroyed = true;
            Session.Current.Scenario.ResetMapTileTroop(this.Position);
            this.FinalizeContactArea();
            this.FinalizeOffenceArea();
            this.FinalizeStratagemArea();
            if (!skipViewArea)
            {
                this.FinalizeViewArea();
            }
            if (this.CurrentCombatMethod != null)
            {
                this.CurrentCombatMethod.Purify(this);
                this.CurrentCombatMethod = null;
            }
            if (removeReferences)
            {
                ReleaseCaptiveBeforeBeRouted();

                if (this.Persons.Count > 0)
                {
                    foreach (Person p in this.Persons)
                    {
                        var destination = p.LocationArchitecture;
                        if (destination == null || destination.BelongedFaction != this.BelongedFaction)
                        {
                            destination = this.StartingArchitecture;
                            if (destination == null || destination.BelongedFaction != this.BelongedFaction)
                            {
                                destination = this.BelongedFaction?.Architectures.FirstOrDefault(a => a.BelongedFaction == this.BelongedFaction && a.IsCapital)
                                    ?? this.BelongedFaction?.Architectures.FirstOrDefault(a => a.BelongedFaction == this.BelongedFaction);
                            }
                        }
                        p.LocationTroop = null;
                        p.LocationArchitecture = destination;
                    }
                    this.Persons.Clear();
                }
                foreach (Influence i in this.InfluencesApplying)
                {
                    i.TroopDestroyed(this);
                }
                if (this.army.BelongedTroop == this)
                {
                    this.army.BelongedTroop = null;
                    if (this.Army.Morale > this.Army.MoraleCeiling)
                    {
                        this.Army.Morale = this.Army.MoraleCeiling;
                    }
                }
                if (this.BelongedLegion != null)
                {
                    this.BelongedLegion.RemoveTroop(this);
                }
                // TODO this method is too slow.
                // Session.Current.Scenario.ReallyResetMapTileTroop();
                this.pathFinder = null;
                if (removeArmy)
                {
                    if (this.Army.ShelledMilitary == null)
                    {
                        if (this.BelongedFaction != null)
                        {
                            this.BelongedFaction.RemoveMilitary(this.Army);
                        }
                        Session.Current.Scenario.Militaries.Remove(Army.ID);
                    }
                    else
                    {
                        if (BelongedFaction != null)
                        {
                            BelongedFaction.RemoveMilitary(Army.ShelledMilitary);
                        }
                        Session.Current.Scenario.Militaries.Remove(Army.ShelledMilitary.ID);
                        Session.Current.Scenario.Militaries.Remove(Army.ID);
                    }
                }
                if (this.BelongedFaction != null)
                {
                    this.BelongedFaction.RemoveTroop(this);
                }
                Session.Current.Scenario.Troops.Remove(ID);
            }
        }

        public void DetectAmbush(Troop troop)
        {
            int chance = ((15 + (this.TroopIntelligence / 10)) + this.Leader.Calmness) - troop.Leader.Calmness;
            if (this.ScoutLevel <= InformationLevel.Medium)
            {
                if (troop.OnlyBeDetectedByHighLevelInformation)
                {
                    return;
                }
            }
            else
            {
                chance *= troop.OnlyBeDetectedByHighLevelInformation ? 3 : 1;
            }
            if (GameObject.GetChance(chance))
            {
                this.AmbushDetected(troop);
            }
        }

        public void DoCombatAction()
        {
            if (this.Destroyed || this.IsConstructing || this.Status == TroopStatus.Chaos)
            {
                this.OperationDone = true;
                this.HasToDoCombatAction = false;
                return;
            }

            switch (this.Will)
            {
                case TroopWill.行军:
                    if (this.CurrentStratagem == null)
                    {
                        if (this.OrientationTroop != null)
                        {
                            this.AttackTroop(this.OrientationTroop);
                        }
                        else if (this.OrientationArchitecture != null)
                        {
                            this.AttackArchitecture(this.OrientationArchitecture);
                        }
                        break;
                    }
                    if (this.CurrentStratagem.Self)
                    {
                        this.StartCastSelf();
                    }
                    else
                    {
                        this.CastTroop(this.OrientationTroop);
                    }
                    break;
            }
        }

        public void EndAmbush()
        {
            Status = TroopStatus.Normal;
            eventManager.Publish(new StopAmbushEvent(this));
        }

        public Architecture transportReturningTo;

        public void TransportEnter()
        {
            this.Enter(transportReturningTo, false);
        }

        public void TransportReturn()
        {
            if (StartingArchitecture != null
                && StartingArchitecture.BelongedFaction == BelongedFaction
                && StartingArchitecture != transportReturningTo
                && transportReturningTo != null)
            {
                var personList = Persons.ToList();

                Architecture returnTo = StartingArchitecture;
                Architecture goTo = transportReturningTo;
                Military armyToReturn = Army?.ShelledMilitary ?? Army;
                Enter(goTo, false);

                foreach (var person in personList)
                {
                    if (person != null && person.Alive && person.LocationArchitecture != returnTo)
                    {
                        person.MoveToArchitecture(returnTo);
                    }
                }
                if (armyToReturn != null && goTo.Militaries.Contains(armyToReturn))
                {
                    goTo.RemoveMilitary(armyToReturn);
                    returnTo.AddMilitary(armyToReturn);
                }
            }
            else
            {
                TransportEnter();
            }
        }

        public void Enter()
        {
            if (this.EnterList.Count > 0 )
            {

                    Architecture a = this.EnterList[GameObject.Random(this.EnterList.Count)] as Architecture;
                    this.Enter(a);

            }
            /*else if (this.WillArchitecture != null && this.WillArchitecture.BelongedFaction == this.BelongedFaction)
            {
                this.Enter(this.WillArchitecture);
            }*/
        }

        public void Enter(Architecture a)
        {
            if (a == null) return;

            bool canReturnToStart = this.StartingArchitecture != null
                && this.StartingArchitecture.BelongedFaction == this.BelongedFaction
                && this.StartingArchitecture != a;
            bool startAutoRun = this.StartingArchitecture?.BelongedSection?.AIDetail?.AutoRun == true;

            if (this.IsTransport && startAutoRun)
            {
                transportReturningTo = a;
                this.TransportReturn();
            }
            else
            {
                bool shouldAskPlayer = this.IsTransport
                    && canReturnToStart
                    && Session.Current.Scenario.CurrentPlayer != null
                    && Session.Current.Scenario.IsCurrentPlayer(this.BelongedFaction)
                    && !startAutoRun;
                this.Enter(a, shouldAskPlayer);
            }
        }

        public void Enter(Architecture arch, bool doAsk)
        {
            if (arch == null) return;

            if (doAsk && Session.Current.Scenario.CurrentPlayer != null)
            {
                eventManager.Publish(new TransportArrivedEvent(this, arch));
            }
            else if (arch.BelongedFaction == BelongedFaction)
            {
                var startingArch = StartingArchitecture;
                var faction = BelongedFaction;
                var returnToArch = transportReturningTo;
                bool moveCrossSectionBack = Session.Current.Scenario.IsPlayer(faction)
                    && startingArch != null
                    && startingArch.BelongedFaction == faction
                    && startingArch.BelongedSection != arch.BelongedSection
                    && startingArch != returnToArch;

                foreach (Person person in Persons)
                {
                    person.LocationArchitecture = arch;
                    person.LocationTroop = null;
                }

                if (this.IsConstructing)
                {
                    this.ConstructingKindId = -1;
                    this.ConstructDaysLeft = 0;
                    this.ConstructTotalDays = 0;
                    this.ConstructFundSpent = 0;
                }
                if (this.Army != null && this.Army.IsDeployed)
                {
                    this.DismantleEngineerDeployment(refund: false, consumeTurn: false);
                }

                if (Army.ShelledMilitary == null)
                {
                    Army.Quantity = Math.Min(Army.Quantity, Army.Kind.MaxScale);
                    arch.AddMilitary(Army);
                }
                else
                {
                    var innerMilitary = Army.ShelledMilitary;
                    innerMilitary.Quantity = Math.Min(Army.Quantity, innerMilitary.Kind.MaxScale);
                    innerMilitary.ShellingMilitary = null;
                    arch.AddMilitary(innerMilitary);
                    Session.Current.Scenario.Militaries.Remove(Army.ID);
                }

                arch.callReturnedOfficerToWork();

                if (Food > 0)
                {
                    arch.IncreaseFood(Food);
                }

                if (this.zijin > 0)
                {
                    arch.IncreaseFund(zijin);
                }

                MoveCaptiveIntoArchitecture(arch);

                var persons = Persons.ToList();
                Destroy(true, false);

                foreach (var p in persons)
                {
                    p.LocationTroop = null;
                    p.LocationArchitecture = arch;
                    if (moveCrossSectionBack)
                    {
                        p.MoveToArchitecture(startingArch);
                        p.ApplyInfluence();
                    }
                    else
                    {
                        p.WorkKind = p.OldWorkKind;
                        p.ApplyInfluence();
                        p.RecallFollowingNvGuans();
                    }
                }
                Session.Current.Scenario.ClearPersonStatusCache();
                ExtensionInterface.call("EnterArchitecture", new Object[] { Session.Current.Scenario, this, arch });
            }
        }



        public void FactionDestroy()
        {
            TileAnimation animation = Session.Current.Scenario.GeneratorOfTileAnimation.AddTileAnimation(TileAnimationKind.被击破, Position, false);
            if (animation != null)
            {
                TryToPlaySound(Position, getSoundPath(animation.LinkedAnimation));
            }

            var architectures = Session.Current.Scenario.Architectures.Values.ToList();

            foreach (Person person in this.Persons)
            {
                person.OutsideTask = OutsideTaskKind.无;
                person.TaskDays = 0;
                person.Status = PersonStatus.NoFaction;

                person.LocationArchitecture = StartingArchitecture == null ? StaticMethods.GetRandomItem(architectures) : this.StartingArchitecture;
                person.TargetArchitecture = null;
            }
            this.Destroy(true, true);
            this.BelongedFaction = null;
        }

        private void FinalizeContactArea()
        {
            foreach (Point point in this.ContactArea.Area)
            {
                Session.Current.Scenario.RemovePositionContactingTroop(this, point);
            }
            this.ContactArea = null;
        }

        public void FinalizeInQueue()
        {
            this.inCurrentQueueTurn = false;
            this.actedThisTurn = false;
            this.HasToDoCombatAction = false;
            this.ResetOutburstParametres();
            if (this.CurrentCombatMethod != null)
            {
                this.CurrentCombatMethod.Purify(this);
                this.CurrentCombatMethod = null;
            }
            if (!this.Destroyed && this.Status != TroopStatus.Chaos && this.WaitForDeepChaos)
            {
                this.ApplyStratagemEffect();
            }
            this.ClearPendingStratagem();
            if (this.CurrentStratagem != null)
            {
                this.CurrentStratagem = null;


                if (this.TargetTroop != null && this.BelongedFaction != null)
                {
                    if (this.BelongedFaction.IsFriendly(this.TargetTroop.BelongedFaction) || this == this.TargetTroop)
                    {
                        this.TargetTroop = null;
                        this.RealDestination = this.Position;

                    }
                }

            }
            if (!this.Moved)
            {
                this.Destination = this.Position;
            }
            this.RefreshAllData();
        }

        private void FinalizeOffenceArea()
        {
            foreach (Point point in this.OffenceArea.Area)
            {
                Session.Current.Scenario.RemovePositionOffencingTroop(this, point);
            }
            this.OffenceArea = null;
        }

        private void FinalizeStratagemArea()
        {
            foreach (Point point in this.StratagemArea.Area)
            {
                Session.Current.Scenario.RemovePositionStratagemingTroop(this, point);
            }
            this.StratagemArea = null;
        }

        private void FinalizeViewArea()
        {
            if (this.BelongedFaction != null)
            {
                this.BelongedFaction.RemoveTroopKnownAreaData(this);
            }
            foreach (Point point in this.ViewArea.Area)
            {
                if (!Session.Current.Scenario.PositionOutOfRange(point))
                {
                    Session.Current.Scenario.RemovePositionViewingTroopNoCheck(this, point);
                    this.RemoveAreaInfluences(point);
                }
            }
            this.ViewArea = null;
        }

        public int GenerateAttackChaosDay(int maxDays)
        {
            if (this.BelongedFaction != null)
            {
                return ((1 + this.BelongedFaction.IncrementOfChaosDaysAfterPhisicalAttack) + GameObject.Random(maxDays));
            }
            return (1 + GameObject.Random(maxDays));
        }

        public int GenerateBoostIncrement(int baseIncrement)
        {
            return (int)((baseIncrement + StaticMethods.GetRandomValue(this.TroopIntelligence, 20)) * this.RateOfBoost);
        }

        public int GenerateCastChaosDay(int maxDays)
        {
            return ((1 + this.IncrementOfChaosDay) + GameObject.Random(maxDays));
        }

        public int GenerateCastRumourDay(int maxDays)
        {
            return 1 + this.IncrementOfRumourDay + GameObject.Random(maxDays);
        }

        public int GenerateCastAttractDay(int maxDays)
        {
            return 1 + this.IncrementOfAttractDay + GameObject.Random(maxDays);
        }

        public float GenerateFireDamageScale(float baseScale, TerrainDetail td)
        {
            return (((baseScale + (((float)this.TroopIntelligence) / 200f)) * this.RateOfFireDamage) * td.FireDamageRate);
        }

        public int GenerateMoraleDecrement(int baseDecrement)
        {
            return (int)((baseDecrement + StaticMethods.GetRandomValue(this.TroopIntelligence, 20)) * this.RateOfGongxin);
        }

        private List<Troop> GetAllOffenceAreaTroops(Point position)
        {
            var result = new List<Troop>();

            foreach (var point in GetOffenceArea(position).Area)
            {
                if (BelongedFaction == null || BelongedFaction.IsPositionKnown(point))
                {
                    var troop = Session.Current.Scenario.GetTroopByPosition(point);
                    if (troop != null)
                    {
                        result.Add(troop);
                    }
                }
            }

            return result;
        }

        public List<Troop> GetAllOtherTroopsInView()
        {
            var result = new List<Troop>();

            foreach (var point in ViewArea.Area)
            {
                var troop = Session.Current.Scenario.GetTroopByPosition(point);
                if (troop != null && troop != this)
                {
                    result.Add(troop);
                }
            }
            return result;
        }

        private List<Troop> GetAreaAttackTroops(Point centre, int radius, bool oblique)
        {
            var area = GameArea.GetViewArea(centre, radius, oblique, null);
            var result = new List<Troop>();

            foreach (var point in area.Area)
            {
                var troop = Session.Current.Scenario.GetTroopByPosition(point);
                if (troop != null)
                {
                    result.Add(troop);
                }
            }

            return result;
        }

        private List<Troop> GetAreaCastTroops(Point centre, int radius, bool oblique)
        {
            var area = GameArea.GetViewArea(centre, radius, oblique, null);
            var result = new List<Troop>();

            foreach (var point in area.Area)
            {
                var troop = Session.Current.Scenario.GetTroopByPosition(point);
                if (troop == null || !CurrentStratagem.IsValid(troop)) continue;

                // 友方计略只作用于友军，敌方计略只作用于敌军
                if (CurrentStratagem.Friendly == IsFriendly(troop.BelongedFaction))
                {
                    result.Add(troop);
                }
            }

            return result;
        }

        public List<Troop> GetAreaStratagemTroops(Troop troop, bool friendly = false)
        {
            var result = new List<Troop>();

            foreach (var otherTroop in GetAreaCastTroops(troop.Position, AreaStratagemRadius, false))
            {
                if ((!friendly || IsFriendly(otherTroop.BelongedFaction)) && (friendly || (otherTroop != this && !IsFriendly(otherTroop.BelongedFaction))))
                {
                    result.Add(otherTroop);
                }
            }

            return result;
        }

        private List<Troop> GetAreaStratagemTroops(Point centre, int radius, bool oblique)
        {
            var result = new List<Troop>();
            var area = GameArea.GetViewArea(centre, radius, oblique, null);
            
            foreach (var point in area.Area)
            {
                var troop = Session.Current.Scenario.GetTroopByPosition(point);
                if (troop != null && (CurrentStratagem.IsValid(troop) && (CurrentStratagem.Friendly || !IsFriendly(troop.BelongedFaction))))
                {
                    result.Add(troop);
                }
            }
            return result;
        }

        private int GetAttackArchitecutreCredit(Architecture architecture)
        {
            int num = 0;
            if (architecture.Domination == 0)
            {
                num = 500;
            }
            int num2 = this.CriticalStrikeChance - (architecture.AreaCount * 3);
            int num3 = architecture.Domination + 1;
            if (num2 > 0)
            {
                num += (int)(((this.Offence * (100 + num2)) * this.ArchitectureDamageRate) / ((float)num3));
            }
            else
            {
                num += (int)(((this.Offence * 100) * this.ArchitectureDamageRate) / ((float)num3));
            }
            if (num <= 0)
            {
                num = 1;
            }
            if (((architecture.RecentlyBreaked <= 0) && (architecture.Endurance < 30)) && GameObject.GetChance(50))
            {
                num *= 5;
            }
            if ((architecture.IncrementOfEndurancePerDay > 0) && (architecture.RecentlyBreaked > 0))
            {
                num /= 5;
            }
            if (this.SimulatingCombatMethod != null)
            {
                num /= 2;
            }
            return (num / 2);
        }

        private Troop GetMinDefenceTroop(List<Troop> troops, Troop target)
        {
            if (troops.Contains(target)) return target;

            return troops.MinBy(x => x.Defence);
        }

        private Troop GetMaxDefenceTroop(List<Troop> troops, Troop target)
        {
            if (troops.Contains(target)) return target;

            return troops.MaxBy(x => x.Defence);
        }

        private Troop GetMinOffenceTroop(List<Troop> troops, Troop target)
        {
            if (troops.Contains(target)) return target;

            return troops.MinBy(x => x.Offence);
        }

        private Troop GetMaxOffenceTroop(List<Troop> troops, Troop target)
        {
            if (troops.Contains(target)) return target;

            return troops.MaxBy(x => x.Offence);
        }

        private Troop GetMinAntiCriticalAttackTroop(List<Troop> troops, Troop target)
        {
            if (troops.Contains(target)) return target;

            return troops.MinBy(x => x.AntiCriticalStrikeChance);
        }

        private Troop GetMaxAntiCriticalAttackTroop(List<Troop> troops, Troop target)
        {
            if (troops.Contains(target)) return target;

            return troops.MaxBy(x => x.AntiCriticalStrikeChance);
        }

        private Architecture GetMaxEnduranceArchitecture(List<Architecture> architectures, Architecture target)
        {
            if (architectures.Contains(target)) return target;

            return architectures.MaxBy(x => x.Endurance);
        }

        private Architecture GetMinEnduranceArchitecture(List<Architecture> architectures, Architecture target)
        {
            if (architectures.Contains(target)) return target;

            return architectures.MinBy(x => x.Endurance);
        }

        private GameObject GetAttackOrientationObject(bool last)
        {
            var attackPossibleTroops = GetAttackPossibleTroops(last);
            Troop minDefenceTroop = null;
            var attackPossibleArchitectures = GetAttackPossibleArchitectures(last);
            Architecture minEnduranceArchitecture = null;
            bool flag = true;

            switch (this.AttackDefaultKind)
            {
                case TroopAttackDefaultKind.WeakestDefense:
                    minDefenceTroop = GetMinDefenceTroop(attackPossibleTroops, TargetTroop);
                    break;

                case TroopAttackDefaultKind.StrongestDefense:
                    minDefenceTroop = GetMaxDefenceTroop(attackPossibleTroops, TargetTroop);
                    break;

                case TroopAttackDefaultKind.WeakestAttack:
                    minDefenceTroop = GetMinOffenceTroop(attackPossibleTroops, TargetTroop);
                    break;

                case TroopAttackDefaultKind.StrongestAttack:
                    minDefenceTroop = GetMaxOffenceTroop(attackPossibleTroops, TargetTroop);
                    break;

                case TroopAttackDefaultKind.LowestEndurance:
                    flag = false;
                    minEnduranceArchitecture = GetMinEnduranceArchitecture(attackPossibleArchitectures, TargetArchitecture);
                    break;

                case TroopAttackDefaultKind.HighestEndurance:
                    flag = false;
                    minEnduranceArchitecture = GetMaxEnduranceArchitecture(attackPossibleArchitectures, TargetArchitecture);
                    break;

                case TroopAttackDefaultKind.LowestCritResistance:
                    minDefenceTroop = GetMinAntiCriticalAttackTroop(attackPossibleTroops, TargetTroop);
                    break;

                case TroopAttackDefaultKind.HighestCritResistance:
                    minDefenceTroop = GetMaxAntiCriticalAttackTroop(attackPossibleTroops, TargetTroop);
                    break;
            }
            if (flag)
            {
                if (minDefenceTroop != null)
                {
                    this.OrientationTroop = minDefenceTroop;
                    this.OrientationArchitecture = null;
                    minDefenceTroop.OrientationTroop = this;
                    return minDefenceTroop;
                }
                minEnduranceArchitecture = GetMinEnduranceArchitecture(attackPossibleArchitectures, TargetArchitecture);
                if (minEnduranceArchitecture != null)
                {
                    this.OrientationTroop = null;
                    this.OrientationArchitecture = minEnduranceArchitecture;
                    this.OrientationPosition = Session.Current.Scenario.GetClosestPoint(minEnduranceArchitecture.ArchitectureArea, this.Position);
                    return minEnduranceArchitecture;
                }
            }
            else
            {
                if (minEnduranceArchitecture != null)
                {
                    this.OrientationTroop = null;
                    this.OrientationArchitecture = minEnduranceArchitecture;
                    this.OrientationPosition = Session.Current.Scenario.GetClosestPoint(minEnduranceArchitecture.ArchitectureArea, this.Position);
                    return minEnduranceArchitecture;
                }
                minDefenceTroop = GetMinDefenceTroop(attackPossibleTroops, TargetTroop);
                if (minDefenceTroop != null)
                {
                    this.OrientationTroop = minDefenceTroop;
                    this.OrientationArchitecture = null;
                    minDefenceTroop.OrientationTroop = this;
                    return minDefenceTroop;
                }
            }
            return null;
        }

        private List<Architecture> GetAttackPossibleArchitectures(bool last)
        {
            var result = new List<Architecture>();

            foreach (var point in OffenceArea.Area)
            {
                var architecture = Session.Current.Scenario.GetArchitectureByPosition(point);
                if (architecture != null)
                {
                    if (architecture.Endurance == 0 || IsFriendly(architecture.BelongedFaction)) continue;

                    if (IfAttackArchitecture(architecture, last))
                    {
                        result.Add(architecture);
                    }
                }
            }
            return result;
        }

        private List<Troop> GetAttackPossibleTroops(bool last)
        {
            var result = new List<Troop>();

            foreach (var point in OffenceArea.Area)
            {
                if ((BelongedFaction == null && ViewArea.HasPoint(point)) || (BelongedFaction != null && BelongedFaction.IsPositionKnown(point)))
                {
                    var troop = Session.Current.Scenario.GetTroopByPositionNoCheck(point);
                    if (troop == null || troop == this) continue;
                    
                    if (AttackedTroopList.Contains(troop) || IsFriendly(troop.BelongedFaction) || troop.Status == TroopStatus.Ambushing || !(AirOffence || !troop.IsInArchitecture))
                    {
                        continue;
                    }

                    if (IfAttackTroop(troop, last))
                    {
                        result.Add(troop);
                    }
                }
            }
            return result;
        }

        private int GetAttackTroopCredit(Troop troop, Point position)
        {
            int pureAttackCredit = this.GetPureAttackCredit(troop);
            if (this.PierceAttack || this.BasePierceAttack)
            {
                foreach (Troop troop2 in this.GetTroopsBetween(position, troop.Position))
                {
                    if (this.TroopNoAccidentalInjury)
                    {
                        if (this.IsFriendly(troop2.BelongedFaction))
                        {
                            continue;
                        }
                    }
                    else if (this.IsFriendly(troop2.BelongedFaction))
                    {
                        pureAttackCredit -= (int)(this.GetPureAttackCredit(troop2) * 1.5f);
                        continue;
                    }
                    pureAttackCredit += this.GetPureAttackCredit(troop2);
                }
            }
            if (((this.AreaAttackRadius > 0) || (this.BaseAreaAttackRadius > 0)) || (this.StuntAttackRadius > 0))
            {
                int radius = (this.AreaAttackRadius > this.BaseAreaAttackRadius) ? this.AreaAttackRadius : this.BaseAreaAttackRadius;
                radius = (this.StuntAttackRadius > radius) ? this.StuntAttackRadius : radius;
                foreach (Troop troop2 in this.GetAreaAttackTroops(troop.Position, radius, this.ScatteredShootingOblique))
                {
                    if ((troop2 != troop) && (troop2 != this))
                    {
                        if (this.TroopNoAccidentalInjury)
                        {
                            if (this.IsFriendly(troop2.BelongedFaction))
                            {
                                continue;
                            }
                        }
                        else if (this.IsFriendly(troop2.BelongedFaction))
                        {
                            pureAttackCredit -= (int)(this.GetPureAttackCredit(troop2) * 1.5f);
                            continue;
                        }
                        pureAttackCredit += this.GetPureAttackCredit(troop2);
                    }
                }
            }
            if ((this.BaseAroundAttackRadius > 0) || (this.AroundAttackRadius > 0))
            {
                int radius = Math.Max(this.BaseAroundAttackRadius, this.AroundAttackRadius);
                foreach (Troop troop2 in this.GetAreaAttackTroops(position, radius, true))
                {
                    if ((troop2 != troop) && (troop2 != this))
                    {
                        if (this.TroopNoAccidentalInjury)
                        {
                            if (this.IsFriendly(troop2.BelongedFaction))
                            {
                                continue;
                            }
                        }
                        else if (this.IsFriendly(troop2.BelongedFaction))
                        {
                            pureAttackCredit -= this.GetPureAttackCredit(troop2);
                            continue;
                        }
                        pureAttackCredit += this.GetPureAttackCredit(troop2);
                    }
                }
            }
            if (this.BaseAttackAllOffenceArea || this.AttackAllOffenceArea)
            {
                foreach (var troop2 in GetAllOffenceAreaTroops(position))
                {
                    if (troop2 != troop && troop2 != this)
                    {
                        if (IsFriendly(troop2.BelongedFaction))
                        {
                            if (TroopNoAccidentalInjury) continue;

                            pureAttackCredit -= (int)(GetPureAttackCredit(troop2) * 1.5f);
                            continue;
                        }

                        pureAttackCredit += GetPureAttackCredit(troop2);
                    }
                }
            }
            if (this.BaseAttackEveryAround || this.AttackEveryAround)
            {
                foreach (var troop2 in GetAllOffenceAreaTroops(position))
                {
                    if (troop2 != troop && troop2 != this && !IsFriendly(troop2.BelongedFaction))
                    {
                        pureAttackCredit += GetPureAttackCredit(troop2);
                    }
                }
            }
            int positionHostileOffencingDiscredit = 0;
            Architecture architectureByPositionNoCheck = Session.Current.Scenario.GetArchitectureByPositionNoCheck(position);
            if ((architectureByPositionNoCheck != null) && (architectureByPositionNoCheck.Endurance > 0))
            {
                pureAttackCredit += ((pureAttackCredit * architectureByPositionNoCheck.TotalHostileForce) * 4) / (architectureByPositionNoCheck.TotalFriendlyForce + 1);
            }
            else
            {
                positionHostileOffencingDiscredit = Session.Current.Scenario.GetPositionHostileOffencingDiscredit(this, position);
            }
            if (position != this.Position)
            {
                float terranRateByPosition = this.GetTerranRateByPosition(position);
                return (int)((pureAttackCredit * Math.Pow((double)terranRateByPosition, 2.0)) - (((double)positionHostileOffencingDiscredit) / Math.Pow((double)terranRateByPosition, 2.0)));
            }
            return (pureAttackCredit - positionHostileOffencingDiscredit);
        }

        public int GetAttackTroopDiscredit(Troop troop)
        {
            int num = 0;
            if (troop.Defence == 0)
            {
                return 0x7fffffff;
            }
            int num2 = this.CriticalStrikeChance - troop.AntiCriticalStrikeChance;
            if (num2 > 0)
            {
                num = (this.Offence * ((100 + num2) + ((int)((this.ChaosAfterCriticalStrikeChance * num2) / 100f)))) / troop.Defence;
            }
            else
            {
                num = (this.Offence * 100) / troop.Defence;
            }
            return (num / 8);
        }

        private Troop GetMinIntelligenceTroop(List<Troop> troops, Troop target)
        {
            if (troops.Contains(target)) return target;

            return troops.MinBy(x => x.TroopIntelligence);
        }

        private Troop GetMaxIntelligenceTroop(List<Troop> troops, Troop target)
        {
            if (troops.Contains(target)) return target;

            return troops.MaxBy(x => x.TroopIntelligence);
        }

        private Troop GetMinMoraleTroop(List<Troop> troops, Troop target)
        {
            if (troops.Contains(target)) return target;

            return troops.MinBy(x => x.Morale);
        }

        private Troop GetMaxMoraleTroop(List<Troop> troops, Troop target)
        {
            if (troops.Contains(target)) return target;

            return troops.MaxBy(x => x.Morale);
        }

        private Troop GetCastOrientationTroop(bool last)
        {
            var castPossibleTroops = GetCastPossibleTroops(last);
            if (castPossibleTroops.Count == 0) return null;

            Troop minIntelligenceTroop = null;
            switch (CastDefaultKind)
            {
                case TroopCastDefaultKind.IntelligenceWeakest:
                    minIntelligenceTroop = GetMinIntelligenceTroop(castPossibleTroops, TargetTroop);
                    break;

                case TroopCastDefaultKind.IntelligenceStrongest:
                    minIntelligenceTroop = GetMaxIntelligenceTroop(castPossibleTroops, TargetTroop);
                    break;

                case TroopCastDefaultKind.MoraleLowest:
                    minIntelligenceTroop = GetMinMoraleTroop(castPossibleTroops, TargetTroop);
                    break;

                case TroopCastDefaultKind.MoraleHighest:
                    minIntelligenceTroop = GetMaxMoraleTroop(castPossibleTroops, TargetTroop);
                    break;
            }

            if (minIntelligenceTroop != null)
            {
                OrientationTroop = minIntelligenceTroop;
                minIntelligenceTroop.OrientationTroop = this;
            }
            return minIntelligenceTroop;
        }

        private List<Troop> GetCastPossibleTroops(bool last)
        {
            var result = new List<Troop>();

            foreach (var point in StratagemArea.Area)
            {
                if ((BelongedFaction == null && ViewArea.HasPoint(point)) || (BelongedFaction != null && BelongedFaction.IsPositionKnown(point)))
                {
                    var troop = Session.Current.Scenario.GetTroopByPosition(point);
                    if (troop == null || troop.Action != TroopAction.Stop || troop.Status == TroopStatus.Ambushing) continue;

                    bool isFriendlyFaction = IsFriendly(troop.BelongedFaction);
                    bool isValid = CurrentStratagem.IsValid(troop);

                    bool skip = CurrentStratagem.Friendly
                                ? !isFriendlyFaction || !isValid
                                : isFriendlyFaction || !isValid;

                    if (skip) continue;

                    if (IfCastTroop(troop, last))
                    {
                        result.Add(troop);
                    }
                }
            }
            return result;
        }

        protected Point GetCentrePointInSecondTierPosition(Point position)
        {
            int x = position.X * GameObjectConsts.SecondTierSquareSize;
            int y = position.Y * GameObjectConsts.SecondTierSquareSize;
            if (this.BelongedFaction.SecondTierXResidue > 0)
            {
                x += this.BelongedFaction.SecondTierXResidue / 2;
            }
            else
            {
                x += GameObjectConsts.SecondTierSquareSize / 2;
            }
            if (this.BelongedFaction.SecondTierYResidue > 0)
            {
                y += this.BelongedFaction.SecondTierYResidue / 2;
            }
            else
            {
                y += GameObjectConsts.SecondTierSquareSize / 2;
            }
            return new Point(x, y);
        }

        protected Point GetCentrePointInThirdTierPosition(Point position)
        {
            int x = position.X * GameObjectConsts.ThirdTierSquareSize;
            int y = position.Y * GameObjectConsts.ThirdTierSquareSize;
            if (this.BelongedFaction.ThirdTierXResidue > 0)
            {
                x += this.BelongedFaction.ThirdTierXResidue / 2;
            }
            else
            {
                x += GameObjectConsts.ThirdTierSquareSize / 2;
            }
            if (this.BelongedFaction.ThirdTierYResidue > 0)
            {
                y += this.BelongedFaction.ThirdTierYResidue / 2;
            }
            else
            {
                y += GameObjectConsts.ThirdTierSquareSize / 2;
            }
            return new Point(x, y);
        }

        public string GetCombatMethodDisplayName(int id)
        {
            if (CombatMethods.TryGetValue(id, out var combatMethod))
            {
                return $"{combatMethod.Name}({combatMethod.Combativity - DecrementOfCombatMethodCombativityConsuming})";
            }

            return "----";
        }

        /// <summary>
        /// 部队拥有的战法，顺序与菜单一致，数字快捷键按这个顺序编号
        /// </summary>
        public List<CombatMethod> GetOrderedCombatMethods()
        {
            return Session.Current.Scenario.GameCommonData.AllCombatMethods.Values.Where(m => CombatMethods.ContainsKey(m.ID)).ToList();
        }

        /// <summary>
        /// 战法当前不能使用的原因，能使用时返回null
        /// </summary>
        public string GetCombatMethodFailReason(int id)
        {
            if (!CombatMethodAvail())
            {
                return "部队当前状态不能使用战法";
            }
            if (ProhibitAllAction || ProhibitCombatMethod)
            {
                return "部队被禁止使用战法";
            }
            if (!CombatMethods.TryGetValue(id, out var combatMethod))
            {
                return "部队没有这个战法";
            }
            if (!combatMethod.IsCastable(this))
            {
                return combatMethod.Name + "当前不满足使用条件";
            }
            int cost = combatMethod.Combativity - DecrementOfCombatMethodCombativityConsuming;
            if (cost > Combativity)
            {
                return $"战意不足，{combatMethod.Name}需要{cost}，现有{Combativity}";
            }
            return null;
        }

        public GameArea GetContactArea(Point position)
        {
            return GameArea.GetArea(position, 1, false);
        }

        public List<Troop> GetContactFriendlyTroops()
        {
            var result = new List<Troop>();

            foreach (var point in GameArea.GetArea(Position, 1, true).Area)
            {
                if (point != Position && BelongedFaction.IsPositionKnown(point))
                {
                    var troop = Session.Current.Scenario.GetTroopByPosition(point);
                    if (troop != null && IsFriendly(troop.BelongedFaction))
                    {
                        result.Add(troop);
                    }
                }
            }
            return result;
        }

        public List<Troop> GetContactHostileTroops()
        {
            var result = new List<Troop>();

            foreach (var point in GameArea.GetArea(Position, 1, true).Area)
            {
                if (point != Position && BelongedFaction.IsPositionKnown(point))
                {
                    var troop = Session.Current.Scenario.GetTroopByPosition(point);
                    if (troop != null && !IsFriendly(troop.BelongedFaction))
                    {
                        result.Add(troop);
                    }
                }
            }
            return result;
        }

        public int GetCostByPosition(Point position, bool oblique, int DirectionCost, MilitaryKind kind)
        {
            if ((this.Army.Kind.OneAdaptabilityKind > 0) && (this.Army.Kind.OneAdaptabilityKind != (int) Session.Current.Scenario.GetTerrainKindByPosition(position))
            //if (!this.Army.Kind.IsShell && (kind.OneAdaptabilityKind > 0) && (kind.OneAdaptabilityKind != (int)Session.Current.Scenario.GetTerrainKindByPosition(position))
                && Session.Current.Scenario.GetArchitectureByPosition(position) == null)
            {
                return 1000;
            }
            int mapCost = this.GetMapCost(position, kind);
            mapCost = (DirectionCost > mapCost) ? DirectionCost : mapCost;
            if (oblique)
            {
                if (this.MovabilityLeft >= (mapCost * 7))
                {
                    return mapCost;
                }
            }
            else if (this.MovabilityLeft >= (mapCost * 5))
            {
                return mapCost;
            }
            return 0xdac;
        }

        public int GetCostBySecondTierPosition(Point position)
        {
            if ((((position.X < 0) || (position.Y < 0)) || (position.X >= this.SecondTierMapCost.GetLength(0))) || (position.Y >= this.SecondTierMapCost.GetLength(1)))
            {
                return 0xdac;
            }
            return this.SecondTierMapCost[position.X, position.Y];
        }

        public int GetCostByThirdTierPosition(Point position)
        {
            if ((((position.X < 0) || (position.Y < 0)) || (position.X >= this.ThirdTierMapCost.GetLength(0))) || (position.Y >= this.ThirdTierMapCost.GetLength(1)))
            {
                return 0xdac;
            }
            return this.ThirdTierMapCost[position.X, position.Y];
        }

        private int GetCounterStrikeDiscredit(Troop troop, Point position)
        {
            if (!this.CounterAttackAvail(troop, position))
            {
                return 0;
            }
            int num = 0;
            if (this.Defence == 0)
            {
                return 0x7fffffff;
            }
            num = ((troop.Offence * 100) / this.Defence) / 5;
            if (position != this.Position)
            {
                return (int)(((double)num) / Math.Pow((double)this.GetTerranRateByPosition(position), 2.0));
            }
            return num;
        }

        private CreditPack GetCreditByPosition(Point position)
        {
            int num = -2147483648;
            bool flag = false;
            bool flag2 = false;
            Troop troop = null;
            Architecture architecture = null;
            Point zero = Point.Zero;
            if (!this.OffenceOnlyBeforeMove || position == this.Position || this.OffenceOnlyBeforeMoveFlag)
            {
                foreach (Point point2 in this.GetOffenceArea(position).Area)
                {
                    if (((this.BelongedFaction == null) || this.BelongedFaction.IsPositionKnown(point2)) || Session.Current.Scenario.PositionIsArchitecture(point2))
                    {
                        int attackArchitecutreCredit;
                        Troop troopByPositionNoCheck;
                        int simpleDistance;
                        int surroundingCredit;
                        int num2 = Session.Current.Scenario.GetSimpleDistance(position, point2) * 10;
                        Architecture architectureByPositionNoCheck = Session.Current.Scenario.GetArchitectureByPositionNoCheck(point2);
                        if ((((architectureByPositionNoCheck != null) && (architectureByPositionNoCheck.Endurance > 0)) && (architectureByPositionNoCheck == this.WillArchitecture)) && !this.IsFriendly(architectureByPositionNoCheck.BelongedFaction))
                        {
                            flag = true;
                            attackArchitecutreCredit = this.GetAttackArchitecutreCredit(architectureByPositionNoCheck);
                            if ((this.ViewingHostileTroopCount > 0) || GameObject.GetChance(33))
                            {
                                attackArchitecutreCredit += num2;
                            }
                            if (((this.WillArchitecture != null) && (this.WillArchitecture.BelongedFaction != this.BelongedFaction)) && (this.WillArchitecture.BelongedFaction != architectureByPositionNoCheck.BelongedFaction))
                            {
                                attackArchitecutreCredit /= 2;
                            }
                            float terranRateByPosition = this.GetTerranRateByPosition(position);
                            attackArchitecutreCredit = (int)(attackArchitecutreCredit * Math.Pow((double)terranRateByPosition, 2.0));
                            if (attackArchitecutreCredit > num)
                            {
                                num = attackArchitecutreCredit;
                                troop = null;
                                architecture = architectureByPositionNoCheck;
                                zero = point2;
                            }
                            if ((this.BelongedFaction == null) || this.BelongedFaction.IsPositionKnown(point2))
                            {
                                troopByPositionNoCheck = Session.Current.Scenario.GetTroopByPositionNoCheck(point2);
                                if ((troopByPositionNoCheck != null) && !this.IsFriendly(troopByPositionNoCheck.BelongedFaction))
                                {
                                    if (this.AirOffence)
                                    {
                                        attackArchitecutreCredit = this.GetAttackTroopCredit(troopByPositionNoCheck, position) - this.GetCounterStrikeDiscredit(troopByPositionNoCheck, position);
                                        if ((this.SimulatingCombatMethod != null) && this.SimulatingCombatMethod.ViewingHostile)
                                        {
                                            if (GameObject.Random(5 + this.ViewingHostileTroopCount) > 5)
                                            {
                                                simpleDistance = Session.Current.Scenario.GetSimpleDistance(position, this.Position);
                                                if (simpleDistance > 10)
                                                {
                                                    simpleDistance = 10;
                                                }
                                                attackArchitecutreCredit += GameObject.Square(simpleDistance + this.ViewingHostileTroopCount) * 5;
                                            }
                                            else
                                            {
                                                attackArchitecutreCredit /= 2;
                                            }
                                        }
                                        surroundingCredit = this.GetSurroundingCreditAt(troopByPositionNoCheck, position) * Session.GlobalVariables.SurroundFactor;
                                        if (surroundingCredit > 0 && !troopByPositionNoCheck.StuntAvoidSurround)
                                        {
                                            attackArchitecutreCredit += surroundingCredit * (100 - troopByPositionNoCheck.AvoidSurroundedChance);
                                        }
                                        attackArchitecutreCredit += num2;
                                        if (((this.WillArchitecture != null) && (this.WillArchitecture.BelongedFaction != this.BelongedFaction)) && (this.WillArchitecture.BelongedFaction != troopByPositionNoCheck.BelongedFaction))
                                        {
                                            attackArchitecutreCredit /= 2;
                                        }
                                        if (attackArchitecutreCredit > num)
                                        {
                                            num = attackArchitecutreCredit;
                                            troop = troopByPositionNoCheck;
                                            architecture = null;
                                        }
                                    }
                                    else
                                    {
                                        flag2 = true;
                                    }
                                }
                            }
                        }
                        else if ((this.BelongedFaction == null) || this.BelongedFaction.IsPositionKnown(point2))
                        {
                            troopByPositionNoCheck = Session.Current.Scenario.GetTroopByPositionNoCheck(point2);
                            if (((troopByPositionNoCheck != null) && !this.IsFriendly(troopByPositionNoCheck.BelongedFaction)) && (troopByPositionNoCheck.Status != TroopStatus.Ambushing))
                            {
                                flag = true;
                                attackArchitecutreCredit = this.GetAttackTroopCredit(troopByPositionNoCheck, position) - this.GetCounterStrikeDiscredit(troopByPositionNoCheck, position);
                                if ((this.SimulatingCombatMethod != null) && this.SimulatingCombatMethod.ViewingHostile)
                                {
                                    if (GameObject.Random(5 + this.ViewingHostileTroopCount) > 5)
                                    {
                                        simpleDistance = Session.Current.Scenario.GetSimpleDistance(position, this.Position);
                                        if (simpleDistance > 10)
                                        {
                                            simpleDistance = 10;
                                        }
                                        attackArchitecutreCredit += GameObject.Square(simpleDistance + this.ViewingHostileTroopCount) * 5;
                                    }
                                    else
                                    {
                                        attackArchitecutreCredit /= 2;
                                    }
                                }
                                surroundingCredit = this.GetSurroundingCreditAt(troopByPositionNoCheck, position) * Session.GlobalVariables.SurroundFactor;
                                if (surroundingCredit > 0 && !troopByPositionNoCheck.StuntAvoidSurround)
                                {
                                    attackArchitecutreCredit += surroundingCredit * (100 - troopByPositionNoCheck.AvoidSurroundedChance);
                                }
                                attackArchitecutreCredit += num2;
                                if (((this.WillArchitecture != null) && (this.WillArchitecture.BelongedFaction != this.BelongedFaction)) && (this.WillArchitecture.BelongedFaction != troopByPositionNoCheck.BelongedFaction))
                                {
                                    attackArchitecutreCredit /= 2;
                                }
                                if (attackArchitecutreCredit > num)
                                {
                                    num = attackArchitecutreCredit;
                                    troop = troopByPositionNoCheck;
                                    architecture = null;
                                }
                            }
                        }
                    }
                }
            }
            if (((num > 0) && Session.Current.Scenario.PositionIsOnFire(position)) && (((this.BelongedFaction == null) && this.ViewArea.HasPoint(position)) || ((this.BelongedFaction != null) && this.BelongedFaction.IsPositionKnown(position))))
            {
                num = num - (int)(300 * Math.Max(1, 50.0 / this.Army.Scales));
            }
            CreditPack pack = new CreditPack();
            pack.Position = position;
            if (troop != null)
            {
                pack.Distance = Session.Current.Scenario.GetDistance(position, troop.Position);
            }
            if (architecture != null)
            {
                pack.Distance = Session.Current.Scenario.GetDistance(position, zero);
            }
            if (flag && (num > 0))
            {
                num += this.GetFoodCredit(position);
                num += this.GetLegionCredit(position);
                num += this.GetHostileRoutewayCredit(position);
                num += this.GetTerrainCredit(position);

                // 未展开的工兵营为脆皮支援兵种，严禁主动贴敌近战：避开敌军贴脸与无掩护前排，偏好留在友军主力后方且距目标敌城 2~4 格的安全构筑区
                if (this.IsEngineerUnit && !this.IsDeployedEngineer)
                {
                    bool hostileAdjacent = false;
                    bool hostileWithin2 = false;
                    bool friendlyEscortBetween = false;
                    double posToTarget = (this.WillArchitecture != null && !this.IsFriendly(this.WillArchitecture.BelongedFaction))
                        ? Session.Current.Scenario.GetDistance(position, this.WillArchitecture.ArchitectureArea)
                        : double.MaxValue;

                    foreach (Point near in GameArea.GetArea(position, 2, true).Area)
                    {
                        if (near == position) continue;
                        Troop nearTroop = Session.Current.Scenario.GetTroopByPosition(near);
                        if (nearTroop == null || nearTroop == this || nearTroop.Destroyed) continue;
                        int cheb = Math.Max(Math.Abs(near.X - position.X), Math.Abs(near.Y - position.Y));
                        if (!this.IsFriendly(nearTroop.BelongedFaction) && nearTroop.Status != TroopStatus.Ambushing)
                        {
                            hostileWithin2 = true;
                            if (cheb <= 1) hostileAdjacent = true;
                        }
                        else if (this.IsFriendlyWithoutTruce(nearTroop.BelongedFaction)
                            && nearTroop.Army?.Kind != null
                            && nearTroop.Army.Kind.Type != MilitaryType.SiegeEquipment)
                        {
                            double escortToTarget = (this.WillArchitecture != null && !this.IsFriendly(this.WillArchitecture.BelongedFaction))
                                ? Session.Current.Scenario.GetDistance(near, this.WillArchitecture.ArchitectureArea)
                                : double.MaxValue;
                            if (escortToTarget <= posToTarget)
                            {
                                friendlyEscortBetween = true;
                            }
                        }
                    }

                    if (hostileAdjacent)
                    {
                        num -= 500;
                    }
                    else if (hostileWithin2 && !friendlyEscortBetween)
                    {
                        num -= 260;
                    }
                    if (friendlyEscortBetween)
                    {
                        num += 220;
                    }
                    if (posToTarget >= 2.0 && posToTarget <= EngineerBlueprint.SiegeMaxEnemyArchDistance)
                    {
                        num += 160;
                    }
                }
                // 远程兵种（弓弩/投石等不能近战格斗）站位拉扯：避开被敌近战贴脸，偏好在 2+ 格安全距离且有友军掩护的位置输出
                else if (this.OffenceRadius >= 2 && !this.ContactOffence)
                {
                    bool hostileAdjacent = false;
                    bool friendlyScreenNearby = false;
                    foreach (Point adj in GameArea.GetArea(position, 1, true).Area)
                    {
                        if (adj == position) continue;
                        Troop adjTroop = Session.Current.Scenario.GetTroopByPosition(adj);
                        if (adjTroop == null || adjTroop == this) continue;
                        if (!this.IsFriendly(adjTroop.BelongedFaction) && adjTroop.Status != TroopStatus.Ambushing)
                        {
                            hostileAdjacent = true;
                        }
                        else if (this.IsFriendlyWithoutTruce(adjTroop.BelongedFaction) && adjTroop.ContactOffence)
                        {
                            friendlyScreenNearby = true;
                        }
                    }
                    if (hostileAdjacent)
                    {
                        num -= 220;
                    }
                    else
                    {
                        if (troop != null && Session.Current.Scenario.GetSimpleDistance(position, troop.Position) >= 2)
                        {
                            num += 90;
                        }
                        if (friendlyScreenNearby)
                        {
                            num += 70;
                        }
                    }
                }

                num *= this.GetNextToArchitectureCredit(position);
                // TODO complete this
                // num *= this.GetBlockingTroopCredit(position);

                pack.Credit = num;
                pack.TargetTroop = troop;
                pack.TargetArchitecture = architecture;
            }
            else if (this.RationDaysLeft <= GameObject.Random(2))
            {
                pack.Credit = this.GetFoodCredit(position);
            }
            else
            {
                pack.Credit = 0;
            }
            pack.HasUnAttackableTroop = flag2;
            return pack;
        }

        private int GetNextToArchitectureCredit(Point position)
        {
            foreach (Point p in this.WillArchitecture.ArchitectureArea.Area)
            {
                if (Session.Current.Scenario.GetSimpleDistance(position, p) <= 1)
                {
                    // hostile
                    int cnt = 0;
                    Architecture a = Session.Current.Scenario.GetArchitectureByPosition(new Point(position.X, position.Y - 1));
                    if (a != null && a.IsHostile(this.BelongedFaction))
                    {
                        cnt++;
                    }
                    a = Session.Current.Scenario.GetArchitectureByPosition(new Point(position.X, position.Y + 1));
                    if (a != null && a.IsHostile(this.BelongedFaction))
                    {
                        cnt++;
                    }
                    a = Session.Current.Scenario.GetArchitectureByPosition(new Point(position.X - 1, position.Y));
                    if (a != null && a.IsHostile(this.BelongedFaction))
                    {
                        cnt++;
                    }
                    a = Session.Current.Scenario.GetArchitectureByPosition(new Point(position.X + 1, position.Y));
                    if (a != null && a.IsHostile(this.BelongedFaction))
                    {
                        cnt++;
                    }

                    if (cnt < 2)
                    {
                        return 2;
                    }

                    // friendly
                    if (a != null && a.IsFriendly(this.BelongedFaction))
                    {
                        if (a.Endurance <= 0)
                        {
                            if (a.BelongedFaction.ArchitectureCount == 1)
                            {
                                return 200;
                            }
                            else
                            {
                                return 3;
                            }
                        }
                        else
                        {
                            return 2;
                        }
                    }
                }
            }
            return 1;
        }

        private double GetBlockingTroopCredit(Point position)
        {
            double result = 1;
            Point p;
            Troop u;

            p = new Point(position.X, position.Y - 1);
            u = Session.Current.Scenario.GetTroopByPosition(p);
            if (u != null && u.BelongedFaction.IsHostile(this.BelongedFaction))
            {
                int ms = u.GetMovingSpaces();
                result *= 1 + (4 - ms) * (4 - ms) * 0.1;
            }

            p = new Point(position.X, position.Y + 1);
            u = Session.Current.Scenario.GetTroopByPosition(p);
            if (u != null && u.BelongedFaction.IsHostile(this.BelongedFaction))
            {
                int ms = u.GetMovingSpaces();
                result *= 1 + (4 - ms) * (4 - ms) * 0.1;
            }

            p = new Point(position.X - 1, position.Y);
            u = Session.Current.Scenario.GetTroopByPosition(p);
            if (u != null && u.BelongedFaction.IsHostile(this.BelongedFaction))
            {
                int ms = u.GetMovingSpaces();
                result *= 1 + (4 - ms) * (4 - ms) * 0.1;
            }

            p = new Point(position.X + 1, position.Y);
            u = Session.Current.Scenario.GetTroopByPosition(p);
            if (u != null && u.BelongedFaction.IsHostile(this.BelongedFaction))
            {
                int ms = u.GetMovingSpaces();
                result *= 1 + (4 - ms) * (4 - ms) * 0.1;
            }



            return result;
        }


        private int GetMovingSpaces()
        {
            int result = 0;

            Point p;
            Troop u;
            Architecture a;
            TerrainDetail d;

            p = new Point(this.Position.X, this.Position.Y - 1);
            u = Session.Current.Scenario.GetTroopByPosition(p);
            a = Session.Current.Scenario.GetArchitectureByPosition(p);
            d = Session.Current.Scenario.GetTerrainDetailByPosition(p);
            if ((u == null || u.BelongedFaction.IsFriendly(this.BelongedFaction)) &&
                (a == null || a.BelongedFaction.IsFriendly(this.BelongedFaction)) &&
                this.Army.Kind.Adaptabilities[d.ID] > this.Army.Kind.Movability)
            {
                result++;
            }

            p = new Point(this.Position.X, this.Position.Y + 1);
            u = Session.Current.Scenario.GetTroopByPosition(p);
            a = Session.Current.Scenario.GetArchitectureByPosition(p);
            d = Session.Current.Scenario.GetTerrainDetailByPosition(p);
            if ((u == null || u.BelongedFaction.IsFriendly(this.BelongedFaction)) &&
                (a == null || a.BelongedFaction.IsFriendly(this.BelongedFaction)) &&
                this.Army.Kind.Adaptabilities[d.ID] > this.Army.Kind.Movability)
            {
                result++;
            }

            p = new Point(this.Position.X - 1, this.Position.Y);
            u = Session.Current.Scenario.GetTroopByPosition(p);
            a = Session.Current.Scenario.GetArchitectureByPosition(p);
            d = Session.Current.Scenario.GetTerrainDetailByPosition(p);
            if ((u == null || u.BelongedFaction.IsFriendly(this.BelongedFaction)) &&
                (a == null || a.BelongedFaction.IsFriendly(this.BelongedFaction)) &&
                this.Army.Kind.Adaptabilities[d.ID] > this.Army.Kind.Movability)
            {
                result++;
            }

            p = new Point(this.Position.X + 1, this.Position.Y);
            u = Session.Current.Scenario.GetTroopByPosition(p);
            a = Session.Current.Scenario.GetArchitectureByPosition(p);
            d = Session.Current.Scenario.GetTerrainDetailByPosition(p);
            if ((u == null || u.BelongedFaction.IsFriendly(this.BelongedFaction)) &&
                (a == null || a.BelongedFaction.IsFriendly(this.BelongedFaction)) &&
                this.Army.Kind.Adaptabilities[d.ID] > this.Army.Kind.Movability)
            {
                result++;
            }

            return result;
        }

        public Rectangle GetCurrentDirectionAnimationRectangle(Rectangle origin)
        {
            if (this.MoveAnimationFrames.Count > this.moveFrameIndex)
            {
                this.moveStayCount++;
                if (this.moveStayCount >= Setting.Current.GlobalVariables.TroopMoveSpeed)
                {
                    this.moveStayCount = 0;
                    this.moveFrameIndex++;
                    if (Setting.Current.GlobalVariables.TroopMoveSpeed < 0)
                    {
                        this.moveFrameIndex += -Setting.Current.GlobalVariables.TroopMoveSpeed;
                    }
                    if (this.moveFrameIndex >= this.MoveAnimationFrames.Count)
                    {
                        this.moveFrameIndex = 0;
                        this.Action = TroopAction.Stop;
                        return origin;
                    }
                }
                return new Rectangle(origin.X - this.MoveAnimationFrames[(this.MoveAnimationFrames.Count - this.moveFrameIndex) - 1].X, origin.Y - this.MoveAnimationFrames[(this.MoveAnimationFrames.Count - this.moveFrameIndex) - 1].Y, origin.Width, origin.Height);
            }
            this.moveFrameIndex = 0;
            this.Action = TroopAction.Stop;
            return origin;
        }

        public Rectangle GetCurrentDisplayRectangle(int width, bool hold)
        {
            bool flag;
            Rectangle rectangle = this.CurrentAnimation.GetCurrentDisplayRectangle(ref this.currentTroopAnimationIndex, ref this.currentTroopStayIndex, width, (int)this.Direction, out flag, hold);
            if (flag)
            {
                var finishedAction = this.Action;
                this.currentTroopAnimationIndex = 0;
                this.Action = TroopAction.Stop;
                if (finishedAction == TroopAction.Attack)
                {
                    this.ApplyDamageList();
                }
                else if (finishedAction == TroopAction.Cast)
                {
                    this.ApplyStratagemEffect();
                }
            }
            return rectangle;
        }

        public Rectangle GetCurrentPreTroopActionRectangle(int width)
        {
            bool flag;
            Rectangle rectangle = this.TileAnimation.GetCurrentDisplayRectangle(ref this.currentTileAnimationIndex, ref this.currentTileStayIndex, width, 0, out flag, false);
            if (flag)
            {
                this.PreAction = TroopPreAction.None;
                if (this.Action == TroopAction.Attack)
                {
                    this.AttackStarted = true;
                }
            }
            return rectangle;
        }

        public Rectangle GetCurrentStopDisplayRectangle(int width)
        {
            bool flag;
            Rectangle rectangle = this.CurrentAnimation.GetCurrentDisplayRectangle(ref this.stoppedTroopAnimationIndex, ref this.stoppedTroopStayIndex, width, (int)this.Direction, out flag, false);
            if (flag)
            {
                this.stoppedTroopAnimationIndex = 0;
            }
            return rectangle;
        }

        public bool GetCurrentStratagemSuccess(Troop troop, bool inevitableSuccess, bool invincible, bool lowerIntelligenceInvincible)
        {
            if (this.CurrentStratagem == null || troop == null) return false;

            int num = 0;
            bool flag = false;
            if (!this.CurrentStratagem.Friendly)
            {
                num = ((((this.TroopIntelligence + this.StratagemChanceIncrement) + this.Leader.Calmness) - troop.TroopIntelligence) - troop.AntiStratagemChanceIncrement) - troop.Leader.Calmness;
                if (invincible)
                {
                    flag = false;
                }
                else if (lowerIntelligenceInvincible && (this.TroopIntelligence < troop.TroopIntelligence))
                {
                    flag = false;
                }
                else if (inevitableSuccess && (this.TroopIntelligence > troop.TroopIntelligence))
                {
                    flag = true;
                }
                else
                {
                    int chance = this.CurrentStratagem.Chance + num;
                    flag = GameObject.GetChance(chance);
                }
            }
            else
            {
                flag = GameObject.GetChance(this.TroopIntelligence + this.StratagemChanceIncrement);
            }
            if (!this.CurrentStratagem.Friendly)
            {
                if (flag)
                {
                    if (StratagemTargetTroop == troop)
                    {
                        WaitForDeepChaos = !troop.NeverBeIntoChaos && !troop.OutburstNeverBeIntoChaos &&
                            (GameObject.GetChance(ChaosAfterStratagemSuccessChance) || GameObject.GetChance((TroopIntelligence - troop.TroopIntelligence) / 2));
                        if (WaitForDeepChaos)
                        {
                            DeepChaosTargetTroop = troop;
                            WaitForDeepChaosFrameCount = 100;
                        }
                    }
                 
                    eventManager.Publish(new StratagemSuccessedEvent(this, troop, CurrentStratagem, true));

                    Persons.MaxBy(x => x.Intelligence).StratagemSuccessCount++;
                    troop.Persons.MaxBy(x => x.Intelligence).StratagemBeSuccessCount++;
                    Army.StratagemSuccessCount++;
                    troop.Army.StratagemBeSuccessCount++;

                }
                else
                {
                    TileAnimation animation = Session.Current.Scenario.GeneratorOfTileAnimation.AddTileAnimation(TileAnimationKind.抵挡, troop.Position, false);
                    if (animation != null)
                    {
                        troop.TryToPlaySound(troop.Position, getSoundPath(animation.LinkedAnimation));
                    }
                  
                    eventManager.Publish(new ResistStratagemEvent(this, troop, CurrentStratagem, true));

                    Persons.MaxBy(x => x.Intelligence).StratagemFailCount++;

                    if (troop.PersonCount > 0)
                    {
                        troop.Persons.MaxBy(x => x.Intelligence).StratagemBeFailCount++;
                    }
                    Army.StratagemFailCount++;
                    troop.Army.StratagemBeFailCount++;
                }
            }
            else if (flag)
            {
                if (troop != null && this != troop)
                {
                    eventManager.Publish(new StratagemSuccessedEvent(this, troop, CurrentStratagem, false));
                }
                Persons.MaxBy(x => x.Intelligence).StratagemSuccessCount++;
                Army.StratagemSuccessCount++;
            }
            else if (troop != null)
            {
                eventManager.Publish(new ResistStratagemEvent(this, troop, CurrentStratagem, false));
                Persons.MaxBy(x => x.Intelligence).StratagemFailCount++;
                Army.StratagemFailCount++;
            }
            int increment = (2 + (flag ? 1 : 0)) + (this.WaitForDeepChaos ? 2 : 0);
            this.IncreaseStratagemExperience(increment, true);
            if (troop != null)
            {
                troop.IncreaseStratagemExperience(increment, false);
            }
            if (this.BelongedFaction != null && troop != null)
            {
                if (flag)
                {
                    if (this.BelongedFaction.RateOfCombativityRecoveryAfterStratagemSuccess > 0f)
                    {
                        this.IncreaseCombativity(StaticMethods.GetRandomValue((int)((this.Leader.Calmness * 100) * this.BelongedFaction.RateOfCombativityRecoveryAfterStratagemSuccess), 100));
                    }
                    if (troop.BelongedFaction != this.BelongedFaction)
                    {
                        troop.army.Tiredness += this.stratagemTirednessIncrease;
                        foreach (Person p in troop.Persons)
                        {
                            p.Tiredness += this.stratagemTirednessIncrease;
                        }
                    }
                    if (this.stratagemStealTroop > 0 && troop.BelongedFaction != this.BelongedFaction)
                    {
                        int c = Math.Min(troop.Quantity, this.stratagemStealTroop);
                        troop.DecreaseQuantity(c);
                        this.IncreaseQuantity(c);
                        Troop.CheckTroopRout(this, troop);
                    }
                    if (this.stratagemStealInjury > 0 && troop.BelongedFaction != this.BelongedFaction)
                    {
                        int c = Math.Min(troop.InjuryQuantity, this.stratagemStealInjury);
                        troop.DecreaseInjuryQuantity(c);
                        this.IncreaseInjuryQuantity(c);
                    }
                    if (this.stratagemMoraleDecrease > 0 && troop.BelongedFaction != this.BelongedFaction)
                    {
                        troop.DecreaseMorale(this.stratagemMoraleDecrease);
                    }
                    if (this.stratagemCombativityDecrease > 0 && troop.BelongedFaction != this.BelongedFaction)
                    {
                        troop.DecreaseCombativity(this.stratagemCombativityDecrease);
                    }
                    if (this.stratagemTroopDecrease > 0 && troop.BelongedFaction != this.BelongedFaction)
                    {
                        troop.DecreaseQuantity(this.stratagemTroopDecrease);
                        Troop.CheckTroopRout(this, troop);
                    }
                    if (this.stratagemInjuryDecrease > 0 && troop.BelongedFaction != this.BelongedFaction)
                    {
                        troop.DecreaseInjuryQuantity(this.stratagemInjuryDecrease);
                    }
                    if (this.stratagemLoyaltyDecrease > 0 && troop.BelongedFaction != this.BelongedFaction)
                    {
                        foreach (Person p in troop.Persons)
                        {
                            p.TempLoyaltyChange -= this.stratagemLoyaltyDecrease;
                        }
                    }
                    if (this.stratagemStealFood > 0 && troop.BelongedFaction != this.BelongedFaction)
                    {
                        int c = Math.Min(troop.Food, this.stratagemStealFood);
                        troop.Food -= c;
                        this.IncreaseFood(c);
                    }
                    return flag;
                }
                if (this.BelongedFaction.RateOfCombativityRecoveryAfterStratagemFail > 0f)
                {
                    this.IncreaseCombativity(StaticMethods.GetRandomValue((int)((this.Leader.Calmness * 100) * this.BelongedFaction.RateOfCombativityRecoveryAfterStratagemFail), 100));
                }
            }
            return flag;
        }

        public Rectangle GetCurrentTroopTileAnimationRectangle(int width)
        {
            bool flag;
            Rectangle rectangle = this.TileAnimation.GetCurrentDisplayRectangle(ref this.currentTileAnimationIndex, ref this.currentTileStayIndex, width, 0, out flag, false);
            if (flag)
            {
                this.currentTileAnimationIndex = 0;
            }
            return rectangle;
        }

        public GameArea GetDayArea(int Days)
        {
            return this.pathFinder.GetDayArea(Days);
        }

        public static int GetDistance(Point start, Point end)
        {
            return (Math.Abs((int)(end.X - start.X)) + Math.Abs((int)(end.Y - start.Y)));
        }

        public Rectangle GetEffectTroopTileAnimationRectangle(int width)
        {
            bool flag;
            Rectangle rectangle = this.EffectTileAnimation.GetCurrentDisplayRectangle(ref this.effectTileAnimationIndex, ref this.effectTileStayIndex, width, 0, out flag, false);
            if (flag)
            {
                this.effectTileAnimationIndex = 0;
            }
            return rectangle;
        }

        public Point GetFirstTierDestinationFromSecondTier(MilitaryKind kind)
        {
            if (!LaunchSecondPathFinder(this.Position, this.Destination, kind))
            {
                return this.Destination;
            }
            return this.GetCentrePointInSecondTierPosition(this.GetSecondTierDestination());
        }

        private int GetFoodCredit(Point position)
        {
            bool flag;
            if (this.BelongedFaction == null || this.BelongedLegion == null || !Session.GlobalVariables.LiangdaoXitong)
            {
                return 0;
            }
            if (((this.ViewingWillArchitecture && (this.WillArchitecture != null)) && ((this.WillArchitecture.BelongedFaction == this.BelongedFaction) && (this.WillArchitecture.RecentlyAttacked <= 0))) && GameObject.GetChance(0x21))
            {
                return 0;
            }
            int num = 0;
            if (this.RationDaysLeft <= 1)
            {
                foreach (var architecture in Session.Current.Scenario.GetSupplyArchitecturesByPositionAndFaction(position, BelongedFaction))
                {
                    if (architecture.Food >= this.FoodCostPerDay)
                    {
                        return 10000;
                    }
                }
                if ((this.BelongedLegion.PreferredRouteway != null) && this.BelongedLegion.PreferredRouteway.IsEnough(position, this.FoodCostPerDay))
                {
                    return 10000;
                }
            }
            if ((this.RationDaysLeft <= 3) && ((this.RationDaysLeft != 3) || !GameObject.GetChance(50)))
            {
                flag = false;

                foreach (var architecture in Session.Current.Scenario.GetSupplyArchitecturesByPositionAndFaction(position, BelongedFaction))
                {
                    if (architecture.Food >= this.FoodCostPerDay)
                    {
                        num += 62;
                        this.HasSupply = true;
                        flag = true;
                        break;
                    }
                }
            }
            else
            {
                flag = false;
                foreach (var architecture in Session.Current.Scenario.GetSupplyArchitecturesByPositionAndFaction(position, BelongedFaction))
                {
                    if (architecture.Food >= this.FoodCostPerDay)
                    {
                        num += 34;
                        flag = true;
                        this.HasSupply = true;
                        break;
                    }
                }
                if (!flag)
                {
                    if ((this.BelongedLegion.PreferredRouteway != null) && this.BelongedLegion.PreferredRouteway.IsEnough(position, this.FoodCostPerDay))
                    {
                        num += 46;
                        this.HasSupply = true;
                    }
                    else
                    {
                        foreach (RoutePoint point in Session.Current.Scenario.GetSupplyRoutePointsByPositionAndFaction(position, this.BelongedFaction))
                        {
                            if (point.BelongedRouteway.IsEnough(point.ConsumptionRate, this.FoodCostPerDay))
                            {
                                num += 22;
                                this.HasSupply = true;
                                break;
                            }
                        }
                    }
                }
                if (!this.ViewingWillArchitecture)
                {
                    if (this.CurrentPath == null)
                    {
                        num += Session.Current.Scenario.GetSimpleDistance(this.Position, position) + (int)(this.DistanceToWillArchitecture - Session.Current.Scenario.GetDistance(position, this.WillArchitecture.ArchitectureArea));
                    }
                    else
                    {
                        num += (this.GetPositionIndexInCurrentPath(position) * 0x13) + (int)(this.DistanceToWillArchitecture - Session.Current.Scenario.GetDistance(position, this.WillArchitecture.ArchitectureArea));
                    }
                }
                return num;
            }
            if (!flag)
            {
                if ((this.BelongedLegion.PreferredRouteway != null) && this.BelongedLegion.PreferredRouteway.IsEnough(position, this.FoodCostPerDay))
                {
                    num += 41;
                    this.HasSupply = true;
                }
                else
                {
                    foreach (RoutePoint point in Session.Current.Scenario.GetSupplyRoutePointsByPositionAndFaction(position, this.BelongedFaction))
                    {
                        if (point.BelongedRouteway.IsEnough(point.ConsumptionRate, this.FoodCostPerDay))
                        {
                            num += 40;
                            this.HasSupply = true;
                            break;
                        }
                    }
                }
            }

            if (this.CurrentPath == null)
            {
                num = ((((num * GameObject.Square(4 - this.RationDaysLeft)) + Session.Current.Scenario.GetSimpleDistance(this.Position, position)) + ((int)((this.DistanceToWillArchitecture - Session.Current.Scenario.GetDistance(position, this.WillArchitecture.ArchitectureArea)) * 1.0))) + this.Army.MoraleCeiling) - this.Army.Morale;
            }
            else
            {
                num += ((((this.GetPositionIndexInCurrentPath(position) * GameObject.Square(4 - this.RationDaysLeft)) * 0x13) + ((int)(this.DistanceToWillArchitecture - Session.Current.Scenario.GetDistance(position, this.WillArchitecture.ArchitectureArea)))) + this.Army.MoraleCeiling) - this.Army.Morale;
            }

            return num;
        }

        public List<Troop> GetFriendlyTroopsInView()
        {
            var result = new List<Troop>();

            foreach (var point in ViewArea.Area)
            {
                var troop = Session.Current.Scenario.GetTroopByPosition(point);
                if (troop != null && troop != this && IsFriendly(troop.BelongedFaction))
                {
                    result.Add(troop);
                }
            }
            return result;
        }

        /// <summary>
        /// 获取最高战力的位置
        /// </summary>
        /// <param name="points"></param>
        /// <returns></returns>
        public List<Point> GetHighestFightingForceArea(List<Point> points)
        {
            var result = new List<Point>();

            if (points.Count == 0) return result; 
            
            int num = int.MinValue;
            foreach (var point in points)
            {
                var troop = CreateSimulateTroop(Candidates, Army, point);
                int fightingForce = troop.FightingForce;
                troop.Destroy(true, false);

                if (fightingForce > num)
                {
                    num = fightingForce;
                    result.Clear();
                    result.Add(point);
                }
                else if (fightingForce == num)
                {
                    result.Add(point);
                }

                foreach (var person in Persons)
                {
                    person.LocationTroop = this;
                }
            }

            return result;
        }

        private int GetHostileRoutewayCredit(Point position)
        {
            if (this.BelongedFaction == null)
            {
                return 0;
            }
            int num = 0;
            if ((this.BelongedFaction.GetKnownAreaData(position) >= Session.GlobalVariables.ScoutRoutewayInformationLevel) && this.BelongedLegion != null && (this.BelongedLegion.HasCuttingRoutewayTroop || GameObject.GetChance(10)))
            {
                foreach (Routeway routeway in Session.Current.Scenario.GetActiveRoutewayListByPosition(position))
                {
                    if (!this.IsFriendly(routeway.BelongedFaction))
                    {
                        num += 10;
                    }
                }
            }
            return num;
        }

        /// <summary>
        /// 获取视野内的敌方部队
        /// </summary>
        /// <returns></returns>
        public List<Troop> GetHostileTroopsInView()
        {
            var result = new List<Troop>();

            foreach (var point in ViewArea.Area)
            {
                var troop = Session.Current.Scenario.GetTroopByPosition(point);
                if (troop != null && !IsFriendly(troop.BelongedFaction))
                {
                    result.Add(troop);
                }
            }

            return result;
        }

        private int GetLegionCredit(Point position)
        {
            if (this.BelongedLegion != null)
            {
                if (this.BelongedLegion.CoreTroop == this)
                {
                    return 0;
                }
                if (Session.Current.Scenario.IsTroopViewingPosition(this.BelongedLegion.CoreTroop, position) && (this.BelongedLegion.WillArchitecture.IsViewing(position) || GameObject.GetChance(10)))
                {
                    return 10;
                }
            }
            return 0;
        }

        private int GetMapCost(Point position, MilitaryKind kind)
        {
            if (this.BelongedFaction != null)
            {
                return this.BelongedFaction.GetMapCost(this, position, kind);
            }
            if (Session.Current.Scenario.PositionOutOfRange(position))
            {
                return 0xdac;
            }
            return ((this.GetTerrainAdaptability((TerrainKind)Session.Current.Scenario.ScenarioMap.MapData[position.X, position.Y]) + Session.Current.Scenario.GetWaterPositionMapCost(this.Army.Kind, position)) + Session.Current.Scenario.GetPositionMapCost(null, position));
        }

        private Architecture GetMovableBaseViewSelfArchitecture()
        {
            foreach (Point point in this.BaseViewArea.Area)
            {
                Architecture architectureByPosition = Session.Current.Scenario.GetArchitectureByPosition(point);
                if (((architectureByPosition != null) && (architectureByPosition.BelongedFaction == this.BelongedFaction)) && this.IsAccessable(Session.Current.Scenario.GetClosestPoint(architectureByPosition.ArchitectureArea, this.Position)))
                {
                    return architectureByPosition;
                }
            }
            return null;
        }






        private CreditPack GetMoveCreditByPosition(Point p)
        {
            List<RoutePoint> supplyRoutePointsByPositionAndFaction = Session.Current.Scenario.GetSupplyRoutePointsByPositionAndFaction(p, this.BelongedFaction);
            CreditPack pack = new CreditPack();
            pack.Position = p;
            pack.Credit += this.GetFoodCredit(p);
            pack.Credit += this.GetHostileRoutewayCredit(p);
            pack.Credit += this.GetTerrainCredit(p);
            if (pack.Position == this.Position)
            {
                pack.Credit /= 2;
            }
            double distance = Session.Current.Scenario.GetDistance(p, this.WillArchitecture.ArchitectureArea);
            TerrainKind terrainKindByPosition = Session.Current.Scenario.GetTerrainKindByPosition(p);
            if (this.BelongedLegion.Troops.Count > 1)
            {
                if (this != this.BelongedLegion.CoreTroop)
                {
                    if ((((this.Army.Kind.Type == MilitaryType.Navy) && (terrainKindByPosition == TerrainKind.Water)) || ((this.Army.Kind.Type != MilitaryType.Navy) && (terrainKindByPosition != TerrainKind.Water))) && ((((supplyRoutePointsByPositionAndFaction.Count > 0) && (this.Position == p)) && (this.BelongedLegion.GetWillClosestTroop() == this)) && GameObject.GetChance((20 + this.Leader.Calmness) - this.Leader.Braveness)))
                    {
                        pack.Credit += 10000;
                        return pack;
                    }
                    if ((distance <= this.DistanceToWillArchitecture) && this.BelongedLegion.CoreTroop != null && this.BelongedLegion.CoreTroop.ViewArea.HasPoint(p))
                    {
                        pack.Credit += 1 + ((int)((this.DistanceToWillArchitecture - distance) * 100.0));
                    }
                }
                else if (((this.Position == p) && (((this.Army.Kind.Type == MilitaryType.Navy) && (terrainKindByPosition == TerrainKind.Water)) || ((this.Army.Kind.Type != MilitaryType.Navy) && (terrainKindByPosition != TerrainKind.Water)))) && (((supplyRoutePointsByPositionAndFaction.Count > 0) && (this.BelongedLegion.GetWillClosestTroop() == this)) && GameObject.GetChance((50 + this.Leader.Calmness) - this.Leader.Braveness)))
                {
                    pack.Credit += 10000;
                    return pack;
                }
            }
            if (this.BelongedLegion.PreferredRouteway != null)
            {
                if (distance >= this.DistanceToWillArchitecture)
                {
                    return pack;
                }
                if (GameObject.Random(this.RationDaysLeft) > 0)
                {
                    return pack;
                }
                if ((GameObject.Random(this.RationDaysLeft) == 0) && (((this.Army.Kind.Type == MilitaryType.Navy) && (terrainKindByPosition == TerrainKind.Water)) || ((this.Army.Kind.Type != MilitaryType.Navy) && (terrainKindByPosition != TerrainKind.Water))))
                {
                    foreach (RoutePoint point in supplyRoutePointsByPositionAndFaction)
                    {
                        if ((point.BelongedRouteway == this.BelongedLegion.PreferredRouteway) && (point.BelongedRouteway.DestinationArchitecture == this.WillArchitecture))
                        {
                            double num2 = Session.Current.Scenario.GetDistance(point.Position, this.WillArchitecture.ArchitectureArea);
                            if (num2 >= this.DistanceToWillArchitecture)
                            {
                                continue;
                            }
                            if (this.WillArchitecture.BelongedFaction != this.BelongedFaction)
                            {
                                pack.Credit += point.Index + ((int)((this.DistanceToWillArchitecture - num2) * 100.0));
                            }
                            else
                            {
                                pack.Credit += -point.Index + ((int)((this.DistanceToWillArchitecture - num2) * 100.0));
                            }
                            return pack;
                        }
                    }
                }
            }
            return pack;
        }



        public GameArea GetOffenceArea(Point position)
        {
            GameArea area = GameArea.GetViewArea(position, this.OffenceRadius, this.ObliqueOffence, null);
            if (!this.ContactOffence)
            {
                foreach (Point point in this.GetContactArea(position).Area)
                {
                    area.Area.Remove(point);
                }
                return area;
            }
            area.Area.Remove(this.Position);
            return area;
        }

        private bool GetPath(MilitaryKind kind)
        {
            bool flag = this.BuildThreeTierPath(kind);
            if (!this.HasPath)
            {
                return flag;
            }
            return this.CheckReLaunchPathFinder(kind);
        }

        private int GetPositionIndexInCurrentPath(Point p)
        {
            if (this.CurrentPath != null)
            {
                for (int i = 0; i < this.CurrentPath.Count; i++)
                {
                    if (this.CurrentPath[i] == p)
                    {
                        return i;
                    }
                }
            }
            return -1;
        }

        public int GetPossibleMoveByPosition(Point position, MilitaryKind kind)
        {
            if (((this.BelongedFaction == null) && this.ViewArea.HasPoint(position)) || ((this.BelongedFaction != null) && this.BelongedFaction.IsPositionKnown(position)))
            {
                Troop troopByPosition = Session.Current.Scenario.GetTroopByPosition(position);
                if ((troopByPosition != null) && !troopByPosition.IsFriendly(this.BelongedFaction))
                {
                    return 0xdac;
                }
            }
            int mapCost = this.GetMapCost(position, kind);
            if (this.Movability >= (mapCost * 5))
            {
                return mapCost;
            }
            return 0xdac;
        }

        private int GetPureAttackCredit(Troop troop)
        {
            int num = 0;
            if (troop.Defence == 0)
            {
                return 0x7fffffff;
            }
            int num2 = this.CriticalStrikeChance - troop.AntiCriticalStrikeChance;
            int defence = troop.Defence;
            if ((this.BaseDefenceConsidered > 0) && (this.DefenceConsidered > 0))
            {
                int num4 = (this.BaseDefenceConsidered < this.DefenceConsidered) ? this.BaseDefenceConsidered : this.DefenceConsidered;
                if (defence > num4)
                {
                    defence = num4;
                }
            }
            else if (this.BaseDefenceConsidered > 0)
            {
                if (defence > this.BaseDefenceConsidered)
                {
                    defence = this.BaseDefenceConsidered;
                }
            }
            else if ((this.DefenceConsidered > 0) && (defence > this.DefenceConsidered))
            {
                defence = this.DefenceConsidered;
            }
            if (num2 > 0)
            {
                num = (this.Offence * ((100 + num2) + ((int)((this.ChaosAfterCriticalStrikeChance * num2) / 100f)))) / defence;
            }
            else
            {
                num = (this.Offence * 100) / defence;
            }
            if (((this.ChanceOfOnFire > 0) || (this.BaseChanceOfOnFire > 0)) && (num > 0))
            {
                int num5 = (this.ChanceOfOnFire > this.BaseChanceOfOnFire) ? this.ChanceOfOnFire : this.BaseChanceOfOnFire;
                num = (num * (100 + num5)) / 100;
            }
            switch (troop.Army.Kind.Type)
            {
                case MilitaryType.Infantry:
                    num = (int)(num * this.OffenceRateOnSubdueBubing);
                    break;

                case MilitaryType.Crossbow:
                    num = (int)(num * this.OffenceRateOnSubdueNubing);
                    break;

                case MilitaryType.Cavalry:
                    num = (int)((num * this.OffenceRateOnSubdueQibing) * ((this.RateOfQibingDamage > this.BaseRateOfQibingDamage) ? this.RateOfQibingDamage : this.BaseRateOfQibingDamage));
                    break;

                case MilitaryType.Navy:
                    num = (int)(num * this.OffenceRateOnSubdueShuijun);
                    break;

                case MilitaryType.SiegeEquipment:
                    num = (int)(num * this.OffenceRateOnSubdueQixie);
                    if (EngineerBlueprint.IsHeavyAntiSiegeKind(this.Army.KindID))
                    {
                        num = (int)(num * EngineerBlueprint.HeavyTrebuchetVsSiegeBonus);
                    }
                    break;
            }
            if (troop.IsConstructing)
            {
                num = (int)(num * 1.5f) + 250;
            }
            // 战术集火加权：优先秒杀残血、趁乱打混乱敌军、优先点杀敌方攻城器械/远程高威胁单位
            if (troop.Status == TroopStatus.Chaos)
            {
                num = (int)(num * 1.30f) + 60;
            }
            if (troop.Army.Scales <= 8 || troop.Quantity <= troop.Army.Kind.MaxScale / 4)
            {
                num = (int)(num * 1.30f) + 80;
            }
            if (troop.Army.Kind.Type == MilitaryType.SiegeEquipment)
            {
                num = (int)(num * 1.30f) + 70;
            }
            else if (troop.Army.Kind.Type == MilitaryType.Crossbow)
            {
                num = (int)(num * 1.15f);
            }
            if (troop.Offence >= this.Offence * 1.15)
            {
                num = (int)(num * 1.15f);
            }
            if (troop.Army.Scales < 4)
            {
                num += (4 - troop.Army.Scales) * 60;
            }
            if (troop.Quantity < 0x7d0)
            {
                num += (0x7d0 - troop.Quantity) / 8;
            }
            if (!troop.HasCombatTitle)
            {
                if (this.MoraleDecrementOnPrestige > 0)
                {
                    num += 200;
                }
                if ((this.CombativityDecrementOnPower > 0) && (troop.Combativity >= (this.CombativityDecrementOnPower / 2)))
                {
                    num += 100;
                }
            }
            if ((this.AttackDecrementOfCombativity > 0) && (troop.Combativity >= (this.AttackDecrementOfCombativity / 2)))
            {
                num += this.AttackDecrementOfCombativity * 3;
            }
            if (this.SimulatingCombatMethod != null)
            {
                if ((this.Army.Scales > 4) && (troop.Army.Scales <= 4))
                {
                    num /= 2;
                }
                if (GameObject.Random(this.Offence + this.Defence) > (troop.Offence + troop.defence))
                {
                    num /= 2;
                }
            }
            return num;
        }

        private Point? GetRoutewayNormalOrientation(Routeway routeway, Architecture des)
        {
            GameArea area = new GameArea();
            foreach (Point point in des.ContactArea.Area)
            {
                TerrainDetail terrainDetailByPosition = Session.Current.Scenario.GetTerrainDetailByPosition(point);
                if (((terrainDetailByPosition != null) && (terrainDetailByPosition.ID != 6)) && (terrainDetailByPosition.RoutewayBuildWorkCost <= this.BelongedFaction.RoutewayWorkForce))
                {
                    if (routeway.GetPoint(point) != null)
                    {
                        continue;
                    }
                    area.AddPoint(point);
                }
            }
            if (area.Count > 0)
            {
                return new Point?(Session.Current.Scenario.GetClosestPoint(area, this.Position));
            }
            return null;
        }

        private Point? GetRoutewayWaterOrientation(Routeway routeway, Architecture des)
        {
            GameArea area = new GameArea();
            foreach (Point point in des.ContactArea.Area)
            {
                TerrainDetail terrainDetailByPosition = Session.Current.Scenario.GetTerrainDetailByPosition(point);
                if ((terrainDetailByPosition != null) && (terrainDetailByPosition.ID == 6))
                {
                    if (routeway.GetPoint(point) != null)
                    {
                        continue;
                    }
                    area.AddPoint(point);
                }
            }
            if (area.Count > 0)
            {
                return new Point?(Session.Current.Scenario.GetClosestPoint(area, this.Position));
            }
            return null;
        }

        public static Point GetSecondTierCoordinate(Point position)
        {
            return new Point(position.X / GameObjectConsts.SecondTierSquareSize, position.Y / GameObjectConsts.SecondTierSquareSize);
        }

        protected Point GetSecondTierDestination()
        {
            if ((this.SecondIndex + GameObjectConsts.LaunchTierFinderDistance) < this.SecondTierPath.Count)
            {
                this.SecondIndex += GameObjectConsts.LaunchTierFinderDistance;
                return this.SecondTierPath[this.SecondIndex];
            }
            this.SecondIndex = this.SecondTierPath.Count - 1;
            return this.SecondTierPath[this.SecondIndex];
        }

        public Point GetSecondTierDestinationFromThirdTier(MilitaryKind kind)
        {
            if (!LaunchThirdPathFinder(this.Position, this.Destination, kind))
            {
                return this.Destination;
            }
            return this.GetCentrePointInThirdTierPosition(this.GetThirdTierDestination());
        }

        private bool HasInfluenceKind(IEnumerable<Influence> influences, int kindId)
        {
            foreach (var influence in influences)
            {
                if (influence.KindId == kindId) return true;
            }

            return false;
        }

        private CreditPack GetSelfStratagemCredit(Stratagem stratagem)
        {
            var influenceKindId = 398;
            int creditWithPosition = 0;
            Point? position = null;
            if (stratagem.IsValid(this))
            {
                if (!HasInfluenceKind(stratagem.Influences, influenceKindId) || Session.Current.Scenario.Troops.Count < GameObject.Random(30) + 20)
                {
                    creditWithPosition = stratagem.GetCreditWithPosition(this, out position);
                }
            }
            if (((creditWithPosition > 0) && Session.Current.Scenario.PositionIsOnFire(this.Position)) && (((this.BelongedFaction == null) && this.ViewArea.HasPoint(this.Position)) || ((this.BelongedFaction != null) && this.BelongedFaction.IsPositionKnown(this.Position))))
            {
                creditWithPosition -= 300;
            }
            CreditPack pack = new CreditPack();
            if (creditWithPosition > 0)
            {
                creditWithPosition += this.GetFoodCredit(this.Position);
                creditWithPosition += this.GetLegionCredit(this.Position);
                creditWithPosition += this.GetHostileRoutewayCredit(this.position);
                creditWithPosition += this.GetTerrainCredit(this.position);
                int positionHostileOffencingDiscredit = 0;
                Architecture architectureByPositionNoCheck = Session.Current.Scenario.GetArchitectureByPositionNoCheck(this.Position);
                if ((architectureByPositionNoCheck == null) || (architectureByPositionNoCheck.Endurance == 0))
                {
                    positionHostileOffencingDiscredit = Session.Current.Scenario.GetPositionHostileOffencingDiscredit(this, this.Position);
                }
                pack.Credit = creditWithPosition - positionHostileOffencingDiscredit;
                if (position.HasValue)
                {
                    pack.SelfCastPosition = position.Value;
                }
                pack.CurrentStratagem = stratagem;
            }
            else
            {
                pack.Credit = 0;
            }
            pack.Position = this.Position;
            return pack;
        }

        public GameArea GetSetFireArea()
        {
            GameArea area = new GameArea();
            foreach (Point point in this.StratagemArea.Area)
            {
                if (Session.Current.Scenario.IsPositionEmpty(point) && Session.Current.Scenario.IsFireVaild(point, false, MilitaryType.Infantry))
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

        public Rectangle GetStatusTroopTileAnimationRectangle(int width)
        {
            bool flag;
            Rectangle rectangle = this.StatusTileAnimation.GetCurrentDisplayRectangle(ref this.statusTileAnimationIndex, ref this.statusTileStayIndex, width, 0, out flag, false);
            if (flag)
            {
                this.statusTileAnimationIndex = 0;
            }
            return rectangle;
        }

        public GameArea GetStratagemArea(Point position)
        {
            return GameArea.GetViewArea(position, this.StratagemRadius, this.ObliqueStratagem, null);
        }

        private CreditPack GetStratagemCreditByPosition(Stratagem stratagem, Troop troop)
        {
            int credit = stratagem.GetCredit(this, troop);
            if (credit <= 0)
                return new CreditPack();
            if (!stratagem.Friendly && this.WillArchitecture != null && this.WillArchitecture.BelongedFaction != this.BelongedFaction && this.WillArchitecture.BelongedFaction != troop.BelongedFaction)
            {
                credit /= 2;
            }
            if (!stratagem.Friendly && troop != this)
            {
                if (this.Army.Scales > 4 && troop.Army.Scales <= 4)
                {
                    credit /= 2;
                }
                // 避免把宝贵计略浪费在已经混乱的残血杂兵上；优先控敌方高防肉盾与高攻主力
                if (troop.Status == TroopStatus.Chaos && troop.Army.Scales <= 8)
                {
                    credit /= 3;
                }
                else if (troop.Defence >= 1500 || troop.Offence >= 250 || troop.Army.Scales >= 25)
                {
                    credit = (int)(credit * 1.35f);
                }
            }
            CreditPack pack = new CreditPack();
            pack.Position = troop.position;
            pack.Distance = Session.Current.Scenario.GetDistance(this.position, troop.Position);
            pack.Credit = credit;
            pack.CurrentStratagem = stratagem;
            pack.TargetTroop = troop;
            return pack;
        }

        public string GetStratagemDisplayName(int id)
        {
            if (Session.Current.Scenario.GameCommonData.AllStratagems.TryGetValue(id, out var stratagem))
            {
                int num = stratagem.Combativity - DecrementOfStratagemCombativityConsuming;
                return $"{stratagem.Name}({num})";
            }

            return "----";
        }

        public int GetStratagemSuccessChanceCredit(Troop troop, bool inevitableSuccess, bool invincible, bool lowerIntelligenceInvincible)
        {
            int num = 0;
            int num2 = 0;
            if (!this.CurrentStratagem.Friendly)
            {
                if (invincible)
                {
                    num2 = 0;
                }
                else if (lowerIntelligenceInvincible && (this.TroopIntelligence < troop.TroopIntelligence))
                {
                    num2 = 0;
                }
                else if (inevitableSuccess && (this.TroopIntelligence > troop.TroopIntelligence))
                {
                    num2 = 100;
                }
                else
                {
                    num = ((((this.TroopIntelligence + this.StratagemChanceIncrement) + this.Leader.Calmness) - troop.TroopIntelligence) - troop.AntiStratagemChanceIncrement) - troop.Leader.Calmness;
                    num2 = this.CurrentStratagem.Chance + num;
                }
            }
            else
            {
                num2 = this.TroopIntelligence + this.StratagemChanceIncrement;
            }
            if (num2 < 0)
            {
                num2 = 0;
            }
            else if (num2 > 100)
            {
                num2 = 100;
            }
            if (num2 >= 12)
            {
                num2 = GameObject.Square(num2) / 60;
            }
            else
            {
                num2 = 0;
            }
            if (!((num2 <= 0) || this.CurrentStratagem.Friendly))
            {
                num2 += (this.ChaosAfterStratagemSuccessChance * num2) / 100;
            }
            return num2;
        }

        public string GetStuntDisplayName(int id)
        {
            if (Stunts.TryGetValue(id, out var stunt))
            {
                return $"{stunt.Name}({stunt.Combativity})";
            }

            return "----";
        }

        public Rectangle GetStuntTroopTileAnimationRectangle(int width)
        {
            bool flag;
            Rectangle rectangle = this.StuntTileAnimation.GetCurrentDisplayRectangle(ref this.stuntTileAnimationIndex, ref this.stuntTileStayIndex, width, 0, out flag, false);
            if (flag)
            {
                this.stuntTileAnimationIndex = 0;
            }
            return rectangle;
        }

        public List<Troop> GetSurroundAttackingTroop(Troop troop)
        {
            var result = new List<Troop>();

            foreach (var point in GameArea.GetArea(troop.Position, 1, true).Area)
            {
                if (point == troop.Position) continue;

                var otherTroop = Session.Current.Scenario.GetTroopByPosition(point);
                if (otherTroop != null && (otherTroop == this || (IsFriendlyWithoutTruce(otherTroop.BelongedFaction) && otherTroop.SurroundAvail() && otherTroop.CanAttack(troop))))
                {
                    result.Add(otherTroop);
                }
            }
            return result;
        }

        public int GetSurroundingCredit(Troop troop)
        {
            return GetSurroundAttackingTroop(troop).Count - 3 + 1;
        }

        /// <summary>
        /// 按候选站位 candidatePosition 评估围攻夹击收益（修复原先仅按当前站位评估、AI 不会主动走位凑 3 面夹击的问题）
        /// </summary>
        public int GetSurroundingCreditAt(Troop target, Point candidatePosition)
        {
            if (target == null || target.Destroyed || candidatePosition == target.Position) return 0;
            int dx = Math.Abs(candidatePosition.X - target.Position.X);
            int dy = Math.Abs(candidatePosition.Y - target.Position.Y);
            if (dx > 1 || dy > 1) return 0;

            int surroundCount = 1; // 计入自身站到 candidatePosition 后
            foreach (var point in GameArea.GetArea(target.Position, 1, true).Area)
            {
                if (point == target.Position || point == candidatePosition) continue;
                var otherTroop = Session.Current.Scenario.GetTroopByPosition(point);
                if (otherTroop != null && otherTroop != this
                    && IsFriendlyWithoutTruce(otherTroop.BelongedFaction)
                    && otherTroop.SurroundAvail()
                    && otherTroop.CanAttack(target))
                {
                    surroundCount++;
                }
            }

            if (surroundCount >= 3)
            {
                return (surroundCount - 2) * 2; // 凑成 3+ 面真实围攻，强烈加权
            }
            return surroundCount == 2 ? 1 : 0; // 成为第 2 面夹击位，给轻度铺垫加权
        }

        public GameArea GetTargetArea(bool friendly, bool architectureTarget)
        {
            var area = new GameArea();

            foreach (var troop in Session.Current.Scenario.Troops.Values)
            {
                if ((BelongedFaction == null && ViewArea.HasPoint(troop.Position)) || ((BelongedFaction != null && BelongedFaction.IsPositionKnown(troop.Position)) && IsFriendly(troop.BelongedFaction) == friendly))
                {
                    if (troop.Status != TroopStatus.Ambushing)
                    {
                        area.AddPoint(troop.Position);
                    }
                }
            }
            if (architectureTarget)
            {
                foreach (var architecture in Session.Current.Scenario.Architectures.Values)
                {
                    if (IsFriendly(architecture.BelongedFaction) == friendly)
                    {
                        foreach (var point in architecture.ArchitectureArea.Area)
                        {
                            area.AddPoint(point);
                        }
                    }
                }
            }
            return area;
        }

        public GameArea GetruchengArea(bool friendly)
        {
            GameArea area = new GameArea();

            foreach (var architecture in Session.Current.Scenario.Architectures.Values)
            {
                if (IsFriendly(architecture.BelongedFaction) == friendly)
                {
                    foreach (var point in architecture.ArchitectureArea.Area)
                    {
                        area.AddPoint(point);
                    }
                }
            }

            return area;
        }

        public int GetTerrainAdaptability(TerrainKind terrain)
        {
            const int DefaultAdaptability = 3500;

            return terrain switch
            {
                TerrainKind.None => DefaultAdaptability,
                TerrainKind.Plain => PlainAdaptability,
                TerrainKind.Grassland => GrasslandAdaptability,
                TerrainKind.Forrest => ForrestAdaptability,
                TerrainKind.Marsh => MarshAdaptability,
                TerrainKind.Mountain => MountainAdaptability,
                TerrainKind.Water => WaterAdaptability,
                TerrainKind.Ridge => RidgeAdaptability,
                TerrainKind.Wasteland => WastelandAdaptability,
                TerrainKind.Desert => DesertAdaptability,
                TerrainKind.Cliff => CliffAdaptability,
                _ => DefaultAdaptability,
            };
        }

        private int GetTerrainCredit(Point position)
        {
            int waterDecredit = 0;
            if (this.Army.RealMilitaryKind.Type != MilitaryType.Navy && Session.Current.Scenario.GetTerrainKindByPosition(position) == TerrainKind.Water)
            {
                waterDecredit = -300;
            }
            if (this.BelongedFaction != null)
            {
                int positionIndexInCurrentPath = this.GetPositionIndexInCurrentPath(position);
                if (positionIndexInCurrentPath > 0)
                {
                    float terranRateByPosition = this.GetTerranRateByPosition(position);
                    if (!(!this.ViewingWillArchitecture || GameObject.GetChance(10)))
                    {
                        return (int)((terranRateByPosition - this.CurrentRate + 1) * 10f + waterDecredit);
                    }
                    return ((positionIndexInCurrentPath * 0x1d) + ((int)((terranRateByPosition - this.CurrentRate + 1) * 10f)) + waterDecredit);
                }
            }
            return waterDecredit;
        }

        private float GetTerranRateByPosition(Point position)
        {
            return Session.Current.Scenario.GetTerrainKindByPosition(position) switch
            {
                TerrainKind.Plain => PlainRate,
                TerrainKind.Grassland => GrasslandRate,
                TerrainKind.Forrest => ForrestRate,
                TerrainKind.Marsh => MarshRate,
                TerrainKind.Mountain => MountainRate,
                TerrainKind.Water => WaterRate,
                TerrainKind.Ridge => RidgeRate,
                TerrainKind.Wasteland => WastelandRate,
                TerrainKind.Desert => DesertRate,
                TerrainKind.Cliff => CliffRate,
                _ => 1f,
            };
        }

        public static Point GetThirdTierCoordinate(Point position)
        {
            return new Point(position.X / GameObjectConsts.ThirdTierSquareSize, position.Y / GameObjectConsts.ThirdTierSquareSize);
        }

        protected Point GetThirdTierDestination()
        {
            if ((this.ThirdIndex + GameObjectConsts.LaunchTierFinderDistance) < this.ThirdTierPath.Count)
            {
                this.ThirdIndex += GameObjectConsts.LaunchTierFinderDistance;
                return this.ThirdTierPath[this.ThirdIndex];
            }
            this.ThirdIndex = this.ThirdTierPath.Count - 1;
            return this.ThirdTierPath[this.ThirdIndex];
        }

        public List<Treasure> GetTreasureList()
        {
            var result = new List<Treasure>();

            foreach (Person person in Persons)
            {
                result.AddRange(person.Treasures);
            }
            
            return result;
        }

        private List<Troop> GetTroopsBetween(Troop troop)
        {
            return GetTroopsBetween(Position, troop.Position);
        }

        private List<Troop> GetTroopsBetween(Point from, Point to)
        {
            var result = new List<Troop>();
            int num = to.X - from.X;
            int num2 = to.Y - from.Y;

            if ((Math.Abs(num) > 1) || (Math.Abs(num2) > 1))
            {
                int num3;
                Troop troopByPosition;
                if (num == 0)
                {
                    if (num2 > 0)
                    {
                        for (num3 = 1; num3 < num2; num3++)
                        {
                            troopByPosition = Session.Current.Scenario.GetTroopByPosition(new Point(from.X, from.Y + num3));
                            if (troopByPosition != null)
                            {
                                result.Add(troopByPosition);
                            }
                        }
                        return result;
                    }
                    num3 = -1;
                    while (num3 > num2)
                    {
                        troopByPosition = Session.Current.Scenario.GetTroopByPosition(new Point(from.X, from.Y + num3));
                        if (troopByPosition != null)
                        {
                            result.Add(troopByPosition);
                        }
                        num3--;
                    }
                    return result;
                }
                if (num > 0)
                {
                    for (num3 = 1; num3 < num; num3++)
                    {
                        troopByPosition = Session.Current.Scenario.GetTroopByPosition(new Point(from.X + num3, from.Y + ((int)Math.Round((double)((num3 * num2) / ((double)num))))));
                        if (troopByPosition != null)
                        {
                            result.Add(troopByPosition);
                        }
                    }
                    return result;
                }
                for (num3 = -1; num3 > num; num3--)
                {
                    troopByPosition = Session.Current.Scenario.GetTroopByPosition(new Point(from.X + num3, from.Y + ((int)Math.Round((double)((num3 * num2) / ((double)num))))));
                    if (troopByPosition != null)
                    {
                        result.Add(troopByPosition);
                    }
                }
            }
            return result;
        }

        private PlatformTexture GetTroopTexture()
        {
            // 运兵船种类Id
            var transportKindId = 28;
            var scenario = Session.Current.Scenario;
            var militaryKinds = scenario.GameCommonData.AllMilitaryKinds;

            if (IsTransport && scenario.GetTerrainKindByPosition(Position) == TerrainKind.Water && militaryKinds.TryGetValue(transportKindId, out var militaryKind))
            {
                switch (this.Action)
                {
                    case TroopAction.Stop:
                        return militaryKind.Textures.MoveTexture;

                    case TroopAction.Move:
                        return militaryKind.Textures.MoveTexture;

                    case TroopAction.Attack:
                        return militaryKind.Textures.AttackTexture;

                    case TroopAction.BeAttacked:
                        return militaryKind.Textures.BeAttackedTexture;

                    case TroopAction.Cast:
                        return militaryKind.Textures.CastTexture;

                    case TroopAction.BeCasted:
                        return militaryKind.Textures.BeCastedTexture;
                }
            }
            else
            {
                switch (this.Action)
                {
                    case TroopAction.Stop:
                        return this.Army.Kind.Textures.MoveTexture;

                    case TroopAction.Move:
                        return this.Army.Kind.Textures.MoveTexture;

                    case TroopAction.Attack:
                        return this.Army.Kind.Textures.AttackTexture;

                    case TroopAction.BeAttacked:
                        return this.Army.Kind.Textures.BeAttackedTexture;

                    case TroopAction.Cast:
                        return this.Army.Kind.Textures.CastTexture;

                    case TroopAction.BeCasted:
                        return this.Army.Kind.Textures.BeCastedTexture;
                }

            }
            throw new Exception("Invalid Action.");
        }

        private void GoBack()
        {
            if ((this.BelongedFaction != null) && (this.StartingArchitecture != null))
            {
                Architecture currentArchitecture = this.CurrentArchitecture;
                if (((currentArchitecture != null) && (currentArchitecture.BelongedFaction == this.BelongedFaction)) && ((currentArchitecture.Endurance >= (currentArchitecture.EnduranceCeiling * 0.2f)) || (!this.HasHostileTroopInView() && !currentArchitecture.HasHostileTroopsInView())))
                {
                    if (this.CanEnter())
                    {
                        this.Enter();
                    }
                }
                else
                {
                    Architecture movableBaseViewSelfArchitecture = this.GetMovableBaseViewSelfArchitecture();
                    if (movableBaseViewSelfArchitecture != null)
                    {
                        this.WillArchitecture = movableBaseViewSelfArchitecture;
                    }
                    else if (this.StartingArchitecture.BelongedFaction == this.BelongedFaction)
                    {
                        this.WillArchitecture = this.StartingArchitecture;
                    }
                    else if (this.BelongedLegion != null)
                    {
                        Architecture legionTroopFactionStartArchitecture = this.BelongedLegion.GetLegionTroopFactionStartArchitecture();
                        if (legionTroopFactionStartArchitecture != null)
                        {
                            this.WillArchitecture = legionTroopFactionStartArchitecture;
                        }
                        else
                        {
                            this.WillArchitecture = this.BelongedFaction.Capital;
                        }
                    }
                    else
                    {
                        this.WillArchitecture = this.BelongedFaction.Capital;
                    }
                    this.TargetArchitecture = this.WillArchitecture;
                    this.TargetTroop = null;
                    this.WillTroop = null;
                    /*
                    CreditPack selfStratagemCredit;
                    int credit = 0;
                    CreditPack pack = null;
                    GameArea dayArea = this.GetDayArea(1);
                    if ((((this.Morale < 0x4b) && !this.ViewingWillArchitecture) && !this.HasHostileTroopInView()) && !this.HasHostileArchitectureInView())
                    {
                        foreach (Point point in dayArea.Area)
                        {
                            selfStratagemCredit = new CreditPack();
                            selfStratagemCredit.Position = point;
                            selfStratagemCredit.Credit = this.GetFoodCredit(point);
                            selfStratagemCredit.Credit += this.GetTerrainCredit(point);
                            if (selfStratagemCredit.Credit > credit)
                            {
                                credit = selfStratagemCredit.Credit;
                                pack = selfStratagemCredit;
                            }
                        }
                    }*/
                }
            }
        }

        private void GoIntoArchitecture()
        {
            if ((this.BelongedFaction != null) && (this.WillArchitecture != null))
            {
                if (this.CanOccupy())
                {
                    this.Occupy();
                }
                if (this.TempDestination.HasValue)
                {
                    this.RealDestination = this.TempDestination.Value;
                    this.TempDestination = null;
                }
                else if (this.CanEnter())
                {
                    if (WillArchitecture.BelongedFaction == BelongedFaction && EnterList.Contains(WillArchitecture))
                    {
                        if (!WillArchitecture.HasHostileTroopsInView())
                        {
                            Enter();
                        }
                        else if (this.WillArchitecture.Endurance > 30)
                        {
                            if (this.Army.Scales == 0)
                            {
                                this.Enter();
                            }
                            else if (this.Army.InjuryQuantity > this.Army.Kind.MinScale)
                            {
                                this.Enter();
                            }
                            else if ((this.CurrentStunt == null) && GameObject.GetChance(10))
                            {
                                this.Enter();
                            }
                        }
                    }
                    else
                    {
                        this.RealDestination = Session.Current.Scenario.GetClosestPoint(this.WillArchitecture.ArchitectureArea, this.Position);
                    }
                }
                else if (this.WillArchitecture.BelongedFaction == this.BelongedFaction)
                {
                    this.RealDestination = Session.Current.Scenario.GetClosestPoint(this.WillArchitecture.ArchitectureArea, this.Position);
                }
                else if (!this.IsBaseViewingArchitecture(this.WillArchitecture))
                {
                    Routeway preferredRouteway = this.BelongedLegion.PreferredRouteway;
                    if ((preferredRouteway == null) && (this.StartingArchitecture != null))
                    {
                        preferredRouteway = this.StartingArchitecture.GetExistingRouteway(this.WillArchitecture);
                    }
                    if (((preferredRouteway != null) && (preferredRouteway.LastPoint != null)) && this.WillArchitecture.IsViewing(preferredRouteway.LastPoint.Position))
                    {
                        this.RealDestination = preferredRouteway.LastPoint.Position;
                    }
                    else
                    {
                        this.RealDestination = Session.Current.Scenario.GetClosestPoint(this.WillArchitecture.ArchitectureArea, this.Position);
                    }
                }
                else
                {
                    this.RealDestination = Session.Current.Scenario.GetClosestPoint(this.WillArchitecture.ArchitectureArea, this.Position);
                }
            }
        }

        private void HandleArchitectureDamage(ArchitectureDamage damage)
        {
            int num;
            if (damage.Damage >= 0)
            {
                num = damage.DestinationArchitecture.DecreaseEndurance(damage.Damage);
                damage.DestinationArchitecture.DecrementNumberList.AddNumber(num, CombatNumberKind.人数, damage.Position);

                damage.SourceTroop.Leader.ArchitectureDamageDealt += num;
                damage.SourceTroop.Army.ArchitectureDamageDealt += num;

                if (damage.DestinationArchitecture.Endurance == 0)
                {
                    eventManager.Publish(new BreakWallEvent(damage.SourceTroop, damage.DestinationArchitecture));

                    TileAnimation animation = null;
                    foreach (Point point in damage.DestinationArchitecture.ArchitectureArea.Area)
                    {
                        animation = Session.Current.Scenario.GeneratorOfTileAnimation.AddTileAnimation(TileAnimationKind.被击破, point, false);
                    }
                    if (animation != null)
                    {
                        TryToPlaySound(Position, getSoundPath(animation.LinkedAnimation));
                    }
                    if (damage.DestinationArchitecture.RecentlyBreaked <= 0)
                    {
                        if (damage.SourceTroop.Combativity < damage.SourceTroop.Army.CombativityCeiling)
                        {
                            damage.SourceTroop.IncreaseCombativity(10);
                            if (damage.SourceTroop.PreAction == TroopPreAction.None)
                            {
                                damage.SourceTroop.PreAction = TroopPreAction.Inspire;
                            }
                        }
                        if (damage.SourceTroop.Morale < damage.SourceTroop.Army.MoraleCeiling)
                        {
                            damage.SourceTroop.IncreaseMorale(damage.SourceTroop.Leader.Command / 20);
                            if (damage.SourceTroop.PreAction == TroopPreAction.None)
                            {
                                damage.SourceTroop.PreAction = TroopPreAction.Inspire;
                            }
                        }
                        foreach (Point p in damage.DestinationArchitecture.ViewArea.Area)
                        {
                            Troop t = Session.Current.Scenario.GetTroopByPositionNoCheck(p);
                            if (t.BelongedFaction == damage.DestinationArchitecture.BelongedFaction)
                            {
                                t.DecreaseMorale(10 - t.Leader.Command / 20);
                            }
                            else if (t.BelongedFaction == damage.SourceTroop.BelongedFaction)
                            {
                                t.IncreaseMorale(t.Leader.Command / 20);
                            }
                        }
                    }
                }
            }
            if (damage.DominationDown > 0)
            {
                num = damage.DestinationArchitecture.DecreaseDomination(damage.DominationDown);
                damage.DestinationArchitecture.DecrementNumberList.AddNumber(num, CombatNumberKind.士气, damage.Position);
            }
            if (damage.CounterDamage > 0)
            {
                int num2 = 2;
                damage.SourceTroop.IncreaseBeAttackedExperience(num2 * 2);
                damage.SourceTroop.DecreaseQuantity(damage.CounterDamage);
                damage.SourceTroop.IncreaseInjuryQuantity(damage.CounterInjury);

                damage.SourceTroop.Leader.TroopBeDamageDealt += damage.Damage;

                CheckTroopRout(damage.SourceTroop);
            }
        }

        private void HandleTroopDamage(TroopDamage damage)
        {
            GameObjects.Animations.TileAnimation animation;
            if (damage.Surround)
            {
                damage.DestinationTroop.Effect = TroopEffect.None;
                foreach (var troop in damage.SurroudingList)
                {
                    troop.Surrounding = false;
                }
            }
            int num = (((((2 + (damage.AntiArrowAttack ? 1 : 0)) + (damage.Critical ? 1 : 0)) + (damage.Chaos ? 1 : 0)) + (damage.OnFire ? 1 : 0)) + (damage.Waylay ? 1 : 0)) + (damage.SourceTroop.CombatMethodApplied ? 1 : 0);
            damage.SourceTroop.IncreaseAttackExperience(num * 2);
            damage.DestinationTroop.IncreaseBeAttackedExperience(num * 2);

            damage.SourceTroop.Leader.TroopDamageDealt += damage.Damage;
            damage.DestinationTroop.Leader.TroopBeDamageDealt += damage.Damage;
            damage.SourceTroop.Army.TroopDamageDealt += damage.Damage;
            damage.DestinationTroop.Army.TroopBeDamageDealt += damage.Damage;

            if (damage.AntiAttack)
            {
                animation = Session.Current.Scenario.GeneratorOfTileAnimation.AddTileAnimation(TileAnimationKind.抵挡, damage.DestinationTroop.Position, false);
                if (animation != null)
                {
                    damage.DestinationTroop.TryToPlaySound(damage.DestinationTroop.Position, getSoundPath(animation.LinkedAnimation));
                }

                eventManager.Publish(new AntiAttackEvent(damage.SourceTroop, damage.DestinationTroop));
            }
            else if (damage.AntiArrowAttack)
            {
                animation = Session.Current.Scenario.GeneratorOfTileAnimation.AddTileAnimation(TileAnimationKind.抵挡, damage.DestinationTroop.Position, false);
                if (animation != null)
                {
                    damage.DestinationTroop.TryToPlaySound(damage.DestinationTroop.Position, getSoundPath(animation.LinkedAnimation));
                }
                
                eventManager.Publish(new AntiArrowAttackEvent(damage.SourceTroop, damage.DestinationTroop));
            }
            else
            {
                if (damage.ChallengeHappened)  //处理单挑结果
                {
                    /*
                    this.CurrentSourceChallengePerson = damage.ChallengeSourcePerson;
                    this.CurrentDestinationChallengePerson = damage.ChallengeDestinationPerson;
                    
                    eventManager.Publish(new PersonChallengeEvent(damage.ChallengeResult, damage.SourceTroop, CurrentSourceChallengePerson, damage.DestinationTroop, CurrentDestinationChallengePerson));
                    */
                    
                    Challenge challeng = new Challenge();
                    challeng.HandleChallengeResults(damage);
                }
                if (damage.OfficerInjury > 0 && damage.DestinationTroop.Persons.Count > 0 && !damage.DestinationTroop.ImmunityOfDieInBattle)
                {
                    int c = GameObject.Random(damage.DestinationTroop.Persons.Count);
                    Person toInjure = damage.DestinationTroop.Persons[c] as Person;
                    toInjure.InjureRate -= damage.OfficerInjury;
                    Session.MainGame.mainGameScreen.OnOfficerInjured(toInjure);
                    if (toInjure.InjureRate < 0.05 && Session.GlobalVariables.OfficerDieInBattleRate > 0)
                    {
                        if (damage.DestinationTroop == damage.DestinationTroop.StartingArchitecture.RobberTroop)
                        {
                            damage.DestinationTroop.Persons.Remove(damage.DestinationTroop.Leader);
                            damage.DestinationTroop.Leader.LocationTroop = null;
                        }
                        else
                        {
                            if (!toInjure.ImmunityOfDieInBattle)
                            {
                                toInjure.KilledInBattle(damage.SourceTroop);
                            }
                        }
                    }
                }


                if (damage.OnFire && Session.Current.Scenario.IsFireVaild(damage.DestinationTroop.Position, false, MilitaryType.Infantry))
                {
                    Session.Current.Scenario.SetPositionOnFire(damage.DestinationTroop.Position);
                }
                if ((damage.SourceTroop.StuntDayDecrementOfAttack > 0) && (damage.DestinationTroop.StuntDayLeft > 0))
                {
                    damage.DestinationTroop.StuntDayLeft -= damage.SourceTroop.StuntDayDecrementOfAttack;
                    if (damage.DestinationTroop.StuntDayLeft < 1)
                    {
                        damage.DestinationTroop.StuntDayLeft = 1;
                    }
                }
                if (!damage.SourceTroop.Destroyed && !damage.DestinationTroop.Destroyed)
                {
                    if (!damage.SourceTroop.MoraleNoChanceAfterAttacked)
                    {
                        damage.SourceTroop.ChangeMorale(damage.SourceMoraleChange);
                        CheckTroopRout(damage.SourceTroop);
                    }
                    if (!damage.SourceTroop.CombativityNoChanceAfterAttacked)
                    {
                        damage.SourceTroop.ChangeCombativity(damage.SourceCombativityChange);
                    }
                    /////////////////////////////////////////////////////////////////////
                    damage.DestinationTroop.DecreaseQuantity(damage.Damage);
                    if (damage.OnFire)
                    {
                        damage.DestinationTroop.DecreaseQuantity(damage.FireDamage);
                    }
                    damage.DestinationTroop.IncreaseInjuryQuantity(damage.Injury);
                    if (!damage.DestinationTroop.CombativityNoChanceAfterAttacked)
                    {
                        damage.DestinationTroop.ChangeCombativity(damage.DestinationCombativityChange);
                    }
                    if (!damage.DestinationTroop.MoraleNoChanceAfterAttacked)
                    {
                        damage.DestinationTroop.ChangeMorale(damage.DestinationMoraleChange);
                    }
                    damage.DestinationTroop.DecreaseInjuryQuantity(damage.InjuredDamage);
                    //////////////////////////////////////////////////////////////////////////////////
                    damage.SourceTroop.IncreaseQuantity(damage.StealTroop);
                    //damage.DestinationTroop.DecreaseQuantity(damage.StealTroop);
                    damage.SourceTroop.InjuryQuantity += damage.StealInjured;
                    //damage.DestinationTroop.DecreaseInjuryQuantity(damage.StealInjured);
                    ///////////////////////////////////////////////////////////////////////////////////
                    damage.DestinationTroop.Army.Tiredness += damage.TirednessIncrease;
                    damage.DestinationTroop.Food -= damage.StealFood;
                    damage.SourceTroop.IncreaseFood(damage.StealFood);
                    foreach (Person p in damage.DestinationTroop.Persons)
                    {
                        p.Tiredness += damage.TirednessIncrease;
                    }
                    if (!damage.SourceTroop.Destroyed)
                    {
                        CheckTroopRout(damage.SourceTroop, damage.DestinationTroop);
                    }
                    else
                    {
                        CheckTroopRout(damage.DestinationTroop);
                    }
                    if (!damage.DestinationTroop.Destroyed)
                    {
                        if ((damage.DestinationTroop.BelongedFaction != null) && (damage.DestinationTroop.BelongedFaction.RateOfCombativityRecoveryAfterAttacked > 0f))
                        {
                            damage.DestinationTroop.IncreaseCombativity(StaticMethods.GetRandomValue((int)((damage.DestinationTroop.Leader.Braveness * 100) * damage.DestinationTroop.BelongedFaction.RateOfCombativityRecoveryAfterAttacked), 100));
                        }
                        if (damage.BeCountered && !damage.SourceTroop.Destroyed)
                        {
                            damage.SourceTroop.DecreaseQuantity(damage.CounterDamage);
                            damage.SourceTroop.IncreaseInjuryQuantity(damage.CounterInjury);
                            if (!damage.SourceTroop.CombativityNoChanceAfterAttacked)
                            {
                                damage.SourceTroop.DecreaseCombativity(damage.CounterCombativityDown);
                            }
                            CheckTroopRout(damage.DestinationTroop, damage.SourceTroop);
                        }

                        //原来的单挑结果处理位置。因为必须在部队毁灭前处理人物，所以把代码上移。


                        if (!damage.SourceTroop.Destroyed)
                        {
                            if (damage.Waylay)
                            {
                                damage.DestinationTroop.OperationDone = true;
                                damage.DestinationTroop.MovabilityLeft = -1;

                                eventManager.Publish(new ReceiveWaylayEvent(damage.SourceTroop, damage.DestinationTroop));
                            }
                            if (damage.Critical && !damage.Waylay)
                            {
                                eventManager.Publish(new ReceiveCriticalStrikeEvent(damage.SourceTroop, damage.DestinationTroop));
                            }
                            if (damage.Chaos)
                            {
                                damage.DestinationTroop.SetChaos(damage.SourceTroop.GenerateAttackChaosDay(2));
                            }
                        }
                    }
                }
            }
        }



        public bool HasCaptive()
        {
            return (this.CaptiveCount > 0);
        }

        public bool HasCombatMethod(int id)
        {
            if (ProhibitAllAction || ProhibitCombatMethod) return false;

            if (CombatMethods.TryGetValue(id, out var combatMethod))
            {
                var result = combatMethod.IsCastable(this) && combatMethod.Combativity <= (Combativity + DecrementOfCombatMethodCombativityConsuming);

                return result;
            }

            return false;
        }

        public bool HasHostileArchitectureInView()
        {
            foreach (Point point in this.BaseViewArea.Area)
            {
                Architecture architectureByPosition = Session.Current.Scenario.GetArchitectureByPosition(point);
                if ((architectureByPosition != null) && (((this.BelongedFaction == null) && (architectureByPosition.BelongedFaction != null)) || ((this.BelongedFaction != null) && !this.BelongedFaction.IsFriendly(architectureByPosition.BelongedFaction))))
                {
                    return true;
                }
            }
            return false;
        }

        public bool HasHostileTroopInView()
        {
            foreach (Point point in this.ViewArea.Area)
            {
                Troop troopByPosition = Session.Current.Scenario.GetTroopByPosition(point);
                if ((troopByPosition != null) && !this.IsFriendly(troopByPosition.BelongedFaction))
                {
                    return true;
                }
            }
            return false;
        }

        public bool HasStratagem(int id)
        {
            if (Status != TroopStatus.Ambushing)
            {
                if (ProhibitAllAction || ProhibitStratagem) return false;

                if (Session.Current.Scenario.GameCommonData.AllStratagems.TryGetValue(id, out var stratagem))
                {
                    if (stratagem.RequireInfluenceToUse && !AllowedStrategems.Contains(id)) return false;

                    return stratagem.Combativity <= (Combativity + DecrementOfStratagemCombativityConsuming) && stratagem.IsCastable(this);
                }
            }

            return false;
        }

        public bool HasStunt(int id)
        {
            if ((CurrentStunt == null || StuntDayLeft <= 0)
                && Stunts.TryGetValue(id, out var stunt)
                && stunt.Combativity <= Combativity
                && stunt.IsCastable(this))
            {
                return true;
            }

            return false;
        }

        public bool HasTreasure()
        {
            foreach (Person person in this.Persons)
            {
                if (person.TreasureCount > 0)
                {
                    return true;
                }
            }
            return false;
        }

        private bool IfAttackArchitecture(Architecture architecture, bool last)
        {
            switch (this.AttackTargetKind)
            {
                case TroopAttackTargetKind.EncounterEnemy:
                    return true;

                case TroopAttackTargetKind.NoCounterattack:
                    return (architecture.BelongedFaction == null);

                case TroopAttackTargetKind.Target:
                    return (architecture == this.TargetArchitecture);

                case TroopAttackTargetKind.AttackWeak:
                    return true;

                case TroopAttackTargetKind.DefenseWeak:
                    return true;

                case TroopAttackTargetKind.AttackAndDefenseWeak:
                    return true;

                case TroopAttackTargetKind.NoCounterattackDefault:
                    return (last || (architecture.BelongedFaction == null));

                case TroopAttackTargetKind.TargetDefault:
                    return (last || (architecture == this.TargetArchitecture));

                case TroopAttackTargetKind.AttackWeakDefault:
                    return true;

                case TroopAttackTargetKind.DefenseWeakDefault:
                    return true;

                case TroopAttackTargetKind.AttackAndDefenseWeakDefault:
                    return true;
            }
            return false;
        }

        private bool IfAttackTroop(Troop troop, bool last)
        {
            switch (this.AttackTargetKind)
            {
                case TroopAttackTargetKind.EncounterEnemy:
                    return true;

                case TroopAttackTargetKind.NoCounterattack:
                    return !this.CounterAttackAvail(troop);

                case TroopAttackTargetKind.Target:
                    return (troop == this.TargetTroop);

                case TroopAttackTargetKind.AttackWeak:
                    return (troop.Offence < this.Offence);

                case TroopAttackTargetKind.DefenseWeak:
                    return (troop.Defence < this.Defence);

                case TroopAttackTargetKind.AttackAndDefenseWeak:
                    return ((troop.Offence < this.Offence) && (troop.Defence < this.Defence));

                case TroopAttackTargetKind.NoCounterattackDefault:
                    return ((last || this.BaseAttackEveryAround || this.AttackEveryAround) || !this.CounterAttackAvail(troop));

                case TroopAttackTargetKind.TargetDefault:
                    return ((last || this.BaseAttackEveryAround || this.AttackEveryAround) || (troop == this.TargetTroop));

                case TroopAttackTargetKind.AttackWeakDefault:
                    return ((last || this.BaseAttackEveryAround || this.AttackEveryAround) || (troop.Offence < this.Offence));

                case TroopAttackTargetKind.DefenseWeakDefault:
                    return ((last || this.BaseAttackEveryAround || this.AttackEveryAround) || (troop.Defence < this.Defence));

                case TroopAttackTargetKind.AttackAndDefenseWeakDefault:
                    return ((last || this.BaseAttackEveryAround || this.AttackEveryAround) || ((troop.Offence < this.Offence) && (troop.Defence < this.Defence)));
            }
            return false;
        }

        private bool IfCastTroop(Troop troop, bool last)
        {
            switch (this.CastTargetKind)
            {
                case TroopCastTargetKind.Possible:
                    return true;

                case TroopCastTargetKind.Specific:
                    return (troop == this.TargetTroop);

                case TroopCastTargetKind.IntelligenceLow:
                    return (troop.TroopIntelligence < this.TroopIntelligence);

                case TroopCastTargetKind.SpecificDefault:
                    return (last || (troop == this.TargetTroop));

                case TroopCastTargetKind.IntelligenceLowDefault:
                    return (last || (troop.TroopIntelligence < this.TroopIntelligence));
            }
            return false;
        }

        private void IncreaseArmyExperience(int increment)
        {
            this.Army.IncreaseExperience((int)(increment * this.MultipleOfArmyExperience));
        }

        private void IncreaseAttackExperience(int increment)
        {
            this.IncreaseArmyExperience(increment);
            if (this.BelongedFaction != null)
            {
                if (this.Army.IncreaseLeaderExperience((int)(increment * this.MultipleOfLeaderExperience)))
                {
                    this.Army.ApplyFollowedLeader(this);
                }
                this.IncreasePersonAttackExperience(increment, true);
                this.IncreasePersonAttackReputation(increment);
                this.BelongedFaction.IncreaseReputation(increment * 2);
                this.BelongedFaction.IncreaseTechniquePoint((int)((increment * this.MultipleOfCombatTechniquePoint) * 50));
            }
            this.RefreshOffence();
            this.RefreshDefence();
        }

        private void IncreaseBeAttackedExperience(int increment)
        {
            if (this.BelongedFaction != null)
            {
                this.IncreasePersonAttackExperience(increment, false);
            }
            this.IncreaseArmyExperience(increment);
            this.RefreshOffence();
            this.RefreshDefence();
        }

        public void IncreaseCombativity(int increment)
        {
            increment = this.Army.IncreaseCombativity(increment);
            if (increment > 0)
            {
                this.IncrementNumberList.AddNumber(increment, CombatNumberKind.战意, this.Position);
                this.ShowNumber = true;
            }
        }

        public void IncreaseExperience(int increment)
        {
            Military army = this.Army;
            army.IncreaseExperience((int)(increment * this.MultipleOfArmyExperience));
        }

        public int IncreaseFood(int increment)
        {
            if (increment <= 0)
                return 0;

            int num = FoodMax - Food;
            if (increment > num)
            {
                increment = num;
            }

            Food += increment;
            IncrementNumberList.AddNumber(increment, CombatNumberKind.粮草, Position);
            ShowNumber = true;
            return increment;
        }

        public void IncreaseInjuryQuantity(int increment)
        {
            Army.IncreaseInjuryQuantity(increment);
        }

        public void IncreaseMorale(int increment)
        {
            increment = this.Army.IncreaseMorale(increment);
            if (increment > 0)
            {
                this.RefreshOffence();
                this.RefreshDefence();
                this.IncrementNumberList.AddNumber(increment, CombatNumberKind.士气, this.Position);
                this.ShowNumber = true;
            }
        }

        private void IncreasePersonAttackExperience(int increment, bool attack)
        {
            Action<Person, int> addArmyExp = null;
            int armyBase = increment;

            switch (Army.Kind.Type)
            {
                case MilitaryType.Infantry: addArmyExp = (p, n) => p.AddBubingExperience(n); break;
                case MilitaryType.Crossbow: addArmyExp = (p, n) => p.AddNubingExperience(n); break;
                case MilitaryType.Cavalry: addArmyExp = (p, n) => p.AddQibingExperience(n); break;
                case MilitaryType.Navy: addArmyExp = (p, n) => p.AddShuijunExperience(n); break;
                case MilitaryType.SiegeEquipment: 
                    addArmyExp = (p, n) => p.AddQixieExperience(n);
                    armyBase = increment * 3;
                    break;
            }

            foreach (var person in Persons)
            {
                int mul = person == Leader ? 2 : 1;

                addArmyExp?.Invoke(person, armyBase * mul);

                if (attack)
                {
                    person.AddStrengthExperience(increment * mul);
                    // 进攻作战同样磨炼统御能力，解决远程齐射或精锐速杀时完全不涨统率的缺陷
                    person.AddCommandExperience(Math.Max(1, (increment * mul * 3) / 5));
                }
                else
                {
                    person.AddCommandExperience(increment * mul);
                    person.AddStrengthExperience(Math.Max(1, (increment * mul * 2) / 5));
                }
            }
        }

        private void IncreasePersonAttackReputation(int increment)
        {
            int leaderAmount = increment * 4;
            int memberAmount = increment * 2;

            foreach (var person in Persons)
            {
                int amount = person == Leader ? leaderAmount : memberAmount;
                
                person.IncreaseReputation(amount);
                person.IncreaseOfficerMerit(amount);
            }
        }

        private void IncreasePersonStratagemExperience(int increment)
        {
            Person best = Persons.MaxBy(x => x.Intelligence);

            foreach (var person in Persons)
            {
                int bonus = person == best ? 2 : 1;
                int amount = increment * bonus;

                // 战地施计经验温和补齐，避免一线军师打 5 年仗才涨 1 点智力
                person.AddIntelligenceExperience((int)Math.Round(amount * 1.6f));
                person.AddStratagemExperience(amount * 6);
                person.IncreaseReputation(amount * 2);
                person.IncreaseOfficerMerit(amount * 2);
            }
        }

        public int IncreaseQuantity(int increment)
        {
            if (increment == 0) 
                return 0;

            int remaining = Army.Kind.MaxScale - Army.Quantity;
            int actual = Math.Min(increment, remaining);

            Army.IncreaseQuantity(actual);

            if (actual > 0)
            {
                RefreshOffence();
                RefreshDefence();
            }

            IncrementNumberList.AddNumber(actual, CombatNumberKind.人数, Position);
            ShowNumber = true;

            return actual;
        }

        private void IncreaseRoutExperience(bool rout)
        {
            if (rout)
            {
                this.Army.IncreaseExperience(20);
                if (this.BelongedFaction != null)
                {
                    if (this.Army.IncreaseLeaderExperience((int)(30 * this.MultipleOfLeaderExperience)))
                    {
                        this.Army.ApplyFollowedLeader(this);
                    }
                    this.BelongedFaction.IncreaseReputation(50);
                    this.BelongedFaction.IncreaseTechniquePoint((int)(0x3e8 * this.MultipleOfCombatTechniquePoint));

                    foreach (var person in Persons)
                    {
                        var amount = person == Leader ? 80 : 40;

                        person.IncreaseReputation(amount);
                        person.IncreaseOfficerMerit(amount);
                    }
                }
                this.RefreshOffence();
                this.RefreshDefence();
            }
            else if (this.BelongedFaction != null)
            {
                foreach (var person in Persons)
                {
                    var amount = person == Leader ? 20 : 10;

                    person.IncreaseReputation(amount);
                    person.IncreaseOfficerMerit(amount);
                }
            }
        }

        private void IncreaseStratagemExperience(int increment, bool cast)
        {
            this.Army.IncreaseExperience(increment);
            if (this.BelongedFaction != null)
            {
                this.IncreasePersonStratagemExperience(increment);
                if (cast)
                {
                    if (this.Army.IncreaseLeaderExperience((int)(increment * this.MultipleOfLeaderExperience)))
                    {
                        this.Army.ApplyFollowedLeader(this);
                    }
                    this.BelongedFaction.IncreaseReputation(increment * 2);
                    this.BelongedFaction.IncreaseTechniquePoint((int)(increment * this.MultipleOfStratagemTechniquePoint) * this.CurrentStratagem.TechniquePoint);
                }
            }
            this.RefreshOffence();
            this.RefreshDefence();
        }

        public void Initialize()
        {
            Session.Current.Scenario.SetMapTileTroop(this);
            this.RefreshTroopAbility();
            this.InitializeInfluences();
            this.ResetTerrainData();
            this.InitializeContactArea();
            this.InitializeOffenceArea();
            this.InitializeStratagemArea();
            this.InitializeViewArea();
            if (Session.Current.Scenario.MapTileData[this.Position.X, this.Position.Y].AreaInfluenceList != null)
            {
                foreach (AreaInfluenceData data in Session.Current.Scenario.MapTileData[this.Position.X, this.Position.Y].AreaInfluenceList)
                {
                    if (data.Owner != this)
                    {
                        data.ApplyAreaInfluence(this);
                    }
                }
            }
            Session.Current.Scenario.MapTileData[this.Position.X, this.Position.Y].TileTroop = this;
            this.RefreshAllData();
        }

        private void InitializeContactArea()
        {
            var scenario = Session.Current.Scenario;

            foreach (Point point in ContactArea.Area)
            {
                scenario.AddPositionContactingTroop(this, point);
            }
        }

        public void PurifyFactionInfluences()
        {
            if (BelongedFaction == null) 
                return;

            foreach (var technique in BelongedFaction.AvailableTechniques.Values)
            {
                foreach (var influence in technique.Influences)
                {
                    influence.PurifyInfluence(this, Applier.Technique, technique.ID);
                }
            }
        }

        public void ApplyFactionInfluences()
        {
            if (BelongedFaction == null) 
                return;

            foreach (var technique in BelongedFaction.AvailableTechniques.Values)
            {
                foreach (var influence in technique.Influences)
                {
                    influence.ApplyInfluence(this, Applier.Technique, technique.ID);
                }
            }
        }

        public void InitializeInfluences()
        {
            if (this.Army != null)
            {
                this.Army.ApplyFollowedLeader(this);
                foreach (var influence in this.Army.Kind.Influences)
                {
                    influence.ApplyInfluence(this, Applier.MilitaryKind, 0);
                }
            }
            this.ApplyFactionInfluences();
            this.ApplyEventEffectInfluences();
            this.ApplyStuntInfluences();
        }

        public void InitializeInQueue()
        {
            this.inCurrentQueueTurn = true;
            this.actedThisTurn = false;
            this.HasToDoCombatAction = false;
            this.Moved = false;
            this.QueueEnded = false;
            this.WaitOnce = false;
            this.OperationDone = false;
            AttackedTroopList.Clear();

            if (!this.OperationDone)
            {
                this.MovabilityLeft = this.Movability;
            }
            if (this.ProhibitCombatMethod)
            {
                this.CurrentCombatMethod = null;
            }
            if (this.ProhibitStratagem)
            {
                this.CurrentStratagem = null;
            }
            if (this.ProhibitAllAction || this.IsConstructing)
            {
                this.CurrentCombatMethod = null;
                this.CurrentStratagem = null;
                this.OperationDone = true;
                if (this.IsConstructing)
                {
                    this.QueueEnded = true;
                    this.MovabilityLeft = -1;
                    this.ClearPendingStratagem();
                    return;
                }
            }
            if ((this.CurrentStunt != null) && (this.StuntDayLeft > 0))
            {
            }
            if (this.AutoCombatMethodID != -1)
            {
                this.CurrentStratagem = null;

                if (Session.Current.Scenario.GameCommonData.AllCombatMethods.TryGetValue(AutoCombatMethodID, out var combatMethod))
                {
                    CurrentCombatMethod = combatMethod;
                }

                //this.CurrentCombatMethod.Apply(this);
                //this.RefreshAllData();
            }
            if (this.CurrentCombatMethod != null)
            {
                this.CurrentCombatMethod.Apply(this);
            }
            this.ClearPendingStratagem();
            if (this.CurrentStratagem != null)
            {
                this.DecreaseCombativity(this.CurrentStratagem.Combativity - this.DecrementOfStratagemCombativityConsuming);
            }
            this.SetOutburst();
            if ((((this.CurrentStunt != null) && (this.StuntDayLeft > 0)) || (this.CurrentCombatMethod != null)) || (this.CurrentOutburstKind != OutburstKind.无))
            {
                this.RefreshAllData();
            }
            if (this.RecentlyFighting > 0)
            {
                this.RecentlyFighting--;
            }
        }

        private void InitializeOffenceArea()
        {
            var scenario = Session.Current.Scenario;

            foreach (var point in OffenceArea.Area)
            {
                scenario.AddPositionOffencingTroop(this, point);
            }
        }

        public void InitializePosition(Point p)
        {
            // 先设坐标：武将影响的兵种前提依赖 Army.Kind，而水上部队的 Kind 由坐标决定
            PreviousPosition = position = p;

            foreach (var person in Persons)
            {
                person.ApplyInfluence();
            }

            Initialize();
        }

        private void InitializeStratagemArea()
        {
            foreach (Point point in this.StratagemArea.Area)
            {
                Session.Current.Scenario.AddPositionStratagemingTroop(this, point);
            }
        }

        private void InitializeViewArea()
        {
            if (this.BelongedFaction != null)
            {
                this.BelongedFaction.AddTroopKnownAreaData(this);
            }
            foreach (Point point in this.ViewArea.Area)
            {
                if (!Session.Current.Scenario.PositionOutOfRange(point))
                {
                    Session.Current.Scenario.AddPositionViewingTroopNoCheck(this, point);
                    this.AddAreaInfluences(point);
                }
            }
        }

        public void Investigate(int days)
        {
            var information = new Information
            {
                ID = Session.Current.Scenario.Informations.GetNewId(),
                Level = InvestigateLevel,
                Radius = InvestigateRadius,
                Position = SelfCastPosition,
                Oblique = false,
                DaysLeft = days * Session.Parameters.DayInTurn,
            };
            
            Session.Current.Scenario.Informations.Add(information.ID, information);
            BelongedFaction.AddInformation(information);
            information.Apply();
        }

        public bool IsAccessable(Point p)
        {
            return this.simplepathFinder.GetPath(this.Position, p, this.Army.Kind);
        }

        public bool IsBaseViewingArchitecture(Architecture a)
        {
            foreach (Point point in this.BaseViewArea.Area)
            {
                if (a.ArchitectureArea.HasPoint(point))
                {
                    return true;
                }
            }
            return false;
        }

        public bool IsContactingWillArchitecture()
        {
            if (this.WillArchitecture != null)
            {
                foreach (Point point in GameArea.GetArea(this.Position, 1, true).Area)
                {
                    if (Session.Current.Scenario.GetArchitectureByPosition(point) == this.WillArchitecture)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public bool IsCurrentPlayer()
        {
            return (Session.GlobalVariables.SkyEye || (this.BelongedFaction == Session.Current.Scenario.CurrentPlayer));
        }

        public bool IsFriendly(Faction faction)
        {
            return ((this.BelongedFaction == faction) || ((this.BelongedFaction != null) && this.BelongedFaction.IsFriendly(faction)));
        }

        public bool IsFriendlyWithoutTruce(Faction faction)
        {
            return ((this.BelongedFaction == faction) || ((this.BelongedFaction != null) && this.BelongedFaction.IsFriendlyWithoutTruce(faction)));
        }

        public bool IsInHostileArchitectureHighView()
        {
            foreach (var architecture in Session.Current.Scenario.GetHighViewingArchitecturesByPosition(Position))
            {
                if (!IsFriendly(architecture.BelongedFaction))
                {
                    return true;
                }
            }
            return false;
        }

        public bool IsInHostileTroopView()
        {
            return (Session.Current.Scenario.HostileViewingTroopsCount(this.BelongedFaction, this.Position) > 0);
        }

        public bool IsMovableOnPosition(Point position)
        {
            return (this.GetTerrainAdaptability(Session.Current.Scenario.GetTerrainKindByPosition(position)) <= this.RealMovability);
        }

        public bool IsOffencingWillArchitecture()
        {
            if (this.WillArchitecture != null)
            {
                foreach (Point point in this.OffenceArea.Area)
                {
                    if (Session.Current.Scenario.GetArchitectureByPosition(point) == this.WillArchitecture)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public bool IsViewingWillArchitecture()
        {
            foreach (Point point in this.BaseViewArea.Area)
            {
                if (Session.Current.Scenario.GetArchitectureByPosition(point) == this.WillArchitecture)
                {
                    return true;
                }
            }
            return false;
        }

        public static bool LaunchSecondPathFinder(Point start, Point end, MilitaryKind kind)
        {
            return (GetDistance(start, end) > (GameObjectConsts.LaunchTierFinderDistance * GameObjectConsts.SecondTierSquareSize));
        }

        public static bool LaunchThirdPathFinder(Point start, Point end, MilitaryKind kind)
        {
            return (GetDistance(start, end) > (GameObjectConsts.LaunchTierFinderDistance * GameObjectConsts.ThirdTierSquareSize));
        }

        public void LevyFood()
        {
            TerrainDetail terrainDetailByPositionNoCheck = Session.Current.Scenario.GetTerrainDetailByPositionNoCheck(this.Position);
            if (terrainDetailByPositionNoCheck != null)
            {
                int randomFood = terrainDetailByPositionNoCheck.GetRandomFood(Session.Current.Scenario.Date.Season);
                if (randomFood > (this.FoodCostPerDay * 3))
                {
                    randomFood = this.FoodCostPerDay * 3;
                }
                int food = this.IncreaseFood(randomFood);
                foreach (Person person in this.Persons)
                {
                    person.AddCommandExperience(food / 0x2710);
                    person.AddGlamourExperience(food / 0x2710);
                    if (person == this.Leader)
                    {
                        person.IncreaseReputation((2 * food) / 0x2710);
                        person.IncreaseOfficerMerit((2 * food) / 0x2710);
                    }
                    else
                    {
                        person.IncreaseReputation(food / 0x2710);
                        person.IncreaseOfficerMerit(food / 0x2710);
                    }
                }
                this.BelongedFaction.IncreaseTechniquePoint(food / 200);
                this.BelongedFaction.IncreaseReputation(food / 0x2710);
                Session.Current.Scenario.NoFoodPositions.Add(Position, terrainDetailByPositionNoCheck.RandomRegainDays);
                foreach (var architecture in Session.Current.Scenario.GetViewingArchitecturesByPosition(Position))
                {
                    if (BelongedFaction != architecture.BelongedFaction)
                    {
                        architecture.SetRecentlyAttacked();
                    }
                    architecture.DecreaseAgriculture(food / 0x1388);
                }
                this.Controllable = false;
                
                eventManager.Publish(new LevyGrainEvent(this, food));
                ExtensionInterface.call("LevyFood", new Object[] { Session.Current.Scenario, this });
            }
        }

        public bool LevyFoodAvail()
        {

            //return ((((this.Food < this.FoodMax) && !Session.Current.Scenario.NoFoodDictionary.HasPosition(this.Position)) && (Session.Current.Scenario.GetTerrainDetailByPositionNoCheck(this.Position).FoodDeposit > 0)) && (Session.Current.Scenario.GetArchitectureByPositionNoCheck(this.Position) == null));
            return false;

        }

        public void LoadPathInformation(int positionX, int positionY, int destinationX, int destinationY, int realDestinationX, int realDestinationY, string firstTierPathData, string secondTierPathData, string thirdTierPathData, int firstIndex, int secondIndex, int thirdIndex)
        {
            this.PreviousPosition = this.position = new Point(positionX, positionY);
            this.destination = new Point(destinationX, destinationY);
            this.realDestination = new Point(realDestinationX, realDestinationY);

            if (firstTierPathData != "")
            {
                this.FirstTierPath = new List<Point>();
                StaticMethods.LoadFromString(this.FirstTierPath, firstTierPathData);
            }
            if (secondTierPathData != "")
            {
                this.SecondTierPath = new List<Point>();
                StaticMethods.LoadFromString(this.SecondTierPath, secondTierPathData);
            }
            if (thirdTierPathData != "")
            {
                this.ThirdTierPath = new List<Point>();
                StaticMethods.LoadFromString(this.ThirdTierPath, thirdTierPathData);
            }
            this.FirstIndex = firstIndex;
            this.SecondIndex = secondIndex;
            this.ThirdIndex = thirdIndex;
        }

        public List<string> LoadPersonsFromString(Dictionary<int, Person> persons, string dataString, int leaderID)
        {
            List<string> errorMsg = new List<string>();
            char[] separator = new char[] { ' ', '\n', '\r', '\t' };
            string[] strArray = dataString.Split(separator, StringSplitOptions.RemoveEmptyEntries);
            //this.Persons.Clear();
            try
            {
                foreach (string str in strArray)
                {
                    Person person = persons[int.Parse(str)];
                    if (person != null)
                    {
                        this.persons.Add(person);
                        person.LocationTroop = this;
                        person.LocationArchitecture = null;
                        person.Status = PersonStatus.Normal;
                        if (person.ID == leaderID)
                        {
                            this.Leader = person;
                        }
                    }
                    else
                    {
                        errorMsg.Add("人物ID" + str + "不存在");
                    }
                }
            }
            catch
            {
                errorMsg.Add("人物列表應為半型空格分隔的人物ID");
            }
            if (this.Leader == null)
            {
                errorMsg.Add("部隊主將不存在於部隊中");
            }
            return errorMsg;
        }

        public void MonthEvent()
        {
        }

        public string MoraleInInformationLevel(InformationLevel level)
        {
            switch (level)
            {
                case InformationLevel.Unknown:
                    return "----";

                case InformationLevel.None:
                    return "----";

                case InformationLevel.Low:
                    return StaticMethods.GetNumberStringByGranularity(this.Morale, 20);

                case InformationLevel.Medium:
                    return StaticMethods.GetNumberStringByGranularity(this.Morale, 10);

                case InformationLevel.High:
                    return StaticMethods.GetNumberStringByGranularity(this.Morale, 5);

                case InformationLevel.Full:
                    return this.Morale.ToString();
            }
            return "----";
        }

        public void Move()
        {
           // Stopwatch sp = new Stopwatch();
           // sp.Start();
            bool flag = false;
            if (this.Position != this.Destination)
            {
                flag = this.TryToStepForward();
            }
            else if (this.Position != this.RealDestination && !(this.TargetArchitecture != null && this.CanAttack(this.TargetArchitecture)
                && this.TargetArchitecture.ArchitectureArea.HasPoint(this.RealDestination)))
            {
                if (!this.chongshemubiaoweizhibiaoji)
                {
                    this.Destination = this.RealDestination;
                }
                flag = this.TryToStepForward();
            }
            else
            {
                if (this.TargetArchitecture != null && this.TargetArchitecture.Endurance <= 0)
                {
                    if (!this.chongshemubiaoweizhibiaoji && this.Position != this.RealDestination)
                    {
                        this.Destination = this.RealDestination;
                    }
                    flag = this.TryToStepForward();
                }
                else
                {
                    this.MovabilityLeft = -1;
                    this.chongshemubiaoshujuqingling();
                }
            }

            /*if (!flag && this.MovabilityLeft < 0)
            {
                this.OperationDone = true;
            }*/

            if (this.mingling == "Enter" &&
                this.TargetArchitecture != null && this.TargetArchitecture.BelongedFaction == this.BelongedFaction &&
                this.TargetArchitecture.GetTroopEnterableArea(this).Area.Contains(this.Position))
            {
                this.Enter(this.TargetArchitecture);
            }
           // sp.Stop();
           /* try
            {

                GameDate gd = Session.Current.Scenario.Date;
                String dateSuffix = "_" + gd.Year + "_" + gd.Month + "_" + gd.Day;
                String logPath = "DataMesureLog" + ".log";
                StreamWriter sw = new StreamWriter(logPath, true);

                sw.WriteLine("==================== Message ====================");
                sw.WriteLine(dateSuffix + "部队ID" + this.ID + "运行时间为");
                sw.WriteLine(sp.Elapsed);


                sw.Close();
            }
            catch (IOException ex)
            {
                Console.WriteLine("文件操作异常");
                Console.WriteLine(ex.ToString());
            }
           // Console.WriteLine(sp.Elapsed);
            */
        }

        public bool MoveAvail()
        {
            return (this.Status == TroopStatus.Normal && !SelectedMove && !SelectedAttack && !IsConstructing && this.RealMovability > 0);
        }

        private void MoveCaptiveIntoArchitecture(Architecture des)
        {
            foreach (var captive in Captives)
            {
                captive.CaptivePerson.LocationArchitecture = des;
                captive.CaptivePerson.LocationTroop = null;
            }
            Session.Current.Scenario.ClearPersonStatusCache();
        }

        private void MoveContactArea(int XOffset, int YOffset)
        {
            foreach (Point point in this.ContactArea.Area)
            {
                Session.Current.Scenario.RemovePositionContactingTroop(this, point);
            }
            this.ContactArea = null;
            foreach (Point point in this.ContactArea.Area)
            {
                Session.Current.Scenario.AddPositionContactingTroop(this, point);
            }
        }

        private void MoveOffenceArea(int XOffset, int YOffset)
        {
            foreach (Point point in this.OffenceArea.Area)
            {
                Session.Current.Scenario.RemovePositionOffencingTroop(this, point);
            }
            this.OffenceArea = null;
            foreach (Point point in this.OffenceArea.Area)
            {
                Session.Current.Scenario.AddPositionOffencingTroop(this, point);
            }
        }

        private void MoveStratagemArea(int XOffset, int YOffset)
        {
            foreach (Point point in this.StratagemArea.Area)
            {
                Session.Current.Scenario.RemovePositionStratagemingTroop(this, point);
            }
            this.StratagemArea = null;
            foreach (Point point in this.StratagemArea.Area)
            {
                Session.Current.Scenario.AddPositionStratagemingTroop(this, point);
            }
        }

        private void MoveViewArea(int XOffset, int YOffset)
        {
            foreach (Point point in this.ViewArea.Area)
            {
                if (!Session.Current.Scenario.PositionOutOfRange(point))
                {
                    Session.Current.Scenario.RemovePositionViewingTroopNoCheck(this, point);
                    this.RemoveAreaInfluences(point);
                }
            }
            if (this.BelongedFaction != null)
            {
                this.BelongedFaction.RemoveTroopKnownAreaData(this);
            }
            this.ViewArea = null;
            this.BaseViewArea = null;
            if (this.BelongedFaction != null)
            {
                this.BelongedFaction.AddTroopKnownAreaData(this);
            }
            foreach (Point point in this.ViewArea.Area)
            {
                if (Session.Current.Scenario.PositionOutOfRange(point))
                {
                    continue;
                }
                Troop troopByPositionNoCheck = Session.Current.Scenario.GetTroopByPositionNoCheck(point);
                if (((troopByPositionNoCheck != null) && !troopByPositionNoCheck.IsFriendlyWithoutTruce(this.BelongedFaction)) && (troopByPositionNoCheck.Status == TroopStatus.Ambushing))
                {
                    this.DetectAmbush(troopByPositionNoCheck);
                }
                Session.Current.Scenario.AddPositionViewingTroopNoCheck(this, point);
                this.AddAreaInfluences(point);
            }
            this.PurifyAreaInfluences(this.PreviousPosition);
            this.ApplyAreaInfluences(this.position);
            this.RefreshDataOfAreaInfluence();
        }

        private int NextPositionCost(Point currentPosition, Point nextPosition, MilitaryKind kind)
        {
            int num = 0;
            int num2 = 0;
            int num3 = 0;
            switch ((nextPosition.X - currentPosition.X))
            {
                case -1:
                    switch ((nextPosition.Y - currentPosition.Y))
                    {
                        case -1:
                            num = this.GetCostByPosition(new Point(currentPosition.X - 1, currentPosition.Y), false, -1, kind);
                            num2 = this.GetCostByPosition(new Point(currentPosition.X, currentPosition.Y - 1), false, -1, kind);
                            return (this.GetCostByPosition(nextPosition, true, (num > num2) ? num : num2, kind) * 7);

                        case 0:
                            return (this.GetCostByPosition(nextPosition, false, -1, kind) * 5);

                        case 1:
                            num = this.GetCostByPosition(new Point(currentPosition.X - 1, currentPosition.Y), false, -1, kind);
                            num2 = this.GetCostByPosition(new Point(currentPosition.X, currentPosition.Y + 1), false, -1, kind);
                            return (this.GetCostByPosition(nextPosition, true, (num > num2) ? num : num2, kind) * 7);
                    }
                    return num3;

                case 0:
                    switch ((nextPosition.Y - currentPosition.Y))
                    {
                        case -1:
                            return (this.GetCostByPosition(nextPosition, false, -1, kind) * 5);

                        case 0:
                            return 0xdac;

                        case 1:
                            return (this.GetCostByPosition(nextPosition, false, -1, kind) * 5);
                    }
                    return num3;

                case 1:
                    switch ((nextPosition.Y - currentPosition.Y))
                    {
                        case -1:
                            num = this.GetCostByPosition(new Point(currentPosition.X + 1, currentPosition.Y), false, -1, kind);
                            num2 = this.GetCostByPosition(new Point(currentPosition.X, currentPosition.Y - 1), false, -1, kind);
                            return (this.GetCostByPosition(nextPosition, true, (num > num2) ? num : num2, kind) * 7);

                        case 0:
                            return (this.GetCostByPosition(nextPosition, false, -1, kind) * 5);

                        case 1:
                            num = this.GetCostByPosition(new Point(currentPosition.X + 1, currentPosition.Y), false, -1, kind);
                            num2 = this.GetCostByPosition(new Point(currentPosition.X, currentPosition.Y + 1), false, -1, kind);
                            return (this.GetCostByPosition(nextPosition, true, (num > num2) ? num : num2, kind) * 7);
                    }
                    return num3;
            }
            return num3;
        }

        public void Occupy()
        {
            Architecture currentArchitecture = this.CurrentArchitecture;
            if (currentArchitecture != null)
            {
                currentArchitecture.OldFactionName = currentArchitecture.BelongedFaction == null ? "贼军" : currentArchitecture.BelongedFaction.Name;
                foreach (Point point in currentArchitecture.ArchitectureArea.Area)
                {
                    Troop troopByPositionNoCheck = Session.Current.Scenario.GetTroopByPositionNoCheck(point);
                    if ((troopByPositionNoCheck != null) && (troopByPositionNoCheck.BelongedFaction != this.BelongedFaction))
                    {
                        bool findSpace = false;
                        for (int i = 1; i <= 5; ++i)
                        {
                            for (int j = -i; j <= i; ++j)
                            {
                                for (int k = -i; k <= i; ++k)
                                {
                                    Point toPlace = new Point(point.X + j, point.Y + k);
                                    if (Session.Current.Scenario.PositionOutOfRange(toPlace)) continue;
                                    if (this.Army.Kind.GetTerrainAdaptability((TerrainKind)Session.Current.Scenario.ScenarioMap.MapData[toPlace.X, toPlace.Y])
                                        > this.Army.Kind.Movability) continue;
                                    if (!Session.Current.Scenario.PositionIsTroop(toPlace) && !Session.Current.Scenario.PositionIsArchitecture(toPlace))
                                    {
                                        findSpace = true;
                                        troopByPositionNoCheck.Position = toPlace;
                                        break;
                                    }
                                }
                                if (findSpace) break;
                            }
                            if (findSpace) break;
                        }
                        if (!findSpace)
                        {
                            troopByPositionNoCheck.Destroy(true, true);
                        }
                        //troopByPositionNoCheck.DecreaseMorale(troopByPositionNoCheck.Army.MoraleCeiling);
                        //CheckTroopRout(troopByPositionNoCheck);
                    }
                }
                if (BelongedFaction != null)
                {
                    var points = currentArchitecture.ArchitectureArea.Area;
                    var toRemove = new List<Information>();

                    foreach (Architecture arch in BelongedFaction.Architectures)
                    {
                        foreach (var information in arch.Informations)
                        {
                            foreach (var point in points)
                            {
                                if (information.Area.Area.Contains(point))
                                {
                                    toRemove.Add(information);
                                    break;
                                }
                            }
                        }
                    }

                    foreach (var information in toRemove)
                    {
                        information.Purify();
                        if (information.BelongedArchitecture != null)
                        {
                            information.BelongedArchitecture.RemoveInformation(information);
                        }
                        else if (information.BelongedFaction != null)
                        {
                            information.BelongedFaction.RemoveInformation(information);
                        }
                        Session.Current.Scenario.Informations.Remove(information.ID);
                    }
                }

                if (currentArchitecture.BelongedFaction != null)
                {
                    currentArchitecture.BelongedFaction.Leader.AdjustRelation(this.BelongedFaction.Leader, 3f, -3);
                    foreach (Point p in currentArchitecture.LongViewArea.Area)
                    {
                        Troop t = Session.Current.Scenario.GetTroopByPosition(p);
                        if (t != null && t.BelongedFaction != currentArchitecture.BelongedFaction)
                        {
                            currentArchitecture.BelongedFaction.Leader.AdjustRelation(t.Leader, -3f, -3);
                        }
                    }
                }

                foreach (var person in currentArchitecture.GetConcubines())
                {
                    if (currentArchitecture.BelongedFaction != null)
                    {
                        person.AdjustRelation(currentArchitecture.BelongedFaction.Leader, -4f, -5);
                    }
                    if (!currentArchitecture.PrincessChangeLeader(true, BelongedFaction, person))
                    {
                        Captive captive = Captive.Create(person, this.BelongedFaction);
                        if (captive != null)
                        {
                            captive.CaptivePerson.LocationTroop = this;
                            captive.CaptivePerson.LocationArchitecture = null;
                            AddCaptive(captive);
                        }
                    }
                }

                currentArchitecture.BuildingFacility = -1;
                currentArchitecture.BuildingDaysLeft = 0;
                currentArchitecture.UpgradingFacilityId = -1;
                currentArchitecture.RemoveAllInformations();
                if (currentArchitecture.IsCapital)
                {
                    Session.Current.Scenario.ChangeDiplomaticRelation(this.BelongedFaction.ID, currentArchitecture.BelongedFaction.ID, -50 * currentArchitecture.AreaCount);
                    Session.Current.Scenario.ReflectDiplomaticRelations(this.BelongedFaction.ID, currentArchitecture.BelongedFaction.ID, -50);
                    currentArchitecture.BelongedFaction.HandleForcedChangeCapital();
                }
                if (currentArchitecture.BelongedFaction != this.BelongedFaction)
                {
                    bool flag = false;
                    if (currentArchitecture.BelongedFaction != null)
                    {
                        Session.Current.Scenario.ChangeDiplomaticRelation(this.BelongedFaction.ID, currentArchitecture.BelongedFaction.ID, (-20 * currentArchitecture.AreaCount) * (currentArchitecture.IsImportant ? 2 : 1));
                        Session.Current.Scenario.ReflectDiplomaticRelations(this.BelongedFaction.ID, currentArchitecture.BelongedFaction.ID, -20);
                        foreach (var architecture2 in currentArchitecture.AIWaterLinks.ToList())
                        {
                            if (!(((architecture2.BelongedFaction == null) || (architecture2.BelongedFaction == currentArchitecture.BelongedFaction)) || this.IsFriendly(architecture2.BelongedFaction)))
                            {
                                Session.Current.Scenario.ChangeDiplomaticRelation(this.BelongedFaction.ID, architecture2.BelongedFaction.ID, (-3 * currentArchitecture.AreaCount) * (currentArchitecture.IsImportant ? 2 : 1));
                            }
                        }
                        Session.Current.Scenario.YearTable.addOccupyEntry(Session.Current.Scenario.Date, this, currentArchitecture);
                    }
                    else
                    {
                        flag = true;
                        foreach (var architecture2 in currentArchitecture.AIWaterLinks.ToList())
                        {
                            if (!((architecture2.BelongedFaction == null) || this.IsFriendly(architecture2.BelongedFaction)))
                            {
                                Session.Current.Scenario.ChangeDiplomaticRelation(this.BelongedFaction.ID, architecture2.BelongedFaction.ID, (-5 * currentArchitecture.AreaCount) * (currentArchitecture.IsImportant ? 2 : 1));
                            }
                        }
                        Session.Current.Scenario.YearTable.addOccupyEntry(Session.Current.Scenario.Date, this, currentArchitecture);
                    }
                    this.CheckCaptiveOnOccupy(currentArchitecture);
                    foreach (Military military in currentArchitecture.Militaries)
                    {
                        military.Morale /= 2;
                        military.Combativity /= 2;
                    }

                    Faction formerOwner = currentArchitecture.BelongedFaction;
                    Session.MainGame.mainGameScreen.xianshishijiantupian(this.BelongedFaction.Leader, currentArchitecture.Name, TextMessageKind.LeaderOccupy, "zhanling", "zhanling.jpg", "zhanling", false);
                    currentArchitecture.ResetFaction(this.BelongedFaction);
                    if (formerOwner != null && formerOwner != this.BelongedFaction)
                    {
                        GameObjects.FactionDetail.DiplomacyTreatyHelper.ApplyConquestExpansionShock(
                            Session.Current.Scenario,
                            this.BelongedFaction,
                            formerOwner,
                            currentArchitecture,
                            factionDestroyed: formerOwner.ArchitectureCount == 0);
                    }
                    if (
                            currentArchitecture.huangdisuozai &&
                           (this.BelongedFaction.IsAlien || this.BelongedFaction.guanjue >= Session.Current.Scenario.GameCommonData.AllOfficialTitleKinds.Count - 1)
                        )  //已称帝的势力或异族占了献帝所在城池
                    {
                        Session.Current.Scenario.BecomeNoEmperor();

                    }

                    if (!flag)
                    {
                        float num = 1f - ((0.5f * currentArchitecture.Morale) / ((float)currentArchitecture.MoraleCeiling));
                        if (currentArchitecture.Kind.HasAgriculture)
                        {
                            currentArchitecture.Agriculture = (int)(currentArchitecture.Agriculture * num);
                            if (currentArchitecture.Agriculture < 0)
                            {
                                currentArchitecture.Agriculture = 0;
                            }
                            if (currentArchitecture.Agriculture > currentArchitecture.AgricultureCeiling)
                            {
                                currentArchitecture.Agriculture = currentArchitecture.AgricultureCeiling;
                            }
                        }
                        if (currentArchitecture.Kind.HasCommerce)
                        {
                            currentArchitecture.Commerce = (int)(currentArchitecture.Commerce * num);
                            if (currentArchitecture.Commerce < 0)
                            {
                                currentArchitecture.Commerce = 0;
                            }
                            if (currentArchitecture.Commerce > currentArchitecture.CommerceCeiling)
                            {
                                currentArchitecture.Commerce = currentArchitecture.CommerceCeiling;
                            }
                        }
                        if (currentArchitecture.Kind.HasTechnology)
                        {
                            currentArchitecture.Technology = (int)(currentArchitecture.Technology * num);
                            if (currentArchitecture.Technology < 0)
                            {
                                currentArchitecture.Technology = 0;
                            }
                            if (currentArchitecture.Technology > currentArchitecture.TechnologyCeiling)
                            {
                                currentArchitecture.Technology = currentArchitecture.TechnologyCeiling;
                            }
                        }
                        if (currentArchitecture.Kind.HasMorale)
                        {
                            currentArchitecture.Morale = (currentArchitecture.MoraleCeiling - currentArchitecture.Morale) / 5;
                            if (currentArchitecture.Morale < 0)
                            {
                                currentArchitecture.Morale = 0;
                            }
                            if (currentArchitecture.Morale > currentArchitecture.MoraleCeiling)
                            {
                                currentArchitecture.Morale = currentArchitecture.MoraleCeiling;
                            }
                        }
                    }
                    if (currentArchitecture.Kind.HasDomination)
                    {
                        currentArchitecture.Endurance = 50 * currentArchitecture.AreaCount;
                        if (currentArchitecture.Domination > 50)
                        {
                            currentArchitecture.Domination = 50;
                        }
                        if (currentArchitecture.Domination > currentArchitecture.DominationCeiling)
                        {
                            currentArchitecture.Domination = currentArchitecture.DominationCeiling;
                        }
                    }
                    else
                    {
                        currentArchitecture.Endurance = 50 * currentArchitecture.AreaCount;
                        if (currentArchitecture.Endurance > currentArchitecture.EnduranceCeiling)
                        {
                            currentArchitecture.Endurance = currentArchitecture.EnduranceCeiling;
                        }
                        currentArchitecture.Domination = currentArchitecture.DominationCeiling;
                        if (currentArchitecture.Domination > currentArchitecture.DominationCeiling)
                        {
                            currentArchitecture.Domination = currentArchitecture.DominationCeiling;
                        }
                    }
                    currentArchitecture.Fund /= 10;
                    currentArchitecture.Food /= 10;
                    this.BelongedFaction.AddArchitectureKnownData(currentArchitecture);
                    this.WillArchitecture = currentArchitecture;
                    if (this.BelongedLegion != null)
                    {
                        if (((((this.BelongedLegion.PreferredRouteway != null) && (this.BelongedLegion.PreferredRouteway.Length > 0)) && (this.BelongedLegion.PreferredRouteway.EndArchitecture == null)) && ((this.BelongedLegion.PreferredRouteway.DestinationArchitecture == null) || (this.BelongedLegion.PreferredRouteway.DestinationArchitecture == currentArchitecture))) && currentArchitecture.GetRoutewayStartPoints().HasPoint(this.BelongedLegion.PreferredRouteway.LastPoint.Position))
                        {
                            this.BelongedLegion.PreferredRouteway.EndArchitecture = currentArchitecture;
                        }
                    }
                    if (this.BelongedFaction.Capital == null)
                    {
                        this.BelongedFaction.ChangeCapital(currentArchitecture);
                    }
                    if ((currentArchitecture.BelongedSection != null) && (currentArchitecture.BelongedSection.BelongedFaction != this.BelongedFaction))
                    {
                        currentArchitecture.BelongedSection.RemoveArchitecture(currentArchitecture);
                    }
                    if (this.BelongedLegion != null)
                    {
                        if (((this.BelongedLegion.StartArchitecture != null) && (this.BelongedLegion.StartArchitecture.BelongedSection != null)) && (this.BelongedLegion.StartArchitecture.BelongedSection.BelongedFaction == this.BelongedFaction))
                        {
                            this.BelongedLegion.StartArchitecture.BelongedSection.AddArchitecture(currentArchitecture);
                        }
                        else if (this.BelongedFaction.FirstSection != null)
                        {
                            this.BelongedFaction.FirstSection.AddArchitecture(currentArchitecture);
                        }
                    }
                    else
                    {
                        this.BelongedFaction.FirstSection.AddArchitecture(currentArchitecture);
                    }
                    currentArchitecture.BelongedSection?.RefreshSectionName();
                    currentArchitecture.CheckIsFrontLine();

                    //this.Controllable = false;
                   
                    eventManager.Publish(new OccupyArchitectureEvent(this, currentArchitecture));
                }
                ExtensionInterface.call("Occupy", new Object[] { Session.Current.Scenario, this, currentArchitecture });
            }
        }

        public void PlayCriticalAttackSound()
        {
            if (!AttackStarted)
                return;
            
            AttackStarted = false;
            TryToPlaySound(Position, Army.Kind.Sounds.CriticalAttackSoundPath);
        }

        private void PlaySound(string soundFileLocation)
        {
            if (Setting.Current.GlobalVariables.PlayBattleSound)  // && File.Exists(soundFileLocation))
            {
                SoundFileLocation = soundFileLocation;
                Platform.Current.PlayEffect(this.SoundFileLocation);
            }
        }

        public bool MorphAvail()
        {
            if (IsEngineerUnit)
            {
                return Status != TroopStatus.Chaos && Status != TroopStatus.Attract && status != TroopStatus.Rumour && Controllable;
            }
            return ControlAvail() && Army.Kind.MorphTo != null;
        }

        /// <summary>
        /// 工兵营开始战地构筑（或原地升级）指定目标兵种
        /// </summary>
        public bool StartEngineerConstruction(int targetKindId, bool isUpgrade, out string failReason)
        {
            failReason = string.Empty;
            var bp = EngineerBlueprint.GetByTargetKindId(targetKindId);
            if (bp == null)
            {
                failReason = "未找到对应构筑蓝图";
                return false;
            }

            if (!bp.CanConstruct(this, isUpgrade, out var blockers))
            {
                failReason = string.Join("；", blockers);
                return false;
            }

            bp.EvaluateCost(this, isUpgrade, out int fundCost, out int foodCost, out int days, out _);
            this.zijin = Math.Max(0, this.zijin - fundCost);
            if (foodCost > 0)
            {
                this.Food = Math.Max(0, this.Food - foodCost);
            }

            this.ConstructingKindId = targetKindId;
            this.ConstructDaysLeft = days;
            this.ConstructTotalDays = days;
            this.ConstructFundSpent = isUpgrade ? (this.ConstructFundSpent + fundCost) : fundCost;
            this.CurrentCombatMethod = null;
            this.CurrentStratagem = null;
            this.ClearFirstTierPath();
            this.ClearSecondTierPath();
            this.ClearThirdTierPath();
            this.HasPath = false;
            this.destination = this.position;
            this.realDestination = this.position;
            this.Operated = true;
            this.OperationDone = true;
            this.RefreshAllData();
            return true;
        }

        /// <summary>
        /// 工兵营施工到期完工，原地展开为目标器械/工事
        /// </summary>
        public void CompleteEngineerConstruction()
        {
            int targetKindId = this.ConstructingKindId;
            this.ConstructingKindId = -1;
            this.ConstructDaysLeft = 0;
            this.ConstructTotalDays = 0;

            if (targetKindId <= 0 || this.Army == null)
            {
                this.RefreshAllData();
                return;
            }

            if (!Session.Current.Scenario.GameCommonData.AllMilitaryKinds.ContainsKey(targetKindId))
            {
                this.RefreshAllData();
                return;
            }

            var previousKind = this.Army.Kind;
            preResetArmyKindData(previousKind);
            this.Army.DeployedKindId = targetKindId;
            this.ClearFirstTierPath();
            this.ClearSecondTierPath();
            this.ClearThirdTierPath();
            this.HasPath = false;
            this.destination = this.position;
            this.realDestination = this.position;
            postResetArmyKindData();
        }

        /// <summary>
        /// 施工期间主动取消，退还 50% 当次投入军资
        /// </summary>
        public int CancelEngineerConstruction()
        {
            if (!this.IsConstructing) return 0;

            int refund = (int)(this.ConstructFundSpent * EngineerBlueprint.CancelRefundRate);
            int maxFund = this.Army?.zijinzuidazhi ?? EngineerBlueprint.MaxCarryFund;
            if (refund > 0)
            {
                this.zijin = Math.Min(maxFund, this.zijin + refund);
            }

            this.ConstructingKindId = -1;
            this.ConstructDaysLeft = 0;
            this.ConstructTotalDays = 0;
            if (!this.IsDeployedEngineer)
            {
                this.ConstructFundSpent = 0;
            }
            this.Operated = true;
            this.RefreshAllData();
            return refund;
        }

        /// <summary>
        /// 拆毁收装：焚毁重木架/拔营，恢复轻装工兵营形态，按 20% 退还铁构件折价
        /// </summary>
        public int DismantleEngineerDeployment(bool refund = true, bool consumeTurn = true)
        {
            if (this.Army == null || !this.Army.IsDeployed) return 0;

            int refunded = 0;
            if (refund && this.ConstructFundSpent > 0)
            {
                refunded = (int)(this.ConstructFundSpent * EngineerBlueprint.DismantleRefundRate);
                int maxFund = this.Army.zijinzuidazhi;
                this.zijin = Math.Min(maxFund, this.zijin + refunded);
            }

            var previousKind = this.Army.Kind;
            preResetArmyKindData(previousKind);
            this.Army.DeployedKindId = -1;
            this.ConstructingKindId = -1;
            this.ConstructDaysLeft = 0;
            this.ConstructTotalDays = 0;
            this.ConstructFundSpent = 0;
            if (consumeTurn)
            {
                this.Operated = true;
                this.OperationDone = true;
            }
            this.ClearFirstTierPath();
            this.ClearSecondTierPath();
            this.ClearThirdTierPath();
            this.HasPath = false;
            postResetArmyKindData();
            return refunded;
        }

        /// <summary>
        /// 已展开的攻城器械远离所有敌城超过阈值时自动拆毁收装
        /// </summary>
        private void CheckAutoDismantleSiegeEngine()
        {
            if (!this.IsDeployedEngineer || this.IsConstructing) return;
            if (!EngineerBlueprint.IsSiegeEngineKind(this.Army.DeployedKindId)) return;

            var (enemyArch, dist) = EngineerBlueprint.GetNearestHostileArchitecture(this);
            if (enemyArch == null || dist > EngineerBlueprint.SiegeAutoDismantleDistance)
            {
                this.DismantleEngineerDeployment(refund: true, consumeTurn: false);
            }
        }

        private bool HasNearbyFriendlyWellTower()
        {
            if (this.BelongedFaction == null) return false;
            foreach (var other in Session.Current.Scenario.Troops.Values)
            {
                if (other == null || other == this || other.Destroyed) continue;
                if (other.BelongedFaction != this.BelongedFaction && !this.IsFriendly(other.BelongedFaction)) continue;
                if (other.Army == null || other.Army.KindID != 31 || other.IsConstructing) continue;
                int cheb = Math.Max(Math.Abs(other.Position.X - this.Position.X), Math.Abs(other.Position.Y - this.Position.Y));
                if (cheb <= 2) return true;
            }
            return false;
        }

        /// <summary>
        /// 当前兵种自身提供的克制倍率，兵种没有该影响时为 1
        /// </summary>
        public float GetArmyKindSubdueRate(int influenceKindId)
        {
            float rate = 1f;
            foreach (var influence in Army.Kind.Influences)
            {
                if (influence.KindId == influenceKindId)
                {
                    rate = influence.GetFloatParam();
                }
            }
            return rate;
        }

        private void ResetSubdueRates()
        {
            OffenceRateOnSubdueBubing = 1f;
            OffenceRateOnSubdueNubing = 1f;
            OffenceRateOnSubdueQibing = 1f;
            OffenceRateOnSubdueShuijun = 1f;
            OffenceRateOnSubdueQixie = 1f;
            DefenceRateOnSubdueBubing = 1f;
            DefenceRateOnSubdueNubing = 1f;
            DefenceRateOnSubdueQibing = 1f;
            DefenceRateOnSubdueShuijun = 1f;
            DefenceRateOnSubdueQixie = 1f;
        }

        private void preResetArmyKindData(MilitaryKind previousKind)
        {
            // 战法和特技在兵种、武将之后施加，赋值式影响靠这个顺序生效，这里先移除，重置后按原顺序补回
            if (CombatMethodApplied)
            {
                CurrentCombatMethod?.SimulatePurify(this);
            }
            if (CurrentStunt != null && StuntDayLeft > 0)
            {
                CurrentStunt.Purify(this);
            }

            foreach (var influence in previousKind.Influences)
            {
                influence.PurifyInfluence(this, Applier.MilitaryKind, 0);
            }

            // 克制倍率移除时恢复的是当前兵种的值，Morph 此时还是旧兵种，这里统一还原，由新兵种重新施加
            ResetSubdueRates();

            PurifyPersonInfluences();

            this.FinalizeContactArea();
            this.FinalizeOffenceArea();
            this.FinalizeStratagemArea();
            this.FinalizeViewArea();
        }

        public void PurifyPersonInfluences()
        {
            foreach (var person in Persons)
            {
                if (!Session.Current.Scenario.Preparing)
                {
                    foreach (var title in person.Titles)
                    {
                        Influence.PurifyInfluenceList(title.Influences.Values,  person, Applier.Title, title.ID);
                    }

                    foreach (var skill in person.Skills.Values)
                    {
                        Influence.PurifyInfluenceList(skill.Influences.Values,  person, Applier.Skill, skill.ID);
                    }

                    foreach (var stunt in person.Stunts.Values)
                    {
                        Influence.PurifyInfluenceList(stunt.Influences.Values,  person, Applier.Stunt, stunt.ID);
                    }

                    person.PurifyAllTreasures();
                }
            }
        }

        private void postResetArmyKindData()
        {
            foreach (var i in this.Army.Kind.Influences)
            {
                i.ApplyInfluence(this, Applier.MilitaryKind, 0);
            }
            ApplyPersonInfluences();
            ApplyStuntInfluences();
            // 战法已在施放时扣过战意，这里只恢复影响
            if (CombatMethodApplied)
            {
                CurrentCombatMethod?.SimulateApply(this);
            }

            this.RefreshAllData();
            this.InitializeContactArea();
            this.InitializeOffenceArea();
            this.InitializeStratagemArea();
            this.InitializeViewArea();
        }

        private void ApplyPersonInfluences()
        {
            foreach (var person in Persons)
            {
                person.ApplyInfluence();
            }
        }

        public void Morph()
        {
            MilitaryKind target = this.Army.Kind.MorphTo;
            if (target != null && this.BelongedFaction != null)
            {
                //this.BelongedFaction.MorphMilitary(this.Army.Kind, target);
                preResetArmyKindData(this.Army.Kind);
                this.Operated = true;
                this.Army.Kind = target;
                postResetArmyKindData();
            }
        }

        private void PostActionAI()
        {
            if (((((!this.HasSupply || !GameObject.GetChance(0x21)) && this.ControlAvail()) && ((this.RationDaysLeft == 0) || ((this.RationDaysLeft == 1) && GameObject.GetChance(20)))) && this.LevyFoodAvail()) && (GameObject.GetChance(50) || !this.HasHostileTroopInView()))
            {
                TerrainDetail terrainDetailByPositionNoCheck = Session.Current.Scenario.GetTerrainDetailByPositionNoCheck(this.Position);
                if ((terrainDetailByPositionNoCheck != null) && (terrainDetailByPositionNoCheck.GetFood(Session.Current.Scenario.Date.Season) >= (((this.RationDaysLeft + 1.5) * this.FoodCostPerDay) - this.Food)))
                {
                    this.LevyFood();
                }
            }
            if (ControlAvail() && Stunts.Count > 0 && (CurrentStunt == null))
            {
                foreach (var stunt in StaticMethods.GetRandomList(Stunts.Values.ToList()))
                {
                    if (HasStunt(stunt.ID) && stunt.IsAIable(this))
                    {
                        CurrentStunt = stunt;
                        ApplyCurrentStunt();
                        break;
                    }
                }
            }
        }

        private void PreActionAI()
        {
            if (this.CanOccupy())
            {
                this.Occupy();
            }
            if ((this.ControlAvail() && (this.Status == TroopStatus.Ambushing)) && ((!this.HasHostileTroopInView() && (GameObject.Random(this.RationDaysLeft) == 0)) || (this.Morale < 0x4b)))
            {
                this.EndAmbush();
            }
            if (this.ControlAvail())
            {
                if (this.CutRoutewayDays <= 0)
                {
                    if (((((this.BelongedLegion.WillArchitecture.BelongedFaction == this.BelongedFaction) && (this.BelongedLegion.Kind == LegionKind.Defensive)) && ((this.RationDaysLeft + 3) > this.CutRoutewayDaysNeeded)) && (((this.CutRoutewayAvail() && !this.HasHostileTroopInView()) && (!this.HasHostileArchitectureInView() && this.BelongedLegion.WillArchitecture.HasHostileTroopsInView())) && !this.BelongedLegion.WillArchitecture.HigtViewTroop(this))) && (GameObject.Random(this.CutRoutewayDaysNeeded) == 0))
                    {
                        this.CutRouteway();
                    }
                }
                else if (GameObject.Random(this.HostileTroopInViewFightingForce * this.CutRoutewayDays) > GameObject.Random(this.FightingForce * 3))
                {
                    this.StopCutRouteway();
                }
            }
        }

        private void PrepareAI()
        {
            this.HasSupply = false;
            this.DistanceToWillArchitecture = Session.Current.Scenario.GetDistance(this.Position, this.WillArchitecture.ArchitectureArea);
            this.ViewingWillArchitecture = this.IsViewingWillArchitecture();
            this.ContactingWillArchitecture = this.IsContactingWillArchitecture();
            this.OffencingWillArchitecture = this.IsOffencingWillArchitecture();
            ContactHostileTroopCount = GetContactHostileTroops().Count;
            ContactFriendlyTroopCount = GetContactFriendlyTroops().Count;
            this.SetFriendlyTroopsInView();
            this.SetHostileTroopsInView();
            /*if (this.DistanceToWillArchitecture < -1)
            {
                this.CurrentPath = new List<Point>();
                this.EnableOneAdaptablility = true;
                this.pathFinder.FindFirstTierPath(this.Position, Session.Current.Scenario.GetClosestPoint(this.WillArchitecture.ArchitectureArea, this.Position), this.CurrentPath, this.Army.Kind);
                this.EnableOneAdaptablility = false;
                if (this.CurrentPath.Count <= 1)
                {
                    this.CurrentPath = null;
                }
            }
            else
            {
                this.CurrentPath = null;
            }*/
            // 上面那段没有任何作用，部队每移动一格前都会重新寻路，这里找一遍纯属浪费时间
            this.CurrentPath = null;
        }

        private void PurifyAreaInfluences(Point p)
        {
            if (Session.Current.Scenario.MapTileData[p.X, p.Y].AreaInfluenceList != null)
            {
                foreach (AreaInfluenceData data in Session.Current.Scenario.MapTileData[p.X, p.Y].AreaInfluenceList)
                {
                    data.PurifyAreaInfluence(this);
                }
            }
        }

        public void PutOutFire()
        {
            int chance = this.TroopIntelligence + this.StratagemChanceIncrement;
            foreach (Point point in this.StratagemArea.Area)
            {
                if ((((this.BelongedFaction == null) && this.ViewArea.HasPoint(point)) || ((this.BelongedFaction != null) && this.BelongedFaction.IsPositionKnown(point))) && GameObject.GetChance(chance))
                {
                    Session.Current.Scenario.ClearPositionFire(point);
                }
            }
            this.OperationDone = true;
            this.MovabilityLeft = -1;
            this.IncreaseStratagemExperience(2, true);
        }

        public string QuantityInInformationLevel(InformationLevel level)
        {
            switch (level)
            {
                case InformationLevel.Unknown:
                    return "----";

                case InformationLevel.None:
                    return "----";

                case InformationLevel.Low:
                    return StaticMethods.GetNumberStringByGranularity(this.Quantity, 0x1388);

                case InformationLevel.Medium:
                    return StaticMethods.GetNumberStringByGranularity(this.Quantity, 0x3e8);

                case InformationLevel.High:
                    return StaticMethods.GetNumberStringByGranularity(this.Quantity, 100);

                case InformationLevel.Full:
                    return this.Quantity.ToString();
            }
            return "----";
        }

        private TroopDamage ReceiveAttackDamage(TroopDamage receivedDamage)
        {
            int damage = receivedDamage.Damage;
            float defSubdue = 1f;
            if (receivedDamage.SourceTroop.Army.Kind.ArrowOffence)
            {
                defSubdue = this.DefenceRateOnSubdueNubing;
            }
            else
            {
                switch (receivedDamage.SourceTroop.Army.Kind.Type)
                {
                    case MilitaryType.Infantry:
                        defSubdue = this.DefenceRateOnSubdueBubing;
                        break;

                    case MilitaryType.Crossbow:
                        defSubdue = this.DefenceRateOnSubdueNubing;
                        break;

                    case MilitaryType.Cavalry:
                        defSubdue = this.DefenceRateOnSubdueQibing;
                        break;

                    case MilitaryType.Navy:
                        defSubdue = this.DefenceRateOnSubdueShuijun;
                        break;

                    case MilitaryType.SiegeEquipment:
                        defSubdue = this.DefenceRateOnSubdueQixie;
                        break;

                    case MilitaryType.Other:
                        break;
                }
            }
            // 兵种克制减伤封底 0.40（最多减伤 60%），防止顶级特种免疫常规伤害；阶梯攻防差直接由 CommonData 的 MilitaryKinds.json 维护
            float finalDefMult = Math.Max(0.40f, defSubdue);
            damage = (int)(damage * finalDefMult);

            // 单次打击伤亡软上限：避免特技+战法+暴击瞬间蒸发整支满编部队（主目标 36% 满编起收敛，范围溅射 22% 满编起收敛）
            int maxScale = this.Army?.Kind?.MaxScale ?? 0;
            if (!receivedDamage.Counter && maxScale >= 2000)
            {
                bool isSplash = receivedDamage.IsAreaSplash;
                int softCap = (int)(maxScale * (isSplash ? 0.22f : 0.36f));
                if (damage > softCap)
                {
                    damage = softCap + (int)((damage - softCap) * (isSplash ? 0.20f : 0.25f));
                }
            }
            //Label_00AC:
            receivedDamage.Damage = damage;
            if (receivedDamage.Damage > this.Quantity)
            {
                receivedDamage.Damage = this.Quantity;
            }
            if (receivedDamage.Damage <= 0)
            {
                receivedDamage.Damage = 1;
            }
            receivedDamage.Injury = ((damage + receivedDamage.FireDamage) * this.InjuryChance) / 100;
            if (receivedDamage.Critical && (receivedDamage.SourceTroop.RateOfInjuryOnCriticalStrike < this.InjuryChance))
            {
                receivedDamage.Injury = (int)(receivedDamage.Injury * receivedDamage.SourceTroop.RateOfInjuryOnCriticalStrike);
            }
            else if (receivedDamage.SourceTroop.attackInjuryRate < this.InjuryChance)
            {
                receivedDamage.Injury = (int)(receivedDamage.Injury * receivedDamage.SourceTroop.attackInjuryRate);
            }
            if (receivedDamage.Injury > receivedDamage.DestinationTroop.Quantity)
            {
                receivedDamage.Injury = receivedDamage.DestinationTroop.Quantity;
            }
            ExtensionInterface.call("TroopReceiveAttackDamage", new Object[] { Session.Current.Scenario, this, receivedDamage });
            return receivedDamage;
        }

        public void ReceiveFireDamage(float scale)
        {
            int decrement = (int)(this.Army.Kind.MinScale * scale);
            decrement = (int)(decrement * this.FireDamageRate);
            if (this.IsConstructing)
            {
                decrement = (int)(decrement * EngineerBlueprint.ConstructingFireDamageRate);
            }
            if (this.RateOfFireProtection > 0f)
            {
                decrement = (int)(decrement * this.RateOfFireProtection);
            }
            this.DecreaseQuantity(decrement);
            this.IncreaseInjuryQuantity((decrement * this.InjuryChance) / 100);
            CheckTroopRout(this);
            ExtensionInterface.call("TroopReceiveFireDamage", new Object[] { Session.Current.Scenario, this, decrement });
        }

        private void RefillFoodByStartArchitecture()
        {
            //if (Session.GlobalVariables.LiangdaoXitong == true) return;
            if ((this.BelongedFaction != null) && !this.Destroyed && !this.IsTransport)
            {
                int increment = this.FoodMax - this.Food;
                if (increment > 0)
                {
                    if (this.StartingArchitecture != null && this.StartingArchitecture.BelongedFaction == this.BelongedFaction)
                    {
                        Architecture architecture = this.StartingArchitecture;
                        if ((architecture.Food > 0) && ((architecture.Food + this.Food) >= this.FoodCostPerDay))
                        {
                            double consumptionRate = Session.Current.Scenario.GetResourceConsumptionRate(architecture, this);
                            if (architecture.Food >= increment)
                            {
                                this.IncreaseFood(increment);
                                architecture.DecreaseFood((int) (increment * consumptionRate));
                            }
                            else
                            {
                                int num2 = (((architecture.Food + this.Food) / this.FoodCostPerDay) * this.FoodCostPerDay) - this.Food;
                                this.IncreaseFood(num2);
                                architecture.DecreaseFood((int) (num2 * consumptionRate));
                            }
                        }
                    }
                }
            }
        }

        private void RefillFoodByArchitecture()
        {
            if (BelongedFaction == null || Destroyed || IsTransport) return;

            int increment = FoodMax - Food;

            if (increment <= 0) return;

            var supplyArchitecturesByPositionAndFaction = Session.Current.Scenario.GetSupplyArchitecturesByPositionAndFaction(Position, BelongedFaction);
            if (supplyArchitecturesByPositionAndFaction.Count > 0)
            {
                supplyArchitecturesByPositionAndFaction.Sort((a, b) => b.Food.CompareTo(a.Food));
                var architecture = supplyArchitecturesByPositionAndFaction[0];

                if (architecture.Food > 0 && (architecture.Food + Food >= FoodCostPerDay))
                {
                    int num = architecture.Food >= increment ? increment : (architecture.Food + Food) / FoodCostPerDay * FoodCostPerDay - Food;

                    IncreaseFood(num);
                    architecture.DecreaseFood(num);
                }
            }
        }

        private void RefillFoodByRouteway()
        {
            //if (Session.GlobalVariables.LiangdaoXitong == false) return;
            if (!this.IsTransport)
            {
                int num = this.FoodMax - this.Food;
                if (num > 0)
                {
                    List<RoutePoint> supplyRoutePointsByPositionAndFaction = Session.Current.Scenario.GetSupplyRoutePointsByPositionAndFaction(this.Position, this.BelongedFaction);
                    if (supplyRoutePointsByPositionAndFaction.Count != 0)
                    {
                        if (supplyRoutePointsByPositionAndFaction.Count == 1)
                        {
                            this.BelongedLegion.AddRoutewayCredit(supplyRoutePointsByPositionAndFaction[0].BelongedRouteway, supplyRoutePointsByPositionAndFaction[0].BelongedRouteway.Refill(this, supplyRoutePointsByPositionAndFaction[0].ConsumptionRate));
                        }
                        else
                        {
                            float consumptionRate = 10f;
                            RoutePoint point = null;
                            foreach (RoutePoint point2 in supplyRoutePointsByPositionAndFaction)
                            {
                                if (point2.BelongedRouteway.IsEnough(point2.ConsumptionRate, this.FoodCostPerDay - this.Food) && (point2.ConsumptionRate < consumptionRate))
                                {
                                    consumptionRate = point2.ConsumptionRate;
                                    point = point2;
                                }
                            }
                            if (point != null)
                            {
                                this.BelongedLegion.AddRoutewayCredit(point.BelongedRouteway, point.BelongedRouteway.Refill(this, point.ConsumptionRate));
                            }
                        }
                    }
                }
            }
        }

        public void RefreshAllData()
        {
            this.RefreshTroopAbility();
            this.RefreshOffence();
            this.RefreshDefence();
            this.RefreshCriticalStrikeChance();
            this.RefreshAntiCriticalStrikeChance();
            this.RefreshChaosAfterCriticalStrikeChance();
            this.RefreshAvoidSurroundedChance();
            this.RefreshChaosAfterSurroundAttackChance();
            this.RefreshStratagemChanceIncrement();
            this.RefreshAntiStratagemChanceIncrement();
            this.RefreshChaosAfterStratagemSuccessChance();
        }

        private void RefreshAntiCriticalStrikeChance()
        {
            this.antiCriticalStrikeChance = SquareChance(this.TroopCommand, 0x3e8) + this.Leader.Calmness;
            this.antiCriticalStrikeChance += this.ChanceDecrementOfCriticalStrike;
            this.antiCriticalStrikeChance += this.ChanceDecrementOfCriticalStrikeByViewArea;
            if (this.BelongedFaction != null)
            {
                this.antiCriticalStrikeChance += this.BelongedFaction.IncrementOfAntiCriticalStrikeChance;
                if (this.CombatMethodApplied)
                {
                    switch (this.Army.Kind.Type)
                    {
                        case MilitaryType.Infantry:
                            this.antiCriticalStrikeChance += this.BelongedFaction.AntiCriticalStrikeChanceIncrementWhileCombatMethodOfBubing;
                            break;

                        case MilitaryType.Crossbow:
                            this.antiCriticalStrikeChance += this.BelongedFaction.AntiCriticalStrikeChanceIncrementWhileCombatMethodOfNubing;
                            break;

                        case MilitaryType.Cavalry:
                            this.antiCriticalStrikeChance += this.BelongedFaction.AntiCriticalStrikeChanceIncrementWhileCombatMethodOfQibing;
                            break;

                        case MilitaryType.Navy:
                            this.antiCriticalStrikeChance += this.BelongedFaction.AntiCriticalStrikeChanceIncrementWhileCombatMethodOfShuijun;
                            break;

                        case MilitaryType.SiegeEquipment:
                            this.antiCriticalStrikeChance += this.BelongedFaction.AntiCriticalStrikeChanceIncrementWhileCombatMethodOfQixie;
                            break;
                    }
                }
                this.antiCriticalStrikeChance += this.BelongedFaction.AntiCriticalOfMillitaryType[(int)this.Army.Kind.Type];
            }
        }

        private void RefreshAntiStratagemChanceIncrement()
        {
            this.antiStratagemChanceIncrement = this.ChanceDecrementOfStratagem;
            this.antiStratagemChanceIncrement += this.ChanceDecrementOfStratagemByViewArea;
            if (this.BelongedFaction != null)
            {
                this.antiStratagemChanceIncrement += this.BelongedFaction.IncrementOfResistStratagemChance;
                this.antiStratagemChanceIncrement += this.BelongedFaction.AntiStratagemOfMillitaryType[(int)this.Army.Kind.Type];
                if (!Session.Current.Scenario.IsPlayer(this.BelongedFaction))
                {
                    this.antiStratagemChanceIncrement += Session.Parameters.AIAntiStratagem;
                }
            }
        }

        private void RefreshAvoidSurroundedChance()
        {
            this.avoidSurroundedChance = this.IncrementOfAvoidSurroundedChance;
            if (this.BelongedFaction != null && !Session.Current.Scenario.IsPlayer(this.BelongedFaction))
            {
                this.avoidSurroundedChance += Session.Parameters.AIAntiSurround;
            }
        }

        private void RefreshChaosAfterCriticalStrikeChance()
        {
            this.chaosAfterCriticalStrikeChance = this.ChanceIncrementOfChaosAfterCriticalStrike;
        }

        private void RefreshChaosAfterStratagemSuccessChance()
        {
            this.chaosAfterStratagemSuccessChance = this.ChanceIncrementOfChaosAfterStratagem;
        }

        private void RefreshChaosAfterSurroundAttackChance()
        {
            this.chaosAfterSurroundAttackChance = this.IncrementOfChaosAfterSurroundAttackChance;
        }

        private void RefreshCriticalStrikeChance()
        {
            this.criticalStrikeChance = SquareChance(this.TroopStrength, 0x3e8) + this.Leader.Braveness;
            this.criticalStrikeChance += this.ChanceIncrementOfCriticalStrike;
            this.criticalStrikeChance += this.ChanceIncrementOfCriticalStrikeByViewArea;
            this.criticalStrikeChance += this.CriticalChanceIncrementOfTerrain;
            if (this.BelongedFaction != null)
            {
                this.criticalStrikeChance += this.BelongedFaction.IncrementOfCriticalStrikeChance;
                if (this.CombatMethodApplied)
                {
                    switch (this.Army.Kind.Type)
                    {
                        case MilitaryType.Infantry:
                            this.criticalStrikeChance += this.BelongedFaction.CriticalStrikeChanceIncrementWhileCombatMethodOfBubing;
                            break;

                        case MilitaryType.Crossbow:
                            this.criticalStrikeChance += this.BelongedFaction.CriticalStrikeChanceIncrementWhileCombatMethodOfNubing;
                            break;

                        case MilitaryType.Cavalry:
                            this.criticalStrikeChance += this.BelongedFaction.CriticalStrikeChanceIncrementWhileCombatMethodOfQibing;
                            break;

                        case MilitaryType.Navy:
                            this.criticalStrikeChance += this.BelongedFaction.CriticalStrikeChanceIncrementWhileCombatMethodOfShuijun;
                            break;

                        case MilitaryType.SiegeEquipment:
                            this.criticalStrikeChance += this.BelongedFaction.CriticalStrikeChanceIncrementWhileCombatMethodOfQixie;
                            break;
                    }
                }
                this.criticalStrikeChance += this.BelongedFaction.CriticalOfMillitaryType[(int)this.Army.Kind.Type];
            }
        }

        public void RefreshDataOfAreaInfluence()
        {
            this.RefreshOffence();
            this.RefreshDefence();
            this.RefreshCriticalStrikeChance();
            this.RefreshAntiCriticalStrikeChance();
            this.RefreshStratagemChanceIncrement();
            this.RefreshAntiStratagemChanceIncrement();
        }

        /// <summary>
        /// 防御叠乘收敛：个人特技/光环 + 战法临时增防 + 城池据守 + 爆发状态连乘超过 ×2.2 后按 45% 边际收敛，封顶 ×3.5，
        /// 保留防御名将（如坚垒/守城）肉度特色同时杜绝后期上万防刮痧铁乌龟。
        /// </summary>
        private float GetEffectiveDefenceBurstMultiplier(out float rawBurstMult, out float archDefMult)
        {
            float baseRate = Math.Max(0.1f, this.RateOfDefence + this.DefenceRateIncrementByViewArea + this.DefenceRateDecrementByViewArea);
            float tempRate = Math.Max(1f, this.TempRateOfDefence);
            archDefMult = 1f;
            if (this.MultipleOfDefenceOnArchitecture > 1f)
            {
                Architecture architectureByPositionNoCheck = Session.Current.Scenario.GetArchitectureByPositionNoCheck(this.Position);
                if (architectureByPositionNoCheck != null && architectureByPositionNoCheck.Endurance > 0)
                {
                    archDefMult = this.MultipleOfDefenceOnArchitecture;
                }
            }
            float outburst = Math.Max(1, this.OutburstDefenceMultiple);
            rawBurstMult = baseRate * tempRate * archDefMult * outburst;
            if (rawBurstMult <= 2.2f) return rawBurstMult;
            return Math.Min(3.5f, 2.2f + (rawBurstMult - 2.2f) * 0.45f);
        }

        /// <summary>
        /// 战场核心主帅光环（实时战局计算）：
        /// 仅当本势力君主、高阶官职（≥5阶实职官位）或 2~3 阶地方实权主官（太守/州牧/刺史/都督）亲自作为主将带队，
        /// 且未陷入混乱、处于本队可见视野范围（ViewArea，含地形遮挡）内时，为周围友军提供攻防加成（主帅自身部队不吃自身光环）；
        /// 单战场只取最高 1 位主帅，不重复叠加。数值严格按主帅属性超出普通线(55)部分结算。
        /// </summary>
        private float GetBattlefieldCommanderAura(bool isOffence, out string commanderLabel)
        {
            commanderLabel = null;
            if (this.BelongedFaction == null || this.BelongedFaction.Troops.Count <= 1) return 0f;

            int viewRadius = this.Army?.Kind != null ? this.ViewRadius : 0;
            if (viewRadius <= 0) return 0f;

            float bestBonus = 0f;
            Person factionLeader = this.BelongedFaction.Leader;
            bool obliqueView = this.ObliqueView;
            GameArea myViewArea = null;

            foreach (Troop candTroop in this.BelongedFaction.Troops)
            {
                if (candTroop == null || candTroop == this || candTroop.Destroyed || candTroop.BelongedFaction != this.BelongedFaction) continue;
                if (candTroop.Status == TroopStatus.Chaos) continue;

                Person cmd = candTroop.Leader;
                if (cmd == null || !cmd.Alive || cmd.Status == PersonStatus.Captive) continue;

                // 范围判定：仅限其他友军主帅且处于本队可见视野范围内（先做 O(1) 视野半径粗筛，再校验地形遮挡）
                int dx = Math.Abs(this.Position.X - candTroop.Position.X);
                int dy = Math.Abs(this.Position.Y - candTroop.Position.Y);
                if (dx > viewRadius || dy > viewRadius || (!obliqueView && dx + dy > viewRadius)) continue;

                myViewArea ??= this.ViewArea;
                if (myViewArea == null || !myViewArea.HasPoint(candTroop.Position)) continue;

                float rankWeight = 0f;
                string roleTitle = null;

                if (cmd == factionLeader)
                {
                    rankWeight = 1.00f;
                    roleTitle = $"君主{cmd.Name}";
                }
                else
                {
                    // 1. 检视最高实职官位品阶（5~6阶中高级将官 0.65x，7~9阶大将军/四方/三公 0.90x）
                    Title highestOfficial = null;
                    foreach (var title in cmd.Titles)
                    {
                        if (title != null && title.IsOfficialPost && (highestOfficial == null || title.Level > highestOfficial.Level))
                        {
                            highestOfficial = title;
                        }
                    }
                    if (highestOfficial != null)
                    {
                        if (highestOfficial.Level >= 7)
                        {
                            rankWeight = 0.90f;
                            roleTitle = $"{highestOfficial.Name}{cmd.Name}";
                        }
                        else if (highestOfficial.Level >= 5)
                        {
                            rankWeight = 0.65f;
                            roleTitle = $"{highestOfficial.Name}{cmd.Name}";
                        }
                    }

                    // 2. 检视实权地方主官（3阶州牧/刺史/都督 0.85x，2阶太守 0.60x），与实职官位取高者
                    foreach (var arch in this.BelongedFaction.Architectures)
                    {
                        if (arch != null && arch.MayorID == cmd.ID)
                        {
                            int tier = arch.OfficeTier;
                            float localWeight = tier >= 3 ? 0.85f : (tier == 2 ? 0.60f : 0f);
                            if (localWeight > rankWeight)
                            {
                                rankWeight = localWeight;
                                roleTitle = $"{arch.GovernorOfficeTitle}{cmd.Name}";
                            }
                            break;
                        }
                    }
                }

                if (rankWeight <= 0f) continue;

                float rawBonus = isOffence
                    ? Math.Max(0f, (cmd.Strength - 55) * 0.0018f + (cmd.Braveness - 3) * 0.006f) * rankWeight
                    : Math.Max(0f, (cmd.Command - 55) * 0.0018f + (cmd.Calmness - 3) * 0.006f) * rankWeight;
                float clamped = Math.Clamp(rawBonus, 0f, 0.12f);

                if (clamped > bestBonus + 0.0005f)
                {
                    bestBonus = clamped;
                    commanderLabel = roleTitle;
                }
            }

            return bestBonus;
        }

        /// <summary>
        /// 综合光环加法池：将地区核心城、主副将亲密、战场核心主帅、本城主官亲征、武佐守城整训改为同一池加法汇总，
        /// 超过 +35% 后按 50% 边际收敛、封顶 +50%（负向下限 -30%），避免零散小光环连乘滚雪球。
        /// </summary>
        private float GetMiscAuraMultiplier(bool isOffence, List<CombatStatBreakdownItem> auraItems, out float rawDelta)
        {
            rawDelta = 0f;

            var regionCore = this.StartingArchitecture?.LocationState?.LinkedRegion?.RegionCore;
            if (regionCore != null && regionCore.RegionCoreEffectAvail())
            {
                if (regionCore.IsFriendlyWithoutTruce(this.BelongedFaction))
                {
                    rawDelta += 0.10f;
                    auraItems?.Add(new CombatStatBreakdownItem($"地区核心城（{regionCore.Name}）", "+10%", 1, CombatStatBreakdownRowKind.SubItem));
                }
                else if (regionCore.IsHostile(this.BelongedFaction))
                {
                    rawDelta -= 0.10f;
                    auraItems?.Add(new CombatStatBreakdownItem($"地区核心城（{regionCore.Name}·敌）", "-10%", -1, CombatStatBreakdownRowKind.SubItem));
                }
            }

            if (this.Persons.Count > 1 && this.Leader != null)
            {
                int maxRelation = 0;
                int minRelation = 0;
                Person bestRelPerson = null;
                Person worstRelPerson = null;
                foreach (Person p in this.Persons)
                {
                    if (p == this.Leader) continue;
                    int thisRelation = p.GetRelation(this.Leader) + this.Leader.GetRelation(p);
                    if (thisRelation > maxRelation)
                    {
                        maxRelation = thisRelation;
                        bestRelPerson = p;
                    }
                    if (thisRelation < minRelation)
                    {
                        minRelation = thisRelation;
                        worstRelPerson = p;
                    }
                }
                int rel = Math.Max(-5000, Math.Min(5000, maxRelation + minRelation * 4));
                if (rel != 0)
                {
                    float relDelta = rel / 25000.0f;
                    rawDelta += relDelta;
                    int pct = (int)Math.Round(relDelta * 100f);
                    if (pct != 0 && auraItems != null)
                    {
                        Person keyPerson = rel > 0 ? bestRelPerson : worstRelPerson;
                        string who = keyPerson != null ? $"（{keyPerson.Name}）" : "";
                        string sign = pct > 0 ? $"+{pct}%" : $"{pct}%";
                        auraItems.Add(new CombatStatBreakdownItem($"同队将领亲密{who}", sign, pct > 0 ? 1 : -1, CombatStatBreakdownRowKind.SubItem));
                    }
                }
            }

            // 战场核心主帅光环（仅来自周围可见友军主帅）与本城主官亲征（自身主场加成）分别结算
            float cmdDelta = GetBattlefieldCommanderAura(isOffence, out string cmdLabel);
            float officeDelta = GetCityOfficeCombatMultiplier(isOffence, out string officeAuraLabel) - 1f;

            if (cmdDelta > 0.005f)
            {
                rawDelta += cmdDelta;
                int pct = (int)Math.Round(cmdDelta * 100f);
                if (pct > 0 && auraItems != null)
                {
                    string who = !string.IsNullOrEmpty(cmdLabel) ? $"（{cmdLabel}）" : "";
                    auraItems.Add(new CombatStatBreakdownItem($"战场主帅光环{who}", $"+{pct}%", 1, CombatStatBreakdownRowKind.SubItem));
                }
            }

            if (officeDelta > 0.005f)
            {
                rawDelta += officeDelta;
                int pct = (int)Math.Round(officeDelta * 100f);
                if (pct > 0 && auraItems != null)
                {
                    string label = string.IsNullOrEmpty(officeAuraLabel) ? "本城主官" : officeAuraLabel.Replace("亲征光环", "");
                    auraItems.Add(new CombatStatBreakdownItem($"本城主官亲征（{label}）", $"+{pct}%", 1, CombatStatBreakdownRowKind.SubItem));
                }
            }

            if (!isOffence && this.StartingArchitecture != null && this.StartingArchitecture.ViewArea.HasPoint(this.Position))
            {
                float milDepDelta = this.StartingArchitecture.GetMilitaryDeputyHomeDefenceAura();
                if (milDepDelta > 0.005f)
                {
                    rawDelta += milDepDelta;
                    int pct = (int)Math.Round(milDepDelta * 100f);
                    if (pct > 0 && auraItems != null)
                    {
                        auraItems.Add(new CombatStatBreakdownItem($"本城守城整训（{this.StartingArchitecture.MilitaryDeputyOfficeTitle}）", $"+{pct}%", 1, CombatStatBreakdownRowKind.SubItem));
                    }
                }
            }

            float effDelta = rawDelta > 0.35f
                ? Math.Min(0.50f, 0.35f + (rawDelta - 0.35f) * 0.50f)
                : Math.Max(-0.30f, rawDelta);
            return 1f + effDelta;
        }

        /// <summary>
        /// 逐条追踪当前部队中实际生效的攻防百分比词条及其精确数值（技能/称号/特技/宝物），供明细浮层逐行展示
        /// </summary>
        private List<(string Label, float Delta)> GetDetailedCombatRateEntries(bool isOffence)
        {
            var entries = new List<(string Label, float Delta)>();
            int posKind = isOffence ? 410 : 420;
            int negKind = isOffence ? 415 : 425;

            float SumActiveRateDelta(IEnumerable<Influence> influences, Person person)
            {
                bool hasExclusive = false;
                bool exclusivePassed = false;
                float sum = 0f;
                foreach (var inf in influences)
                {
                    if (inf.Type != InfluenceType.Prerequisite && inf.Type != InfluenceType.Exclusive)
                    {
                        if (!hasExclusive || exclusivePassed)
                        {
                            if (inf.KindId == posKind) sum += inf.GetFloatParam();
                            else if (inf.KindId == negKind) sum -= inf.GetFloatParam();
                        }
                        continue;
                    }
                    if (!hasExclusive && inf.Type == InfluenceType.Exclusive)
                    {
                        hasExclusive = true;
                    }
                    if (inf.IsVaild(person))
                    {
                        if (inf.Type == InfluenceType.Exclusive)
                        {
                            exclusivePassed = true;
                        }
                    }
                    else if (inf.Type == InfluenceType.Prerequisite)
                    {
                        return 0f;
                    }
                }
                return sum;
            }

            foreach (Person p in this.Persons)
            {
                if (p == null) continue;
                string ownerSuffix = (this.Persons.Count > 1 && p != this.Leader) ? $"（{p.Name}）" : "";

                foreach (var sk in p.Skills.Values)
                {
                    if (sk == null) continue;
                    float delta = SumActiveRateDelta(sk.Influences.Values, p);
                    if (Math.Abs(delta) > 0.001f)
                    {
                        entries.Add(($"技能「{sk.Name}」{ownerSuffix}", delta));
                    }
                }
                foreach (var title in p.Titles)
                {
                    if (title == null) continue;
                    float delta = SumActiveRateDelta(title.Influences.Values, p);
                    if (Math.Abs(delta) > 0.001f)
                    {
                        entries.Add(($"称号「{title.Name}」{ownerSuffix}", delta));
                    }
                }
                foreach (var stunt in p.Stunts.Values)
                {
                    if (stunt == null) continue;
                    float delta = SumActiveRateDelta(stunt.Influences.Values, p);
                    if (Math.Abs(delta) > 0.001f)
                    {
                        entries.Add(($"特技「{stunt.Name}」{ownerSuffix}", delta));
                    }
                }
                foreach (var tr in p.Treasures)
                {
                    if (tr == null) continue;
                    float delta = SumActiveRateDelta(tr.Influences.Values, p);
                    if (Math.Abs(delta) > 0.001f)
                    {
                        entries.Add(($"宝物「{tr.Name}」{ownerSuffix}", delta));
                    }
                }
            }
            return entries;
        }

        public void RefreshDefence()
        {
            this.defence = this.Army.Defence;
            this.defence += this.TechnologyIncrement;
            int cmdMoraleScore = (int)Math.Round(this.TroopCommand * 1.3f + this.Morale * 0.7f);
            this.defence = (this.defence * SquareChance(cmdMoraleScore, 100)) / 400;
            float effectiveDefBurst = GetEffectiveDefenceBurstMultiplier(out _, out _);
            this.defence = (int)(this.defence * effectiveDefBurst);
            this.defence = (int)(this.defence * this.terrainRate);
            if (this.Army.Quantity < this.Army.Kind.MinScale)
            {
                this.defence = (this.defence * this.Army.Quantity) / this.Army.Kind.MinScale;
            }
            if (!((this.Status != TroopStatus.Chaos) || this.DefenceNoChangeOnChaos))
            {
                this.defence = (int)(this.defence * 0.8f);
            }
            if (this.IsConstructing)
            {
                this.defence = Math.Max(1, (int)(this.defence * EngineerBlueprint.ConstructingDefenceRate));
            }

            if (this.Leader != null && this.Leader.Reputation >= 100)
            {
                this.defence = (int)(this.defence * (1 + (Math.Log10(Math.Max(1,this.Leader.Reputation) / 100) * IncrementDefenceRate))); //名声加防御改用Log函数
            }

            if (this.BelongedFaction != null)
            {
                if (this.CombatMethodApplied)
                {
                    switch (this.Army.Kind.Type)
                    {
                        case MilitaryType.Infantry:
                            this.defence = (int)(this.defence * (1f + this.BelongedFaction.DefenceRateWhileCombatMethodOfBubing));
                            break;

                        case MilitaryType.Crossbow:
                            this.defence = (int)(this.defence * (1f + this.BelongedFaction.DefenceRateWhileCombatMethodOfNubing));
                            break;

                        case MilitaryType.Cavalry:
                            this.defence = (int)(this.defence * (1f + this.BelongedFaction.DefenceRateWhileCombatMethodOfQibing));
                            break;

                        case MilitaryType.Navy:
                            this.defence = (int)(this.defence * (1f + this.BelongedFaction.DefenceRateWhileCombatMethodOfShuijun));
                            break;

                        case MilitaryType.SiegeEquipment:
                            this.defence = (int)(this.defence * (1f + this.BelongedFaction.DefenceRateWhileCombatMethodOfQixie));
                            break;
                    }
                }
                switch (this.Army.Kind.Type)
                {
                    case MilitaryType.Infantry:
                        this.defence = (int)(this.defence * (1f + this.BelongedFaction.DefenceRateOfBubing));
                        if (this.StartingArchitecture != null)
                        {
                            this.defence = (int)(this.defence * (1f + this.StartingArchitecture.RateIncrementOfNewBubingTroopDefence));
                        }
                        break;

                    case MilitaryType.Crossbow:
                        this.defence = (int)(this.defence * (1f + this.BelongedFaction.DefenceRateOfNubing));
                        if (this.StartingArchitecture != null)
                        {
                            this.defence = (int)(this.defence * (1f + this.StartingArchitecture.RateIncrementOfNewNubingTroopDefence));
                        }
                        break;

                    case MilitaryType.Cavalry:
                        this.defence = (int)(this.defence * (1f + this.BelongedFaction.DefenceRateOfQibing));
                        if (this.StartingArchitecture != null)
                        {
                            this.defence = (int)(this.defence * (1f + this.StartingArchitecture.RateIncrementOfNewQibingTroopDefence));
                        }
                        break;

                    case MilitaryType.Navy:
                        this.defence = (int)(this.defence * (1f + this.BelongedFaction.DefenceRateOfShuijun));
                        if (this.StartingArchitecture != null)
                        {
                            this.defence = (int)(this.defence * (1f + this.StartingArchitecture.RateIncrementOfNewShuijunTroopDefence));
                        }
                        break;

                    case MilitaryType.SiegeEquipment:
                        this.defence = (int)(this.defence * (1f + this.BelongedFaction.DefenceRateOfQixie));
                        if (this.StartingArchitecture != null)
                        {
                            this.defence = (int)(this.defence * (1f + this.StartingArchitecture.RateIncrementOfNewQixieTroopDefence));
                        }
                        break;
                }
            }
            if (!Session.Current.Scenario.IsPlayer(this.BelongedFaction))
            {
                this.defence = (int)(this.defence * Session.Parameters.AITroopDefenceRate);
            }

            if (this.defence <= 0)
            {
                this.defence = 1;
            }
        }

        private float GetEffectiveOffenceBurstMultiplier(out float rawBurstMult)
        {
            float baseRate = Math.Max(0.1f, this.RateOfOffence + this.OffenceRateIncrementByViewArea + this.OffenceRateDecrementByViewArea);
            float tempRate = Math.Max(1f, this.TempRateOfOffence);
            float outburst = Math.Max(1, this.OutburstOffenceMultiple);
            rawBurstMult = baseRate * tempRate * outburst;
            if (rawBurstMult <= 2.0f) return rawBurstMult;
            // 战法/特技/爆发叠加超过 ×2.0 后按 45% 边际收敛，封顶 ×3.2，保留猛将威慑同时杜绝十倍秒杀
            return Math.Min(3.2f, 2.0f + (rawBurstMult - 2.0f) * 0.45f);
        }

        public void RefreshOffence()
        {
            this.offence = this.Army.Offence;
            this.offence += this.TechnologyIncrement;
            double combatStat = (1 - Session.GlobalVariables.LeadershipOffenceRate) * this.TroopStrength + Session.GlobalVariables.LeadershipOffenceRate * this.TroopCommand;
            int offMoraleScore = (int)Math.Round(combatStat * 1.3 + this.Morale * 0.7);
            this.offence = (this.offence * SquareChance(offMoraleScore, 100)) / 400;
            float effectiveBurst = GetEffectiveOffenceBurstMultiplier(out _);
            this.offence = (int)(this.offence * effectiveBurst);
            this.offence = (int)(this.offence * this.terrainRate);
            if (this.Army.Quantity < this.Army.Kind.MinScale)
            {
                this.offence = (this.offence * this.Army.Quantity) / this.Army.Kind.MinScale;
            }
            if (this.Status == TroopStatus.Chaos)
            {
                this.offence = (int)(this.offence * 0.5f);
            }

            if (this.Leader != null && this.Leader.Reputation >= 100)
            {
                this.offence = (int)(this.offence * (1 + (Math.Log10(Math.Max (1,this.Leader.Reputation) / 100) * IncrementOffenceRate)));  //名声加攻击改用Log函数
            }
            if (this.BelongedFaction != null)
            {
                if (this.CombatMethodApplied)
                {
                    switch (this.Army.Kind.Type)
                    {
                        case MilitaryType.Infantry:
                            this.offence = (int)(this.offence * (1f + this.BelongedFaction.OffenceRateWhileCombatMethodOfBubing));
                            break;

                        case MilitaryType.Crossbow:
                            this.offence = (int)(this.offence * (1f + this.BelongedFaction.OffenceRateWhileCombatMethodOfNubing));
                            break;

                        case MilitaryType.Cavalry:
                            this.offence = (int)(this.offence * (1f + this.BelongedFaction.OffenceRateWhileCombatMethodOfQibing));
                            break;

                        case MilitaryType.Navy:
                            this.offence = (int)(this.offence * (1f + this.BelongedFaction.OffenceRateWhileCombatMethodOfShuijun));
                            break;

                        case MilitaryType.SiegeEquipment:
                            this.offence = (int)(this.offence * (1f + this.BelongedFaction.OffenceRateWhileCombatMethodOfQixie));
                            break;
                    }
                }
                switch (this.Army.Kind.Type)
                {
                    case MilitaryType.Infantry:
                        this.offence = (int)(this.offence * (1f + this.BelongedFaction.OffenceRateOfBubing));
                        if (this.StartingArchitecture != null)
                        {
                            this.offence = (int)(this.offence * (1f + this.StartingArchitecture.RateIncrementOfNewBubingTroopOffence));
                        }
                        break;

                    case MilitaryType.Crossbow:
                        this.offence = (int)(this.offence * (1f + this.BelongedFaction.OffenceRateOfNubing));
                        if (this.StartingArchitecture != null)
                        {
                            this.offence = (int)(this.offence * (1f + this.StartingArchitecture.RateIncrementOfNewNubingTroopOffence));
                        }
                        break;

                    case MilitaryType.Cavalry:
                        this.offence = (int)(this.offence * (1f + this.BelongedFaction.OffenceRateOfQibing));
                        if (this.StartingArchitecture != null)
                        {
                            this.offence = (int)(this.offence * (1f + this.StartingArchitecture.RateIncrementOfNewQibingTroopOffence));
                        }
                        break;

                    case MilitaryType.Navy:
                        this.offence = (int)(this.offence * (1f + this.BelongedFaction.OffenceRateOfShuijun));
                        if (this.StartingArchitecture != null)
                        {
                            this.offence = (int)(this.offence * (1f + this.StartingArchitecture.RateIncrementOfNewShuijunTroopOffence));
                        }
                        break;

                    case MilitaryType.SiegeEquipment:
                        this.offence = (int)(this.offence * (1f + this.BelongedFaction.OffenceRateOfQixie));
                        if (this.StartingArchitecture != null)
                        {
                            this.offence = (int)(this.offence * (1f + this.StartingArchitecture.RateIncrementOfNewQixieTroopOffence));
                        }
                        break;
                }
            }
            if (!Session.Current.Scenario.IsPlayer(this.BelongedFaction))
            {
                this.offence = (int)(this.offence * Session.Parameters.AITroopOffenceRate);
            }

            if (this.offence <= 0)
            {
                this.offence = 1;
            }
        }

        public enum CombatStatBreakdownRowKind
        {
            Normal = 0,
            Section = 1,
            SubItem = 2
        }

        public readonly struct CombatStatBreakdownItem
        {
            public readonly string Label;
            public readonly string Value;
            public readonly int Tone; // 1 正向 / 0 中性 / -1 负向
            public readonly CombatStatBreakdownRowKind Kind;

            public CombatStatBreakdownItem(string label, string value, int tone = 0, CombatStatBreakdownRowKind kind = CombatStatBreakdownRowKind.Normal)
            {
                Label = label;
                Value = value;
                Tone = tone;
                Kind = kind;
            }
        }

        /// <summary>
        /// 实时按 4 个清晰分组拆解部队攻防来源（基础面板 / 个人与战法增幅 / 战场与军制 / 指挥与协同），
        /// 组标题直接给总倍率或总加成，子项缩进列明细，避免重复混搭统计。
        /// </summary>
        public List<CombatStatBreakdownItem> GetCombatStatBreakdown(bool isOffence)
        {
            var items = new List<CombatStatBreakdownItem>();
            if (this.Army?.Kind == null) return items;

            var kind = this.Army.Kind;

            // === 分组 1：基础 ===
            items.Add(new CombatStatBreakdownItem("基础", "", 0, CombatStatBreakdownRowKind.Section));
            int scales = this.Army.Scales;
            int baseStat = isOffence ? kind.Offence : kind.Defence;
            int perScale = isOffence ? kind.OffencePerScale : kind.DefencePerScale;
            int perExp = isOffence ? kind.OffencePer100Experience : kind.DefencePer100Experience;
            int scaleBonus = perScale * scales;
            int expBonus = (int)(perExp * (Math.Sqrt(this.Army.Experience) / 10.0));
            int armyStat = isOffence ? this.Army.Offence : this.Army.Defence;
            items.Add(new CombatStatBreakdownItem("兵种基础", $"{armyStat} (基{baseStat}+编{scaleBonus}+经{expBonus})"));

            if (this.TechnologyIncrement > 0)
            {
                items.Add(new CombatStatBreakdownItem("出发城技术", $"+{this.TechnologyIncrement}", 1));
            }

            if (isOffence)
            {
                double combatStat = (1 - Session.GlobalVariables.LeadershipOffenceRate) * this.TroopStrength + Session.GlobalVariables.LeadershipOffenceRate * this.TroopCommand;
                int score = (int)Math.Round(combatStat * 1.3 + this.Morale * 0.7);
                double mult = SquareChance(score, 100) / 400.0;
                items.Add(new CombatStatBreakdownItem("统武与士气", $"×{mult:0.00} (统{TroopCommand}/武{TroopStrength}/士{Morale})", mult >= 0.9 ? 1 : (mult < 0.7 ? -1 : 0)));
            }
            else
            {
                int score = (int)Math.Round(this.TroopCommand * 1.3f + this.Morale * 0.7f);
                double mult = SquareChance(score, 100) / 400.0;
                items.Add(new CombatStatBreakdownItem("将略与士气", $"×{mult:0.00} (统{TroopCommand}/士{Morale})", mult >= 0.9 ? 1 : (mult < 0.7 ? -1 : 0)));
            }

            if (this.Army.Quantity < kind.MinScale)
            {
                float ratio = (float)this.Army.Quantity / Math.Max(1, kind.MinScale);
                items.Add(new CombatStatBreakdownItem("残编折减", $"×{ratio:0.00} (不足1编)", -1));
            }

            // === 分组 2：个人与战法增幅（组标题给最终生效倍率，子项逐条拆明细）===
            var personalSubItems = new List<CombatStatBreakdownItem>();
            float personalRate = isOffence ? this.RateOfOffence : this.RateOfDefence;
            var rateEntries = GetDetailedCombatRateEntries(isOffence);
            float trackedRateSum = 0f;
            foreach (var (label, delta) in rateEntries)
            {
                trackedRateSum += delta;
                int pct = (int)Math.Round(delta * 100f);
                if (pct != 0)
                {
                    personalSubItems.Add(new CombatStatBreakdownItem(label, pct > 0 ? $"+{pct}%" : $"{pct}%", pct > 0 ? 1 : -1, CombatStatBreakdownRowKind.SubItem));
                }
            }
            float residualRate = (personalRate - 1f) - trackedRateSum;
            if (Math.Abs(residualRate) > 0.005f)
            {
                int pct = (int)Math.Round(residualRate * 100f);
                if (pct != 0)
                {
                    personalSubItems.Add(new CombatStatBreakdownItem("城池驻防增幅", pct > 0 ? $"+{pct}%" : $"{pct}%", pct > 0 ? 1 : -1, CombatStatBreakdownRowKind.SubItem));
                }
            }

            float viewInc = isOffence ? this.OffenceRateIncrementByViewArea : this.DefenceRateIncrementByViewArea;
            if (viewInc > 0.005f)
            {
                int pct = (int)Math.Round(viewInc * 100f);
                personalSubItems.Add(new CombatStatBreakdownItem("友军视野支援", $"+{pct}%", 1, CombatStatBreakdownRowKind.SubItem));
            }
            float viewDec = isOffence ? this.OffenceRateDecrementByViewArea : this.DefenceRateDecrementByViewArea;
            if (viewDec < -0.005f)
            {
                int pct = (int)Math.Round(viewDec * 100f);
                personalSubItems.Add(new CombatStatBreakdownItem("敌军视野压制", $"{pct}%", -1, CombatStatBreakdownRowKind.SubItem));
            }

            float rawBurst, effBurst;
            if (isOffence)
            {
                effBurst = GetEffectiveOffenceBurstMultiplier(out rawBurst);
            }
            else
            {
                effBurst = GetEffectiveDefenceBurstMultiplier(out rawBurst, out float archDefMult);
                if (archDefMult > 1.005f)
                {
                    personalSubItems.Add(new CombatStatBreakdownItem("城池据守", $"×{archDefMult:0.00}", 1, CombatStatBreakdownRowKind.SubItem));
                }
            }

            float tempRate = isOffence ? Math.Max(1f, this.TempRateOfOffence) : Math.Max(1f, this.TempRateOfDefence);
            if (tempRate > 1.005f)
            {
                int pct = (int)Math.Round((tempRate - 1f) * 100f);
                personalSubItems.Add(new CombatStatBreakdownItem("战法临时增幅", $"+{pct}%", 1, CombatStatBreakdownRowKind.SubItem));
            }

            int outburst = isOffence ? this.OutburstOffenceMultiple : this.OutburstDefenceMultiple;
            if (outburst > 1)
            {
                personalSubItems.Add(new CombatStatBreakdownItem("爆发状态", $"×{outburst}", 1, CombatStatBreakdownRowKind.SubItem));
            }

            if (personalSubItems.Count > 0)
            {
                string burstHeaderVal = rawBurst > effBurst + 0.02f
                    ? $"×{rawBurst:0.00}→×{effBurst:0.00}"
                    : $"×{effBurst:0.00}";
                items.Add(new CombatStatBreakdownItem("个人与战法增幅", burstHeaderVal, effBurst >= 1f ? 1 : -1, CombatStatBreakdownRowKind.Section));
                items.AddRange(personalSubItems);
            }

            // === 分组 3：战场与军制（环境、状态、科技、设施、AI难度、疲劳）===
            var envItems = new List<CombatStatBreakdownItem>();

            if (Math.Abs(this.terrainRate - 1f) > 0.005f)
            {
                envItems.Add(new CombatStatBreakdownItem("地形适应", FormatMultPercent(this.terrainRate), this.terrainRate > 1f ? 1 : -1));
            }

            if (this.Status == TroopStatus.Chaos)
            {
                if (isOffence)
                {
                    envItems.Add(new CombatStatBreakdownItem("混乱状态", "-50% (无法行动/反击)", -1));
                }
                else if (!this.DefenceNoChangeOnChaos)
                {
                    envItems.Add(new CombatStatBreakdownItem("混乱状态", "-20% (×0.80)", -1));
                }
            }

            if (!isOffence && this.IsConstructing)
            {
                envItems.Add(new CombatStatBreakdownItem("筑城作业", FormatMultPercent(EngineerBlueprint.ConstructingDefenceRate), -1));
            }

            if (this.Leader != null && this.Leader.Reputation >= 100)
            {
                float repRate = isOffence ? this.IncrementOffenceRate : this.IncrementDefenceRate;
                if (repRate > 0f)
                {
                    double mult = 1.0 + Math.Log10(Math.Max(1, this.Leader.Reputation) / 100.0) * repRate;
                    if (mult > 1.005)
                    {
                        envItems.Add(new CombatStatBreakdownItem("名声威望", FormatMultPercent((float)mult), 1));
                    }
                }
            }

            if (this.BelongedFaction != null)
            {
                float facRate = 0f;
                float facMethodRate = 0f;
                float archRate = 0f;
                switch (kind.Type)
                {
                    case MilitaryType.Infantry:
                        facRate = isOffence ? this.BelongedFaction.OffenceRateOfBubing : this.BelongedFaction.DefenceRateOfBubing;
                        facMethodRate = isOffence ? this.BelongedFaction.OffenceRateWhileCombatMethodOfBubing : this.BelongedFaction.DefenceRateWhileCombatMethodOfBubing;
                        if (this.StartingArchitecture != null) archRate = isOffence ? this.StartingArchitecture.RateIncrementOfNewBubingTroopOffence : this.StartingArchitecture.RateIncrementOfNewBubingTroopDefence;
                        break;
                    case MilitaryType.Crossbow:
                        facRate = isOffence ? this.BelongedFaction.OffenceRateOfNubing : this.BelongedFaction.DefenceRateOfNubing;
                        facMethodRate = isOffence ? this.BelongedFaction.OffenceRateWhileCombatMethodOfNubing : this.BelongedFaction.DefenceRateWhileCombatMethodOfNubing;
                        if (this.StartingArchitecture != null) archRate = isOffence ? this.StartingArchitecture.RateIncrementOfNewNubingTroopOffence : this.StartingArchitecture.RateIncrementOfNewNubingTroopDefence;
                        break;
                    case MilitaryType.Cavalry:
                        facRate = isOffence ? this.BelongedFaction.OffenceRateOfQibing : this.BelongedFaction.DefenceRateOfQibing;
                        facMethodRate = isOffence ? this.BelongedFaction.OffenceRateWhileCombatMethodOfQibing : this.BelongedFaction.DefenceRateWhileCombatMethodOfQibing;
                        if (this.StartingArchitecture != null) archRate = isOffence ? this.StartingArchitecture.RateIncrementOfNewQibingTroopOffence : this.StartingArchitecture.RateIncrementOfNewQibingTroopDefence;
                        break;
                    case MilitaryType.Navy:
                        facRate = isOffence ? this.BelongedFaction.OffenceRateOfShuijun : this.BelongedFaction.DefenceRateOfShuijun;
                        facMethodRate = isOffence ? this.BelongedFaction.OffenceRateWhileCombatMethodOfShuijun : this.BelongedFaction.DefenceRateWhileCombatMethodOfShuijun;
                        if (this.StartingArchitecture != null) archRate = isOffence ? this.StartingArchitecture.RateIncrementOfNewShuijunTroopOffence : this.StartingArchitecture.RateIncrementOfNewShuijunTroopDefence;
                        break;
                    case MilitaryType.SiegeEquipment:
                        facRate = isOffence ? this.BelongedFaction.OffenceRateOfQixie : this.BelongedFaction.DefenceRateOfQixie;
                        facMethodRate = isOffence ? this.BelongedFaction.OffenceRateWhileCombatMethodOfQixie : this.BelongedFaction.DefenceRateWhileCombatMethodOfQixie;
                        if (this.StartingArchitecture != null) archRate = isOffence ? this.StartingArchitecture.RateIncrementOfNewQixieTroopOffence : this.StartingArchitecture.RateIncrementOfNewQixieTroopDefence;
                        break;
                }
                if (Math.Abs(facRate) > 0.005f)
                {
                    envItems.Add(new CombatStatBreakdownItem("势力兵种科技", FormatMultPercent(1f + facRate), facRate > 0 ? 1 : -1));
                }
                if (this.CombatMethodApplied && Math.Abs(facMethodRate) > 0.005f)
                {
                    envItems.Add(new CombatStatBreakdownItem("战法科技增幅", FormatMultPercent(1f + facMethodRate), facMethodRate > 0 ? 1 : -1));
                }
                if (Math.Abs(archRate) > 0.005f)
                {
                    envItems.Add(new CombatStatBreakdownItem("出发城军事设施", FormatMultPercent(1f + archRate), archRate > 0 ? 1 : -1));
                }
                if (!Session.Current.Scenario.IsPlayer(this.BelongedFaction))
                {
                    float aiRate = isOffence ? Session.Parameters.AITroopOffenceRate : Session.Parameters.AITroopDefenceRate;
                    if (Math.Abs(aiRate - 1f) > 0.005f)
                    {
                        envItems.Add(new CombatStatBreakdownItem("AI难度倍率", FormatMultPercent(aiRate), aiRate > 1f ? 1 : -1));
                    }
                }
            }

            if (this.TirednessFactor < 0.995)
            {
                int pct = (int)Math.Round((this.TirednessFactor - 1.0) * 100.0);
                envItems.Add(new CombatStatBreakdownItem("疲劳折减", $"{pct}% (疲劳{this.Tiredness})", -1));
            }

            if (envItems.Count > 0)
            {
                items.Add(new CombatStatBreakdownItem("战场与军制", "", 0, CombatStatBreakdownRowKind.Section));
                items.AddRange(envItems);
            }

            // === 分组 4：指挥与协同（统一加法池，组标题直接给总加成，子项列具体来源）===
            var synergySubItems = new List<CombatStatBreakdownItem>();
            float miscAuraMult = GetMiscAuraMultiplier(isOffence, synergySubItems, out float rawMiscDelta);
            if (synergySubItems.Count > 0)
            {
                int rawPct = (int)Math.Round(rawMiscDelta * 100f);
                int effPct = (int)Math.Round((miscAuraMult - 1f) * 100f);
                string headerVal = rawMiscDelta > 0.355f
                    ? $"+{rawPct}%→+{effPct}% (×{miscAuraMult:0.00})"
                    : FormatMultPercent(miscAuraMult);
                items.Add(new CombatStatBreakdownItem("指挥与协同", headerVal, effPct >= 0 ? 1 : -1, CombatStatBreakdownRowKind.Section));
                items.AddRange(synergySubItems);
            }

            return items;
        }

        private static string FormatMultPercent(float mult)
        {
            int pct = (int)Math.Round((mult - 1f) * 100f);
            return pct >= 0 ? $"+{pct}% (×{mult:0.00})" : $"{pct}% (×{mult:0.00})";
        }

        private void RefreshStratagemChanceIncrement()
        {
            this.stratagemChanceIncrement = this.ChanceIncrementOfStratagem;
            this.stratagemChanceIncrement += this.ChanceIncrementOfStratagemByViewArea;
            if (this.BelongedFaction != null)
            {
                this.stratagemChanceIncrement += this.BelongedFaction.IncrementOfStratagemSuccessChance;
                this.stratagemChanceIncrement += this.BelongedFaction.StratagemOfMillitaryType[(int)this.Army.Kind.Type];
            }
        }

        public void RefreshTerrainRelatedData()
        {
            this.RefreshOffence();
            this.RefreshDefence();
            this.RefreshCriticalStrikeChance();
        }

        public void RefreshTroopAbility()
        {
            this.RefreshTroopStrength();
            this.RefreshTroopCommand();
            this.RefreshTroopIntelligence();
        }

        public void RefreshTroopCommand()
        {
            int leaderCommand = Leader.Command;
            troopCommand = leaderCommand;
            if (PersonCount > 1)
            {
                Person maxCommandPerson = null;
                int maxCommand = int.MinValue;
                foreach (var p in Persons)
                {
                    int cmd = p.Command;
                    if (maxCommandPerson == null || cmd > maxCommand)
                    {
                        maxCommand = cmd;
                        maxCommandPerson = p;
                    }
                }
                if (maxCommandPerson != null && maxCommandPerson != Leader)
                {
                    if (maxCommandPerson.Brothers.Contains(Leader))
                    {
                        troopCommand = maxCommand;
                    }
                    else if (maxCommandPerson.Closes(Leader))
                    {
                        int num = maxCommand - leaderCommand;
                        troopCommand += (int)(num * 0.5f);
                    }
                }
            }
        }

        public void RefreshTroopIntelligence()
        {
            int leaderIntelligence = Leader.Intelligence;
            troopIntelligence = leaderIntelligence;
            if (PersonCount > 1)
            {
                Person maxIntelligencePerson = null;
                int maxIntelligence = int.MinValue;
                foreach (var p in Persons)
                {
                    int intel = p.Intelligence;
                    if (maxIntelligencePerson == null || intel > maxIntelligence)
                    {
                        maxIntelligence = intel;
                        maxIntelligencePerson = p;
                    }
                }
                if (maxIntelligencePerson != null && maxIntelligencePerson != Leader)
                {
                    int num = maxIntelligence - leaderIntelligence;
                    troopIntelligence += (int)(num * Leader.Character.IntelligenceRate);
                }
            }
        }

        public void RefreshTroopStrength()
        {
            int leaderStrength = Leader.Strength;
            troopStrength = leaderStrength;
            if (PersonCount > 1)
            {
                Person maxStrengthPerson = null;
                int maxStrength = int.MinValue;
                foreach (var p in Persons)
                {
                    int str = p.Strength;
                    if (maxStrengthPerson == null || str > maxStrength)
                    {
                        maxStrength = str;
                        maxStrengthPerson = p;
                    }
                }
                if (maxStrengthPerson != null && maxStrengthPerson != Leader)
                {
                    if (maxStrengthPerson.Brothers.Contains(Leader))
                    {
                        troopStrength = maxStrength;
                    }
                    else if (maxStrengthPerson.Closes(Leader))
                    {
                        int num = maxStrength - leaderStrength;
                        troopStrength += (int)(num * 0.5f);
                    }
                }
            }
        }

        public void RefreshViewArchitectureRelatedArea()
        {
            this.FinalizeViewArea();
            this.InitializeViewArea();
        }

        public void RefreshWithPersonList(List<Person> personList)
        {
            personList = personList.ToList();  //调用方常传Persons本身，下面清空时不能一起清掉
            Point position = this.Position;
            Point destination = this.Destination;
            Point realDestination = this.RealDestination;
            Architecture startingArchitecture = this.StartingArchitecture;
            int iD = base.ID;
            Person leader = Leader;
            Stunt currentStunt = this.CurrentStunt;
            int stuntDayLeft = this.StuntDayLeft;
            this.Destroy(false, false);
            this.Destroyed = false;
            this.realDestination = realDestination;
            this.destination = destination;
            this.position = position;
            this.StartingArchitecture = startingArchitecture;
            base.ID = iD;

            // 调用方可能直接传入 Persons，先复制，避免下面 Clear 后列表被清空
            personList = personList.ToList();
            Persons.Clear();
            if (!personList.Contains(leader) && personList.Count > 0)
            {
                personList.Sort((a, b) => b.FightingForce.CompareTo(a.FightingForce));
                Leader = personList[0];
            }

            foreach (var person in personList)
            {
                persons.Add(person);
                person.LocationTroop = this;
            }

            if (currentStunt != null && stuntDayLeft > 0)
            {
                CurrentStunt = currentStunt;
                StuntDayLeft = stuntDayLeft;
            }

            Initialize();
        }

        public static bool ReLaunchFirstPathFinder(Point start, Point end)
        {
            return (GetDistance(start, end) < ((GameObjectConsts.SecondTierSquareSize * GameObjectConsts.LaunchTierFinderDistance) / 2));
        }

        public static bool ReLaunchSecondPathFinder(Point start, Point end)
        {
            return (GetDistance(start, end) < ((GameObjectConsts.ThirdTierSquareSize * GameObjectConsts.LaunchTierFinderDistance) / 2));
        }

        /// <summary>
        /// 被击溃时释放俘虏
        /// </summary>
        private void ReleaseCaptiveBeforeBeRouted()
        {
            if (!HasCaptive()) return;

            var result = new List<Person>();
            foreach (var captive in Captives)
            {
                if (captive.CaptivePerson != null)
                {
                    captive.CaptiveDirectEscape();
                    result.Add(captive.CaptivePerson);
                }

                ExtensionInterface.call("TroopReleaseCaptive", new Object[] { Session.Current.Scenario, this, captive });
            }

            if (result.Count > 0)
            {
                eventManager.Publish(new ReleaseTroopCaptiveEvent(this, result));
            }
        }

        private void RemoveAreaInfluences(Point p)
        {
            Session.Current.Scenario.RemovePositionAreaInfluence(this, p);
        }

        public void ResetAnimationIndex()
        {
            this.currentTroopAnimationIndex = 0;
            this.currentTroopStayIndex = 0;
        }

        private void ResetDirection(Point position)
        {
            int num3;
            int num4;
            int num = position.X - this.Position.X;
            int num2 = position.Y - this.Position.Y;
            if (Math.Abs(num) == Math.Abs(num2))
            {
                if (num == 0)
                {
                    num3 = 0;
                    num4 = 0;
                }
                else
                {
                    num3 = (num > 0) ? 1 : -1;
                    num4 = (num2 > 0) ? 1 : -1;
                }
            }
            else if (Math.Abs(num) > Math.Abs(num2))
            {
                if (num2 == 0)
                {
                    num3 = (num > 0) ? 1 : -1;
                    num4 = 0;
                }
                else if ((Math.Abs(num) / Math.Abs(num2)) < 2)
                {
                    num3 = (num > 0) ? 1 : -1;
                    num4 = (num2 > 0) ? 1 : -1;
                }
                else
                {
                    num3 = (num > 0) ? 1 : -1;
                    num4 = 0;
                }
            }
            else if (num == 0)
            {
                num3 = 0;
                num4 = (num2 > 0) ? 1 : -1;
            }
            else if ((Math.Abs(num2) / Math.Abs(num)) < 2)
            {
                num3 = (num > 0) ? 1 : -1;
                num4 = (num2 > 0) ? 1 : -1;
            }
            else
            {
                num3 = 0;
                num4 = (num2 > 0) ? 1 : -1;
            }
            this.SetDirection(num3, num4);
        }

        private void ResetDirectionArchitecture()
        {
            int num3;
            int num4;
            int num = this.OrientationPosition.X - this.Position.X;
            int num2 = this.OrientationPosition.Y - this.Position.Y;
            if (Math.Abs(num) == Math.Abs(num2))
            {
                if (num == 0)
                {
                    num3 = 0;
                    num4 = 0;
                }
                else
                {
                    num3 = (num > 0) ? 1 : -1;
                    num4 = (num2 > 0) ? 1 : -1;
                }
            }
            else if (Math.Abs(num) > Math.Abs(num2))
            {
                if (num2 == 0)
                {
                    num3 = (num > 0) ? 1 : -1;
                    num4 = 0;
                }
                else if ((Math.Abs(num) / Math.Abs(num2)) < 2)
                {
                    num3 = (num > 0) ? 1 : -1;
                    num4 = (num2 > 0) ? 1 : -1;
                }
                else
                {
                    num3 = (num > 0) ? 1 : -1;
                    num4 = 0;
                }
            }
            else if (num == 0)
            {
                num3 = 0;
                num4 = (num2 > 0) ? 1 : -1;
            }
            else if ((Math.Abs(num2) / Math.Abs(num)) < 2)
            {
                num3 = (num > 0) ? 1 : -1;
                num4 = (num2 > 0) ? 1 : -1;
            }
            else
            {
                num3 = 0;
                num4 = (num2 > 0) ? 1 : -1;
            }
            this.SetDirection(num3, num4);
        }

        private void ResetDirectionTroop(Troop troop)
        {
            if (this != troop)
            {
                int num3;
                int num4;
                int num = troop.Position.X - this.Position.X;
                int num2 = troop.Position.Y - this.Position.Y;
                if (Math.Abs(num) == Math.Abs(num2))
                {
                    if (num == 0)
                    {
                        num3 = 0;
                        num4 = 0;
                    }
                    else
                    {
                        num3 = (num > 0) ? 1 : -1;
                        num4 = (num2 > 0) ? 1 : -1;
                    }
                }
                else if (Math.Abs(num) > Math.Abs(num2))
                {
                    if (num2 == 0)
                    {
                        num3 = (num > 0) ? 1 : -1;
                        num4 = 0;
                    }
                    else if ((Math.Abs(num) / Math.Abs(num2)) < 2)
                    {
                        num3 = (num > 0) ? 1 : -1;
                        num4 = (num2 > 0) ? 1 : -1;
                    }
                    else
                    {
                        num3 = (num > 0) ? 1 : -1;
                        num4 = 0;
                    }
                }
                else if (num == 0)
                {
                    num3 = 0;
                    num4 = (num2 > 0) ? 1 : -1;
                }
                else if ((Math.Abs(num2) / Math.Abs(num)) < 2)
                {
                    num3 = (num > 0) ? 1 : -1;
                    num4 = (num2 > 0) ? 1 : -1;
                }
                else
                {
                    num3 = 0;
                    num4 = (num2 > 0) ? 1 : -1;
                }
                this.SetDirection(num3, num4);
                troop.SetDirection(-num3, -num4);
            }
        }

        public void ResetOutburstParametres()
        {
            this.CurrentOutburstKind = OutburstKind.无;
            this.OutburstOffenceMultiple = 1;
            this.OutburstDefenceMultiple = 1;
            this.OutburstNeverBeIntoChaos = false;
            this.OutburstPreventCriticalStrike = false;
        }

        private void ResetTerrainData()
        {
            (terrainRate, CriticalChanceIncrementOfTerrain) = Session.Current.Scenario.GetTerrainKindByPosition(Position) switch
            {
                TerrainKind.Plain => (PlainRate, CriticalChanceIncrementOfPlain),
                TerrainKind.Grassland => (GrasslandRate, CriticalChanceIncrementOfGrassland),
                TerrainKind.Forrest => (ForrestRate, CriticalChanceIncrementOfForrest),
                TerrainKind.Marsh => (MarshRate, CriticalChanceIncrementOfMarsh),
                TerrainKind.Mountain => (MountainRate, CriticalChanceIncrementOfMountain),
                TerrainKind.Water => (WaterRate + RateIncrementOfTerrainRateOnWater + RateIncrementOfRateOnWater, CriticalChanceIncrementOfWater),
                TerrainKind.Ridge => (RidgeRate, CriticalChanceIncrementOfRidge),
                TerrainKind.Wasteland => (WastelandRate, CriticalChanceIncrementOfWasteland),
                TerrainKind.Desert => (DesertRate, CriticalChanceIncrementOfDesert),
                TerrainKind.Cliff => (CliffRate, CriticalChanceIncrementOfCliff),
                _ => (terrainRate, CriticalChanceIncrementOfTerrain)
            };

            if (BelongedFaction != null && terrainRate < 1f)
            {
                terrainRate = Math.Min(terrainRate + BelongedFaction.RateIncrementOfTerrainRate, 1f);
            }
        }

        public void SeasonEvent()
        {
        }

        private static readonly SiegeBalanceConfig DefaultSiegeBalanceConfig = SiegeBalanceConfig.CreateDefault();

        /// <summary>
        /// 当前生效的攻城破墙节奏配置（读取 CommonData.dat 内 SiegeBalance.json）
        /// </summary>
        public static SiegeBalanceConfig SiegeBalanceSettings =>
            Session.Current?.Scenario?.GameCommonData?.SiegeBalanceConfig
            ?? CommonData.Current?.SiegeBalanceConfig
            ?? DefaultSiegeBalanceConfig;

        private ArchitectureDamage SendAttackDamage(Architecture architecture)
        {
            this.RecentlyFighting = 3;
            ArchitectureDamage damage = new ArchitectureDamage();
            damage.SourceTroop = this;
            damage.DestinationArchitecture = architecture;
            damage.Critical = GameObject.GetChance(this.CriticalStrikeChance - (architecture.ChanceDecrementOfCriticalStrike));
            damage.Position = this.OrientationPosition;

                // 优先读取当前存档保存的破城节奏档位（GlobalVariables.SiegePacePreset），旧存档未设置时回退 CommonData.dat 的默认 ActivePreset
                string saveSiegePreset = Session.Current?.Scenario?.GlobalVariables?.SiegePacePreset;
                SiegePacePreset siegePreset = SiegeBalanceSettings.GetPreset(saveSiegePreset);
                double dominationOffset = Math.Max(1.0, siegePreset.DominationOffset);
                double offExp = Math.Clamp(siegePreset.OffenceDominationExponent, 0.1, 2.0);
                double archRateExp = Math.Clamp(siegePreset.ArchitectureDamageRateExponent, 0.1, 2.0);
                double stuntRateExp = Math.Clamp(siegePreset.StuntDamageRateExponent, 0.1, 2.0);
                double baseMult = Math.Max(0.1, siegePreset.BaseMultiplier);

                double offDomTerm = Math.Pow(this.Offence / ((double)architecture.Domination + dominationOffset), offExp);
                double archRateTerm = Math.Pow(Math.Max(0.0, this.ArchitectureDamageRate), archRateExp);
                double stuntRateTerm = Math.Pow(Math.Max(0.0, this.StuntArchitectureDamageRate), stuntRateExp);
                int num = (int)(offDomTerm * archRateTerm * stuntRateTerm * baseMult * Session.Parameters.ArchitectureDamageRate);
                if (!Session.Current.Scenario.IsPlayer(this.BelongedFaction))
                {
                    num = (int)(num * Session.Parameters.AIArchitectureDamageRate);
                }
                if (damage.Critical)
                {
                    this.PreAction = TroopPreAction.CriticalHit;
                    float critBase = Math.Max(1f, siegePreset.CriticalBaseMultiplier);
                    float critStart = Math.Max(1f, siegePreset.CriticalConvergeStart);
                    float critSlope = Math.Clamp(siegePreset.CriticalConvergeSlope, 0f, 1f);
                    float critCap = Math.Max(critStart, siegePreset.CriticalMultiplierCap);
                    float rawCritMult = critBase * Math.Max(0.5f, this.RateOfCriticalArchitectureDamage);
                    float effectiveCritMult = rawCritMult <= critStart
                        ? rawCritMult
                        : Math.Min(critCap, critStart + (rawCritMult - critStart) * critSlope);
                    num = (int)(num * effectiveCritMult);
                    if (architecture.Kind.HasDomination)
                    {
                        damage.DominationDown = this.DominationDecrementOfCriticalStrike;
                    }
                    
                    eventManager.Publish(new CriticalStrikeEvent(this, null));
                }

                if (architecture.IsCapital)
                {
                    float capitalMult = Math.Clamp(siegePreset.CapitalDamageMultiplier, 0.1f, 2f);
                    num = (int)(num * capitalMult);
                }

                float maxDrop = Math.Clamp(siegePreset.MaxEnduranceDamageDropRate, 0f, 0.95f);
                float effectiveEnduranceDrop = Math.Clamp(architecture.enduranceDecreaseRateDrop, 0f, maxDrop);
                num = (int)(num * (1f - effectiveEnduranceDrop));

                damage.Damage = num;
                if (damage.Damage <= 0)
                {
                    damage.Damage = 1;
                }
                if (damage.Damage > architecture.Endurance)
                {
                    damage.Damage = architecture.Endurance;
                }

            if ((architecture.BelongedFaction != null) && !this.AirOffence)
            {
                float counterDamage = (((architecture.Endurance + architecture.Morale) * this.Army.Kind.ArchitectureCounterDamageRate) * 15f) / ((float)this.Defence);
                if (this.Army.KindID == 30 && this.HasNearbyFriendlyWellTower())
                {
                    counterDamage *= (1f - EngineerBlueprint.WellTowerCoverCounterReduction);
                }
                damage.CounterDamage = (int)counterDamage;
                if (damage.CounterDamage > this.Quantity)
                {
                    damage.CounterDamage = this.Quantity;
                }
                damage.CounterInjury = (damage.CounterDamage * this.InjuryChance) / 100;
            }
            int num2 = (2 + (damage.Critical ? 1 : 0)) + (this.CombatMethodApplied ? 1 : 0);
            this.IncreaseAttackExperience(num2 * 2);
            ExtensionInterface.call("TroopSendArchitectureDamage", new Object[] { Session.Current.Scenario, this, damage, architecture });
            return damage;
        }

        private TroopDamage SendAttackDamage(Troop troop, bool counter, bool isAreaSplash = false)
        {
            this.RecentlyFighting = 3;
            troop.RecentlyFighting = 3;
            TroopDamage damage = new TroopDamage();
            damage.SourceTroop = this;
            damage.DestinationTroop = troop;
            damage.Counter = counter;
            damage.IsAreaSplash = isAreaSplash;
            damage.AntiAttack = GameObject.GetChance(troop.ChanceOfBlockAttack);
            damage.AntiArrowAttack = this.ArrowOffence && (troop.IsAntiArrowAttack || GameObject.GetChance(troop.ChanceOfBlockArrowAttack));
            damage.AntiCounterAttack = !counter && this.IsAntiCounterAttack;
            damage.Critical = (!counter && !troop.OutburstPreventCriticalStrike) && (GameObject.GetChance(this.ChanceOfMustCriticalStrike) || GameObject.GetChance(this.CriticalStrikeChance - troop.AntiCriticalStrikeChance));
            damage.OnFire = GameObject.GetChance((this.ChanceOfOnFire > this.BaseChanceOfOnFire) ? this.ChanceOfOnFire : this.BaseChanceOfOnFire);
            damage.Chaos = GameObject.GetChance(this.ChanceOfChaosAttack);
            if (isAreaSplash && damage.Chaos && !GameObject.GetChance(45))
            {
                damage.Chaos = false;
            }
            if (this.Status == TroopStatus.Ambushing)
            {
                this.Status = TroopStatus.Normal;
                damage.Waylay = true;
                if (!damage.Critical)
                {
                    this.PreAction = TroopPreAction.Ambush;
                }
            }
            if (troop.Defence <= 0)
            {
                damage.Damage = troop.Quantity;
                return damage;
            }
            int defence = troop.Defence;
            if ((this.BaseDefenceConsidered > 0) && (this.DefenceConsidered > 0))
            {
                int num2 = (this.BaseDefenceConsidered < this.DefenceConsidered) ? this.BaseDefenceConsidered : this.DefenceConsidered;
                if (defence > num2)
                {
                    defence = num2;
                }
            }
            else if (this.BaseDefenceConsidered > 0)
            {
                if (defence > this.BaseDefenceConsidered)
                {
                    defence = this.BaseDefenceConsidered;
                }
            }
            else if (this.DefenceConsidered > 0)
            {
                if (defence > this.DefenceConsidered)
                {
                    defence = this.DefenceConsidered;
                }
            }
            else if (GameObject.GetChance(this.ChanceOfFixDefenceAttack))
            {
                // 破甲改为无视 55% 防御（保底 400），避免把 2500 防重甲直接清成 100 导致一刀秒杀
                int piercedDef = Math.Max(400, (int)(defence * 0.45f));
                if (defence > piercedDef)
                {
                    defence = piercedDef;
                }
            }
            damage.SourceOffence = this.Offence;

            Architecture troopArch = Session.Current.Scenario.GetArchitectureByPositionNoCheck(troop.Position);
            if (troopArch != null && troopArch.Endurance > 0)
            {
                damage.SourceOffence = (int) (damage.SourceOffence * (1 + this.InCityOffenseRate));
            }

            if ((!troop.StuntAvoidSurround && !counter) && (this.StuntMustSurround || !GameObject.GetChance(troop.AvoidSurroundedChance)))
            {
                var surroundAttackingTroop = GetSurroundAttackingTroop(troop);
                if (surroundAttackingTroop.Count >= 3)
                {
                    int num3 = 0;
                    damage.Surround = true;
                    damage.DestinationMoraleChange -= Session.GlobalVariables.SurroundFactor * ((surroundAttackingTroop.Count - 3) + 1);
                    troop.Effect = TroopEffect.Surrounded;
                    foreach (Troop troop2 in surroundAttackingTroop)
                    {
                        if (troop2 != this)
                        {
                            damage.SurroudingList.Add(troop2);
                            troop2.Surrounding = true;
                            damage.SourceOffence += StaticMethods.GetRandomValue(troop2.Offence, Session.GlobalVariables.SurroundFactor * 4 / 5);
                            num3 += StaticMethods.GetRandomValue(troop2.ChaosAfterSurroundAttackChance, Session.GlobalVariables.SurroundFactor * 2 / 5);
                        }
                    }
                    damage.Chaos = GameObject.GetChance(this.ChaosAfterSurroundAttackChance + num3);
                }
            }
            //int num4 = (int) (((damage.SourceOffence * 500) * Session.Parameters.TroopDamageRate) / ((float) defence));
            int num4 = (int)(Math.Pow(damage.SourceOffence / (float)defence, 0.62) * 1.16 * 500 * Session.Parameters.TroopDamageRate);
            float offSubdue = 1f;
            switch (troop.Army.Kind.Type)
            {
                case MilitaryType.Infantry:
                    offSubdue = this.OffenceRateOnSubdueBubing;
                    break;

                case MilitaryType.Crossbow:
                    offSubdue = this.OffenceRateOnSubdueNubing;
                    break;

                case MilitaryType.Cavalry:
                    offSubdue = this.OffenceRateOnSubdueQibing * ((this.RateOfQibingDamage > this.BaseRateOfQibingDamage) ? this.RateOfQibingDamage : this.BaseRateOfQibingDamage);
                    break;

                case MilitaryType.Navy:
                    offSubdue = this.OffenceRateOnSubdueShuijun;
                    break;

                case MilitaryType.SiegeEquipment:
                    offSubdue = this.OffenceRateOnSubdueQixie;
                    if (EngineerBlueprint.IsHeavyAntiSiegeKind(this.Army.KindID))
                    {
                        offSubdue *= EngineerBlueprint.HeavyTrebuchetVsSiegeBonus;
                    }
                    break;
            }
            // 兵种克制增伤在 1.75 以上温和收敛，避免极端叠加拉大最强与最弱鸿沟；阶梯兵种攻防直接由 CommonData 的 MilitaryKinds.json 维护
            float combinedOffMult = offSubdue;
            if (combinedOffMult > 1.75f)
            {
                combinedOffMult = 1.75f + (combinedOffMult - 1.75f) * 0.50f;
            }
            num4 = (int)(num4 * combinedOffMult);
            // 范围战法/特技的副目标溅射伤害衰减至 62%，杜绝神威/雷霆一下清空多支满编部队
            if (isAreaSplash)
            {
                num4 = (int)(num4 * 0.62f);
            }
            if (this.MoraleDownOfAttack > 0)
            {
                damage.DestinationMoraleChange -= this.MoraleDownOfAttack;
            }
            if (damage.OnFire)
            {
                int num5 = (int)((troop.Army.Kind.MinScale * Session.Parameters.FireDamageScale) * Session.Current.Scenario.GetTerrainDetailByPositionNoCheck(troop.Position).FireDamageRate);
                num5 = (int)(num5 * this.FireDamageRate);
                if (troop.RateOfFireProtection > 0f)
                {
                    num5 = (int)(num5 * troop.RateOfFireProtection);
                }
                if (troop.IsConstructing)
                {
                    num5 = (int)(num5 * EngineerBlueprint.ConstructingFireDamageRate);
                }
                if (isAreaSplash)
                {
                    num5 = (int)(num5 * 0.50f);
                }
                damage.FireDamage = num5;
                damage.DestinationMoraleChange -= (int) (5 * troop.RateOfFireProtection + 1);
            }

            damage.InjuredDamage = (int)(this.reduceInjuredOnAttack * damage.DestinationTroop.Army.Kind.MinScale);
            damage.TirednessIncrease = this.TirednessIncreaseOnAttack;
            damage.StealFood = Math.Min(damage.DestinationTroop.Food, this.StealFood);
            //Challenge challenge = new Challenge();
            //challenge.ChallgenEvent(this, troop, damage);  //单挑事件
            if (damage.Critical) //控制单挑发生相关
            {
                this.PreAction = TroopPreAction.CriticalHit;
                num4 = (int)((num4 * 1.5f) * troop.RateOfCriticalDamageReceived);
                if (!(damage.Chaos || !GameObject.GetChance(this.ChaosAfterCriticalStrikeChance)))
                {
                    damage.Chaos = !isAreaSplash || GameObject.GetChance(45);
                }
                if (this.MoraleDecrementOfCriticalStrike > 0)
                {
                    damage.DestinationMoraleChange -= this.MoraleDecrementOfCriticalStrike;
                }
                Challenge challenge = new Challenge();
                challenge.ChallgenEvent(this, troop, damage);  //单挑事件
                this.troopChallengeCommand = false;
                damage.InjuredDamage += (int)(this.reduceInjuredOnCritical * damage.DestinationTroop.Army.Kind.MinScale);
                damage.TirednessIncrease += this.TirednessIncreaseOnCritical;
            }
            if (this.troopChallengeCommand)
            {
                Challenge challenge = new Challenge();
                challenge.ChallgenEvent(this, troop, damage);
                this.troopChallengeCommand = false;
            }
            if (damage.Waylay)
            {
                damage.DestinationMoraleChange -= 10;
                if (troop.NeverBeIntoChaosWhileWaylay)
                {
                    damage.Chaos = false;
                }
                else if (!this.Army.Kind.AirOffence)
                {
                    damage.Chaos = this.InevitableChaosOnWaylay || GameObject.GetChance(30);
                }
            }
            if (damage.Counter)
            {
                num4 = (int)(num4 * 0.5f);
            }
            if (!(counter || (this.AttackDecrementOfCombativity <= 0)))
            {
                damage.DestinationCombativityChange -= this.AttackDecrementOfCombativity;
            }
            if (counter && (this.CounterAttackDecrementOfCombativity > 0))
            {
                damage.CounterCombativityDown += this.CounterAttackDecrementOfCombativity;
            }
            if (!troop.HasCombatTitle)
            {
                if (this.CombativityDecrementOnPower > 0)
                {
                    damage.DestinationCombativityChange -= this.CombativityDecrementOnPower;
                }
                if (this.MoraleDecrementOnPrestige > 0)
                {
                    damage.DestinationMoraleChange -= this.MoraleDecrementOnPrestige;
                }
            }
            if (GameObject.GetChance(this.ChanceOfTrippleDamage))
            {
                num4 *= 3;
            }
            else if (GameObject.GetChance(this.ChanceOfDoubleDamage))
            {
                num4 *= 2;
            }
            if (GameObject.GetChance(troop.ChanceOfHalfDamage))
            {
                num4 /= 2;
            }
            damage.Damage = num4;
            damage.StealTroop = Math.Min(damage.DestinationTroop.Quantity, (int)(damage.Damage * this.StealTroop));
            damage.StealInjured = Math.Min(damage.DestinationTroop.InjuryQuantity, (int)(damage.Damage * this.StealInjured));
            damage.OfficerInjury = 0;
            if ((damage.Critical || troop.Quantity <= damage.Damage) && damage.Damage > 0 && Session.GlobalVariables.OfficerDieInBattleRate > 0)
            {
                float dieChance = Session.GlobalVariables.OfficerDieInBattleRate / 10000.0f;
                if (troop.Quantity <= damage.Damage)
                {
                    dieChance *= 2;
                }
                if (damage.Surround)
                {
                    dieChance *= 1.5f;
                }
                if (damage.Waylay)
                {
                    dieChance *= 3;
                }
                dieChance *= (damage.SourceTroop.Leader.Strength + damage.SourceTroop.Leader.Braveness * 10
                    - damage.DestinationTroop.Leader.Strength - damage.DestinationTroop.Leader.Braveness * 10 + 100) / 100.0f;
                double rand = GameObject.Random(100000) / 100000.0;
                damage.OfficerInjury = (float) (dieChance / rand);
                if (damage.OfficerInjury < 0.1)
                {
                    damage.OfficerInjury = 0;
                }
            }

            damage.DestinationMoraleChange -= (int)(damage.Damage / 100.0f * ((75 - troop.Leader.Command) / 50 + 1));

            ExtensionInterface.call("TroopSendTroopDamage", new Object[] { Session.Current.Scenario, this, damage, troop, counter });
            return damage;
        }

        public new string Name => Leader != null ? $"{Leader.Name}队" : "某部队";

        public void SetAmbush()
        {
            this.Status = TroopStatus.Ambushing;
            this.OperationDone = true;
            this.MovabilityLeft = -1;
            this.IncreaseStratagemExperience(2, true);
            ExtensionInterface.call("StartAmbush", new Object[] { Session.Current.Scenario, this });
        }

        public void SetArmy(Military m)
        {
            this.army = m;
        }

        public void SetChaos(int days)
        {
            if (!this.Destroyed && (!this.NeverBeIntoChaos && !this.OutburstNeverBeIntoChaos))
            {
                bool deepChaos = this.Status == TroopStatus.Chaos;
                // 本回合已经完成行动后才被致乱，当天结算 DayEvent 会立刻扣 1 天，这里补 1 天保证至少完整受控 days 回合
                bool alreadyActedThisTurn = this.inCurrentQueueTurn
                    && (this.actedThisTurn || (this.Moved && this.MovabilityLeft <= 0 && !this.HasToDoCombatAction && (this.OperationDone || this.QueueEnded)));
                this.Status = TroopStatus.Chaos;
                if (this.ChaosLastOneDay)
                {
                    days = 1;
                }
                if (!deepChaos && alreadyActedThisTurn)
                {
                    days += 1;
                }
                this.ChaosDayLeft += days;
                this.OperationDone = true;
                this.HasToDoCombatAction = false;
                this.QueueEnded = false;
                this.MovabilityLeft = -1;
                this.ClearPendingStratagem();
                this.RefreshOffence();
                this.RefreshDefence();
                this.CutRoutewayDays = 0;
                ExtensionInterface.call("GoIntoChaos", new Object[] { Session.Current.Scenario, this });

                eventManager.Publish(new ChaosEvent(this, deepChaos));
            }
        }

        public void SetRumour(int days)
        {
            if (!this.Destroyed)
            {
                this.Status = TroopStatus.Rumour;
                this.ChaosDayLeft += days;
                this.OperationDone = true;
                this.HasToDoCombatAction = false;
                this.QueueEnded = false;
                this.MovabilityLeft = -1;
                this.CutRoutewayDays = 0;
                ExtensionInterface.call("GoIntoRumour", new Object[] { Session.Current.Scenario, this });
                
                eventManager.Publish(new RumourEvent(this));
            }
        }

        public void SetAttract(Troop caster, int days)
        {
            if (!this.Destroyed)
            {
                this.Status = TroopStatus.Attract;
                this.ChaosDayLeft += days;
                this.OperationDone = true;
                this.HasToDoCombatAction = false;
                this.QueueEnded = false;
                this.MovabilityLeft = -1;
                this.CutRoutewayDays = 0;
                this.ForceTroopTargetId = caster.ID;
                ExtensionInterface.call("GoIntoAttract", new Object[] { Session.Current.Scenario, this, caster });

                eventManager.Publish(new AttractEvent(this, caster));
            }
        }

        public void SetCurrentCombatMethod(CombatMethod combatMethod)
        {
            currentCombatMethod = combatMethod;
            CurrentCombatMethodID = combatMethod?.ID ?? -1;
            if (combatMethod != null)
            {
                AttackDefaultKind = (TroopAttackDefaultKind)combatMethod.AttackDefaultString;
                AttackTargetKind = (TroopAttackTargetKind)combatMethod.AttackTargetString;
            }
        }

        public void SetCurrentStratagem(Stratagem stratagem)
        {
            currentStratagem = stratagem;
            if (stratagem != null)
            {
                CurrentStratagemID = stratagem.ID;
                CastDefaultKind = (TroopCastDefaultKind)stratagem.CastDefaultString;
                CastTargetKind = (TroopCastTargetKind)stratagem.CastTargetString;
            }
            else
            {
                CurrentStratagemID = -1;
            }
        }

        private void SetDirection(int offsetX, int offsetY)
        {
            switch (offsetX)
            {
                case -1:
                    switch (offsetY)
                    {
                        case -1:
                            this.Direction = TroopDirection.Northwest;
                            break;

                        case 0:
                            this.Direction = TroopDirection.West;
                            break;

                        case 1:
                            this.Direction = TroopDirection.Southwest;
                            break;
                    }
                    break;

                case 0:
                    switch (offsetY)
                    {
                        case -1:
                            this.Direction = TroopDirection.North;
                            break;

                        case 0:
                            this.Direction = TroopDirection.East;
                            break;

                        case 1:
                            this.Direction = TroopDirection.South;
                            break;
                    }
                    break;

                case 1:
                    switch (offsetY)
                    {
                        case -1:
                            this.Direction = TroopDirection.Northeast;
                            break;

                        case 0:
                            this.Direction = TroopDirection.East;
                            break;

                        case 1:
                            this.Direction = TroopDirection.Southeast;
                            break;
                    }
                    break;
            }
        }

        public bool SetFireAvail(int id)
        {
            if (Status == TroopStatus.Ambushing) return false;

            if (ProhibitAllAction || ProhibitStratagem) return false;

            if (!Session.Current.Scenario.GameCommonData.AllStratagems.TryGetValue(id, out var stratagem)) return false;

            if (stratagem.Combativity > Combativity + DecrementOfStratagemCombativityConsuming) return false;

            foreach (var point in StratagemArea.Area)
            {
                if (Session.Current.Scenario.IsPositionEmpty(point) && Session.Current.Scenario.IsFireVaild(point, false, MilitaryType.Infantry))
                {
                    return true;
                }
            }

            return false;
        }

        public void SetFriendlyTroopsInView()
        {
            ViewingPlainFriendlyTroopCount = 0;
            ViewingGrasslandFriendlyTroopCount = 0;
            ViewingForestFriendlyTroopCount = 0;
            ViewingMarshFriendlyTroopCount = 0;
            ViewingMountainFriendlyTroopCount = 0;
            ViewingWaterFriendlyTroopCount = 0;
            ViewingRidgeFriendlyTroopCount = 0;
            ViewingWastelandFriendlyTroopCount = 0;
            ViewingDesertFriendlyTroopCount = 0;
            ViewingCliffFriendlyTroopCount = 0;
            ViewingFriendlyTroopCount = 0;

            var scenario = Session.Current.Scenario;

            foreach (var point in ViewArea.Area)
            {
                var troop = Session.Current.Scenario.GetTroopByPosition(point);

                if (troop == null || !IsFriendly(troop.BelongedFaction)) continue;
                
                friendlyTroopsInView.Add(troop);
                ViewingFriendlyTroopCount++;

                switch (scenario.GetTerrainKindByPositionNoCheck(point))
                {
                    case TerrainKind.Plain: ViewingPlainFriendlyTroopCount++; break;
                    case TerrainKind.Grassland: ViewingGrasslandFriendlyTroopCount++; break;
                    case TerrainKind.Forrest: ViewingForestFriendlyTroopCount++; break;
                    case TerrainKind.Marsh: ViewingMarshFriendlyTroopCount++; break;
                    case TerrainKind.Mountain: ViewingMountainFriendlyTroopCount++; break;
                    case TerrainKind.Water: ViewingWaterFriendlyTroopCount++; break;
                    case TerrainKind.Ridge: ViewingRidgeFriendlyTroopCount++; break;
                    case TerrainKind.Wasteland: ViewingWastelandFriendlyTroopCount++; break;
                    case TerrainKind.Desert: ViewingDesertFriendlyTroopCount++; break;
                    case TerrainKind.Cliff: ViewingCliffFriendlyTroopCount++; break;
                }
            }
        }

        public void SetHostileTroopsInView()
        {
            ViewingPlainHostileTroopCount = 0;
            ViewingGrasslandHostileTroopCount = 0;
            ViewingForestHostileTroopCount = 0;
            ViewingMarshHostileTroopCount = 0;
            ViewingMountainHostileTroopCount = 0;
            ViewingWaterHostileTroopCount = 0;
            ViewingRidgeHostileTroopCount = 0;
            ViewingWastelandHostileTroopCount = 0;
            ViewingDesertHostileTroopCount = 0;
            ViewingCliffHostileTroopCount = 0;
            ViewingHostileTroopCount = 0;

            var scenario = Session.Current.Scenario;

            foreach (var point in ViewArea.Area)
            {
                var troop = Session.Current.Scenario.GetTroopByPosition(point);

                if (troop == null || IsFriendly(troop.BelongedFaction)) continue;
                
                hostileTroopsInView.Add(troop);
                ViewingHostileTroopCount++;

                switch (scenario.GetTerrainKindByPositionNoCheck(point))
                {
                    case TerrainKind.Plain: ViewingPlainHostileTroopCount++; break;
                    case TerrainKind.Grassland: ViewingGrasslandHostileTroopCount++; break;
                    case TerrainKind.Forrest: ViewingForestHostileTroopCount++; break;
                    case TerrainKind.Marsh: ViewingMarshHostileTroopCount++; break;
                    case TerrainKind.Mountain: ViewingMountainHostileTroopCount++; break;
                    case TerrainKind.Water: ViewingWaterHostileTroopCount++; break;
                    case TerrainKind.Ridge: ViewingRidgeHostileTroopCount++; break;
                    case TerrainKind.Wasteland: ViewingWastelandHostileTroopCount++; break;
                    case TerrainKind.Desert: ViewingDesertHostileTroopCount++; break;
                    case TerrainKind.Cliff: ViewingCliffHostileTroopCount++; break;
                }
            }
        }

        public void SetLeader(Person person)
        {
            this.Leader = person;
        }

        public void SettlePendingEffects(bool settleDeepChaos = true)
        {
            this.ApplyDamageList();
            if (this.StratagemApplyed)
            {
                this.ApplyStratagemEffect();
            }
            if (this.WaitForDeepChaos && (settleDeepChaos || this.waitForDeepChaosFrameCount <= 0))
            {
                if (this.Status != TroopStatus.Chaos && this.DeepChaosTargetTroop != null && !this.DeepChaosTargetTroop.Destroyed
                    && !this.IsFriendly(this.DeepChaosTargetTroop.BelongedFaction))
                {
                    eventManager.Publish(new CastDeepChaosEvent(this, this.DeepChaosTargetTroop));
                }
                this.ApplyStratagemEffect();
            }
            if (settleDeepChaos)
            {
                this.waitForDeepChaosFrameCount = 0;
            }
        }

        public void SetNotShowing()
        {
            this.Action = TroopAction.Stop;
            this.ShowNumber = false;
            this.PreAction = TroopPreAction.None;
            this.SettlePendingEffects(true);
        }

        public void SetOnFire(float scale)
        {
            this.ReceiveFireDamage(scale);
            if (Session.Current.Scenario.IsFireVaild(this.Position, false, MilitaryType.Infantry))
            {
                Session.Current.Scenario.SetPositionOnFire(this.Position);
            }
        }

        private void SetOutburst()
        {
            if (((this.RecentlyFighting > 0) && (this.Leader != null)) && (this.Status != TroopStatus.Chaos))
            {
                bool doBrave = this.Leader.Braveness >= 3 && GameObject.Square(this.Leader.Braveness) >= GameObject.Random(1000);
                bool doCalm = this.Leader.Calmness >= 3 && GameObject.Square(this.Leader.Calmness) >= GameObject.Random(1000);
                if (doBrave && doCalm)
                {
                    if (this.Leader.Braveness > this.Leader.Calmness)
                    {
                        this.BeAngry();
                    }
                    else
                    {
                        this.BeQuiet();
                    }
                }
                else if (doBrave)
                {
                    this.BeAngry();
                }
                else if (doCalm)
                {
                    this.BeQuiet();
                }
            }
        }

        public void SetRecoverFromChaos()
        {
            if (!this.Destroyed)
            {
                ChaosDayLeft = 0;
                this.Status = TroopStatus.Normal;
                this.PreAction = TroopPreAction.Recover;
                this.RefreshOffence();
                this.RefreshDefence();

                eventManager.Publish(new RecoverFromChaosEvent(this));
            }
        }

        public void SetSimpleChaos(int days)
        {
            this.Status = TroopStatus.Chaos;
            this.ChaosDayLeft += days;
            this.OperationDone = true;
            this.HasToDoCombatAction = false;
            this.QueueEnded = false;
            this.MovabilityLeft = -1;
            this.ClearPendingStratagem();
            this.RefreshOffence();
            this.RefreshDefence();
            this.CutRoutewayDays = 0;
        }

        public void SetStatus(TroopStatus ts)
        {
            this.status = ts;
            switch (ts)
            {
                case TroopStatus.Normal:
                    this.CurrentTileAnimationKind = TileAnimationKind.无;
                    break;

                case TroopStatus.Chaos:
                    this.CurrentTileAnimationKind = TileAnimationKind.混乱;
                    break;

                case TroopStatus.Ambushing:
                    this.CurrentTileAnimationKind = TileAnimationKind.埋伏;
                    break;

                case TroopStatus.Attract:
                    this.CurrentTileAnimationKind = TileAnimationKind.挑衅;
                    break;

                case TroopStatus.Rumour:
                    this.CurrentTileAnimationKind = TileAnimationKind.伪报;
                    break;
            }
        }

        private int simplepathFinder_OnGetCost(Point position, bool Oblique, int DirectionCost, MilitaryKind kind)
        {
            int mapCost = this.GetMapCost(position, kind);
            mapCost = (DirectionCost > mapCost) ? DirectionCost : mapCost;
            if (Oblique)
            {
                if (this.Movability >= (mapCost * 7))
                {
                    return 1;
                }
            }
            else if (this.Movability >= (mapCost * 5))
            {
                return 1;
            }
            return 0xdac;
        }

        public void SimpleRecoverFromChaos()
        {
            ChaosDayLeft = 0;
            this.Status = TroopStatus.Normal;
            this.RefreshOffence();
            this.RefreshDefence();
        }

        private void SimulateInitializePosition(Point startPosition)
        {
            this.PreviousPosition = this.position = startPosition;
            this.RefreshTroopAbility();
            
            ApplyPersonInfluences();
            this.InitializeInfluences();
            this.ResetTerrainData();
            this.RefreshAllData();
        }

        public static int SquareChance(int num, int divisor)
        {
            return (GameObject.Square(num) / divisor);
        }

        public void StartAttackArchitecture(Architecture architecture, ArchitectureDamage damage)
        {
            if (Session.Current.Scenario.IsKnownToAnyPlayer(this) || Session.Current.Scenario.IsKnownToAnyPlayer(architecture))
            {
                this.ResetDirectionArchitecture();
                this.Action = TroopAction.Attack;
                if (this.PreAction == TroopPreAction.None)
                {
                    TryToPlaySound(Position, Army.Kind.Sounds.NormalAttackSoundPath);
                }
            }

            this.AttackStarted = false;
            this.actedThisTurn = true;
            OperationDone = true;
            if (architecture == this.TargetArchitecture)
            {
                this.MovabilityLeft = -1;
            }
            this.ArchitectureDamageList.Add(damage);
        }

        public void StartAttackTroop(Troop troop, TroopDamage damage, bool area)
        {
            if (Session.Current.Scenario.IsKnownToAnyPlayer(this) || Session.Current.Scenario.IsKnownToAnyPlayer(troop))
            {
                if (CombatMethodApplied)
                {
                    if (CurrentCombatMethodID == 0)   // 如果是大盾
                    {
                        AddSelfzhanfaAnimation();
                    }
                    else
                    {
                        AddzhanfaAnimation(troop, true);
                    }
                    //eventManager.Publish(new CombatMethodAttackEvent(this, troop, CurrentCombatMethod));
                }

                if (!area)
                {
                    if (!damage.Counter)
                    {
                        var personMessages = CommonData.GetPersonMessage(Leader.ID, TextMessageKind.Critical);

                        //if ((this.CombatMethodApplied && !damage.Surround) && (!damage.Critical || (this.Leader.PersonTextMessage.CriticalStrike.Count == 0)))
                        if ((this.CombatMethodApplied && !damage.Surround) && (!damage.Critical || personMessages.Count > 0))
                        {
                            /*if (this.CurrentCombatMethodID == 0)   // 如果是大盾
                            {
                                this.AddSelfzhanfaAnimation();
                            }
                            else
                            {
                                this.AddzhanfaAnimation(troop, true);
                            }*/
                            eventManager.Publish(new CombatMethodAttackEvent(this, troop, CurrentCombatMethod));
                        }
                        else if (damage.Waylay)                      //这些if判断成立的话仅仅只添加了部队说话
                        {
                            eventManager.Publish(new WaylayEvent(this, troop));
                        }
                        else if (damage.Critical)
                        {
                            eventManager.Publish(new CriticalStrikeEvent(this, troop));
                        }
                        else if (damage.Surround)
                        {
                            eventManager.Publish(new SurroundEvent(this, troop));
                        }
                        else
                        {
                            eventManager.Publish(new NormalAttackEvent(this, troop));
                        }
                    }
                    this.ResetDirectionTroop(troop);
                    this.Action = TroopAction.Attack;
                    if (this.PreAction == TroopPreAction.None && !this.CombatMethodApplied)
                    {
                        TryToPlaySound(Position, Army.Kind.Sounds.NormalAttackSoundPath);
                    }

                    this.AttackStarted = false;
                }
                if (troop.Action == TroopAction.Stop)
                {
                    troop.Action = TroopAction.BeAttacked;
                }
            }

            this.actedThisTurn = true;
            OperationDone = true;
            if (troop == this.TargetTroop)
            {
                this.MovabilityLeft = -1;
            }
            if ((this.BaseAttackEveryAround || this.AttackEveryAround) && !this.Destroyed && this.Status != TroopStatus.Chaos)
            {
                AttackedTroopList.Add(troop);
                this.OperationDone = false;
            }
            this.TroopDamageList.Add(damage);
        }

        private void StartCastSelf()
        {
            this.actedThisTurn = true;
            OperationDone = true;
            this.StratagemApplyed = true;
            this.StratagemTargetTroop = null;

            if (Session.Current.Scenario.IsKnownToAnyPlayer(this))
            {
                if (this.Position != this.SelfCastPosition)
                {
                    this.ResetDirection(this.SelfCastPosition);
                }
                this.Action = TroopAction.Cast;
                this.AddSelfCastAnimation();
                
                eventManager.Publish(new CastStratagemEvent(this, this, CurrentStratagem));
            }

            if (this == this.TargetTroop)
            {
                //this.TargetTroop = null;
                //this.RealDestination = this.Position;
                this.MovabilityLeft = -1;

            }
            ExtensionInterface.call("CastSelf", new Object[] { Session.Current.Scenario, this });
        }

        private void StartCastTroop(Troop troop)
        {
            if (troop != null)
            {
                this.actedThisTurn = true;
                OperationDone = true;
                this.StratagemApplyed = true;
                this.StratagemTargetTroop = troop;

                if (Session.Current.Scenario.IsKnownToAnyPlayer(this) || Session.Current.Scenario.IsKnownToAnyPlayer(troop))
                {
                    if (troop == this.TargetTroop)
                    {
                        this.MovabilityLeft = -1;
                    }
                    this.ResetDirectionTroop(troop);
                    this.Action = TroopAction.Cast;
                    if (!this.CurrentStratagem.Friendly)
                    {
                        this.RecentlyFighting = 3;
                        troop.RecentlyFighting = 3;
                        if (troop.Action == TroopAction.Stop)
                        {
                            troop.Action = TroopAction.BeCasted;
                        }
                        foreach (var troop2 in AreaStratagemTroops)
                        {
                            troop2.RecentlyFighting = 3;
                            if (troop2.Action == TroopAction.Stop)
                            {
                                troop2.Action = TroopAction.BeCasted;
                            }
                        }
                    }
                    this.AddCastAnimation(troop, true);
                    foreach (var troop2 in AreaStratagemTroops)
                    {
                        this.AddCastAnimation(troop2, false);
                    }
                    
                    eventManager.Publish(new CastStratagemEvent(this, troop, CurrentStratagem));
                }
                /*
                if (this.BelongedFaction.IsFriendly(troop.BelongedFaction))
                {
                    this.TargetTroop = null;
                    this.RealDestination = this.Position ;

                }*/
                ExtensionInterface.call("Cast", new Object[] { Session.Current.Scenario, this, troop });
            }

        }

        public void StopCutRouteway()
        {
            this.CutRoutewayDays = 0;
            this.Controllable = true;
            this.Operated = false;
        }

        public bool SurroundAvail() => Status == TroopStatus.Normal && Controllable;

        public bool TargetAvail()
        {
            return !SelectedAttack && !IsConstructing;
            //return ((((this.AttackTargetKind == TroopAttackTargetKind.Target) || (this.AttackTargetKind == TroopAttackTargetKind.TargetDefault)) || (this.CastTargetKind == TroopCastTargetKind.特定)) || (this.CastTargetKind == TroopCastTargetKind.SpecificDefault));
        }

        public bool ToDoCombatAction()
        {
            if (Destroyed || IsConstructing || Status == TroopStatus.Chaos)
            {
                OperationDone = true;
                HasToDoCombatAction = false;
                QueueEnded = false;
                return false;
            }
            if (OperationDone)
                return false;

            bool flag = false;
            switch (Will)
            {
                case TroopWill.行军:
                    if (this.CurrentStratagem == null)
                    {
                        flag = this.GetAttackOrientationObject(QueueEnded) != null;
                        break;
                    }
                    if (this.CurrentStratagem.Self)
                    {
                        flag = true;
                    }
                    else
                    {
                        flag = this.GetCastOrientationTroop(QueueEnded) != null;
                    }
                    break;
            }
            if (!(OperationDone || (MovabilityLeft > 0)))
            {
                QueueEnded = true;
            }
            return flag;
        }

        public override string ToString() => $"{DisplayName} {FactionString}";

        public void TryToPlaySound(Point position, string soundFileLocation)
        {
            if (!Setting.Current.GlobalVariables.DrawTroopAnimation)
                return;

            if (!Session.MainGame.mainGameScreen.TileInScreen(position))
                return;

            var player = Session.Current.Scenario.CurrentPlayer;
            if (player != null && !Session.GlobalVariables.SkyEye && !player.IsPositionKnown(position))
                return;

            PlaySound(soundFileLocation);
        }

        /*
                public bool TryToStepForward()
                {
                    bool path = false;
                    if (this.StepFinished)
                    {
                        path = this.GetPath();
                        if (this.Destroyed)
                        {
                            return false;
                        }
                        if (this.FirstTierPath == null)
                        {
                            this.MovabilityLeft = -1;
                            return path;
                        }
                        Troop troopByPosition = Session.Current.Scenario.GetTroopByPosition(this.NextPosition);
                        if (troopByPosition != null)
                        {
                            if (!troopByPosition.IsFriendly(this.BelongedFaction))
                            {
                                this.MovabilityLeft = -1;
                                return path;
                            }
                            int FirstIndex = this.FirstIndex;
                            int movabilityLeft = this.MovabilityLeft;
                            while ((FirstIndex + 1) < this.FirstTierPath.Count)
                            {
                                Point currentPosition = this.FirstTierPath[FirstIndex];
                                Point nextPosition = this.FirstTierPath[FirstIndex + 1];
                                int num3 = this.NextPositionCost(currentPosition, nextPosition);
                                if (num3 <= movabilityLeft)
                                {
                                    Troop troop2 = Session.Current.Scenario.GetTroopByPosition(nextPosition);
                                    if (troop2 == null)
                                    {
                                        this.StepFinished = false;
                                        return path;
                                    }
                                    if (!troop2.IsFriendly(this.BelongedFaction))
                                    {
                                        this.MovabilityLeft = -1;
                                        return path;
                                    }
                                    movabilityLeft -= num3;
                                    FirstIndex++;
                                }
                                else
                                {
                                    this.MovabilityLeft = -1;
                                    return path;
                                }
                            }
                            if (FirstIndex == (this.FirstTierPath.Count - 1))
                            {
                                this.MovabilityLeft = -1;
                                return path;
                            }
                        }
                    }
                    if (this.FirstTierPath != null)
                    {
                        int num4 = this.NextPositionCost(this.Position, this.NextPosition);
                        if (this.MovabilityLeft >= num4)
                        {
                            this.MovabilityLeft -= num4;
                            this.FirstIndex++;
                            this.Position = this.FirstTierPath[this.FirstIndex];
                            this.Moved = true;
                            if (this.FirstTierPath != null)
                            {
                                if (this.FirstIndex == (this.FirstTierPath.Count - 1))
                                {
                                    this.HasPath = false;
                                    this.MovabilityLeft = -1;
                                }
                                return path;
                            }
                            this.HasPath = false;
                            this.MovabilityLeft = -1;
                            return path;
                        }
                        this.MovabilityLeft = -1;
                        return path;
                    }
                    this.MovabilityLeft = -1;
                    return path;
                }

         */


        public bool TryToStepForward()
        {
            //if (this.TargetArchitecture != null && this.CanAttack(this.TargetArchitecture))
            //{
            //    this.MovabilityLeft = -1;
            //    return false;
            //}
            bool path = false;
            MilitaryKind kind = this.Army.Kind;

            // 穿越友军时会把 StepNotFinished 置 false 沿原路径继续走，路径被清掉后（换目的地、存读档）必须重新寻路，否则永远不动
            if (this.StepNotFinished || this.FirstTierPath == null)
            {
                path = this.GetPath(kind);
                if (this.Destroyed)
                {
                    this.chongshemubiaoshujuqingling();

                    return false;
                }
                if (this.FirstTierPath == null)
                {
                    this.MovabilityLeft = -1;
                    this.chongshemubiaoshujuqingling();

                    return path;
                }
                Troop troopByPosition = Session.Current.Scenario.GetTroopByPosition(this.NextPosition);
                if (troopByPosition != null)
                {
                    if (!troopByPosition.IsFriendly(this.BelongedFaction))  //被敌军挡住
                    {
                        //this.MovabilityLeft = -1;
                        this.chongshemubiaoweizhi();
                        return path;
                    }
                    int FirstIndex = this.FirstIndex;
                    int movabilityLeft = this.MovabilityLeft;


                    Architecture a = Session.Current.Scenario.GetArchitectureByPosition(position);
                    if (a != null && (!Session.Current.Scenario.IsPlayer(this.BelongedFaction) ||
                        (this.StartingArchitecture.BelongedSection.AIDetail.AutoRun && !this.ManualControl)) && this.TargetArchitecture == a)
                    {
                        bool canEnter = this.CanEnter();
                        if (canEnter)
                        {
                            this.Enter(a);
                            return false;
                        }
                    }

                    while ((FirstIndex + 1) < this.FirstTierPath.Count)
                    {
                        Point currentPosition = this.FirstTierPath[FirstIndex];
                        Point nextPosition = this.FirstTierPath[FirstIndex + 1];
                        int num3 = this.NextPositionCost(currentPosition, nextPosition, kind);
                        if (num3 <= movabilityLeft)
                        {
                            Troop troop2 = Session.Current.Scenario.GetTroopByPosition(nextPosition);
                            if (troop2 == null)          //穿越友军
                            {
                                this.StepNotFinished = false;
                                return path;
                            }

                            if (!troop2.IsFriendly(this.BelongedFaction))     //被敌军挡住
                            {
                                //this.MovabilityLeft = -1;
                                this.chongshemubiaoweizhi();
                                return path;
                            }

                            a = Session.Current.Scenario.GetArchitectureByPosition(nextPosition);
                            if (a != null && (!Session.Current.Scenario.IsPlayer(this.BelongedFaction) ||
                                (this.StartingArchitecture.BelongedSection.AIDetail.AutoRun && !this.ManualControl)) && this.TargetArchitecture == a)
                            {
                                Point old = this.position;
                                this.position = nextPosition;
                                bool canEnter = this.CanEnter();
                                this.position = old;

                                if (canEnter)
                                {
                                    this.Enter(a);
                                    return false;
                                }
                            }

                            movabilityLeft -= num3;
                            FirstIndex++;
                        }
                        else    //前面友军队伍很长，没有移动力穿越
                        {
                            //this.MovabilityLeft = -1;
                            this.chongshemubiaoweizhi();
                            return path;
                        }
                    }
                    if (FirstIndex == (this.FirstTierPath.Count - 1))   //被友军或障碍挡住
                    {
                        //this.MovabilityLeft = -1;

                        this.chongshemubiaoweizhi();

                        return path;
                    }
                }//end if (troopByPosition != null)
            } //end  if (this.StepFinished)
            this.chongshemubiaoshujuqingling();

            if (this.FirstTierPath != null)
            {
                int num4 = this.NextPositionCost(this.Position, this.NextPosition, kind);
                if (this.MovabilityLeft >= num4)
                {
                    if (this.FirstTierPath != null && (this.FirstIndex == (this.FirstTierPath.Count - 1) || this.FirstTierPath.Count == 0))
                    {
                        this.HasPath = false;
                        this.MovabilityLeft = -1;
                        return path;
                    }

                    this.MovabilityLeft -= num4;
                    this.FirstIndex++;
                    this.Position = this.FirstTierPath[this.FirstIndex];
                    this.Moved = true;

                    if (this.FirstTierPath != null)
                    {
                        if (this.FirstIndex == (this.FirstTierPath.Count - 1))
                        {
                            this.HasPath = false;
                            this.MovabilityLeft = -1;
                        }
                        return path;
                    }
                    this.HasPath = false;
                    this.MovabilityLeft = -1;
                    return path;
                }
                this.MovabilityLeft = -1;
                return path;
            }

            if (stuckedFor >= 5)
            {
                int x = this.RealDestination.X - this.Position.X;
                int y = this.RealDestination.Y - this.Position.Y;
                if (x >= 0 && y > 0)
                {
                    if (GameObject.GetChance((int) ((double) x / y * 100.0)) )
                    {
                        this.Position = new Point(this.Position.X + 1, this.Position.Y);
                    }
                    else
                    {
                        this.Position = new Point(this.Position.X, this.Position.Y + 1);
                    }
                }
                else if (x >= 0 && y < 0)
                {
                    if (GameObject.GetChance((int)((double)x / Math.Abs(y) * 100.0)))
                    {
                        this.Position = new Point(this.Position.X + 1, this.Position.Y);
                    }
                    else
                    {
                        this.Position = new Point(this.Position.X, this.Position.Y - 1);
                    }
                }
                else if (x < 0 && y >= 0)
                {
                    if (GameObject.GetChance((int)((double)y / Math.Abs(x) * 100.0)))
                    {
                        this.Position = new Point(this.Position.X, this.Position.Y + 1);
                    }
                    else
                    {
                        this.Position = new Point(this.Position.X - 1, this.Position.Y);
                    }
                }
                else
                {
                    if (GameObject.GetChance((int)((double)Math.Abs(y) / Math.Abs(x) * 100.0)))
                    {
                        this.Position = new Point(this.Position.X, this.Position.Y - 1);
                    }
                    else
                    {
                        this.Position = new Point(this.Position.X - 1, this.Position.Y);
                    }
                }
            }

            this.MovabilityLeft = -1;
            return path;
        }

        private void chongshemubiaoweizhi()
        {

            if (Math.Abs(this.Position.X - this.RealDestination.X) + Math.Abs(this.Position.Y - this.RealDestination.Y) <= 1)
            {
                this.MovabilityLeft = -1;
                this.chongshemubiaoshujuqingling();
                //this.OperationDone = true;
                return;
            }

            int x;
            int y;
            this.chongshemubiaoweizhibiaoji = true;  //让碰到军队没移动的队伍再试其它位置

            if (this.chongshemubiaofangxiang == 0)
            {
                x = this.Position.X - this.RealDestination.X;
                y = this.Position.Y - this.RealDestination.Y;
                this.yuanmubiaofangxiang = this.chongshemubiaofangxiang;
                if (x > 0)
                {
                    if (y > 0) { this.chongshemubiaofangxiang = 4; }

                    else if (y < 0) { this.chongshemubiaofangxiang = 2; }

                    else { this.chongshemubiaofangxiang = 3; }

                }
                else if (x < 0)
                {
                    if (y > 0) { this.chongshemubiaofangxiang = 6; }

                    else if (y < 0) { this.chongshemubiaofangxiang = 8; }

                    else { this.chongshemubiaofangxiang = 7; }
                }
                else
                {
                    if (y > 0) { this.chongshemubiaofangxiang = 5; }

                    else if (y < 0) { this.chongshemubiaofangxiang = 1; }

                    else   //已经到达地方
                    {
                        this.MovabilityLeft = -1;
                        this.chongshemubiaoshujuqingling();
                        //this.OperationDone = true;
                        return;
                    }
                }
            }

            if (this.weizhijishu < 8)
            {
                this.chongshemubiaofangxiang = this.yuanmubiaofangxiang + this.weizhixulie[this.weizhijishu];
                this.weizhijishu++;
                if (this.chongshemubiaofangxiang > 8)
                {
                    this.chongshemubiaofangxiang -= 8;
                }
                else if (this.chongshemubiaofangxiang < 1)
                {
                    this.chongshemubiaofangxiang += 8;
                }
                switch (this.chongshemubiaofangxiang)
                {
                    case 0:
                        throw new Exception("fangxiang zhi chucuo");
                    //break;
                    case 1:
                        this.Destination = new Point(this.RealDestination.X, this.RealDestination.Y - 1);
                        break;
                    case 2:
                        this.Destination = new Point(this.RealDestination.X + 1, this.RealDestination.Y - 1);
                        break;
                    case 3:
                        this.Destination = new Point(this.RealDestination.X + 1, this.RealDestination.Y);
                        break;
                    case 4:
                        this.Destination = new Point(this.RealDestination.X + 1, this.RealDestination.Y + 1);
                        break;
                    case 5:
                        this.Destination = new Point(this.RealDestination.X, this.RealDestination.Y + 1);
                        break;
                    case 6:
                        this.Destination = new Point(this.RealDestination.X - 1, this.RealDestination.Y + 1);
                        break;
                    case 7:
                        this.Destination = new Point(this.RealDestination.X - 1, this.RealDestination.Y);
                        break;
                    case 8:
                        this.Destination = new Point(this.RealDestination.X - 1, this.RealDestination.Y - 1);
                        break;

                }

            }
            else
            {


                this.MovabilityLeft = -1;

                this.chongshemubiaoshujuqingling();
            }// end  if (this.weizhijishu < 8)


        }

        private void chongshemubiaoshujuqingling()
        {
            this.weizhijishu = 0;
            this.chongshemubiaoweizhibiaoji = false;
            this.chongshemubiaofangxiang = 0;
            this.yuanmubiaofangxiang = 0;
        }



        public void UpdateAnimation()
        {
            int num = this.Position.X - this.PreviousPosition.X;
            int num2 = this.Position.Y - this.PreviousPosition.Y;
            switch (this.Action)
            {
                case TroopAction.Stop:
                    if ((Math.Abs(num) == 1) || (Math.Abs(num2) == 1))
                    {
                        this.SetDirection(num, num2);
                    }
                    break;

                case TroopAction.Move:
                    if ((Math.Abs(num) == 1) || (Math.Abs(num2) == 1))
                    {
                        this.SetDirection(num, num2);
                        this.MoveAnimationFrames = Session.Current.Scenario.TroopAnimations.GetDirectionAnimation(new Point(num, num2));
                    }
                    break;
            }
        }

        private void MorphAI()
        {
            if (this.IsEngineerUnit)
            {
                this.EngineerMorphAI();
                return;
            }

            if (this.MorphAvail() && this.Army.Kind.MorphTo != null)
            {
                if (this.TargetArchitecture != null || this.TargetTroop != null)
                {
                    if (this.Army.Kind.Offence < this.Army.Kind.MorphTo.Offence || this.Army.Kind.Defence < this.Army.Kind.MorphTo.Defence ||
                        this.HasHostileTroopInView() || this.HasHostileArchitectureInView())
                    {
                        this.Morph();
                    }
                }

                if (!this.Army.Kind.Movable && this.Army.Kind.MorphTo.Movable &&
                    !this.HasHostileTroopInView() && !this.HasHostileArchitectureInView())
                {
                    this.Morph();
                }
            }
        }

        private void EngineerMorphAI()
        {
            if (!this.MorphAvail() || this.IsConstructing || this.Operated) return;

            if (this.IsDeployedEngineer)
            {
                int deployedId = this.Army.DeployedKindId;
                if (EngineerBlueprint.IsSiegeEngineKind(deployedId))
                {
                    bool retreatingHome = this.WillArchitecture != null && this.WillArchitecture.BelongedFaction == this.BelongedFaction;
                    var (enemyArch, dist) = EngineerBlueprint.GetNearestHostileArchitecture(this);
                    if (retreatingHome || enemyArch == null || dist > EngineerBlueprint.SiegeAutoDismantleDistance)
                    {
                        this.DismantleEngineerDeployment(refund: true, consumeTurn: true);
                        return;
                    }

                    // 有余钱且兵力充沛时，顺手把投石车升级为霹雳车
                    var upgradeBp = EngineerBlueprint.GetUpgradeBlueprint(deployedId);
                    if (upgradeBp != null && this.Quantity >= this.Army.Kind.MaxScale / 2
                        && upgradeBp.CanConstruct(this, isUpgrade: true, out _))
                    {
                        this.StartEngineerConstruction(upgradeBp.TargetKindId, isUpgrade: true, out _);
                    }
                }
                else if (EngineerBlueprint.IsFieldFortificationKind(deployedId))
                {
                    if (!this.HasHostileTroopInView() && !this.HasHostileArchitectureInView())
                    {
                        this.DismantleEngineerDeployment(refund: true, consumeTurn: true);
                        return;
                    }
                }
                return;
            }

            // 行军态工兵营：检查是否抵达敌城附近可构筑攻城器械（先做现场安全检查，避免敌军贴脸时强行进入 45% 防御施工态送死）
            var (nearestEnemy, enemyDist) = EngineerBlueprint.GetNearestHostileArchitecture(this);
            bool isOffensive = this.BelongedLegion == null || this.BelongedLegion.Kind == LegionKind.Offensive;
            if (nearestEnemy != null && enemyDist <= EngineerBlueprint.SiegeMaxEnemyArchDistance
                && (isOffensive || nearestEnemy == this.TargetArchitecture)
                && nearestEnemy.Endurance > 150
                && this.IsSafeToStartEngineerConstruction())
            {
                // 针对高耐久城墙（耐久≥500）且尚无友军冲车时优先打造破城主力（霹雳车/投石车/冲车），低耐久或已有冲车时补井栏压制守军并护冲车
                bool highEnduranceWall = nearestEnemy.Endurance >= 500;
                int[] priority = (highEnduranceWall && !HasNearbyFriendlyRam())
                    ? new[] { 501, 32, 30, 31 }
                    : (nearestEnemy.MilitaryCount > 0 || HasNearbyFriendlyRam())
                        ? new[] { 501, 32, 31, 30 }
                        : new[] { 501, 32, 30, 31 };

                foreach (int kindId in priority)
                {
                    var bp = EngineerBlueprint.GetByTargetKindId(kindId);
                    if (bp != null && bp.CanConstruct(this, isUpgrade: false, out _))
                    {
                        this.StartEngineerConstruction(kindId, isUpgrade: false, out _);
                        return;
                    }
                }
            }

            // 防守军团工兵营：在城外遇敌逼近且周边相对安全时构筑野战工事协防
            if (this.BelongedLegion != null && this.BelongedLegion.Kind == LegionKind.Defensive
                && this.HasHostileTroopInView()
                && Session.Current.Scenario.GetArchitectureByPosition(this.Position) == null
                && this.IsSafeToStartEngineerConstruction())
            {
                int[] defPriority = new[] { 624, 622, 620, 602, 600 };
                foreach (int kindId in defPriority)
                {
                    var bp = EngineerBlueprint.GetByTargetKindId(kindId);
                    if (bp != null && bp.CanConstruct(this, isUpgrade: false, out _))
                    {
                        this.StartEngineerConstruction(kindId, isUpgrade: false, out _);
                        return;
                    }
                }
            }
        }

        /// <summary>
        /// 为临近敌城的未展开工兵营挑选一处距敌城 2~4 格、不贴敌军脸、且尽量位于友军作战部队身后的安全构筑待命格
        /// </summary>
        private Point? FindSafeEngineerStagingPosition(Architecture targetArch)
        {
            if (targetArch == null || this.BelongedFaction == null) return null;
            var scenario = Session.Current?.Scenario;
            if (scenario == null) return null;

            var searchArea = GameArea.GetArea(this.Position, 4, true);
            Point? bestTile = null;
            double bestScore = double.MinValue;

            foreach (Point cand in searchArea.Area)
            {
                if (cand != this.Position)
                {
                    if (!this.IsMovableOnPosition(cand)) continue;
                    var occTroop = scenario.GetTroopByPosition(cand);
                    if (occTroop != null && occTroop != this) continue;
                    if (this.BelongedLegion != null && this.BelongedLegion.TakenPositions.Contains(cand)) continue;
                }
                if (scenario.GetArchitectureByPosition(cand) != null) continue;

                var terrain = scenario.GetTerrainKindByPosition(cand);
                if (terrain == TerrainKind.Water || terrain == TerrainKind.Ridge) continue;

                double distTarget = scenario.GetDistance(cand, targetArch.ArchitectureArea);
                // 优先落在距敌城 2~4 格（构筑范围内且远离城防贴脸）；若当前还没走近到 4 格内，允许过渡格（<= 6 格）
                if (distTarget < 1.5 || distTarget > EngineerBlueprint.SiegeMaxEnemyArchDistance + 2.0) continue;

                bool enemyAdj = false;
                bool enemyWithin2 = false;
                bool friendlyEscortAhead = false;
                int nearbyFriendlies = 0;

                foreach (Point near in GameArea.GetArea(cand, 2, true).Area)
                {
                    if (near == cand) continue;
                    var nt = scenario.GetTroopByPosition(near);
                    if (nt == null || nt == this || nt.Destroyed) continue;
                    int cheb = Math.Max(Math.Abs(near.X - cand.X), Math.Abs(near.Y - cand.Y));
                    if (!this.IsFriendly(nt.BelongedFaction) && nt.Status != TroopStatus.Ambushing)
                    {
                        enemyWithin2 = true;
                        if (cheb <= 1) enemyAdj = true;
                    }
                    else if (this.IsFriendlyWithoutTruce(nt.BelongedFaction)
                        && nt.Army?.Kind != null
                        && (nt.Army.Kind.Type != MilitaryType.SiegeEquipment || (nt.IsDeployedEngineer && nt.Army.DeployedKindId == 30)))
                    {
                        nearbyFriendlies++;
                        double escortDist = scenario.GetDistance(near, targetArch.ArchitectureArea);
                        if (escortDist <= distTarget)
                        {
                            friendlyEscortAhead = true;
                        }
                    }
                }

                if (enemyAdj) continue;

                double score = 0.0;
                // 距敌城 2~4 格的理想构筑带（3 格最佳，既可构筑又能兼顾投石/井栏射程）
                if (distTarget <= EngineerBlueprint.SiegeMaxEnemyArchDistance)
                {
                    score += 300.0 - Math.Abs(distTarget - 3.0) * 40.0;
                }
                else
                {
                    score += 120.0 - (distTarget - EngineerBlueprint.SiegeMaxEnemyArchDistance) * 35.0;
                }

                if (enemyWithin2) score -= friendlyEscortAhead ? 80.0 : 280.0;
                if (friendlyEscortAhead) score += 200.0;
                score += Math.Min(3, nearbyFriendlies) * 45.0;
                if (terrain == TerrainKind.Desert) score -= 90.0;
                if (EngineerBlueprint.HasNearbyForest(cand)) score += 35.0;
                score -= scenario.GetDistance(cand, this.Position) * 18.0;

                if (score > bestScore)
                {
                    bestScore = score;
                    bestTile = cand;
                }
            }

            if (bestTile.HasValue && this.BelongedLegion != null)
            {
                this.BelongedLegion.TakenPositions.Add(bestTile.Value);
            }
            return bestTile;
        }

        /// <summary>
        /// 工兵营施工期间防御仅剩 45% 且受火伤翻倍：敌军已贴脸或 2 格内逼近且无友军作战部队掩护时，禁止原地施工
        /// </summary>
        private bool IsSafeToStartEngineerConstruction()
        {
            if (this.BelongedFaction == null) return true;
            bool enemyWithin2 = false;
            bool friendlyCombatWithin2 = false;

            foreach (Point p in GameArea.GetArea(this.Position, 2, true).Area)
            {
                if (p == this.Position) continue;
                var t = Session.Current.Scenario.GetTroopByPosition(p);
                if (t == null || t == this || t.Destroyed) continue;
                int cheb = Math.Max(Math.Abs(p.X - this.Position.X), Math.Abs(p.Y - this.Position.Y));
                if (!this.IsFriendly(t.BelongedFaction) && t.Status != TroopStatus.Ambushing)
                {
                    if (cheb <= 1) return false;
                    enemyWithin2 = true;
                }
                else if (this.IsFriendlyWithoutTruce(t.BelongedFaction)
                    && t.Army?.Kind != null
                    && (t.Army.Kind.Type != MilitaryType.SiegeEquipment || (t.IsDeployedEngineer && t.Army.DeployedKindId == 30)))
                {
                    friendlyCombatWithin2 = true;
                }
            }

            return !enemyWithin2 || friendlyCombatWithin2;
        }

        private bool HasNearbyFriendlyRam()
        {
            if (this.BelongedFaction == null) return false;
            foreach (var other in Session.Current.Scenario.Troops.Values)
            {
                if (other == null || other == this || other.Destroyed) continue;
                if (other.BelongedFaction != this.BelongedFaction) continue;
                if (other.Army != null && other.Army.KindID == 30)
                {
                    int cheb = Math.Max(Math.Abs(other.Position.X - this.Position.X), Math.Abs(other.Position.Y - this.Position.Y));
                    if (cheb <= 4) return true;
                }
            }
            return false;
        }

        private void WillAI()
        {
            if (this.IsConstructing)
            {
                return;
            }
            if (this.Will == TroopWill.行军)
            {
                if (this.ArrivedAtWillArchitecture())
                {
                    if (this.WillArchitecture.BelongedFaction == this.BelongedFaction)
                    {
                        this.Enter(this.WillArchitecture);
                    }
                    else
                    {
                        this.GoIntoArchitecture();
                    }
                }
                else if (this.AIResetDestination())
                {
                    this.WillTroop = this.TargetTroop;
                }
                else
                {
                    this.GoIntoArchitecture();
                }
                /*else if (!this.Destroyed && (this.BelongedFaction != null))
                {
                    TroopList hostileTroopsInView = null;
                    if (this.WillArchitecture != null)
                    {
                        if (this.IsFriendly(this.WillArchitecture.BelongedFaction))
                        {
                            hostileTroopsInView = this.WillArchitecture.GetHostileTroopsInView();
                            if (hostileTroopsInView.Count > 1)
                            {
                                hostileTroopsInView.IsNumber = true;
                                hostileTroopsInView.PropertyName = "FightingForce";
                                hostileTroopsInView.SmallToBig = true;
                                hostileTroopsInView.ReSort();
                            }
                            if (hostileTroopsInView.Count > 0)
                            {
                                this.WillTroop = hostileTroopsInView[0] as Troop;
                            }
                            if (((this.WillTroop != null) && !this.IsFriendly(this.WillTroop.BelongedFaction)) && (((this.BelongedFaction == null) && this.ViewArea.HasPoint(this.WillTroop.Position)) || ((this.BelongedFaction != null) && this.BelongedFaction.IsPositionKnown(this.WillTroop.Position))))
                            {
                                if (this.WillTroop.FightingForce < this.FightingForce)
                                {
                                    this.RealDestination = this.WillTroop.Position;
                                }
                                else if (this.WillArchitecture != null)
                                {
                                    this.GoIntoArchitecture();
                                }
                            }
                            else
                            {
                                this.GoIntoArchitecture();
                            }
                        }
                        else
                        {
                            this.GoIntoArchitecture();
                        }
                    }
                }*/
            }
            else if (this.Will == TroopWill.移动)
            {
                if (this.WillTroop != null)
                {
                    if (((this.BelongedFaction == null) && this.ViewArea.HasPoint(this.WillTroop.Position)) || ((this.BelongedFaction != null) && this.BelongedFaction.IsPositionKnown(this.WillTroop.Position)))
                    {
                        this.RealDestination = this.WillTroop.Position;
                    }
                }
                else if (this.WillArchitecture != null)
                {
                    this.GoIntoArchitecture();
                }
            }
            this.MorphAI();
        }

        public void YearEvent()
        {
        }

        public string AccidentalInjuryString => StaticMethods.ToMark(TroopNoAccidentalInjury);

        public TroopAction Action
        {
            get
            {
                return this.action;
            }
            set
            {
                this.action = value;
                switch (this.action)
                {
                    case TroopAction.Attack:
                        this.ResetAnimationIndex();
                        break;

                    case TroopAction.BeAttacked:
                        this.ResetAnimationIndex();
                        break;

                    case TroopAction.Cast:
                        this.ResetAnimationIndex();
                        break;

                    case TroopAction.BeCasted:
                        this.ResetAnimationIndex();
                        break;
                }
            }
        }

        public float FireDamageRate
        {
            get
            {
                if (this.NotAfraidOfFire) return Math.Min(1.0f, this.Army.Kind.FireDamageRate);
                return this.Army.Kind.FireDamageRate;
            }
        }

        public bool AirOffence => Army.Kind.AirOffence;

        public int AntiCriticalStrikeChance => (int)(antiCriticalStrikeChance - (1 - TirednessFactor) * 100);

        // 部队谋略（TroopIntelligence）已按武将疲劳折算，这里不再重复扣除疲劳
        public int AntiStratagemChanceIncrement => antiStratagemChanceIncrement;

        public float ArchitectureCounterDamageRate => Army.Kind.ArchitectureCounterDamageRate;

        public float ArchitectureDamageRate
        {
            get
            {
                return this.Army.Kind.ArchitectureDamageRate *
                    (this.BelongedFaction == null ? 1 : this.BelongedFaction.ArchitectureDamageOfMillitaryType[(int)this.Army.Kind.Type]);
            }
        }

        public Military Army
        {
            get
            {
                if (army == null && Session.Current.Scenario != null && Session.Current.Scenario.Militaries != null)
                {
                    army = Session.Current.Scenario.Militaries.GetValueOrDefault(MilitaryID);
                    if (army != null)
                    {
                        MilitaryID = this.army.ID;
                        this.army.BelongedTroop = this;
                        if (this.Simulating)
                        {
                            this.army.SimulateSetLeader(this.Leader);
                        }
                        else
                        {
                            this.army.Leader = this.Leader;
                        }
                    }
                }
                return this.army;
            }
            set
            {
                this.army = value;
                if (this.army != null)
                {
                    MilitaryID = this.army.ID;
                    this.army.BelongedTroop = this;
                    if (this.Simulating)
                    {
                        this.army.SimulateSetLeader(this.Leader);
                    }
                    else
                    {
                        this.army.Leader = this.Leader;
                    }
                    this.AttackDefaultKind = this.army.Kind.AttackDefaultKind;
                    this.AttackTargetKind = this.army.Kind.AttackTargetKind;
                    this.CastDefaultKind = this.army.Kind.CastDefaultKind;
                    this.CastTargetKind = this.army.Kind.CastTargetKind;
                }
            }
        }

        public bool ArrowOffence => Army.Kind.ArrowOffence;

        public string ArrowOffenceString => StaticMethods.ToMark(ArrowOffence);

        [DataMember]
        public TroopAttackDefaultKind AttackDefaultKind { get; set; }

        [DataMember]
        public TroopAttackTargetKind AttackTargetKind { get; set; }

        [DataMember]
        public bool Auto { get; set; }

        public int AvoidSurroundedChance => (int)(avoidSurroundedChance - (1 - TirednessFactor) * 100);

        public GameArea BaseViewArea
        {
            get
            {
                baseViewArea ??= GameArea.GetViewArea(Position, ViewRadius, ObliqueView, null);
              
                return baseViewArea;
            }
            set
            {
                baseViewArea = value;
            }
        }

        public bool BeCountered => Army.Kind.BeCountered;

        public string BeCounteredString => Army.Kind.BeCounteredString;

        public bool CanMove => position != destination;

        public int CaptiveAblility => AirOffence ? Offence / 4 : Offence;

        public int CaptiveCount => Captives.Count;

        [DataMember]
        public TroopCastDefaultKind CastDefaultKind { get; set; }

        [DataMember]
        public TroopCastTargetKind CastTargetKind { get; set; }

        public int ChaosAfterCriticalStrikeChance => (int)(chaosAfterCriticalStrikeChance - (1 - TirednessFactor) * 100);

        public int ChaosAfterStratagemSuccessChance => (int)(chaosAfterStratagemSuccessChance - (1 - TirednessFactor) * 100);

        public int ChaosAfterSurroundAttackChance => (int)(chaosAfterSurroundAttackChance - (1 - TirednessFactor) * 100);

        [DataMember]
        public int ChaosDayLeft { get; set; }

        public int CliffAdaptability => Army.ActiveLandKind.CliffAdaptability - DecrementOfCliffAdaptability;

        public float CliffRate => Army.Kind.CliffRate;

        public int Combativity
        {
            get
            {
                if (this.Army == null) return 0;
                return this.Army.Combativity;
            }
            set
            {
                this.Army.Combativity = value;
            }
        }

        public GameArea ContactArea
        {
            get
            {
                contactArea ??= GameArea.GetArea(Position, 1, false);

                return contactArea;
            }
            set
            {
                contactArea = value;
            }
        }

        public bool ContactOffence => Army.Kind.ContactOffence;

        public string ContactOffenceString => Army.Kind.ContactOffenceString;

        [DataMember]
        public bool Controllable { get; set; } = true;

        public TroopControlState ControlState
        {
            get
            {
                if (this.Operated || !this.ControlAvail())
                {
                    if (this.Auto)
                    {
                        return TroopControlState.AutoDone;
                    }
                    return TroopControlState.Done;
                }
                if (this.Auto)
                {
                    return TroopControlState.Auto;
                }
                if (this.SelectedAttack)
                {
                    return TroopControlState.Attacked;
                }
                if (this.SelectedMove)
                {
                    return TroopControlState.Moved;
                }
                return TroopControlState.Undone;
            }
        }

        public bool CounterOffence => !IsConstructing && Status != TroopStatus.Chaos && Army.Kind.CounterOffence;

        public string CounterOffenceString => Army.Kind.CounterOffenceString;

        public int CriticalStrikeChance => (int)(criticalStrikeChance - (1 - TirednessFactor) * 100);

        public Animation CurrentAnimation => Session.Current.Scenario.GameCommonData.AllTroopAnimations.GetValueOrDefault((int)Action);

        public Architecture CurrentArchitecture => Session.Current.Scenario.GetArchitectureByPositionNoCheck(Position);

        public string CurrentCombatAction => IsConstructing
            ? $"构筑{ConstructingKindName}(剩{ConstructDaysLeft}天)"
            : (CurrentCombatMethod?.Name ?? CurrentStratagem?.Name ?? "----");

        public CombatMethod CurrentCombatMethod
        {
            get
            {
                currentCombatMethod ??= CombatMethods.GetValueOrDefault(CurrentCombatMethodID);

                return currentCombatMethod;
            }
            set
            {
                currentCombatMethod = value;
                CurrentCombatMethodID = value?.ID ?? -1;

                if (currentCombatMethod != null)
                {
                    eventManager.Publish(new SetCombatMethodEvent(this, currentCombatMethod));
                }
            }
        }

        [DataMember]
        public int CurrentCombatMethodID { get; set; } = -1;

        [DataMember]
        public int AutoCombatMethodID { get; set; } = -1;

        /// <summary>
        /// 玩家上次给该部队选的战法，快捷键R重复使用
        /// </summary>
        [DataMember]
        public int LastCombatMethodID { get; set; } = -1;

        public string CurrentDestinationChallengePersonName;

        public string CurrentDestinationControversyPersonName => CurrentDestinationControversyPerson.Name;

        public float CurrentRate => terrainRate;

        public string CurrentRateString => Math.Round((double)CurrentRate, 1).ToString();

        public string CurrentSourceChallengePersonName;

        public string CurrentSourceControversyPersonName => CurrentSourceControversyPerson.Name;

        public Stratagem CurrentStratagem
        {
            get
            {
                currentStratagem ??= Session.Current.Scenario.GameCommonData.AllStratagems.GetValueOrDefault(CurrentStratagemID);

                return currentStratagem;
            }
            set
            {
                currentStratagem = value;
                CurrentStratagemID = value?.ID ?? -1;

                if (currentStratagem != null)
                {
                    eventManager.Publish(new SetStratagemEvent(this, currentStratagem));
                }
            }
        }

        [DataMember]
        public int CurrentStratagemID { get; set; } = -1;

        public string CurrentStuntString => CurrentStunt?.Name ?? "----";

        [DataMember]
        public int CutRoutewayDays { get; set; }

        public int CutRoutewayDaysNeeded
        {
            get
            {
                int num = (int)(10 * (1 / this.TirednessFactor) - this.Army.Scales);
                if (num < 3)
                {
                    num = 3;
                }
                return num;
            }
        }

        public int Defence
        {
            get           // 综合光环（核心城/亲密/主官/武佐守训/君主）统一按加法池结算
            {
                float miscAuraMult = GetMiscAuraMultiplier(isOffence: false, null, out _);
                return Math.Max(1, (int)(this.defence * this.TirednessFactor * miscAuraMult));
            }
        }

        public int DesertAdaptability => Army.ActiveLandKind.DesertAdaptability - DecrementOfDesertAdaptability;

        public float DesertRate => Army.Kind.DesertRate;

        [DataMember]
        public Point Destination
        {
            get
            {
                return this.destination;
            }
            set
            {
                if (this.destination == value) return;
                this.destination = value;
                this.ClearFirstTierPath();
                this.ClearSecondTierPath();
                this.ClearThirdTierPath();
                this.HasPath = false;
                if (position == destination)
                {
                    eventManager.Publish(new EndPathEvent(this));
                }
            }
        }

        public string DestinationString => Session.Current.Scenario.PositionString(destination);

        [DataMember]
        public TroopDirection Direction { get; set; } = TroopDirection.East;

        public string DisplayName => Leader != null ? $"{Leader.Name}队" : "----";

        //[DataMember]
        public bool DrawAnimation
        {
            get
            {
                return Setting.Current.GlobalVariables.DrawTroopAnimation;
            }
            set
            {
                Setting.Current.GlobalVariables.DrawTroopAnimation = value;
            }
        }

        public Animation EffectTileAnimation
        {
            get
            {
                if (Effect == TroopEffect.Surrounded)
                {
                    return Session.Current.Scenario.GameCommonData.AllTileAnimations.GetValueOrDefault(15);
                }

                return null;
            }
        }

        public int Experience
        {
            get
            {
                return this.Army.Experience;
            }
            set
            {
                this.Army.Experience = value;
            }
        }

        public string FactionString => BelongedFaction?.Name ?? "----";

        public int FightingForce
        {
            get
            {
                long basePower = (long)this.Offence + this.Defence;
                long multiplier = 1L
                    + (this.CurrentArchitecture != null && this.CurrentArchitecture.Endurance > 0 ? 10 : 0)
                    + this.TroopIntelligence / 2 + this.Quantity / 500 + this.Combativity / 4 + this.Leader.TitleFightingMerit
                    + this.CombatMethods.Count * 5 + Stunts.Count * 20
                    + this.CriticalStrikeChance + this.AntiCriticalStrikeChance + this.ChaosAfterCriticalStrikeChance
                    + this.AvoidSurroundedChance / 2 + this.ChaosAfterSurroundAttackChance
                    + this.StratagemChanceIncrement + this.AntiStratagemChanceIncrement + this.ChaosAfterStratagemSuccessChance
                    + this.ChanceIncrementOfCriticalStrikeInViewArea * 4 + this.ChanceDecrementOfCriticalStrikeInViewArea * 4
                    + this.CombativityIncrementPerDayInViewArea * 4 + this.CombativityDecrementPerDayInViewArea * 4
                    + this.ChanceIncrementOfStratagemInViewArea * 4 + this.ChanceDecrementOfStratagemInViewArea * 4
                    + (int)(this.OffenceRateIncrementInViewArea * 100f) + (int)(this.OffenceRateDecrementInViewArea * 100f)
                    + (int)(this.DefenceRateIncrementInViewArea * 100f) + (int)(this.DefenceRateDecrementInViewArea * 100f)
                    + this.chanceTirednessStopIncrease / 10
                    + (int)(this.reduceInjuredOnAttack * 20f)
                    + (int)(this.reduceInjuredOnCritical * 10f)
                    + (int)(this.StealTroop * 200f) + (int)(this.StealInjured * 160f)
                    + (int)(this.TirednessIncreaseOnAttack * 5)
                    + stratagemTirednessIncrease * 5
                    + stratagemStealTroop * 20
                    + stratagemStealInjury * 10
                    + stratagemMoraleDecrease * 8
                    + stratagemCombativityDecrease * 3
                    + stratagemTroopDecrease * 10
                    + stratagemInjuryDecrease * 5
                    + stratagemLoyaltyDecrease * 10
                    + this.TirednessIncreaseChanceInViewArea / 4 + this.TirednessDecreaseChanceInViewArea / 4
                    + this.InjuryRecoverInViewArea / 20 + this.InjuryLostInViewArea / 20
                    + this.TroopRecoverInViewArea / 2 + this.TroopLostInViewArea / 2
                    + this.MoraleIncreaseInViewArea + this.MoraleDecreaseInViewArea
                    + this.ChaosRecoverInViewArea / 10 + this.ChaosInViewArea / 3;
                return (int)Math.Clamp(basePower * Math.Max(1L, multiplier), 1L, int.MaxValue);
            }
        }

        [DataMember]
        public int FirstIndex { get; set; }

        public Point FirstTierDestination
        {
            get
            {
                if (this.FirstTierPath != null)
                {
                    return this.FirstTierPath[this.FirstTierPath.Count - 1];
                }
                return this.Destination;
            }
        }

        [DataMember]
        public int Food { get; set; }

        [DataMember]
        public int zijin { get; set; }

        public int FoodCostPerDay => Army?.FoodCostPerDay ?? 0;

        public int FoodMax => FoodCostPerDay * RationDays;

        public int ForrestAdaptability => Army.ActiveLandKind.ForrestAdaptability - DecrementOfForrestAdaptability;

        public float ForrestRate => Army.Kind.ForrestRate;

        public int Fund { get; set; }

        public int GrasslandAdaptability => Army.ActiveLandKind.GrasslandAdaptability - DecrementOfGrasslandAdaptability;

        public float GrasslandRate => Army.Kind.GrasslandRate;

        private static int GetCombatTitleDisplayPriority(Title title)
        {
            if (title == null) return 0;
            // 同级优先展示个人战斗称号与合称，再君主/统领/储君/玩家，再朝廷武官
            return title.KindId switch
            {
                1 => 4,
                2 => 3,
                3 or 4 or 50 or 500 => 2,
                20 => 1,
                _ => 0
            };
        }

        public string CombatTitleString
        {
            get
            {
                if (Leader == null) return "----";

                Title best = null;
                foreach (var title in Leader.Titles)
                {
                    if (title == null) continue;
                    if (!title.Combat && !(title.Kind?.Combat ?? false)) continue;

                    if (best == null
                        || title.Level > best.Level
                        || (title.Level == best.Level && GetCombatTitleDisplayPriority(title) > GetCombatTitleDisplayPriority(best)))
                    {
                        best = title;
                    }
                }

                return best != null ? best.Name : "----";
            }
        }

        public bool HasCombatTitle
        {
            get
            {
                if (Leader == null) 
                    return false;

                foreach (var title in Leader.Titles)
                {
                    if (title.Kind.Combat)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        public int HostileTroopInViewFightingForce
        {
            get
            {
                int num = 0;
                foreach (Point point in this.ViewArea.Area)
                {
                    Troop troopByPosition = Session.Current.Scenario.GetTroopByPosition(point);
                    if ((troopByPosition != null) && (((this.BelongedFaction == null) && (troopByPosition.BelongedFaction != null)) || ((this.BelongedFaction != null) && !this.BelongedFaction.IsFriendly(troopByPosition.BelongedFaction))))
                    {
                        num += troopByPosition.FightingForce;
                    }
                }
                return num;
            }
        }

        public int InjuryChance => Army.InjuryChance + IncrementOfInjuryRate;

        public int InjuryQuantity
        {
            get
            {
                if (this.Army == null) return 0;
                return this.Army.InjuryQuantity;
            }
            set
            {
                this.Army.InjuryQuantity = value;
            }
        }

        public InformationLevel InvestigateLevel => HighLevelInformationOnInvestigate ? InformationLevel.High : InformationLevel.Medium;

        public int InvestigateRadius => 2 + IncrementOfInvestigateRadius;

        private bool IsAntiArrowAttack
        {
            get
            {
                if (this.BelongedFaction != null)
                {
                    switch (this.Army.Kind.Type)
                    {
                        case MilitaryType.Infantry:
                            return GameObject.GetChance(this.BelongedFaction.AntiArrowChanceIncrementOfBubing);

                        case MilitaryType.Crossbow:
                            return GameObject.GetChance(this.BelongedFaction.AntiArrowChanceIncrementOfNubing);

                        case MilitaryType.Cavalry:
                            return GameObject.GetChance(this.BelongedFaction.AntiArrowChanceIncrementOfQibing);

                        case MilitaryType.Navy:
                            return GameObject.GetChance(this.BelongedFaction.AntiArrowChanceIncrementOfShuijun);

                        case MilitaryType.SiegeEquipment:
                            return GameObject.GetChance(this.BelongedFaction.AntiArrowChanceIncrementOfQixie);
                    }
                }
                return false;
            }
        }

        private bool IsAntiCounterAttack
        {
            get
            {
                if (this.BelongedFaction != null)
                {
                    if (this.IsInArchitecture && this.CurrentArchitecture.NoCounterStrikeInArchitecture)
                    {
                        return true;
                    }
                    switch (this.Army.Kind.Type)
                    {
                        case MilitaryType.Infantry:
                            return GameObject.GetChance(this.BelongedFaction.NoCounterChanceIncrementOfBubing);

                        case MilitaryType.Crossbow:
                            return GameObject.GetChance(this.BelongedFaction.NoCounterChanceIncrementOfNubing);

                        case MilitaryType.Cavalry:
                            return GameObject.GetChance(this.BelongedFaction.NoCounterChanceIncrementOfQibing);

                        case MilitaryType.Navy:
                            return GameObject.GetChance(this.BelongedFaction.NoCounterChanceIncrementOfShuijun);

                        case MilitaryType.SiegeEquipment:
                            return GameObject.GetChance(this.BelongedFaction.NoCounterChanceIncrementOfQixie);
                    }
                }
                return false;
            }
        }

        public bool IsInArchitecture
        {
            get
            {
                var architecture = Session.Current.Scenario.GetArchitectureByPositionNoCheck(Position);

                return architecture != null && architecture.Endurance > 0 && architecture.IsFriendlyWithoutTruce(BelongedFaction);
            }
        }

        public bool IsRobber => BelongedFaction == null;

        public bool IsSurrounded
        {
            get
            {
                var factions = new List<Faction>();

                foreach (var point in GameArea.GetArea(Position, 1, true).Area)
                {
                    if (point == Position) continue;

                    var troop = Session.Current.Scenario.GetTroopByPosition(point);

                    if (troop == null) continue;

                    if (factions.Contains(troop.BelongedFaction)) continue;

                    factions.Add(troop.BelongedFaction);

                    if (troop.GetSurroundAttackingTroop(this).Count >= 3) return true;
                }

                return false;
            }
        }

        public string KindString
        {
            get
            {
                if (IsConstructing)
                {
                    return $"{Army.Kind.Name}[筑{ConstructingKindName}·{ConstructDaysLeft}日]";
                }
                if (IsDeployedEngineer)
                {
                    return $"{Army.Kind.Name}(工兵)";
                }
                return Army.Kind.Name;
            }
        }

        //以下添加
        public int TheMilitaryType
        {
            get
            {
                if(this.Army.Kind.Type==MilitaryType.Infantry){return 0;}
                else if(this.Army.Kind.Type==MilitaryType.Crossbow){return 1;}
                else if(this.Army.Kind.Type==MilitaryType.Cavalry){return 2;}
                else if(this.Army.Kind.Type==MilitaryType.Navy){return 3;}
                else if(this.Army.Kind.Type==MilitaryType.SiegeEquipment){return 4;}
                else{return 5;}
            }
        }

        //
        public int MarshAdaptability => Army.ActiveLandKind.MarshAdaptability - DecrementOfMarshAdaptability;

        public float MarshRate => Army.Kind.MarshRate;

        [DataMember]
        public int MilitaryID { get; set; }

        [DataMember]
        public int Morale
        {
            get
            {
                return Army?.Morale ?? 0;
            }
            set
            {
                if (this.Army != null)
                {
                    this.Army.Morale = value;
                }
            }
        }

        public int MountainAdaptability => Army.ActiveLandKind.MountainAdaptability - DecrementOfMountainAdaptability;

        public float MountainRate => Army.Kind.MountainRate;

        public int Movability => RealMovability * 5;

        [DataMember]
        public bool Moved { get; set; }

        public Point NextPosition
        {
            get
            {
                if (this.FirstTierPath.Count == 0) return new Point(0, 0);
                if (this.FirstIndex + 1 >= this.FirstTierPath.Count)
                {
                    return this.FirstTierPath[this.FirstIndex];
                }
                return this.FirstTierPath[this.FirstIndex + 1];
            }
        }

        public bool NextPositionHasTroop => Session.Current.Scenario.GetTroopByPositionNoCheck(NextPosition) != null;
        

        public bool ObliqueOffence => Army.Kind.ObliqueOffence || YesOrNoOfObliqueOffence;

        public string ObliqueOffenceString => StaticMethods.ToMark(ObliqueOffence);

        public bool ObliqueStratagem => Army.Kind.ObliqueStratagem || YesOrNoOfObliqueStratagem;

        public string ObliqueStratagemString => StaticMethods.ToMark(ObliqueStratagem);

        public bool ObliqueView => Army.Kind.ObliqueView || YesOrNoOfObliqueView;

        public string ObliqueViewString => StaticMethods.ToMark(ObliqueView);

        public int Tiredness
        {
            get
            {
                if (this.Army == null) return 0;
                return this.Army.Tiredness;
            }
            set
            {
                this.tiredness = value;

            }
        }

        public double TirednessFactor
        {
            get
            {
                if (Army == null) 
                    return 1;
                    
                return Math.Max(0.2, Math.Min(1, (210 - Army.Tiredness) / 180.0));
            }
        }

        private bool BuffAvail()
        {
            if (this.StartingArchitecture == null)
            {
                return false;
            }

            //待審查 添加 this.Leader == null
            if (this.Leader == null || this.Leader.ID != this.StartingArchitecture.MayorID)
            {
                return false;
            }

            if (!this.StartingArchitecture.ViewArea.HasPoint(this.Position))
            {
                return false;
            }
            return true;
        }

        private float GetCityOfficeCombatMultiplier(bool isOffence, out string auraLabel)
        {
            auraLabel = null;
            if (this.StartingArchitecture == null || this.Leader == null || !this.StartingArchitecture.ViewArea.HasPoint(this.Position))
            {
                return 1f;
            }

            float rawBonus = isOffence
                ? (this.Leader.Strength * 0.0022f + this.Leader.Braveness * 0.008f)
                : (this.Leader.Command * 0.0022f + this.Leader.Calmness * 0.008f);

            if (this.Leader.ID == this.StartingArchitecture.MayorID)
            {
                float factor = this.StartingArchitecture.GovernorOnDutyFactor;
                if (factor <= 0.001f) return 1f;
                float tierScale = this.StartingArchitecture.OfficeTierConfig.CombatAuraScale;
                float rankMult = this.StartingArchitecture.GetGovernorRankEfficiencyMultiplier(this.Leader);
                auraLabel = $"{this.StartingArchitecture.GovernorOfficeTitle}亲征光环";
                return 1f + rawBonus * factor * tierScale * rankMult;
            }

            if (this.StartingArchitecture.MilitaryDeputy == this.Leader)
            {
                float factor = this.StartingArchitecture.MilitaryDeputyOnDutyFactor;
                if (factor <= 0.001f) return 1f;
                float depScale = Architecture.CityOfficeSettings.MilitaryDeputy.PersonalCombatAuraScale;
                auraLabel = $"{this.StartingArchitecture.MilitaryDeputyOfficeTitle}亲征光环";
                return 1f + rawBonus * factor * depScale;
            }

            return 1f;
        }

        public int Offence
        {
            get           // 综合光环（核心城/亲密/主官/君主）统一按加法池结算
            {
                float miscAuraMult = GetMiscAuraMultiplier(isOffence: true, null, out _);
                return Math.Max(1, (int)(this.offence * this.TirednessFactor * miscAuraMult));
            }
        }

        public GameArea OffenceArea
        {
            get
            {
                if (this.offenceArea == null)
                {
                    this.offenceArea = GameArea.GetViewArea(this.Position, this.OffenceRadius, this.ObliqueOffence, null);
                    if (!this.ContactOffence)
                    {
                        foreach (Point point in this.ContactArea.Area)
                        {
                            this.offenceArea.Area.Remove(point);
                        }
                    }
                    else
                    {
                        this.offenceArea.Area.Remove(this.Position);
                    }
                }
                return this.offenceArea;
            }
            set
            {
                this.offenceArea = value;
            }
        }

        public bool OffenceOnlyBeforeMove
        {
            get
            {
                if (this.Army.Kind.OffenceOnlyBeforeMove && (this.BelongedFaction != null))
                {
                    switch (this.Army.Kind.Type)
                    {
                        case MilitaryType.Infantry:
                            return !this.BelongedFaction.AllowAttackAfterMoveOfBubing;

                        case MilitaryType.Crossbow:
                            return !this.BelongedFaction.AllowAttackAfterMoveOfNubing;

                        case MilitaryType.Cavalry:
                            return !this.BelongedFaction.AllowAttackAfterMoveOfQibing;

                        case MilitaryType.Navy:
                            return !this.BelongedFaction.AllowAttackAfterMoveOfShuijun;

                        case MilitaryType.SiegeEquipment:
                            return !this.BelongedFaction.AllowAttackAfterMoveOfQixie;
                    }
                }
                return this.Army.Kind.OffenceOnlyBeforeMove;
            }
        }

        public string OffenceOnlyBeforeMoveString => StaticMethods.ToMark(OffenceOnlyBeforeMove);

        public int OffenceRadius
        {
            get
            {
                if (this.BelongedFaction != null)
                {
                    switch (this.Army.Kind.Type)
                    {
                        case MilitaryType.Infantry:
                            return (this.Army.Kind.OffenceRadius + this.BelongedFaction.OffenceRadiusIncrementOfBubing + this.AttackRangeIncreaseByInfluence);

                        case MilitaryType.Crossbow:
                            return (this.Army.Kind.OffenceRadius + this.BelongedFaction.OffenceRadiusIncrementOfNubing + this.AttackRangeIncreaseByInfluence);

                        case MilitaryType.Cavalry:
                            return (this.Army.Kind.OffenceRadius + this.BelongedFaction.OffenceRadiusIncrementOfQibing + this.AttackRangeIncreaseByInfluence);

                        case MilitaryType.Navy:
                            return (this.Army.Kind.OffenceRadius + this.BelongedFaction.OffenceRadiusIncrementOfShuijun + this.AttackRangeIncreaseByInfluence);

                        case MilitaryType.SiegeEquipment:
                            return (this.Army.Kind.OffenceRadius + this.BelongedFaction.OffenceRadiusIncrementOfQixie + this.AttackRangeIncreaseByInfluence);
                    }
                }
                return this.Army.Kind.OffenceRadius + this.AttackRangeIncreaseByInfluence;
            }
        }

        public bool Operated { get; set; }

        [DataMember]
        public bool OperationDone { get; set; }

        public int PersonCount => Persons.Count;

        public int PlainAdaptability => Army.ActiveLandKind.PlainAdaptability - DecrementOfPlainAdaptability;

        public float PlainRate => Army.Kind.PlainRate;

        [DataMember]
        public Point Position
        {
            get
            {
                return this.position;
            }
            set
            {
                if (!this.Destroyed)
                {
                    // Army.Kind 随坐标变化，要在更新坐标前取旧兵种
                    MilitaryKind previousKind = Session.Current.IsWorking ? null : this.army?.Kind;
                    int previousMovability = previousKind == null ? 0 : this.Movability;

                    this.PreviousPosition = this.position;
                    this.position = value;

                    if (Session.Current.IsWorking)
                    {

                    }
                    else
                    {
                        if(this.army!=null)
                        {
                            bool runAnimation = Session.Current.Scenario.IsKnownToAnyPlayer(this);

                            //bool oldInWater = this.Army.bushiShuijunBingqieChuyuShuiyu(this.position);
                            // 关键修复：oldInWater 用旧位置，newInWater 用新位置
                            bool oldInWater = this.Army.bushiShuijunBingqieChuyuShuiyu(this.PreviousPosition);
                            bool newInWater = this.Army.bushiShuijunBingqieChuyuShuiyu(value);
                            bool changeArmyKind = oldInWater != newInWater;

                            if (changeArmyKind)
                            {
                                this.preResetArmyKindData(previousKind);
                            }

                            if (changeArmyKind)
                            {
                                this.postResetArmyKindData();

                                // 剩余移动力按比例换算到新兵种，负数是本回合不能再动的标记，不参与换算
                                if (this.MovabilityLeft > 0 && previousMovability > 0)
                                {
                                    this.MovabilityLeft = this.MovabilityLeft * this.Movability / previousMovability;
                                }
                            }

                            // position updatd
                            runAnimation = runAnimation || Session.Current.Scenario.IsKnownToAnyPlayer(this);

                            if (runAnimation)
                            {
                                if (this.position != this.PreviousPosition)
                                {
                                    this.Action = TroopAction.Move;
                                }
                                if (position == destination)
                                {
                                    eventManager.Publish(new EndPathEvent(this));
                                }
                            }

                            int num = this.position.X - this.PreviousPosition.X;
                            int num2 = this.position.Y - this.PreviousPosition.Y;
                            Session.Current.Scenario.SetMapTileTroop(this);
                            if ((Math.Abs(num) + Math.Abs(num2)) > 0)
                            {
                                if (runAnimation)
                                {
                                    TryToPlaySound(Position, Army.Kind.Sounds.MovingSoundPath);
                                }
                                this.CheckCurrentPosition();
                                if (this.Destroyed)
                                {
                                    return;
                                }
                                this.ResetTerrainData();
                                this.RefreshTerrainRelatedData();
                                this.MoveContactArea(num, num2);
                                this.MoveOffenceArea(num, num2);
                                this.MoveStratagemArea(num, num2);
                                this.MoveViewArea(num, num2);
                            }
                            if (Session.Current.Scenario.GetTroopByPosition(this.position) == this)
                            {
                                this.StepNotFinished = true;
                            }
                            else
                            {
                                this.StepNotFinished = false;
                            }
                            if (this.FirstTierPath != null && runAnimation)
                            {
                                this.UpdateAnimation();
                            }
                        }
                    }
                }
            }
        }

        [DataMember]
        public TroopPreAction PreAction
        {
            get
            {
                return this.preAction;
            }
            set
            {
                this.preAction = value;
                this.currentTileAnimationIndex = 0;
                this.currentTileStayIndex = 0;
                switch (value)
                {
                    case TroopPreAction.CriticalHit:
                        this.CurrentTileAnimationKind = TileAnimationKind.暴击;
                        break;

                    case TroopPreAction.Ambush:
                        this.CurrentTileAnimationKind = TileAnimationKind.伏击;
                        break;

                    case TroopPreAction.Recover:
                        this.CurrentTileAnimationKind = TileAnimationKind.恢复;
                        break;

                    case TroopPreAction.CauseChaos:
                        this.CurrentTileAnimationKind = TileAnimationKind.致乱;
                        break;

                    case TroopPreAction.Inspire:
                        this.CurrentTileAnimationKind = TileAnimationKind.鼓舞;
                        break;
                }
                if (this.preAction != TroopPreAction.None && Session.Current.Scenario != null)
                {
                    if (Session.MainGame.mainGameScreen.mainMapLayer.TileInScreen(Position)
                        && (((Session.GlobalVariables.SkyEye || Session.Current.Scenario.NoCurrentPlayer) || Session.Current.Scenario.CurrentPlayer.IsFriendlyWithoutTruce(BelongedFaction)) || Session.Current.Scenario.CurrentPlayer.IsPositionKnown(Position)))
                    {
                        if (Session.Current.Scenario.GameCommonData.AllTileAnimations.TryGetValue((int)CurrentTileAnimationKind, out var animation))
                        {
                            TryToPlaySound(Position, getSoundPath(animation));
                        }
                    }
                }
            }
        }

        public int PureFightingForce
        {
            get
            {
                return Math.Max(1, (((1 + this.Offence) + this.Defence) * (((((((((((1 + (((this.CurrentArchitecture != null) && (this.CurrentArchitecture.Endurance > 0)) ? 10 : 0)) + (this.Quantity / 500)) + (this.Combativity / 4)) + this.Leader.TitleFightingMerit) + (this.CombatMethods.Count * 5)) + (Stunts.Count * 20)) + this.CriticalStrikeChance) + this.AntiCriticalStrikeChance) + this.ChaosAfterCriticalStrikeChance) + (this.AvoidSurroundedChance / 2)) + this.ChaosAfterSurroundAttackChance)));
            }
        }
        [DataMember]
        public int Quantity
        {
            get
            {
                return this.Army == null ? 0 : this.Army.Quantity;
            }
            set
            {
                if (this.Army != null)
                {
                    this.Army.Quantity = value;
                }
            }
        }

        public int RationDays
        {
            get
            {
                if (Army == null) 
                    return 0;

                int baseDays = Army.KindID == 28 ? Army.RealMilitaryKind.RationDays : Army.RationDays;
                    
                return baseDays + IncrementOfRationDays;
            }
        }

        public int RationDaysLeft => FoodCostPerDay == 0 ? RationDays : (Food / FoodCostPerDay);

        public string RationDaysString => $"{RationDaysLeft}/{RationDays}";
        
        [DataMember]
        public Point RealDestination
        {
            get
            {
                return this.realDestination;
            }
            set
            {
                this.realDestination = value;
                this.Destination = value;
            }
        }

        public string RealDestinationString => Session.Current.Scenario.PositionString(realDestination);

        public int RealMovability
        {
            get
            {
                if (this.IsConstructing || this.Army == null || this.Army.Kind.Movability <= 0)
                {
                    return 0;
                }
                return (int)((this.Army.Kind.Movability + this.IncrementOfMovability + this.MovabilityByViewArea) * this.RateOfMovability *
                    (this.BelongedFaction == null ? 1 : this.BelongedFaction.SpeedOfMillitaryType[(int)this.Army.Kind.Type]));
            }
        }

        public int RidgeAdaptability => Army.ActiveLandKind.RidgeAdaptability - DecrementOfRidgeAdaptability;

        public float RidgeRate => Army.Kind.RidgeRate;

        public InformationLevel ScoutLevel
        {
            get
            {
                if (this.BelongedFaction != null)
                {
                    if (this.BelongedFaction.LevelOfView < InformationLevel.High)
                    {
                        return InformationLevel.Medium;
                    }
                    return this.BelongedFaction.LevelOfView;
                }
                if (this.HighLevelInformationOnScout)
                {
                    return InformationLevel.High;
                }
                return InformationLevel.Medium;
            }
        }
        [DataMember]
        public int SecondIndex { get; set; }

        private int[,] SecondTierMapCost => BelongedFaction.SecondTierMapCost;

        public string SectionString
        {
            get
            {
                if (StartingArchitecture != null && StartingArchitecture.BelongedFaction == BelongedFaction)
                {
                    return StartingArchitecture.SectionString;
                }
                return "----";
            }
        }

        [DataMember]
        public Point SelfCastPosition { get; set; }

        public bool ShowNumber
        {
            get
            {
                return this.showNumber;
            }
            set
            {
                this.showNumber = value;
                if (!value)
                {
                    if (this.IncrementNumberList != null)
                    {
                        this.IncrementNumberList.Clear();
                    }
                    if (this.DecrementNumberList != null)
                    {
                        this.DecrementNumberList.Clear();
                    }
                }
            }
        }

        public int SimulatingFightingForce
        {
            get
            {
                long basePower = 1L + this.Offence + this.Defence;
                long multiplier = 1L
                    + (((this.CurrentArchitecture != null) && (this.CurrentArchitecture.Endurance > 0)) ? 10 : 0)
                    + (this.TroopIntelligence / 2)
                    + (this.Quantity / 500)
                    + (this.Combativity / 4)
                    + this.Leader.TitleFightingMerit
                    + (this.CombatMethods.Count * 5)
                    + (Stunts.Count * 20)
                    + this.CriticalStrikeChance
                    + this.AntiCriticalStrikeChance
                    + this.ChaosAfterCriticalStrikeChance
                    + (this.AvoidSurroundedChance / 2)
                    + this.ChaosAfterSurroundAttackChance
                    + this.StratagemChanceIncrement
                    + this.AntiStratagemChanceIncrement
                    + this.ChaosAfterStratagemSuccessChance
                    + (this.ChanceIncrementOfCriticalStrikeInViewArea * 4)
                    + (this.ChanceDecrementOfCriticalStrikeInViewArea * 4)
                    + (this.CombativityIncrementPerDayInViewArea * 4)
                    + (this.CombativityDecrementPerDayInViewArea * 4)
                    + (this.ChanceIncrementOfStratagemInViewArea * 4)
                    + (this.ChanceDecrementOfStratagemInViewArea * 4)
                    + ((int)(this.OffenceRateIncrementInViewArea * 100f))
                    + ((int)(this.OffenceRateDecrementInViewArea * 100f))
                    + ((int)(this.DefenceRateIncrementInViewArea * 100f))
                    + ((int)(this.DefenceRateDecrementInViewArea * 100f))
                    + this.chanceTirednessStopIncrease / 10
                    + (int)(this.reduceInjuredOnAttack * 20f)
                    + (int)(this.reduceInjuredOnCritical * 10f)
                    + (int)(this.StealTroop * 200f) + (int)(this.StealInjured * 160f)
                    + (int)(this.TirednessIncreaseOnAttack * 5)
                    + stratagemTirednessIncrease * 5
                    + stratagemStealTroop * 20
                    + stratagemStealInjury * 10
                    + stratagemMoraleDecrease * 8
                    + stratagemCombativityDecrease * 3
                    + stratagemTroopDecrease * 10
                    + stratagemInjuryDecrease * 5
                    + stratagemLoyaltyDecrease * 10
                    + this.TirednessIncreaseChanceInViewArea / 4 + this.TirednessDecreaseChanceInViewArea / 4
                    + this.InjuryRecoverInViewArea / 20 + this.InjuryLostInViewArea / 20
                    + this.TroopRecoverInViewArea / 2 + this.TroopLostInViewArea / 2
                    + this.MoraleIncreaseInViewArea + this.MoraleDecreaseInViewArea
                    + this.ChaosRecoverInViewArea / 10 + this.ChaosInViewArea / 3;
                return (int)Math.Clamp(basePower * Math.Max(1L, multiplier), 1L, int.MaxValue);
            }
        }

        public int Speed
        {
            get
            {
                if (Army == null) return 0;

                return (int)(CurrentRate * Army.Kind.Speed * Army.Morale / ((float)Army.MoraleCeiling)) + SpeedByViewArea + IncrementOfSpeed;
            }
        }

        [DataMember]
        public TroopStatus Status
        {
            get
            {
                return this.status;
            }
            set
            {
                this.status = value;
                switch (value)
                {
                    case TroopStatus.Normal:
                        this.CurrentTileAnimationKind = TileAnimationKind.无;
                        break;

                    case TroopStatus.Chaos:
                        this.CurrentTileAnimationKind = TileAnimationKind.混乱;
                        break;

                    case TroopStatus.Ambushing:
                        this.CurrentTileAnimationKind = TileAnimationKind.埋伏;
                        break;

                    case TroopStatus.Rumour:
                        this.CurrentTileAnimationKind = TileAnimationKind.伪报;
                        break;

                    case TroopStatus.Attract:
                        this.CurrentTileAnimationKind = TileAnimationKind.挑衅;
                        break;
                }
                if (this.CurrentTileAnimationKind != TileAnimationKind.无 && Session.Current.Scenario != null)
                {
                    if (Session.MainGame.mainGameScreen.mainMapLayer.TileInScreen(this.Position) && (((Session.GlobalVariables.SkyEye || Session.Current.Scenario.NoCurrentPlayer) || Session.Current.Scenario.CurrentPlayer.IsFriendlyWithoutTruce(this.BelongedFaction)) || Session.Current.Scenario.CurrentPlayer.IsPositionKnown(this.Position)))
                    {
                        if (Session.Current.Scenario.GameCommonData.AllTileAnimations.TryGetValue((int)CurrentTileAnimationKind, out var animation))
                        {
                            TryToPlaySound(Position, getSoundPath(animation));
                        }
                    }
                }
            }
        }

        public Animation StatusTileAnimation
        {
            get
            {
                var dict = new Dictionary<TroopStatus, int>()
                {
                    { TroopStatus.Chaos, 7 },
                    { TroopStatus.Ambushing, 4 },
                    { TroopStatus.Rumour, 27 },
                    { TroopStatus.Attract, 28 },
                };

                if (dict.TryGetValue(Status, out var animationId) && Session.Current.Scenario.GameCommonData.AllTileAnimations.TryGetValue(animationId, out var animation))
                {
                    return animation;
                }

                return null;
            }
        }
        [DataMember]
        public bool StepNotFinished { get; set; } = true;

        public GameArea StratagemArea
        {
            get
            {
                if (this.stratagemArea == null)
                {
                    this.stratagemArea = GameArea.GetViewArea(this.Position, this.StratagemRadius, this.ObliqueStratagem, null);
                }
                return this.stratagemArea;
            }
            set
            {
                this.stratagemArea = value;
            }
        }

        // 部队谋略（TroopIntelligence）已按武将疲劳折算，这里不再重复扣除疲劳
        public int StratagemChanceIncrement => stratagemChanceIncrement;

        public int StratagemRadius => Army.Kind.StratagemRadius + IncrementOfStratagemRadius;

        [DataMember]
        public int StuntDayLeft { get; set; }

        public Animation StuntTileAnimation
        {
            get
            {
                return CurrentStunt == null 
                    ? null
                    : Session.Current.Scenario.GameCommonData.AllTileAnimations.GetValueOrDefault(CurrentStunt.Animation);
            }
        }

        public Architecture TargetArchitecture
        {
            get
            {
                if (this.Status == TroopStatus.Rumour && this.StartingArchitecture != null)
                {
                    return this.StartingArchitecture;
                }
                if (this.targetArchitecture == null)
                {
                    this.targetArchitecture = Session.Current.Scenario.Architectures.GetValueOrDefault(targetArchitectureID);
                }
                return this.targetArchitecture;
            }
            set
            {
                if (this.targetArchitecture == null && value == null) return;
                this.targetArchitecture = value;
                this.HasPath = false;
                targetArchitectureID = value?.ID ?? -1;
            }
        }

        [DataMember]
        public int TargetArchitectureID
        {
            get
            {
                return targetArchitectureID;
            }
            set
            {
                targetArchitectureID = value;
            }
        }

        public string TargetArchitectureString => TargetArchitecture?.Name ?? "----";

        public string TargetString => TargetTroop?.DisplayName ?? TargetArchitectureString;

        public Troop TargetTroop
        {
            get
            {
                if (this.Status == TroopStatus.Attract)
                {
                    return this.ForceTroopTarget;
                }
                else if (this.status == TroopStatus.Rumour)
                {
                    return null;
                }
                if (this.targetTroop == null)
                {
                    this.targetTroop = Session.Current.Scenario.Troops.GetValueOrDefault(targetTroopID);
                }
                else if (this.targetTroop.Destroyed)
                {
                    bool found = false;
                    foreach (Point p in this.OffenceArea.Area)
                    {
                        Architecture a = Session.Current.Scenario.GetArchitectureByPosition(p);
                        Troop t = Session.Current.Scenario.GetTroopByPosition(p);
                        if (t != null && this.BelongedFaction != null && !this.BelongedFaction.IsFriendly(t.BelongedFaction) && !this.CounterAttackAvailFromAnyPosition(t))
                        {
                            this.TargetTroop = t;
                            found = true;
                            break;
                        }
                        else if (a != null && this.Army.Kind.ArchitectureCounterDamageRate <= 0 && !this.BelongedFaction.IsFriendly(a.BelongedFaction))
                        {
                            this.TargetArchitecture = a;
                            found = true;
                            break;
                        }
                    }
                    if (!found)
                    {
                        this.targetTroopID = -1;
                        this.targetTroop = null;
                    }
                }
                return this.targetTroop;
            }
            set
            {
                if (this.targetTroop == null && value == null) return;
                this.targetTroop = value;
                this.HasPath = false;
                targetTroopID = value?.ID ?? -1;
            }
        }

        [DataMember]
        public int TargetTroopID
        {
            get
            {
                return this.targetTroopID;
            }
            set
            {
                this.targetTroopID = value;
            }
        }

        public string TargetTroopString => TargetTroop?.DisplayName ?? "----";

        [DataMember]
        public int TechnologyIncrement { get; set; }

        [DataMember]
        public int ThirdIndex { get; set; }

        private int[,] ThirdTierMapCost => BelongedFaction.ThirdTierMapCost;

        public Animation TileAnimation => Session.Current.Scenario.GameCommonData.AllTileAnimations.GetValueOrDefault((int)CurrentTileAnimationKind);

        public int TotalQuantity => Army.TotalQuantity;

        public int TroopCommand => troopCommand;

        public int TroopIntelligence => troopIntelligence;

        public bool TroopNoAccidentalInjury => BaseNoAccidentalInjury || NoAccidentalInjury;

        public int TroopStrength => troopStrength;

        public PlatformTexture TroopTexture => GetTroopTexture();

        public List<Point> UnfinishedFirstTierPath => FirstTierPath.GetRange(FirstIndex + 1, FirstTierPath.Count - FirstIndex - 1);

        public List<Point> UnfinishedSecondTierPath => SecondTierPath.GetRange(SecondIndex, SecondTierPath.Count - SecondIndex);

        public List<Point> UnfinishedThirdTierPath => ThirdTierPath.GetRange(ThirdIndex, ThirdTierPath.Count - ThirdIndex);

        public int RecruitLimit => Army.Kind.RecruitLimit;

        public GameArea ViewArea
        {
            get
            {
                if (this.viewArea == null)
                {
                    this.viewArea = GameArea.GetViewArea(this.Position, this.ViewRadius, this.ObliqueView, this.BelongedFaction);
                }
                return this.viewArea;
            }
            set
            {
                this.viewArea = value;
            }
        }

        public int ViewRadius
        {
            get
            {
                int radius = Army.Kind.ViewRadius + ViewRangeIncreaseByInfluence;

                if (BelongedFaction != null)
                {
                    radius += BelongedFaction.IncrementOfViewRadius + BelongedFaction.ViewAreaOfMillitaryType[(int)Army.Kind.Type];
                }

                return radius;
            }
        }

        [DataMember]
        public int WaitForDeepChaosFrameCount
        {
            get
            {
                return this.waitForDeepChaosFrameCount;
            }
            set
            {
                this.waitForDeepChaosFrameCount = value;
                if (value == 0 && this.WaitForDeepChaos)
                {
                    if (this.Status != TroopStatus.Chaos && this.DeepChaosTargetTroop != null && !this.DeepChaosTargetTroop.Destroyed
                        && !this.IsFriendly(this.DeepChaosTargetTroop.BelongedFaction))
                    {
                        eventManager.Publish(new CastDeepChaosEvent(this, DeepChaosTargetTroop));

                        this.PreAction = TroopPreAction.CauseChaos;
                        this.Action = TroopAction.Cast;
                        if (this.DeepChaosTargetTroop.Action == TroopAction.Stop)
                        {
                            this.DeepChaosTargetTroop.Action = TroopAction.BeCasted;
                        }
                    }
                    else
                    {
                        this.WaitForDeepChaos = false;
                        this.DeepChaosTargetTroop = null;
                    }
                }
            }
        }

        public int WastelandAdaptability => Army.ActiveLandKind.WastelandAdaptability - DecrementOfWastelandAdaptability;

        public float WastelandRate => Army.Kind.WastelandRate;

        public int WaterAdaptability => Army.IsDeployed ? 100 : (Army.Kind.WaterAdaptability - DecrementOfWaterAdaptability);

        public float WaterRate => Army.Kind.WaterRate;

        public int Weighing
        {
            get
            {
                int num = 1;
                int num2 = 1;
                if (this.ChanceIncrementOfCriticalStrikeInViewArea > 0 || this.ChanceDecrementOfCriticalStrikeInViewArea > 0 ||
                    this.CombativityIncrementPerDayInViewArea > 0 || this.CombativityDecrementPerDayInViewArea > 0 ||
                    this.ChanceIncrementOfStratagemInViewArea > 0 || this.ChanceDecrementOfStratagemInViewArea > 0 ||
                    this.OffenceRateIncrementInViewArea > 0f || this.OffenceRateDecrementInViewArea > 0f ||
                    this.DefenceRateIncrementInViewArea > 0f || this.DefenceRateDecrementInViewArea > 0f ||
                    this.MoraleIncreaseInViewArea > 0 || this.MoraleDecreaseInViewArea > 0 ||
                    this.TirednessDecreaseChanceInViewArea > 0 || this.TirednessIncreaseChanceInViewArea > 0 ||
                    this.InjuryRecoverInViewArea > 0 || this.InjuryLostInViewArea > 0 ||
                    this.TroopRecoverInViewArea > 0 || this.TroopLostInViewArea > 0 ||
                    this.ChaosInViewArea > 0 || this.ChaosRecoverInViewArea > 0)
                {
                    num += 2;
                }
                foreach (Person person in this.Persons)
                {
                    if (person == this.BelongedFaction.Leader)
                    {
                        num++;
                        break;
                    }
                }
                if (!this.ControlAvail())
                {
                    num2++;
                }
                return ((num * this.FightingForce) / num2);
            }
        }

        public TroopWill Will { get; set; } = TroopWill.行军;

        public Architecture RealWillArchitecture
        {
            get
            {
                if (this.willArchitecture == null)
                {
                    this.willArchitecture = Session.Current.Scenario.Architectures.GetValueOrDefault(willArchitectureID);
                    if (this.willArchitecture == null)
                    {
                        this.WillArchitecture = this.StartingArchitecture;
                    }
                }
                return this.willArchitecture;
            }
        }

        public Architecture WillArchitecture
        {
            get
            {
                if (Status == TroopStatus.Rumour && StartingArchitecture != null)
                {
                    return StartingArchitecture;
                }

                if (willArchitecture == null)
                {
                    willArchitecture = Session.Current.Scenario.Architectures.GetValueOrDefault(willArchitectureID);
                    if (willArchitecture == null)
                    {
                        WillArchitecture = StartingArchitecture;
                    }
                }
                return willArchitecture;
            }
            set
            {
                willArchitecture = value;
                willArchitectureID = value?.ID ?? -1;
            }
        }

        [DataMember]
        public int WillArchitectureID
        {
            get
            {
                return willArchitectureID;
            }
            set
            {
                willArchitectureID = value;
            }
        }

        public string WillArchitectureString
        {
            get
            {
                if (this.willArchitectureID < 0)
                {
                    return "----";
                }
                return this.WillArchitecture.Name;
            }
        }

        public string StartArchitectureString => StartingArchitecture?.Name ?? "----";

        public string WillString => WillTroop?.DisplayName ?? WillArchitectureString;

        public Troop RealWillTroop
        {
            get
            {
                if (willTroop == null)
                {
                    willTroop = Session.Current.Scenario.Troops.GetValueOrDefault(willTroopID);
                }
                else if (willTroop.Destroyed)
                {
                    willTroopID = -1;
                    willTroop = null;
                }
                return willTroop;
            }
        }

        public Troop WillTroop
        {
            get
            {
                if (Status == TroopStatus.Attract)
                {
                    return ForceTroopTarget;
                }
                else if (Status == TroopStatus.Rumour)
                {
                    return null;
                }

                if (willTroop == null)
                {
                    willTroop = Session.Current.Scenario.Troops.GetValueOrDefault(willTroopID);
                }
                else if (willTroop.Destroyed)
                {
                    willTroopID = -1;
                    willTroop = null;
                }
                return willTroop;
            }
            set
            {
                willTroop = value;
                willTroopID = value?.ID ?? -1;
            }
        }

        [DataMember]
        public int WillTroopID
        {
            get
            {
                return willTroopID;
            }
            set
            {
                willTroopID = value;
            }
        }

        public string WillTroopString => WillTroop?.DisplayName ?? "----";
        

        [DataMember]
        public string mingling { get; set; }

        private class CreditPack
        {
            public int Credit;
            public CombatMethod CurrentCombatMethod;
            public Stratagem CurrentStratagem;
            public double Distance;
            public bool HasUnAttackableTroop;
            public Point Position;
            public Point SelfCastPosition;
            public Architecture TargetArchitecture;
            public Troop TargetTroop;

            public override string ToString()
            {
                return ((string.Concat(new object[] { this.Position.ToString(), " ", this.Credit, this.TargetTroop }) != null) ? this.TargetTroop.DisplayName : (((this.TargetArchitecture) != null) ? this.TargetArchitecture.Name : ""));
            }
        }

        public float InfluenceKindValue(int id)
        {
            float result = 0;
            foreach (var i in Session.Current.Scenario.GameCommonData.AllInfluences.Values)
            {
                if (i.Kind.ID == id)
                {
                    foreach (ApplyTroop j in i.ApplyTroops)
                    {
                        if (j.troop == this)
                        {
                            result += i.GetFloatParam();
                        }
                    }
                }
            }
            return result;
        }
        public bool DrawSelected = false;

        public bool SelectedMove = false;
        public bool SelectedAttack = false;

        /// <summary>
        /// 添加特技
        /// </summary>
        /// <param name="stunt"></param>
        /// <returns></returns>
        public bool AddStunt(Stunt stunt)
        {
            return Stunts.TryAdd(stunt.ID, stunt);
        }

        /// <summary>
        /// 移除特技
        /// </summary>
        /// <param name="stunt"></param>
        /// <returns></returns>
        public bool RemoveStunt(Stunt stunt)
        {
            return Stunts.Remove(stunt.ID);
        }
    }
}