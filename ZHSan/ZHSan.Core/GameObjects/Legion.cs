using GameGlobal;
using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using System.Runtime.Serialization;
using GameManager;
using GameEnums;
using System.Linq;
using GameDatas;

namespace GameObjects
{
    [DataContract]
    public class Legion : GameObject
    {
        public Faction BelongedFaction;

        [DataMember]
        public int CoreTroopString { get; set; }

        public Troop CoreTroop;

        [DataMember]
        public Point? InformationDestination { get; set; } = null;

        [DataMember]
        public int PreferredRoutewayString { get; set; }

        public Routeway PreferredRouteway;

        [DataMember]
        public int StartArchitectureString { get; set; }

        public Architecture StartArchitecture;

        [DataMember]
        public List<SupplyingRoutewayPack> SupplyingRouteways { get; set; } = new();

        [DataMember]
        public List<Point> TakenPositions { get; set; } = new();

        [DataMember]
        public string TroopsString { get; set; }

        public List<Troop> Troops { get; set; } = new();

        [DataMember]
        public int WillArchitectureString { get; set; }

        public Architecture WillArchitecture;

        // 军团集结同步进军运行态（不序列化）
        public int RallyWaitTurns;
        public bool AssaultCommitted;
        private bool rallyWaitingThisTurn;

        public Legion() {}

        public Legion(LegionConfig config)
        {
            ID = config.Id;
            Kind = config.Kind;
            CoreTroopString = config.CoreTroopString;
            InformationDestination = config.InformationDestination;
            PreferredRoutewayString = config.PreferredRoutewayString;
            StartArchitectureString = config.StartArchitectureString;
            TakenPositions = config.TakenPositions;
            TroopsString = config.TroopsString;
            WillArchitectureString = config.WillArchitectureString;
        }

        public LegionConfig ToConfig()
        {
            return new LegionConfig
            {
                Id = ID,
                Kind = Kind,
                CoreTroopString = CoreTroopString,
                InformationDestination = InformationDestination,
                PreferredRoutewayString = PreferredRoutewayString,
                StartArchitectureString = StartArchitectureString,
                TakenPositions = TakenPositions,
                TroopsString = TroopsString,
                WillArchitectureString = WillArchitectureString,
            };
        }

        public void AddRoutewayCredit(Routeway routeway, int credit)
        {
            foreach (SupplyingRoutewayPack pack in this.SupplyingRouteways)
            {
                if (pack.SupplyingRouteway == routeway)
                {
                    pack.Credit += credit;
                    return;
                }
            }
            SupplyingRoutewayPack item = new SupplyingRoutewayPack();
            item.SupplyingRouteway = routeway;
            item.Credit = credit;
            this.SupplyingRouteways.Add(item);
        }

        public void InitTroops(List<Troop> troops)
        {
            foreach (var troop in troops)
            {
                troop.BelongedLegion = this;
            }

            Troops = troops;
        }

        public void AddTroop(Troop troop)
        {
            troop.BelongedLegion = this;
            Troops.Add(troop);
        }

        public void AI()
        {
            this.CallRouteway();
            this.ResetCoreTroop();
            this.rallyWaitingThisTurn = false;
            this.TroopAI();
            if (this.rallyWaitingThisTurn)
            {
                this.RallyWaitTurns++;
            }
            else if (this.AssaultCommitted)
            {
                this.RallyWaitTurns = 0;
            }
        }

