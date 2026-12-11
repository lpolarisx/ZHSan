using GameDatas;
using GameEnums;
using GameGlobal;
using GameManager;
using GameObjects.MapDetail;
using GameObjects.PersonDetail;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;

namespace GameObjects
{
    public partial class Architecture
    {
        private static readonly CityOfficeConfig DefaultCityOfficeConfig = CityOfficeConfig.CreateDefault();

        /// <summary>
        /// 当前生效的城池实权地方官制配置（优先读 CommonData.dat 内 CityOffices.json）
        /// </summary>
        public static CityOfficeConfig CityOfficeSettings =>
            Session.Current?.Scenario?.GameCommonData?.CityOfficeConfig
            ?? CommonData.Current?.CityOfficeConfig
            ?? DefaultCityOfficeConfig;

        private Person civilDeputy = null;
        private Person militaryDeputy = null;

        [DataMember]
        public int CivilDeputyID { get; set; } = -1;

        [DataMember]
        public int CivilDeputyOnDutyDays { get; set; }

        [DataMember]
        public int MilitaryDeputyID { get; set; } = -1;

        [DataMember]
        public int MilitaryDeputyOnDutyDays { get; set; }

        [DataMember]
        public int LastOfficeReviewDay { get; set; }

        /// <summary>
        /// 城池实权官阶层级（严格以实际规模为底线，1格未扩建小城一律为县令）：
        /// -1=无官位(军营)，0=军事据点(关隘/港口)，1=1格县城(县令)，
        /// 2=一扩城池(规模5，太守；未达控州门槛的一扩州治亦为太守)，
        /// 3=二扩巨城(规模>=9) / 控州达标的一扩州治(≥半数或≥3城) / 一扩历史大都 / 大势力一扩国都 / 奉天子扩建京师(州牧·刺史·京尹·都督)
        /// </summary>
        public int OfficeTier
        {
            get
            {
                if (_architectureKind == null || _architectureKind.ID == 4) return -1;
                if (!_architectureKind.HasAgriculture || _architectureKind.ID == 3) return 0;

                // 规模兜底：1 格未扩建小城（含州治所与都城底子）一律为 1 阶县令
                if (JianzhuGuimo < 5)
                {
                    return 1;
                }

                bool expandedMetropolis = _architectureKind.Expandable >= 8;
                bool majorCapital = IsCapital && (BelongedFaction?.ArchitectureCount ?? 0) >= 4;
                if (JianzhuGuimo >= 9 || IsQualifiedStateAdminForTier3() || expandedMetropolis || majorCapital || huangdisuozai)
                {
                    return 3;
                }

                return 2;
            }
        }

        /// <summary>
        /// 州治所是否满足 3 阶州牧/刺史的控州门槛（已扩建且本势力在本州占有至少半数城池或至少 3 城；多城州不可凭单城称刺史）
        /// </summary>
        public bool IsQualifiedStateAdminForTier3()
        {
            if (!IsStateAdmin || JianzhuGuimo < 5 || BelongedFaction == null) return false;
            GetStateControlInfo(BelongedFaction, out int owned, out int total, out _);
            if (total <= 0 || owned <= 0) return false;
            int minRequired = Math.Min(total, Math.Max(2, Math.Min(3, (total + 1) / 2)));
            return owned >= minRequired;
        }

        public CityOfficeTierConfig OfficeTierConfig => CityOfficeSettings.GetTier(Math.Max(0, OfficeTier));

        public bool IsPortArchitecture => _architectureKind != null && _architectureKind.ID == 3;

        /// <summary>
        /// 是否属于需要主官的大城/重镇（空缺时软惩罚，绝不锁扩建或建造）
        /// </summary>
        public bool RequiresGovernor => OfficeTier >= 0 && OfficeTierConfig.RequiresGovernor;

        /// <summary>
        /// 君主本人是否亲驻本城（且未被俘）
        /// </summary>
        public bool IsMonarchInCity => BelongedFaction?.Leader != null
            && BelongedFaction.Leader.Alive
            && BelongedFaction.Leader.Status != PersonStatus.Captive
            && BelongedFaction.Leader.LocationArchitecture == this;

        /// <summary>
        /// 当前实际执政主官（优先县令/太守/州牧；若空缺且君主亲驻则由君主代行）
        /// </summary>
        public Person EffectiveGovernor
        {
            get
            {
                if (Mayor != null && Mayor.Status != PersonStatus.Captive) return Mayor;
                if (IsMonarchInCity) return BelongedFaction.Leader;
                return null;
            }
        }

        /// <summary>
        /// 是否处于“大城空缺主官且非君主亲驻”的软惩罚状态
        /// </summary>
        public bool IsMissingRequiredGovernor => BelongedFaction != null
            && !BelongedFaction.IsAlien
            && RequiresGovernor
            && EffectiveGovernor == null;

        /// <summary>
        /// 本城是否开放固定文佐槽位
        /// </summary>
        public bool HasCivilDeputySlot
        {
            get
            {
                if (OfficeTier < 2) return false;
                var cfg = OfficeTierConfig;
                if (cfg.CivilDeputySlots <= 0) return false;
                if (cfg.MilitarySpecialtyOpensMilitaryDeputy && IsMilitaryOrientedTier2)
                {
                    return false;
                }
                return true;
            }
        }

        /// <summary>
        /// 本城是否开放固定武佐槽位
        /// </summary>
        public bool HasMilitaryDeputySlot
        {
            get
            {
                if (OfficeTier < 2) return false;
                var cfg = OfficeTierConfig;
                if (cfg.MilitaryDeputySlots > 0) return true;
                return cfg.MilitarySpecialtyOpensMilitaryDeputy && IsMilitaryOrientedTier2;
            }
        }

