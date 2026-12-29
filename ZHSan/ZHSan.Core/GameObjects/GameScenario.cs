using GameGlobal;
using GameObjects.Animations;
using GameObjects.ArchitectureDetail;
using GameObjects.ArchitectureDetail.EventEffect;
using GameObjects.Conditions;
using GameObjects.FactionDetail;
using GameObjects.Influences;
using GameObjects.MapDetail;
using GameObjects.PersonDetail;
using GameObjects.TroopDetail;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization;
using System.Linq;
using Tools;
using GameManager;
using Platforms;
using WorldOfTheThreeKingdoms.GameScreens;
using Serilog.Core;
using Serilog;
using GameEnums;
using System.Text;
using GameDatas;
using Extensions;
using System.Text.Json;

namespace GameObjects
{
    [DataContract]
    public class GameScenario
    {
        //public GameFreeText.FreeText GameProgressCaution;

        private static ILogger logger = Log.ForContext<GameScenario>();

        public string MOD { get; set; }

        public static string SCENARIO_ERROR_TEXT_FILE
        {
            get
            {
                return Platform.Current.DirectoryName(Platform.Current.Location) + "/GameData/ScenarioErrors.txt";
            }
        }

        public Dictionary<int, Person> AllPersons { get; set; } = new();

        /// <summary>
        /// 已出场武将
        /// </summary>
        public Dictionary<int, Person> AvailablePersons { get; set; } = new();

        public List<Faction> PlayerFactions { get; set; } = new();

        public List<Person> PreparedAvailablePersons { get; set; } = new();

        public bool Preparing = false;

        public Dictionary<TroopEvent, List<Troop>> TroopEventsToApply { get; set; } = new();

        public Dictionary<Event, Architecture> EventsToApply = new Dictionary<Event, Architecture>();
        public Dictionary<Event, Architecture> YesEventsToApply = new Dictionary<Event, Architecture>();
        public Dictionary<Event, Architecture> NoEventsToApply = new Dictionary<Event, Architecture>();

        public static int savemaxcounts = 49;
        // public Dictionary<Event, Architecture> YesArchiEventsToApply = new Dictionary<Event, Architecture>();
        //public Dictionary<Event, Architecture> NoArchiEventsToApply = new Dictionary<Event, Architecture>();

        public bool EnableLoadAndSave = true;

        // public OngoingBattleList AllOngoingBattles = new OngoingBattleList();

        public Dictionary<PathCacheKey, List<Point>> pathCache = new Dictionary<PathCacheKey, List<Point>>();

        public bool JustSaved = false;

        public GameScenario Clone()
        {
            return this.MemberwiseClone() as GameScenario;
        }

        public Dictionary<int, int[]> AiBattlingArchitectureStrings { get; set; } = new();

        /// <summary>
        /// 建筑列表
        /// </summary>
        public Dictionary<int, Architecture> Architectures { get; set; } = new();
        
        public Faction CurrentFaction;
        public Faction CurrentPlayer;

        public GameDate Date = new GameDate();

        public Dictionary<long, DiplomaticRelation> DiplomaticRelations { get; set; } = new();

        /// <summary>
        /// 外交事件与毁约记录（按发生顺序追加，最多保留 400 条）
        /// </summary>
        public List<DiplomacyRecord> DiplomacyRecords { get; set; } = new();

        // 质子人物ID -> 留质方势力ID 缓存，保证主循环 O(1) 查询
        private readonly Dictionary<int, int> diplomaticHostageHolders = new();
        private readonly object diplomacyRecordsLock = new();

        public void AddDiplomacyRecord(Faction f1, Faction f2, string kind, string summary, bool isBreach = false, int breakerFactionId = 0)
        {
            if (string.IsNullOrWhiteSpace(summary)) return;
            var record = new DiplomacyRecord
            {
                Year = Date.Year,
                Month = Date.Month,
                Day = Date.Day,
                Faction1ID = f1?.ID ?? 0,
                Faction2ID = f2?.ID ?? 0,
                Faction1Name = f1?.Name ?? "",
                Faction2Name = f2?.Name ?? "",
                Kind = kind ?? "Deal",
                Summary = summary,
                IsBreach = isBreach,
                BreakerFactionID = breakerFactionId
            };
            lock (diplomacyRecordsLock)
            {
                DiplomacyRecords.Add(record);
                if (DiplomacyRecords.Count > 400)
                {
                    DiplomacyRecords.RemoveRange(0, DiplomacyRecords.Count - 400);
                }
            }
        }

        public List<DiplomacyRecord> GetDiplomacyRecordsSnapshot()
        {
            lock (diplomacyRecordsLock)
            {
                return new List<DiplomacyRecord>(DiplomacyRecords);
            }
        }

        /// <summary>
        /// 统计势力近 5 年内的毁约次数（用于外交信誉评级与情面惩罚）
        /// </summary>
        public int GetRecentBreachCount(int factionId)
        {
            if (factionId <= 0) return 0;
            int nowMonths = Date.Year * 12 + Date.Month;
            int count = 0;
            lock (diplomacyRecordsLock)
            {
                foreach (var r in DiplomacyRecords)
                {
                    if (r.IsBreach && r.BreakerFactionID == factionId && nowMonths - r.TotalMonths <= DiplomacyTreatyHelper.BreachLookbackMonths)
                    {
                        count++;
                    }
                }
            }
            return count;
        }

        public void RefreshDiplomaticHostageCache()
        {
            lock (diplomaticHostageHolders)
            {
                diplomaticHostageHolders.Clear();
                foreach (var rel in DiplomaticRelations.Values)
                {
                    if (rel.HasHostage)
                    {
                        int holderId = rel.GetTheOtherFactionID(rel.HostageOwnerFactionID);
                        if (holderId > 0)
                        {
                            diplomaticHostageHolders[rel.HostagePersonID] = holderId;
                        }
                    }
                }
            }
        }

        public bool IsDiplomaticHostage(int personId)
        {
            lock (diplomaticHostageHolders)
            {
                return diplomaticHostageHolders.ContainsKey(personId);
            }
        }

        public Faction GetDiplomaticHostageHolder(int personId)
        {
            int holderId;
            lock (diplomaticHostageHolders)
            {
                if (!diplomaticHostageHolders.TryGetValue(personId, out holderId))
                {
                    return null;
                }
            }
            return Factions.GetValueOrDefault(holderId);
        }

        // AI遣使向玩家提出的条款，等玩家空闲时逐个弹窗处理。AI可能在后台线程里提议，存取都要加锁。
        // 不存档：读档后没处理的提议就作废了
        private readonly List<DiplomacyDeal> pendingDiplomacyProposals = new();

        // 每个玩家势力上次有AI来使的月份，所有AI合计每月只来一次。不存档，读档后这个月可能多来一次
        private readonly Dictionary<int, int> lastDiplomacyProposalMonth = new();

        public void AddDiplomacyProposal(DiplomacyDeal deal)
        {
            lock (pendingDiplomacyProposals)
            {
                pendingDiplomacyProposals.Add(deal);
                lastDiplomacyProposalMonth[deal.Target.ID] = Date.MonthIndex;
            }
        }

        /// <summary>
        /// 这个玩家势力这个月还能不能接待AI来使
        /// </summary>
        public bool CanReceiveDiplomacyProposal(Faction target)
        {
            lock (pendingDiplomacyProposals)
            {
                return !lastDiplomacyProposalMonth.TryGetValue(target.ID, out int month) || month != Date.MonthIndex;
            }
        }

        /// <summary>
        /// 是否已有这个势力发给对方、还没处理的提议
        /// </summary>
        public bool HasDiplomacyProposal(Faction source, Faction target)
        {
            lock (pendingDiplomacyProposals)
            {
                return pendingDiplomacyProposals.Exists(x => x.Source == source && x.Target == target);
            }
        }

        /// <summary>
        /// 取出一个发给这个玩家势力的提议，没有就返回null
        /// </summary>
        public DiplomacyDeal TakeDiplomacyProposal(Faction target)
        {
            lock (pendingDiplomacyProposals)
            {
                int index = pendingDiplomacyProposals.FindIndex(x => x.Target == target);
                if (index < 0) return null;

                DiplomacyDeal deal = pendingDiplomacyProposals[index];
                pendingDiplomacyProposals.RemoveAt(index);
                return deal;
            }
        }
        
        /// <summary>
        /// 设施
        /// </summary>
        public Dictionary<int, Facility> Facilities { get; set; } = new();

        /// <summary>
        /// 势力
        /// </summary>
        public Dictionary<int, Faction> Factions { get; set; } = new();

        public FactionListWithQueue FactionsQueue { get; set; } = new();

        public HashSet<Point> FirePositions { get; set; } = new();

        public CommonData GameCommonData;
        
        public TileAnimationGenerator GeneratorOfTileAnimation;

        /// <summary>
        /// 情报
        /// </summary>
        public Dictionary<int, Information> Informations { get; set; } = new();

        public Dictionary<int, Legion> Legions { get; set; } = new();

        public TileData[,] MapTileData;

        /// <summary>
        /// 军队
        /// </summary>
        public Dictionary<int, Military> Militaries { get; set; } = new();

        public bool NewInfluence;

        public Dictionary<Point, int> NoFoodPositions { get; set; } = new();

        public int[,] PenalizedMapData;

        public Dictionary<int, int> FatherIds = new Dictionary<int, int>();

        public Dictionary<int, int> MotherIds = new Dictionary<int, int>();

        public Dictionary<int, int> SpouseIds = new Dictionary<int, int>();

        public Dictionary<int, int[]> BrotherIds = new Dictionary<int, int[]>();

        public Dictionary<int, int[]> SuoshuIds = new Dictionary<int, int[]>();

        public Dictionary<int, int[]> CloseIds = new Dictionary<int, int[]>();

        public Dictionary<int, int[]> HatedIds = new Dictionary<int, int[]>();
        
        public Dictionary<int, int> MarriageGranterId = new Dictionary<int, int>();

        public List<PersonIDRelation> PersonRelationIds { get; set; } = new();

        // [DataMember]
        // public PersonList Persons = new PersonList();

        public List<int> PlayerList { get; set; }  

        public string CurrentPlayerID { get; set; }

        public string PlayerInfo { get; set; }

        /// <summary>
        /// 地区
        /// </summary>
        public Dictionary<int, Region> Regions { get; set; } = new();

        /// <summary>
        /// 粮道
        /// </summary>
        public Dictionary<int, Routeway> Routeways { get; set; } = new();

        public string ScenarioDescription { get; set; }

        public Map ScenarioMap = new Map();

        public string ScenarioTitle { get; set; }

        /// <summary>
        /// 剧本自定义历史州郡配置（存放于剧本或存档 .dat 内的 Provinces.json；为空时沿用 CommonData.ProvinceMapConfig）
        /// </summary>
        public ProvinceMapConfig CustomProvinceMapConfig { get; set; }

        /// <summary>
        /// 军区
        /// </summary>
        public Dictionary<int, Section> Sections { get; set; } = new();

        //public GameMessageList SpyMessages = new GameMessageList();

        /// <summary>
        /// 州域
        /// </summary>
        public Dictionary<int, State> States { get; set; } = new();

        public int[] TerrainAdaptability;
        public bool Threading;

        public Dictionary<int, Treasure> Treasures { get; set; } = new();

        public Dictionary<int, TroopEvent> TroopEvents { get; set; } = new();

        public Dictionary<int, TroopEvent> TroopEventDict { get; set; } = new();

        public Dictionary<int, Troop> Troops { get; set; } = new();

        public TroopListWithQueue TroopsQueue { get; set; } = new();

        public YearTable YearTable { get; set; } = new();

        public List<YearTableEntry> YearTableEntries { get; set; } = new();
        
        public Dictionary<int, Event> AllEvents { get; set; } = new();

        public string LoadedFileName;

        public bool UsingOwnCommonData { get; set; }

        public Dictionary<int, Biography> AllBiographies { get; set; } = new();

        public Dictionary<int, Biography> BiographyDict { get; set; } = new();

        public int GameTime { get; set; }

        private DateTime sessionStartTime;

        public bool needAutoSave = false;

        public int NumberOfAmbushTroop => Troops.Values.Count(x => x.Status == TroopStatus.Ambushing);

        public event AfterLoadScenario OnAfterLoadScenario;

        public event AfterSaveScenario OnAfterSaveScenario;

        public event NewFactionAppear OnNewFactionAppear;
 
        public bool scenarioJustLoaded;

        public int DaySince { get; set; }

        public Parameters Parameters { get; set; }

        public GlobalVariables GlobalVariables { get; set; }

        /// <summary>
        /// 剧本预设的年龄有效开关，null表示剧本未指定
        /// </summary>
        public bool? ScenarioPersonNaturalDeath { get; set; }

        public GameScenario()
        {

        }
          
        public void Init()
        {
            logger = Log.ForContext<GameScenario>();

            TroopsQueue = new();

            FactionsQueue = new();

            PlayerFactions = new();

            YearTable = new();

            this.GeneratorOfTileAnimation = new TileAnimationGenerator();

            //public static readonly string SCENARIO_ERROR_TEXT_FILE = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) + "/GameData/ScenarioErrors.txt";

            AvailablePersons = new();

            PreparedAvailablePersons = new();
            Preparing = false;

            TroopEventsToApply = new();

            EventsToApply = new Dictionary<Event, Architecture>();
            YesEventsToApply = new Dictionary<Event, Architecture>();
            NoEventsToApply = new Dictionary<Event, Architecture>();

            EnableLoadAndSave = true;

            pathCache = new Dictionary<PathCacheKey, List<Point>>();

            if (UsingOwnCommonData)
            {
                GameCommonData = CommonData.Current;
            }
        }

        private Dictionary<Architecture, List<Person>>
             NormalPLCache, MovingPLCache, NoFactionPLCache, NoFactionMovingPLCache, PrincessPLCache,
             ZhenzaiPLCache, AgriculturePLCache, CommercePLCache, TechnologyPLCache,
             DominationPLCache, MoralePLCache, EndurancePLCache, TrainingPLCache;
        private Dictionary<Architecture, List<Captive>> CaptivePLCache;
        private List<Captive> AllCaptivesCache;

        public int GetPersonCount(Architecture architecture)
        {
            if (NormalPLCache == null)
            {
                CreatePersonStatusCache();
            }

            return NormalPLCache.TryGetValue(architecture, out var list) ? list.Count : 0;
        }

        public int GetMovingPersonCount(Architecture architecture)
        {
            if (MovingPLCache == null)
            {
                CreatePersonStatusCache();
            }

            return MovingPLCache.TryGetValue(architecture, out var list) ? list.Count : 0;
        }

        public int GetNoFactionPersonCount(Architecture architecture)
        {
            if (NoFactionPLCache == null)
            {
                CreatePersonStatusCache();
            }

            return NoFactionPLCache.TryGetValue(architecture, out var list) ? list.Count : 0;
        }

        public int GetPrincessPersonCount(Architecture architecture)
        {
            if (PrincessPLCache == null)
            {
                CreatePersonStatusCache();
            }

            return PrincessPLCache.TryGetValue(architecture, out var list) ? list.Count : 0;
        }

        internal List<Person> GetPersonListInternal(Architecture architecture)
        {
            if (NormalPLCache == null)
            {
                CreatePersonStatusCache();
            }
            return NormalPLCache.GetValueOrDefault(architecture);
        }

        internal List<Person> GetMovingPersonListInternal(Architecture architecture)
        {
            if (MovingPLCache == null)
            {
                CreatePersonStatusCache();
            }
            return MovingPLCache.GetValueOrDefault(architecture);
        }

        internal List<Captive> GetAllCaptivesCached()
        {
            if (AllCaptivesCache == null)
            {
                CreatePersonStatusCache();
            }
            return AllCaptivesCache;
        }

        public int GetFactionCaptiveCount(Faction faction)
        {
            if (faction == null) return 0;
            var captives = GetAllCaptivesCached();

            int count = 0;
            foreach (var captive in captives)
            {
                if (captive.CaptiveFaction == faction)
                {
                    count++;
                }
            }
            return count;
        }

        public List<Person> GetPersonList(Architecture architecture)
        {
            if (NormalPLCache == null)
            {
                CreatePersonStatusCache();
            }

            return NormalPLCache.GetValueOrDefault(architecture) ?? new List<Person>();
        }

        public List<Person> GetMovingPersonList(Architecture architecture)
        {
            if (MovingPLCache == null)
            {
                CreatePersonStatusCache();
            }

            return MovingPLCache.GetValueOrDefault(architecture) ?? new List<Person>();
        }

        public List<Person> GetNoFactionPersonList(Architecture architecture)
        {
            if (NoFactionPLCache == null)
            {
                CreatePersonStatusCache();
            }

            return NoFactionPLCache.GetValueOrDefault(architecture) ?? new List<Person>();
        }

        public List<Person> GetNoFactionMovingPersonList(Architecture architecture)
        {
            if (NoFactionMovingPLCache == null)
            {
                CreatePersonStatusCache();
            }

            return NoFactionMovingPLCache.GetValueOrDefault(architecture) ?? new List<Person>();
        }

        public List<Person> GetPrincessPersonList(Architecture architecture)
        {
            if (PrincessPLCache == null)
            {
                CreatePersonStatusCache();
            }

            return PrincessPLCache.GetValueOrDefault(architecture) ?? new List<Person>();
        }

        public List<Captive> GetCaptiveList(Architecture architecture)
        {
            if (CaptivePLCache == null)
            {
                CreatePersonStatusCache();
            }

            return CaptivePLCache.GetValueOrDefault(architecture) ?? new List<Captive>();
        }

        public List<Person> GetZhenzaiPersonList(Architecture architecture)
        {
            if (ZhenzaiPLCache == null)
            {
                CreatePersonWorkCache();
            }

            return ZhenzaiPLCache.GetValueOrDefault(architecture) ?? new List<Person>();
        }

        public List<Person> GetAgriculturePersonList(Architecture architecture)
        {
            if (AgriculturePLCache == null)
            {
                CreatePersonWorkCache();
            }

            return AgriculturePLCache.GetValueOrDefault(architecture) ?? new List<Person>();
        }

        public List<Person> GetCommercePersonList(Architecture architecture)
        {
            if (CommercePLCache == null)
            {
                CreatePersonWorkCache();
            }
            
            return CommercePLCache.GetValueOrDefault(architecture) ?? new List<Person>();
        }

        public List<Person> GetTechnologyPersonList(Architecture architecture)
        {
            if (TechnologyPLCache == null)
            {
                CreatePersonWorkCache();
            }

            return TechnologyPLCache.GetValueOrDefault(architecture) ?? new List<Person>();
        }

        public List<Person> GetDomintaionPersonList(Architecture architecture)
        {
            if (DominationPLCache == null)
            {
                CreatePersonWorkCache();
            }

            return DominationPLCache.GetValueOrDefault(architecture) ?? new List<Person>();
        }

        public List<Person> GetMoralePersonList(Architecture architecture)
        {
            if (MoralePLCache == null)
            {
                CreatePersonWorkCache();
            }

            return MoralePLCache.GetValueOrDefault(architecture) ?? new List<Person>();
        }

        public List<Person> GetEndurancePersonList(Architecture architecture)
        {
            if (EndurancePLCache == null)
            {
                CreatePersonWorkCache();
            }
            
            return EndurancePLCache.GetValueOrDefault(architecture) ?? new List<Person>();
        }

        public List<Person> GetTrainingPersonList(Architecture architecture)
        {
            if (TrainingPLCache == null)
            {
                CreatePersonWorkCache();
            }

            return TrainingPLCache.GetValueOrDefault(architecture) ?? new List<Person>();
        }

        private void CreatePersonWorkCache()
        {
            ZhenzaiPLCache = new();
            AgriculturePLCache = new();
            CommercePLCache = new();
            TechnologyPLCache = new();
            DominationPLCache = new();
            MoralePLCache = new();
            EndurancePLCache = new();
            TrainingPLCache = new();

            foreach (var person in AvailablePersons.Values)
            {
                if (person.Status != PersonStatus.Normal || (person.LocationTroop != null && Troops.ContainsKey(person.LocationTroop.ID))) continue;

                ArchitectureWorkKind workKind = person.WorkKind;
                Architecture architecture = person.LocationArchitecture;

                if (workKind == ArchitectureWorkKind.赈灾)
                {
                    if (!ZhenzaiPLCache.TryGetValue(architecture, out var list))
                    {
                        list = new List<Person>();
                        ZhenzaiPLCache[architecture] = list;
                    }
                    list.Add(person);
                }

                if (workKind == ArchitectureWorkKind.农业)
                {
                    if (!AgriculturePLCache.TryGetValue(architecture, out var list))
                    {
                        list = new List<Person>();
                        AgriculturePLCache[architecture] = list;
                    }
                    list.Add(person);
                }

                if (workKind == ArchitectureWorkKind.商业)
                {
                    if (!CommercePLCache.TryGetValue(architecture, out var list))
                    {
                        list = new List<Person>();
                        CommercePLCache[architecture] = list;
                    }
                    list.Add(person);
                }

                if (workKind == ArchitectureWorkKind.技术)
                {
                    if (!TechnologyPLCache.TryGetValue(architecture, out var list))
                    {
                        list = new List<Person>();
                        TechnologyPLCache[architecture] = list;
                    }
                    list.Add(person);
                }

                if (workKind == ArchitectureWorkKind.统治)
                {
                    if (!DominationPLCache.TryGetValue(architecture, out var list))
                    {
                        list = new List<Person>();
                        DominationPLCache[architecture] = list;
                    }
                    list.Add(person);
                }

                if (workKind == ArchitectureWorkKind.民心)
                {
                    if (!MoralePLCache.TryGetValue(architecture, out var list))
                    {
                        list = new List<Person>();
                        MoralePLCache[architecture] = list;
                    }
                    list.Add(person);
                }

                if (workKind == ArchitectureWorkKind.耐久)
                {
                    if (!EndurancePLCache.TryGetValue(architecture, out var list))
                    {
                        list = new List<Person>();
                        EndurancePLCache[architecture] = list;
                    }
                    list.Add(person);
                }

                if (workKind == ArchitectureWorkKind.训练)
                {
                    if (!TrainingPLCache.TryGetValue(architecture, out var list))
                    {
                        list = new List<Person>();
                        TrainingPLCache[architecture] = list;
                    }
                    list.Add(person);
                }
            }
        }

        private void CreatePersonStatusCache()
        {
            NormalPLCache = new();
            MovingPLCache = new();
            NoFactionPLCache = new();
            NoFactionMovingPLCache = new();
            PrincessPLCache = new();
            CaptivePLCache = new();

            foreach (var person in AvailablePersons.Values)
            {
                Troop troop = person.LocationTroop;
                Architecture architecture = person.LocationArchitecture;
                PersonStatus personStatus = person.Status;

                if (architecture == null || (troop != null && !troop.Destroyed && Troops.ContainsKey(troop.ID))) continue;

                if (personStatus == PersonStatus.Normal)
                {
                    if (!NormalPLCache.TryGetValue(architecture, out var list))
                    {
                        list = new List<Person>();
                        NormalPLCache[architecture] = list;
                    }
                    list.Add(person);
                }

                if (personStatus == PersonStatus.Moving)
                {
                    if (!MovingPLCache.TryGetValue(architecture, out var list))
                    {
                        list = new List<Person>();
                        MovingPLCache[architecture] = list;
                    }
                    list.Add(person);
                }

                if (personStatus == PersonStatus.NoFaction)
                {
                    if (!NoFactionPLCache.TryGetValue(architecture, out var list))
                    {
                        list = new List<Person>();
                        NoFactionPLCache[architecture] = list;
                    }
                    list.Add(person);
                }

                if (personStatus == PersonStatus.NoFactionMoving)
                {
                    if (!NoFactionMovingPLCache.TryGetValue(architecture, out var list))
                    {
                        list = new List<Person>();
                        NoFactionMovingPLCache[architecture] = list;
                    }
                    list.Add(person);
                }

                if (personStatus == PersonStatus.Princess)
                {
                    if (!PrincessPLCache.TryGetValue(architecture, out var list))
                    {
                        list = new List<Person>();
                        PrincessPLCache[architecture] = list;
                    }
                    list.Add(person);
                }
            }

            var captives = GetCaptives();
            AllCaptivesCache = captives;
            foreach (var captive in captives)
            {
                var architecture = captive.LocationArchitecture;

                if (architecture != null && captive.CaptivePerson != null)
                {
                    if (!CaptivePLCache.ContainsKey(architecture))
                    {
                        CaptivePLCache[architecture] = new List<Captive>();
                    }

                    CaptivePLCache[architecture].Add(captive);
                }
            }
        }

        public void ClearPersonStatusCache()
        {
            NormalPLCache = MovingPLCache = NoFactionPLCache = NoFactionMovingPLCache = PrincessPLCache = null;
            CaptivePLCache = null;
            AllCaptivesCache = null;
        }

        public void ClearPersonWorkCache()
        {
            ZhenzaiPLCache = AgriculturePLCache = CommercePLCache = TechnologyPLCache =
            DominationPLCache = MoralePLCache = EndurancePLCache = TrainingPLCache = null;
        }

        public List<Captive> captiveData { get; set; } = new();

        /// <summary>
        /// 获取所有俘虏
        /// </summary>
        /// <returns></returns>
        public List<Captive> GetCaptives()
        {
            var result = new List<Captive>();
            foreach (var person in AllPersons.Values)
            {
                if (person.Status == PersonStatus.Captive && person.BelongedCaptive != null)
                {
                    result.Add(person.BelongedCaptive);
                }
            }
            return result;
        }

        // public PersonList AvailablePersons
        // {
        //     get
        //     {
        //         PersonList result = new PersonList();
        //         foreach (Person i in this.Persons)
        //         {
        //             if (i.Status != PersonStatus.None && i.Alive && i.Available)
        //             {
        //                 result.Add(i);
        //             }
        //         }
        //         return result;
        //     }
        // }

        public List<Person> GetDeadPersons()
        {
            var result = new List<Person>();
            foreach (var person in AllPersons.Values)
            {
                if (!person.Alive && person.Available)
                {
                    result.Add(person);
                }
            }
            return result;
        }

        public void AddPositionAreaInfluence(Troop troop, Point position, AreaInfluenceKind kind, int offset, float rate)
        {
            if (!this.PositionOutOfRange(position))
            {
                Troop troopByPositionNoCheck = this.GetTroopByPositionNoCheck(position);
                this.MapTileData[position.X, position.Y].AddAreaInfluence(troop, kind, offset, rate, troopByPositionNoCheck);
            }
        }

        public void AddPositionContactingTroop(Troop troop, Point position)
        {
            if (!this.PositionOutOfRange(position))
            {
                this.MapTileData[position.X, position.Y].AddContactingTroop(troop);
            }
        }

        public void AddPositionOffencingTroop(Troop troop, Point position)
        {
            if (!this.PositionOutOfRange(position))
            {
                this.MapTileData[position.X, position.Y].AddOffencingTroop(troop);
            }
        }

        public void AddPositionStratagemingTroop(Troop troop, Point position)
        {
            if (!this.PositionOutOfRange(position))
            {
                this.MapTileData[position.X, position.Y].AddStratagemingTroop(troop);
            }
        }

