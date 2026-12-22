using GameGlobal;
using GameObjects.ArchitectureDetail;
using GameObjects.FactionDetail;
using GameObjects.MapDetail;
using GameObjects.SectionDetail;
using GameObjects.TroopDetail;
using GameObjects.PersonDetail;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Linq;
using GameObjects.Influences;
using System.Text;
using GameObjects.Conditions;
using System.Runtime.Serialization;
using GameManager;
using GameEnums;
using Extensions;
using GameDatas;
using GameEvents;

namespace GameObjects
{

    [DataContract]
    public class Faction : GameObject
    {

        private EventManager eventManager = EventManager.Instance;
       // public int PrinceID = -1;
        //public int AllRoundOfficerCount;
        [DataMember]
        public int ZhaoxianFailureCount = 0;
        [DataMember]
        public int YearOfficialLimit = 0;
        private Person prince = null;
        public bool AIFinished;
#pragma warning disable CS0169 // The field 'Faction.AIThread' is never used
        //private Thread AIThread;
#pragma warning restore CS0169 // The field 'Faction.AIThread' is never used
        public CombatStance BattleState = CombatStance.Peace;

        public bool AllowAttackAfterMoveOfBubing;
        public bool AllowAttackAfterMoveOfNubing;
        public bool AllowAttackAfterMoveOfQibing;
        public bool AllowAttackAfterMoveOfQixie;
        public bool AllowAttackAfterMoveOfShuijun;
        public int AntiArrowChanceIncrementOfBubing;
        public int AntiArrowChanceIncrementOfNubing;
        public int AntiArrowChanceIncrementOfQibing;
        public int AntiArrowChanceIncrementOfQixie;
        public int AntiArrowChanceIncrementOfShuijun;
        public int AntiCriticalStrikeChanceIncrementWhileCombatMethodOfBubing;
        public int AntiCriticalStrikeChanceIncrementWhileCombatMethodOfNubing;
        public int AntiCriticalStrikeChanceIncrementWhileCombatMethodOfQibing;
        public int AntiCriticalStrikeChanceIncrementWhileCombatMethodOfQixie;
        public int AntiCriticalStrikeChanceIncrementWhileCombatMethodOfShuijun;
        public int troopSequence = -1;


        private int[,] architectureAdjustCost;

        public void Init()
        {
            eventManager = EventManager.Instance;

            Architectures = new List<Architecture>();

            techniqueMilitaryKinds = new();

            BattleState = CombatStance.Peace;

            AvailableTechniques = new();

            KnownTroops = new Dictionary<int, Troop>();

            Sections = new();

            KnownTroops = new Dictionary<int, Troop>();

            LevelOfView = InformationLevel.Medium;

            RoutewayPathBuilder = new RoutewayPathFinder();

            ClosedRouteways = new Dictionary<Point, object>();

            SecondTierKnownPaths = new Dictionary<ClosedPathEndpoints, List<Point>>();

            ThirdTierKnownPaths = new Dictionary<ClosedPathEndpoints, List<Point>>();

            Troops = new();

            count = new Dictionary<PersonGeneratorType, int>();

            RateOfCombativityRecoveryAfterAttacked = 0;
            RateOfCombativityRecoveryAfterStratagemFail = 0;
            RateOfCombativityRecoveryAfterStratagemSuccess = 0;
            RateOfFoodTransportBetweenArchitectures = 1;
            RateOfRoutewayConsumption = 1;

            techniqueFundCostRateDecrease = new List<float>();
            techniquePointCostRateDecrease = new List<float>();
            techniqueTimeRateDecrease = new List<float>();
            techniqueReputationRateDecrease = new List<float>();

            CriticalOfMillitaryType = new int[5];
            AntiCriticalOfMillitaryType = new int[5];
            ArchitectureDamageOfMillitaryType = new float[5];
            SpeedOfMillitaryType = new float[5];
            for (int i = 0; i < 5; ++i)
            {
                ArchitectureDamageOfMillitaryType[i] = 1;
                SpeedOfMillitaryType[i] = 1;
            }
            ViewAreaOfMillitaryType = new int[5];
            StratagemOfMillitaryType = new int[5];
            AntiStratagemOfMillitaryType = new int[5];

            this.FactionColor = Session.Current.Scenario.GameCommonData.AllColors[this.ColorIndex];

            this.RoutewayPathBuilder = new RoutewayPathFinder();
            this.RoutewayPathBuilder.OnGetCost += new RoutewayPathFinder.GetCost(this.RoutewayPathBuilder_OnGetCost);
            this.RoutewayPathBuilder.OnGetPenalizedCost += new RoutewayPathFinder.GetPenalizedCost(this.RoutewayPathBuilder_OnGetPenalizedCost);
        }

        [DataMember]
        public string ArchitecturesString { get; set; }

        public List<Architecture> Architectures { get; set; } = new();

        private int armyScale = 0;

        [DataMember]
        public bool AutoRefuse;

        [DataMember]
        public string AvailableTechniquesString { get; set; }

        /// <summary>
        /// 科技
        /// </summary>
        public Dictionary<int, Technique> AvailableTechniques { get; set; } = new();

        [DataMember]
        public string BaseMilitaryKindsString { get; set; }

        public Dictionary<int, MilitaryKind> BaseMilitaryKinds { private get; set; } = new();

        private Dictionary<int, MilitaryKind> techniqueMilitaryKinds = new();

        public Dictionary<Point, object> ClosedRouteways = new Dictionary<Point, object>();
        public int CriticalStrikeChanceIncrementWhileCombatMethodOfBubing;
        public int CriticalStrikeChanceIncrementWhileCombatMethodOfNubing;
        public int CriticalStrikeChanceIncrementWhileCombatMethodOfQibing;
        public int CriticalStrikeChanceIncrementWhileCombatMethodOfQixie;
        public int CriticalStrikeChanceIncrementWhileCombatMethodOfShuijun;
        public float DefenceRateOfBubing;
        public float DefenceRateOfNubing;
        public float DefenceRateOfQibing;
        public float DefenceRateOfQixie;
        public float DefenceRateOfShuijun;
        public float DefenceRateWhileCombatMethodOfBubing;
        public float DefenceRateWhileCombatMethodOfNubing;
        public float DefenceRateWhileCombatMethodOfQibing;
        public float DefenceRateWhileCombatMethodOfQixie;
        public float DefenceRateWhileCombatMethodOfShuijun;
        [DataMember]
        public bool Destroyed;
        public Color FactionColor;
        public int IncrementOfAntiCriticalStrikeChance;
        public int IncrementOfChaosDaysAfterPhisicalAttack;
        public int IncrementOfCombativityCeiling;
        public int IncrementOfCriticalStrikeChance;
        public int IncrementOfResistStratagemChance;
        public int IncrementOfRoutewayRadius;
        public int IncrementOfRoutewayWorkforce;
        public int IncrementOfStratagemSuccessChance;
        public int IncrementOfViewRadius;

        [DataMember]
        public string InformationsString { get; set; }

        /// <summary>
        /// 情报
        /// </summary>
        public List<Information> Informations { get; set; } = new();

        private Dictionary<Point, InformationTile> knownAreaData;
        public Dictionary<int, Troop> KnownTroops = new Dictionary<int, Troop>();
        private Person leader = null;

        [DataMember]
        public string LegionsString { get; set; }

        public List<Legion> Legions { get; set; } = new();

        public InformationLevel LevelOfView = InformationLevel.Medium;
        private int[,] mapData;
        // public MilitaryList Militaries = new MilitaryList();

        public int NoCounterChanceIncrementOfBubing;
        public int NoCounterChanceIncrementOfNubing;
        public int NoCounterChanceIncrementOfQibing;
        public int NoCounterChanceIncrementOfQixie;
        public int NoCounterChanceIncrementOfShuijun;
        public int OffenceRadiusIncrementOfBubing;
        public int OffenceRadiusIncrementOfNubing;
        public int OffenceRadiusIncrementOfQibing;
        public int OffenceRadiusIncrementOfQixie;
        public int OffenceRadiusIncrementOfShuijun;
        public float OffenceRateOfBubing;
        public float OffenceRateOfNubing;
        public float OffenceRateOfQibing;
        public float OffenceRateOfQixie;
        public float OffenceRateOfShuijun;
        public float OffenceRateWhileCombatMethodOfBubing;
        public float OffenceRateWhileCombatMethodOfNubing;
        public float OffenceRateWhileCombatMethodOfQibing;
        public float OffenceRateWhileCombatMethodOfQixie;
        public float OffenceRateWhileCombatMethodOfShuijun;

        [DataMember]
        public int PlanTechniqueString { get; set; }

        public Technique PlanTechnique;
        public Architecture PlanTechniqueArchitecture;
        public Architecture PlanExpandArchitecture;

        /// <summary>
        /// 当前战略主攻/重点交战敌对势力（不序列化，每回合刷新）
        /// </summary>
        public Faction MainEnemyFaction;

        public void RefreshMainEnemyFaction()
        {
            if (IsAlien || Session.Current.Scenario.IsPlayer(this) || ArchitectureCount == 0)
            {
                MainEnemyFaction = null;
                return;
            }

            var borderStats = new Dictionary<Faction, (int frontCount, int enemyScale, bool attackedUs, bool holdsNearbyCore)>();
            foreach (var arch in Architectures)
            {
                if (arch == null || arch.Abandoned) continue;
                foreach (var node in arch.AIAllLinkNodes.Values)
                {
                    if (node.Level > 2) break;
                    var enemyArch = node.A;
                    var enemyFac = enemyArch?.BelongedFaction;
                    if (enemyFac == null || enemyFac == this || enemyFac.Destroyed || this.IsFriendly(enemyFac)) continue;

                    borderStats.TryGetValue(enemyFac, out var stat);
                    if (node.Level == 1)
                    {
                        stat.frontCount++;
                        stat.enemyScale += enemyArch.ArmyScale;
                        if (arch.RecentlyAttacked > 0 || arch.HasHostileTroopsInView())
                        {
                            stat.attackedUs = true;
                        }
                    }
                    if (enemyArch.IsRegionCore)
                    {
                        stat.holdsNearbyCore = true;
                    }
                    borderStats[enemyFac] = stat;
                }
            }

            if (borderStats.Count == 0)
            {
                MainEnemyFaction = null;
                return;
            }

            bool attackedByMajor = false;
            foreach (var kv in borderStats)
            {
                if ((kv.Value.attackedUs || IsAttackedBy(kv.Key)) && (kv.Key.Power >= this.Power * 0.5 || Session.Current.Scenario.IsPlayer(kv.Key)))
                {
                    attackedByMajor = true;
                    break;
                }
            }

            Faction bestEnemy = null;
            long bestScore = long.MinValue;
            foreach (var kv in borderStats)
            {
                var enemy = kv.Key;
                var st = kv.Value;
                if (st.frontCount <= 0) continue;

                long score = Math.Min(3200, st.frontCount * 400L) + st.enemyScale * 3L;
                if (st.attackedUs || IsAttackedBy(enemy)) score += 4000;
                if (HasJointCampaignAgainst(enemy)) score += 2500;
                if (st.holdsNearbyCore) score += 1800;
                if (Session.Current.Scenario.IsPlayer(enemy) && enemy.Power >= this.Power * 0.5) score += 1500;
                if (FactionScaleHelper.ScaleBrake.Enabled && FactionScaleHelper.ScaleBrake.RemoveWeakNeighborFocusBonus)
                {
                    // 大势力优先警惕同级争霸对手，不再专门扣减弱邻分导致面对弱邻陷入迟疑
                    if (this.ArchitectureCount >= 6 && enemy.Power >= this.Power * 0.55) score += 1200;
                }
                else
                {
                    if (this.ArchitectureCount >= 6 && enemy.Power >= this.Power * 0.55) score += 1200;
                    if (!attackedByMajor && enemy.ArchitectureCount <= 3 && enemy.Power < this.Power * 0.4) score += 900;
                }
                if (enemy == MainEnemyFaction) score += 800; // 保持战略连续性，避免频繁摇摆

                if (score > bestScore)
                {
                    bestScore = score;
                    bestEnemy = enemy;
                }
            }

            MainEnemyFaction = bestEnemy;
        }

        public bool BordersFaction(Architecture arch, Faction target)
        {
            if (arch == null || target == null) return false;
            foreach (var node in arch.AIAllLinkNodes.Values)
            {
                if (node.Level > 1) break;
                if (node.A?.BelongedFaction == target) return true;
            }
            return false;
        }

        /// <summary>
        /// 是否为高优先级核心战线（直面敌对玩家、当前主敌 MainEnemyFaction 或正在遭受敌军压境）
        /// </summary>
        public bool IsPriorityFrontline(Architecture arch)
        {
            if (arch == null || arch.Abandoned) return false;
            if (arch.HasHostileTroopsInView() || arch.RecentlyAttacked > 0) return true;
            if (!(arch.withoutTruceFrontline || arch.orientationFrontLine)) return false;
            if (arch.HasBorderWithPlayerHostile()) return true;
            if (MainEnemyFaction != null && BordersFaction(arch, MainEnemyFaction)) return true;
            return false;
        }

        /// <summary>
        /// 是否为主战区活跃前线（含敌对玩家、主敌，或规模/战力足以构成同级威胁的大中敌邻）
        /// </summary>
        public bool IsMajorFrontline(Architecture arch)
        {
            if (arch == null || arch.Abandoned) return false;
            if (IsPriorityFrontline(arch)) return true;
            if (!(arch.withoutTruceFrontline || arch.orientationFrontLine)) return false;

            var cfg = FactionScaleHelper.TheaterAI;
            foreach (var node in arch.AIAllLinkNodes.Values)
            {
                if (node.Level > 1) break;
                var enemyArch = node.A;
                var enemyFac = enemyArch?.BelongedFaction;
                if (enemyFac == null || enemyFac == this || enemyFac.Destroyed || this.IsFriendly(enemyFac)) continue;
                if (Session.Current.Scenario.GetDiplomaticRelationTruce(this.ID, enemyFac.ID) > 0) continue;

                if (Session.Current.Scenario.IsPlayer(enemyFac)
                    || enemyFac == MainEnemyFaction
                    || enemyFac.ArchitectureCount > cfg.SecondaryTheaterMaxEnemyArchs
                    || enemyFac.Power >= this.Power * cfg.SecondaryTheaterMaxEnemyPowerRatio)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 是否为次要/弱邻战区（虽接壤敌国，但对方均为弱小非主敌邻邦，允许向主战区抽调盈余兵力与顶级名将）
        /// </summary>
        public bool IsSecondaryFrontline(Architecture arch)
        {
            if (arch == null || arch.Abandoned) return false;
            return (arch.withoutTruceFrontline || arch.orientationFrontLine) && !IsMajorFrontline(arch);
        }

        /// <summary>
        /// 当前主敌/玩家核心战线是否大面积处于兵力吃紧状态（用于节流次要战区向外分散兵力）
        /// </summary>
        public bool IsMajorTheaterPressured()
        {
            var cfg = FactionScaleHelper.TheaterAI;
            int priorityCount = 0;
            int pressuredCount = 0;
            foreach (var a in Architectures)
            {
                if (a == null || a.Abandoned || !IsPriorityFrontline(a)) continue;
                priorityCount++;
                int effScale = a.ArmyScale + a.TransferingMilitariesScale;
                int urgentFloor = Math.Max(35, (int)(a.ActiveMaxEnemyScale * cfg.MajorFrontUrgentEnemyRatio));
                if (effScale < urgentFloor)
                {
                    pressuredCount++;
                }
            }
            return priorityCount > 0
                && pressuredCount >= Math.Max(1, (int)Math.Ceiling(priorityCount * cfg.SecondaryThrottlePressuredFrontShare));
        }

        /// <summary>
        /// 按配置表判定是否为适合集中部署在主战区的一线猛将/顶级军师
        /// </summary>
        public bool IsTopCombatOrStrategistStar(Person p)
        {
            if (p == null || p.NvGuan) return false;
            var cfg = FactionScaleHelper.TheaterAI;
            return p.FightingForce >= cfg.StarGeneralMinFightingForce
                || p.Command >= cfg.StarGeneralMinCommand
                || p.Strength >= cfg.StarGeneralMinStrength
                || p.Intelligence >= 92;
        }

        public bool HasActiveWarFrontline()
        {
            foreach (var arch in Architectures)
            {
                if (arch != null && (arch.IsActiveFrontLine || arch.HasHostileTroopsInView()))
                {
                    return true;
                }
            }
            return false;
        }

        [DataMember]
        public List<int> PreferredTechniqueKinds = new List<int>();

        public float RateIncrementOfTerrainRate;
        public float RateOfCombativityRecoveryAfterAttacked;
        public float RateOfCombativityRecoveryAfterStratagemFail;
        public float RateOfCombativityRecoveryAfterStratagemSuccess;
        public float RateOfFoodTransportBetweenArchitectures = 1f;
        public float RateOfRoutewayConsumption = 1f;

        public RoutewayPathFinder RoutewayPathBuilder = new RoutewayPathFinder();

        [DataMember]
        public string RoutewaysString { get; set; }

        public List<Routeway> Routeways { get; set; } = new();

        private Dictionary<ClosedPathEndpoints, List<Point>> SecondTierKnownPaths = new Dictionary<ClosedPathEndpoints, List<Point>>();
        private int[,] secondTierMapCost;
        [DataMember]
        public int SecondTierXResidue = 0;
        [DataMember]
        public int SecondTierYResidue = 0;
        
        [DataMember]
        public string SectionsString { get; set; }

        public List<Section> Sections { get; set; } = new();

        public bool StopToControl;
        
        private Dictionary<ClosedPathEndpoints, List<Point>> ThirdTierKnownPaths = new Dictionary<ClosedPathEndpoints, List<Point>>();
        private int[,] thirdTierMapCost;
        [DataMember]
        public int ThirdTierXResidue = 0;
        [DataMember]
        public int ThirdTierYResidue = 0;

        [DataMember]
        public string TroopListString { get; set; }

        public List<Troop> Troops { get; set; } = new();
      
        // private Dictionary<MilitaryKind, int> militaryKindCounts = new Dictionary<MilitaryKind, int>();

        public List<float> techniqueReputationRateDecrease = new List<float>();
        public List<float> techniquePointCostRateDecrease = new List<float>();
        public List<float> techniqueTimeRateDecrease = new List<float>();
        public List<float> techniqueFundCostRateDecrease = new List<float>();

        [DataMember]
        public bool NotPlayerSelectable = false;

        public int[] CriticalOfMillitaryType = new int[5];
        public int[] AntiCriticalOfMillitaryType = new int[5];
        public float[] ArchitectureDamageOfMillitaryType = { 1f, 1f, 1f, 1f, 1f };
        public float[] SpeedOfMillitaryType = { 1f, 1f, 1f, 1f, 1f };
        public int[] ViewAreaOfMillitaryType = new int[5];
        public int[] StratagemOfMillitaryType = new int[5];
        public int[] AntiStratagemOfMillitaryType = new int[5];

        public String Counsellor;
        public String Governor;
        public String FiveTigers;

        public Faction() {}
        
        public Faction(FactionConfig config)
        {
            ID = config.Id;
            Name = config.Name;
            LeaderID = config.LeaderID;
            ColorIndex = config.ColorIndex;
            CapitalID = config.CapitalID;
            TechniquePoint = config.TechniquePoint;
            TechniquePointForTechnique = config.TechniquePointForTechnique;
            TechniquePointForFacility = config.TechniquePointForFacility;
            Reputation = config.Reputation;
            SectionsString = config.SectionsString;
            InformationsString = config.InformationsString;
            ArchitecturesString = config.ArchitecturesString;
            TroopListString = config.TroopListString;
            RoutewaysString = config.RoutewaysString;
            LegionsString = config.LegionsString;
            BaseMilitaryKindsString = config.BaseMilitaryKindsString;
            UpgradingTechnique = config.UpgradingTechnique;
            UpgradingDaysLeft = config.UpgradingDaysLeft;
            AvailableTechniquesString = config.AvailableTechniquesString;
            PreferredTechniqueKinds = config.PreferredTechniqueKinds;
            PlanTechniqueString = config.PlanTechniqueString;
            AutoRefuse = config.AutoRefuse;
            chaotinggongxiandu = config.CourtContribution;
            guanjue = config.OfficialRank;
            IsAlien = config.IsAlien;
            NotPlayerSelectable = config.NotPlayerSelectable;
            PrinceID = config.PrinceID;
            YearOfficialLimit = config.YearOfficialLimit;
            GetGeneratorPersonCountString = config.GetGeneratorPersonCountString;
            TransferingMilitariesString = config.TransferingMilitariesString;
            MilitariesString = config.MilitariesString;
            ZhaoxianFailureCount = config.RecruitmentFailureCount;
            Destroyed = config.Destroyed;
            SecondTierXResidue = config.SecondTierXResidue;
            SecondTierYResidue = config.SecondTierYResidue;
            ThirdTierXResidue = config.ThirdTierXResidue;
            ThirdTierYResidue = config.ThirdTierYResidue;
            AutoAppointCityOffices = config.AutoAppointCityOffices;
            RebellionCooldownMonths = config.RebellionCooldownMonths;
        }
        
        public FactionConfig ToConfig()
        {
            return new FactionConfig
            {
                Id = ID,
                Name = Name,
                LeaderID = LeaderID,
                ColorIndex = ColorIndex,
                CapitalID = CapitalID,
                TechniquePoint = TechniquePoint,
                TechniquePointForTechnique = TechniquePointForTechnique,
                TechniquePointForFacility = TechniquePointForFacility,
                Reputation = Reputation,
                SectionsString = SectionsString,
                InformationsString = InformationsString,
                ArchitecturesString = ArchitecturesString,
                TroopListString = TroopListString,
                RoutewaysString = RoutewaysString,
                LegionsString = LegionsString,
                BaseMilitaryKindsString = BaseMilitaryKindsString,
                UpgradingTechnique = UpgradingTechnique,
                UpgradingDaysLeft = UpgradingDaysLeft,
                AvailableTechniquesString = AvailableTechniquesString,
                PreferredTechniqueKinds = PreferredTechniqueKinds,
                PlanTechniqueString = PlanTechniqueString,
                AutoRefuse = AutoRefuse,
                CourtContribution = chaotinggongxiandu,
                OfficialRank = guanjue,
                IsAlien = IsAlien,
                NotPlayerSelectable = NotPlayerSelectable,
                PrinceID = PrinceID,
                YearOfficialLimit = YearOfficialLimit,
                GetGeneratorPersonCountString = GetGeneratorPersonCountString,
                TransferingMilitariesString = TransferingMilitariesString,
                MilitariesString = MilitariesString,
                RecruitmentFailureCount = ZhaoxianFailureCount,
                Destroyed = Destroyed,
                SecondTierXResidue = SecondTierXResidue,
                SecondTierYResidue = SecondTierYResidue,
                ThirdTierXResidue = ThirdTierXResidue,
                ThirdTierYResidue = ThirdTierYResidue,
                AutoAppointCityOffices = AutoAppointCityOffices,
                RebellionCooldownMonths = RebellionCooldownMonths,
            };
        }

        public List<Person> Persons
        {
            get
            {
                var scenario = Session.Current.Scenario;
                var result = new List<Person>();

                foreach (var architecture in Architectures)
                {
                    var archPersons = scenario.GetPersonListInternal(architecture);
                    if (archPersons != null)
                    {
                        result.AddRange(archPersons);
                    }

                    var movingPersons = scenario.GetMovingPersonListInternal(architecture);
                    if (movingPersons != null)
                    {
                        result.AddRange(movingPersons);
                    }
                }

                foreach (var troop in Troops)
                {
                    result.AddRange(troop.Persons);
                }

                foreach (var captive in scenario.GetAllCaptivesCached())
                {
                    if (captive.CaptiveFaction == this)
                    {
                        result.Add(captive.CaptivePerson);
                    }
                }

                return result;
            }
        }

        public bool AutoAppointCityOffices { get; set; }

        public List<Person> GetMayors()
        {
            var result = new List<Person>();

            foreach (var architecture in Architectures)
            {
                if (architecture.Mayor != null)
                {
                    result.Add(architecture.Mayor);
                }
            }
            
            return result;
        }

        public HashSet<Person> GetProtectedCityOfficers()
        {
            var result = new HashSet<Person>();
            foreach (var architecture in Architectures)
            {
                if (architecture.Mayor != null) result.Add(architecture.Mayor);
                if (architecture.CivilDeputy != null) result.Add(architecture.CivilDeputy);
                if (architecture.MilitaryDeputy != null) result.Add(architecture.MilitaryDeputy);
            }
            return result;
        }

        /*
        public PersonList ConvinceableMayorList   //可劝降的太守列表
        {
            get
            {
                PersonList list = new PersonList();
                foreach (Faction f in Session.Current.Scenario.Factions)
                {
                    foreach (Architecture a in f.Architectures)
                    {
                        if (f != this && a.Mayor != null)
                        {
                            list.Add(a.Mayor);
                        }
                    }
                }
                return list;
            }
        }
 
        public PersonList ConvinceableLeaderList //可劝降的君主列表
        {
            get
            {
                 PersonList list = new PersonList();
                 foreach (Faction f in Session.Current.Scenario.Factions )
                 {
                     if (f != this )
                     {
                         list.Add(f.Leader);
                     }
                 }
                return list ;
            }
        }
        */


        /// <summary>
        /// 获取势力所有宝物（君主除外）
        /// </summary>
        public List<Treasure> GetAllTreasuresExceptLeader()
        {
            var result = new List<Treasure>();

            foreach (Person person in Persons)
            {
                if (person != Leader)
                {
                    result.AddRange(person.Treasures);
                }
            }
            return result;
        }

        public List<Person> GetPersonsInArchitectureExceptLeader()
        {
            var result = new List<Person>();

            foreach (var architecture in Architectures)
            {
                result.AddRange(architecture.GetPersonsExceptLeader());
            }

            return result;
        }

        public List<Captive> Captives
        {
            get
            {
                var result = new List<Captive>();
                var captives = Session.Current.Scenario.GetAllCaptivesCached();

                foreach (var captive in captives)
                {
                    if (captive.BelongedFaction == this)
                    {
                        result.Add(captive);
                    }
                }
                return result;
            }
        }

        public List<Captive> SelfCaptives
        {
            get
            {
                var result = new List<Captive>();
                var captives = Session.Current.Scenario.GetAllCaptivesCached();
                
                foreach (var captive in captives)
                {
                    if (captive.CaptiveFaction == this)
                    {
                        result.Add(captive);
                    }
                }
                return result;
            }
        }
        
        public List<Architecture> ArchitecturesExcluding(Architecture architecture)
        {
            var result = new List<Architecture>();

            foreach (var item in Architectures)
            {
                if (item != architecture)
                {
                    result.Add(item);
                }
            }

            return result;
        }

        public int GetTechniqueUsefulness(Technique tech)
        {
            int result = 0;
            foreach (var influence in tech.Influences)
            {
                var parameter = influence.GetIntParam();

                switch (influence.Kind.ID)
                {
                    case 1030:
                    case 2400:
                    case 2420:
                    case 2430:
                        if (!Session.GlobalVariables.LiangdaoXitong) break;
                        result = Math.Max(100, result);
                        break;
                    case 2000:
                    case 2010:
                    case 2020:
                    case 2030:
                    case 2200:
                    case 2210:
                    case 2220:
                    case 2230:
                    case 2240:
                    case 2250:
                        if (parameter == 3)
                        {
                            bool hasWater = false;
                            foreach (var architecture in Architectures)
                            {
                                if (architecture.IsBesideWater)
                                {
                                    hasWater = true;
                                    break;
                                }
                            }
                            if (!hasWater) break;
                        }
                        else if (parameter == 4)
                        {
                            bool hasSiege = false;
                            foreach (var mk in AvailableMilitaryKinds.Values)
                            {
                                if (mk.Type == MilitaryType.SiegeEquipment)
                                {
                                    hasSiege = true;
                                }
                            }
                            if (!hasSiege) break;
                        }
                        else if (parameter == 0)
                        {
                            bool hasSiege = false;
                            foreach (var mk in AvailableMilitaryKinds.Values)
                            {
                                if (mk.Type == MilitaryType.Infantry)
                                {
                                    hasSiege = true;
                                }
                            }
                            if (!hasSiege) break;
                        }
                        else if (parameter == 1)
                        {
                            bool hasSiege = false;
                            foreach (var mk in AvailableMilitaryKinds.Values)
                            {
                                if (mk.Type == MilitaryType.Crossbow)
                                {
                                    hasSiege = true;
                                }
                            }
                            if (!hasSiege) break;
                        }
                        else if (parameter == 2)
                        {
                            bool hasSiege = false;
                            foreach (var mk in AvailableMilitaryKinds.Values)
                            {
                                if (mk.Type == MilitaryType.Cavalry)
                                {
                                    hasSiege = true;
                                }
                            }
                            if (!hasSiege) break;
                        }
                        result = Math.Max(100, result);
                        break;
                    default:
                        result = Math.Max(100, result);
                        break;
                }
            }
            return result;
        }

        public void AddArchitecture(Architecture architecture)
        {
            if (architecture.BelongedFaction == this) return;

            if (architecture.BelongedFaction != null)
            {
                architecture.BelongedFaction.RemoveArchitecture(architecture);
            }
            architecture.BelongedFaction = this;

            Architectures.Add(architecture);
        }

        public List<Point> GetAllKnownArea()
        {
            var result = new List<Point>();
            foreach (var point in knownAreaData.Keys)
            {
                var informationLevel = GetKnownAreaData(point);
                if (informationLevel != InformationLevel.None && informationLevel != InformationLevel.Unknown)
                {
                    result.Add(point);
                }
            }
            return result;
        }

        private List<Troop> visibleTroopsCache = null;
        public List<Troop> GetVisibleTroops()
        {
            if (visibleTroopsCache != null) return visibleTroopsCache;

            var result = new List<Troop>();
            foreach (var troop in Session.Current.Scenario.Troops.Values)
            {
                if (troop != null && !troop.Destroyed && IsPositionKnown(troop.Position))
                {
                    result.Add(troop);
                }
            }

            return result;
        }

        private void AddKnownAreaData(Point p, InformationLevel level)
        {
            if (!this.knownAreaData.ContainsKey(p))
            {
                InformationTile it = new InformationTile();
                it.AddInformationLevel(level);
                this.knownAreaData.Add(p, it);
            }
            else
            {
                InformationTile it = this.knownAreaData[p];
                it.AddInformationLevel(level);
                this.knownAreaData[p] = it;
            }
        }

        private void RemoveKnownAreaData(Point p, InformationLevel level)
        {
            if (this.knownAreaData.ContainsKey(p))
            {
                InformationTile it = this.knownAreaData[p];
                it.RemoveInformationLevel(level);
                this.knownAreaData[p] = it;
                if (it.Level == InformationLevel.None)
                {
                    this.knownAreaData.Remove(p);
                }
            }
        }

        private InformationLevel getInformationLevel(Point p)
        {
            return this.knownAreaData.TryGetValue(p, out var tile) ? tile.Level : InformationLevel.None;
        }

        public void AddArchitectureKnownData(Architecture a)
        {
            foreach (Point point in a.ArchitectureArea.Area)
            {
                this.AddKnownAreaData(point, InformationLevel.Full);
            }
            foreach (Point point in a.ViewArea.Area)
            {
                if (!Session.Current.Scenario.PositionOutOfRange(point))
                {
                    this.AddKnownAreaData(point, InformationLevel.High);
                }
            }
            if (a.Kind != null && a.Kind.HasLongView)
            {
                foreach (Point point in a.LongViewArea.Area)
                {
                    if (!Session.Current.Scenario.PositionOutOfRange(point))
                    {
                        this.AddKnownAreaData(point, InformationLevel.Medium);
                    }
                }
            }
        }

        public void AddArchitectureMilitaries(List<Military> militaries)
        {
            foreach (var military in militaries)
            {
                AddMilitary(military);
            }
        }

        public void AddInformation(Information information)
        {
            Informations.Add(information);
            information.BelongedFaction = this;
        }

        public void InitLegions(List<Legion> legions)
        {
            foreach (var legion in legions)
            {
                legion.BelongedFaction = this;
            }

            Legions = legions; 
        }

        public void AddLegion(Legion legion)
        {
            Legions.Add(legion);
            legion.BelongedFaction = this;
        }

        public void InitMilitaries(List<Military> militaries)
        {
            foreach (var military in militaries)
            {
                military.BelongedFaction = this;
            }

            // Militaries = militaries;
        }

        public void AddMilitary(Military military)
        {
            // Militaries.Add(military);
            // if (this.militaryKindCounts.ContainsKey(military.RealMilitaryKind))
            // {
            //     this.militaryKindCounts[military.Kind]++;
            // }
            // else
            // {
            //     this.militaryKindCounts[military.Kind] = 1;
            // }
            military.BelongedFaction = this;
        }

        public void AddPositionInformation(Point position, InformationLevel level)
        {
            if (!Session.Current.Scenario.PositionOutOfRange(position))
            {
                AddKnownAreaData(position, level);
            }
        }

        public void InitRouteways(List<Routeway> routeways)
        {
            foreach (var routeway in routeways)
            {
                routeway.BelongedFaction = this;
            }

            Routeways = routeways;
        }

        public void AddRouteway(Routeway routeway)
        {
            Routeways.Add(routeway);
            routeway.BelongedFaction = this;
        }

        public void AddSecondTierKnownPath(List<Point> path)
        {
            if (path != null)
            {
                ClosedPathEndpoints key = new ClosedPathEndpoints(path[0], path[path.Count - 1]);
                if (!this.SecondTierKnownPaths.ContainsKey(key))
                {
                    if (this.SecondTierKnownPaths.Count > Session.GlobalVariables.MaxCountOfKnownPaths)
                    {
                        this.SecondTierKnownPaths.Clear();
                    }
                    this.SecondTierKnownPaths.Add(key, path);
                }
            }
        }

        public void AddSection(Section section)
        {
            Sections.Add(section);
            section.BelongedFaction = this;
        }

        public bool AddTechniqueMilitaryKind(int kindId)
        {
            if (Session.Current.Scenario.GameCommonData.AllMilitaryKinds.TryGetValue(kindId, out var militaryKind))
            {
                return techniqueMilitaryKinds.TryAdd(kindId, militaryKind);
            }

            return false;
        }

        public bool RemoveTechniuqeMilitaryKind(int kindId)
        {
            return techniqueMilitaryKinds.Remove(kindId);
        }

        public void AddThirdTierKnownPath(List<Point> path)
        {
            if (path != null)
            {
                ClosedPathEndpoints key = new ClosedPathEndpoints(path[0], path[path.Count - 1]);
                if (!this.ThirdTierKnownPaths.ContainsKey(key))
                {
                    if (this.ThirdTierKnownPaths.Count > Session.GlobalVariables.MaxCountOfKnownPaths)
                    {
                        this.ThirdTierKnownPaths.Clear();
                    }
                    this.ThirdTierKnownPaths.Add(key, path);
                }
            }
        }

        public void InitTroops(List<Troop> troops)
        {
            foreach (var troop in troops)
            {
                AddTroop(troop);
                AddTroopMilitary(troop);
            }
        }

        public void AddTroop(Troop troop)
        {
            Troops.Add(troop);
            if (troop.BelongedFaction != null)
            {
                if (troop.BelongedFaction == this)
                {
                    return;
                }
                troop.BelongedFaction.RemoveTroop(troop);
            }
            troop.BelongedFaction = this;
        }

        public void AddTroopKnownAreaData(Troop troop)
        {
            foreach (Point point in troop.ViewArea.Area)
            {
                if (Session.Current.Scenario.PositionOutOfRange(point))
                {
                    continue;
                }
                if (point == troop.ViewArea.Centre)
                {
                    this.AddKnownAreaData(point, InformationLevel.Full);
                }
                else
                {
                    this.AddKnownAreaData(point, troop.ScoutLevel);
                }
            }
        }

        public void AddTroopMilitary(Troop troop)
        {
            //兼容以前的旧存档？
            if (troop.Army != null)
            {
                var military = troop.Army.ShelledMilitary == null ? troop.Army : troop.Army.ShelledMilitary;
                AddMilitary(military);
            }
        }

        public void AdjustByArchitecture(Architecture architecture, int cost)
        {
            foreach (Point point in architecture.ArchitectureArea.Area)
            {
                this.architectureAdjustCost[point.X, point.Y] = cost;
            }
        }

        protected void AdjustByArchitectures()
        {
            foreach (var architecture in Session.Current.Scenario.Architectures.Values)
            {
                if (!architecture.IsFriendly(this))
                {
                    AdjustByArchitecture(architecture, 3500);
                }
            }
        }

        public void AdjustMapCost()
        {
            this.AdjustByArchitectures();
        }

        public bool IsPersonForHouGong(Person p, bool forced, bool alreadyTaken = false)
        {
            if (p.IsFactionLeader) return false;
            if (!this.Leader.isLegalFeiZiExcludeAge(p) || !p.isLegalFeiZiExcludeAge(this.Leader)) return false;

            if (p.Sex && p.Age >= 45) return false;

            if (this.Leader.Sex && this.Leader.Age >= 45) return false;

            if (p.Spouse == this.Leader || this.Leader.Spouse == p) return true;
        
            if (p.BelongedFaction != null && p.marriageGranter == p.BelongedFaction.Leader)
            {
                return false;
            }

            bool hasSon = false;
            if (this.Leader.NumberOfChildren > 0)
            {
                foreach (Person q in this.Leader.ChildrenList)
                {
                    if (!q.Sex)
                    {
                        hasSon = true;
                    }
                }
            }

            int unAmbition = Enum.GetNames(typeof(PersonAmbition)).Length - (int)this.Leader.Ambition;
            bool take = (p.UntiredMerit > ((unAmbition - 1) * Session.Parameters.AINafeiAbilityThresholdRate) || !hasSon) &&
                                        (!((bool)Session.GlobalVariables.PersonNaturalDeath) || (p.Age >= 16 && (p.Age <= Session.Parameters.AINafeiMaxAgeThresholdAdd + (int)leader.Ambition * Session.Parameters.AINafeiMaxAgeThresholdMultiply || !hasSon))) &&
                                        p.marriageGranter != this.Leader && !p.Hates(this.Leader);
   
            Person hater = WillHateLeaderDueToAffair(this.Leader, p, false, forced);

            if (this.IsAlien && (hater == null || hater.PersonalLoyalty >= 2))
            {
                if (hater == null || hater.BelongedFaction != this)
                {
                    return true;
                }
            }

            if (hater != null)
            {
                if (this.leader.PersonalLoyalty >= 4) return false;
                if (this.leader.PersonalLoyalty >= 3 && this.leader.NumberOfChildren > 0) return false;
                if (this.leader.PersonalLoyalty >= 2 && (p.PersonalLoyalty >= 4 || (p.PersonalLoyalty >= 2 && p.Spouse != null && p.Spouse.Alive))) return false;
            }

            return (take || alreadyTaken) && (hater == null || (leader.PersonalLoyalty <= (int)PersonLoyalty.Normal && hater.UnalteredUntiredMerit * (leader.PersonalLoyalty * Session.Parameters.AINafeiStealSpouseThresholdRateMultiply + Session.Parameters.AINafeiStealSpouseThresholdRateAdd) < this.Leader.UnalteredUntiredMerit));
        }

        private Person WillHateLeaderDueToAffair(Person p, Person q, bool pForced, bool qForced)
        {
            var haters = Person.willHateCausedByAffair(p, q, Leader, pForced, qForced);

            var leaderHaters = new List<Person>();

            foreach (var (person, candidates) in haters)
            {
                if (candidates.Contains(Leader))
                {
                    leaderHaters.Add(person);
                }
            }

            Person spousePerson = null;
            int maxMerit = 0;
            foreach (var person in leaderHaters)
            {
                if (person.Alive && person != Leader && !person.Hates(Leader) && person.UntiredMerit > maxMerit)
                {
                    spousePerson = person;
                    maxMerit = person.UntiredMerit;
                }
            }

            return spousePerson;
        }

        public void AIActuallyMakeMarriage(Person p, Person q)
        {
            if (p.LocationArchitecture == q.LocationArchitecture && p.LocationArchitecture != null &&
                                p.LocationArchitecture.Fund >= Session.Parameters.MakeMarriageCost)
            {
                if (p.WaitForFeiZi != null)
                {
                    p.WaitForFeiZi.WaitForFeiZi = null;
                }
                if (q.WaitForFeiZi != null)
                {
                    q.WaitForFeiZi.WaitForFeiZi = null;
                }
                p.Marry(q, this.Leader);
                p.WaitForFeiZi = null;
                q.WaitForFeiZi = null;
            }
            else
            {
                if (p.WaitForFeiZi != null)
                {
                    p.WaitForFeiZi.WaitForFeiZi = null;
                }
                if (q.WaitForFeiZi != null)
                {
                    q.WaitForFeiZi.WaitForFeiZi = null;
                }
                p.WaitForFeiZi = q;
                q.WaitForFeiZi = p;
                if (p.LocationArchitecture != q.LocationArchitecture)
                {
                    if (p.Status == PersonStatus.Captive && q.LocationTroop == null)
                    {
                        if (p.LocationArchitecture != null && p.LocationArchitecture.Fund >= Session.Parameters.MakeMarriageCost)
                        {
                            q.MoveToArchitecture(p.LocationArchitecture);
                        }
                    }
                    else if (q.Status == PersonStatus.Captive && p.LocationTroop == null)
                    {
                        if (q.LocationArchitecture != null && q.LocationArchitecture.Fund >= Session.Parameters.MakeMarriageCost)
                        {
                            p.MoveToArchitecture(q.LocationArchitecture);
                        }
                    }
                    else if (q.Status == PersonStatus.Normal && !q.NvGuan && q.LocationArchitecture != null && q.LocationTroop == null &&
                        p.BelongedArchitecture != null && p.BelongedArchitecture.BelongedFaction == p.BelongedFaction)
                    {
                        if (p.BelongedArchitecture.Fund >= Session.Parameters.MakeMarriageCost)
                        {
                            q.MoveToArchitecture(p.BelongedArchitecture);
                        }
                    }
                    else if (p.Status == PersonStatus.Normal && !p.NvGuan && p.LocationArchitecture != null && p.LocationTroop == null &&
                        q.BelongedArchitecture != null && q.BelongedArchitecture.BelongedFaction == p.BelongedFaction)
                    {
                        if (q.BelongedArchitecture.Fund >= Session.Parameters.MakeMarriageCost)
                        {
                            p.MoveToArchitecture(q.BelongedArchitecture);
                        }
                    }
                    else
                    {
                        p.WaitForFeiZi = null;
                        q.WaitForFeiZi = null;
                    }
                }
            }
        }

        private void AIMakeMarriage()
        {
            if (Session.Current.Scenario.IsPlayer(this)) return;

            if (this.Leader.Status == PersonStatus.Captive) return;

            foreach (Person p in this.Persons)
            {
                if (p.WaitForFeiZi != null)
                {
                    if ((p.BelongedFaction != this || p.Spouse != null
                        || (p.WaitForFeiZi.BelongedFaction != this && p.WaitForFeiZi.Spouse != null)))
                    {
                        if (p.WaitForFeiZi != null)
                        {
                            p.WaitForFeiZi.WaitForFeiZi = null;
                        }
                        p.WaitForFeiZi = null;
                    }
                    else if (!p.isLegalFeiZiExcludeAge(p.WaitForFeiZi) || !p.WaitForFeiZi.isLegalFeiZiExcludeAge(p))
                    {
                        if (p.WaitForFeiZi != null)
                        {
                            p.WaitForFeiZi.WaitForFeiZi = null;
                        }
                        p.WaitForFeiZi = null;
                    }
                    else
                    {
                        if (p.Status == PersonStatus.Normal && p.LocationArchitecture != null
                            && p.LocationArchitecture == p.WaitForFeiZi.LocationArchitecture
                            && p.LocationTroop == null)
                        {
                            if (p.LocationArchitecture.Fund >= Session.Parameters.MakeMarriageCost)
                            {
                                p.Marry(p.WaitForFeiZi, this.Leader);
                                if (p.WaitForFeiZi != null)
                                {
                                    p.WaitForFeiZi.WaitForFeiZi = null;
                                }
                                p.WaitForFeiZi = null;
                            }
                        }
                    }
                }
            }

            if (GameObject.Random(10) == 0 && leader.Status == PersonStatus.Normal && leader.LocationArchitecture != null)
            {
                if (leader.WaitForFeiZi == null && leader.Age <= 30 + leader.Ambition * 10)
                {
                    var leaderMarryable = Leader.MakeAnyMarryableInFaction();
                    if (leaderMarryable.Count > 0)
                    {
                        var leader = Leader;
                        SortByUntiredMeritDescending(leaderMarryable);

                        int ageGap = 15 + leader.Ambition * leader.Ambition * 2;
                        
                        foreach (var person in leaderMarryable)
                        {
                            if (person.WaitForFeiZi == null 
                                && Math.Abs(person.Age - leader.Age) <= ageGap
                                && IsPersonForHouGong(person, leader.IsCaptive))
                            {
                                var hater = WillHateLeaderDueToAffair(person, leader, person.IsCaptive, false);

                                if (hater != null && hater != person && hater != leader) continue;

                                AIActuallyMakeMarriage(leader, person);

                                break;
                            }
                        }
                    }
                }

                var factionPersons = Persons;
                var factionCaptives = Captives;
                SortByUntiredMeritDescending(factionPersons);
                
                foreach (var person in factionPersons)
                {
                    if (person.WaitForFeiZi != null || person.Spouse != null || person.Status != PersonStatus.Normal) continue;

                    var marryables = person.BelongedFaction == this
                        ? person.MakeAnyMarryableInFaction(factionPersons, factionCaptives)
                        : person.MakeAnyMarryableInFaction();

                    Person targetPerson = null;
                    int bestMerit = int.MinValue;
                    foreach (var other in marryables)
                    {
                        if ((other.Spouse == null || other.Spouse == person) && Math.Abs(other.Age - person.Age) <= 15)
                        {
                            int merit = other.UntiredMerit;
                            if (targetPerson == null || merit > bestMerit)
                            {
                                bestMerit = merit;
                                targetPerson = other;
                            }
                        }
                    }

                    if (targetPerson == null) continue;
                    if (targetPerson.WaitForFeiZi != null) continue;
                    
                    if (hougongValid 
                        && (IsPersonForHouGong(person, person.IsCaptive) || IsPersonForHouGong(targetPerson, targetPerson.IsCaptive)) 
                        && Leader != person && Leader != targetPerson)
                    {
                        continue;
                    }

                    var hater = WillHateLeaderDueToAffair(person, targetPerson, person.IsCaptive, targetPerson.IsCaptive);

                    if (hater != null) continue;

                    AIActuallyMakeMarriage(targetPerson, person);
                    break;
                }
            }
        }

        private static readonly int PersonAmbitionCount = Enum.GetNames(typeof(PersonAmbition)).Length;

        private static void SortByUntiredMeritDescending(List<Person> persons)
        {
            int count = persons.Count;
            if (count <= 1) return;

            var keyed = new (Person person, int merit)[count];
            for (int i = 0; i < count; i++)
            {
                Person p = persons[i];
                keyed[i] = (p, p.UntiredMerit);
            }
            Array.Sort(keyed, (a, b) => b.merit.CompareTo(a.merit));
            for (int i = 0; i < count; i++)
            {
                persons[i] = keyed[i].person;
            }
        }

        public int TotalFeiziCount()
        {
            var scenario = Session.Current.Scenario;
            int count = 0;
            foreach (var architecture in Architectures)
            {
                count += scenario.GetPrincessPersonCount(architecture);
            }
            return count;
        }

        public int TotalFeiziSpaceCount()
        {
            int count = 0;
            foreach (var architecture in Architectures)
            {
                count += architecture.Meinvkongjian;
            }
            return count;
        }

        private void AIHouGong()
        {
            var scenario = Session.Current.Scenario;
            if (scenario.IsPlayer(this)) return;

            int uncruelty = Leader.Uncruelty;
            int unAmbition = PersonAmbitionCount - (int)Leader.Ambition;
            Dictionary<Architecture, bool> hostileInViewCache = null;
            bool IsHostileInView(Architecture arch)
            {
                hostileInViewCache ??= new Dictionary<Architecture, bool>(Architectures.Count);
                if (!hostileInViewCache.TryGetValue(arch, out bool hasHostile))
                {
                    hasHostile = arch.HasHostileTroopsInView();
                    hostileInViewCache[arch] = hasHostile;
                }
                return hasHostile;
            }

            // move
            foreach (var a in Architectures)
            {
                if (scenario.GetPrincessPersonCount(a) > 0)
                {
                    Architecture dest = null;
                    int maxPop = 0;

                    foreach (var b in Architectures)
                    {
                        if (!b.withoutTruceFrontline 
                            && !b.JustAttacked 
                            && !IsHostileInView(b) 
                            && (b.Meinvkongjian > scenario.GetPrincessPersonCount(b) || b.BelongedFaction.IsAlien)
                            && b.Endurance > maxPop)
                        {
                            maxPop = b.Endurance;
                            dest = b;
                        }
                    }

                    if (dest == null)
                    {
                        foreach (var b in Architectures)
                        {
                            if (b.RecentlyAttacked <= 0 
                                && b.RecentlyBreaked <= 0 
                                && (b.Meinvkongjian > scenario.GetPrincessPersonCount(b) || b.BelongedFaction.IsAlien)
                                && b.Endurance > maxPop)
                            {
                                maxPop = b.Endurance;
                                dest = b;
                            }
                        }
                    }

                    if (dest == null)
                    {
                        foreach (var b in Architectures)
                        {
                            if (b.Endurance > 30 
                                && (b.Meinvkongjian > scenario.GetPrincessPersonCount(b) || b.BelongedFaction.IsAlien)
                                && b.Endurance > maxPop)
                            {
                                maxPop = b.Endurance;
                                dest = b;
                            }
                        }
                    }

                    if (dest != null)
                    {
                        var concubines = a.GetConcubines();
                        concubines.Sort((a, b) => b.Merit.CompareTo(a.Merit));

                        int cnt = dest.BelongedFaction.IsAlien ? 9999 : dest.Meinvkongjian - scenario.GetPrincessPersonCount(dest);
                        int moved = 0;

                        foreach (var person in concubines)
                        {
                            if (person.ArrivingDays <= 0 && person.LocationArchitecture != dest)
                            {
                                person.MoveToArchitecture(dest);
                                moved++;
                                if (moved >= cnt) break;
                            }
                        }
                    }
                }
            }

            if (GameObject.Random(10) == 0)
            {
                //release
                foreach (var a in Architectures)
                {
                    foreach (var p in a.GetReleasableConcubines())
                    {
                        if (!IsPersonForHouGong(p, true))
                        {
                            if (!Leader.suoshurenwuList.Contains(p) && (uncruelty <= 4 || !p.Hates(Leader)) && (uncruelty <= 8 || p.RecruitableBy(this, 0)))
                            {
                                p.feiziRelease();
                            }
                        }
                    }
                }
            }

            if (Leader.NumberOfChildren >= Session.GlobalVariables.OfficerChildrenLimit) return;

            if (Leader.Age <= 12) return;

            if (hougongValid)
            {
                var positionLeft = meinvkongjian();
                var rate = (int)(GameObject.Square(unAmbition) * Session.Parameters.AIBuildHougongUnambitionProbWeight + GameObject.Square(positionLeft) * unAmbition * Session.Parameters.AIBuildHougongSpaceBuiltProbWeight);

                // build hougong
                if (positionLeft - feiziCount() <= 0 
                    && !IsAlien 
                    && TotalFeiziSpaceCount() < Session.Current.Scenario.Parameters.AIMaxFeizi 
                    && GameObject.Random(rate) == 0)
                {
                    Architecture buildAt = null;
                    bool planned = false;
                    foreach (var a in Architectures)
                    {
                        if (a.FrontLine) continue;
                        if (a.ExpectedFund - a.EnoughFund <= 50 * 30) continue;
                        if (a.Kind.FacilityPositionUnit <= 0) continue;
                        if (a.PlanFacilityKind != null && a.PlanFacilityKind.ConcubineCapacity > 0)
                        {
                            planned = true;
                            break;
                        }
                        if (a.BuildingFacility >= 0 && Session.Current.Scenario.GameCommonData.AllFacilityKindLevels.TryGetValue(a.BuildingFacility, out var facilityLevel) && facilityLevel.ConcubineCapacity > 0)
                        {
                            planned = true;
                            break;
                        }

                        if (buildAt == null || a.Population > buildAt.Population)
                        {
                            buildAt = a;
                        }
                    }

                    if (!planned && buildAt != null)
                    {
                        int maxHgSize = (12 - uncruelty) + Math.Max(0, buildAt.FacilityPositionCount / buildAt.Kind.FacilityPositionUnit - 5) + Session.Parameters.AIBuildHougongMaxSizeAdd;
                        FacilityKindLevel hougong = null;

                        foreach (var item in Session.Current.Scenario.GameCommonData.GroupedFacilityKindLevels)
                        {
                            var facilityLevel = item.Value.FirstOrDefault();

                            if (facilityLevel == null) continue;

                            if (!facilityLevel.CanBuild(buildAt) || facilityLevel.FundCost > buildAt.Fund) continue;
                            
                            if (facilityLevel.ConcubineCapacity > 0 && facilityLevel.ConcubineCapacity < maxHgSize && GameObject.GetChance(Session.Parameters.AIBuildHougongSkipSizeChance))
                            {
                                if (hougong == null || hougong.ConcubineCapacity < facilityLevel.ConcubineCapacity)
                                {
                                    hougong = facilityLevel;
                                }
                            }
                        }
                            if (hougong != null)
                            {
                                int hgFundCost = buildAt.GetFacilityFundCost(hougong);
                                int hgPointCost = buildAt.GetFacilityPointCost(hougong);
                                int hgBaseReserve = Math.Max(0, buildAt.EnoughFund);
                                int factionTechPt = buildAt.BelongedFaction.TechniquePoint + buildAt.BelongedFaction.TechniquePointForFacility;
                                if (hougong.IsMajorFacility
                                    && (!buildAt.CanAIBuildMajorFacility(hougong, hgFundCost, hgBaseReserve) || factionTechPt < hgPointCost))
                                {
                                    hougong = null;
                                }
                            }
                            if (hougong != null)
                            {
                                var positionOccupied = hougong.PositionOccupied;

                                int facilityPositionLeft = buildAt.FacilityPositionLeft;
                                if (facilityPositionLeft < positionOccupied && buildAt.FacilityPositionCount >= positionOccupied)
                                {
                                    var facilities = new List<Facility>();

                                    // TODO：buildAt即为当前建筑，无需再通过设施获取所属建筑
                                    foreach (Facility facility in buildAt.Facilities)
                                    {
                                        if (buildAt.CanRemoveFacility(facility))
                                            facilities.Add(facility);
                                    }

                                    var totalRemovableSpace = facilities.Sum(x => x.PositionOccupied);
                                    if (totalRemovableSpace >= positionOccupied)
                                    {
                                        int removePositionOccupied = 0;
                                        var facilityToRemove = new List<Facility>();
                                        var sortedByAiValue = facilities.OrderBy((Facility x) => x.AiValue(buildAt)).ToList();

                                        foreach (Facility facility in sortedByAiValue)
                                        {
                                            facilityToRemove.Add(facility);

                                            removePositionOccupied += facility.PositionOccupied;

                                            if (removePositionOccupied >= positionOccupied) break;
                                        }

                                        buildAt.DemolishFacility(facilityToRemove);
                                    }

                                    facilityPositionLeft = buildAt.FacilityPositionLeft;
                                }
                                if (facilityPositionLeft >= hougong.PositionOccupied)
                                {
                                    int hgFundCost = buildAt.GetFacilityFundCost(hougong);
                                    int hgPointCost = buildAt.GetFacilityPointCost(hougong);
                                    if ((buildAt.Fund >= hgFundCost) && ((buildAt.BelongedFaction.TechniquePoint + buildAt.BelongedFaction.TechniquePointForFacility) >= hgPointCost))
                                    {
                                        buildAt.ClearPlanFacility();
                                        buildAt.BelongedFaction.DepositTechniquePointForFacility(hgPointCost);
                                        buildAt.BeginToBuildAFacility(hougong);
                                    }
                                    else if (!hougong.IsMajorFacility)
                                    {
                                        buildAt.PlanFacilityKind = hougong;
                                        buildAt.PlanUpgradeFacilityId = -1;
                                        if (GameObject.GetChance(0x21) && ((buildAt.BelongedFaction.TechniquePoint + buildAt.BelongedFaction.TechniquePointForFacility) < hgPointCost))
                                        {
                                            buildAt.BelongedFaction.SaveTechniquePointForFacility(hgPointCost / Math.Max(1, hougong.Days));
                                        }
                                    }
                                }
                            }
                    }
                }

                //nafei
                if (leader.WaitForFeiZi != null && leader.Status == PersonStatus.Normal && leader.LocationArchitecture != null &&
                    this.Leader.LocationTroop == null)
                {
                    if ((this.Leader.LocationArchitecture.Meinvkongjian - this.Leader.LocationArchitecture.GetConcubines().Count <= 0 && !this.IsAlien) ||
                        !this.Leader.isLegalFeiZiExcludeAge(leader.WaitForFeiZi) ||
                        this.Leader.WaitForFeiZi.BelongedFaction != this)
                    {
                        leader.WaitForFeiZi.WaitForFeiZi = null;
                        leader.WaitForFeiZi = null;
                    }
                    else if (this.Leader.LocationArchitecture.Fund >= Session.Parameters.NafeiCost)
                    {
                        if (this.Leader.WaitForFeiZi.LocationArchitecture == this.Leader.LocationArchitecture &&
                            this.Leader.WaitForFeiZi.Status == PersonStatus.Normal)
                        {
                            this.Leader.XuanZeMeiNv(this.Leader.WaitForFeiZi);
                            this.Leader.WaitForFeiZi.WaitForFeiZi = null;
                            this.Leader.WaitForFeiZi = null;
                        }
                        else if (this.Leader.WaitForFeiZi.Status != PersonStatus.Moving &&
                            this.Leader.WaitForFeiZi.LocationArchitecture != this.Leader.LocationArchitecture)
                        {
                            // 对方没有在前往途中，不会再到达，取消等待（兼容旧存档中已卡住的情况）
                            leader.WaitForFeiZi.WaitForFeiZi = null;
                            leader.WaitForFeiZi = null;
                        }
                    }
                }
                else if (this.Leader.Status == PersonStatus.Normal && this.Leader.LocationArchitecture != null &&
                    this.Leader.LocationTroop == null && this.Leader.WaitForFeiZi == null && (TotalFeiziCount() < Session.Current.Scenario.Parameters.AIMaxFeizi || this.IsAlien))
                {
                    Architecture dest = null;
                    if ((this.Leader.LocationArchitecture.Meinvkongjian - this.Leader.LocationArchitecture.GetConcubines().Count > 0 &&
                        this.Leader.LocationArchitecture.Fund >= Session.Parameters.NafeiCost + this.Leader.LocationArchitecture.EnoughFund) || this.IsAlien)
                    {
                        dest = this.Leader.LocationArchitecture;
                    }
                    else
                    {
                        foreach (var a in Architectures)
                        {
                            if (((a.Meinvkongjian - a.GetConcubines().Count > 0 && a.Fund >= Session.Parameters.NafeiCost + a.EnoughFund) || this.IsAlien)
                                && (dest == null || a.Population > dest.Population))
                            {
                                dest = a;
                            }
                        }
                    }

                    if (dest != null)
                    {
                        var candidate = new List<Person>();

                        foreach (var architecture in Architectures)
                        {
                            foreach (var person in architecture.GetFemaleWarriors())
                            {
                                if (!(Leader.isLegalFeiZiExcludeAge(person) && person.isLegalFeiZiExcludeAge(Leader))) continue;

                                if (IsPersonForHouGong(person, person.IsCaptive) 
                                    && person.WaitForFeiZi == null 
                                    && person.BelongedArchitecture != null)
                                {
                                    candidate.Add(person);
                                }
                            }
                        }

                        foreach (var captive in Captives)
                        {
                            var person = captive.CaptivePerson;

                            if (person.ArrivingDays > 0 || person.IsFactionLeader) continue;

                            if (Leader.isLegalFeiZiExcludeAge(person) && person.LocationTroop == null)
                            {
                                candidate.Add(person);
                            }
                        }

                        candidate.Sort((a, b) => b.UntiredMerit.CompareTo(a.UntiredMerit));

                        Person toTake = null;
                        foreach (var p in candidate)
                        {
                            if (p.Status != PersonStatus.Moving && p.Status != PersonStatus.Princess && p.LocationArchitecture != null && p.LocationTroop == null)
                            {
                                if ((!p.RecruitableBy(this, 0) && GameObject.Random((int)unAmbition) == 0) || GameObject.GetChance((int)(Session.Parameters.AINafeiSkipChanceAdd + (int)leader.Ambition * Session.Parameters.AINafeiSkipChanceMultiply)))
                                {
                                    toTake = p;
                                    break;
                                }
                            }
                        }

                        if (toTake != null)
                        {
                            if (this.IsAlien)
                            {
                                this.Leader.XuanZeMeiNv(toTake);
                                toTake.WaitForFeiZi = null;
                                leader.WaitForFeiZi = null;
                            }
                            else if (this.Leader.LocationArchitecture == dest)
                            {
                                if (toTake.LocationArchitecture == dest)
                                {
                                    this.Leader.XuanZeMeiNv(toTake);
                                    toTake.WaitForFeiZi = null;
                                    leader.WaitForFeiZi = null;
                                }
                                else
                                {
                                    // 女官单独前往，不依赖跟随者（跟随者无法移动时女官不动，君主会一直等待）
                                    toTake.MoveToArchitecture(dest, null, false, toTake.NvGuan, null);
                                    if (toTake.LocationArchitecture == dest)
                                    {
                                        toTake.WaitForFeiZi = this.Leader;
                                        this.Leader.WaitForFeiZi = toTake;
                                    }
                                }
                            }
                            else
                            {
                                if (toTake.LocationArchitecture == dest)
                                {
                                    this.Leader.MoveToArchitecture(dest);
                                    toTake.WaitForFeiZi = this.Leader;
                                    this.Leader.WaitForFeiZi = toTake;
                                }
                                else
                                {
                                    this.Leader.MoveToArchitecture(dest);
                                    // 女官单独前往，不依赖跟随者（跟随者无法移动时女官不动，君主会一直等待）
                                    toTake.MoveToArchitecture(dest, null, false, toTake.NvGuan, null);
                                    if (toTake.LocationArchitecture == dest)
                                    {
                                        toTake.WaitForFeiZi = this.Leader;
                                        this.Leader.WaitForFeiZi = toTake;
                                    }
                                }
                            }
                        }
                    }
                }
            }

            //chongxing
            if (this.Leader.LocationArchitecture != null && this.Leader.LocationArchitecture.Endurance > 100 && !this.Leader.LocationArchitecture.HasHostileTroopsInView())
            {
                if (this.Leader.Status == PersonStatus.Normal && this.Leader.LocationArchitecture != null && this.Leader.LocationTroop == null &&
                    !this.Leader.huaiyun && this.Leader.WaitForFeiZi == null)
                {
                    if (hougongValid)
                    {
                        if (GameObject.Random((int) (60f / (this.Leader.Ambition + 1) * Math.Sqrt(this.Leader.NumberOfChildren))) == 0)
                        {
                            Person target = null;
                            Architecture location = null;
                            float max = 0;
                            foreach (var a in Architectures)
                            {
                                foreach (var p in a.GetNotPregnantConcubines())
                                {
                                    if (p.huaiyun) continue;

                                    if (IsPersonForHouGong(p, false))
                                    {
                                        float v = p.UntiredMerit * p.PregnancyRate(this.Leader);
                                        if (p.Hates(this.Leader))
                                        {
                                            v /= 10;
                                        }
                                        if (p.GetRelation(this.Leader) < 0)
                                        {
                                            v *= Math.Abs(p.GetRelation(this.Leader)) / 50f;
                                        }
                                        v /= (p.NumberOfChildren / 10f + 1);
                                        if (v > max)
                                        {
                                            target = p;
                                            location = a;
                                            max = v;
                                        }
                                    }
                                }
                            }
                            if (target != null)
                            {
                                if (location == this.Leader.LocationArchitecture)
                                {
                                    this.Leader.GoForHouGong(target);
                                }
                                else
                                {
                                    this.Leader.MoveToArchitecture(location);
                                }
                            }
                        }
                    }
                    else
                    {
                        if (GameObject.Random((20 + this.Leader.NumberOfMaleChildren * 20) / (this.Leader.Ambition * this.Leader.Ambition + 1)) == 0)
                        {
                            Person target = null;
                            float max = 0;
                            foreach (var p in Leader.LocationArchitecture.GetNotPregnantConcubines())
                            {
                                if (p.huaiyun) continue;
                                
                                if (IsPersonForHouGong(p, false))
                                {
                                    float v = p.UntiredMerit * p.PregnancyRate(this.Leader);
                                    v *= Math.Abs(p.GetRelation(this.Leader)) / 200f;
                                    v /= (p.NumberOfChildren / 4f + 1);
                                    if (v > max)
                                    {
                                        target = p;
                                        max = v;
                                    }
                                }
                            }
                            if (target != null)
                            {
                                this.Leader.GoForHouGong(target);
                            }
                        }
                    }
                }
            }
        }

        private void AIDiplomacy()
        {
            if (Leader.Status == PersonStatus.Captive) return;

            this.AINegotiate();

            var dipCfg = FactionScaleHelper.Diplomacy;
            int playerRate = Session.Parameters.AIEncirclePlayerRate;

            foreach (var faction in Session.Current.Scenario.PlayerFactions)
            {
                if (!adjacentTo(faction) || IsFriendly(faction) || this == faction) continue;

                bool playerIsHegemon = dipCfg.Enabled && faction.ArchitectureCount >= dipCfg.HegemonMinArchs;
                int effectiveRate = playerIsHegemon ? Math.Max(playerRate, 18) : playerRate;
                if (GameObject.Random(1000) < effectiveRate && GameObject.GetChance(Math.Min(100, faction.ArchitectureCount * (playerIsHegemon ? 2 : 1))))
                {
                    if (GetEncircleFactionList(faction, true) == null) continue;

                    int reqFee = playerIsHegemon
                        ? Math.Min(DiplomacyEvaluator.DenounceFee, Math.Max(15000, dipCfg.EncirclePlayerMinFund))
                        : DiplomacyEvaluator.DenounceFee;
                    foreach (var architecture in Architectures)
                    {
                        int reserve = playerIsHegemon ? architecture.EnoughFund : architecture.AbundantFund;
                        if (architecture.Fund > reqFee + reserve)
                        {
                            Encircle(architecture, faction);
                            return;
                        }
                    }
                }
            }

            int encircleRoll = (dipCfg.Enabled && this.ArchitectureCount <= 4)
                ? 90 * Math.Max(1, 5 - this.Leader.Ambition)
                : 180 * Math.Max(1, 5 - this.Leader.Ambition);
            if (GameObject.Random(encircleRoll) == 0 && GameObject.GetChance(100 - Session.Parameters.AIEncirclePlayerRate))
            {
                var factions = GetAdjecentHostileFactions();

                if (factions.Count == 0) return;

                factions.Sort((a, b) => b.Power.CompareTo(a.Power));

                int rank = Session.Parameters.AIEncircleRank + GameObject.Random(Session.Parameters.AIEncircleVar * 2) - Session.Parameters.AIEncircleVar;
                rank = Math.Min(rank, 100);
                rank = Math.Max(rank, 0);

                var target = factions[(factions.Count - 1) * rank / 100];
                int rel = Session.Current.Scenario.GetDiplomaticRelation(this.ID, target.ID);
                if (target != this && rel < 0 && GetEncircleFactionList(target, true) != null)
                {
                    bool againstHegemon = dipCfg.Enabled && target.ArchitectureCount >= dipCfg.HegemonMinArchs && this.ArchitectureCount < dipCfg.HegemonMinArchs;
                    int minChance = againstHegemon ? Math.Max(30, Math.Abs(rel) / 5) : Math.Abs(rel) / 10;
                    if (GameObject.GetChance(minChance))
                    {
                        int requiredFee = againstHegemon
                            ? Math.Min(DiplomacyEvaluator.DenounceFee, Math.Max(15000, dipCfg.SmallEncircleMinFund))
                            : DiplomacyEvaluator.DenounceFee;
                        foreach (var a in Architectures)
                        {
                            int reserve = againstHegemon ? a.EnoughFund : a.AbundantFund;
                            if (a.Fund > requiredFee + reserve)
                            {
                                Encircle(a, target);
                                return;
                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 主动援助时最多拿出余钱余粮的几成（再乘慷慨度）
        /// </summary>
        private const double AidShare = 0.3;

        /// <summary>
        /// 同一对势力提议过后，要隔几个月才会再提
        /// </summary>
        private const int ProposalCooldownMonths = 6;

        // 上次主动遣使提议的月份，每月最多提一次。不存档，读档后这个月可能多提一次
        private int lastProposalMonth = -1;

        /// <summary>
        /// AI按处境主动向别的势力提议，每月最多一次，从各家里挑最要紧的一份。对玩家是遣使来访，放进待办等玩家空闲时弹窗；
        /// 对AI不弹窗，对方按估值当场答复，谈成当场交割
        /// </summary>
        private void AINegotiate()
        {
            // 无城势力及失效都城不能参与交易，Capital 非空不代表城池仍归该势力。
            if (this.ArchitectureCount == 0 || this.Capital?.BelongedFaction != this) return;

            var scenario = Session.Current.Scenario;
            int month = scenario.Date.MonthIndex;
            // 每天都会调用，平均一个月考虑一次
            if (this.lastProposalMonth == month || GameObject.Random(30) != 0) return;

            DiplomacyDeal best = null;
            DiplomaticRelation bestRelation = null;
            int bestPriority = 0;
            // 打乱顺序，同样要紧的提议不总落在同一家
            foreach (var other in StaticMethods.GetRandomList(scenario.Factions.Values.ToList()))
            {
                if (other == this || other.ArchitectureCount == 0 || other.Capital?.BelongedFaction != other) continue;
                if (!scenario.TryGetDiplomaticRelation(this.ID, other.ID, out var relation)) continue;
                if (relation.ProposalCooldown > 0) continue;

                if (scenario.IsPlayer(other) && (scenario.HasDiplomacyProposal(this, other) || !scenario.CanReceiveDiplomacyProposal(other))) continue;

                DiplomacyDeal deal = this.CreateProposal(other, relation, out int priority);
                if (deal == null || priority <= bestPriority || !DiplomacyEvaluator.IsWithinProposalBudget(deal) || deal.GetInvalidReason(false) != null) continue;

                best = deal;
                bestRelation = relation;
                bestPriority = priority;
            }
            if (best == null) return;

            this.lastProposalMonth = month;
            bestRelation.ProposalCooldown = ProposalCooldownMonths;
            if (scenario.IsPlayer(best.Target))
            {
                scenario.AddDiplomacyProposal(best);
            }
            else
            {
                this.NegotiateWithAI(best);
            }
        }

        /// <summary>
        /// 与AI势力谈判：对方接受就交割；对方还价时，还得起就加上再交割，否则作罢。
        /// 结盟和割城这样的大事告知玩家，钱粮往来不打扰
        /// </summary>
        private void NegotiateWithAI(DiplomacyDeal deal)
        {
            DiplomacyResponse response = DiplomacyEvaluator.Respond(deal);
            if (response.Kind == DiplomacyResponseKind.Counter)
            {
                // 还价要从余钱余粮里出，不能动用维持城池所需的那部分
                Architecture capital = deal.SourceArchitecture;
                if (capital == null || capital.BelongedFaction != this) return;
                bool affordable = deal.GiveFund + response.ExtraFund <= Math.Max(0, capital.Fund - capital.EnoughFund)
                    && deal.GiveFood + response.ExtraFood <= Math.Max(0, capital.Food - capital.EnoughFood);
                if (!affordable) return;

                deal.GiveFund += response.ExtraFund;
                deal.GiveFood += response.ExtraFood;
                if (deal.GetInvalidReason(false) != null) return;
            }
            else if (response.Kind != DiplomacyResponseKind.Accept)
            {
                return;
            }

            if (!DiplomacyEvaluator.IsWithinProposalBudget(deal) || deal.GetInvalidReason(false) != null) return;
            deal.Execute(false);
            if (deal.Alliance)
            {
                // 与玩家接壤的势力结盟才弹窗告知，其余的只记进记录，免得刷屏
                bool nearPlayer = Session.Current.Scenario.PlayerFactions.Any(x => this.adjacentTo(x) || deal.Target.adjacentTo(x));
                if (nearPlayer)
                {
                    Session.MainGame?.mainGameScreen?.xianshishijiantupian(this.Leader, this.Leader.Name, TextMessageKind.CreateAlly, "AllyDiplomaticRelation", "AllyDiplomaticRelation.jpg", "AllyDiplomaticRelation", deal.Target.Name, true);
                }
                else
                {
                    this.TextDestinationString = deal.Target.Name;
                    Session.MainGame?.mainGameScreen?.Plugins?.GameRecordPlugin?.AddBranch(this, "FactionAlly", this.Capital.Position);
                }
            }
            else if (deal.SourceBecomesVassal || deal.TargetBecomesVassal)
            {
                Faction vassal = deal.SourceBecomesVassal ? this : deal.Target;
                Faction overlord = deal.SourceBecomesVassal ? deal.Target : this;
                string summary = $"{vassal.Name}迫于局势，遣使向{overlord.Name}称臣归附，岁贡纳币以求自保。";
                Session.Current.Scenario.YearTable.addTableEntry(Session.Current.Scenario.Date, new List<Faction> { vassal, overlord }, summary, true);
                bool nearPlayer = Session.Current.Scenario.PlayerFactions.Any(x => vassal.adjacentTo(x) || overlord.adjacentTo(x));
                if (nearPlayer && vassal.Leader != null)
                {
                    Session.MainGame?.mainGameScreen?.xianshishijiantupian(vassal.Leader, "", summary, "", "", false);
                }
            }
            else if (deal.GiveArchitectures.Count > 0)
            {
                string names = string.Join("、", deal.GiveArchitectures.Select(x => x.Name));
                Session.MainGame?.mainGameScreen?.xianshishijiantupian(this.Leader, names, TextMessageKind.Cede, "CedeDiplomaticRelation", "TruceDiplomaticRelation.jpg", "TruceDiplomaticRelation", deal.Target.Name, true);
            }
        }

        /// <summary>
        /// 按处境拟一份提议，依次考虑：被打得吃紧时纳币割地求和、兵强时向弱邻索贡、关系好又有需要时请盟、交好的势力缺钱粮时援助、缺粮时以钱换粮。
        /// 都不合适时返回null
        /// </summary>
        /// <param name="priority">提议有多要紧，越大越要紧：求和4、索贡3、请盟2、援助和换粮1</param>
        private DiplomacyDeal CreateProposal(Faction other, DiplomaticRelation relation, out int priority)
        {
            priority = 0;
            bool allied = relation.IsAlliance;
            bool peaceful = relation.IsPeaceTreatyActive;
            bool hostileNeighbor = !peaceful && relation.Relation < 0 && this.adjacentTo(other);
            double ratio = (double)other.Power / Math.Max(1, this.Power);
            int spareFund = Math.Max(0, this.Capital.Fund - this.Capital.EnoughFund);
            var deal = new DiplomacyDeal(this, other, this.Capital);

            var dipCfg = FactionScaleHelper.Diplomacy;
            bool isAlreadyVassal = this.IsVassalOfAny();
            bool isUnifyingHegemon = this.ArchitectureCount >= 10 && !this.IsUnderAttack();
            bool hasOtherHostileNeighbor = this.GetAdjecentFactions().Any(f => f != other && !this.IsFriendly(f));

            // 0. 孤弱小势力面临压倒性强邻威胁/大军压境/城池危急时，按君主野心与局势主动请降称臣保命（可向玩家或 AI 霸主提出）
            if (dipCfg.Enabled && !peaceful && !relation.HasVassal && !isAlreadyVassal
                && !this.IsAlien && !other.IsAlien
                && this.ArchitectureCount <= dipCfg.VassalProposalMaxArchs
                && other.ArchitectureCount >= this.ArchitectureCount + 3
                && this.adjacentTo(other)
                && ratio >= dipCfg.VassalPowerRatioThreshold
                && !(this.Leader != null && other.Leader != null && this.Leader.Hates(other.Leader)))
            {
                bool underDirectAttack = this.IsAttackedBy(other);
                // 计算边界兵力压迫比（大军压境威慑，不战而屈人之兵）
                int ourBorderScale = 0;
                int enemyBorderScale = 0;
                var seenEnemyBorderArchs = new HashSet<int>();
                foreach (var a in this.Architectures)
                {
                    if (a == null || a.Abandoned || !this.BordersFaction(a, other)) continue;
                    ourBorderScale += a.ArmyScale;
                    foreach (var n in a.AIAllLinkNodes.Values)
                    {
                        if (n.Level > 1) break;
                        if (n.A != null && n.A.BelongedFaction == other && seenEnemyBorderArchs.Add(n.A.ID))
                        {
                            enemyBorderScale += n.A.ArmyScale;
                        }
                    }
                }
                bool overwhelmingBorderPressure = enemyBorderScale >= Math.Max(40, (int)(Math.Max(1, ourBorderScale) * dipCfg.VassalOverwhelmingBorderRatio));

                int leaderAmbition = this.Leader?.Ambition ?? 2;
                int activeAllies = Session.Current.Scenario.GetDiplomaticRelationListByFactionID(this.ID).Count(r => r.IsAlliance);
                int totalArmyQty = this.Militaries.Sum(m => m.Quantity);
                bool brinkOfDestruction = this.ArchitectureCount == 1 && totalArmyQty < 4500;
                int minSubRel = Math.Min(-150, dipCfg.VassalSubmissionMinRelation);

                bool willingToSubmit;
                if (underDirectAttack || overwhelmingBorderPressure)
                {
                    willingToSubmit = brinkOfDestruction
                        || (relation.Relation >= minSubRel
                            && leaderAmbition <= (activeAllies == 0 ? 3 : 2)
                            && (underDirectAttack || (overwhelmingBorderPressure && activeAllies == 0 && GameObject.GetChance(45))));
                }
                else
                {
                    willingToSubmit = leaderAmbition <= 1
                        && activeAllies == 0
                        && relation.Relation > -120
                        && other.ArchitectureCount >= dipCfg.HegemonMinArchs
                        && GameObject.GetChance(18);
                }

                if (willingToSubmit)
                {
                    deal.SourceBecomesVassal = true;
                    deal.VassalMonths = DiplomacyDeal.DefaultVassalMonths;
                    if (DiplomacyEvaluator.TryBalanceProposal(deal))
                    {
                        priority = 5;
                        return deal;
                    }
                    deal.SourceBecomesVassal = false;
                    deal.GiveFund = 0;
                    deal.GiveFood = 0;
                }
            }

            // 1. 被打得吃紧时求和（停战，危急时可割地）
            if (hostileNeighbor && ratio > 1.5 && this.IsAttackedBy(other))
            {
                deal.TruceDays = 180;
                if (!DiplomacyEvaluator.TryBalanceProposal(deal))
                {
                    deal.TruceDays = 90;
                    if (!DiplomacyEvaluator.TryBalanceProposal(deal)) return null;
                }
                priority = 4;
                return deal;
            }

            // 1.5 中大势力对相邻孤弱小势力小概率劝降收藩；但志在统一的大霸主/高野心枭雄或仅剩该敌邻时更倾向直接武力兼并
            if (dipCfg.Enabled && !peaceful && !relation.HasVassal
                && !this.IsAlien && !other.IsAlien
                && !isUnifyingHegemon
                && hasOtherHostileNeighbor
                && (this.Leader?.Ambition ?? 2) < 4
                && this.ArchitectureCount >= dipCfg.OverlordDemandVassalMinArchs
                && other.ArchitectureCount <= 2
                && this.adjacentTo(other)
                && ratio <= (1.0 / Math.Max(2.2, dipCfg.VassalPowerRatioThreshold))
                && !other.IsVassalOfAny()
                && GameObject.GetChance(15))
            {
                deal.TargetBecomesVassal = true;
                deal.VassalMonths = DiplomacyDeal.DefaultVassalMonths;
                if (DiplomacyEvaluator.TryBalanceProposal(deal))
                {
                    priority = 3;
                    return deal;
                }
                deal.TargetBecomesVassal = false;
                deal.GiveFund = 0;
                deal.GiveFood = 0;
            }

            // 2. 仅当自身缺钱且正在与更强主敌激战时，向次要弱邻索贡换短期停战；平时强国不主动给弱邻签半年停战
            if (hostileNeighbor && ratio < 0.5 && this.Leader.Ambition >= 3
                && !this.Capital.IsFundEnough && this.IsUnderAttack()
                && MainEnemyFaction != null && MainEnemyFaction != other)
            {
                deal.TruceDays = 90;
                deal.RequestFund = Math.Min(other.Capital.Fund / 3, 80000) / 1000 * 1000;
                priority = 3;
                return deal.RequestFund >= 10000 ? deal : null;
            }

            // 2.5 远交近攻/安稳侧翼：大势力同时多线敌对且面临同级强敌或玩家作为头号主敌时，主动与非主敌次要邻国停战，腾出安全后方集中兵力
            var theaterCfg = FactionScaleHelper.TheaterAI;
            if (theaterCfg.FlankPeaceEnabled
                && !peaceful
                && !this.IsAlien && !other.IsAlien
                && !Session.Current.Scenario.IsPlayer(other)
                && this.adjacentTo(other)
                && this.ArchitectureCount >= theaterCfg.FlankPeaceMinFactionArchs
                && MainEnemyFaction != null
                && MainEnemyFaction != other
                && (Session.Current.Scenario.IsPlayer(MainEnemyFaction) || MainEnemyFaction.Power >= this.Power * 0.50)
                && other.ArchitectureCount <= theaterCfg.FlankPeaceMaxTargetArchs
                && relation.Relation >= theaterCfg.FlankPeaceMinRelation
                && !this.IsAttackedBy(other))
            {
                int hostileNeighborCount = 0;
                foreach (var adj in this.GetAdjecentFactions())
                {
                    if (adj != null && !adj.Destroyed && !this.IsFriendly(adj)
                        && Session.Current.Scenario.GetDiplomaticRelationTruce(this.ID, adj.ID) <= 0)
                    {
                        hostileNeighborCount++;
                    }
                }
                int chance = relation.Relation >= 0
                    ? Math.Min(90, theaterCfg.FlankPeaceChance * 2)
                    : theaterCfg.FlankPeaceChance;
                if (hostileNeighborCount >= theaterCfg.FlankPeaceMinHostileNeighbors && GameObject.GetChance(chance))
                {
                    deal.TruceDays = Math.Clamp(theaterCfg.FlankPeaceTruceDays, 90, 360);
                    if (DiplomacyEvaluator.TryBalanceProposal(deal))
                    {
                        priority = 3;
                        return deal;
                    }
                    deal.TruceDays = 0;
                    deal.GiveFund = 0;
                    deal.GiveFood = 0;
                }
            }

            // 3. 主动缔结时效性军事同盟，或在现有同盟即将到期（≤3个月）时主动续约（霸主无强敌威胁时不热衷继续结盟束缚自己）
            int minAllyRel = DiplomacyEvaluator.GetRequiredAllianceRelation(relation);
            bool commonThreat = DiplomacyEvaluator.HasCommonStrongerEnemy(this, other);
            int thisActiveAllies = Session.Current.Scenario.GetDiplomaticRelationListByFactionID(this.ID).Count(r => r.IsAlliance);
            int otherActiveAllies = Session.Current.Scenario.GetDiplomaticRelationListByFactionID(other.ID).Count(r => r.IsAlliance);
            int maxAllies = commonThreat ? 3 : 2;
            bool needNewAlliance = !allied
                && (!isUnifyingHegemon || commonThreat)
                && relation.AllianceCooldown == 0
                && relation.Relation >= minAllyRel
                && thisActiveAllies < maxAllies
                && otherActiveAllies < maxAllies
                && GameObject.GetChance(commonThreat ? 35 : 18);
            bool needRenewAlliance = allied
                && (!isUnifyingHegemon || commonThreat)
                && relation.AllianceMonths <= 3
                && GameObject.GetChance(35);
            if ((needNewAlliance || needRenewAlliance) && this.NeedsAllianceWith(other)
                && !this.WouldBreakAfterAlliance(other) && !other.WouldBreakAfterAlliance(this))
            {
                deal.AllianceMonths = relation.Relation >= 180 ? 24 : 12;
                if (DiplomacyEvaluator.TryBalanceProposal(deal))
                {
                    priority = (commonThreat && this.IsUnderAttack()) ? 3 : 2;
                    return deal;
                }
                deal.AllianceMonths = 0;
                deal.GiveFund = 0;
                deal.GiveFood = 0;
            }

            // 3.5 共面霸权威胁但关系尚不足结盟时，中小势力以克制概率缔结宗室联姻或互不侵犯以逐步合纵
            if (dipCfg.Enabled && commonThreat && !peaceful && !this.IsAlien && !other.IsAlien
                && thisActiveAllies < 3 && otherActiveAllies < 3)
            {
                if (!relation.HasMarriage && relation.Relation >= 30 && relation.Relation < minAllyRel && GameObject.GetChance(20))
                {
                    deal.Marriage = true;
                    if (DiplomacyEvaluator.TryBalanceProposal(deal))
                    {
                        priority = 2;
                        return deal;
                    }
                    deal.Marriage = false;
                    deal.GiveFund = 0;
                    deal.GiveFood = 0;
                }
                if (!relation.IsNonAggression && (this.adjacentTo(other) || relation.Relation >= 0)
                    && relation.Relation >= -20 && relation.Relation < minAllyRel && GameObject.GetChance(25))
                {
                    deal.NonAggressionMonths = 12;
                    if (DiplomacyEvaluator.TryBalanceProposal(deal))
                    {
                        priority = 2;
                        return deal;
                    }
                    deal.NonAggressionMonths = 0;
                    deal.GiveFund = 0;
                    deal.GiveFood = 0;
                }
            }

            // 4. 盟友或友好方共抗强敌时，提议共同讨伐主敌/共同强敌（战时外交联动）
            bool facingSeriousMainEnemy = MainEnemyFaction != null
                && !MainEnemyFaction.Destroyed
                && (IsAttackedBy(MainEnemyFaction) || MainEnemyFaction.Power >= this.Power * 0.65 || Session.Current.Scenario.IsPlayer(MainEnemyFaction));
            if ((allied || relation.Relation >= (facingSeriousMainEnemy ? 40 : 80))
                && !relation.HasJointCampaign
                && GameObject.GetChance(facingSeriousMainEnemy ? 55 : 35))
            {
                var jointTargets = DiplomacyTreatyHelper.GetJointCampaignTargets(this, other);
                var commonEnemy = (MainEnemyFaction != null && jointTargets.Contains(MainEnemyFaction)
                        && this.adjacentTo(MainEnemyFaction) && other.adjacentTo(MainEnemyFaction)
                        && Session.Current.Scenario.GetDiplomaticRelation(other.ID, MainEnemyFaction.ID) < 40)
                    ? MainEnemyFaction
                    : jointTargets.FirstOrDefault(e => this.adjacentTo(e) && other.adjacentTo(e)
                        && (e.Power > this.Power * 0.75 || Session.Current.Scenario.IsPlayer(e))
                        && Session.Current.Scenario.GetDiplomaticRelation(this.ID, e.ID) < 0
                        && Session.Current.Scenario.GetDiplomaticRelation(other.ID, e.ID) < 20);
                if (commonEnemy != null)
                {
                    deal.JointCampaignTarget = commonEnemy;
                    if (DiplomacyEvaluator.TryBalanceProposal(deal))
                    {
                        priority = commonEnemy == MainEnemyFaction ? 3 : 2;
                        return deal;
                    }
                    deal.JointCampaignTarget = null;
                    deal.GiveFund = 0;
                    deal.GiveFood = 0;
                }
            }

            // 5. 真正面临严峻主敌压迫或正遭围攻时，适度与有一定实力的次要方向邻国签互不侵犯或停战稳固侧翼
            bool heavyMainPressure = this.IsUnderAttack()
                || (MainEnemyFaction != null && !MainEnemyFaction.Destroyed && MainEnemyFaction.Power >= this.Power * 0.9);
            bool secondaryFlank = MainEnemyFaction != null
                && other != MainEnemyFaction
                && this.adjacentTo(other)
                && !this.IsAttackedBy(other)
                && other.Power >= this.Power * 0.35
                && heavyMainPressure;
            if (!peaceful && !isUnifyingHegemon && this.adjacentTo(other) && !this.IsAttackedBy(other)
                && other.Power >= this.Power * 0.35
                && ((relation.Relation >= -10 && this.IsUnderAttack()) || (secondaryFlank && relation.Relation >= -20))
                && GameObject.GetChance(25))
            {
                deal.NonAggressionMonths = 12;
                if (DiplomacyEvaluator.TryBalanceProposal(deal))
                {
                    priority = secondaryFlank ? 3 : 2;
                    return deal;
                }
                deal.NonAggressionMonths = 0;
                deal.GiveFund = 0;
                deal.GiveFood = 0;
            }
            if (secondaryFlank && hostileNeighbor && other.Power >= this.Power * 0.45 && relation.Relation > -250 && GameObject.GetChance(20))
            {
                deal.TruceDays = 180;
                if (DiplomacyEvaluator.TryBalanceProposal(deal))
                {
                    priority = 3;
                    return deal;
                }
                deal.TruceDays = 0;
                deal.GiveFund = 0;
                deal.GiveFood = 0;
            }

            // 6. 交好的势力缺钱缺粮时白送援助
            Architecture otherCapital = other.Capital;
            if ((allied || relation.Relation >= 160) && (!otherCapital.IsFundEnough || !otherCapital.IsFoodEnough) && GameObject.GetChance(50))
            {
                double generosity = DiplomacyEvaluator.GetGenerosity(relation, other, this);
                int spareFood = Math.Max(0, this.Capital.Food - this.Capital.EnoughFood);
                deal.GiveFund = Math.Min(Math.Max(0, otherCapital.EnoughFund - otherCapital.Fund), (int)(spareFund * AidShare * generosity)) / 1000 * 1000;
                deal.GiveFood = Math.Min(Math.Max(0, otherCapital.EnoughFood - otherCapital.Food), (int)(spareFood * AidShare * generosity)) / 10000 * 10000;
                if (deal.GiveFund >= 5000 || deal.GiveFood >= 50000)
                {
                    priority = 1;
                    return deal;
                }
                deal.GiveFund = 0;
                deal.GiveFood = 0;
            }

            // 7. 缺粮时以钱换粮
            if (relation.Relation >= 0 && !this.Capital.IsFoodEnough && spareFund >= 20000 && otherCapital.Food > otherCapital.EnoughFood * 2)
            {
                deal.GiveFund = Math.Min(spareFund / 2, 100000) / 1000 * 1000;
                deal.RequestFood = (int)(deal.GiveFund * DiplomacyEvaluator.FoodPerFund / 1.3) / 10000 * 10000;
                priority = 1;
                return deal.RequestFood > 0 ? deal : null;
            }

            // 8. 双方关系尚可、商路可达、仍有通商席位且有互补地域物产时，主动提议缔结物产通商协定
            if (relation.Relation >= 20
                && !relation.IsTrading
                && ResourceTradeHelper.GetActiveTradePactCount(this) < ResourceTradeHelper.GetMaxTradePacts(this)
                && ResourceTradeHelper.GetActiveTradePactCount(other) < ResourceTradeHelper.GetMaxTradePacts(other))
            {
                ResourceTradeHelper.GetTradePairSummary(this, other, allied, out var exports, out var imports, out int monthlyFund, out var route);
                if (route.IsReachable && exports.Count + imports.Count >= 2 && monthlyFund >= 600)
                {
                    deal.TradeMonths = allied ? 24 : 12;
                    if (DiplomacyEvaluator.TryBalanceProposal(deal))
                    {
                        priority = 1;
                        return deal;
                    }
                    deal.TradeMonths = 0;
                    deal.GiveFund = 0;
                    deal.GiveFood = 0;
                }
            }

            return null;
        }

        /// <summary>
        /// 与这个势力结盟后，接壤的势力就全是盟友了，而邻居里又有比自己弱的，
        /// 月初（ResetFriendlyDiplomaticRelations）就会挑最弱的一家解除同盟。条件与那里保持一致
        /// </summary>
        private bool WouldBreakAfterAlliance(Faction other)
        {
            if (Session.Current.Scenario.IsPlayer(this) || this.Leader.StrategyTendency == PersonStrategyTendency.维持现状) return false;

            var neighbors = this.GetAdjecentFactions();
            if (!neighbors.Contains(other)) return false;

            foreach (var f in neighbors)
            {
                if (f != other && (!Session.Current.Scenario.TryGetDiplomaticRelation(this.ID, f.ID, out var rel) || !rel.IsAlliance)) return false;
            }
            return neighbors.Exists(f => f.Power < this.Power);
        }

        /// <summary>
        /// 本势力当前是否已向任意其他势力称臣归附（藩属状态）
        /// </summary>
        public bool IsVassalOfAny()
        {
            var scenario = Session.Current?.Scenario;
            if (scenario == null) return false;
            foreach (var rel in scenario.GetDiplomaticRelationListByFactionID(this.ID))
            {
                if (rel.HasVassal && rel.VassalFactionID == this.ID)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 有结盟的必要：自己正受攻击且对方接壤能驰援，或双方存在明确的共同强敌/霸主威胁
        /// </summary>
        private bool NeedsAllianceWith(Faction other)
        {
            var neighbors = this.GetAdjecentFactions();
            if (neighbors.Contains(other) && this.IsUnderAttack()) return true;

            return DiplomacyEvaluator.HasCommonStrongerEnemy(this, other);
        }

        // 有城池视野内有这个势力的部队
        public bool IsAttackedBy(Faction faction)
        {
            return this.GetTroopsInView().Any(x => x.BelongedFaction == faction);
        }

        // 有城池视野内有非友好势力的部队
        private bool IsUnderAttack()
        {
            return this.GetTroopsInView().Any(x => x.BelongedFaction != null && !this.IsFriendly(x.BelongedFaction));
        }

        // 各城池视野内的部队。只看在不在视野里，不像GetHostileTroopsInView那样逐支部队寻路判断能否打到城下，省得拖慢AI回合
        private IEnumerable<Troop> GetTroopsInView()
        {
            foreach (var a in this.Architectures)
            {
                foreach (var point in a.ViewArea.Area)
                {
                    Troop troop = Session.Current.Scenario.GetTroopByPosition(point);
                    if (troop != null) yield return troop;
                }
            }
        }

        private int? powerCache = null;
        public int Power
        {
            get
            {
                if (powerCache == null)
                {
                    powerCache = this.ArchitectureCount * 10000 + this.TotalPersonMerit / 10 + this.Population / 10 + this.ArmyScale * 100;
                }
                return powerCache.Value;
            }
        }

        private void AI()
        {
            Session.Current.Scenario.Threading = true;
            this.AIFinished = false;
            this.AIPrepare();
            this.AIDiplomacy();
            this.AISections();
            this.AICapital();
            this.AICaptives();
            this.AITechniques();
            this.AINvGuan();
            this.AIMakeMarriage();
            this.AISelectPrince();
            this.AIZhaoXian();
            this.AIAppointMayor();
            this.AIHouGong();
            this.AIArchitectures();
            this.AITransfer();
            this.AILegions();
            this.AITrainChildren();
            this.AIFinished = true;
            Session.Current.Scenario.Threading = false;
        }

        class DistanceComparer : IComparer<GameObject>
        {
            private readonly int targetX;
            private readonly int targetY;
            public DistanceComparer(Architecture target)
            {
                var pos = target.Position;
                targetX = pos.X;
                targetY = pos.Y;
            }

            public int Compare(GameObject x, GameObject y)
            {
                var px = ((Architecture)x).Position;
                var py = ((Architecture)y).Position;
                long dx1 = px.X - targetX;
                long dy1 = px.Y - targetY;
                long dx2 = py.X - targetX;
                long dy2 = py.Y - targetY;
                long a = dx1 * dx1 + dy1 * dy1;
                long b = dx2 * dx2 + dy2 * dy2;
                return a.CompareTo(b);
            }
        }

        private void WithdrwalTransfer(List<Architecture> architectures)
        {
            foreach (var architecture in architectures)
            {
                if (architecture.Abandoned)
                {
                    architecture.WithdrawPerson();
                    architecture.WithdrawMilitaries();
                }

                if (architecture.HasHostileTroopsInView())
                {
                    architecture.WithdrawResources();
                }
            }
        }

        public void FullTransfer(List<Architecture> srcArch, List<Architecture> destArch, bool resource, bool person, bool military)
        {
            foreach (var a in srcArch)
            {
                if (a.Abandoned) continue;

                List<Architecture> candidates = null;
                List<Architecture> GetCandidates()
                {
                    if (candidates == null)
                    {
                        candidates = new List<Architecture>(destArch);
                        candidates.Sort(new DistanceComparer(a));
                    }
                    return candidates;
                }

                if (a != PlanExpandArchitecture && a.Fund >= a.FundCeiling * 0.9 && resource && a.IsFundAbundant)
                {
                    foreach (var b in GetCandidates())
                    {
                        if (b.Fund + b.FundInPack < b.FundCeiling * 0.8 && !b.Abandoned && b != a)
                        {
                            int toTransfer = (int) (Math.Min(a.Fund - a.FundCeiling * (a.FrontLine ? 0.7 : 0.5), b.FundCeiling * 0.8 - b.Fund - b.FundInPack));
                            b.CallResource(a, toTransfer, 0);
                            if (a.Fund < a.FundCeiling * 0.9) break;
                        }
                    }
                }
                if (a.Food >= a.FoodCeiling * 0.9 && resource && a.IsFoodAbundant)
                {
                    foreach (var b in GetCandidates())
                    {
                        if (b.Food + b.FoodInPack < b.FoodCeiling * 0.8 && !b.Abandoned && b != a)
                        {
                            int toTransfer = (int)(Math.Min(a.Food - a.FoodCeiling * (a.FrontLine ? 0.7 : 0.5), b.FoodCeiling * 0.8 - b.Food - b.FoodInPack));
                            b.CallResource(a, 0, toTransfer);
                            if (a.Food < a.FoodCeiling * 0.9) break;
                        }
                    }
                }

                if (a.IsTroopExceedsLimit && military && !a.FrontLine)
                {
                    int toSend = a.ArmyScale / 2;
                    foreach (var b in GetCandidates())
                    {
                        if (b.FrontLine && b.IsFoodTwiceAbundant && !b.Abandoned & b != a)
                        {
                            int sent = b.CallMilitary(a, toSend);
                            toSend -= sent;
                            if (toSend <= 0) break;
                        }
                    }
                }
            }
        }

        public void PersonRegroupTransfer(List<Architecture> archs)
        {
            if (archs == null || archs.Count <= 1) return;
            if (GameObject.Random(Math.Max(1, 30 / Math.Max(1, Session.Current.Scenario.Parameters.DayInTurn))) == 0)
            {
                var protectedOfficers = GetProtectedCityOfficers();
                var archSet = new HashSet<Architecture>(archs);

                bool CanRegroupMove(Person target, Architecture dest)
                {
                    if (target == null || target == Leader || target.Status != PersonStatus.Normal) return false;
                    if (target.BelongedFaction != this || target.LocationTroop != null) return false;
                    var srcArch = target.LocationArchitecture;
                    if (srcArch == null || srcArch == dest || !archSet.Contains(srcArch)) return false;
                    if (target.BelongedArchitecture?.BelongedSection?.AIDetail?.AutoRun != true) return false;
                    if (target.DontMoveMeUnlessIMust || protectedOfficers.Contains(target)) return false;
                    return true;
                }

                foreach (var a in archs)
                {
                    foreach (var p in a.GetPersonsExcludeNvGuan())
                    {
                        if (p.Status == PersonStatus.Normal && p.LocationArchitecture != null && p.LocationTroop == null)
                        {
                            if (CanRegroupMove(p.Spouse, p.LocationArchitecture))
                            {
                                foreach (var military in p.Spouse.LeadingArmies)
                                {
                                    p.Spouse.LocationArchitecture.TransferMilitary(military, p.LocationArchitecture);
                                }
                                p.Spouse.MoveToArchitecture(p.LocationArchitecture);
                            }

                            if (p.Brothers.Count > 0)
                            {
                                foreach (Person q in p.Brothers)
                                {
                                    if (CanRegroupMove(q, p.LocationArchitecture))
                                    {
                                        foreach (var military in q.LeadingArmies)
                                        {
                                            q.LocationArchitecture.TransferMilitary(military, p.LocationArchitecture);
                                        }
                                        q.MoveToArchitecture(p.LocationArchitecture);
                                    }
                                }
                            }
                        }

                    }
                }
            }
        }

        private void RefreshPlanExpandArchitecture(List<Architecture> scope, Dictionary<Architecture, int> minFund)
        {
            if (IsAlien || Session.Current.Scenario.IsPlayer(this))
            {
                PlanExpandArchitecture = null;
                return;
            }

            bool IsValidExpandPlan(Architecture arch)
            {
                if (arch == null || arch.Abandoned || !scope.Contains(arch)) return false;
                if (arch.HasHostileTroopsInView() || arch.RecentlyAttacked > 0) return false;
                if (arch.ExpandFund() <= 0 || arch.Kind.Expandable < arch.JianzhuGuimo) return false;
                if (arch.JianzhuGuimo != 1 && arch.JianzhuGuimo != 4 && arch.JianzhuGuimo != 5) return false;
                return arch.CanExpandExceptFund()
                    || (arch.IsCandidateForLv2Development() && arch.GetInternalDevelopmentMinRatio() >= 0.70);
            }

            if (PlanExpandArchitecture != null && !IsValidExpandPlan(PlanExpandArchitecture))
            {
                PlanExpandArchitecture = null;
            }

            long totalSurplus = 0;
            foreach (var arch in scope)
            {
                if (arch.Abandoned) continue;
                int mf = minFund.TryGetValue(arch, out int v) ? v : arch.EnoughFund;
                if (arch.Fund > mf)
                {
                    totalSurplus += arch.Fund - mf;
                }
            }

            if (PlanExpandArchitecture != null)
            {
                if (totalSurplus + PlanExpandArchitecture.Fund < PlanExpandArchitecture.ExpandFund() * 0.5)
                {
                    PlanExpandArchitecture = null;
                }
                else
                {
                    return;
                }
            }

            Architecture best = null;
            long bestScore = long.MinValue;
            foreach (var arch in scope)
            {
                if (!IsValidExpandPlan(arch)) continue;

                int expandCost = arch.ExpandFund();
                if (totalSurplus < expandCost * 0.6 && arch.Fund < expandCost * 0.5) continue;

                long score = arch.Population + arch.Fund * 2L;
                if (arch.CanExpandExceptFund()) score += 1_000_000;
                if (arch.GetInternalDevelopmentMinRatio() >= 0.85) score += 200_000;
                if (arch.JianzhuGuimo == 1) score += 300_000;
                if (!arch.IsActiveFrontLine) score += 400_000;
                if (arch.PotentialFrontLine) score += 80_000;
                if (arch.IsStateAdmin || arch.IsRegionCore || arch.IsStrategicCenter) score += 80_000;

                if (score > bestScore)
                {
                    bestScore = score;
                    best = arch;
                }
            }

            PlanExpandArchitecture = best;
        }

        /// <summary>
        /// 定期跨战区换防：不仅把后方名将换往前线，也把滞留在弱邻次要战区的一线S/A级名将与主敌/玩家重战区的纯文官或二三流武将对调，
        /// 让主战区真正拥有顶级统武名将抗衡玩家与头号强敌
        /// </summary>
        private void SwapCombatAndCivilOfficers(List<Architecture> archs)
        {
            if (IsAlien || Session.Current.Scenario.IsPlayer(this) || archs.Count <= 1) return;
            if (GameObject.Random(Math.Max(1, 3 / Math.Max(1, Session.Current.Scenario.Parameters.DayInTurn))) != 0) return;

            var rot = Architecture.CityOfficeSettings.AIRotation;
            var theaterCfg = FactionScaleHelper.TheaterAI;
            int minRearMayorSwapDays = Math.Max(90, rot.GovernorTenureProtectionDays / 3);
            int minRearDeputySwapDays = Math.Max(90, rot.DeputyTenureProtectionDays / 3);
            int minSecOfficerSwapDays = Math.Max(30, theaterCfg.SecondaryOfficerSwapMinTenureDays);

            var protectedOfficers = GetProtectedCityOfficers();
            var sourceStars = new List<(Architecture arch, Person person, bool isOfficer, bool fromSecondary)>();
            var frontReplaceables = new List<(Architecture arch, Person person, bool isPriorityFront, bool isOfficer, int existingStars)>();

            // 先统计每座优先/主战区当前已有的顶级猛将人数，优先补强“0~1 员顶级战将”的薄弱重战区
            var cityStarCount = new Dictionary<Architecture, int>();
            foreach (var arch in archs)
            {
                if (arch == null || arch.Abandoned) continue;
                int stars = 0;
                foreach (var p in arch.GetPersonsExcludeNvGuan())
                {
                    if (IsTopCombatOrStrategistStar(p)) stars++;
                }
                cityStarCount[arch] = stars;
            }

            foreach (var arch in archs)
            {
                if (arch == null || arch.Abandoned) continue;
                bool underAttack = arch.HasHostileTroopsInView() || arch.RecentlyAttacked > 0;
                bool isPriority = IsPriorityFrontline(arch);
                bool isMajor = IsMajorFrontline(arch);
                bool isSecondary = IsSecondaryFrontline(arch);
                bool isActiveFront = arch.withoutTruceFrontline || arch.orientationFrontLine || underAttack;
                var movable = arch.MovablePersons;
                if (movable.Count == 0) continue;

                if (isMajor || isActiveFront)
                {
                    // 优先/主战区：不仅换出纯文官，面对主敌/玩家的重战区还允许把二三流非顶级武将换出去接顶级名将
                    if (isMajor)
                    {
                        int curStars = cityStarCount.GetValueOrDefault(arch, 0);
                        foreach (var p in movable)
                        {
                            if (p == null || p == Leader || p.NvGuan || p.DontMoveMeUnlessIMust || p.HasFollowingArmy || p.HasLeadingArmy) continue;
                            bool isOff = protectedOfficers.Contains(p);
                            bool isPureCivil = !Architecture.IsFrontlineCombatOrStrategist(p)
                                && p.Command < 58 && p.Strength < 58 && p.FightingForce < 18000 && p.SubFightingForce < 24000;
                            bool isMediocreOnPriority = isPriority
                                && !IsTopCombatOrStrategistStar(p)
                                && p.Intelligence < 88;

                            if (isPureCivil && !isOff)
                            {
                                frontReplaceables.Add((arch, p, isPriority, false, curStars));
                            }
                            else if (isMediocreOnPriority && (!isOff || curStars == 0))
                            {
                                frontReplaceables.Add((arch, p, true, isOff, curStars));
                            }
                        }
                    }

                    // 次要战区（如接壤 1~6 城弱邻，且未遭围攻）：允许抽调滞留于此的顶级一线名将支援主敌/玩家重战区
                    if (isSecondary && !underAttack)
                    {
                        foreach (var p in movable)
                        {
                            if (p == null || p == Leader || p.NvGuan || p.DontMoveMeUnlessIMust || p.HasFollowingArmy || p.HasLeadingArmy) continue;
                            if (!IsTopCombatOrStrategistStar(p)) continue;

                            bool isOff = protectedOfficers.Contains(p);
                            if (!isOff)
                            {
                                sourceStars.Add((arch, p, false, true));
                            }
                            else
                            {
                                bool tenureMet = (p == arch.Mayor && arch.MayorOnDutyDays >= minSecOfficerSwapDays)
                                    || (p == arch.CivilDeputy && arch.CivilDeputyOnDutyDays >= minSecOfficerSwapDays)
                                    || (p == arch.MilitaryDeputy && arch.MilitaryDeputyOnDutyDays >= minSecOfficerSwapDays);
                                if (tenureMet)
                                {
                                    sourceStars.Add((arch, p, true, true));
                                }
                            }
                        }
                    }
                }
                else if (!underAttack)
                {
                    bool safeRear = !arch.FrontLine && !arch.PotentialFrontLine;
                    foreach (var p in movable)
                    {
                        if (p == null || p == Leader || p.NvGuan || p.DontMoveMeUnlessIMust || p.HasFollowingArmy || p.HasLeadingArmy) continue;
                        bool isOff = protectedOfficers.Contains(p);
                        if (!isOff)
                        {
                            if (IsTopCombatOrStrategistStar(p) || Architecture.IsFrontlineCombatOrStrategist(p))
                            {
                                sourceStars.Add((arch, p, false, false));
                            }
                        }
                        else if (safeRear && IsTopCombatOrStrategistStar(p))
                        {
                            bool tenureMet = (p == arch.Mayor && arch.MayorOnDutyDays >= minRearMayorSwapDays)
                                || (p == arch.CivilDeputy && arch.CivilDeputyOnDutyDays >= minRearDeputySwapDays)
                                || (p == arch.MilitaryDeputy && arch.MilitaryDeputyOnDutyDays >= minRearDeputySwapDays);
                            if (tenureMet)
                            {
                                sourceStars.Add((arch, p, true, false));
                            }
                        }
                    }
                }
            }

            if (sourceStars.Count == 0 || frontReplaceables.Count == 0) return;

            // 优先抽后方闲散猛将 -> 次要战区闲散猛将 -> 任期达标的在任强将；同级按战力降序
            sourceStars.Sort((a, b) =>
            {
                int offCmp = a.isOfficer.CompareTo(b.isOfficer);
                if (offCmp != 0) return offCmp;
                int rearCmp = a.fromSecondary.CompareTo(b.fromSecondary);
                if (rearCmp != 0) return rearCmp;
                return b.person.FightingForce.CompareTo(a.person.FightingForce);
            });

            // 优先补强接壤玩家/主敌、且当前顶级名将最少的重战区；同城优先换出战力最低的文官/弱将
            frontReplaceables.Sort((a, b) =>
            {
                int prioCmp = b.isPriorityFront.CompareTo(a.isPriorityFront);
                if (prioCmp != 0) return prioCmp;
                int starNeedCmp = a.existingStars.CompareTo(b.existingStars);
                if (starNeedCmp != 0) return starNeedCmp;
                int threatA = (a.arch.HasBorderWithPlayerHostile() ? 350 : 0) + a.arch.ActiveTotalEnemyScale;
                int threatB = (b.arch.HasBorderWithPlayerHostile() ? 350 : 0) + b.arch.ActiveTotalEnemyScale;
                int cmp = threatB.CompareTo(threatA);
                if (cmp != 0) return cmp;
                return a.person.FightingForce.CompareTo(b.person.FightingForce);
            });

            int maxSwaps = Math.Min(Math.Max(1, theaterCfg.MaxStarSwapsPerTick), Math.Min(sourceStars.Count, frontReplaceables.Count));
            int maxOfficerSwaps = Math.Max(1, theaterCfg.MaxOfficerSwapsPerTick);
            var usedStars = new HashSet<Person>();
            var usedWeak = new HashSet<Person>();
            int swapped = 0;
            int swappedOfficers = 0;

            foreach (var fc in frontReplaceables)
            {
                if (swapped >= maxSwaps) break;
                if (usedWeak.Contains(fc.person)) continue;

                (Architecture arch, Person person, bool isOfficer, bool fromSecondary) bestStar = default;
                bool found = false;
                int fcMaxCombat = Math.Max(fc.person.Command, fc.person.Strength);

                foreach (var rs in sourceStars)
                {
                    if (usedStars.Contains(rs.person)) continue;
                    if (rs.arch == fc.arch) continue;
                    // 次要战区的名将只换往主敌/玩家高优先重战区，避免次要战区之间无效互换
                    if (rs.fromSecondary && !fc.isPriorityFront) continue;

                    int rsMaxCombat = Math.Max(rs.person.Command, rs.person.Strength);
                    bool significantUpgrade = rs.person.FightingForce >= fc.person.FightingForce + theaterCfg.StarSwapMinFightingForceGap
                        || rsMaxCombat >= fcMaxCombat + theaterCfg.StarSwapMinStatGap;
                    if (!significantUpgrade) continue;

                    if (rs.isOfficer || fc.isOfficer)
                    {
                        if (swappedOfficers >= maxOfficerSwaps) continue;
                        // 破例抽调在任强将时，换过去的人至少应具备基本内政或守城能力便于接班
                        if (!rs.fromSecondary && fc.person.Politics < 50 && fc.person.Intelligence < 50) continue;
                        if (rs.fromSecondary && fcMaxCombat < 50 && fc.person.Politics < 55 && fc.person.Intelligence < 55) continue;
                    }

                    bestStar = rs;
                    found = true;
                    break;
                }

                if (!found) continue;

                bestStar.person.MoveToArchitecture(fc.arch);
                fc.person.MoveToArchitecture(bestStar.arch);
                usedStars.Add(bestStar.person);
                usedWeak.Add(fc.person);
                swapped++;
                if (bestStar.isOfficer || fc.isOfficer) swappedOfficers++;
            }
        }

        public void AllocationTransfer(List<Architecture> srcArch, List<Architecture> destArch, bool resource, bool person, bool military)
        {
            Dictionary<Architecture, int> minPerson = new Dictionary<Architecture, int>();
            Dictionary<Architecture, int> minFund = new Dictionary<Architecture, int>();
            Dictionary<Architecture, int> minFood = new Dictionary<Architecture, int>();
            Dictionary<Architecture, int> minTroop = new Dictionary<Architecture, int>();
            Dictionary<Architecture, int> goodPerson = new Dictionary<Architecture, int>();
            Dictionary<Architecture, int> goodFund = new Dictionary<Architecture, int>();
            Dictionary<Architecture, int> goodFood = new Dictionary<Architecture, int>();
            Dictionary<Architecture, int> goodTroop = new Dictionary<Architecture, int>();
            Dictionary<Architecture, int> tier = new Dictionary<Architecture, int>();
            Dictionary<Architecture, bool> isMajorFront = new Dictionary<Architecture, bool>();
            Dictionary<Architecture, bool> isSecondaryFront = new Dictionary<Architecture, bool>();
            Dictionary<Architecture, bool> hostileInViewCache = new Dictionary<Architecture, bool>();
            Dictionary<Architecture, List<Architecture>> sortedSrcCache = null;
            var theaterCfg = FactionScaleHelper.TheaterAI;

            bool IsHostileInView(Architecture arch)
            {
                if (!hostileInViewCache.TryGetValue(arch, out bool hasHostile))
                {
                    hasHostile = arch.HasHostileTroopsInView();
                    hostileInViewCache[arch] = hasHostile;
                }
                return hasHostile;
            }

            int EffectiveArmyScale(Architecture arch) => arch.ArmyScale + arch.TransferingMilitariesScale;

            List<Architecture> GetSortedSrc(Architecture dest)
            {
                sortedSrcCache ??= new Dictionary<Architecture, List<Architecture>>();
                if (!sortedSrcCache.TryGetValue(dest, out var sorted))
                {
                    sorted = new List<Architecture>(srcArch);
                    sorted.Sort(new DistanceComparer(dest));
                    sortedSrcCache[dest] = sorted;
                }
                return sorted;
            }

            bool urgent = false;
            bool isAiNormalFaction = !IsAlien && !Session.Current.Scenario.IsPlayer(this);

            int totalCombatPerson = 0;
            int totalActiveFrontline = 0;
            var allScope = srcArch.Union(destArch).ToList();

            foreach (var a in srcArch)
            {
                foreach (var p in a.GetPersonsExcludeNvGuan())
                {
                    if (p.Command > 50 || p.Strength > 50)
                    {
                        totalCombatPerson++;
                    }
                }
                if (a.withoutTruceFrontline || a.orientationFrontLine || IsHostileInView(a) || a.RecentlyAttacked > 0)
                {
                    totalActiveFrontline++;
                }
            }
            int avgFrontlinePerson = totalActiveFrontline == 0
                ? 0
                : Math.Max(3, totalCombatPerson / totalActiveFrontline);

            foreach (var a in allScope)
            {
                if (a.Abandoned) continue;

                bool hostileInView = IsHostileInView(a);
                int archTier;
                if (hostileInView || a.RecentlyAttacked > 0)
                {
                    archTier = 0;
                    urgent = true;
                }
                else if (a.withoutTruceFrontline || a.orientationFrontLine)
                {
                    archTier = 1;
                }
                else if (a.PotentialFrontLine || a.noFactionFrontline || a.FrontLine)
                {
                    archTier = 2;
                }
                else
                {
                    archTier = 3;
                }
                tier[a] = archTier;

                int maxEnemy = a.ActiveMaxEnemyScale;
                int totalEnemy = a.ActiveTotalEnemyScale;
                int activeThreat = Math.Max(a.HostileScale, a.OrientationScale);
                bool aMajorFront = isAiNormalFaction && IsMajorFrontline(a);
                bool aSecondaryFront = isAiNormalFaction && IsSecondaryFrontline(a);
                isMajorFront[a] = aMajorFront;
                isSecondaryFront[a] = aSecondaryFront;
                int playerBonus = a.HasBorderWithPlayerHostile() ? theaterCfg.MajorFrontPlayerBonusScale : 0;

                // 1. 兵力目标（按战区紧急度、主敌/玩家重战区 vs 弱邻次要战区分层设定）
                if (archTier == 0)
                {
                    int enemyScale = Math.Max(activeThreat, maxEnemy * 2);
                    int mt = Math.Clamp(Math.Max(a.TroopReserveScale, enemyScale / 2 + 50), 50, 260);
                    int gt = Math.Clamp(Math.Max(enemyScale + 80, mt + 80), mt, 480);
                    minTroop[a] = mt;
                    goodTroop[a] = gt;
                }
                else if (archTier == 1)
                {
                    bool facesMainEnemy = isAiNormalFaction && BordersFaction(a, MainEnemyFaction);
                    int mainTheaterBonus = facesMainEnemy ? theaterCfg.MajorFrontMainEnemyBonusScale : 0;
                    int expansionSurgeBonus = (isAiNormalFaction && ArchitectureCount >= 8 && !aSecondaryFront) ? 40 : 0;
                    int mt = Math.Clamp(Math.Max(a.TroopReserveScale, maxEnemy / 2 + 20 + playerBonus / 2), 35, 135);
                    int offensiveBonus = a.PlanArchitecture != null ? 55 : 0;
                    int rawGood = Math.Max(Math.Max(activeThreat, maxEnemy * 2 + 50), totalEnemy * 3 / 2) + offensiveBonus + playerBonus + mainTheaterBonus + expansionSurgeBonus;

                    // 弱邻次要战区显著收敛囤兵目标，把多余兵力腾出来集中投送到主敌/玩家重战区
                    if (aSecondaryFront)
                    {
                        mt = Math.Max(20, (int)(mt * theaterCfg.SecondaryTheaterMinTroopScale));
                        rawGood = Math.Max(mt + 20, (int)(rawGood * theaterCfg.SecondaryTheaterGoodTroopScale));
                    }
                    else if (isAiNormalFaction && MainEnemyFaction != null && !facesMainEnemy && playerBonus == 0)
                    {
                        rawGood = Math.Max(mt + 35, (int)(rawGood * 0.85));
                    }
                    int capGood = Math.Max(420, maxEnemy * 2 + 120);
                    int gt = Math.Clamp(Math.Max(rawGood, mt + (aSecondaryFront ? 20 : 50)), mt, capGood);
                    minTroop[a] = mt;
                    goodTroop[a] = gt;
                }
                else if (archTier == 2)
                {
                    if (a.FrontLine && !a.withoutTruceFrontline)
                    {
                        // 停战/和平条约边界：仅留轻度警戒，长停战期允许把大部队调去真前线救急
                        int shortestTruce = a.GetShortestHostileTruceDays();
                        if (shortestTruce <= 90)
                        {
                            minTroop[a] = 25;
                            goodTroop[a] = 45;
                        }
                        else
                        {
                            minTroop[a] = 0;
                            goodTroop[a] = 25;
                        }
                    }
                    else if (a.PotentialFrontLine)
                    {
                        // 二线潜在前线：绝不抢真前线的兵，但在真前线达标后可从大后方前推预备队，且随时供真前线抽调
                        minTroop[a] = 0;
                        goodTroop[a] = 50;
                    }
                    else
                    {
                        // 空城边界：配齐一支以上主力以便迅速出兵拓荒占城
                        minTroop[a] = 20;
                        goodTroop[a] = 65;
                    }
                }
                else
                {
                    // 深后方安全城池：不再扣留 35 规模守军，成军即向前线输送
                    minTroop[a] = 0;
                    goodTroop[a] = 0;
                }

                // 2. 武将目标（前线保障带兵主力，后方大城与待升二级城池保障募兵/练兵/内政班底）
                if (archTier == 0)
                {
                    int mp = Math.Max(4, Math.Max(a.EffectiveMilitaryCount + 2, a.EnoughPeople + a.JianzhuGuimo));
                    minPerson[a] = Math.Min(10, mp);
                    goodPerson[a] = Math.Max(minPerson[a] + 2, Math.Min(14, Math.Max(avgFrontlinePerson + 3, a.EffectiveMilitaryCount + 3)));
                }
                else if (archTier == 1)
                {
                    int threatExtra = maxEnemy >= 120 ? 2 : (maxEnemy >= 60 ? 1 : 0);
                    int mp = Math.Max(3 + threatExtra, Math.Min(Math.Max(avgFrontlinePerson, 4 + threatExtra), Math.Max(a.EffectiveMilitaryCount + 1, 3 + threatExtra)));
                    if (a.PlanArchitecture != null)
                    {
                        mp = Math.Max(mp, Math.Min(avgFrontlinePerson + 1, Math.Max(5, a.EffectiveMilitaryCount + 1)));
                    }
                    minPerson[a] = Math.Min(9, mp);
                    int gp = Math.Max(minPerson[a], Math.Max(avgFrontlinePerson + threatExtra + 1, Math.Max(a.EffectiveMilitaryCount + 2, a.EnoughPeople)));
                    goodPerson[a] = Math.Max(minPerson[a], Math.Min(12, gp));
                }
                else
                {
                    int hubMin = 0;
                    int hubGood = 0;
                    if (a.IsMegaRecruitmentHub)
                    {
                        bool superCity = a.Population >= 500000 || a.JianzhuGuimo >= 9;
                        hubMin = superCity ? 4 : 3;
                        hubGood = superCity ? 6 : 5;
                    }
                    else if (a.IsBigRecruitmentHub)
                    {
                        hubMin = 2;
                        hubGood = 4;
                    }
                    else if (a.IsCandidateForLv2Development() && !a.IsVeryGood())
                    {
                        hubMin = 2;
                        hubGood = 3;
                    }
                    else if (a.HasUntrainedMilitary)
                    {
                        hubMin = 1;
                        hubGood = 2;
                    }
                    else if (a.Kind.HasPopulation && a.Population >= 20000 && (!a.IsVeryGood() || a.PotentialFrontLine))
                    {
                        hubMin = 1;
                        hubGood = 2;
                    }
                    else if (a.IsNetLosingPopulation)
                    {
                        hubMin = Math.Max(1, Math.Min(2, a.EnoughPeople));
                        hubGood = Math.Max(hubMin, Math.Min(3, a.EnoughPeople));
                    }

                    if (a.PotentialFrontLine && a.Kind.HasPopulation && a.Population >= 20000)
                    {
                        hubGood = Math.Max(hubGood, 3);
                    }

                    minPerson[a] = hubMin;
                    goodPerson[a] = Math.Max(hubMin, Math.Max(hubGood, !a.IsVeryGood() ? Math.Min(4, a.EnoughPeople) : hubGood));
                }

                // 3. 钱粮目标
                int foodCap = (int)(a.FoodCeiling * 9L / 10L);
                int enoughFund = a.EnoughFund;
                int baseFoodFloor = a.IsMegaRecruitmentHub
                    ? 120000
                    : (a.IsBigRecruitmentHub ? 60000 : (a.Kind.HasPopulation && a.Population >= 20000 ? 15000 : 5000));
                minFund[a] = enoughFund;
                minFood[a] = Math.Min(foodCap, Math.Max(a.EnoughFood, baseFoodFloor));
                goodFood[a] = Math.Min(foodCap, Math.Max(a.AbundantFood, Math.Max(minFood[a], baseFoodFloor * 2)));
                goodFund[a] = Math.Max(a.AbundantFund, minFund[a]);

                // 精锐重兵驻防导致月净收支为负的城池，提前拉高调拨保底线，由后方粮仓重镇/商贸重镇持续供血
                if (a.ExpectedNetFund < 0)
                {
                    int deficitBufferFund = Math.Min(120000, (-a.ExpectedNetFund) * 3);
                    minFund[a] = Math.Max(minFund[a], enoughFund + deficitBufferFund);
                    goodFund[a] = Math.Max(goodFund[a], minFund[a] + deficitBufferFund);
                }
                if (a.ExpectedNetFood < 0)
                {
                    int deficitBufferFood = Math.Min(foodCap, (-a.ExpectedNetFood) * 3);
                    minFood[a] = Math.Min(foodCap, Math.Max(minFood[a], deficitBufferFood));
                    goodFood[a] = Math.Min(foodCap, Math.Max(goodFood[a], Math.Min(foodCap, minFood[a] * 2)));
                }
                // 安全后方高顺差粮仓/商贸重镇压低留存余粮余款门槛，更积极向前线与募兵枢纽输血（但不抽走正在攒钱升级的非大型设施预算）
                if (archTier >= 2 && a != PlanExpandArchitecture)
                {
                    if (a.ExpectedNetFood > 80000)
                    {
                        goodFood[a] = Math.Min(goodFood[a], Math.Max(minFood[a], baseFoodFloor + 60000));
                    }
                    if (a.ExpectedNetFund > 3000)
                    {
                        int planProtect = (a.PlanFacilityKind != null && !a.PlanFacilityKind.IsMajorFacility)
                            ? Math.Min(a.GetFacilityFundCost(a.PlanFacilityKind), FactionScaleHelper.FacilityAI.NonMajorPlanFundReserveCap) + 2000
                            : 0;
                        int tributeProtect = a == this.Capital ? a.ExpectedTributeExpense : 0;
                        goodFund[a] = Math.Min(goodFund[a], Math.Max(minFund[a] + tributeProtect, enoughFund + Math.Max(15000, Math.Max(planProtect, tributeProtect))));
                    }
                }

                // 背负外交定期贡赋的都城保留额外缓冲，防止被后方抽血或跨月运款延迟导致断贡
                if (a == this.Capital && a.ExpectedTributeExpense > 0)
                {
                    goodFund[a] = Math.Max(goodFund[a], minFund[a] + a.ExpectedTributeExpense);
                }

                // 活跃前线根据目标兵力提前配足军粮与军费，防止大军调入后断粮或停薪
                if (archTier <= 1)
                {
                    int targetScaleFood = Math.Min(foodCap, Math.Max(goodFood[a], goodTroop[a] * 3500));
                    goodFood[a] = Math.Max(goodFood[a], targetScaleFood);
                    if (EffectiveArmyScale(a) < goodTroop[a])
                    {
                        int frontlineMinFood = Math.Min(foodCap, Math.Max(200000, minTroop[a] * 2500));
                        minFood[a] = Math.Max(minFood[a], frontlineMinFood);
                        goodFood[a] = Math.Max(goodFood[a], Math.Min(foodCap, Math.Max(goodFood[a], frontlineMinFood * 2)));
                    }
                }

                if (isAiNormalFaction)
                {
                    int eliteFundNeed = a.GetDesiredPrivateEliteFund();
                    if (eliteFundNeed > 0)
                    {
                        minPerson[a] = Math.Max(minPerson[a], 2);
                        goodPerson[a] = Math.Max(goodPerson[a], 3);

                        int desiredGoodFund = enoughFund + eliteFundNeed;
                        int desiredMinFund = (enoughFund + eliteFundNeed + 1) / 2;
                        minFund[a] = Math.Max(minFund[a], desiredMinFund);
                        goodFund[a] = Math.Max(goodFund[a], desiredGoodFund);
                    }

                    if (archTier <= 1 && a.Kind.HasPopulation && EffectiveArmyScale(a) < goodTroop[a])
                    {
                        int frontlineMinFund = enoughFund + (EffectiveArmyScale(a) < minTroop[a] ? 6000 : 3000);
                        minFund[a] = Math.Max(minFund[a], frontlineMinFund);
                        goodFund[a] = Math.Max(goodFund[a], minFund[a] + 4000);
                    }
                }
                else if (IsAlien && a == Capital && PersonCount >= 2)
                {
                    minPerson[a] = Math.Max(minPerson[a], 1);
                    goodPerson[a] = Math.Max(goodPerson[a], 2);
                }
            }

            // 规划二级/高级扩建目标城池（在不影响前线保底钱粮的前提下定向攒够扩建资金）
            if (isAiNormalFaction && resource)
            {
                RefreshPlanExpandArchitecture(allScope, minFund);
                if (PlanExpandArchitecture != null && goodFund.ContainsKey(PlanExpandArchitecture))
                {
                    int expandTarget = PlanExpandArchitecture.ExpandFund() + minFund[PlanExpandArchitecture];
                    goodFund[PlanExpandArchitecture] = Math.Max(goodFund[PlanExpandArchitecture], expandTarget);
                    if (!PlanExpandArchitecture.IsVeryGood())
                    {
                        minPerson[PlanExpandArchitecture] = Math.Max(minPerson[PlanExpandArchitecture], 2);
                        goodPerson[PlanExpandArchitecture] = Math.Max(goodPerson[PlanExpandArchitecture], 4);
                    }
                }
            }

            // 按战略优先级 + 敌我悬殊缺口排序，确保高危前线（如面对强敌的官渡/许县/平舆/寿春）最先获得增援
            var destOrdered = new List<Architecture>();
            foreach (var a in destArch)
            {
                if (!a.Abandoned && tier.ContainsKey(a))
                {
                    destOrdered.Add(a);
                }
            }
            destOrdered.Sort((x, y) =>
            {
                int cmp = tier[x].CompareTo(tier[y]);
                if (cmp != 0) return cmp;
                int scoreX = (x.HasBorderWithPlayerHostile() ? 250 : 0)
                    + (BordersFaction(x, MainEnemyFaction) ? 180 : 0)
                    + (x.CriticalHostile ? 100 : 0)
                    + Math.Max(0, goodTroop[x] - EffectiveArmyScale(x));
                int scoreY = (y.HasBorderWithPlayerHostile() ? 250 : 0)
                    + (BordersFaction(y, MainEnemyFaction) ? 180 : 0)
                    + (y.CriticalHostile ? 100 : 0)
                    + Math.Max(0, goodTroop[y] - EffectiveArmyScale(y));
                return scoreY.CompareTo(scoreX);
            });

            // 前线/募兵枢纽/练兵城不能把无法征兵作战的女官算作有效武将；纯内政后方城允许女官顶替文职基数
            int EffectivePersonForRole(Architecture arch)
            {
                int t = tier.TryGetValue(arch, out var tv) ? tv : 3;
                bool needsMilitaryOfficers = t <= 1
                    || arch.IsBigRecruitmentHub
                    || arch.HasUntrainedMilitary
                    || arch.PotentialFrontLine
                    || arch.PlanArchitecture != null;
                return needsMilitaryOfficers
                    ? arch.EffectiveMilitaryPersonCount
                    : (arch.PersonCount + arch.MovingPersonCount);
            }

            // ========== 阶段零：都城定期贡赋优先集资（避免前线抽空余款导致月初断贡违约） ==========
            if (resource && Capital != null && !Capital.Abandoned && tier.ContainsKey(Capital) && destArch.Contains(Capital))
            {
                int tributeMonthly = Capital.ExpectedTributeExpense;
                if (tributeMonthly > 0)
                {
                    int tributeFloor = Math.Max(minFund[Capital], tributeMonthly);
                    int tributeTarget = Math.Max(minFund[Capital] + tributeMonthly, tributeMonthly * 2);
                    if (Capital.Fund + Capital.FundInPack < tributeTarget)
                    {
                        int deficitFund = Math.Max(0, tributeTarget - Capital.Fund - Capital.FundInPack);
                        var candidates = GetSortedSrc(Capital);

                        foreach (var b in candidates)
                        {
                            if (b.Abandoned || b == Capital || !tier.ContainsKey(b)) continue;
                            if (!b.withoutTruceFrontline && !IsHostileInView(b))
                            {
                                int availFund = Math.Max(0, b.Fund - goodFund[b]);
                                int transferFund = Math.Min(deficitFund, availFund);
                                if (transferFund > 100 && Capital.CallResource(b, transferFund, 0))
                                {
                                    deficitFund -= transferFund;
                                    if (deficitFund <= 0) break;
                                }
                            }
                        }

                        if (deficitFund > 0 && Capital.Fund + Capital.FundInPack < tributeFloor)
                        {
                            foreach (var b in candidates)
                            {
                                if (b.Abandoned || b == Capital || !tier.ContainsKey(b)) continue;
                                if (!IsHostileInView(b))
                                {
                                    int availFund = Math.Max(0, b.Fund - goodFund[b]);
                                    int transferFund = Math.Min(deficitFund, availFund);
                                    if (transferFund > 100 && Capital.CallResource(b, transferFund, 0))
                                    {
                                        deficitFund -= transferFund;
                                        if (deficitFund <= 0) break;
                                    }
                                }
                            }
                        }

                        if (Capital.Fund + Capital.FundInPack < tributeFloor)
                        {
                            int urgentDeficit = Math.Max(0, tributeFloor - Capital.Fund - Capital.FundInPack);
                            foreach (var b in candidates)
                            {
                                if (b.Abandoned || b == Capital || !tier.ContainsKey(b)) continue;
                                if (tier[b] >= 2 && !IsHostileInView(b))
                                {
                                    int availFund = Math.Max(0, b.Fund - minFund[b]);
                                    int transferFund = Math.Min(urgentDeficit, availFund);
                                    if (transferFund > 100 && Capital.CallResource(b, transferFund, 0))
                                    {
                                        urgentDeficit -= transferFund;
                                        if (urgentDeficit <= 0) break;
                                    }
                                }
                            }
                        }
                    }
                }
            }

            // ========== 阶段一：保底调拨（Tier 0 -> Tier 1 -> Tier 2 -> Tier 3） ==========
            foreach (var a in destOrdered)
            {
                int aTier = tier[a];
                bool hostileInView = IsHostileInView(a);

                // 1) 保底调兵
                if (minTroop[a] > 0 && EffectiveArmyScale(a) < minTroop[a] && military && (a.SuspendTroopTransfer <= 0 || aTier == 0 || urgent))
                {
                    int deficit = minTroop[a] - EffectiveArmyScale(a);
                    int totalSent = 0;
                    var candidates = GetSortedSrc(a);
                    bool urgentCall = aTier == 0;
                    bool aIsMajor = isMajorFront.GetValueOrDefault(a, false);
                    bool urgentFrontReinforce = aIsMajor
                        && EffectiveArmyScale(a) < Math.Max(35, (int)(a.ActiveMaxEnemyScale * theaterCfg.MajorFrontUrgentEnemyRatio));

                    // 1A: 优先从深后方（Tier 3）与潜在前线/长停战边界（Tier 2）抽调
                    foreach (var b in candidates)
                    {
                        if (b.Abandoned || b == a || !tier.ContainsKey(b)) continue;
                        int bTier = tier[b];
                        if (bTier < 2) continue;

                        int keep = (bTier == 2 && b.FrontLine && !b.withoutTruceFrontline) ? minTroop[b] : 0;
                        if (b.ArmyScale <= keep) continue;

                        int send = a.CallMilitary(b, deficit, keep, urgentCall, urgentFrontReinforce);
                        if (send > 0)
                        {
                            totalSent += send;
                            deficit -= send;
                            if (deficit <= 0) break;
                        }
                    }

                    // 1B: 仍不足时，主敌/玩家重战区可直接从次要弱邻战区抽调超出 minTroop 的兵力；普通前线仅从安全盈余前线借调
                    if (deficit > 0 && aTier <= 1)
                    {
                        foreach (var b in candidates)
                        {
                            if (b.Abandoned || b == a || !tier.ContainsKey(b)) continue;
                            if (tier[b] != 1 || IsHostileInView(b) || b.RecentlyAttacked > 0) continue;

                            bool bIsSecondary = isSecondaryFront.GetValueOrDefault(b, false);
                            bool bIsMajor = isMajorFront.GetValueOrDefault(b, false);
                            // 次要战区不得倒抽主敌/玩家重战区的兵力
                            if (!aIsMajor && aTier > 0 && bIsMajor) continue;

                            int keep;
                            if (aTier == 0)
                            {
                                keep = Math.Max(minTroop[b], b.ActiveMaxEnemyScale);
                            }
                            else if (aIsMajor && bIsSecondary && theaterCfg.AllowMajorFrontBorrowFromSecondary)
                            {
                                keep = minTroop[b];
                            }
                            else
                            {
                                keep = goodTroop[b];
                            }
                            int minMargin = (aIsMajor && bIsSecondary && theaterCfg.AllowMajorFrontBorrowFromSecondary) ? 6 : 20;
                            if (b.ArmyScale <= keep + minMargin) continue;

                            int send = a.CallMilitary(b, deficit, keep, urgentCall, urgentFrontReinforce);
                            if (send > 0)
                            {
                                totalSent += send;
                                deficit -= send;
                                if (deficit <= 0) break;
                            }
                        }
                    }

                    if (totalSent == 0 && aTier > 0)
                    {
                        a.SuspendTroopTransfer = 5;
                    }
                }

                // 2) 保底调人
                int aEffectivePersons = EffectivePersonForRole(a);
                if (aEffectivePersons < minPerson[a] && person)
                {
                    int deficit = minPerson[a] - aEffectivePersons;
                    var candidates = GetSortedSrc(a);

                    foreach (var b in candidates)
                    {
                        if (b.Abandoned || b == a || !tier.ContainsKey(b)) continue;
                        int bEffective = EffectivePersonForRole(b);
                        int bMovable = b.EffectiveMilitaryPersonCount;
                        if (bEffective > goodPerson[b] && bMovable > 0)
                        {
                            int send = Math.Min(deficit, Math.Min(bMovable, bEffective - goodPerson[b]));
                            send = a.CallPeople(b, send);
                            if (send > 0)
                            {
                                deficit -= send;
                                if (deficit <= 0) break;
                            }
                        }
                    }
                    if (deficit > 0)
                    {
                        foreach (var b in candidates)
                        {
                            if (b.Abandoned || b == a || !tier.ContainsKey(b)) continue;
                            // 低优先级后方城不要把活跃前线的武将抽到 goodPerson 以下
                            if (aTier >= 2 && tier[b] <= 1) continue;
                            int bEffective = EffectivePersonForRole(b);
                            int bMovable = b.EffectiveMilitaryPersonCount;
                            if (bEffective > minPerson[b] && bMovable > 0)
                            {
                                int send = Math.Min(deficit, Math.Min(bMovable, bEffective - minPerson[b]));
                                send = a.CallPeople(b, send);
                                if (send > 0)
                                {
                                    deficit -= send;
                                    if (deficit <= 0) break;
                                }
                            }
                        }
                    }

                    if (deficit > 0 && aTier == 0)
                    {
                        foreach (var b in candidates)
                        {
                            if (b.Abandoned || b == a || !tier.ContainsKey(b)) continue;
                            int bEffective = EffectivePersonForRole(b);
                            int bMovable = b.EffectiveMilitaryPersonCount;
                            if (bEffective > 1 && bMovable > 0 && !IsHostileInView(b) && b.RecentlyAttacked == 0)
                            {
                                int send = Math.Min(deficit, Math.Min(bMovable, bEffective - 1));
                                send = a.CallPeople(b, send);
                                if (send > 0)
                                {
                                    deficit -= send;
                                    if (deficit <= 0) break;
                                }
                            }
                        }
                    }
                }

                // 3) 保底钱粮调拨（来源城高于自身充裕线即可外援，不再要求 2 倍充裕线）
                if ((a.Fund + a.FundInPack < minFund[a] || a.Food + a.FoodInPack < minFood[a]) && resource)
                {
                    int deficitFund = Math.Max(0, minFund[a] * 2 - a.Fund - a.FundInPack);
                    int deficitFood = Math.Max(0, minFood[a] * 2 - a.Food - a.FoodInPack);
                    deficitFood = Math.Max(0, Math.Min(deficitFood, (int)(a.FoodCeiling * 9L / 10L) - a.FoodInPack - a.Food));

                    if (deficitFund > 0 || deficitFood > 0)
                    {
                        var candidates = GetSortedSrc(a);

                        foreach (var b in candidates)
                        {
                            if (b.Abandoned || b == a || !tier.ContainsKey(b)) continue;
                            if (!b.withoutTruceFrontline && !IsHostileInView(b))
                            {
                                int availFund = b == PlanExpandArchitecture ? 0 : Math.Max(0, b.Fund - goodFund[b]);
                                int availFood = Math.Max(0, b.Food - goodFood[b]);
                                int transferFund = Math.Min(deficitFund, availFund);
                                int transferFood = Math.Min(deficitFood, availFood);
                                if ((transferFund > 100 || transferFood > 100) && a.CallResource(b, transferFund, transferFood))
                                {
                                    deficitFund -= transferFund;
                                    deficitFood -= transferFood;
                                    if (deficitFood <= 0 && deficitFund <= 0) break;
                                }
                            }
                        }
                        if (deficitFood > 0 || deficitFund > 0)
                        {
                            foreach (var b in candidates)
                            {
                                if (b.Abandoned || b == a || !tier.ContainsKey(b)) continue;
                                if (!IsHostileInView(b))
                                {
                                    int availFund = b == PlanExpandArchitecture ? 0 : Math.Max(0, b.Fund - goodFund[b]);
                                    int availFood = Math.Max(0, b.Food - goodFood[b]);
                                    int transferFund = Math.Min(deficitFund, availFund);
                                    int transferFood = Math.Min(deficitFood, availFood);
                                    if ((transferFund > 100 || transferFood > 100) && a.CallResource(b, transferFund, transferFood))
                                    {
                                        deficitFund -= transferFund;
                                        deficitFood -= transferFood;
                                        if (deficitFood <= 0 && deficitFund <= 0) break;
                                    }
                                }
                            }
                        }
                        if ((deficitFood > 0 || deficitFund > 0) && aTier <= 1)
                        {
                            // 活跃前线紧缺时，可从安全后方抽调高于 minFund/minFood 的富余钱粮应急，但保留后方基本运转粮草底线
                            foreach (var b in candidates)
                            {
                                if (b.Abandoned || b == a || !tier.ContainsKey(b)) continue;
                                if (tier[b] >= 2 && !IsHostileInView(b))
                                {
                                    int keepFood = Math.Max(minFood[b] * 2, b.IsBigRecruitmentHub ? 100000 : 15000);
                                    int availFund = b == PlanExpandArchitecture ? 0 : Math.Max(0, b.Fund - minFund[b] * 2);
                                    int availFood = Math.Max(0, b.Food - keepFood);
                                    int transferFund = Math.Min(deficitFund, availFund);
                                    int transferFood = Math.Min(deficitFood, availFood);
                                    if ((transferFund > 100 || transferFood > 100) && a.CallResource(b, transferFund, transferFood))
                                    {
                                        deficitFund -= transferFund;
                                        deficitFood -= transferFood;
                                        if (deficitFood <= 0 && deficitFund <= 0) break;
                                    }
                                }
                            }
                        }
                    }
                }
            }

            // ========== 阶段二：增兵集结（按优先级填满 goodTroop / goodPerson / goodFund / goodFood） ==========
            bool anyActiveFrontBelowMin = false;
            foreach (var x in destOrdered)
            {
                if (tier[x] <= 1 && EffectiveArmyScale(x) < minTroop[x])
                {
                    anyActiveFrontBelowMin = true;
                    break;
                }
            }

            foreach (var a in destOrdered)
            {
                int aTier = tier[a];

                // 1) 增兵集结：只向 Tier 0/1 活跃前线与 Tier 2 潜在前线输送；深后方 Tier 3 绝不抢兵
                if (aTier <= 2
                    && goodTroop[a] > 0
                    && EffectiveArmyScale(a) < goodTroop[a]
                    && military
                    && (a.SuspendTroopTransfer <= 0 || aTier == 0)
                    && (aTier <= 1 || !anyActiveFrontBelowMin))
                {
                    int deficit = goodTroop[a] - EffectiveArmyScale(a);
                    int totalSent = 0;
                    var candidates = GetSortedSrc(a);
                    bool urgentCall = aTier == 0;
                    bool aIsMajor = isMajorFront.GetValueOrDefault(a, false);
                    bool urgentFrontReinforce = aIsMajor
                        && EffectiveArmyScale(a) < Math.Max(35, (int)(a.ActiveMaxEnemyScale * theaterCfg.MajorFrontUrgentEnemyRatio));

                    if (aTier <= 1)
                    {
                        // 向活跃前线积极集结兵力：先抽深后方（留 0）和二线/长停战边界，再抽次要战区与其他前线的盈余
                        foreach (var b in candidates)
                        {
                            if (b.Abandoned || b == a || !tier.ContainsKey(b)) continue;
                            int bTier = tier[b];
                            if (bTier < 2) continue;

                            int keep = (bTier == 2 && b.FrontLine && !b.withoutTruceFrontline) ? minTroop[b] : 0;
                            if (b.ArmyScale <= keep) continue;

                            int send = a.CallMilitary(b, deficit, keep, urgentCall, urgentFrontReinforce);
                            if (send > 0)
                            {
                                totalSent += send;
                                deficit -= send;
                                if (deficit <= 0) break;
                            }
                        }

                        if (deficit > 0)
                        {
                            foreach (var b in candidates)
                            {
                                if (b.Abandoned || b == a || !tier.ContainsKey(b)) continue;
                                if (tier[b] != 1 || IsHostileInView(b) || b.RecentlyAttacked > 0) continue;

                                bool bIsSecondary = isSecondaryFront.GetValueOrDefault(b, false);
                                bool bIsMajor = isMajorFront.GetValueOrDefault(b, false);
                                if (!aIsMajor && aTier > 0 && bIsMajor) continue;

                                int keep = (aIsMajor && bIsSecondary && theaterCfg.AllowMajorFrontBorrowFromSecondary)
                                    ? minTroop[b]
                                    : goodTroop[b];
                                int minMargin = (aIsMajor && bIsSecondary && theaterCfg.AllowMajorFrontBorrowFromSecondary) ? 8 : 25;
                                if (b.ArmyScale <= keep + minMargin) continue;

                                int send = a.CallMilitary(b, deficit, keep, urgentCall, urgentFrontReinforce);
                                if (send > 0)
                                {
                                    totalSent += send;
                                    deficit -= send;
                                    if (deficit <= 0) break;
                                }
                            }
                        }
                    }
                    else
                    {
                        // 二线潜在前线只从深后方（Tier 3）前推预备队
                        foreach (var b in candidates)
                        {
                            if (b.Abandoned || b == a || !tier.ContainsKey(b)) continue;
                            if (tier[b] != 3 || b.ArmyScale <= 0) continue;

                            int send = a.CallMilitary(b, deficit, 0, false);
                            if (send > 0)
                            {
                                totalSent += send;
                                deficit -= send;
                                if (deficit <= 0) break;
                            }
                        }
                    }

                    if (totalSent == 0 && aTier > 0)
                    {
                        a.SuspendTroopTransfer = 5;
                    }
                }

                // 2) 充裕配人
                int aGoodEffective = EffectivePersonForRole(a);
                if (aGoodEffective < goodPerson[a] && person)
                {
                    int deficit = goodPerson[a] - aGoodEffective;
                    var candidates = GetSortedSrc(a);

                    foreach (var b in candidates)
                    {
                        if (b.Abandoned || b == a || !tier.ContainsKey(b)) continue;
                        if (aTier >= 2 && tier[b] <= 1) continue;
                        int bEffective = EffectivePersonForRole(b);
                        int bMovable = b.EffectiveMilitaryPersonCount;
                        if (bEffective > goodPerson[b] && bMovable > 0)
                        {
                            int send = Math.Min(deficit, Math.Min(bMovable, bEffective - goodPerson[b]));
                            send = a.CallPeople(b, send);
                            if (send > 0)
                            {
                                deficit -= send;
                                if (deficit <= 0) break;
                            }
                        }
                    }
                }

                // 3) 充裕钱粮调拨（含二级扩建资金定向汇聚）
                if ((a.Fund + a.FundInPack < goodFund[a] || a.Food + a.FoodInPack < goodFood[a]) && resource)
                {
                    bool isExpandTarget = a == PlanExpandArchitecture;
                    int targetFund = isExpandTarget ? goodFund[a] : goodFund[a] * 3 / 2;
                    int targetFood = goodFood[a] * 3 / 2;
                    int deficitFund = Math.Max(0, targetFund - a.Fund - a.FundInPack);
                    int deficitFood = Math.Max(0, targetFood - a.Food - a.FoodInPack);
                    deficitFood = Math.Max(0, Math.Min(deficitFood, (int)(a.FoodCeiling * 9L / 10L) - a.FoodInPack - a.Food));

                    if (deficitFund > 0 || deficitFood > 0)
                    {
                        var candidates = GetSortedSrc(a);

                        foreach (var b in candidates)
                        {
                            if (b.Abandoned || b == a || !tier.ContainsKey(b)) continue;
                            if (!b.withoutTruceFrontline && !IsHostileInView(b))
                            {
                                int availFund = b == PlanExpandArchitecture ? 0 : Math.Max(0, b.Fund - goodFund[b]);
                                int availFood = Math.Max(0, b.Food - goodFood[b]);
                                int transferFund = Math.Min(deficitFund, availFund);
                                int transferFood = Math.Min(deficitFood, availFood);
                                if ((transferFund > 200 || transferFood > 200) && a.CallResource(b, transferFund, transferFood))
                                {
                                    deficitFund -= transferFund;
                                    deficitFood -= transferFood;
                                    if (deficitFood <= 0 && deficitFund <= 0) break;
                                }
                            }
                        }
                        if ((deficitFood > 0 || deficitFund > 0) && (aTier <= 1 || isExpandTarget))
                        {
                            foreach (var b in candidates)
                            {
                                if (b.Abandoned || b == a || !tier.ContainsKey(b)) continue;
                                if (!IsHostileInView(b))
                                {
                                    int availFund = b == PlanExpandArchitecture ? 0 : Math.Max(0, b.Fund - goodFund[b]);
                                    int availFood = Math.Max(0, b.Food - goodFood[b]);
                                    int transferFund = Math.Min(deficitFund, availFund);
                                    int transferFood = Math.Min(deficitFood, availFood);
                                    if ((transferFund > 200 || transferFood > 200) && a.CallResource(b, transferFund, transferFood))
                                    {
                                        deficitFund -= transferFund;
                                        deficitFood -= transferFood;
                                        if (deficitFood <= 0 && deficitFund <= 0) break;
                                    }
                                }
                            }
                        }
                        if (isExpandTarget && deficitFund > 0 && a.CanExpandExceptFund())
                        {
                            // 目标城内政已达标只差扩建资金时，允许从安全后方保留 minFund 后定向补足余款
                            foreach (var b in candidates)
                            {
                                if (b.Abandoned || b == a || !tier.ContainsKey(b)) continue;
                                if (tier[b] >= 2 && !IsHostileInView(b))
                                {
                                    int keepFloor = b == Capital && b.ExpectedTributeExpense > 0
                                        ? Math.Max(goodFund[b], minFund[b] + b.ExpectedTributeExpense)
                                        : Math.Max(minFund[b], 3000);
                                    int availFund = Math.Max(0, b.Fund - keepFloor);
                                    int transferFund = Math.Min(deficitFund, availFund);
                                    if (transferFund > 500 && a.CallResource(b, transferFund, 0))
                                    {
                                        deficitFund -= transferFund;
                                        if (deficitFund <= 0) break;
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        public void AITransferPlanning(List<Architecture> architectures)
        {
            WithdrwalTransfer(architectures);
            AllocationTransfer(architectures, architectures, true, true, true);
            SwapCombatAndCivilOfficers(architectures);
            PersonRegroupTransfer(architectures);
            if (GameObject.GetChance(10))
            {
                FullTransfer(architectures, architectures, true, true, true);
            }
        }

        private void PlayerAITransfer()
        { 
            foreach (var section in Sections)
            {
                var detail = section.AIDetail;

                if (!detail.AutoRun) continue;

                section.AIIntraTransfer();

                if (detail.AllowFoodTransfer || detail.AllowFundTransfer || detail.AllowMilitaryTransfer)
                {
                    section.AIInterTransfer();
                }
            }
        }

        private void AITransfer()
        {
            if (Architectures.Count > 1)
            {
                AITransferPlanning(Architectures);
            }
        }

        private void AIArchitectures()
        {
            var architectures = StaticMethods.GetRandomList(Architectures);

            foreach (var architecture in architectures)
            {
                architecture.AI();
            }
        }

        private void AICapital()
        {
            if (this.ArchitectureCount <= 1 || this.Capital == null || !this.Capital.ChangeCapitalAvail())
            {
                return;
            }

            if (this.Capital.Endurance < 30 && this.Capital.RecentlyAttacked > 0)
            {
                if (this.Capital.HasHostileTroopsInView())
                {
                    float rationRate = 0f;
                    if (this.Capital.GetRelationUnderZeroTroopFightingForceInView(out rationRate) > (this.Capital.GetFriendlyTroopFightingForceInView() * 3))
                    {
                        Architecture architecture = this.SelectNewCapital();
                        if (architecture != null && !architecture.HasHostileTroopsInView() && architecture.RecentlyAttacked == 0)
                        {
                            this.RelocateCapital(architecture);
                        }
                    }
                }
                return;
            }

            // 异族势力、开局初期、皇帝所在都城或资金不足以留足储备时不主动和平迁都
            if (this.IsAlien
                || Session.Current.Scenario.DaySince < 360
                || this.Capital.huangdisuozai
                || this.Capital.Fund < this.Capital.ChangeCapitalCost + this.Capital.EnoughFund)
            {
                return;
            }

            Architecture peacefulTarget = this.SelectPeacefulNewCapital();
            if (peacefulTarget != null)
            {
                this.RelocateCapital(peacefulTarget);
            }
        }

        private void RelocateCapital(Architecture architecture)
        {
            this.Capital.DecreaseFund(this.Capital.ChangeCapitalCost);
            if (this.Capital.Fund > this.Capital.EnoughFund)
            {
                int surplusFund = this.Capital.Fund - this.Capital.EnoughFund;
                this.Capital.DecreaseFund(surplusFund);
                architecture.AddFundPack(surplusFund, (int)(Session.Current.Scenario.GetDistance(this.Capital.ArchitectureArea, architecture.ArchitectureArea) / 5.0), this.Capital.ID);
            }
            this.ChangeCapital(architecture);
        }

        private static bool IsCapitalSuitableKind(Architecture architecture)
        {
            if (architecture == null) return false;
            int kindId = architecture.KindId;
            // 排除关隘(2/5)、港口(3)、军营(4)、荒城(9)、关城(10)、异族据点(11)
            return kindId != 2 && kindId != 3 && kindId != 4 && kindId != 5 && kindId != 9 && kindId != 10 && kindId != 11;
        }

        private bool CanPeacefullyChangeCapital(Architecture candidate)
        {
            if (candidate == null || candidate == this.Capital || !IsCapitalSuitableKind(candidate))
            {
                return false;
            }

            // 候选城池必须安全、已驻防且稳定，避免迁往空城或战区
            if (candidate.HasHostileTroopsInView()
                || candidate.RecentlyAttacked > 0
                || candidate.CriticalHostile
                || candidate.PersonCount <= 0
                || candidate.Domination < 80
                || candidate.Endurance < candidate.EnduranceCeiling / 2)
            {
                return false;
            }

            // 不从非敌对前线主动迁往敌对前线
            if (candidate.HostileLine && !this.Capital.HostileLine)
            {
                return false;
            }

            // 背负外交定期贡赋时，避免迁往现款不足月贡的新都（防止旧都资金在途期间逢月初断贡）
            int tributeMonthly = this.Capital.ExpectedTributeExpense;
            if (tributeMonthly > 0 && candidate.Fund < tributeMonthly)
            {
                return false;
            }

            // 若当前已是都城级别(KindId == 1)，仅在迁往皇帝所在城池时和平迁都
            if (this.Capital.KindId == 1)
            {
                return candidate.huangdisuozai;
            }

            if (candidate.huangdisuozai)
            {
                return true;
            }

            // 升级迁往都城级别(KindId == 1)的大城
            if (candidate.KindId == 1)
            {
                return (candidate.Population >= this.Capital.Population || candidate.EnduranceCeiling > this.Capital.EnduranceCeiling)
                    && candidate.Endurance >= this.Capital.Endurance;
            }

            // 普通城池间和平迁都：目标必须是安全后方，且人口与城防显著优于当前都城
            return !candidate.HostileLine
                && candidate.Population >= this.Capital.Population * 2
                && candidate.Population >= this.Capital.Population + 100000
                && candidate.Endurance >= this.Capital.Endurance + 100
                && candidate.EnduranceCeiling >= this.Capital.EnduranceCeiling;
        }

        private Architecture SelectPeacefulNewCapital()
        {
            Architecture best = null;
            long bestScore = long.MinValue;

            foreach (var candidate in Architectures)
            {
                if (!this.CanPeacefullyChangeCapital(candidate))
                {
                    continue;
                }

                long score = EvaluateCapitalScore(candidate);
                if (best == null || score > bestScore)
                {
                    best = candidate;
                    bestScore = score;
                }
            }

            return best;
        }

        private static long EvaluateCapitalScore(Architecture architecture)
        {
            long score = architecture.Population;
            score += (long)architecture.Endurance * 200;
            score += (long)architecture.PersonCount * 5000;
            score += Math.Min(architecture.ArmyQuantity, 50000);

            if (architecture.huangdisuozai)
            {
                score += 1_000_000;
            }
            if (architecture.KindId == 1)
            {
                score += 300_000;
            }
            if (!IsCapitalSuitableKind(architecture))
            {
                score -= 5_000_000;
            }

            if (architecture.HasHostileTroopsInView() || architecture.RecentlyAttacked > 0)
            {
                score -= 2_000_000;
            }
            if (architecture.CriticalHostile)
            {
                score -= 500_000;
            }
            else if (architecture.HostileLine)
            {
                score -= 150_000;
            }
            else if (architecture.FrontLine)
            {
                score -= 50_000;
            }

            return score;
        }

        private void AICaptives()
        {
            this.AISelfReleaseCaptives();
            this.AIRedeemCaptives();
        }

        private void AILegions()
        {
            foreach (var legion in StaticMethods.GetRandomList(Legions))
            {
                legion.AI();
            }
        }

        private void AITrainChildren()
        {
            if (GameObject.Random(90 / Session.Current.Scenario.Parameters.DayInTurn) == 0)
            {
                foreach (Person p in GetChildrens())
                {
                    if (!p.Trainable) continue;

                    // 子女登场后跟随父亲，父亲还在世且不在本势力时，培育方针不归本势力决定
                    if (p.Father != null && p.Father.Alive && p.Father.BelongedFactionWithPrincess != this) continue;

                    if (Session.Current.Scenario.IsPlayer(this) && (p.Father == Leader || p.Mother == Leader)) continue;

                    if (p.Age >= 5 && p.Age < 8)
                    {
                        Dictionary<TrainPolicy, float> candidates = new Dictionary<TrainPolicy, float>();
                        foreach (var tp in Session.Current.Scenario.GameCommonData.AllTrainPolicies.Values)
                        {
                            float c = (p.CommandPotential - p.Command) * tp.Command / tp.WeightSum + 1;
                            float s = (p.StrengthPotential - p.Strength) * tp.Strength / tp.WeightSum + 1;
                            float i = (p.IntelligencePotential - p.Intelligence) * tp.Intelligence / tp.WeightSum + 1;
                            float o = (p.PoliticsPotential - p.Politics) * tp.Politics / tp.WeightSum + 1;
                            float g = (p.GlamourPotential - p.Glamour) * tp.Glamour / tp.WeightSum + 1;
                            candidates.Add(tp, c + s + i + o + g);
                        }
                        p.TrainPolicy = candidates.Aggregate((x, y) => x.Value > y.Value ? x : y).Key;
                    }
                    else if (p.Age >= 8) 
                    {
                        float unfinishedSkillFactor;
                        int unlearnedSkillCount = 0;
                        int learnedSkillCount = 0;

                        foreach (var j in p.Father.Skills.Values)
                        {
                            learnedSkillCount += j.Merit;
                            if (!p.HasSkill(j.ID))
                            {
                                unlearnedSkillCount += j.Merit;
                            }
                        }
                        foreach (var j in p.Mother.Skills.Values)
                        {
                            learnedSkillCount += j.Merit;
                            if (!p.HasSkill(j.ID))
                            {
                                unlearnedSkillCount += j.Merit;
                            }
                        }
                        
                        int total = learnedSkillCount + unlearnedSkillCount;
                        if (total > 0)
                        {
                            unfinishedSkillFactor = ((float)unlearnedSkillCount / total);
                        }
                        else
                        {
                            unfinishedSkillFactor = 0;
                        }

                        float unfinishedStuntFactor;
                        int unlearnedStuntCount = 0;
                        int learnedStuntCount = 0;

                        foreach (var j in p.Father.Stunts.Values)
                        {
                            learnedStuntCount++;
                            if (!p.HasStunt(j.ID))
                            {
                                unlearnedStuntCount++;
                            }
                        }

                        foreach (var j in p.Mother.Stunts.Values)
                        {
                            learnedStuntCount++;
                            if (!p.HasStunt(j.ID))
                            {
                                unlearnedStuntCount++;
                            }
                        }
                        
                        total = learnedStuntCount + unlearnedStuntCount;
                        if (total > 0)
                        {
                            unfinishedStuntFactor = ((float)unlearnedStuntCount / total);
                        }
                        else
                        {
                            unfinishedStuntFactor = 0;
                        }

                        float unfinishedTitleFactor;
                        int unlearnedTitleLevels = 0;
                        int learnedTitleLevels = 0;
                        foreach (var tk in Session.Current.Scenario.GameCommonData.AllTitleKinds.Values)
                        {
                            if (!tk.RandomTeachable) continue;

                            var kindId = tk.ID;
                            Title fatherTitle = p.Father.GetTitleOfKind(kindId);
                            Title motherTitle = p.Mother.GetTitleOfKind(kindId);
                            Title pTitle = p.GetTitleOfKind(kindId);

                            int fm = 0;
                            int mm = 0;
                            if (fatherTitle != null && fatherTitle.CanBeBorn(p))
                            {
                                fm = fatherTitle.Merit;
                            }
                            if (motherTitle != null && motherTitle.CanBeBorn(p))
                            {
                                mm = motherTitle.Merit;
                            }

                            unlearnedTitleLevels += Math.Max(fm, mm);

                            if (pTitle != null)
                            {
                                learnedTitleLevels += pTitle.Merit;
                            }
                        }
                        if (unlearnedTitleLevels > 0)
                        {
                            unfinishedTitleFactor = (float)unlearnedTitleLevels / (unlearnedTitleLevels + learnedTitleLevels);
                        }
                        else
                        {
                            unfinishedTitleFactor = 0;
                        }

                        Dictionary<TrainPolicy, float> candidates = new Dictionary<TrainPolicy, float>();
                        foreach (var tp in Session.Current.Scenario.GameCommonData.AllTrainPolicies.Values)
                        {
                            float c = (p.CommandPotential - p.Command) * tp.Command / tp.WeightSum + 1;
                            float s = (p.StrengthPotential - p.Strength) * tp.Strength / tp.WeightSum + 1;
                            float i = (p.IntelligencePotential - p.Intelligence) * tp.Intelligence / tp.WeightSum + 1;
                            float o = (p.PoliticsPotential - p.Politics) * tp.Politics / tp.WeightSum + 1;
                            float g = (p.GlamourPotential - p.Glamour) * tp.Glamour / tp.WeightSum + 1;

                            float skill = 0;
                            float stunt = 0;
                            float title = 0;
                            int abyMax = Math.Max(Math.Max(Math.Max(Math.Max(p.Strength, p.Command), p.Intelligence), p.Politics), p.Glamour);
                            int csiMax = Math.Max(Math.Max(p.Command, p.Strength), p.Intelligence);
                            if (abyMax > 50)
                            {
                                skill = (abyMax - 50) * (100 / 50.0f) * tp.Skill / tp.WeightSum + 1;
                                skill *= unfinishedSkillFactor;
                            }
                            if (csiMax > 60)
                            {
                                stunt = (csiMax - 60) * (100 / 40.0f) * tp.Stunt / tp.WeightSum + 1;
                                stunt *= unfinishedStuntFactor;
                            }
                            if (abyMax > 70 && p.Age >= 8)
                            {
                                title = (abyMax - 70) * (100 / 30.0f) * tp.Title / tp.WeightSum + 1;
                                title *= unfinishedTitleFactor;
                            }

                            candidates.Add(tp, c + s + i + o + g + skill + stunt + title);
                        }
                        p.TrainPolicy = candidates.Aggregate((x, y) => x.Value > y.Value ? x : y).Key;
                    }
                }
            }
        }

        private void AIPrepare()
        {
            foreach (var architecture in Architectures)
            {
                architecture.CheckIsFrontLine();
            }
            foreach (var architecture in Architectures)
            {
                architecture.CheckIsPotentialFrontLine();
            }
            this.RefreshMainEnemyFaction();
        }

        private void AIRedeemCaptives()
        {
            if (this.HasSelfCaptive())
            {
                var randomCaptives = StaticMethods.GetRandomList(SelfCaptives);
                foreach (var captive in randomCaptives)
                {
                    if (captive.BelongedFaction == null)
                    {
                        captive.CaptivePerson.SetBelongedCaptive(null, PersonStatus.Normal);
                        if ((captive.CaptivePerson != null) && (captive.CaptiveFaction != null))
                        {
                            captive.CaptivePerson.MoveToArchitecture(captive.CaptiveFaction.Capital);
                        }
                        
                        continue;
                    }
                    if ((captive.BelongedFaction.Capital != null) && (captive.RansomArriveDays <= 0))
                    {
                        if (captive.CaptivePerson == this.Leader && this.Capital.Fund >= captive.Ransom)
                        {
                            captive.SendRansom(captive.BelongedFaction.Capital, this.Capital);
                            continue;
                        }
                        int diplomaticRelation = Session.Current.Scenario.GetDiplomaticRelation(captive.BelongedFaction.ID, base.ID);
                        if ((diplomaticRelation >= 0) || (GameObject.Random(Math.Abs(diplomaticRelation) + 50) < 50))
                        {
                            var econCfg = FactionScaleHelper.EconomyAI;
                            int ransom = captive.Ransom;

                            // 势力并不富裕时，不为低属性普通武将支付高额赎金，避免单月耗光数万财政
                            var cp = captive.CaptivePerson;
                            bool isImportantOfficer = cp != null
                                && (cp.IsCloseTo(this.Leader)
                                    || Math.Max(cp.Command, Math.Max(cp.Strength, Math.Max(cp.Intelligence, Math.Max(cp.Politics, cp.Glamour)))) >= econCfg.RansomMinOfficerAbility);
                            if (!isImportantOfficer && ransom > 3000)
                            {
                                long factionFund = 0;
                                foreach (var arch in Architectures)
                                {
                                    if (arch != null && !arch.Abandoned) factionFund += arch.Fund;
                                }
                                if (factionFund < econCfg.RansomRichFactionFund)
                                {
                                    continue;
                                }
                            }

                            if (GameObject.Random(ransom) > GameObject.Random(0x7d0))
                            {
                                foreach (Architecture architecture in captive.BelongedFaction.Capital.GetClosestArchitectures(Session.Current.Scenario.Architectures.Count - 1).ToList())
                                {
                                    if ((architecture.BelongedFaction != this) || (architecture.PlanArchitecture != null) || !architecture.IsFundEnough || architecture.HasHostileTroopsInView())
                                    {
                                        continue;
                                    }
                                    // 保护城池安全运转底线与正在攒钱升级的设施规划，禁止为赎俘抽干城池现金
                                    int floor = econCfg.RansomKeepEnoughFund ? architecture.EnoughFund : 0;
                                    if (architecture.PlanFacilityKind != null && !architecture.PlanFacilityKind.IsMajorFacility)
                                    {
                                        floor = Math.Max(floor, architecture.AbundantFund);
                                    }
                                    int surplus = architecture.Fund - floor;
                                    int maxRansomAllowed = architecture.IsFundAbundant
                                        ? surplus
                                        : (int)(surplus * Math.Clamp(econCfg.RansomMaxShareOfSurplus, 0.1f, 1.0f));
                                    if (surplus >= ransom && maxRansomAllowed >= ransom)
                                    {
                                        if (GameObject.Random(Math.Max(1, surplus)) >= (ransom - 1))
                                        {
                                            captive.SendRansom(captive.BelongedFaction.Capital, architecture);
                                            break;
                                        }
                                        if (GameObject.GetChance(10))
                                        {
                                            break;
                                        }
                                    }
                                    else if (GameObject.GetChance(1))
                                    {
                                        break;
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        private void AISections()
        {
            if (ArchitectureCount != 0 && Session.Current.Scenario.GameCommonData.AllSectionAIDetails.Count > 0)
            {
                RebuildSections();
                foreach (var section in Sections)
                {
                    section.AI();
                }
            }
        }

        private void AISelfReleaseCaptives()
        {
            return;
            /*if (this.HasCaptive())
            {
                foreach (Captive captive in this.Captives.GetList())
                {
                    if (((captive.CaptiveFaction == null) || (captive.BelongedFaction == null)) || ((captive.BelongedFaction.Capital == null) || ((captive.LocationTroop != null) && (captive.LocationTroop.RecentlyFighting > 0))))
                    {
                        continue;
                    }
                    int diplomaticRelation = Session.Current.Scenario.GetDiplomaticRelation(captive.CaptiveFaction.ID, base.ID);
                    if ((diplomaticRelation >= 0) && (GameObject.Random(diplomaticRelation + 50) >= GameObject.Random(50)))
                    {
                        captive.SelfReleaseCaptive();
                        continue;
                    }
                    if (diplomaticRelation < 0)
                    {
                        int chance = Math.Abs((int) (diplomaticRelation / 5));
                        if (chance >= 100)
                        {
                            chance = 0x63;
                        }
                        if (!(GameObject.GetChance(chance) || (GameObject.Random(Math.Abs(diplomaticRelation) + 50) >= GameObject.Random(50))))
                        {
                            captive.SelfReleaseCaptive();
                            continue;
                        }
                    }
                }
            }*/
        }

        private void AITechniques()
        {
            if ((this.ArchitectureCount != 0) && (this.UpgradingTechnique < 0))
            {
                if (this.PlanTechnique == null)
                {
                    if (this.PreferredTechniqueKinds.Count > 0)
                    {
                        Dictionary<Technique, float> list = new Dictionary<Technique, float>();
                        float preferredTechniqueComplition = this.GetPreferredTechniqueComplition();
                        foreach (var technique in Session.Current.Scenario.GameCommonData.AllTechniques.Values)
                        {
                            if (!this.IsTechniqueUpgradable(technique))
                            {
                                continue;
                            }
                            if (this.GetTechniqueUsefulness(technique) <= 0) continue;

                            float weight = 1;
                            foreach (KeyValuePair<Condition, float> c in technique.AIConditionWeight)
                            {
                                if (c.Key.CheckCondition(this))
                                {
                                    weight *= c.Value;  
                                }
                            }

                            if (preferredTechniqueComplition < 0.5f)
                            {
                                if (this.PreferredTechniqueKinds.IndexOf(technique.Kind) >= 0)
                                {
                                    list.Add(technique, weight);
                                }
                            }
                            else if (preferredTechniqueComplition < 0.75f)
                            {
                                if ((this.PreferredTechniqueKinds.IndexOf(technique.Kind) >= 0) || GameObject.GetChance(0x19))
                                {
                                    list.Add(technique, weight);
                                }
                            }
                            else if (preferredTechniqueComplition < 1f)
                            {
                                if ((this.PreferredTechniqueKinds.IndexOf(technique.Kind) >= 0) || GameObject.GetChance(50))
                                {
                                    list.Add(technique, weight);
                                }
                            }
                            else if ((this.PreferredTechniqueKinds.IndexOf(technique.Kind) >= 0) || GameObject.GetChance(0x4b))
                            {
                                list.Add(technique, weight);
                            }
                        }
                        if (list.Count > 0)
                        {
                            this.PlanTechnique = GameObject.WeightedRandom(list);
                        }
                        else
                        {
                            this.PlanTechnique = this.GetRandomTechnique();
                        }
                    }
                    else
                    {
                        this.PlanTechnique = this.GetRandomTechnique();
                    }
                }
                if (this.PlanTechnique != null)
                {
                    if (((this.TechniquePoint + this.TechniquePointForTechnique) >= this.getTechniqueActualPointCost(this.PlanTechnique)) && (this.Reputation >= this.getTechniqueActualReputation(this.PlanTechnique)))
                    {
                        int techFundCost = this.getTechniqueActualFundCost(this.PlanTechnique);
                        var a = Architectures
                            .Where(x => (x != PlanExpandArchitecture || !x.CanExpandExceptFund() || x.Fund - techFundCost >= x.ExpandFund())
                                && (x.ExpectedTributeExpense <= 0 || x.Fund - techFundCost >= x.ExpectedTributeExpense))
                            .OrderByDescending(x => x.Fund)
                            .FirstOrDefault();
                        if (a != null && a.IsFundEnough)
                        {
                            this.PlanTechniqueArchitecture = a;
                            if (this.PlanTechniqueArchitecture.Fund >= techFundCost)
                            {
                                this.DepositTechniquePointForTechnique(this.TechniquePointForTechnique);
                                this.UpgradeTechnique(this.PlanTechnique, this.PlanTechniqueArchitecture);
                                this.PlanTechniqueArchitecture = null;
                                this.PlanTechnique = null;
                            }
                        }
                        else
                        {
                            this.PlanTechniqueArchitecture = null;
                            this.PlanTechnique = null;
                        }
                    }
                    else if ((this.Reputation >= this.getTechniqueActualReputation(this.PlanTechnique)) && GameObject.GetChance(0x21))
                    {
                        this.PlanTechniqueArchitecture = null;
                        int wantSave = this.getTechniqueActualPointCost(this.PlanTechnique) / Math.Max(1, this.PlanTechnique.Days);
                        bool hasUnfullTpMilitary = this.Militaries.Any(m => m?.Kind != null && m.Kind.PointsPerSoldier > 0 && m.Quantity < m.Kind.MaxScale);
                        int reserveTp = hasUnfullTpMilitary ? 2000 : 0;
                        int maxSave = Math.Max(0, this.TechniquePoint - reserveTp);
                        if (maxSave > 0)
                        {
                            this.SaveTechniquePointForTechnique(Math.Min(wantSave, maxSave));
                        }
                    }
                    else if (GameObject.GetChance(10))
                    {
                        this.PlanTechniqueArchitecture = null;
                        this.PlanTechnique = null;
                    }
                }
            }
        }

        public void ApplyTechniques()
        {
            foreach (var technique in AvailableTechniques.Values)
            {
                Influence.ApplyInfluenceList(technique.Influences, this, Applier.Technique, technique.ID);
            }
        }

        private void SetSectionAIDetailPinAtPlayer()
        {
            if (!Session.GlobalVariables.PinPointAtPlayer) return;
            foreach (var section in Sections)
            {
                //if ((((this.FirstSection.ArchitectureScale / 2) - (this.FirstSection.ArchitectureCount / 2)) + 1) * 20 <= this.ArmyScale)
                //{
                //FactionList playerFactions = Session.Current.Scenario.PlayerFactions.GetRandomList() as FactionList;
                var playerFactions = Session.Current.Scenario.PlayerFactions;
                bool assigned = false;
                foreach (var architecture in section.Architectures)
                {
                    foreach (var faction in playerFactions)
                    {
                        if (architecture.HasFactionInClose(faction, 1))
                        {
                            var sectionAIDetails = CommonData.GetSectionAIDetailsByConditions(
                                SectionOrientationKind.Faction,
                                autoRun: true,
                                valueOffensiveCampaign: true,
                                allowOffensiveCampaign: true,
                                allowMilitaryTransfer: false,
                                valueRecruitment: true);

                            if (sectionAIDetails.Count > 0)
                            {
                                FirstSection.AIDetail = StaticMethods.GetRandomItem(sectionAIDetails);
                                FirstSection.OrientationFaction = faction;
                                assigned = true;
                            }
                            break;
                        }
                    }
                    if (assigned) break;
                }
                //}
            }
        }

        private void BuildSectionByArchitectureList(List<Architecture> architectures)
        {
            var architectureCount = architectures.Count;

            if (architectureCount == 0) return;

            var section = new Section { ID = Session.Current.Scenario.Sections.GetNewId() };

            AddSection(section);
            Session.Current.Scenario.Sections.Add(section.ID, section);

            var sectionAIDetails = CommonData.GetSectionAIDetailsByConditions(
                    SectionOrientationKind.None,
                    autoRun: true, 
                    valueOffensiveCampaign: false, 
                    allowOffensiveCampaign: true, 
                    allowMilitaryTransfer: true, 
                    valueRecruitment: false);

            section.AIDetail = sectionAIDetails.Count > 0 
                ? StaticMethods.GetRandomItem(sectionAIDetails) 
                : Session.Current.Scenario.GameCommonData.AllSectionAIDetails.Values.First();

            if (architectureCount == 1)
            {
                section.AddArchitecture(architectures[0]);
            }
            else
            {
                var num2 = 2 + ArchitectureCount / 8;
                var count = architectureCount < (num2 * 3 / 2) ? architectureCount : num2;
                
                var architecture = architectures.OrderByDescending(x => x.Population).FirstOrDefault();
                section.AddArchitecture(architecture);
                if (architecture.ClosestArchitectures == null)
                {
                    architecture.GetClosestArchitectures();
                }
                if (architecture.AIAllLinkNodes.Count == 0)
                {
                    architecture.GenerateAllAILinkNodes(2);
                }
                foreach (LinkNode node in architecture.AIAllLinkNodes.Values)
                {
                    if (node.Level > 2)
                    {
                        break;
                    }
                    if (node.A.BelongedFaction == this && architectures.Contains(node.A))
                    {
                        section.AddArchitecture(node.A);
                    }
                    if (section.ArchitectureCount >= count)
                    {
                        break;
                    }
                }

                if (count == architectureCount)
                {
                    if (section.ArchitectureCount < count)
                    {
                        foreach (var architecture2 in section.Architectures)
                        {
                            architectures.Remove(architecture2);
                        }

                        if (this.SectionCount == 1)
                        {
                            foreach (var architecture2 in architectures)
                            {
                                this.FirstSection.AddArchitecture(architecture2);
                            }
                        }
                        else
                        {
                            foreach (var architecture2 in architectures)
                            {
                                int num3 = int.MaxValue;
                                Section section2 = null;
                                foreach (var section3 in Sections)
                                {
                                    int distanceFromSection = architecture2.GetDistanceFromSection(section3);
                                    if (distanceFromSection < num3)
                                    {
                                        num3 = distanceFromSection;
                                        section2 = section3;
                                    }
                                }
                                section2.AddArchitecture(architecture2);
                            }
                        }
                    }
                }
                else
                {
                    foreach (var architecture2 in section.Architectures)
                    {
                        architectures.Remove(architecture2);
                    }
                    BuildSectionByArchitectureList(architectures);
                }
            }
        }

        public void ChangeCapital(Architecture newCapital)
        {
            if (newCapital == null || newCapital.BelongedFaction != this)
            {
                return;
            }
            if (this.Capital != newCapital)
            {
                Architecture capital = this.Capital;
                this.Capital = newCapital;
                Session.Current.Scenario.YearTable.addChangeCapitalEntry(Session.Current.Scenario.Date, this, newCapital);

                eventManager.Publish(new InitiativeChangeCapitalEvent(this, capital, Capital));
                ExtensionInterface.call("ChangeCapital", new Object[] { Session.Current.Scenario, this });
            }
        }

        public void ChangeFaction(Faction faction)
        {
            var architectures = Architectures.ToList();
            // 若原势力拥立天子，优先移交天子所在城池，使后续爵位门槛校验立即生效
            architectures.Sort((a, b) => b.huangdisuozai.CompareTo(a.huangdisuozai));
            foreach (var architecture in architectures)
            {
                architecture.ChangeFaction(faction);
            }
            foreach (var architecture in architectures)
            {
                architecture.CheckIsFrontLine();
            }
            foreach (var architecture in architectures)
            {
                architecture.CheckIsPotentialFrontLine();
            }
            foreach (var troop in Troops.ToList())
            {
                troop.ChangeFaction(faction);
            }
            foreach (var section in Sections.ToList())
            {
                RemoveSection(section);
            }
            
            this.Destroy();
            foreach (var architecture in Session.Current.Scenario.Architectures.Values)
            {
                architecture.RefreshViewArea();
            }
            
            foreach (var troop in Session.Current.Scenario.Troops.Values)
            {
                troop.RefreshViewArchitectureRelatedArea();
            }
            ExtensionInterface.call("ChangeFaction", new Object[] { Session.Current.Scenario, this });
        }

        public void AfterChangeLeader(Faction newFaction, List<Person> candidates, Person oldLeader, Person newLeader, bool isFactionMerge = false)
        {
            foreach (var architecture in Architectures)
            {
                foreach (var person in architecture.GetConcubines())
                {
                    architecture.PrincessChangeLeader(false, architecture.BelongedFaction, person);
                }
            }

            if (newFaction == null || newLeader == null || candidates == null) return;

            bool nonInherited = oldLeader != null && oldLeader.Strain != newLeader.Strain && !newLeader.IsVeryCloseTo(oldLeader);

            if (isFactionMerge)
            {
                // 外交劝降 / 无嗣并入盟友 / 联合抗玩家合并：
                // 刚归附就同帧举城反叛不合理；改为仅让极端厌恶/志向迥异的不服旧部挂印辞官下野，
                // 其余留下但心怀异志且握有实权者交由 FactionRebellionHelper 随月度机制发酵预警。
                HandlePostMergeResignations(newFaction, candidates, oldLeader, newLeader, nonInherited);
                return;
            }

            var scenario = Session.Current?.Scenario;
            if (scenario == null) return;

            // 势力内部君主病逝/战死继位：
            // 玩家势力在启用新反叛引擎时不于继位同帧无预警炸城，交由月度预警引擎演进；
            // AI 势力仍允许满足实权与野心门槛的旧将趁机分裂，但排除新旧君主。
            if (scenario.IsPlayer(newFaction) && FactionScaleHelper.Rebellion.Enabled)
            {
                return;
            }

            var filteredCandidates = candidates
                .Where(p => p != null && p != oldLeader && p != newLeader && p.BelongedFaction == newFaction)
                .ToList();
            if (filteredCandidates.Count > 0)
            {
                scenario.NewFaction(filteredCandidates, leaderChange: true, nonInherited: nonInherited);
            }
        }

        /// <summary>
        /// 处理外交合并/劝降/并入盟友后的旧部不服反应：
        /// 极端仇恨新君或高义理道不同者挂印辞官下野，而非合并当帧立刻夺城反叛。
        /// </summary>
        private void HandlePostMergeResignations(Faction newFaction, List<Person> candidates, Person oldLeader, Person newLeader, bool nonInherited)
        {
            var scenario = Session.Current?.Scenario;
            if (scenario == null) return;

            var allArchitectures = scenario.Architectures.Values.ToList();
            var resignedNames = new List<string>();

            foreach (var p in candidates.ToList())
            {
                if (p == null || !p.Alive || p == oldLeader || p == newLeader) continue;
                if (p.BelongedFaction != newFaction) continue;
                if (p.Status != PersonStatus.Normal || p.IsCaptive || p.NvGuan || p.IsDiplomaticHostage) continue;
                if (p.LocationArchitecture == null || p.LocationTroop != null) continue;
                if (p.IsCloseTo(newLeader) || p.IsVeryCloseTo(newLeader) || p.HasStrainTo(newLeader)) continue;

                bool hatesNewLeader = p.Hates(newLeader) || newLeader.Hates(p);
                int idealOff = Person.GetIdealOffset(p, newLeader);

                bool shouldResign = false;
                if (hatesNewLeader)
                {
                    shouldResign = GameObject.GetChance(80);
                }
                else if (nonInherited && idealOff >= 45)
                {
                    if (p.PersonalLoyalty >= 3)
                    {
                        shouldResign = GameObject.GetChance(35);
                    }
                    else if (p.Ambition >= 4 && p.Loyalty < 80)
                    {
                        shouldResign = GameObject.GetChance(30);
                    }
                }

                if (!shouldResign) continue;

                var locArch = p.LocationArchitecture;
                if (locArch != null)
                {
                    if (locArch.MayorID == p.ID) locArch.Mayor = null;
                    locArch.ClearOfficerFromDeputies(p);
                }

                p.LeaveToNoFaction();

                if (allArchitectures.Count > 0)
                {
                    Architecture dest;
                    int tries = 0;
                    do
                    {
                        dest = StaticMethods.GetRandomItem(allArchitectures);
                        tries++;
                    } while (dest.BelongedFaction == newFaction && tries <= 10);
                    p.MoveToArchitecture(dest, null, false, false, newFaction);
                }

                ExtensionInterface.call("LeaveFaction", new Object[] { scenario, p });
                resignedNames.Add(p.Name);
            }

            if (resignedNames.Count > 0)
            {
                string nameSummary = resignedNames.Count <= 3
                    ? string.Join("、", resignedNames)
                    : $"{string.Join("、", resignedNames.Take(3))}等{resignedNames.Count}人";
                string msg = $"【旧部辞官】[{newFaction.Name}]兼并[{this.Name}]后，旧部{nameSummary}不愿屈从，挂印辞官而去。";
                scenario.YearTable.addTableEntry(scenario.Date, new List<Faction> { newFaction }, msg, global: false);
            }
        }

        private bool CanInheritLeadership(Person person)
        {
            if (person == null || person == Leader || !person.Alive || person.YearBorn > Session.Current.Scenario.Date.Year)
                return false;
            if (person.Status == PersonStatus.Princess || person.IsFactionLeader)
                return false;
            return person.Available ? person.BelongedFaction == this : person.BelongedFaction == null || person.BelongedFaction == this;
        }

        public Faction ChangeLeaderAfterLeaderDeath()
        {
            var leader = Leader;
            var locationArchitecture = Leader.LocationArchitecture;

            Leader.Status = PersonStatus.None;
            // this.Leader.Available = false;
            // Session.Current.Scenario.Persons.Remove(this.Leader);
            Session.Current.Scenario.AvailablePersons.Remove(leader.ID);

            var year = Session.Current.Scenario.Date.Year;
            var persons = Session.Current.Scenario.AllPersons.Values.Where(CanInheritLeadership).ToList();
            var factionPersons = Persons.Where(CanInheritLeadership).ToList();

            Person person2 = null;
            var list = new List<Person>();
            if (person2 == null)
            {
                if (CanInheritLeadership(Prince) && Prince.BelongedFaction == this)
                {
                    person2 = this.Prince;
                }
            }

            if (person2 == null)
            {
                foreach (var person3 in persons)
                {
                    if (person3.Father != null 
                        && person3.Sex == Leader.Sex 
                        && Leader == person3.Father 
                        && person3 != Leader
                        && (person3.BelongedFaction == this || !person3.Available) 
                        && person3.Alive 
                        && person3.YearBorn <= year
                        && (person3.ID < 7000 || person3.ID >= 8000))
                    {
                        list.Add(person3);
                    }
                }

                if (list.Count > 0)
                {
                    list.Sort((a, b) => a.YearBorn.CompareTo(b.YearBorn));
                    person2 = list[0];
                }
            }

            if (person2 == null)
            {
                list.Clear();
                foreach (var person3 in persons)
                {
                    if (person3.Father != null 
                        && person3.Sex == Leader.Sex 
                        && Leader.Father == person3.Father
                        && person3 != Leader 
                        && (person3.BelongedFaction == this || !person3.Available) 
                        && person3.Alive 
                        && person3.YearBorn <= year 
                        && (person3.ID < 7000 || person3.ID >= 8000))
                    {
                        list.Add(person3);
                    }
                }
                if (list.Count > 0)
                {
                    list.Sort((a, b) => a.YearBorn.CompareTo(b.YearBorn));
                    person2 = list[0];
                }
            }
            if (person2 == null)
            {
                list.Clear();
                foreach (var person3 in persons)
                {
                    if (person3.Strain >= 0 
                        && person3.Sex == Leader.Sex 
                        && Leader.Strain == person3.Strain 
                        && person3 != Leader
                        && (person3.BelongedFaction == this || !person3.Available) 
                        && person3.Alive 
                        && person3.YearBorn <= year 
                        && (person3.ID < 7000 || person3.ID >= 8000))
                    {
                        list.Add(person3);
                    }
                }
                if (list.Count > 0)
                {
                    list.Sort((a, b) => a.YearBorn.CompareTo(b.YearBorn));
                    person2 = list[0];
                }
            }

            if (person2 == null)
            {
                list.Clear();
                foreach (Person person3 in Leader.Brothers)
                {
                    if (CanInheritLeadership(person3) && person3.BelongedFaction == this)
                    {
                        list.Add(person3);
                    }
                }
                if (list.Count > 0)
                {
                    list.Sort((a, b) => b.Glamour.CompareTo(a.Glamour));
                    person2 = list[0];
                }
            }
            if (person2 == null)
            {
                foreach (var person3 in persons)
                {
                    if (person3.Mother != null 
                        && person3.Sex == Leader.Sex 
                        && (Leader.Mother == person3.Mother || person3.Mother == Leader)
                        && person3 != Leader 
                        && person3.BelongedFaction == this 
                        && person3.Alive 
                        && person3.YearBorn <= year 
                        && (person3.ID < 7000 || person3.ID >= 8000))
                    {
                        list.Add(person3);
                    }
                }
                if (list.Count > 0)
                {
                    list.Sort((a, b) => a.YearBorn.CompareTo(b.YearBorn));
                    person2 = list[0];
                }
            }
            if (person2 == null)
            {
                foreach (var person3 in persons)
                {
                    if (person3.Father != null 
                        && person3.Sex == Leader.Sex 
                        && ((person3.Father.Father != null && person3.Father.Father == Leader) || (person3.Father.Mother != null && person3.Father.Mother == Leader))
                        && person3 != Leader 
                        && person3.BelongedFaction == this 
                        && person3.Alive 
                        && person3.YearBorn <= year 
                        && (person3.ID < 7000 || person3.ID >= 8000))
                    {
                        list.Add(person3);
                    }
                }
                if (list.Count > 0)
                {
                    list.Sort((a, b) => a.YearBorn.CompareTo(b.YearBorn));
                    person2 = list[0];
                }
            }
            if (person2 == null)
            {
                foreach (var person3 in persons)
                {
                    if (person3.Mother != null 
                        && person3.Sex == Leader.Sex 
                        && ((person3.Mother.Father != null && person3.Mother.Father == Leader) || (person3.Mother.Mother != null && person3.Mother.Mother == Leader))
                        && person3 != Leader 
                        && person3.BelongedFaction == this 
                        && person3.Alive && person3.YearBorn <= year 
                        && (person3.ID < 7000 || person3.ID >= 8000))
                    {
                        list.Add(person3);
                    }
                }
                if (list.Count > 0)
                {
                    list.Sort((a, b) => a.YearBorn.CompareTo(b.YearBorn));
                    person2 = list[0];
                }
            }
            if (person2 == null && Session.GlobalVariables.PermitFactionMerge && !IsAlien)
            {
                float num = -75;
                Faction diplomaticFaction = null;

                foreach (var relation in GetDiplomaticRelations())
                {
                    if (relation.RelationFaction1 == null || relation.RelationFaction2 == null) continue;
                    float attr = Person.GetIdealAttraction(relation.RelationFaction1.Leader, relation.RelationFaction2.Leader);
                    if (relation.IsAlliance &&
                        (num < attr) &&
                        !relation.RelationFaction1.IsAlien && !relation.RelationFaction2.IsAlien)
                    {
                        num = attr;
                        diplomaticFaction = relation.GetDiplomaticFaction(base.ID);
                    }
                }

                if (diplomaticFaction != null)
                {
                    Session.Current.Scenario.YearTable.addChangeFactionEntry(Session.Current.Scenario.Date, this, diplomaticFaction);
                    var rebelCandidates = Persons.ToList();

                    ChangeFaction(diplomaticFaction);
                    foreach (var treasure in leader.Treasures.ToList())
                    {
                        treasure.HidePlace = locationArchitecture;
                        leader.LoseTreasure(treasure);
                        treasure.Available = false;
                    }
                    AfterChangeLeader(diplomaticFaction, rebelCandidates, leader, diplomaticFaction.Leader, isFactionMerge: true);
                    return diplomaticFaction;
                }
            }
            if (person2 == null)
            {
                list.Clear();
                foreach (Person person3 in factionPersons)
                {
                    if (Leader.Ideal == person3.Ideal && person3.Sex == Leader.Sex && person3 != Leader)
                    {
                        list.Add(person3);
                    }
                }
                if (list.Count > 0)
                {
                    list.Sort((a, b) => b.Merit.CompareTo(a.Merit));
                    person2 = list[0];
                }
            }
            if (person2 == null)
            {
                list.Clear();
                foreach (Person person3 in factionPersons)
                {
                    if (person3.Sex == Leader.Sex && person3 != Leader)
                    {
                        list.Add(person3);
                    }
                }
                if (list.Count > 0)
                {
                    list.Sort((a, b) => b.Merit.CompareTo(a.Merit));
                    person2 = list[0];
                }
            }
            if (person2 == null)
            {
                list.Clear();
                foreach (Person person3 in factionPersons)
                {
                    if (person3 != Leader)
                    {
                        list.Add(person3);
                    }
                }
                if (list.Count > 0)
                {
                    list.Sort((a, b) => b.Merit.CompareTo(a.Merit));
                    person2 = list[0];
                }
            }
            if (person2 != null)
            {
                if (!person2.Available)
                {
                    person2.Available = true;
                    Session.Current.Scenario.AvailablePersons.Add(person2.ID, person2);
                    person2.LocationArchitecture = this.Capital;
                    person2.Status = PersonStatus.Normal;
                    person2.YearJoin = Session.Current.Scenario.Date.Year;
                    Session.MainGame.mainGameScreen.xianshishijiantupian(person2, this.Capital.Name, TextMessageKind.PersonJoin, "PersonJoin", "", "", this.Name, false);
                    Session.Current.Scenario.YearTable.addGrownBecomeAvailableEntry(Session.Current.Scenario.Date, person2);
                }
                person2.PromoteFromNvGuan();
                this.Leader = person2;
                person2.StripIneligibleOfficesForFaction(this);
                if (!((this.Leader.LocationTroop == null) || this.Leader.IsCaptive))
                {
                    Leader.LocationTroop.RefreshWithPersonList(Leader.LocationTroop.Persons);
                }
                foreach (var treasure in leader.Treasures.ToList())
                {
                    leader.LoseTreasure(treasure);
                    Leader.ReceiveTreasure(treasure);
                }
                ExtensionInterface.call("ChangeKing", new Object[] { Session.Current.Scenario, this });
                Session.Current.Scenario.YearTable.addChangeKingEntry(Session.Current.Scenario.Date, this.Leader, this, leader);
                this.AfterChangeLeader(this, this.Persons, leader, this.Leader, isFactionMerge: false);
                return this;
            }

            foreach (var treasure in leader.Treasures.ToList())
            {
                treasure.HidePlace = locationArchitecture;
                leader.LoseTreasure(treasure);
                treasure.Available = false;
            }

            return null;
        }

        public void CheckLeaderDeath(Person leader)
        {
            if ((((((leader.LocationArchitecture != null) && (leader.LocationArchitecture.BelongedFaction == this.Leader.BelongedFaction)) 
                || ((leader.LocationTroop != null) && (leader.LocationTroop.BelongedFaction == this.Leader.BelongedFaction))) 
                && (GameObject.Random(leader.CaptiveAbility) < GameObject.Random(this.Leader.CaptiveAbility))) 
                && Session.Current.Scenario.IsPlayer(this)))
            {
                eventManager.Publish(new AfterCatchLeaderEvent(leader, this));
            }
        }

        public void ClearRouteways()
        {
            while (RoutewayCount > 0)
            {
                Session.Current.Scenario.RemoveRouteway(Routeways[0]);
            }
        }

        private void ClearSections()
        {
            foreach (var section in Sections.ToList())
            {
                RemoveSection(section);
            }

            foreach (var architecture in Architectures)
            {
                architecture.BelongedSection = null;
            }
        }

        public Section CreateFirstSection()
        {
            if (Capital != null && ArchitectureCount > 0)
            {
                var sectionAIDetails = CommonData.GetSectionAIDetailsByConditions(
                    SectionOrientationKind.None,
                    autoRun: true, 
                    valueOffensiveCampaign: false, 
                    allowOffensiveCampaign: true, 
                    allowMilitaryTransfer: true, 
                    valueRecruitment: false);

                var section = new Section
                {
                    ID = Session.Current.Scenario.Sections.GetNewId(),
                    AIDetail = sectionAIDetails.First(),
                };
                
                foreach (var architecture in Architectures)
                {
                    section.AddArchitecture(architecture);
                }
                section.RefreshSectionName();
                AddSection(section);
                Session.Current.Scenario.Sections.Add(section.ID, section);

                return section;
            }
            return null;
        }

        public void DayEvent()
        {
           // this.SpyMessageCloseList.Clear();
            this.TechniquesDayEvent();
            this.InformationDayEvent();
            this.MilitaryDayEvent();
            if (!Session.Current.Scenario.IsPlayer(this))
            {
               // this.AISelectPrince();
                this.AIchaotingshijian();
                this.AIBecomeEmperor();
            }
            this.armyScale = this.ArmyScale; // 小写的是每天的缓存，因为被InternalSurplusRate叫很多次，不想每次都全部重新计算，大写的才是真正的值
            this.InternalSurplusRateCache = -1;
            this.visibleTroopsCache = null;
            this.RefreshImportantPerson();
            this.troopSequence = -1;
        }

        public void RefreshImportantPerson()
        {
            Person bestIntelPerson = null;
            int bestIntel = int.MinValue;
            Person bestCmdPerson = null;
            int bestCmd = int.MinValue;

            Person[] topStrPersons = new Person[5];
            int[] topStrVals = new int[5];
            int topStrCount = 0;

            foreach (Person person in this.Persons)
            {
                if (person == this.Leader) continue;

                int intel = person.IntelligenceIncludingExperience;
                if (bestIntelPerson == null || intel > bestIntel)
                {
                    bestIntel = intel;
                    bestIntelPerson = person;
                }

                int cmd = person.CommandIncludingExperience;
                if (bestCmdPerson == null || cmd > bestCmd)
                {
                    bestCmd = cmd;
                    bestCmdPerson = person;
                }

                int str = person.StrengthIncludingExperience;
                if (topStrCount < 5 || str > topStrVals[4])
                {
                    int insertAt = topStrCount < 5 ? topStrCount : 4;
                    while (insertAt > 0 && str > topStrVals[insertAt - 1])
                    {
                        topStrPersons[insertAt] = topStrPersons[insertAt - 1];
                        topStrVals[insertAt] = topStrVals[insertAt - 1];
                        insertAt--;
                    }
                    topStrPersons[insertAt] = person;
                    topStrVals[insertAt] = str;
                    if (topStrCount < 5) topStrCount++;
                }
            }

            Counsellor = (bestIntelPerson != null && bestIntel >= 70)
                ? $"{bestIntelPerson.Name}({bestIntel})"
                : "----";

            Governor = (bestCmdPerson != null && bestCmd >= 70)
                ? $"{bestCmdPerson.Name}({bestCmd})"
                : "----";

            string[] fivetigerString = new string[5] { "----", "----", "----", "----", "----" };
            for (int i = 0; i < topStrCount; i++)
            {
                if (topStrVals[i] >= 70)
                {
                    fivetigerString[i] = $"{topStrPersons[i].Name}({topStrVals[i]})";
                }
            }
            FiveTigers = $"{fivetigerString[0]} • {fivetigerString[1]} • {fivetigerString[2]} • {fivetigerString[3]} • {fivetigerString[4]}";
        }

        [DataMember]
        public string TransferingMilitariesString { get; set; }

        public List<Military> TransferingMilitaries { get; set; } = new();

        // public List<string> LoadTransferingMilitariesFromString(MilitaryList militaries, string dataString)
        // {
        //     List<string> errorMsg = new List<string>();
        //     char[] separator = new char[] { ' ', '\n', '\r', '\t' };
        //     string[] strArray = dataString.Split(separator, StringSplitOptions.RemoveEmptyEntries);
        //     this.TransferingMilitaries.Clear();
        //     try
        //     {
        //         foreach (string str in strArray)
        //         {
        //             Military gameObject = militaries.GetGameObject(int.Parse(str)) as Military;
        //             if (gameObject != null)
        //             {
        //                 TransferingMilitaries.AddMilitary(gameObject);
        //                 AddMilitary(gameObject);
        //             }
        //             else
        //             {
        //                 errorMsg.Add("编队ID" + str + "不存在");
        //             }
        //         }
        //     }
        //     catch
        //     {
        //         errorMsg.Add("编队列表一栏应为半型空格分隔的编队ID");
        //     }
        //     return errorMsg;
        // }

        private void HandleMilitary(Military military)
        {
            if (military.ArrivingDays != 0)
            {
                military.ArrivingDays = 0;
            }
            military.StartingArchitecture = null;
            military.TargetArchitecture = null;

            TransferingMilitaries.Remove(military);
        }

        private void MilitaryDayEvent()
        {
            foreach (var military in TransferingMilitaries.ToList())
            {
                if (military == null)
                {
                    TransferingMilitaries.Remove(null);
                    continue;
                }

                military.ArrivingDays--;

                var targetArchitecture = military.TargetArchitecture;
                if (targetArchitecture == null)
                {
                    // 目标城池缺失或编队已重复清理时，有效则退回出发城池，否则直接移出运输列表
                    if (military.StartingArchitecture != null
                        && military.StartingArchitecture.BelongedFaction == this
                        && military.BelongedArchitecture == null)
                    {
                        military.StartingArchitecture.AddMilitary(military);
                    }

                    HandleMilitary(military);
                    continue;
                }

                var belongedFaction = targetArchitecture.BelongedFaction;

                if (military.ArrivingDays <= 0)
                {
                    if (military.StartingArchitecture != null 
                        && belongedFaction != null 
                        && belongedFaction == this 
                        && military.BelongedArchitecture == null)                                            
                    {                       
                        targetArchitecture.AddMilitary(military);
                        Session.MainGame.mainGameScreen.TransferMilitaryArrivesAtArchitecture(military, targetArchitecture);                       
                    }
                   
                    HandleMilitary(military);
                }
                else 
                {
                    if (military.StartingArchitecture != null 
                        && belongedFaction != null 
                        && belongedFaction != this) //运兵过程中目标建筑被占领，停止运输，编队返回出发建筑
                    {
                        if (military.StartingArchitecture.BelongedFaction != null && military.BelongedArchitecture == null)
                        {
                            military.StartingArchitecture.AddMilitary(military);
                        }

                        HandleMilitary(military);
                    }
                    else if (military.StartingArchitecture != null 
                            && military.StartingArchitecture.BelongedFaction != null
                            && belongedFaction != null 
                            && targetArchitecture.IsSurrounded())   //运兵过程中目标建筑被围城，停止运兵,编队返回出发建筑
                    {
                        if (military.BelongedArchitecture == null)
                        {
                            military.StartingArchitecture.AddMilitary(military);
                        }
                       
                        HandleMilitary(military);
                    }
                    else if (military.StartingArchitecture != null && military.StartingArchitecture.BelongedFaction == null) //势力灭亡，停止运兵，编队暂时消失
                    {
                        HandleMilitary(military);
                    }
                }
            }
        }

        private void AISelectPrince()
        {
            if (!Session.Current.Scenario.IsPlayer(this))
            {
                if (GameObject.Random(10) == 0 && Capital != null && Capital.BelongedFaction == this && Capital.SelectPrinceAvail())
                {
                    var person = Leader.ChildrenCanBeSelectedAsPrince()[0];
                    if (person.ID != this.PrinceID)
                    {
                        this.PrinceID = person.ID;
                        this.Capital.DecreaseFund(Session.Parameters.SelectPrinceCost);
                        this.Capital.SelectPrince(person); //AI立储年表和报告
                        //Session.MainGame.mainGameScreen.xianshishijiantupian(this.Leader, person.Name, "SelectPrince", "", "", true);
                    }

                }
            }
        }

        private void AINvGuan()
        {
            if (!Session.Current.Scenario.IsPlayer(this))
            {
                if (Session.Current.Scenario.DaySince <= 1)
                {
                    foreach (Person p in Persons)
                    {
                        ConsiderPromoteNvGuan(p);
                    }
                }
            }
        }

        public void ConsiderPromoteNvGuan(Person p)
        {
            if (p.NvGuanPromotable && (float)(p.Command * 2 + p.Strength) / (p.Politics + p.Glamour * 2) > 0.95f)
            {
                p.PromoteFromNvGuan();
            }
        }

        /// <summary>
        /// 玩家一键补任所有空缺大城/重镇主官（不覆盖已手动任命人选）
        /// </summary>
        public int AutoFillVacantLargeCityGovernors()
        {
            if (Leader == null || Leader.BelongedCaptive != null) return 0;
            int filled = 0;
            foreach (var arch in Architectures)
            {
                if (arch == null || !arch.RequiresGovernor || arch.Mayor != null || arch.IsMonarchInCity) continue;
                if (!arch.AppointMayorAvail()) continue;
                var candidates = arch.GetAIMayorCandicates();
                if (candidates.Count == 0) continue;
                var target = candidates[0];
                arch.Mayor = target;
                arch.AppointMayor(target);
                arch.LastOfficeReviewDay = Session.Current.Scenario.Date.DayIndex;
                filled++;
            }
            return filled;
        }

        private void AIAppointMayor()
        {
            var scenario = Session.Current?.Scenario;
            if (scenario == null || Leader == null || Leader.BelongedCaptive != null) return;

            bool isPlayer = scenario.IsPlayer(this);
            var rot = Architecture.CityOfficeSettings.AIRotation;
            int today = scenario.Date.DayIndex;
            int dayInTurn = Math.Max(1, Session.Parameters.DayInTurn);

            // 使用按城池 ID 错峰的周期判断，避免所有城池集中在同一天抖动，且保证按月/半年/年慢频评估
            bool IsDue(int intervalDays, int offset) =>
                intervalDays <= 1 || ((today + offset) % intervalDays) < dayInTurn;

            foreach (var architecture in Architectures)
            {
                if (architecture == null || architecture.OfficeTier < 0) continue;

                bool isAutoSection = architecture.BelongedSection?.AIDetail?.AutoRun == true;
                bool aiControlled = !isPlayer || isAutoSection;
                bool playerAutoFill = isPlayer && !isAutoSection && AutoAppointCityOffices;
                if (!aiControlled && !playerAutoFill) continue;

                // 玩家委任军区（AutoRun）任免主官静默处理，不打扰玩家弹窗或刷屏提示
                bool shouldNotify = isPlayer && !isAutoSection;

                int offset = Math.Abs(architecture.ID * 7);
                int tier = architecture.OfficeTier;
                bool isLargeCity = architecture.RequiresGovernor;

                // 1. 主官空缺补任
                if (architecture.Mayor == null && !architecture.IsMonarchInCity)
                {
                    // 若原主官正处于撤退/调动返城途中，等待其归城复职，避免短暂空窗期被顶岗换官
                    bool formerMayorReturning = architecture.GetMovingPersons().Any(mp =>
                        mp != null && mp.wasMayor && mp.BelongedFaction == this && mp.TargetArchitecture == architecture);

                    bool shouldCheckVacancy = false;
                    if (!formerMayorReturning)
                    {
                        if (isLargeCity)
                        {
                            // 大城/重镇/州治所空缺：首次或每 30 天检查补任
                            shouldCheckVacancy = architecture.LastOfficeReviewDay <= 0
                                || IsDue(Math.Max(1, rot.LargeCityVacancyCheckDays), offset);
                        }
                        else if (aiControlled)
                        {
                            // 小城/关港空缺：不强制，每半年且人手充裕时顺手补任（玩家自动补任不干涉小城）
                            shouldCheckVacancy = IsDue(Math.Max(30, rot.SmallCityAndDeputyCheckDays), offset)
                                && architecture.MovablePersons.Count >= rot.MinSmallCityPersonsForGovernor;
                        }
                    }

                    if (shouldCheckVacancy && architecture.AppointMayorAvail())
                    {
                        var persons = architecture.GetAIMayorCandicates();
                        if (persons.Count > 0)
                        {
                            var targetPerson = persons[0];
                            architecture.Mayor = targetPerson;
                            architecture.AppointMayor(targetPerson, shouldNotify);
                            architecture.LastOfficeReviewDay = today;
                        }
                    }
                }
                // 2. 在任主官的年度慢频考评（仅 AI / 托管军团，绝不擅自替换玩家手动指定的主官）
                else if (aiControlled && architecture.Mayor != null)
                {
                    bool reviewDue = architecture.LastOfficeReviewDay <= 0
                        ? architecture.MayorOnDutyDays >= rot.GovernorTenureProtectionDays
                        : (today - architecture.LastOfficeReviewDay) >= Math.Max(90, rot.ReviewIntervalDays);
                    bool regularReview = reviewDue && architecture.MayorOnDutyDays >= rot.GovernorTenureProtectionDays;

                    // 紧急例外：后方突变为活跃前线/受攻且现任主官极度缺乏统武能力，允许提前换防（要求继任者确能带兵）
                    bool frontlineEmergency = isLargeCity
                        && (architecture.IsActiveFrontLine || architecture.HasHostileTroopsInView() || architecture.RecentlyAttacked > 0)
                        && architecture.Mayor.Command < 58
                        && architecture.Mayor.Strength < 58
                        && architecture.MayorOnDutyDays >= 60
                        && IsDue(30, offset);

                    if (regularReview || frontlineEmergency)
                    {
                        bool replaced = false;
                        var candidates = architecture.GetAIMayorCandicates();
                        if (candidates.Count > 0)
                        {
                            var best = candidates[0];
                            if (best != architecture.Mayor)
                            {
                                bool emergencyQualified = regularReview
                                    || best.Command >= 65
                                    || best.Strength >= 65
                                    || Architecture.IsFrontlineCombatOrStrategist(best);
                                if (emergencyQualified)
                                {
                                    float curScore = Math.Max(1f, architecture.ScoreGovernorCandidate(architecture.Mayor));
                                    float bestScore = architecture.ScoreGovernorCandidate(best);
                                    float reqRatio = (!regularReview && frontlineEmergency) ? 1.20f : Math.Max(1.10f, rot.ReplacementScoreRatio);
                                    if (bestScore >= curScore * reqRatio)
                                    {
                                        architecture.Mayor = best;
                                        architecture.AppointMayor(best, shouldNotify);
                                        replaced = true;
                                    }
                                }
                            }
                        }

                        if (regularReview || replaced)
                        {
                            architecture.LastOfficeReviewDay = today;
                        }
                    }
                }

                // 3. 大城固定文/武佐官管理（仅 AI / 托管军团；半年按需补位 + 年度考评，不与前线抢将）
                if (aiControlled && tier >= 2 && (architecture.HasCivilDeputySlot || architecture.HasMilitaryDeputySlot))
                {
                    int totalOfficers = architecture.GetPersonsExcludeNvGuan().Count;
                    int currentDeputies = (architecture.CivilDeputy != null ? 1 : 0) + (architecture.MilitaryDeputy != null ? 1 : 0);
                    bool deputyDue = IsDue(Math.Max(60, rot.SmallCityAndDeputyCheckDays), offset + 13);

                    if (deputyDue)
                    {
                        // 文佐槽位
                        if (architecture.HasCivilDeputySlot)
                        {
                            int minNeeded = currentDeputies == 0
                                ? rot.MinLargeCityPersonsForFirstDeputy
                                : rot.MinLargeCityPersonsForSecondDeputy;
                            if (architecture.CivilDeputy == null && totalOfficers >= minNeeded)
                            {
                                var cands = architecture.GetCivilDeputyCandidates();
                                if (cands.Count > 0)
                                {
                                    architecture.AppointCivilDeputy(cands[0]);
                                    currentDeputies++;
                                }
                            }
                            else if (architecture.CivilDeputy != null && architecture.CivilDeputyOnDutyDays >= rot.DeputyTenureProtectionDays)
                            {
                                var cands = architecture.GetCivilDeputyCandidates();
                                if (cands.Count > 0 && cands[0] != architecture.CivilDeputy)
                                {
                                    float curScore = Math.Max(1f, architecture.ScoreCivilDeputyCandidate(architecture.CivilDeputy));
                                    float bestScore = architecture.ScoreCivilDeputyCandidate(cands[0]);
                                    if (bestScore >= curScore * Math.Max(1.10f, rot.ReplacementScoreRatio))
                                    {
                                        architecture.AppointCivilDeputy(cands[0]);
                                    }
                                }
                            }
                        }

                        // 武佐槽位
                        if (architecture.HasMilitaryDeputySlot)
                        {
                            int minNeeded = currentDeputies == 0
                                ? rot.MinLargeCityPersonsForFirstDeputy
                                : rot.MinLargeCityPersonsForSecondDeputy;
                            if (architecture.MilitaryDeputy == null && totalOfficers >= minNeeded)
                            {
                                var cands = architecture.GetMilitaryDeputyCandidates();
                                if (cands.Count > 0)
                                {
                                    architecture.AppointMilitaryDeputy(cands[0]);
                                    currentDeputies++;
                                }
                            }
                            else if (architecture.MilitaryDeputy != null && architecture.MilitaryDeputyOnDutyDays >= rot.DeputyTenureProtectionDays)
                            {
                                var cands = architecture.GetMilitaryDeputyCandidates();
                                if (cands.Count > 0 && cands[0] != architecture.MilitaryDeputy)
                                {
                                    float curScore = Math.Max(1f, architecture.ScoreMilitaryDeputyCandidate(architecture.MilitaryDeputy));
                                    float bestScore = architecture.ScoreMilitaryDeputyCandidate(cands[0]);
                                    if (bestScore >= curScore * Math.Max(1.10f, rot.ReplacementScoreRatio))
                                    {
                                        architecture.AppointMilitaryDeputy(cands[0]);
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        [DataMember]
        public string GetGeneratorPersonCountString { get; set; }

        private Dictionary<PersonGeneratorType, int> count = new Dictionary<PersonGeneratorType, int>();

        public void IncrementGeneratorCount(PersonGeneratorType type)
        {
            if (count.ContainsKey(type))
            {
                count[type]++;
            }
            else
            {
                count.Add(type, 1);
            }
        }

        public int GetGeneratorPersonCount(PersonGeneratorType type)
        {
            return count.ContainsKey(type) ? count[type] : 0;
        }

         

       // private List<PersonGeneratorType> allTypes = new List<PersonGeneratorType>();
      //  private Dictionary<PersonGeneratorType, int> types = new Dictionary<PersonGeneratorType, int>();

        public string SaveGeneratorPersonCountToString()
        {            
            StringBuilder sb = new StringBuilder();
            foreach (var type in Session.Current.Scenario.GameCommonData.AllPersonGeneratorTypes.Values)
            {
                sb.AppendFormat("{0}:{1},", type.ID, count.ContainsKey(type) ? count[type] : 0);
            }
            return sb.Length > 0 ? sb.ToString(0, sb.Length - 1) : "";
        }

        public List<string> LoadGeneratorPersonCountFromString(String s)
        {
            List<string> errorMsg = new List<string>();

            if (String.IsNullOrEmpty(s))
            {
                return errorMsg;
            }

            count.Clear();
            string[] sArray = s.Split(',');
            foreach (string ss in sArray)
            {
                string[] arr = ss.Split(':');
                int typeID = int.Parse(arr[0]);
                int typeCount = int.Parse(arr[1]);
                PersonGeneratorType type = FindPersonGeneratorType(typeID);
                if (type == null || typeCount < 0)
                {
                    errorMsg.Add("Invaild Person Generator Count, typeID=" + typeID + " typeCount=" + typeCount);
                }
                else if (!count.ContainsKey(type))
                {
                    count.Add(type, typeCount);
                }
            }
            return errorMsg;                
        }

        public PersonGeneratorType FindPersonGeneratorType(int id)
        {
            if (Session.Current.Scenario.GameCommonData.AllPersonGeneratorTypes.TryGetValue(id, out var type))
            {
                return type;
            }

            return null;
        }

        private void AIZhaoXian()
        {
            if (Session.GlobalVariables.ZhaoXianSuccessRate <= 0) return;

            if (Session.Current.Scenario.IsPlayer(this)) return;

            foreach (var a in Architectures)
            {
                while (a.CanZhaoXian() && !a.HasEnoughPeople && (PersonCount <= 1 || a.IsFundEnough))
                {
                    var list = a.AvailGeneratorTypeList();
                    Dictionary<PersonGeneratorType, float> weights = new Dictionary<PersonGeneratorType, float>();

                    int eFund;
                    if (PersonCount <= 1)
                    {
                        eFund = 0;
                    }
                    else
                    {
                        eFund = Math.Min(a.EnoughFund * PersonCount / 2, a.AbundantFund);
                    }
                    foreach (var t in list)
                    {
                        if (t.CostFund + eFund < a.Fund)
                        {
                            weights[t] = t.CostFund * t.GenerationChance;
                        }
                    }
                    
                    if (weights.Count > 0)
                    {
                        PersonGeneratorType type = GameObject.WeightedRandom(weights);
                        a.DoZhaoXian(type);
                    }
                    else
                    {
                        break;
                    }

                }
            }     
            
        }


        private void AIchaotingshijian()
        {
            if (Session.Current.Scenario.youhuangdi() && !Session.Current.Scenario.IsPlayer(this) && !this.IsAlien
                && (this.guanjue < Session.Current.Scenario.GameCommonData.AllOfficialTitleKinds.Count - 1))
            {
                // 仅在 3 月首回合执行一次年贡评估，避免整个 3 月连续 30 天每天进贡掏空国库
                if (Session.Current.Scenario.Date.Month == 3 && Session.Current.Scenario.Date.Day <= Session.Parameters.DayInTurn)
                {
                    this.AIjingong();
                }
            }
        }

        public int FundToAdvance
        {
            get
            {
                int cashToGive = 0;
                foreach (var g in Session.Current.Scenario.GameCommonData.AllOfficialTitleKinds.Values)
                {
                    if (g.RequiredArchitecture <= this.ArchitectureCount)
                    {
                        cashToGive = g.RequiredContribution - chaotinggongxiandu;
                    }
                }
                return cashToGive;
            }
        }

        private void AIjingong()
        {
            if (this.IsAlien) return;

            int cashToGive = this.FundToAdvance;

            if (cashToGive > 0)
            {
                int givenValue = 0;
                var archGiveFund = new Dictionary<Architecture, int>();

                var architectures = StaticMethods.GetRandomList(Architectures);
                foreach (var a in architectures)
                {
                    // 仅用高于 AbundantFund 的真富余现金进贡，绝不把城池日常运转与设施升级预算掏空
                    int canGiveFund = a.Fund - a.AbundantFund;
                    if (canGiveFund >= 1000)
                    {
                        if (canGiveFund + givenValue >= cashToGive)
                        {
                            canGiveFund = cashToGive - givenValue;
                        }
                        givenValue += canGiveFund;
                        archGiveFund[a] = canGiveFund;
                    }
                    if (givenValue >= cashToGive)
                    {
                        foreach (KeyValuePair<Architecture, int> i in archGiveFund)
                        {
                            i.Key.DecreaseFund(i.Value);
                            if (!Architectures.Contains(Session.Current.Scenario.huangdisuozaijianzhu()))
                            {
                                Session.Current.Scenario.huangdisuozaijianzhu().IncreaseFund(i.Value);
                            }
                            this.chaotinggongxiandu += i.Value;
                            Session.MainGame.mainGameScreen.shilijingong(this, i.Value, "资金");
                        }
                        break;
                    }
                }
            }

            /*int jingongshue;
            int gongxianduzangzhang=0;
            bool jingongliangcao;
            float jingongxishu=0f;
            switch (this.Leader.ValuationOnGovernment)
            {
                case PersonValuationOnGovernment.无视  :
                    jingongxishu=0.1f;
                    break;
                case PersonValuationOnGovernment.普通 :
                    jingongxishu=0.2f;
                    break;
                case PersonValuationOnGovernment.重视 :
                    jingongxishu=0.3f;
                    break;
                    
            }
            jingongliangcao = (GameObject.Random(8) == 0);
            if (jingongliangcao)
            {
                if (this.Architectures.HasGameObject(Session.Current.Scenario.huangdisuozaijianzhu())) jingongxishu = 0.3f;

                jingongshue = (int)(this.Capital.Food  * jingongxishu);
                this.Capital.DecreaseFood(jingongshue);
                if (!this.Architectures.HasGameObject(Session.Current.Scenario.huangdisuozaijianzhu()))
                {
                    Session.Current.Scenario.huangdisuozaijianzhu().IncreaseFood(jingongshue);
                }
                gongxianduzangzhang = jingongshue / 200;
                this.chaotinggongxiandu += gongxianduzangzhang;

            }
            else
            {
                if (this.Architectures.HasGameObject(Session.Current.Scenario.huangdisuozaijianzhu())) jingongxishu = 0.5f;

                jingongshue = (int)(this.Capital.Fund * jingongxishu);
                this.Capital.DecreaseFund(jingongshue);
                if (!this.Architectures.HasGameObject(Session.Current.Scenario.huangdisuozaijianzhu()))
                {
                    Session.Current.Scenario.huangdisuozaijianzhu().IncreaseFund(jingongshue);

                }
                gongxianduzangzhang = jingongshue;
                this.chaotinggongxiandu += gongxianduzangzhang;

            }*/
            //Session.MainGame.mainGameScreen.shilijingong(this,jingongshue,jingongliangcao?"粮草":"资金");

        }

        public void DecreaseReputation(int decrement)
        {
            Reputation -= decrement;

            Reputation = Math.Max(Reputation, 0);
        }

        public void DecreaseTechniquePoint(int decrement)
        {
            TechniquePoint -= decrement;

            TechniquePoint = Math.Max(TechniquePoint, 0);
        }

        public void DepositTechniquePointForFacility(int deposit)
        {
            deposit = Math.Min(deposit, TechniquePointForFacility);
            TechniquePointForFacility -= deposit;
            TechniquePoint += deposit;
        }

        public void DepositTechniquePointForTechnique(int deposit)
        {
            deposit = Math.Min(deposit, TechniquePointForTechnique);
            TechniquePointForTechnique -= deposit;
            TechniquePoint += deposit;
        }

        public void Destroy()
        {
            Session.Current.Scenario.YearTable.addFactionDestroyedEntry(Session.Current.Scenario.Date, this);
            this.Leader.Reputation /= 2;
            eventManager.Publish(new FactionDestoryEvent(this));

            foreach (var captive in SelfCaptives)
            {
                //captive.TransformToNoFaction();
                captive.TransformToNoFactionCaptive();
            }
            /*
            foreach (Troop troop in this.Troops.GetList())
            {
                troop.Destroy();
            }
            */

            foreach (var section in Sections.ToList())
            {
                RemoveSection(section);
            }
            // 势力灭亡后，别的势力以它为目标的军区要改掉
            foreach (var faction in Session.Current.Scenario.Factions.Values)
            {
                foreach (var section in faction.Sections)
                {
                    if (section.AIDetail?.OrientationKind == SectionOrientationKind.Faction && section.OrientationFaction == this)
                    {
                        section.ClearOrientation();
                    }
                }
            }
            Session.Current.Scenario.RemoveDiplomaticRelationByFactionID(ID);
            Session.Current.Scenario.Factions.Remove(ID);
            Session.Current.Scenario.PlayerFactions.Remove(this);
            Destroyed = true;
            ExtensionInterface.call("FactionDestroyed", new Object[] { Session.Current.Scenario, this });
        }

        private void Develop()
        {
            this.DevelopArchitectures();
        }

        private void DevelopArchitectures()
        {
            foreach (var architecture in Architectures)
            {
                architecture.DevelopDay();
            }
        }

        private void FactionDiplomaticRelation()
        {
            this.ResetFriendlyDiplomaticRelations();
        }

        public void EndControl()
        {
            ClearRouteways();

            foreach (var troop in Troops)
            {
                troop.ManualControl = false;
            }
        }

        public Section GetAnotherSection(Section section)
        {
            foreach (Section section2 in this.Sections)
            {
                if (section2 != section)
                {
                    return section2;
                }
            }
            return null;
        }

        public InformationLevel GetArchitectureKnownLevel(Architecture a)
        {
            InformationLevel level = InformationLevel.None;
            foreach (Point point in a.ArchitectureArea.Area)
            {
                if (this.getInformationLevel(point) > level)
                {
                    level = this.getInformationLevel(point);
                }
            }
            return level;
        }

        public GameArea GetAvailableTroopDestination(Troop troop)
        {
            GameArea area = new GameArea();
            for (int i = 0; i < Session.Current.Scenario.MapTileData.GetLength(0); i++)
            {
                for (int j = 0; j < Session.Current.Scenario.MapTileData.GetLength(1); j++)
                {
                    Point point = new Point(i, j);
                    area.AddPoint(point);
                }
            }
            if (area.Count > 0)
            {
                return area;
            }
            return null;
        }

        private int GetAverageValueOfSecondTier(int x, int y)
        {
            return 0;
        }

        private int GetAverageValueOfThirdTier(int x, int y)
        {
            return 0;
        }

        public List<Point> GetCurrentRoutewayPath()
        {
            List<Point> path = new List<Point>();
            this.RoutewayPathBuilder.SetPath(path);
            return path;
        }

        public List<Faction> GetHostileFactions()
        {
            var result = new List<Faction>();

            foreach (var faction in Session.Current.Scenario.Factions.Values)
            {
                if (faction != this && !IsFriendly(faction))
                {
                    result.Add(faction);
                }
            }
            return result;
        }

        public InformationLevel GetKnownAreaData(Point position)
        {
            if (Session.Current.Scenario.PositionOutOfRange(position))
            {
                return InformationLevel.Unknown;
            }
            return this.getInformationLevel(position);
        }

        public InformationLevel GetKnownAreaDataNoCheck(Point position)
        {
            return this.getInformationLevel(position);
        }

        public Legion GetLegion(Architecture will)
        {
            foreach (var legion in Legions)
            {
                if (legion.WillArchitecture == will)
                {
                    return legion;
                }
            }
            return null;
        }

        public int GetMapCost(Troop troop, Point position, MilitaryKind kind)
        {
            if (Session.Current.Scenario.PositionOutOfRange(position))
            {
                return 0xdac;
            }
            if (Session.Current.Scenario.GetTerrainDetailByPositionNoCheck(position).RoutewayConsumptionRate >= 1)
            {
                return 0xdac;
            }
            int terrainAdaptability = 0;

            Architecture onArch = Session.Current.Scenario.GetArchitectureByPositionNoCheck(position);
            if (onArch == null)
            {
                terrainAdaptability = troop.GetTerrainAdaptability((TerrainKind)this.mapData[position.X, position.Y]);
            }
            int waterPunishment = 0;
            if (this.mapData[position.X, position.Y] == 6 && kind.Type != MilitaryType.Navy && onArch == null)
            {
                waterPunishment = 3;
            }
            return ((terrainAdaptability + Session.Current.Scenario.GetWaterPositionMapCost(kind, position)) + Session.Current.Scenario.GetPositionMapCost(this, position) + waterPunishment);
        }

        public List<Faction> GetOtherFactions()
        {
            var result = new List<Faction>();

            foreach (var faction in Session.Current.Scenario.Factions.Values)
            {
                if (faction != this)
                {
                    result.Add(faction);
                }
            }
            return result;
        }

        public List<Section> GetOtherSections(Section section)
        {
            var result = new List<Section>();

            foreach (var otherSection in Sections)
            {
                if (otherSection != section)
                {
                    result.Add(otherSection);
                }
            }
            
            return result;
        }

        private float GetPreferredTechniqueComplition()
        {
            int num = 0;
            int num2 = 0;
            foreach (var technique in Session.Current.Scenario.GameCommonData.AllTechniques.Values)
            {
                if (this.PreferredTechniqueKinds.IndexOf(technique.Kind) >= 0)
                {
                    num2++;
                    if (this.HasTechnique(technique.ID))
                    {
                        num++;
                    }
                }
            }
            if (num2 > 0)
            {
                return (((float)num) / ((float)num2));
            }
            return 0f;
        }

        private Technique GetRandomTechnique()
        {
            Dictionary<Technique, float> list = new Dictionary<Technique, float>();
            foreach (var technique in Session.Current.Scenario.GameCommonData.AllTechniques.Values)
            {
                if (this.IsTechniqueUpgradable(technique) && this.GetTechniqueUsefulness(technique) > 0)
                {
                    float weight = 1;
                    foreach (KeyValuePair<Condition, float> c in technique.AIConditionWeight)
                    {
                        if (c.Key.CheckCondition(this))
                        {
                            weight *= c.Value;
                        }
                    }

                    list.Add(technique, weight);
                }
            }
            if (list.Count > 0)
            {
                return GameObject.WeightedRandom(list);
            }
            return null;
        }

        public List<Point> GetSecondTierKnownPath(Point start, Point end)
        {
            ClosedPathEndpoints key = new ClosedPathEndpoints(start, end);
            if (this.SecondTierKnownPaths.ContainsKey(key))
            {
                return this.SecondTierKnownPaths[key];
            }
            return null;
        }

        public List<Point> GetThirdTierKnownPath(Point start, Point end)
        {
            ClosedPathEndpoints key = new ClosedPathEndpoints(start, end);
            if (this.ThirdTierKnownPaths.ContainsKey(key))
            {
                return this.ThirdTierKnownPaths[key];
            }
            return null;
        }

        private int GetThreat(Faction faction)
        {
            if (faction == null)
            {
                return 0;
            }
            return ((faction.ArchitectureTotalSize * 10) - Session.Current.Scenario.GetDiplomaticRelation(base.ID, faction.ID));
        }

        public List<Faction> GetUnderZeroDiplomaticRelationFactions()
        {
            var result = new List<Faction>();

            foreach (var relation in GetDiplomaticRelations())
            {
                if (relation.Relation >= 0) continue;

                if (relation.RelationFaction1 == this)
                {
                    result.Add(relation.RelationFaction2);
                }
                else
                {
                    result.Add(relation.RelationFaction1);
                }
            }
            return result;
        }

        public Faction GetFactionByName(string FactionName)
        {
            foreach (var faction in Session.Current.Scenario.Factions.Values)
            {
                if (faction.Name == FactionName)
                {
                    return faction;
                }
            }
            return null;
        }

        public void HandleForcedChangeCapital()
        {
            this.Reputation /= 2;
            if (Architectures.Count > 1)
            {
                var capital = Capital;
                Architecture newCapital = null;
                if (Architectures.Count == 2)
                {
                    foreach (var architecture2 in Architectures)
                    {
                        if (architecture2 != null && architecture2 != capital && architecture2.BelongedFaction == this)
                        {
                            newCapital = architecture2;
                            break;
                        }
                    }
                }
                else
                {
                    newCapital = SelectNewCapital();
                }

                newCapital ??= SelectValidCapitalFallback(exclude: capital);
                if (newCapital != null)
                {
                    Capital = newCapital;
                    eventManager.Publish(new ForcedChangeCapitalEvent(this, capital, Capital));
                    Session.Current.Scenario.YearTable.addChangeCapitalEntry(Session.Current.Scenario.Date, this, this.Capital);
                }
            }
            ExtensionInterface.call("ForceChangeCapital", new Object[] { Session.Current.Scenario, this });
        }

        public bool HasArchitecture(Architecture architecture)
        {
            return Architectures.Contains(architecture);
        }

        public bool HasCaptive() => CaptiveCount > 0;

        /*
        public int EachMilitaryKindCount(int id)
        {
            int count = 0;
            foreach (Military military in this.Militaries)
            {
                if (military.RealKindID == id)
                {
                    count++;
                }
            }
            MilitaryKind mk = Session.Current.Scenario.GameCommonData.AllMilitaryKinds.GetMilitaryKind(id);
            return count;
        }
        */
         
        public bool IsMilitaryKindOverLimit(int kindId, int? upgradingFromKindId = null)
        {
            if (Session.Current.Scenario.GameCommonData.AllMilitaryKinds.TryGetValue(kindId, out var militaryKind))
            {
                int count = 0;
                foreach (Military military in Militaries)
                {
                    if (military.RealKindID == kindId)
                    {
                        count++;
                    }
                }

                if (count >= militaryKind.RecruitLimit)
                {
                    return true;
                }

                // 战略资源精英兵种共享产能配额（按已开发 L1/L2 资源设施提供总编制上限）
                var pool = ResourceTradeHelper.GetMilitaryQuotaPool(kindId);
                if (pool != ResourceMilitaryPool.None)
                {
                    int quota = ResourceTradeHelper.GetFactionPoolQuota(this, pool);
                    if (quota <= 0)
                    {
                        return true;
                    }
                    int used = ResourceTradeHelper.GetFactionPoolUsed(this, pool);
                    bool samePoolUpgrade = upgradingFromKindId.HasValue
                        && ResourceTradeHelper.GetMilitaryQuotaPool(upgradingFromKindId.Value) == pool;
                    if (samePoolUpgrade ? used > quota : used >= quota)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public bool HasPerson(Person person) => Persons.Contains(person);

        public bool HasSelfCaptive() => SelfCaptiveCount > 0;

        public bool HasTechnique(int id)
        {
            return AvailableTechniques.ContainsKey(id);
        }

        public void IncreaseReputation(int increment)
        {
            Reputation += increment;

            Reputation = Math.Min(Reputation, shengwangshangxian);
        }

        public void IncreaseTechniquePoint(int increment)
        {
            TechniquePoint = (int)(TechniquePoint + increment * Session.GlobalVariables.TechniquePointMultiple);
        }

        public List<Architecture> GettingInformationArchitectures()
        {
            List<Architecture> result = new List<Architecture>();
            foreach (Person p in this.Persons)
            {
                if (p.OutsideTask == OutsideTaskKind.情报)
                {
                    Architecture a = Session.Current.Scenario.GetArchitectureByPositionNoCheck(p.OutsideDestination.Value);
                    result.Add(a);
                }
            }
            return result;
        }

        private void InformationDayEvent()
        {
            var dayInTurn = Session.Parameters.DayInTurn;
            var toRemove = new List<Information>();

            foreach (var information in Informations)
            {
                information.DaysLeft -= dayInTurn;
                information.DaysStarted += dayInTurn;
                if (information.DaysLeft <= 0)
                {
                    toRemove.Add(information);
                }
                else
                {
                    information.CheckAmbushTroop();
                }
            }

            foreach (var arch in Architectures)
            {
                foreach (var information in arch.Informations)
                {
                    information.DaysStarted += dayInTurn;
                }
            }

            RemoveInformations(toRemove);
        }

        private void RemoveInformations(List<Information> informations)
        {
            foreach (var information in informations)
            {
                information.Purify();
                RemoveInformation(information);
                Session.Current.Scenario.Informations.Remove(information.ID);
            }
        }

        public bool IsArchitectureKnown(Architecture a)
        {
            foreach (Point point in a.ArchitectureArea.Area)
            {
                if (this.getInformationLevel(point) != InformationLevel.None)
                {
                    return true;
                }
            }
            return false;
        }

        public bool IsTroopKnown(Troop t)
        {
            return this.getInformationLevel(t.Position) != InformationLevel.None;
        }

        public bool IsFriendly(Faction faction)
        {
            if (faction == null) return false;

            if (faction == this) return true;

            // 主动缔结的和平/同盟类条约（军事同盟、停战、互不侵犯、军事通行、藩属）生效期间视为友方（不可相互攻击）
            if (!Session.Current.Scenario.TryGetDiplomaticRelation(base.ID, faction.ID, out var diplomaticRelation))
            {
                return false;
            }

            return diplomaticRelation.IsPeaceTreatyActive;
        }

        // 只有主动缔结的军事同盟算真正盟友（共享视野、夹击协同、州牧效果等），停战/互不侵犯不算
        public bool IsFriendlyWithoutTruce(Faction faction)
        {
            if (faction == null) return false;

            if (faction == this) return true;

            if (!Session.Current.Scenario.TryGetDiplomaticRelation(base.ID, faction.ID, out var diplomaticRelation))
            {
                return false;
            }

            return diplomaticRelation.IsAlliance;
        }

        /// <summary>
        /// 是否对目标势力拥有军事通行（借道）权（含军事同盟、借道条约或藩属关系）
        /// </summary>
        public bool HasMilitaryPassage(Faction faction)
        {
            if (faction == null) return false;
            if (faction == this) return true;
            return Session.Current.Scenario.TryGetDiplomaticRelation(base.ID, faction.ID, out var rel) && rel.AllowsMilitaryPassage;
        }

        /// <summary>
        /// 本势力当前是否正参与针对 enemy 的共同讨伐协定
        /// </summary>
        public bool HasJointCampaignAgainst(Faction enemy)
        {
            if (enemy == null || enemy == this) return false;
            foreach (var rel in GetDiplomaticRelations())
            {
                if (rel.HasJointCampaign && rel.JointCampaignTargetFactionID == enemy.ID)
                {
                    return true;
                }
            }
            return false;
        }

        public bool IsHostile(Faction faction)
        {
            if (faction == null || faction == this) return false;

            var relation = Session.Current.Scenario.GetDiplomaticRelation(base.ID, faction.ID);
            
            return relation < 0;
        }

        public bool IsPositionKnown(Point position)
        {
            if (Session.Current.Scenario.PositionOutOfRange(position))
            {
                return false;
            }
            return (this.getInformationLevel(position) != InformationLevel.None);
        }

        private bool IsTechniqueUpgradable(Technique t)
        {
            return (!this.HasTechnique(t.ID) && ((t.PreID < 0) || this.HasTechnique(t.PreID))) && t.CanResearch(this);
        }

        public bool IsTechniqueUpgrading(int id)
        {
            return (id == this.UpgradingTechnique);
        }

        public void InitArchitectures(List<Architecture> architectures)
        {
            foreach (var architecture in architectures)
            {
                AddArchitecture(architecture);
                AddArchitectureMilitaries(architecture.Militaries);
            }
        }

        public void InitSections(List<Section> sections)
        {
            foreach (var section in sections)
            {
                AddSection(section);
            }
        }

        public int getTechniqueActualPointCost(Technique technique)
        {
            if (this.techniquePointCostRateDecrease.Count == 0) return technique.PointCost;
            return (int)Math.Round(technique.PointCost * (1 - this.techniquePointCostRateDecrease.Max()));
        }

        public int getTechniqueActualReputation(Technique technique)
        {
            if (this.techniqueReputationRateDecrease.Count == 0) return technique.Reputation;
            return (int)Math.Round(technique.Reputation * (1 - this.techniqueReputationRateDecrease.Max()));
        }

        public int getTechniqueActualFundCost(Technique technique)
        {
            if (this.techniqueFundCostRateDecrease.Count == 0) return technique.FundCost;
            return (int)Math.Round(technique.FundCost * (1 - this.techniqueFundCostRateDecrease.Max()));
        }

        public int getTechniqueActualTime(Technique technique)
        {
            if (this.techniqueTimeRateDecrease.Count == 0) return technique.Days;
            return (int)Math.Round(technique.Days * (1 - techniqueTimeRateDecrease.Max()));
        }

        public bool MatchTechnique(Technique technique, Architecture architecture)
        {
            return (((((this.TotalTechniquePoint >= this.getTechniqueActualPointCost(technique)) &&
                (this.Reputation >= this.getTechniqueActualReputation(technique))) &&
                (architecture.Fund >= this.getTechniqueActualFundCost(technique))) &&
                (this.HasTechnique(technique.PreID) || (technique.PreID < 0))) && (this.UpgradingTechnique < 0)) && technique.CanResearch(this);
        }

        public void MonthEvent()
        {
            this.FactionDiplomaticRelation();
            powerCache = null;
            
        }

        private void PlayerAI()
        {
            Session.Current.Scenario.Threading = true;
            this.AIFinished = false;
            this.AIPrepare();
            this.PlayerAITransfer();
            this.PlayerTechniqueAI();
            this.PlayerAIArchitectures();
            this.PlayerAILegions();
            this.PlayerAIAppointMayor();
            this.AITrainChildren();
            this.AIFinished = true;
            Session.Current.Scenario.Threading = false;
        }

        private void PlayerAIArchitectures()
        {
            var architectures = StaticMethods.GetRandomList(Architectures);

            foreach (var architecture in architectures)
            {
                if (architecture.BelongedSection == null || architecture.BelongedSection.AIDetail.AutoRun)
                {
                    if (architecture.BelongedSection == null)
                    {
                        architecture.BelongedSection = architecture.BelongedFaction.FirstSection;
                    }
                    architecture.AI();
                }
                else
                {
                    architecture.PlayerAutoAI();
                }
            }
        }

        private void PlayerAILegions()
        {
            foreach (var legion in StaticMethods.GetRandomList(Legions))
            {
                if (legion.StartArchitecture != null && legion.StartArchitecture.BelongedFaction == this)
                {
                    if (legion.StartArchitecture.BelongedSection.AIDetail.AutoRun)
                    {
                        legion.AI();
                    }
                    else
                    {
                        legion.AIWithAuto();
                    }
                }
                else
                {
                    legion.AIWithAuto();
                }
            }
        }

        private void PlayerAIAppointMayor()
        {
            AIAppointMayor();
        }

        private void PlayerTechniqueAI()
        {
            this.SaveTechniquePointForTechnique(this.TechniquePoint / 4);
        }

        public void PrepareData()
        {
            this.mapData = Session.Current.Scenario.ScenarioMap.MapData;
            this.architectureAdjustCost = new int[Session.Current.Scenario.ScenarioMap.MapDimensions.X, Session.Current.Scenario.ScenarioMap.MapDimensions.Y];
            this.knownAreaData = new Dictionary<Point, InformationTile>();
            this.PrepareSecondTierMapCost();
            this.PrepareThirdTierMapCost();
            this.PrepareKnownAreaData();
            PrepareInformations();
        }

        public void PrepareInformations()
        {
            foreach (var information in Informations)
            {
                information.Initialize();
            }
        }

        protected void PrepareKnownAreaData()
        {
            foreach (var architecture in Architectures)
            {
                AddArchitectureKnownData(architecture);
            }
        }

        private void PrepareSecondTierMapCost()
        {
            this.SecondTierXResidue = Session.Current.Scenario.ScenarioMap.MapDimensions.X % GameObjectConsts.SecondTierSquareSize;
            this.SecondTierYResidue = Session.Current.Scenario.ScenarioMap.MapDimensions.Y % GameObjectConsts.SecondTierSquareSize;
            int num = Session.Current.Scenario.ScenarioMap.MapDimensions.X / GameObjectConsts.SecondTierSquareSize;
            int num2 = Session.Current.Scenario.ScenarioMap.MapDimensions.Y / GameObjectConsts.SecondTierSquareSize;
            if (this.SecondTierXResidue > 0)
            {
                num++;
            }
            if (this.SecondTierYResidue > 0)
            {
                num2++;
            }
            this.secondTierMapCost = new int[num, num2];
            for (int i = 0; i < num; i++)
            {
                for (int j = 0; j < num2; j++)
                {
                    this.secondTierMapCost[i, j] = this.GetAverageValueOfSecondTier(i, j);
                }
            }
        }

        private void PrepareThirdTierMapCost()
        {
            this.ThirdTierXResidue = Session.Current.Scenario.ScenarioMap.MapDimensions.X % GameObjectConsts.ThirdTierSquareSize;
            this.ThirdTierYResidue = Session.Current.Scenario.ScenarioMap.MapDimensions.Y % GameObjectConsts.ThirdTierSquareSize;
            int num = Session.Current.Scenario.ScenarioMap.MapDimensions.X / GameObjectConsts.ThirdTierSquareSize;
            int num2 = Session.Current.Scenario.ScenarioMap.MapDimensions.Y / GameObjectConsts.ThirdTierSquareSize;
            if (this.ThirdTierXResidue > 0)
            {
                num++;
            }
            if (this.ThirdTierYResidue > 0)
            {
                num2++;
            }
            this.thirdTierMapCost = new int[num, num2];
            for (int i = 0; i < num; i++)
            {
                for (int j = 0; j < num2; j++)
                {
                    this.thirdTierMapCost[i, j] = this.GetAverageValueOfThirdTier(i, j);
                }
            }
        }

        public void PurifyTechniques()
        {
            foreach (var technique in AvailableTechniques.Values)
            {
                Influence.PurifyInfluenceList(technique.Influences, this, Applier.Technique, technique.ID);
            }
        }

        private void RebuildSections()
        {
            if (Capital != null && (Session.MainGame.mainGameScreen.LoadScenarioInInitialization || Session.Current.Scenario.Date.Day == 1 || SectionCount == 0))
            {
                if (Session.MainGame.mainGameScreen.LoadScenarioInInitialization || (Session.Current.Scenario.Date.Month % 3 == 1))
                {
                    ClearSections();

                    // ToList浅拷贝防止修改原建筑列表
                    BuildSectionByArchitectureList(Architectures.ToList());
                    foreach (var section in Sections)
                    {
                        section.RefreshSectionName();
                    }
                }

                SetSectionAIDetail();
                SetSectionAIDetailPinAtPlayer();
            }
        }

        public void RemoveArchitecture(Architecture architecture)
        {
            this.Architectures.Remove(architecture);
            architecture.BelongedFaction = null;
        }

        public void RemoveArchitectureKnownData(Architecture a)
        {
            foreach (Point point in a.ArchitectureArea.Area)
            {
                this.RemoveKnownAreaData(point, InformationLevel.Full);
            }
            foreach (Point point in a.ViewArea.Area)
            {
                if (!Session.Current.Scenario.PositionOutOfRange(point))
                {
                    this.RemoveKnownAreaData(point, InformationLevel.High);
                }
            }
            if (a.Kind.HasLongView)
            {
                foreach (Point point in a.LongViewArea.Area)
                {
                    if (!Session.Current.Scenario.PositionOutOfRange(point))
                    {
                        this.RemoveKnownAreaData(point, InformationLevel.Medium);
                    }
                }
            }
        }

        public void RemoveArchitectureMilitaries(Architecture architecture)
        {
            foreach (var military in architecture.Militaries)
            {
                RemoveMilitary(military);
            }
        }

        public void RemoveInformation(Information information)
        {
            Informations.Remove(information);
            information.BelongedFaction = null;
        }

        public void RemoveLegion(Legion legion)
        {
            Legions.Remove(legion);
            legion.BelongedFaction = null;
        }

        public void RemoveMilitary(Military military)
        {
            Militaries.Remove(military);
            /*if (this.militaryKindCounts.ContainsKey(military.Kind))
            {
                this.militaryKindCounts[military.Kind]--;
            }*/
            military.BelongedFaction = null;
        }

        /*
        public void MorphMilitary(MilitaryKind before, MilitaryKind after)
        {
            if (this.militaryKindCounts.ContainsKey(before))
            {
                this.militaryKindCounts[before]--;
            }
            if (this.militaryKindCounts.ContainsKey(after))
            {
                this.militaryKindCounts[after]++;
            }
            else
            {
                this.militaryKindCounts[after] = 1;
            }
        }
        */
        public void RemovePositionInformation(Point position, InformationLevel level)
        {
            if (!Session.Current.Scenario.PositionOutOfRange(position))
            {
                RemoveKnownAreaData(position, level);
            }
        }

        public void RemoveRouteway(Routeway routeway)
        {
            Routeways.Remove(routeway);
            Session.Current.Scenario.Routeways.Remove(routeway.ID);
            routeway.BelongedFaction = null;
        }

        public void RemoveSection(Section section)
        {
            Sections.Remove(section);
            section.BelongedFaction = null;
            Session.Current.Scenario.Sections.Remove(section.ID);
        }

        /// <summary>
        /// 城离开势力时从所有军区摘除：摘空的军区删除，其余军区按剩下的城刷新名字
        /// </summary>
        public void RemoveArchitectureFromSections(Architecture architecture)
        {
            foreach (var section in Sections.ToList())
            {
                if (!section.HasArchitecture(architecture)) continue;

                section.RemoveArchitecture(architecture);
                if (section.ArchitectureCount == 0)
                {
                    RemoveEmptySection(section);
                }
                else
                {
                    section.RefreshSectionName();
                }
            }
        }

        private void RemoveEmptySection(Section section)
        {
            RemoveSection(section);
            foreach (var other in Sections)
            {
                if (other.AIDetail?.OrientationKind == SectionOrientationKind.Section && other.OrientationSection == section)
                {
                    other.ClearOrientation();
                }
            }
        }

        /// <summary>
        /// 城归本势力后，以它为目标的军区不能再指向自己的城
        /// </summary>
        public void ClearSectionOrientationTo(Architecture architecture)
        {
            foreach (var section in Sections)
            {
                if (section.AIDetail?.OrientationKind == SectionOrientationKind.Architecture && section.OrientationArchitecture == architecture)
                {
                    section.ClearOrientation();
                }
            }
        }

        /// <summary>
        /// 修复存档里错乱的军区：摘掉已不属于本势力的城，一座城只留在一个军区，删除空军区
        /// </summary>
        public void RepairSections()
        {
            var changedSections = new List<Section>();
            foreach (var section in Sections)
            {
                if (section.Architectures.RemoveAll(x => x.BelongedFaction != this) > 0)
                {
                    changedSections.Add(section);
                }
            }

            foreach (var architecture in Architectures)
            {
                var owners = Sections.Where(x => x.HasArchitecture(architecture)).ToList();
                var keep = owners.Contains(architecture.BelongedSection) ? architecture.BelongedSection : owners.FirstOrDefault();
                foreach (var other in owners)
                {
                    if (other != keep)
                    {
                        other.Architectures.Remove(architecture);
                        changedSections.Add(other);
                    }
                }

                architecture.BelongedSection = keep;
                if (keep == null && SectionCount > 0)
                {
                    Sections[0].AddArchitecture(architecture);
                    changedSections.Add(Sections[0]);
                }
            }

            foreach (var section in Sections.ToList())
            {
                if (section.ArchitectureCount == 0)
                {
                    RemoveEmptySection(section);
                }
                else if (changedSections.Contains(section))
                {
                    section.RefreshSectionName();
                }
            }
        }

        public void RemoveTroop(Troop troop)
        {
            Troops.Remove(troop);
            troop.BelongedFaction = null;
        }

        public void RemoveTroopKnownAreaData(Troop troop)
        {
            foreach (Point point in troop.ViewArea.Area)
            {
                if (Session.Current.Scenario.PositionOutOfRange(point))
                {
                    continue;
                }
                if (point == troop.ViewArea.Centre)
                {
                    this.RemoveKnownAreaData(point, InformationLevel.Full);
                }
                else
                {
                    this.RemoveKnownAreaData(point, troop.ScoutLevel);
                }
            }
        }

        public void RemoveTroopMilitary(Troop troop)
        {
            this.RemoveMilitary(troop.Army);
        }

        public bool adjacentTo(Faction f)
        {
            if (this == f || f == null) return false;

            foreach (var i in Architectures)
            {
                if (HasArchitectureOf(i.AILandLinks, f) || HasArchitectureOf(i.AIWaterLinks, f))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool HasArchitectureOf(List<Architecture> links, Faction f)
        {
            foreach (var j in links)
            {
                if (j == null) continue;

                if (j.BelongedFaction == f) return true;

                // 中立建筑每天会把 BelongedFaction 置空，但可能仍留在势力的城池列表里，需回查列表
                if (j.BelongedFaction == null && f.Architectures.Contains(j)) return true;
            }
            return false;
        }

        public List<Faction> AdjecentFactionList
        {
            get
            {
               /* FactionList list = new FactionList();
                foreach (Faction f in this.GetAdjecentFactions())
                {
                    list.Add(f);
                }
                return list;
                */
                return GetAdjecentFactions();
            }
        }

        public List<Faction> GetAdjecentFactions()
        {
            var adjacentSet = new HashSet<Faction>();
            HashSet<Architecture> nullFactionLinks = null;

            void CollectLinks(List<Architecture> links)
            {
                foreach (var j in links)
                {
                    if (j == null) continue;
                    var owner = j.BelongedFaction;
                    if (owner != null)
                    {
                        if (owner != this) adjacentSet.Add(owner);
                    }
                    else
                    {
                        nullFactionLinks ??= new HashSet<Architecture>();
                        nullFactionLinks.Add(j);
                    }
                }
            }

            foreach (var i in Architectures)
            {
                CollectLinks(i.AILandLinks);
                CollectLinks(i.AIWaterLinks);
            }

            var result = new List<Faction>();
            foreach (var faction in Session.Current.Scenario.Factions.Values)
            {
                if (faction == this) continue;
                if (adjacentSet.Contains(faction))
                {
                    result.Add(faction);
                }
                else if (nullFactionLinks != null)
                {
                    foreach (var arch in faction.Architectures)
                    {
                        if (nullFactionLinks.Contains(arch))
                        {
                            result.Add(faction);
                            break;
                        }
                    }
                }
            }
            return result;
        }

        /// <summary>
        /// 地图上领地相接的势力，判定与势力边界线一致。adjacentTo 看的是城池间的AI路线，隔着别的势力也可能算相邻
        /// </summary>
        public List<Faction> GetBorderingFactions()
        {
            var result = new HashSet<Faction>();
            var tiles = Session.Current.Scenario.MapTileData;
            int width = tiles.GetLength(0);
            int height = tiles.GetLength(1);

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    Faction owner = tiles[x, y].OwnerArchitecture?.BelongedFaction;
                    if (owner == null) continue;

                    if (x + 1 < width) AddBorderingFaction(result, owner, tiles[x + 1, y].OwnerArchitecture?.BelongedFaction);
                    if (y + 1 < height) AddBorderingFaction(result, owner, tiles[x, y + 1].OwnerArchitecture?.BelongedFaction);
                }
            }

            return result.ToList();
        }

        /// <summary>
        /// 可劝降的势力范围：领地相接，并且有城池间的路线相连
        /// </summary>
        public List<Faction> GetPersuadableFactions()
        {
            return GetBorderingFactions().Where(adjacentTo).ToList();
        }

        private void AddBorderingFaction(HashSet<Faction> result, Faction a, Faction b)
        {
            if (b == null || a == b) return;

            if (a == this)
            {
                result.Add(b);
            }
            else if (b == this)
            {
                result.Add(a);
            }
        }

        public List<Faction> GetAdjecentHostileFactions()
        {
            var result = new List<Faction>();

            foreach (var faction in Session.Current.Scenario.Factions.Values)
            {
                if (adjacentTo(faction) && IsHostile(faction))
                {
                    result.Add(faction);
                }
            }
            return result;
        }

        private bool hasNonFriendlyFrontline
        {
            get
            {
                foreach (var i in Architectures)
                {
                    foreach (Architecture j in i.AILandLinks)
                    {
                        if (j.BelongedFaction == null || j.BelongedFaction.ID == ID) continue;

                        if (!IsFriendly(j.BelongedFaction))
                        {
                            return true;
                        }
                    }
                    foreach (Architecture j in i.AIWaterLinks)
                    {
                        if (j.BelongedFaction == null || j.BelongedFaction.ID == ID) continue;

                        if (!IsFriendly(j.BelongedFaction))
                        {
                            return true;
                        }
                    }
                }
                return false;
            }
        }

        public List<Faction> GetEncircleFactionList(Faction target, bool simulate) 
        {
            var encircleList = new List<Faction>();

            foreach (var f in Session.Current.Scenario.Factions.Values)
            {
                if (Session.Current.Scenario.IsPlayer(f)) continue; // TODO let player choose whether to enter
                if (f.Leader.Status == PersonStatus.Captive) continue;
                if ((f != target) && (f.Leader.StrategyTendency != PersonStrategyTendency.维持现状 || Session.GlobalVariables.IgnoreStrategyTendency) && !f.IsAlien)
                {
                    if (((Session.Current.Scenario.GetDiplomaticRelation(target.ID, f.ID) +
                        Person.GetIdealOffset(target.Leader, f.Leader) * 1.5) < 0
                        && (GameObject.GetChance(60 - Math.Min(60, target.Leader.Karma)) || simulate) && !f.IsFriendly(target) && 
                        (f.adjacentTo(target) || GameObject.GetChance(30 - Math.Min(60, target.Leader.Karma) / 2) || simulate))
                        )
                    {
                        encircleList.Add(f);
                    }
                }
            }
            var dipCfg = FactionScaleHelper.Diplomacy;
            bool isHegemonTarget = dipCfg.Enabled && target != null && target.ArchitectureCount >= dipCfg.HegemonMinArchs;
            int minSimulate = isHegemonTarget ? Math.Max(3, dipCfg.HegemonEncircleMinFactions) : 6;
            if (encircleList.Count >= 3 && (!simulate || encircleList.Count >= minSimulate))
            {
                return encircleList;
            }
            else
            {
                return null;
            }
        }

        public void CheckEncircleDiplomatic(Faction target)
        {
            var encircleList = GetEncircleFactionList(target, false);

            if (encircleList == null || encircleList.Count == 0) return;

            var dipCfg = FactionScaleHelper.Diplomacy;
            bool isHegemonTarget = dipCfg.Enabled && target != null && target.ArchitectureCount >= dipCfg.HegemonMinArchs;
            int truceDays = isHegemonTarget ? Math.Max(180, dipCfg.EncircleCoalitionTruceDays) : 180;
            int relBoost = isHegemonTarget ? Math.Max(0, dipCfg.EncircleCoalitionRelationBoost) : 0;

            Session.MainGame?.mainGameScreen?.xianshishijiantupian(this.Leader, this.Leader.Name, TextMessageKind.EncircleDiplomaticRelation, "EncircleDiplomaticRelation", "EncircleDiplomaticRelation.jpg", "EncircleDiplomaticRelation", target.Name, true);
            for (int idxA = 0; idxA < encircleList.Count; idxA++)
            {
                var i = encircleList[idxA];
                for (int idxB = idxA + 1; idxB < encircleList.Count; idxB++)
                {
                    var j = encircleList[idxB];
                    if (Session.Current.Scenario.GetDiplomaticRelationTruce(i.ID, j.ID) < truceDays)
                    {
                        Session.Current.Scenario.SetDiplomaticRelationTruce(i.ID, j.ID, truceDays);
                    }
                    if (Session.Current.Scenario.TryGetDiplomaticRelation(i.ID, j.ID, out var pairRel))
                    {
                        // 包围网不仅暂时停战，还拉近参与诸侯彼此关系并挂钩联合讨伐目标，让合纵真正具备多路协同攻击力
                        bool hateEachOther = i.Leader != null && j.Leader != null && (i.Leader.Hates(j.Leader) || j.Leader.Hates(i.Leader));
                        if (relBoost > 0 && !hateEachOther && pairRel.Relation < 200)
                        {
                            pairRel.Relation = Math.Min(200, pairRel.Relation + relBoost);
                        }
                        if (isHegemonTarget && !pairRel.HasJointCampaign && (i.adjacentTo(target) || j.adjacentTo(target)))
                        {
                            pairRel.JointCampaignTargetFactionID = target.ID;
                            pairRel.JointCampaignMonths = Math.Max(pairRel.JointCampaignMonths, 6);
                        }
                    }
                }
                target.Leader.AdjustRelation(i.Leader, -12f, -4);
                i.Leader.AdjustRelation(target.Leader, -3f, -1);
                i.RefreshMainEnemyFaction();
            }

            if (isHegemonTarget)
            {
                string members = string.Join("、", encircleList.Take(4).Select(x => x.Name)) + (encircleList.Count > 4 ? $"等{encircleList.Count}国" : "");
                string msg = $"【反霸包围】{members}响应传檄，暂息干戈、同心讨伐{target.Name}！";
                Session.Current.Scenario.YearTable.addTableEntry(Session.Current.Scenario.Date, encircleList, msg, global: true);
            }
        }

        public void Encircle(Architecture encircler, Faction toEncircle)
        {
            var dipCfg = FactionScaleHelper.Diplomacy;
            bool isTargetPlayer = toEncircle != null && Session.Current.Scenario.IsPlayer(toEncircle);
            bool againstHegemon = dipCfg.Enabled && toEncircle != null && toEncircle.ArchitectureCount >= dipCfg.HegemonMinArchs
                && encircler?.BelongedFaction != null
                && (encircler.BelongedFaction.ArchitectureCount < dipCfg.HegemonMinArchs || isTargetPlayer);
            int fee = againstHegemon
                ? Math.Min(DiplomacyEvaluator.DenounceFee, Math.Max(15000, isTargetPlayer ? dipCfg.EncirclePlayerMinFund : dipCfg.SmallEncircleMinFund))
                : DiplomacyEvaluator.DenounceFee;

            if (encircler == null || encircler.Fund < fee) return;
            encircler.Fund -= fee;

            Session.MainGame?.mainGameScreen?.xianshishijiantupian(Session.Current.Scenario.NeutralPerson, encircler.BelongedFaction.Leader.Name, "DenounceDiplomaticRelation", "DenounceDiplomaticRelation.jpg", "DenounceDiplomaticRelation", toEncircle.Name, true);

            int relation = Session.Current.Scenario.GetDiplomaticRelation(ID, toEncircle.ID);

            int relationOffset = relation > -Session.GlobalVariables.FriendlyDiplomacyThreshold ? -100 : -50;
            Session.Current.Scenario.ChangeDiplomaticRelation(ID, toEncircle.ID, relationOffset);
            toEncircle.Leader.AdjustRelation(Leader, -18f, -6);
            Leader.AdjustRelation(toEncircle.Leader, -6f, -2);

            //处理所有势力和被声讨方的关系
            int relationThreshold = Session.GlobalVariables.FriendlyDiplomacyThreshold / 2;
            foreach (var diplomaticRelation in toEncircle.GetDiplomaticRelations())
            {
                // 声讨方与被声讨方的关系上面已经扣过
                if (diplomaticRelation.GetTheOtherFactionID(toEncircle.ID) == ID) continue;

                if (diplomaticRelation.Relation < relationThreshold)
                {
                    diplomaticRelation.Relation -= 100;
                }
            }
            //加入包围圈判定
            Session.Current.Scenario.AddDiplomacyRecord(this, toEncircle, "Denounce",
                $"{this.Name}传檄天下声讨{toEncircle.Name}，各方关系剧烈动荡。");
            this.CheckEncircleDiplomatic(toEncircle);
        }

        private List<DiplomaticRelation> GetDiplomaticRelations()
        {
            var result = Session.Current.Scenario.GetDiplomaticRelationListByFactionID(ID);

            return result;
        }

        private void ResetFriendlyDiplomaticRelations()
        {
            // 本方法内势力不会增减，关系列表只取一次
            var diplomaticRelations = GetDiplomaticRelations();

            if (!IsAlien)
            {
                int relationThreshold = Session.GlobalVariables.FriendlyDiplomacyThreshold;
                foreach (var relation in diplomaticRelations)
                {
                    var opposite = relation.GetDiplomaticFaction(ID);

                    if (opposite != null && relation.Relation >= -relationThreshold && opposite.IsAlien)
                    {
                        relation.Relation -= 15; 
                    }
                }
            }
            

            if (Session.Current.Scenario.IsPlayer(this)) return;

            //bool relationBroken = false;

            if (Session.GlobalVariables.PinPointAtPlayer)
            {
                foreach (var i in diplomaticRelations)
                {
                    Faction opposite = i.GetDiplomaticFaction(ID);
                    if (i.Relation >= -Session.GlobalVariables.FriendlyDiplomacyThreshold && !this.IsFriendly(opposite) &&
                        Session.Current.Scenario.IsPlayer(opposite))
                    {
                        i.Relation -= 15; //focus到玩家的时候，每月降低15点友好度
                    }
                }
            }

            if ((this.Leader.StrategyTendency != PersonStrategyTendency.维持现状))
            {
                // Break Relations（仅针对主动缔结中的军事同盟）
                // 非同盟的接壤势力：数量与实力总和
                int nonFriendlyCount = 0;
                int totalPower = 0;
                var nearbyFactions = GetAdjecentFactions();

                foreach (var faction in nearbyFactions)
                {
                    if (!Session.Current.Scenario.TryGetDiplomaticRelation(ID, faction.ID, out var rel) || !rel.IsAlliance)
                    {
                        nonFriendlyCount++;
                        totalPower += faction.Power;
                    }
                }

                Faction toBreak = null;
                int power = int.MaxValue;

                foreach (var faction in nearbyFactions)
                {
                    if (!Session.Current.Scenario.TryGetDiplomaticRelation(ID, faction.ID, out var nearbyRelation)) continue;
                    if (!nearbyRelation.IsAlliance || nearbyRelation.Truce > 0) continue;

                    int unAmbition = 4 - Leader.Ambition;
                    if (nonFriendlyCount == 0 && faction.Power < Power)
                    {
                        if (faction.Power < power)
                        {
                            power = faction.Power;
                            toBreak = faction;
                        }
                    }
                    else if (!nearbyRelation.HasMarriage && !nearbyRelation.HasHostage
                            && Power > totalPower * ((unAmbition * unAmbition + (Leader.Calmness - Leader.Braveness) / 4) * 0.2 + 0.6))
                    {
                        float ratio = (float)Power / Math.Max(1, faction.Power);
                        if (GameObject.GetChance((int)((ratio - 1) * Leader.Ambition * 10)) && faction.Power < power)
                        {
                            power = faction.Power;
                            toBreak = faction;
                        }
                    }
                }

                if (toBreak != null)
                {
                    if (Session.Current.Scenario.TryGetDiplomaticRelation(ID, toBreak.ID, out var brokenRelation))
                    {
                        DiplomacyEvaluator.BreakAlliance(this, brokenRelation);
                    }

                    //AI宣布主动解盟
                    Session.MainGame.mainGameScreen.xianshishijiantupian(toBreak.Leader, this.Leader.Name, TextMessageKind.ResetDiplomaticRelation, "ResetDiplomaticRelation", "ResetDiplomaticRelation.jpg", "ResetDiplomaticRelation", toBreak.LeaderName, true);
                }
                else if (nearbyFactions.Count > 0)
                {
                    // 打破非盟和平条约（互不侵犯/军事通行/藩属）造成的扩张停滞，尤其是大势力志在统一时绝不甘心四面受约
                    bool hasNonPeacefulNeighbor = false;
                    foreach (var nf in nearbyFactions)
                    {
                        if (!this.IsFriendly(nf))
                        {
                            hasNonPeacefulNeighbor = true;
                            break;
                        }
                    }
                    bool hasEmptyBorder = Architectures.Any(a => a != null && !a.Abandoned && a.noFactionFrontline);
                    bool boxedInByTreaties = !hasNonPeacefulNeighbor && !hasEmptyBorder;
                    bool strongUnifier = ArchitectureCount >= 8 && !this.IsUnderAttack();

                    if (boxedInByTreaties || strongUnifier)
                    {
                        DiplomaticRelation treatyToClear = null;
                        int bestClearPriority = int.MaxValue;
                        int bestTargetPower = int.MaxValue;

                        foreach (var faction in nearbyFactions)
                        {
                            if (!Session.Current.Scenario.TryGetDiplomaticRelation(ID, faction.ID, out var rel)) continue;
                            if (rel.IsAlliance || rel.Truce > 0 || rel.HasHostage) continue;
                            if (!rel.IsPeaceTreatyActive) continue;
                            if (!boxedInByTreaties && rel.HasMarriage) continue;

                            bool isOwnVassal = rel.HasVassal && rel.VassalFactionID == faction.ID;
                            // 仅在被和平条约完全堵死，或强劲大势力实力压倒性领先（志在统一）时才清理挡路条约
                            bool canClear = boxedInByTreaties
                                ? (faction.Power < Power || ArchitectureCount >= 8)
                                : (Power >= faction.Power * 2.0 && (!isOwnVassal || ArchitectureCount >= 12));
                            if (!canClear) continue;

                            int clearPriority = rel.IsMilitaryPassage ? 1
                                : (rel.IsNonAggression ? 2
                                    : (isOwnVassal ? 3 : 99));
                            if (clearPriority >= 99) continue;

                            if (clearPriority < bestClearPriority || (clearPriority == bestClearPriority && faction.Power < bestTargetPower))
                            {
                                bestClearPriority = clearPriority;
                                bestTargetPower = faction.Power;
                                treatyToClear = rel;
                            }
                        }

                        if (treatyToClear != null)
                        {
                            int clearChance = boxedInByTreaties
                                ? 65
                                : Math.Clamp((Leader.Ambition + 1) * 5 + (ArchitectureCount >= 14 ? 10 : 0), 8, 30);
                            if (GameObject.GetChance(clearChance))
                            {
                                if (treatyToClear.IsMilitaryPassage)
                                {
                                    DiplomacyTreatyHelper.ExecuteCancelPassage(this, treatyToClear);
                                }
                                else if (treatyToClear.IsNonAggression)
                                {
                                    DiplomacyTreatyHelper.ExecuteCancelNonAggression(this, treatyToClear);
                                }
                                else if (treatyToClear.HasVassal && treatyToClear.VassalFactionID != ID)
                                {
                                    DiplomacyTreatyHelper.ExecuteCancelVassal(this, treatyToClear);
                                }
                            }
                        }
                    }
                }

                // Randomly alter relations & border rivalry friction
                var adjacentSet = new HashSet<Faction>(nearbyFactions);
                foreach (var rel in diplomaticRelations)
                {
                    Faction opposite = rel.GetDiplomaticFaction(this.ID);
                    if (opposite != null)
                    {
                        // 同盟的关系不随机变动，免得悄悄散伙
                        if (rel.IsAlliance) continue;
                        if (rel.Truce > 0)
                        {
                            rel.Relation += 2;
                        }
                        rel.Relation += (int)(Person.GetIdealAttraction(opposite.Leader, this.Leader) * (GameObject.Random(100) / 1000.0f + 0.1f) / (Math.Abs(rel.Relation) / 10.0f + 1));

                        // 接壤且无和平条约时，强权争霸或强势扩张自然制造边疆摩擦，避免全图长期停在友好/中立僵局
                        if (!rel.IsPeaceTreatyActive && !opposite.IsAlien && adjacentSet.Contains(opposite))
                        {
                            if (this.ArchitectureCount >= 8 && opposite.ArchitectureCount >= 8 && rel.Relation > -120)
                            {
                                rel.Relation -= 4 + GameObject.Random(5);
                            }
                            else if (this.Power >= opposite.Power * 1.5 && this.Leader.Ambition >= 2 && rel.Relation > -60 && rel.Relation <= 120)
                            {
                                rel.Relation -= 2 + Leader.Ambition;
                            }
                        }
                    }
                }

                    /*
                    int minTroop = int.MaxValue;
                    DiplomaticRelation minTroopFactionRelation = null;
                    Faction minTroopFactionopposite = null;

                    foreach (DiplomaticRelation i in GetDiplomaticRelations())
                    {
                        Faction opposite = i.GetDiplomaticFaction(this.ID);
                        //if (i.Relation < 300) continue; 
                        if (!this.adjacentTo(opposite)) continue;    //不接壤的AI不主动改变关系值
                        if (GameObject.GetChance((int)((double)this.armyScale / opposite.ArmyScale * ((int)this.Leader.Ambition + 1) * 20))
                            && i.Relation < Session.GlobalVariables.FriendlyDiplomacyThreshold)
                        {
                            i.Relation -= (7 + (int)Random(15)); //根据总兵力情况每月随机减少
                            i.Relation -= (Person.GetIdealOffset(this.Leader, opposite.Leader)) / 10;
                            relationBroken = true;
                            break;
                        }
                        //增加关系300以上，随机一个降低数值后主动解盟的情况
                        if (GameObject.GetChance((int)(Person.GetIdealOffset(this.Leader, opposite.Leader) / 3)) && i.Relation >= 300)
                        {
                            i.Relation -= (7 + (int)Random(15));
                            i.Relation -= (Person.GetIdealOffset(this.Leader, opposite.Leader)) / 10;
                            relationBroken = true;
                            if (i.Relation < Session.GlobalVariables.FriendlyDiplomacyThreshold)
                            {
                                //显示联盟破裂画面
                                Session.MainGame.mainGameScreen.xianshishijiantupian(this.Leader, this.Leader.Name, TextMessageKind.BreakDiplomaticRelation, "BreakDiplomaticRelation", "BreakDiplomaticRelation.jpg", "BreakDiplomaticRelation", opposite.Leader.Name, true);
                            }
                            break;
                        }

                        if (!this.hasNonFriendlyFrontline)
                        {
                            if (opposite.ArmyScale < minTroop)
                            {
                                minTroop = opposite.ArmyScale;
                                minTroopFactionRelation = i;
                                minTroopFactionopposite = i.GetDiplomaticFaction(this.ID);
                            }
                        }
                    }
                    if (minTroopFactionRelation != null && !relationBroken)
                    {
                        minTroopFactionRelation.Relation = 0;
                        //AI宣布主动解盟
                        Session.MainGame.mainGameScreen.xianshishijiantupian(this.Leader, this.Leader.Name, TextMessageKind.ResetDiplomaticRelation, "ResetDiplomaticRelation", "ResetDiplomaticRelation.jpg", "ResetDiplomaticRelation", minTroopFactionopposite.LeaderName, true);
                    }
                    */
                }
        }

        public bool RoutewayPathAvail(Point start, Point end, bool hasEnd)
        {
            bool result = this.RoutewayPathBuilder.GetPath(start, end, hasEnd);
            return result;
        }

        private int RoutewayPathBuilder_OnGetCost(Point position, out float consumptionRate)
        {
            consumptionRate = 0f;
            if (!Session.Current.Scenario.PositionOutOfRange(position))
            {
                if (Session.Current.Scenario.GetArchitectureByPositionNoCheck(position) != null)
                {
                    return 0x3e8;
                }
                if (this.RoutewayPathBuilder.MultipleWaterCost && !Session.Current.Scenario.IsWaterPositionRoutewayable(position))
                {
                    return 0x3e8;
                }
                TerrainDetail terrainDetailByPositionNoCheck = Session.Current.Scenario.GetTerrainDetailByPositionNoCheck(position);
                if (terrainDetailByPositionNoCheck != null)
                {
                    consumptionRate = terrainDetailByPositionNoCheck.RoutewayConsumptionRate;
                    int routewayBuildWorkCost = terrainDetailByPositionNoCheck.RoutewayBuildWorkCost;
                    int routewayWorkForce = this.RoutewayWorkForce;
                    if (this.RoutewayPathBuilder.MultipleWaterCost && (terrainDetailByPositionNoCheck.ID == 6))
                    {
                        routewayBuildWorkCost = this.RoutewayWorkForce;
                    }
                    return ((routewayBuildWorkCost <= routewayWorkForce) ? routewayBuildWorkCost : 0x3e8);
                }
            }
            return 0x3e8;
        }

        private int RoutewayPathBuilder_OnGetPenalizedCost(Point position)
        {
            var architectures = Session.Current.Scenario.GetHighViewingArchitecturesByPosition(position);

            foreach (var architecture in architectures)
            {
                if (architecture.BelongedFaction != null && !IsFriendly(architecture.BelongedFaction))
                {
                    return RoutewayWorkForce / 2;
                }
            }
            return 0;
        }

        public bool Run()
        {
            if (!PreUserControlFinished)
            {
                this.Develop();
                PreUserControlFinished = true;
            }
            if (this.Controlling || this.Passed)
            {
                return this.Passed;
            }
            if (Session.Current.Scenario.IsPlayer(this))
            {
                if (this.WantControl)
                {
                    if (!Session.Current.Scenario.Threading)
                    {
                        if (!this.AIFinished)
                        {
                            /*thread = new Thread(new ThreadStart(this.PlayerAI));
                            thread.Start();
                            thread.Join();
                            thread = null;*/
                            this.PlayerAI();
                            return false;
                        }
                        this.Controlling = true;
                        eventManager.Publish(new GetControlEvent(this));

                        return false;
                    }
                    return false;
                }
                if (!Session.Current.Scenario.Threading)
                {
                    if (!this.AIFinished)
                    {
                        /*thread = new Thread(new ThreadStart(this.PlayerAI));
                            thread.Start();
                            thread.Join();
                            thread = null;*/
                        this.PlayerAI();
                        return false;
                    }
                    this.Passed = true;
                    return true;
                }
                return false;
            }

            if (!this.AIFinished)
            {
                /*thread = new Thread(new ThreadStart(this.AI));
                        thread.Start();
                        thread.Join();
                        thread = null;*/
                this.AI();
                return false;
            }
            this.Passed = true;
            return true;
        }

        public void SaveTechniquePointForFacility(int value)
        {
            var credit = Math.Min(value, TechniquePoint);

            TechniquePoint -= credit;
            TechniquePointForFacility += credit;
        }

        public void SaveTechniquePointForTechnique(int value)
        {
            var credit = Math.Min(value, TechniquePoint);

            TechniquePoint -= credit;
            TechniquePointForTechnique += credit;
        }

        public void SeasonEvent()
        {
            this.RefrehCreatePersonTimes();
            this.shizheshengguan();
        }

        private void RefrehCreatePersonTimes()
        {
            if (Session.Current.Scenario.Date.Day <= Session.Current.Scenario.Parameters.DayInTurn)
            {
                this.ZhaoxianFailureCount = 0;
            }
        }

        public bool BecomeEmperorLegallyAvail()  //可以禅位
        {
            if (this.IsAlien || !Session.Current.Scenario.youhuangdi())
            {
                return false;
            }
            if (this.guanjue != Session.Current.Scenario.GameCommonData.AllOfficialTitleKinds.Count - 2)  //不是王
            {
                return false;
            }
            if (this.Capital.Fund < 100000)
            {
                return false;
            }

            if (Session.Current.Scenario.GameCommonData.AllOfficialTitleKinds.TryGetValue(guanjue + 1, out var officialTitleKind))
            {
                if (HasEmperor() && chaotinggongxiandu >= officialTitleKind.RequiredContribution && chengchigeshu() >= officialTitleKind.RequiredArchitecture)
                {
                    return true;
                }
            }
            
            return false;
        }


        public bool SelfBecomeEmperorAvail()  //可以称帝
        {
            if (this.guanjue != Session.Current.Scenario.GameCommonData.AllOfficialTitleKinds.Count - 2)  //不是王
            {
                return false;
            }
            if (this.Capital.Fund < 100000)
            {
                return false;
            }

            if (!Session.Current.Scenario.GameCommonData.AllOfficialTitleKinds.TryGetValue(guanjue + 1, out var officialTitleKind)) return false;

            if (this.IsAlien)
            {
                return chengchigeshu() >= officialTitleKind.RequiredArchitecture;
            }
            else
            {
                if (Session.Current.Scenario.youhuangdi())
                {
                    return !HasEmperor() && chaotinggongxiandu >= officialTitleKind.RequiredContribution && chengchigeshu() >= officialTitleKind.RequiredArchitecture;
                }
                else
                {
                    return chengchigeshu() >= officialTitleKind.RequiredArchitecture;
                }
            }
        }

        private void AIBecomeEmperor()
        {
            var allOfficialTitleKinds = Session.Current.Scenario.GameCommonData.AllOfficialTitleKinds;
            var officialTitleKindCount = allOfficialTitleKinds.Count;

            if (guanjue != officialTitleKindCount - 2)  //不是王
            {
                return;
            }
            if (this.Capital == null || this.Capital.Fund < 100000)
            {
                return;
            }

            if (!allOfficialTitleKinds.TryGetValue(guanjue + 1, out var officialTitleKind)) return;

            if (Session.Current.Scenario.youhuangdi())
            {
                if (this.IsAlien && this.chengchigeshu() >= officialTitleKind.RequiredArchitecture)
                {
                    this.SelfBecomeEmperor();
                }
                else if (!this.IsAlien && this.chaotinggongxiandu >= officialTitleKind.RequiredContribution && this.chengchigeshu() >= officialTitleKind.RequiredArchitecture)
                {
                    if (this.HasEmperor())
                    {
                        foreach (var f in Session.Current.Scenario.Factions.Values)
                        {
                            if (f == this) continue;
                            if (f.guanjue == officialTitleKindCount - 1) continue;
                            if (GameObject.Random((int)(((int)this.Leader.Ambition + 1) * 2 * (this.ArchitectureCount / (double)f.ArchitectureCount))) == 0)
                            {
                                return;
                            }
                        }
                        this.BecomeEmperorLegally();
                    }
                    else if (this.Leader.ValuationOnGovernment == PersonValuationOnGovernment.无视 ||
                        (this.Leader.ValuationOnGovernment == PersonValuationOnGovernment.普通 && GameObject.GetChance(5)))
                    {
                        /*Faction owningEmperor = null;
                        foreach (Faction f in Session.Current.Scenario.Factions.GameObjects)
                        {
                            if (f.HasEmperor())
                            {
                                owningEmperor = f;
                                break;
                            }
                        }*/
                        if (GameObject.Random((int)((5 - (int)this.Leader.Ambition) * 100 / (double)this.ArchitectureCount)) == 0)
                        {
                            this.SelfBecomeEmperor();
                        }
                    }
                }
            }
            else
            {
                if (this.IsAlien && this.chengchigeshu() >= officialTitleKind.RequiredArchitecture)
                {
                    this.SelfBecomeEmperor();
                }
                else if (!this.IsAlien && this.chengchigeshu() >= officialTitleKind.RequiredArchitecture)
                {
                    this.SelfBecomeEmperor();
                }
            }

        }

        public void BecomeEmperorLegally()
        {
            this.guanjue++;
            var person = Session.Current.Scenario.AllPersons.GetValueOrDefault(7000);
            Session.Current.Scenario.YearTable.addBecomeEmperorLegallyEntry(Session.Current.Scenario.Date, person, this);

            var officialTitleKindName = "";
            if (Session.Current.Scenario.GameCommonData.AllOfficialTitleKinds.TryGetValue(guanjue, out var officialTitleKind))
            {
                officialTitleKindName = officialTitleKind.Name;
            }

            Session.MainGame.mainGameScreen.xianshishijiantupian(person, LeaderName, TextMessageKind.BecomeEmperorLegally, "BecomeEmperorLegally", "shanwei.jpg", "", officialTitleKindName, true);
            Session.MainGame.mainGameScreen.xiejinxingjilu("BecomeEmperorLegally", LeaderName, officialTitleKindName, Leader.Position);
            this.Capital.DecreaseFund(100000);

            ExtensionInterface.call("BecomeEmperorLegally", new Object[] { Session.Current.Scenario, this });
            Session.Current.Scenario.BecomeNoEmperor();
        }

        /// <summary>
        /// 是否拥立皇帝
        /// </summary>
        /// <returns></returns>
        public bool HasEmperor()
        {
            foreach (var architecture in Architectures)
            {
                if (architecture.huangdisuozai) return true;
            }

            return false;
        }



        private void shizheshengguan()
        {
            var allOfficialTitleKinds = Session.Current.Scenario.GameCommonData.AllOfficialTitleKinds;

            if (this.guanjue >= allOfficialTitleKinds.Count - 2)  //已经是王或者皇帝
            {
                return;
            }

            if (!allOfficialTitleKinds.TryGetValue(guanjue + 1, out var officialTitleKind)) return;

            if (Session.Current.Scenario.youhuangdi())
            {
                if (this.IsAlien && this.chengchigeshu() >= officialTitleKind.RequiredArchitecture)
                {
                    this.SelfAdvancement();
                }
                else if (!this.IsAlien && this.chaotinggongxiandu >= officialTitleKind.RequiredContribution && this.chengchigeshu() >= officialTitleKind.RequiredArchitecture)
                {
                    this.Advancement();
                }
            }
            else
            {
                if (this.IsAlien && this.chengchigeshu() >= officialTitleKind.RequiredArchitecture)
                {
                    this.SelfAdvancement();
                }
                else if (!this.IsAlien && this.chengchigeshu() >= officialTitleKind.RequiredArchitecture)
                {
                    this.SelfAdvancement();
                }
            }



        }

        public void SelfBecomeEmperor()
        {
            this.guanjue++;
            Session.Current.Scenario.YearTable.addSelfBecomeEmperorEntry(Session.Current.Scenario.Date, this);

            var officialTitleKindName = "";
            if (Session.Current.Scenario.GameCommonData.AllOfficialTitleKinds.TryGetValue(guanjue, out var officialTitleKind))
            {
                officialTitleKindName = officialTitleKind.Name;
            }

            Session.MainGame.mainGameScreen.xianshishijiantupian(Leader, LeaderName, TextMessageKind.BecomeEmperorIllegally, "Zili", "BecomeEmperor.jpg", "", officialTitleKindName, true);
            Session.MainGame.mainGameScreen.xiejinxingjilu("Zili", LeaderName, officialTitleKindName, Leader.Position);
            this.Capital.DecreaseFund(100000);
            if (!Session.Current.Scenario.youhuangdi() || this.IsAlien)
            {
                return;
            }
            else
            {
                this.DoSelfBecomeEmperorInfluence();
            }
            ExtensionInterface.call("SelfBecomeEmperor", new Object[] { Session.Current.Scenario, this });
        }

        private void DoSelfBecomeEmperorInfluence()
        {
            foreach (var a in Architectures)
            {
                a.Morale = (int)(a.Morale * 0.9f);
            }

            foreach (Person person in this.Persons)
            {
                if (person == this.Leader)
                {
                    continue;
                }

                switch (person.ValuationOnGovernment)
                {
                    case PersonValuationOnGovernment.无视:
                        break;
                    case PersonValuationOnGovernment.普通:
                        person.TempLoyaltyChange = -10;
                        break;
                    case PersonValuationOnGovernment.重视:
                        person.TempLoyaltyChange = -60;
                        break;
                    default:
                        continue;

                }
            }
            Session.MainGame.mainGameScreen.xianshishijiantupian(this.Leader, "", TextMessageKind.SelfBecomeInfluenceConsequence, "SelfBecomeEmperorInfluence", "", "", true);
        }


        private void Advancement()
        {
            this.guanjue++;

            if (!Session.Current.Scenario.GameCommonData.AllOfficialTitleKinds.TryGetValue(guanjue, out var officialTitleKind)) return;

            var person = Session.Current.Scenario.AllPersons.GetValueOrDefault(7000);

            if (Session.Current.Scenario.IsPlayer(this) || officialTitleKind.ShowDialog)
            {
                Session.MainGame.mainGameScreen.xianshishijiantupian(person, this.LeaderName, TextMessageKind.RiseEmperorClass, "shengguan", "shengguan.jpg", "",
                   officialTitleKind.Name, true);
                Session.MainGame.mainGameScreen.xiejinxingjilu("shengguan", this.LeaderName,
                    officialTitleKind.Name, this.Leader.Position);
            }

            Session.Current.Scenario.YearTable.addAdvanceGuanjueEntry(Session.Current.Scenario.Date, this, officialTitleKind);
            ExtensionInterface.call("Advancement", new Object[] { Session.Current.Scenario, this });
        }

        private void SelfAdvancement()
        {
            this.guanjue++;

            if (!Session.Current.Scenario.GameCommonData.AllOfficialTitleKinds.TryGetValue(guanjue, out var officialTitleKind)) return;

            if (Session.Current.Scenario.IsPlayer(this) || officialTitleKind.ShowDialog)
            {
                Session.MainGame.mainGameScreen.xianshishijiantupian(Leader, LeaderName, TextMessageKind.SelfRiseEmperorClass, "Zili", "", "", officialTitleKind.Name, true);
                Session.MainGame.mainGameScreen.xiejinxingjilu("Zili", LeaderName, officialTitleKind.Name, Leader.Position);
            }
            Session.Current.Scenario.YearTable.addSelfAdvanceGuanjueEntry(Session.Current.Scenario.Date, this, officialTitleKind);
            ExtensionInterface.call("SelfAdvancement", new Object[] { Session.Current.Scenario, this });
        }

        public int CityCount
        {
            get
            {
                return chengchigeshu();
            }
        }

        public int chengchigeshu()
        {
            int num = 0;
            foreach (var architecture in Architectures)
            {
                if (architecture.Kind.CountToMerit)
                {
                    num++;
                }
            }
            return num;
        }

        public string guanjuezifuchuan
        {
            get
            {
                if (Session.Current.Scenario.GameCommonData.AllOfficialTitleKinds.TryGetValue(guanjue, out var officialTitleKind))
                {
                    return officialTitleKind.Name;
                }
                else
                {
                    return "";
                }
            }
        }

        public int shengwangshangxian
        {
            get
            {
                if (Session.Current.Scenario.GameCommonData.AllOfficialTitleKinds.TryGetValue(guanjue, out var officialTitleKind))
                {
                    return officialTitleKind.ReputationCap;
                }
                else
                {
                    return int.MaxValue;
                }
            }

        }
        public int shengguanxuyaogongxiandu
        {
            get
            {
                if (IsAlien || !Session.Current.Scenario.youhuangdi()) return 0;

                var allOfficialTitleKinds = Session.Current.Scenario.GameCommonData.AllOfficialTitleKinds;

                if (guanjue >= allOfficialTitleKinds.Count - 1) return 0;
                
                if (allOfficialTitleKinds.TryGetValue(guanjue + 1, out var officialTitleKind)) return officialTitleKind.RequiredContribution;
                
                return 0;
            }

        }
        public int shengguanxuyaochengchi
        {
            get
            {
                var allOfficialTitleKinds = Session.Current.Scenario.GameCommonData.AllOfficialTitleKinds;

                if (guanjue >= allOfficialTitleKinds.Count - 1) return 0;

                if (allOfficialTitleKinds.TryGetValue(guanjue + 1, out var officialTitleKind)) return officialTitleKind.RequiredArchitecture;
                
                return 0;
            }

        }

        public Architecture SelectNewCapital()
        {
            Architecture best = null;
            long bestScore = long.MinValue;

            foreach (var architecture2 in Architectures)
            {
                if (architecture2 != null && architecture2 != Capital && architecture2.BelongedFaction == this)
                {
                    long score = EvaluateCapitalScore(architecture2);
                    if (best == null || score >= bestScore)
                    {
                        best = architecture2;
                        bestScore = score;
                    }
                }
            }
            return best;
        }

        /// <summary>
        /// 从本势力实际拥有的城池中挑选一个合法都城（不依赖视野或人物缓存，可用于读档和异常兜底）
        /// </summary>
        internal Architecture SelectValidCapitalFallback(Architecture exclude = null)
        {
            Architecture best = null;
            long bestScore = long.MinValue;
            Person factionLeader = leader;
            if (factionLeader == null && LeaderID >= 0)
            {
                factionLeader = Session.Current?.Scenario?.AllPersons?.GetValueOrDefault(LeaderID);
            }
            Architecture leaderArch = factionLeader?.LocationArchitecture;

            foreach (var arch in Architectures)
            {
                if (arch == null || arch == exclude || arch.BelongedFaction != this) continue;
                long score = arch.Population + (long)arch.Endurance * 200;
                if (arch.huangdisuozai) score += 1_000_000;
                if (arch.KindId == 1) score += 300_000;
                if (!IsCapitalSuitableKind(arch)) score -= 5_000_000;
                if (arch == leaderArch) score += 100_000;
                if (best == null || score > bestScore)
                {
                    best = arch;
                    bestScore = score;
                }
            }
            return best;
        }

        /// <summary>
        /// 校验并静默修复无效都城（如剧本脏数据或旧存档导致 Capital 为空或已不属于本势力）
        /// </summary>
        public Architecture EnsureValidCapital(Architecture exclude = null)
        {
            if (Destroyed || Architectures.Count == 0)
            {
                if (CapitalID != -1)
                {
                    Capital = null;
                }
                return null;
            }

            var current = CapitalID >= 0 ? Session.Current?.Scenario?.Architectures?.GetValueOrDefault(CapitalID) : null;
            if (current != null && current != exclude && current.BelongedFaction == this && Architectures.Contains(current))
            {
                capital = current;
                return current;
            }

            var fallback = SelectValidCapitalFallback(exclude);
            Capital = fallback;
            return fallback;
        }

        private void SetSectionAIDetail()
        {
            var sectionAIDetails = CommonData.GetSectionNoOrientationAutoAIDetailsByConditions(allowOffensiveCampaign: true, valueRecruitment: false);

            if (sectionAIDetails.Count == 0) return;

            foreach (var section in Sections)
            {
                section.AIDetail = StaticMethods.GetRandomItem(sectionAIDetails);
            }
        }

        private void SetSectionAIDetail_OLD()
        {
            var firstSectionAIDetails = CommonData.GetSectionAIDetailsByConditions(
                SectionOrientationKind.None,
                autoRun: true,
                valueOffensiveCampaign: false,
                allowOffensiveCampaign: false,
                allowMilitaryTransfer: false,
                valueRecruitment: false);

            Faction faction;
            int num2;
            int threat;
            int num5;
            
            if (SectionCount <= 1)
            {
                num5 = (FirstSection.ArchitectureScale / 2 - FirstSection.ArchitectureCount / 2) + 1;
                if (ArmyScale < num5 * 12)
                {
                    var capitalSectionAIDetails = CommonData.GetSectionNoOrientationAutoAIDetailsByConditions(
                        allowOffensiveCampaign: false, 
                        valueRecruitment: true);

                    var sectionAIDetails = Capital.IsOK() ? capitalSectionAIDetails : firstSectionAIDetails;

                    if (sectionAIDetails.Count > 0)
                    {
                        FirstSection.AIDetail = StaticMethods.GetRandomItem(sectionAIDetails);
                    }

                    return;
                }

                if (ArmyScale < num5 * 20)
                {
                    var capitalSectionAIDetails = CommonData.GetSectionNoOrientationAutoAIDetailsByConditions(
                        allowOffensiveCampaign: true, 
                        valueRecruitment: true);

                    var sectionAIDetails = Capital.IsOK() ? capitalSectionAIDetails : firstSectionAIDetails;

                    if (sectionAIDetails.Count > 0)
                    {
                        FirstSection.AIDetail = StaticMethods.GetRandomItem(sectionAIDetails);
                    }

                    return;
                }

                if (ArmyScale >= num5 * 30)
                {
                    var capitalSectionAIDetails = CommonData.GetSectionNoOrientationAutoAIDetailsByConditions(
                        allowOffensiveCampaign: true, 
                        valueRecruitment: false);

                    if (!Capital.IsGood())
                    {
                        if (capitalSectionAIDetails.Count > 0)
                        {
                            FirstSection.AIDetail = StaticMethods.GetRandomItem(capitalSectionAIDetails);
                        }
                        return;
                    }

                    faction = null;
                    num2 = -2147483648;

                    foreach (Faction faction2 in StaticMethods.GetRandomList(Session.Current.Scenario.Factions.Values.ToList()))
                    {
                        if (faction2 != this && !IsFriendly(faction2) && faction2.Capital != null)
                        {
                            threat = GetThreat(faction2);

                            if (threat > num2 || GameObject.GetChance(20))
                            {
                                num2 = threat;
                                faction = faction2;
                            }
                        }
                    }

                    if (faction != null && FirstSection.OrientationFaction != faction)
                    {
                        var sectionAIDetails = CommonData.GetSectionAIDetailsByConditions(
                            SectionOrientationKind.Faction,
                            autoRun: true,
                            valueOffensiveCampaign: true,
                            allowOffensiveCampaign: true,
                            allowMilitaryTransfer: false,
                            valueRecruitment: true);

                        foreach (var architecture in Architectures)
                        {
                            if (!architecture.HasFactionInClose(faction, 1)) continue;

                            if (sectionAIDetails.Count > 0)
                            {
                                FirstSection.AIDetail = StaticMethods.GetRandomItem(sectionAIDetails);
                                FirstSection.OrientationFaction = faction;
                            }

                            break;
                        }
                    }

                    var list = CommonData.GetSectionAIDetailsByConditions(
                        SectionOrientationKind.State,
                        autoRun: true,
                        valueOffensiveCampaign: true,
                        allowOffensiveCampaign: true,
                        allowMilitaryTransfer: false,
                        valueRecruitment: true);

                    if (list.Count > 0)
                    {
                        FirstSection.AIDetail = StaticMethods.GetRandomItem(list);
                        FirstSection.OrientationState = Capital.LocationState.GetFactionScale(this) < 100 
                            ? Capital.LocationState
                            : Capital.LocationState.ContactStates[StaticMethods.Random(Capital.LocationState.ContactStates.Count)] as State;
                    }

                    return;
                }

                if (!Capital.IsGood())
                {
                    var capitalSectionAIDetails = CommonData.GetSectionNoOrientationAutoAIDetailsByConditions(
                        allowOffensiveCampaign: true, 
                        valueRecruitment: true);

                    if (capitalSectionAIDetails.Count > 0)
                    {
                        FirstSection.AIDetail = StaticMethods.GetRandomItem(capitalSectionAIDetails);
                    }
                    return;
                }

                faction = null;
                num2 = -2147483648;

                foreach (var faction2 in StaticMethods.GetRandomList(GetUnderZeroDiplomaticRelationFactions()))
                {
                    threat = this.GetThreat(faction2);
                    if ((threat > num2) || GameObject.GetChance(20))
                    {
                        num2 = threat;
                        faction = faction2;
                    }
                }

                if (faction != null && FirstSection.OrientationFaction != faction)
                {
                    var sectionAIDetails = CommonData.GetSectionAIDetailsByConditions(
                            SectionOrientationKind.Faction,
                            autoRun: true,
                            valueOffensiveCampaign: true,
                            allowOffensiveCampaign: true,
                            allowMilitaryTransfer: false,
                            valueRecruitment: true);

                    foreach (var architecture in Architectures)
                    {
                        if (!architecture.HasFactionInClose(faction, 1)) continue;

                        if (sectionAIDetails.Count > 0)
                        {
                            FirstSection.AIDetail = StaticMethods.GetRandomItem(sectionAIDetails);
                            FirstSection.OrientationFaction = faction;
                        }

                        break;
                    }
                }
            }
            else
            {
                int num = (this.ArmyScale / 60) - (int)this.Leader.StrategyTendency;
                if (num <= 0)
                {
                    foreach (var section in this.Sections)
                    {
                        if (section.AIDetail.OrientationKind == SectionOrientationKind.None)
                        {
                            Section section2;
                            num5 = this.FirstSection.ArchitectureScale - (this.FirstSection.ArchitectureCount / 2);
                            if (section.GetHostileScale() > 0)
                            {
                                if (section.ArmyScale > (num5 * 6))
                                {
                                    var sectionAIDetail = CommonData.GetSectionAIDetailsByConditions(
                                        SectionOrientationKind.Section,
                                        autoRun: true,
                                        valueOffensiveCampaign: false,
                                        allowOffensiveCampaign: false,
                                        allowMilitaryTransfer: true,
                                        valueRecruitment: true);

                                    foreach (var architecture in section.Architectures)
                                    {
                                        section2 = null;
                                        if (!architecture.HasOffensiveSectionInClose(out section2, 1)) continue;
                                        
                                        if (sectionAIDetail.Count > 0)
                                        {
                                            section.AIDetail = StaticMethods.GetRandomItem(sectionAIDetail);
                                            section.OrientationSection = section2;
                                        }

                                        break;
                                    }

                                    if (section.OrientationSection == null)
                                    {
                                        var capitalSectionAIDetails = CommonData.GetSectionNoOrientationAutoAIDetailsByConditions(allowOffensiveCampaign: true, valueRecruitment: true);
                                        if (capitalSectionAIDetails.Count > 0)
                                        {
                                            FirstSection.AIDetail = StaticMethods.GetRandomItem(capitalSectionAIDetails);
                                        }
                                    }
                                }
                                else
                                {
                                    var capitalSectionAIDetails = CommonData.GetSectionNoOrientationAutoAIDetailsByConditions(allowOffensiveCampaign: false, valueRecruitment: true);
                                    if (capitalSectionAIDetails.Count > 0)
                                    {
                                        FirstSection.AIDetail = StaticMethods.GetRandomItem(capitalSectionAIDetails);
                                    }
                                }
                            }
                            else if ((section.GetFrontScale() > 0) && (section.ArmyScale < (num5 * 6)))
                            {
                                var capitalSectionAIDetails = CommonData.GetSectionNoOrientationAutoAIDetailsByConditions(allowOffensiveCampaign: true, valueRecruitment: false);
                                if (capitalSectionAIDetails.Count > 0)
                                {
                                    FirstSection.AIDetail = StaticMethods.GetRandomItem(capitalSectionAIDetails);
                                }
                            }
                            else
                            {
                                var sectionAIDetail = CommonData.GetSectionAIDetailsByConditions(
                                    SectionOrientationKind.Section,
                                    autoRun: true,
                                    valueOffensiveCampaign: false,
                                    allowOffensiveCampaign: false,
                                    allowMilitaryTransfer: false,
                                    valueRecruitment: false);

                                foreach (var architecture in section.Architectures)
                                {
                                    section2 = null;
                                    if (!architecture.HasOffensiveSectionInClose(out section2, 1)) continue;
                                    
                                    if (sectionAIDetail.Count > 0)
                                    {
                                        section.AIDetail = StaticMethods.GetRandomItem(sectionAIDetail);
                                        section.OrientationSection = section2;
                                    }
                                    break;
                                }
                                if (section.OrientationSection == null)
                                {
                                    var capitalSectionAIDetails = CommonData.GetSectionNoOrientationAutoAIDetailsByConditions(allowOffensiveCampaign: false, valueRecruitment: false);
                                    if (capitalSectionAIDetails.Count > 0)
                                    {
                                        FirstSection.AIDetail = StaticMethods.GetRandomItem(capitalSectionAIDetails);
                                    }
                                }
                            }
                        }
                    }
                    return;
                }
                faction = null;
                num2 = -2147483648;
                int num3 = 0;
                foreach (var faction2 in StaticMethods.GetRandomList(GetUnderZeroDiplomaticRelationFactions()))
                {
                    threat = this.GetThreat(faction2);
                    if ((threat > num2) || GameObject.GetChance(20))
                    {
                        num2 = threat;
                        faction = faction2;
                    }
                }
                var list = new List<Section>(Sections);
                list.Sort((a, b) => a.ArmyScale.CompareTo(b.ArmyScale));
            
                if (faction != null)
                {
                    var sectionAIDetail = CommonData.GetSectionAIDetailsByConditions(
                        SectionOrientationKind.Faction,
                        autoRun: true,
                        valueOffensiveCampaign: true,
                        allowOffensiveCampaign: true,
                        allowMilitaryTransfer: false,
                        valueRecruitment: true);

                    foreach (Section section in list)
                    {
                        if (section.ArmyScale < 0x19) break;

                        foreach (var architecture in section.Architectures)
                        {
                            if (!architecture.HasFactionInClose(faction, 1)) continue;
                            
                            if (sectionAIDetail.Count > 0)
                            {
                                section.AIDetail = StaticMethods.GetRandomItem(sectionAIDetail);
                                section.OrientationFaction = faction;
                                num3++;
                            }
                            break;
                        }

                        if (num3 >= num) break;
                    }
                    return;
                }

                var sectionAIDetails = CommonData.GetSectionAIDetailsByConditions(
                    SectionOrientationKind.State,
                    autoRun: true,
                    valueOffensiveCampaign: true,
                    allowOffensiveCampaign: true,
                    allowMilitaryTransfer: false,
                    valueRecruitment: true);

                if (Capital.LocationState.GetFactionScale(this) < 100)
                {
                    foreach (Section section in list)
                    {
                        if (section.ArmyScale < 0x19) break;

                        if (Capital.LocationState.GetSectionScale(section) < 60) continue;
                        
                        if (sectionAIDetails.Count > 0)
                        {
                            section.AIDetail = StaticMethods.GetRandomItem(sectionAIDetails);
                            section.OrientationState = Capital.LocationState;
                            num3++;
                        }

                        if (num3 >= num) break;
                    }
                    return;
                }

                if (Capital.LocationState.LinkedRegion.GetFactionScale(this) < 100)
                {
                    foreach (Section section in list)
                    {
                        if (section.ArmyScale < 0x19) break;
                       
                        if (Capital.LocationState.LinkedRegion.GetSectionScale(section) < 60) continue;
                        
                        if (sectionAIDetails.Count > 0)
                        {
                            section.AIDetail = StaticMethods.GetRandomItem(sectionAIDetails);
                            foreach (var architecture in section.Architectures)
                            {
                                if (architecture.LocationState.LinkedRegion == Capital.LocationState.LinkedRegion)
                                {
                                    section.OrientationState = architecture.LocationState;
                                    break;
                                }
                            }
                            num3++;
                        }

                        if (num3 >= num) break;
                    }
                    return;
                }

                var list3 = new List<State>();
                var capitalLinkedRegion = Capital.LocationState.LinkedRegion;

                foreach (var state in capitalLinkedRegion.States)
                {
                    foreach (var state2 in state.ContactStates)
                    {
                        if (state2.LinkedRegion != capitalLinkedRegion && state2.GetFactionScale(this) < 100)
                        {
                            list3.Add(state2);
                        }
                    }
                }

                if (list3.Count > 0)
                {
                    foreach (Section section in list)
                    {
                        if (section.ArmyScale < 25) break;

                        if (Capital.LocationState.LinkedRegion.GetSectionScale(section) < 60) continue;

                        if (sectionAIDetails.Count > 0)
                        {
                            section.AIDetail = StaticMethods.GetRandomItem(sectionAIDetails);
                            section.OrientationState = StaticMethods.GetRandomItem(list3);
                            num3++;
                        }

                        if (num3 >= num) break;
                    }
                }

                if (num3 < num)
                {
                    foreach (Section section in list)
                    {
                        if (section.ArmyScale < 25) return;

                        if (capitalLinkedRegion.GetSectionScale(section) <= 0)
                        {
                            var maxPopulationArchitecture = section.MaxPopulationArchitecture;
                            if (maxPopulationArchitecture != null)
                            {
                                var list4 = new List<State>();
                                foreach (var state3 in maxPopulationArchitecture.LocationState.ContactStates)
                                {
                                    if ((state3.LinkedRegion != capitalLinkedRegion) && (state3.GetFactionScale(this) < 100))
                                    {
                                        list4.Add(state3);
                                    }
                                }
                                if (list4.Count > 0)
                                {
                                    if (sectionAIDetails.Count > 0)
                                    {
                                        section.AIDetail = StaticMethods.GetRandomItem(sectionAIDetails);
                                        section.OrientationState = StaticMethods.GetRandomItem(list4);
                                        num3++;
                                    }
                                    if (num3 >= num) return;
                                }
                            }
                        }
                    }
                }
                return;
            }

            var list5 = CommonData.GetSectionAIDetailsByConditions(
                SectionOrientationKind.State,
                autoRun: true,
                valueOffensiveCampaign: true,
                allowOffensiveCampaign: true,
                allowMilitaryTransfer: false,
                valueRecruitment: true);

            if (list5.Count > 0)
            {
                FirstSection.AIDetail = StaticMethods.GetRandomItem(list5);
                FirstSection.OrientationState = Capital.LocationState.GetFactionScale(this) < 100 
                    ? Capital.LocationState
                    : Capital.LocationState.ContactStates[GameObject.Random(Capital.LocationState.ContactStates.Count)] as State;
            }
        }

        private void TechniquesDayEvent()
        {
            if (UpgradingTechnique >= 0)
            {
                UpgradingDaysLeft--;

                if (UpgradingDaysLeft <= 0)
                {
                    if (Session.Current.Scenario.GameCommonData.AllTechniques.TryGetValue(UpgradingTechnique, out var technique))
                    {
                        AddTechnique(technique);
                        Session.Current.Scenario.NewInfluence = true;
                        Influence.ApplyInfluenceList(technique.Influences, this, Applier.Technique, technique.ID);
                        Session.Current.Scenario.NewInfluence = false;

                        eventManager.Publish(new TechniqueFinishedEvent(this, technique));
                        ExtensionInterface.call("TechniqueUpgradeComplete", new Object[] { Session.Current.Scenario, this, technique });
                        Session.Current.Scenario.YearTable.addFactionTechniqueCompletedEntry(Session.Current.Scenario.Date, this, technique);
                        Session.MainGame.mainGameScreen.TechniqueComplete(this, technique);
                    }

                    UpgradingTechnique = -1;
                }
            }
        }

        public override string ToString()
        {
            return base.Name;
        }

        public void UpgradeTechnique(Technique technique, Architecture architecture)
        {
            this.UpgradingTechnique = technique.ID;
            this.UpgradingDaysLeft = getTechniqueActualTime(technique);
            if (this.TechniquePoint < this.getTechniqueActualPointCost(technique))
            {
                this.DepositTechniquePointForTechnique(this.getTechniqueActualPointCost(technique) - this.TechniquePoint);
                if (this.TechniquePoint < this.getTechniqueActualPointCost(technique))
                {
                    this.DepositTechniquePointForFacility(this.getTechniqueActualPointCost(technique) - this.TechniquePoint);
                }
            }
            this.DecreaseTechniquePoint(this.getTechniqueActualPointCost(technique));
            architecture.DecreaseFund(this.getTechniqueActualFundCost(technique));
            ExtensionInterface.call("UpgradeTechnique", new Object[] { Session.Current.Scenario, this });

            eventManager.Publish(new UpgradeTechniqueEvent(this, technique, architecture));
        }

        public void YearEvent()
        {
        }

        public int ArchitectureCount => Architectures.Count;

        public int ArchitectureTotalSize
        {
            get
            {
                var num = 0;
                foreach (var architecture in Architectures)
                {
                    num += architecture.JianzhuGuimo;
                }
                return num;
            }
        }

        public int CityTotalSize
        {
            get 
            {
                var num = 0;
                foreach (var architecture in Architectures)
                {
                    if (architecture.Kind.ID != 2 || architecture.Kind.ID != 4)
                    {
                        num += architecture.JianzhuGuimo;
                    }
                }
                return num;
            }
        }

        public long Army
        {
            get
            {
                long num = 0;
                foreach (var architecture in Architectures)
                {
                    num += architecture.ArmyQuantity;
                }
                foreach (var military in TransferingMilitaries)
                {
                    num += military.Quantity;
                }
                foreach (var troop in Troops)
                {
                    num += troop.Quantity;
                }
                return num;
            }
        }

        public int ArmyScale
        {
            get
            {
                var num = 0;
                foreach (var architecture in Architectures)
                {
                    num += architecture.ArmyScale;
                }
                foreach (var troop in Troops)
                {
                    if (troop.Army != null)
                    {
                        num += troop.Army.Scales;
                    }
                }
                return num;
            }
        }

        public void AddBasicMilitaryKinds()
        {
            // 新独立/叛乱势力默认与史实势力一致，给予无良马高价骑兵(ID=3)；开发良马牧马场后自动解锁平价正规骑兵(ID=2)
            var basicKindIds = new int[]{ 0, 1, 3, TroopDetail.EngineerBlueprint.EngineerKindId};

            foreach (var kindId in basicKindIds)
            {
                AddMilitaryKind(kindId);
            }
        }

        #region 兵种种类

        public bool AddMilitaryKind(int kindId)
        {
            if (Session.Current.Scenario.GameCommonData.AllMilitaryKinds.TryGetValue(kindId, out var militaryKind))
            {
                return BaseMilitaryKinds.TryAdd(kindId, militaryKind);
            }

            return false;
        }

        public bool AddMilitaryKind(MilitaryKind militaryKind)
        {
            return BaseMilitaryKinds.TryAdd(militaryKind.ID, militaryKind);
        }

        public bool HasMilitaryKind(int militaryKindId)
        {
            return BaseMilitaryKinds.ContainsKey(militaryKindId);
        }

        public bool RemoveMilitaryKind(int militaryKindId)
        {
            return BaseMilitaryKinds.Remove(militaryKindId);
        }

        public List<MilitaryKind> GetMilitaryKinds()
        {
            return BaseMilitaryKinds.Values.ToList();
        }

        public MilitaryKind GetRandomMilitaryKind()
        {
            return StaticMethods.GetRandomItem(GetMilitaryKinds());
        }

        public Dictionary<int, MilitaryKind> AvailableMilitaryKinds
        {
            get
            {
                var militaryKinds = new Dictionary<int, MilitaryKind>(BaseMilitaryKinds);
                foreach (var item in techniqueMilitaryKinds)
                {
                    militaryKinds.TryAdd(item.Key, item.Value);
                }

                return militaryKinds;
            }
        }

        #endregion

        private Architecture capital;

        /// <summary>
        /// 首都
        /// </summary>
        public Architecture Capital
        {
            get
            {
                if (CapitalID == -1)
                {
                    if (Destroyed || Architectures.Count == 0)
                    {
                        capital = null;
                        return null;
                    }
                    var architecture = SelectValidCapitalFallback();
                    capital = architecture;
                    CapitalID = architecture?.ID ?? -1;
                }
                else
                {
                    capital = Session.Current.Scenario.Architectures.GetValueOrDefault(CapitalID);
                }

                return capital;
            }
            set
            {
                capital = value;
                CapitalID = value?.ID ?? -1;
            }
        }

        /// <summary>
        /// 首都Id
        /// </summary>
        [DataMember]
        public int CapitalID { get; set; }

        public string CapitalName => Capital?.Name ?? "----";
        
        public int CaptiveCount => Captives.Count;

        [DataMember]
        public int ColorIndex { get; set; }
        
        public bool Controlling { get; set; }

        public int GetFacilityKindCount(int id)
        {
            int num = 0;
            foreach (var architecture in Architectures)
            {
                num += architecture.GetFacilityKindCount(id);
            }
            return num;
        }

        public Section FirstSection
        {
            get
            {
                if (SectionCount > 0)
                {
                    return Sections[0];
                }

                return CreateFirstSection();
            }
        }

        /// <summary>
        /// 外交得到的城该进的军区：玩家优先进手动军区，免得城被委任军区的电脑接管
        /// </summary>
        public Section GetSectionForReceivedArchitecture()
        {
            if (Session.Current.Scenario.IsPlayer(this))
            {
                var manual = Sections.FirstOrDefault(x => x.AIDetail != null && !x.AIDetail.AutoRun);
                if (manual != null)
                {
                    return manual;
                }
            }

            return FirstSection;
        }

        public long Food
        {
            get
            {
                long num = 0;
                foreach (var architecture in Architectures)
                {
                    num += architecture.Food;
                }
                return num;
            }
        }

        public int FriendlyDiplomaticRelationCount
        {
            get
            {
                int num = 0;
                foreach (var relation in GetDiplomaticRelations())
                {
                    if (relation.IsAlliance)
                    {
                        num++;
                    }
                }
                return num;
            }
        }

        public int Fund
        {
            get
            {
                var num = 0;
                foreach (var architecture in Architectures)
                {
                    num += architecture.Fund;
                }
                return num;
            }
        }

        public float GetCurrentRoutewayConsumptionRate => RoutewayPathBuilder.PathConsumptionRate;

        public bool HasFriendlyDiplomaticRelation
        {
            get
            {
                foreach (var relation in GetDiplomaticRelations())
                {
                    if (relation.IsAlliance)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        public int feiziCount()
        {
            var scenario = Session.Current.Scenario;
            var num = 0;
            foreach (var architecture in Architectures)
            {
                num += scenario.GetPrincessPersonCount(architecture);
            }
            return num;
        }

        public List<Person> GetFactionConcubines()
        {
            var result = new List<Person>();

            foreach (var architecture in Architectures)
            {
                result.AddRange(architecture.GetConcubines());
            }

            return result;
        }

        public int meinvkongjian()
        {
            var num = 0;
            foreach (var architecture in Architectures)
            {
                num += architecture.Meinvkongjian;
            }
            return num;
        }
        public int InformationCount => Informations.Count;

        private float InternalSurplusRateCache = -1;

        public float InternalSurplusRate
        {
            get
            {
                if (InternalSurplusRateCache > 0)
                    return InternalSurplusRateCache;

                if ((!Session.Current.Scenario.IsPlayer(this) && !Session.GlobalVariables.internalSurplusRateForAI) || (Session.Current.Scenario.IsPlayer(this) && !Session.GlobalVariables.internalSurplusRateForPlayer))
                {
                    InternalSurplusRateCache = 1;
                    return 1;
                }

                float num = (Session.Parameters.InternalSurplusFactor - this.Power) / (float) Session.Parameters.InternalSurplusFactor;

                if (num < 0.2f)
                {
                    num = 0.2f;
                }

                InternalSurplusRateCache = num;
                return num;
            }
        }

        public string InternalSurplusRatePercentString
        {
            get
            {
                return StaticMethods.GetPercentString(this.InternalSurplusRate, 3);
            }
        }

        public Person Leader
        {
            get
            {
                if (LeaderID == -1)
                {
                    LeaderID = Persons.OrderByDescending(x => x.Merit).FirstOrDefault()?.ID ?? -1;
                }
                if (leader == null)
                {
                    leader = Session.Current.Scenario.AllPersons.GetValueOrDefault(LeaderID);
                }
                return leader;
            }
            set
            {
                leader = value;
                LeaderID = value?.ID ?? -1; 
            }
        }

        [DataMember]
        public int LeaderID { get; set; }

        public string LeaderName => Leader?.Name ?? "----";
        
        // [DataMember]//取消储君序列化，原有的方法会导致二次存档后储君为空
        /// <summary>
        /// 储君
        /// </summary>
        public Person Prince
        {
            get
            {
                if (PrinceID == -1) return null;

                if (prince == null)
                {
                    prince = Session.Current.Scenario.AllPersons.GetValueOrDefault(PrinceID);
                }

                //检查储君有效性
                if (prince != null 
                    && (prince == Leader 
                        || !prince.Alive 
                        || !prince.Available 
                        || prince.BelongedFaction != this 
                        || prince.BelongedFaction == null))
                {
                    Prince = null;
                }

                return prince;
            }
            set
            {
                prince = value;
                PrinceID = value?.ID ?? -1;
            }
        }

        [DataMember]
        public int PrinceID { get; set; }

        public string PrinceName => Prince?.Name ?? "----";

        public int LegionCount => Legions.Count;

        [DataMember]
        public string MilitariesString { get; set; }

        public List<Military> Militaries
        {
            get
            {
                var result = new List<Military>();
                /*
                foreach (Military military in Session.Current.Scenario.Militaries)
                {
                    if (military.BelongedArchitecture != null && military.BelongedArchitecture.BelongedFaction == this)
                    {
                        Militaries.Add(military);
                    }

                }*/
                foreach (var architecture in Architectures)
                {
                    result.AddRange(architecture.Militaries);
                }

                result.AddRange(TransferingMilitaries);

                if (Troops == null) return result;

                foreach (var troop in Troops)
                {
                    var army = troop.Army;

                    if (army == null) continue;

                    var targetTroop = army.ShelledMilitary == null ? army : army.ShelledMilitary;
                    result.Add(targetTroop);
                }

                return result;
            }
        }

        public int MilitaryCount => Militaries.Count;
        
        public int TransferingMilitaryCount => TransferingMilitaries.Count;

        public bool Passed { get; set; }

        public int PersonCount
        {
            // 切记不要用this.Persons.Count，因为这样会把全势力人物一个一个加入PersonList，非常慢
            get
            {
                var result = 0;
                foreach (var architecture in Architectures)
                {
                    result += architecture.PersonCount;
                    result += architecture.MovingPersonCount;
                }
                foreach (var troop in Troops)
                {
                    result += troop.PersonCount;
                }

                result += Session.Current.Scenario.GetFactionCaptiveCount(this);

                return result;
            }
        }

        /// <summary>
        /// 自势力野武将
        /// </summary>
        /// <returns></returns>
        public List<Person> GetSelfOfficers()
        {
            var result = new List<Person>();

            foreach(Person person in Persons)
            {
                if (person.ID >= 25000)
                {
                    result.Add(person);
                }
            }

            return result;
        }

        /// <summary>
        /// 本势力野武将总数
        /// </summary>
        public int SelfOfficerCount => GetSelfOfficers().Count;
        
        public int Population
        {
            get
            {
                var num = 0;
                foreach (var architecture in Architectures)
                {
                    num += architecture.Population;
                }
                return num;
            }
        }
        
        public bool PreUserControlFinished { get; set; } = true;

        [DataMember]
        public int Reputation { get; set; }

        public int RoutewayCount => Routeways.Count;

        public int RoutewayWorkForce => 100 + IncrementOfRoutewayWorkforce;

        public int[,] SecondTierMapCost => secondTierMapCost;

        public int SectionCount => Sections.Count;

        public int SelfCaptiveCount => SelfCaptives.Count;

        [DataMember]
        public int TechniquePoint { get; set; }

        [DataMember]
        public int TechniquePointForFacility { get; set; }

        [DataMember]
        public int TechniquePointForTechnique { get; set; }

        public int[,] ThirdTierMapCost => thirdTierMapCost;

        public int TotalTechniquePoint => TechniquePoint + TechniquePointForTechnique + TechniquePointForFacility;

        public int TroopCount => Troops.Count;

        public int TroopCountExcludeTransport => Troops.Count(x => !x.IsTransport);
        
        [DataMember]
        public int UpgradingDaysLeft { get; set; }

        [DataMember]
        public int UpgradingTechnique { get; set; }

        private bool WantControl
        {
            get
            {
                bool stopToControl = this.StopToControl;
                if (!stopToControl)
                {
                    stopToControl = Session.Current.Scenario.Date.DaysLeft == 0;
                }
                return stopToControl;
            }
        }

        public int TotalPersonMerit
        {
            get
            {
                int result = 0;
                foreach (Person p in Persons)
                {
                    result += p.Merit;
                }
                return result;
            }
        }

        public int TotalPersonFightingForce
        {
            get
            {
                int result = 0;
                foreach (Person p in Persons)
                {
                    result += p.FightingForce;
                }
                return result;
            }
        }

        public bool hougongValid
        {
            get
            {
                return Session.GlobalVariables.hougongGetChildrenRate > 0 && (!Session.GlobalVariables.hougongAlienOnly || this.IsAlien);
            }
        }

        [DataMember]
        public int chaotinggongxiandu { get; set; }

        [DataMember]
        public int guanjue { get; set; }

        [DataMember]
        public int RebellionCooldownMonths { get; set; }

        [DataMember]
        public bool IsAlien { get; set; }

        public List<Information> GetAllInformationList()
        {
            var result = new List<Information>(Informations);

            foreach (var architecture in Architectures)
            {
                result.AddRange(architecture.Informations);
            }

            return result;
        }

        /// <summary>
        /// 把一座城交给别的势力：城里的武将、女官、妃子、俘虏，在途前往这座城的武将和编队都撤回本势力都城，
        /// 城里存的钱粮和正运往这座城的钱粮也运回都城，只交出城池本身。接收方自己的俘虏留在城里，由换主时释放
        /// </summary>
        public void CedeArchitecture(Architecture a, Faction targetFaction)
        {
            Architecture retreatCapital = EnsureValidCapital(exclude: a);
            if (retreatCapital != null)
            {
                int days = Math.Max(1, Session.Current.Scenario.GetTransferFundDays(a, retreatCapital));
                retreatCapital.AddFundPack(a.Fund, days, a.ID);
                retreatCapital.AddFoodPack(a.Food, days, a.ID);
                a.DecreaseFund(a.Fund);
                a.DecreaseFood(a.Food);
                // 在途的钱粮先到这座城，再转运都城
                foreach (var pack in a.FundPacks)
                {
                    retreatCapital.AddFundPack(pack.Fund, pack.Days + days, pack.SourceArchitectureID >= 0 ? pack.SourceArchitectureID : a.ID);
                }
                foreach (var pack in a.FoodPacks)
                {
                    retreatCapital.AddFoodPack(pack.Food, pack.Days + days, pack.SourceArchitectureID >= 0 ? pack.SourceArchitectureID : a.ID);
                }
                a.ClearFundPacks();
                a.ClearFoodPacks();

                // 女官可能已随前面的武将动身，所在地不再是这座城的不重复移动，否则到达天数会被改成1
                foreach (var person in a.Persons.ToList())
                {
                    if (person.LocationArchitecture == a)
                    {
                        person.MoveToArchitecture(retreatCapital, null, false, true, null);
                    }
                }

                foreach (var person in a.GetMovingPersons().ToList())
                {
                    if (person.LocationArchitecture == a)
                    {
                        person.MoveToArchitecture(retreatCapital, null, false, true, null);
                    }
                }

                foreach (var person in a.GetConcubines().ToList())
                {
                    person.RelocateToArchitecture(retreatCapital);
                }

                foreach (var captive in a.GetCaptives().ToList())
                {
                    if (captive.CaptiveFaction != targetFaction)
                    {
                        captive.CaptivePerson.RelocateToArchitecture(retreatCapital);
                    }
                }

                foreach (var military in a.movableMilitaries.ToList())
                {
                    a.TransferMilitary(military, retreatCapital);
                }
            }

            foreach (Military m in this.TransferingMilitaries)
            {
                if (m.TargetArchitecture == a)
                {
                    if (retreatCapital != null)
                    {
                        double distance = Session.Current.Scenario.GetDistance(a.ArchitectureArea, retreatCapital.ArchitectureArea);
                        m.TargetArchitecture = retreatCapital;
                        m.ArrivingDays += Math.Max(1, (int)(m.TransferDays(distance) * (1 - a.TroopTransportDayRate)));
                    }
                    else
                    {
                        m.TargetArchitecture = null;
                    }
                }
            }
            a.ChangeFaction(targetFaction);
        }

        /// <summary>
        /// 自动挑选割给对方的城池：都城以外离对方最近、视野内没有敌军的城
        /// </summary>
        /// <param name="exclude">不能割的城，一般是使者所属的城</param>
        public Architecture GetCedeArchitecture(Faction targetFaction, Architecture exclude)
        {
            Architecture result = null;
            int dist = int.MaxValue;

            foreach (var a in Architectures)
            {
                if (a != this.Capital && a != exclude)
                {
                    int innerDist = int.MaxValue;
                    foreach (var b in targetFaction.Architectures)
                    {
                        int d = Session.Current.Scenario.GetSimpleDistance(a.ArchitectureArea.Centre, b.ArchitectureArea.Centre);

                        if (d < innerDist)
                        {
                            innerDist = d;
                        }
                    }

                    if (innerDist < dist && !a.HasHostileTroopsInView())
                    {
                        dist = innerDist;
                        result = a;
                    }
                }
            }

            return result;
        }

        public bool HasInformation() => GetAllInformationList().Count > 0;

        public delegate void AfterCatchLeader(Person leader, Faction faction);

        [StructLayout(LayoutKind.Sequential)]
        public struct ClosedPathEndpoints
        {
            public Point Start;
            public Point End;
            public ClosedPathEndpoints(Point start, Point end)
            {
                this.Start = start;
                this.End = end;
            }

            public static bool operator !=(Faction.ClosedPathEndpoints a, Faction.ClosedPathEndpoints b)
            {
                return ((a.Start != b.Start) || (a.End != b.End));
            }

            public static bool operator ==(Faction.ClosedPathEndpoints a, Faction.ClosedPathEndpoints b)
            {
                return ((a.Start == b.Start) && (a.End == b.End));
            }

            public override int GetHashCode()
            {
                return (this.Start.GetHashCode() ^ this.End.GetHashCode());
            }

            public override bool Equals(object obj)
            {
                return base.Equals(obj);
            }

            public override string ToString() => $"{Start} {End}";
        }

        public delegate void FactionDestroy(Faction faction);

        public delegate void FactionUpgradeTechnique(Faction faction, Technique technique, Architecture architecture);

        public delegate void ForcedChangeCapital(Faction faction, Architecture oldCapital, Architecture newCapital);

        public delegate void GetControl(Faction faction);

        public delegate void InitiativeChangeCapital(Faction faction, Architecture oldCapital, Architecture newCapital);

        public delegate void TechniqueFinished(Faction faction, Technique technique);

        public int MaxPossibleReputation
        {
            get
            {
                int maxReputation = int.MinValue;
                foreach (var i in Session.Current.Scenario.GameCommonData.AllOfficialTitleKinds.Values)
                {
                    if (i.ReputationCap > maxReputation)
                    {
                        maxReputation = i.ReputationCap;
                    }
                }
                return maxReputation;
            }
        }

        public float InfluenceKindValue(int id)
        {
            float result = 0;
            foreach (var influence in Session.Current.Scenario.GameCommonData.AllInfluences.Values)
            {
                if (influence.Kind.ID == id)
                {
                    foreach (ApplyFaction j in influence.ApplyFactions)
                    {
                        if (j.faction == this)
                        {
                            result += influence.GetFloatParam();
                        }
                    }
                }
            }
            return result;
        }

        public List<Person> GetChildrens()
        {
            var result = new HashSet<Person>();
            foreach (var person in Session.Current.Scenario.AllPersons.Values)
            {
                if (person.Alive && !person.Available && person.Age >= 0 
                    && ((person.Father != null && person.Father.BelongedFactionWithPrincess == this) 
                        || (person.Mother != null && person.Mother.BelongedFactionWithPrincess == this))
                    && (person.ID < 7000 || person.ID > 8000))
                {
                    result.Add(person);
                }
            }
            
            return result.ToList();
        }

        /// <summary>
        /// 添加科技
        /// </summary>
        /// <param name="technique"></param>
        /// <returns></returns>
        public bool AddTechnique(Technique technique)
        {
            return AvailableTechniques.TryAdd(technique.ID, technique);
        }

        /// <summary>
        /// 移除科技
        /// </summary>
        /// <param name="technique"></param>
        /// <returns></returns>
        public bool RemoveTechniuqe(int techniqueId)
        {
            return AvailableTechniques.Remove(techniqueId);
        }
    }
}
