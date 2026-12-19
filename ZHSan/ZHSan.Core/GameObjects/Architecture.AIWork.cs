using GameEnums;
using GameGlobal;
using GameManager;
using GameObjects.ArchitectureDetail;
using GameObjects.Conditions;
using GameObjects.PersonDetail;
using System;
using System.Collections.Generic;
using System.Linq;

namespace GameObjects
{
    public partial class Architecture
    {
        private enum AIWorkStage
        {
            /// <summary>临战守城：视野内有敌军或刚受攻击</summary>
            SiegeDefense,
            /// <summary>财政/粮草救急：新占城或钱粮吃紧，先恢复造血能力</summary>
            EconomicRecovery,
            /// <summary>战后稳固与备战：钱粮已稳，稳步补城防、统治/民心与卡设施的技术，并有序开征兵</summary>
            Consolidation,
            /// <summary>扩城冲刺：满足二级城池候选条件，均衡补齐低于 80% 的短板项</summary>
            Lv2Expansion,
            /// <summary>成熟分工：基础稳固，按前线/募兵枢纽/经济腹地/特产/军区方针差异化发展</summary>
            MatureGrowth
        }

        private const int WorkSlotAgriculture = 0;
        private const int WorkSlotCommerce = 1;
        private const int WorkSlotTechnology = 2;
        private const int WorkSlotDomination = 3;
        private const int WorkSlotMorale = 4;
        private const int WorkSlotEndurance = 5;
        private const int WorkSlotTraining = 6;
        private const int WorkSlotRecruitment = 7;
        private const int WorkSlotCount = 8;

        private static ArchitectureWorkKind SlotToWorkKind(int slot)
        {
            return slot switch
            {
                WorkSlotAgriculture => ArchitectureWorkKind.农业,
                WorkSlotCommerce => ArchitectureWorkKind.商业,
                WorkSlotTechnology => ArchitectureWorkKind.技术,
                WorkSlotDomination => ArchitectureWorkKind.统治,
                WorkSlotMorale => ArchitectureWorkKind.民心,
                WorkSlotEndurance => ArchitectureWorkKind.耐久,
                WorkSlotTraining => ArchitectureWorkKind.训练,
                WorkSlotRecruitment => ArchitectureWorkKind.补充,
                _ => ArchitectureWorkKind.无,
            };
        }

        private static double ComputeDeficit(int current, int target)
        {
            if (target <= 0 || current >= target) return 0.0;
            return Math.Clamp((double)(target - current) / target, 0.0, 1.0);
        }

        /// <summary>
        /// 计算本城当前距离最近的“可建/可升级但被技术门槛卡住”的设施所需技术值（无则返回 0）。
        /// 仅做轻量标量筛选，在进入 Condition 判定前先按 TechnologyNeeded 剪枝，保证每回合开销极低。
        /// </summary>
        private int GetNextFacilityTechnologyTarget()
        {
            if (!_architectureKind.HasTechnology || this.Technology >= this.TechnologyCeiling || this.FacilityPositionCount <= 0)
            {
                return 0;
            }

            if (this.PlanFacilityKind != null
                && this.PlanFacilityKind.TechnologyNeeded > this.Technology
                && this.PlanFacilityKind.TechnologyNeeded <= this.TechnologyCeiling)
            {
                return this.PlanFacilityKind.TechnologyNeeded;
            }

            var commonData = Session.Current?.Scenario?.GameCommonData;
            if (commonData == null) return 0;

            var allFacilityKinds = commonData.AllFacilityKinds;
            int currentTech = this.Technology;
            int techCeiling = this.TechnologyCeiling;
            int posLeft = this.FacilityPositionLeft;
            int bestTarget = int.MaxValue;

            // 1. 优先扫描已有设施的下一级升级门槛
            for (int i = 0; i < this.Facilities.Count; i++)
            {
                var facility = this.Facilities[i];
                var nextLevel = facility?.NextLevel;
                if (nextLevel == null || nextLevel.IsExtension || nextLevel.ConcubineCapacity > 0) continue;

                int techNeed = nextLevel.TechnologyNeeded;
                if (techNeed <= currentTech || techNeed > techCeiling || techNeed >= bestTarget) continue;
                if (GetUpgradeExtraSpace(facility, nextLevel) > posLeft) continue;

                if (allFacilityKinds.TryGetValue(nextLevel.KindId, out var kind)
                    && kind.PopulationRelated && !_architectureKind.HasPopulation)
                {
                    continue;
                }

                if (Condition.CheckConditionList(nextLevel.Conditions, this))
                {
                    bestTarget = techNeed;
                }
            }

            // 2. 若仍有剩余设施槽位，扫描可新建但被技术卡住的基础设施最低门槛
            if (posLeft > 0)
            {
                const int noLimit = 9999;
                foreach (var item in commonData.GroupedFacilityKindLevels)
                {
                    var level = item.Value.FirstOrDefault();
                    if (level == null || level.IsExtension || level.ConcubineCapacity > 0) continue;

                    int techNeed = level.TechnologyNeeded;
                    if (techNeed <= currentTech || techNeed > techCeiling || techNeed >= bestTarget) continue;
                    if (level.PositionOccupied > posLeft) continue;

                    if (allFacilityKinds.TryGetValue(level.KindId, out var kind))
                    {
                        if (kind.PopulationRelated && !_architectureKind.HasPopulation) continue;
                        if (kind.ArchitectureLimit < noLimit && kind.ArchitectureLimit <= GetFacilityKindCount(level.KindId)) continue;
                        if (BelongedFaction != null && kind.FactionLimit < noLimit && kind.FactionLimit <= BelongedFaction.GetFacilityKindCount(level.KindId)) continue;
                    }

                    if (Condition.CheckConditionList(level.Conditions, this))
                    {
                        bestTarget = techNeed;
                    }
                }
            }

            return bestTarget == int.MaxValue ? 0 : bestTarget;
        }

