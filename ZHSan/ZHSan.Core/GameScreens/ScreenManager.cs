using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using GameGlobal;
using GameObjects;
using Microsoft.Xna.Framework;
using PluginInterface;
using GameObjects.ArchitectureDetail;
using GameObjects.FactionDetail;
using GameObjects.TroopDetail;
using GameObjects.SectionDetail;
using GameObjects.PersonDetail;
using GameManager;
using GameEnums;

namespace WorldOfTheThreeKingdoms.GameScreens

{
    public class ScreenManager
    {
        public Troop CreatingTroop;
        public Architecture CurrentArchitecture;
        public ArchitectureWorkKind CurrentArchitectureWorkKind;
        public Faction CurrentFaction;
        public GameObject CurrentGameObject;
        public List<Person> CurrentGameObjects;
        public Military CurrentMilitary;
        public int CurrentNumber;
        public int Currentzijin;
        public Person CurrentPerson;
        public List<Person> CurrentPersons;
        public List<Military> CurrentMilitaries; 
        public Routeway CurrentRouteway;
        public Troop CurrentTroop;

        private DiplomaticRelation CurrentDiplomaticRelation;
        
        private FrameFunction lastFrameFunction;

        public ScreenManager()
        {
        }

        private void FrameFunction_Architecture_Afterxuanzemeinv() // 纳妃
        {
            this.CurrentPerson = Session.MainGame.mainGameScreen.Plugins.TabListPlugin.SelectedItem as Person;
            if (this.CurrentPerson != null)
            {
                Person tookSpouse = Session.Current.Scenario.CurrentFaction.Leader.XuanZeMeiNv(this.CurrentPerson);

                String msgKey;
                if (this.CurrentPerson.Hates(Session.Current.Scenario.CurrentFaction.Leader))
                {
                    msgKey = "nafeiHate";
                }
                else
                {
                    msgKey = "nafei";
                }
                Session.MainGame.mainGameScreen.xianshishijiantupian(this.CurrentPerson, (Session.Current.Scenario.CurrentFaction.Leader).Name, TextMessageKind.TakePrincess, msgKey, "nafei.jpg", "nafei", true);

                if (tookSpouse != null)
                {
                    Session.MainGame.mainGameScreen.PersonBeiDuoqi(tookSpouse, this.CurrentArchitecture.BelongedFaction);
                }
            }
        }

        private void FrameFunction_Architecture_chongxingmeinv() // 宠幸
        {
            this.CurrentPerson = Session.MainGame.mainGameScreen.Plugins.TabListPlugin.SelectedItem as Person;
            if (this.CurrentPerson != null)
            {
                Session.Current.Scenario.CurrentFaction.Leader.GoForHouGong(this.CurrentPerson);
                String msgKey;
                TextMessageKind msgKind;
                if (this.CurrentPerson.Hates(Session.Current.Scenario.CurrentFaction.Leader))
                {
                    msgKey = "chongxingHate";
                    msgKind = TextMessageKind.HougongHate;
                }
                else
                {
                    msgKey = "chongxing";
                    msgKind = TextMessageKind.Hougong;
                }
                Session.MainGame.mainGameScreen.xianshishijiantupian(this.CurrentPerson, Session.Current.Scenario.CurrentFaction.Leader.Name, 
                    msgKind, msgKey, this.CurrentPerson.ID.ToString(), "hougong", true);
                //this.mainGameScreen.DateGo(1);
            }
        }

        // 解散编队
        private void FrameFunction_Architecture_AfterGetBeDisbandedMilitaries()
        {
            // 先 ToList，避免在遍历 Militaries 时移除元素导致集合修改异常
            var militaries = CurrentArchitecture.Militaries.Where(x => x.Selected).ToList();

            foreach (var military in militaries)
            {
                CurrentArchitecture.DisbandMilitary(military);
            }
        }

        // 合并
        private void FrameFunction_Architecture_AfterGetBeMergedMilitaries()
        {
            if (CurrentArchitecture == null || CurrentMilitary == null) return;

            var militaries = CurrentArchitecture.GetBeMergedMilitaryList(CurrentMilitary).Where(x => x.Selected).ToList();

            foreach (var military in militaries)
            {
                // 超出编制上限的部分回归人口
                int overflow = military.Quantity + CurrentMilitary.Quantity - CurrentMilitary.Kind.MaxScale;
                if (overflow > 0)
                {
                    CurrentArchitecture.IncreasePopulation(overflow);
                    CurrentArchitecture.IncreaseMilitaryPopulation(overflow);
                }

                int leaderExperience = military.LeaderID == CurrentMilitary.LeaderID ? military.LeaderExperience : 0;
                CurrentMilitary.IncreaseQuantity(military.Quantity, military.Morale, military.Combativity, military.Experience, leaderExperience);

                CurrentArchitecture.RemoveMilitary(military);
                CurrentArchitecture.BelongedFaction.RemoveMilitary(military);
                Session.Current.Scenario.Militaries.Remove(military.ID);
            }
        }

        #region 宝物

        /// <summary>
        /// 没收宝物
        /// </summary>
        private void FrameFunction_Architecture_AfterGetConfiscateTreasure()
        {
            this.CurrentGameObject = Session.MainGame.mainGameScreen.Plugins.TabListPlugin.SelectedItem as GameObject;
            if (this.CurrentGameObject != null)
            {
                Treasure currentGameObject = this.CurrentGameObject as Treasure;
                if (currentGameObject.BelongedPerson != null)
                {
                    currentGameObject.BelongedPerson.ConfiscatedTreasure(currentGameObject);
                    this.CurrentArchitecture.BelongedFaction.Leader.ReceiveTreasure(currentGameObject);
                }
            }
        }

        /// <summary>
        /// 授予宝物-选择宝物
        /// </summary>
        private void FrameFunction_Architecture_AfterGetAwardTreasure()
        {
            this.CurrentGameObject = Session.MainGame.mainGameScreen.Plugins.TabListPlugin.SelectedItem as GameObject;
            if (this.CurrentGameObject != null)
            {
                Treasure currentGameObject = this.CurrentGameObject as Treasure;
                if (currentGameObject.BelongedPerson != null)
                {
                    Session.MainGame.mainGameScreen.ShowTabListInFrame(UndoneWorkKind.Frame, FrameKind.Person, FrameFunction.GetAwardTreasurePerson, false, true, true, false, CurrentArchitecture.BelongedFaction.GetPersonsInArchitectureExceptLeader(), null, "", "");
                }
            }
        }

        /// <summary>
        /// 授予宝物-选择人物
        /// </summary>
        private void FrameFunction_Architecture_AfterGetAwardTreasurePerson()
        {
            this.CurrentPerson = Session.MainGame.mainGameScreen.Plugins.TabListPlugin.SelectedItem as Person;
            if (this.CurrentPerson != null)
            {
                Treasure currentGameObject = this.CurrentGameObject as Treasure;
                if (currentGameObject.BelongedPerson != null)
                {
                    this.CurrentArchitecture.BelongedFaction.Leader.LoseTreasure(currentGameObject);
                    this.CurrentPerson.AwardedTreasure(currentGameObject);
                }
            }
        }

        /// <summary>
        /// 出售宝物
        /// </summary>
        private void FrameFunction_Architecture_AfterGetSellTreasure()
        {
            var treasures = CurrentArchitecture.GetTreasureListOfLeader().Where(x => x.Selected);
            
            foreach (var treasure in treasures)
            {
                CurrentArchitecture.BelongedFaction.Leader.LoseTreasure(treasure);
                Session.Current.Scenario.Treasures.Remove(treasure.ID);
                CurrentArchitecture.IncreaseFund(treasure.Worth * 1000);
            }
        }

        #endregion

        /// <summary>
        /// 说服
        /// </summary>
        private void FrameFunction_Architecture_AfterGetConvinceDestinationPerson()
        {
            var targetPerson = CurrentArchitecture.GetConvinceDestinationPersons(CurrentArchitecture.BelongedFaction).FirstOrDefault(x => x.Selected);

            if (targetPerson != null)
            {
                foreach (var person in CurrentPersons)
                {
                    person.GoForConvince(targetPerson);
                }
                Session.MainGame.mainGameScreen.PlayNormalSound("Content/Sound/Tactics/Outside");
            }
        }

        /// <summary>
        /// 说服
        /// </summary>
        private void FrameFunction_Architecture_AfterGetConvinceSourcePerson()
        {
            var persons = CurrentArchitecture.GetPersonsExcludeNvGuan().Where(x => x.Selected).ToList();

            if (persons.Count > 0)
            {
                CurrentPersons = persons;
                Session.MainGame.mainGameScreen.PushUndoneWork(new UndoneWorkItem(UndoneWorkKind.Selecting, SelectingUndoneWorkKind.ConvincePersonPosition));
            }
        }

        /// <summary>
        /// 破坏
        /// </summary>
        private void FrameFunction_Architecture_AfterGetDestroyPerson()
        {
            var persons = CurrentArchitecture.MovablePersons.Where(x => x.Selected).ToList();
            if (persons.Count > 0)
            {
                CurrentPersons = persons;
                Session.MainGame.mainGameScreen.PushUndoneWork(new UndoneWorkItem(UndoneWorkKind.Selecting, SelectingUndoneWorkKind.DestroyPosition));
            }
        }

        /// <summary>
        /// 建设设施
        /// </summary>
        private void FrameFunction_Architecture_AfterGetFacilityToBuild()
        {
            var facilityLevel = CurrentArchitecture.GetBuildableFacilities().FirstOrDefault(x => x.Selected);

            if (facilityLevel != null)
            {
                CurrentArchitecture.BeginToBuildAFacility(facilityLevel);
            }
        }