        private bool IsMilitaryOrientedTier2 =>
            (HasMilitarySpecialty || HasFortressSpecialty)
            && !HasAgriSpecialty
            && !HasCommerceSpecialty
            && !HasTechSpecialty;

        /// <summary>
        /// 当前城池的主官地方职衔称谓（全由 CityOffices.json 配置驱动）
        /// </summary>
        public string GovernorOfficeTitle
        {
            get
            {
                int tier = OfficeTier;
                if (tier < 0) return "----";
                var cfg = OfficeTierConfig;
                if (tier == 0)
                {
                    return IsPortArchitecture
                        ? (string.IsNullOrEmpty(cfg.PortGovernorTitle) ? "水军都督" : cfg.PortGovernorTitle)
                        : (string.IsNullOrEmpty(cfg.GovernorTitle) ? "关都尉" : cfg.GovernorTitle);
                }
                if (tier == 3)
                {
                    // 仅称王/称帝后的国都或奉天子京师称“京尹”（汉代河南尹/京兆尹之制）；未称王的诸侯州治仍称州牧/刺史，重镇称都督
                    bool isImperialCapital = (IsCapital && (BelongedFaction?.guanjue ?? 0) >= 13) || huangdisuozai;
                    if (isImperialCapital)
                    {
                        return string.IsNullOrEmpty(cfg.CapitalGovernorTitle) ? "京尹" : cfg.CapitalGovernorTitle;
                    }
                    if (IsQualifiedStateAdminForTier3())
                    {
                        GetStateControlInfo(BelongedFaction, out int owned, out int total, out _);
                        bool fullState = total > 0 && owned >= total;
                        return fullState
                            ? (string.IsNullOrEmpty(cfg.StateAdminFullTitle) ? "州牧" : cfg.StateAdminFullTitle)
                            : (string.IsNullOrEmpty(cfg.StateAdminPartialTitle) ? "刺史" : cfg.StateAdminPartialTitle);
                    }
                    return string.IsNullOrEmpty(cfg.MetropolisGovernorTitle) ? "都督" : cfg.MetropolisGovernorTitle;
                }
                return string.IsNullOrEmpty(cfg.GovernorTitle) ? "县令" : cfg.GovernorTitle;
            }
        }

        /// <summary>
        /// 固定文佐职衔称谓
        /// </summary>
        public string CivilDeputyOfficeTitle
        {
            get
            {
                if (!HasCivilDeputySlot) return "----";
                var cfg = OfficeTierConfig;
                if (IsCapital && !string.IsNullOrEmpty(cfg.CapitalCivilDeputyTitle)) return cfg.CapitalCivilDeputyTitle;
                if (HasAgriSpecialty && !string.IsNullOrEmpty(cfg.AgriCivilDeputyTitle)) return cfg.AgriCivilDeputyTitle;
                if (HasCommerceSpecialty && !string.IsNullOrEmpty(cfg.CommerceCivilDeputyTitle)) return cfg.CommerceCivilDeputyTitle;
                if (HasTechSpecialty && !string.IsNullOrEmpty(cfg.TechCivilDeputyTitle)) return cfg.TechCivilDeputyTitle;
                return string.IsNullOrEmpty(cfg.CivilDeputyTitle) ? "长史" : cfg.CivilDeputyTitle;
            }
        }

        /// <summary>
        /// 固定武佐职衔称谓
        /// </summary>
        public string MilitaryDeputyOfficeTitle
        {
            get
            {
                if (!HasMilitaryDeputySlot) return "----";
                var cfg = OfficeTierConfig;
                if (HasFortressSpecialty && !string.IsNullOrEmpty(cfg.FortressMilitaryDeputyTitle)) return cfg.FortressMilitaryDeputyTitle;
                if (IsQualifiedStateAdminForTier3() && !string.IsNullOrEmpty(cfg.StateMilitaryDeputyTitle)) return cfg.StateMilitaryDeputyTitle;
                return string.IsNullOrEmpty(cfg.MilitaryDeputyTitle) ? "军司马" : cfg.MilitaryDeputyTitle;
            }
        }

        /// <summary>
        /// 固定文佐对象
        /// </summary>
        public Person CivilDeputy
        {
            get
            {
                if (CivilDeputyID < 0) return null;
                if (!HasCivilDeputySlot)
                {
                    CivilDeputy = null;
                    return null;
                }
                if (civilDeputy == null || civilDeputy.ID != CivilDeputyID)
                {
                    civilDeputy = Session.Current?.Scenario?.AllPersons.GetValueOrDefault(CivilDeputyID);
                }
                if (civilDeputy != null && BelongedFaction != null &&
                    (civilDeputy == BelongedFaction.Leader
                    || civilDeputy.ID == MayorID
                    || !civilDeputy.Alive
                    || !civilDeputy.Available
                    || civilDeputy.BelongedFaction != BelongedFaction
                    || (civilDeputy.LocationArchitecture != this && civilDeputy.LocationTroop == null)))
                {
                    CivilDeputy = null;
                }
                return civilDeputy;
            }
            set
            {
                civilDeputy = value;
                CivilDeputyID = value?.ID ?? -1;
                CivilDeputyOnDutyDays = 0;
            }
        }