        public void AddPositionViewingTroopNoCheck(Troop troop, Point position)
        {
            this.MapTileData[position.X, position.Y].AddViewingTroop(troop);
        }
        /*
        private void AddPreparedAvailablePersons()
        {
            foreach (Person person in this.PreparedAvailablePersons)
            {
                Architecture gameObject = this.Architectures.GetGameObject(person.AvailableLocation) as Architecture;
                person.Available = true;
                foreach (Treasure treasure in person.Treasures)
                {
                    treasure.Available = true;
                }
                if (person.Father > 0)
                {
                    foreach (Person p in this.Persons)
                    {
                        if (p.ID == person.Father)
                        {
                            if (p.Available && p.Alive && p.LocationArchitecture != null && p.BelongedFaction != null&&p.BelongedCaptive==null )
                            {
                                p.LocationArchitecture.AddPerson(person);
                                p.BelongedFaction.AddPerson(person);
                                Session.MainGame.mainGameScreen.xianshishijiantupian(p.BelongedFaction.Leader,(this.Persons.GetGameObject(person.Father) as Person).Name,"ChildJoin","","",person.Name ,false);
                                Session.MainGame.mainGameScreen.xianshishijiantupian(person, p.LocationArchitecture.Name, "ChildJoinSelfTalk", "", "",  false);

                            }
                        }
                    }
                }
                else if (person.Mother > 0)
                {
                    foreach (Person p in this.Persons)
                    {
                        if (p.ID == person.Mother)
                        {
                            if (p.Available && p.Alive && p.LocationArchitecture != null && p.BelongedFaction != null && p.BelongedCaptive == null)
                            {
                                p.LocationArchitecture.AddPerson(person);
                                p.BelongedFaction.AddPerson(person);
                                Session.MainGame.mainGameScreen.xianshishijiantupian(p.BelongedFaction.Leader, (this.Persons.GetGameObject(person.Mother) as Person).Name, "ChildJoin", "", "", person.Name, false);
                                Session.MainGame.mainGameScreen.xianshishijiantupian(person, p.LocationArchitecture.Name, "ChildJoinSelfTalk", "", "", false);

                            }
                        }
                    }
                }
                else if (person.Spouse > 0 )
                {
                    foreach (Person p in this.Persons)
                    {
                        if (p.ID == person.Spouse)
                        {
                            if (p.Alive && p.LocationArchitecture != null && p.BelongedFaction != null && p.BelongedCaptive == null)
                            {
                                p.LocationArchitecture.AddPerson(person);
                                p.BelongedFaction.AddPerson(person);
                                if (person.Sex) //女的
                                {
                                    Session.MainGame.mainGameScreen.xianshishijiantupian(person, (this.Persons.GetGameObject(person.Spouse) as Person).Name, "FemaleSpouseJoin", "", "", false);
                                }
                                else
                                {
                                    Session.MainGame.mainGameScreen.xianshishijiantupian(person, (this.Persons.GetGameObject(person.Spouse) as Person).Name, "MaleSpouseJoin", "", "", false);

                                }

                            }
                        }
                    }
                }
                else
                {
                    gameObject.AddNoFactionPerson(person);
                }
                this.AvailablePersons.Add(person);
            }
            this.PreparedAvailablePersons.Clear();
        }
        */

        private void AddPreparedAvailablePersons()
        {
            foreach (var person in PreparedAvailablePersons)
            {
                person.Available = true;
                foreach (var treasure in person.Treasures)
                {
                    treasure.Available = true;
                }

                if (person.Sex)
                {
                    person.NvGuan = true;
                }

                List<Person> candidates =
                [
                    person.Spouse,
                    .. person.Brothers,
                    person.Father,
                    person.Mother,
                    .. person.GetSiblings(),
                    person.Spouse?.Father,
                    person.Spouse?.Mother,
                ];

                Person joinToPerson = null;
                foreach (var q in candidates)
                {
                    if (q != null && q.Available && q.Alive && q.BelongedCaptive == null)
                    {
                        joinToPerson = q;
                        break;
                    }
                }
                
                if (joinToPerson != null)
                {
                    person.LocationArchitecture = joinToPerson.BelongedArchitecture;
                    person.Status = joinToPerson.Status;
                    if (person.Status == PersonStatus.Moving || person.Status == PersonStatus.NoFactionMoving)
                    {
                        person.Status = PersonStatus.Normal;
                    }
                    else if (person.Status == PersonStatus.Princess)
                    {
                        person.Status = PersonStatus.Normal;
                    }
                    person.YearJoin = Date.Year;

                    if (joinToPerson.BelongedFactionWithPrincess != null)
                    {
                        if (person.Father == joinToPerson || person.Mother == joinToPerson)
                        {
                            Session.MainGame.mainGameScreen.xianshishijiantupian(joinToPerson.BelongedFactionWithPrincess.Leader, joinToPerson.Name, TextMessageKind.ChildJoin, "ChildJoin", "", "", person.Name, false);
                            if (person.LocationArchitecture != null)
                            {
                                Session.MainGame.mainGameScreen.xianshishijiantupian(person, person.LocationArchitecture.Name, TextMessageKind.ChildJoinSelfTalk, "ChildJoinSelfTalk", "", "", false);
                            }
                        }
                        else
                        {
                            Faction f = joinToPerson.BelongedFactionWithPrincess;
                            Session.MainGame.mainGameScreen.xianshishijiantupian(person, person.LocationArchitecture.Name, TextMessageKind.PersonJoin, "PersonJoin", "", "", f.Name, false);
                        }
                    }

                    if (person.BelongedFaction != null && !Session.Current.Scenario.IsPlayer(person.BelongedFaction))
                    {
                        person.BelongedFaction.ConsiderPromoteNvGuan(person);
                    }

                    AvailablePersons.Add(person.ID, person);
                    if (joinToPerson.BelongedFactionWithPrincess != null) { 
                        Session.MainGame.mainGameScreen.haizizhangdachengren(joinToPerson, person, false);
                    }
                    YearTable.addGrownBecomeAvailableEntry(Date, person);

                    continue;
                }

                bool joined = false;
                foreach (int id in person.JoinFactionID)
                {
                    var faction = Factions.GetValueOrDefault(id);

                    if (faction == null) continue;
                    
                    AvailablePersons.Add(person.ID, person);
                    person.LocationArchitecture = faction.Capital;
                    person.Status = PersonStatus.Normal;
                    person.YearJoin = Date.Year;

                    if (person.BelongedFaction != null && !Session.Current.Scenario.IsPlayer(person.BelongedFaction))
                    {
                        person.BelongedFaction.ConsiderPromoteNvGuan(person);
                    }

                    Session.MainGame.mainGameScreen.xianshishijiantupian(person, faction.Capital.Name, TextMessageKind.PersonJoin, "PersonJoin", "", "", faction.Name, false);
                    YearTable.addGrownBecomeAvailableEntry(Date, person);
                    Session.MainGame.mainGameScreen.haizizhangdachengren(joinToPerson, person, false);
                    joined = true;

                    break;
                }

                if (joined) continue;
                person.LocationArchitecture = Setting.Current.Chuchangsuiji ? StaticMethods.GetRandomItem(Architectures.Values.ToList()) : Architectures.GetValueOrDefault(person.AvailableLocation);
                person.Status = PersonStatus.NoFaction;

                // 必须加入已登场人物集合，否则保存时不会写入建筑人物列表
                AvailablePersons.TryAdd(person.ID, person);
            }
            PreparedAvailablePersons.Clear();
            Session.Current.Scenario.ClearPersonStatusCache();
        }

        public void haizichusheng(Person person, Person father, Person muqin, bool doAffect)
        {
            person.Available = true;
            foreach (Treasure treasure in person.Treasures)
            {
                treasure.Available = true;
            }

            person.LocationArchitecture = muqin.BelongedArchitecture;
            person.ChangeFaction(muqin.BelongedFaction);

            if (muqin.IsCaptive)
            {
                Captive.Create(person, muqin.BelongedArchitecture == null ? null : muqin.BelongedArchitecture.BelongedFaction);
            }

            // 人物列表和每日事件都只遍历已登场人物集合，出生即登场也要加入
            AvailablePersons.TryAdd(person.ID, person);
            ClearPersonStatusCache();

            ExtensionInterface.call("ChildrenJoinFaction", new Object[] { this, person });

            Session.MainGame.mainGameScreen.haizizhangdachengren(person, person, true);
        }

        public void ApplyFireTable()
        {
            foreach (var point in FirePositions)
            {
                GeneratorOfTileAnimation.AddTileAnimation(TileAnimationKind.火焰, point, true);
            }
        }

        public void ApplyTroopEvents()
        {
            if (TroopEventsToApply.Count == 0) return;

            var pendingTroopEvents = new Dictionary<TroopEvent, List<Troop>>(TroopEventsToApply);
            TroopEventsToApply.Clear();

            foreach (var troopEvent in TroopEvents.Values)
            {
                if (pendingTroopEvents.TryGetValue(troopEvent, out var troops))
                {
                    foreach (var troop in troops)
                    {
                        troopEvent.ApplyEventEffects(troop);
                    }
                }
            }
        }

        public void ApplyYesEvents()
        {
            if (this.YesEventsToApply.Count == 0 && this.NoEventsToApply.Count == 0) return;

            var events = this.YesEventsToApply.ToList();
            this.YesEventsToApply.Clear();
            this.NoEventsToApply.Clear();

            foreach (KeyValuePair<Event, Architecture> i in events)
            {
                i.Key.happened = true;
                i.Key.DoYesApplyEvent(i.Value);
            }
        }

        public void ApplyNoEvents()
        {
            if (this.YesEventsToApply.Count == 0 && this.NoEventsToApply.Count == 0) return;

            var events = this.NoEventsToApply.ToList();
            this.YesEventsToApply.Clear();
            this.NoEventsToApply.Clear();

            foreach (KeyValuePair<Event, Architecture> i in events)
            {
                i.Key.happened = true;
                i.Key.DoNoApplyEvent(i.Value);
            }
            /*
            foreach (KeyValuePair<Event, Architecture> i in this.NoArchiEventsToApply)
            {
                i.Key.DoNoApplyEvent(i.Value);
                i.Key.happened = true;
            }
            this.NoArchiEventsToApply.Clear();
             */
        }
        /*
        public void ApplyYesArchiEvents()
        {
            foreach (KeyValuePair<Event, Architecture> i in this.YesArchiEventsToApply)
            {
                i.Key.DoYesArchiApplyEvent(i.Value);
                i.Key.happened = true;
            }
            this.YesArchiEventsToApply.Clear();
        }

        public void ApplyNoArchiEvents()
        {
            foreach (KeyValuePair<Event, Architecture> i in this.NoArchiEventsToApply)
            {
                i.Key.DoNoArchiApplyEvent(i.Value);
                i.Key.happened = true;
            }
            this.NoArchiEventsToApply.Clear();
        }*/

        public void ApplyEvents()
        {
            if (this.EventsToApply.Count == 0) return;

            var events = this.EventsToApply.ToList();
            this.EventsToApply.Clear();

            foreach (KeyValuePair<Event, Architecture> i in events)
            {
                i.Key.happened = true;
                i.Key.DoApplyEvent(i.Value);
            }
        }

        private void CheckGameEnd()
        {
            var noArchFaction = new List<Faction>();

            foreach (var faction in Factions.Values)
            {
                if (faction.ArchitectureCount == 0)
                {
                    noArchFaction.Add(faction);
                }
            }

            foreach (var faction in noArchFaction)
            {
                Factions.Remove(faction.ID);
            }

            if (Factions.Count == 1)
            {
                ExtensionInterface.call("GameEnd", new Object[] { this });
                if (CurrentPlayer != null && !runScenarioEnd(CurrentPlayer.Capital, Session.MainGame.mainGameScreen))
                {
                    Session.MainGame.mainGameScreen.GameEndWithUnite(Factions[0]);
                }
            }
        }

        public void Clear()
        {
            PreparedAvailablePersons.Clear();
            //this.SpyMessages.Clear();

            var troops = Troops.Values.ToList();
            foreach (var troop in troops)
            {
                troop.Destroy(true, false);
            }

            this.ScenarioMap.Clear();
            this.GeneratorOfTileAnimation.Clear();

            //this.GameCommonData.Clear();

            this.CurrentFaction = null;
            this.CurrentPlayer = null;
        }

        public void ClearPenalizedMapDataByArea(GameArea gameArea)
        {
            foreach (Point point in gameArea.Area)
            {
                if (!this.PositionOutOfRange(point))
                {
                    this.PenalizedMapData[point.X, point.Y] = 0;
                }
            }
        }

        public void ClearPenalizedMapDataByPosition(Point position)
        {
            this.PenalizedMapData[position.X, position.Y] = 0;
        }

        public void ClearPositionFire(Point position)
        {
            FirePositions.Remove(position);
            GeneratorOfTileAnimation.RemoveTileAnimation(TileAnimationKind.火焰, position, true);
        }

        public void CreateNewFaction(Person leader)
        {
            if (leader.Status != PersonStatus.Normal && leader.Status != PersonStatus.NoFaction) return;

            int newFactionId = Factions.GetNewId();

            Faction newFaction = new Faction();
            newFaction.Init();
            newFaction.ID = newFactionId;
            newFaction.Leader = leader;
            Factions.Add(newFactionId, newFaction);

            foreach (var faction2 in Factions.Values)
            {
                if (faction2 != newFaction)
                {
                    long key = GetDiplomaticRelationKey(newFactionId, faction2.ID);
                    DiplomaticRelations.TryAdd(key, new DiplomaticRelation(newFactionId, faction2.ID, 0));
                }
            }

            newFaction.Leader = leader;
            newFaction.Reputation = leader.Reputation;
            newFaction.Name = leader.Name;
            if (leader.PersonBiography != null)
            {
                foreach (var kind in leader.PersonBiography.MilitaryKinds)
                {
                    newFaction.AddMilitaryKind(kind);
                }
                newFaction.ColorIndex = leader.PersonBiography.FactionColor;
            }
            else
            {
                newFaction.AddBasicMilitaryKinds();
                newFaction.ColorIndex = -1;
            }

            List<int> allUnusedColors = new List<int>();
            for (int i = 0; i < this.GameCommonData.AllColors.Count; ++i)
            {
                allUnusedColors.Add(i);
            }
            foreach (var faction in Factions.Values)
            {
                allUnusedColors.Remove(faction.ColorIndex);
            }
            if (allUnusedColors.Count == 0)
            {
                newFaction.ColorIndex = GameObject.Random(this.GameCommonData.AllColors.Count);
            }
            else
            {
                if (!allUnusedColors.Contains(newFaction.ColorIndex))
                {
                    newFaction.ColorIndex = allUnusedColors[GameObject.Random(allUnusedColors.Count)];
                }
            }

            newFaction.FactionColor = this.GameCommonData.AllColors[newFaction.ColorIndex];

            Architecture newFactionCapital = leader.LocationArchitecture;
            Faction oldFaction = newFactionCapital.BelongedFaction;

            if (oldFaction != null)
            {
                foreach (var technique in oldFaction.AvailableTechniques.Values)
                {
                    newFaction.AddTechnique(technique);
                }

                if (oldFaction.IsAlien && leader.PersonalLoyalty < 2)
                {
                    newFaction.IsAlien = true;
                }
            }

            newFaction.Capital = newFactionCapital;

            if (leader.BelongedFaction == null)
            {
                leader.Status = PersonStatus.Normal;
            }
            else
            {
                this.ChangeDiplomaticRelation(newFaction.ID, newFactionCapital.BelongedFaction.ID, -500);
            }
            newFaction.PrepareData();

            newFactionCapital.ResetFaction(newFaction);

            newFaction.AddArchitectureKnownData(newFactionCapital);
            newFaction.FirstSection.AddArchitecture(newFactionCapital);

            leader.MoveToArchitecture(newFactionCapital, null, true, false, oldFaction);
            leader.StripIneligibleOfficesForFaction(newFaction);

            foreach (Point p in newFactionCapital.ArchitectureArea.Area)
            {
                Troop t = GetTroopByPositionNoCheck(p);
                if (t != null)
                {
                    t.Morale = -100;
                    Troop.CheckTroopRout(t);
                }
            }

            if (oldFaction != null && !GameObject.GetChance((int)oldFaction.Leader.PersonalLoyalty * 10))
            {
                oldFaction.Leader.AddHated(leader, -2000);
                leader.AdjustRelation(oldFaction.Leader, -60f, -10);
            }

            if (oldFaction != null)
            {
                int oldFactionLoyalty = oldFaction.Leader.PersonalLoyalty;
                leader.DecreaseKarma(Math.Max(12, 12 + 5 * oldFactionLoyalty + oldFaction.Leader.Karma / 2));
            }

            foreach (var p in AvailablePersons.Values)
            {
                if ((p.BelongedFaction != null && p.BelongedFaction != oldFaction)
                    || p.IsCaptive || p.Status == PersonStatus.Princess || p == leader)
                {
                    continue;
                }
                
                int offset = Person.GetIdealOffset(leader, p);
                if (p.HasCloseStrainTo(leader) || p.IsVeryCloseTo(leader) || (GameObject.GetChance(100 - offset * 20) && p.BelongedFaction == oldFaction))
                {
                    if (p.BelongedFaction == null || p.IsVeryCloseTo(leader) || (GameObject.GetChance(100 - ((int)p.PersonalLoyalty) * 25 + (5 - offset) * 10)
                        && GameObject.GetChance(220 - p.Loyalty * 2 + (5 - offset) * 20)))
                    {
                        if (p.BelongedFaction != null)
                        {
                            p.BelongedFaction.Leader.AdjustRelation(p, -45f - p.PersonalLoyalty * 4.5f, -8);
                            p.BelongedFaction.Leader.AdjustRelation(newFaction.Leader, -45f, -2.5f);
                            p.AdjustRelation(p.BelongedFaction.Leader, -7.5f, -2);
                            p.ChangeFaction(newFaction);
                            p.DecreaseKarma(5 - p.BelongedFaction.Leader.PersonalLoyalty - Math.Min(0, p.BelongedFaction.Leader.Karma / 2));
                        }
                        else
                        {
                            p.StripIneligibleOfficesForFaction(newFaction, stripAllOfficialPosts: true, checkQuota: true);
                        }
                        newFaction.Leader.AdjustRelation(p, 15f, 3);
                        p.AdjustRelation(newFaction.Leader, 4.5f, 1);
                        if (p.LocationTroop == null)
                        {
                            p.MoveToArchitecture(newFactionCapital, null, true, false, oldFaction);
                        }
                        else
                        {
                            p.LocationTroop.ChangeFaction(newFaction);
                        }
                    }
                }
            }
            ExtensionInterface.call("CreateNewFaction", new Object[] { this, oldFaction, newFaction, newFactionCapital });

            YearTable.addNewFactionEntry(Date, oldFaction, newFaction, newFactionCapital);
            if (this.OnNewFactionAppear != null)
            {
                this.OnNewFactionAppear(newFaction);
            }
        }

        public int PlayerArchitectureCount
        {
            get
            {
                int num = 0;
                foreach (var faction in Factions.Values)
                {
                    if (IsPlayer(faction))
                    {
                        num += faction.ArchitectureCount;
                    }
                }
                return num;
            }
        }
        /*
        private void OngoingBattleDayEvent()
        {
            List<OngoingBattle> toRemove = new List<OngoingBattle>();
            foreach (OngoingBattle ob in this.AllOngoingBattles)
            {
                ob.CalmDay++;
                if (ob.CalmDay >= 5)
                {
                    Dictionary<Faction, int> factionDamages = new Dictionary<Faction, int>();
                    List<Person> persons = new List<Person>();
                    foreach (Person p in this.Persons)
                    {
                        if (p.Battle == ob && p.BelongedFaction != null) 
                        {
                            persons.Add(p);
                            if (!factionDamages.ContainsKey(p.BelongedFaction))
                            {
                               factionDamages.Add(p.BelongedFaction, 0); 
                            }
                            factionDamages[p.BelongedFaction] += p.BattleSelfDamage;
                        }
                    }

                    ArchitectureList battleArch = ob.Architectures;

                    bool first = true;
                    foreach (Person p in persons)
                    {
                        this.YearTable.addBattleEntry(first, this.Date, ob, p, battleArch, factionDamages);
                        p.Battle = null;
                        first = false;
                    }

                    foreach (Architecture a in battleArch)
                    {
                        a.OldFactionName = a.BelongedFaction == null ? "贼军" : a.BelongedFaction.Name;
                        a.Battle = null;
                    }


                    toRemove.Add(ob);
                }
            }

            foreach (OngoingBattle i in toRemove)
            {
                this.AllOngoingBattles.Remove(i);
            }
        }
        */
        public void DayPassedEvent()
        {
            ExtensionInterface.call("DayEvent", new Object[] { this });

            JustSaved = false;

            //this.GameProgressCaution.Text = "开始";
            Session.Parameters.DayEvent(PlayerArchitectureCount);

            /*this.ClearPersonStatusCache();
            this.ClearPersonWorkCache();*/

            //clearupRepeatedOfficers();

            TroopsQueue.FinalizeQueue();

            FactionsQueue.BuildQueue(false);

            this.TrainChildren();
            NoFactionDevelop();
            this.FireDayEvent();
            this.NoFoodPositionDayEvent();

            this.NewFaction();

            //this.GameProgressCaution.Text = "运行外交";
            // foreach (DiplomaticRelationDisplay display in this.DiplomaticRelations.GetAllDiplomaticRelationDisplayList())
            // {
            //     if (display.Truce > 0)
            //     {
            //         display.Truce--;
            //     }
            // }

            foreach (var diplomaticRelation in DiplomaticRelations.Values)
            {
                if (diplomaticRelation.Truce > 0)
                {
                    diplomaticRelation.Truce--;
                } 
            }

            //this.GameProgressCaution.Text = "运行势力";
            //this.OngoingBattleDayEvent();

            foreach (var faction in StaticMethods.GetRandomList(Factions.Values.ToList()))
            {
                faction.DayEvent();
            }
            foreach (var architecture in StaticMethods.GetRandomList(Architectures.Values.ToList()))
            {
                architecture.DayEvent();
            }
            MapDetail.TerritoryCalculator.Update(this);
            foreach (var routeway in StaticMethods.GetRandomList(Routeways.Values.ToList()))
            {
                routeway.DayEvent();
            }
            foreach (var legion in StaticMethods.GetRandomList(Legions.Values.ToList()))
            {
                legion.DayEvent();
                if (legion.Troops.Count == 0)
                {
                    legion.Disband();
                    Legions.Remove(legion.ID);
                }
            }
            //this.GameProgressCaution.Text = "运行军队";

            var randomTroops = StaticMethods.GetRandomList(Troops.Values.ToList());
            foreach (var troop in randomTroops)
            {
                if (troop.BelongedFaction == null)
                {
                    troop.DayEvent();
                }
            }

            this.detectCurrentPlayerBattleState(this.CurrentPlayer);

            this.militaryKindEvent();
            this.titleDayEvent();
            this.guanzhiDayEvent();


            //this.GameProgressCaution.Text = "运行人物";

            var persons = AvailablePersons.Values.ToList();
            var randomPersons = StaticMethods.GetRandomList(persons);

            foreach (var person in persons)
            {
                person.PreDayEvent();
            }
            foreach (var person in randomPersons)
            {
                person.DayEvent();
            }
            this.AdjustGlobalPersonRelation();
            this.AddPreparedAvailablePersons();
            /*
            foreach (SpyMessage message in this.SpyMessages.GetRandomList())
            {
                message.DayEvent();
            }
             */
            
            var randomCaptives = StaticMethods.GetRandomList(GetCaptives());
            foreach (var captive in randomCaptives)
            {
                captive.DayEvent();
            }

            int dayInTurn = Session.Parameters.DayInTurn;
            foreach (var treasure in Treasures.Values)
            {
                if (treasure.Durability <= 0) continue;
                
                treasure.Durability -= dayInTurn;
                if (treasure.Durability <= 0)
                {
                    if (treasure.BelongedPerson != null)
                    {
                        treasure.BelongedPerson.LoseTreasure(treasure);
                    }

                    Session.Current.Scenario.Treasures.Remove(treasure.ID);
                }
            }
            
            this.CheckGameEnd();

            //this.DaySince++;
            this.DaySince += Session.Parameters.DayInTurn;

            ExtensionInterface.call("PostDayEvent", new Object[] { this });

            scenarioJustLoaded = false;
            Session.MainGame.mainGameScreen.LoadScenarioInInitialization = false;

            Session.MainGame.mainGameScreen.DisposeMapTileMemory(false, false);
        }

        private void NoFactionDevelop()
        {
            foreach (var architecture in Architectures.Values)
            {
                if (architecture.BelongedFaction == null)
                {
                    architecture.DevelopDayNoFaction();
                }
            }
        }

        private void militaryKindEvent()
        {
            foreach (var militaryKind in GameCommonData.AllMilitaryKinds.Values)
            {
                var obtainProb = militaryKind.ObtainProb;

                if (obtainProb > 0)
                {
                    foreach (var person in militaryKind.Persons)
                    {
                        var faction = person.BelongedFaction;
                        if (StaticMethods.Random(obtainProb) == 0 && faction != null && faction.AddMilitaryKind(militaryKind))
                        {
                            Session.MainGame.mainGameScreen.xianshishijiantupian(person, militaryKind.Name, TextMessageKind.ObtainMilitaryKind, "ObtainMilitaryKind", "", "", false);
                        }
                    }
                }
            }
        }

        private static int GetOfficialCandidateScore(Person person, Title title)
        {
            int kinTier = Architecture.GetMonarchKinshipTier(person, person?.BelongedFaction);
            var rot = Architecture.CityOfficeSettings.AIRotation;

            if (title.KindId == Title.MilitaryOfficialKindId)
            {
                // 朝廷武官实职以核心能力与功绩为主，确保能力优秀的大将稳居高位
                int meritPart = Math.Min(person.OfficerMerit, 60000);
                int kinNudge = kinTier >= 2 ? 1500 : (kinTier == 1 ? 600 : 0);
                return meritPart + person.Command * 130 + person.Strength * 95 + person.Intelligence * 40 + kinNudge;
            }
            if (title.KindId == Title.CivilOfficialKindId)
            {
                // 朝廷文官实职以核心能力与功绩为主，确保能臣干吏长期居高阶实权
                int meritPart = Math.Min(person.OfficerMerit, 60000);
                int kinNudge = kinTier >= 2 ? 1500 : (kinTier == 1 ? 600 : 0);
                return meritPart + person.Politics * 130 + person.Intelligence * 95 + person.Glamour * 50 + kinNudge;
            }
            if (title.IsPeerage)
            {
                // 爵位封赏（侯/公/王）兼顾功勋能力与宗室亲信，使皇室宗亲/结义故旧亦多享显爵
                int peerageKinBonus = kinTier >= 2
                    ? rot.PeerageDirectKinScoreBonus
                    : (kinTier == 1 ? rot.PeerageClanOrCloseScoreBonus : 0);
                return person.OfficerMerit + person.Reputation / 2 + person.AbilitySum * 25 + peerageKinBonus;
            }
            return person.OfficerMerit + person.Reputation / 2 + person.AbilitySum * 15;
        }

        private object cachedTitleCommonData;
        private List<Title> cachedManualAutoLearnTitles;
        private List<Title> cachedAutoLearnTitles;
        private List<Title> cachedStudyableTitles;

        private void EnsureTitleListsCached()
        {
            if (ReferenceEquals(cachedTitleCommonData, GameCommonData) && cachedAutoLearnTitles != null)
            {
                return;
            }
            cachedTitleCommonData = GameCommonData;
            cachedManualAutoLearnTitles = new List<Title>();
            cachedAutoLearnTitles = new List<Title>();
            cachedStudyableTitles = new List<Title>();

            foreach (var t in GameCommonData.AllTitles.Values)
            {
                if (t.AutoLearn > 0)
                {
                    cachedAutoLearnTitles.Add(t);
                    if (t.ManualAward)
                    {
                        cachedManualAutoLearnTitles.Add(t);
                    }
                }
                else if (!t.ManualAward && !t.HasUnresolvedLearnCondition && !t.Conditions.Any(c => c.Kind?.ID == 900))
                {
                    cachedStudyableTitles.Add(t);
                }
            }

            Comparison<Title> byLevelDesc = (a, b) =>
            {
                int cmp = b.Level.CompareTo(a.Level);
                return cmp != 0 ? cmp : a.ID.CompareTo(b.ID);
            };
            cachedManualAutoLearnTitles.Sort(byLevelDesc);
            cachedAutoLearnTitles.Sort(byLevelDesc);
        }

        internal List<Title> GetStudyableTitles()
        {
            EnsureTitleListsCached();
            return cachedStudyableTitles;
        }

