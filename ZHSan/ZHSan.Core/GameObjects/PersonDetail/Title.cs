using GameDatas;
using GameEnums;
using GameGlobal;
using GameManager;
using GameObjects.Conditions;
using GameObjects.Influences;
using System;
using System.Collections.Generic;
using System.Linq;

namespace GameObjects.PersonDetail;

/// <summary>
/// 称号
/// </summary>
public class Title : GameObject
{
    public const int FemaleOfficialKindId = 5;
    public const int PeerageKindId = 10;
    public const int MilitaryOfficialKindId = 20;
    public const int CivilOfficialKindId = 21;

    /// <summary>
    /// 实职官位（武官/文官互斥，一人仅任一职）
    /// </summary>
    public bool IsOfficialPost => KindId == MilitaryOfficialKindId || KindId == CivilOfficialKindId;

    /// <summary>
    /// 爵位（可与实职兼任）
    /// </summary>
    public bool IsPeerage => KindId == PeerageKindId;

    /// <summary>
    /// 女官
    /// </summary>
    public bool IsFemaleOfficial => KindId == FemaleOfficialKindId;

    /// <summary>
    /// 计入月俸的官爵（实职、爵位、女官；个人称号与合称不计月俸）
    /// </summary>
    public bool IsSalariedOffice => IsOfficialPost || IsPeerage || IsFemaleOfficial;

    /// <summary>
    /// 按势力君主官爵（Faction.guanjue）限制下属最高可授实职品阶（1~10阶）
    /// </summary>
    public static int GetMaxOfficialLevelForFaction(Faction faction)
    {
        if (faction == null) return 0;
        int rank = faction.guanjue;
        if (rank >= 14) return 10; // 皇帝：大将军/大司马/三公/丞相（兼容9~10阶）
        if (rank >= 13) return 8; // 王：卫/车骑/骠骑/大都督/尚书令/御史大夫
        if (rank >= 11) return 7; // 大司马/大将军：四方将军/九卿/州牧
        if (rank >= 9) return 6;  // 左将军/骠骑大将军：四镇/四征/中书/侍中/仆射
        if (rank >= 8) return 5;  // 州牧：四平/四安/御史中丞/光禄大夫
        if (rank >= 7) return 4;  // 刺史：杂号将军/各署令/尚书郎
        if (rank >= 6) return 3;  // 太守：中郎将/偏裨将军/长史/参军/掾属
        if (rank >= 5) return 2;  // 中郎将：五营/杂号校尉/别驾/治中/从事
        return 1;                 // 校尉及以下：都尉/别部司马/军司马/县令/县丞/主簿/功曹
    }

    /// <summary>
    /// 按势力君主官爵限制下属最高可授爵位品阶（0~9阶）：
    /// 常规诸侯称王始封侯（1~6阶），称帝始封万户侯/郡公/诸王（7~9阶）；
    /// 非异族势力拥立汉帝且君主官爵达大司马/大将军（>=11）时，可提前表封 1~4 阶（关内侯~都亭侯）。
    /// </summary>
    public static int GetMaxPeerageLevelForFaction(Faction faction)
    {
        if (faction == null) return 0;
        int rank = faction.guanjue;
        if (rank >= 14) return 9; // 皇帝：全阶可封（含万户侯/郡公/诸王）
        if (rank >= 13) return 6; // 王：最高至县侯（1~6阶：关内侯~县侯）
        if (rank >= 11 && !faction.IsAlien && faction.HasEmperor()) return 4; // 挟天子 + 大司马/大将军：可提前表封 1~4 阶
        return 0;                 // 未称王且未挟天子：不可封爵
    }

    /// <summary>
    /// 当前官爵所需的最低势力君主官爵ID（供界面展示）
    /// </summary>
    public int RequiredFactionOfficialRank
    {
        get
        {
            if (IsOfficialPost)
            {
                return Level switch
                {
                    >= 9 => 14,
                    8 => 13,
                    7 => 11,
                    6 => 9,
                    5 => 8,
                    4 => 7,
                    3 => 6,
                    2 => 5,
                    _ => 0
                };
            }
            if (IsPeerage)
            {
                return Level switch
                {
                    >= 7 => 14,
                    _ => 13
                };
            }
            return 0;
        }
    }

    /// <summary>
    /// 是否支持“拥立天子 + 大司马/大将军”提前表封（1~4阶侯爵）
    /// </summary>
    public bool SupportsEmperorProxyPeerage => IsPeerage && Level >= 1 && Level <= 4;