        /// <summary>
        /// 拆除设施
        /// </summary>
        private void FrameFunction_Architecture_AfterGetFacilityToDemolish()
        {
            var facilityToRemove = CurrentArchitecture.Facilities.Where(x => x.Selected).ToList();

            CurrentArchitecture.DemolishFacility(facilityToRemove);
        }

        /// <summary>
        /// 对选定的势力开展一种外交。需要派人的弹出外交人员列表，不需要的直接执行
        /// </summary>
        /// <param name="deal">谈判谈成的条款，只有Negotiate用到</param>
        public void StartDiplomacy(DiplomacyKind kind, DiplomaticRelation relation, DiplomacyDeal deal = null)
        {
            switch (kind)
            {
                case DiplomacyKind.Negotiate:
                    // 政治最高的主使带着条款去交割，其余随行
                    Person lead = deal.LeadEnvoy;
                    if (lead != null && lead.GoToNegotiation(deal, true))
                    {
                        var envoys = new List<Person> { lead };
                        foreach (var envoy in deal.Envoys)
                        {
                            if (envoy != lead && envoy.GoToNegotiation(deal, false))
                            {
                                envoys.Add(envoy);
                            }
                        }
                        Session.MainGame.mainGameScreen.ShowDiplomacyDepart(envoys, "NegotiationDepart");
                    }
                    break;

                case DiplomacyKind.Enhance:
                    CurrentDiplomaticRelation = relation;
                    Session.MainGame.mainGameScreen.ShowTabListInFrame(UndoneWorkKind.Frame, FrameKind.Person, FrameFunction.GetEnhanceDiplomaticRelationPerson, true, true, true, true, CurrentArchitecture.GetPersonsExcludeNvGuan(), null, "外交人员", "Ability");
                    break;

                case DiplomacyKind.Ally:
                    CurrentDiplomaticRelation = relation;
                    //this.CurrentDiplomaticRelation.Relation = 301;
                    //this.mainGameScreen.xianshishijiantupian(this.CurrentArchitecture.BelongedFaction.Leader, this.CurrentArchitecture.BelongedFaction.Leader.Name, "AllyDiplomaticRelation", "AllyDiplomaticRelation.jpg", "AllyDiplomaticRelation", this.CurrentDiplomaticRelation.FactionName, true);
                    Session.MainGame.mainGameScreen.ShowTabListInFrame(UndoneWorkKind.Frame, FrameKind.Person, FrameFunction.GetAllyDiplomaticRelationPerson, true, true, true, true, CurrentArchitecture.Persons, null, "外交人员", "Ability");
                    break;

                case DiplomacyKind.Truce:
                    CurrentDiplomaticRelation = relation;
                    Session.MainGame.mainGameScreen.ShowTabListInFrame(UndoneWorkKind.Frame, FrameKind.Person, FrameFunction.GetTruceDiplomaticRelationPerson, true, true, true, true, CurrentArchitecture.GetPersonsExcludeNvGuan(), null, "外交人员", "Ability");
                    break;

                case DiplomacyKind.QuanXiang:
                    CurrentDiplomaticRelation = relation;
                    // 外交面板已经选好了使者，不用再选一次
                    if (deal?.LeadEnvoy != null)
                    {
                        this.SendQuanXiangEnvoy(deal.LeadEnvoy);
                        break;
                    }
                    Session.MainGame.mainGameScreen.ShowTabListInFrame(UndoneWorkKind.Frame, FrameKind.Person, FrameFunction.GetQuanXiangDiplomaticRelationPerson, false, true, true, false, CurrentArchitecture.GetPersonsExcludeNvGuan(), null, "外交人员", "Ability");
                    break;

                case DiplomacyKind.Reset:
                    var factionName = CurrentArchitecture.BelongedFaction.ID == relation.RelationFaction1ID ? relation.RelationFaction2String : relation.RelationFaction1String;

                    Session.MainGame.mainGameScreen.xianshishijiantupian(Session.Current.Scenario.NeutralPerson, CurrentArchitecture.BelongedFaction.Leader.Name, "ResetDiplomaticRelation", "ResetDiplomaticRelation.jpg", "ResetDiplomaticRelation", factionName, true);
                    DiplomacyEvaluator.BreakAlliance(CurrentArchitecture.BelongedFaction, relation);
                    break;

                case DiplomacyKind.Denounce:
                    if (CurrentArchitecture.Fund >= DiplomacyEvaluator.DenounceFee)
                    {
                        var toEncircle = relation.RelationFaction1 == CurrentArchitecture.BelongedFaction ? relation.RelationFaction2 : relation.RelationFaction1;
                        CurrentArchitecture.BelongedFaction.Encircle(CurrentArchitecture, toEncircle);
                    }
                    break;

                case DiplomacyKind.DeclareWar:
                    DiplomacyTreatyHelper.ExecuteDeclareWar(CurrentArchitecture.BelongedFaction, relation);
                    break;

                case DiplomacyKind.CancelTrade:
                    DiplomacyTreatyHelper.ExecuteCancelTrade(CurrentArchitecture.BelongedFaction, relation);
                    break;

                case DiplomacyKind.CancelNonAggression:
                    DiplomacyTreatyHelper.ExecuteCancelNonAggression(CurrentArchitecture.BelongedFaction, relation);
                    break;

                case DiplomacyKind.CancelPassage:
                    DiplomacyTreatyHelper.ExecuteCancelPassage(CurrentArchitecture.BelongedFaction, relation);
                    break;

                case DiplomacyKind.ConferTitle:
                    DiplomacyTreatyHelper.ExecuteConferTitle(CurrentArchitecture, relation);
                    break;

                case DiplomacyKind.PayHomage:
                    DiplomacyTreatyHelper.ExecutePayHomage(CurrentArchitecture, relation);
                    break;

                case DiplomacyKind.CancelVassal:
                    DiplomacyTreatyHelper.ExecuteCancelVassal(CurrentArchitecture.BelongedFaction, relation);
                    break;
            }
        }

        private void FrameFunction_Architecture_AfterGetFriendlyDiplomaticRelation()
        {
            var diplomaticRelations = CurrentArchitecture.GetResetDiplomaticRelationList().Where(x => x.Selected);

            foreach (var relation in diplomaticRelations)
            {
                StartDiplomacy(DiplomacyKind.Reset, relation);
            }
        }

        private void FrameFunction_Architecture_AfterGetEnhanceDiplomaticRelation()
        {
            var diplomaticRelation = CurrentArchitecture.GetEnhanceDiplomaticRelationList().FirstOrDefault(x => x.Selected);

            if (diplomaticRelation != null)
            {
                StartDiplomacy(DiplomacyKind.Enhance, diplomaticRelation);
            }
        }

        private void FrameFunction_Architecture_AfterGetTruceDiplomaticRelation()
        {
            var diplomaticRelation = CurrentArchitecture.GetTruceDiplomaticRelationList().FirstOrDefault(x => x.Selected);

            if (diplomaticRelation != null)
            {
                StartDiplomacy(DiplomacyKind.Truce, diplomaticRelation);
            }
        }

        private void FrameFunction_Architecture_AfterGetQuanXiangDiplomaticRelation()
        {
            var diplomaticRelation = CurrentArchitecture.GetQuanXiangDiplomaticRelationList().FirstOrDefault(x => x.Selected);

            if (diplomaticRelation != null)
            {
                StartDiplomacy(DiplomacyKind.QuanXiang, diplomaticRelation);
            }
        }

        private void FrameFunction_Architecture_AfterGetQuanXiangDiplomaticRelationPerson() //劝降
        {
            var person = CurrentArchitecture.GetDiplomaticPersons().FirstOrDefault(x => x.Selected);

            if (person != null)
            {
                this.SendQuanXiangEnvoy(person);
            }
        }

        private void SendQuanXiangEnvoy(Person person)
        {
            if (CurrentArchitecture.Fund >= DiplomacyEvaluator.PersuadeFee && person.GoToQuanXiangDiplomatic(CurrentDiplomaticRelation))
            {
                CurrentArchitecture.Fund -= DiplomacyEvaluator.PersuadeFee;
                Session.MainGame.mainGameScreen.ShowDiplomacyDepart([person], "QuanXiangDiplomacyDepart");
            }
        }

        private void FrameFunction_Architecture_AfterGetAllyDiplomaticRelation()
        {
            var diplomaticRelation = CurrentArchitecture.GetAllyDiplomaticRelationList().FirstOrDefault(x => x.Selected);

            if (diplomaticRelation != null)
            {
                StartDiplomacy(DiplomacyKind.Ally, diplomaticRelation);
            }
        }

        private void FrameFunction_Architecture_AfterGetEnhanceDiplomaticRelationPerson() //亲善
        {
            var persons = CurrentArchitecture.GetDiplomaticPersons().Where(x => x.Selected);

            var envoys = new List<Person>();

            foreach (var diplomaticperson in persons)
            {
                if (CurrentArchitecture.Fund >= 10000 && diplomaticperson.GoToDiplomatic(CurrentDiplomaticRelation))
                {
                    CurrentArchitecture.Fund -= 10000;
                    envoys.Add(diplomaticperson);
                }
            }
            Session.MainGame.mainGameScreen.ShowDiplomacyDepart(envoys, "EnhanceDiplomacyDepart");
        }

