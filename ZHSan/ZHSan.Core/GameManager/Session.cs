using GameGlobal;
using GameManager;
using GameObjects;
using GameObjects.ArchitectureDetail.EventEffect;
using GameObjects.Conditions;
using GameObjects.Influences;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input.Touch;
using Platforms;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using Tools;
using TroopDetailPlugin;
using WorldOfTheThreeKingdoms;
using WorldOfTheThreeKingdoms.GameScreens;

namespace GameManager
{

    public enum Difficulty
    {
        beginner,
        easy,
        normal,
        hard,
        veryhard,
        custom
    }

    public class Session
    {
        public static object WorkLock = new object();

        public Session() { }

        public static Session Current = new Session();

        public bool IsWorking = false;

        public static bool LargeContextMenu = false;

        public GameScenario Scenario { get; set; }

        public static Parameters parametersBasic = new Parameters();

        public static Parameters parametersTemp = new Parameters();

        public static Parameters Parameters
        {
            get
            {
                if (Session.Current.Scenario == null || Session.Current.Scenario.Parameters == null)
                {
                    return parametersTemp;
                }
                else
                {
                    return Session.Current.Scenario.Parameters;
                }
            }
        }

        public static GlobalVariables globalVariablesBasic = new GlobalVariables();

        public static GlobalVariables globalVariablesTemp = new GlobalVariables();

        public static GlobalVariables GlobalVariables
        {
            get
            {
                if (Session.Current.Scenario == null || Session.Current.Scenario.GlobalVariables == null)
                {
                    return globalVariablesTemp;
                }
                else
                {
                    return Session.Current.Scenario.GlobalVariables;
                }
            }
        }

        //public Parameters gameParameters = new Parameters();
        //public GlobalVariables globalVariables = new GlobalVariables();

        /// <summary>
        /// 界面排版用的逻辑宽度。电脑版开了界面缩放时是窗口宽度除以缩放倍数
        /// </summary>
        public static int ResolutionX
        {
            get
            {
                int resolutionX = 0;
                if (!String.IsNullOrEmpty(Resolution) && Resolution.Contains("*"))
                {
                    int.TryParse(Resolution.Split('*')[0].Trim(), out resolutionX);
                }
                return (int)Math.Round(resolutionX / UIScale);
            }
        }

        /// <summary>
        /// 界面排版用的逻辑高度。电脑版开了界面缩放时是窗口高度除以缩放倍数
        /// </summary>
        public static int ResolutionY
        {
            get
            {
                int resolutionY = 0;
                if (!String.IsNullOrEmpty(Resolution) && Resolution.Contains("*"))
                {
                    int.TryParse(Resolution.Split('*')[1].Trim(), out resolutionY);
                }
                return (int)Math.Round(resolutionY / UIScale);
            }
        }

        /// <summary>
        /// 电脑版的界面缩放倍数。高分辨率下整个游戏界面按这个倍数放大，排版仍按窗口大小除以倍数后的逻辑分辨率。
        /// 手机版有自己的缩放，这里固定为1
        /// </summary>
        /// <summary>
        /// 当前画面绘制时乘的缩放倍数：开始菜单固定按1280x720放大，游戏里开了缩放时按SpriteScale2放大。
        /// 自己开SpriteBatch或画布的地方用它换算，才能和游戏画面对齐
        /// </summary>
        public static Vector2 CurrentDrawScale
        {
            get
            {
                if (MainGame.mainGameScreen == null || MainGame.loadingScreen != null)
                {
                    return new Vector2(MainGame.SpriteScale1.M11, MainGame.SpriteScale1.M22);
                }
                return MainGame.disScale ? new Vector2(MainGame.SpriteScale2.M11, MainGame.SpriteScale2.M22) : Vector2.One;
            }
        }

        private static bool IsDesktop => Platform.PlatFormType == PlatFormType.Win || Platform.PlatFormType == PlatFormType.Desktop;

        public static readonly string[] AllDesktopResolutions = new string[]
        {
            "1024*768", "1280*720", "1368*768", "1440*900", "1920*1080", "2560*1440", "3840*2160"
        };

        public static readonly int[] AllDesktopUIScales = new int[] { 100, 150, 200 };