    /// <summary>
    /// 势力在指定品阶的实职官位（武官+文官合计）总编制上限（金字塔结构，随城池数缩放）
    /// </summary>
    public static int GetFactionOfficialLevelQuota(Faction faction, int level)
    {
        if (faction == null) return 0;
        int archCount = Math.Max(1, faction.ArchitectureCount);
        return level switch
        {
            >= 10 => 2,
            9 => 3,
            8 => 4,
            7 => Math.Min(8, 2 + archCount / 2),
            6 => Math.Min(12, 2 + archCount),
            5 => Math.Min(16, 3 + archCount),
            4 => Math.Min(24, 3 + archCount * 2),
            3 => Math.Min(32, 4 + archCount * 2),
            2 => Math.Min(40, 5 + archCount * 3),
            _ => Math.Min(60, 6 + archCount * 4)
        };
    }

    /// <summary>
    /// 势力在指定品阶的爵位总编制上限（随城池数缩放，避免滥封）
    /// </summary>
    public static int GetFactionPeerageLevelQuota(Faction faction, int level)
    {
        if (faction == null) return 0;
        int archCount = Math.Max(1, faction.ArchitectureCount);
        return level switch
        {
            >= 9 => 3,
            8 => Math.Min(6, 1 + archCount / 15),
            7 => Math.Min(10, 2 + archCount / 12),
            6 => Math.Min(12, 2 + archCount / 8),
            5 => Math.Min(16, 3 + archCount / 6),
            4 => Math.Min(20, 3 + archCount / 5),
            3 => Math.Min(24, 4 + archCount / 4),
            2 => Math.Min(28, 4 + archCount / 3),
            _ => Math.Min(32, 5 + archCount / 3)
        };
    }