        private void FrameFunction_Architecture_AfterGetTruceDiplomaticRelationPerson()
        {
            var persons = CurrentArchitecture.GetDiplomaticPersons().Where(x => x.Selected);

            var envoys = new List<Person>();

            foreach (var diplomaticperson in persons)
            {
                if (CurrentArchitecture.Fund >= 50000 && diplomaticperson.GoToTruceDiplomatic(CurrentDiplomaticRelation))
                {
                    CurrentArchitecture.Fund -= 50000;
                    envoys.Add(diplomaticperson);
                }
            }
            Session.MainGame.mainGameScreen.ShowDiplomacyDepart(envoys, "TruceDiplomacyDepart");
        }

        private void FrameFunction_Architecture_AfterGetAllyDiplomaticRelationPerson()
        {
            var persons = CurrentArchitecture.GetDiplomaticPersons().Where(x => x.Selected);

            var envoys = new List<Person>();

            foreach (var diplomaticperson in persons)
            {
                if (CurrentArchitecture.Fund >= 20000 && diplomaticperson.GoToAllyDiplomatic(CurrentDiplomaticRelation))
                {
                    CurrentArchitecture.Fund -= 20000;
                    envoys.Add(diplomaticperson);
                }
            }
            Session.MainGame.mainGameScreen.ShowDiplomacyDepart(envoys, "AllyDiplomacyDepart");
        }

        private void FrameFunction_Architecture_AfterGetDenounceDiplomaticRelation()
        {
            var diplomaticRelations = CurrentArchitecture.GetDenounceDiplomaticRelationList().Where(x => x.Selected);

            foreach (var relation in diplomaticRelations)
            {
                StartDiplomacy(DiplomacyKind.Denounce, relation);
            }
        }

        private void FrameFunction_Architecture_AfterGetGossipPerson()
        {
            var persons = CurrentArchitecture.MovablePersons.Where(x => x.Selected).ToList();
            if (persons.Count > 0)
            {
                CurrentPersons = persons;
                Session.MainGame.mainGameScreen.PushUndoneWork(new UndoneWorkItem(UndoneWorkKind.Selecting, SelectingUndoneWorkKind.GossipPosition));
            }
        }

        private void FrameFunction_Architecture_AfterGetJailBreakPerson()
        {
            var persons = CurrentArchitecture.MovablePersons.Where(x => x.Selected).ToList();
            if (persons.Count > 0)
            {
                CurrentPersons = persons;
                Session.MainGame.mainGameScreen.PushUndoneWork(new UndoneWorkItem(UndoneWorkKind.Selecting, SelectingUndoneWorkKind.JailBreakPosition));
            }
        }

        private void FrameFunction_Architecture_AfterGetAssassinatePerson()
        {
            var persons = CurrentArchitecture.Persons.Where(x => x.Selected).ToList();
            if (persons.Count > 0)
            {
                CurrentPersons = persons;
                Session.MainGame.mainGameScreen.PushUndoneWork(new UndoneWorkItem(UndoneWorkKind.Selecting, SelectingUndoneWorkKind.AssassinatePosition));
            }
        }

        /// <summary>
        /// 暗杀
        /// </summary>
        private void FrameFunction_Architecture_AfterGetAssassinatePersonTarget()
        {
            var faction = CurrentPersons[0].BelongedFaction;
            var targetPerson = CurrentArchitecture.AssassinatablePersons(faction).FirstOrDefault(x => x.Selected);

            if (targetPerson != null)
            {
                foreach (var person in CurrentPersons)
                {
                    person.GoForAssassinate(targetPerson);
                }
                Session.MainGame.mainGameScreen.PlayNormalSound("Content/Sound/Tactics/Outside");
            }
        }

        private void FrameFunction_Architecture_AfterGetInformationToStop()
        {
            var informations = CurrentArchitecture.Informations.Where(x => x.Selected).ToList();

            foreach (var information in informations)
            {
                information.Purify();
                CurrentArchitecture.RemoveInformation(information);
                Session.Current.Scenario.Informations.Remove(information.ID);
            }
        }

        private void FrameFunction_Architecture_AfterGetOfficerType()
        {
            var generatorType = CurrentArchitecture.AvailGeneratorTypeList().Where(x => x.Selected).FirstOrDefault();
            if (generatorType != null)
            {
                //this.CurrentGameObject = Session.Current.Scenario.GameCommonData.PlayerGeneratorTypes.GetSelectedList()[0] as PersonGeneratorType;
                
                CurrentArchitecture.DoZhaoXian(generatorType);
                //this.CurrentArchitecture.DecreaseFund(preferredType.CostFund);
            }
        }

        private void FrameFunction_Architecture_AfterGetInformationKind()
        {
            Session.MainGame.mainGameScreen.ShowTabListInFrame(UndoneWorkKind.Frame, FrameKind.Work, FrameFunction.GetInformationPerson, false, true, true, false, CurrentArchitecture.MovablePersons, null, "情报", "情报");
        }

        /// <summary>
        /// 情报
        /// </summary>
        private void FrameFunction_Architecture_AfterGetInformationPerson()
        {
            var person = CurrentArchitecture.MovablePersons.FirstOrDefault(x => x.Selected);
            if (person != null)
            {
                CurrentPerson = person;

                var informationKind = Session.Current.Scenario.GameCommonData.AllInformationKinds.Values.FirstOrDefault(x => x.Selected);
                CurrentPerson.InformationKindID = informationKind?.ID ?? -1;
                Session.MainGame.mainGameScreen.PushUndoneWork(new UndoneWorkItem(UndoneWorkKind.Selecting, SelectingUndoneWorkKind.InformationPosition));
            }
        }

        private void FrameFunction_Architecture_AfterGetInstigatePerson()
        {
            var persons = CurrentArchitecture.MovablePersons.Where(x => x.Selected).ToList();
            if (persons.Count > 0)
            {
                CurrentPersons = persons;
                Session.MainGame.mainGameScreen.PushUndoneWork(new UndoneWorkItem(UndoneWorkKind.Selecting, SelectingUndoneWorkKind.InstigatePosition));
            }
        }

        private void FrameFunction_Architecture_AfterGetLevelUpMilitaryKind()
        {
            if (CurrentArchitecture != null)
            {
                var militaryKind = CurrentArchitecture.GetUpgradableMilitaryKinds(CurrentMilitary).FirstOrDefault(x => x.Selected);

                if (militaryKind != null)
                {
                    CurrentArchitecture.LevelUpMilitary(CurrentMilitary, militaryKind);
                }
            }
        }

        private void FrameFunction_Architecture_AfterGetLevelUpMilitaries()
        {
            if (CurrentArchitecture == null) return;

            var military = CurrentArchitecture.GetLevelUpMilitaryList().FirstOrDefault(x => x.Selected);

            if (military != null)
            {
                CurrentMilitary = military;
                Session.MainGame.mainGameScreen.ShowTabListInFrame(UndoneWorkKind.Frame, FrameKind.MilitaryKind, FrameFunction.GetLevelUpMiliaryKind, true, true, true, false, CurrentArchitecture.GetUpgradableMilitaryKinds(CurrentMilitary), null, "编队升级", "编队升级");
            }
        }

        private void FrameFunction_Architecture_AfterGetMergeMilitary()
        {
            var military = CurrentArchitecture.GetMergeMilitaryList().FirstOrDefault(x => x.Selected);

            if (military != null)
            {
                CurrentMilitary = military;
                Session.MainGame.mainGameScreen.ShowTabListInFrame(UndoneWorkKind.Frame, FrameKind.Military, FrameFunction.GetBeMergedMilitaries, false, true, true, false, CurrentArchitecture.GetBeMergedMilitaryList(CurrentMilitary), null, "选择编队", "");
            }
        }

        private void FrameFunction_Architecture_AfterSelectMarryablePerson()
        {
            var person = Session.MainGame.mainGameScreen.Plugins.TabListPlugin.SelectedItem as Person;
            if (person != null)
            {
                person.Selected = false;
                var candidates = person.MakeMarryable();
                if (candidates.Count > 0)
                {
                    CurrentPerson = person;
                    Session.MainGame.mainGameScreen.ShowTabListInFrame(UndoneWorkKind.Frame, FrameKind.Person, FrameFunction.SelectMarryTo, false, true, true, false, candidates, null, "选择对象", "");
                }
            }
        }

        private void FrameFunction_Architecture_AfterSelectMarryablePerson2()
        {
            var person = Session.MainGame.mainGameScreen.Plugins.TabListPlugin.SelectedItem as Person;
            if (person != null)
            {
                person.Selected = false;
                var candidates = person.MakeMarryable2();
                if (candidates.Count > 0)
                {
                    CurrentPerson = person;
                    Session.MainGame.mainGameScreen.ShowTabListInFrame(UndoneWorkKind.Frame, FrameKind.Person, FrameFunction.SelectMarryTo, false, true, true, false, candidates, null, "选择纳妾对象", "");
                }
            }
        }
        private void FrameFunction_Architecture_AfterSelectMarryTo()
        {
            var marryPerson = Session.MainGame.mainGameScreen.Plugins.TabListPlugin.SelectedItem as Person;
            if (CurrentPerson != null && marryPerson != null && CurrentPerson != marryPerson)
            {
                marryPerson.Selected = false;
                CurrentPerson.Marry(marryPerson, CurrentArchitecture.BelongedFaction.Leader);
            }
            CurrentPerson = null;
            ClearSelected();
        }