        /// <summary>
        /// 固定武佐对象
        /// </summary>
        public Person MilitaryDeputy
        {
            get
            {
                if (MilitaryDeputyID < 0) return null;
                if (!HasMilitaryDeputySlot)
                {
                    MilitaryDeputy = null;
                    return null;
                }
                if (militaryDeputy == null || militaryDeputy.ID != MilitaryDeputyID)
                {
                    militaryDeputy = Session.Current?.Scenario?.AllPersons.GetValueOrDefault(MilitaryDeputyID);
                }
                if (militaryDeputy != null && BelongedFaction != null &&
                    (militaryDeputy == BelongedFaction.Leader
                    || militaryDeputy.ID == MayorID
                    || militaryDeputy.ID == CivilDeputyID
                    || !militaryDeputy.Alive
                    || !militaryDeputy.Available
                    || militaryDeputy.BelongedFaction != BelongedFaction
                    || (militaryDeputy.LocationArchitecture != this && militaryDeputy.LocationTroop == null)))
                {
                    MilitaryDeputy = null;
                }
                return militaryDeputy;
            }
            set
            {
                militaryDeputy = value;
                MilitaryDeputyID = value?.ID ?? -1;
                MilitaryDeputyOnDutyDays = 0;
            }
        }

        public string CivilDeputyName => CivilDeputy?.Name ?? "----";
        public string MilitaryDeputyName => MilitaryDeputy?.Name ?? "----";

        public void ClearOfficerFromDeputies(Person person)
        {
            if (person == null) return;
            if (CivilDeputyID == person.ID) CivilDeputy = null;
            if (MilitaryDeputyID == person.ID) MilitaryDeputy = null;
        }

        public void AppointCivilDeputy(Person person)
        {
            if (person == null || !HasCivilDeputySlot || BelongedFaction == null || person == BelongedFaction.Leader) return;
            if (MayorID == person.ID) Mayor = null;
            if (MilitaryDeputyID == person.ID) MilitaryDeputy = null;
            CivilDeputy = person;
            ExpectedFoodCache = -1;
            ExpectedFundCache = -1;
        }

        public void RecallCivilDeputy()
        {
            if (CivilDeputyID >= 0)
            {
                CivilDeputy = null;
                ExpectedFoodCache = -1;
                ExpectedFundCache = -1;
            }
        }

        public void AppointMilitaryDeputy(Person person)
        {
            if (person == null || !HasMilitaryDeputySlot || BelongedFaction == null || person == BelongedFaction.Leader) return;
            if (MayorID == person.ID) Mayor = null;
            if (CivilDeputyID == person.ID) CivilDeputy = null;
            MilitaryDeputy = person;
        }

        public void RecallMilitaryDeputy()
        {
            if (MilitaryDeputyID >= 0)
            {
                MilitaryDeputy = null;
            }
        }

        public List<Person> GetCivilDeputyCandidates()
        {
            var result = new List<Person>();
            if (!HasCivilDeputySlot || BelongedFaction == null) return result;
            foreach (var person in GetPersonsExcludeNvGuan())
            {
                if (person != BelongedFaction.Leader && person.ID != MayorID && person.ID != CivilDeputyID)
                {
                    result.Add(person);
                }
            }
            result.Sort((a, b) => ScoreCivilDeputyCandidate(b).CompareTo(ScoreCivilDeputyCandidate(a)));
            return result;
        }

        public List<Person> GetMilitaryDeputyCandidates()
        {
            var result = new List<Person>();
            if (!HasMilitaryDeputySlot || BelongedFaction == null) return result;
            foreach (var person in GetPersonsExcludeNvGuan())
            {
                if (person != BelongedFaction.Leader && person.ID != MayorID && person.ID != MilitaryDeputyID)
                {
                    result.Add(person);
                }
            }
            result.Sort((a, b) => ScoreMilitaryDeputyCandidate(b).CompareTo(ScoreMilitaryDeputyCandidate(a)));
            return result;
        }

        /// <summary>
        /// 返回指定武将若担任本城地方官的实职头衔（非本城官则返回 null）
        /// </summary>
        public string GetLocalOfficeTitleForPerson(Person person)
        {
            if (person == null || BelongedFaction == null) return null;
            if (Mayor == person)
            {
                string gTitle = GovernorOfficeTitle;
                return gTitle == "京尹" ? $"{Name}尹" : $"{Name}{gTitle}";
            }
            if (CivilDeputy == person) return $"{Name}{CivilDeputyOfficeTitle}";
            if (MilitaryDeputy == person) return $"{Name}{MilitaryDeputyOfficeTitle}";
            return null;
        }

        /// <summary>
        /// 城池实权官每月职务津贴（按城池等级与主/佐官配置）
        /// </summary>
        public int GetOfficeSalaryAllowance(Person person)
        {
            if (person == null || OfficeTier < 0) return 0;
            var cfg = OfficeTierConfig;
            if (Mayor == person) return Math.Max(0, cfg.GovernorSalaryAllowance);
            if (CivilDeputy == person || MilitaryDeputy == person) return Math.Max(0, cfg.DeputySalaryAllowance);
            return 0;
        }

        /// <summary>
        /// 获取武将当前最高的朝廷实职/爵位品阶（用于本官品阶与地方实职联动）
        /// </summary>
        public static int GetPersonOfficialRankLevel(Person person)
        {
            if (person == null) return 0;
            if (person.BelongedFaction?.Leader == person) return 9;
            int maxLv = 0;
            if (person.Titles != null)
            {
                foreach (var t in person.Titles)
                {
                    if (t != null && (t.IsOfficialPost || t.IsPeerage) && t.Level > maxLv)
                    {
                        maxLv = t.Level;
                    }
                }
            }
            return maxLv;
        }