        // 开启界面缩放后，游戏内逻辑分辨率至少保留 1280*720，避免低分辨率叠加高缩放导致界面溢出
        private const int MinScaledLogicalWidth = 1280;
        private const int MinScaledLogicalHeight = 720;

        public static bool TryParseResolution(string resolution, out int width, out int height)
        {
            width = 0;
            height = 0;
            if (string.IsNullOrEmpty(resolution))
            {
                return false;
            }
            string[] parts = resolution.Split('*');
            return parts.Length == 2
                && int.TryParse(parts[0].Trim(), out width)
                && int.TryParse(parts[1].Trim(), out height)
                && width > 0
                && height > 0;
        }

        public static string[] GetAvailableDesktopResolutions()
        {
            if (!IsDesktop || Platform.Current == null || !Platform.Current.GetCurrentDisplaySize(out int maxW, out int maxH))
            {
                return AllDesktopResolutions;
            }

            var filtered = new List<string>(AllDesktopResolutions.Length);
            foreach (string res in AllDesktopResolutions)
            {
                if (TryParseResolution(res, out int w, out int h) && w <= maxW && h <= maxH)
                {
                    filtered.Add(res);
                }
            }

            if (filtered.Count == 0)
            {
                filtered.Add(maxW + "*" + maxH);
            }

            return filtered.ToArray();
        }

        public static string ClampDesktopResolution(string resolution)
        {
            string target = string.IsNullOrEmpty(resolution) ? Platform.PreferResolution : resolution;
            string[] available = GetAvailableDesktopResolutions();

            int maxW = 0;
            int maxH = 0;
            bool hasDisplaySize = IsDesktop && Platform.Current != null
                && Platform.Current.GetCurrentDisplaySize(out maxW, out maxH);

            if (TryParseResolution(target, out int w, out int h))
            {
                if (!hasDisplaySize || (w <= maxW && h <= maxH))
                {
                    return target;
                }
            }

            return available.Length > 0 ? available[available.Length - 1] : Platform.PreferResolution;
        }

        public static int[] GetAvailableDesktopUIScales(int width, int height)
        {
            var result = new List<int>(AllDesktopUIScales.Length);
            foreach (int scale in AllDesktopUIScales)
            {
                if (scale <= 100 || (width * 100 >= MinScaledLogicalWidth * scale && height * 100 >= MinScaledLogicalHeight * scale))
                {
                    result.Add(scale);
                }
            }
            if (result.Count == 0)
            {
                result.Add(100);
            }
            return result.ToArray();
        }

        public static int[] GetAvailableDesktopUIScales()
        {
            string res = ClampDesktopResolution(Resolution);
            if (TryParseResolution(res, out int w, out int h))
            {
                return GetAvailableDesktopUIScales(w, h);
            }
            return new int[] { 100 };
        }

        public static int ClampDesktopUIScale(int width, int height, int? scale)
        {
            int requested = scale ?? 100;
            int[] available = GetAvailableDesktopUIScales(width, height);
            int best = available[0];
            foreach (int candidate in available)
            {
                if (candidate <= requested)
                {
                    best = candidate;
                }
            }
            return best;
        }

        public static float UIScale
        {
            get
            {
                if (!IsDesktop || Setting.Current == null || Setting.Current.UIScale == null || Setting.Current.UIScale <= 100)
                {
                    return 1f;
                }
                return Setting.Current.UIScale.Value / 100f;
            }
        }

        public static string Resolution
        {
            get
            {
                return Setting.Current != null ? Setting.Current.Resolution : "";
            }
            set
            {
                if (!String.IsNullOrEmpty(value) && value.Contains("*"))
                {
                    if (Setting.Current != null)
                    {
                        Setting.Current.Resolution = value;
                    }
                }
            }
        }

        public static MainGame MainGame
        {
            get
            {
                return (MainGame)Platform.MainGame;
            }
        }

        public static string RealResolution = "";

        public static Dictionary<string, TextureRecs> TextureRecs;

        public ContentManager Content;
        public ContentManager FontContent;
        public ContentManager MusicContent;
        public ContentManager SoundContent;

        SpriteFont font;