        private void FrameFunction_Architecture_AfterSelectTrainableChildren()
        {
            var childrens = CurrentArchitecture.BelongedFaction.GetChildrens().Where(x => x.Selected).ToList();
            if (childrens != null && childrens.Count >= 1)
            {
                CurrentPersons = childrens;
                Session.MainGame.mainGameScreen.ShowTabListInFrame(UndoneWorkKind.Frame, FrameKind.TrainPolicy, FrameFunction.SelectTrainPolicy, false, true, true, false, Session.Current.Scenario.GameCommonData.AllTrainPolicies.Values, null, "选择培育方针", "");
            }
            ClearSelected();
        }

        private void FrameFunction_Architecture_AfterSelectTrainPolicy()
        {
            var trainPolicy = Session.Current.Scenario.GameCommonData.AllTrainPolicies.Values.FirstOrDefault(x => x.Selected);

            if (trainPolicy != null)
            {
                foreach (var person in CurrentPersons)
                {
                    person.TrainPolicy = trainPolicy;
                }
            }
            ClearSelected();
        }

        private void ClearSelected()
        {
            if (CurrentArchitecture == null) return;
            foreach (var person in CurrentArchitecture.Persons)
            {
                person.Selected = false;
            }
            foreach (var captive in CurrentArchitecture.Captives)
            {
                if (captive.CaptivePerson != null)
                {
                    captive.CaptivePerson.Selected = false;
                }
            }
        }

        private void FrameFunction_Architecture_AfterGetNewCapital()
        {
            var architecture = CurrentArchitecture.GetChangeCapitalArchitectureList().FirstOrDefault(x => x.Selected);

            if (architecture != null)
            {
                CurrentArchitecture.DecreaseFund(CurrentArchitecture.ChangeCapitalCost);
                CurrentArchitecture.BelongedFaction.ChangeCapital(architecture);
            }
        }

        private void FrameFunction_Architecture_AfterGetNewMilitaryKind()
        {
            var militaryKind = CurrentArchitecture?.GetNewMilitaryKinds().Values.FirstOrDefault(x => x.Selected);

            if (militaryKind != null)
            {
                CurrentArchitecture.CreateMilitary(militaryKind);
            }
        }

        private void FrameFunction_Architecture_AfterGetOneArchitecture()
        {
            if (CurrentArchitecture == null) return;

            var architecture = CurrentArchitecture.GetTransferArchitectureList().FirstOrDefault(x => x.Selected);

            if (architecture != null)
            {
                foreach (Person person in CurrentGameObjects)
                {
                    person.MoveToArchitecture(architecture);
                    //this.CurrentArchitecture.RemovePerson(person);
                }
            }
        }

        /// <summary>
        /// 移动俘虏
        /// </summary>
        /// <param name="architecture"></param>
        public void FrameFunction_Architecture_AfterGetMoveCaptiveArchitectureBySelecting(Architecture architecture)
        {
            if (architecture != null && CurrentPersons.Count > 0)
            {
                foreach (var person in CurrentPersons)
                {
                    person.RelocateToArchitecture(architecture);
                }
                Session.MainGame.mainGameScreen.PlayNormalSound("Content/Sound/Tactics/Outside");
            }
        }

        public void FrameFunction_Architecture_AfterGetTransferMilitaryArchitectureBySelecting() //运输编队
        {
            if (CurrentArchitecture != null && CurrentMilitaries.Count > 0)
            {
                var architectures = CurrentArchitecture.BelongedFaction.ArchitecturesExcluding(CurrentArchitecture);
                var targetArchitecture = architectures.FirstOrDefault(x => x.Selected);

                if (targetArchitecture != null)
                {
                    double distance = (double)Session.Current.Scenario.GetDistance(this.CurrentArchitecture.ArchitectureArea, targetArchitecture.ArchitectureArea);
                    var failReasons = new List<string>();

                    foreach (Military military in this.CurrentMilitaries)
                    {
                        int fundCost = Math.Max(0, (int)(military.TransferFundCost(distance) * (1 - this.CurrentArchitecture.TroopTransportFundRate)));
                        int foodCost = Math.Max(0, (int)(military.TransferFoodCost(distance) * (1 - this.CurrentArchitecture.TroopTransportFoodRate)));
                        int arrivingDays = Math.Max(1, (int)(military.TransferDays(distance) * (1 - this.CurrentArchitecture.TroopTransportDayRate)));

                        string failReason = null;
                        if (this.CurrentArchitecture.IsSurrounded())
                        {
                            failReason = this.CurrentArchitecture.Name + "被包围，无法运兵";
                        }
                        else if (targetArchitecture.IsSurrounded())
                        {
                            failReason = targetArchitecture.Name + "被包围，无法运兵";
                        }
                        else if (this.CurrentArchitecture.Fund < fundCost)
                        {
                            failReason = military.Name + "：资金不足，需要" + fundCost + "，现有" + this.CurrentArchitecture.Fund;
                        }
                        else if (this.CurrentArchitecture.Food < foodCost)
                        {
                            failReason = military.Name + "：粮草不足，需要" + foodCost + "，现有" + this.CurrentArchitecture.Food;
                        }

                        if (failReason != null)
                        {
                            if (!failReasons.Contains(failReason))
                            {
                                failReasons.Add(failReason);
                            }
                        }
                        else
                        {
                            this.CurrentArchitecture.DecreaseFund(fundCost);
                            this.CurrentArchitecture.DecreaseFood(foodCost);
                            military.BelongedFaction = this.CurrentArchitecture.BelongedFaction;
                            military.StartingArchitecture = this.CurrentArchitecture;
                            military.TargetArchitecture = targetArchitecture;
                            military.ArrivingDays = arrivingDays;
                            this.CurrentArchitecture.RemoveMilitary(military);
                            this.CurrentArchitecture.BelongedFaction.TransferingMilitaries.Add(military);
                            Session.MainGame.mainGameScreen.PlayNormalSound("Content/Sound/Tactics/Outside");//移至此处防止运输失败有声音
                        }
                    }

                    if (failReasons.Count > 0)
                    {
                        Session.MainGame.mainGameScreen.Plugins.PersonBubblePlugin.AddPersonText(this.CurrentArchitecture.BelongedFaction.Leader, this.CurrentArchitecture.Position, "运兵失败：" + string.Join("；", failReasons));
                    }
                }
                //Session.MainGame.mainGameScreen.PlayNormalSound("Content/Sound/Tactics/Outside");
            }
        }

        public void FrameFunction_Architecture_AfterGetOneArchitectureBySelecting(Architecture architecture)
        {
            if (architecture != null && CurrentPersons.Count>0)
            {
                foreach (var person in CurrentPersons)
                {
                    person.MoveToArchitecture(architecture);                    
                }
                Session.MainGame.mainGameScreen.PlayNormalSound("Content/Sound/Tactics/Outside");
            }            
        }

        // 补充
        private void FrameFunction_Architecture_AfterGetRecruitmentMilitary() 
        {
            var military = CurrentArchitecture.GetRecruitmentMilitaryList().FirstOrDefault(x => x.Selected);
            if (military != null)
            {
                CurrentMilitary = military;
                Session.MainGame.mainGameScreen.ShowTabListInFrame(UndoneWorkKind.Frame, FrameKind.Work, FrameFunction.GetRecruitmentPerson, false, true, true, false, CurrentArchitecture.GetPersonsExcludeNvGuan(), null, "补充", "补充");
            }
        }

        /// <summary>
        /// 俘虏可移动
        /// </summary>
        private void FrameFunction_Faction_KillRelease_MoveCaptive()
        {
            if (CurrentArchitecture == null) return;

            var captives = CurrentArchitecture.Captives.Where(x => x.Selected).ToList();
            if (captives.Count > 0)
            {
                var persons = new List<Person>();
                foreach (var captive in captives)
                {
                    persons.Add(captive.CaptivePerson);
                }

                //this.mainGameScreen.ShowTabListInFrame(UndoneWorkKind.Frame, FrameKind.Architecture, FrameFunction.GetOneArchitecture, false, true, true, false, this.CurrentArchitecture.GetTransferArchitectureList(), null, "目标", "");
                //this.mainGameScreen.ShowMapViewSelector(false , this.CurrentArchitecture.GetTransferArchitectureList());
                CurrentPersons = persons;
                Session.MainGame.mainGameScreen.PushUndoneWork(new UndoneWorkItem(UndoneWorkKind.Selecting, SelectingUndoneWorkKind.MoveCaptive));
            }
        }

        /// <summary>
        /// 自动出征
        /// </summary>
        private void FrameFunction_Architecture_AfterGetAutoCampaignMilitaries()
        {
            if (CurrentArchitecture == null) return;
            
            var militaries = CurrentArchitecture.GetCampaignMilitaryList().Where(x => x.Selected).ToList();
            if (militaries.Count > 0)
            {
                CurrentMilitary = militaries.FirstOrDefault();
                CurrentMilitaries = militaries;
                // 清空手动出征残留的武将选择，避免选点后误走手动出征分支
                CurrentPerson = null;
                CurrentGameObjects = null;
                Session.MainGame.mainGameScreen.PushUndoneWork(new UndoneWorkItem(UndoneWorkKind.Selecting, SelectingUndoneWorkKind.ArchitectureAvailableContactArea));
            }
        }

        private void FrameFunction_Architecture_AfterGetTransferMilitary() //运输编队
        {
            if (CurrentArchitecture == null) return;

            var militaries = CurrentArchitecture.movableMilitaries.Where(x => x.Selected).ToList();
            
            if (militaries != null)
            {
                //this.CurrentArchitecture.RemoveMilitary(m);
                CurrentMilitaries = militaries;
                Session.MainGame.mainGameScreen.ShowTabListInFrame(UndoneWorkKind.Frame, FrameKind.Architecture, FrameFunction.GetTransferArchitecture, false, true, true, false, CurrentArchitecture.BelongedFaction .ArchitecturesExcluding(CurrentArchitecture), null, "运兵", "运兵");
                //this.mainGameScreen.PushUndoneWork(new UndoneWorkItem(UndoneWorkKind.Selecting, SelectingUndoneWorkKind.MilitaryTransfer));
            }
        }
                 
