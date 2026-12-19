using GameDatas;
using GameEnums;
using GameGlobal;
using GameManager;
using GameObjects.PersonDetail;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using Tools;

namespace GameObjects.FactionDetail
{
    public enum RebellionMode
    {
        None = 0,
        CityUprising = 1,       // 后方/边镇单城或多城联动反叛自立（宗族/亲密党羽响应）
        FieldDefection = 2,     // 前方领兵阵前倒戈投敌
        FieldMutiny = 3,        // 前方大将拥兵反戈夺城自立
        CityDefection = 4       // 前线/边镇单城或多城直接献城倒戈给临近势力（旧主/亲友/敌国里应外合）
    }

    public readonly struct RebellionCandidate
    {
        public Person Leader { get; init; }
        public float DesireScore { get; init; }
        public RebellionMode Mode { get; init; }
        public Architecture BaseCity { get; init; }
        public Troop LeaderTroop { get; init; }
        public Faction DefectionTarget { get; init; }
        public string ReasonTag { get; init; }
        public bool IsCovertHighRisk { get; init; }
    }

    /// <summary>
    /// 大势力内部反叛引擎：
    /// - 势力体量越大、君主官爵越高、连年征战/恶名/挟天子时，内部隐患越重；
    /// - 完全基于人物数据（野心、义理、厌恶、相性差、忠诚、实权主官、领兵兵权、家族血缘、亲密好友）驱动：
    ///   1) 后方/边镇多城联动反叛（家族与亲信主官同步举城响应）
    ///   2) 前方领兵阵前倒戈（携同军团/附近亲信部队投向敌方）
    ///   3) 前方领兵反戈夺城自立（据出发城/就近重镇起兵并与原主开战）
    /// - 对玩家势力设有提前 2 个月密报预警机制，给予赏赐/调离/夺兵权的应对窗口。
    /// </summary>
    public static class FactionRebellionHelper
    {
        // 记录玩家势力已发密报预警的高危武将（key: factionId -> (personId -> 已预警月数)）
        private static GameScenario trackedScenario;
        private static readonly Dictionary<int, Dictionary<int, int>> PlayerWarningCounters = new();

        /// <summary>
        /// 防止反叛/倒戈内部调动人物或任命太守时递归触发“削藩逼反”检定
        /// </summary>
        internal static bool IsExecutingRebellion { get; private set; }

        public static void ProcessMonthlyRebellions(GameScenario scenario)
        {
            if (scenario == null) return;
            if (!Session.GlobalVariables.WujiangYoukenengDuli) return;

            var cfg = FactionScaleHelper.Rebellion;
            if (!cfg.Enabled) return;

            if (trackedScenario != scenario)
            {
                trackedScenario = scenario;
                PlayerWarningCounters.Clear();
            }

            var factions = scenario.Factions.Values
                .Where(f => f != null && !f.Destroyed && !f.IsAlien && f.Capital != null && f.Capital.BelongedFaction == f)
                .ToList();

            foreach (var faction in StaticMethods.GetRandomList(factions))
            {
                if (faction.Destroyed || faction.ArchitectureCount < cfg.MinFactionArchs)
                {
                    PlayerWarningCounters.Remove(faction.ID);
                    continue;
                }

                if (faction.RebellionCooldownMonths > 0)
                {
                    faction.RebellionCooldownMonths--;
                    continue;
                }

                TryProcessFactionRebellion(scenario, faction, cfg);
            }
        }

        private static void TryProcessFactionRebellion(GameScenario scenario, Faction faction, RebellionConfig cfg)
        {
            if (faction.Leader == null || !faction.Leader.Alive) return;
            bool isPlayer = scenario.IsPlayer(faction);

            float sizeFactor = cfg.GetSizeFactor(faction.ArchitectureCount);
            if (sizeFactor <= 0f) return;

            float rankFactor = cfg.GetOfficialRankFactor(faction.guanjue);
            float situationFactor = ComputeSituationFactor(faction);

            var candidates = EvaluateCandidates(scenario, faction, cfg);
            if (candidates.Count == 0)
            {
                if (isPlayer) PlayerWarningCounters.Remove(faction.ID);
                return;
            }

            // 按倾向分排序，从前三名高危人物里加权抽选，保证历史感又不完全死板
            candidates.Sort((a, b) => b.DesireScore.CompareTo(a.DesireScore));
            var topCandidates = candidates.Take(Math.Min(3, candidates.Count)).ToList();

            bool isSurprisePlot = false;
            if (isPlayer)
            {
                // 玩家势力：常规高危人物先触发区域模糊密报缓冲；极高危隐秘里应外合允许低概率跳过密报突发（仍受超长冷却保护）
                if (!PlayerWarningCounters.TryGetValue(faction.ID, out var map))
                {
                    map = new Dictionary<int, int>();
                    PlayerWarningCounters[faction.ID] = map;
                }

                var activeHighRiskIds = new HashSet<int>();
                var readyForRoll = new List<RebellionCandidate>();
                var surpriseCandidates = new List<RebellionCandidate>();
                var emittedFuzzyKeys = new HashSet<string>();
                bool emittedBannerThisMonth = false;

                foreach (var cand in topCandidates)
                {
                    if (cand.DesireScore < cfg.PlayerWarningDesireScore) continue;
                    activeHighRiskIds.Add(cand.Leader.ID);

                    if (!map.TryGetValue(cand.Leader.ID, out int warnedMonths))
                    {
                        if (cfg.SurprisePlotEnabled && cand.IsCovertHighRisk && cand.DesireScore >= cfg.SurprisePlotMinDesireScore)
                        {
                            surpriseCandidates.Add(cand);
                        }
                        map[cand.Leader.ID] = 1;
                        string fuzzyKey = $"{cand.BaseCity?.LocationState?.ID ?? cand.Leader.LocationArchitecture?.LocationState?.ID ?? -1}:{(int)cand.Mode}:{cand.DefectionTarget?.ID ?? -1}";
                        if (!cfg.UseFuzzyRegionalWarning || emittedFuzzyKeys.Add(fuzzyKey))
                        {
                            // 每月同州同类型风声只报 1 条且最多弹窗 1 次，杜绝大事记重复刷屏
                            EmitPlayerRebellionWarning(scenario, faction, cand, cfg, showBanner: !emittedBannerThisMonth);
                            emittedBannerThisMonth = true;
                        }
                    }
                    else
                    {
                        map[cand.Leader.ID] = warnedMonths + 1;
                        if (warnedMonths >= Math.Max(1, cfg.PlayerWarningGraceMonths))
                        {
                            readyForRoll.Add(cand);
                        }
                    }
                }

                // 已经真正化解不再高危的人物自动解除预警
                foreach (int staleId in map.Keys.Where(id => !activeHighRiskIds.Contains(id)).ToList())
                {
                    map.Remove(staleId);
                }

                if (readyForRoll.Count > 0)
                {
                    topCandidates = readyForRoll;
                }
                else if (surpriseCandidates.Count > 0)
                {
                    topCandidates = surpriseCandidates;
                    isSurprisePlot = true;
                }
                else
                {
                    return;
                }
            }

            RebellionCandidate chosen = PickWeightedCandidate(topCandidates);
            float excess = Math.Max(4f, chosen.DesireScore - cfg.MinDesireScore + 8f);
            float monthlyChance = excess * sizeFactor * rankFactor * situationFactor * cfg.BaseMonthlyScale;
            if (isPlayer)
            {
                monthlyChance *= cfg.PlayerProbabilityMultiplier;
                if (isSurprisePlot)
                {
                    monthlyChance *= Math.Clamp(cfg.SurprisePlotChanceMultiplier, 0.1f, 1.0f);
                }
            }
            monthlyChance = Math.Clamp(monthlyChance, 0f, cfg.MaxMonthlyChancePerFaction);

            if (GameObject.Random(10000) >= (int)Math.Round(monthlyChance * 10000f))
            {
                return;
            }

            bool executed = ExecuteCandidate(scenario, faction, chosen, cfg);
            if (executed)
            {
                faction.RebellionCooldownMonths = isPlayer ? cfg.PlayerFactionCooldownMonths : cfg.AIFactionCooldownMonths;
                if (isPlayer && PlayerWarningCounters.TryGetValue(faction.ID, out var map))
                {
                    map.Remove(chosen.Leader.ID);
                }
            }
        }

        private static bool ExecuteCandidate(GameScenario scenario, Faction faction, RebellionCandidate chosen, RebellionConfig cfg)
        {
            if (IsExecutingRebellion) return false;
            IsExecutingRebellion = true;
            try
            {
                switch (chosen.Mode)
                {
                    case RebellionMode.FieldDefection:
                        return ExecuteFieldDefection(scenario, faction, chosen, cfg);
                    case RebellionMode.FieldMutiny:
                        return ExecuteFieldMutiny(scenario, faction, chosen, cfg);
                    case RebellionMode.CityDefection:
                        return ExecuteCityDefection(scenario, faction, chosen, cfg);
                    case RebellionMode.CityUprising:
                        return ExecuteMultiCityUprising(scenario, faction, chosen, cfg);
                    default:
                        return false;
                }
            }
            finally
            {
                IsExecutingRebellion = false;
            }
        }

        private static float ComputeSituationFactor(Faction faction)
        {
            float factor = 1.0f;
            int karma = faction.Leader?.Karma ?? 0;
            bool atWar = faction.HasActiveWarFrontline();

            if (karma < 0)
            {
                factor += 0.25f;
            }
            if (atWar)
            {
                factor += 0.15f;
            }
            else if (karma >= 0)
            {
                // 休养生息且君主声德无亏时，境内大为安稳，不致频繁平叛
                factor *= (karma >= 20 ? 0.50f : 0.70f);
            }
            if (faction.Architectures.Any(a => a != null && a.huangdisuozai) && karma <= 0)
            {
                factor += 0.22f;
            }
            return factor;
        }

        private static RebellionCandidate PickWeightedCandidate(List<RebellionCandidate> list)
        {
            if (list.Count == 1) return list[0];
            float total = 0f;
            foreach (var c in list) total += Math.Max(1f, c.DesireScore);
            float roll = GameObject.Random(10000) / 10000f * total;
            float acc = 0f;
            foreach (var c in list)
            {
                acc += Math.Max(1f, c.DesireScore);
                if (roll <= acc) return c;
            }
            return list[0];
        }