        private static List<Person> SortCandidatesByOfficialScore(List<Person> candidates, Title title)
        {
            var scored = new List<(Person Person, int Score)>(candidates.Count);
            for (int i = 0; i < candidates.Count; i++)
            {
                var p = candidates[i];
                scored.Add((p, GetOfficialCandidateScore(p, title)));
            }
            scored.Sort((a, b) => b.Score.CompareTo(a.Score));
            for (int i = 0; i < scored.Count; i++)
            {
                candidates[i] = scored[i].Person;
            }
            return candidates;
        }

        private void StripIneligibleOfficesForAllPersons()
        {
            foreach (var person in AvailablePersons.Values)
            {
                if (person.Alive && person.RealTitles.Count > 0)
                {
                    person.StripIneligibleOfficesForFaction(person.BelongedFaction, stripAllOfficialPosts: false, checkQuota: false);
                }
            }
        }

        private void guanzhiDayEvent()
        {
            StripIneligibleOfficesForAllPersons();
            bool permitForPlayer = Session.GlobalVariables.PermitManualAwardTitleAutoLearn;
            EnsureTitleListsCached();

            // 缓存本轮高薪重官校验用到的城池 ExpectedNetFund，仅在实际授官改变俸禄时失效该城
            Dictionary<Architecture, int> archNetFundCache = null;

            foreach (var title in cachedManualAutoLearnTitles)
            {
                if (GameObject.Random(title.AutoLearn) != 0) continue;

                var candidates = title.Persons.Count == 0
                                 ? new List<Person>(AvailablePersons.Values)
                                 : title.Persons.Where(x => x.Available && x.Alive).ToList();

                if (title.IsSalariedOffice)
                {
                    SortCandidatesByOfficialScore(candidates, title);
                }

                bool checkBudget = title.IsSalariedOffice && title.Level >= 6;
                foreach (var person in candidates)
                {
                    var faction = person.BelongedFaction;
                    if (faction == null) continue;
                    bool isPlayerFaction = IsPlayer(faction);
                    if (isPlayerFaction && !permitForPlayer) continue;

                    if (person.HasHigherLevelTitle(title)) continue;

                    // AI 财政净收入为负时暂不加封高薪重官（6阶及以上）；先判廉价条件再查 ExpectedNetFund
                    var locArch = person.LocationArchitecture;
                    if (!isPlayerFaction && checkBudget && locArch != null)
                    {
                        archNetFundCache ??= new Dictionary<Architecture, int>();
                        if (!archNetFundCache.TryGetValue(locArch, out int netFund))
                        {
                            netFund = locArch.ExpectedNetFund;
                            archNetFundCache[locArch] = netFund;
                        }
                        if (netFund < title.FundForHolder)
                        {
                            continue;
                        }
                    }

                    if (title.CanLearn(person, true))
                    {
                        person.AwardTitle(title);
                        if (archNetFundCache != null && locArch != null)
                        {
                            archNetFundCache.Remove(locArch);
                        }
                    }
                }
            }
        }

        private void titleDayEvent()
        {
            var courier = AllPersons.GetValueOrDefault(7200);
            EnsureTitleListsCached();

            foreach (var title in cachedAutoLearnTitles)
            {
                var autoLearn = title.AutoLearn;
                if (StaticMethods.Random(autoLearn) == 0)
                {
                    var persons = title.Persons;
                    List<Person> candidates;

                    if (persons.Count > 0)
                    {
                        candidates = new List<Person>(persons.Count);
                        foreach (Person person in persons)
                        {
                            if (person.Available && person.Alive)
                            {
                                candidates.Add(person);
                            }
                        }
                    }
                    else
                    {
                        candidates = new List<Person>(AvailablePersons.Values);
                    }

                    if (title.IsSalariedOffice)
                    {
                        SortCandidatesByOfficialScore(candidates, title);
                    }

                    bool manual = title.ManualAward;
                    foreach (var person in candidates)
                    {
                        if (!manual && !person.HasHigherLevelTitle(title) && title.CanLearn(person, true))
                        {
                            person.LearnTitle(title);
                            Session.MainGame.mainGameScreen.AutoLearnTitle(person, courier, title);
                        }
                        else if (person.HasTitle() && title.WillLose(person))
                        {
                            person.LoseTitle();
                        }
                    }
                }
            }
        }

        private void detectCurrentPlayerBattleState(Faction faction, bool init = false)
        {

            if (faction == null) return;
            //defend
            CombatStance originalBattleState = faction.BattleState;
            bool fangshou = false;
            int fightingArchitectureCount = 0;
            foreach (Architecture architecture in faction.Architectures)
            {
                if (architecture.BelongedFaction == null) continue;

                if (architecture.BelongedSection == null || architecture.BelongedSection.AIDetail.AutoRun) continue;

                if (architecture.FindHostileTroopInView())
                {
                    fightingArchitectureCount++;

                    if (!architecture.hostileTroopInViewLastDay)  //如果已经提醒过就不再提醒
                    {
                        //architecture.JustAttacked = true;
                        architecture.BelongedFaction.StopToControl = Setting.Current.GlobalVariables.StopToControlOnAttack;
                        architecture.RecentlyAttacked = 5;
                        Session.MainGame.mainGameScreen.ArchitectureBeginRecentlyAttacked(architecture);  //提示玩家建筑视野范围内出现敌军。

                    }
                    architecture.hostileTroopInViewLastDay = true;

                }
                else
                {
                    architecture.hostileTroopInViewLastDay = false;
                }

            }
            if (fightingArchitectureCount == 0)
            {
                fangshou = false;
            }
            else
            {
                fangshou = true;
            }
            //attack
            bool jingong = false;

            foreach (Troop t in faction.Troops)
            {
                if (t.HasHostileArchitectureInView())         //||t.HasHostileTroopInView())
                {
                    jingong = true;
                    break;
                }
            }

            if (!jingong && !fangshou)
            {
                faction.BattleState = CombatStance.Peace;
            }
            else if (jingong && !fangshou)
            {
                faction.BattleState = CombatStance.Offensive;

            }
            else if (!jingong && fangshou)
            {
                faction.BattleState = CombatStance.Defensive;
            }
            else
            {
                faction.BattleState = CombatStance.Balanced;
            }

            if (originalBattleState != faction.BattleState || init)
            {
                Session.MainGame.mainGameScreen.SwichMusic(Date.Season);
            }

        }

        public void DayStartingEvent()
        {
            FactionsQueue.SetControlling(false);
            
            foreach (var troop in Troops.Values)
            {
                if (troop.BelongedFaction == null || troop.BelongedLegion == null || !troop.BelongedLegion.Troops.Contains(troop))
                {
                    troop.AI();
                }
            }
            TroopsQueue.BuildQueue();

            foreach (var architecture in Architectures.Values)
            {
                architecture.HireFinished = false;
                architecture.HasManualHire = false;
                architecture.TodayPersonArriveNote = false;
            }
        }

        public void FireDayEvent()
        {
            var positions = new List<Point>();

            foreach (var point in FirePositions)
            {
                if (GameObject.GetChance(Session.Parameters.FireStayProb))
                {
                    positions.Add(point);
                }
            }

            foreach (var point in positions)
            {
                ClearPositionFire(point);
            }

            positions = FirePositions.ToList();
            foreach (Point point in positions)
            {
                FireSpread(point);
            }
        }