        public SpriteFont Font
        {
            get
            {
                return null;
                if (font == null)
                {
                    Session.LoadFont(Setting.Current.Language);
                }
                return font;
            }
            set
            {
                font = value;
            }
        }

        public SpriteBatch SpriteBatch
        {
            get
            {
                return MainGame.SpriteBatch;
            }
        }

        public void Clear()
        {
            if (Scenario != null)
            {
                Scenario.Clear();
                Scenario = null;
            }
        }

        public static void Init()
        {
            #region 手機版采用跟PC同樣設置
            //if (Platform.PlatFormType == PlatFormType.Win)
            //{
            //    //此選項用於生成壓縮格式的劇本，以減小遊戲占用存儲空間
            //    bool BuildScenarioDataZip = false;

            //    if (BuildScenarioDataZip)
            //    {
            //        string comFile = Platform.Current.SolutionDir + @"Content\Data\Common\CommonData.json";
            //        string comFileCon = Platform.Current.ReadAllText(comFile);
            //        var common = Tools.SimpleSerializer.DeserializeJson<CommonData>(comFileCon);

            //        //var str = System.IO.File.ReadAllText(@"C:\Projects\InfluenceKind.xml");
            //        //var doc = new System.Xml.XmlDocument();
            //        //doc.LoadXml(str);

            //        //var childNodes = ((System.Xml.XmlLinkedNode)doc.FirstChild).NextSibling.ChildNodes;

            //        //foreach (System.Xml.XmlElement child in childNodes)
            //        //{
            //        //    var id = child["ID"];
            //        //    var type = child["Type"];
            //        //    var combat = child["Combat"];
            //        //    var pv = child["AIPersonValue"];
            //        //    var pvp = child["AIPersonValuePow"];

            //        //    var influ = common.AllInfluenceKinds.InfluenceKinds.FirstOrDefault(inf => inf.Key == int.Parse(id.InnerText));
            //        //    influ.Value.Type = (InfluenceType)Enum.Parse(typeof(InfluenceType), type.InnerText);
            //        //    influ.Value.Combat = combat.InnerText == "1";
            //        //    influ.Value.AIPersonValue = float.Parse(pv.InnerText);
            //        //    influ.Value.AIPersonValuePow = float.Parse(pvp.InnerText);
            //        //}

            //        string json = SimpleSerializer.SerializeJson<CommonData>(common, true);
            //        string comZipFile = Platform.Current.SolutionDir + @"Content\Data\CommonZip\CommonData.json";
            //        Platform.Current.WriteAllText(comZipFile, json);

            //        string dir = Platform.Current.SolutionDir + @"Content\Data\Scenario\";
            //        var sces = Platform.Current.GetFiles(dir);

            //        foreach (var sce in sces)
            //        {
            //            if (sce.Contains("Scenarios.json"))
            //            {
            //                continue;
            //            }

            //            string fileName = Platform.Current.GetFileNameFromPath(sce);
            //            string sceFileCon = Platform.Current.ReadAllText(dir + fileName);
            //            var scenario = Tools.SimpleSerializer.DeserializeJson<GameScenario>(sceFileCon, false);

            //            json = Tools.SimpleSerializer.SerializeJson<GameScenario>(scenario, true);
            //            string scenarioZipFile = Platform.Current.SolutionDir + @"Content\Data\ScenarioZip\" + fileName;
            //            Platform.Current.WriteAllText(scenarioZipFile, json);
            //        }
            //    }
            //}

            //bool zip = true;

            //if (Platform.PlatFormType == PlatFormType.Win || Platform.PlatFormType == PlatFormType.Desktop)
            //{
            //    zip = false;
            //}
            #endregion

            CommonData.Init();

            //if (String.IsNullOrEmpty(Setting.Current.Difficulty))
            //{
            //    if (String.IsNullOrEmpty(Session.GlobalVariables.GameDifficulty))
            //    {
            //        Setting.Current.Difficulty = Difficulty.beginner.ToString();
            //    }
            //    else
            //    {
            //        Setting.Current.Difficulty = Session.GlobalVariables.GameDifficulty;
            //    }
            //}

            //if (String.IsNullOrEmpty(Setting.Current.BattleSpeed))
            //{
            //    Setting.Current.BattleSpeed = Setting.Current.GlobalVariables.FastBattleSpeed.ToString();
            //}

            Session.LoadFont(Setting.Current.Language);

            Platform.InitGraphicsDeviceManager();

            TouchPanel.EnabledGestures = GestureType.Tap | GestureType.DoubleTap | GestureType.FreeDrag | GestureType.Flick | GestureType.Pinch;
        }