        /// <summary>
        /// 判断进攻军团的先头部队是否应在敌城外围短暂集结，等待后续步兵/器械/邻城援军靠拢后再同步压境
        /// </summary>
        public bool ShouldTroopWaitForRally(Troop troop)
        {
            if (troop == null || troop.Destroyed || troop.IsTransport) return false;
            if (this.Kind != LegionKind.Offensive || this.WillArchitecture == null || this.BelongedFaction == null) return false;
            if (this.WillArchitecture.BelongedFaction == this.BelongedFaction) return false;
            if (this.AssaultCommitted || this.RallyWaitTurns >= 8) return false;
            if (this.WillArchitecture.Endurance <= 50)
            {
                this.AssaultCommitted = true;
                return false;
            }

            var combatTroops = new List<Troop>();
            foreach (var t in this.Troops)
            {
                if (t == null || t.Destroyed || t.IsTransport) continue;
                // 只要军团中已有部队进入交战状态，立即全军投入进攻，避免先头部队干挨打
                if (t.RecentlyFighting > 0 || t.HasHostileTroopInView())
                {
                    this.AssaultCommitted = true;
                    return false;
                }
                combatTroops.Add(t);
            }
            if (combatTroops.Count < 2) return false;

            double myDist = Session.Current.Scenario.GetDistance(troop.Position, this.WillArchitecture.ArchitectureArea);
            // 仅在刚逼近目标城池外围（3.5~7.5 格）时考虑集结；已经贴城或还远在路上的继续行军
            if (myDist < 3.5 || myDist > 7.5) return false;

            long readyForce = 0;
            long approachingForce = 0;
            foreach (var t in combatTroops)
            {
                double d = Session.Current.Scenario.GetDistance(t.Position, this.WillArchitecture.ArchitectureArea);
                if (d <= 8.5)
                {
                    readyForce += Math.Max(1, t.FightingForce);
                }
                else if (d <= 22.0)
                {
                    approachingForce += Math.Max(1, t.FightingForce);
                }
            }

            if (approachingForce > 0 && readyForce < (readyForce + approachingForce) * 0.65)
            {
                this.rallyWaitingThisTurn = true;
                return true;
            }

            this.AssaultCommitted = true;
            return false;
        }

        /// <summary>
        /// 判定未展开的工兵营（或脆皮非前排器械）是否缺乏护卫或已跑在主力步骑之前，避免工兵营冲在最前面白送。
        /// </summary>
        public bool EvaluateEngineerEscortState(
            Troop engineer,
            out bool hasCombatEscort,
            out bool aheadOfVanguard,
            out Troop fallbackEscort)
        {
            hasCombatEscort = false;
            aheadOfVanguard = false;
            fallbackEscort = null;

            if (engineer == null || engineer.Destroyed || this.WillArchitecture == null || this.BelongedFaction == null)
            {
                return false;
            }

            double myDistToTarget = Session.Current.Scenario.GetDistance(engineer.Position, this.WillArchitecture.ArchitectureArea);
            double frontEscortDist = double.MaxValue;
            double bestBehindDist = double.MaxValue;
            bool localHasCombatEscort = false;
            Troop localFallbackEscort = null;

            void ConsiderEscort(Troop t)
            {
                if (t == null || t == engineer || t.Destroyed || t.IsTransport) return;
                if (t.BelongedFaction != this.BelongedFaction) return;
                if (t.Army?.Kind == null) return;
                // 只把真正的野战作战护卫（步/骑/弩/水军，或已展开冲车）视作前排掩护；未展开工兵营不算护卫
                bool isEscort = t.Army.Kind.Type != MilitaryType.SiegeEquipment
                    || (t.IsDeployedEngineer && t.Army.DeployedKindId == 30);
                if (!isEscort) return;

                localHasCombatEscort = true;
                double dTarget = Session.Current.Scenario.GetDistance(t.Position, this.WillArchitecture.ArchitectureArea);
                if (dTarget < frontEscortDist)
                {
                    frontEscortDist = dTarget;
                }
                // 仅把确实位于工兵营后方（距目标城更远）的护卫作为回撤汇合锚点，绝不向更靠敌的护卫反向冲锋
                if (dTarget > myDistToTarget + 0.5)
                {
                    double dMe = Session.Current.Scenario.GetDistance(t.Position, engineer.Position);
                    if (dMe < bestBehindDist)
                    {
                        bestBehindDist = dMe;
                        localFallbackEscort = t;
                    }
                }
            }

            foreach (var t in this.Troops)
            {
                ConsiderEscort(t);
            }

            // 亦计入周围 10 格内友军同势力作战部队（如邻城协防/合围主力）
            foreach (var t in Session.Current.Scenario.Troops.Values)
            {
                if (t == null || t == engineer || t.Destroyed || t.BelongedFaction != this.BelongedFaction) continue;
                int cheb = Math.Max(Math.Abs(t.Position.X - engineer.Position.X), Math.Abs(t.Position.Y - engineer.Position.Y));
                if (cheb <= 10)
                {
                    ConsiderEscort(t);
                }
            }

            hasCombatEscort = localHasCombatEscort;
            fallbackEscort = localFallbackEscort;
            if (hasCombatEscort && myDistToTarget <= frontEscortDist + 0.5)
            {
                aheadOfVanguard = true;
            }

            return true;
        }