        /// <summary>
        /// 补充
        /// </summary>
        private void FrameFunction_Architecture_AfterGetRecruitmentPerson()
        {
            if (CurrentArchitecture == null) return;

            var person = CurrentArchitecture.GetPersonsExcludeNvGuan().FirstOrDefault(x => x.Selected);
            if (person != null)
            {
                CurrentPerson = person;
                CurrentPerson.RecruitMilitary(CurrentMilitary);
            }
        }

        // 赎回俘虏
        private void FrameFunction_Architecture_AfterGetRedeemCaptive()
        {
            var captive = CurrentArchitecture.GetRedeemCaptiveList().FirstOrDefault(x => x.Selected);
            if (captive != null)
            {
                captive.SendRansom(captive.BelongedFaction.Capital, CurrentArchitecture);
                Session.MainGame.mainGameScreen.PlayNormalSound("Content/Sound/Tactics/Outside");
            }
        }

        // 释放俘虏
        private void FrameFunction_Architecture_AfterGetReleaseCaptive()
        {
            var captives = CurrentArchitecture.BelongedFaction.Captives.Where(x => x.Selected);

            foreach (var captive in captives)
            {
                captive.SelfReleaseCaptive();
            }
        }

        private void FrameFunction_Faction_PromoteNvGuan()
        {
            if (CurrentArchitecture == null) return;

            var persons = CurrentArchitecture.GetPromotableNvGuans().Where(x => x.Selected);

            foreach (var person in  persons)
            {
                person.PromoteFromNvGuan();
            }
        }

        /// <summary>
        /// 褒奖
        /// </summary>
        private void FrameFunction_Architecture_AfterGetRewardPerson() 
        {
            var persons = CurrentArchitecture.GetRewardPersons().Where(x => x.Selected);
        }

        /// <summary>
        /// 搜索
        /// </summary>
        private void FrameFunction_Architecture_AfterGetSearchPerson()
        {
            var persons = CurrentArchitecture.GetPersonsExcludeNvGuan().Where(x => x.Selected);
            foreach (var person in persons)
            {
                person.shoudongjinxingsousuo();
            }
            Session.MainGame.mainGameScreen.PlayNormalSound("Content/Sound/Tactics/Outside");
        }

        private void FrameFunction_Architecture_AfterGetSectionToDemolish()
        {
            var faction = CurrentArchitecture.BelongedFaction;
            var sections = faction.Sections.Where(x => x.Selected).ToList();

            if (sections.Count == 0) return;

            foreach (var section in sections)
            {
                faction.RemoveSection(section);

                var anotherSection = faction.GetAnotherSection(section);
                if (anotherSection != null)
                {
                    foreach (var architecture in section.Architectures)
                    {
                        anotherSection.AddArchitecture(architecture);
                    }
                }
            }

            var allSectionAIDetails = Session.Current.Scenario.GameCommonData.AllSectionAIDetails.Values;
            foreach (var section in faction.Sections)
            {
                if (section.OrientationSection != null && !faction.Sections.Contains(section.OrientationSection))
                {
                    foreach (var detail in allSectionAIDetails)
                    {
                        if (detail.OrientationKind == SectionOrientationKind.None)
                        {
                            section.AIDetail = detail;
                            break;
                        }
                    }
                    section.OrientationSection = null;
                }
                section.RefreshSectionName();
            }
        }

        private void FrameFunction_Architecture_AfterGetShortestNoWaterRouteway()
        {
            var selectedArchitectures = Session.MainGame.mainGameScreen.Plugins.TabListPlugin.SelectedItemList as List<GameObject>;
            if ((selectedArchitectures != null) && (selectedArchitectures.Count > 0))
            {
                foreach (Architecture architecture in selectedArchitectures)
                {
                    Routeway routeway = this.CurrentArchitecture.BuildShortestRouteway(architecture, true);
                    if (routeway != null)
                    {
                        routeway.Building = true;
                    }
                }
                Session.GlobalVariables.CurrentMapLayer = MapLayerKind.Routeway;
            }
        }

        private void FrameFunction_Architecture_AfterGetShortestRouteway()   //粮道最短
        {
            var selectedArchitectures = Session.MainGame.mainGameScreen.Plugins.TabListPlugin.SelectedItemList as List<GameObject>;
            if ((selectedArchitectures != null) && (selectedArchitectures.Count > 0))
            {
                foreach (Architecture architecture in selectedArchitectures)
                {
                    Routeway routeway = this.CurrentArchitecture.BuildShortestRouteway(architecture, false);
                    if (routeway != null)
                    {
                        routeway.Building = true;
                    }
                }
                Session.GlobalVariables.CurrentMapLayer = MapLayerKind.Routeway;
            }
        }

        /*
        private void FrameFunction_Architecture_AfterGetSpyPerson()
        {
            this.CurrentGameObjects = this.CurrentArchitecture.Persons.GetSelectedList();
            if (this.CurrentGameObjects != null)
            {
                this.CurrentPersons = this.CurrentGameObjects.GetList();
                this.mainGameScreen.PushUndoneWork(new UndoneWorkItem(UndoneWorkKind.Selecting, SelectingUndoneWorkKind.SpyPosition));
            }
        }
        */

        /// <summary>
        /// 修习技能
        /// </summary>
        private void FrameFunction_Architecture_AfterGetStudySkillPerson()
        {
            var persons = CurrentArchitecture.GetStudySkillPersons().Where(x => x.Selected).ToList();

            if (persons.Count > 0)
            {
                foreach (var person in persons)
                {
                    person.GoForStudySkill();
                    person.ManualStudy = true;
                }
                Session.MainGame.mainGameScreen.PlayNormalSound("Content/Sound/Tactics/Outside");
            }
        }

        private void FrameFunction_Architecture_AfterGetStudyStunt() // 修习特技
        {
            var selected = this.CurrentPerson.GetStudyStuntList().Where(x => x.Selected).ToList();
            if (selected.Count == 1)
            {
                this.CurrentPerson.GoForStudyStunt(selected[0]);
                this.CurrentPerson.ManualStudy = true;
                Session.MainGame.mainGameScreen.PlayNormalSound("Content/Sound/Tactics/Outside");
            }
        }

        /// <summary>
        /// 修习特技
        /// </summary>
        private void FrameFunction_Architecture_AfterGetStudyStuntPerson()
        {
            var person = CurrentArchitecture.GetStudyStuntPersons().FirstOrDefault(x => x.Selected);

            if (person != null)
            {
                CurrentPerson = person;
                Session.MainGame.mainGameScreen.ShowTabListInFrame(UndoneWorkKind.Frame, FrameKind.Stunt, FrameFunction.GetStudyStunt, false, true, true, false, person.GetStudyStuntList(), null, "研习", "");
            }
        }

        private void FrameFunction_Architecture_AfterGetStudyTitle() // 修习称号
        {
            var selected = this.CurrentPerson.GetStudyTitleList().Where(x => x.Selected).ToList();
            if (selected.Count == 1)
            {
                this.CurrentPerson.GoForStudyTitle(selected[0]);
                this.CurrentPerson.ManualStudy = true;
                Session.MainGame.mainGameScreen.PlayNormalSound("Content/Sound/Tactics/Outside");
            }
        }

        /// <summary>
        /// 修习称号
        /// </summary>
        private void FrameFunction_Architecture_AfterGetStudyTitlePerson()
        {
            var person = CurrentArchitecture.GetStudyTitlePersons().FirstOrDefault(x => x.Selected);
            if (person != null)
            {
                CurrentPerson = person;
                Session.MainGame.mainGameScreen.ShowTabListInFrame(UndoneWorkKind.Frame, FrameKind.Title, FrameFunction.GetStudyTitle, false, true, true, false, person.GetStudyTitleList(), null, "研习", "");
            }
        }

        private void FrameFunction_Architecture_AfterGetAppointableTitle() // 任命官职
        {
            var selected = this.CurrentPerson.GetAppointableTitleList().Where(x => x.Selected).ToList();
            if (selected.Count == 1)
            {
                this.CurrentPerson.AwardTitle(selected[0]);
                
               // this.mainGameScreen.PlayNormalSound("Content/Sound/Tactics/Outside");
            }
        }

        /// <summary>
        /// 任命官职
        /// </summary>
        private void FrameFunction_Architecture_AfterGetAppointPerson()
        {
            if (CurrentArchitecture == null) return;

            var person = CurrentArchitecture.GetAppointableOfficials().FirstOrDefault(x => x.Selected);

            if (person != null)
            {
                CurrentPerson = person;
                Session.MainGame.mainGameScreen.ShowTabListInFrame(UndoneWorkKind.Frame, FrameKind.Title, FrameFunction.GetAppointableTitle, false, true, true, false, person.GetAppointableTitleList(), null, "任命官职", "");
            }
        }

        /// <summary>
        /// 免除职位
        /// </summary>
        private void FrameFunction_Architecture_AfterGetRecallablePerson()
        {
            var person = CurrentArchitecture.GetRecallableOfficers().FirstOrDefault(x => x.Selected);
            
            if (person != null)
            {
                CurrentPerson = person;
                Session.MainGame.mainGameScreen.ShowTabListInFrame(UndoneWorkKind.Frame, FrameKind.Title, FrameFunction.GetRecallableTitle, false, true, true, true, person.RecallableTitleList(), null, "免除职位", "");
            }
        }