        public static void LoadContent(ContentManager content)
        {
            Current.Content = content;
            //Current.Content.RootDirectory = "Content";

            Current.FontContent = new ContentManager(Current.Content.ServiceProvider, Current.Content.RootDirectory);
            //Current.FontContent.RootDirectory = "Content";

            Current.MusicContent = new ContentManager(Current.Content.ServiceProvider, Current.Content.RootDirectory);
            //Current.MusicContent.RootDirectory = "Content";

            Current.SoundContent = new ContentManager(Current.Content.ServiceProvider, Current.Content.RootDirectory);
            //Current.SoundContent.RootDirectory = "Content";

            //LoadFont(Setting.Current.Language);
        }

        public static void LoadFont(string language)
        {
            //Session.Current.FontContent.Unload();

            TextManager.font = null;

            //此處兩種字體及大小可隨需要自由更改

            if (language == "cn" || language == "简体")
            {
                CacheManager.FontPair = new FontPair()
                {
                    Name = @"Content\Font\FZLB_GBK.TTF",
                    Size = 30,
                    Style = "",
                    Width = 30,
                    Height = 32
                };
            }
            else
            {
                CacheManager.FontPair = new FontPair()
                {
                    Name = @"Content\Font\JDFGY.TTF",
                    Size = 28,
                    Style = "",
                    Width = 28,
                    Height = 30
                };
            }

            lock (CacheManager.CacheLock)
            {
                if (CacheManager.DicTexts != null)
                {
                    CacheManager.DicTexts.Clear();
                }
            }

        }