        public void AIWithAuto()
        {
            this.ResetCoreTroop();
            this.TakenPositions.Clear();

            foreach (var troop in Troops.ToList())
            {
                if (troop.Auto || troop.StartingArchitecture.BelongedSection.AIDetail.AutoRun)
                {
                    troop.AI();
                }
            }
        }

        public void CallInformation()
        {
            if (!this.InformationDestination.HasValue)
            {
                var list = new List<Person>();
                foreach (LinkNode node in this.WillArchitecture.AIAllLinkNodes.Values)
                {
                    if ((((node.A.BelongedFaction == this.BelongedFaction) && node.A.BelongedSection != null && 
                        node.A.BelongedSection.AIDetail.AllowInvestigateTactics) && node.A.InformationAvail()) &&
                        (node.A.RecentlyAttacked <= 0))
                    {
                        foreach (Person person in node.A.MovablePersons)
                        {
                            if (person.LocationArchitecture != null)
                            {
                                list.Add(person);
                            }
                        }
                        if (list.Count >= 10)
                        {
                            break;
                        }
                    }
                }

                if (list.Count > 0)
                {
                    var person = StaticMethods.GetRandomItem(list);

                    var availKinds = person.LocationArchitecture.GetAvailInformationKindList();
                    var count = availKinds.Count;

                    if (count == 0) return;

                    var index = StaticMethods.Random(count / 2); 

                    if (WillArchitecture.BelongedFaction == null)
                    {
                        availKinds.Sort((x, y) => x.CostFund.CompareTo(y.CostFund));
                    }
                    else
                    {
                        availKinds.Sort((x, y) => x.FightingWeighing.CompareTo(y.FightingWeighing));
                    }

                    SetInformationPosition();
                    if (InformationDestination.HasValue)
                    {
                        person.SetInformationKind(availKinds[index]);
                        person.GoForInformation(InformationDestination.Value);
                    }
                }
            }
        }