        private void FrameFunction_Architecture_AfterGetRecallableTitle() // 免除职位
        {
            foreach (var title in this.CurrentPerson.RecallableTitleList().Where(x => x.Selected).ToList())
            {
                this.CurrentPerson.RemoveTitle(title);
            }


            // this.mainGameScreen.PlayNormalSound("Content/Sound/Tactics/Outside");
        }

        private void FrameFunction_Architecture_AfterGetTrainingMilitary()  //修改后未用
        {
            var military = CurrentArchitecture.GetTrainingMilitaryList().FirstOrDefault(x => x.Selected);

            if (military != null)
            {
                CurrentMilitary = military;
                Session.MainGame.mainGameScreen.ShowTabListInFrame(UndoneWorkKind.Frame, FrameKind.Work, FrameFunction.GetTrainingPerson, false, true, true, false, CurrentArchitecture.GetPersonsExcludeNvGuan(), null, "训练", "训练");
            }
        }

        /// <summary>
        /// 召集
        /// </summary>
        private void FrameFunction_Architecture_PersonConvene()
        {
            if (CurrentArchitecture == null) return;

            var persons = CurrentArchitecture.GetConvenePersons().Where(x => x.Selected);

            foreach (var person in persons)
            {
                person.MoveToArchitecture(CurrentArchitecture);
            }
        }

        private void FrameFunction_Architecture_PersonTransfer()
        {
            if (CurrentArchitecture == null) return;
            
            var persons = CurrentArchitecture.MovablePersons.Where(x => x.Selected).ToList();
            if (persons.Count > 0)
            {
                //this.mainGameScreen.ShowTabListInFrame(UndoneWorkKind.Frame, FrameKind.Architecture, FrameFunction.GetOneArchitecture, false, true, true, false, this.CurrentArchitecture.GetTransferArchitectureList(), null, "目标", "");
                //this.mainGameScreen.ShowMapViewSelector(false , this.CurrentArchitecture.GetTransferArchitectureList());
                CurrentPersons = persons;
                Session.MainGame.mainGameScreen.PushUndoneWork(new UndoneWorkItem(UndoneWorkKind.Selecting, SelectingUndoneWorkKind.WujiangDiaodong));

            }
        }

        private void FrameFunction_Monarch_hougongTop_moveFeizi()
        {
            if (CurrentArchitecture == null) return;

            var persons = CurrentArchitecture.GetConcubines().Where(x => x.Selected).ToList();

            if (persons.Count == 0) return;
            
            //this.mainGameScreen.ShowTabListInFrame(UndoneWorkKind.Frame, FrameKind.Architecture, FrameFunction.GetOneArchitecture, false, true, true, false, this.CurrentArchitecture.GetTransferArchitectureList(), null, "目标", "");
            //this.mainGameScreen.ShowMapViewSelector(false , this.CurrentArchitecture.GetTransferArchitectureList());
            CurrentPersons = persons;
            Session.MainGame.mainGameScreen.PushUndoneWork(new UndoneWorkItem(UndoneWorkKind.Selecting, SelectingUndoneWorkKind.MoveFeizi));
        }

        private void FrameFunction_Monarch_hougongTop_releaseFeizi()
        {
            if (CurrentArchitecture == null) return;

            var persons = CurrentArchitecture.GetConcubines().Where(x => x.Selected);

            foreach (var person in persons)
            {
                person.feiziRelease();
            }
        }

        /*
        private void FrameFunction_Faction_ZhaoXianBang_DengYong() //强制登用武将
        {
            this.CurrentPerson = this.mainGameScreen.Plugins.TabListPlugin.SelectedItem as Person;
            {
                if (this.CurrentPerson != null)
                {
                    if (this.CurrentArchitecture.Fund > this.CurrentPerson.UntiredMerit)
                    {
                        this.CurrentArchitecture.DecreaseFund(CurrentPerson.UntiredMerit);
                        this.CurrentPerson.Status = PersonStatus.Normal;
                        if (this.CurrentPerson.Loyalty < 110)
                        {
                            this.CurrentPerson.Loyalty = 110;
                        }
                        this.CurrentArchitecture.DengYong(CurrentPerson);
                    }


                    
                }
                
                this.mainGameScreen.PushUndoneWork(new UndoneWorkItem(UndoneWorkKind.Selecting, SelectingUndoneWorkKind.DengYongWujiang));
            }
        }
        */

        private void FrameFunction_Architecture_WorkingList()
        {
            if (this.CurrentArchitecture != null)
            {
                if (this.CurrentArchitectureWorkKind != ArchitectureWorkKind.无)
                {
                    foreach (Person person in this.CurrentArchitecture.Persons)
                    {
                        if (person.Selected)
                        {
                            person.WorkKind = this.CurrentArchitectureWorkKind;
                        }
                        else if (person.WorkKind == this.CurrentArchitectureWorkKind)
                        {
                            person.WorkKind = ArchitectureWorkKind.无;
                        }
                    }
                    Person extremePersonFromWorkingList = this.CurrentArchitecture.GetExtremePersonFromWorkingList(this.CurrentArchitectureWorkKind, true);
                    if (extremePersonFromWorkingList != null)
                    {
                        Session.MainGame.mainGameScreen.Plugins.PersonBubblePlugin.AddPerson(extremePersonFromWorkingList, this.CurrentArchitecture.Position, TextMessageKind.StartWork, "Work");
                    }
                }
                else
                {
                    foreach (Person person in this.CurrentArchitecture.Persons)
                    {
                        if (person.Selected)
                        {
                            person.WorkKind = ArchitectureWorkKind.无;
                            person.OldWorkKind = ArchitectureWorkKind.无;
                        }
                    }
                }
            }
        }

        private void FrameFunction_Troop_AfterGetAttackDefaultKind()
        {
            var attackDefaultKind = Session.Current.Scenario.GameCommonData.AllAttackDefaultKinds.FirstOrDefault(x => x.Selected);
            if (attackDefaultKind != null)
            {
                CurrentTroop.AttackDefaultKind = (TroopAttackDefaultKind)attackDefaultKind.ID;
            }
        }

        private void FrameFunction_Troop_AfterGetAttackTargetKind()
        {
            var attackTargetKind = Session.Current.Scenario.GameCommonData.AllAttackTargetKinds.FirstOrDefault(x => x.Selected);
            if (attackTargetKind != null)
            {
                CurrentTroop.AttackTargetKind = (TroopAttackTargetKind)attackTargetKind.ID;
            }
        }

        private void FrameFunction_Troop_AfterGetCastDefaultKind()
        {
            var castDefaultKind = Session.Current.Scenario.GameCommonData.AllCastDefaultKinds.FirstOrDefault(x => x.Selected);
            if (castDefaultKind != null)
            {
                CurrentTroop.CastDefaultKind = (TroopCastDefaultKind)castDefaultKind.ID;
            }
        }

        private void FrameFunction_Troop_AfterGetCastTargetKind()
        {
            var castTargetKind = Session.Current.Scenario.GameCommonData.AllCastTargetKinds.FirstOrDefault(x => x.Selected);
            if (castTargetKind != null)
            {
                CurrentTroop.CastTargetKind = (TroopCastTargetKind)castTargetKind.ID;
            }
        }