        private bool IsBlockedByPlanExpandOrderGuard(bool forPlayer)
        {
            if (forPlayer || HasHostileTroopsInView() || RecentlyAttacked > 0) return false;
            if (BelongedFaction == null || BelongedFaction.PlanExpandArchitecture != this) return false;
            if (Fund + FundInPack < ExpandFund() * 0.6) return false;

            return (_architectureKind.HasDomination && Domination <= DominationCeiling * 0.84)
                || (_architectureKind.HasMorale && Morale <= MoraleCeiling * 0.84);
        }

        private bool CanAIRecruitInCurrentState(bool recentlyAttacked, bool isActiveRecruitmentHub, out List<Military> recruitableMilitaries)
        {
            recruitableMilitaries = null;
            if (BelongedFaction == null || !_architectureKind.HasPopulation) return false;
            if (!RecruitmentAvail() || Fund <= 500 || (!IsFundEnough && !HasHostileTroopsInView())) return false;
            if (!recentlyAttacked && IsBlockedByPlanTechnique(2000, true)) return false;
            if (IsBlockedByPlanExpandOrderGuard(forPlayer: false)) return false;

            bool allowLowPopFrontlineRecruit = (this.IsActiveFrontLine || this.HasHostileTroopsInView())
                && this.MilitaryPopulation >= 1000
                && this.Population >= 5000;
            if (!allowLowPopFrontlineRecruit && this.Population <= this.PopulationCeiling / 5)
            {
                return false;
            }

            var candidates = GetRecruitmentMilitaryList()
                .Where(CanActuallyRecruitMilitaryNow)
                .ToList();
            if (candidates.Count == 0)
            {
                return false;
            }

            bool needRecruit = false;
            bool hasUnfullSquadToTopUp = candidates.Any(m => m.Kind != null && m.Quantity < m.Kind.MaxScale);
            bool lotsOfPopulation = GameObject.GetChance((int)((((float)this.Population / Math.Max(1f, (float)this.PopulationCeiling)) * 100f - 50f) * 2.5));
            bool leaderReady = recentlyAttacked
                || isActiveRecruitmentHub
                || hasUnfullSquadToTopUp
                || this.ArmyScale < this.FewArmyScale
                || BelongedFaction.Leader == null
                || GameObject.Random((int)BelongedFaction.Leader.StrategyTendency + 1) == 0;

            if (leaderReady)
            {
                if (this.ArmyScale < this.FewArmyScale || lotsOfPopulation || recentlyAttacked || HasHostileTroopsInView())
                {
                    needRecruit = true;
                }
                else if (hasUnfullSquadToTopUp && this.IsFoodEnough && this.IsFundEnough && this.Domination >= 70 && this.Morale >= 150)
                {
                    // 城内已有未满编的现役编队时，只要粮钱与秩序达标就持续补到满编，避免在后方半编停滞
                    needRecruit = true;
                }
                else if (isActiveRecruitmentHub && this.IsFoodEnough && this.IsFundEnough && this.Domination >= 70 && this.Morale >= 180)
                {
                    needRecruit = true;
                }
                else if (!this.IsFoodEnough)
                {
                    needRecruit = false;
                }
                else if (this.Domination < 70 || this.Morale < 150)
                {
                    needRecruit = false;
                }
                else
                {
                    bool nearFrontline = this.FrontLine || this.HostileLine || this.noFactionFrontline || this.PotentialFrontLine;
                    double tendencyDiv = (BelongedFaction.Leader != null ? (int)BelongedFaction.Leader.StrategyTendency : 0)
                        * Session.Parameters.AIRecruitPopulationCapStrategyTendencyMulitply
                        + Session.Parameters.AIRecruitPopulationCapStrategyTendencyAdd;
                    double cap = this.PopulationDevelopingRate * this.PopulationCeiling * Session.Parameters.AIRecruitPopulationCapMultiply
                        * (nearFrontline ? 1.0 : Session.Parameters.AIRecruitPopulationCapBackendMultiply)
                        / (this.BelongedSection?.AIDetail?.ValueRecruitment == true ? 2.0 : 1.0)
                        / Math.Max(0.1, tendencyDiv)
                        / (this.HostileLine ? Session.Parameters.AIRecruitPopulationCapHostilelineMultiply : 1.0);

                    needRecruit = this.MilitaryPopulation > cap || this.MilitaryPopulation >= 8000;
                }
            }

            if (!needRecruit)
            {
                return false;
            }

            candidates.Sort((a, b) => b.Merit.CompareTo(a.Merit));
            recruitableMilitaries = candidates;
            return true;
        }

        private AIWorkStage DetermineAIWorkStage(
            bool forPlayer,
            bool underSiege,
            bool isFrontline,
            bool canDevelopEndurance,
            int enduranceTarget,
            int dominationTarget,
            int moraleTarget,
            bool techBlockingFacility,
            int nextFacilityTech,
            out bool fundDeficit,
            out bool foodDeficit)
        {
            fundDeficit = _architectureKind.HasCommerce
                && ((!this.IsFundIncomeEnough && !this.IsFundAbundant)
                    || (!this.IsFundEnough && this.ExpectedNetFund < 0));
            foodDeficit = _architectureKind.HasAgriculture
                && ((!this.IsFoodIncomeEnough && !this.IsFoodAbundant)
                    || (!this.IsFoodEnough && this.ExpectedNetFood < 0));

            if (underSiege)
            {
                return AIWorkStage.SiegeDefense;
            }

            // 财政或粮草赤字，或手头资金不足以支撑常规运转：先进入造血救急期
            bool economyTight = fundDeficit || foodDeficit || (_architectureKind.HasCommerce && !this.IsFundEnough);
            if (economyTight)
            {
                return AIWorkStage.EconomicRecovery;
            }

            bool needEnduranceConsolidation = canDevelopEndurance && this.Endurance < enduranceTarget;
            bool needOrderConsolidation = (_architectureKind.HasDomination && this.Domination < dominationTarget)
                || (_architectureKind.HasMorale && this.Morale < moraleTarget)
                || this.PopulationDevelopingRate <= 0;
            bool needCoreTechConsolidation = techBlockingFacility
                && nextFacilityTech <= Math.Min(this.TechnologyCeiling, 450);

            if (needEnduranceConsolidation || needOrderConsolidation || needCoreTechConsolidation)
            {
                return AIWorkStage.Consolidation;
            }

            if (!forPlayer && this.IsCandidateForLv2Development() && !this.IsVeryGood())
            {
                return AIWorkStage.Lv2Expansion;
            }

            return AIWorkStage.MatureGrowth;
        }