        /// <summary>
        /// 主官朝衔品阶匹配效率倍率：达标获威望加成，未达标不卡死但略微折减（同时享受培养加速）
        /// </summary>
        public float GetGovernorRankEfficiencyMultiplier(Person governor)
        {
            if (governor == null) return 1f;
            if (BelongedFaction?.Leader == governor) return CityOfficeSettings.RankSynergy.QualifiedBonusMultiplier;

            int recLevel = OfficeTierConfig.RecommendedTitleLevel;
            if (recLevel <= 1) return 1f;

            int rankLv = GetPersonOfficialRankLevel(governor);
            if (rankLv >= recLevel)
            {
                return CityOfficeSettings.RankSynergy.QualifiedBonusMultiplier;
            }
            // 高能干才（政/统/智有一项 >= 82 或功绩高）可部分抵消品阶不足
            int topStat = Math.Max(Math.Max(governor.Politics, governor.Command), governor.Intelligence);
            if (topStat >= 85 || governor.OfficerMerit >= recLevel * 5000)
            {
                return 0.96f;
            }
            return CityOfficeSettings.RankSynergy.UnderqualifiedEfficiencyMultiplier;
        }

        public bool IsGovernorUnderqualified(Person governor)
        {
            if (governor == null || BelongedFaction?.Leader == governor) return false;
            int recLevel = OfficeTierConfig.RecommendedTitleLevel;
            return recLevel > 1 && GetPersonOfficialRankLevel(governor) < recLevel;
        }

        public float GovernorOnDutyFactor
        {
            get
            {
                int ramp = Math.Max(1, CityOfficeSettings.OnDutyRampDays);
                if (Mayor != null && Mayor.Status != PersonStatus.Captive)
                {
                    return Math.Clamp(MayorOnDutyDays / (float)ramp, 0f, 1f);
                }
                if (IsMonarchInCity)
                {
                    return 0.85f;
                }
                return 0f;
            }
        }

        public float CivilDeputyOnDutyFactor
        {
            get
            {
                if (CivilDeputy == null || CivilDeputy.Status == PersonStatus.Captive) return 0f;
                int ramp = Math.Max(1, CityOfficeSettings.OnDutyRampDays);
                return Math.Clamp(CivilDeputyOnDutyDays / (float)ramp, 0f, 1f);
            }
        }

        public float MilitaryDeputyOnDutyFactor
        {
            get
            {
                if (MilitaryDeputy == null || MilitaryDeputy.Status == PersonStatus.Captive) return 0f;
                int ramp = Math.Max(1, CityOfficeSettings.OnDutyRampDays);
                return Math.Clamp(MilitaryDeputyOnDutyDays / (float)ramp, 0f, 1f);
            }
        }

        /// <summary>
        /// 州域掌控度计算：统计本州所有非军营城池，本势力全控 -> 1.0，分裂 -> (owned/total) * PartialControlLinearScale
        /// 例如 5 城占 2 城 -> 0.4 * 0.50 = 0.20；占 3 城 -> 0.6 * 0.50 = 0.30；全占 5/5 -> 1.00
        /// </summary>
        public void GetStateControlInfo(Faction faction, out int ownedCities, out int totalCities, out float controlFactor)
        {
            ownedCities = 0;
            totalCities = 0;
            controlFactor = 0f;

            if (LocationState?.Architectures == null || LocationState.Architectures.Count == 0)
            {
                return;
            }

            foreach (var arch in LocationState.Architectures)
            {
                if (arch == null) continue;
                int kindId = arch._architectureKind?.ID ?? arch.KindId;
                if (kindId == 4) continue; // 排除临时军营
                totalCities++;
                if (faction != null && arch.BelongedFaction == faction)
                {
                    ownedCities++;
                }
            }

            if (totalCities <= 0 || ownedCities <= 0)
            {
                controlFactor = 0f;
                return;
            }

            if (ownedCities >= totalCities)
            {
                controlFactor = 1.0f;
                return;
            }

            float ratio = (float)ownedCities / totalCities;
            controlFactor = Math.Clamp(ratio * CityOfficeSettings.StateControl.PartialControlLinearScale, 0f, 0.95f);
        }

        // 缓存“郡 -> 城池列表”，避免在 ExpectedFood/CurrentRateOfInternal 等高频属性中重复全图扫描
        private static GameScenario cachedCommanderyScenario;
        private static int cachedCommanderyProvinceVersion = -1;
        private static int cachedCommanderyArchCount = -1;
        private static Dictionary<int, List<Architecture>> cachedCommanderyArchs;
        private static Dictionary<int, ProvinceMap.CommanderyInfo> cachedArchCommandery;

        private static void EnsureCommanderyCache(GameScenario scenario)
        {
            if (scenario == null) return;
            ProvinceMap.EnsureInitialized(scenario);
            int pVer = ProvinceMap.Version;
            int aCount = scenario.Architectures.Count;
            if (ReferenceEquals(cachedCommanderyScenario, scenario)
                && cachedCommanderyProvinceVersion == pVer
                && cachedCommanderyArchCount == aCount
                && cachedCommanderyArchs != null
                && cachedArchCommandery != null)
            {
                return;
            }

            var byCmd = new Dictionary<int, List<Architecture>>();
            var byArch = new Dictionary<int, ProvinceMap.CommanderyInfo>(aCount);
            foreach (var arch in scenario.Architectures.Values)
            {
                if (arch == null || arch.ArchitectureArea == null || arch.ArchitectureArea.Count == 0) continue;
                int kindId = arch._architectureKind?.ID ?? arch.KindId;
                if (kindId == 4) continue;
                var ap = arch.ArchitectureArea.TopLeft;
                var acmd = ProvinceMap.GetCommandery(ap.X, ap.Y);
                if (acmd == null) continue;
                byArch[arch.ID] = acmd;
                if (!byCmd.TryGetValue(acmd.ID, out var list))
                {
                    list = new List<Architecture>();
                    byCmd[acmd.ID] = list;
                }
                list.Add(arch);
            }

            cachedCommanderyScenario = scenario;
            cachedCommanderyProvinceVersion = pVer;
            cachedCommanderyArchCount = aCount;
            cachedCommanderyArchs = byCmd;
            cachedArchCommandery = byArch;
        }