    private static int CountFactionPersonsMatching(Faction faction, Person exclude, Func<Person, bool> predicate, int stopAt = int.MaxValue)
    {
        if (faction == null) return 0;
        var scenario = Session.Current.Scenario;
        int count = 0;

        foreach (var arch in faction.Architectures)
        {
            var list = scenario.GetPersonListInternal(arch);
            if (list != null)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    var p = list[i];
                    if (p != exclude && predicate(p) && ++count >= stopAt) return count;
                }
            }
            var moving = scenario.GetMovingPersonListInternal(arch);
            if (moving != null)
            {
                for (int i = 0; i < moving.Count; i++)
                {
                    var p = moving[i];
                    if (p != exclude && predicate(p) && ++count >= stopAt) return count;
                }
            }
        }

        foreach (var troop in faction.Troops)
        {
            var tPersons = troop.Persons;
            for (int i = 0; i < tPersons.Count; i++)
            {
                var p = tPersons[i];
                if (p != exclude && predicate(p) && ++count >= stopAt) return count;
            }
        }

        var captives = scenario.GetAllCaptivesCached();
        for (int i = 0; i < captives.Count; i++)
        {
            var c = captives[i];
            if (c.CaptiveFaction == faction && c.CaptivePerson != exclude && c.CaptivePerson != null && predicate(c.CaptivePerson))
            {
                if (++count >= stopAt) return count;
            }
        }

        return count;
    }

    private static bool HasOfficialAtLevel(Person p, int level)
    {
        var titles = p.RealTitles;
        for (int i = 0; i < titles.Count; i++)
        {
            var t = titles[i];
            if (t != null && t.IsOfficialPost && t.Level == level) return true;
        }
        return false;
    }

    private static bool HasPeerageAtLevel(Person p, int level)
    {
        var titles = p.RealTitles;
        for (int i = 0; i < titles.Count; i++)
        {
            var t = titles[i];
            if (t != null && t.IsPeerage && t.Level == level) return true;
        }
        return false;
    }

    public static int CountFactionOfficialAtLevel(Faction faction, int level, Person exclude = null)
    {
        return CountFactionPersonsMatching(faction, exclude, p => HasOfficialAtLevel(p, level));
    }

    public static int CountFactionPeerageAtLevel(Faction faction, int level, Person exclude = null)
    {
        return CountFactionPersonsMatching(faction, exclude, p => HasPeerageAtLevel(p, level));
    }

    #region DataMember

    /// <summary>
    /// 类别
    /// </summary>
    public TitleKind Kind { get; set; }

    /// <summary>
    /// 类别Id
    /// </summary>
    public int KindId { get; set; }

    /// <summary>
    /// 等级
    /// </summary>
    public int Level { get; set; }

    /// <summary>
    /// 战斗
    /// </summary>
    public bool Combat { get; set; }

    /// <summary>
    /// 手动授予
    /// </summary>
    public bool ManualAward { get; set; }

    /// <summary>
    /// 薪金
    /// </summary>
    public int FundForHolder { get; set; }

    /// <summary>
    /// 影响列表
    /// </summary>
    public string InfluencesString { get; set; }

    /// <summary>
    /// 条件列表
    /// </summary>
    public string ConditionTableString { get; set; }

    /// <summary>
    /// 生成武將条件
    /// </summary>
    public string GenerateConditionsString { get; set; }

    /// <summary>
    /// 建筑条件
    /// </summary>
    public string ArchitectureConditionsString { get; set; }

    /// <summary>
    /// 势力条件
    /// </summary>
    public string FactionConditionsString { get; set; }

    /// <summary>
    /// 失去条件
    /// </summary>
    public string LoseConditionsString { get; set; }

    /// <summary>
    /// 自动习得机率：每天有1除以此数的机率自动习得这个称号。0为不会自动习得
    /// </summary>
    public int AutoLearn { get; set; }

    /// <summary>
    /// 习得对话
    /// </summary>
    public string AutoLearnText { get; set; }

    /// <summary>
    /// 习得传令官对话
    /// </summary>
    public string AutoLearnTextByCourier { get; set; }

    /// <summary>
    /// 全地图数目上限
    /// </summary>
    public int MapLimit { get; set; }

    /// <summary>
    /// 势力数目上限
    /// </summary>
    public int FactionLimit { get; set; }

    /// <summary>
    /// 继承机率
    /// </summary>
    public int InheritChance { get; set; }

    /// <summary>
    /// 不同生成武将类型获得机率
    /// </summary>
    public int[] GenerationChance { get; set; } = new int[10];

    #endregion

    //public ConditionTable LoseArchitectureConditions = new ConditionTable(); //失去建筑条件
    // public ConditionTable LoseFactionConditions = new ConditionTable(); //失去势力条件

    public Title(TitleConfig config)
    {
        ID = config.Id;
        Name = config.Name;
        KindId = config.KindId;
        Level = config.Level;
        Combat = config.Combat;
        ManualAward = config.ManualAward;
        FundForHolder = config.FundForHolder;
        InfluencesString = config.InfluencesString;
        ConditionTableString = config.ConditionTableString;
        GenerateConditionsString = config.GenerateConditionsString;
        ArchitectureConditionsString = config.ArchitectureConditionsString;
        FactionConditionsString = config.FactionConditionsString;
        LoseConditionsString = config.LoseConditionsString;
        AutoLearn = config.AutoLearn;
        AutoLearnText = config.AutoLearnText;
        AutoLearnTextByCourier = config.AutoLearnTextByCourier;
        MapLimit = config.MapLimit;
        FactionLimit = config.FactionLimit;
        InheritChance = config.InheritChance;
        GenerationChance = config.GenerationChance;
    }

    public Dictionary<int, Influence> Influences { get; set; } = new();

    public List<Condition> Conditions { get; set; } = new();

    public List<Condition> GenerateConditions { get; set; } = new();

    public List<Condition> ArchitectureConditions { get; set; } = new();

    public List<Condition> FactionConditions { get; set; } = new();

    public List<Condition> LoseConditions { get; set; } = new();

    /// <summary>
    /// 学习条件字符串（个人/建筑/势力）中是否存在未解析的缺失条件 ID；存在时禁止习得，防止配置漏项导致条件失效放行
    /// </summary>
    public bool HasUnresolvedLearnCondition { get; set; }

    public List<Person> Persons { get; set; } = new();

    private bool? containsLeaderOnlyCache = null;
    public bool ContainsLeaderOnly
    {
        get
        {
            if (containsLeaderOnlyCache != null)
            {
                return containsLeaderOnlyCache.Value;
            }
            foreach (var influence in Influences.Values)
            {
                if (influence.KindId == 281)
                {
                    containsLeaderOnlyCache = true;
                    return true;
                }
            }
            containsLeaderOnlyCache = false;
            return false;
        }
    }

    public MilitaryType MilitaryTypeOnly
    {
        get
        {
            foreach (var influence in Influences.Values)
            {
                if (influence.KindId == 290)
                {
                    return (MilitaryType)Enum.Parse(typeof(MilitaryType), influence.Parameter);
                }
            }
            return MilitaryType.Other;
        }
    }


    public int MilitaryKindOnly
    {
        get
        {
            foreach (var influence in Influences.Values)
            {
                if (influence.KindId == 300) return influence.GetIntParam();
            }

            return -1;
        }
    }

    public bool CanLearn(Person person)
    {
        return CanLearn(person, false);
    }

    /// <summary>
    /// 校验带俸官爵在指定势力下是否符合君主官爵门槛及势力条件（不含名额编制，用于日常与读档校验）
    /// </summary>
    public bool IsSalariedOfficeEligibleForFaction(Person person, Faction faction)
    {
        if (!IsSalariedOffice) return true;
        if (faction == null || faction.Leader == person) return false;
        if (IsOfficialPost && Level > GetMaxOfficialLevelForFaction(faction)) return false;
        if (IsPeerage && Level > GetMaxPeerageLevelForFaction(faction)) return false;
        if (FactionConditions.Count > 0 && !Condition.CheckConditionList(FactionConditions, faction)) return false;
        return true;
    }

    /// <summary>
    /// 校验带俸官爵转入新势力时是否满足门槛、势力条件、单官上限与同阶总编制
    /// </summary>
    public bool IsSalariedOfficeWithinFactionQuota(Person person, Faction faction)
    {
        if (!IsSalariedOfficeEligibleForFaction(person, faction)) return false;
        if (!IsSalariedOffice) return true;

        if (IsOfficialPost)
        {
            int levelQuota = GetFactionOfficialLevelQuota(faction, Level);
            if (CountFactionPersonsMatching(faction, person, p => HasOfficialAtLevel(p, Level), stopAt: levelQuota) >= levelQuota)
            {
                return false;
            }
        }
        else if (IsPeerage)
        {
            int peerageQuota = GetFactionPeerageLevelQuota(faction, Level);
            if (peerageQuota < int.MaxValue && CountFactionPersonsMatching(faction, person, p => HasPeerageAtLevel(p, Level), stopAt: peerageQuota) >= peerageQuota)
            {
                return false;
            }
        }

        if (this.FactionLimit <= 0) return false;
        if (CountFactionPersonsMatching(faction, person, p => p.RealTitles.Contains(this), stopAt: this.FactionLimit) >= this.FactionLimit)
        {
            return false;
        }
        return true;
    }

    public bool WillLose(Person person) //失去条件
    {
        if (LoseConditions.Count > 0 && Condition.CheckConditionList(LoseConditions, person))
        {
            return true;
        }
        if (IsSalariedOffice && person != null && !IsSalariedOfficeEligibleForFaction(person, person.BelongedFaction))
        {
            return true;
        }
        return false;
    }

    public bool CheckLimit(Person person)
    {
        var faction = person.BelongedFaction;
        if (IsSalariedOffice && (faction == null || faction.Leader == person))
        {
            return false;
        }
        if (faction != null)
        {
            // 下属官爵品阶不得超过君主官爵允许的上限
            if (IsOfficialPost && Level > GetMaxOfficialLevelForFaction(faction))
            {
                return false;
            }
            if (IsPeerage && Level > GetMaxPeerageLevelForFaction(faction))
            {
                return false;
            }

            // 同品阶总编制限制（排除本人，便于转岗）
            if (IsOfficialPost)
            {
                int levelQuota = GetFactionOfficialLevelQuota(faction, Level);
                if (CountFactionPersonsMatching(faction, person, p => HasOfficialAtLevel(p, Level), stopAt: levelQuota) >= levelQuota)
                {
                    return false;
                }
            }
            else if (IsPeerage)
            {
                int peerageQuota = GetFactionPeerageLevelQuota(faction, Level);
                if (peerageQuota < int.MaxValue && CountFactionPersonsMatching(faction, person, p => HasPeerageAtLevel(p, Level), stopAt: peerageQuota) >= peerageQuota)
                {
                    return false;
                }
            }

            // 单官名额限制（排除本人）
            if (this.FactionLimit <= 0) return false;
            if (faction.PersonCount >= this.FactionLimit)
            {
                if (CountFactionPersonsMatching(faction, person, p => p.RealTitles.Contains(this), stopAt: this.FactionLimit) >= this.FactionLimit)
                {
                    return false;
                }
            }
        }
        if (this.MapLimit <= 0) return false;
        if (Session.Current.Scenario.AllPersons.Count >= this.MapLimit)
        {
            int cnt = 0;
            foreach (var p in Session.Current.Scenario.AllPersons.Values)
            {
                if (p == person) continue;
                if ((p.Alive || p.Available) && p.RealTitles.Contains(this))
                {
                    if (++cnt >= this.MapLimit) return false;
                }
            }
        }
        return true;
    }

    public bool CanLearn(Person person, bool ignoreAutoLearn)
    {
        if (HasUnresolvedLearnCondition) return false;
        if (AutoLearn > 0 && !ignoreAutoLearn) return false;
        if (this.ManualAward && !ignoreAutoLearn) return false;
        if (!Condition.CheckConditionList(Conditions, person)) return false;
        if (!Condition.CheckConditionList(ArchitectureConditions, person.LocationArchitecture)) return false;
        if (!Condition.CheckConditionList(FactionConditions, person.BelongedFaction)) return false;
        return CheckLimit(person);
    }

    public bool CanBeChosenForGenerated(Person person)
    {
        if (Conditions.Any(x => x.Kind.ID == 902)) return false;

        return Condition.CheckConditionList(GenerateConditions, person);
    }

    public bool CanBeBorn()
    {
        if (Conditions.Any(x => x.Kind.ID == 901)) return false;

        return true;
    }

    public bool CanBeBorn(Person person)
    {
        if (Conditions.Any(x => x.Kind.ID == 901)) return false;

        return Condition.CheckConditionList(GenerateConditions, person);
    }

    public int ConditionCount => Conditions.Count;

    public string Description => string.Join("•", Influences.Values.Select(x => x.Description));

    public int InfluenceCount => Influences.Count;

    public string KindName => Kind.Name;

    public int Merit => (int)AIPersonValue;

    public int FightingMerit => (int)AIFightingPersonValue;

    public int SubOfficerMerit => (int)AISubOfficerPersonValue;

    public string Prerequisite
    {
        get
        {
            var str = StaticMethods.SaveNameToString(Conditions) + 
                      StaticMethods.SaveNameToString(ArchitectureConditions) +
                      StaticMethods.SaveNameToString(FactionConditions);

            /*
            foreach (Condition condition in this.LoseConditions.Conditions.Values)
            {
                str = str + "•" + condition.Name;
            }
            */

            return str;
        }
    }

    public string DetailedName => $"{Level}级{KindName}「{Name}」";

    private double? aiPersonValue = null;
    public double AIPersonValue
    {
        get
        {
            if (aiPersonValue != null)
            {
                return aiPersonValue.Value;
            }

            calculatePersonValues();
            return aiPersonValue.Value;
        }
    }

    private double? aiFightingPersonValue = null;
    public double AIFightingPersonValue
    {
        get
        {
            if (aiFightingPersonValue != null)
            {
                return aiFightingPersonValue.Value;
            }

            calculatePersonValues();
            return aiFightingPersonValue.Value;
        }
    }

    private double? aiSubofficerPersonValue = null;
    public double AISubOfficerPersonValue
    {
        get
        {
            if (aiSubofficerPersonValue != null)
            {
                return aiSubofficerPersonValue.Value;
            }

            calculatePersonValues();
            return aiSubofficerPersonValue.Value;
        }
    }

    private void calculatePersonValues()
    {
        double d = 1;
        bool hasKind = false;
        bool hasType = false;

        aiPersonValue = 0;
        aiFightingPersonValue = 0;
        aiSubofficerPersonValue = 0;
        bool leaderEffective = false;
        foreach (var influence in Influences.Values)
        {
            var kind = influence.Kind;

            switch (kind.ID)
            {
                case 281:
                    d *= 0.8;
                    leaderEffective = true;
                    break;
                case 290:
                    if (hasKind)
                    {
                        d *= 1.2;
                    }
                    else
                    {
                        hasKind = true;
                        d *= 0.4;
                    }
                    break;
                case 300:
                    if (hasType)
                    {
                        d *= 1.1;
                        if (d > 1)
                        {
                            d = 1;
                        }
                    }
                    else
                    {
                        hasKind = true;
                        d *= 0.2;
                    }
                    break;
            }

            var personValue = influence.AIPersonValue;

            aiPersonValue += personValue * d;
            if (kind.Combat)
            {
                aiFightingPersonValue += personValue * d;
            }

            if (!leaderEffective && kind.Combat)
            {
                aiSubofficerPersonValue += personValue * d;
            }
        }
    }

    private int? aiPersonLevel = null;
    public int AIPersonLevel
    {
        get
        {
            if (aiPersonLevel != null)
            {
                return aiPersonLevel.Value;
            }
            if (AIPersonValue < 14)
            {
                aiPersonLevel = 1;
            }
            else
            {
                double a = 35.0 / 11.0;
                float b = 5;
                double c = 14 - AIPersonValue;
                aiPersonLevel = (int)Math.Ceiling((-b + Math.Sqrt(b * b - 4 * a * c)) / (2 * a));
            }
            return aiPersonLevel.Value;
        }
    }

    public static Dictionary<int, List<Title>> GetKindTitleDictionary()
    {
        return Session.Current.Scenario.GameCommonData.AllTitles.Values
               .GroupBy(t => t.KindId)
               .ToDictionary(g => g.Key, g => g.ToList());
    }
}