        public void HandleFrameFunction(FrameFunction function)
        {
            switch (function)
            {
                case FrameFunction.GetOneArchitecture:
                    this.FrameFunction_Architecture_AfterGetOneArchitecture();
                    break;

                case FrameFunction.Architecture_WorkingList:
                    this.FrameFunction_Architecture_WorkingList();
                    break;

                case FrameFunction.PersonTransfer:
                    this.FrameFunction_Architecture_PersonTransfer();
                    break;

                case FrameFunction.GetAutoCampaignMilitaries:
                    FrameFunction_Architecture_AfterGetAutoCampaignMilitaries();
                    break;

                case FrameFunction.GetTransferMilitary://运输编队
                    this.FrameFunction_Architecture_AfterGetTransferMilitary();
                    break;

                case FrameFunction.GetTransferArchitecture:
                    this.FrameFunction_Architecture_AfterGetTransferMilitaryArchitectureBySelecting();
                    break;

                case FrameFunction.PersonConvene:
                    this.FrameFunction_Architecture_PersonConvene();
                    break;

                case FrameFunction.GetConvinceSourcePerson:
                    this.FrameFunction_Architecture_AfterGetConvinceSourcePerson();
                    break;

                case FrameFunction.GetConvinceDestinationPerson:
                    this.FrameFunction_Architecture_AfterGetConvinceDestinationPerson();
                    break;

                case FrameFunction.GetRewardPerson:
                    this.FrameFunction_Architecture_AfterGetRewardPerson();
                    break;

                case FrameFunction.GetRedeemCaptive:
                    this.FrameFunction_Architecture_AfterGetRedeemCaptive();
                    break;

                case FrameFunction.GetReleaseCaptive:
                    this.FrameFunction_Architecture_AfterGetReleaseCaptive();
                    break;

                case FrameFunction.GetStudySkillPerson:
                    this.FrameFunction_Architecture_AfterGetStudySkillPerson();
                    break;

                case FrameFunction.GetStudyTitlePerson:
                    this.FrameFunction_Architecture_AfterGetStudyTitlePerson();
                    break;

                case FrameFunction.GetStudyTitle:
                    this.FrameFunction_Architecture_AfterGetStudyTitle();
                    break;

                case FrameFunction.GetAppointPerson://封官
                    this.FrameFunction_Architecture_AfterGetAppointPerson();
                    break;

                case FrameFunction.GetAppointableTitle: //封官
                    this.FrameFunction_Architecture_AfterGetAppointableTitle();
                    break;

                case FrameFunction.GetRecallablePerson://免官
                    this.FrameFunction_Architecture_AfterGetRecallablePerson();
                    break;

                case FrameFunction.GetRecallableTitle: //免官
                    this.FrameFunction_Architecture_AfterGetRecallableTitle();
                    break;

                case FrameFunction.GetStudyStuntPerson:
                    this.FrameFunction_Architecture_AfterGetStudyStuntPerson();
                    break;

                case FrameFunction.GetStudyStunt:
                    this.FrameFunction_Architecture_AfterGetStudyStunt();
                    break;

                case FrameFunction.GetNewMilitaryKind:
                    this.FrameFunction_Architecture_AfterGetNewMilitaryKind();
                    break;

                case FrameFunction.GetRecruitmentMilitary:
                    this.FrameFunction_Architecture_AfterGetRecruitmentMilitary();
                    break;

                case FrameFunction.GetRecruitmentPerson:
                    this.FrameFunction_Architecture_AfterGetRecruitmentPerson();
                    break;

                case FrameFunction.GetMergeMilitary:
                    this.FrameFunction_Architecture_AfterGetMergeMilitary();
                    break;

                case FrameFunction.GetBeMergedMilitaries:
                    this.FrameFunction_Architecture_AfterGetBeMergedMilitaries();
                    break;

                case FrameFunction.GetBeDisbandedMilitaries:
                    this.FrameFunction_Architecture_AfterGetBeDisbandedMilitaries();
                    break;

                case FrameFunction.GetLevelUpMilitaries:
                    this.FrameFunction_Architecture_AfterGetLevelUpMilitaries();
                    break;

                case FrameFunction.GetLevelUpMiliaryKind:
                    this.FrameFunction_Architecture_AfterGetLevelUpMilitaryKind();
                    break;

                case FrameFunction.SelectMarryablePerson:
                    this.FrameFunction_Architecture_AfterSelectMarryablePerson();
                    break;

                case FrameFunction.SelectMarryablePerson2:
                    this.FrameFunction_Architecture_AfterSelectMarryablePerson2();
                    break;

                case FrameFunction.SelectMarryTo:
                    this.FrameFunction_Architecture_AfterSelectMarryTo();
                    break;

                case FrameFunction.SelectTrainableChildren:
                    this.FrameFunction_Architecture_AfterSelectTrainableChildren();
                    break;

                case FrameFunction.SelectTrainPolicy:
                    this.FrameFunction_Architecture_AfterSelectTrainPolicy();
                    break;

                case FrameFunction.GetNewCapital:
                    this.FrameFunction_Architecture_AfterGetNewCapital();
                    break;

                case FrameFunction.GetEnhanceDiplomaticRelation:
                    this.FrameFunction_Architecture_AfterGetEnhanceDiplomaticRelation();
                    break;

                case FrameFunction.GetEnhanceDiplomaticRelationPerson:
                    this.FrameFunction_Architecture_AfterGetEnhanceDiplomaticRelationPerson();
                    break;

                case FrameFunction.GetAllyDiplomaticRelationPerson:
                    this.FrameFunction_Architecture_AfterGetAllyDiplomaticRelationPerson();
                    break;

                case FrameFunction.GetFriendlyDiplomaticRelation:
                    this.FrameFunction_Architecture_AfterGetFriendlyDiplomaticRelation();
                    break;

                case FrameFunction.GetAllyDiplomaticRelation:
                    this.FrameFunction_Architecture_AfterGetAllyDiplomaticRelation();
                    break;

                case FrameFunction.GetTruceDiplomaticRelation:
                    this.FrameFunction_Architecture_AfterGetTruceDiplomaticRelation();
                    break;

                case FrameFunction.GetTruceDiplomaticRelationPerson:
                    this.FrameFunction_Architecture_AfterGetTruceDiplomaticRelationPerson();
                    break;

                case FrameFunction.GetDenounceDiplomaticRelation:
                    this.FrameFunction_Architecture_AfterGetDenounceDiplomaticRelation();
                    break;
                    
                case FrameFunction .GetQuanXiangDiplomaticRelation: //劝降
                    this.FrameFunction_Architecture_AfterGetQuanXiangDiplomaticRelation();
                    break;
         
                case FrameFunction .GetQuanXiangDiplomaticRelationPerson:
                    this.FrameFunction_Architecture_AfterGetQuanXiangDiplomaticRelationPerson();
                    break;

                case FrameFunction.GetAttackDefaultKind:
                    this.FrameFunction_Troop_AfterGetAttackDefaultKind();
                    break;

                case FrameFunction.GetAttackTargetKind:
                    this.FrameFunction_Troop_AfterGetAttackTargetKind();
                    break;

                case FrameFunction.GetCastDefaultKind:
                    this.FrameFunction_Troop_AfterGetCastDefaultKind();
                    break;

                case FrameFunction.GetCastTargetKind:
                    this.FrameFunction_Troop_AfterGetCastTargetKind();
                    break;

                case FrameFunction.GetInformationKind:
                    this.FrameFunction_Architecture_AfterGetInformationKind();
                    break;

                case FrameFunction.GetOfficerType:
                    this.FrameFunction_Architecture_AfterGetOfficerType();
                    break;

                case FrameFunction.GetInformationToStop:
                    this.FrameFunction_Architecture_AfterGetInformationToStop();
                    break;

                case FrameFunction.GetInformationPerson:
                    this.FrameFunction_Architecture_AfterGetInformationPerson();
                    break;
                    /*
                case FrameFunction.GetSpyPerson:
                    this.FrameFunction_Architecture_AfterGetSpyPerson();
                    break;
                     */

                case FrameFunction.GetDestroyPerson:
                    this.FrameFunction_Architecture_AfterGetDestroyPerson();
                    break;

                case FrameFunction.GetInstigatePerson:
                    this.FrameFunction_Architecture_AfterGetInstigatePerson();
                    break;

                case FrameFunction.GetGossipPerson:
                    this.FrameFunction_Architecture_AfterGetGossipPerson();
                    break;

                case FrameFunction.GetJailBreakPerson:
                    this.FrameFunction_Architecture_AfterGetJailBreakPerson();
                    break;

                case FrameFunction.GetAssassinatePerson:
                    this.FrameFunction_Architecture_AfterGetAssassinatePerson();
                    break;

                case FrameFunction.GetAssassinatePersonTarget:
                    this.FrameFunction_Architecture_AfterGetAssassinatePersonTarget();
                    break;

                case FrameFunction.GetSearchPerson:
                    this.FrameFunction_Architecture_AfterGetSearchPerson();
                    break;

                case FrameFunction.GetFacilityToBuild:
                    this.FrameFunction_Architecture_AfterGetFacilityToBuild();
                    break;

                case FrameFunction.GetFacilityToDemolish:
                    this.FrameFunction_Architecture_AfterGetFacilityToDemolish();
                    break;

                case FrameFunction.GetSectionToDemolish:
                    this.FrameFunction_Architecture_AfterGetSectionToDemolish();
                    break;

                case FrameFunction.GetShortestRouteway:
                    this.FrameFunction_Architecture_AfterGetShortestRouteway();
                    break;

                case FrameFunction.GetShortestNoWaterRouteway:
                    this.FrameFunction_Architecture_AfterGetShortestNoWaterRouteway();
                    break;

                #region 宝物
                case FrameFunction.GetConfiscateTreasure:
                    this.FrameFunction_Architecture_AfterGetConfiscateTreasure();
                    break;
                case FrameFunction.GetAwardTreasure:
                    this.FrameFunction_Architecture_AfterGetAwardTreasure();
                    break;
                case FrameFunction.GetAwardTreasurePerson:
                    this.FrameFunction_Architecture_AfterGetAwardTreasurePerson();
                    break;
                case FrameFunction.GetSellTreasure:
                    this.FrameFunction_Architecture_AfterGetSellTreasure();
                    break;
                #endregion

                case FrameFunction.xuanzemeinv :
                    this.FrameFunction_Architecture_Afterxuanzemeinv();
                    break;
                case FrameFunction.chongxingmeinv:
                    this.FrameFunction_Architecture_chongxingmeinv();
                    break;
                case FrameFunction.KillPerson:
                    this.FrameFunction_Architecture_KillPerson();
                    break;
                case FrameFunction.KillCaptive:
                    this.FrameFunction_Architecture_KillCaptive();
                    break;
                case FrameFunction.ReleaseSelfPerson:
                    this.FrameFunction_Architecture_ReleaseSelfPerson();
                    break;

                case FrameFunction.SelectPrince:
                    this.FrameFunction_Architecture_SelectPrince();
                    break;
                case FrameFunction.AppointMayor: //任命太守
                    this.FrameFunction_Architecture_AppointMayor();
                    break ;
                case FrameFunction.SelectLandLink:
                    this.FrameFunction_Architecture_SelectLandLink();
                    break;
                case FrameFunction.SelectWaterLink:
                    this.FrameFunction_Architecture_SelectWaterLink();
                    break;

                case FrameFunction.MoveFeizi:
                    this.FrameFunction_Monarch_hougongTop_moveFeizi();
                    break;

                case FrameFunction.ReleaseFeizi:
                    this.FrameFunction_Monarch_hougongTop_releaseFeizi();
                    break;

                case FrameFunction.MoveCaptive: //俘虏可移动
                    this.FrameFunction_Faction_KillRelease_MoveCaptive();
                    break;
                case FrameFunction.PromoteNvGuan:
                    this.FrameFunction_Faction_PromoteNvGuan();
                    break;


            }
            this.lastFrameFunction = function;
        }
        public void FrameFunction_Architecture_SelectLandLink()
        {
            if (CurrentArchitecture != null)
            {
                var architectures = CurrentArchitecture.ArchitectureListWithoutSelf().Where(x => x.Selected).ToList();
                if (architectures.Count > 0)
                {
                    CurrentArchitecture.ResetLandLink(architectures);
                }
            }
        }