        public void FireSpread(Point position)
        {
            GameArea area = GameArea.GetArea(position, 1, false);
            foreach (Point point in area.Area)
            {
                if ((point != position) && this.IsFireVaild(point, false, MilitaryType.Infantry))
                {
                    if (this.PositionIsOnFire(point))
                    {
                        continue;
                    }
                    int chance = 0;
                    switch (this.GetTerrainKindByPosition(position))
                    {
                        case TerrainKind.Plain:
                            chance = 3;
                            break;

                        case TerrainKind.Grassland:
                            chance = 4;
                            break;

                        case TerrainKind.Forrest:
                            chance = 10;
                            break;

                        case TerrainKind.Mountain:
                            chance = 6;
                            break;
                    }
                    if (GameObject.GetChance((int)(chance * Session.Parameters.FireSpreadProbMultiply)))
                    {
                        this.SetPositionOnFire(point);
                        Troop troopByPosition = this.GetTroopByPosition(point);
                        if (troopByPosition != null)
                        {
                            troopByPosition.BurntBySpreadFire();
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 根据位置获取可用粮道
        /// </summary>
        /// <param name="position"></param>
        /// <returns></returns>
        public List<Routeway> GetActiveRoutewayListByPosition(Point position)
        {
            if (PositionOutOfRange(position)) return new List<Routeway>();

            var tileRouteways = MapTileData[position.X, position.Y].TileRouteways;

            if (tileRouteways == null) return new List<Routeway>();

            var result = tileRouteways.Where(x => x.IsActive || x.IsPointActive(position)).ToList();

            return result;
        }

        public Architecture GetArchitectureByPosition(Point position)
        {
            if (PositionOutOfRange(position)) return null;

            return MapTileData[position.X, position.Y].TileArchitecture;
        }

        public Architecture GetArchitectureByPositionNoCheck(Point position)
        {
            return MapTileData[position.X, position.Y].TileArchitecture;
        }

        public GameArea GetAreaWithinDistance(Point centre, int distance, bool includingCentre)
        {
            GameArea area = new GameArea();
            for (int i = -distance; i <= distance; i++)
            {
                for (int j = -distance; j <= distance; j++)
                {
                    Point fromPosition = new Point(centre.X + i, centre.Y + j);
                    if ((includingCentre || !(fromPosition == centre)) && (this.GetDistance(fromPosition, centre) <= distance))
                    {
                        area.AddPoint(fromPosition);
                    }
                }
            }
            return area;
        }

        public Point GetClosestPoint(GameArea area, Point fromPosition)
        {
            int simpleDistance = 0, minSimpleDistance = int.MaxValue;
            double distance = 0, minDistance = double.MaxValue;
            Point point = new Point();
            foreach (Point point2 in area.Area)
            {
                simpleDistance = this.GetSimpleDistance(fromPosition, point2);
                if (simpleDistance <= minSimpleDistance)
                {
                    distance = this.GetDistance(fromPosition, point2);
                    if (distance < minDistance)
                    {
                        minSimpleDistance = simpleDistance;
                        minDistance = distance;
                        point = point2;
                    }
                }
            }
            return point;
        }

        public void GetClosestPointsBetweenTwoAreas(GameArea area1, GameArea area2, out Point? out1, out Point? out2)
        {
            out1 = null;
            out2 = null;
            int simpleDistance = 0, minSimpleDistance = int.MaxValue;
            double distance = 0, minDistance = double.MaxValue;
            foreach (Point point in area1.Area)
            {
                foreach (Point point2 in area2.Area)
                {
                    simpleDistance = this.GetSimpleDistance(point, point2);
                    if (simpleDistance <= minSimpleDistance)
                    {
                        distance = this.GetDistance(point, point2);
                        if (distance < minDistance)
                        {
                            minSimpleDistance = simpleDistance;
                            minDistance = distance;
                            out1 = new Point?(point);
                            out2 = new Point?(point2);
                        }
                    }
                }
            }
        }

        public Point? GetClosestPosition(List<Point> points, List<Point> orientations)
        {
            Point? nullable = null;
            int num = int.MaxValue;

            foreach (var point in points)
            {
                int num2 = 0;
                foreach (var otherPoint in orientations)
                {
                    num2 += GetSimpleDistance(point, otherPoint);
                }
                if (num2 < num)
                {
                    num = num2;
                    nullable = new Point?(point);
                }
            }
            return nullable;
        }

        public string GetCoordinateString(Point position)
        {
            return (position.X + "," + position.Y);
        }

        public double GetResourceConsumptionRate(Architecture a, Troop b)
        {
            return this.GetDistance(b.Position, a.ArchitectureArea) / 50.0 + 1;
        }

        public double GetResourceConsumptionRate(Architecture a, Architecture b)
        {
            return this.GetDistance(a.ArchitectureArea, b.ArchitectureArea) / 150.0 + 1;
        }

        public double GetDistance(GameArea fromArea, GameArea toArea)
        {
            // 上面这段浪费太多时间O(n^2)，下面仅需要O(1)，一个非常近似的值已经足够
            double distance = GetDistance(fromArea.Centre, toArea.Centre);

            if (distance < 0) return 0;

            distance -= (1 + Math.Sqrt(2 * fromArea.Count + 1)) / 2;
            distance -= (1 + Math.Sqrt(2 * toArea.Count + 1)) / 2;

            return distance;
        }

        public double GetDistance(Point fromPosition, GameArea toArea)
        {
            // O(1) instead of O(n)
            double distance = GetDistance(fromPosition, toArea.Centre);

            distance -= (1 + Math.Sqrt(2 * toArea.Count + 1)) / 2;

            return distance;
        }

        public double GetDistance(Point fromPosition, Point toPosition)
        {
            return Math.Sqrt(Math.Pow(toPosition.X - fromPosition.X, 2) + Math.Pow(toPosition.Y - fromPosition.Y, 2));
        }

        public Point? GetFarthestPosition(List<Point> points, List<Point> orientations)
        {
            Point? nullable = null;
            int num = int.MinValue;
            foreach (var point in points)
            {
                int num2 = 0;
                foreach (Point otherPoint in orientations)
                {
                    num2 += GetSimpleDistance(point, otherPoint);
                }
                if (num2 > num)
                {
                    num = num2;
                    nullable = new Point?(point);
                }
            }
            return nullable;
        } 

        public List<Architecture> GetHighViewingArchitecturesByPosition(Point position)
        {
            var result = new List<Architecture>();

            if (PositionOutOfRange(position)) return result;

            var architectures = MapTileData[position.X, position.Y].HighViewingArchitectures;

            if (architectures == null) return result;

            foreach (var architecture in architectures)
            {
                result.Add(architecture);
            }

            return result;
        }

        public string GetPlayerInfo()
        {
            string defaultInfo = "电脑";

            int playerCount = PlayerFactions.Count;

            if (CurrentPlayer == null || playerCount == 0) return defaultInfo;

            defaultInfo = playerCount > 1 ? $"{CurrentPlayer.Name} 等" : CurrentPlayer.Name;

            return defaultInfo;
        }

        //public Texture2D GetPortrait(float id)
        //{
        //    return Session.MainGame.mainGameScreen.GetPortrait(id);
        //}

        public int GetPositionHostileOffencingDiscredit(Troop troop, Point position)
        {
            return this.MapTileData[position.X, position.Y].GetPositionHostileOffencingDiscredit(troop);
        }

        public int GetPositionMapCost(Faction faction, Point position)
        {
            Architecture architectureByPositionNoCheck = this.GetArchitectureByPositionNoCheck(position);
            if (architectureByPositionNoCheck != null)
            {
                if ((architectureByPositionNoCheck.Endurance > 0) && (architectureByPositionNoCheck.BelongedFaction != faction))
                {
                    return 0xdac;
                }
                return 5;
            }
            Troop troopByPositionNoCheck = this.GetTroopByPositionNoCheck(position);
            if (troopByPositionNoCheck != null)
            {
                if (!((faction != null) && (faction.IsFriendly(troopByPositionNoCheck.BelongedFaction) || faction.HasMilitaryPassage(troopByPositionNoCheck.BelongedFaction))))
                {
                    return 0xdac;
                }
                return 0;
            }
            if (this.PositionIsOnFire(position))
            {
                return 10;
            }
            return 0;
        }

        public Point GetProperDestination(Point from, Point to)
        {
            double distance = this.GetDistance(from, to);
            if (distance > 15.0)
            {
                return new Point(from.X + ((int)(((double)((to.X - from.X) * 15)) / distance)), from.Y + ((int)(((double)((to.Y - from.Y) * 15)) / distance)));
            }
            return to;
        }

        public int GetReturnDays(Point destination, GameArea fromArea)
        {
            int num = (int)Math.Ceiling((double)(this.GetDistance(destination, this.GetClosestPoint(fromArea, destination)) / 10.0));
            num *= 2;
            if (num == 0)
            {
                num = 1;
            }
            return num;
        }

        public List<Architecture> GetRoutewayArchitecturesByPosition(Routeway routeway, Point position)
        {
            var result = new List<Architecture>();

            if (PositionOutOfRange(position)) return result;

            foreach (var architecture in routeway.BelongedFaction.Architectures)
            {
                if (architecture != routeway.StartArchitecture && architecture.GetRoutewayStartArea().HasPoint(position))
                {
                    result.Add(architecture);
                }
            }

            return result;
        }

        public Routeway GetRoutewayByPosition(Point position)
        {
            if (this.PositionOutOfRange(position))
            {
                return null;
            }
            if (this.MapTileData[position.X, position.Y].TileRouteways == null)
            {
                return null;
            }
            if (this.MapTileData[position.X, position.Y].TileRouteways.Count == 0)
            {
                return null;
            }
            return this.MapTileData[position.X, position.Y].TileRouteways[0];
        }

        public Routeway GetRoutewayByPositionAndFaction(Point position, Faction faction)
        {
            if (!this.PositionOutOfRange(position))
            {
                if (this.MapTileData[position.X, position.Y].TileRouteways == null)
                {
                    return null;
                }
                foreach (Routeway routeway in this.MapTileData[position.X, position.Y].TileRouteways)
                {
                    if (((routeway.BelongedFaction == faction) && (routeway.StartArchitecture != null)) && ((((routeway.DestinationArchitecture == null) || !routeway.StartArchitecture.BelongedSection.AIDetail.AutoRun) || routeway.Building) || (routeway.LastActivePointIndex >= 0)))
                    {
                        return routeway;
                    }
                }
            }
            return null;
        }

        public List<Routeway> GetRoutewaysByPositionAndFaction(Point position, Faction faction)
        {
            List<Routeway> list = new List<Routeway>();
            if (!this.PositionOutOfRange(position))
            {
                if (this.MapTileData[position.X, position.Y].TileRouteways == null)
                {
                    return list;
                }
                foreach (Routeway routeway in this.MapTileData[position.X, position.Y].TileRouteways)
                {
                    if (routeway.BelongedFaction == faction)
                    {
                        list.Add(routeway);
                    }
                }
            }
            return list;
        }

        public int GetSimpleDistance(Point from, Point to)
        {
            return Math.Abs(from.X - to.X) + Math.Abs(from.Y - to.Y);
        }

        public int GetSingleWayDays(Point destination, GameArea fromArea)
        {
            int num = (int)Math.Ceiling((double)(this.GetDistance(destination, this.GetClosestPoint(fromArea, destination)) / 10.0));
            if (num == 0)
            {
                num = 1;
            }
            return num;
        }

        //public Texture2D GetSmallPortrait(float id)
        //{
        //    return Session.MainGame.mainGameScreen.GetSmallPortrait(id);
        //}

        //public Texture2D GetTroopPortrait(float id)
        //{
        //    return Session.MainGame.mainGameScreen.GetTroopPortrait(id);
        //}
        //public Texture2D GetFullPortrait(float id)
        //{
        //    return Session.MainGame.mainGameScreen.GetFullPortrait(id);
        //}

        public List<Architecture> GetSupplyArchitecturesByPositionAndFaction(Point position, Faction faction)
        {
            var result = new List<Architecture>();

            if (PositionOutOfRange(position)) return result;
            
            var architectures = MapTileData[position.X, position.Y].SupplyingArchitectures;

            if (architectures == null) return result;
            
            foreach (var architecture in architectures)
            {
                //if (faction.IsFriendly(architecture.BelongedFaction))
                if (faction == architecture.BelongedFaction)
                {
                    result.Add(architecture);
                }
            }

            return result;
        }

        public List<RoutePoint> GetSupplyRoutePointsByPositionAndFaction(Point position, Faction faction)
        {
            var result = new List<RoutePoint>();

            if (PositionOutOfRange(position)) return result;

            var routePoints = MapTileData[position.X, position.Y].SupplyingRoutePoints;
            if (routePoints == null) return result;

            foreach (var point in routePoints)
            {
                if (point.BelongedRouteway.IsSupporting(faction))
                {
                    result.Add(point);
                }
            }

            return result;
        }

        public TerrainDetail GetTerrainDetailByPosition(Point position)
        {
            TerrainDetail terrainDetail = null;

            if (!PositionOutOfRange(position))
            {
                var terrainId = ScenarioMap.MapData[position.X, position.Y];

                GameCommonData.AllTerrainDetails.TryGetValue(terrainId, out terrainDetail);
            }

            return terrainDetail;
        }

        public TerrainDetail GetTerrainDetailByPositionNoCheck(Point position)
        {
            var terrainId = ScenarioMap.MapData[position.X, position.Y];

            GameCommonData.AllTerrainDetails.TryGetValue(terrainId, out var terrainDetail);

            return terrainDetail;
        }

        public TerrainKind GetTerrainKindByPosition(Point position)
        {
            if (PositionOutOfRange(position))
            {
                return TerrainKind.None;
            }
            return (TerrainKind)ScenarioMap.MapData[position.X, position.Y];
        }

        public TerrainKind GetTerrainKindByPositionNoCheck(Point position)
        {
            return (TerrainKind)ScenarioMap.MapData[position.X, position.Y];
        }

        public string GetTerrainNameByPosition(Point position)
        {
            TerrainDetail terrainDetail = null;

            if (!PositionOutOfRange(position))
            {
                var terrainId = ScenarioMap.MapData[position.X, position.Y];

                GameCommonData.AllTerrainDetails.TryGetValue(terrainId, out terrainDetail);
            }

            return terrainDetail?.Name ?? "----";
        }

        public int GetTransferFundDays(Architecture from, Architecture to)
        {
            //return (int)Math.Ceiling(this.GetDistance(from.ArchitectureArea, to.ArchitectureArea) / 2.5);
            return (int)Math.Ceiling(this.GetDistance(from.ArchitectureArea, to.ArchitectureArea) / 2.5);
        }


        public Troop GetTroopByPosition(Point position)
        {
            if (PositionOutOfRange(position)) return null;
            
            return MapTileData[position.X, position.Y].TileTroop;
        }

        public Troop GetTroopByPositionNoCheck(Point position)
        {
            return this.MapTileData[position.X, position.Y].TileTroop;
        }

        public List<Architecture> GetViewingArchitecturesByPosition(Point position)
        {
            var result = new List<Architecture>();

            if (PositionOutOfRange(position)) return result;

            var architectures = MapTileData[position.X, position.Y].ViewingArchitectures;

            if (architectures == null) return result;
            
            result.AddRange(architectures);

            return result;
        }

        public int GetWaterPositionMapCost(MilitaryKind kind, Point position)
        {
            if (ScenarioMap.MapData[position.X, position.Y] == 6)
            {
                if (Session.GlobalVariables.LandArmyCanGoDownWater)
                {
                    return 0;
                }

                if (this.GetArchitectureByPositionNoCheck(position) != null)
                {
                    return 0;
                }
                if (kind.Type == MilitaryType.Navy)
                {
                    return 0;
                }
                int num = 0;
                Point point = new Point(position.X - 1, position.Y);
                if (!(this.PositionOutOfRange(point) || (ScenarioMap.MapData[point.X, point.Y] != 6)))
                {
                    num++;
                }
                Point point2 = new Point(position.X, position.Y - 1);
                if (!(this.PositionOutOfRange(point2) || (ScenarioMap.MapData[point2.X, point2.Y] != 6)))
                {
                    num++;
                }
                Point point3 = new Point(position.X + 1, position.Y);
                if (!(this.PositionOutOfRange(point3) || (ScenarioMap.MapData[point3.X, point3.Y] != 6)))
                {
                    num++;
                }
                if (num > 2)
                {
                    return 0xdac;
                }
                Point point4 = new Point(position.X, position.Y + 1);
                if (!(this.PositionOutOfRange(point4) || (ScenarioMap.MapData[point4.X, point4.Y] != 6)))
                {
                    num++;
                }
                if (num > 2)
                {
                    return 0xdac;
                }
            }
            else
            {
                if (kind.Type != MilitaryType.Navy || kind.IsShell || kind.IsTransport)
                {
                    return 0;
                }

                Architecture a = this.GetArchitectureByPositionNoCheck(position);
                if (a != null && !a.Kind.ShipCanEnter)
                {
                    return 0xdac;
                }
            }
            return 0;
        }

        private bool HasSameIdealFaction(Person person)
        {
            if (person.BelongedFaction != null && person.BelongedFaction.Leader == person) return true;

            foreach (var faction in Factions.Values)
            {
                if (faction.Leader != null && faction.Leader.Ideal == person.Ideal)
                {
                    return true;
                }
            }

            return false;
        }

        public int HostileContactingTroopsCount(Faction faction, Point position)
        {
            if (this.PositionOutOfRange(position))
            {
                return 0;
            }
            return this.MapTileData[position.X, position.Y].HostileContactingTroopsCount(faction);
        }

        public int HostileOffencingTroopsCount(Faction faction, Point position)
        {
            if (this.PositionOutOfRange(position))
            {
                return 0;
            }
            return this.MapTileData[position.X, position.Y].HostileOffencingTroopsCount(faction);
        }

        public int HostileViewingTroopsCount(Faction faction, Point position)
        {
            if (this.PositionOutOfRange(position))
            {
                return 0;
            }
            return this.MapTileData[position.X, position.Y].HostileViewingTroopsCount(faction);
        }

        public void InitialGameData()
        {
            this.InitializeSectionData();
            this.InitializeRoutewayData();
            this.InitializeArchitectureData();
            this.InitializeMilitariesData();
            this.InitializeTroopData();
            this.InitializeCaptiveData();
            this.InitializePersonData();
            //this.InitializeSpyMessageData();

            var persons = AllPersons.Values;
            foreach (var person in AllPersons.Values)
            {
                foreach (var title in person.UniqueTitles)
                {
                    title.Persons.Add(person);
                }

                foreach (var militaryKind in person.UniqueMilitaryKinds)
                {
                    militaryKind.Persons.Add(person);
                }
            }

            if (Session.GlobalVariables.RemoveSpouseIfNotAvailable)
            {
                foreach (var person in persons)
                {
                    if (!person.Available && person.Spouse != null && !person.Spouse.Available)
                    {
                        person.suoshurenwuList.Remove(person.Spouse);
                        person.Spouse = null;
                    }
                }
            }

            Session.Parameters.MigrateData();

            /*
            this.GameProgressCaution = new GameFreeText.FreeText(new System.Drawing.Font("宋体", 16f), new Color(1f, 1f, 1f));
            this.GameProgressCaution.Text = "——";
            this.GameProgressCaution.Align=TextAlign.Middle;
            */
        }

        public void InitializeArchitectureMapTile()
        {
            var architectures = Architectures.Values;

            foreach (var architecture in Architectures.Values)
            {
                foreach (var point in architecture.ArchitectureArea.Area)
                {
                    MapTileData[point.X, point.Y].TileArchitecture = architecture;
                }
            }

            foreach (var architecture in architectures)
            {
                SetMapTileArchitecture(architecture);
            }
        }

        private void InitializeArchitectureData()
        {
            var architectures = Architectures.Values;

            foreach (var architecture in architectures)
            {
                architecture.PlanArchitecture = Architectures.GetValueOrDefault(architecture.PlanArchitectureID);
                architecture.TransferFundArchitecture = Architectures.GetValueOrDefault(architecture.TransferFundArchitectureID);
                architecture.TransferFoodArchitecture = Architectures.GetValueOrDefault(architecture.TransferFoodArchitectureID);
                architecture.DefensiveLegion = Legions.GetValueOrDefault(architecture.DefensiveLegionID);
                architecture.RobberTroop = Troops.GetValueOrDefault(architecture.RobberTroopID);
            }

            bool redoLinks = false;
            foreach (var architecture in architectures)
            {
                architecture.AILandLinks = StaticMethods.LoadFromString(Architectures, architecture.AILandLinksString).Values.ToList();
                architecture.AIWaterLinks = StaticMethods.LoadFromString(Architectures, architecture.AIWaterLinksString).Values.ToList();
            }

            foreach (var architecture2 in architectures)
            {
                if (architecture2.AILandLinks.Count == 0 && architecture2.AIWaterLinks.Count == 0)
                {
                    redoLinks = true;
                    break;
                }
            }

            if (redoLinks)
            {
                foreach (var architecture2 in architectures)
                {
                    architecture2.AILandLinks.Clear();
                    architecture2.AIWaterLinks.Clear();
                }
                foreach (var architecture2 in architectures)
                {
                    architecture2.FindLinks(architectures.ToList());
                }
            }

            foreach (var architecture in architectures)
            {
                if (architecture.BelongedFaction != null)
                {
                    architecture.CheckIsFrontLine();
                }
                architecture.GenerateAllAILinkNodes(2);
            }
            foreach (var architecture in architectures)
            {
                if (architecture.BelongedFaction != null)
                {
                    architecture.CheckIsPotentialFrontLine();
                }
            }

            /*foreach (Architecture a in this.Architectures)
            {
                foreach (LinkNode i in a.AILandLinks)
                {
                    Point? p1;
                    Point? p2;
                    this.GetClosestPointsBetweenTwoAreas(a.ArchitectureArea, i.A.ArchitectureArea, out p1, out p2);

                    if (p1 != null && p2 != null){
                        Military m = new Military();
                        Troop t = new Troop();

                        t.pathFinder.GetFirstTierPath(p1.Value, p2.Value);
                        this.pathCache[new PathCacheKey(a, i.A)] = new List<Point>(t.FirstTierPath);
                    }
                }
            }*/
        }

        private void InitializeCaptiveData()
        {
            var captives = GetCaptives();

            foreach (var captive in captives)
            {
                captive.CaptiveFactionID = captive.CaptiveFactionID;
                captive.RansomArchitecture = Architectures.GetValueOrDefault(captive.RansomArchitectureID);
            }
        }

        private void InitializeFactionData()
        {
            foreach (var faction in Factions.Values)
            {
                faction.EnsureValidCapital();
                faction.PrepareData();
            }
        }

        public void InitializeMapData()
        {
            this.MapTileData = new TileData[ScenarioMap.MapDimensions.X, ScenarioMap.MapDimensions.Y];
            this.PenalizedMapData = new int[ScenarioMap.MapDimensions.X, ScenarioMap.MapDimensions.Y];
        }

        private void InitializeMilitaryData()
        {
            foreach (var military in Militaries.Values)
            {
                if (military.ShelledMilitaryID >= 0)
                {
                    military.SetShelledMilitary(Militaries.GetValueOrDefault(military.ShelledMilitaryID));
                }
            }
        }

        private void InitializePersonData()
        {
            foreach (var person in AllPersons.Values)
            {
                person.ConvincingPerson = AllPersons.GetValueOrDefault(person.ConvincingPersonID);
            }
        }

        private void InitializeRoutewayData()
        {
            foreach (var routeway in Routeways.Values)
            {
                routeway.RefreshRoutewayPointsData();
            }
        }

        public void InitializeScenarioPlayerFactions(List<int> factionIds)
        {
            var factions = new List<Faction>();

            foreach (var id in factionIds)
            {
                if (Factions.ContainsKey(id))
                {
                    factions.Add(Factions[id]);
                }
            }

            PlayerFactions = factions;
        }

        private void InitializeSectionData()
        {
            foreach (var section in Sections.Values)
            {
                section.OrientationFaction = Factions.GetValueOrDefault(section.OrientationFactionID);
                section.OrientationSection = Sections.GetValueOrDefault(section.OrientationSectionID);
                section.OrientationState = States.GetValueOrDefault(section.OrientationStateID);
                section.OrientationArchitecture = Architectures.GetValueOrDefault(section.OrientationArchitectureID);
            }

            // 旧存档里外交转交的城可能还留在原势力军区
            foreach (var faction in Factions.Values)
            {
                faction.RepairSections();
            }
        }

        /*
        private void InitializeSpyMessageData()
        {
            foreach (SpyMessage message in this.SpyMessages)
            {
                if (message.MessageFactionID >= 0)
                {
                    message.MessageFaction = this.Factions.GetGameObject(message.MessageFactionID) as Faction;
                }
                if (message.MessageArchitectureID >= 0)
                {
                    message.MessageArchitecture = this.Architectures.GetGameObject(message.MessageArchitectureID) as Architecture;
                }
            }
        }
        */

        private void InitializeTroopData()
        {
            var toRemove = new List<Troop>();

            foreach (var troop in Troops.Values)
            {
                if (troop.Leader == null || troop.Army == null || troop.Army.Kind == null)
                {
                    toRemove.Add(troop);
                }
                else if (troop.Persons.Count == 0)
                {
                    troop.Leader.LocationTroop = troop;
                }
            }

            foreach (var troop in toRemove)
            {
                if (troop.BelongedFaction != null)
                {
                    troop.BelongedFaction.RemoveTroop(troop);
                }
                troop.BelongedLegion?.RemoveTroop(troop);
                Troops.Remove(troop.ID);
            }

            foreach (var troop in Troops.Values)
            {
                troop.Initialize();
            }

            foreach (var troopEvent in TroopEvents.Values)
            {
                troopEvent.AfterHappenedEvent = TroopEvents.GetValueOrDefault(troopEvent.AfterEventHappened);
            }
        }

        private void InitializeMilitariesData()
        {
            var toRemove = new List<Military>();

            foreach (var military in Militaries.Values)
            {
                if (military.Kind == null)
                {
                    toRemove.Add(military);
                }
            }

            foreach (var military in toRemove)
            {
                if (military.BelongedArchitecture != null)
                {
                    military.BelongedArchitecture.RemoveMilitary(military);
                }
                Militaries.Remove(military.ID);
            }
        }

        public bool IsCurrentPlayer(Faction faction)
        {
            return (this.CurrentPlayer == faction);
        }

        public bool IsFireVaild(Point position, bool typevalid, MilitaryType type)
        {
            if (this.GetArchitectureByPosition(position) != null)
            {
                return false;
            }
            TerrainKind terrainKindByPosition = this.GetTerrainKindByPosition(position);
            return (((typevalid && (type == MilitaryType.Navy)) && (terrainKindByPosition == TerrainKind.Water)) || ((((terrainKindByPosition == TerrainKind.Plain) || (terrainKindByPosition == TerrainKind.Grassland)) || (terrainKindByPosition == TerrainKind.Forrest)) || (terrainKindByPosition == TerrainKind.Mountain)));
        }

        public bool IsLastPlayer(Faction faction)
        {
            if (faction == null) return false;

            foreach (var otherFaction in PlayerFactions)
            {
                if (otherFaction != faction && !otherFaction.Passed)
                {
                    return false;
                }
            }
            return true;
        }

        public bool IsPlayer(Faction faction)
        {
            return faction != null && PlayerFactions.Contains(faction);
        }

        public bool HasAIResourceBonus(Section section)
        {
            if (Session.GlobalVariables.PlayerAutoSectionHasAIResourceBonus)
            {
                return section != null && (!IsPlayer(section.BelongedFaction) || !section.AIDetail.AutoRun);
            }
            else
            {
                return section != null && !IsPlayer(section.BelongedFaction);
            }
        }

        public bool IsPlayerControlling()
        {
            return (((this.CurrentPlayer != null) && (this.CurrentFaction == this.CurrentPlayer)) && this.CurrentPlayer.Controlling);
        }

        public bool IsPositionDisplayable(Point position)
        {
            return (Session.MainGame.mainGameScreen.TileInScreen(position) && ((Session.GlobalVariables.SkyEye || (this.CurrentPlayer == null)) || this.CurrentPlayer.IsPositionKnown(position)));
        }

        public bool IsPositionEmpty(Point position)
        {
            if (this.PositionIsArchitecture(position))
            {
                return false;
            }
            if (this.PositionIsTroop(position))
            {
                return false;
            }
            return true;
        }

        public bool IsPositionMovable(Point position, Faction faction)
        {
            if (this.PositionIsTroop(position))
            {
                return false;
            }
            Architecture architectureByPosition = this.GetArchitectureByPosition(position);
            return ((architectureByPosition == null) || (architectureByPosition.BelongedFaction == faction));
        }

        public bool IsTheBottomTroop(Troop troop)
        {
            return (this.MapTileData[troop.Position.X, troop.Position.Y].TileTroop == troop);
        }

        public bool IsTroopViewingPosition(Troop troop, Point position)
        {
            if (this.PositionOutOfRange(position))
            {
                return false;
            }
            return this.MapTileData[position.X, position.Y].IsTroopViewing(troop);
        }

        public bool IsWaterPositionRoutewayable(Point position)
        {
            if (ScenarioMap.MapData[position.X, position.Y] == 6)
            {
                int num = 0;
                Point point = new Point(position.X - 1, position.Y);
                if (!(this.PositionOutOfRange(point) || (ScenarioMap.MapData[point.X, point.Y] != 6)))
                {
                    num++;
                }
                Point point2 = new Point(position.X, position.Y - 1);
                if (!(this.PositionOutOfRange(point2) || (ScenarioMap.MapData[point2.X, point2.Y] != 6)))
                {
                    num++;
                }
                Point point3 = new Point(position.X + 1, position.Y);
                if (!(this.PositionOutOfRange(point3) || (ScenarioMap.MapData[point3.X, point3.Y] != 6)))
                {
                    num++;
                }
                if (num > 2)
                {
                    return false;
                }
                Point point4 = new Point(position.X, position.Y + 1);
                if (!(this.PositionOutOfRange(point4) || (ScenarioMap.MapData[point4.X, point4.Y] != 6)))
                {
                    num++;
                }
                if (num > 2)
                {
                    return false;
                }
            }
            return true;
        }

        public bool SaveAvail() => IsPlayerControlling() && EnableLoadAndSave && !Session.GlobalVariables.HardcoreMode;
       
        public bool LoadAvail() => IsPlayerControlling() && EnableLoadAndSave && !Session.GlobalVariables.HardcoreMode;

        public bool IsInCaptiveList(int personId)
        {
            var captives = GetCaptives();
            foreach (var captive in captives)
            {
                if (captive.CaptivePerson.ID == personId)
                {
                    return true;
                }
            }

            return false;
        }
        
        public static CommonData ProcessCommonData(CommonData commonData)
        {
            commonData.NumberGenerator = new CombatNumberGenerator();

            commonData.TroopAnimations = new TroopAnimation();

            // TODO: CommonData需移除InfluenceTable
            var allInfluences = commonData.AllInfluences;
            var allConditions = commonData.AllConditions;

            LoadGameCommonData();

            var allTitleKinds = commonData.AllTitleKinds;
            foreach (var title in commonData.AllTitles.Values)
            {
                if (allTitleKinds.TryGetValue(title.KindId, out var titleKind))
                {
                    title.Kind = titleKind;
                }
                else
                {
                    logger.Error($"称号Id:[{title.ID}]没有对应称号类别");
                }
            }

            foreach (var influence in allInfluences.Values ?? Enumerable.Empty<Influence>())
            {
                influence.Init();
            }

            foreach (var facilityKind in commonData.AllFacilityKinds.Values)
            {
                facilityKind.AIBuildConditionWeight = Condition.LoadConditionWeightFromString(allConditions, facilityKind.AIBuildConditionWeightString);
            }

            foreach (var facilityLevel in commonData.AllFacilityKindLevels.Values)
            {
                facilityLevel.Influences = StaticMethods.LoadFromString(allInfluences, facilityLevel.InfluencesString).Values.ToList();
                facilityLevel.Conditions = StaticMethods.LoadFromString(allConditions, facilityLevel.ConditionTableString).Values.ToList();
            }
            commonData.GroupedFacilityKindLevels = commonData.AllFacilityKindLevels.Values
                .GroupBy(x => x.KindId)
                .ToDictionary(g => g.Key, g => g.OrderBy(x => x.Level).ToList());

            foreach (var technique in commonData.AllTechniques.Values)
            {
                technique.Influences = StaticMethods.LoadFromString(allInfluences, technique.InfluencesString).Values.ToList();
                technique.Conditions = StaticMethods.LoadFromString(allConditions, technique.ConditionTableString).Values.ToList();
                technique.AIConditionWeight = Condition.LoadConditionWeightFromString(allConditions, technique.AIConditionWeightString);
            }

            foreach (var skill in commonData.AllSkills.Values)
            {
                skill.Influences = StaticMethods.LoadFromString(allInfluences, skill.InfluencesString);
                skill.Conditions = StaticMethods.LoadFromString(allConditions, skill.ConditionTableString).Values.ToList();
            }

            foreach (var title in commonData.AllTitles.Values)
            {
                title.Influences = StaticMethods.LoadFromString(allInfluences, title.InfluencesString);
                title.Conditions = StaticMethods.LoadFromString(allConditions, title.ConditionTableString, out var missingPersonCond).Values.ToList();
                title.ArchitectureConditions = StaticMethods.LoadFromString(allConditions, title.ArchitectureConditionsString, out var missingArchCond).Values.ToList();
                title.FactionConditions = StaticMethods.LoadFromString(allConditions, title.FactionConditionsString, out var missingFactionCond).Values.ToList();
                title.HasUnresolvedLearnCondition = missingPersonCond || missingArchCond || missingFactionCond;
                title.LoseConditions = StaticMethods.LoadFromString(allConditions, title.LoseConditionsString).Values.ToList();
                title.GenerateConditions = StaticMethods.LoadFromString(allConditions, title.GenerateConditionsString).Values.ToList();
            }

            EngineerBlueprint.EnsureEngineerCommonData(commonData);

            foreach (var militaryKind in commonData.AllMilitaryKinds.Values)
            {
                militaryKind.Influences = StaticMethods.LoadFromString(allInfluences, militaryKind.InfluencesString).Values.ToList();
                militaryKind.CreateConditions = StaticMethods.LoadFromString(allConditions, militaryKind.CreateConditionsString).Values.ToList();
                militaryKind.AICreateArchitectureConditionWeight = Condition.LoadConditionWeightFromString(allConditions, militaryKind.AICreateArchitectureConditionWeightString);
                militaryKind.AIUpgradeArchitectureConditionWeight = Condition.LoadConditionWeightFromString(allConditions, militaryKind.AIUpgradeArchitectureConditionWeightString);
                militaryKind.AIUpgradeLeaderConditionWeight = Condition.LoadConditionWeightFromString(allConditions, militaryKind.AIUpgradeLeaderConditionWeightString);
                militaryKind.AILeaderConditionWeight = Condition.LoadConditionWeightFromString(allConditions, militaryKind.AILeaderConditionWeightString);
                militaryKind.Successor = StaticMethods.LoadFromString(commonData.AllMilitaryKinds, militaryKind.SuccessorString).Values.ToList();
            }

            foreach (var combatMethod in commonData.AllCombatMethods.Values)
            {
                combatMethod.Influences = StaticMethods.LoadFromString(allInfluences, combatMethod.InfluencesString).Values.ToList();
                combatMethod.CastConditions = StaticMethods.LoadFromString(allConditions, combatMethod.CastConditionsString).Values.ToList();
                combatMethod.AIConditionWeightSelf = Condition.LoadConditionWeightFromString(allConditions, combatMethod.AIConditionWeightSelfString);
                combatMethod.AIConditionWeightEnemy = Condition.LoadConditionWeightFromString(allConditions, combatMethod.AIConditionWeightEnemyString);
            }

            foreach (var stunt in commonData.AllStunts.Values)
            {
                stunt.Influences = StaticMethods.LoadFromString(allInfluences, stunt.InfluencesString);
                stunt.CastConditions = StaticMethods.LoadFromString(allConditions, stunt.CastConditionsString).Values.ToList();
                stunt.LearnConditions = StaticMethods.LoadFromString(allConditions, stunt.LearnConditionsString).Values.ToList();
                stunt.AIConditions = StaticMethods.LoadFromString(allConditions, stunt.AIConditionsString).Values.ToList();
            }

            foreach (var stratagem in commonData.AllStratagems.Values)
            {
                stratagem.Influences = StaticMethods.LoadFromString(allInfluences, stratagem.InfluencesString).Values.ToList();
                stratagem.CastConditions = StaticMethods.LoadFromString(allConditions, stratagem.CastConditionsString).Values.ToList();
                stratagem.AIConditionWeightSelf = Condition.LoadConditionWeightFromString(allConditions, stratagem.AIConditionWeightSelfString);
                stratagem.AIConditionWeightEnemy = Condition.LoadConditionWeightFromString(allConditions, stratagem.AIConditionWeightEnemyString);
            }

            foreach (var statusEffect in commonData.AllStatusEffects.Values)
            {
                statusEffect.Influences = StaticMethods.LoadFromString(allInfluences, statusEffect.InfluenceString).Values.ToList();
            }

            return commonData;
        }

        public void LoadData(string scenarioName, bool fromScenario)
        {
            string scenarioPath = fromScenario ? GetScenarioPath(scenarioName) : GetSavePath(scenarioName);

            using var archive = GameDataArchive.Open(scenarioPath);

            var facilities = archive.Load<List<FacilityConfig>>("Facilities.json");
            var informations = archive.Load<List<InformationConfig>>("Informations.json");
            var architectures = archive.Load<List<ArchitectureConfig>>("Architectures.json");
            var persons = archive.Load<List<PersonConfig>>("Persons.json");
            var states = archive.Load<List<StateConfig>>("States.json");
            var legions = archive.Load<List<LegionConfig>>("Legions.json");
            var regions = archive.Load<List<RegionConfig>>("Regions.json");
            var sections = archive.Load<List<SectionConfig>>("Sections.json");
            var militaries = archive.Load<List<MilitaryConfig>>("Militaries.json");
            var routeways = archive.Load<List<RoutewayConfig>>("Routeways.json");
            var troops = archive.Load<List<TroopConfig>>("Troops.json");
            var factions = archive.Load<List<FactionConfig>>("Factions.json");
            var captives = archive.Load<List<CaptiveConfig>>("Captives.json");
            var diplomaticRelations = archive.Load<List<DiplomaticRelationConfig>>("DiplomaticRelations.json");
            var diplomacyRecords = archive.Load<List<DiplomacyRecordConfig>>("DiplomacyRecords.json");
            var firePositions = archive.Load<List<Point>>("FirePositions.json");
            var noFoodPositions = archive.Load<List<NoFoodConfig>>("NoFoodPositions.json");
            var personRelations = archive.Load<List<PersonRelationConfig>>("PersonRelations.json");
            var treasures = archive.Load<List<TreasureConfig>>("Treasures.json");
            var troopEvents = archive.Load<List<TroopEventConfig>>("TroopEvents.json");
            var biographies = archive.Load<List<BiographyConfig>>("Biographies.json");
            var events = archive.Load<List<EventConfig>>("Events.json");
            var yearTables = archive.Load<List<YearTableConfig>>("YearTables.json");
            var baseData = archive.Load<GameScenarioConfig>("GameScenarios.json");
            // 剧本或存档可选自带 Provinces.json 以覆盖 CommonData 中的默认历史州郡
            CustomProvinceMapConfig = archive.Load<ProvinceMapConfig>("Provinces.json");

            Facilities = facilities.Select(x => new Facility(x)).ToDictionary(x => x.ID);
            Informations = informations.Select(x => new Information(x)).ToDictionary(x => x.ID);
            Architectures = architectures.Select(x => new Architecture(x)).ToDictionary(x => x.ID);
            AllPersons = persons.Select(x => new Person(x)).ToDictionary(x => x.ID);
            States = states.Select(x => new State(x)).ToDictionary(x => x.ID);
            Legions = legions.Select(x => new Legion(x)).ToDictionary(x => x.ID);
            Regions = regions.Select(x => new Region(x)).ToDictionary(x => x.ID);
            Sections = sections.Select(x => new Section(x)).ToDictionary(x => x.ID);
            Militaries = militaries.Select(x => new Military(x)).ToDictionary(x => x.ID);
            Routeways = routeways.Select(x => new Routeway(x)).ToDictionary(x => x.ID);
            Troops = troops.Select(x => new Troop(x)).ToDictionary(x => x.ID);
            Factions = factions.Select(x => new Faction(x)).ToDictionary(x => x.ID);
            captiveData = captives.Select(x => new Captive(x)).ToList();
            DiplomaticRelations = diplomaticRelations.Select(x => new DiplomaticRelation(x)).ToDictionary(x => GetDiplomaticRelationKey(x.RelationFaction1ID, x.RelationFaction2ID));
            DiplomacyRecords = diplomacyRecords != null ? diplomacyRecords.Select(x => new DiplomacyRecord(x)).ToList() : new List<DiplomacyRecord>();
            FirePositions = firePositions.ToHashSet();
            NoFoodPositions = noFoodPositions.Select(x => new NoFoodPosition(x)).ToDictionary(x => x.Position, x => x.Days);
            PersonRelationIds = personRelations.Select(x => new PersonIDRelation(x)).ToList();
            Treasures = treasures.Select(x => new Treasure(x)).ToDictionary(x => x.ID);
            TroopEvents = troopEvents.Select(x => new TroopEvent(x)).ToDictionary(x => x.ID);
            AllBiographies = biographies.Select(x => new Biography(x)).ToDictionary(x => x.ID);
            AllEvents = events.Select(x => new Event(x)).ToDictionary(x => x.ID);
            YearTableEntries = yearTables.Select(x => new YearTableEntry(x)).ToList();

            MOD = baseData.Mod;
            AiBattlingArchitectureStrings = baseData.AIBattlingArchitectureStrings;
            FatherIds = baseData.FatherIds;
            MotherIds = baseData.MotherIds;
            SpouseIds = baseData.SpouseIds;
            BrotherIds = baseData.BrotherIds;
            SuoshuIds = baseData.SuoshuIds;
            CloseIds = baseData.CloseIds;
            HatedIds = baseData.HatedIds;
            MarriageGranterId = baseData.MarriageGranterId;
            PlayerList = baseData.PlayerList;
            Date = new GameDate(baseData.Date);
            CurrentPlayerID = baseData.CurrentPlayerID;
            PlayerInfo = baseData.PlayerInfo;
            ScenarioDescription = baseData.ScenarioDescription;
            ScenarioTitle = baseData.ScenarioTitle;
            UsingOwnCommonData = baseData.UsingOwnCommonData;
            GameTime = baseData.GameTime;
            DaySince = baseData.DaySince;
            ScenarioMap = new Map(baseData.ScenarioMap);

            // 存档读取游戏配置
            if (!fromScenario)
            {
                Parameters = new Parameters(baseData.Parameters);
                GlobalVariables = new GlobalVariables(baseData.GlobalVariables);
            }
            else
            {
                // 剧本预设的年龄有效（如280虚构剧本强制关闭），开局时覆盖玩家选项
                ScenarioPersonNaturalDeath = baseData.GlobalVariables?.PersonNaturalDeath;
            }
        }

        public List<string> ProcessScenarioData(bool fromScenario, bool editing = false)  //读剧本和读存档都调用了此函数
        {
            var errorMsg = new List<string>();

            Init();
            
            scenarioJustLoaded = true;

            ScenarioMap.LoadMapData(ScenarioMap.MapDataString, ScenarioMap.MapDimensions.X, ScenarioMap.MapDimensions.Y);
            ScenarioMap.Init();

            // if (Platform.PlatFormType == PlatFormType.Android || Platform.PlatFormType == PlatFormType.iOS || Platform.PlatFormType == PlatFormType.Win)
            // {
            //     ScenarioMap.TileWidth = 50;
            //     ScenarioMap.TileHeight = 50;
            // }

            foreach (var state in States.Values)
            {
                state.ContactStates = StaticMethods.LoadFromString(States, state.ContactStatesString).Values.ToList();
            }

            foreach (var region in Regions.Values)
            {
                var regionStates = StaticMethods.LoadFromString(States, region.StatesListString).Values.ToList();
                foreach (var item in regionStates)
                {
                    item.LinkedRegion = region;
                }
                region.States = regionStates;
            }

            foreach (var person in AllPersons.Values)
            {
                List<string> errors = new List<string>();

                person.Init();

                if (GameCommonData.AllIdealTendencyKinds.TryGetValue(person.IdealTendencyIDString, out var idealTendencyKind))
                {
                    person.IdealTendency = idealTendencyKind;
                }

                if (GameCommonData.AllCharacterKinds.TryGetValue(person.PCharacter, out var characterKind))
                {
                    person.Character = characterKind;
                }

                person.UniqueMilitaryKinds = StaticMethods.LoadFromString(GameCommonData.AllMilitaryKinds, person.UniqueMilitaryKindsString).Values.ToList();
                person.UniqueTitles = StaticMethods.LoadFromString(GameCommonData.AllTitles, person.UniqueTitlesString).Values.ToList();

                //errors.AddRange(person.Guanzhis.LoadFromString(this.GameCommonData.AllTitles, reader["Guanzhis"].ToString()));

                person.Skills = StaticMethods.LoadFromString(GameCommonData.AllSkills, person.SkillsString);

                if (GameCommonData.AllTitles.TryGetValue(person.StudyingTitleString, out var title))
                {
                    person.StudyingTitle = title;
                }

                person.RealTitles = StaticMethods.LoadFromString(GameCommonData.AllTitles, person.RealTitlesString).Values.ToList();

                // TODO: catch里无法命中
                // try
                // {
                //     person.RealTitles = StaticMethods.LoadFromString<Title>(GameCommonData.AllTitles, person.RealTitlesString).Values.ToList();
                // }
                // catch
                // {
                //     if (GameCommonData.AllTitles.TryGetValue(person.PersonalTitleString, out var title1))
                //     {
                //         person.RealTitles.Add(title1);
                //     }

                //     if (GameCommonData.AllTitles.TryGetValue(person.CombatTitleString, out var title2))
                //     {
                //         person.RealTitles.Add(title2);
                //     }
                // }

                person.Stunts = StaticMethods.LoadFromString(GameCommonData.AllStunts, person.StuntsString);

                if (GameCommonData.AllStunts.TryGetValue(person.StudyingStuntString, out var stunt))
                {
                    person.StudyingStunt = stunt;
                }

                if (GameCommonData.AllTrainPolicies.TryGetValue(person.TrainPolicyIDString, out var trainPolicy))
                {
                    person.TrainPolicy = trainPolicy;
                }

                person.WaitForFeiZi = AllPersons.GetValueOrDefault(person.waitForFeiziId);
                person.PreferredTroopPersons = StaticMethods.LoadFromString(AllPersons, person.preferredTroopPersonsString).Values.ToList();

                // Persons.AddPersonWithEvent(person, false);  //所有武将，并加载武将事件

                // this.AllChildren.Add(person, person.NumberOfChildren);

                if (person.Available && person.Alive)
                {
                    AvailablePersons.Add(person.ID, person);
                }
            }

            foreach (var (childrenId, fatherId) in FatherIds)
            {
                if (AllPersons.ContainsKey(childrenId) && AllPersons.ContainsKey(fatherId))
                {
                    AllPersons[childrenId].Father = AllPersons[fatherId];
                }
            }

            foreach (var (childrenId, motherId) in MotherIds)
            {
                if (AllPersons.ContainsKey(childrenId) && AllPersons.ContainsKey(motherId))
                {
                    AllPersons[childrenId].Mother = AllPersons[motherId];
                }
            }

            foreach (var (key, value) in SpouseIds)
            {
                var person1 = AllPersons.GetValueOrDefault(key);
                var person2 = AllPersons.GetValueOrDefault(value);

                if (person1 != null && person2 != null)
                {
                    person1.Spouse = person2;

                    if (fromScenario)
                    {
                        person1.EnsureRelationAtLeast(person2, Session.Parameters.VeryCloseThreshold);
                    }
                }
            }

            foreach (var (key, ids) in BrotherIds)
            {
                var person = AllPersons.GetValueOrDefault(key);

                if (person == null)
                {
                    logger.Information($"兄弟关系的人物Id: [{key}]不存在");
                    continue;
                }

                foreach (var id in ids)
                {
                    var brother = AllPersons.GetValueOrDefault(id);

                    if (brother != null)
                    {
                        person.Brothers.Add(brother);

                        if (fromScenario)
                        {
                            person.EnsureRelationAtLeast(brother, Session.Parameters.VeryCloseThreshold);
                        }
                    }
                    else
                    {
                        logger.Information($"兄弟关系的兄弟人物Id: [{id}]不存在");
                    }
                }

                // if (ids.Length == 1 && ids[0] != -1)
                // {
                //     foreach (KeyValuePair<int, int[]> j in BrotherIds)
                //     {
                //         if (j.Value.Length > 0 && ids[0] == j.Value[0])
                //         {
                //             Person p = this.Persons.GetGameObject(i.Key) as Person;
                //             Person q = this.Persons.GetGameObject(j.Key) as Person;
                //             if (p != null)
                //             {
                //                 p.Brothers.Add(q);
                //                 if (q != null && fromScenario)
                //                 {
                //                     p.EnsureRelationAtLeast(q, Session.Parameters.VeryCloseThreshold);
                //                 }
                //             }
                //         }
                //     }
                // }
                // else
                // {
                //     var person = AllPersons.GetValueOrDefault(key);

                //     if (person == null)
                //     {
                //         logger.Error($"兄弟关系的人物Id: [{key}]不存在");
                //         continue;
                //     }

                //     foreach (var id in ids)
                //     {
                //         var brother = AllPersons.GetValueOrDefault(id);

                //         if (brother != null)
                //         {
                //             person.Brothers.Add(brother);
                            
                //             if (fromScenario)
                //             {
                //                 person.EnsureRelationAtLeast(brother, Session.Parameters.VeryCloseThreshold);
                //             }
                //         }
                //         else
                //         {
                //             logger.Error($"兄弟关系的兄弟人物Id: [{id}]不存在");
                //         }
                //     }
                // }
            }

            foreach (var (key, ids) in CloseIds)
            {
                var person = AllPersons.GetValueOrDefault(key);

                if (person == null)
                {
                    logger.Information($"亲密关系的人物Id: [{key}]不存在");
                    continue;
                }

                foreach (var id in ids)
                {
                    var closePerson = AllPersons.GetValueOrDefault(id);

                    if (closePerson != null)
                    {
                        person.AddClose(closePerson);
                    }
                    else
                    {
                        logger.Information($"亲密关系的亲爱人物Id: [{id}]不存在");
                    }
                }
            }

            foreach (var (key, ids) in HatedIds)
            {
                var person = AllPersons.GetValueOrDefault(key);

                if (person == null)
                {
                    logger.Information($"厌恶关系的人物Id: [{key}]不存在");
                    continue;
                }

                foreach (var id in ids)
                {
                    var hatedPerson = AllPersons.GetValueOrDefault(id);

                    if (hatedPerson != null)
                    {
                        person.AddHated(hatedPerson);
                    }
                    else
                    {
                        logger.Information($"厌恶关系的厌恶人物Id: [{id}]不存在");
                    }
                }
            }

            foreach (var (key, ids) in SuoshuIds)
            {
                var person = AllPersons.GetValueOrDefault(key);

                if (person == null)
                {
                    logger.Information($"所属关系的人物Id: [{key}]不存在");
                    continue;
                }

                foreach (var id in ids)
                {
                    var belongedPerson = AllPersons.GetValueOrDefault(id);

                    if (belongedPerson != null)
                    {
                        person.suoshurenwuList.Add(belongedPerson);
                    }
                    else
                    {
                        logger.Information($"所属关系的所属人物Id: [{id}]不存在");
                    }
                }
            }

            foreach (var (id, otherId) in MarriageGranterId)
            {
                var person = AllPersons.GetValueOrDefault(id);
                var otherPerson = AllPersons.GetValueOrDefault(otherId);

                if (person != null && otherPerson != null)
                {
                    person.marriageGranter = otherPerson;
                }
            }

            foreach (var person in AllPersons.Values)
            {
                var spouse = person.Spouse;

                if (spouse != null && !person.suoshurenwuList.Contains(spouse))
                {
                    person.suoshurenwuList.Add(spouse);
                    person.Spouse.suoshurenwuList.Add(person);
                }
            }

            foreach (var (id, biography) in AllBiographies)
            {
                var person = AllPersons.GetValueOrDefault(id);

                if (person == null) continue;

                biography.MilitaryKinds = StaticMethods.LoadFromString(GameCommonData.AllMilitaryKinds, biography.MilitaryKindsString).Values.ToList();

                if (biography.MilitaryKinds.Count == 0)
                {
                    logger.Error($"列传人物Id: [{id}]没有基本兵种。");
                }

                person.PersonBiography = biography;
            }

            foreach (var person in AllPersons.Values)
            {
                if (person.PersonBiography == null)
                {
                    var biography = new Biography
                    {
                        ID = person.ID,
                        FactionColor = 52,
                        Brief = "",
                        History = "",
                        Romance = "",
                        InGame = "",
                    };
                    biography.AddBasicMilitaryKinds();

                    person.PersonBiography = biography;
                    AllBiographies.Add(biography.ID, biography);
                }
            }

            foreach (var relation in PersonRelationIds)
            {
                var id = relation.PersonID1;
                var otherId = relation.PersonID2;

                var person = AllPersons.GetValueOrDefault(id);
                var otherPerson = AllPersons.GetValueOrDefault(otherId);
                
                if (person != null && otherPerson != null)
                {
                    person.SetRelation(otherPerson, relation.Relation);
                }

                if (person == null)
                {
                    logger.Information($"人物关系, 人物Id: [{id}]不存在");
                }
                if (otherPerson == null)
                {
                    logger.Information($"人物关系, 其他人物Id: [{otherId}]不存在");
                }
            }

            if (captiveData != null && !editing)
            {
                foreach (var captive in captiveData.ToList())
                {
                    var personId = captive.CaptivePersonID;
                    var person = AllPersons.GetValueOrDefault(personId);
                    if (person == null)
                    {
                        logger.Information($"俘虏Id: [{captive.ID}], 人物Id: [{personId}]不存在");
                        continue;
                    }
                    else
                    {
                        person.BelongedCaptive = captive;
                        person.Status = PersonStatus.Captive;
                        captive.CaptivePersonID = person.ID;
                    }
                }
            }

            foreach (var military in Militaries.Values)
            {
                military.Init();

                var kindId = military.KindID;
                if (!GameCommonData.AllMilitaryKinds.ContainsKey(kindId))
                {
                    logger.Information($"编队Id: [{military.ID}], 军队Id: [{kindId}]不存在");
                    continue;
                }

                var person = AllPersons.GetValueOrDefault(military.RecruitmentPersonID);
                if (person != null)
                {
                    person.RecruitMilitary(military);
                }

                //foreach (Person p in this.Persons)
                //{
                //    if (p.ID == military.RecruitmentPersonID)
                //    {
                //        //p.RecruitmentMilitary = military;
                //        p.RecruitMilitary(military);
                //    }
                //}
            }

            this.InitializeMilitaryData();

            var captiveDict = captiveData.ToDictionary(x => x.ID);

            // 处理建筑数据
            foreach (var architecture in Architectures.Values)
            {
                List<string> e = new List<string>();

                architecture.Init();
                
                // 建筑类型
                if (GameCommonData.AllArchitectureKinds.TryGetValue(architecture.KindId, out var kind))
                {
                    architecture.Kind = kind;
                }
                else
                {
                    logger.Information($"建筑种类Id：{architecture.KindId}, 不存在");
                }

                var architectureId = architecture.ID;
                var stateId = architecture.StateID;

                var state = States.GetValueOrDefault(stateId);
                if (state != null)
                {
                    state.Architectures.Add(architecture);
                    state.LinkedRegion.Architectures.Add(architecture);
                    
                    if (state.StateAdminID == architectureId)
                    {
                        state.StateAdmin = architecture;
                    }
                    if (state.LinkedRegion.RegionCoreID == architectureId)
                    {
                        state.LinkedRegion.RegionCore = architecture;
                    }

                    architecture.LocationState = state;
                }
                else
                {
                    logger.Information($"州域Id: [{stateId}]不存在");
                }

                architecture.Characteristics = StaticMethods.LoadFromString(GameCommonData.AllInfluences, architecture.CharacteristicsString);
                architecture.ResourceKinds = StaticMethods.LoadFromString(GameCommonData.AllResourceKinds, architecture.ResourceKindsString);

                architecture.LoadFromString(architecture.ArchitectureArea, architecture.ArchitectureAreaString);

                //if (architecture.ArchitectureArea == null)
                //{
                //    architecture.ArchitectureArea = new GameArea();
                //}

                //if (architecture.ArchitectureArea.Area == null)
                //{
                //    architecture.ArchitectureArea.Area = new List<Point>();
                //}

                //architecture.PersonsString = reader["Persons"].ToString();
                //architecture.MovingPersonsString = reader["MovingPersons"].ToString();
                //architecture.NoFactionPersonsString = reader["NoFactionPersons"].ToString();
                //architecture.NoFactionMovingPersonsString = reader["NoFactionMovingPersons"].ToString();
                //architecture.feiziliebiaoString = reader["feiziliebiao"].ToString();

                e.AddRange(architecture.LoadPersonsFromString(AllPersons, architecture.PersonsString, PersonStatus.Normal));
                e.AddRange(architecture.LoadPersonsFromString(AllPersons, architecture.MovingPersonsString, PersonStatus.Moving));
                e.AddRange(architecture.LoadPersonsFromString(AllPersons, architecture.NoFactionPersonsString, PersonStatus.NoFaction));
                e.AddRange(architecture.LoadPersonsFromString(AllPersons, architecture.NoFactionMovingPersonsString, PersonStatus.NoFactionMoving));
                e.AddRange(architecture.LoadPersonsFromString(AllPersons, architecture.feiziliebiaoString, PersonStatus.Princess));

                var architectureMilitaries = StaticMethods.LoadFromString(Militaries, architecture.MilitariesString).Values.ToList();
                architecture.InitMilitaries(architectureMilitaries);

                architecture.Facilities = StaticMethods.LoadFromString(Facilities, architecture.FacilitiesString).Values.ToList();

                architecture.InitFundPacks();
                architecture.InitFoodPacks();
                architecture.InitPoplationPacks();

                e.AddRange(architecture.LoadMilitaryPopulationPacksFromString(architecture.MilitaryPopulationPacksString));

                var architectureCaptives = StaticMethods.LoadFromString(captiveDict, architecture.CaptivesString).Values;
                foreach (var captive in architectureCaptives)
                {
                    var captivePerson = captive.CaptivePerson;

                    if (captivePerson == null) continue;

                    captivePerson.LocationArchitecture = architecture;
                    captivePerson.LocationTroop = null;
                    captivePerson.Status = PersonStatus.Captive;
                }

                //architecture.AILandLinksString = reader["AILandLinks"].ToString();
                //architecture.AIWaterLinksString = reader["AIWaterLinks"].ToString();

                if (GameCommonData.AllDisasterKinds.TryGetValue(architecture.zainan.zainanleixing, out var disasterKind))
                {
                    architecture.zainan.DisasterKind = disasterKind;
                }
                else
                {
                    architecture.youzainan = false;
                }

                // 初始化情报
                var formations = StaticMethods.LoadFromString(Informations, architecture.InformationsString).Values.ToList();

                foreach (var item in formations)
                {
                    item.BelongedArchitecture = architecture;
                }
                architecture.Informations = formations;

                architecture.AIBattlingArchitectures = new();

                if (e.Count > 0)
                {
                    errorMsg.Add("建筑ID" + architecture.ID + "：");
                    errorMsg.AddRange(e);
                }
                //else
                //{
                    // this.Architectures.AddArchitectureWithEvent(architecture, false);
                //}

            }

            foreach (var (key, arrays) in AiBattlingArchitectureStrings)
            {
                var architecture = Architectures.GetValueOrDefault(key);

                if (architecture == null) continue;

                foreach (int i in arrays)
                {
                    architecture.AIBattlingArchitectures.Add(Architectures.GetValueOrDefault(i));
                }
            }

            foreach(var routeway in Routeways.Values)
            {
                routeway.Init();

                var startArchitecture = Architectures.GetValueOrDefault(routeway.StartArchitectureString);
                if (startArchitecture == null)
                {
                    logger.Information($"建筑Id: {routeway.StartArchitectureString}不存在");
                }

                startArchitecture.Routeways.Add(routeway);
                routeway.StartArchitecture = startArchitecture;
                routeway.EndArchitecture = Architectures.GetValueOrDefault(routeway.EndArchitectureString);
                routeway.DestinationArchitecture = Architectures.GetValueOrDefault(routeway.DestinationArchitectureString);
                routeway.BelongedFaction = Factions.GetValueOrDefault(routeway.BelongedFactionString);

                //routeway.LoadRoutePointsFromString(reader["Points"].ToString());

                //this.Routeways.AddRoutewayWithEvent(routeway);
            }

            TroopsQueue.Init();
            
            foreach (var troop in Troops.Values)
            {
                List<string> errors = new List<string>();

                troop.Init();

                troop.StartingArchitecture = Architectures.GetValueOrDefault(troop.StartingArchitectureString);

                if (troop.StartingArchitecture == null)
                {
                    logger.Information($"部队出发地Id: [{troop.StartingArchitectureString}]不存在");
                }

                //troop.PersonsString = reader["Persons"].ToString();
                //troop.LeaderIDString = (short)reader["LeaderID"];

                errors.AddRange(troop.LoadPersonsFromString(this.AllPersons, troop.PersonsString, troop.LeaderIDString));

                //troop.MilitaryID = (short)reader["MilitaryID"];
                //if (this.Militaries.GetGameObject(troop.MilitaryID) == null)
                //{
                //    errors.Add("编队ID" + troop.MilitaryID + "不存在");
                //}

                var troopCaptives = StaticMethods.LoadFromString(captiveDict, troop.CaptivesString).Values;
                foreach (var captive in troopCaptives)
                {
                    troop.AddCaptive(captive);
                }

                troop.EventInfluences = StaticMethods.LoadFromString(GameCommonData.AllInfluences, troop.EventInfluencesString).Values.ToList();

                troop.CombatMethods = StaticMethods.LoadFromString(GameCommonData.AllCombatMethods, troop.CombatMethodsString);

                if (GameCommonData.AllStunts.TryGetValue(troop.CurrentStuntIDString, out var stunt))
                {
                    troop.CurrentStunt = stunt;
                }

                if (GameCommonData.AllStratagems.TryGetValue(troop.CurrentStratagemID, out var stratagem))
                {
                    troop.CurrentStratagem = stratagem;
                }

                if (errors.Count > 0)
                {
                    errors.Add("部队ID" + troop.ID + "：");
                    errorMsg.AddRange(errors);
                }

                // if (troop.Army != null && !editing)//取消编辑器人物气泡事件，以便于可以存档
                // {
                //     this.Troops.AddTroopWithEvent(troop, false);
                // }
            }

            foreach(var legion in Legions.Values)
            {
                legion.StartArchitecture = Architectures.GetValueOrDefault(legion.StartArchitectureString);
                legion.WillArchitecture = Architectures.GetValueOrDefault(legion.WillArchitectureString);
                legion.PreferredRouteway = Routeways.GetValueOrDefault(legion.PreferredRoutewayString);

                //legion.InformationDestination = StaticMethods.LoadFromString(reader["InformationDestination"].ToString());

                legion.CoreTroop = Troops.GetValueOrDefault(legion.CoreTroopString);

                var legionTroops = StaticMethods.LoadFromString(Troops, legion.TroopsString).Values.ToList();
                legion.InitTroops(legionTroops);
            }

            foreach (var section in Sections.Values)
            {
                if (GameCommonData.AllSectionAIDetails.TryGetValue(section.AIDetailIDString, out var sectionAIDetail))
                {
                    section.AIDetail = sectionAIDetail;
                }
                else
                {
                    logger.Information($"军区委任类型Id: [{section.AIDetailIDString}]不存在");
                }

                var sectionArchitectures = StaticMethods.LoadFromString(Architectures, section.ArchitecturesString).Values.ToList();
                foreach (var architecture in sectionArchitectures)
                {
                    architecture.BelongedSection = section;
                }
                section.Architectures = sectionArchitectures;
            }

            foreach (var faction in Factions.Values)
            {
                List<string> e = new List<string>();

                faction.Init();

                var factionArchitectures = StaticMethods.LoadFromString(Architectures, faction.ArchitecturesString).Values.ToList();
                faction.InitArchitectures(factionArchitectures);

                var factionSections = StaticMethods.LoadFromString(Sections, faction.SectionsString).Values.ToList();
                faction.InitSections(factionSections);

                var factionTroops = StaticMethods.LoadFromString(Troops, faction.TroopListString).Values.ToList();
                faction.InitTroops(factionTroops);

                // 初始化情报
                var formations = StaticMethods.LoadFromString(Informations, faction.InformationsString).Values.ToList();

                foreach (var item in formations)
                {
                    item.BelongedFaction = faction;
                }
                faction.Informations = formations;

                // 初始化粮道
                var factionRouteways = StaticMethods.LoadFromString(Routeways, faction.RoutewaysString).Values.ToList();
                faction.InitRouteways(factionRouteways);

                // 初始化军团
                var factionLegions = StaticMethods.LoadFromString(Legions, faction.LegionsString).Values.ToList();
                faction.InitLegions(factionLegions);

                var baseMilitaryKinds = StaticMethods.LoadFromString(GameCommonData.AllMilitaryKinds, faction.BaseMilitaryKindsString);
                if (baseMilitaryKinds.Count == 0)
                {
                    faction.AddBasicMilitaryKinds();
                }
                else
                {
                    faction.BaseMilitaryKinds = baseMilitaryKinds;
                }
                if (!faction.IsAlien)
                {
                    faction.AddMilitaryKind(EngineerBlueprint.EngineerKindId);
                }
                
                faction.AvailableTechniques = StaticMethods.LoadFromString(GameCommonData.AllTechniques, faction.AvailableTechniquesString);

                if (GameCommonData.AllTechniques.TryGetValue(faction.PlanTechniqueString, out var technique))
                {
                    faction.PlanTechnique = technique;
                }
                
                faction.TransferingMilitaries = StaticMethods.LoadFromString(Militaries, faction.TransferingMilitariesString).Values.ToList();
                foreach (var military in faction.TransferingMilitaries)
                {
                    if (military != null)
                    {
                        military.BelongedFaction = faction;
                    }
                }

                // e.AddRange(faction.LoadMilitariesFromString(this.Militaries, faction.MilitariesString.NullToString()));


                //faction.GetGeneratorPersonCountString = reader["GetGeneratorPersonCount"].ToString();
                e.AddRange(faction.LoadGeneratorPersonCountFromString(faction.GetGeneratorPersonCountString.NullToString()));

                //取消储君序列化，原有的方法会导致二次存档后储君为空
                var prince = AllPersons.GetValueOrDefault(faction.PrinceID);
               
                if (e.Count > 0)
                {
                    errorMsg.Add("势力ID" + faction.ID + "：");
                    errorMsg.AddRange(e);
                }
            }

            InitDiplomaticRelations();

            foreach (var treasure in Treasures.Values)
            {
                treasure.HidePlace = Architectures.GetValueOrDefault(treasure.HidePlaceIDString);

                treasure.BelongedPerson = AllPersons.GetValueOrDefault(treasure.BelongedPersonIDString);
                if (treasure.BelongedPerson != null)
                {
                    treasure.BelongedPerson.Treasures.Add(treasure);
                }

                treasure.Influences = StaticMethods.LoadFromString(GameCommonData.AllInfluences, treasure.InfluencesString);
            }

            foreach (var troopEvent in TroopEvents.Values)
            {
                troopEvent.Init();

                troopEvent.LaunchPerson = AllPersons.GetValueOrDefault(troopEvent.LaunchPersonString);

                troopEvent.Conditions = StaticMethods.LoadFromString(GameCommonData.AllConditions, troopEvent.ConditionsString).Values.ToList();

                troopEvent.LoadTargetPersonFromString(AllPersons, troopEvent.TargetPersonsString);

                troopEvent.SelfEffects = StaticMethods.LoadFromString(GameCommonData.AllTroopEventEffects, troopEvent.SelfEffectsString).Values.ToList();

                troopEvent.LoadEffectPersonFromString(AllPersons, GameCommonData.AllTroopEventEffects, troopEvent.EffectPersonsString);
                troopEvent.LoadEffectAreaFromString(GameCommonData.AllTroopEventEffects, troopEvent.EffectAreasString);

                troopEvent.LoadDialogFromString(AllPersons, troopEvent.dialogString);

                if (troopEvent.TryToShowString == null) troopEvent.TryToShowString = "";
            }

            foreach (var e in AllEvents.Values)
            {
                e.Init();

                e.person = e.LoadPersonIdFromString(AllPersons, e.personString);

                e.personCond = StaticMethods.LoadListFromString(GameCommonData.AllConditions, e.PersonCondString);
                
                e.Architectures = StaticMethods.LoadFromString(Architectures, e.architectureString).Values.ToList();

                e.architectureCond = StaticMethods.LoadFromString(GameCommonData.AllConditions, e.architectureCondString).Values.ToList();

                e.Factions = StaticMethods.LoadFromString(Factions, e.factionString).Values.ToList();

                e.factionCond = StaticMethods.LoadFromString(GameCommonData.AllConditions, e.factionCondString).Values.ToList();

                e.effect = StaticMethods.LoadListFromString(GameCommonData.AllEventEffects, e.effectString);

                e.architectureEffect = StaticMethods.LoadFromString(GameCommonData.AllEventEffects, e.architectureEffectString).Values.ToList();
                e.factionEffect = StaticMethods.LoadFromString(GameCommonData.AllEventEffects, e.factionEffectIDString).Values.ToList();

                if (e.dialogString != null)
                {
                    e.dialog = e.LoadDialogsFromString(e.dialogString);
                }

                e.yesEffect = StaticMethods.LoadListFromString(GameCommonData.AllEventEffects, e.yesEffectString);
                e.noEffect = StaticMethods.LoadListFromString(GameCommonData.AllEventEffects, e.noEffectString);

                if (e.yesdialogString != null)
                {
                    e.LoadyesDialogFromString(e.yesdialogString);
                }
                if (e.nodialogString != null)
                {
                    e.nodialog = e.LoadDialogsFromString(e.nodialogString);
                }

                e.yesArchitectureEffect = StaticMethods.LoadFromString(GameCommonData.AllEventEffects, e.yesArchitectureEffectString).Values.ToList();
                e.noArchitectureEffect = StaticMethods.LoadFromString(GameCommonData.AllEventEffects, e.noArchitectureEffectString).Values.ToList();

                if (e.scenBiographyString != null)
                {
                    e.scenBiography = e.LoadDialogsFromString(e.scenBiographyString);
                }

                if (e.TryToShowString == null) e.TryToShowString = "";
            }

            if(!editing)//这里不加条件的话，用剧本编辑器读取有错剧本时，可能出现游戏主程序能读剧本而编辑器打不开剧本的情况
            {
                foreach (var person in AllPersons.Values)
                {
                    if (person.Status == PersonStatus.Normal || person.Status == PersonStatus.Moving)
                    {
                        if (person.LocationArchitecture != null && person.LocationArchitecture.BelongedFaction == null)
                        {
                            logger.Error($"人物Id: [{person.ID}]在一座没有势力的城池仕官");
                            if (person.Status == PersonStatus.Normal)
                            {
                                person.Status = PersonStatus.NoFaction;
                            }
                            else
                            {
                                person.Status = PersonStatus.NoFactionMoving;
                            }
                        }
                    }
                    if (person.Status == PersonStatus.Moving || person.Status == PersonStatus.NoFactionMoving)
                    {
                        if (person.ArrivingDays <= 0)
                        {
                            logger.Error($"人物Id: [{person.ID}]正移动，但没有移动天数");
                            person.ArrivingDays = 1;
                        }
                    }
                    if (person.Available && person.Alive && person.LocationArchitecture == null && person.LocationTroop == null && (person.ID < 7000 || person.ID >= 8000))
                    {
                        if (person.Status != PersonStatus.Princess)
                        {
                            var architecture = Architectures.GetValueOrDefault(person.AvailableLocation);

                            if (architecture != null)
                            {
                                person.LocationArchitecture = architecture;

                                if (person.Status == PersonStatus.None)
                                {
                                    // 旧存档里出生即登场的子女没写进建筑人物名单，回到父母所在势力，不要变成在野
                                    var parentFaction = person.Mother?.BelongedFactionWithPrincess ?? person.Father?.BelongedFactionWithPrincess;
                                    if (parentFaction?.Capital != null)
                                    {
                                        person.LocationArchitecture = parentFaction.Capital;
                                        person.Status = PersonStatus.Normal;
                                    }
                                    else
                                    {
                                        person.Status = PersonStatus.NoFaction;
                                    }
                                }
                            }
                            else
                            {
                                logger.Error($"人物Id: [{person.ID}]已登场，但没有所属建筑");
                                person.Available = false;
                                person.Alive = false;
                                person.Status = PersonStatus.None;
                            }
                        }
                    }
                }
                ClearTempDic();
            }

            YearTable.Init(YearTableEntries);

            this.alterTransportShipAdaptibility();

            //using (TextWriter tw = new StreamWriter(SCENARIO_ERROR_TEXT_FILE))
            //{
            //    foreach (string s in errorMsg)
            //    {
            //        tw.WriteLine(s);
            //    }
            //}

            ExtensionInterface.call("Load", new Object[] { this });

            return errorMsg;
        }

        void ClearTempDic()
        {
            FatherIds.Clear();
            MotherIds.Clear();
            SpouseIds.Clear();
            BrotherIds.Clear();
            SuoshuIds.Clear();
            CloseIds.Clear();
            HatedIds.Clear();
            MarriageGranterId.Clear();
            PersonRelationIds.Clear();
        }
        
        private void alterTransportShipAdaptibility()
        {
            if (GameCommonData.AllMilitaryKinds.TryGetValue(28, out var militaryKind))
            {
                if (Session.GlobalVariables.LandArmyCanGoDownWater)
                {
                    militaryKind.OneAdaptabilityKind = 0;
                    /*militaryKind.PlainAdaptability = 5;
                    militaryKind.GrasslandAdaptability = 5;
                    militaryKind.ForrestAdaptability = 6;
                    militaryKind.MarshAdaptability = 100;
                    militaryKind.MountainAdaptability = 10;
                    militaryKind.WaterAdaptability = 5;
                    militaryKind.RidgeAdaptability = 100;
                    militaryKind.WastelandAdaptability = 6;
                    militaryKind.DesertAdaptability = 10;
                    militaryKind.CliffAdaptability = 7;*/
                }
                else
                {
                    militaryKind.OneAdaptabilityKind = 6;
                    militaryKind.PlainAdaptability = 100;
                    militaryKind.GrasslandAdaptability = 100;
                    militaryKind.ForrestAdaptability = 100;
                    militaryKind.MarshAdaptability = 100;
                    militaryKind.MountainAdaptability = 100;
                    //militaryKind.WaterAdaptability = 5;
                    militaryKind.RidgeAdaptability = 100;
                    militaryKind.WastelandAdaptability = 100;
                    militaryKind.DesertAdaptability = 100;
                    militaryKind.CliffAdaptability = 100;
                }
            }
        }

        private void ApplyInformations()
        {
            foreach (var information in Informations.Values)
            {
                information.Apply();
            }
        }

        public void ForceOptionsOnAutoplay()
        {
            if (PlayerFactions.Count == 0)
            {
                Session.GlobalVariables.SkyEye = true;
                Session.GlobalVariables.EnableCheat = true;
                Session.GlobalVariables.HardcoreMode = false;
            }
        }

        public void InitPluginsWithScenario(MainGameScreen screen)
        {
            foreach (GameObject plugin in screen.PluginList)
            {
                if (plugin is IScenarioAwarePlugin)
                {
                    ((IScenarioAwarePlugin)plugin).SetScenario();
                }
            }
        }

        private void MigrateScenario()
        {
            foreach (var architecture in Architectures.Values)
            {
                if (architecture.MilitaryPopulation == 0)
                {
                    architecture.MilitaryPopulation = (int)(architecture.Population * (0.25 + (500000 - architecture.Population) / 500000 * 0.25));
                }
            }
        }

        private void DeleteInvalidRelations()
        {
            foreach (var person in AllPersons.Values)
            {
                if (person.Spouse != null && !person.Spouse.Alive)
                {
                    person.Spouse = null;
                }

                if (person.Brothers != null)
                {
                    foreach (var brother in person.Brothers.ToList())
                    {
                        if (!brother.Alive)
                        {
                            person.Brothers.Remove(brother);
                        }
                    }
                }
            }
        }

        public void AfterLoadGameScenario(MainGameScreen screen)
        {
            MigrateScenario();

            DeleteInvalidRelations();

            this.InitPluginsWithScenario(screen);
            this.InitializeMapData();
            this.TroopAnimations.UpdateDirectionAnimations(ScenarioMap.TileWidth);
            this.ApplyFireTable();
            this.InitializeArchitectureMapTile();
            this.InitializeFactionData();
            this.ApplyInformations();
            this.Preparing = true;
            FactionsQueue.BuildQueue(true);
            ApplyFactionInfluences();
            ApplyArchitectureInfluences();
            ApplyPersonInfluences();
            this.Preparing = false;
            // 影响力要用到统治、民心上限，所以放在各种影响生效之后
            MapDetail.TerritoryCalculator.Initialize(this);
            MapDetail.ProvinceMap.Initialize(this);
            this.InitialGameData();
            Session.Parameters.InitBaseRates();

            if (this.OnAfterLoadScenario != null)
            {
                this.OnAfterLoadScenario();
            }

            this.LoadedFileName = "";

            this.sessionStartTime = DateTime.Now;
        }

        public void AfterLoadSaveFile(MainGameScreen screen)
        {
            this.InitPluginsWithScenario(screen);
            this.InitializeMapData();
            this.TroopAnimations.UpdateDirectionAnimations(ScenarioMap.TileWidth);
            this.ApplyFireTable();
            this.InitializeArchitectureMapTile();
            this.InitializeFactionData();
            this.ApplyInformations();
            this.Preparing = true;

            FactionsQueue.BuildQueue(true);  //待考慮效果
            
            ApplyFactionInfluences();        
            ApplyArchitectureInfluences();

            ApplyPersonInfluences();
            StripIneligibleOfficesForAllPersons();

            this.Preparing = false;

            MapDetail.TerritoryCalculator.Initialize(this);
            MapDetail.ProvinceMap.Initialize(this);

            this.InitialGameData();

            if (this.OnAfterLoadScenario != null)
            {
                this.OnAfterLoadScenario();
            }
            
            if (PlayerFactions.Count == 0)
            {
                oldDialogShowTime = Setting.Current.GlobalVariables.DialogShowTime;
                Setting.Current.GlobalVariables.DialogShowTime = 0;
            }
            else
            {
                //if (oldDialogShowTime >= 0)
                if (oldDialogShowTime > 0)
                {
                    Setting.Current.GlobalVariables.DialogShowTime = oldDialogShowTime;
                }
                else
                {
                    //Setting.Current.GlobalVariables.DialogShowTime = Session.globalVariablesBasic.DialogShowTime;
                }
            } 
            this.ForceOptionsOnAutoplay();

            this.sessionStartTime = DateTime.Now;
        }

        private void ApplyArchitectureInfluences()
        {
            foreach (var architecture in Architectures.Values)
            {
                architecture.ApplyInfluences();
            }
        }

        private void ApplyFactionInfluences()
        {
            foreach (var faction in Factions.Values)
            {
                faction.ApplyTechniques();
            }
        }

        public void AfterInit()
        {
            if (this.CurrentPlayer != null)
            {
                detectCurrentPlayerBattleState(this.CurrentPlayer, true);
                this.CurrentPlayer.RefreshImportantPerson();
            }
        }

        public void ApplyPersonInfluences()
        {
            foreach (var person in AllPersons.Values)
            {
                person.ApplyTitles();
                person.ApplySkills();
                person.ApplyStunts();
                person.ApplyAllTreasures();
            }
        }

        private int oldDialogShowTime = -1;

        private void AIMergeAgainstPlayer()
        {
            if (PlayerFactions.Count == 0 
                || Factions.Count < 3
                || !Session.GlobalVariables.PermitFactionMerge
                || Session.GlobalVariables.AIMergeAgainstPlayer < 0)
            {
                return;
            }

            Faction strongestAI = null;
            Faction strongestPlayer = null;
            int strongestAIPower = int.MinValue;
            int strongestPlayerPower = int.MinValue;

            foreach (var faction in Factions.Values)
            {
                if (IsPlayer(faction))
                {
                    if (faction.Power > strongestPlayerPower)
                    {
                        strongestPlayerPower = faction.Power;
                        strongestPlayer = faction;
                    }
                }
                else
                {
                    var adjacent = faction.GetAdjecentFactions();
                    bool nextToPlayer = false;
                    foreach (var g in adjacent)
                    {
                        if (IsPlayer(g) && GetDiplomaticRelation(faction.ID, g.ID) < -100)
                        {
                            nextToPlayer = true;
                            break;
                        }
                    }

                    if (!nextToPlayer) continue;

                    if (faction.Power > strongestAIPower)
                    {
                        strongestAIPower = faction.Power;
                        strongestAI = faction;
                    }
                }
            }

            if (strongestAI == null || strongestPlayer == null || strongestAIPower <= 0) return;


            if (GameObject.GetChance((int)(((float)strongestPlayerPower / strongestAIPower - Session.GlobalVariables.AIMergeAgainstPlayer) * 100)))
            {
                var factions = Factions.Values.ToList();
                factions.Sort((a, b) => b.Power.CompareTo(a.Power));

                Faction toMerge = null;
                foreach (var f in factions)
                {
                    if (this.IsPlayer(f) || f == strongestAI) continue;

                    if (!f.Leader.Hates(strongestAI.Leader))
                    {
                        if (GameObject.GetChance((int)(Person.GetIdealAttraction(strongestAI.Leader, f.Leader) + (float)strongestPlayerPower / strongestAIPower * 100)))
                        {
                            if (strongestAI.adjacentTo(f) && this.GetDiplomaticRelation(strongestAI.ID, f.ID) > 0)
                            {
                                toMerge = f;
                                break;
                            }
                        }
                    }
                }

                if (toMerge != null)
                {
                    if (toMerge.Power > strongestAI.Power)
                    {
                        Faction temp = toMerge;
                        toMerge = strongestAI;
                        strongestAI = temp;
                    }
                    Session.MainGame.mainGameScreen.OnAIMergeAgainstPlayer(strongestPlayer, strongestAI, toMerge);
                    YearTable.addChangeFactionEntry(Date, toMerge, strongestAI);

                    var rebelCandidates = toMerge.Persons.ToList();
                    toMerge.ChangeFaction(strongestAI);
                    toMerge.AfterChangeLeader(strongestAI, rebelCandidates, toMerge.Leader, strongestAI.Leader, isFactionMerge: true);
                }
            }

        }

        public void MonthPassedEvent()
        {
            ExtensionInterface.call("MonthEvent", new Object[] { this });

            this.AIMergeAgainstPlayer();

            DiplomacyTreatyHelper.SettleMonthlyTreaties(this);
            ResourceTradeHelper.SettleMonthlyTrade(this);
            FactionRebellionHelper.ProcessMonthlyRebellions(this);

            foreach (var faction in StaticMethods.GetRandomList(Factions.Values.ToList()))
            {
                faction.MonthEvent();
            }
            foreach (var person in AllPersons.Values)
            {
                person.TryToBeAvailable();
            }
            this.AddPreparedAvailablePersons();

            var randomPersons = StaticMethods.GetRandomList(AvailablePersons.Values.ToList());
            foreach (var person in randomPersons)
            {
                person.MonthEvent();
            }

            foreach (var architecture in StaticMethods.GetRandomList(Architectures.Values.ToList()))
            {
                architecture.MonthEvent();
            }

            DiplomacyTreatyHelper.SettleMonthlyEconomicTreaties(this);
        }

        private void AdjustGlobalPersonRelation()
        {
            var dayInTurn = Session.Parameters.DayInTurn;
            int outerBound = 120 / dayInTurn;
            int innerBound = 30 / dayInTurn;
            var relationSnapshot = new List<KeyValuePair<Person, int>>();

            foreach (var person in AvailablePersons.Values)
            {
                if (!person.Alive || GameObject.Random(outerBound) != 0) continue;

                if (person.BelongedFactionWithPrincess != null)
                {
                    foreach (var otherPerson in AvailablePersons.Values)
                    {
                        if (person == otherPerson || !otherPerson.Alive) continue;
                        if (GameObject.Random(innerBound) != 0) continue;

                        float likeability = Person.GetIdealAttraction(person, otherPerson) * 8 + otherPerson.Glamour * 0.75f + person.Glamour * 0.25f + otherPerson.PersonalLoyalty * 7.5f + person.PersonalLoyalty * 2.5f - (otherPerson.Ambition + person.Ambition) * 5 - 100;
                        bool sameLocation = person.SameLocationAs(otherPerson);

                        bool sameWork = sameLocation
                                        && ((person.Status == PersonStatus.Normal
                                             && otherPerson.Status == PersonStatus.Normal
                                             && (person.WorkKind == otherPerson.WorkKind || person.OutsideTask == otherPerson.OutsideTask))
                                        || (person.Status == PersonStatus.Princess && otherPerson.Status == PersonStatus.Princess));
                        float factor = 0.0f;

                        if (person.LocationTroop == otherPerson.LocationTroop && person.LocationTroop != null && otherPerson.LocationTroop != null)
                        {
                            factor = 3.0f;
                        }
                        else if (sameLocation && person.Hates(otherPerson) && person.Spouse == otherPerson && GameObject.GetChance(50))
                        {
                            factor = 3.0f;
                        }
                        else if (sameWork)
                        {
                            factor = 1.0f;
                        }
                        else if (sameLocation && GameObject.GetChance(50))
                        {
                            factor = 1.0f;
                        }
                        else if (person.BelongedFactionWithPrincess == otherPerson.BelongedFactionWithPrincess && GameObject.GetChance(20))
                        {
                            factor = 1.0f;
                        }

                        if (factor > 0)
                        {
                            int chance = (int)(likeability / 4);
                            float relationFactor = 6 * factor;
                            float adjust = 2 * factor;

                            if (GameObject.GetChance(chance))
                            {
                                person.AdjustRelation(otherPerson, relationFactor, adjust);
                                otherPerson.AdjustRelation(person, relationFactor, adjust);
                            }
                            else if (GameObject.GetChance(-chance))
                            {
                                person.AdjustRelation(otherPerson, -relationFactor, -adjust);
                                otherPerson.AdjustRelation(person, -relationFactor, -adjust);
                            }
                        }
                    }
                }

                // 仅遍历 person 实际拥有非零关系的条目进行死人清理和关系衰减（无需扫描全部 1300+ 人物）
                person.CopyRelationsTo(relationSnapshot);
                for (int i = 0; i < relationSnapshot.Count; i++)
                {
                    var otherPerson = relationSnapshot[i].Key;
                    var relation = relationSnapshot[i].Value;
                    if (otherPerson == null || otherPerson == person) continue;

                    if (!otherPerson.Alive)
                    {
                        person.SetRelation(otherPerson, 0);
                        otherPerson.SetRelation(person, 0);
                        continue;
                    }

                    if (relation > 0)
                    {
                        var chance = (5 - person.PersonalLoyalty) * 20 - 10;
                        if (!person.Closes(otherPerson) && GameObject.GetChance(chance))
                        {
                            float d = (float)Session.Parameters.CloseThreshold / Math.Max(10, relation);
                            if (person.LocationArchitecture == otherPerson.LocationArchitecture || person.LocationTroop == otherPerson.LocationTroop)
                            {
                                person.AdjustRelation(otherPerson, -d / 5f, 0);
                            }
                            else
                            {
                                person.AdjustRelation(otherPerson, -d / 12.5f, 0);
                            }

                            if (person.GetRelation(otherPerson) < 0)
                            {
                                person.SetRelation(otherPerson, 0);
                            }
                        }
                    }
                    else if (relation < 0)
                    {
                        if (person.Hates(otherPerson)) continue;

                        float d = Session.Parameters.HateThreshold / -relation / 5f;
                        if (person.Status == PersonStatus.Princess && otherPerson.Status == PersonStatus.Princess)
                        {
                            d *= 4;
                        }
                        if (person.LocationArchitecture == otherPerson.LocationArchitecture || person.LocationTroop == otherPerson.LocationTroop)
                        {
                            person.AdjustRelation(otherPerson, -d / 5f, 0);
                        }
                        else
                        {
                            person.AdjustRelation(otherPerson, -d / 12.5f, 0);
                        }

                        if (person.GetRelation(otherPerson) > 0)
                        {
                            person.SetRelation(otherPerson, 0);
                        }
                    }
                }
            }
        }

        public void MonthStartingEvent()
        {
        }

        public void SeasonChangeEvent()
        {
            if (!scenarioJustLoaded)
            {
                ExtensionInterface.call("SeasonEvent", new Object[] { this });

                int month = Date.Month;

                if ((month == 3 || month == 6 || month == 9 || month == 12) && Date.Day <= Session.Current.Scenario.Parameters.DayInTurn)
                {
                    foreach (var faction in StaticMethods.GetRandomList(Factions.Values.ToList()))
                    {
                        faction.SeasonEvent();
                    }
                    foreach (var architecture in StaticMethods.GetRandomList(Architectures.Values.ToList()))
                    {
                        architecture.DevelopSeason();
                    }
                }
            }
        }

        public bool MoreThanOneTroopOnPosition(Point position)
        {
            return (this.MapTileData[position.X, position.Y].TroopCount > 1);
        }

        public void NewFaction()
        {
            if (GameObject.Random(15) == 0)
            {
                NewFaction(AvailablePersons.Values.ToList());
            }
        }

        public void NewFaction(List<Person> candidates, bool leaderChange = false, bool nonInherited = false)
        {
            if (!Session.GlobalVariables.WujiangYoukenengDuli) return;

            bool rebellionEngineEnabled = FactionScaleHelper.Rebellion.Enabled;
            int rebellionMinArchs = FactionScaleHelper.Rebellion.MinFactionArchs;

            var list = new List<Person>();
            foreach (var person in candidates)
            {
                if (person == null) continue;
                var faction = person.BelongedFaction;
                // 日常定时扫描：已纳入 FactionRebellionHelper 管辖的大势力与玩家势力不再走旧引擎绕过冷却与预警
                if (faction != null && !leaderChange && rebellionEngineEnabled
                    && (IsPlayer(faction) || faction.ArchitectureCount >= rebellionMinArchs))
                {
                    continue;
                }

                if (person.YoukenengChuangjianXinShili())   //里面包含武将有可能独立的参数
                {
                    var ambition = 5 - person.Ambition;
                    var ambitionChance = ambition * ambition * ambition;

                    if ((person.Ambition > 1 && GameObject.Random(ambitionChance) == 0) 
                        || (faction != null && person.Hates(faction.Leader)))
                    {
                        list.Add(person);
                    }
                }
            }

            if (list.Count == 0) return;

            var p = StaticMethods.GetRandomItem(list);
            int cnt = 0;
            foreach (var person8 in list)
            {
                cnt++;
                if (!leaderChange && cnt > 1)
                {
                    break;
                }

                if (leaderChange)
                {
                    p = person8;
                }

                var location = p.BelongedArchitecture;
                var faction = p.BelongedFaction;
                if (location == null) continue;
                if (faction != null)
                {
                    if (!p.Hates(faction.Leader))
                    {
                        if (p.Loyalty >= 100) continue;
                        if (p.Loyalty >= 90 && !p.LeaderPossibility) continue;
                    }
                    if (Person.GetIdealOffset(faction.Leader, p) <= 10 && !p.Hates(faction.Leader)) continue;
                    if (location == faction.Capital) continue;
                    // 势力内举事统一复用实权与称雄动机硬门槛，防止无野心无实权的普通幕僚夺城
                    if (!FactionRebellionHelper.CanInitiateCityUprising(p, location, faction)) continue;
                }
                //if (GameObject.Random(15) != 0) return;

                if (GameObject.Random(location.Population + location.ArmyScale * 5000 +
                        location.Domination * 200 + location.Morale * 10) >
                    GameObject.Random(p.Reputation *
                    (p.LeaderPossibility ? 3 : 1) *
                    (leaderChange && nonInherited ? p.Ambition * p.Ambition * (p.Glamour / 20) : 1) *
                    (faction != null && leaderChange && nonInherited ? Person.GetIdealOffset(p, faction.Leader) / 10 + 1 : 1) *
                    (faction != null && (p.Hates(faction.Leader) || faction.Leader.Hates(p)) ? (leaderChange ? 10000 : 3) : 1) *
                    (faction == null ? 3 : 1))) continue;
                this.CreateNewFaction(p);
            }
        }

        private void NoFoodPositionDayEvent()
        {
            var positions = new List<Point>();

            foreach (var key in NoFoodPositions.Keys.ToList())
            {
                NoFoodPositions[key]--;

                if (NoFoodPositions[key] <= 0)
                {
                    positions.Add(key);
                }
            }

            foreach (var point in positions)
            {
                NoFoodPositions.Remove(point);
            }
        }

        public bool PositionIsArchitecture(Point position)
        {
            return (this.GetArchitectureByPosition(position) != null);
        }

        public bool PositionIsOnFire(Point position)
        {
            if (PositionOutOfRange(position)) return false;

            return FirePositions.Contains(position);
        }

        public bool PositionIsOnFireNoCheck(Point position)
        {
            return FirePositions.Contains(position);
        }

        public bool PositionIsTroop(Point position)
        {
            return (this.GetTroopByPosition(position) != null);
        }

        public bool PositionOutOfRange(Point position)
        {
            return ScenarioMap.PositionOutOfRange(position);
        }

        public string PositionString(Point position)
        {

            if (this.PositionIsArchitecture(position))
            {
                return this.GetArchitectureByPositionNoCheck(position).Name;
            }
            /*
            if (this.PositionIsTroop(position))
            {
                return this.GetTroopByPositionNoCheck(position).DisplayName;
            }
            */
            return (this.GetTerrainNameByPosition(position) + " " + this.GetCoordinateString(position));
        }

        public void ReflectDiplomaticRelations(int src, int des, int offset)
        {
            foreach (var relation in GetDiplomaticRelationListByFactionID(des))
            {
                int theOtherFactionID = relation.GetTheOtherFactionID(des);
                if (theOtherFactionID != src && Math.Abs(relation.Relation) >= 100)
                {
                    if (TryGetDiplomaticRelation(src, theOtherFactionID, out var srcOtherRel)
                        && !srcOtherRel.IsAlliance
                        && srcOtherRel.Relation > -GlobalVariables.FriendlyDiplomacyThreshold)
                    {
                        int num3 = Math.Clamp(relation.Relation, -1000, 1000);

                        ChangeDiplomaticRelation(src, theOtherFactionID, offset * num3 / 1000);
                    }
                }
            }
        }

        public void RemovePositionAreaInfluence(Troop troop, Point position)
        {
            if (!this.PositionOutOfRange(position))
            {
                Troop troopByPositionNoCheck = this.GetTroopByPositionNoCheck(position);
                this.MapTileData[position.X, position.Y].RemoveAreaInfluence(troop, troopByPositionNoCheck);
                if (troopByPositionNoCheck != null)
                {
                    troopByPositionNoCheck.RefreshDataOfAreaInfluence();
                }
            }
        }

        public void RemovePositionContactingTroop(Troop troop, Point position)
        {
            if (!this.PositionOutOfRange(position))
            {
                this.MapTileData[position.X, position.Y].RemoveContactingTroop(troop);
            }
        }

        public void RemovePositionOffencingTroop(Troop troop, Point position)
        {
            if (!this.PositionOutOfRange(position))
            {
                this.MapTileData[position.X, position.Y].RemoveOffencingTroop(troop);
            }
        }

        public void RemovePositionStratagemingTroop(Troop troop, Point position)
        {
            if (!this.PositionOutOfRange(position))
            {
                this.MapTileData[position.X, position.Y].RemoveStratagemingTroop(troop);
            }
        }

        public void RemovePositionViewingTroopNoCheck(Troop troop, Point position)
        {
            this.MapTileData[position.X, position.Y].RemoveViewingTroop(troop);
        }

        public void RemoveRouteway(Routeway routeway)
        {
            if (routeway.FirstPoint != null)
            {
                routeway.CutAt(routeway.FirstPoint.Position);
            }
            if (routeway.StartArchitecture != null)
            {
                routeway.StartArchitecture.Routeways.Remove(routeway);
            }
            if (routeway.BelongedFaction != null)
            {
                routeway.BelongedFaction.RemoveRouteway(routeway);
            }

            Routeways.Remove(routeway.ID);
        }

        public void ResetMapTileTroop(Point position)
        {
            if (this.MapTileData[position.X, position.Y].TileTroop != null && this.MapTileData[position.X, position.Y].TileTroop.Destroyed)
            {
                TileData data1 = this.MapTileData[position.X, position.Y];
                data1.TroopCount--;
                this.MapTileData[position.X, position.Y].TileTroop = null;
            }
        }

        public void ReallyResetMapTileTroop()
        {
            for (int i = 0; i < this.MapTileData.GetLength(0); ++i)
            {
                for (int j = 0; j < this.MapTileData.GetLength(1); ++j)
                {
                    TileData t = this.MapTileData[i, j];
                    if (t.ContactingTroops != null)
                    {
                        t.ContactingTroops.RemoveAll(u => u == null || u.Destroyed || u.Simulating);
                        if (t.ContactingTroops.Count == 0)
                        {
                            // Yes I mean it. Too many empty lists kill the memory.......
                            this.MapTileData[i, j].ContactingTroops = null;
                        }
                        else
                        {
                            t.ContactingTroops.Capacity = t.ContactingTroops.Count;
                        }
                    }
                    if (t.OffencingTroops != null)
                    {
                        t.OffencingTroops.RemoveAll(u => u == null || u.Destroyed || u.Simulating);
                        if (t.OffencingTroops.Count == 0)
                        {
                            this.MapTileData[i, j].OffencingTroops = null;
                        }
                        else
                        {
                            t.OffencingTroops.Capacity = t.OffencingTroops.Count;
                        }
                    }
                    if (t.StratagemingTroops != null)
                    {
                        t.StratagemingTroops.RemoveAll(u => u == null || u.Destroyed || u.Simulating);
                        if (t.StratagemingTroops.Count == 0)
                        {
                            this.MapTileData[i, j].StratagemingTroops = null;
                        }
                        else
                        {
                            t.StratagemingTroops.Capacity = t.StratagemingTroops.Count;
                        }
                    }
                    if (t.ViewingTroops != null)
                    {
                        t.ViewingTroops.RemoveAll(u => u == null || u.Destroyed || u.Simulating);
                        if (t.ViewingTroops.Count == 0)
                        {
                            this.MapTileData[i, j].ViewingTroops = null;
                        }
                        else
                        {
                            t.ViewingTroops.Capacity = t.ViewingTroops.Count;
                        }
                    }

                    if (t.AreaInfluenceList != null)
                    {
                        t.AreaInfluenceList.RemoveAll(u => u == null || u.Owner.Destroyed || u.Owner.Simulating);
                        if (t.AreaInfluenceList.Count == 0)
                        {
                            this.MapTileData[i, j].AreaInfluenceList = null;
                        }
                        else
                        {
                            t.AreaInfluenceList.Capacity = t.AreaInfluenceList.Count;
                        }
                    }

                    if (t.TileRouteways != null)
                    {
                        if (t.TileRouteways.Count == 0)
                        {
                            this.MapTileData[i, j].TileRouteways = null;
                        }
                        else
                        {
                            t.TileRouteways.Capacity = t.TileRouteways.Count;
                        }
                    }

                    if (t.SupplyingRoutePoints != null)
                    {
                        if (t.SupplyingRoutePoints.Count == 0)
                        {
                            this.MapTileData[i, j].SupplyingRoutePoints = null;
                        }
                        else
                        {
                            t.SupplyingRoutePoints.Capacity = t.SupplyingRoutePoints.Count;
                        }
                    }

                    if (t.SupplyingRoutePoints != null)
                    {
                        if (t.SupplyingRoutePoints.Count == 0)
                        {
                            this.MapTileData[i, j].SupplyingRoutePoints = null;
                        }
                        else
                        {
                            t.SupplyingRoutePoints.Capacity = t.SupplyingRoutePoints.Count;
                        }
                    }

                    if (t.TileTroop != null && (t.TileTroop.Destroyed || t.TileTroop.Simulating))
                    {
                        this.MapTileData[i, j].TileTroop = null;
                    }
                }
            }
        }

        private static readonly object saveWriteLock = new object();
        private static System.Threading.Tasks.Task pendingSaveTask = System.Threading.Tasks.Task.CompletedTask;

        public static void WaitForPendingSave()
        {
            var task = pendingSaveTask;
            if (task != null && !task.IsCompleted)
            {
                try
                {
                    task.Wait();
                }
                catch
                {
                }
            }
        }

        public bool SaveGameScenario(string fileName, bool saveMap, bool saveCommonData, bool disposeMemory = true, bool asyncWrite = false)
        {
            WaitForPendingSave();

            if (GameTime < 0)
            {
                GameTime = 0;
            }

            GameTime += (int)DateTime.Now.Subtract(sessionStartTime).TotalSeconds;
            sessionStartTime = DateTime.Now;

            if (!disposeMemory)
            {
                DisposeLotsOfMemory();
            }

            foreach (var faction in Factions.Values)
            {
                faction.SectionsString = StaticMethods.SaveIdToString(faction.Sections);
                faction.ArchitecturesString = StaticMethods.SaveIdToString(faction.Architectures);
                faction.TroopListString = StaticMethods.SaveIdToString(faction.Troops);
                faction.InformationsString = StaticMethods.SaveIdToString(faction.Informations);
                faction.RoutewaysString = StaticMethods.SaveIdToString(faction.Routeways);
                faction.LegionsString = StaticMethods.SaveIdToString(faction.Legions);
                faction.BaseMilitaryKindsString = StaticMethods.SaveIdToString(faction.GetMilitaryKinds());
                faction.AvailableTechniquesString = StaticMethods.SaveIdToString(faction.AvailableTechniques.Values);
                faction.PlanTechniqueString = faction.PlanTechnique?.ID ?? -1;
                faction.GetGeneratorPersonCountString = faction.SaveGeneratorPersonCountToString();
                faction.TransferingMilitariesString = StaticMethods.SaveIdToString(faction.TransferingMilitaries);
                faction.MilitariesString = StaticMethods.SaveIdToString(faction.Militaries);
                faction.PrinceID = faction.Prince != null ? faction.Prince.ID : -1;
            }

            foreach (var section in Sections.Values)
            {
                section.EnsureSectionArchitecture();
                section.AIDetailIDString = section.AIDetail.ID;
                section.OrientationFactionID = section.OrientationFaction?.ID ?? -1;
                section.OrientationSectionID = section.OrientationSection?.ID ?? -1;
                section.OrientationStateID = section.OrientationState?.ID ?? -1;
                section.OrientationArchitectureID = section.OrientationArchitecture?.ID ?? -1;
                section.ArchitecturesString = StaticMethods.SaveIdToString(section.Architectures);
            }

            foreach (var architecture in Architectures.Values)
            {
                architecture.KindId = architecture.Kind.ID;
                architecture.StateID = architecture.LocationState.ID;
                architecture.CharacteristicsString = StaticMethods.SaveIdToString(architecture.Characteristics.Values);
                architecture.ResourceKindsString = StaticMethods.SaveIdToString(architecture.ResourceKinds.Values);
                architecture.ArchitectureAreaString = StaticMethods.SaveToString(architecture.ArchitectureArea.Area);
                architecture.PersonsString = StaticMethods.SaveIdToString(architecture.Persons);
                architecture.MovingPersonsString = StaticMethods.SaveIdToString(architecture.GetMovingPersons());
                architecture.NoFactionPersonsString = StaticMethods.SaveIdToString(architecture.GetNoFactionPersons());
                architecture.NoFactionMovingPersonsString = StaticMethods.SaveIdToString(architecture.GetNoFactionMovingPersons());

                //row["AgricultureWorkingPersons"] = architecture.AgricultureWorkingPersons.SaveToString();
                //row["CommerceWorkingPersons"] = architecture.CommerceWorkingPersons.SaveToString();
                //row["TechnologyWorkingPersons"] = architecture.TechnologyWorkingPersons.SaveToString();
                //row["DominationWorkingPersons"] = architecture.DominationWorkingPersons.SaveToString();
                //row["MoraleWorkingPersons"] = architecture.MoraleWorkingPersons.SaveToString();
                //row["EnduranceWorkingPersons"] = architecture.EnduranceWorkingPersons.SaveToString();
                //row["zhenzaiWorkingPersons"] = architecture.ZhenzaiWorkingPersons.SaveToString();
                //row["TrainingWorkingPersons"] = architecture.TrainingWorkingPersons.SaveToString();

                architecture.feiziliebiaoString = StaticMethods.SaveIdToString(architecture.GetConcubines());
                architecture.MilitariesString = StaticMethods.SaveIdToString(architecture.Militaries);
                architecture.FacilitiesString = StaticMethods.SaveIdToString(architecture.Facilities);
                architecture.PlanFacilityKindID = architecture.PlanFacilityKind?.ID ?? -1;
                architecture.FundPacksString = architecture.SaveFundPacksToString();
                architecture.FoodPacksString = architecture.SaveFoodPacksToString();
                architecture.PopulationPacksString = architecture.SavePopulationPacksToString();
                architecture.PlanArchitectureID = architecture.PlanArchitecture?.ID ?? -1;
                architecture.TransferFundArchitectureID = architecture.TransferFundArchitecture?.ID ?? -1;
                architecture.TransferFoodArchitectureID = architecture.TransferFoodArchitecture?.ID ?? -1;
                architecture.DefensiveLegionID = architecture.DefensiveLegion?.ID ?? -1;
                architecture.CaptivesString = StaticMethods.SaveIdToString(architecture.Captives);
                architecture.RobberTroopID = architecture.RobberTroop?.ID ?? -1;
                architecture.AILandLinksString = StaticMethods.SaveIdToString(architecture.AILandLinks);
                architecture.AIWaterLinksString = StaticMethods.SaveIdToString(architecture.AIWaterLinks);

                //row["zainanleixing"] = architecture.zainan.zainanzhonglei.ID;
                //row["zainanshengyutianshu"] = architecture.zainan.shengyutianshu;

                architecture.InformationsString = StaticMethods.SaveIdToString(architecture.Informations);

                //string s = "";
                //foreach (Architecture i in architecture.AIBattlingArchitectures)
                //{
                //    s += i.ID + " ";
                //}
                //row["AIBattlingArchitectures"] = s;
            }

            foreach (var legion in Legions.Values)
            {
                legion.StartArchitectureString = legion.StartArchitecture?.ID ?? -1;
                legion.WillArchitectureString = legion.WillArchitecture?.ID ?? -1;
                legion.PreferredRoutewayString = legion.PreferredRouteway?.ID ?? -1;
                legion.CoreTroopString = legion.CoreTroop?.ID ?? -1;
                legion.TroopsString = StaticMethods.SaveIdToString(legion.Troops);
            }

            foreach (var troop in Troops.Values)
            {
                troop.LeaderIDString = troop.Leader.ID;
                troop.MilitaryID = troop.Army.ID;
                troop.StartingArchitectureString = troop.StartingArchitecture?.ID ?? -1;
                troop.PersonsString = StaticMethods.SaveIdToString(troop.Persons);

                //row["PositionX"] = troop.Position.X;
                //row["PositionY"] = troop.Position.Y;
                //row["RealDestinationX"] = troop.RealDestination.X;
                //row["RealDestinationY"] = troop.RealDestination.Y;

                troop.WillTroopID = troop.RealWillTroop?.ID ?? -1;
                troop.WillArchitectureID = troop.RealWillArchitecture?.ID ?? -1;

                troop.CaptivesString = StaticMethods.SaveIdToString(troop.Captives);  //0413剧本编辑器部队可以存储俘虏  

                troop.EventInfluencesString = StaticMethods.SaveIdToString(troop.EventInfluences);
                troop.CombatMethodsString = StaticMethods.SaveIdToString(troop.CombatMethods.Values);
                troop.CurrentStuntIDString = troop.CurrentStunt?.ID ?? -1;
            }

            if (saveMap)
            {
                foreach (var troopEvent in TroopEvents.Values)
                {
                    troopEvent.AfterEventHappened = troopEvent.AfterHappenedEvent?.ID ?? -1;
                    troopEvent.LaunchPersonString = troopEvent.LaunchPerson?.ID ?? -1;
                    troopEvent.ConditionsString = StaticMethods.SaveIdToString(troopEvent.Conditions);
                    troopEvent.TargetPersonsString = troopEvent.SaveTargetPersonToString();
                    troopEvent.SelfEffectsString = StaticMethods.SaveIdToString(troopEvent.SelfEffects);
                    troopEvent.EffectPersonsString = troopEvent.SaveEffectPersonToString();
                    troopEvent.EffectAreasString = troopEvent.SaveEffectAreaToString();
                    troopEvent.dialogString = troopEvent.SaveDialogToString();
                }
            }

            foreach (var routeway in Routeways.Values)
            {
                var startArchitecture = routeway.StartArchitecture;

                if (startArchitecture == null) continue;

                var belongedSection = startArchitecture.BelongedSection;

                if (routeway.Building || routeway.LastActivePointIndex >= 0 || belongedSection == null || (!belongedSection.AIDetail.AutoRun && IsPlayer(startArchitecture.BelongedFaction)))
                {
                    routeway.StartArchitectureString = routeway.StartArchitecture?.ID ?? -1;
                    routeway.EndArchitectureString = routeway.EndArchitecture?.ID ?? -1;
                    routeway.DestinationArchitectureString = routeway.DestinationArchitecture?.ID ?? -1;
                }
            }

            foreach (var military in Militaries.Values)
            {
                military.FollowedLeaderID = military.FollowedLeader?.ID ?? -1;
                military.LeaderID = military.Leader?.ID ?? -1;

                //row["LeaderExperience"] = military.LeaderExperience;

                //row["TrainingPersonID"] = -1;

                military.RecruitmentPersonID = military.RecruitmentPerson?.ID ?? -1;
                military.ShelledMilitaryID = military.ShelledMilitary?.ID ?? -1;
            }

            var captives = captiveData = GetCaptives();
            foreach (var captive in captives)
            {
                captive.CaptivePersonID = captive.CaptivePerson?.ID ?? -1;
                captive.CaptiveFactionID = captive.CaptiveFaction?.ID ?? -1;
                captive.RansomArchitectureID = captive.RansomArchitecture?.ID ?? -1; 
            }

            ClearTempDic();

            foreach (var person in AllPersons.Values)
            {
                person.IdealTendencyIDString = person.IdealTendency?.ID ?? -1;
                if (person.Character != null)
                {
                    person.PCharacter = person.Character.ID;
                }
                person.UniqueTitlesString = StaticMethods.SaveIdToString(person.UniqueTitles);
                person.UniqueMilitaryKindsString = StaticMethods.SaveIdToString(person.UniqueMilitaryKinds);

                //row["Braveness"] = person.BaseBraveness;                    
                //row["Calmness"] = person.BaseCalmness;
                //row["Loyalty"] = person.Loyalty;

                FatherIds[person.ID] = person.Father?.ID ?? -1;
                MotherIds[person.ID] = person.Mother?.ID ?? -1;
                SpouseIds[person.ID] = person.Spouse?.ID ?? -1;
                BrotherIds.TryAdd(person.ID, person.Brothers.Select(x => x.ID).ToArray());
                SuoshuIds.TryAdd(person.ID, person.suoshurenwuList.Select(x => x.ID).ToArray());
                CloseIds.TryAdd(person.ID, person.GetClosePersons().Select(x => x.ID).ToArray());
                HatedIds.TryAdd(person.ID, person.GetHatedPersons().Select(x => x.ID).ToArray());

                MarriageGranterId.Add(person.ID, person.marriageGranter?.ID ?? -1);

                //row["TrainingMilitaryID"] = -1;
                //row["RecruitmentMilitaryID"] = person.RecruitmentMilitary == null ? -1 : person.RecruitmentMilitary.ID;

                person.ConvincingPersonID = person.ConvincingPerson?.ID ?? -1;
                person.SkillsString = StaticMethods.SaveIdToString(person.Skills.Values);
                person.RealTitlesString = StaticMethods.SaveIdToString(person.RealTitles);
                person.StudyingTitleString = person.StudyingTitle?.ID ?? -1;
                person.StuntsString = StaticMethods.SaveIdToString(person.Stunts.Values);
                person.StudyingStuntString = person.StudyingStunt?.ID ?? -1;
                person.waitForFeiziId = person.WaitForFeiZi?.ID ?? -1;
                person.preferredTroopPersonsString = StaticMethods.SaveIdToString(person.PreferredTroopPersons);
                person.TrainPolicyIDString = person.TrainPolicy?.ID ?? -1;

                foreach (var (key, value) in person.GetRelations())
                {
                    var personIDRelation = new PersonIDRelation()
                    {
                        PersonID1 = person.ID,
                        PersonID2 = key.ID,
                        Relation = value
                    };
                    PersonRelationIds.Add(personIDRelation);
                }
            }
            
            //captiveData = GetCaptives();

            if (saveMap)
            {
                // 修复游戏中编辑地形后无法保存
                ScenarioMap.MapDataString = ScenarioMap.SaveToString();

                foreach (var region in Regions.Values)
                {
                    region.StatesListString = StaticMethods.SaveIdToString(region.States);
                    region.RegionCoreID = region.RegionCore?.ID ?? -1;
                }

                foreach (var state in States.Values)
                {
                    state.ContactStatesString = StaticMethods.SaveIdToString(state.ContactStates);
                    state.StateAdminID = state.StateAdmin?.ID ?? -1;
                }
            }

            foreach (var treasure in Treasures.Values)
            {
                treasure.BelongedPersonIDString = treasure.BelongedPerson?.ID ?? -1;
                treasure.HidePlaceIDString = treasure.HidePlace?.ID ?? -1;
                treasure.InfluencesString = StaticMethods.SaveIdToString(treasure.Influences.Values);
                treasure.Available = treasure.BelongedPerson != null;
                if (treasure.Available)
                {
                    if (!treasure.BelongedPerson.Alive || (treasure.BelongedPerson.ID >= 7000 && treasure.BelongedPerson.ID < 8000))
                    {
                        treasure.Available = false;
                    }
                }
            }

            var yearTableEntries = YearTable.GetYearTableEntries();
            foreach (var yearTableEntry in yearTableEntries)
            {
                yearTableEntry.RefreshFactionStrings();
            }

            if (saveMap)
            {
                foreach (var e in AllEvents.Values)
                {
                    e.personString = StaticMethods.SaveKeyToString(e.person);
                    e.PersonCondString = StaticMethods.SaveKeyToString(e.personCond);
                    e.architectureString = StaticMethods.SaveIdToString(e.Architectures);
                    e.architectureCondString = StaticMethods.SaveIdToString(e.architectureCond);
                    e.factionString = StaticMethods.SaveIdToString(e.Factions);
                    e.factionCondString = StaticMethods.SaveIdToString(e.factionCond);
                    e.dialogString = e.SaveDialogToString();
                    e.effectString = StaticMethods.SaveKeyToString(e.effect);
                    e.architectureEffectString = StaticMethods.SaveIdToString(e.architectureEffect);
                    e.factionEffectIDString = StaticMethods.SaveIdToString(e.factionEffect);
                    e.yesdialogString = e.SaveyesDialogToString();
                    e.nodialogString = e.SavenoDialogToString();
                    e.yesEffectString = StaticMethods.SaveKeyToString(e.yesEffect);
                    e.noEffectString = StaticMethods.SaveKeyToString(e.noEffect);
                    e.yesArchitectureEffectString = StaticMethods.SaveIdToString(e.yesArchitectureEffect);
                    e.noArchitectureEffectString = StaticMethods.SaveIdToString(e.noArchitectureEffect);
                    e.scenBiographyString = e.SaveScenBiographyToString();
                }
            }

            int currentPlayerId = CurrentPlayer?.ID ?? -1;
            CurrentPlayerID = currentPlayerId.ToString();
            
            PlayerList = PlayerFactions.Select(x => x.ID).ToList();
            PlayerInfo = GetPlayerInfo();

            FactionsQueue.FactionQueue = FactionsQueue.SaveQueueToString();

            //row["JumpPosition"] = StaticMethods.SaveToString(new Point?(ScenarioMap.JumpPosition));

            if (OnAfterSaveScenario != null)
            {
                OnAfterSaveScenario();
            }

            foreach (var biography in AllBiographies.Values)
            {
                biography.MilitaryKindsString = StaticMethods.SaveIdToString(biography.MilitaryKinds);
            }

            var scenarioClone = Clone();            

            if (!saveCommonData && !UsingOwnCommonData)
            {
                scenarioClone.GameCommonData = null;
            }
            
            string savePath = GetSavePath(fileName);

            var facilities = Facilities.Values.Select(x => x.ToConfig()).OrderBy(x => x.Id).ToList();
            var informations = Informations.Values.Select(x => x.ToConfig()).OrderBy(x => x.Id).ToList();
            var architectures = Architectures.Values.Select(x => x.ToConfig()).OrderBy(x => x.Id).ToList();
            var persons = AllPersons.Values.Select(x => x.ToConfig()).OrderBy(x => x.Id).ToList();
            var states = States.Values.Select(x => x.ToConfig()).OrderBy(x => x.Id).ToList();
            var legions = Legions.Values.Select(x => x.ToConfig()).OrderBy(x => x.Id).ToList();
            var regions = Regions.Values.Select(x => x.ToConfig()).OrderBy(x => x.Id).ToList();
            var sections = Sections.Values.Select(x => x.ToConfig()).OrderBy(x => x.Id).ToList();
            var militaries = Militaries.Values.Select(x => x.ToConfig()).OrderBy(x => x.Id).ToList();
            var routeways = Routeways.Values.Select(x => x.ToConfig()).OrderBy(x => x.Id).ToList();
            var troops = Troops.Values.Select(x => x.ToConfig()).OrderBy(x => x.Id).ToList();
            var factions = Factions.Values.Select(x => x.ToConfig()).OrderBy(x => x.Id).ToList();
            var allCaptives = captiveData.Select(x => x.ToConfig()).OrderBy(x => x.Id).ToList();
            var diplomaticRelations = DiplomaticRelations.Values.Select(x => x.ToConfig()).ToList();
            var diplomacyRecords = GetDiplomacyRecordsSnapshot().Select(x => x.ToConfig()).ToList();
            var firePositions = FirePositions.ToList();
            var noFoodPositions = NoFoodPositions.Select(x => new NoFoodPosition(x.Key, x.Value)).Select(x => x.ToConfig()).ToList();
            var personRelations = PersonRelationIds.Select(x => x.ToConfig()).ToList();
            var treasures = Treasures.Values.Select(x => x.ToConfig()).ToList();
            var troopEvents = TroopEvents.Values.Select(x => x.ToConfig()).ToList();
            var biographies = AllBiographies.Values.Select(x => x.ToConfig()).ToList();
            var events = AllEvents.Values.Select(x => x.ToConfig()).ToList();
            var yearTableConfigs = yearTableEntries.Select(x => x.ToConfig()).ToList();
            var customProvinceMapConfig = CustomProvinceMapConfig;
            var scenarioConfig = new GameScenarioConfig
            {
                Mod = MOD,
                AIBattlingArchitectureStrings = asyncWrite ? new Dictionary<int, int[]>(AiBattlingArchitectureStrings) : AiBattlingArchitectureStrings,
                FatherIds = asyncWrite ? new Dictionary<int, int>(FatherIds) : FatherIds,
                MotherIds = asyncWrite ? new Dictionary<int, int>(MotherIds) : MotherIds,
                SpouseIds = asyncWrite ? new Dictionary<int, int>(SpouseIds) : SpouseIds,
                BrotherIds = asyncWrite ? new Dictionary<int, int[]>(BrotherIds) : BrotherIds,
                SuoshuIds = asyncWrite ? new Dictionary<int, int[]>(SuoshuIds) : SuoshuIds,
                CloseIds = asyncWrite ? new Dictionary<int, int[]>(CloseIds) : CloseIds,
                HatedIds = asyncWrite ? new Dictionary<int, int[]>(HatedIds) : HatedIds,
                MarriageGranterId = asyncWrite ? new Dictionary<int, int>(MarriageGranterId) : MarriageGranterId,
                PlayerList = PlayerList,
                Date = Date.ToConfig(),
                CurrentPlayerID = CurrentPlayerID,
                PlayerInfo = PlayerInfo,
                ScenarioDescription = ScenarioDescription,
                ScenarioTitle = ScenarioTitle,
                UsingOwnCommonData = UsingOwnCommonData,
                GameTime = GameTime,
                DaySince = DaySince,
                ScenarioMap = ScenarioMap.ToConfig(),
                Parameters = Parameters.ToConfig(),
                GlobalVariables = GlobalVariables.ToConfig(),
            };

            bool hasSaveId = int.TryParse(fileName.Replace("Save", ""), out int saveId);
            int saveYear = scenarioClone.Date.Year;
            int saveMonth = scenarioClone.Date.Month;
            int saveDay = scenarioClone.Date.Day;
            string saveDesc = scenarioClone.ScenarioDescription;
            string saveInfo = scenarioClone.PlayerInfo;
            string savePlayTime = GameTime.ToString();
            string savePlayers = string.Join(",", scenarioClone.PlayerList.NullToEmptyList());
            string saveTitle = scenarioClone.ScenarioTitle;
            string saveMod = scenarioClone.MOD;

            scenarioClone = null;

            void WriteArchiveAndSaves()
            {
                lock (saveWriteLock)
                {
                    using (var archive = GameDataArchive.Open(savePath))
                    {
                        archive.Save("Facilities.json", facilities);
                        archive.Save("Informations.json", informations);
                        archive.Save("Architectures.json", architectures);
                        archive.Save("Persons.json", persons);
                        archive.Save("States.json", states);
                        archive.Save("Legions.json", legions);
                        archive.Save("Regions.json", regions);
                        archive.Save("Sections.json", sections);
                        archive.Save("Militaries.json", militaries);
                        archive.Save("Routeways.json", routeways);
                        archive.Save("Troops.json", troops);
                        archive.Save("Factions.json", factions);
                        archive.Save("Captives.json", allCaptives);
                        archive.Save("DiplomaticRelations.json", diplomaticRelations);
                        archive.Save("DiplomacyRecords.json", diplomacyRecords);
                        archive.Save("FirePositions.json", firePositions);
                        archive.Save("NoFoodPositions.json", noFoodPositions);
                        archive.Save("PersonRelations.json", personRelations);
                        archive.Save("Treasures.json", treasures);
                        archive.Save("TroopEvents.json", troopEvents);
                        archive.Save("Biographies.json", biographies);
                        archive.Save("Events.json", events);
                        archive.Save("YearTables.json", yearTableConfigs);
                        archive.Save("GameScenarios.json", scenarioConfig);
                        if (customProvinceMapConfig != null)
                        {
                            archive.Save("Provinces.json", customProvinceMapConfig);
                        }
                    }

                    if (hasSaveId)
                    {
                        var saves = LoadScenarioSaves();
                        string saveTime = $"{saveYear:D4}-{saveMonth:D2}-{saveDay:D2}";

                        saves[saveId] = new Scenario()
                        {
                            Create = DateTime.Now.ToSeasonDateTime(),
                            Desc = saveDesc,
                            IDs = "",
                            Info = saveInfo,
                            Name = fileName,
                            Names = "",
                            Path = "",
                            PlayTime = savePlayTime,
                            Player = "",
                            Players = savePlayers,
                            Time = saveTime,
                            Title = saveTitle,
                            Mod = saveMod
                        };

                        SaveScenarioSaves(saves, refreshMenu: !asyncWrite);
                    }
                }
            }

            if (asyncWrite)
            {
                JustSaved = true;
                pendingSaveTask = System.Threading.Tasks.Task.Run(() =>
                {
                    try
                    {
                        WriteArchiveAndSaves();
                    }
                    catch
                    {
                    }
                    finally
                    {
                        EnableLoadAndSave = true;
                    }
                });
                return true;
            }

            WriteArchiveAndSaves();
            JustSaved = true;

            return true;
        }

        public static void LoadGameCommonData()
        {
            // TODO: 配置项全局唯一的，为什么需要重新匹配？编辑器修改没有强关联或校验？
            var log = logger ??= Log.ForContext<GameScenario>();

            var conditionKinds = CommonData.Current.AllConditionKinds;
            var eventEffectKinds = CommonData.Current.AllEventEffectKinds;
            var troopEventEffectKinds = CommonData.Current.AllTroopEventEffectKinds;

            foreach (var condition in CommonData.Current.AllConditions.Values)
            {
                var kindId = condition.KindId;
                if (conditionKinds.TryGetValue(kindId, out var matchedKind))
                {
                    condition.Kind = matchedKind;
                }
                else
                {
                    log.Information($"条件类型Id:[{kindId}]不存在");
                }
            }

            foreach (var influence in CommonData.Current.AllInfluences.Values)
            {
                var kindId = influence.KindId;
                if (CommonData.Current.AllInfluenceKinds.TryGetValue(kindId, out var matchedKind))
                {
                    influence.Kind = matchedKind;
                }
                else
                {
                    log.Information($"影响类型Id:[{kindId}]不存在");
                }
            }

            foreach (var eventEffect in CommonData.Current.AllEventEffects.Values)
            {
                var kindId = eventEffect.KindId;
                if (eventEffectKinds.TryGetValue(kindId, out var matchedKind))
                {
                    eventEffect.Kind = matchedKind;
                }
                else
                {
                    log.Information($"事件影响类型Id:[{kindId}]不存在");
                }
            }

            foreach (var eventEffect in CommonData.Current.AllTroopEventEffects.Values)
            {
                var kindId = eventEffect.KindId;
                if (troopEventEffectKinds.TryGetValue(kindId, out var matchedKind))
                {
                    eventEffect.Kind = matchedKind;
                }
                else
                {
                    log.Information($"部队事件影响类型Id:[{kindId}]不存在");
                }
            }
        }

        public static List<Scenario> LoadScenarioSaves()
        {
            const string saveDir = @"Save\";
            const string saveFile = saveDir + "Saves.json";

            if (!Platform.Current.UserDirectoryExist(saveDir))
                Platform.Current.UserDirectoryCreate(saveDir);

            var scenarios = new List<Scenario>();

            if (Platform.Current.UserFileExist(saveFile))
            {
                var saveStore = new JsonStore<ScenarioConfig>(Platform.Current.GetUserFilePath(saveFile));
                scenarios = saveStore.Load().Select(x => new Scenario(x)).ToList();
            }
                
            // 索引 0 为自动存档（AutoSaveID），1..savemaxcounts 为手动存档
            for (int i = scenarios.Count; i <= savemaxcounts; i++)
                scenarios.Add(new Scenario { ID = i.ToString("D2") });

            return scenarios;
        }

        public static void SaveScenarioSaves(List<Scenario> saves, bool refreshMenu = true)
        {
            string saveDir = @"Save\";
            string saveFile = saveDir + "Saves.json";
            // string savePath = Path.Combine(PlatformBase.Current.UserApplicationDataPath, "save", "Saves.json");

            // SimpleSerializer.SerializeJsonFile(saves, saveFile);

            var saveStore = new JsonStore<ScenarioConfig>(Platform.Current.GetUserFilePath(saveFile));
            saveStore.Save(saves.Select(x => x.ToConfig()).ToList());

            if (refreshMenu && Session.MainGame.mainMenuScreen.MenuType == MenuType.Save)
            {
                Session.MainGame.mainMenuScreen.InitScenarioSaveList();
            }
        }

        public void DisposeLotsOfMemory()
        {
            //foreach (MilitaryKind kind in this.GameCommonData.AllMilitaryKinds.MilitaryKinds.Values)
            //{
            //    kind.Textures.Dispose();
            //}
            //foreach (Animation a in this.GameCommonData.AllTroopAnimations.Animations.Values)
            //{
            //    a.disposeTexture();
            //}
            //foreach (Architecture a in this.Architectures)
            //{
            //    if (a.CaptionTexture != null)
            //    {
            //        a.CaptionTexture.Dispose();
            //        a.CaptionTexture = null;
            //    }
            //}
            //foreach (ArchitectureKind k in this.GameCommonData.AllArchitectureKinds.ArchitectureKinds.Values)
            //{
            //    if (k.Texture != null)
            //    {
            //        k.ClearTexture();
            //    }
            //}
            //foreach (Treasure t in this.Treasures)
            //{
            //    t.disposeTexture();
            //}
            //foreach (TerrainDetail t in this.GameCommonData.AllTerrainDetails.TerrainDetails.Values)
            //{
            //    if (t.Textures != null)
            //    {
            //        //foreach (var u in t.Textures.BasicTextures)
            //        //{
            //        //    u.Dispose();
            //        //}
            //        foreach (Texture u in t.Textures.BottomEdgeTextures)
            //        {
            //            u.Dispose();
            //        }
            //        foreach (Texture u in t.Textures.BottomLeftCornerTextures)
            //        {
            //            u.Dispose();
            //        }
            //        foreach (Texture u in t.Textures.BottomLeftTextures)
            //        {
            //            u.Dispose();
            //        }
            //        foreach (Texture u in t.Textures.BottomRightCornerTextures)
            //        {
            //            u.Dispose();
            //        }
            //        foreach (Texture u in t.Textures.BottomRightTextures)
            //        {
            //            u.Dispose();
            //        }
            //        foreach (Texture u in t.Textures.BottomTextures)
            //        {
            //            u.Dispose();
            //        }
            //        foreach (Texture u in t.Textures.CentreTextures)
            //        {
            //            u.Dispose();
            //        }
            //        foreach (Texture u in t.Textures.LeftEdgeTextures)
            //        {
            //            u.Dispose();
            //        }
            //        foreach (Texture u in t.Textures.LeftTextures)
            //        {
            //            u.Dispose();
            //        }
            //        foreach (Texture u in t.Textures.RightEdgeTextures)
            //        {
            //            u.Dispose();
            //        }
            //        foreach (Texture u in t.Textures.RightTextures)
            //        {
            //            u.Dispose();
            //        }
            //        foreach (Texture u in t.Textures.LeftEdgeTextures)
            //        {
            //            u.Dispose();
            //        }
            //        foreach (Texture u in t.Textures.TopEdgeTextures)
            //        {
            //            u.Dispose();
            //        }
            //        foreach (Texture u in t.Textures.TopLeftCornerTextures)
            //        {
            //            u.Dispose();
            //        }
            //        foreach (Texture u in t.Textures.TopLeftTextures)
            //        {
            //            u.Dispose();
            //        }
            //        foreach (Texture u in t.Textures.TopRightCornerTextures)
            //        {
            //            u.Dispose();
            //        }
            //        foreach (Texture u in t.Textures.TopRightTextures)
            //        {
            //            u.Dispose();
            //        }
            //        foreach (Texture u in t.Textures.TopTextures)
            //        {
            //            u.Dispose();
            //        }
            //    }
            //    t.Textures = null;
            //}

            if (Session.MainGame != null && Session.MainGame.mainGameScreen != null)
            {
                Session.MainGame.mainGameScreen.DisposeMapTileMemory(true, false);
            }
        }

        public void SetMapTileArchitecture(Architecture architecture)
        {
            if (!architecture.AutoRefillFoodInLongViewArea)
            {
                architecture.AddBaseSupplyingArchitecture();
            }
            foreach (Point point in architecture.ViewArea.Area)
            {
                if (!this.PositionOutOfRange(point))
                {
                    this.MapTileData[point.X, point.Y].AddHighViewingArchitecture(architecture);
                }
            }
            foreach (Point point in architecture.LongViewArea.Area)
            {
                if (!this.PositionOutOfRange(point))
                {
                    this.MapTileData[point.X, point.Y].AddViewingArchitecture(architecture);
                }
            }
        }

        public void SetMapTileTroop(Troop troop)
        {
            if (this.MapTileData[troop.PreviousPosition.X, troop.PreviousPosition.Y].TroopCount > 0)
            {
                TileData data1 = this.MapTileData[troop.PreviousPosition.X, troop.PreviousPosition.Y];
                data1.TroopCount--;
            }
            if (this.MapTileData[troop.PreviousPosition.X, troop.PreviousPosition.Y].TileTroop == troop)
            {
                this.MapTileData[troop.PreviousPosition.X, troop.PreviousPosition.Y].TileTroop = null;
                // 格子上还有停在半路的友军时交给它，否则那支部队既不显示也选不中
                if (this.MapTileData[troop.PreviousPosition.X, troop.PreviousPosition.Y].TroopCount > 0)
                {
                    foreach (var t in this.Troops.Values)
                    {
                        if (t != troop && !t.Destroyed && t.Position == troop.PreviousPosition)
                        {
                            this.MapTileData[troop.PreviousPosition.X, troop.PreviousPosition.Y].TileTroop = t;
                            break;
                        }
                    }
                }
            }
            TileData data2 = this.MapTileData[troop.Position.X, troop.Position.Y];
            data2.TroopCount++;
            if (this.MapTileData[troop.Position.X, troop.Position.Y].TileTroop == null)
            {
                this.MapTileData[troop.Position.X, troop.Position.Y].TileTroop = troop;
            }
        }

        public void SetPenalizedMapDataByArea(GameArea gameArea, int cost)
        {
            foreach (Point point in gameArea.Area)
            {
                if (!this.PositionOutOfRange(point))
                {
                    this.PenalizedMapData[point.X, point.Y] = cost;
                }
            }
            this.SetPenalizedMapDataByPosition(gameArea.Centre, 0xdac);
        }

        public void SetPenalizedMapDataByPosition(Point position, int cost)
        {
            this.PenalizedMapData[position.X, position.Y] = cost;
        }

        public void SetPlayerFactionList(IEnumerable<Faction> factions)
        {
            PlayerFactions.Clear();
            if (factions != null)
            {
                PlayerFactions.AddRange(factions);
            }
        }

        public void SetPositionOnFire(Point position)
        {
            FirePositions.Add(position);
            GeneratorOfTileAnimation.AddTileAnimation(TileAnimationKind.火焰, position, true);
        }

        public void YearPassedEvent()
        {
            ExtensionInterface.call("YearEvent", new Object[] { this });
            foreach (var architecture in StaticMethods.GetRandomList(Architectures.Values.ToList()))
            {
                architecture.YearEvent();
            }

            foreach (var faction in Factions.Values)
            {
                faction.YearOfficialLimit = 0;
            }

            var minChildrenAge = Session.GlobalVariables.ChildrenAvailableAge;
            foreach (var person in AllPersons.Values)
            {
                if (person.Available && person.IsGeneratedChildren && person.Age >= minChildrenAge)
                {
                    person.IsGeneratedChildren = false;
                }
            }
        }

        public void YearStartingEvent()
        {
        }

        public bool Animating
        {
            get
            {
                foreach (var troop in Troops.Values)
                {
                    if (troop.Destroyed)
                    {
                        continue;
                    }
                    if (troop.Action != TroopAction.Stop || troop.ShowNumber || troop.PreAction != TroopPreAction.None || troop.WaitForDeepChaosFrameCount > 0)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        public Person NeutralPerson => AllPersons.GetValueOrDefault(7007);

        public bool NoCurrentPlayer => CurrentPlayer == null;

        public TroopAnimation TroopAnimations => GameCommonData.TroopAnimations;

        private Architecture huangdisuozai = null;

        public Architecture huangdisuozaijianzhu()
        {
            if (huangdisuozai == null)
            {
                foreach (var architecture in Architectures.Values)
                {
                    if (architecture.huangdisuozai)
                    {
                        huangdisuozai = architecture;
                    }
                }
            }

            return huangdisuozai;
        }

        public bool youhuangdi()
        {
            foreach (var architecture in Architectures.Values)
            {
                if (architecture.huangdisuozai) return true;
            }

            return false;
        }

        public delegate void AfterLoadScenario();

        public delegate void AfterSaveScenario();

        public delegate void NewFactionAppear(Faction faction);

        public void BecomeNoEmperor()
        {
            foreach (var architecture in Architectures.Values)
            {
                if (architecture.huangdisuozai)
                {
                    architecture.huangdisuozai = false;
                    huangdisuozai = null;
                }
            }

            var neutralPerson = NeutralPerson;
            if (neutralPerson == null)
            {
                if (CurrentPlayer != null)
                {
                    neutralPerson = CurrentPlayer.Leader;
                }
                else
                {
                    if (Factions.Count > 0)
                    {
                        neutralPerson = (Factions[0] as Faction).Leader;
                    }
                }
            }

            Session.MainGame.mainGameScreen.xianshishijiantupian(neutralPerson, "汉朝", "FactionDestroy", "shilimiewang.jpg", "shilimiewang", true);
        }

        public bool runScenarioStart(Architecture triggerArch, Screen screen)
        {
            bool ran = false;
            foreach (var e in AllEvents.Values)
            {
                if ((e.IsStart() && e.matchEventPersons(triggerArch)) || e.checkConditions(triggerArch))
                {
                    if (!this.EventsToApply.ContainsKey(e))
                    {
                        this.EventsToApply.Add(e, triggerArch);
                        e.ApplyEventDialogs(triggerArch, screen);
                        ran = true;
                    }
                    if (!this.YesEventsToApply.ContainsKey(e) && (e.yesEffect.Count > 0 || e.yesArchitectureEffect.Count > 0))
                    {
                        this.YesEventsToApply.Add(e, triggerArch);
                        ran = true;
                    }
                    if (!this.NoEventsToApply.ContainsKey(e) && (e.noEffect.Count > 0 || e.noArchitectureEffect.Count > 0))
                    {
                        this.NoEventsToApply.Add(e, triggerArch);
                        ran = true;
                    }
                    /*
                    if (!this.YesArchiEventsToApply.ContainsKey(e))
                    {
                        this.YesArchiEventsToApply.Add(e, triggerArch);

                        e.ApplyEventDialogs(triggerArch);
                        ran = true;
                    }
                    if (!this.NoArchiEventsToApply.ContainsKey(e))
                    {
                        this.NoArchiEventsToApply.Add(e, triggerArch);
                        e.ApplyEventDialogs(triggerArch);
                        ran = true;
                    }
                    */
                }
            }
            return ran;
        }

        public bool runScenarioEnd(Architecture triggerArch, Screen screen)
        {
            bool ran = false;
            foreach (var e in AllEvents.Values)
            {
                if ((e.IsEnd() && e.matchEventPersons(triggerArch)) || e.checkConditions(triggerArch))
                {
                    if (!this.EventsToApply.ContainsKey(e))
                    {
                        this.EventsToApply.Add(e, triggerArch);
                        e.ApplyEventDialogs(triggerArch, screen);
                        ran = true;
                    }

                    if (!this.YesEventsToApply.ContainsKey(e) && (e.yesEffect.Count > 0 || e.yesArchitectureEffect.Count > 0))
                    {
                        this.YesEventsToApply.Add(e, triggerArch);
                        ran = true;
                    }
                    if (!this.NoEventsToApply.ContainsKey(e) && (e.noEffect.Count > 0 || e.noArchitectureEffect.Count > 0))
                    {
                        this.NoEventsToApply.Add(e, triggerArch);
                        ran = true;
                    }
                    /*
                    if (!this.YesArchiEventsToApply.ContainsKey(e))
                    {
                        this.YesArchiEventsToApply.Add(e, triggerArch);

                        e.ApplyEventDialogs(triggerArch);
                        ran = true;
                    }
                    if (!this.NoArchiEventsToApply.ContainsKey(e))
                    {
                        this.NoArchiEventsToApply.Add(e, triggerArch);
                        e.ApplyEventDialogs(triggerArch);
                        ran = true;
                    }*/
                }
            }
            return ran;
        }

        /// <summary>
        /// 野武将列表
        /// </summary>
        /// <returns></returns>
        public List<Person> Officers()
        {
            var result = new List<Person>();

            foreach (var person in AllPersons.Values)
            {
                if (person.Available && person.Alive && person.ID >= Person.GeneratedPersonIDStart)
                {
                    result.Add(person);
                }
            }

            return result;
        }

        /// <summary>
        /// 野武将总数
        /// </summary>
        public int OfficerCount
        {
            get
            {
                // 招贤循环里会反复调用，这里不建 List
                int count = 0;
                foreach (var person in AllPersons.Values)
                {
                    if (person.Available && person.Alive && person.ID >= Person.GeneratedPersonIDStart)
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        public int OfficerLimit => Session.GlobalVariables.zhaoxianOfficerMax;

        public int GetAITroopCount() => Troops.Values.Count(x => !IsPlayer(x.BelongedFaction));

        public bool IsKnownToAnyPlayer(Architecture architecture)
        {
            if (Session.GlobalVariables.SkyEye) return true;

            foreach (var faction in PlayerFactions)
            {
                if (faction.IsArchitectureKnown(architecture))
                {
                    return true;
                }
            }
            return false;
        }

        public bool IsKnownToAnyPlayer(Troop troop)
        {
            if (Session.GlobalVariables.SkyEye) return true;

            foreach (var faction in PlayerFactions)
            {
                if (faction.IsTroopKnown(troop))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 获取训练的老师
        /// </summary>
        /// <param name="person"></param>
        /// <returns></returns>
        private List<Person> GetTeachers(Person person)
        {
            var teachers = new List<Person>();

            // 按年龄倒排人物
            var allPersons = AllPersons.Values.ToList();
            allPersons.Sort((a, b) => b.Age.CompareTo(a.Age));

            foreach (var candidate in allPersons)
            {
                if (candidate.HasCloseStrainTo(person) && candidate.IsValidTeacher(person))
                {
                    teachers.Add(candidate);

                    if (teachers.Count > 3) break;
                }
            }
            
            if (teachers.Count <= 3)
            {
                foreach (var candidate in allPersons)
                {
                    if (!teachers.Contains(candidate) && candidate.HasMotherStrainTo(person) && candidate.IsValidTeacher(person))
                    {
                        teachers.Add(candidate);

                        if (teachers.Count > 3) break;
                    }
                }
            }

            if (teachers.Count == 0)
            {
                // 按功绩倒排人物
                allPersons.Sort((a, b) => b.Merit.CompareTo(a.Merit));

                foreach (var candidate in allPersons)
                {
                    if (GameObject.GetChance(10) && candidate.IsValidTeacher(person))
                    {
                        teachers.Add(candidate);
                        break;
                    }
                }
            }

            return teachers;
        }

        /// <summary>
        /// 培育子女
        /// </summary>
        public void TrainChildren()
        {
            var dayInTurn = Session.Parameters.DayInTurn;
            var aiRate = Session.Current.Scenario.Parameters.AIExtraPerson;
            var defaultTrainPolicy = GameCommonData.AllTrainPolicies.Values.ToList().FirstOrDefault();

            foreach (var person in AllPersons.Values)
            {
                if (!ShouldTrainThisTurn(person, dayInTurn, aiRate)) continue;

                var policy = person.TrainPolicy ?? defaultTrainPolicy;
                var weighting = GetSafePolicyWeighting(policy, person);

                int r = GameObject.WeightedRandom(weighting);
                var teachers = GetTeachers(person);

                switch (r)
                {
                    case 1:
                        TrainAttribute(person, teachers,
                            p => p.Strength, p => p.StrengthPotential,
                            t => t.Strength, t => t.childrenAbilityIncrease,
                            (p, inc) => p.BaseStrength += inc,
                            ratioNumerator: 6, ratioDenominator: 5);
                        break;
                    case 2:
                        TrainAttribute(person, teachers,
                            p => p.Command, p => p.CommandPotential,
                            t => t.Command, t => t.childrenAbilityIncrease,
                            (p, inc) => p.BaseCommand += inc,
                            ratioNumerator: 6, ratioDenominator: 5);
                        break;
                    case 3:
                        TrainAttribute(person, teachers,
                            p => p.Intelligence, p => p.IntelligencePotential,
                            t => t.Intelligence, t => t.childrenAbilityIncrease,
                            (p, inc) => p.BaseIntelligence += inc,
                            ratioNumerator: 6, ratioDenominator: 5);
                        break;
                    case 4:
                        TrainAttribute(person, teachers,
                            p => p.Politics, p => p.PoliticsPotential,
                            t => t.Politics, t => t.childrenAbilityIncrease,
                            (p, inc) => p.BasePolitics += inc,
                            ratioNumerator: 6, ratioDenominator: 5);
                        break;
                    case 5:
                        TrainAttribute(person, teachers,
                            p => p.Glamour, p => p.GlamourPotential,
                            t => t.Glamour, t => t.childrenAbilityIncrease,
                            (p, inc) => p.BaseGlamour += inc,
                            ratioNumerator: 6, ratioDenominator: 5);
                        break;
                    case 6:
                        TrainSkill(person, teachers);
                        break;
                    case 7:
                        TrainStunt(person, teachers);
                        break;
                    case 8:
                        TrainTitle(person, teachers);
                        break;
                }
            }
        }

        /// <summary>
        /// 本回合是否触发培育
        /// </summary>
        /// <param name="person"></param>
        /// <param name="dayInTurn"></param>
        /// <param name="aiRate"></param>
        /// <returns></returns>
        private bool ShouldTrainThisTurn(Person person, int dayInTurn, float aiRate)
        {
            if (!person.Trainable) return false;
        
            float playerRate = IsPlayer(person.Father.BelongedFaction) ? 1 : aiRate;
        
            int chance = (int)(30 / playerRate / dayInTurn);
        
            return StaticMethods.Random(chance) == 0;
        }

        /// <summary>
        /// 安全获取培育策略权重
        /// </summary>
        /// <param name="policy"></param>
        /// <returns></returns>
        private Dictionary<int, float> GetSafePolicyWeighting(TrainPolicy policy, Person person)
        {
            var weighting = new Dictionary<int, float>(policy.Weighting);
            if (person.Age < 8)
            {
                weighting.Remove(8);
            }

            return weighting;
        }
        
        /// <summary>
        /// 基本属性培育
        /// </summary>
        /// <param name="person"></param>
        /// <param name="teachers"></param>
        /// <param name="getPersonValue"></param>
        /// <param name="getPersonPotential"></param>
        /// <param name="getTeacherValue"></param>
        /// <param name="getTeacherIncrease"></param>
        /// <param name="addToBase"></param>
        /// <param name="ratioNumerator"></param>
        /// <param name="ratioDenominator"></param>
        private void TrainAttribute(
            Person person,
            IEnumerable<Person> teachers,
            Func<Person, int> getPersonValue,
            Func<Person, int> getPersonPotential,
            Func<Person, int> getTeacherValue,
            Func<Person, int> getTeacherIncrease,
            Action<Person, int> addToBase,
            int ratioNumerator,
            int ratioDenominator)
        {
            foreach (var teacher in teachers)
            {
                int personValue = getPersonValue(person);
                if (personValue <= 0) continue; // 防止除零

                int strengthChance = (int)(
                    (getTeacherValue(teacher) - personValue + 50 + getTeacherIncrease(teacher))
                    * ((float)getPersonPotential(person) / personValue));

                if (!GameObject.GetChance(strengthChance)) continue;

                var baseIncrement = Math.Max(
                    (getPersonPotential(person) * ratioNumerator / ratioDenominator - personValue) / 10,
                    1) + 1;

                addToBase(person, GameObject.Random(baseIncrement));
                AdjustTeacherRelations(person, teacher);
            }
        }

        /// <summary>
        /// 技能培育
        /// </summary>
        /// <param name="person"></param>
        /// <param name="teachers"></param>
        private void TrainSkill(Person person, IEnumerable<Person> teachers)
        {
            var father = person.Father;
            var mother = person.Mother;

            foreach (var teacher in teachers)
            {
                var skills = new List<Skill>();

                foreach (var skill in teacher.Skills.Values)
                {
                    if (skill.CanBeBorn(person))
                    {
                        skills.Add(skill);
                    }
                }

                foreach (var skill in GameCommonData.AllSkills.Values)
                {
                    if (!skill.CanBeBorn(person)) continue;

                    var skillChance = (skill.GetRelatedAbility(teacher) - 70) / 5;
                    var levelChance = 100 / skill.Level;

                    if (GameObject.GetChance(skillChance) && GameObject.GetChance(levelChance))
                    {
                        skills.Add(skill);
                    }
                }

                var candidateCount = Math.Min(skills.Count, 3);
                var candidateSkills = StaticMethods.GetRandomList(skills).GetRange(0, candidateCount);

                foreach (var skill in candidateSkills)
                {
                    int skillId = skill.ID;
                    int skillChance = 100 / skill.Level + teacher.childrenSkillChanceIncrease;

                    // 如果父母有该技能，则提升机率
                    if ((father != null && father.Skills.ContainsKey(skillId)) || (mother != null && mother.Skills.ContainsKey(skillId)))
                    {
                        skillChance += 5;
                    }

                    if (GameObject.GetChance(skillChance))
                    {
                        person.AddSkill(skill);
                        AdjustTeacherRelations(person, teacher);
                    }
                }
            }
        }

        /// <summary>
        /// 特技培育
        /// </summary>
        /// <param name="person"></param>
        /// <param name="teachers"></param>
        private void TrainStunt(Person person, IEnumerable<Person> teachers)
        {
            var father = person.Father;
            var mother = person.Mother;

            foreach (var teacher in teachers)
            {
                var stunts = new List<Stunt>();

                foreach (var stunt in teacher.Stunts.Values)
                {
                    if (stunt.CanBeBorn(person))
                    {
                        stunts.Add(stunt);
                    }
                }

                var candidates = new List<Stunt>();
                foreach (var stunt in GameCommonData.AllStunts.Values)
                {
                    if (stunt.CanBeBorn(person))
                    {
                        candidates.Add(stunt);
                    }
                }

                int teacherChance = (teacher.Strength + teacher.Command + teacher.Intelligence - 210) / 15;
                if (candidates.Count > 0 && GameObject.GetChance(teacherChance))
                {
                    stunts.Add(StaticMethods.GetRandomItem(candidates));
                }

                if (stunts.Count == 0) continue;

                var stuntToTeach = StaticMethods.GetRandomItem(stunts);

                int extraChance = 0;
                if ((father != null && father.Stunts.ContainsKey(stuntToTeach.ID)) || (mother != null && mother.Stunts.ContainsKey(stuntToTeach.ID)))
                {
                    extraChance += 10;
                }

                int stuntChance = (10 + teacher.childrenStuntChanceIncrease + extraChance) / 3;
                if (GameObject.GetChance(stuntChance))
                {
                    person.AddStunt(stuntToTeach);
                    AdjustTeacherRelations(person, teacher, 10);
                }
            }
        }

        /// <summary>
        /// 称号培育
        /// </summary>
        /// <param name="person"></param>
        /// <param name="teachers"></param>
        private void TrainTitle(Person person, IEnumerable<Person> teachers)
        {
            var father = person.Father;
            var mother = person.Mother;

            foreach (var teacher in teachers)
            {
                var titles = teacher.Titles;

                int maxLevel = 1;
                foreach (var title in titles)
                {
                    if (title.Level > maxLevel && title.Kind.RandomTeachable)
                    {
                        maxLevel = title.Level;
                    }
                }

                maxLevel += teacher.childrenTitleChanceIncrease + 1;

                foreach (var title in GameCommonData.AllTitles.Values)
                {
                    if (title.Kind.RandomTeachable
                        && title.Level <= maxLevel
                        && GameObject.GetChance(title.InheritChance)
                        && title.CanBeBorn(person))
                    {
                        titles.Add(title);
                    }
                }

                foreach (var title in titles)
                {
                    var titleChance = (title.InheritChance + teacher.childrenTitleChanceIncrease) * 3;

                    if ((father != null && father.RealTitles.Contains(title)) || (mother != null && mother.RealTitles.Contains(title)))
                    {
                        titleChance += 5;
                    }

                    if (!GameObject.GetChance(titleChance) || !title.CanBeBorn(person)) continue;

                    var existedTitle = person.GetTitleByKind(title.KindId);

                    // TODO let player choose
                    bool shouldReplace = existedTitle == null
                        || existedTitle.Level < title.Level
                        || (existedTitle.Level == title.Level && existedTitle.Merit < title.Merit);

                    if (shouldReplace)
                    {
                        person.RealTitles.Remove(existedTitle);
                        person.RealTitles.Add(title);
                        AdjustTeacherRelations(person, teacher, 5 * title.Level);
                    }
                }
            }
        }

        /// <summary>
        /// 调整和老师及其相关人物的关系
        /// </summary>
        /// <param name="person"></param>
        /// <param name="teacher"></param>
        private void AdjustTeacherRelations(Person person, Person teacher, int adjust = 5)
        {
            person.AdjustRelation(teacher, 5, adjust);
            teacher.AdjustRelation(person, 2, adjust);

            if (GameObject.GetChance(30))
            {
                var relations = teacher.GetAllRelations();
                var relationsCount = relations.Count;

                foreach (var item in relations)
                {
                    if (GameObject.GetChance(100 / relationsCount))
                    {
                        var minAdjust = Math.Min(adjust, item.Value / 10);
                        person.AdjustRelation(item.Key, 2, minAdjust);
                    }
                }
            }
        }

        public bool SkyEyeSimpleNotification(GameObject gameobject)
        {
            if (Session.GlobalVariables.SkyEyeSimpleNotification && gameobject != null)
            {
                if (gameobject is Person && (this.CurrentPlayer == null || !this.CurrentPlayer.IsPositionKnown((gameobject as Person).Position)))
                {
                    return true;
                }
                if (gameobject is Troop && (this.CurrentPlayer == null || !this.CurrentPlayer.IsPositionKnown((gameobject as Troop).Position)))
                {
                    return true;
                }
                if (gameobject is Architecture && (this.CurrentPlayer == null || !this.CurrentPlayer.IsArchitectureKnown((gameobject as Architecture))))
                {
                    return true;
                }
            }
            return false;
        }

        public List<DiplomaticRelation> GetDiplomaticRelationListByFactionID(int factionId)
        {
            var result = new List<DiplomaticRelation>();

            // 每对势力只有一条关系，按势力逐个查表，避免扫描整张关系表
            foreach (var faction in Factions.Values)
            {
                if (faction.ID == factionId) continue;

                if (DiplomaticRelations.TryGetValue(GetDiplomaticRelationKey(factionId, faction.ID), out var relation))
                {
                    result.Add(relation);
                }
            }

            return result;
        }

        public List<DiplomaticRelationDisplay> GetDiplomaticRelationDisplays(int factionId)
        {
            var result = new List<DiplomaticRelationDisplay>();

            foreach (var relation in GetDiplomaticRelationListByFactionID(factionId))
            {
                string displayName = relation.RelationFaction1ID == factionId ? relation.RelationFaction2String : relation.RelationFaction1String;
                // 列表项按ID比较，用对方势力ID区分每一行
                result.Add(new DiplomaticRelationDisplay(relation, displayName) { ID = relation.GetTheOtherFactionID(factionId) });
            }

            return result;
        }

        public int GetDiplomaticRelation(int factionId1, int factionId2)
        {
            long key = GetDiplomaticRelationKey(factionId1, factionId2);
            if (DiplomaticRelations.TryGetValue(key, out var diplomaticRelation))
            {
                return diplomaticRelation.Relation;
            }

            return 0;
        }

        public bool TryGetDiplomaticRelation(int factionId1, int factionId2, out DiplomaticRelation diplomaticRelation)
        {
            return DiplomaticRelations.TryGetValue(GetDiplomaticRelationKey(factionId1, factionId2), out diplomaticRelation);
        }

        public int GetDiplomaticRelationTruce(int factionId1, int factionId2)
        {
            long key = GetDiplomaticRelationKey(factionId1, factionId2);
            if (DiplomaticRelations.TryGetValue(key, out var diplomaticRelation))
            {
                return diplomaticRelation.Truce;
            }
            
            return 0;
        }

        public void ChangeDiplomaticRelation(int factionId1, int factionId2, int offset)
        {
            if (factionId1 == factionId2) return;

            long key = GetDiplomaticRelationKey(factionId1, factionId2);

            if (DiplomaticRelations.TryGetValue(key, out var diplomaticRelation))
            {
                diplomaticRelation.Relation += offset;
            }
        }

        public void SetDiplomaticRelation(int factionId1, int factionId2, int value)
        {
            if (factionId1 == factionId2) return;

            long key = GetDiplomaticRelationKey(factionId1, factionId2);

            if (DiplomaticRelations.TryGetValue(key, out var diplomaticRelation))
            {
                diplomaticRelation.Relation = value;
            }
        }

        public void SetDiplomaticRelationIfHigher(int factionId1, int factionId2, int value)
        {
            if (factionId1 == factionId2) return;

            long key = GetDiplomaticRelationKey(factionId1, factionId2);

            if (DiplomaticRelations.TryGetValue(key, out var diplomaticRelation))
            {
                diplomaticRelation.Relation = Math.Min(diplomaticRelation.Relation, value);
            }
        }

        public void SetDiplomaticRelationTruce(int factionId1, int factionId2, int value)
        {
            if (factionId1 == factionId2) return;

            long key = GetDiplomaticRelationKey(factionId1, factionId2);

            if (DiplomaticRelations.TryGetValue(key, out var diplomaticRelation))
            {
                diplomaticRelation.Truce = value;
            }
        }

        public void RemoveDiplomaticRelationByFactionID(int factionId)
        {
            foreach (var faction in Session.Current.Scenario.Factions.Values)
            {
                DiplomaticRelations.Remove(GetDiplomaticRelationKey(factionId, faction.ID));
            }
        }

        internal long GetDiplomaticRelationKey(int factionId1, int factionId2)
        {
            int x = Math.Max(factionId1, factionId2);
            int y = Math.Min(factionId1, factionId2);

            // 高32位放较大ID，低32位放较小ID，保证每对势力的key唯一且确定
            return ((long)x << 32) | (uint)y;
        }

        private void InitDiplomaticRelations()
        {
            int legacyThreshold = GlobalVariables?.FriendlyDiplomacyThreshold ?? Session.GlobalVariables?.FriendlyDiplomacyThreshold ?? 300;
            foreach (var rel in DiplomaticRelations.Values)
            {
                if (rel.NeedsLegacyAllianceMigration)
                {
                    // 仅对未记录 AllianceMonths 的旧剧本与旧存档做一次性迁移，保留历史开局同盟（如赤壁孙刘）
                    rel.AllianceMonths = rel.Relation >= legacyThreshold ? DiplomaticRelation.LegacyMigratedAllianceMonths : 0;
                    rel.NeedsLegacyAllianceMigration = false;
                }
            }

            foreach (var faction in Factions.Values)
            {
                foreach (var otherFaction in Factions.Values)
                {
                    int factionId = faction.ID;
                    int otherFactionId = otherFaction.ID;

                    if (factionId == otherFactionId) continue;

                    long key = GetDiplomaticRelationKey(factionId, otherFactionId);

                    if (!DiplomaticRelations.ContainsKey(key))
                    {
                        DiplomaticRelations.Add(key, new DiplomaticRelation(factionId, otherFactionId, 0));
                    }
                }
            }

            RefreshDiplomaticHostageCache();
        }

        private static string GetScenarioPath(string fileName)
        {
            var path = Path.Combine("Content", "Data", "Scenario", $"{fileName}.dat");
            return Platform.Current.GetMODFile(path);
        }

        private static string GetSavePath(string fileName)
        {
            string documentPath = PlatformBase.Current.UserApplicationDataPath;

            return Path.Combine(documentPath, "Save", $"{fileName}.dat");
        }
    }
}