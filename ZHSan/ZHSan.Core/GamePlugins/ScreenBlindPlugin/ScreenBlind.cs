using GameEnums;
using GameFreeText;
using GameGlobal;
using GameManager;
using GameObjects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using WorldOfTheThreeKingdoms.GameScreens;

namespace ScreenBlindPlugin
{

    public class ScreenBlind
    {
        internal PlatformTexture AutumnTexture;
        internal Rectangle BackgroundClient;
        internal PlatformTexture BackgroundTexture;
#pragma warning disable CS0649 // Field 'ScreenBlind.DateClient' is never assigned to, and will always have its default value
        internal Rectangle DateClient;
#pragma warning restore CS0649 // Field 'ScreenBlind.DateClient' is never assigned to, and will always have its default value
        internal FreeText DateText;
        internal Rectangle FactionClient;
        internal FreeText FactionText;
        private bool isShowing;
        
        internal Rectangle SeasonClient;
        internal PlatformTexture SeasonTexture;
        internal PlatformTexture SpringTexture;
        internal PlatformTexture SummerTexture;
        internal PlatformTexture WinterTexture;

        //阿柒:新增的势力信息
        internal FreeText FactionTechText;
        internal FreeText LeaderNameText;
        internal FreeText PrinceNameText;
        internal FreeText CounsellorNameText;
        internal FreeText PersonCountText;
        internal FreeText PopulationText;
        internal FreeText ArmyText;
        internal FreeText FundText;
        internal FreeText FoodText;
        internal FreeText CapitalNameText;
        internal FreeText guanjuezifuchuanText;
        internal FreeText chaotinggongxianduText;
        internal FreeText CityCountText;

        internal FreeText FiveTigerText;
        internal FreeText GovernorNameText;

        internal void Draw()
        {
            Rectangle? sourceRectangle = null;
            CacheManager.Draw(this.BackgroundTexture, this.BackgroundClient, sourceRectangle, Color.White, 0f, Vector2.Zero, SpriteEffects.None, 0.43f);
            CacheManager.Draw(this.SeasonTexture, this.SeasonClient, null, Color.White, 0f, Vector2.Zero, SpriteEffects.None, 0.429f);

            this.DateText.Draw(0f, 0.4299f);
            this.FactionText.Draw(0.4299f);

            //阿柒:新增势力信息显示相关
            this.FactionTechText.Draw(0.4299f);
            this.LeaderNameText.Draw(0.4299f);
            this.PrinceNameText.Draw(0.4299f);
            this.CounsellorNameText.Draw(0.4299f);
            this.PersonCountText.Draw(0.4299f);
            this.PopulationText.Draw(0.4299f);
            this.ArmyText.Draw(0.4299f);
            this.FundText.Draw(0.4299f);
            this.FoodText.Draw(0.4299f);
            this.CapitalNameText.Draw(0.4299f);
            this.guanjuezifuchuanText.Draw(0.4299f);
            this.chaotinggongxianduText.Draw(0.4299f);
            this.CityCountText.Draw(0.4299f);
            this.FiveTigerText.Draw(0.4299f);
            this.GovernorNameText.Draw(0.4299f);
        }

        internal void Initialize(MainGameScreen screen)
        {
            
            screen.OnMouseMove += new Screen.MouseMove(this.screen_OnMouseMove);
        }

        private void screen_OnMouseMove(Point position, bool leftDown)
        {
            if (StaticMethods.PointInRectangle(position, this.BackgroundClient))
            {
                this.IsShowing = false;
            }
            else
            {
                this.IsShowing = true;
            }
        }

        private int lastDateYear = -1, lastDateMonth = -1, lastDateDay = -1;
        private Faction lastFaction;
        private bool lastDetailedView;
        private int lastPersonCount = int.MinValue;
        private int lastPopulation = int.MinValue;
        private long lastArmy = long.MinValue;
        private int lastFund = int.MinValue;
        private long lastFoodDisplay = long.MinValue;
        private bool lastFoodWan;
        private int lastReputation = int.MinValue;
        private string lastGuanjue;
        private int lastGongxian = int.MinValue, lastNeedGongxian = int.MinValue;
        private int lastCityCount = int.MinValue, lastNeedCity = int.MinValue;
        private int lastTechPoint = int.MinValue;
        private string lastFactionName;
        private int lastUpgradingTech = int.MinValue, lastUpgradingDays = int.MinValue;