        public static void ChangeDisplay(bool setScale)
        {
            bool isFullScreen = Setting.Current.DisplayMode == "Full";
            Platform.Current.SetFullScreen(isFullScreen);

            Platform.Current.SetOrientations();

            float screenscalex1 = 1f;
            float screenscaley1 = 1f;
#pragma warning disable CS0219 // The variable 'screenScale1' is assigned but its value is never used
            float screenScale1 = 1f;
#pragma warning restore CS0219 // The variable 'screenScale1' is assigned but its value is never used

            float screenscalex2 = 1f;
            float screenscaley2 = 1f;
#pragma warning disable CS0219 // The variable 'screenScale2' is assigned but its value is never used
            float screenScale2 = 1f;
#pragma warning restore CS0219 // The variable 'screenScale2' is assigned but its value is never used

            int width = 0;
            int height = 0;
            int backBufferWidth = 0;
            int backBufferHeight = 0;

            //Session.Resolution = "925*520";

            if (Platform.PlatFormType == PlatFormType.Win || Platform.PlatFormType == PlatFormType.Desktop)
            {
                // 分辨率不超过当前显示器最大分辨率，防止窗口撑出屏幕外无法切回
                Session.Resolution = ClampDesktopResolution(Session.Resolution);

                if (!TryParseResolution(Session.Resolution, out width, out height))
                {
                    Session.Resolution = Platform.PreferResolution;
                    TryParseResolution(Session.Resolution, out width, out height);
                }

                // 界面缩放随当前分辨率自动钳制，防止低分辨率叠加高缩放把界面挤出屏幕
                int clampedScale = ClampDesktopUIScale(width, height, Setting.Current.UIScale);
                if ((Setting.Current.UIScale ?? 100) != clampedScale)
                {
                    Setting.Current.UIScale = clampedScale;
                    TextManager.RefreshFontResolution();
                }

                backBufferWidth = width;
                backBufferHeight = height;

                // 窗口模式下确保窗口客户区连同标题栏都能完全落入屏幕可用区域（避开任务栏）
                if (!isFullScreen && Platform.Current != null
                    && Platform.Current.GetCurrentDisplayUsableBounds(out _, out _, out int usableW, out int usableH))
                {
                    Platform.Current.GetWindowBorderSizes(out int bt, out int bl, out int bb, out int br);
                    int maxClientW = Math.Max(640, usableW - bl - br);
                    int maxClientH = Math.Max(480, usableH - bt - bb);
                    if (backBufferWidth > maxClientW || backBufferHeight > maxClientH)
                    {
                        float fitRatio = Math.Min((float)maxClientW / backBufferWidth, (float)maxClientH / backBufferHeight);
                        backBufferWidth = Math.Max(640, (int)Math.Floor(backBufferWidth * fitRatio));
                        backBufferHeight = Math.Max(480, (int)Math.Floor(backBufferHeight * fitRatio));
                    }
                }
            }
            else if (Platform.PlatFormType == PlatFormType.Android || Platform.PlatFormType == PlatFormType.iOS || Platform.PlatFormType == PlatFormType.UWP)
            {
                //Platform.Current.PreparePhone();

                width = backBufferWidth = Session.MainGame.fullScreenDestination.Width;  // int.Parse(Platform.PreferResolution.Split('*')[0]);
                height = backBufferHeight = Session.MainGame.fullScreenDestination.Height;  // int.Parse(Platform.PreferResolution.Split('*')[1]);
            }

            float slope = Convert.ToSingle(width) / Convert.ToSingle(height);
            if (Platform.PlatFormType == PlatFormType.Android || Platform.PlatFormType == PlatFormType.iOS || Platform.PlatFormType == PlatFormType.UWP)
            {
                if (slope >= 1.5)
                {
                    Session.Resolution = "1000*620";  //"925*520";
                                                      //LargeContextMenu = true;
                }
                else
                {
                    Session.Resolution = "1024*768";
                }
            }

            //else if (Platform.PlatFormType == PlatFormType.iOS)
            //{
            //    screenscalex1 = Convert.ToSingle(Session.ResolutionX) / 1120f;
            //    screenscaley1 = Convert.ToSingle(Session.ResolutionY) / 630f;
            //    screenScale1 = screenscalex1 >= screenscaley1 ? screenscaley1 : screenscalex1;

            //    Platform.SetGraphicsWidthHeight(Session.ResolutionX, Session.ResolutionY);

            //    InputManager.ScaleDraw = new Vector2(1, 1);

            //    Session.MainGame.disScale = false;
            //}

            Session.RealResolution = Platform.PreferResolution = Session.Resolution;

            screenscalex1 = Convert.ToSingle(backBufferWidth) / 1280f;
            screenscaley1 = Convert.ToSingle(backBufferHeight) / 720f;

            screenscalex2 = Convert.ToSingle(backBufferWidth) / Session.ResolutionX;  // 1120f;
            screenscaley2 = Convert.ToSingle(backBufferHeight) / Session.ResolutionY;  // 630f;
            if (IsDesktop)
            {
                // 逻辑分辨率取整过，直接用缩放倍数，横竖一致不变形
                screenscalex2 = screenscaley2 = UIScale;
            }

            //screenScale = screenscalex >= screenscaley ? screenscaley : screenscalex;

            InputManager.Scale1 = new Vector2(screenscalex1, screenscaley1);


            //CoreGame.Current.SpriteScale = Matrix.CreateScale(screenScale, screenScale, 1);
            //InputManager.Scale = new Vector2(screenScale, screenScale);

            //if (Platform.PlatFormType == PlatFormType.iOS)
            //{
            //if (slope < 1.5)
            //{
            //        InputManager.Scale1 = new Vector2(Session.ResolutionX / 1280f, Session.ResolutionY / 720f);
            //        InputManager.Scale2 = Vector2.One;
            //}
            //}

            InputManager.ScaleDraw = new Vector2(1, 1);
            // 开了界面缩放时，在开始菜单里改分辨率也要按倍数放大
            if (setScale || UIScale != 1f)
            {
                InputManager.Scale2 = new Vector2(screenscalex2, screenscaley2);
                Session.MainGame.disScale = true;
            }
            else
            {
                InputManager.Scale2 = Vector2.One;
                Session.MainGame.disScale = false;
            }

            Session.MainGame.SpriteScale1 = Matrix.CreateScale(screenscalex1, screenscaley1, 1);
            Session.MainGame.SpriteScale2 = Matrix.CreateScale(screenscalex2, screenscaley2, 1);

            Platform.SetGraphicsWidthHeight(backBufferWidth, backBufferHeight);

            Platform.Current.ProcessViewChanged();

            Platform.GraphicsApplyChanges();

            if (IsDesktop)
            {
                if (!isFullScreen)
                {
                    Platform.Current.EnsureWindowInUsableBounds();
                }

                // 按实际生效的视口尺寸同步主菜单缩放与鼠标坐标，避免系统钳制窗口或全屏回退后画面裁切
                if (Platform.GraphicsDevice != null)
                {
                    int actualWidth = Platform.GraphicsDevice.Viewport.Width;
                    int actualHeight = Platform.GraphicsDevice.Viewport.Height;
                    if (actualWidth > 0 && actualHeight > 0)
                    {
                        ChangeStartDisplay(actualWidth, actualHeight);
                    }
                }
            }

            InputManager.SWidth = Session.ResolutionX;
            InputManager.SHeight = Session.ResolutionY;
            InputManager.RealScale = new Vector2(Convert.ToSingle(MainGame.fullScreenDestination.Width) / ResolutionX, Convert.ToSingle(MainGame.fullScreenDestination.Height) / ResolutionY);
        }