        public void FrameFunction_Architecture_SelectWaterLink()
        {
            if (CurrentArchitecture != null)
            {
                var architectures = CurrentArchitecture.ArchitectureListWithoutSelf().Where(x => x.Selected).ToList();
                if (architectures.Count > 0)
                {
                    CurrentArchitecture.ResetWaterLink(architectures);
                }
            }
        }

        private void FrameFunction_Architecture_SelectPrince()//立储的作用
        {
            this.CurrentPerson = Session.MainGame.mainGameScreen.Plugins.TabListPlugin.SelectedItem as Person;
            if (this.CurrentPerson != null)
            {
                this.CurrentArchitecture.BelongedFaction.PrinceID = this.CurrentPerson.ID;
                this.CurrentArchitecture.DecreaseFund(Session.Parameters.SelectPrinceCost);
                this.CurrentArchitecture.SelectPrince(this.CurrentPerson);
                //this.mainGameScreen.xianshishijiantupian(this.CurrentArchitecture.BelongedFaction.Leader, this.CurrentPerson.Name, "SelectPrince", "", "", true );
                
            }
        }

        private void FrameFunction_Architecture_AppointMayor()  //地方主官
        {
            this.CurrentPerson = Session.MainGame.mainGameScreen.Plugins.TabListPlugin.SelectedItem as Person;
            if (this.CurrentPerson != null)
            {
                this.CurrentArchitecture.Mayor = this.CurrentPerson;
                this.CurrentArchitecture.AppointMayor(this.CurrentPerson);
                this.CurrentArchitecture.LastOfficeReviewDay = Session.Current.Scenario.Date.DayIndex;
            }
        }

        private void FrameFunction_Architecture_ReleaseSelfPerson()
        {
            CurrentPerson = Session.MainGame.mainGameScreen.Plugins.TabListPlugin.SelectedItem as Person;
            if (CurrentPerson != null)
            {
                Session.MainGame.mainGameScreen.xianshishijiantupian(CurrentPerson.BelongedFaction.Leader, CurrentPerson.Name, TextMessageKind.ReleaseSelfPerson, "ReleaseSelfPerson", "", "", false );
                CurrentPerson.ExileToNoFaction();
            }
        }

        private void FrameFunction_Architecture_KillCaptive()
        {
            Captive captive = new Captive();
            captive = Session.MainGame.mainGameScreen.Plugins.TabListPlugin.SelectedItem as Captive;
            if (captive != null)
            {
                Person leader = captive.BelongedFaction.Leader;

                Session.MainGame.mainGameScreen.OnExecute(leader, captive.CaptivePerson);
                captive.CaptivePerson.execute(captive.BelongedFaction);
            }
        }

        private void FrameFunction_Architecture_KillPerson()
        {
            this.CurrentPerson = Session.MainGame.mainGameScreen.Plugins.TabListPlugin.SelectedItem as Person;
            if (this.CurrentPerson != null)
            {
                Session.MainGame.mainGameScreen.xianshishijiantupian(Session.Current.Scenario.NeutralPerson, this.CurrentPerson.BelongedFaction.Leader.Name, "KillSelfPerson", "chuzhan.jpg", "chuzhan", this.CurrentPerson.Name, true);
                Person leader = this.CurrentPerson.BelongedFaction.Leader;
                this.CurrentPerson.execute(this.CurrentPerson.BelongedFaction);
            }
        }

        public void Initialize()
        {

        }

        public void SetTroopsPosition(Point position)
        {
            var templist = new List<Military>();
            
            foreach(Military military in CurrentMilitaries)
            {
                var leader = new Person();
                var candidates = new List<Person>();

                var allPersons = CurrentArchitecture.GetPersonsExcludeNvGuan();
                var allAreas = CurrentArchitecture.GetAllAvailableArea(false);

                if(allPersons.Count == 0 || allAreas.Area.Count == 0) break;

                if (allPersons.Contains(military.FollowedLeader))
                {
                    leader = military.FollowedLeader;
                }
                else if (allPersons.Contains(military.Leader))
                {
                    leader = military.Leader;
                }
                else
                {
                    templist.Add(military);
                    continue;
                }
                candidates.Add(leader);

                foreach (var person in leader.PreferredTroopPersons)
                {
                    if (allPersons.Contains(person) && !candidates.Contains(person))
                    {
                        candidates.Add(person);
                    }
                }

                var point = Session.Current.Scenario.GetClosestPoint(allAreas, position);

                this.CurrentTroop = this.CurrentArchitecture.CreateTroop(candidates, leader, military, this.CurrentArchitecture.Food>military.FoodMax? military.FoodMax:0, point);
                this.CurrentTroop.zijin = military.IsEngineerUnit
                    ? 0
                    : (this.CurrentArchitecture.Fund > military.zijinzuidazhi ? military.zijinzuidazhi : 0);
                this.CurrentTroop.ManualControl = true;
                this.CurrentArchitecture.DecreaseFund(this.CurrentTroop.zijin);
                if ((this.CurrentArchitecture.DefensiveLegion == null) || (this.CurrentArchitecture.DefensiveLegion.Troops.Count == 0))
                {
                    this.CurrentArchitecture.CreateDefensiveLegion();
                }
                this.CurrentArchitecture.DefensiveLegion.AddTroop(this.CurrentTroop);
                Session.MainGame.mainGameScreen.Plugins.PersonBubblePlugin.AddPerson(leader, this.CurrentTroop.Position, TextMessageKind.StartCampaign, "Campaign");
                //int minlength = 9999;
                //foreach (Point point2 in this.CurrentArchitecture.GetAllAvailableArea(false).Area)
                //{
                //    if(Math.Abs(point2.X-position.X)+Math.Abs())
                //}
            }

            foreach (var military in templist)
            {
                var leader = new Person();
                var condidates = new List<Person>();

                var allPersons = CurrentArchitecture.GetPersonsExcludeNvGuan();
                var allAreas = CurrentArchitecture.GetAllAvailableArea(false);

                if (allPersons.Count == 0 || allAreas.Area.Count == 0) break;

                if (allPersons.Contains(military.FollowedLeader))
                {
                    leader = military.FollowedLeader;
                }
                else if (allPersons.Contains(military.Leader))
                {
                    leader = military.Leader;
                }
                else
                {
                    leader = CurrentArchitecture.GetMaxFightingForcePerson();
                }
                condidates.Add(leader);

                var point = Session.Current.Scenario.GetClosestPoint(allAreas, position);

                this.CurrentTroop = this.CurrentArchitecture.CreateTroop(condidates, leader, military, this.CurrentArchitecture.Food > military.FoodMax ? military.FoodMax : 0, point);
                this.CurrentTroop.zijin = military.IsEngineerUnit
                    ? 0
                    : (this.CurrentArchitecture.Fund > military.zijinzuidazhi ? military.zijinzuidazhi : 0);
                this.CurrentTroop.ManualControl = true;
                this.CurrentArchitecture.DecreaseFund(this.CurrentTroop.zijin);
                if ((this.CurrentArchitecture.DefensiveLegion == null) || (this.CurrentArchitecture.DefensiveLegion.Troops.Count == 0))
                {
                    this.CurrentArchitecture.CreateDefensiveLegion();
                }
                this.CurrentArchitecture.DefensiveLegion.AddTroop(this.CurrentTroop);
                Session.MainGame.mainGameScreen.Plugins.PersonBubblePlugin.AddPerson(leader, this.CurrentTroop.Position, TextMessageKind.StartCampaign, "Campaign");
                //int minlength = 9999;
                //foreach (Point point2 in this.CurrentArchitecture.GetAllAvailableArea(false).Area)
                //{
                //    if(Math.Abs(point2.X-position.X)+Math.Abs())
                //}
            }
        }

        public void SetCreatingTroopPosition(Point position)
        {
            var persons = new List<Person>(CurrentGameObjects);

            this.CurrentTroop = this.CurrentArchitecture.CreateTroop(persons, this.CurrentPerson, this.CurrentMilitary, this.CurrentNumber, position);
            this.CurrentTroop.zijin = this.Currentzijin;
            this.CurrentTroop.ManualControl = true;
            this.CurrentArchitecture.DecreaseFund(this.CurrentTroop.zijin);
            if ((this.CurrentArchitecture.DefensiveLegion == null) || (this.CurrentArchitecture.DefensiveLegion.Troops.Count == 0))
            {
                this.CurrentArchitecture.CreateDefensiveLegion();
            }
            this.CurrentArchitecture.DefensiveLegion.AddTroop(this.CurrentTroop);
            // this.CurrentArchitecture.PostCreateTroop(this.CurrentTroop, true);
            Session.MainGame.mainGameScreen.Plugins.PersonBubblePlugin.AddPerson(this.CurrentPerson, this.CurrentTroop.Position, TextMessageKind.StartCampaign, "Campaign");
            //this.mainGameScreen.Plugins.AirViewPlugin.ReloadTroopView();
        }

        public void ArchitectureExpand()
        {
            this.CurrentArchitecture.Expand();
        }
    }
}