        /// <summary>
        /// 扫描全势力武将（城池驻守与前线带兵主将），计算每人基于真实数据的谋反倾向分与最契合的反叛方式
        /// </summary>
        public static List<RebellionCandidate> EvaluateCandidates(GameScenario scenario, Faction faction, RebellionConfig cfg)
        {
            var result = new List<RebellionCandidate>();
            Person monarch = faction.Leader;
            if (monarch == null) return result;

            var factionPersons = faction.Persons.Where(p => p != null && p.Alive).ToList();
            if (factionPersons.Count < 3) return result;

            bool monarchHoldsEmperor = faction.Architectures.Any(a => a != null && a.huangdisuozai);
            bool hasNonCapitalCity = faction.ArchitectureCount > Math.Max(1, cfg.MinRemainingCitiesForOldFaction);

            // 外部多线敌对/反霸合纵压力：外敌越多，境内异心暗流越易借势抬头
            int hostileNeighborCount = 0;
            foreach (var adj in faction.GetAdjecentFactions())
            {
                if (adj != null && !adj.Destroyed && !adj.IsAlien && !faction.IsFriendly(adj)
                    && scenario.GetDiplomaticRelationTruce(faction.ID, adj.ID) <= 0)
                {
                    hostileNeighborCount++;
                }
            }
            float externalPressureBonus = Math.Min(
                cfg.ExternalCoalitionPressureMax,
                Math.Max(0, hostileNeighborCount - 1) * cfg.ExternalCoalitionPressurePerEnemy);

            foreach (var p in factionPersons)
            {
                if (p == monarch || p.IsCaptive || p.Status != PersonStatus.Normal || p.IsDiplomaticHostage) continue;
                if (p.BelongedFaction != faction) continue;

                bool hatesMonarch = p.Hates(monarch) || monarch.Hates(p);
                // 绝对核心亲属不领头造反（除非深仇大恨）
                if (!hatesMonarch)
                {
                    if (p.Father == monarch || p.Mother == monarch || monarch.Father == p || monarch.Mother == p) continue;
                    if (p.Spouse == monarch || p.Brothers.Contains(monarch) || p.IsVeryCloseTo(monarch)) continue;
                    if (p.HasCloseStrainTo(monarch) && p.Ambition < 4) continue;
                }

                // 判定其当前所握实权形态：前线主将 vs 非都城据守 vs 都城潜伏勾连外城
                Troop leaderTroop = (p.LocationTroop != null && p.LocationTroop.Leader == p && p.LocationTroop.BelongedFaction == faction && !p.LocationTroop.Destroyed)
                    ? p.LocationTroop
                    : null;
                Architecture locArch = (p.LocationArchitecture != null && p.LocationArchitecture.BelongedFaction == faction)
                    ? p.LocationArchitecture
                    : null;

                if (leaderTroop == null && locArch == null) continue;
                if (leaderTroop != null && leaderTroop.Quantity < cfg.MinFieldDefectTroopQty) continue;

                int idealOff = Person.GetIdealOffset(p, monarch);
                bool ambitiousOpportunist = p.Ambition >= 3 && p.PersonalLoyalty <= 1;
                bool staunchDissident = idealOff >= 38 && !p.HasStrainTo(monarch) && !p.IsCloseTo(monarch);

                // 灭国收编/新投效消化期判定（入仕不满 NewRecruitDigestionYears 年且非君主亲信）
                int serviceYears = p.YearJoin > 0 ? Math.Max(0, scenario.Date.Year - p.YearJoin) : 99;
                bool isNewRecruit = p.YearJoin > 0
                    && serviceYears <= cfg.NewRecruitDigestionYears
                    && !p.IsCloseTo(monarch)
                    && !p.HasStrainTo(monarch);
                float digestMult = isNewRecruit
                    ? Math.Clamp((cfg.NewRecruitDigestionYears + 1 - serviceYears) / (float)(cfg.NewRecruitDigestionYears + 1), 0.25f, 1.0f)
                    : 0f;

                // 预先检测临近敌国是否存在亲密旧主/宗亲/挚友（跨国亲近勾连，用于据城献城倒戈）
                Faction cityDefectionTarget = null;
                bool hasDirectBorderBond = false;
                if (cfg.CityDefectionEnabled && locArch != null && locArch != faction.Capital && !locArch.IsMonarchInCity && hasNonCapitalCity)
                {
                    cityDefectionTarget = FindBestCityDefectionNeighbor(scenario, faction, p, locArch, isNewRecruit, hatesMonarch, out hasDirectBorderBond);
                }

                // 计算倾向分
                float score = 0f;
                var reasons = new List<string>();

                if (p.Ambition >= 4) { score += 28f; reasons.Add("野心勃勃"); }
                else if (p.Ambition == 3) { score += 14f; }
                else if (p.Ambition == 2) { score += 4f; }

                if (p.PersonalLoyalty == 0) { score += 26f; reasons.Add("反复无常"); }
                else if (p.PersonalLoyalty == 1) { score += 14f; }
                else if (p.PersonalLoyalty >= 3)
                {
                    score -= 16f;
                    // 汉室忠臣（如王允、皇甫嵩、盖勋）面对相性迥异且挟天子/恶名霸主时，因"讨贼勤王"抵消义理惩罚
                    if (staunchDissident && (monarchHoldsEmperor || monarch.Karma <= 0 || faction.guanjue >= 12))
                    {
                        score += 18f;
                        reasons.Add("志异讨逆");
                    }
                }

                if (p.LeaderPossibility) score += 12f;
                if (p.Reputation >= 8000) score += 14f;
                else if (p.Reputation >= 4000) score += 8f;
                if (p.RebelCount > 0) score += Math.Min(16f, p.RebelCount * 8f);

                if (hatesMonarch)
                {
                    score += 38f;
                    reasons.Add("与主积怨");
                }
                int relToMonarch = p.GetRelation(monarch);
                if (relToMonarch < 0)
                {
                    score += Math.Min(22f, -relToMonarch / 40f);
                }
                if (p.IsCloseTo(monarch))
                {
                    score -= 35f;
                }

                if (idealOff >= 40) { score += 26f; if (!reasons.Contains("志异讨逆")) reasons.Add("道不同谋"); }
                else if (idealOff >= 25) { score += 14f; }
                else if (idealOff >= 15) { score += 6f; }

                // 新降消化期风险 + 同城旧部扎堆加分
                if (isNewRecruit)
                {
                    score += cfg.NewRecruitBaseRiskScore * digestMult;
                    bool onFrontOrField = leaderTroop != null || (locArch != null && (locArch.IsActiveFrontLine || locArch.FrontLine));
                    if (onFrontOrField)
                    {
                        score += cfg.NewRecruitFrontlineBonus * digestMult;
                        reasons.Insert(0, "新降居边");
                    }
                    else if (!reasons.Contains("新降未稳"))
                    {
                        reasons.Add("新降未稳");
                    }
                }

                if (locArch != null)
                {
                    int clusterCnt = 0;
                    foreach (var otherP in locArch.Persons)
                    {
                        if (otherP == null || otherP == p || otherP == monarch || !otherP.Alive || otherP.Status != PersonStatus.Normal) continue;
                        if (otherP.IsVeryCloseTo(monarch) || otherP.HasCloseStrainTo(monarch)) continue;
                        bool bonded = otherP.HasCloseStrainTo(p) || otherP.HasStrainTo(p)
                            || otherP.Spouse == p || otherP.Brothers.Contains(p)
                            || otherP.IsCloseTo(p) || otherP.IsVeryCloseTo(p);
                        bool sameNewWave = isNewRecruit && otherP.YearJoin > 0 && Math.Abs(otherP.YearJoin - p.YearJoin) <= 1
                            && Person.GetIdealOffset(otherP, p) <= 18;
                        if (bonded || sameNewWave)
                        {
                            clusterCnt++;
                        }
                    }
                    if (clusterCnt > 0)
                    {
                        score += Math.Min(18f, clusterCnt * cfg.OldBondClusterBonusPerPerson);
                    }
                }

                // 跨国亲密关系勾连加分（隔壁敌国存在旧主/宗亲/挚友）
                if (cityDefectionTarget != null)
                {
                    score += hasDirectBorderBond ? cfg.CrossBorderBondScore : cfg.CrossBorderBondScore * 0.5f;
                    reasons.Insert(0, hasDirectBorderBond ? "旧谊通邻" : "暗通外敌");
                }

                // 外部反霸多线压迫传导加分
                if (externalPressureBonus > 0f && (isNewRecruit || cityDefectionTarget != null || ambitiousOpportunist || hatesMonarch || staunchDissident))
                {
                    score += externalPressureBonus;
                }

                // 忠诚度折算：对高危异心人物（新降/宿仇/跨国勾连/极高野心），临时赏赐忠诚 TempLoyaltyChange 仅按配置折算，不能靠一键赏赐白嫖洗白
                bool hardToBribe = isNewRecruit || hatesMonarch || ambitiousOpportunist || staunchDissident || hasDirectBorderBond || p.Ambition >= 4;
                int effectiveLoyalty = p.Loyalty;
                if (hardToBribe && p.TempLoyaltyChange > 0)
                {
                    int ignoredBonus = (int)Math.Round(p.TempLoyaltyChange * (1f - Math.Clamp(cfg.TempLoyaltyResistanceForHighRisk, 0f, 1f)));
                    effectiveLoyalty = Math.Max(0, effectiveLoyalty - ignoredBonus);
                }

                if (effectiveLoyalty < 95)
                {
                    score += (95 - effectiveLoyalty) * 1.3f;
                    if (effectiveLoyalty < 82) reasons.Add("离心已显");
                }
                else if (!ambitiousOpportunist && !hatesMonarch && !staunchDissident && !isNewRecruit && !hasDirectBorderBond)
                {
                    // 普通老臣高忠诚极难起异心；新降/宿仇/跨国旧谊/野心枭雄不被虚高忠诚掩盖
                    score -= 18f;
                }

                // 党羽网络实力（同族血缘、义兄弟、配偶、亲密好友）
                int networkCount = CountNetworkSupporters(p, monarch, factionPersons);
                if (networkCount > 0)
                {
                    score += Math.Min(20f, networkCount * 4.5f);
                    if (networkCount >= 2) reasons.Add("党羽众多");
                }

                // 硬门槛 1：是否具备带头自立/起兵的动机资格（低野心降将虽不可称雄自立，但可据边城献城投靠亲友/旧主！）
                bool hasUprisingAmbition = HasUprisingAmbition(p, monarch, faction, monarchHoldsEmperor, idealOff, networkCount);

                // 决定可行模式与实权加分
                RebellionMode mode = RebellionMode.None;
                Architecture baseCity = null;
                Faction defectionTarget = null;

                if (leaderTroop != null)
                {
                    score += 24f;
                    if (leaderTroop.Quantity >= 6000) score += 8f;
                    reasons.Add("领兵在外");

                    Faction enemy = FindBestDefectionEnemy(scenario, faction, p, leaderTroop);
                    Architecture mutinyCity = (hasNonCapitalCity && hasUprisingAmbition)
                        ? FindBestMutinyBaseCity(faction, p, leaderTroop, factionPersons)
                        : null;

                    bool preferMutiny = mutinyCity != null
                        && leaderTroop.Quantity >= cfg.MinFieldMutinyTroopQty
                        && (p.Ambition >= 4 || p.LeaderPossibility || enemy == null);

                    if (preferMutiny)
                    {
                        mode = RebellionMode.FieldMutiny;
                        baseCity = mutinyCity;
                    }
                    else if (enemy != null)
                    {
                        mode = RebellionMode.FieldDefection;
                        defectionTarget = enemy;
                    }
                    else if (mutinyCity != null && leaderTroop.Quantity >= cfg.MinFieldMutinyTroopQty)
                    {
                        mode = RebellionMode.FieldMutiny;
                        baseCity = mutinyCity;
                    }
                }
                else if (locArch != null && hasNonCapitalCity && (hasUprisingAmbition || cityDefectionTarget != null))
                {
                    if (locArch != faction.Capital)
                    {
                        // 硬门槛 2：城内举事/献城必须握有实权或现实举事基础（主官/佐官/无主官空城/主官同伙/城内党羽串联/权臣派系）
                        if (HasCityUprisingPowerBase(p, locArch, monarch, networkCount, out int sameCitySupporters, out bool mayorIsAccomplice))
                        {
                            if (locArch.Mayor == p)
                            {
                                int tier = locArch.OfficeTier;
                                score += tier >= 3 ? 18f : (tier == 2 ? 12f : 6f);
                                reasons.Add(tier >= 3 ? "藩镇权重" : "拥城自重");
                            }
                            else if (locArch.MilitaryDeputy == p || locArch.CivilDeputy == p)
                            {
                                score += 6f;
                            }
                            else if (mayorIsAccomplice || sameCitySupporters >= 2)
                            {
                                score += 4f;
                            }

                            double dist = locArch.AdminDistanceToCapital;
                            if (dist > 20)
                            {
                                score += Math.Min(14f, (float)((dist - 20) * 0.35));
                            }

                            bool preferCityDefection = cfg.CityDefectionEnabled
                                && cityDefectionTarget != null
                                && (hasDirectBorderBond || !hasUprisingAmbition || (p.Ambition <= 3 && !p.LeaderPossibility));

                            if (preferCityDefection)
                            {
                                mode = RebellionMode.CityDefection;
                                baseCity = locArch;
                                defectionTarget = cityDefectionTarget;
                            }
                            else if (hasUprisingAmbition)
                            {
                                mode = RebellionMode.CityUprising;
                                baseCity = locArch;
                            }
                        }
                    }
                    else if (hasUprisingAmbition)
                    {
                        // 身处都城绝不直接吞掉君主都城，但权臣可暗中潜出外城举事
                        if (faction.ArchitectureCount >= 10
                            && (ambitiousOpportunist || hatesMonarch || staunchDissident)
                            && (networkCount >= 1 || p.Ambition >= 4 || p.Reputation >= 8000))
                        {
                            Architecture externalBase = FindExternalPlotCity(faction, p, factionPersons);
                            if (externalBase != null)
                            {
                                score += 6f;
                                mode = RebellionMode.CityUprising;
                                baseCity = externalBase;
                            }
                        }
                    }
                }

                if (mode == RebellionMode.None || score < cfg.MinDesireScore) continue;

                // 是否属于极高危隐秘里应外合（新降据边通邻，或高智权谋家深藏不露）
                bool covertHighRisk = (mode == RebellionMode.CityDefection && (hasDirectBorderBond || isNewRecruit))
                    || (p.Intelligence >= 82 && (ambitiousOpportunist || hatesMonarch || isNewRecruit))
                    || (leaderTroop != null && (hasDirectBorderBond || isNewRecruit));

                string tag = reasons.Count > 0 ? reasons[0] : "暗蓄异志";
                result.Add(new RebellionCandidate
                {
                    Leader = p,
                    DesireScore = score,
                    Mode = mode,
                    BaseCity = baseCity,
                    LeaderTroop = leaderTroop,
                    DefectionTarget = defectionTarget,
                    ReasonTag = tag,
                    IsCovertHighRisk = covertHighRisk
                });
            }

            return result;
        }