        public static void ChangeStartDisplay(int width, int height)
        {
            if (width <= 0 || height <= 0)
            {
                return;
            }

            float screenscalex1 = Convert.ToSingle(width) / 1280f;
            float screenscaley1 = Convert.ToSingle(height) / 720f;

            InputManager.Scale1 = new Vector2(screenscalex1, screenscaley1);

            Session.MainGame.SpriteScale1 = Matrix.CreateScale(screenscalex1, screenscaley1, 1);
        }

        public static void StartScenario(Scenario scenario, bool save)
        {
            //主菜单为单挑缓存的剧本不再需要
            WorldOfTheThreeKingdoms.GameScreens.DantiaoSelectDialog.ClearCache();

            var players = scenario.Players.Split(',').RemoveNullOrEmpty().Select(id => int.Parse(id)).NullToEmptyList();

            Session.MainGame.loadingScreen = new LoadingScreen(save  ? "" : "Start", scenario.Name);

            Session.MainGame.loadingScreen.LoadScreenEvent += (sender0, e0) =>
            {
                var mainGameScreen = new MainGameScreen();
                mainGameScreen.InitializationFileName = scenario.Name;

                if (save)
                {
                    mainGameScreen.LoadScenarioInInitialization = false;
                    //CurrentScenario. scenario.ScenarioPath;Session.MainGame.mainGameScreen.InitializationFactionIDs = players;  // scenario.SelectedFactionIDs;
                }
                else
                {
                    mainGameScreen.LoadScenarioInInitialization = true;
                    mainGameScreen.InitializationFactionIDs = players;
                    //scenario.SelectedFactionIDs;@"GameData/Scenario/" + CurrentScenario.Name + ".mdb";  // CurrentScenario. scenario.ScenarioPath;
                }

                mainGameScreen.Initialize();
                Session.MainGame.mainGameScreen = mainGameScreen;

                // 载入界面尚未关闭时即启动瓦片预加载，避免进入游戏后云层长时间停顿等待首屏瓦片
                mainGameScreen.mainMapLayer.StartLoadingThreads();
                mainGameScreen.cloudLayer.Start();

                Session.Current.Scenario.AfterInit();
            };
        }