        /// <summary>
        /// 智能城池内政与征兵统一调度器：
        /// 1. 五阶段状态机（临战守城 / 钱粮救急 / 战后稳固与设施技术同步 / 扩城冲刺 / 成熟分工）；
        /// 2. 连续紧迫度评分 + 多人边际递减，避免全员扎堆或冷门项长期荒废；
        /// 3. 相对专长 + 绝对能力人岗匹配，消除耐久公式先天劣势；
        /// 4. 资金紧张时按承受预算派出少量高能造血武将，打破穷城全员闲置死锁。
        /// </summary>
        private void AIWork(bool forPlayer)
        {
            StopAllWork();
            var allPersons = this.Persons;
            if (allPersons.Count == 0) return;

            // 1. 赈灾优先：发生灾害且钱粮足以负担时，优先安排高赈灾能力武将赈灾
            var availablePersons = new List<Person>(allPersons.Count);
            bool doDisasterRelief = this.kezhenzai() && this.IsFundEnough && this.IsFoodEnough;
            for (int i = 0; i < allPersons.Count; i++)
            {
                var p = allPersons[i];
                if (doDisasterRelief && p.zhenzaiAbility > 200)
                {
                    p.WorkKind = ArchitectureWorkKind.赈灾;
                }
                else
                {
                    availablePersons.Add(p);
                }
            }

            int personCount = availablePersons.Count;
            if (personCount == 0)
            {
                if (!forPlayer && (this.IsFundEnough || this.RecentlyAttacked > 0) && this.Fund >= this.InternalFundCost)
                {
                    this.AIRecruitMilitary();
                }
                return;
            }

            // 2. 现金预算控制：正常资金不限人数；资金吃紧但高于最低维护底线时，允许派出 1~3 名收费武将做经济/城防自救
            int internalCost = Math.Max(1, this.InternalFundCost);
            bool hasNormalFund = this.IsFundEnough || this.RecentlyAttacked > 0;
            int minSurvivalFund = Math.Max(internalCost * 2, this.FacilityMaintenanceCost * 5);
            int maxPaidInternalWorkers;
            if (this.Fund < internalCost)
            {
                maxPaidInternalWorkers = 0;
            }
            else if (hasNormalFund)
            {
                maxPaidInternalWorkers = personCount;
            }
            else if (this.Fund >= minSurvivalFund + internalCost)
            {
                int spendable = this.Fund - minSurvivalFund;
                maxPaidInternalWorkers = Math.Clamp(spendable / (internalCost * 10), 1, Math.Min(personCount, 3));
            }
            else
            {
                maxPaidInternalWorkers = 0;
            }

            // 3. 收集本城战场/训练/设施技术/招募状态
            var trainingMilitaryList = GetTrainingMilitaryList();
            bool needTrain = trainingMilitaryList.Count > 0;
            bool needOnlyOneTrain = false;
            if (trainingMilitaryList.Count == 1)
            {
                Military m = trainingMilitaryList[0];
                needOnlyOneTrain = (m.Morale >= m.MoraleCeiling - 3) && (m.Combativity >= m.CombativityCeiling - 3);
            }

            bool recentlyAttacked = this.RecentlyAttacked > 0;
            bool underThreat = this.HasHostileTroopsInView();
            bool underSiege = recentlyAttacked || underThreat;
            bool isFrontline = this.IsActiveFrontLine || this.FrontLine || this.HostileLine || underSiege;
            bool isSafeRear = !isFrontline && !this.PotentialFrontLine;

            bool canDevelopEndurance = _architectureKind.HasEndurance
                && this.Endurance < this.EnduranceCeiling
                && (this.Endurance > 0 || !this.HasContactHostileTroop(this.BelongedFaction));

            int enduranceTarget = _architectureKind.HasEndurance
                ? Math.Min(this.EnduranceCeiling, isFrontline
                    ? Math.Max(350 * this.AreaCount, (int)(this.EnduranceCeiling * 0.55))
                    : Math.Max(200 * this.AreaCount, (int)(this.EnduranceCeiling * 0.35)))
                : 0;
            int criticalEnduranceFloor = _architectureKind.HasEndurance
                ? Math.Min(this.EnduranceCeiling, Math.Max(120 * this.AreaCount, (int)(this.EnduranceCeiling * 0.18)))
                : 0;

            var econWorkCfg = FactionDetail.FactionScaleHelper.EconomyAI;
            int dominationTarget = _architectureKind.HasDomination
                ? Math.Min(this.DominationCeiling, isFrontline ? 80 : 75)
                : 0;
            int moraleTarget = _architectureKind.HasMorale
                ? Math.Min(this.MoraleCeiling, isFrontline ? 320 : econWorkCfg.RearSafeMoraleTarget)
                : 0;

            int nextFacilityTech = GetNextFacilityTechnologyTarget();
            bool techBlockingFacility = _architectureKind.HasTechnology
                && nextFacilityTech > this.Technology
                && this.Technology < this.TechnologyCeiling;

            AIWorkStage stage = DetermineAIWorkStage(
                forPlayer,
                underSiege,
                isFrontline,
                canDevelopEndurance,
                enduranceTarget,
                dominationTarget,
                moraleTarget,
                techBlockingFacility,
                nextFacilityTech,
                out bool fundDeficit,
                out bool foodDeficit);

            bool factionHasActiveWar = this.BelongedFaction != null && this.BelongedFaction.HasActiveWarFrontline();
            bool isActiveRecruitmentHub = _architectureKind.HasPopulation
                && (this.IsActiveFrontLine
                    || underThreat
                    || (this.IsBigRecruitmentHub && factionHasActiveWar)
                    || (this.PotentialFrontLine && this.MilitaryPopulation >= 10000 && factionHasActiveWar));

            List<Military> recruitableMilitaries = null;
            bool canAIRecruit = !forPlayer && CanAIRecruitInCurrentState(recentlyAttacked, isActiveRecruitmentHub, out recruitableMilitaries);

            // 4. 计算 8 项工作的可用性、紧迫度（0~100）、槽位上限与多人衰减系数
            bool[] canDo =
            {
                _architectureKind.HasAgriculture && this.Agriculture < this.AgricultureCeiling,
                _architectureKind.HasCommerce && this.Commerce < this.CommerceCeiling,
                _architectureKind.HasTechnology && this.Technology < this.TechnologyCeiling,
                _architectureKind.HasDomination && this.Domination < this.DominationCeiling,
                _architectureKind.HasMorale && this.Morale < this.MoraleCeiling,
                canDevelopEndurance,
                needTrain,
                canAIRecruit && recruitableMilitaries != null && recruitableMilitaries.Count > 0
            };

            double[] urgency = new double[WorkSlotCount];
            int[] maxSlots = new int[WorkSlotCount];
            double[] decay = { 0.65, 0.65, 0.70, 0.75, 0.65, 0.65, 0.70, 0.35 };

            for (int t = 0; t < WorkSlotCount; t++)
            {
                maxSlots[t] = canDo[t] ? personCount : 0;
            }
            if (canDo[WorkSlotTraining])
            {
                maxSlots[WorkSlotTraining] = needOnlyOneTrain
                    ? 1
                    : Math.Min(Math.Max(1, trainingMilitaryList.Count), personCount >= 4 ? 2 : 1);
            }
            if (canDo[WorkSlotRecruitment])
            {
                maxSlots[WorkSlotRecruitment] = Math.Min(recruitableMilitaries.Count, personCount);
            }

            int agri80 = (int)(this.AgricultureCeiling * 0.8);
            int comm80 = (int)(this.CommerceCeiling * 0.8);
            int tech80 = (int)(this.TechnologyCeiling * 0.8);
            int dom80 = (int)(this.DominationCeiling * 0.8);
            int mor80 = (int)(this.MoraleCeiling * 0.8);
            int end80 = (int)(this.EnduranceCeiling * 0.8);

            switch (stage)
            {
                case AIWorkStage.SiegeDefense:
                    if (canDo[WorkSlotEndurance])
                    {
                        int siegeEndTarget = Math.Min(this.EnduranceCeiling, Math.Max(500 * this.AreaCount, (int)(this.EnduranceCeiling * 0.70)));
                        urgency[WorkSlotEndurance] = this.Endurance < criticalEnduranceFloor
                            ? 98.0
                            : 60.0 + 36.0 * ComputeDeficit(this.Endurance, siegeEndTarget);
                        decay[WorkSlotEndurance] = 0.35;
                    }
                    if (canDo[WorkSlotTraining])
                    {
                        urgency[WorkSlotTraining] = HasUntrainedMilitary ? 88.0 : (needOnlyOneTrain ? 24.0 : 54.0);
                    }
                    if (canDo[WorkSlotRecruitment])
                    {
                        urgency[WorkSlotRecruitment] = 84.0;
                        if (personCount >= 2 && canDo[WorkSlotEndurance] && this.Endurance < Math.Min(this.EnduranceCeiling, Math.Max(150 * this.AreaCount, (int)(this.EnduranceCeiling * 0.25))))
                        {
                            maxSlots[WorkSlotRecruitment] = Math.Min(maxSlots[WorkSlotRecruitment], personCount - 1);
                        }
                    }
                    if (canDo[WorkSlotDomination])
                    {
                        urgency[WorkSlotDomination] = this.Domination < 55
                            ? 78.0
                            : (this.Domination < this.DominationCeiling - 5 ? 34.0 + 38.0 * ComputeDeficit(this.Domination, Math.Min(this.DominationCeiling, 80)) : 8.0);
                        maxSlots[WorkSlotDomination] = Math.Min(maxSlots[WorkSlotDomination], 2);
                    }
                    if (canDo[WorkSlotMorale])
                    {
                        int recruitMorale = Math.Min(Session.Parameters.RecruitmentMorale + 50, this.MoraleCeiling);
                        urgency[WorkSlotMorale] = this.Morale < recruitMorale
                            ? 74.0
                            : 18.0 * ComputeDeficit(this.Morale, this.MoraleCeiling);
                        maxSlots[WorkSlotMorale] = Math.Min(maxSlots[WorkSlotMorale], 2);
                    }
                    if (canDo[WorkSlotTechnology] && this.Technology < Math.Min(200, this.TechnologyCeiling))
                    {
                        urgency[WorkSlotTechnology] = 22.0;
                        maxSlots[WorkSlotTechnology] = 1;
                    }
                    break;

                case AIWorkStage.EconomicRecovery:
                    if (canDo[WorkSlotCommerce])
                    {
                        bool urgentCash = fundDeficit || !this.IsFundEnough;
                        urgency[WorkSlotCommerce] = urgentCash
                            ? 74.0 + 24.0 * ComputeDeficit(this.Commerce, (int)(this.CommerceCeiling * 0.85))
                            : 24.0 + 28.0 * ComputeDeficit(this.Commerce, comm80);
                        if (urgentCash) decay[WorkSlotCommerce] = 0.40;
                    }
                    if (canDo[WorkSlotAgriculture])
                    {
                        bool urgentGrain = foodDeficit || !this.IsFoodEnough;
                        urgency[WorkSlotAgriculture] = urgentGrain
                            ? 72.0 + 24.0 * ComputeDeficit(this.Agriculture, (int)(this.AgricultureCeiling * 0.85))
                            : 20.0 + 24.0 * ComputeDeficit(this.Agriculture, agri80);
                        if (urgentGrain) decay[WorkSlotAgriculture] = 0.40;
                    }
                    if (canDo[WorkSlotTechnology])
                    {
                        // 即使在钱粮救急期，若技术连农田/市集/仓曹/金曹（<=200）都没解锁，也同步派 1 人冲技术打通造血设施
                        if (techBlockingFacility && nextFacilityTech <= 200)
                        {
                            double closeness = 1.0 - Math.Clamp((double)(nextFacilityTech - this.Technology) / 150.0, 0.0, 1.0);
                            urgency[WorkSlotTechnology] = 64.0 + 16.0 * closeness;
                            maxSlots[WorkSlotTechnology] = 1;
                        }
                        else if (techBlockingFacility && nextFacilityTech <= 350)
                        {
                            urgency[WorkSlotTechnology] = 44.0;
                            maxSlots[WorkSlotTechnology] = 1;
                        }
                        else
                        {
                            urgency[WorkSlotTechnology] = 12.0 * ComputeDeficit(this.Technology, this.TechnologyCeiling);
                            maxSlots[WorkSlotTechnology] = 1;
                        }
                    }
                    if (canDo[WorkSlotEndurance])
                    {
                        // 极危城防（如新占城 50 耐久或东平陵 30 耐久）即使在救急期也给 1 个保底修城位
                        if (this.Endurance < Math.Min(this.EnduranceCeiling, 100 * this.AreaCount))
                        {
                            urgency[WorkSlotEndurance] = 84.0 + 12.0 * ComputeDeficit(this.Endurance, 100 * this.AreaCount);
                            maxSlots[WorkSlotEndurance] = 1;
                        }
                        else if (this.Endurance < criticalEnduranceFloor)
                        {
                            urgency[WorkSlotEndurance] = 70.0 + 12.0 * ComputeDeficit(this.Endurance, criticalEnduranceFloor);
                            maxSlots[WorkSlotEndurance] = 1;
                        }
                        else if (isFrontline && this.Endurance < enduranceTarget)
                        {
                            urgency[WorkSlotEndurance] = 36.0 + 20.0 * ComputeDeficit(this.Endurance, enduranceTarget);
                            maxSlots[WorkSlotEndurance] = 1;
                        }
                        else
                        {
                            urgency[WorkSlotEndurance] = 10.0 * ComputeDeficit(this.Endurance, this.EnduranceCeiling);
                            maxSlots[WorkSlotEndurance] = 1;
                        }
                    }
                    if (canDo[WorkSlotDomination])
                    {
                        if (this.PopulationDevelopingRate <= 0 && this.Domination <= this.DominationCeiling * 0.9)
                        {
                            urgency[WorkSlotDomination] = 80.0;
                            maxSlots[WorkSlotDomination] = 2;
                        }
                        else if (this.Domination < 60)
                        {
                            urgency[WorkSlotDomination] = 56.0;
                            maxSlots[WorkSlotDomination] = 1;
                        }
                        else
                        {
                            urgency[WorkSlotDomination] = 14.0 * ComputeDeficit(this.Domination, dominationTarget);
                            maxSlots[WorkSlotDomination] = 1;
                        }
                    }
                    if (canDo[WorkSlotMorale])
                    {
                        if (this.PopulationDevelopingRate <= 0 && this.Morale <= this.MoraleCeiling * 0.75)
                        {
                            urgency[WorkSlotMorale] = 76.0;
                            maxSlots[WorkSlotMorale] = 2;
                        }
                        else if (this.Morale < 140)
                        {
                            urgency[WorkSlotMorale] = 52.0;
                            maxSlots[WorkSlotMorale] = 1;
                        }
                        else
                        {
                            urgency[WorkSlotMorale] = 14.0 * ComputeDeficit(this.Morale, moraleTarget);
                            maxSlots[WorkSlotMorale] = 1;
                        }
                    }
                    if (canDo[WorkSlotTraining])
                    {
                        urgency[WorkSlotTraining] = HasUntrainedMilitary ? 76.0 : (needOnlyOneTrain ? 18.0 : 34.0);
                    }
                    if (canDo[WorkSlotRecruitment])
                    {
                        // 钱粮吃紧期优先造血，仅在守备极度空虚时留 1 人维持最低防卫补兵
                        if (this.ArmyScale < this.FewArmyScale)
                        {
                            urgency[WorkSlotRecruitment] = 62.0;
                            maxSlots[WorkSlotRecruitment] = 1;
                        }
                        else
                        {
                            urgency[WorkSlotRecruitment] = 0.0;
                            maxSlots[WorkSlotRecruitment] = 0;
                        }
                    }
                    break;

                case AIWorkStage.Consolidation:
                    if (canDo[WorkSlotEndurance])
                    {
                        if (this.Endurance < criticalEnduranceFloor)
                        {
                            urgency[WorkSlotEndurance] = 92.0;
                            decay[WorkSlotEndurance] = 0.55;
                            maxSlots[WorkSlotEndurance] = isFrontline ? Math.Min(2, personCount) : 1;
                        }
                        else if (this.Endurance < enduranceTarget)
                        {
                            urgency[WorkSlotEndurance] = 58.0 + 30.0 * ComputeDeficit(this.Endurance, enduranceTarget);
                            maxSlots[WorkSlotEndurance] = isFrontline ? Math.Min(2, personCount) : 1;
                        }
                        else
                        {
                            urgency[WorkSlotEndurance] = 14.0 * ComputeDeficit(this.Endurance, this.EnduranceCeiling);
                        }
                    }
                    if (canDo[WorkSlotDomination])
                    {
                        if (this.PopulationDevelopingRate <= 0)
                        {
                            urgency[WorkSlotDomination] = 84.0;
                            maxSlots[WorkSlotDomination] = 2;
                        }
                        else if (this.Domination < dominationTarget)
                        {
                            urgency[WorkSlotDomination] = 52.0 + 30.0 * ComputeDeficit(this.Domination, dominationTarget);
                            maxSlots[WorkSlotDomination] = (dominationTarget - this.Domination <= 10) ? 1 : 2;
                        }
                        else
                        {
                            urgency[WorkSlotDomination] = 12.0 * ComputeDeficit(this.Domination, this.DominationCeiling);
                        }
                    }
                    if (canDo[WorkSlotMorale])
                    {
                        if (this.PopulationDevelopingRate <= 0)
                        {
                            urgency[WorkSlotMorale] = 80.0;
                            maxSlots[WorkSlotMorale] = 2;
                        }
                        else if (this.Morale < moraleTarget)
                        {
                            urgency[WorkSlotMorale] = 50.0 + 30.0 * ComputeDeficit(this.Morale, moraleTarget);
                            maxSlots[WorkSlotMorale] = 2;
                        }
                        else
                        {
                            urgency[WorkSlotMorale] = 14.0 * ComputeDeficit(this.Morale, this.MoraleCeiling);
                        }
                    }
                    if (canDo[WorkSlotTechnology])
                    {
                        if (techBlockingFacility)
                        {
                            double closeness = 1.0 - Math.Clamp((double)(nextFacilityTech - this.Technology) / 250.0, 0.0, 1.0);
                            if (nextFacilityTech <= 450)
                            {
                                urgency[WorkSlotTechnology] = 56.0 + econWorkCfg.FacilityTechBlockerUrgencyBonus * closeness;
                                maxSlots[WorkSlotTechnology] = Math.Min(2, personCount);
                                decay[WorkSlotTechnology] = 0.72;
                            }
                            else
                            {
                                urgency[WorkSlotTechnology] = 42.0 + 20.0 * closeness;
                                maxSlots[WorkSlotTechnology] = 1;
                            }
                        }
                        else if (this.Technology < tech80)
                        {
                            urgency[WorkSlotTechnology] = 30.0 + 24.0 * ComputeDeficit(this.Technology, tech80);
                        }
                        else
                        {
                            urgency[WorkSlotTechnology] = 10.0 * ComputeDeficit(this.Technology, this.TechnologyCeiling);
                        }
                    }
                    if (canDo[WorkSlotCommerce])
                    {
                        urgency[WorkSlotCommerce] = this.Commerce < comm80
                            ? 40.0 + 30.0 * ComputeDeficit(this.Commerce, comm80)
                            : 14.0 * ComputeDeficit(this.Commerce, this.CommerceCeiling);
                    }
                    if (canDo[WorkSlotAgriculture])
                    {
                        urgency[WorkSlotAgriculture] = this.Agriculture < agri80
                            ? 38.0 + 30.0 * ComputeDeficit(this.Agriculture, agri80)
                            : 12.0 * ComputeDeficit(this.Agriculture, this.AgricultureCeiling);
                    }
                    if (canDo[WorkSlotTraining])
                    {
                        urgency[WorkSlotTraining] = HasUntrainedMilitary ? 84.0 : (needOnlyOneTrain ? 20.0 : 38.0);
                    }
                    if (canDo[WorkSlotRecruitment])
                    {
                        bool orderSafeForRecruit = (!_architectureKind.HasDomination || this.Domination >= 70)
                            && (!_architectureKind.HasMorale || this.Morale >= 180);
                        if (orderSafeForRecruit)
                        {
                            urgency[WorkSlotRecruitment] = 58.0
                                + (this.ArmyScale < this.FewArmyScale ? 22.0 : (isActiveRecruitmentHub ? 14.0 : 0.0));
                            // 稳固期为修城防/技术/练兵保留 1~2 个名额，避免征兵把全部人手吸干
                            int reserveForConsolidation = personCount >= 4 && (this.Endurance < criticalEnduranceFloor || HasUntrainedMilitary) ? 2 : (personCount >= 2 ? 1 : 0);
                            maxSlots[WorkSlotRecruitment] = Math.Min(maxSlots[WorkSlotRecruitment], Math.Max(1, personCount - reserveForConsolidation));
                        }
                        else if (this.ArmyScale < this.FewArmyScale)
                        {
                            urgency[WorkSlotRecruitment] = 64.0;
                            maxSlots[WorkSlotRecruitment] = 1;
                        }
                        else
                        {
                            urgency[WorkSlotRecruitment] = 0.0;
                            maxSlots[WorkSlotRecruitment] = 0;
                        }
                    }
                    break;

                case AIWorkStage.Lv2Expansion:
                    {
                        int[] vals = { this.Agriculture, this.Commerce, this.Technology, this.Domination, this.Morale, this.Endurance };
                        int[] ceils = { this.AgricultureCeiling, this.CommerceCeiling, this.TechnologyCeiling, this.DominationCeiling, this.MoraleCeiling, this.EnduranceCeiling };
                        for (int i = 0; i < 6; i++)
                        {
                            if (!canDo[i] || ceils[i] <= 0) continue;
                            double ratio = (double)vals[i] / ceils[i];
                            if (ratio < 0.8)
                            {
                                urgency[i] = 58.0 + 34.0 * ((0.8 - ratio) / 0.8);
                                decay[i] = 0.70;
                            }
                            else
                            {
                                urgency[i] = 10.0 * ComputeDeficit(vals[i], ceils[i]);
                            }
                        }
                        if (canDo[WorkSlotTechnology] && techBlockingFacility && nextFacilityTech <= 450)
                        {
                            urgency[WorkSlotTechnology] += 14.0;
                        }
                        if (canDo[WorkSlotTraining])
                        {
                            urgency[WorkSlotTraining] = HasUntrainedMilitary ? 80.0 : (needOnlyOneTrain ? 18.0 : 34.0);
                        }
                        if (canDo[WorkSlotRecruitment])
                        {
                            urgency[WorkSlotRecruitment] = this.ArmyScale < this.FewArmyScale ? 72.0 : 52.0;
                            int reserve = personCount >= 3 ? 2 : (personCount >= 2 ? 1 : 0);
                            maxSlots[WorkSlotRecruitment] = Math.Min(maxSlots[WorkSlotRecruitment], Math.Max(1, personCount - reserve));
                        }
                    }
                    break;

                case AIWorkStage.MatureGrowth:
                    {
                        int[] vals = { this.Agriculture, this.Commerce, this.Technology, this.Domination, this.Morale, this.Endurance };
                        int[] targets80 = { agri80, comm80, tech80, dom80, mor80, end80 };
                        int[] ceils = { this.AgricultureCeiling, this.CommerceCeiling, this.TechnologyCeiling, this.DominationCeiling, this.MoraleCeiling, this.EnduranceCeiling };
                        for (int i = 0; i < 6; i++)
                        {
                            if (!canDo[i] || ceils[i] <= 0) continue;
                            urgency[i] = vals[i] < targets80[i]
                                ? 34.0 + 34.0 * ComputeDeficit(vals[i], targets80[i])
                                : 10.0 + 18.0 * ComputeDeficit(vals[i], ceils[i]);
                        }
                        if (canDo[WorkSlotTechnology] && techBlockingFacility)
                        {
                            urgency[WorkSlotTechnology] += nextFacilityTech <= 500
                                ? econWorkCfg.FacilityTechBlockerUrgencyBonus
                                : econWorkCfg.FacilityTechBlockerUrgencyBonus * 0.65;
                        }
                        if (canDo[WorkSlotTraining])
                        {
                            urgency[WorkSlotTraining] = HasUntrainedMilitary ? 84.0 : (needOnlyOneTrain ? 22.0 : 42.0);
                        }
                        if (canDo[WorkSlotRecruitment])
                        {
                            urgency[WorkSlotRecruitment] = 66.0
                                + (this.ArmyScale < this.FewArmyScale ? 20.0 : (isActiveRecruitmentHub ? 12.0 : 0.0));
                            bool needOneReserve = HasUntrainedMilitary
                                || (_architectureKind.HasDomination && this.Domination < 75)
                                || (_architectureKind.HasMorale && this.Morale < 250)
                                || (canDevelopEndurance && this.Endurance < enduranceTarget);
                            if (needOneReserve && personCount >= 2)
                            {
                                maxSlots[WorkSlotRecruitment] = Math.Min(maxSlots[WorkSlotRecruitment], Math.Max(1, personCount - 1));
                            }
                        }

                        // 按城池角色定位与资源特产差异化加权
                        if (isFrontline)
                        {
                            urgency[WorkSlotEndurance] *= 1.35;
                            urgency[WorkSlotTraining] *= 1.25;
                            urgency[WorkSlotRecruitment] *= 1.25;
                            urgency[WorkSlotDomination] *= 1.15;
                            urgency[WorkSlotMorale] *= 1.15;
                        }
                        else if (this.IsBigRecruitmentHub)
                        {
                            urgency[WorkSlotRecruitment] *= 1.30;
                            urgency[WorkSlotTraining] *= 1.20;
                            urgency[WorkSlotMorale] *= 1.20;
                            urgency[WorkSlotAgriculture] *= 1.15;
                        }
                        else if (isSafeRear)
                        {
                            urgency[WorkSlotCommerce] *= econWorkCfg.RearEconomyUrgencyBoost;
                            urgency[WorkSlotAgriculture] *= econWorkCfg.RearEconomyUrgencyBoost;
                            urgency[WorkSlotTechnology] *= econWorkCfg.RearTechUrgencyBoost;
                            if (this.Endurance >= enduranceTarget)
                            {
                                urgency[WorkSlotEndurance] *= econWorkCfg.RearNonUrgentMoraleEnduranceScale;
                            }
                            if (this.Morale >= econWorkCfg.RearSafeMoraleTarget && this.PopulationDevelopingRate > 0)
                            {
                                urgency[WorkSlotMorale] *= econWorkCfg.RearNonUrgentMoraleEnduranceScale;
                            }
                        }

                        if (this.HasAgriSpecialty) urgency[WorkSlotAgriculture] *= 1.25;
                        if (this.HasCommerceSpecialty) urgency[WorkSlotCommerce] *= 1.25;
                        if (this.HasMilitarySpecialty)
                        {
                            urgency[WorkSlotTraining] *= 1.20;
                            urgency[WorkSlotRecruitment] *= 1.20;
                        }
                    }
                    break;
            }

            // 5. 叠加军区委任方针（SectionAIDetail.Value*）
            var aiDetail = this.BelongedSection?.AIDetail;
            if (aiDetail != null && stage != AIWorkStage.SiegeDefense)
            {
                if (aiDetail.ValueAgriculture) urgency[WorkSlotAgriculture] *= 1.35;
                if (aiDetail.ValueCommerce) urgency[WorkSlotCommerce] *= 1.35;
                if (aiDetail.ValueTechnology) urgency[WorkSlotTechnology] *= 1.35;
                if (aiDetail.ValueDomination) urgency[WorkSlotDomination] *= 1.35;
                if (aiDetail.ValueMorale) urgency[WorkSlotMorale] *= 1.35;
                if (aiDetail.ValueEndurance) urgency[WorkSlotEndurance] *= 1.35;
                if (aiDetail.ValueTraining) urgency[WorkSlotTraining] *= 1.35;
                if (aiDetail.ValueRecruitment) urgency[WorkSlotRecruitment] *= 1.35;
            }

            // 6. 预计算城内各武将的 8 项能力、相对均值与每项任务池内最高能力
            int[,] personAbilities = new int[personCount, WorkSlotCount];
            double[] personAvgAbility = new double[personCount];
            bool[] canMilitaryWork = new bool[personCount];
            bool[] isFreeInternal = new bool[personCount];
            int[] maxTaskAbility = new int[WorkSlotCount];

            for (int i = 0; i < personCount; i++)
            {
                var p = availablePersons[i];
                canMilitaryWork[i] = !p.NvGuan && !p.IsDiplomaticHostage;
                isFreeInternal[i] = p.InternalNoFundNeeded;

                int a0 = p.AgricultureAbility;
                int a1 = p.CommerceAbility;
                int a2 = p.TechnologyAbility;
                int a3 = p.DominationAbility;
                int a4 = p.MoraleAbility;
                int a5 = p.EnduranceAbility;
                int a6 = p.TrainingAbility;
                int a7 = p.RecruitmentAbility;

                personAbilities[i, WorkSlotAgriculture] = a0;
                personAbilities[i, WorkSlotCommerce] = a1;
                personAbilities[i, WorkSlotTechnology] = a2;
                personAbilities[i, WorkSlotDomination] = a3;
                personAbilities[i, WorkSlotMorale] = a4;
                personAbilities[i, WorkSlotEndurance] = a5;
                personAbilities[i, WorkSlotTraining] = a6;
                personAbilities[i, WorkSlotRecruitment] = a7;

                personAvgAbility[i] = Math.Max(50.0, (a0 + a1 + a2 + a3 + a4 + a5) / 6.0);

                for (int t = 0; t < WorkSlotCount; t++)
                {
                    if ((t == WorkSlotTraining || t == WorkSlotRecruitment) && !canMilitaryWork[i]) continue;
                    if (personAbilities[i, t] > maxTaskAbility[t])
                    {
                        maxTaskAbility[t] = personAbilities[i, t];
                    }
                }
            }

            // 7. 全局贪心人岗匹配：
            //    人手充足时兼顾“相对专长”与“池内绝对能力”，发挥比较优势；
            //    资金受限仅能派少数收费武将时，偏向“池内绝对能力”，确保每 5 金内政费都花在产出最高的武将身上
            bool[] assignedPerson = new bool[personCount];
            int[] assignedCounts = new int[WorkSlotCount];
            int paidInternalUsed = 0;
            int nextRecruitIdx = 0;
            bool paidBudgetScarce = maxPaidInternalWorkers < personCount;

            void RunAssignmentPass(bool relaxSlotCaps)
            {
                while (true)
                {
                    int bestP = -1;
                    int bestT = -1;
                    double bestScore = 0.0;

                    for (int t = 0; t < WorkSlotCount; t++)
                    {
                        if (!canDo[t]) continue;
                        if (t == WorkSlotRecruitment)
                        {
                            if (relaxSlotCaps || recruitableMilitaries == null || nextRecruitIdx >= recruitableMilitaries.Count) continue;
                            if (assignedCounts[t] >= maxSlots[t]) continue;
                        }
                        else if (!relaxSlotCaps)
                        {
                            if (assignedCounts[t] >= maxSlots[t]) continue;
                        }
                        else
                        {
                            // 二轮兜底：仅放开尚未满上限的内政与正常训练，防止多将城池有人闲置
                            if (t == WorkSlotTraining && (needOnlyOneTrain && assignedCounts[t] >= 1)) continue;
                            if (stage == AIWorkStage.SiegeDefense && t <= WorkSlotTechnology) continue;
                        }

                        double baseUrgency = urgency[t];
                        if (baseUrgency <= 0.0)
                        {
                            if (!relaxSlotCaps) continue;
                            baseUrgency = 6.0;
                        }

                        double effectiveUrgency = baseUrgency / (1.0 + decay[t] * assignedCounts[t]);
                        double taskTop = Math.Max(100.0, maxTaskAbility[t]);
                        bool isInternalSlot = t <= WorkSlotEndurance;
                        double relWeight = (isInternalSlot && paidBudgetScarce) ? 0.08 : 0.25;
                        double compWeight = (isInternalSlot && paidBudgetScarce) ? 0.37 : 0.20;

                        for (int i = 0; i < personCount; i++)
                        {
                            if (assignedPerson[i]) continue;
                            if ((t == WorkSlotTraining || t == WorkSlotRecruitment) && !canMilitaryWork[i]) continue;
                            if (isInternalSlot && !isFreeInternal[i] && paidInternalUsed >= maxPaidInternalWorkers) continue;

                            int ab = personAbilities[i, t];
                            if (ab <= 0) continue;

                            double relativeFit = Math.Clamp(ab / personAvgAbility[i], 0.50, 1.60);
                            double competenceFit = Math.Clamp(ab / taskTop, 0.40, 1.00);
                            double score = effectiveUrgency * (0.55 + relWeight * relativeFit + compWeight * competenceFit);

                            if (score > bestScore)
                            {
                                bestScore = score;
                                bestP = i;
                                bestT = t;
                            }
                        }
                    }

                    if (bestP < 0 || bestT < 0) break;

                    assignedPerson[bestP] = true;
                    assignedCounts[bestT]++;
                    if (bestT <= WorkSlotEndurance && !isFreeInternal[bestP])
                    {
                        paidInternalUsed++;
                    }

                    var person = availablePersons[bestP];
                    if (bestT == WorkSlotRecruitment)
                    {
                        person.RecruitMilitary(recruitableMilitaries[nextRecruitIdx++]);
                    }
                    else
                    {
                        person.WorkKind = SlotToWorkKind(bestT);
                    }
                }
            }

            RunAssignmentPass(relaxSlotCaps: false);
            RunAssignmentPass(relaxSlotCaps: true);

            // 8. 资金宽裕或临战时，评估新建编队
            if (!forPlayer && (hasNormalFund || underThreat) && this.Fund >= this.InternalFundCost)
            {
                this.AIRecruitMilitary();
            }
        }
    }
}