        private void CallRouteway()
        {
            if (!Session.GlobalVariables.LiangdaoXitong) return;
            if (this.WillArchitecture != null)
            {
                int foodCostPerDay;
                LinkNode node2;
                Routeway routeway;
                if (this.Kind == LegionKind.Offensive)
                {
                    if ((this.WillArchitecture.BelongedFaction != this.BelongedFaction) || (this.WillArchitecture.RecentlyAttacked > 0))
                    {
                        foodCostPerDay = this.FoodCostPerDay;
                        if (((this.PreferredRouteway == null) || (!this.PreferredRouteway.Building && (this.PreferredRouteway.LastActivePointIndex < 0))) || ((this.PreferredRouteway.LastPoint != null) && !this.PreferredRouteway.IsEnough(this.PreferredRouteway.LastPoint.ConsumptionRate, foodCostPerDay * 12)))
                        {
                            foreach (LinkNode node in this.WillArchitecture.AIAllLinkNodes.Values)
                            {
                                if (node.Level > 2)
                                {
                                    break;
                                }
                                if (((node.A.BelongedFaction == this.BelongedFaction) && (node.A.RecentlyAttacked <= 0)) && (node.A.Food >= (foodCostPerDay * 15)))
                                {
                                    node2 = null;
                                    if (node.A.AIAllLinkNodes.TryGetValue(this.WillArchitecture.ID, out node2))
                                    {
                                        routeway = node.A.GetRouteway(node2, true);
                                        if (((routeway != null) && (routeway.LastPoint != null) && (node.A.Fund >= (routeway.LastPoint.BuildFundCost * (2 + ((this.WillArchitecture.AreaCount >= 4) ? 1 : 0))))) && routeway.ByPassHostileArchitecture == null)
                                        {
                                            routeway.Building = true;
                                            this.PreferredRouteway = routeway;
                                            break;
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
                else if ((this.Kind == LegionKind.Defensive) && (this.WillArchitecture.BelongedFaction == this.BelongedFaction))
                {
                    foodCostPerDay = this.FoodCostPerDay;
                    if ((this.WillArchitecture.Food < (foodCostPerDay * 12)) && (((this.PreferredRouteway == null) || (!this.PreferredRouteway.Building && (this.PreferredRouteway.LastActivePointIndex < 0))) || ((this.PreferredRouteway.LastPoint != null) && !this.PreferredRouteway.IsEnough(this.PreferredRouteway.LastPoint.ConsumptionRate, foodCostPerDay * 12))))
                    {
                        foreach (LinkNode node in this.WillArchitecture.AIAllLinkNodes.Values)
                        {
                            if (node.Level > 2)
                            {
                                break;
                            }
                            if (((node.A.BelongedFaction == this.BelongedFaction) && (node.A.RecentlyAttacked <= 0)) && (node.A.Food >= (foodCostPerDay * 15)))
                            {
                                node2 = null;
                                if (node.A.AIAllLinkNodes.TryGetValue(this.WillArchitecture.ID, out node2))
                                {
                                    routeway = node.A.GetRouteway(node2, true);
                                    if ((routeway != null) && (routeway.LastPoint != null) && (node.A.Fund >= (routeway.LastPoint.BuildFundCost * 2)))
                                    {
                                        routeway.Building = true;
                                        this.PreferredRouteway = routeway;
                                        break;
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        public void DayEvent()
        {
            this.SupplyingRouteways.Clear();

            foreach (var troop in Troops.ToList())
            {
                troop.DayEvent();
            }
            Routeway maxCreditRouteway = this.GetMaxCreditRouteway();
            if (maxCreditRouteway != null)
            {
                this.PreferredRouteway = maxCreditRouteway;
            }
        }

        public void Disband()
        {
            this.PreferredRouteway = null;
            this.StartArchitecture = null;
            this.WillArchitecture = null;
            this.CoreTroop = null;

            foreach (var troop in Troops)
            {
                troop.BelongedLegion = null;
            }
            this.Troops.Clear();

            if (this.BelongedFaction != null)
            {
                foreach (Architecture architecture in this.BelongedFaction.Architectures)
                {
                    if (architecture.DefensiveLegion == this)
                    {
                        architecture.DefensiveLegion = null;
                    }
                }
                this.BelongedFaction.RemoveLegion(this);
            }
        }

        public int GetLegionHostileTroopFightingForceInView()
        {
            var list = new List<Troop>();

            int num = 0;
            foreach (var troop in Troops)
            {
                foreach (Troop troop2 in troop.GetHostileTroopsInView())
                {
                    if (!list.Contains(troop2))
                    {
                        list.Add(troop2);
                        num += troop2.FightingForce;
                    }
                }
            }
            return num;
        }

        public Architecture GetLegionTroopFactionStartArchitecture()
        {
            foreach (var troop in Troops)
            {
                var startingArchitecture = troop.StartingArchitecture;
                if (startingArchitecture != null && startingArchitecture.BelongedFaction == BelongedFaction)
                {
                    return startingArchitecture;
                }
            }
            return null;
        }

        public int GetLegionTroopFightingForce() => Troops.Sum(x => x.FightingForce);

        public Routeway GetMaxCreditRouteway()
        {
            int credit = 0;
            Routeway supplyingRouteway = null;
            foreach (SupplyingRoutewayPack pack in this.SupplyingRouteways)
            {
                if (pack.Credit > credit)
                {
                    credit = pack.Credit;
                    supplyingRouteway = pack.SupplyingRouteway;
                }
            }
            return supplyingRouteway;
        }

        public int GetMinTroopFoodCost()
        {
            if (Troops.Count <= 0) return 0;

            int foodCostPerDay = int.MaxValue;
            foreach (var troop in Troops)
            {
                foodCostPerDay = Math.Min(troop.FoodCostPerDay, foodCostPerDay);
            }
            return foodCostPerDay;
        }

        public Troop GetWillClosestTroop()
        {
            if (Troops.Count == 1) return Troops[0];

            double maxValue = double.MaxValue;
            Troop troop = null;
            foreach (var troop2 in Troops)
            {
                double distance = Session.Current.Scenario.GetDistance(troop2.Position, WillArchitecture.ArchitectureArea);
                if (distance < maxValue)
                {
                    maxValue = distance;
                    troop = troop2;
                }
            }
            return troop;
        }

        public bool HasMovingTroopStartFromArchitecture(Architecture start)
        {
            foreach (var troop in Troops)
            {
                if (troop.StartingArchitecture == start && !troop.IsBaseViewingArchitecture(troop.WillArchitecture))
                {
                    return true;
                }
            }
            return false;
        }

        public bool HasTroop(Troop troop)
        {
            return Troops.Contains(troop);
        }

        public void RemoveTroop(Troop troop)
        {
            troop.BelongedLegion = null;
            Troops.Remove(troop);
        }

        public void ResetCoreTroop()
        {
            if (Troops.Count == 0) return;

            var troops = Troops.ToList();
            troops.Sort((a, b) => b.Weighing.CompareTo(a.Weighing));

            CoreTroop = troops[0];
        }

        public void SetInformationPosition()
        {
            var orientations = new List<Point>();

            foreach (Troop troop in Troops)
            {
                orientations.Add(troop.Position);
            }

            InformationDestination = Session.Current.Scenario.GetClosestPosition(WillArchitecture.ArchitectureArea.Area, orientations);
        }

        private static int GetTroopAIExecutionPriority(Troop troop)
        {
            if (troop == null || troop.Army?.Kind == null) return 3;
            if (troop.IsTransport) return 4;
            if (troop.IsEngineerUnit && !troop.IsDeployedEngineer) return 3;
            if (troop.Army.Kind.Type == MilitaryType.SiegeEquipment)
            {
                return troop.Army.KindID == 30 ? 0 : 2;
            }
            if (troop.Army.Kind.Type == MilitaryType.Crossbow || (troop.OffenceRadius >= 2 && !troop.ContactOffence))
            {
                return 1;
            }
            return 0;
        }

        public void TroopAI()
        {
            TakenPositions.Clear();

            // 让步/骑/冲车等前排主力先推进占格，弓弩/远程其次，未展开的工兵营最后跟进，确保工兵营稳居主力之后
            var ordered = Troops.ToList();
            ordered.Sort((a, b) => GetTroopAIExecutionPriority(a).CompareTo(GetTroopAIExecutionPriority(b)));

            foreach (var troop in ordered)
            {
                troop.AI();
            }
        }

        public int FoodCostPerDay => Troops.Sum(x => x.FoodCostPerDay);

        public bool HasCuttingRoutewayTroop => Troops.Any(x => x.CutRoutewayDays > 0);

        public bool HasTroopViewingWillArchitecture => Troops.Any(x => x.IsBaseViewingArchitecture(WillArchitecture));

        public bool HasTroopWillArchitectureIsWillArchitecture => Troops.Any(x => x.WillArchitecture == WillArchitecture);

        public int ArmyScale => Troops.Sum(x => x.Army.Scales);
        
        [DataMember]
        public LegionKind Kind { get; set; }
    }
}