        public static void PlayMusic(string category)
        {
            string[] songs = null;
            songs = Platform.Current.GetMODFiles(@"Content\Music\" + category, true).NullToEmptyArray();

            Platform.Current.PlaySong(songs);
            //if (songs.Length > 0)
            //{
            //    Random rd = new Random();
            //    int index = rd.Next(0, songs.Length);
            //    string song = songs[index];
            //    Platform.Current.PlaySong(song);
            //}

        }

        public static void StopSong()
        {
            Platform.Current.StopSong();
        }

    }
}

//性能优化記錄
//Stopwatch stopwatch = new Stopwatch();
//stopwatch.Start();

//var conditionKinds = new ConditionKindTable();
//foreach (var conditionKind in CommonData.Current.AllConditionKinds.ConditionKinds)
//{
//    var con = new ConditionKind();
//    con.ID = conditionKind.Value.ID;
//    con.Name = conditionKind.Value.Name;
//    conditionKinds.AddConditionKind(con);
//}
//CommonData.Current.AllConditionKinds = conditionKinds;

//foreach (var condition in CommonData.Current.AllConditions.Conditions)
//{
//    var Kind = condition.Value.Kind;
//    var con = new ConditionKind();
//    con.ID = Kind.ID;
//    con.Name = Kind.Name;
//    condition.Value.Kind = con;
//}

//var influenceKinds = new InfluenceKindTable();
//foreach (var influenceKind in CommonData.Current.AllInfluenceKinds.InfluenceKinds)
//{
//    var inf = new InfluenceKind();
//    inf.ID = influenceKind.Value.ID;
//    inf.Name = influenceKind.Value.Name;
//    influenceKinds.AddInfluenceKind(inf);
//}
//CommonData.Current.AllInfluenceKinds = influenceKinds;

//foreach (var influence in CommonData.Current.AllInfluences.Influences)
//{
//    var kind = influence.Value.Kind;
//    var inf = new InfluenceKind();
//    inf.ID = kind.ID;
//    inf.Name = kind.Name;
//    influence.Value.Kind = inf;
//}

//var eventEffectKinds = new EventEffectKindTable();
//foreach (var eventEffectKind in CommonData.Current.AllEventEffectKinds.EventEffectKinds)
//{
//    var eve = new EventEffectKind();
//    eve.ID = eventEffectKind.Value.ID;
//    eve.Name = eventEffectKind.Value.Name;
//    eventEffectKinds.AddEventEffectKind(eve);
//}
//CommonData.Current.AllEventEffectKinds = eventEffectKinds;

//foreach (var eventEffect in CommonData.Current.AllEventEffects.EventEffects)
//{
//    var kind = eventEffect.Value.Kind;
//    var eve = new EventEffectKind();
//    eve.ID = kind.ID;
//    eve.Name = kind.Name;
//    eventEffect.Value.Kind = eve;
//}

//var troopEventEffectKinds = new GameObjects.TroopDetail.EventEffect.EventEffectKindTable();
//foreach (var eventEffectKind in CommonData.Current.AllTroopEventEffectKinds.EventEffectKinds)
//{
//    var eve = new GameObjects.TroopDetail.EventEffect.EventEffectKind();
//    eve.ID = eventEffectKind.Value.ID;
//    eve.Name = eventEffectKind.Value.Name;
//    troopEventEffectKinds.AddEventEffectKind(eve);
//}
//CommonData.Current.AllTroopEventEffectKinds = troopEventEffectKinds;

//foreach (var eventEffect in CommonData.Current.AllTroopEventEffects.EventEffects)
//{
//    var kind = eventEffect.Value.Kind;
//    var eve = new GameObjects.TroopDetail.EventEffect.EventEffectKind();
//    eve.ID = kind.ID;
//    eve.Name = kind.Name;
//    eventEffect.Value.Kind = eve;
//}

//CommonData.Current.ConditionKindList = CommonData.Current.AllConditionKinds.ConditionKinds.Select(co => co.Value).ToList();
//CommonData.Current.AllConditionKinds = null;
//CommonData.Current.ConditionList = CommonData.Current.AllConditions.Conditions.Select(co => co.Value).ToList();
//CommonData.Current.AllConditions = null;

//CommonData.Current.InfluenceKindList = CommonData.Current.AllInfluenceKinds.InfluenceKinds.Select(inf => inf.Value).ToList();
//CommonData.Current.AllInfluenceKinds = null;

//CommonData.Current.InfluenceList = CommonData.Current.AllInfluences.Influences.Select(inf => inf.Value).ToList();
//CommonData.Current.AllInfluences = null;

//string str = Tools.SimpleSerializer.SerializeJson<CommonData>(CommonData.Current);

//stopwatch.Stop();