        internal void Update()
        {
            var scenario = Session.Current.Scenario;
            var date = scenario.Date;
            if (date.Season == GameSeason.Spring)
            {
                this.SeasonTexture = this.SpringTexture;
            }
            else if (date.Season == GameSeason.Summer)
            {
                this.SeasonTexture = this.SummerTexture;
            }
            else if (date.Season == GameSeason.Autumn)
            {
                this.SeasonTexture = this.AutumnTexture;
            }
            else
            {
                this.SeasonTexture = this.WinterTexture;
            }

            if (date.Year != lastDateYear || date.Month != lastDateMonth || date.Day != lastDateDay)
            {
                lastDateYear = date.Year;
                lastDateMonth = date.Month;
                lastDateDay = date.Day;
                this.DateText.Text = date.ToDateString();
            }

            var currentFaction = scenario.CurrentFaction;
            if (currentFaction != null)
            {
                bool detailed = (currentFaction == scenario.CurrentPlayer) || Session.GlobalVariables.SkyEye;
                bool reset = currentFaction != lastFaction || detailed != lastDetailedView;
                lastFaction = currentFaction;
                lastDetailedView = detailed;

                if (detailed)
                {
                    String counsellor = currentFaction.Counsellor;
                    String governor = currentFaction.Governor;
                    String fiveTigers = currentFaction.FiveTigers;
                    if (counsellor != null && governor != null && fiveTigers != null)
                    {
                        this.CounsellorNameText.Text = counsellor;
                        this.GovernorNameText.Text = governor;
                        this.FiveTigerText.Text = fiveTigers;
                    }

                    //阿柒:新增势力信息显示
                    this.LeaderNameText.Text = currentFaction.LeaderName;
                    this.PrinceNameText.Text = currentFaction.PrinceName;
                    this.CapitalNameText.Text = currentFaction.CapitalName;

                    int personCount = currentFaction.PersonCount;
                    if (reset || personCount != lastPersonCount)
                    {
                        lastPersonCount = personCount;
                        this.PersonCountText.Text = personCount.ToString();
                    }

                    int population = currentFaction.Population;
                    if (reset || population != lastPopulation)
                    {
                        lastPopulation = population;
                        this.PopulationText.Text = population.ToString();
                    }

                    long army = currentFaction.Army;
                    if (reset || army != lastArmy)
                    {
                        lastArmy = army;
                        this.ArmyText.Text = army.ToString();
                    }

                    int fund = currentFaction.Fund;
                    if (reset || fund != lastFund)
                    {
                        lastFund = fund;
                        this.FundText.Text = fund.ToString();
                    }

                    long food = currentFaction.Food;
                    bool foodWan = food > 10000;
                    long foodDisplay = foodWan ? food / 10000 : food;
                    if (reset || foodWan != lastFoodWan || foodDisplay != lastFoodDisplay)
                    {
                        lastFoodWan = foodWan;
                        lastFoodDisplay = foodDisplay;
                        this.FoodText.Text = foodWan ? $"{foodDisplay}万" : foodDisplay.ToString();
                    }

                    string guanjue = currentFaction.guanjuezifuchuan;
                    int rep = currentFaction.Reputation;
                    if (reset || rep != lastReputation || guanjue != lastGuanjue)
                    {
                        lastReputation = rep;
                        lastGuanjue = guanjue;
                        this.guanjuezifuchuanText.Text = $"{guanjue}（势力声望：{rep}）";
                    }

                    int gongxian = currentFaction.chaotinggongxiandu;
                    int needGongxian = currentFaction.shengguanxuyaogongxiandu;
                    if (reset || gongxian != lastGongxian || needGongxian != lastNeedGongxian)
                    {
                        lastGongxian = gongxian;
                        lastNeedGongxian = needGongxian;
                        this.chaotinggongxianduText.Text = $"{gongxian} •升官所需{needGongxian}";
                    }

                    int cityCount = currentFaction.CityCount;
                    int needCity = currentFaction.shengguanxuyaochengchi;
                    if (reset || cityCount != lastCityCount || needCity != lastNeedCity)
                    {
                        lastCityCount = cityCount;
                        lastNeedCity = needCity;
                        this.CityCountText.Text = $"{cityCount} •升官所需{needCity}";
                    }

                    string factionName = currentFaction.Name;
                    int techPoint = currentFaction.TotalTechniquePoint;
                    if (reset || techPoint != lastTechPoint || factionName != lastFactionName)
                    {
                        lastTechPoint = techPoint;
                        lastFactionName = factionName;
                        this.FactionText.Text = $"{factionName} • {techPoint}";
                    }

                    int techniqueId = currentFaction.UpgradingTechnique;
                    int daysLeft = currentFaction.UpgradingDaysLeft * Session.Parameters.DayInTurn;
                    if (reset || techniqueId != lastUpgradingTech || daysLeft != lastUpgradingDays)
                    {
                        lastUpgradingTech = techniqueId;
                        lastUpgradingDays = daysLeft;
                        if (techniqueId >= 0 && scenario.GameCommonData.AllTechniques.TryGetValue(techniqueId, out var technique))
                        {
                            this.FactionTechText.Text = $"{technique.Name}•余{daysLeft}天";
                        }
                        else
                        {
                            this.FactionTechText.Text = string.Empty;
                        }
                    }
                }
                else
                {
                    this.FactionTechText.Text = string.Empty;
                    this.FactionText.Text = currentFaction.Name;
                }
            }
            else
            {
                this.FactionTechText.Text = string.Empty;
            }
        }

        internal bool IsShowing
        {
            get
            {
                return this.isShowing;
            }
            set
            {
                if (this.isShowing != value)
                {
                    this.isShowing = value;
                    if (value)
                    {
                    }
                }
            }
        }
    }
}