        /// <summary>
        /// 硬门槛 1：首谋是否具备领头自立/据城举事的动机资格。
        /// 低野心、非君主潜质且无深仇大恨的普通幕僚（如野心=0 的普通武将）不具备称雄自立的动机。
        /// </summary>
        private static bool HasUprisingAmbition(
            Person p,
            Person monarch,
            Faction faction,
            bool monarchHoldsEmperor,
            int idealOff,
            int networkCount)
        {
            if (p.Ambition >= 3) return true;
            if (p.LeaderPossibility) return true;
            if (p.Hates(monarch) || monarch.Hates(p)) return true;

            bool staunchDissident = idealOff >= 38 && !p.HasStrainTo(monarch) && !p.IsCloseTo(monarch);
            // 汉室忠臣/名士讨贼勤王：高义理 + 高声望 + 志向剧烈冲突，面对挟天子/恶名/高位霸主
            if (p.PersonalLoyalty >= 3
                && staunchDissident
                && p.Reputation >= 5000
                && (monarchHoldsEmperor || monarch.Karma <= 0 || faction.guanjue >= 12))
            {
                return true;
            }

            // 中等野心且毫无义理的枭雄/权谋派，需具备高名声或党羽根基
            if (p.Ambition >= 2 && p.PersonalLoyalty == 0 && (p.Reputation >= 6000 || networkCount >= 2))
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// 硬门槛 2：在非都城据城举事是否具备实权或现实举事基础。
        /// 防止无官无兵无同党的普通武将直接夺走有太守坐镇的城池。
        /// </summary>
        private static bool HasCityUprisingPowerBase(
            Person p,
            Architecture locArch,
            Person monarch,
            int networkCount,
            out int sameCitySupporters,
            out bool mayorIsAccomplice)
        {
            sameCitySupporters = 0;
            mayorIsAccomplice = false;
            if (p == null || locArch == null || monarch == null) return false;
            if (locArch.IsMonarchInCity) return false;

            Person mayor = locArch.Mayor;
            if (mayor != null && mayor != p && IsFollowerCandidateQuick(mayor, p, monarch))
            {
                mayorIsAccomplice = true;
            }

            foreach (var q in locArch.Persons)
            {
                if (q != null && q.Alive && q.Status == PersonStatus.Normal && IsFollowerCandidateQuick(q, p, monarch))
                {
                    sameCitySupporters++;
                }
            }

            // 1. 本人即本城主官（太守/县令/州牧/都督）
            if (mayor == p) return true;
            // 2. 本人为本城文佐或武佐
            if (locArch.MilitaryDeputy == p || locArch.CivilDeputy == p) return true;
            // 3. 城中无主官坐镇（且非君主亲驻），有野心/威望/党羽者可乘虚窃据
            if (mayor == null && (p.Ambition >= 3 || p.LeaderPossibility || p.Reputation >= 4000 || networkCount >= 1))
            {
                return true;
            }
            // 4. 本城主官为其亲信/宗族/仇主同伙，内外呼应
            if (mayorIsAccomplice) return true;
            // 5. 城内已串联至少 2 名亲信党羽，具备政变实力
            if (sameCitySupporters >= 2) return true;
            // 6. 极高野心/名望权臣挟势力内派系党羽举事
            if (networkCount >= 2 && (p.Ambition >= 4 || p.LeaderPossibility || p.Reputation >= 8000))
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// 供传统 GameScenario.NewFaction 路径复用的势力内城池举事硬门槛校验。
        /// </summary>
        internal static bool CanInitiateCityUprising(Person p, Architecture locArch, Faction faction)
        {
            if (p == null || locArch == null || faction == null || faction.Leader == null) return false;
            Person monarch = faction.Leader;
            if (p == monarch || locArch == faction.Capital || locArch.BelongedFaction != faction) return false;
            if (locArch.IsMonarchInCity) return false;

            var factionPersons = faction.Persons.Where(x => x != null && x.Alive).ToList();
            int networkCount = CountNetworkSupporters(p, monarch, factionPersons);
            int idealOff = Person.GetIdealOffset(p, monarch);
            bool monarchHoldsEmperor = faction.Architectures.Any(a => a != null && a.huangdisuozai);

            if (!HasUprisingAmbition(p, monarch, faction, monarchHoldsEmperor, idealOff, networkCount))
            {
                return false;
            }

            return HasCityUprisingPowerBase(p, locArch, monarch, networkCount, out _, out _);
        }

        private static int CountNetworkSupporters(Person ringleader, Person monarch, List<Person> factionPersons)
        {
            int count = 0;
            foreach (var q in factionPersons)
            {
                if (q == ringleader || q == monarch || q.IsCaptive || q.Status == PersonStatus.Princess) continue;
                if (q.IsVeryCloseTo(monarch) || q.HasCloseStrainTo(monarch)) continue;

                if (q.HasCloseStrainTo(ringleader) || q.HasStrainTo(ringleader)
                    || q.Spouse == ringleader || q.Brothers.Contains(ringleader)
                    || q.IsVeryCloseTo(ringleader) || q.IsCloseTo(ringleader)
                    || q.GetRelation(ringleader) >= Session.Parameters.CloseThreshold)
                {
                    count++;
                }
            }
            return count;
        }

        private static Faction FindBestDefectionEnemy(GameScenario scenario, Faction oldFaction, Person leader, Troop troop)
        {
            var candidates = new List<Faction>();
            void Consider(Faction f)
            {
                if (f == null || f == oldFaction || f.Destroyed || f.IsAlien || f.Capital == null) return;
                if (oldFaction.IsFriendly(f)) return;
                if (f.Leader != null && (leader.Hates(f.Leader) || f.Leader.Hates(leader))) return;
                if (!candidates.Contains(f)) candidates.Add(f);
            }

            Consider(troop.TargetArchitecture?.BelongedFaction);
            Consider(troop.TargetTroop?.BelongedFaction);
            Consider(troop.BelongedLegion?.WillArchitecture?.BelongedFaction);

            // 也检查部队附近 12 格内的敌方城池或敌方部队
            foreach (var t in scenario.Troops.Values)
            {
                if (t == null || t.Destroyed || t.BelongedFaction == null || t.BelongedFaction == oldFaction) continue;
                if (scenario.GetDistance(troop.Position, t.Position) <= 12)
                {
                    Consider(t.BelongedFaction);
                }
            }
            foreach (var a in scenario.Architectures.Values)
            {
                if (a == null || a.BelongedFaction == null || a.BelongedFaction == oldFaction) continue;
                if (scenario.GetDistance(troop.Position, a.Position) <= 14)
                {
                    Consider(a.BelongedFaction);
                }
            }

            if (candidates.Count == 0) return null;

            Faction best = null;
            int bestScore = int.MinValue;
            foreach (var f in candidates)
            {
                int sc = 0;
                if (f.Leader != null)
                {
                    int off = Person.GetIdealOffset(leader, f.Leader);
                    sc += Math.Max(-30, 45 - off);
                    if (leader.IsCloseTo(f.Leader)) sc += 50;
                    if (leader.HasStrainTo(f.Leader)) sc += 60;
                }
                if (f.Persons.Any(ep => ep != null && (leader.IsCloseTo(ep) || leader.HasCloseStrainTo(ep))))
                {
                    sc += 40;
                }
                if (troop.TargetArchitecture?.BelongedFaction == f || troop.TargetTroop?.BelongedFaction == f)
                {
                    sc += 25;
                }
                if (sc > bestScore)
                {
                    bestScore = sc;
                    best = f;
                }
            }
            return bestScore >= 10 ? best : null;
        }

        /// <summary>
        /// 为驻守非都城城池的候选人物寻找最适合“献城倒戈”的临近非友好势力（优先旧主/宗亲/配偶/义兄弟/挚友所在邻国）
        /// </summary>
        private static Faction FindBestCityDefectionNeighbor(
            GameScenario scenario,
            Faction oldFaction,
            Person officer,
            Architecture city,
            bool isNewRecruit,
            bool hatesMonarch,
            out bool hasDirectBond)
        {
            hasDirectBond = false;
            if (scenario == null || oldFaction == null || officer == null || city == null) return null;

            var neighbors = new HashSet<Faction>();
            foreach (var node in city.AIAllLinkNodes.Values)
            {
                if (node.Level > 1) break;
                var nf = node.A?.BelongedFaction;
                if (nf == null || nf == oldFaction || nf.Destroyed || nf.IsAlien || nf.Capital == null) continue;
                if (oldFaction.IsFriendly(nf)) continue;
                if (nf.Leader != null && (officer.Hates(nf.Leader) || nf.Leader.Hates(officer))) continue;
                neighbors.Add(nf);
            }
            if (neighbors.Count == 0) return null;

            Faction best = null;
            int bestScore = int.MinValue;
            bool bestHasBond = false;

            foreach (var nf in neighbors)
            {
                int bondScore = 0;
                if (nf.Leader != null)
                {
                    if (officer.Spouse == nf.Leader || officer.Brothers.Contains(nf.Leader) || officer.HasCloseStrainTo(nf.Leader))
                    {
                        bondScore += 80;
                    }
                    else if (officer.IsVeryCloseTo(nf.Leader))
                    {
                        bondScore += 65;
                    }
                    else if (officer.HasStrainTo(nf.Leader))
                    {
                        bondScore += 55;
                    }
                    else if (officer.IsCloseTo(nf.Leader) || officer.GetRelation(nf.Leader) >= Session.Parameters.CloseThreshold)
                    {
                        bondScore += 45;
                    }
                }

                int memberBond = 0;
                foreach (var ep in nf.Persons)
                {
                    if (ep == null || !ep.Alive || ep == nf.Leader) continue;
                    if (officer.Spouse == ep || officer.Brothers.Contains(ep) || officer.HasCloseStrainTo(ep))
                    {
                        memberBond = Math.Max(memberBond, 55);
                    }
                    else if (officer.IsVeryCloseTo(ep))
                    {
                        memberBond = Math.Max(memberBond, 42);
                    }
                    else if (officer.IsCloseTo(ep) || officer.HasStrainTo(ep))
                    {
                        memberBond = Math.Max(memberBond, 32);
                    }
                }
                bondScore += memberBond;

                int idealOff = nf.Leader != null ? Person.GetIdealOffset(officer, nf.Leader) : 30;
                bool directBond = bondScore >= 32;
                bool opportunisticMatch = (isNewRecruit || hatesMonarch || officer.PersonalLoyalty <= 1)
                    && idealOff <= 18
                    && nf.Power >= oldFaction.Power * 0.25;

                if (!directBond && !opportunisticMatch) continue;

                int totalScore = bondScore + Math.Max(-20, 35 - idealOff)
                    + (nf == oldFaction.MainEnemyFaction ? 15 : 0);
                if (totalScore > bestScore)
                {
                    bestScore = totalScore;
                    best = nf;
                    bestHasBond = directBond;
                }
            }

            hasDirectBond = bestHasBond;
            return best;
        }

        /// <summary>
        /// 检查城池内是否已有足够己方亲信压阵（君主亲驻，或至少 2 名亲近君主/高义理忠臣且战力压制首谋及其同城党羽）。
        /// 玩家若先派亲信接防压阵再调离/免职，则 0 概率触发逼反。
        /// </summary>
        private static bool HasLoyalistOversight(Architecture city, Person suspect, Person monarch)
        {
            if (city == null || monarch == null) return true;
            if (city.IsMonarchInCity) return true;

            int loyalistCount = 0;
            long loyalistPower = 0;
            long suspectPower = Math.Max(10000, suspect?.FightingForce ?? 10000);

            foreach (var q in city.Persons)
            {
                if (q == null || !q.Alive || q == suspect || q == monarch || q.NvGuan || q.IsCaptive || q.Status != PersonStatus.Normal) continue;
                if (IsFollowerCandidateQuick(q, suspect, monarch))
                {
                    suspectPower += Math.Max(5000, q.FightingForce);
                    continue;
                }
                bool reliableLoyalist = q.IsVeryCloseTo(monarch) || q.IsCloseTo(monarch)
                    || q.HasCloseStrainTo(monarch) || q.HasStrainTo(monarch)
                    || (q.PersonalLoyalty >= 3 && q.Loyalty >= 92 && !q.Hates(monarch));
                if (reliableLoyalist)
                {
                    loyalistCount++;
                    loyalistPower += Math.Max(8000, q.FightingForce);
                }
            }

            return loyalistCount >= 2 && loyalistPower >= suspectPower;
        }

        /// <summary>
        /// 粗暴削藩逼反（狗急跳墙）检定：当玩家在未派亲信压阵的情况下强行免去高危实权武将的主官或调离其城池时，
        /// 若该人物确属高危首谋，有可控概率当场被迫提前发难（据城起兵或献城倒戈），并同样进入全势力超长冷却期。
        /// 返回 true 表示已当场激变，调用方应中止原本的免职/调动流程。
        /// </summary>
        public static bool TryTriggerAbruptRemovalMutiny(GameScenario scenario, Person officer, Architecture city)
        {
            if (scenario == null || officer == null || city == null) return false;
            if (IsExecutingRebellion || scenario.Threading || !Session.GlobalVariables.WujiangYoukenengDuli) return false;

            var cfg = FactionScaleHelper.Rebellion;
            if (!cfg.Enabled || !cfg.ForcedMutinyOnAbruptRemoval) return false;

            Faction faction = officer.BelongedFaction;
            if (faction == null || faction.Destroyed || !scenario.IsPlayer(faction)) return false;
            if (officer == faction.Leader || city == faction.Capital || city.BelongedFaction != faction) return false;
            if (faction.ArchitectureCount < cfg.MinFactionArchs || faction.RebellionCooldownMonths > 0) return false;
            if (HasLoyalistOversight(city, officer, faction.Leader)) return false;

            var candidates = EvaluateCandidates(scenario, faction, cfg);
            RebellionCandidate matched = default;
            bool found = false;
            foreach (var c in candidates)
            {
                if (c.Leader == officer && c.BaseCity == city
                    && (c.Mode == RebellionMode.CityUprising || c.Mode == RebellionMode.CityDefection)
                    && c.DesireScore >= cfg.PlayerWarningDesireScore)
                {
                    matched = c;
                    found = true;
                    break;
                }
            }
            if (!found) return false;

            // 仅当人物在本城确有实权（主官/佐官/已成党羽）时才可能仓促起事
            bool holdsLocalPower = city.Mayor == officer
                || city.MilitaryDeputy == officer
                || city.CivilDeputy == officer
                || matched.DesireScore >= cfg.PlayerWarningDesireScore + 14f;
            if (!holdsLocalPower) return false;

            int mutinyChance = cfg.AbruptRemovalMutinyBaseChance
                + (int)Math.Round(Math.Max(0f, matched.DesireScore - cfg.PlayerWarningDesireScore) * 0.6f);
            mutinyChance = Math.Clamp(mutinyChance, Math.Max(5, cfg.AbruptRemovalMutinyBaseChance), Math.Clamp(cfg.AbruptRemovalMutinyMaxChance, 15, 85));

            if (!GameObject.GetChance(mutinyChance))
            {
                return false;
            }

            var provoked = new RebellionCandidate
            {
                Leader = matched.Leader,
                DesireScore = matched.DesireScore,
                Mode = matched.Mode,
                BaseCity = matched.BaseCity,
                LeaderTroop = matched.LeaderTroop,
                DefectionTarget = matched.DefectionTarget,
                ReasonTag = "削权激变",
                IsCovertHighRisk = matched.IsCovertHighRisk
            };

            bool executed = ExecuteCandidate(scenario, faction, provoked, cfg);
            if (executed)
            {
                faction.RebellionCooldownMonths = cfg.PlayerFactionCooldownMonths;
                if (PlayerWarningCounters.TryGetValue(faction.ID, out var map))
                {
                    map.Remove(officer.ID);
                }
            }
            return executed;
        }

        private static Architecture FindBestMutinyBaseCity(Faction faction, Person leader, Troop troop, List<Person> factionPersons)
        {
            if (troop.StartingArchitecture != null
                && troop.StartingArchitecture.BelongedFaction == faction
                && troop.StartingArchitecture != faction.Capital)
            {
                return troop.StartingArchitecture;
            }

            Architecture best = null;
            double bestScore = double.MinValue;
            var scenario = Session.Current.Scenario;
            foreach (var a in faction.Architectures)
            {
                if (a == null || a == faction.Capital || a.Abandoned) continue;
                double dist = scenario.GetDistance(troop.Position, a.Position);
                if (dist > 45) continue;

                double sc = 60.0 - dist * 1.2;
                if (a.Mayor != null && IsFollowerCandidateQuick(a.Mayor, leader, faction.Leader)) sc += 35.0;
                if (!a.IsActiveFrontLine) sc += 10.0;
                if (sc > bestScore)
                {
                    bestScore = sc;
                    best = a;
                }
            }
            return best;
        }

        private static Architecture FindExternalPlotCity(Faction faction, Person leader, List<Person> factionPersons)
        {
            Architecture best = null;
            double bestScore = double.MinValue;
            foreach (var a in faction.Architectures)
            {
                if (a == null || a == faction.Capital || a.Abandoned) continue;
                double sc = 0;
                int kinInCity = 0;
                foreach (var q in a.Persons)
                {
                    if (q != null && IsFollowerCandidateQuick(q, leader, faction.Leader))
                    {
                        kinInCity++;
                        sc += (a.Mayor == q) ? 45 : 18;
                    }
                }
                // 外城既有主官坐镇又无任何内应党羽时，身处都城者无法凭空窃据该城
                if (kinInCity == 0 && a.Mayor != null) continue;
                // 倾向后方或高规模但远离都城的重镇（如董卓阵营里的长安/弘农/潼关）
                sc += Math.Min(25, a.AdminDistanceToCapital * 0.6);
                if (a.JianzhuGuimo >= 5) sc += 12;
                if (a.LocationState?.StateAdmin == a) sc += 15;
                if (a.Persons.Count <= 2) sc += 10; // 守备空虚易乘虚据城
                if (kinInCity == 0 && a.Persons.Count > 5) sc -= 20;

                if (sc > bestScore)
                {
                    bestScore = sc;
                    best = a;
                }
            }
            return bestScore >= 15 ? best : null;
        }

        private static bool IsFollowerCandidateQuick(Person q, Person leader, Person monarch)
        {
            if (q == null || q == leader || q == monarch || q.IsCaptive || q.Status == PersonStatus.Princess) return false;
            if (q.IsVeryCloseTo(monarch) || q.HasCloseStrainTo(monarch)) return false;
            return q.HasCloseStrainTo(leader) || q.HasStrainTo(leader)
                || q.Spouse == leader || q.Brothers.Contains(leader)
                || q.IsVeryCloseTo(leader) || q.IsCloseTo(leader)
                || q.Hates(monarch);
        }

        /// <summary>
        /// 按家族血缘、义兄弟、配偶、亲密好友、同城/同军团不满派系搜集愿意跟随起事的党羽
        /// </summary>
        private static HashSet<Person> CollectFollowers(
            Person leader,
            Faction oldFaction,
            Architecture baseCity,
            Legion leaderLegion,
            RebellionConfig cfg,
            out List<string> highlightBonds)
        {
            var followers = new HashSet<Person>();
            highlightBonds = new List<string>();
            Person monarch = oldFaction.Leader;

            foreach (var q in oldFaction.Persons.ToList())
            {
                if (q == null || !q.Alive || q == leader || q == monarch) continue;
                if (q.IsCaptive || q.Status == PersonStatus.Princess || q.IsDiplomaticHostage) continue;

                bool hatesMonarch = q.Hates(monarch);
                if (!hatesMonarch)
                {
                    if (q.Father == monarch || q.Mother == monarch || monarch.Father == q || monarch.Mother == q) continue;
                    if (q.Spouse == monarch || q.Brothers.Contains(monarch) || q.IsVeryCloseTo(monarch)) continue;
                }

                int chance = 0;
                string bondLabel = null;

                if (q.Spouse == leader || q.Brothers.Contains(leader) || q.HasCloseStrainTo(leader))
                {
                    chance = cfg.CloseStrainJoinChance;
                    bondLabel = "宗亲至亲";
                }
                else if (q.HasStrainTo(leader))
                {
                    chance = cfg.SameStrainJoinChance;
                    bondLabel = "同族";
                }
                else if (q.IsVeryCloseTo(leader))
                {
                    chance = cfg.VeryCloseJoinChance;
                    bondLabel = "挚友";
                }
                else if (q.IsCloseTo(leader) || q.GetRelation(leader) >= Session.Parameters.CloseThreshold)
                {
                    chance = cfg.CloseFriendJoinChance;
                    bondLabel = "亲信";
                }
                else
                {
                    bool samePlace = (baseCity != null && q.LocationArchitecture == baseCity)
                        || (leaderLegion != null && q.LocationTroop?.BelongedLegion == leaderLegion)
                        || (leader.LocationArchitecture != null && q.LocationArchitecture == leader.LocationArchitecture);
                    bool sameStateOrNear = baseCity != null && q.LocationArchitecture != null
                        && ((baseCity.LocationState != null && q.LocationArchitecture.LocationState == baseCity.LocationState)
                            || (baseCity.AIAllLinkNodes.TryGetValue(q.LocationArchitecture.ID, out var qNode) && qNode.Level <= 2));
                    int offLeader = Person.GetIdealOffset(leader, q);
                    int offMonarch = Person.GetIdealOffset(monarch, q);
                    if (samePlace && (hatesMonarch || (offLeader <= 16 && (q.Loyalty < 92 || offMonarch >= 28))))
                    {
                        chance = cfg.SameCityDissidentJoinChance;
                    }
                    else if (sameStateOrNear && offLeader <= 15 && (hatesMonarch || offMonarch >= 35 || (q.Ambition >= 3 && q.PersonalLoyalty <= 1)))
                    {
                        // 跨城同派系联动（例如汉室忠臣派串联、西凉军阀旧部响应）
                        chance = Math.Max(35, cfg.SameCityDissidentJoinChance - 4);
                        bondLabel = offMonarch >= 35 ? "同道" : "旧部";
                    }
                    else if (hatesMonarch && offLeader <= 22)
                    {
                        chance = 55;
                        bondLabel = "同仇";
                    }
                }

                if (chance <= 0) continue;

                if (hatesMonarch) chance += 25;
                if (q.Loyalty < 85) chance += (85 - q.Loyalty);
                if (q.PersonalLoyalty >= 3 && bondLabel == null) chance -= 15;
                if (q.IsCloseTo(monarch) && !hatesMonarch) chance -= 40;

                if (chance > 0 && GameObject.GetChance(Math.Clamp(chance, 5, 98)))
                {
                    followers.Add(q);
                    if (bondLabel != null && highlightBonds.Count < 3)
                    {
                        highlightBonds.Add(q.Name);
                    }
                }
            }

            return followers;
        }

        /// <summary>
        /// 形态二：前方领兵阵前倒戈（主将与同军团/附近亲信部队一起临阵转投敌方）
        /// </summary>
        private static bool ExecuteFieldDefection(GameScenario scenario, Faction oldFaction, RebellionCandidate cand, RebellionConfig cfg)
        {
            Troop mainTroop = cand.LeaderTroop;
            Faction enemy = cand.DefectionTarget;
            if (mainTroop == null || mainTroop.Destroyed || mainTroop.BelongedFaction != oldFaction) return false;
            if (enemy == null || enemy.Destroyed || enemy.Capital == null) return false;
            if (mainTroop.Persons.Contains(oldFaction.Leader)) return false;

            Architecture nearestEnemyArch = enemy.Architectures
                .Where(a => a != null && a.BelongedFaction == enemy)
                .OrderBy(a => scenario.GetDistance(mainTroop.Position, a.Position))
                .FirstOrDefault() ?? enemy.Capital;

            Legion oldLegion = mainTroop.BelongedLegion;
            var followers = CollectFollowers(cand.Leader, oldFaction, null, oldLegion, cfg, out var bondNames);

            var defectingTroops = new List<Troop> { mainTroop };
            foreach (var t in oldFaction.Troops.ToList())
            {
                if (defectingTroops.Count >= Math.Max(1, cfg.MaxJoinedFieldTroops)) break;
                if (t == null || t == mainTroop || t.Destroyed || t.Leader == null) continue;
                if (t.Persons.Contains(oldFaction.Leader)) continue;
                bool nearOrSameLegion = (oldLegion != null && t.BelongedLegion == oldLegion)
                    || scenario.GetDistance(mainTroop.Position, t.Position) <= 10;
                if (nearOrSameLegion && followers.Contains(t.Leader))
                {
                    defectingTroops.Add(t);
                }
            }

            int totalSoldiers = 0;
            var defectOfficerNames = new List<string>();
            foreach (var t in defectingTroops)
            {
                EvacuateLoyalistsFromTroop(t, oldFaction, cand.Leader, followers);
                totalSoldiers += t.Quantity;
                if (t.Leader != null) defectOfficerNames.Add(t.Leader.Name);

                t.DefectTo(enemy, nearestEnemyArch, null);
                foreach (var p in t.Persons)
                {
                    if (p == null) continue;
                    p.RebelCount++;
                    p.YearJoin = scenario.Date.Year;
                    p.TempLoyaltyChange = 0;
                    oldFaction.Leader?.AdjustRelation(p, -45f, -8);
                    p.AdjustRelation(oldFaction.Leader, -15f, -3);
                    enemy.Leader?.AdjustRelation(p, 15f, 3);
                }
            }

            var extraOfficers = defectOfficerNames.Skip(1).Take(2).ToList();
            string extra = defectingTroops.Count > 1
                ? (extraOfficers.Count > 0
                    ? $"，连同{string.Join("、", extraOfficers)}等{defectingTroops.Count}部（{totalSoldiers:N0}兵）"
                    : $"，率{defectingTroops.Count}部（{totalSoldiers:N0}兵）")
                : $"，率{totalSoldiers:N0}兵马";
            string msg = $"【阵前倒戈】{oldFaction.Name}前线统帅[{cand.Leader.Name}]{cand.ReasonTag}{extra}，临阵倒戈归附[{enemy.Name}]！";

            RecordAndAnnounceRebellion(scenario, cand.Leader, oldFaction, enemy, mainTroop.Position, msg, important: true);
            return true;
        }

        /// <summary>
        /// 形态三：前方领兵反戈夺城自立
        /// </summary>
        private static bool ExecuteFieldMutiny(GameScenario scenario, Faction oldFaction, RebellionCandidate cand, RebellionConfig cfg)
        {
            Troop mainTroop = cand.LeaderTroop;
            Architecture baseCity = cand.BaseCity;
            if (mainTroop == null || mainTroop.Destroyed || mainTroop.BelongedFaction != oldFaction) return false;
            if (baseCity == null || baseCity.BelongedFaction != oldFaction || baseCity == oldFaction.Capital) return false;
            if (mainTroop.Persons.Contains(oldFaction.Leader)) return false;

            return ExecuteUprisingCore(scenario, oldFaction, cand, baseCity, mainTroop, cfg);
        }

        /// <summary>
        /// 形态一：后方/边镇单城或多城联动反叛自立
        /// </summary>
        private static bool ExecuteMultiCityUprising(GameScenario scenario, Faction oldFaction, RebellionCandidate cand, RebellionConfig cfg)
        {
            Architecture baseCity = cand.BaseCity;
            if (baseCity == null || baseCity.BelongedFaction != oldFaction || baseCity == oldFaction.Capital) return false;
            return ExecuteUprisingCore(scenario, oldFaction, cand, baseCity, null, cfg);
        }

        /// <summary>
        /// 形态四：前线/边镇单城或多城直接献城倒戈给临近势力（结合旧主/亲近人物/反霸邻国）
        /// </summary>
        private static bool ExecuteCityDefection(GameScenario scenario, Faction oldFaction, RebellionCandidate cand, RebellionConfig cfg)
        {
            Architecture baseCity = cand.BaseCity;
            Faction targetFaction = cand.DefectionTarget;
            Person leader = cand.Leader;
            if (baseCity == null || baseCity.BelongedFaction != oldFaction || baseCity == oldFaction.Capital || baseCity.IsMonarchInCity) return false;
            if (targetFaction == null || targetFaction.Destroyed || targetFaction == oldFaction || targetFaction.Capital == null) return false;
            if (oldFaction.ArchitectureCount - 1 < cfg.MinRemainingCitiesForOldFaction) return false;

            var followers = CollectFollowers(leader, oldFaction, baseCity, null, cfg, out var bondNames);

            // 同城或邻城中与目标邻国存在直接血缘/亲密关系的武将也可一并响应献城
            foreach (var q in oldFaction.Persons.ToList())
            {
                if (q == null || !q.Alive || q == leader || q == oldFaction.Leader || followers.Contains(q)) continue;
                if (q.IsCaptive || q.Status == PersonStatus.Princess || q.IsDiplomaticHostage) continue;
                if (q.IsVeryCloseTo(oldFaction.Leader) || q.HasCloseStrainTo(oldFaction.Leader)) continue;
                bool sameOrAdjacentCity = q.LocationArchitecture == baseCity
                    || (q.LocationArchitecture != null && baseCity.AIAllLinkNodes.TryGetValue(q.LocationArchitecture.ID, out var ln) && ln.Level == 1);
                if (!sameOrAdjacentCity) continue;

                bool closeToTarget = (targetFaction.Leader != null
                        && (q.Spouse == targetFaction.Leader || q.Brothers.Contains(targetFaction.Leader) || q.HasCloseStrainTo(targetFaction.Leader) || q.IsVeryCloseTo(targetFaction.Leader)))
                    || targetFaction.Persons.Any(ep => ep != null && ep.Alive && (q.Spouse == ep || q.Brothers.Contains(ep) || q.HasCloseStrainTo(ep)));
                if (closeToTarget && GameObject.GetChance(75))
                {
                    followers.Add(q);
                    if (bondNames.Count < 3) bondNames.Add(q.Name);
                }
            }

            int maxCities = Math.Min(
                Math.Max(1, cfg.MaxCityDefectionCities),
                oldFaction.ArchitectureCount - cfg.MinRemainingCitiesForOldFaction);
            var seizedCities = new List<Architecture> { baseCity };

            if (maxCities > 1)
            {
                var adjCands = new List<(Architecture arch, int sc)>();
                foreach (var a in oldFaction.Architectures)
                {
                    if (a == null || a == oldFaction.Capital || a == baseCity || a.Abandoned || a.IsMonarchInCity) continue;
                    bool adjBase = baseCity.AIAllLinkNodes.TryGetValue(a.ID, out var ln) && ln.Level == 1;
                    bool adjTarget = targetFaction.BordersFaction(a, targetFaction)
                        || a.AIAllLinkNodes.Values.Any(x => x.Level <= 2 && x.A?.BelongedFaction == targetFaction);
                    if (!adjBase || !adjTarget) continue;

                    int followerCnt = 0;
                    int loyalCnt = 0;
                    bool mayorJoined = false;
                    foreach (var q in a.Persons)
                    {
                        if (q == null || !q.Alive || q.IsCaptive || q.Status == PersonStatus.Princess) continue;
                        if (followers.Contains(q))
                        {
                            followerCnt++;
                            if (a.Mayor == q) mayorJoined = true;
                        }
                        else
                        {
                            loyalCnt++;
                        }
                    }
                    if (!mayorJoined && !(followerCnt >= 1 && followerCnt >= loyalCnt)) continue;
                    adjCands.Add((a, (mayorJoined ? 60 : 0) + followerCnt * 18 - loyalCnt * 10));
                }
                adjCands.Sort((x, y) => y.sc.CompareTo(x.sc));
                foreach (var item in adjCands)
                {
                    if (seizedCities.Count >= maxCities) break;
                    seizedCities.Add(item.arch);
                }
            }

            var cityOriginalFollowers = new Dictionary<Architecture, List<Person>>();
            var cityOriginalMayor = new Dictionary<Architecture, Person>();
            foreach (var arch in seizedCities)
            {
                var flist = new List<Person>();
                foreach (var q in arch.Persons)
                {
                    if (q != null && followers.Contains(q)) flist.Add(q);
                }
                cityOriginalFollowers[arch] = flist;
                if (arch.Mayor != null && followers.Contains(arch.Mayor))
                {
                    cityOriginalMayor[arch] = arch.Mayor;
                }
            }

            // 1. 逐城易帜转交临近目标势力（忠臣由 ResetFaction/撤离安全返回原势力都城）
            var targetSection = targetFaction.GetSectionForReceivedArchitecture();
            foreach (var arch in seizedCities)
            {
                arch.ResetFaction(targetFaction);
                targetFaction.AddArchitectureKnownData(arch);
                targetSection?.AddArchitecture(arch);

                foreach (Point pt in arch.ArchitectureArea.Area)
                {
                    Troop onTile = scenario.GetTroopByPositionNoCheck(pt);
                    if (onTile != null && onTile.BelongedFaction == oldFaction)
                    {
                        onTile.Morale = -100;
                        Troop.CheckTroopRout(onTile);
                    }
                }
            }
            targetSection?.RefreshSectionName();

            // 2. 转移首谋与响应党羽至目标势力，驻守其献出之城
            leader.RebelCount++;
            leader.ChangeFaction(targetFaction);
            leader.YearJoin = scenario.Date.Year;
            leader.TempLoyaltyChange = 0;
            leader.MoveToArchitecture(baseCity, null, true, false, oldFaction);
            leader.StripIneligibleOfficesForFaction(targetFaction);
            oldFaction.Leader?.AddHated(leader, -2000);
            oldFaction.Leader?.AdjustRelation(leader, -55f, -10);
            leader.AdjustRelation(oldFaction.Leader, -35f, -8);
            targetFaction.Leader?.AdjustRelation(leader, 25f, 5);
            leader.AdjustRelation(targetFaction.Leader, 15f, 3);
            if (baseCity.BelongedFaction == targetFaction && leader.LocationArchitecture == baseCity)
            {
                baseCity.AppointMayor(leader, notify: false);
            }

            var assigned = new HashSet<Person>();
            foreach (var kv in cityOriginalFollowers)
            {
                Architecture dest = kv.Key;
                foreach (var q in kv.Value)
                {
                    if (q.LocationTroop != null) continue;
                    ApplyFollowerJoin(q, leader, oldFaction, targetFaction, dest);
                    q.YearJoin = scenario.Date.Year;
                    q.TempLoyaltyChange = 0;
                    targetFaction.Leader?.AdjustRelation(q, 15f, 3);
                    assigned.Add(q);
                }
                if (dest != baseCity && cityOriginalMayor.TryGetValue(dest, out var prevM)
                    && prevM.BelongedFaction == targetFaction && prevM.LocationArchitecture == dest)
                {
                    dest.AppointMayor(prevM, notify: false);
                }
            }
            foreach (var q in followers)
            {
                if (assigned.Contains(q) || q.LocationTroop != null) continue;
                ApplyFollowerJoin(q, leader, oldFaction, targetFaction, baseCity);
                q.YearJoin = scenario.Date.Year;
                q.TempLoyaltyChange = 0;
                targetFaction.Leader?.AdjustRelation(q, 15f, 3);
            }

            // 3. 恶化原势力与受降势力的外交关系，并刷新边界/视野/主敌
            scenario.ChangeDiplomaticRelation(oldFaction.ID, targetFaction.ID, -250);
            foreach (var a in oldFaction.Architectures) { a.CheckIsFrontLine(); a.CheckIsPotentialFrontLine(); }
            foreach (var a in targetFaction.Architectures) { a.CheckIsFrontLine(); a.CheckIsPotentialFrontLine(); }
            foreach (var a in scenario.Architectures.Values) { a.RefreshViewArea(); }
            oldFaction.RefreshMainEnemyFaction();
            targetFaction.RefreshMainEnemyFaction();

            string cityPart = seizedCities.Count <= 3
                ? string.Join("、", seizedCities.Select(a => a.Name))
                : $"{string.Join("、", seizedCities.Take(3).Select(a => a.Name))}等{seizedCities.Count}城";
            var shownBonds = bondNames.Take(2).ToList();
            string bondNote = shownBonds.Count > 0
                ? (followers.Count > shownBonds.Count
                    ? $"，裹挟{string.Join("、", shownBonds)}等旧部"
                    : $"，裹挟{string.Join("、", shownBonds)}")
                : "";
            string msg = $"【献城倒戈】{oldFaction.Name}边将[{leader.Name}]{cand.ReasonTag}{bondNote}，举[{cityPart}]开城归附[{targetFaction.Name}]！";
            RecordAndAnnounceRebellion(scenario, leader, oldFaction, targetFaction, baseCity.Position, msg, important: true);
            return true;
        }

        /// <summary>
        /// 创建新反叛势力，按血缘/亲密党羽关系联动夺取 1~N 座非都城城池，并同步切换响应的前线部队
        /// </summary>
        private static bool ExecuteUprisingCore(
            GameScenario scenario,
            Faction oldFaction,
            RebellionCandidate cand,
            Architecture baseCity,
            Troop leaderFieldTroop,
            RebellionConfig cfg)
        {
            Person leader = cand.Leader;
            if (oldFaction.ArchitectureCount - 1 < cfg.MinRemainingCitiesForOldFaction) return false;

            Legion leaderLegion = leaderFieldTroop?.BelongedLegion;
            var followers = CollectFollowers(leader, oldFaction, baseCity, leaderLegion, cfg, out var bondNames);

            // 1. 决定多城联动名单（仅限非都城，按亲信/家族主官或城内党羽占优联动）
            int maxCities = Math.Min(
                cfg.MaxRebelCitiesAbsolute,
                Math.Max(1, (int)Math.Floor(oldFaction.ArchitectureCount * cfg.MaxRebelCityShare)));
            maxCities = Math.Min(maxCities, oldFaction.ArchitectureCount - cfg.MinRemainingCitiesForOldFaction);
            if (maxCities < 1) return false;

            var seizedCities = new List<Architecture> { baseCity };
            if (maxCities > 1)
            {
                var secondaryCandidates = new List<(Architecture arch, int score)>();
                foreach (var a in oldFaction.Architectures)
                {
                    if (a == null || a == oldFaction.Capital || a == baseCity || a.Abandoned) continue;
                    bool sameState = baseCity.LocationState != null && a.LocationState == baseCity.LocationState;
                    bool nearBase = baseCity.AIAllLinkNodes.TryGetValue(a.ID, out var ln) && ln.Level <= 2;
                    int followerCnt = 0;
                    int loyalCnt = 0;
                    bool mayorJoined = false;
                    bool deputyJoined = false;

                    foreach (var q in a.Persons)
                    {
                        if (q == null || !q.Alive || q.IsCaptive || q.Status == PersonStatus.Princess) continue;
                        if (followers.Contains(q))
                        {
                            followerCnt++;
                            if (a.Mayor == q) mayorJoined = true;
                            if (a.MilitaryDeputy == q || a.CivilDeputy == q) deputyJoined = true;
                        }
                        else
                        {
                            loyalCnt++;
                        }
                    }

                    // 联动条件：
                    // 1) 城池主官/佐官已响应；
                    // 2) 同州或邻近(<=2跳)城池内响应党羽人数 >= 忠臣人数且至少 1 人；
                    // 3) 紧邻起事城(1跳)或同州且无忠臣驻守的空虚边城/关隘（望风归附，仅当首谋声望够高或起事派系已有党羽响应时触发）
                    bool directAdjacent = baseCity.AIAllLinkNodes.TryGetValue(a.ID, out var adjNode) && adjNode.Level == 1;
                    bool undefendedDefection = (directAdjacent || (sameState && nearBase))
                        && loyalCnt == 0
                        && a.ArmyScale <= 6
                        && (followers.Count >= 2 || leader.Reputation >= 4000 || leader.Ambition >= 3);
                    bool qualifies = mayorJoined
                        || (deputyJoined && (sameState || nearBase))
                        || (followerCnt >= 1 && followerCnt >= loyalCnt && (sameState || nearBase))
                        || undefendedDefection;
                    if (!qualifies) continue;

                    int sc = (mayorJoined ? 70 : 0) + (deputyJoined ? 30 : 0) + followerCnt * 18 - loyalCnt * 10
                        + (sameState ? 25 : 0) + (directAdjacent ? 28 : (nearBase ? 15 : 0))
                        + (undefendedDefection ? 12 : 0);
                    secondaryCandidates.Add((a, sc));
                }

                secondaryCandidates.Sort((x, y) => y.score.CompareTo(x.score));
                foreach (var item in secondaryCandidates)
                {
                    if (seizedCities.Count >= maxCities) break;
                    seizedCities.Add(item.arch);
                }
            }

            // 2. 在 ResetFaction 迁走守将前，记录各响应城池内的党羽与原主官（稍后原地保留，不全部挤到一座城里）
            var cityOriginalFollowers = new Dictionary<Architecture, List<Person>>();
            var cityOriginalRebelMayor = new Dictionary<Architecture, Person>();
            foreach (var arch in seizedCities)
            {
                var list = new List<Person>();
                foreach (var q in arch.Persons)
                {
                    if (q != null && followers.Contains(q))
                    {
                        list.Add(q);
                    }
                }
                cityOriginalFollowers[arch] = list;
                if (arch.Mayor != null && followers.Contains(arch.Mayor))
                {
                    cityOriginalRebelMayor[arch] = arch.Mayor;
                }
            }

            // 3. 组建新势力（沿用 CreateNewFaction 同等结构，完整初始化外交/科技/颜色/军区）
            int newFactionId = scenario.Factions.Count == 0 ? 1 : scenario.Factions.Keys.Max() + 1;
            Faction newFaction = new Faction();
            newFaction.Init();
            newFaction.ID = newFactionId;
            newFaction.Leader = leader;
            scenario.Factions.Add(newFactionId, newFaction);

            foreach (var faction2 in scenario.Factions.Values)
            {
                if (faction2 != newFaction)
                {
                    long key = scenario.GetDiplomaticRelationKey(newFactionId, faction2.ID);
                    scenario.DiplomaticRelations.TryAdd(key, new DiplomaticRelation(newFactionId, faction2.ID, 0));
                }
            }

            newFaction.Reputation = Math.Max(5000, leader.Reputation);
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

            var unusedColors = new List<int>();
            for (int i = 0; i < scenario.GameCommonData.AllColors.Count; i++) unusedColors.Add(i);
            foreach (var f in scenario.Factions.Values) unusedColors.Remove(f.ColorIndex);
            if (unusedColors.Count == 0)
            {
                newFaction.ColorIndex = GameObject.Random(scenario.GameCommonData.AllColors.Count);
            }
            else if (!unusedColors.Contains(newFaction.ColorIndex))
            {
                newFaction.ColorIndex = unusedColors[GameObject.Random(unusedColors.Count)];
            }
            newFaction.FactionColor = scenario.GameCommonData.AllColors[newFaction.ColorIndex];

            foreach (var tech in oldFaction.AvailableTechniques.Values)
            {
                newFaction.AddTechnique(tech);
            }
            newFaction.Capital = baseCity;
            scenario.ChangeDiplomaticRelation(newFaction.ID, oldFaction.ID, -500);

            // 敌人的敌人天然有合作倾向：与正敌视原霸主的势力自动拉近关系，形成合纵机会
            foreach (var other in scenario.Factions.Values)
            {
                if (other == null || other == newFaction || other == oldFaction || other.Destroyed || other.IsAlien) continue;
                int relOld = scenario.GetDiplomaticRelation(other.ID, oldFaction.ID);
                if (relOld < -20 || other.IsAttackedBy(oldFaction) || oldFaction.IsAttackedBy(other))
                {
                    int boost = relOld < -100 ? 65 : 40;
                    scenario.ChangeDiplomaticRelation(newFaction.ID, other.ID, boost);
                }
            }

            newFaction.PrepareData();

            // 4. 先收集要随反叛同步切阵营的野战部队（防止在 ResetFaction/循环中被误驱散）
            var rebelTroops = new List<Troop>();
            if (leaderFieldTroop != null && !leaderFieldTroop.Destroyed && !leaderFieldTroop.Persons.Contains(oldFaction.Leader))
            {
                rebelTroops.Add(leaderFieldTroop);
            }
            foreach (var t in oldFaction.Troops.ToList())
            {
                if (rebelTroops.Count >= Math.Max(1, cfg.MaxJoinedFieldTroops)) break;
                if (t == null || t.Destroyed || t.Leader == null || rebelTroops.Contains(t)) continue;
                if (t.Persons.Contains(oldFaction.Leader)) continue;
                if (followers.Contains(t.Leader))
                {
                    rebelTroops.Add(t);
                }
            }
            var rebelTroopSet = new HashSet<Troop>(rebelTroops);

            // 5. 逐城易帜归入新势力
            foreach (var arch in seizedCities)
            {
                arch.ResetFaction(newFaction);
                newFaction.AddArchitectureKnownData(arch);
                newFaction.FirstSection.AddArchitecture(arch);

                foreach (Point pt in arch.ArchitectureArea.Area)
                {
                    Troop onTile = scenario.GetTroopByPositionNoCheck(pt);
                    if (onTile != null && onTile.BelongedFaction == oldFaction && !rebelTroopSet.Contains(onTile))
                    {
                        onTile.Morale = -100;
                        Troop.CheckTroopRout(onTile);
                    }
                }
            }

            // 6. 转移首谋本人（野战反戈保留其部队，城内起事则驻入新都城）
            leader.RebelCount++;
            leader.ChangeFaction(newFaction);
            if (leaderFieldTroop == null)
            {
                leader.MoveToArchitecture(baseCity, null, true, false, oldFaction);
                leader.StripIneligibleOfficesForFaction(newFaction);
            }
            oldFaction.Leader?.AddHated(leader, -2000);
            oldFaction.Leader?.AdjustRelation(leader, -60f, -10);
            leader.AdjustRelation(oldFaction.Leader, -40f, -8);

            // 7. 切换响应野战部队（先脱离旧军团再切换，绝不连带忠臣部队）
            foreach (var t in rebelTroops)
            {
                EvacuateLoyalistsFromTroop(t, oldFaction, leader, followers);
                t.BelongedLegion?.RemoveTroop(t);
                t.ChangeFaction(newFaction);
                t.StartingArchitecture = baseCity;
                t.WillArchitecture = null;
                t.TargetArchitecture = null;
                t.TargetTroop = null;
                t.RealDestination = t.Position;
                t.ManualControl = false;

                foreach (var p in t.Persons)
                {
                    if (p == null || p == leader) continue;
                    p.RebelCount++;
                    p.YearJoin = scenario.Date.Year;
                    p.TempLoyaltyChange = 0;
                    oldFaction.Leader?.AdjustRelation(p, -40f, -6);
                    leader.AdjustRelation(p, 15f, 3);
                    p.AdjustRelation(leader, 8f, 2);
                }
            }

            // 8. 转移其余陆地/城内响应党羽（各自尽量留守其起事城池，避免次城空壳）
            var assignedToCity = new HashSet<Person>();
            foreach (var kv in cityOriginalFollowers)
            {
                Architecture targetCity = kv.Key;
                foreach (var q in kv.Value)
                {
                    if (q.LocationTroop != null) continue; // 已在野战部队里处理
                    ApplyFollowerJoin(q, leader, oldFaction, newFaction, targetCity);
                    assignedToCity.Add(q);
                }
                if (cityOriginalRebelMayor.TryGetValue(targetCity, out var prevMayor)
                    && prevMayor.BelongedFaction == newFaction && prevMayor.LocationArchitecture == targetCity)
                {
                    targetCity.AppointMayor(prevMayor);
                }
            }
            foreach (var q in followers)
            {
                if (assignedToCity.Contains(q) || q.LocationTroop != null) continue;
                ApplyFollowerJoin(q, leader, oldFaction, newFaction, baseCity);
            }

            // 9. 刷新双方边界、前线判定与视野
            foreach (var a in oldFaction.Architectures)
            {
                a.CheckIsFrontLine();
                a.CheckIsPotentialFrontLine();
            }
            foreach (var a in newFaction.Architectures)
            {
                a.CheckIsFrontLine();
                a.CheckIsPotentialFrontLine();
            }
            foreach (var a in scenario.Architectures.Values)
            {
                a.RefreshViewArea();
            }
            oldFaction.RefreshMainEnemyFaction();
            newFaction.RefreshMainEnemyFaction();

            // 10. 史册记录与精炼战报播报
            string cityPart = seizedCities.Count <= 3
                ? string.Join("、", seizedCities.Select(a => a.Name))
                : $"{string.Join("、", seizedCities.Take(3).Select(a => a.Name))}等{seizedCities.Count}城";
            var shownBonds = bondNames.Take(2).ToList();
            string bondNote = shownBonds.Count > 0
                ? (followers.Count > shownBonds.Count
                    ? $"，联合{string.Join("、", shownBonds)}等旧部"
                    : $"，联合{string.Join("、", shownBonds)}")
                : "";
            string troopNote = rebelTroops.Count > 0 ? $"并挟{rebelTroops.Count}支外线大军" : "";
            string prefix = cand.Mode == RebellionMode.FieldMutiny
                ? "【领兵反戈】"
                : (seizedCities.Count >= 2 ? "【多城叛乱】" : "【后方反叛】");
            string msg = $"{prefix}{oldFaction.Name}部将[{leader.Name}]{cand.ReasonTag}{bondNote}{troopNote}，据[{cityPart}]反叛自立！";

            ExtensionInterface.call("CreateNewFaction", new object[] { scenario, oldFaction, newFaction, baseCity });
            scenario.YearTable.addNewFactionEntry(scenario.Date, oldFaction, newFaction, baseCity);
            RecordAndAnnounceRebellion(scenario, leader, oldFaction, newFaction, baseCity.Position, msg, important: true);
            return true;
        }

        private static void ApplyFollowerJoin(Person q, Person leader, Faction oldFaction, Faction newFaction, Architecture destCity)
        {
            oldFaction.Leader?.AdjustRelation(q, -45f - q.PersonalLoyalty * 4f, -8);
            q.AdjustRelation(oldFaction.Leader, -10f, -2);
            q.RebelCount++;
            q.ChangeFaction(newFaction);
            leader.AdjustRelation(q, 15f, 3);
            q.AdjustRelation(leader, 8f, 2);
            q.MoveToArchitecture(destCity, null, true, false, oldFaction);
        }

        private static void EvacuateLoyalistsFromTroop(Troop troop, Faction oldFaction, Person ringleader, HashSet<Person> followers)
        {
            if (troop == null || oldFaction?.Capital == null) return;
            Person monarch = oldFaction.Leader;
            var toEvacuate = new List<Person>();
            foreach (var m in troop.Persons)
            {
                if (m == null || m == troop.Leader || m == ringleader) continue;
                bool loyalToOld = m == monarch
                    || m.HasCloseStrainTo(monarch)
                    || m.IsVeryCloseTo(monarch)
                    || (!followers.Contains(m) && m.PersonalLoyalty >= 3 && !m.Hates(monarch));
                if (loyalToOld)
                {
                    toEvacuate.Add(m);
                }
            }
            foreach (var m in toEvacuate)
            {
                if (troop.Persons.Count <= 1) break;
                m.MoveToArchitecture(oldFaction.Capital, troop.Position, true, false, oldFaction);
            }
        }

        private static void EmitPlayerRebellionWarning(GameScenario scenario, Faction playerFaction, RebellionCandidate cand, RebellionConfig cfg, bool showBanner)
        {
            string cityName = cand.BaseCity?.Name ?? cand.Leader.BelongedArchitecture?.Name ?? "境内部署";
            string stateName = cand.BaseCity?.LocationState?.Name
                ?? cand.Leader.BelongedArchitecture?.LocationState?.Name
                ?? "边镇";

            // 启用区域模糊密报：只报州域/方向与异常风声，不再精准点名“谁要造反+请点赏赐”，
            // 逼出玩家真正的用人排查、派亲信压阵与拆散旧部策略，彻底杜绝一键白嫖化解。
            if (cfg.UseFuzzyRegionalWarning)
            {
                string alert;
                string advice;
                if (cand.LeaderTroop != null)
                {
                    alert = cand.Mode == RebellionMode.FieldDefection
                        ? $"【暗流密报】外线军中传出流言，疑有将领暗通敌营、心怀异志！"
                        : $"【暗流密报】前线出征诸部军心浮动，疑有拥兵将领暗蓄异心！";
                    advice = "请核查前线统帅忠诚、新降出身与旧部关联，切勿令异心之将独掌重兵。";
                }
                else if (cand.Mode == RebellionMode.CityDefection && cand.DefectionTarget != null)
                {
                    alert = $"【暗流密报】{stateName}接壤{cand.DefectionTarget.Name}一带边镇频传密信往来，疑有旧部降将暗谋献城！";
                    advice = $"请自查{stateName}前线主官、新降将领与敌国亲友往来；调离前宜先派己方亲信进城压阵，免致激变。";
                }
                else
                {
                    alert = $"【暗流密报】{stateName}境内近日暗流涌动，似有实权将吏串联旧部、图谋不轨！";
                    advice = $"请排查{stateName}各城主官与同党聚居情况；小恩赏赐难解深嫌，削权调离前宜先派亲信接防稳控。";
                }

                string yearTableMsg = $"{alert} {advice}";
                string bannerMsg = $"{alert}\n{advice}";
                scenario.YearTable.addTableEntry(scenario.Date, new List<Faction> { playerFaction }, yearTableMsg, global: false);
                var screen = Session.MainGame?.mainGameScreen;
                if (showBanner && screen != null)
                {
                    screen.xianshishijiantupian(playerFaction.Leader, "", bannerMsg, "", "", true);
                }
                return;
            }

            string alertExact;
            string adviceExact;
            string reason = cand.ReasonTag ?? "";
            if (cand.LeaderTroop != null)
            {
                if (cand.Mode == RebellionMode.FieldDefection && cand.DefectionTarget != null)
                {
                    alertExact = $"【军情密报】前线主将[{cand.Leader.Name}]{reason}，恐阵前倒戈投向[{cand.DefectionTarget.Name}]！";
                    adviceExact = "速予安抚、撤换主将或召回部队。";
                }
                else
                {
                    string tail = reason == "领兵在外" ? "恐反戈生变" : "，拥兵在外恐反戈生变";
                    alertExact = $"【军情密报】前线主将[{cand.Leader.Name}]{reason}{tail}！";
                    adviceExact = "速予安抚、撤换主将或召回部队。";
                }
            }
            else if (cand.Mode == RebellionMode.CityDefection && cand.DefectionTarget != null)
            {
                alertExact = $"【军情密报】[{cityName}]武将[{cand.Leader.Name}]{reason}，恐举城投靠[{cand.DefectionTarget.Name}]！";
                adviceExact = "先派亲信入城压阵，再拆散党羽或调离。";
            }
            else if (cand.BaseCity != null
                && cand.Leader.LocationArchitecture == playerFaction.Capital
                && cand.BaseCity != playerFaction.Capital)
            {
                alertExact = $"【军情密报】都城武将[{cand.Leader.Name}]{reason}，暗中勾连[{cand.BaseCity.Name}]恐潜出举事！";
                adviceExact = $"派亲信镇守{cand.BaseCity.Name}并拆散其党羽。";
            }
            else if (cand.BaseCity != null && cand.BaseCity.Mayor == cand.Leader)
            {
                string tail = reason == "拥城自重" ? "恐据城生变" : "，拥城自重恐据城生变";
                alertExact = $"【军情密报】[{cityName}]主官[{cand.Leader.Name}]{reason}{tail}！";
                adviceExact = "先派亲信进城压阵再撤换主官，以防逼反。";
            }
            else
            {
                alertExact = $"【军情密报】[{cityName}]武将[{cand.Leader.Name}]{reason}，恐串联生变！";
                adviceExact = "先派亲信压阵并拆散同党。";
            }

            string exactYearMsg = $"{alertExact} 应对：{adviceExact}";
            string exactBannerMsg = $"{alertExact}\n应对：{adviceExact}";

            scenario.YearTable.addTableEntry(scenario.Date, new List<Faction> { playerFaction }, exactYearMsg, global: false);
            var exactScreen = Session.MainGame?.mainGameScreen;
            if (showBanner && exactScreen != null)
            {
                exactScreen.xianshishijiantupian(cand.Leader, "", exactBannerMsg, "", "", true);
            }
        }

        private static void RecordAndAnnounceRebellion(
            GameScenario scenario,
            Person leader,
            Faction oldFaction,
            Faction otherFaction,
            Point position,
            string message,
            bool important,
            string bannerMessage = null)
        {
            var involved = new List<Faction> { oldFaction };
            if (otherFaction != null && otherFaction != oldFaction) involved.Add(otherFaction);

            scenario.YearTable.addTableEntry(scenario.Date, involved, message, global: true);
            if (otherFaction != null && otherFaction != oldFaction)
            {
                scenario.AddDiplomacyRecord(otherFaction, oldFaction, "Rebellion", message);
            }

            var screen = Session.MainGame?.mainGameScreen;
            if (screen == null) return;

            bool showBanner = important
                || scenario.IsPlayer(oldFaction)
                || scenario.IsPlayer(otherFaction)
                || scenario.PlayerFactions.Any(pf => pf.adjacentTo(oldFaction) || (otherFaction != null && pf.adjacentTo(otherFaction)));
            if (showBanner && leader != null)
            {
                screen.xianshishijiantupian(leader, "", bannerMessage ?? message, "", "", true);
            }
        }
    }
}