        /// <summary>
        /// 郡域掌控度计算（基于 ProvinceMap 历史郡边界；仅同郡 >= 2 城时生效，全控跃升至 1.0，未全控线性折扣）
        /// </summary>
        public void GetCommanderyControlInfo(Faction faction, out string commanderyName, out int ownedCities, out int totalCities, out float controlFactor)
        {
            commanderyName = "";
            ownedCities = 0;
            totalCities = 0;
            controlFactor = 0f;

            var scenario = Session.Current?.Scenario;
            if (scenario == null || faction == null || ArchitectureArea == null || ArchitectureArea.Count == 0)
            {
                return;
            }

            EnsureCommanderyCache(scenario);
            if (cachedArchCommandery == null || !cachedArchCommandery.TryGetValue(ID, out var cmd) || cmd == null)
            {
                return;
            }

            commanderyName = cmd.Name ?? "";
            if (!cachedCommanderyArchs.TryGetValue(cmd.ID, out var list) || list.Count < 2)
            {
                totalCities = list?.Count ?? 0;
                if (list != null && list.Count == 1 && list[0].BelongedFaction == faction) ownedCities = 1;
                return;
            }

            totalCities = list.Count;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].BelongedFaction == faction)
                {
                    ownedCities++;
                }
            }

            if (ownedCities <= 0)
            {
                controlFactor = 0f;
                return;
            }

            if (ownedCities >= totalCities)
            {
                controlFactor = 1.0f;
                return;
            }

            float ratio = (float)ownedCities / totalCities;
            controlFactor = Math.Clamp(ratio * CityOfficeSettings.StateControl.CommanderyPartialScale, 0f, 0.90f);
        }

        /// <summary>
        /// 计算当前城池所享受的州治所掌控与州牧品质综合系数（正值=正面加成比例，负值=敌占负面干扰比例）
        /// </summary>
        public float GetEffectiveStateIncomeDelta(out int ownedCities, out int totalCities, out float stateControlFactor, out float stateGovQuality, out bool isHostile)
        {
            ownedCities = 0;
            totalCities = 0;
            stateControlFactor = 0f;
            stateGovQuality = 0f;
            isHostile = false;

            var sc = CityOfficeSettings.StateControl;
            var stateAdmin = LocationState?.StateAdmin;
            if (stateAdmin == null || !stateAdmin.StateAdminEffectAvail() || BelongedFaction == null || stateAdmin.BelongedFaction == null)
            {
                return 0f;
            }

            if (stateAdmin.BelongedFaction == BelongedFaction)
            {
                GetStateControlInfo(BelongedFaction, out ownedCities, out totalCities, out stateControlFactor);
                stateGovQuality = stateAdmin.GetStateGovernorQualityFactor();
                return sc.BaseStateIncomeBonus * stateControlFactor * stateGovQuality;
            }
            if (IsFriendlyWithoutTruce(stateAdmin.BelongedFaction))
            {
                // 盟友掌控州治时按盟友控州占比给 50% 协防/协治折扣
                GetStateControlInfo(stateAdmin.BelongedFaction, out ownedCities, out totalCities, out stateControlFactor);
                stateGovQuality = stateAdmin.GetStateGovernorQualityFactor();
                return sc.BaseStateIncomeBonus * stateControlFactor * stateGovQuality * 0.5f;
            }
            if (IsHostile(stateAdmin.BelongedFaction))
            {
                isHostile = true;
                GetStateControlInfo(stateAdmin.BelongedFaction, out ownedCities, out totalCities, out stateControlFactor);
                stateGovQuality = stateAdmin.GetStateGovernorQualityFactor();
                return -sc.BaseStateHostilePenalty * stateControlFactor * stateGovQuality;
            }
            return 0f;
        }

        /// <summary>
        /// 州治所自身主官品质系数（无主官且非君主亲驻降至 NoStateGovernorQualityFactor；有贤明州牧满槽达 1.0）
        /// </summary>
        public float GetStateGovernorQualityFactor()
        {
            var sc = CityOfficeSettings.StateControl;
            var gov = EffectiveGovernor;
            if (gov == null)
            {
                return sc.NoStateGovernorQualityFactor;
            }
            float ability = Math.Clamp((gov.Politics + gov.Glamour) / 200f, 0f, 1f);
            float ramp = Math.Max(0.35f, GovernorOnDutyFactor);
            float rankMult = GetGovernorRankEfficiencyMultiplier(gov);
            float q = sc.MinStateGovernorQualityFactor + (1f - sc.MinStateGovernorQualityFactor) * ability * ramp * rankMult;
            return Math.Clamp(q, sc.NoStateGovernorQualityFactor, 1.08f);
        }

        /// <summary>
        /// 州治所主官对同州友城的额外辐射光环（内政、远疆治政减免、忠诚）
        /// </summary>
        public void GetStateGovernorAura(out float internalBonus, out float adminExtraDiscount, out int loyaltyBonus, out float stateControlFactor)
        {
            internalBonus = 0f;
            adminExtraDiscount = 0f;
            loyaltyBonus = 0;
            stateControlFactor = 0f;

            var sc = CityOfficeSettings.StateControl;
            var stateAdmin = LocationState?.StateAdmin;
            if (BelongedFaction == null || stateAdmin == null || stateAdmin.BelongedFaction != BelongedFaction || !stateAdmin.StateAdminEffectAvail())
            {
                return;
            }

            var stateGov = stateAdmin.EffectiveGovernor;
            if (stateGov == null) return;

            GetStateControlInfo(BelongedFaction, out _, out _, out stateControlFactor);
            if (stateControlFactor <= 0.001f) return;

            float ramp = Math.Max(0.25f, stateAdmin.GovernorOnDutyFactor);
            float rankMult = stateAdmin.GetGovernorRankEfficiencyMultiplier(stateGov);
            float govPolInt = Math.Clamp((stateGov.Politics + stateGov.Intelligence) / 200f, 0f, 1.1f);
            float govPol = Math.Clamp(stateGov.Politics / 100f, 0f, 1.1f);
            float govGlam = Math.Clamp((stateGov.Glamour - 50f) / 50f, 0f, 1.1f);

            internalBonus = sc.StateGovernorInternalAuraMax * stateControlFactor * govPolInt * ramp * rankMult;
            adminExtraDiscount = sc.StateGovernorAdminDiscountMax * stateControlFactor * govPol * ramp * rankMult;
            loyaltyBonus = (int)Math.Round(sc.StateGovernorLoyaltyAuraMax * stateControlFactor * Math.Max(0.35f, govGlam) * ramp);
        }

        /// <summary>
        /// 城池实权主官 + 文佐对月粮草/月资金的产出加成系数（如 0.12 表示 +12%）
        /// </summary>
        public float GetCityOfficeOutputBonus(bool isFood)
        {
            float bonus = 0f;
            var tierCfg = OfficeTierConfig;
            var gov = EffectiveGovernor;
            if (gov != null && tierCfg.SpecialtyOutputBonusMax > 0f)
            {
                bool matches = isFood
                    ? (HasAgriSpecialty || IsMetropolisOrCore)
                    : (HasCommerceSpecialty || IsMetropolisOrCore);
                if (matches)
                {
                    float stat = isFood
                        ? Math.Clamp(gov.Politics / 100f, 0f, 1.1f)
                        : Math.Clamp((gov.Intelligence * 0.5f + gov.Glamour * 0.5f) / 100f, 0f, 1.1f);
                    float ramp = Math.Max(0.25f, GovernorOnDutyFactor);
                    float rankMult = GetGovernorRankEfficiencyMultiplier(gov);
                    bonus += tierCfg.SpecialtyOutputBonusMax * stat * ramp * rankMult;
                }
            }

            if (CivilDeputy != null && CivilDeputy.Status != PersonStatus.Captive)
            {
                var cCfg = CityOfficeSettings.CivilDeputy;
                float stat = Math.Clamp((CivilDeputy.Politics * 0.6f + CivilDeputy.Intelligence * 0.4f) / 100f, 0f, 1.1f);
                float ramp = Math.Max(0.25f, CivilDeputyOnDutyFactor);
                bonus += cCfg.OutputBonusMax * stat * ramp;
            }

            return bonus;
        }

        /// <summary>
        /// 城池主官（军工/要塞）+ 武佐对驻军训练（士气/战意）的速度加成
        /// </summary>
        public float GetMilitaryOfficeTrainingBonus()
        {
            float bonus = 0f;
            var tierCfg = OfficeTierConfig;
            var gov = EffectiveGovernor;
            if (gov != null && (HasMilitarySpecialty || HasFortressSpecialty || OfficeTier == 0))
            {
                float stat = Math.Clamp((gov.Command + gov.Strength) / 200f, 0f, 1.1f);
                float ramp = Math.Max(0.25f, GovernorOnDutyFactor);
                bonus += Math.Max(0.10f, tierCfg.SpecialtyOutputBonusMax) * stat * ramp * GetGovernorRankEfficiencyMultiplier(gov);
            }
            if (MilitaryDeputy != null && MilitaryDeputy.Status != PersonStatus.Captive)
            {
                var mCfg = CityOfficeSettings.MilitaryDeputy;
                float stat = Math.Clamp((MilitaryDeputy.Command + MilitaryDeputy.Strength) / 200f, 0f, 1.1f);
                float ramp = Math.Max(0.25f, MilitaryDeputyOnDutyFactor);
                bonus += mCfg.TrainingRateMax * stat * ramp;
            }
            return bonus;
        }

        /// <summary>
        /// 武佐对城防耐久修筑/开发的效率加成
        /// </summary>
        public float GetMilitaryDeputyEnduranceBonus()
        {
            if (MilitaryDeputy == null || MilitaryDeputy.Status == PersonStatus.Captive) return 0f;
            var mCfg = CityOfficeSettings.MilitaryDeputy;
            float stat = Math.Clamp((MilitaryDeputy.Command + MilitaryDeputy.Strength) / 200f, 0f, 1.1f);
            float ramp = Math.Max(0.25f, MilitaryDeputyOnDutyFactor);
            return mCfg.EnduranceRateMax * stat * ramp;
        }

        /// <summary>
        /// 武佐坐镇本城时对本城视野内友军部队的主场防御辅助光环
        /// </summary>
        public float GetMilitaryDeputyHomeDefenceAura()
        {
            if (MilitaryDeputy == null || MilitaryDeputy.Status == PersonStatus.Captive || MilitaryDeputy.LocationArchitecture != this)
            {
                return 0f;
            }
            var mCfg = CityOfficeSettings.MilitaryDeputy;
            float stat = Math.Clamp(MilitaryDeputy.Command / 100f, 0f, 1.1f);
            float ramp = Math.Max(0.20f, MilitaryDeputyOnDutyFactor);
            return mCfg.HomeDefenceAuraMax * stat * ramp;
        }

        /// <summary>
        /// 实权地方官每月五维经验、功绩与名声培养成长（在 MonthEvent 中调用）
        /// </summary>
        public void ApplyCityOfficeGrowthMonthly()
        {
            if (BelongedFaction == null || OfficeTier < 0) return;

            var tierCfg = OfficeTierConfig;
            var rotCfg = CityOfficeSettings.AIRotation;
            bool isMilitaryPost = OfficeTier == 0 || FrontLine || HasMilitarySpecialty || HasFortressSpecialty;

            // 1. 主官培养成长（不含君主）
            if (Mayor != null && Mayor.Status == PersonStatus.Normal && Mayor.BelongedFaction == BelongedFaction)
            {
                float tenureScale = Math.Clamp(MayorOnDutyDays / 30f, 0.40f, 1.0f);
                float growMult = tenureScale * (IsGovernorUnderqualified(Mayor) ? CityOfficeSettings.RankSynergy.UnderqualifiedGrowthMultiplier : 1.0f);

                if (isMilitaryPost)
                {
                    float milMult = growMult * rotCfg.FrontlineGrowthBonusMultiplier;
                    Mayor.AddCommandExperience((int)Math.Round(tierCfg.GovernorCmdStrExpPerMonth * milMult));
                    Mayor.AddStrengthExperience((int)Math.Round(tierCfg.GovernorCmdStrExpPerMonth * 0.72f * milMult));
                    Mayor.AddPoliticsExperience((int)Math.Round(tierCfg.GovernorPolIntExpPerMonth * 0.72f * growMult));
                    Mayor.AddIntelligenceExperience((int)Math.Round(tierCfg.GovernorPolIntExpPerMonth * 0.78f * growMult));
                    Mayor.AddGlamourExperience((int)Math.Round(tierCfg.GovernorGlamourExpPerMonth * 0.72f * growMult));
                }
                else
                {
                    Mayor.AddPoliticsExperience((int)Math.Round(tierCfg.GovernorPolIntExpPerMonth * growMult));
                    Mayor.AddIntelligenceExperience((int)Math.Round(tierCfg.GovernorPolIntExpPerMonth * 0.85f * growMult));
                    Mayor.AddGlamourExperience((int)Math.Round(tierCfg.GovernorGlamourExpPerMonth * growMult));
                    Mayor.AddCommandExperience((int)Math.Round(tierCfg.GovernorCmdStrExpPerMonth * growMult));
                }

                Mayor.IncreaseOfficerMerit((int)Math.Round(tierCfg.GovernorMeritPerMonth * growMult));
                Mayor.IncreaseReputation((int)Math.Round(tierCfg.GovernorReputationPerMonth * growMult));
            }

            // 2. 固定文佐成长
            if (CivilDeputy != null && CivilDeputy.Status == PersonStatus.Normal && CivilDeputy.BelongedFaction == BelongedFaction)
            {
                var cCfg = CityOfficeSettings.CivilDeputy;
                float tenureScale = Math.Clamp(CivilDeputyOnDutyDays / 30f, 0.40f, 1.0f);
                CivilDeputy.AddPoliticsExperience((int)Math.Round(cCfg.PolIntExpPerMonth * tenureScale));
                CivilDeputy.AddIntelligenceExperience((int)Math.Round(cCfg.PolIntExpPerMonth * 0.85f * tenureScale));
                CivilDeputy.AddGlamourExperience((int)Math.Round(cCfg.GlamourExpPerMonth * tenureScale));
                CivilDeputy.IncreaseOfficerMerit((int)Math.Round(cCfg.MeritPerMonth * tenureScale));
                CivilDeputy.IncreaseReputation((int)Math.Round(cCfg.ReputationPerMonth * tenureScale));
            }

            // 3. 固定武佐成长
            if (MilitaryDeputy != null && MilitaryDeputy.Status == PersonStatus.Normal && MilitaryDeputy.BelongedFaction == BelongedFaction)
            {
                var mCfg = CityOfficeSettings.MilitaryDeputy;
                float tenureScale = Math.Clamp(MilitaryDeputyOnDutyDays / 30f, 0.40f, 1.0f);
                MilitaryDeputy.AddCommandExperience((int)Math.Round(mCfg.CmdStrExpPerMonth * tenureScale));
                MilitaryDeputy.AddStrengthExperience((int)Math.Round(mCfg.CmdStrExpPerMonth * 0.80f * tenureScale));
                MilitaryDeputy.AddIntelligenceExperience((int)Math.Round(mCfg.CmdStrExpPerMonth * 0.35f * tenureScale));
                MilitaryDeputy.IncreaseOfficerMerit((int)Math.Round(mCfg.MeritPerMonth * tenureScale));
                MilitaryDeputy.IncreaseReputation((int)Math.Round(mCfg.ReputationPerMonth * tenureScale));
            }
        }

        /// <summary>
        /// 识别适合在前线带兵或充当军师的高价值野战人才（避免 AI 把高智军师/智将全部调去后方种田）
        /// </summary>
        public static bool IsFrontlineCombatOrStrategist(Person p)
        {
            if (p == null) return false;
            var rot = CityOfficeSettings.AIRotation;
            if (p.Command >= rot.FrontlineCommanderThreshold || p.Strength >= rot.FrontlineCommanderThreshold)
            {
                return true;
            }
            if (p.FightingForce >= 30000) return true;
            // 高智军师/智将：具备较强统率或高副将/军师战力，适合前线随军用计或带兵
            if (p.Intelligence >= rot.FrontlineStrategistIntelThreshold
                && (p.Command >= 55 || p.SubFightingForce >= 24000 || (p.Stunts != null && p.Stunts.Count >= 2)))
            {
                return true;
            }
            return false;
        }

        /// <summary>
        /// 判定武将与君主的亲缘/亲信层级：2=直系血亲/配偶/结义兄弟，1=宗室族亲/亲密故旧，0=普通臣属
        /// </summary>
        public static int GetMonarchKinshipTier(Person person, Faction faction)
        {
            var leader = faction?.Leader;
            if (person == null || leader == null || person == leader) return 0;
            if (leader.HasCloseStrainTo(person) || leader.IsVeryCloseTo(person)) return 2;
            if (leader.HasLooseStrainTo(person)
                || (leader.Strain >= 0 && person.Strain == leader.Strain)
                || leader.IsCloseTo(person))
            {
                return 1;
            }
            return 0;
        }

        /// <summary>
        /// 君主宗亲/亲信在大城要职中的信任加分（仅限 2/3 阶大城重镇；危急前线减半且过滤极低能力）
        /// </summary>
        public float GetMonarchFavorGovernorBonus(Person p)
        {
            if (p == null || BelongedFaction == null || OfficeTier < 2) return 0f;
            int kinTier = GetMonarchKinshipTier(p, BelongedFaction);
            if (kinTier <= 0) return 0f;

            var rot = CityOfficeSettings.AIRotation;
            float bonus = kinTier >= 2 ? rot.DirectKinOrSwornGovernorBonus : rot.ClanOrCloseFriendGovernorBonus;

            bool besiegedFront = FrontLine || HasHostileTroopsInView() || RecentlyAttacked > 0;
            if (besiegedFront)
            {
                if (p.Command < rot.FrontlineMinCombatForFavor && p.Strength < rot.FrontlineMinCombatForFavor)
                {
                    return 0f;
                }
                bonus *= rot.FrontlineFavorScale;
            }
            return bonus;
        }

        /// <summary>
        /// AI 主官候选人岗位适配评分（按前线军事 vs 后方政务区分，避免后方强抢前线智将，同时在大城要职中体现君主亲信信任）
        /// </summary>
        public float ScoreGovernorCandidate(Person p)
        {
            if (p == null) return -1f;
            var rot = CityOfficeSettings.AIRotation;
            bool isFrontlineMilitary = OfficeTier == 0
                || FrontLine
                || HasHostileTroopsInView()
                || HasFortressSpecialty
                || (HasMilitarySpecialty && !HasAgriSpecialty && !HasCommerceSpecialty);

            float rankBonus = GetPersonOfficialRankLevel(p) * 8f;
            float favorBonus = GetMonarchFavorGovernorBonus(p);
            float score;
            if (isFrontlineMilitary)
            {
                // 前线大城/要塞/关隘：需要能打能守的统帅与智将（可发挥太守亲征光环）
                score = p.Command * 1.15f
                    + p.Strength * 0.80f
                    + p.Intelligence * 0.70f
                    + p.Politics * 0.45f
                    + (p.Braveness + p.Calmness) * 4.5f
                    + rankBonus
                    + favorBonus;
            }
            else
            {
                // 后方农/商/学/州治：以政务、智谋、魅力为主，大城重镇适度向宗室亲信倾斜
                score = p.Politics * 1.20f
                    + p.Intelligence * 0.65f
                    + p.Glamour * 0.75f
                    + p.Command * 0.20f
                    + rankBonus
                    + favorBonus;

                // 尽量不把适合前线带兵/随军用计的智将与猛将按死在后方当文官太守
                if (IsFrontlineCombatOrStrategist(p))
                {
                    score *= rot.RearFrontlineTalentPenalty;
                }
            }
            return score;
        }

        public float ScoreCivilDeputyCandidate(Person p)
        {
            if (p == null) return -1f;
            var rot = CityOfficeSettings.AIRotation;
            float score = p.Politics * 1.25f + p.Intelligence * 0.75f + p.Glamour * 0.65f;
            if (IsFrontlineCombatOrStrategist(p) && !FrontLine)
            {
                score *= rot.RearFrontlineTalentPenalty;
            }
            return score;
        }

        public float ScoreMilitaryDeputyCandidate(Person p)
        {
            if (p == null) return -1f;
            return p.Command * 1.15f + p.Strength * 1.00f + p.Intelligence * 0.35f + (p.Braveness + p.Calmness) * 3.5f;
        }

        /// <summary>
        /// 城池实权官状态简报（供 UI 展示加成与空缺提示）
        /// </summary>
        public string GetOfficeStatusSummary()
        {
            if (OfficeTier < 0) return "军营不设地方官";
            if (IsMissingRequiredGovernor)
            {
                var cfg = OfficeTierConfig;
                int effPct = (int)Math.Round(cfg.NoGovernorInternalMultiplier * 100);
                return $"重镇空缺{GovernorOfficeTitle}：内政{effPct}%，城内忠诚-{cfg.NoGovernorLoyaltyPenalty}（不影响扩建）";
            }

            var gov = EffectiveGovernor;
            if (gov == null)
            {
                return $"普通县城不强制设{GovernorOfficeTitle}（空缺无惩罚，任命可加速内政与培养）";
            }

            int rampPct = (int)Math.Round(GovernorOnDutyFactor * 100);
            string rankTag = IsMonarchInCity && Mayor == null
                ? "君主亲政"
                : (IsGovernorUnderqualified(gov) ? "破格任用(成长+20%)" : "品阶相符(威望加成)");
            return $"{(Mayor == null ? "君主代行" : $"{GovernorOfficeTitle}在任{MayorOnDutyDays}天")} · 磨合{rampPct}% · {rankTag}";
        }
    }
}
