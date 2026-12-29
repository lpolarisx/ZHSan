using GameDatas;
using GameGlobal;
using GameManager;
using GameObjects;
using GamePanels;
using GamePanels.Scrollbar;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Platforms;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Tools;

namespace WorldOfTheThreeKingdoms.GameScreens
{
    public enum MenuType
    {
        None,
        New,
        Config,
        Save,
        Setting,
        About,
        Log
    }

    public class MOD
    {
        public string ID { get; set; }

        public string Name { get; set; }

        public string Desc { get; set; }

        public string Mode { get; set; }

        public int xOffset;

        public int yOffset;

        public bool hasAnimatedStart = true;
    }

    public class MainMenuScreen
    {
        private static int h = 0;

        public List<MOD> mods = new List<MOD>();

        // 头像包，空字符串默认原版
        public List<string> portraitPacks = new List<string>() { string.Empty };

        public static MainMenuScreen Current = null;

        public MenuType MenuType = MenuType.None;

        float textGameElapsed = 0f;

        float menuTypeElapsed = 0f;

        float startElapsed = 0f;

        bool forward = true;

        Vector2 startPos = Vector2.Zero;

        bool isClosing = false;

        List<ButtonTexture> btList = null;

        List<ButtonTexture> btScenarioList = null;

        List<ButtonTexture> btSaveList = null;

        List<ButtonTexture> btSettingList = null;

        List<CheckBox> btCheckBoxList = null;
        Frame frame_about = null;
        Frame frame_log = null;
        Vector2 aboutFrameDrawScale = Vector2.Zero;
        string aboutFrameLanguage = null;
        Vector2 logFrameDrawScale = Vector2.Zero;
        string logFrameLanguage = null;

        const string AboutLinesPath = "Content/AboutLines.txt";
        const string LogLinesPath = "Content/LogLines.txt";
        // 致谢/日志面板四周与窗口边缘保持一致的30px间距（顶部黑框本身在图内下移了约28px）
        const int TextPanelMargin = 30;
        const int TextPanelDstX = TextPanelMargin;
        const int TextPanelDstWidth = 1280 - TextPanelMargin * 2;
        const int TextPanelDstY = 2;
        const int TextPanelDstHeight = 720 - TextPanelMargin - TextPanelDstY;
        const int TextFrameX = 80;
        const int TextFrameY = 78;
        const int TextFrameWidth = 1105;
        const int TextFrameHeight = 520;
        // 与更新说明弹窗（UpdateNotesDialog）保持一致的字号：16 * MenuScale 直接生成屏幕像素字形，清晰且大小适中
        const float ScrollTextBaseFontSize = 16f;

        List<LinkButton> lbSettingList = null;

        List<ButtonTexture> btConfigList1 = null;

        List<ButtonTexture> btConfigList2 = null;

        List<ButtonTexture> btConfigList3 = null;

        List<ButtonTexture> btConfigList4 = null;

        ButtonTexture btPre, btNext, btPre1, btNext1, btBack, btSelectFcation;
        bool selectfaction = false;

        int pageIndex = 1;
        int pageCount = 0;
        int pageid = 1;
        int page = 0;

        int pageIndex1 = 1;
        int pageCount1 = 0;
        int pageid1 = 1;
        int page1 = 0;

        ButtonTexture btnLog = null;

        List<Scenario> ScenarioList = new List<Scenario>();

        Scenario CurrentScenario = null;

        List<Scenario> ScenarioSaveList = new List<Scenario>();

        List<CheckBox> btScenarioSelectList = new List<CheckBox>();
        List<CheckBox> btScenarioSelectListPaged = new List<CheckBox>();

        Frame frame_PlayersList = null;
        List<CheckBox> btScenarioPlayersList = new List<CheckBox>();
        //List<ButtonTexture> btScenarioPlayersListPaged = new List<ButtonTexture>();

        string CurrentSetting = "基本";

        string[] hards1 = new string[] { "beginner", "easy", "normal", "hard", "veryhard", "custom" };
        string[] hards2 = new string[] { "入门", "初级", "上级", "超级", "修罗", "自订" };

        static readonly string[] SiegePaceKeys = new string[] { SiegeBalanceConfig.PresetFast, SiegeBalanceConfig.PresetRestrained, SiegeBalanceConfig.PresetHardcore };
        static readonly string[] SiegePaceLabels = new string[] { "快速", "标准", "硬核" };

        // 按当前显示器能力动态获取可用分辨率与界面缩放档位
        private string[] GetAvailableResolutions() => Session.GetAvailableDesktopResolutions();

        private int[] GetAvailableUIScales() => Session.GetAvailableDesktopUIScales();

        //private bool doNotSetDifficultyToCustom = false;

        NumericSetTextureF nstMusic, nstSound;

        NumericSetTextureF nstArmySpeed, nstDialogTime, nstBattleSpeed, nstAutoSaveTime, nstShowNumberAddTime, nstSpeedUp;

        NumericSetTextureF nstViewDetail, nstGeneralBattleDead, nstGeneralYun, nstFeiZiYun, nstZhaoXian, nstSearchGen, nstZaiNan, nstDayInTurn, nstSiegePace;

        NumericSetTextureF nstMaxExperience, nstMaxSkill, nstPiLeiUp, nstPiLeiDown, nstExperienceUp, nstTreasureDiscover;

        NumericSetTextureF nstFollowAttachPlus, nstFollowDefencePlus, nstSearchTime, nstGeneralChildsMax, nstGeneralChildsAppear, nstGeneralChildsSkill, nstChildsSkill, nstForbiddenDays;

        NumericSetTextureF nstNeiZheng, nstXunLian, nstBuChong, nstZiJing, nstLiangCao, nstBuDui, nstJianZhu, nstRenKou, nstWeiCheng, nstHuoYan,
                          nstMaiLiangNongYe, nstMaiLiangShangYe, nstZiJingHuanLiang, nstLiangCaoHuanZiJing, nstJiqiaoDian, nstNeiZhengZiJing, nstBuChongZiJing, nstBuChongTongZhi, nstBuChongMinXin, nstQianDuZiJing,
                          nstShuoFuZiJing, nstBaoJiangZiJing, nstJieLaoZiJing, nstPoHuaiZiJing, nstShanDongZiJing, nstLiuYanZiJing, nstBingYiShangXian, nstBingYiZengLiang, nstBuDuiJingYan, nstTongShuaiGongJi;

        NumericSetTextureF nstDianNaoChuZhan, nstDianNaoShengTao, nstDianNaoYinWanJiaHeBing,
            nstDianNaoZiJing1, nstDianNaoZiJing2, nstDianNaoLiangCao1, nstDianNaoLiangCao2, nstDianNaoBuDuiGongJi1, nstDianNaoBuDuiGongJi2,
            nstDianNaoFangYu1, nstDianNaoFangYu2, nstDianNaoShangHai1, nstDianNaoShangHai2, nstDianNaoXunLian1, nstDianNaoXunLian2,
            nstDianNaoZhengBing1, nstDianNaoZhengBing2, nstDianNaoWuJiangJingYan1, nstDianNaoWuJiangJingYan2, nstDianNaoBuDuiJingYan1, nstDianNaoBuDuiJingYan2,
            nstDianNaoKangJi1, nstDianNaoKangJi2, nstDianNaoKangWei1, nstDianNaoKangWei2, nstDianNaoEWai1, nstDianNaoEWai2;

        TextBox tbGamerName = null;
        TextBox tbBattleSpeed = null;

        ButtonTexture btnSmallResolution = null;
        ButtonTexture btnLargeResolution = null;

        // 界面缩放百分比，高分辨率下把游戏界面整体放大（可选档位随当前分辨率动态限制）
        ButtonTexture btnSmallUIScale = null;
        ButtonTexture btnLargeUIScale = null;
        // 设置页统一字号与行距，左右两列按同一行网等距排列，全部落在内框暗区(110..629)内
        const float SettingTextScale = 0.7f;
        const int SettingRowStartY = 115;
        const int SettingRowStep = 37;
        const int SettingTextOffsetY = 3;
        private static int SettingRowY(int row) => SettingRowStartY + row * SettingRowStep;

        // 界面缩放放在第一列最底行（第13行），标签与上方文字左对齐，加减号与上方滑块对齐
        const int UIScaleLeft = 195;
        const int UIScaleTop = SettingRowStartY + 13 * SettingRowStep;
        const int UIScaleMinusX = 420;
        const int UIScalePlusX = 554;

        //public ButtonTexture btnTextureAlpha = null;

        List<ButtonTexture> cbAIHardList = null;

        private int AIEncircleRank = 0;
        private int AIEncircleVar = 0;

        List<ButtonTexture> btAboutList = null;

        int textLevel = 0;

        string[] texts = new string[]
        {
        };

        string message = "";


        public MainMenuScreen()
        {
            // 不存在其他mod时，默认原版
            var originalMod = new MOD { ID = "", Name = "原版", Desc = "", Mode = "" };
            mods.Add(originalMod);

            // 存在其他mod时，添加其他mod
            List<string> dires = new List<string>();

            if (Platform.PlatFormType == PlatFormType.Android)
            {
                if (Platform.Current.DirectoryExists("MODs"))
                {
                    dires = Platform.Current.GetDirectories("MODs", false, false).NullToEmptyList();
                }
            }
            else
            {
                if (Platform.Current.DirectoryExists("MODs"))
                {
                    //分別讀取Assets/MODs與.obb中的MODs

                    var dirsBasic = Platform.Current.GetDirectoriesBasic("MODs", false, false).NullToEmptyArray();

                    var dirsExpan = Platform.Current.GetDirectoriesExpan("MODs", false, false).NullToEmptyArray();

                    dires = dirsBasic.Union(dirsExpan).NullToEmptyList();
                }
            }

            //None
            if (dires.Count > 0)
            {
                foreach (var dir in dires)
                {
                    var mod = new MOD();

                    mod.ID = Path.GetFileName(dir.Replace('\\', '/').TrimEnd('/'));

                    var modInfoPath = Path.Combine("MODs", mod.ID, $"{mod.ID}.txt");
                    var lines = Platform.Current.ReadAllLines(modInfoPath).NullToEmptyArray();

                    if (lines.Length > 0)
                    {
                        mod.Name = lines[0];
                    }

                    if (lines.Length > 1)
                    {
                        mod.Desc = lines[1];

                        if (lines.Length > 2)
                        {
                            string s = lines[2];
                            string[] s2 = s.Split(new char[] { ' ' });
                            mod.xOffset = int.Parse(s2[0]);
                            mod.yOffset = int.Parse(s2[1]);
                        }

                        if (lines.Length > 3)
                        {
                            mod.hasAnimatedStart = bool.Parse(lines[3]);
                        }
                    }

                    mods.Add(mod);
                }
            }

            MOD currentMod = mods.FirstOrDefault(x => x.ID.Equals(Setting.Current.MOD)) ?? mods.FirstOrDefault();
            Setting.Current.MOD = currentMod.ID;


            #region 获取头像包

            var portraitPackPath = @"Portraits/";
            var portraitDirNames = Platform.Current.GetDirectoryNames(portraitPackPath);
            portraitPacks.AddRange(portraitDirNames);

            // 防止修改头像包文件夹名称时，出现没有选中的情况
            var currentPortraitPack = portraitPacks.FirstOrDefault(x => x.Equals(Setting.Current.PortraitPack));
            if (currentPortraitPack == null)
            {
                Setting.Current.PortraitPack = portraitPacks.FirstOrDefault();
            }

            #endregion

            Current = this;

            // 按钮列表
            btList = new List<ButtonTexture>() { };

            var btOne = new ButtonTexture(@"Content\Textures\Resources\Start\Menu", "New", new Vector2(100 + currentMod.xOffset, 600 + currentMod.yOffset));

            btOne.OnButtonPress += (sender, e) =>
            {
                menuTypeElapsed = 0f;
                UnCheckTextBoxs();
                MenuType = MenuType.New;
                InitScenarioList();
                if (btScenarioSelectList.Count > 0)
                {
                    btScenarioSelectList[0].PressButton();
                }
            };
            btList.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\Menu", "Save", new Vector2(310 + currentMod.xOffset, 600 + currentMod.yOffset));

            btOne.OnButtonPress += (sender, e) =>
            {
                menuTypeElapsed = 0f;
                UnCheckTextBoxs();
                MenuType = MenuType.Save;
                InitScenarioSaveList();
            };
            btList.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\Menu", "Setting", new Vector2(520 + currentMod.xOffset, 600 + currentMod.yOffset));

            btOne.OnButtonPress += (sender, e) =>
            {
                menuTypeElapsed = 0f;
                UnCheckTextBoxs();
                MenuType = MenuType.Setting;
            };
            btList.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\Menu", "About", new Vector2(730 + currentMod.xOffset, 600 + currentMod.yOffset));

            btOne.OnButtonPress += (sender, e) =>
            {
                menuTypeElapsed = 0f;
                UnCheckTextBoxs();
                MenuType = MenuType.About;

                LoadAboutFrame();
            };
            btList.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\Menu", "Exit", new Vector2(940 + currentMod.xOffset, 600 + currentMod.yOffset));

            btOne.OnButtonPress += (sender, e) =>
            {
                Platform.Current.Exit();
            };
            if (Platform.PlatFormType == PlatFormType.iOS || Platform.PlatFormType == PlatFormType.UWP)
            {
                btOne.Visible = false;
            }
            btList.Add(btOne);
            
            // 新建游戏-就绪按钮
            btScenarioList = new List<ButtonTexture>();
            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\ReadyButton", "OK", new Vector2(820, 600));
            btOne.OnButtonPress += (sender, e) =>
            {
                //SoundPlayer player = new SoundPlayer("Content/Textures/Resources/SaveSelect/Open");
                //player.Play();

                Platform.Current.PlayEffect(@"Content\Sound\Open");

                if (CurrentScenario == null)
                {
                    message = "请选择剧本。";
                }
                else
                {
                    if (MenuType == MenuType.New)
                    {
                        //Session.globalVariablesTemp = Session.globalVariablesBasic.Clone();                                                      
                        Session.globalVariablesTemp = Setting.Current.GlobalVariables.Clone();                          
                        Session.parametersTemp = Session.parametersBasic.Clone();
                        InitConfig();
                        MenuType = MenuType.Config;
                    }
                    else
                    {
                        MenuType = MenuType.New;
                        Session.StartScenario(CurrentScenario, false);
                    }
                }

            };
            btScenarioList.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\ReadyButton", "Cancel", new Vector2(555, 600));
            btOne.OnButtonPress += (sender, e) =>
            {
                if (MenuType == MenuType.New)
                {
                    selectfaction = false;
                    menuTypeElapsed = 0.5f;
                }
                else
                {
                    MenuType = MenuType.New;
                }
            };
            btScenarioList.Add(btOne);

            // 载入游戏-就绪按钮
            btSaveList = new List<ButtonTexture>();
            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\ReadyButton", "Load", new Vector2(755, 615));
            btOne.OnButtonPress += (sender, e) =>
            {
                //SoundPlayer player = new SoundPlayer("Content/Textures/Resources/SaveSelect/Open");
                //player.Play();

                Platform.Current.PlayEffect(@"Content\Sound\Open");

                if (CurrentScenario == null)
                {
                    message = "请选择存档。";
                }
                else
                {
                    Session.StartScenario(CurrentScenario, true);
                }
            };
            btSaveList.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\ReadyButton", "Cancel", new Vector2(430, 615));
            btOne.OnButtonPress += (sender, e) =>
            {
                isClosing = true;
                menuTypeElapsed = 0.5f;
            };
            btSaveList.Add(btOne);

            lbSettingList = new List<LinkButton>();
            var lbOne = new LinkButton("基本")
            {
                Position = new Vector2(185, 110)
            };
            lbOne.OnButtonPress += (sender, e) =>
            {
                CurrentSetting = "基本";
                UnCheckTextBoxs();
            };
            lbSettingList.Add(lbOne);

            lbOne = new LinkButton("人物")
            {
                Position = new Vector2(185 + 80 * 1, 110)
            };
            lbOne.OnButtonPress += (sender, e) =>
            {
                CurrentSetting = "人物";
                UnCheckTextBoxs();
            };
            lbSettingList.Add(lbOne);

            lbOne = new LinkButton("参数")
            {
                Position = new Vector2(185 + 80 * 2, 110)
            };
            lbOne.OnButtonPress += (sender, e) =>
            {
                CurrentSetting = "参数";
                UnCheckTextBoxs();
            };
            lbSettingList.Add(lbOne);

            lbOne = new LinkButton("电脑")
            {
                Position = new Vector2(185 + 80 * 3, 110)
            };
            lbOne.OnButtonPress += (sender, e) =>
            {
                CurrentSetting = "电脑";
                UnCheckTextBoxs();
            };
            lbSettingList.Add(lbOne);

            // 游戏设置-就绪按钮（放在设置面板外框下方，避免遮挡右侧最底行选项）
            btSettingList = new List<ButtonTexture>();
            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\ReadyButton", "Cancel", new Vector2(800 + 180, 674));
            btOne.OnButtonPress += (sender, e) =>
            {
                UnCheckTextBoxs();

                Setting.Save();

                isClosing = true;
                menuTypeElapsed = 0.5f;
            };
            btSettingList.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(375, SettingRowY(2)))
            {
                ID = "简体中文"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                Setting.Current.Language = "cn";
                Session.LoadFont(Setting.Current.Language);
                InitSetting();
            };
            btSettingList.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(375 + 120, SettingRowY(2)))
            {
                ID = "传统中文"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                Setting.Current.Language = "tw";
                Session.LoadFont(Setting.Current.Language);
                InitSetting();
            };
            btSettingList.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(375, SettingRowY(3)))
            {
                ID = "窗口模式"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                Setting.Current.DisplayMode = "Window";
                InitSetting();
                Session.ChangeDisplay(false);
            };
            btSettingList.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(375 + 120, SettingRowY(3)))
            {
                ID = "全屏模式"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                Setting.Current.DisplayMode = "Full";
                InitSetting();
                Session.ChangeDisplay(false);
            };
            btSettingList.Add(btOne);


            int heightBase = 143;

            int height = 62;

            int left1 = 175;

            int left2 = 40 + 620;

            btConfigList1 = new List<ButtonTexture>();


            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left1, heightBase))
            {
                ID = "LiangDao"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Session.globalVariablesTemp.LiangdaoXitong = false;
                }
                else
                {
                    bt.Selected = true;
                    Session.globalVariablesTemp.LiangdaoXitong = true;
                }
            };
            btConfigList1.Add(btOne);


            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left1, heightBase + height * 0.5f))
            {
                ID = "ChuShi"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Session.globalVariablesTemp.IdealTendencyValid = false;
                }
                else
                {
                    bt.Selected = true;
                    Session.globalVariablesTemp.IdealTendencyValid = true;
                }
            };
            btConfigList1.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left1, heightBase + height * 1f))
            {
                ID = "BuDuiSuLv"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Session.globalVariablesTemp.MilitaryKindSpeedValid = false;
                }
                else
                {
                    bt.Selected = true;
                    Session.globalVariablesTemp.MilitaryKindSpeedValid = true;
                }
            };
            btConfigList1.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left1, heightBase + height * 1.5f))
            {
                ID = "DanTiaoSiWang"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Session.globalVariablesTemp.PersonDieInChallenge = false;
                }
                else
                {
                    bt.Selected = true;
                    Session.globalVariablesTemp.PersonDieInChallenge = true;
                }
            };
            btConfigList1.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left1, heightBase + height * 2f))
            {
                ID = "NianLingYouXiao"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Session.globalVariablesTemp.PersonNaturalDeath = false;
                }
                else
                {
                    bt.Selected = true;
                    Session.globalVariablesTemp.PersonNaturalDeath = true;
                }
            };
            btConfigList1.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left1, heightBase + height * 2.5f))
            {
                ID = "NianLingYingXiang"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Session.globalVariablesTemp.EnableAgeAbilityFactor = false;
                }
                else
                {
                    bt.Selected = true;
                    Session.globalVariablesTemp.EnableAgeAbilityFactor = true;
                }
            };
            btConfigList1.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left1, heightBase + height * 3f))
            {
                ID = "WuJiangDuli"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Session.globalVariablesTemp.WujiangYoukenengDuli = false;
                }
                else
                {
                    bt.Selected = true;
                    Session.globalVariablesTemp.WujiangYoukenengDuli = true;
                }
            };
            btConfigList1.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left1, heightBase + height * 3.5f))
            {
                ID = "ShiLiHeBing"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Session.globalVariablesTemp.PermitFactionMerge = false;
                }
                else
                {
                    bt.Selected = true;
                    Session.globalVariablesTemp.PermitFactionMerge = true;
                }
            };
            btConfigList1.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left1, heightBase + height * 4f))
            {
                ID = "RenKouXiaoYu"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Session.globalVariablesTemp.PopulationRecruitmentLimit = false;
                }
                else
                {
                    bt.Selected = true;
                    Session.globalVariablesTemp.PopulationRecruitmentLimit = true;
                }
            };
            btConfigList1.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left1, heightBase + height * 4.5f))
            {
                ID = "KaiQiTianYan"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Session.globalVariablesTemp.SkyEye = false;
                }
                else
                {
                    bt.Selected = true;
                    Session.globalVariablesTemp.SkyEye = true;
                }
            };
            btConfigList1.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left1, heightBase + height * 5f))
            {
                ID = "hougongAlienOnly"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Session.globalVariablesTemp.hougongAlienOnly = false;
                }
                else
                {
                    bt.Selected = true;
                    Session.globalVariablesTemp.hougongAlienOnly = true;
                }
            };
            btConfigList1.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left1, heightBase + height * 5.5f))
            {
                ID = "KaiQiZuoBi"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Session.globalVariablesTemp.EnableCheat = false;
                }
                else
                {
                    bt.Selected = true;
                    Session.globalVariablesTemp.EnableCheat = true;
                }
            };
            btConfigList1.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left1, heightBase + height * 6f))
            {
                ID = "YingHeMoshi"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Session.globalVariablesTemp.HardcoreMode = false;
                }
                else
                {
                    bt.Selected = true;
                    Session.globalVariablesTemp.HardcoreMode = true;
                }
            };
            btConfigList1.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left1, heightBase + height * 6.5f))
            {
                ID = "ShengChengZiSi"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Session.globalVariablesTemp.createChildren = false;
                }
                else
                {
                    bt.Selected = true;
                    Session.globalVariablesTemp.createChildren = true;
                }
            };
            btConfigList1.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left2, heightBase + height * 0f))
            {
                ID = "JianYiAI"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Session.globalVariablesTemp.AIQuickBattle = false;
                }
                else
                {
                    bt.Selected = true;
                    Session.globalVariablesTemp.AIQuickBattle = true;
                }
            };
            btConfigList1.Add(btOne);

            nstViewDetail = new NumericSetTextureF(0, 9, 9, null, new Vector2(left2 + 250, heightBase + height * 0.5f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 5,
                Unit = 1
            };

            nstGeneralBattleDead = new NumericSetTextureF(0, 500, 500, null, new Vector2(left2 + 250, heightBase + height * 1f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 10,
                Unit = 1
            };

            nstGeneralYun = new NumericSetTextureF(0, 300, 300, null, new Vector2(left2 + 250, heightBase + height * 1.5f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 10,
                Unit = 1
            };

            nstFeiZiYun = new NumericSetTextureF(0, 300, 300, null, new Vector2(left2 + 250, heightBase + height * 2f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 10,
                Unit = 1
            };

            nstZhaoXian = new NumericSetTextureF(0, 300, 300, null, new Vector2(left2 + 250, heightBase + height * 2.5f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 10,
                Unit = 1
            };

            nstSearchGen = new NumericSetTextureF(0, 300, 300, null, new Vector2(left2 + 250, heightBase + height * 3f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 10,
                Unit = 1
            };

            nstZaiNan = new NumericSetTextureF(0, 100000, 100000, null, new Vector2(left2 + 250, heightBase + height * 3.5f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 50000,
                Unit = 1000
            };

            nstDayInTurn = new NumericSetTextureF(1, 6, 6, null, new Vector2(left2 + 250, heightBase + height * 4f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 1,
                Unit = 1
            };

            nstSiegePace = new NumericSetTextureF(0, SiegePaceLabels.Length - 1, SiegePaceLabels.Length - 1, null, new Vector2(left2 + 250, heightBase + height * 4.5f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 1,
                Unit = 1,
                NumberTextScale = 0.85f,
                OptionLabels = SiegePaceLabels
            };

            //人物
            btConfigList2 = new List<ButtonTexture>();
            height = 62;
            heightBase = 145;
            left1 = 175;
            left2 = 670;
            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(640, heightBase + height * 0f))
            {
                ID = "XuNiShangXian",
                Scale = 0.8f
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Session.globalVariablesTemp.createChildrenIgnoreLimit = false;
                }
                else
                {
                    bt.Selected = true;
                    Session.globalVariablesTemp.createChildrenIgnoreLimit = true;
                }
            };
            btConfigList2.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(640, heightBase + 62 * 0.5f))
            {
                ID = "WuJiangGuanXi",
                Scale = 0.8f
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Session.globalVariablesTemp.EnablePersonRelations = false;
                }
                else
                {
                    bt.Selected = true;
                    Session.globalVariablesTemp.EnablePersonRelations = true;
                }
            };
            btConfigList2.Add(btOne);

            nstMaxExperience = new NumericSetTextureF(1, 300000, 300000, null, new Vector2(left1 + 220, heightBase + height * 0f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 30000,
                Unit = 1000
            };

            nstMaxSkill = new NumericSetTextureF(1, 400, 400, null, new Vector2(left1 + 220, heightBase + height * 0.5f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 150,
                Unit = 1
            };

            nstPiLeiUp = new NumericSetTextureF(0, 10, 10, null, new Vector2(left1 + 220, heightBase + height * 1f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 1,
                Unit = 1
            };

            nstPiLeiDown = new NumericSetTextureF(0, 10, 10, null, new Vector2(left1 + 220, heightBase + height * 1.5f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 2,
                Unit = 1
            };

            nstExperienceUp = new NumericSetTextureF(0, 3, 3, null, new Vector2(left1 + 220, heightBase + height * 2f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 1,
                Unit = 0.1f
            };

            nstTreasureDiscover = new NumericSetTextureF(0, 100, 100, null, new Vector2(left1 + 220, heightBase + height * 2.5f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 10,
                Unit = 1
            };

            nstFollowAttachPlus = new NumericSetTextureF(0, 1, 1, null, new Vector2(left1 + 220, heightBase + height * 3f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 0.2f,
                Unit = 0.1f
            };

            nstFollowDefencePlus = new NumericSetTextureF(0, 1, 1, null, new Vector2(left1 + 220, heightBase + height * 3.5f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 0.2f,
                Unit = 0.1f
            };

            nstSearchTime = new NumericSetTextureF(1, 30, 30, null, new Vector2(left1 + 220, heightBase + height * 4f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 10,
                Unit = 1
            };

            nstGeneralChildsMax = new NumericSetTextureF(1, 200, 200, null, new Vector2(left1 + 220, heightBase + height * 4.5f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 10,
                Unit = 1
            };

            nstGeneralChildsAppear = new NumericSetTextureF(1, 30, 30, null, new Vector2(left1 + 220, heightBase + height * 5f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 10,
                Unit = 1
            };

            nstGeneralChildsSkill = new NumericSetTextureF(0, 3, 3, null, new Vector2(left1 + 220, heightBase + height * 5.5f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 1,
                Unit = 0.1f
            };

            nstChildsSkill = new NumericSetTextureF(0, 3, 3, null, new Vector2(left1 + 220, heightBase + height * 6f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 1,
                Unit = 0.1f
            };

            nstForbiddenDays = new NumericSetTextureF(0, 3, 3, null, new Vector2(left1 + 220, heightBase + height * 6.5f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.1f
            };


            //参数

            left1 = 175 - 55;
            height = 85;
            heightBase = 150;
            nstNeiZheng = new NumericSetTextureF(0, 10, 10, null, new Vector2(left1 + 200, heightBase + height * 0f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.1f
            };

            nstXunLian = new NumericSetTextureF(0, 10, 10, null, new Vector2(left1 + 200, heightBase + 1 + height * 0.5f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.1f
            };

            nstBuChong = new NumericSetTextureF(0, 10, 10, null, new Vector2(left1 + 200, heightBase + 1 + height * 1.0f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.1f
            };

            nstZiJing = new NumericSetTextureF(0, 10, 10, null, new Vector2(left1 + 200, heightBase + 1 + height * 1.5f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.1f
            };

            nstLiangCao = new NumericSetTextureF(0, 10, 10, null, new Vector2(left1 + 200, heightBase + 2 + height * 2.0f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.1f
            };

            nstBuDui = new NumericSetTextureF(0, 10, 10, null, new Vector2(left1 + 200, heightBase + 2 + height * 2.5f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.1f
            };

            nstJianZhu = new NumericSetTextureF(0, 10, 10, null, new Vector2(left1 + 200, heightBase + 2 + height * 3f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.1f
            };

            nstRenKou = new NumericSetTextureF(0.000001f, 0.001f, 0.001f, null, new Vector2(left1 + 200, heightBase + 2 + height * 3.5f), true)
            {
                FloatNum = 5,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.00001f
            };

            nstWeiCheng = new NumericSetTextureF(0, 10, 10, null, new Vector2(left1 + 200, heightBase + 3 + height * 4f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.1f
            };

            nstHuoYan = new NumericSetTextureF(0, 10, 10, null, new Vector2(left1 + 200, heightBase + 3 + height * 4.5f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.1f
            };

            left2 = left1 + 308;

            nstMaiLiangNongYe = new NumericSetTextureF(1, 2000, 2000, null, new Vector2(left2 + 200, heightBase + height * 0f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 10,
                Unit = 10
            };

            nstMaiLiangShangYe = new NumericSetTextureF(1, 2000, 2000, null, new Vector2(left2 + 200, heightBase + 1 + height * 0.5f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 10,
                Unit = 10
            };

            nstZiJingHuanLiang = new NumericSetTextureF(1, 1000, 1000, null, new Vector2(left2 + 200, heightBase + 1 + height * 1.0f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 10,
                Unit = 1
            };

            nstLiangCaoHuanZiJing = new NumericSetTextureF(1, 5000, 5000, null, new Vector2(left2 + 200, heightBase + 1 + height * 1.5f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 10,
                Unit = 10
            };

            nstJiqiaoDian = new NumericSetTextureF(0, 3, 3, null, new Vector2(left2 + 200, heightBase + 2 + height * 2f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.1f
            };

            nstNeiZhengZiJing = new NumericSetTextureF(1, 100, 100, null, new Vector2(left2 + 200, heightBase + 2 + height * 2.5f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 10,
                Unit = 1
            };

            nstBuChongZiJing = new NumericSetTextureF(1, 100, 100, null, new Vector2(left2 + 200, heightBase + 2 + height * 3f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 10,
                Unit = 1
            };

            nstBuChongTongZhi = new NumericSetTextureF(1, 100, 100, null, new Vector2(left2 + 200, heightBase + 2 + height * 3.5f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 10,
                Unit = 1
            };

            nstBuChongMinXin = new NumericSetTextureF(1, 300, 300, null, new Vector2(left2 + 200, heightBase + 3 + height * 4f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 10,
                Unit = 1
            };

            nstQianDuZiJing = new NumericSetTextureF(1, 30000, 30000, null, new Vector2(left2 + 200, heightBase + 3 + height * 4.5f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 10,
                Unit = 100
            };

            int left3 = left2 + 315;

            nstShuoFuZiJing = new NumericSetTextureF(1, 1000, 1000, null, new Vector2(left3 + 200, heightBase + height * 0f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 10,
                Unit = 10
            };

            nstBaoJiangZiJing = new NumericSetTextureF(1, 1000, 1000, null, new Vector2(left3 + 200, heightBase + 1 + height * 0.5f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 10,
                Unit = 10
            };

            nstJieLaoZiJing = new NumericSetTextureF(1, 1000, 1000, null, new Vector2(left3 + 200, heightBase + 1 + height * 1f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 10,
                Unit = 10
            };

            nstPoHuaiZiJing = new NumericSetTextureF(1, 1000, 1000, null, new Vector2(left3 + 200, heightBase + 1 + height * 1.5f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 10,
                Unit = 10
            };

            nstShanDongZiJing = new NumericSetTextureF(1, 1000, 1000, null, new Vector2(left3 + 200, heightBase + 2 + height * 2f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 10,
                Unit = 10
            };

            nstLiuYanZiJing = new NumericSetTextureF(1, 1000, 1000, null, new Vector2(left3 + 200, heightBase + 2 + height * 2.5f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 10,
                Unit = 10
            };

            nstBingYiShangXian = new NumericSetTextureF(0, 1, 1, null, new Vector2(left3 + 200, heightBase + 2 + height * 3f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 1,
                Unit = 0.1f
            };

            nstBingYiZengLiang = new NumericSetTextureF(0, 10, 10, null, new Vector2(left3 + 200, heightBase + 2 + height * 3.5f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.1f
            };

            nstBuDuiJingYan = new NumericSetTextureF(1000, 300000, 300000, null, new Vector2(left3 + 200, heightBase + 3 + height * 4f), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 10,
                Unit = 100
            };

            nstTongShuaiGongJi = new NumericSetTextureF(0, 1, 1, null, new Vector2(left3 + 200, heightBase + 3 + height * 4.5f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.1f
            };

            left1 = 50;

            cbAIHardList = new List<ButtonTexture>();

            for (int i = 0; i < hards1.Length; i++)
            {
                var hard = hards1[i];

                btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(560 + 90 * i, 110))
                {
                    ID = hard,
                    Scale = 0.8f
                };
                btOne.OnButtonPress += (sender, e) =>
                {
                    var bt = (ButtonTexture)sender;

                    if (bt.ID == "beginner")
                    {
                        this.setDifficultyParameters(Difficulty.beginner);
                    }
                    else if (bt.ID == "easy")
                    {
                        this.setDifficultyParameters(Difficulty.easy);
                    }
                    else if (bt.ID == "normal")
                    {
                        this.setDifficultyParameters(Difficulty.normal);
                    }
                    else if (bt.ID == "hard")
                    {
                        this.setDifficultyParameters(Difficulty.hard);
                    }
                    else if (bt.ID == "veryhard")
                    {
                        this.setDifficultyParameters(Difficulty.veryhard);
                    }
                    else if (bt.ID == "custom")
                    {
                        this.setDifficultyParameters(Difficulty.custom);
                    }

                    //Setting.Current.Difficulty = ((ButtonTexture)sender).ID;
                    //InitSetting();
                };
                cbAIHardList.Add(btOne);
            }

            btConfigList4 = new List<ButtonTexture>();
            left1 = 175;
            height = 70;
            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left1, heightBase + height * 0f))
            {
                ID = "DianNaoShuoFuFuLu"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Session.globalVariablesTemp.AIAutoTakeNoFactionCaptives = false;
                }
                else
                {
                    bt.Selected = true;
                    Session.globalVariablesTemp.AIAutoTakeNoFactionCaptives = true;
                }
                setDifficultyToCustom(sender, e);
            };
            btConfigList4.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left1, heightBase + height * 0.5f))
            {
                ID = "DianNaoChengZhongWuJiang"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Session.globalVariablesTemp.AIAutoTakeNoFactionPerson = false;
                }
                else
                {
                    bt.Selected = true;
                    Session.globalVariablesTemp.AIAutoTakeNoFactionPerson = true;
                }
                setDifficultyToCustom(sender, e);
            };
            btConfigList4.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left1, heightBase + height * 1f))
            {
                ID = "DianNaoShuoFuWanJiaFuLu"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Session.globalVariablesTemp.AIAutoTakePlayerCaptives = false;
                }
                else
                {
                    bt.Selected = true;
                    Session.globalVariablesTemp.AIAutoTakePlayerCaptives = true;
                }
                setDifficultyToCustom(sender, e);
            };
            btConfigList4.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left1, heightBase + height * 1.5f))
            {
                ID = "DianNaoFuLuZhongCheng"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Session.globalVariablesTemp.AIAutoTakePlayerCaptiveOnlyUnfull = false;
                }
                else
                {
                    bt.Selected = true;
                    Session.globalVariablesTemp.AIAutoTakePlayerCaptiveOnlyUnfull = true;
                }
                setDifficultyToCustom(sender, e);
            };
            btConfigList4.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left1, heightBase + height * 2f))
            {
                ID = "DianNaoWanJiaDiRen"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Session.globalVariablesTemp.PinPointAtPlayer = false;
                }
                else
                {
                    bt.Selected = true;
                    Session.globalVariablesTemp.PinPointAtPlayer = true;
                }
                setDifficultyToCustom(sender, e);
            };
            btConfigList4.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left1, heightBase + height * 2.5f))
            {
                ID = "ShouRuSuoJianWanJia"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Session.globalVariablesTemp.internalSurplusRateForPlayer = false;
                }
                else
                {
                    bt.Selected = true;
                    Session.globalVariablesTemp.internalSurplusRateForPlayer = true;
                }
                setDifficultyToCustom(sender, e);
            };
            btConfigList4.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left1, heightBase + height * 3f))
            {
                ID = "ShouRuSuoJianDianNao"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Session.globalVariablesTemp.internalSurplusRateForAI = false;
                }
                else
                {
                    bt.Selected = true;
                    Session.globalVariablesTemp.internalSurplusRateForAI = true;
                }
                setDifficultyToCustom(sender, e);
            };
            btConfigList4.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left1, heightBase + height * 3.5f))
            {
                ID = "HuLueDianNaoZhanLue"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Session.globalVariablesTemp.IgnoreStrategyTendency = false;
                }
                else
                {
                    bt.Selected = true;
                    Session.globalVariablesTemp.IgnoreStrategyTendency = true;
                }
            };
            btConfigList4.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left1, heightBase + height * 4f))
            {
                ID = "DianNaoYouXianNengLi"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Session.globalVariablesTemp.AIExecuteBetterOfficer = false;
                }
                else
                {
                    bt.Selected = true;
                    Session.globalVariablesTemp.AIExecuteBetterOfficer = true;
                }
            };
            btConfigList4.Add(btOne);

            left2 = left2 + 120;
            int leftPlus1 = 140;
            int leftPlus2 = 200;
            int leftPlus3 = 405;
            heightBase = heightBase + 2;
            nstDianNaoChuZhan = new NumericSetTextureF(0, 1, 1, null, new Vector2(left1 + leftPlus1, heightBase + height * 4.5f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.1f
            };

            nstDianNaoShengTao = new NumericSetTextureF(0, 100, 100, null, new Vector2(left1 + leftPlus1, heightBase + height * 5f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.1f
            };

            nstDianNaoYinWanJiaHeBing = new NumericSetTextureF(-1, 1, 1, null, new Vector2(left1 + leftPlus1, heightBase + height * 5.5f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.1f
            };

            nstDianNaoZiJing1 = new NumericSetTextureF(0, 10, 10, null, new Vector2(left2 + leftPlus2, heightBase + height * 0f), true)
            {
                FloatNum = 2,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.05f
            };

            nstDianNaoZiJing2 = new NumericSetTextureF(0, 1, 1, null, new Vector2(left2 + leftPlus3, heightBase + height * 0f), true)
            {
                FloatNum = 3,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.005f
            };

            nstDianNaoLiangCao1 = new NumericSetTextureF(0, 10, 10, null, new Vector2(left2 + leftPlus2, heightBase + height * 0.5f), true)
            {
                FloatNum = 2,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.05f
            };

            nstDianNaoLiangCao2 = new NumericSetTextureF(0, 1, 1, null, new Vector2(left2 + leftPlus3, heightBase + height * 0.5f), true)
            {
                FloatNum = 3,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.005f
            };

            nstDianNaoBuDuiGongJi1 = new NumericSetTextureF(0, 10, 10, null, new Vector2(left2 + leftPlus2, heightBase + height * 1f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.1f
            };

            nstDianNaoBuDuiGongJi2 = new NumericSetTextureF(0, 1, 1, null, new Vector2(left2 + leftPlus3, heightBase + height * 1f), true)
            {
                FloatNum = 3,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.005f
            };

            nstDianNaoFangYu1 = new NumericSetTextureF(0, 10, 10, null, new Vector2(left2 + leftPlus2, heightBase + height * 1.5f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.1f
            };

            nstDianNaoFangYu2 = new NumericSetTextureF(0, 1, 1, null, new Vector2(left2 + leftPlus3, heightBase + height * 1.5f), true)
            {
                FloatNum = 3,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.005f
            };

            nstDianNaoShangHai1 = new NumericSetTextureF(0, 10, 10, null, new Vector2(left2 + leftPlus2, heightBase + height * 2f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.1f
            };

            nstDianNaoShangHai2 = new NumericSetTextureF(0, 1, 1, null, new Vector2(left2 + leftPlus3, heightBase + height * 2f), true)
            {
                FloatNum = 3,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.005f
            };

            nstDianNaoXunLian1 = new NumericSetTextureF(0, 10, 10, null, new Vector2(left2 + leftPlus2, heightBase + height * 2.5f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.1f
            };

            nstDianNaoXunLian2 = new NumericSetTextureF(0, 1, 1, null, new Vector2(left2 + leftPlus3, heightBase + height * 2.5f), true)
            {
                FloatNum = 3,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.005f
            };

            nstDianNaoZhengBing1 = new NumericSetTextureF(0, 10, 10, null, new Vector2(left2 + leftPlus2, heightBase + height * 3f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.1f
            };

            nstDianNaoZhengBing2 = new NumericSetTextureF(0, 1, 1, null, new Vector2(left2 + leftPlus3, heightBase + height * 3f), true)
            {
                FloatNum = 3,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.005f
            };

            nstDianNaoWuJiangJingYan1 = new NumericSetTextureF(0, 10, 10, null, new Vector2(left2 + leftPlus2, heightBase + height * 3.5f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.1f
            };

            nstDianNaoWuJiangJingYan2 = new NumericSetTextureF(0, 1, 1, null, new Vector2(left2 + leftPlus3, heightBase + height * 3.5f), true)
            {
                FloatNum = 3,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.005f
            };

            nstDianNaoBuDuiJingYan1 = new NumericSetTextureF(0, 10, 10, null, new Vector2(left2 + leftPlus2, heightBase + height * 4f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.1f
            };

            nstDianNaoBuDuiJingYan2 = new NumericSetTextureF(0, 1, 1, null, new Vector2(left2 + leftPlus3, heightBase + height * 4f), true)
            {
                FloatNum = 3,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.005f
            };

            nstDianNaoKangJi1 = new NumericSetTextureF(0, 10, 10, null, new Vector2(left2 + leftPlus2, heightBase + height * 4.5f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.1f
            };

            nstDianNaoKangJi2 = new NumericSetTextureF(0, 1, 1, null, new Vector2(left2 + leftPlus3, heightBase + height * 4.5f), true)
            {
                FloatNum = 3,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.005f
            };

            nstDianNaoKangWei1 = new NumericSetTextureF(0, 10, 10, null, new Vector2(left2 + leftPlus2, heightBase + height * 5f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.1f
            };

            nstDianNaoKangWei2 = new NumericSetTextureF(0, 1, 1, null, new Vector2(left2 + leftPlus3, heightBase + height * 5f), true)
            {
                FloatNum = 3,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.005f
            };

            nstDianNaoEWai1 = new NumericSetTextureF(0, 10, 10, null, new Vector2(left2 + leftPlus2, heightBase + height * 5.5f), true)
            {
                FloatNum = 1,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.1f
            };

            nstDianNaoEWai2 = new NumericSetTextureF(0, 1, 1, null, new Vector2(left2 + leftPlus3, heightBase + height * 5.5f), true)
            {
                FloatNum = 3,
                DisNumber = false,
                NowNumber = 10,
                Unit = 0.005f
            };


            //int height = 85;

            // 右侧前两行(0、1行)留空，供左侧可能包含多个选项的 MOD 与头像包横向排布
            int left = 50 + 620;
            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left, SettingRowY(2)))
            {
                ID = "CommonSound"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Setting.Current.GlobalVariables.PlayNormalSound = false;
                }
                else
                {
                    bt.Selected = true;
                    Setting.Current.GlobalVariables.PlayNormalSound = true;
                }
            };
            btSettingList.Add(btOne);

            LoadAboutFrame();

            // 演示单挑选项在设置里隐藏，默认不演示单挑（单挑功能本身保留）

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left, SettingRowY(3)))
            {
                ID = "BattleSound"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Setting.Current.GlobalVariables.PlayBattleSound = false;
                }
                else
                {
                    bt.Selected = true;
                    Setting.Current.GlobalVariables.PlayBattleSound = true;
                }
            };
            btSettingList.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left, SettingRowY(4)))
            {
                ID = "TroopVoice"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Setting.Current.GlobalVariables.TroopVoice = false;
                }
                else
                {
                    bt.Selected = true;
                    Setting.Current.GlobalVariables.TroopVoice = true;
                }
            };
            btSettingList.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left, SettingRowY(5)))
            {
                ID = "MapSmoke"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Setting.Current.GlobalVariables.DrawMapVeil = false;
                }
                else
                {
                    bt.Selected = true;
                    Setting.Current.GlobalVariables.DrawMapVeil = true;
                }
            };
            btSettingList.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left, SettingRowY(6)))
            {
                ID = "ArmyAnimation"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Setting.Current.GlobalVariables.DrawTroopAnimation = false;
                }
                else
                {
                    bt.Selected = true;
                    Setting.Current.GlobalVariables.DrawTroopAnimation = true;
                }
            };
            btSettingList.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left, SettingRowY(7)))
            {
                ID = "AttackStop"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Setting.Current.GlobalVariables.StopToControlOnAttack = false;
                }
                else
                {
                    bt.Selected = true;
                    Setting.Current.GlobalVariables.StopToControlOnAttack = true;
                }
            };
            btSettingList.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left, SettingRowY(8)))
            {
                ID = "ClickConfirm"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Setting.Current.GlobalVariables.SingleSelectionOneClick = false;
                }
                else
                {
                    bt.Selected = true;
                    Setting.Current.GlobalVariables.SingleSelectionOneClick = true;
                }
            };
            btSettingList.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left, SettingRowY(9)))
            {
                ID = "NoneNoticeSmall"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Setting.Current.GlobalVariables.NoHintOnSmallFacility = false;
                }
                else
                {
                    bt.Selected = true;
                    Setting.Current.GlobalVariables.NoHintOnSmallFacility = true;
                }
            };
            btSettingList.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left, SettingRowY(10)))
            {
                ID = "NoticePopulationMove"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Setting.Current.GlobalVariables.HintPopulation = false;
                }
                else
                {
                    bt.Selected = true;
                    Setting.Current.GlobalVariables.HintPopulation = true;
                }
            };
            btSettingList.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left, SettingRowY(11)))
            {
                ID = "NoticePopulationMove1000"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Setting.Current.GlobalVariables.HintPopulationUnder1000 = false;
                }
                else
                {
                    bt.Selected = true;
                    Setting.Current.GlobalVariables.HintPopulationUnder1000 = true;
                }
            };
            btSettingList.Add(btOne);

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left, SettingRowY(12)))
            {
                ID = "OutFocus"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Setting.Current.GlobalVariables.RunWhileNotFocused = false;
                }
                else
                {
                    bt.Selected = true;
                    Setting.Current.GlobalVariables.RunWhileNotFocused = true;
                }
            };
            btSettingList.Add(btOne);

            // 遍历mods渲染游戏设置的mod选择&事件
            for (int i = 0; i < mods.Count; i++)
            {
                var mod = mods[i];

                btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(375 + 120 * i, SettingRowY(0)))
                {
                    ID = "MOD" + mod.ID
                };

                btOne.OnButtonPress += (sender, e) =>
                {
                    btSettingList.Where(bt0 => !String.IsNullOrEmpty(bt0.ID) && bt0.ID.StartsWith("MOD")).ForEach(bt1 => { bt1.Selected = false; });

                    var bt = (ButtonTexture)sender;

                    bt.Selected = true;

                    string id = bt.ID.Replace("MOD", "");

                    if (Setting.Current.MOD != id)
                    {
                        Setting.Current.MOD = id;

                        CacheManager.Clear(CacheType.Live);

                        // 重载CommonData，不同mod的CommonData不一致，例如建筑类型表
                        CommonData.Init();
                        InitScenarioList();
                    }
                };
                btSettingList.Add(btOne);
            }

            #region 添加头像包CheckBoxs

            var portraitTextureType = "Portrait";

            for (var i = 0; i < portraitPacks.Count; i++)
            {
                btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(375 + 120 * i, SettingRowY(1)))
                {
                    ID = portraitTextureType + portraitPacks[i]
                };

                btOne.OnButtonPress += (sender, e) =>
                {
                    btSettingList.Where(x => !String.IsNullOrEmpty(x.ID) && x.ID.StartsWith(portraitTextureType)).ForEach(x => { x.Selected = false; });

                    var bt = (ButtonTexture)sender;

                    bt.Selected = true;

                    string id = bt.ID.Replace(portraitTextureType, string.Empty);

                    if (!Setting.Current.PortraitPack.Equals(id))
                    {
                        Setting.Current.PortraitPack = id;

                        CacheManager.Clear(CacheType.Live);
                    }
                };

                btSettingList.Add(btOne);
            }

            #endregion

            nstMusic = new NumericSetTextureF(0, 100, 100, null, new Vector2(420, SettingRowY(5)), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = Setting.Current.MusicVolume
            };

            nstSound = new NumericSetTextureF(0, 100, 100, null, new Vector2(420, SettingRowY(6)), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = Setting.Current.SoundVolume
            };

            nstDialogTime = new NumericSetTextureF(0, 20, 20, null, new Vector2(420, SettingRowY(7)), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 1,
                Unit = 1
            };

            nstBattleSpeed = new NumericSetTextureF(0, 10, 10, null, new Vector2(420, SettingRowY(8)), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 1,
                Unit = 1
            };

            nstArmySpeed = new NumericSetTextureF(0, 10, 10, null, new Vector2(420, SettingRowY(9)), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 1,
                Unit = 1
            };

            nstShowNumberAddTime = new NumericSetTextureF(0, 10, 10, null, new Vector2(420, SettingRowY(11)), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 1,
                Unit = 1
            };

            nstSpeedUp = new NumericSetTextureF(1, 10, 10, null, new Vector2(420, SettingRowY(12)), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 1,
                Unit = 1
            };

            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(165, SettingRowY(10)))
            {
                ID = "AutoSave"
            };
            btOne.OnButtonPress += (sender, e) =>
            {
                var bt = (ButtonTexture)sender;
                if (bt.Selected)
                {
                    bt.Selected = false;
                    Setting.Current.GlobalVariables.doAutoSave = false;
                }
                else
                {
                    bt.Selected = true;
                    Setting.Current.GlobalVariables.doAutoSave = true;
                }
            };
            btSettingList.Add(btOne);
            nstAutoSaveTime = new NumericSetTextureF(0, 60, 60, null, new Vector2(420, SettingRowY(10)), true)
            {
                IntMode = true,
                DisNumber = false,
                NowNumber = 10,
                Unit = 1
            };

            tbBattleSpeed = new TextBox(TextBoxStyle.Small, "")
            {
                TextBoxMode = TextBoxMode.Normal,
                MaxLength = 5,
                Position = new Vector2(150, 120 + 60 * 2)
            };
            tbBattleSpeed.Text = Setting.Current.GlobalVariables.FastBattleSpeed.ToString();
            tbBattleSpeed.OnTextBoxSelected += (sender, e) =>
            {
                UnCheckTextBoxs();
                tbBattleSpeed.Selected = true;
            };

            btnSmallResolution = new ButtonTexture(@"Content\Textures\Resources\Start\NumberSetS", "Minus", null)
            {
                Position = new Vector2(407, SettingRowY(4)),
                Scale = 0.8f
            };
            btnSmallResolution.OnButtonPress += (sender, e) =>
            {
                string nextRes = this.GetStepResolution(-1);
                if (!string.IsNullOrEmpty(nextRes))
                {
                    Setting.Current.Resolution = nextRes;
                    Session.ChangeDisplay(false);
                }
            };

            btnLargeResolution = new ButtonTexture(@"Content\Textures\Resources\Start\NumberSetS", "Plus", null)
            {
                Position = new Vector2(560, SettingRowY(4)),
                Scale = 0.8f
            };
            btnLargeResolution.OnButtonPress += (sender, e) =>
            {
                string nextRes = this.GetStepResolution(1);
                if (!string.IsNullOrEmpty(nextRes))
                {
                    Setting.Current.Resolution = nextRes;
                    Session.ChangeDisplay(false);
                }
            };

            // 界面缩放的按钮位置在LayoutUIScaleRow里按文字宽度排
            btnSmallUIScale = new ButtonTexture(@"Content\Textures\Resources\Start\NumberSetS", "Minus", null)
            {
                Position = new Vector2(600, 280),
                Scale = 0.8f
            };
            btnSmallUIScale.OnButtonPress += (sender, e) => this.ChangeUIScale(-1);

            btnLargeUIScale = new ButtonTexture(@"Content\Textures\Resources\Start\NumberSetS", "Plus", null)
            {
                Position = new Vector2(660, 280),
                Scale = 0.8f
            };
            btnLargeUIScale.OnButtonPress += (sender, e) => this.ChangeUIScale(1);

            //btnTextureAlpha = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(50, 120 + 85 * 5f))
            //{
            //    ID = "AutoSave"
            //};
            //btnTextureAlpha.OnButtonPress += (sender, e) =>
            //{
            //    var bt = (ButtonTexture)sender;
            //    if (bt.Selected)
            //    {
            //        bt.Selected = false;
            //        Setting.Current.GlobalVariables.doAutoSave = false;
            //    }
            //    else
            //    {
            //        bt.Selected = true;
            //        Setting.Current.GlobalVariables.doAutoSave = true;
            //    }
            //};

            tbGamerName = new TextBox(TextBoxStyle.Small, "")
            {
                MaxLength = 20,
                Position = new Vector2(150, 120 + 60 * 4)
            };

            //if (Platform.PlatFormType == PlatFormType.Win)
            //{
            //    tbGamerName.TextBoxMode = TextBoxMode.Normal;
            //}
            //else
            //{
            //    tbGamerName.TextBoxMode = TextBoxMode.Chinese;
            //}

            //tbGamerName.Text = Setting.Current.GamerName;
            //tbGamerName.OnTextBoxSelected += (sender, e) =>
            //{
            //    UnCheckTextBoxs();
            //    tbGamerName.Selected = true;
            //};
            
            // 游戏鸣谢/日志-返回按钮（右侧与滚动条右沿对齐，底部留出与边框一致的呼吸间距）
            btAboutList = new List<ButtonTexture>();
            btOne = new ButtonTexture(@"Content\Textures\Resources\Start\ReadyButton", "Cancel", new Vector2(1063, 618));
            btOne.OnButtonPress += (sender, e) =>
            {
                isClosing = true;
                menuTypeElapsed = 0.5f;
            };
            btAboutList.Add(btOne);

            btBack = new ButtonTexture(@"Content\Textures\Resources\Start\back-alpha", "back", new Vector2(730, 600)) { Scale = 0.6f };
            btBack.OnButtonPress += (sender, e) =>
            {
                isClosing = true;
                menuTypeElapsed = 0.5f;
            };

            btSelectFcation = new ButtonTexture(@"Content\Textures\Resources\Start\select-alpha", "select", new Vector2(950, 600)) { Scale = 0.6f };
            btSelectFcation.OnButtonPress += (sender, e) =>
            {
                selectfaction = true;
                //frame_PlayersList.ContentContorls.ForEach(bt =>
                //{
                //    CheckBox checkBox = bt as CheckBox;
                //    int index = frame_PlayersList.ContentContorls.IndexOf(checkBox);
                //    Color color = checkBox.Selected ? Color.Yellow : Color.White;
                //    if (index >= 0)
                //    {
                //        var Name = CurrentScenario.Names.Split(',').NullToEmptyArray()[index];
                //        var leader = CurrentScenario.LeaderNames.Split(',').NullToEmptyArray()[index];
                //        var Reputation = CurrentScenario.Reputations.Split(',').NullToEmptyArray()[index];
                //        var ArchitectureCount = CurrentScenario.ArchitectureCounts.Split(',').NullToEmptyArray()[index];
                //        var CapitalName = CurrentScenario.CapitalNames.Split(',').NullToEmptyArray()[index];
                //        var Population = CurrentScenario.Populations.Split(',').NullToEmptyArray()[index];
                //        var MilitaryCount = CurrentScenario.MilitaryCounts.Split(',').NullToEmptyArray()[index];
                //        var Fund = CurrentScenario.Funds.Split(',').NullToEmptyArray()[index];
                //        var Food = CurrentScenario.Foods.Split(',').NullToEmptyArray()[index];
                //        var LeaderPic = CurrentScenario.LeaderPics.Split(',').NullToEmptyArray()[index];
                //        checkBox.Scale = 0.7f;
                //        checkBox.Text = string.Format("{0},{1},{2},{3},{4},{5},{6},{7},{8}", Name, leader, Reputation, ArchitectureCount, CapitalName, Population, MilitaryCount, Fund, Food);
                //        if (checkBox.MouseOver)
                //        {
                //            CacheManager.DrawAvatar(@"Content\Textures\GameComponents\PersonPortrait\Images\Default\" + LeaderPic + ".jpg", new Rectangle(221, 81, 191, 191), Color.White , false, true, TextureShape.None, null);
                //        }
                //    }
                //});
                //frame_PlayersList.ReCalcuateCanvasSize();
                menuTypeElapsed = 0.5f;
            };

            btPre = new ButtonTexture(@"Content\Textures\Resources\Start\next-alpha", "Left", new Vector2(200, 625))
            {
                Enable = false
            };
            btPre.OnButtonPress += (sender, e) =>
            {
                if (pageIndex > 1)
                {
                    pageIndex--;
                }

            };

            btNext = new ButtonTexture(@"Content\Textures\Resources\Start\next-alpha", "Right", new Vector2(500, 625))
            {
                Enable = false
            };
            btNext.OnButtonPress += (sender, e) =>
            {
                if (pageIndex < pageCount)
                {
                    pageIndex++;
                }

            };

            btPre1 = new ButtonTexture(@"Content\Textures\Resources\Start\next-alpha", "Left", new Vector2(860, 612))
            {
                Enable = false
            };
            btPre1.OnButtonPress += (sender, e) =>
            {
                if (pageIndex1 > 1)
                {
                    pageIndex1--;
                }

            };

            btNext1 = new ButtonTexture(@"Content\Textures\Resources\Start\next-alpha", "Right", new Vector2(860 + 120, 612))
            {
                Enable = false
            };
            btNext1.OnButtonPress += (sender, e) =>
            {
                if (pageIndex1 < pageCount1)
                {
                    pageIndex1++;
                }
            };

            btnLog = new ButtonTexture(@"Content\Textures\Resources\Dantiao\Button", "Button", new Vector2(860 + 260, 650))
            {
                //Visible = Platform.PlatFormType == PlatFormType.Win ? false : true
            };
            btnLog.OnButtonPress += (sender, e) =>
            {
                menuTypeElapsed = 0f;
                UnCheckTextBoxs();
                LoadLogFrame();
                MenuType = MenuType.Log;
            };

            InitSetting();
        }

        private Frame BuildScrollTextFrame(string filePath, string errLabel, float? preserveScrollRatio = null)
        {
            var frame = new Frame(new Vector2(TextFrameX, TextFrameY), new Rectangle(0, 0, TextFrameWidth, TextFrameHeight), null, 1f, FrameScrollbarType.Vertical);
            frame.FixedBackground = false;
            frame.UseScreenPixelCanvas = true;
            frame.CanvasRightPadding = 0;
            frame.CanvasBottomPadding = 16;

            string text = "";
            try
            {
                if (Platform.Current.FileExists(filePath))
                {
                    text = String.Join(System.Environment.NewLine, Platform.Current.LoadTexts(filePath));
                }
            }
            catch (Exception ex)
            {
                WebTools.TakeWarnMsg($"读取{errLabel}文本失败:" + filePath, "MainMenuScreen.BuildScrollTextFrame:", ex);
            }

            float fontSize = ScrollTextBaseFontSize * MyraUI.MenuScale;
            frame.AddContentContorl(TextContent.CreateUnscaled(Vector2.Zero, text, frame, fontSize, Color.White, autoWrap: true, rightPaddingPx: 16f));

            if (preserveScrollRatio.HasValue)
            {
                var vBar = frame.Scrollbars.FirstOrDefault(sb => sb.scrollbarType == ScrollbarType.Vertical);
                if (vBar != null)
                {
                    vBar.Value = preserveScrollRatio.Value;
                }
            }

            return frame;
        }

        private void LoadAboutFrame(float? preserveScrollRatio = null)
        {
            frame_about?.Dispose();
            frame_about = BuildScrollTextFrame(AboutLinesPath, "致谢", preserveScrollRatio);
            aboutFrameDrawScale = Session.CurrentDrawScale;
            aboutFrameLanguage = Setting.Current.Language;
        }

        private void LoadLogFrame(float? preserveScrollRatio = null)
        {
            frame_log?.Dispose();
            frame_log = BuildScrollTextFrame(LogLinesPath, "日志", preserveScrollRatio);
            logFrameDrawScale = Session.CurrentDrawScale;
            logFrameLanguage = Setting.Current.Language;
        }

        private void EnsureScrollTextFrameFresh(bool isLog)
        {
            Vector2 currentDrawScale = Session.CurrentDrawScale;
            string currentLang = Setting.Current.Language;

            if (isLog)
            {
                if (frame_log == null || logFrameDrawScale != currentDrawScale || logFrameLanguage != currentLang)
                {
                    float? ratio = frame_log?.Scrollbars.FirstOrDefault(sb => sb.scrollbarType == ScrollbarType.Vertical)?.Value;
                    LoadLogFrame(ratio);
                }
            }
            else
            {
                if (frame_about == null || aboutFrameDrawScale != currentDrawScale || aboutFrameLanguage != currentLang)
                {
                    float? ratio = frame_about?.Scrollbars.FirstOrDefault(sb => sb.scrollbarType == ScrollbarType.Vertical)?.Value;
                    LoadAboutFrame(ratio);
                }
            }
        }

        private void DrawTextPanelBackground(float alpha, bool isLog)
        {
            Texture2D tex = CacheManager.LoadTextureForDraw(@"Content\Textures\Resources\Start\gratitudemenu-alpha.png", out _);
            if (tex != null && !tex.IsDisposed)
            {
                // 裁掉原图左右不对称的透明边（左1px、右7px），使左右下以及上边框都与窗口保持一致的30px间距
                int srcFrameLeft = (int)Math.Round(tex.Width * (1f / 1524f));
                int srcFrameRight = (int)Math.Round(tex.Width * (1517f / 1524f));
                int srcFrameWidth = srcFrameRight - srcFrameLeft;

                Color drawColor = Color.White * alpha;
                var spriteBatch = Session.Current.SpriteBatch;

                Rectangle ScaleRect(Rectangle rect)
                {
                    if (CacheManager.Scale == Vector2.One)
                    {
                        return rect;
                    }
                    return new Rectangle(
                        Convert.ToInt16(rect.X * CacheManager.Scale.X),
                        Convert.ToInt16(rect.Y * CacheManager.Scale.Y),
                        Convert.ToInt16(rect.Width * CacheManager.Scale.X),
                        Convert.ToInt16(rect.Height * CacheManager.Scale.Y));
                }

                if (!isLog)
                {
                    spriteBatch.Draw(
                        tex,
                        ScaleRect(new Rectangle(TextPanelDstX, TextPanelDstY, TextPanelDstWidth, TextPanelDstHeight)),
                        new Rectangle(srcFrameLeft, 0, srcFrameWidth, tex.Height),
                        drawColor);
                }
                else
                {
                    // 复用致谢界面的底框，把左上角带“游戏鸣谢”的区域替换成同样式的干净上边框
                    int srcTitleLeft = (int)Math.Round(tex.Width * (74f / 1524f));
                    int srcTitleRight = (int)Math.Round(tex.Width * (420f / 1524f));
                    int srcTitleBottom = (int)Math.Round(tex.Height * (84f / 974f));
                    int srcCleanLeft = (int)Math.Round(tex.Width * (700f / 1524f));
                    int srcCleanWidth = srcTitleRight - srcTitleLeft;

                    int dstTitleLeft = TextPanelDstX + (int)Math.Round((float)TextPanelDstWidth * (srcTitleLeft - srcFrameLeft) / srcFrameWidth);
                    int dstTitleRight = TextPanelDstX + (int)Math.Round((float)TextPanelDstWidth * (srcTitleRight - srcFrameLeft) / srcFrameWidth);
                    int dstTitleBottom = TextPanelDstY + (int)Math.Round((float)TextPanelDstHeight * srcTitleBottom / tex.Height);

                    spriteBatch.Draw(tex, ScaleRect(new Rectangle(TextPanelDstX, TextPanelDstY, dstTitleLeft - TextPanelDstX, dstTitleBottom - TextPanelDstY)), new Rectangle(srcFrameLeft, 0, srcTitleLeft - srcFrameLeft, srcTitleBottom), drawColor);
                    spriteBatch.Draw(tex, ScaleRect(new Rectangle(dstTitleLeft, TextPanelDstY, dstTitleRight - dstTitleLeft, dstTitleBottom - TextPanelDstY)), new Rectangle(srcCleanLeft, 0, srcCleanWidth, srcTitleBottom), drawColor);
                    spriteBatch.Draw(tex, ScaleRect(new Rectangle(dstTitleRight, TextPanelDstY, TextPanelDstX + TextPanelDstWidth - dstTitleRight, dstTitleBottom - TextPanelDstY)), new Rectangle(srcTitleRight, 0, srcFrameRight - srcTitleRight, srcTitleBottom), drawColor);
                    spriteBatch.Draw(tex, ScaleRect(new Rectangle(TextPanelDstX, dstTitleBottom, TextPanelDstWidth, TextPanelDstY + TextPanelDstHeight - dstTitleBottom)), new Rectangle(srcFrameLeft, srcTitleBottom, srcFrameWidth, tex.Height - srcTitleBottom), drawColor);
                }
            }

            if (isLog)
            {
                const string title = "游戏日志";
                const float titleScale = 1.2f;
                var titleBounds = CacheManager.CalculateTextBounds(Session.Current.Font, title, Vector2.Zero, titleScale)[0];
                var titlePos = new Vector2(TextPanelDstX + 89f - titleBounds.X, 30f - titleBounds.Height() / 2f - titleBounds.Y);
                Color outlineColor = Color.Black * alpha;
                CacheManager.DrawString(Session.Current.Font, title, titlePos + new Vector2(-2, 0), outlineColor, 0f, Vector2.Zero, titleScale, SpriteEffects.None, 0f);
                CacheManager.DrawString(Session.Current.Font, title, titlePos + new Vector2(2, 0), outlineColor, 0f, Vector2.Zero, titleScale, SpriteEffects.None, 0f);
                CacheManager.DrawString(Session.Current.Font, title, titlePos + new Vector2(0, -2), outlineColor, 0f, Vector2.Zero, titleScale, SpriteEffects.None, 0f);
                CacheManager.DrawString(Session.Current.Font, title, titlePos + new Vector2(0, 2), outlineColor, 0f, Vector2.Zero, titleScale, SpriteEffects.None, 0f);
                CacheManager.DrawString(Session.Current.Font, title, titlePos + new Vector2(-1, -1), outlineColor, 0f, Vector2.Zero, titleScale, SpriteEffects.None, 0f);
                CacheManager.DrawString(Session.Current.Font, title, titlePos + new Vector2(1, -1), outlineColor, 0f, Vector2.Zero, titleScale, SpriteEffects.None, 0f);
                CacheManager.DrawString(Session.Current.Font, title, titlePos + new Vector2(-1, 1), outlineColor, 0f, Vector2.Zero, titleScale, SpriteEffects.None, 0f);
                CacheManager.DrawString(Session.Current.Font, title, titlePos + new Vector2(1, 1), outlineColor, 0f, Vector2.Zero, titleScale, SpriteEffects.None, 0f);
                CacheManager.DrawString(Session.Current.Font, title, titlePos, Color.White * alpha, 0f, Vector2.Zero, titleScale, SpriteEffects.None, 0f);
            }
        }

        /// <summary>
        /// 主菜单里正在进行的单挑，结束后回到主菜单首页
        /// </summary>
        ScreenLayers.DantiaoLayer dantiaoLayer = null;

        public bool IsDantiaoShowing => dantiaoLayer != null;

        /// <summary>
        /// 单挑弹窗里点了开始：直接在主菜单里单挑，不载入大地图。双方主将交手，其余为候补
        /// </summary>
        private void StartDantiao(Scenario dantiaoScenario, List<Person> left, List<Person> right)
        {
            Session.globalVariablesTemp = Setting.Current.GlobalVariables.Clone();
            Session.parametersTemp = Session.parametersBasic.Clone();

            MenuType = MenuType.None;
            selectfaction = false;

            dantiaoLayer = ScreenLayers.DantiaoLayer.CreateForMenu(left, right, () =>
            {
                dantiaoLayer = null;
                Session.PlayMusic("Start");
            });
        }

        /// <summary>
        /// 单挑画面按游戏画面的逻辑分辨率绘制，窗体外是黑底
        /// </summary>
        private void DrawDantiao()
        {
            dantiaoLayer.Draw();

            if (Platform.PlatFormType == PlatFormType.Win || Platform.PlatFormType == PlatFormType.Desktop || Platform.PlatFormType == PlatFormType.UWP && !Platform.IsMobile)
            {
                if (!Platform.Current.ApplyHardwareCursor(@"Content\Textures\Resources\MouseArrow\Normal.png"))
                {
                    CacheManager.Draw(@"Content\Textures\Resources\MouseArrow\Normal.png", InputManager.Position, null, Color.White, SpriteEffects.None, Vector2.One, 0f);
                }
            }
        }

        private string GetStepResolution(int step)
        {
            string[] available = this.GetAvailableResolutions();
            if (available.Length == 0)
            {
                return null;
            }

            int index = Array.IndexOf(available, Setting.Current.Resolution);
            if (index >= 0)
            {
                int nextIndex = index + step;
                return nextIndex >= 0 && nextIndex < available.Length ? available[nextIndex] : null;
            }

            if (!Session.TryParseResolution(Setting.Current.Resolution, out int curW, out int curH))
            {
                return step < 0 ? available[0] : available[available.Length - 1];
            }

            long curArea = (long)curW * curH;
            if (step < 0)
            {
                for (int i = available.Length - 1; i >= 0; i--)
                {
                    if (Session.TryParseResolution(available[i], out int w, out int h)
                        && ((long)w * h < curArea || ((long)w * h == curArea && w < curW)))
                    {
                        return available[i];
                    }
                }
                return null;
            }

            for (int i = 0; i < available.Length; i++)
            {
                if (Session.TryParseResolution(available[i], out int w, out int h)
                    && ((long)w * h > curArea || ((long)w * h == curArea && w > curW)))
                {
                    return available[i];
                }
            }
            return null;
        }

        private int GetUIScaleIndex(int[] availableScales)
        {
            int scale = Setting.Current.UIScale ?? 100;
            int index = Array.IndexOf(availableScales, scale);
            if (index >= 0)
            {
                return index;
            }
            int best = 0;
            for (int i = 0; i < availableScales.Length; i++)
            {
                if (availableScales[i] <= scale)
                {
                    best = i;
                }
            }
            return best;
        }

        private const string UIScaleLabel = "界面缩放";

        private static string UIScaleText(int scale)
        {
            return scale + "%";
        }

        // 界面缩放的减号、加号与上方滑块的减号、加号对齐
        private void LayoutUIScaleRow()
        {
            btnSmallUIScale.Position = new Vector2(UIScaleMinusX, UIScaleTop);
            btnLargeUIScale.Position = new Vector2(UIScalePlusX, UIScaleTop);
        }

        private void ChangeUIScale(int step)
        {
            int[] availableScales = this.GetAvailableUIScales();
            int index = this.GetUIScaleIndex(availableScales) + step;
            if (index < 0 || index >= availableScales.Length)
            {
                return;
            }
            Setting.Current.UIScale = availableScales[index];
            TextManager.RefreshFontResolution();
            Session.ChangeDisplay(false);
        }

        void UnCheckTextBoxs()
        {
            message = "";
            tbGamerName.Selected = tbBattleSpeed.Selected = false;
        }

        void InitScenarioList()
        {
            string file = Platform.Current.GetMODFile(@"Content\Data\Scenario\Scenarios.json");

            pageIndex = pageIndex1 = 1;

            btScenarioSelectList = new List<CheckBox>();

            btScenarioPlayersList = new List<CheckBox>();
            CurrentScenario = null;

            ScenarioList = SimpleSerializer.DeserializeJsonFile<List<Scenario>>(file, false);
            //var str = SimpleSerializer.SerializeJson(ScenarioList, false, true, true);

            #region 预处理剧本列表信息

            frame_PlayersList?.Dispose();
            frame_PlayersList = new Frame(new Vector2(0, 151), new Rectangle(0, 0, 1030, 410), null, 1f, FrameScrollbarType.Vertical);
            foreach (var sce in ScenarioList)
            {
                var btOne = new CheckBox(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", string.Format("{0}{1}", sce.Title.WordsSubString(15), sce.Time), null)
                {
                    ID = sce.Name,
                    bounds = new List<FontStashSharp.Bounds>()
                };
                btOne.OnButtonPress += (sender, e) =>
                {
                    string id = ((CheckBox)sender).ID;

                    btScenarioSelectList.ForEach(bt => bt.Selected = false);

                    ((CheckBox)sender).Selected = true;

                    CurrentScenario = ScenarioList.FirstOrDefault(sc => sc.Name == id);

                    var iDs = CurrentScenario.IDs.Split(',').NullToEmptyList();
                    var names = CurrentScenario.Names.Split(',').NullToEmptyList();

                    // 切换或重新选择剧本时，不能保留上一份势力控件。
                    // 否则隐藏列表中已经勾选的势力仍会写入 Players。
                    btScenarioPlayersList = new List<CheckBox>();

                    //每次选剧本都会新建框架，旧框架的画布和滚动条材质要先释放
                    frame_PlayersList?.Dispose();
                    frame_PlayersList = new Frame(new Vector2(0, 151), new Rectangle(0, 0, 1030, 410), null, 1f, FrameScrollbarType.Vertical);
                    frame_PlayersList.FixedBackground = false;
                    frame_PlayersList.CanvasRightPadding = 1030;
                    for (int i = 0; i < iDs.Count; i++)
                    {
                        var id0 = iDs[i];
                        var contentCheckBox = new CheckBox(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", "", new Vector2(480, 24 * i), frame_PlayersList)
                        {
                            ViewTextColor = Color.White,
                            ID = id0
                        };

                        contentCheckBox.OnButtonPress += (sender1, e1) =>
                        {
                            var bt = (CheckBox)sender1;
                            bt.Selected = !bt.Selected;
                        };
                        btScenarioPlayersList.Add(contentCheckBox);
                        var Name = CurrentScenario.Names.Split(',').NullToEmptyArray()[i].WordsSubString2(4);
                        var leader = CurrentScenario.LeaderNames.Split(',').NullToEmptyArray()[i].WordsSubString2(3);
                        var Reputation = CurrentScenario.Reputations.Split(',').NullToEmptyArray()[i].WordsSubString2(3);
                        var ArchitectureCount = CurrentScenario.ArchitectureCounts.Split(',').NullToEmptyArray()[i].WordsSubString2(2);
                        var CapitalName = CurrentScenario.CapitalNames.Split(',').NullToEmptyArray()[i].WordsSubString2(3);
                        var Population = CurrentScenario.Populations.Split(',').NullToEmptyArray()[i].WordsSubString2(8);
                        var MilitaryCount = CurrentScenario.MilitaryCounts.Split(',').NullToEmptyArray()[i].WordsSubString2(3);
                        var Fund = CurrentScenario.Funds.Split(',').NullToEmptyArray()[i].WordsSubString2(8);
                        var Food = CurrentScenario.Foods.Split(',').NullToEmptyArray()[i];
                        //var LeaderPic = CurrentScenario.LeaderPics.Split(',').NullToEmptyArray()[i];
                        contentCheckBox.Scale = 0.65f;
                        contentCheckBox.ViewTextScale = 1f;
                        contentCheckBox.offsetText = new Vector2(-10, 0);
                        contentCheckBox.AlignTexts.Add(new AlignText(new Vector2(0, 0), Name));
                        contentCheckBox.AlignTexts.Add(new AlignText(new Vector2(70, 0), leader));
                        contentCheckBox.AlignTexts.Add(new AlignText(new Vector2(130, 0), Reputation));
                        contentCheckBox.AlignTexts.Add(new AlignText(new Vector2(175, 0), ArchitectureCount));
                        contentCheckBox.AlignTexts.Add(new AlignText(new Vector2(205, 0), CapitalName));
                        contentCheckBox.AlignTexts.Add(new AlignText(new Vector2(250, 0), Population));
                        contentCheckBox.AlignTexts.Add(new AlignText(new Vector2(340, 0), MilitaryCount));
                        contentCheckBox.AlignTexts.Add(new AlignText(new Vector2(385, 0), Fund));
                        contentCheckBox.AlignTexts.Add(new AlignText(new Vector2(450, 0), Food));
                        frame_PlayersList.AddContentContorl(contentCheckBox);
                    }

                    pageIndex1 = 1;
                };
                btScenarioSelectList.Add(btOne);
            }

            //var sces = new List<Scenario>();
            //var files = Platform.Current.GetFiles(path).NullToEmptyList().Where(fi => fi.EndsWith(".mdb")).NullToEmptyList();
            //foreach (var fi in files)
            //{
            //    var sce = GetScenario(fi);
            //    sces.Add(sce);
            //}
            //var sers = SimpleSerializer.SerializeJson(sces, true).TranslationWords(false, false);


            #endregion
        }

        private void setDifficultyParameters(Difficulty d)
        {
            //doNotSetDifficultyToCustom = true;

            //nstDianNaoChuZhan, , ,

            //btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left1, heightBase + height * 3.5f))
            //{
            //    ID = "HuLueDianNaoZhanLue"
            //};
            //btOne.OnButtonPress += (sender, e) =>
            //{
            //    var bt = (ButtonTexture)sender;
            //    if (bt.Selected)
            //    {
            //        bt.Selected = false;
            //        Session.globalVariablesTemp.IgnoreStrategyTendency = false;
            //    }
            //    else
            //    {
            //        bt.Selected = true;
            //        Session.globalVariablesTemp.IgnoreStrategyTendency = true;
            //    }
            //};
            //btConfigList4.Add(btOne);

            //btOne = new ButtonTexture(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", new Vector2(left1, heightBase + height * 4f))
            //{
            //    ID = "DianNaoYouXianNengLi"
            //};
            //btOne.OnButtonPress += (sender, e) =>
            //{
            //    var bt = (ButtonTexture)sender;
            //    if (bt.Selected)
            //    {
            //        bt.Selected = false;
            //        Session.globalVariablesTemp.AIExecuteBetterOfficer = false;
            //    }
            //    else
            //    {
            //        bt.Selected = true;
            //        Session.globalVariablesTemp.AIExecuteBetterOfficer = true;
            //    }
            //};
            //btConfigList4.Add(btOne);

            changeDifficultySelection(d);

            switch (d)
            {
                case Difficulty.beginner:

                    this.nstDianNaoZiJing1.NowNumber = 0.85f;
                    this.nstDianNaoLiangCao1.NowNumber = 0.85f;
                    this.nstDianNaoShangHai1.NowNumber = 0.7f;
                    this.nstDianNaoBuDuiGongJi1.NowNumber = 0.7f;
                    this.nstDianNaoFangYu1.NowNumber = 0.7f;
                    this.nstDianNaoZhengBing1.NowNumber = 0.7f;
                    this.nstDianNaoXunLian1.NowNumber = 0.7f;
                    this.nstDianNaoWuJiangJingYan1.NowNumber = 0.7f;
                    this.nstDianNaoBuDuiJingYan1.NowNumber = 0.7f;
                    this.nstDianNaoKangJi1.NowNumber = 0;
                    this.nstDianNaoKangWei1.NowNumber = 0;
                    this.nstDianNaoZiJing2.NowNumber = 0.0f;
                    this.nstDianNaoLiangCao2.NowNumber = 0.0f;
                    this.nstDianNaoShangHai2.NowNumber = 0.0f;
                    this.nstDianNaoBuDuiGongJi2.NowNumber = 0.0f;
                    this.nstDianNaoFangYu2.NowNumber = 0.0f;
                    this.nstDianNaoZhengBing2.NowNumber = 0.0f;
                    this.nstDianNaoXunLian2.NowNumber = 0.0f;
                    this.nstDianNaoWuJiangJingYan2.NowNumber = 0.0f;
                    this.nstDianNaoBuDuiJingYan2.NowNumber = 0.0f;
                    this.nstDianNaoKangJi2.NowNumber = 0.0f;
                    this.nstDianNaoKangWei2.NowNumber = 0.0f;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoWanJiaDiRen").Selected = false;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "ShouRuSuoJianWanJia").Selected = false;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "ShouRuSuoJianDianNao").Selected = false;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoShuoFuFuLu").Selected = false;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoChengZhongWuJiang").Selected = false;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoShuoFuWanJiaFuLu").Selected = false;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoFuLuZhongCheng").Selected = false;
                    Session.globalVariablesTemp.PinPointAtPlayer = false;
                    Session.globalVariablesTemp.internalSurplusRateForPlayer = false;
                    Session.globalVariablesTemp.internalSurplusRateForAI = false;
                    Session.globalVariablesTemp.AIAutoTakeNoFactionCaptives = false;
                    Session.globalVariablesTemp.AIAutoTakeNoFactionPerson = false;
                    Session.globalVariablesTemp.AIAutoTakePlayerCaptives = false;
                    Session.globalVariablesTemp.AIAutoTakePlayerCaptiveOnlyUnfull = false;
                    Session.globalVariablesTemp.GameDifficulty = "beginner";

                    this.nstDianNaoShengTao.NowNumber = 0;
                    this.nstDianNaoEWai1.NowNumber = 1.0f;
                    this.nstDianNaoEWai2.NowNumber = 0.0f;

                    this.nstDianNaoYinWanJiaHeBing.NowNumber = -1f;
                    this.AIEncircleRank = 0;
                    this.AIEncircleVar = 0;

                    break;
                case Difficulty.easy:

                    this.nstDianNaoZiJing1.NowNumber = 1.05f;
                    this.nstDianNaoLiangCao1.NowNumber = 1.0f;
                    this.nstDianNaoShangHai1.NowNumber = 1.0f;
                    this.nstDianNaoBuDuiGongJi1.NowNumber = 1.0f;
                    this.nstDianNaoFangYu1.NowNumber = 1.0f;
                    this.nstDianNaoZhengBing1.NowNumber = 1.2f;
                    this.nstDianNaoXunLian1.NowNumber = 1.3f;
                    this.nstDianNaoWuJiangJingYan1.NowNumber = 1.0f;
                    this.nstDianNaoBuDuiJingYan1.NowNumber = 1.5f;
                    this.nstDianNaoKangJi1.NowNumber = 0;
                    this.nstDianNaoKangWei1.NowNumber = 0;
                    this.nstDianNaoZiJing2.NowNumber = 0.0f;
                    this.nstDianNaoLiangCao2.NowNumber = 0.0f;
                    this.nstDianNaoShangHai2.NowNumber = 0.0f;
                    this.nstDianNaoBuDuiGongJi2.NowNumber = 0.0f;
                    this.nstDianNaoFangYu2.NowNumber = 0.0f;
                    this.nstDianNaoZhengBing2.NowNumber = 0.0f;
                    this.nstDianNaoXunLian2.NowNumber = 0.0f;
                    this.nstDianNaoWuJiangJingYan2.NowNumber = 0.0f;
                    this.nstDianNaoBuDuiJingYan2.NowNumber = 0.02f;
                    this.nstDianNaoKangJi2.NowNumber = 0.0f;
                    this.nstDianNaoKangWei2.NowNumber = 0.0f;

                    btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoWanJiaDiRen").Selected = false;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "ShouRuSuoJianWanJia").Selected = false;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "ShouRuSuoJianDianNao").Selected = false;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoShuoFuFuLu").Selected = false;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoChengZhongWuJiang").Selected = false;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoShuoFuWanJiaFuLu").Selected = false;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoFuLuZhongCheng").Selected = false;
                    Session.globalVariablesTemp.PinPointAtPlayer = false;
                    Session.globalVariablesTemp.internalSurplusRateForPlayer = false;
                    Session.globalVariablesTemp.internalSurplusRateForAI = false;
                    Session.globalVariablesTemp.AIAutoTakeNoFactionCaptives = false;
                    Session.globalVariablesTemp.AIAutoTakeNoFactionPerson = false;
                    Session.globalVariablesTemp.AIAutoTakePlayerCaptives = false;
                    Session.globalVariablesTemp.AIAutoTakePlayerCaptiveOnlyUnfull = false;
                    Session.globalVariablesTemp.GameDifficulty = "easy";

                    this.nstDianNaoShengTao.NowNumber = 0;
                    this.nstDianNaoEWai1.NowNumber = 1.0f;
                    this.nstDianNaoEWai2.NowNumber = 0.0f;
                    this.nstDianNaoYinWanJiaHeBing.NowNumber = -1f;
                    this.AIEncircleRank = 15;
                    this.AIEncircleVar = 15;
                    break;

                case Difficulty.normal:

                    this.nstDianNaoZiJing1.NowNumber = 1.35f;
                    this.nstDianNaoLiangCao1.NowNumber = 1.25f;
                    this.nstDianNaoShangHai1.NowNumber = 1.1f;
                    this.nstDianNaoBuDuiGongJi1.NowNumber = 1.0f;
                    this.nstDianNaoFangYu1.NowNumber = 1.1f;
                    this.nstDianNaoZhengBing1.NowNumber = 1.8f;
                    this.nstDianNaoXunLian1.NowNumber = 1.8f;
                    this.nstDianNaoWuJiangJingYan1.NowNumber = 1.0f;
                    this.nstDianNaoBuDuiJingYan1.NowNumber = 2.5f;
                    this.nstDianNaoKangJi1.NowNumber = 0f;
                    this.nstDianNaoKangWei1.NowNumber = 0f;
                    this.nstDianNaoZiJing2.NowNumber = 0.02f;
                    this.nstDianNaoLiangCao2.NowNumber = 0.015f;
                    this.nstDianNaoShangHai2.NowNumber = 0.005f;
                    this.nstDianNaoBuDuiGongJi2.NowNumber = 0.0f;
                    this.nstDianNaoFangYu2.NowNumber = 0.01f;
                    this.nstDianNaoZhengBing2.NowNumber = 0.05f;
                    this.nstDianNaoXunLian2.NowNumber = 0.05f;
                    this.nstDianNaoWuJiangJingYan2.NowNumber = 0.0f;
                    this.nstDianNaoBuDuiJingYan2.NowNumber = 0.05f;
                    this.nstDianNaoKangJi2.NowNumber = 0.0f;
                    this.nstDianNaoKangWei2.NowNumber = 0.0f;

                    btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoWanJiaDiRen").Selected = false;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "ShouRuSuoJianWanJia").Selected = false;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "ShouRuSuoJianDianNao").Selected = false;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoShuoFuFuLu").Selected = true;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoChengZhongWuJiang").Selected = true;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoShuoFuWanJiaFuLu").Selected = false;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoFuLuZhongCheng").Selected = false;
                    Session.globalVariablesTemp.PinPointAtPlayer = false;
                    Session.globalVariablesTemp.internalSurplusRateForPlayer = false;
                    Session.globalVariablesTemp.internalSurplusRateForAI = false;
                    Session.globalVariablesTemp.AIAutoTakeNoFactionCaptives = true;
                    Session.globalVariablesTemp.AIAutoTakeNoFactionPerson = true;
                    Session.globalVariablesTemp.AIAutoTakePlayerCaptives = false;
                    Session.globalVariablesTemp.AIAutoTakePlayerCaptiveOnlyUnfull = false;
                    Session.globalVariablesTemp.GameDifficulty = "normal";

                    this.nstDianNaoShengTao.NowNumber = 0f;
                    this.nstDianNaoEWai1.NowNumber = 1.0f;
                    this.nstDianNaoEWai2.NowNumber = 0.01f;

                    this.nstDianNaoYinWanJiaHeBing.NowNumber = -1f;

                    this.AIEncircleRank = 30;
                    this.AIEncircleVar = 30;

                    break;

                case Difficulty.hard:

                    this.nstDianNaoZiJing1.NowNumber = 1.75f;
                    this.nstDianNaoLiangCao1.NowNumber = 1.6f;
                    this.nstDianNaoShangHai1.NowNumber = 1.6f;
                    this.nstDianNaoBuDuiGongJi1.NowNumber = 1.35f;
                    this.nstDianNaoFangYu1.NowNumber = 1.35f;
                    this.nstDianNaoZhengBing1.NowNumber = 3.0f;
                    this.nstDianNaoXunLian1.NowNumber = 3.0f;
                    this.nstDianNaoWuJiangJingYan1.NowNumber = 1.0f;
                    this.nstDianNaoBuDuiJingYan1.NowNumber = 3.5f;
                    this.nstDianNaoKangJi1.NowNumber = 0f;
                    this.nstDianNaoKangWei1.NowNumber = 0f;
                    this.nstDianNaoZiJing2.NowNumber = 0.03f;
                    this.nstDianNaoLiangCao2.NowNumber = 0.025f;
                    this.nstDianNaoShangHai2.NowNumber = 0.02f;
                    this.nstDianNaoBuDuiGongJi2.NowNumber = 0.0f;
                    this.nstDianNaoFangYu2.NowNumber = 0.05f;
                    this.nstDianNaoZhengBing2.NowNumber = 0.1f;
                    this.nstDianNaoXunLian2.NowNumber = 0.1f;
                    this.nstDianNaoWuJiangJingYan2.NowNumber = 0.0f;
                    this.nstDianNaoBuDuiJingYan2.NowNumber = 0.1f;
                    this.nstDianNaoKangJi2.NowNumber = 0.1f;
                    this.nstDianNaoKangWei2.NowNumber = 0.1f;

                    btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoWanJiaDiRen").Selected = false;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "ShouRuSuoJianWanJia").Selected = false;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "ShouRuSuoJianDianNao").Selected = false;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoShuoFuFuLu").Selected = true;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoChengZhongWuJiang").Selected = true;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoShuoFuWanJiaFuLu").Selected = true;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoFuLuZhongCheng").Selected = true;
                    Session.globalVariablesTemp.PinPointAtPlayer = false;
                    Session.globalVariablesTemp.internalSurplusRateForPlayer = false;
                    Session.globalVariablesTemp.internalSurplusRateForAI = false;
                    Session.globalVariablesTemp.AIAutoTakeNoFactionCaptives = true;
                    Session.globalVariablesTemp.AIAutoTakeNoFactionPerson = true;
                    Session.globalVariablesTemp.AIAutoTakePlayerCaptives = true;
                    Session.globalVariablesTemp.AIAutoTakePlayerCaptiveOnlyUnfull = true;
                    Session.globalVariablesTemp.GameDifficulty = "hard";

                    this.nstDianNaoShengTao.NowNumber = 10f;
                    this.nstDianNaoEWai1.NowNumber = 1.0f;
                    this.nstDianNaoEWai2.NowNumber = 0.0f;

                    this.nstDianNaoYinWanJiaHeBing.NowNumber = -1f;

                    this.AIEncircleRank = 70;
                    this.AIEncircleVar = 30;

                    break;

                case Difficulty.veryhard:

                    this.nstDianNaoZiJing1.NowNumber = 2.3f;
                    this.nstDianNaoLiangCao1.NowNumber = 2.1f;
                    this.nstDianNaoShangHai1.NowNumber = 3.0f;
                    this.nstDianNaoBuDuiGongJi1.NowNumber = 1.5f;
                    this.nstDianNaoFangYu1.NowNumber = 3.0f;
                    this.nstDianNaoZhengBing1.NowNumber = 5.0f;
                    this.nstDianNaoXunLian1.NowNumber = 5.0f;
                    this.nstDianNaoWuJiangJingYan1.NowNumber = 1.0f;
                    this.nstDianNaoBuDuiJingYan1.NowNumber = 4.0f;
                    this.nstDianNaoKangJi1.NowNumber = 0f;
                    this.nstDianNaoKangWei1.NowNumber = 0f;
                    this.nstDianNaoZiJing2.NowNumber = 0.04f;
                    this.nstDianNaoLiangCao2.NowNumber = 0.035f;
                    this.nstDianNaoShangHai2.NowNumber = 0.05f;
                    this.nstDianNaoBuDuiGongJi2.NowNumber = 0.02f;
                    this.nstDianNaoFangYu2.NowNumber = 0.2f;
                    this.nstDianNaoZhengBing2.NowNumber = 0.2f;
                    this.nstDianNaoXunLian2.NowNumber = 0.2f;
                    this.nstDianNaoWuJiangJingYan2.NowNumber = 0.0f;
                    this.nstDianNaoBuDuiJingYan2.NowNumber = 0.1f;
                    this.nstDianNaoKangJi2.NowNumber = 0.2f;
                    this.nstDianNaoKangWei2.NowNumber = 0.2f;

                    btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoWanJiaDiRen").Selected = false;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "ShouRuSuoJianWanJia").Selected = false;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "ShouRuSuoJianDianNao").Selected = false;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoShuoFuFuLu").Selected = true;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoChengZhongWuJiang").Selected = true;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoShuoFuWanJiaFuLu").Selected = true;
                    btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoFuLuZhongCheng").Selected = true;
                    Session.globalVariablesTemp.PinPointAtPlayer = false;
                    Session.globalVariablesTemp.internalSurplusRateForPlayer = false;
                    Session.globalVariablesTemp.internalSurplusRateForAI = false;
                    Session.globalVariablesTemp.AIAutoTakeNoFactionCaptives = true;
                    Session.globalVariablesTemp.AIAutoTakeNoFactionPerson = true;
                    Session.globalVariablesTemp.AIAutoTakePlayerCaptives = true;
                    Session.globalVariablesTemp.AIAutoTakePlayerCaptiveOnlyUnfull = true;
                    Session.globalVariablesTemp.GameDifficulty = "veryhard";

                    this.nstDianNaoShengTao.NowNumber = 10f;
                    this.nstDianNaoEWai1.NowNumber = 1.0f;
                    this.nstDianNaoEWai2.NowNumber = 0.0f;

                    this.nstDianNaoYinWanJiaHeBing.NowNumber = -1f;

                    this.AIEncircleRank = 100;
                    this.AIEncircleVar = 0;

                    break;

                case Difficulty.custom:
                    Session.globalVariablesTemp.GameDifficulty = "custom";
                    break;
            }
            //doNotSetDifficultyToCustom = false;
        }

        private void setDifficultyToCustom(object sender, EventArgs e)
        {
            //if (!doNotSetDifficultyToCustom)
            //{
            changeDifficultySelection(Difficulty.custom);
            Session.globalVariablesTemp.GameDifficulty = "custom";
            //}
        }

        private void changeDifficultySelection(Difficulty d)
        {
            cbAIHardList.ForEach(bt => bt.Selected = false);

            switch (d)
            {
                case Difficulty.beginner: cbAIHardList.FirstOrDefault(cb => cb.ID == "beginner").Selected = true; break;
                case Difficulty.easy: cbAIHardList.FirstOrDefault(cb => cb.ID == "easy").Selected = true; break;
                case Difficulty.normal: cbAIHardList.FirstOrDefault(cb => cb.ID == "normal").Selected = true; break;
                case Difficulty.hard: cbAIHardList.FirstOrDefault(cb => cb.ID == "hard").Selected = true; break;
                case Difficulty.veryhard: cbAIHardList.FirstOrDefault(cb => cb.ID == "veryhard").Selected = true; break;
                case Difficulty.custom: cbAIHardList.FirstOrDefault(cb => cb.ID == "custom").Selected = true; break;
                default: cbAIHardList.FirstOrDefault(cb => cb.ID == "custom").Selected = true; break;
            }
        }

        public void InitScenarioSaveList()
        {
            pageIndex = pageIndex1 = 1;

            btScenarioSelectList = new List<CheckBox>();

            btScenarioPlayersList = new List<CheckBox>();

            ScenarioList = GameScenario.LoadScenarioSaves();

            CurrentScenario = null;

            foreach (var sce in ScenarioList)
            {
                var btOne = new CheckBox(@"Content\Textures\Resources\Start\CheckBox", "CheckBox", "", null)
                {
                    ID = sce.Name,
                    bounds = new List<FontStashSharp.Bounds>()
                };
                if (ScenarioList.IndexOf(sce) == 0)
                {
                    btOne.AlignTexts.Add(new AlignText(new Vector2(-120, 0), "自动"));
                    // CacheManager.DrawString(Session.Current.Font, "自动", new Vector2(260, 77), PlatformColor.DarkRed);
                }
                btOne.AlignTexts.Add(new AlignText(new Vector2(-60, 0), ScenarioList.IndexOf(sce).ToString()));
                if (sce != null && !String.IsNullOrEmpty(sce.Title))
                {
                    if (!String.IsNullOrEmpty(sce.Mod))
                    {
                        btOne.AlignTexts.Add(new AlignText(new Vector2(540, 0), sce.Mod.ToString()));
                    }
                    btOne.AlignTexts.Add(new AlignText(new Vector2(10, 2), sce.Title.WordsSubString(25)));
                    btOne.AlignTexts.Add(new AlignText(new Vector2(270, 2), sce.Time.ToSeasonDate()));
                    btOne.AlignTexts.Add(new AlignText(new Vector2(410, 2), sce.Info));
                    if (int.TryParse(sce.PlayTime, out int playTime))
                        btOne.AlignTexts.Add(new AlignText(new Vector2(510, 2), string.Format("{0}{1}{2}{3}{4}", "(", (playTime / 60 / 60), ":", (playTime / 60 % 60), ")")));
                }
                else
                {
                    btOne.Enable = false;
                    //CacheManager.DrawString(Session.Current.Font, "暂无进度", bt.Position + new Vector2(45 + 100, 2), Color.Black * alpha);

                    btOne.AlignTexts.Add(new AlignText(new Vector2(45 + 100, 2), "暂无进度"));
                }
                btOne.OnButtonPress += (sender, e) =>
                {
                    string id = ((CheckBox)sender).ID;

                    btScenarioSelectList.ForEach(bt => bt.Selected = false);

                    ((CheckBox)sender).Selected = true;

                    CurrentScenario = ScenarioList.FirstOrDefault(sc => sc.Name == id);

                    //pageIndex = 1;
                };
                btScenarioSelectList.Add(btOne);
            }

        }

        //Scenario GetScenario(string fileName)
        //{
        //    OleDbConnectionStringBuilder builder = new OleDbConnectionStringBuilder
        //    {
        //        DataSource = fileName,
        //        Provider = "Microsoft.Jet.OLEDB.4.0"
        //    };
        //    OleDbConnection dbConnection = new OleDbConnection(builder.ConnectionString);

        //    OleDbCommand command = new OleDbCommand("Select * From GameSurvey", dbConnection);
        //    dbConnection.Open();
        //    OleDbDataReader reader = command.ExecuteReader();
        //    reader.Read();

        //    var sce = new Scenario()
        //    {
        //        Name = Path.GetFileNameWithoutExtension(fileName),
        //        Title = reader["Title"].ToString(),
        //        Time = String.Format("{0}-{1}-{2}", reader["GYear"].ToString(), reader["GMonth"].ToString(), reader["GDay"].ToString()),
        //        Desc = reader["Description"].ToString(),
        //        Create = reader["SaveTime"].ToString(),
        //        Info = reader["PlayerInfo"].ToString(),
        //        First = reader["JumpPosition"].ToString()
        //    };

        //    dbConnection.Close();

        //    var faction = GameScenario.GetGameScenarioFactions(dbConnection);

        //    sce.IDs = String.Join(",", faction.GameObjects.Select(go => (go as Faction).ID.ToString()));

        //    sce.Names = String.Join(",", faction.GameObjects.Select(go => (go as Faction).Name.ToString()).ToArray());

        //    //string gameScenarioSurveyText = GameScenario.GetGameScenarioSurveyText(dbConnection);
        //    return sce;
        //}

        void InitConfig()
        {
            //基本

            btConfigList1.FirstOrDefault(bt => bt.ID == "LiangDao").Selected = Session.globalVariablesTemp.LiangdaoXitong;

            btConfigList1.FirstOrDefault(bt => bt.ID == "ChuShi").Selected = Session.globalVariablesTemp.IdealTendencyValid;

            btConfigList1.FirstOrDefault(bt => bt.ID == "BuDuiSuLv").Selected = Session.globalVariablesTemp.MilitaryKindSpeedValid;

            btConfigList1.FirstOrDefault(bt => bt.ID == "DanTiaoSiWang").Selected = Session.globalVariablesTemp.PersonDieInChallenge;

            btConfigList1.FirstOrDefault(bt => bt.ID == "NianLingYouXiao").Selected = (bool)Session.globalVariablesTemp.PersonNaturalDeath;

            btConfigList1.FirstOrDefault(bt => bt.ID == "NianLingYingXiang").Selected = (bool)Session.globalVariablesTemp.EnableAgeAbilityFactor;

            btConfigList1.FirstOrDefault(bt => bt.ID == "WuJiangDuli").Selected = (bool)Session.globalVariablesTemp.WujiangYoukenengDuli;

            btConfigList1.FirstOrDefault(bt => bt.ID == "ShiLiHeBing").Selected = (bool)Session.globalVariablesTemp.PermitFactionMerge;

            btConfigList1.FirstOrDefault(bt => bt.ID == "RenKouXiaoYu").Selected = (bool)Session.globalVariablesTemp.PopulationRecruitmentLimit;

            btConfigList1.FirstOrDefault(bt => bt.ID == "KaiQiTianYan").Selected = (bool)Session.globalVariablesTemp.SkyEye;

            btConfigList1.FirstOrDefault(bt => bt.ID == "KaiQiZuoBi").Selected = (bool)Session.globalVariablesTemp.EnableCheat;

            btConfigList1.FirstOrDefault(bt => bt.ID == "YingHeMoshi").Selected = (bool)Session.globalVariablesTemp.HardcoreMode;

            btConfigList1.FirstOrDefault(bt => bt.ID == "ShengChengZiSi").Selected = (bool)Session.globalVariablesTemp.createChildren;

            btConfigList1.FirstOrDefault(bt => bt.ID == "JianYiAI").Selected = (bool)Session.globalVariablesTemp.AIQuickBattle;

            btConfigList1.FirstOrDefault(bt => bt.ID == "hougongAlienOnly").Selected = (bool)Session.globalVariablesTemp.hougongAlienOnly;

            nstViewDetail.NowNumber = Session.globalVariablesTemp.TabListDetailLevel;

            nstGeneralBattleDead.NowNumber = Session.globalVariablesTemp.OfficerDieInBattleRate;

            nstGeneralYun.NowNumber = Session.globalVariablesTemp.getChildrenRate;

            nstFeiZiYun.NowNumber = Session.globalVariablesTemp.hougongGetChildrenRate;

            nstZhaoXian.NowNumber = Session.globalVariablesTemp.ZhaoXianSuccessRate;

            nstSearchGen.NowNumber = Session.globalVariablesTemp.CreateRandomOfficerChance;

            nstZaiNan.NowNumber = Session.globalVariablesTemp.zainanfashengjilv;

            nstDayInTurn.NowNumber = Session.parametersTemp.DayInTurn;

            string currentSiegePace = string.IsNullOrWhiteSpace(Session.globalVariablesTemp.SiegePacePreset)
                ? (CommonData.Current?.SiegeBalanceConfig?.ActivePreset ?? SiegeBalanceConfig.PresetRestrained)
                : Session.globalVariablesTemp.SiegePacePreset;
            string normalizedSiegePace = SiegeBalanceConfig.NormalizePresetKey(currentSiegePace);
            Session.globalVariablesTemp.SiegePacePreset = normalizedSiegePace;
            int siegePaceIdx = Array.IndexOf(SiegePaceKeys, normalizedSiegePace);
            nstSiegePace.NowNumber = siegePaceIdx >= 0 ? siegePaceIdx : 1;

            //人物

            btConfigList2.FirstOrDefault(bt => bt.ID == "XuNiShangXian").Selected = (bool)Session.globalVariablesTemp.createChildrenIgnoreLimit;

            btConfigList2.FirstOrDefault(bt => bt.ID == "WuJiangGuanXi").Selected = (bool)Session.globalVariablesTemp.EnablePersonRelations;

            nstMaxExperience.NowNumber = Session.globalVariablesTemp.maxExperience;

            nstMaxSkill.NowNumber = Session.globalVariablesTemp.MaxAbility;

            nstPiLeiUp.NowNumber = Session.globalVariablesTemp.TirednessIncrease;

            nstPiLeiDown.NowNumber = Session.globalVariablesTemp.TirednessDecrease;

            nstExperienceUp.NowNumber = Session.parametersTemp.AbilityExperienceRate;

            nstTreasureDiscover.NowNumber = Session.parametersTemp.FindTreasureChance;

            nstFollowAttachPlus.NowNumber = Session.parametersTemp.FollowedLeaderOffenceRateIncrement;

            nstFollowDefencePlus.NowNumber = Session.parametersTemp.FollowedLeaderDefenceRateIncrement;

            nstSearchTime.NowNumber = Session.parametersTemp.SearchDays;

            nstGeneralChildsMax.NowNumber = Session.globalVariablesTemp.OfficerChildrenLimit;

            nstGeneralChildsAppear.NowNumber = Session.globalVariablesTemp.ChildrenAvailableAge;

            nstGeneralChildsSkill.NowNumber = Session.globalVariablesTemp.CreatedOfficerAbilityFactor;

            nstChildsSkill.NowNumber = Session.globalVariablesTemp.ChildrenAbilityFactor;

            nstForbiddenDays.NowNumber = Session.globalVariablesTemp.ProhibitFactionAgainstDestroyer;


            //參數

            nstNeiZheng.NowNumber = Session.parametersTemp.InternalRate;

            nstXunLian.NowNumber = Session.parametersTemp.TrainingRate;

            nstBuChong.NowNumber = Session.parametersTemp.RecruitmentRate;

            nstZiJing.NowNumber = Session.parametersTemp.FundRate;

            nstLiangCao.NowNumber = Session.parametersTemp.FoodRate;

            nstBuDui.NowNumber = Session.parametersTemp.TroopDamageRate;

            nstJianZhu.NowNumber = Session.parametersTemp.ArchitectureDamageRate;

            nstRenKou.NowNumber = Session.parametersTemp.DefaultPopulationDevelopingRate;

            nstWeiCheng.NowNumber = Session.parametersTemp.SurroundArchitectureDominationUnit;

            nstHuoYan.NowNumber = Session.parametersTemp.FireDamageScale;

            nstMaiLiangNongYe.NowNumber = Session.parametersTemp.BuyFoodAgriculture;

            nstMaiLiangShangYe.NowNumber = Session.parametersTemp.SellFoodCommerce;

            nstZiJingHuanLiang.NowNumber = Session.parametersTemp.FundToFoodMultiple;

            nstLiangCaoHuanZiJing.NowNumber = Session.parametersTemp.FoodToFundDivisor;

            nstJiqiaoDian.NowNumber = Session.globalVariablesTemp.TechniquePointMultiple;

            nstNeiZhengZiJing.NowNumber = Session.parametersTemp.InternalFundCost;

            nstBuChongZiJing.NowNumber = Session.parametersTemp.RecruitmentFundCost;

            nstBuChongTongZhi.NowNumber = Session.parametersTemp.RecruitmentDomination;

            nstBuChongMinXin.NowNumber = Session.parametersTemp.RecruitmentMorale;

            nstQianDuZiJing.NowNumber = Session.parametersTemp.ChangeCapitalCost;

            nstShuoFuZiJing.NowNumber = Session.parametersTemp.ConvincePersonCost;

            nstBaoJiangZiJing.NowNumber = Session.parametersTemp.RewardPersonCost;

            nstJieLaoZiJing.NowNumber = Session.parametersTemp.JailBreakArchitectureCost;

            nstPoHuaiZiJing.NowNumber = Session.parametersTemp.DestroyArchitectureCost;

            nstShanDongZiJing.NowNumber = Session.parametersTemp.InstigateArchitectureCost;

            nstLiuYanZiJing.NowNumber = Session.parametersTemp.GossipArchitectureCost;

            nstBingYiShangXian.NowNumber = Session.parametersTemp.MilitaryPopulationCap;

            nstBingYiZengLiang.NowNumber = Session.parametersTemp.MilitaryPopulationReloadQuantity;

            nstBuDuiJingYan.NowNumber = Session.globalVariablesTemp.MaxMilitaryExperience;

            nstTongShuaiGongJi.NowNumber = Session.globalVariablesTemp.LeadershipOffenceRate;

            //電腦

            //changeDifficultySelection(Difficulty.easy);
            if(Enum.TryParse(Session.globalVariablesTemp.GameDifficulty, true, out Difficulty difficulty))
            {
                changeDifficultySelection(difficulty);
            }
            else
            {
                changeDifficultySelection(Difficulty.easy);
            }

            btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoShuoFuFuLu").Selected = (bool)Session.globalVariablesTemp.AIAutoTakeNoFactionCaptives;

            btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoChengZhongWuJiang").Selected = (bool)Session.globalVariablesTemp.AIAutoTakeNoFactionPerson;

            btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoShuoFuWanJiaFuLu").Selected = (bool)Session.globalVariablesTemp.AIAutoTakePlayerCaptives;

            btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoFuLuZhongCheng").Selected = (bool)Session.globalVariablesTemp.AIAutoTakePlayerCaptiveOnlyUnfull;

            btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoWanJiaDiRen").Selected = (bool)Session.globalVariablesTemp.PinPointAtPlayer;

            btConfigList4.FirstOrDefault(bt => bt.ID == "ShouRuSuoJianWanJia").Selected = (bool)Session.globalVariablesTemp.internalSurplusRateForPlayer;

            btConfigList4.FirstOrDefault(bt => bt.ID == "ShouRuSuoJianDianNao").Selected = (bool)Session.globalVariablesTemp.internalSurplusRateForAI;

            btConfigList4.FirstOrDefault(bt => bt.ID == "HuLueDianNaoZhanLue").Selected = (bool)Session.globalVariablesTemp.IgnoreStrategyTendency;

            btConfigList4.FirstOrDefault(bt => bt.ID == "DianNaoYouXianNengLi").Selected = (bool)Session.globalVariablesTemp.AIExecuteBetterOfficer;

            nstDianNaoShengTao.NowNumber = Session.parametersTemp.AIEncirclePlayerRate;

            nstDianNaoYinWanJiaHeBing.NowNumber = Session.globalVariablesTemp.AIMergeAgainstPlayer;

            nstDianNaoChuZhan.NowNumber = Session.globalVariablesTemp.AIExecutionRate;

            nstDianNaoZiJing1.NowNumber = Session.parametersTemp.AIFundRate;

            nstDianNaoZiJing2.NowNumber = Session.parametersTemp.AIFundYearIncreaseRate;

            nstDianNaoLiangCao1.NowNumber = Session.parametersTemp.AIFoodRate;

            nstDianNaoLiangCao2.NowNumber = Session.parametersTemp.AIFoodYearIncreaseRate;

            nstDianNaoBuDuiGongJi1.NowNumber = Session.parametersTemp.AITroopOffenceRate;

            nstDianNaoBuDuiGongJi2.NowNumber = Session.parametersTemp.AITroopOffenceYearIncreaseRate;

            nstDianNaoFangYu1.NowNumber = Session.parametersTemp.AITroopDefenceRate;

            nstDianNaoFangYu2.NowNumber = Session.parametersTemp.AITroopDefenceYearIncreaseRate;

            nstDianNaoShangHai1.NowNumber = Session.parametersTemp.AIArchitectureDamageRate;

            nstDianNaoShangHai2.NowNumber = Session.parametersTemp.AIArchitectureDamageYearIncreaseRate;

            nstDianNaoXunLian1.NowNumber = Session.parametersTemp.AITrainingSpeedRate;

            nstDianNaoXunLian2.NowNumber = Session.parametersTemp.AITrainingSpeedYearIncreaseRate;

            nstDianNaoZhengBing1.NowNumber = Session.parametersTemp.AIRecruitmentSpeedRate;

            nstDianNaoZhengBing2.NowNumber = Session.parametersTemp.AIRecruitmentSpeedYearIncreaseRate;

            nstDianNaoWuJiangJingYan1.NowNumber = Session.parametersTemp.AIOfficerExperienceRate;

            nstDianNaoWuJiangJingYan2.NowNumber = Session.parametersTemp.AIOfficerExperienceYearIncreaseRate;

            nstDianNaoBuDuiJingYan1.NowNumber = Session.parametersTemp.AIArmyExperienceRate;

            nstDianNaoBuDuiJingYan2.NowNumber = Session.parametersTemp.AIArmyExperienceYearIncreaseRate;

            nstDianNaoKangJi1.NowNumber = Session.parametersTemp.AIAntiStratagem;

            nstDianNaoKangJi2.NowNumber = Session.parametersTemp.AIAntiStratagemIncreaseRate;

            nstDianNaoKangWei1.NowNumber = Session.parametersTemp.AIAntiSurround;

            nstDianNaoKangWei2.NowNumber = Session.parametersTemp.AIAntiSurroundIncreaseRate;

            nstDianNaoEWai1.NowNumber = Session.parametersTemp.AIExtraPerson;

            nstDianNaoEWai2.NowNumber = Session.parametersTemp.AIExtraPersonIncreaseRate;

            AIEncircleRank = Session.parametersTemp.AIEncircleRank;
            AIEncircleVar = Session.parametersTemp.AIEncircleVar;

            //doNotSetDifficultyToCustom = false;

        }

        void InitSetting()
        {
            var btSimple = btSettingList.FirstOrDefault(bt => bt.ID == "简体中文");
            var btTradition = btSettingList.FirstOrDefault(bt => bt.ID == "传统中文");
            var btWindow = btSettingList.FirstOrDefault(bt => bt.ID == "窗口模式");
            var btFull = btSettingList.FirstOrDefault(bt => bt.ID == "全屏模式");

            btSimple.Selected = btTradition.Selected = false;
            if (Setting.Current.Language == "cn")
            {
                btSimple.Selected = true;
            }
            else
            {
                btTradition.Selected = true;
            }

            btWindow.Selected = btFull.Selected = false;
            if (Setting.Current.DisplayMode == "Window")
            {
                btWindow.Selected = true;
            }
            else
            {
                btFull.Selected = true;
            }

            var btOne = btSettingList.FirstOrDefault(bt => bt.ID == "CommonSound");
            btOne.Selected = Setting.Current.GlobalVariables.PlayNormalSound;

            btOne = btSettingList.FirstOrDefault(bt => bt.ID == "BattleSound");
            btOne.Selected = Setting.Current.GlobalVariables.PlayBattleSound;

            btOne = btSettingList.FirstOrDefault(bt => bt.ID == "TroopVoice");
            btOne.Selected = Setting.Current.GlobalVariables.TroopVoice;

            btOne = btSettingList.FirstOrDefault(bt => bt.ID == "MapSmoke");
            btOne.Selected = Setting.Current.GlobalVariables.DrawMapVeil;

            btOne = btSettingList.FirstOrDefault(bt => bt.ID == "ArmyAnimation");
            btOne.Selected = Setting.Current.GlobalVariables.DrawTroopAnimation;

            btOne = btSettingList.FirstOrDefault(bt => bt.ID == "AttackStop");
            btOne.Selected = Setting.Current.GlobalVariables.StopToControlOnAttack;

            btOne = btSettingList.FirstOrDefault(bt => bt.ID == "ClickConfirm");
            btOne.Selected = Setting.Current.GlobalVariables.SingleSelectionOneClick;

            btOne = btSettingList.FirstOrDefault(bt => bt.ID == "NoneNoticeSmall");
            btOne.Selected = Setting.Current.GlobalVariables.NoHintOnSmallFacility;

            btOne = btSettingList.FirstOrDefault(bt => bt.ID == "NoticePopulationMove");
            btOne.Selected = Setting.Current.GlobalVariables.HintPopulation;

            btOne = btSettingList.FirstOrDefault(bt => bt.ID == "NoticePopulationMove1000");
            btOne.Selected = Setting.Current.GlobalVariables.HintPopulationUnder1000;

            btOne = btSettingList.FirstOrDefault(bt => bt.ID == "AutoSave");
            btOne.Selected = Setting.Current.GlobalVariables.doAutoSave;

            btOne = btSettingList.FirstOrDefault(bt => bt.ID == "OutFocus");
            btOne.Selected = Setting.Current.GlobalVariables.RunWhileNotFocused;

            for (int i = 0; i < mods.Count; i++)
            {
                var mod = mods[i];

                btOne = btSettingList.FirstOrDefault(bt => bt.ID == "MOD" + mod.ID);

                btOne.Selected = mod.ID == Setting.Current.MOD.NullToString();
            }

            #region 初始化头像包按钮状态

            var portraitTextureType = "Portrait";
            foreach (var name in portraitPacks)
            {
                btOne = btSettingList.FirstOrDefault(bt => bt.ID == portraitTextureType + name);

                btOne.Selected = name == Setting.Current.PortraitPack;
            }

            #endregion

            nstAutoSaveTime.NowNumber = Setting.Current.GlobalVariables.AutoSaveFrequency;

            nstArmySpeed.NowNumber = Setting.Current.GlobalVariables.TroopMoveSpeed;

            nstDialogTime.NowNumber = Setting.Current.GlobalVariables.DialogShowTime;

            nstBattleSpeed.NowNumber = Setting.Current.GlobalVariables.FastBattleSpeed;

            nstShowNumberAddTime.NowNumber = Setting.Current.GlobalVariables.ShowNumberAddTime;

            nstSpeedUp.NowNumber = Setting.Current.SpeedUp;
            //cbAIHardList.ForEach(cb => cb.Selected = false);
            //var cbAIHard = cbAIHardList.FirstOrDefault(cb => cb.ID == Setting.Current.Difficulty);
            //if (cbAIHard != null)
            //{
            //    cbAIHard.Selected = true;
            //}

        }

        public void Load()
        {

        }

        public void Update(GameTime gameTime)
        {
            float seconds = Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds);

            if (dantiaoLayer != null)
            {
                dantiaoLayer.Update(seconds);
                return;
            }


            if (forward)
            {
                startElapsed = startElapsed + seconds;
            }
            else
            {
                startElapsed = startElapsed - seconds;
            }

            if (startElapsed <= 0 || startElapsed >= Session.globalVariablesBasic.StartCircleTime)
            {
                forward = !forward;

                if (startElapsed < 0)
                {
                    startElapsed = 0;
                }
                else if (startElapsed > Session.globalVariablesBasic.StartCircleTime)
                {
                    startElapsed = Session.globalVariablesBasic.StartCircleTime;
                }
            }

            var right = 2392f - 1280f;

            startPos = new Vector2(-startElapsed / Session.globalVariablesBasic.StartCircleTime * right, 0);

            btList.FirstOrDefault(bt => bt.Name == "New").Position = new Vector2(100, 600);

            btList.FirstOrDefault(bt => bt.Name == "Save").Position = new Vector2(310, 600);

            btList.FirstOrDefault(bt => bt.Name == "Setting").Position = new Vector2(520, 600);

            btList.FirstOrDefault(bt => bt.Name == "About").Position = new Vector2(730, 600);

            btList.FirstOrDefault(bt => bt.Name == "Exit").Position = new Vector2(940, 600);

            btnLog.Position = new Vector2(860 + 260, 650);

            if (isClosing)
            {
                menuTypeElapsed -= seconds;
                if (menuTypeElapsed <= 0)
                {
                    menuTypeElapsed = 0f;
                    MenuType = MenuType.None;
                    isClosing = false;
                }
            }
            else
            {
                menuTypeElapsed += seconds;
            }

            btPre.Visible = btNext.Visible = false;

            btPre1.Visible = btNext1.Visible = false;

            if (MenuType == MenuType.None)
            {
                textGameElapsed += seconds;

                if (textGameElapsed > 20f)
                {
                    textGameElapsed = 0f;
                }

                textLevel = Convert.ToInt32(textGameElapsed / 2f);

                //弹窗打开时主菜单不响应鼠标
                if (!MyraUI.IsBlockingInput)
                {
                    btList.ForEach(bt => bt.Update());

                    btnLog.Update();
                }
            }
            else if (MenuType == MenuType.New)
            {

                if (selectfaction == true)
                {
                    btScenarioList.ForEach(bt => bt.Update());
                    //btPre1.Position = new Vector2(518, 515);
                    //btNext1.Position = new Vector2(770, 515);
                    //btPre1.Visible = btNext1.Visible = true;
                    //btScenarioPlayersListPaged = GenericTools.GetPageList<ButtonTexture>(btScenarioPlayersList, pageIndex1.ToString(), 15, ref pageCount1, ref page1);

                    //for (int i = 0; i < btScenarioPlayersListPaged.Count; i++)
                    //{
                    //    var btOne = btScenarioPlayersListPaged[i];
                    //    btOne.Position = new Vector2(480, 151 + 24 * i);
                    //    btOne.Update();
                    //}
                    //for (int iii = 0; iii < frame_PlayersList.ContentContorls.Count; iii++)
                    //{
                    //    CheckBox checkbox = frame_PlayersList.ContentContorls[iii] as CheckBox;
                    //    checkbox.Position = new Vector2(480,  24 * iii);
                    //}
                    ////frame_PlayersList.Position = new Vector2(480, 150);
                    ////frame_PlayersList.CanvasHeight = 600;
                    ////frame_PlayersList.CanvasWidth = 500;
                    //frame_PlayersList.ReCalcuateCanvasSize();
                    frame_PlayersList.Update();
                    if (CurrentScenario != null)
                    {
                        CurrentScenario.Players = String.Join(",", btScenarioPlayersList.Where(bt => bt.Selected).Select(bt => bt.ID));
                    }
                }
                else
                {
                    btPre.Position = new Vector2(130, 625);
                    btNext.Position = new Vector2(355, 625);
                    btPre.Visible = btNext.Visible = true;
                    btSelectFcation.Update();
                    btBack.Update();
                    btScenarioSelectListPaged = GenericTools.GetPageList<CheckBox>(btScenarioSelectList, pageIndex.ToString(), 9, ref pageCount, ref page);

                    for (int i = 0; i < btScenarioSelectListPaged.Count; i++)
                    {
                        var btOne = btScenarioSelectListPaged[i];
                        btOne.Position = new Vector2(100, 150 + 54 * i);
                        btOne.Visible = true;
                        btOne.Update();
                    }
                    //btScenarioSelectListPaged.ForEach(bt => { bt.Position = new Vector2(150 - 50, 145 + 55 * btScenarioSelectListPaged.IndexOf(bt)); bt.Visible = true; bt.Update(); });
                }

            }
            else if (MenuType == MenuType.Config)
            {
                btScenarioList.ForEach(bt => bt.Update());

                btSettingList.ForEach(bt =>
                {
                    if (!String.IsNullOrEmpty(bt.ID))
                    {
                        bt.Visible = false;
                    }
                });

                if (CurrentSetting == "基本")
                {
                    btConfigList1.ForEach(bt => bt.Update());

                    var nsts = new NumericSetTextureF[] { nstViewDetail, nstGeneralBattleDead, nstGeneralYun, nstFeiZiYun, nstZhaoXian, nstSearchGen, nstZaiNan, nstDayInTurn, nstSiegePace };

                    foreach (var nst in nsts)
                    {
                        float nstValue = 0;
                        nst.Update(Vector2.Zero, ref nstValue);
                        if (nst.NowNumber <= nst.MinNumber)
                        {
                            nst.leftTexture.Enable = false;
                        }
                        else
                        {
                            nst.leftTexture.Enable = true;
                        }
                        if (nst.NowNumber >= nst.MaxNumber)
                        {
                            nst.rightTexture.Enable = false;
                        }
                        else
                        {
                            nst.rightTexture.Enable = true;
                        }
                    }

                    if (Session.globalVariablesTemp.TabListDetailLevel != (int)nstViewDetail.NowNumber)
                    {
                        Session.globalVariablesTemp.TabListDetailLevel = (int)nstViewDetail.NowNumber;
                    }

                    if (Session.globalVariablesTemp.OfficerDieInBattleRate != (int)nstGeneralBattleDead.NowNumber)
                    {
                        Session.globalVariablesTemp.OfficerDieInBattleRate = (int)nstGeneralBattleDead.NowNumber;
                    }

                    if (Session.globalVariablesTemp.getChildrenRate != (int)nstGeneralYun.NowNumber)
                    {
                        Session.globalVariablesTemp.getChildrenRate = (int)nstGeneralYun.NowNumber;
                    }

                    if (Session.globalVariablesTemp.hougongGetChildrenRate != (int)nstFeiZiYun.NowNumber)
                    {
                        Session.globalVariablesTemp.hougongGetChildrenRate = (int)nstFeiZiYun.NowNumber;
                    }

                    if (Session.globalVariablesTemp.ZhaoXianSuccessRate != (int)nstZhaoXian.NowNumber)
                    {
                        Session.globalVariablesTemp.ZhaoXianSuccessRate = (int)nstZhaoXian.NowNumber;
                    }

                    if (Session.globalVariablesTemp.CreateRandomOfficerChance != (int)nstSearchGen.NowNumber)
                    {
                        Session.globalVariablesTemp.CreateRandomOfficerChance = (int)nstSearchGen.NowNumber;
                    }

                    if (Session.globalVariablesTemp.zainanfashengjilv != (int)nstZaiNan.NowNumber)
                    {
                        Session.globalVariablesTemp.zainanfashengjilv = (int)nstZaiNan.NowNumber;
                    }

                    if (Session.parametersTemp.DayInTurn != (int)nstDayInTurn.NowNumber)
                    {
                        Session.parametersTemp.DayInTurn = (int)nstDayInTurn.NowNumber;
                    }

                    int selectedSiegeIdx = Math.Clamp((int)(nstSiegePace.NowNumber ?? 1f), 0, SiegePaceKeys.Length - 1);
                    string selectedSiegeKey = SiegePaceKeys[selectedSiegeIdx];
                    if (!string.Equals(Session.globalVariablesTemp.SiegePacePreset, selectedSiegeKey, StringComparison.OrdinalIgnoreCase))
                    {
                        Session.globalVariablesTemp.SiegePacePreset = selectedSiegeKey;
                    }

                }
                else if (CurrentSetting == "人物")
                {
                    btConfigList2.ForEach(bt => bt.Update());

                    var nsts = new NumericSetTextureF[] { nstMaxExperience, nstMaxSkill, nstPiLeiUp, nstPiLeiDown, nstExperienceUp, nstTreasureDiscover,
    nstFollowAttachPlus, nstFollowDefencePlus, nstSearchTime, nstGeneralChildsMax, nstGeneralChildsAppear, nstGeneralChildsSkill, nstChildsSkill, nstForbiddenDays };

                    foreach (var nst in nsts)
                    {
                        float nstValue = 0;
                        nst.Update(Vector2.Zero, ref nstValue);
                        if (nst.NowNumber <= nst.MinNumber)
                        {
                            nst.leftTexture.Enable = false;
                        }
                        else
                        {
                            nst.leftTexture.Enable = true;
                        }
                        if (nst.NowNumber >= nst.MaxNumber)
                        {
                            nst.rightTexture.Enable = false;
                        }
                        else
                        {
                            nst.rightTexture.Enable = true;
                        }
                    }

                    if (Session.globalVariablesTemp.maxExperience != (int)nstMaxExperience.NowNumber)
                    {
                        Session.globalVariablesTemp.maxExperience = (int)nstMaxExperience.NowNumber;
                    }

                    if (Session.globalVariablesTemp.MaxAbility != (int)nstMaxSkill.NowNumber)
                    {
                        Session.globalVariablesTemp.MaxAbility = (int)nstMaxSkill.NowNumber;
                    }

                    if (Session.globalVariablesTemp.TirednessIncrease != (int)nstPiLeiUp.NowNumber)
                    {
                        Session.globalVariablesTemp.TirednessIncrease = (int)nstPiLeiUp.NowNumber;
                    }

                    if (Session.globalVariablesTemp.TirednessDecrease != (int)nstPiLeiDown.NowNumber)
                    {
                        Session.globalVariablesTemp.TirednessDecrease = (int)nstPiLeiDown.NowNumber;
                    }

                    if (Session.parametersTemp.AbilityExperienceRate != (float)nstExperienceUp.NowNumber)
                    {
                        Session.parametersTemp.AbilityExperienceRate = (float)nstExperienceUp.NowNumber;
                    }

                    if (Session.parametersTemp.FindTreasureChance != (int)nstTreasureDiscover.NowNumber)
                    {
                        Session.parametersTemp.FindTreasureChance = (int)nstTreasureDiscover.NowNumber;
                    }

                    if (Session.parametersTemp.FollowedLeaderOffenceRateIncrement != (float)nstFollowAttachPlus.NowNumber)
                    {
                        Session.parametersTemp.FollowedLeaderOffenceRateIncrement = (float)nstFollowAttachPlus.NowNumber;
                    }

                    if (Session.parametersTemp.FollowedLeaderDefenceRateIncrement != (float)nstFollowDefencePlus.NowNumber)
                    {
                        Session.parametersTemp.FollowedLeaderDefenceRateIncrement = (float)nstFollowDefencePlus.NowNumber;
                    }

                    if (Session.parametersTemp.SearchDays != (int)nstSearchTime.NowNumber)
                    {
                        Session.parametersTemp.SearchDays = (int)nstSearchTime.NowNumber;
                    }

                    if (Session.globalVariablesTemp.OfficerChildrenLimit != (int)nstGeneralChildsMax.NowNumber)
                    {
                        Session.globalVariablesTemp.OfficerChildrenLimit = (int)nstGeneralChildsMax.NowNumber;
                        if (nstGeneralChildsMax.NowNumber >= 100)
                        {
                            Session.globalVariablesTemp.OfficerChildrenLimit = 100;
                        }
                    }

                    if (Session.globalVariablesTemp.ChildrenAvailableAge != (int)nstGeneralChildsAppear.NowNumber)
                    {
                        Session.globalVariablesTemp.ChildrenAvailableAge = (int)nstGeneralChildsAppear.NowNumber;
                    }

                    if (Session.globalVariablesTemp.CreatedOfficerAbilityFactor != (float)nstGeneralChildsSkill.NowNumber)
                    {
                        Session.globalVariablesTemp.CreatedOfficerAbilityFactor = (float)nstGeneralChildsSkill.NowNumber;
                    }

                    if (Session.globalVariablesTemp.ChildrenAbilityFactor != (float)nstChildsSkill.NowNumber)
                    {
                        Session.globalVariablesTemp.ChildrenAbilityFactor = (float)nstChildsSkill.NowNumber;
                    }

                    if (Session.globalVariablesTemp.ProhibitFactionAgainstDestroyer != (float)nstForbiddenDays.NowNumber)
                    {
                        Session.globalVariablesTemp.ProhibitFactionAgainstDestroyer = (float)nstForbiddenDays.NowNumber;
                    }

                }
                else if (CurrentSetting == "参数")
                {
                    var nsts = new NumericSetTextureF[] { nstNeiZheng, nstXunLian, nstBuChong, nstZiJing, nstLiangCao, nstBuDui, nstJianZhu, nstRenKou, nstWeiCheng, nstHuoYan,
                          nstMaiLiangNongYe, nstMaiLiangShangYe, nstZiJingHuanLiang, nstLiangCaoHuanZiJing, nstJiqiaoDian, nstNeiZhengZiJing, nstBuChongZiJing, nstBuChongTongZhi, nstBuChongMinXin, nstQianDuZiJing,
                          nstShuoFuZiJing, nstBaoJiangZiJing, nstJieLaoZiJing, nstPoHuaiZiJing, nstShanDongZiJing, nstLiuYanZiJing, nstBingYiShangXian, nstBingYiZengLiang, nstBuDuiJingYan, nstTongShuaiGongJi };

                    foreach (var nst in nsts)
                    {
                        float nstValue = 0;
                        nst.Update(Vector2.Zero, ref nstValue);
                        if (nst.NowNumber <= nst.MinNumber)
                        {
                            nst.leftTexture.Enable = false;
                        }
                        else
                        {
                            nst.leftTexture.Enable = true;
                        }
                        if (nst.NowNumber >= nst.MaxNumber)
                        {
                            nst.rightTexture.Enable = false;
                        }
                        else
                        {
                            nst.rightTexture.Enable = true;
                        }
                    }

                    if (Session.parametersTemp.InternalRate != (float)nstNeiZheng.NowNumber)
                    {
                        Session.parametersTemp.InternalRate = (float)nstNeiZheng.NowNumber;
                    }

                    if (Session.parametersTemp.TrainingRate != (float)nstXunLian.NowNumber)
                    {
                        Session.parametersTemp.TrainingRate = (float)nstXunLian.NowNumber;
                    }

                    if (Session.parametersTemp.RecruitmentRate != (float)nstBuChong.NowNumber)
                    {
                        Session.parametersTemp.RecruitmentRate = (float)nstBuChong.NowNumber;
                    }

                    if (Session.parametersTemp.FundRate != (float)nstZiJing.NowNumber)
                    {
                        Session.parametersTemp.FundRate = (float)nstZiJing.NowNumber;
                    }

                    if (Session.parametersTemp.FoodRate != (float)nstLiangCao.NowNumber)
                    {
                        Session.parametersTemp.FoodRate = (float)nstLiangCao.NowNumber;
                    }

                    if (Session.parametersTemp.TroopDamageRate != (float)nstBuDui.NowNumber)
                    {
                        Session.parametersTemp.TroopDamageRate = (float)nstBuDui.NowNumber;
                    }

                    if (Session.parametersTemp.ArchitectureDamageRate != (float)nstJianZhu.NowNumber)
                    {
                        Session.parametersTemp.ArchitectureDamageRate = (float)nstJianZhu.NowNumber;
                    }

                    if (Session.parametersTemp.DefaultPopulationDevelopingRate != (float)nstRenKou.NowNumber)
                    {
                        Session.parametersTemp.DefaultPopulationDevelopingRate = (float)nstRenKou.NowNumber;
                    }

                    if (Session.parametersTemp.SurroundArchitectureDominationUnit != (int)nstWeiCheng.NowNumber)
                    {
                        Session.parametersTemp.SurroundArchitectureDominationUnit = (int)nstWeiCheng.NowNumber;
                    }

                    if (Session.parametersTemp.FireDamageScale != (float)nstHuoYan.NowNumber)
                    {
                        Session.parametersTemp.FireDamageScale = (float)nstHuoYan.NowNumber;
                    }

                    if (Session.parametersTemp.BuyFoodAgriculture != (int)nstMaiLiangNongYe.NowNumber)
                    {
                        Session.parametersTemp.BuyFoodAgriculture = (int)nstMaiLiangNongYe.NowNumber;
                    }

                    if (Session.parametersTemp.SellFoodCommerce != (int)nstMaiLiangShangYe.NowNumber)
                    {
                        Session.parametersTemp.SellFoodCommerce = (int)nstMaiLiangShangYe.NowNumber;
                    }

                    if (Session.parametersTemp.FundToFoodMultiple != (int)nstZiJingHuanLiang.NowNumber)
                    {
                        Session.parametersTemp.FundToFoodMultiple = (int)nstZiJingHuanLiang.NowNumber;
                    }

                    if (Session.parametersTemp.FoodToFundDivisor != (int)nstLiangCaoHuanZiJing.NowNumber)
                    {
                        Session.parametersTemp.FoodToFundDivisor = (int)nstLiangCaoHuanZiJing.NowNumber;
                    }

                    if (Session.globalVariablesTemp.TechniquePointMultiple != (float)nstJiqiaoDian.NowNumber)
                    {
                        Session.globalVariablesTemp.TechniquePointMultiple = (float)nstJiqiaoDian.NowNumber;
                    }

                    if (Session.parametersTemp.InternalFundCost != (int)nstNeiZhengZiJing.NowNumber)
                    {
                        Session.parametersTemp.InternalFundCost = (int)nstNeiZhengZiJing.NowNumber;
                    }

                    if (Session.parametersTemp.RecruitmentFundCost != (int)nstBuChongZiJing.NowNumber)
                    {
                        Session.parametersTemp.RecruitmentFundCost = (int)nstBuChongZiJing.NowNumber;
                    }

                    if (Session.parametersTemp.RecruitmentDomination != (int)nstBuChongTongZhi.NowNumber)
                    {
                        Session.parametersTemp.RecruitmentDomination = (int)nstBuChongTongZhi.NowNumber;
                    }

                    if (Session.parametersTemp.RecruitmentMorale != (int)nstBuChongMinXin.NowNumber)
                    {
                        Session.parametersTemp.RecruitmentMorale = (int)nstBuChongMinXin.NowNumber;
                    }

                    if (Session.parametersTemp.ChangeCapitalCost != (int)nstQianDuZiJing.NowNumber)
                    {
                        Session.parametersTemp.ChangeCapitalCost = (int)nstQianDuZiJing.NowNumber;
                    }

                    if (Session.parametersTemp.ConvincePersonCost != (int)nstShuoFuZiJing.NowNumber)
                    {
                        Session.parametersTemp.ConvincePersonCost = (int)nstShuoFuZiJing.NowNumber;
                    }

                    if (Session.parametersTemp.RewardPersonCost != (int)nstBaoJiangZiJing.NowNumber)
                    {
                        Session.parametersTemp.RewardPersonCost = (int)nstBaoJiangZiJing.NowNumber;
                    }

                    if (Session.parametersTemp.JailBreakArchitectureCost != (int)nstJieLaoZiJing.NowNumber)
                    {
                        Session.parametersTemp.JailBreakArchitectureCost = (int)nstJieLaoZiJing.NowNumber;
                    }

                    if (Session.parametersTemp.DestroyArchitectureCost != (int)nstPoHuaiZiJing.NowNumber)
                    {
                        Session.parametersTemp.DestroyArchitectureCost = (int)nstPoHuaiZiJing.NowNumber;
                    }

                    if (Session.parametersTemp.InstigateArchitectureCost != (int)nstShanDongZiJing.NowNumber)
                    {
                        Session.parametersTemp.InstigateArchitectureCost = (int)nstShanDongZiJing.NowNumber;
                    }

                    if (Session.parametersTemp.GossipArchitectureCost != (int)nstLiuYanZiJing.NowNumber)
                    {
                        Session.parametersTemp.GossipArchitectureCost = (int)nstLiuYanZiJing.NowNumber;
                    }

                    if (Session.parametersTemp.MilitaryPopulationCap != (float)nstBingYiShangXian.NowNumber)
                    {
                        Session.parametersTemp.MilitaryPopulationCap = (float)nstBingYiShangXian.NowNumber;
                    }

                    if (Session.parametersTemp.MilitaryPopulationReloadQuantity != (float)nstBingYiZengLiang.NowNumber)
                    {
                        Session.parametersTemp.MilitaryPopulationReloadQuantity = (float)nstBingYiZengLiang.NowNumber;
                    }

                    if (Session.globalVariablesTemp.MaxMilitaryExperience != (int)nstBuDuiJingYan.NowNumber)
                    {
                        Session.globalVariablesTemp.MaxMilitaryExperience = (int)nstBuDuiJingYan.NowNumber;
                    }

                    if (Session.globalVariablesTemp.LeadershipOffenceRate != (float)nstTongShuaiGongJi.NowNumber)
                    {
                        Session.globalVariablesTemp.LeadershipOffenceRate = (float)nstTongShuaiGongJi.NowNumber;
                    }

                }
                else if (CurrentSetting == "电脑")
                {
                    btConfigList4.ForEach(bt => bt.Update());

                    var nsts = new NumericSetTextureF[] { nstDianNaoChuZhan, nstDianNaoShengTao, nstDianNaoYinWanJiaHeBing,
            nstDianNaoZiJing1, nstDianNaoZiJing2, nstDianNaoLiangCao1, nstDianNaoLiangCao2, nstDianNaoBuDuiGongJi1, nstDianNaoBuDuiGongJi2,
            nstDianNaoFangYu1, nstDianNaoFangYu2, nstDianNaoShangHai1, nstDianNaoShangHai2, nstDianNaoXunLian1, nstDianNaoXunLian2,
            nstDianNaoZhengBing1, nstDianNaoZhengBing2, nstDianNaoWuJiangJingYan1, nstDianNaoWuJiangJingYan2, nstDianNaoBuDuiJingYan1, nstDianNaoBuDuiJingYan2,
            nstDianNaoKangJi1, nstDianNaoKangJi2, nstDianNaoKangWei1, nstDianNaoKangWei2, nstDianNaoEWai1, nstDianNaoEWai2 };

                    foreach (var nst in nsts)
                    {
                        float nstValue = 0;

                        float origin = (float)nst.NowNumber;
                        nst.Update(Vector2.Zero, ref nstValue);
                        if (nst.ChangedByInput && origin != nstValue)
                        {
                            setDifficultyToCustom(null, null);
                        }

                        if (nst.NowNumber <= nst.MinNumber)
                        {
                            nst.leftTexture.Enable = false;
                        }
                        else
                        {
                            nst.leftTexture.Enable = true;
                        }
                        if (nst.NowNumber >= nst.MaxNumber)
                        {
                            nst.rightTexture.Enable = false;
                        }
                        else
                        {
                            nst.rightTexture.Enable = true;
                        }
                    }

                    if (Session.parametersTemp.AIEncirclePlayerRate != (int)nstDianNaoShengTao.NowNumber)
                    {
                        Session.parametersTemp.AIEncirclePlayerRate = (int)nstDianNaoShengTao.NowNumber;
                    }

                    if (Session.globalVariablesTemp.AIMergeAgainstPlayer != (float)nstDianNaoYinWanJiaHeBing.NowNumber)
                    {
                        Session.globalVariablesTemp.AIMergeAgainstPlayer = (float)nstDianNaoYinWanJiaHeBing.NowNumber;
                    }

                    if (Session.globalVariablesTemp.AIExecutionRate != (float)nstDianNaoChuZhan.NowNumber)
                    {
                        Session.globalVariablesTemp.AIExecutionRate = (float)nstDianNaoChuZhan.NowNumber;
                    }

                    if (Session.parametersTemp.AIFundRate != (float)nstDianNaoZiJing1.NowNumber)
                    {
                        Session.parametersTemp.AIFundRate = (float)nstDianNaoZiJing1.NowNumber;
                        //setDifficultyToCustom(null, null);
                    }

                    if (Session.parametersTemp.AIFundYearIncreaseRate != (float)nstDianNaoZiJing2.NowNumber)
                    {
                        Session.parametersTemp.AIFundYearIncreaseRate = (float)nstDianNaoZiJing2.NowNumber;
                    }

                    if (Session.parametersTemp.AIFoodRate != (float)nstDianNaoLiangCao1.NowNumber)
                    {
                        Session.parametersTemp.AIFoodRate = (float)nstDianNaoLiangCao1.NowNumber;
                        //setDifficultyToCustom(null, null);
                    }

                    if (Session.parametersTemp.AIFoodYearIncreaseRate != (float)nstDianNaoLiangCao2.NowNumber)
                    {
                        Session.parametersTemp.AIFoodYearIncreaseRate = (float)nstDianNaoLiangCao2.NowNumber;
                    }

                    if (Session.parametersTemp.AITroopOffenceRate != (float)nstDianNaoBuDuiGongJi1.NowNumber)
                    {
                        Session.parametersTemp.AITroopOffenceRate = (float)nstDianNaoBuDuiGongJi1.NowNumber;
                        //setDifficultyToCustom(null, null);
                    }

                    if (Session.parametersTemp.AITroopOffenceYearIncreaseRate != (float)nstDianNaoBuDuiGongJi2.NowNumber)
                    {
                        Session.parametersTemp.AITroopOffenceYearIncreaseRate = (float)nstDianNaoBuDuiGongJi2.NowNumber;
                    }

                    if (Session.parametersTemp.AITroopDefenceRate != (float)nstDianNaoFangYu1.NowNumber)
                    {
                        Session.parametersTemp.AITroopDefenceRate = (float)nstDianNaoFangYu1.NowNumber;
                        //setDifficultyToCustom(null, null);
                    }

                    if (Session.parametersTemp.AITroopDefenceYearIncreaseRate != (float)nstDianNaoFangYu2.NowNumber)
                    {
                        Session.parametersTemp.AITroopDefenceYearIncreaseRate = (float)nstDianNaoFangYu2.NowNumber;
                    }

                    if (Session.parametersTemp.AIArchitectureDamageRate != (float)nstDianNaoShangHai1.NowNumber)
                    {
                        Session.parametersTemp.AIArchitectureDamageRate = (float)nstDianNaoShangHai1.NowNumber;
                        //setDifficultyToCustom(null, null);
                    }

                    if (Session.parametersTemp.AIArchitectureDamageYearIncreaseRate != (float)nstDianNaoShangHai2.NowNumber)
                    {
                        Session.parametersTemp.AIArchitectureDamageYearIncreaseRate = (float)nstDianNaoShangHai2.NowNumber;
                    }

                    if (Session.parametersTemp.AITrainingSpeedRate != (float)nstDianNaoXunLian1.NowNumber)
                    {
                        Session.parametersTemp.AITrainingSpeedRate = (float)nstDianNaoXunLian1.NowNumber;
                        //setDifficultyToCustom(null, null);
                    }

                    if (Session.parametersTemp.AITrainingSpeedYearIncreaseRate != (float)nstDianNaoXunLian2.NowNumber)
                    {
                        Session.parametersTemp.AITrainingSpeedYearIncreaseRate = (float)nstDianNaoXunLian2.NowNumber;
                    }

                    if (Session.parametersTemp.AIRecruitmentSpeedRate != (float)nstDianNaoZhengBing1.NowNumber)
                    {
                        Session.parametersTemp.AIRecruitmentSpeedRate = (float)nstDianNaoZhengBing1.NowNumber;
                        //setDifficultyToCustom(null, null);
                    }

                    if (Session.parametersTemp.AIRecruitmentSpeedYearIncreaseRate != (float)nstDianNaoZhengBing2.NowNumber)
                    {
                        Session.parametersTemp.AIRecruitmentSpeedYearIncreaseRate = (float)nstDianNaoZhengBing2.NowNumber;
                    }

                    if (Session.parametersTemp.AIOfficerExperienceRate != (float)nstDianNaoWuJiangJingYan1.NowNumber)
                    {
                        Session.parametersTemp.AIOfficerExperienceRate = (float)nstDianNaoWuJiangJingYan1.NowNumber;
                    }

                    if (Session.parametersTemp.AIOfficerExperienceYearIncreaseRate != (float)nstDianNaoWuJiangJingYan2.NowNumber)
                    {
                        Session.parametersTemp.AIOfficerExperienceYearIncreaseRate = (float)nstDianNaoWuJiangJingYan2.NowNumber;
                    }

                    if (Session.parametersTemp.AIArmyExperienceRate != (float)nstDianNaoBuDuiJingYan1.NowNumber)
                    {
                        Session.parametersTemp.AIArmyExperienceRate = (float)nstDianNaoBuDuiJingYan1.NowNumber;
                    }

                    if (Session.parametersTemp.AIArmyExperienceYearIncreaseRate != (float)nstDianNaoBuDuiJingYan2.NowNumber)
                    {
                        Session.parametersTemp.AIArmyExperienceYearIncreaseRate = (float)nstDianNaoBuDuiJingYan2.NowNumber;
                    }

                    if (Session.parametersTemp.AIAntiStratagem != (int)nstDianNaoKangJi1.NowNumber)
                    {
                        Session.parametersTemp.AIAntiStratagem = (int)nstDianNaoKangJi1.NowNumber;
                    }

                    if (Session.parametersTemp.AIAntiStratagemIncreaseRate != (float)nstDianNaoKangJi2.NowNumber)
                    {
                        Session.parametersTemp.AIAntiStratagemIncreaseRate = (float)nstDianNaoKangJi2.NowNumber;
                    }

                    if (Session.parametersTemp.AIAntiSurround != (int)nstDianNaoKangWei1.NowNumber)
                    {
                        Session.parametersTemp.AIAntiSurround = (int)nstDianNaoKangWei1.NowNumber;
                    }

                    if (Session.parametersTemp.AIAntiSurroundIncreaseRate != (float)nstDianNaoKangWei2.NowNumber)
                    {
                        Session.parametersTemp.AIAntiSurroundIncreaseRate = (float)nstDianNaoKangWei2.NowNumber;
                    }

                    if (Session.parametersTemp.AIExtraPerson != (float)nstDianNaoEWai1.NowNumber)
                    {
                        Session.parametersTemp.AIExtraPerson = (float)nstDianNaoEWai1.NowNumber;
                    }

                    if (Session.parametersTemp.AIExtraPersonIncreaseRate != (float)nstDianNaoEWai2.NowNumber)
                    {
                        Session.parametersTemp.AIExtraPersonIncreaseRate = (float)nstDianNaoEWai2.NowNumber;
                    }

                    cbAIHardList.ForEach(cb => cb.Update());
                }

                lbSettingList.ForEach(lb =>
                {
                    lb.Update(null, true);
                    if (lb.MouseOver || lb.Text == CurrentSetting)
                    {
                        lb.Color = Color.Yellow;
                    }
                    else
                    {
                        lb.Color = Color.White;
                    }
                });

            }
            else if (MenuType == MenuType.Save)
            {
                btSaveList.ForEach(bt => bt.Update());

                btPre.Position = new Vector2(400, 540);
                btNext.Position = new Vector2(700, 540);
                btPre.Visible = btNext.Visible = true;

                btScenarioSelectListPaged = GenericTools.GetPageList<CheckBox>(btScenarioSelectList, pageIndex.ToString(), 10, ref pageCount, ref page);

                for (int i = 0; i < btScenarioSelectListPaged.Count; i++)
                {
                    var btOne = btScenarioSelectListPaged[i];
                    btOne.Position = new Vector2(360, 80 + 46 * i);
                    btOne.Visible = true;
                    btOne.Update();
                }
            }
            else if (MenuType == MenuType.Setting)
            {
                //tbBattleSpeed.Update(seconds);
                //tbBattleSpeed.HandleInput(seconds);

                btSettingList.ForEach(bt =>
                {
                    bt.Visible = true;
                    bt.Update();
                });

                //#region 测试更新CheckBox
                //btCheckBoxList.ForEach(cb =>
                //{
                //    cb.Visible = true;
                //    cb.Update();
                //});



                //#endregion
                //btSettingList.Where(bt => buttons.Contains(bt.ID)).NullToEmptyList().ForEach(bt =>
                //{
                //    bt.Visible = true;
                //});

                //btSettingList.ForEach(bt =>
                //{
                //    bt.Update();
                //});

                //tbGamerName.Update(seconds);
                //tbGamerName.HandleInput(seconds);

                if (!Platform.IsMobilePlatForm)
                {
                    btnSmallResolution.Enable = this.GetStepResolution(-1) != null;
                    btnLargeResolution.Enable = this.GetStepResolution(1) != null;

                    btnSmallResolution.Update();

                    btnLargeResolution.Update();

                    this.LayoutUIScaleRow();
                    int[] availableScales = this.GetAvailableUIScales();
                    int scaleIndex = this.GetUIScaleIndex(availableScales);
                    btnSmallUIScale.Enable = scaleIndex > 0;
                    btnLargeUIScale.Enable = scaleIndex < availableScales.Length - 1;
                    btnSmallUIScale.Update();
                    btnLargeUIScale.Update();
                }

                //btnTextureAlpha.Update();

                //tbGamerName的输入和绘制都已停用，Text恒为空，这里赋值会把配置里的玩家名清空
                //Setting.Current.GamerName = tbGamerName.Text.NullToStringTrim();

                var nsts = new NumericSetTextureF[] { nstMusic, nstSound, nstArmySpeed, nstDialogTime, nstBattleSpeed, nstAutoSaveTime, nstShowNumberAddTime, nstSpeedUp };//后面没有战斗速度的处理，虽然此参数并无用

                foreach (var nst in nsts)
                {
                    float nstValue = 0;
                    nst.Update(Vector2.Zero, ref nstValue);
                    if (nst.NowNumber <= nst.MinNumber)
                    {
                        nst.leftTexture.Enable = false;
                    }
                    else
                    {
                        nst.leftTexture.Enable = true;
                    }
                    if (nst.NowNumber >= nst.MaxNumber)
                    {
                        nst.rightTexture.Enable = false;
                    }
                    else
                    {
                        nst.rightTexture.Enable = true;
                    }
                }

                if (Setting.Current.GlobalVariables.AutoSaveFrequency != (int)nstAutoSaveTime.NowNumber)
                {
                    Setting.Current.GlobalVariables.AutoSaveFrequency = (int)nstAutoSaveTime.NowNumber;
                }

                if (Setting.Current.GlobalVariables.TroopMoveSpeed != (int)nstArmySpeed.NowNumber)
                {
                    Setting.Current.GlobalVariables.TroopMoveSpeed = (int)nstArmySpeed.NowNumber;
                }

                if (Setting.Current.GlobalVariables.DialogShowTime != (int)nstDialogTime.NowNumber)
                {
                    Setting.Current.GlobalVariables.DialogShowTime = (int)nstDialogTime.NowNumber;
                }

                if (Setting.Current.GlobalVariables.FastBattleSpeed != (int)nstBattleSpeed.NowNumber)
                {
                    Setting.Current.GlobalVariables.FastBattleSpeed = (int)nstBattleSpeed.NowNumber;
                }

                if (Setting.Current.MusicVolume != (int)nstMusic.NowNumber)
                {
                    Setting.Current.MusicVolume = (int)nstMusic.NowNumber;
                    Platform.Current.SetMusicVolume((int)Setting.Current.MusicVolume);
                }
                if (Setting.Current.SoundVolume != (int)nstSound.NowNumber)
                {
                    Setting.Current.SoundVolume = (int)nstSound.NowNumber;
                    Platform.Current.PlayEffect(@"Content\Sound\Move");
                }

                if (Setting.Current.GlobalVariables.ShowNumberAddTime != (int)nstShowNumberAddTime.NowNumber)
                {
                    Setting.Current.GlobalVariables.ShowNumberAddTime = (int)nstShowNumberAddTime.NowNumber;
                }

                if (Setting.Current.SpeedUp != (int)nstSpeedUp.NowNumber)
                {
                    Setting.Current.SpeedUp = (int)nstSpeedUp.NowNumber;
                }
            }
            else if (MenuType == MenuType.About)
            {
                EnsureScrollTextFrameFresh(isLog: false);
                frame_about?.Update();
                btAboutList.ForEach(bt => bt.Update());
            }
            else if (MenuType == MenuType.Log)
            {
                EnsureScrollTextFrameFresh(isLog: true);
                frame_log?.Update();
                btAboutList.ForEach(bt => bt.Update());
            }

            btPre.Enable = pageIndex > 1;
            btNext.Enable = pageIndex < pageCount;
            btPre.Update();
            btNext.Update();

            btPre1.Enable = pageIndex1 > 1;
            btNext1.Enable = pageIndex1 < pageCount1;
            btPre1.Update();
            btNext1.Update();

        }

        public void Draw(GameTime gameTime)
        {
            if (dantiaoLayer != null)
            {
                DrawDantiao();
                return;
            }

            float alpha = menuTypeElapsed <= 0.5f ? menuTypeElapsed * 2 : 1f;

            //CacheManager.DrawAvatar(@"Content\Textures\Resources\Start\Start.jpg", Vector2.Zero, Color.White, 1f);
            MOD currentMod = mods.FirstOrDefault(x => x.ID.Equals(Setting.Current.MOD));
            if (!currentMod.hasAnimatedStart)
            {
                CacheManager.Draw(@"Content\Textures\Resources\Start\Start.jpg", new Rectangle(0, 0, 1280, 720), Color.White);
            }
            else
            {
                CacheManager.Draw(@"Content\Textures\Resources\Start\Start01.jpg", startPos, Color.White);
                //CacheManager.Draw(@"Content\Textures\Resources\Start\Start.jpg", new Rectangle(0, 0, , Color.White);

                CacheManager.Draw(@"Content\Textures\Resources\Start\Logo.png", new Vector2(380, 50), Color.White);

                CacheManager.Draw(@"Content\Textures\Resources\Start\Words.png", new Vector2(380, 260), Color.White);
            }

            if (MenuType == MenuType.None)
            {

                btList.ForEach(bt => bt.Draw());

                for (int i = 0; i < texts.Length && i <= textLevel; i++)
                {
                    var text = String.Join(System.Environment.NewLine, texts[i].ToArray());
                    CacheManager.DrawString(Session.Current.Font, text, new Vector2(720 - 65 * i, 230), Color.White, 0f, Vector2.Zero, 1.5f, SpriteEffects.None, 0f);
                }

                btnLog.Draw();

                if (btnLog.Visible)
                {
                    const string label = "日志";
                    var textBounds = CacheManager.CalculateTextBounds(Session.Current.Font, label, Vector2.Zero, 1f)[0];
                    float textScale = Math.Min(btnLog.Height * 0.5f / textBounds.Height(), btnLog.Width * 0.6f / textBounds.Width());
                    textBounds = CacheManager.CalculateTextBounds(Session.Current.Font, label, Vector2.Zero, textScale)[0];
                    // Center the visible glyphs, accounting for the font's bearing and baseline.
                    var textPosition = btnLog.Position + new Vector2(
                        (btnLog.Width - textBounds.Width()) / 2f - textBounds.X,
                        (btnLog.Height - textBounds.Height()) / 2f - textBounds.Y);
                    CacheManager.DrawString(Session.Current.Font, label, textPosition, Color.DarkRed, 0f, Vector2.Zero, textScale, SpriteEffects.None, 1f);
                }
            }
            else if (MenuType == MenuType.New)
            {
                CacheManager.DrawAvatar(@"Content\Textures\Resources\Start\bg.png", Vector2.Zero, Color.White * alpha, 1f);

                CheckBoxSetting cbs = new CheckBoxSetting() { Offset = new Vector2(5, 2), Scale = 0.8f };
                //CacheManager.DrawString(Session.Current.Font, "剧本选择", new Vector2(38, 27), PlatformColor.DarkRed * alpha);
                if (!selectfaction)
                {
                    CacheManager.DrawAvatar(@"Content\Textures\Resources\Start\ScriptMenu-alpha.png", new Rectangle(60, 20, 1160, 660), Color.White * alpha, false, true, TextureShape.None, null);
                    btBack.Draw();
                    btSelectFcation.Draw();

                    btScenarioSelectListPaged.ForEach(bt =>
                    {
                        int index = btScenarioSelectList.IndexOf(bt);
                        if (index >= 0)
                        {
                            var sce = ScenarioList[index];

                            if (sce != null && !String.IsNullOrEmpty(sce.Title))
                            {
                                bt.Draw(cbs);
                            }
                        }
                    });

                    if (CurrentScenario != null)
                    {
                        int resultRow = 0;
                        int resultWidth = 0;
                        CacheManager.DrawString(Session.Current.Font, ("     " + CurrentScenario.Desc).SplitLineString(20, 20, ref resultRow, ref resultWidth), new Vector2(700, 125), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);
                    }

                }
                else
                {
                    if (!String.IsNullOrEmpty(message))
                    {
                        CacheManager.DrawString(Session.Current.Font, message, btNext.Position + new Vector2(125, -55), Color.Red * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);
                    }

                    CacheManager.DrawAvatar(@"Content\Textures\Resources\Start\Faceframe-alpha.png", new Rectangle(200, 60, 231, 231), Color.White * alpha, false, true, TextureShape.None, null);
                    CacheManager.DrawAvatar(@"Content\Textures\Resources\Start\SelectMenu-alpha.png", new Rectangle(455, 37, 590, 639), Color.White * alpha, false, true, TextureShape.None, null);

                    btScenarioList.ForEach(bt => bt.Draw(null, Color.White * alpha));
                    // 剧本君主头像列表
                    var LeaderPics = CurrentScenario.LeaderPics.Split(',').ToList();

                    frame_PlayersList.ContentContorls.ForEach(bt =>
                    {
                        CheckBox checkBox = bt as CheckBox;
                        int index = frame_PlayersList.ContentContorls.IndexOf(checkBox);
                        int.TryParse(LeaderPics[index], out var leaderPicIndex);

                        if (checkBox.MouseOver)
                        {
                            CacheManager.DrawZhsanAvatar(leaderPicIndex, new Rectangle(221, 81, 191, 191), 0f);
                        }
                    });
                    frame_PlayersList.Draw();
                }
                //CacheManager.DrawString(Session.Current.Font, "剧本介绍", new Vector2(38, 408), PlatformColor.DarkRed * alpha);

                //CacheManager.DrawString(Session.Current.Font, "势力选择", new Vector2(728, 27), PlatformColor.DarkRed * alpha);


            }
            else if (MenuType == MenuType.Config)
            {
                //CacheManager.DrawAvatar(@"Content\Textures\Resources\Start\Common.jpg", Vector2.Zero, Color.White * alpha, 1f);

                CacheManager.DrawAvatar(@"Content\Textures\Resources\Start\bg.png", Vector2.Zero, Color.White * alpha, 1f);
                //btSaveList.ForEach(bt => bt.Draw(null, Color.White * alpha));
                int heightBase = 150;

                int height = 62;

                int left1 = 220;

                int left2 = 670 + 40;



                if (CurrentSetting == "基本")
                {
                    CacheManager.DrawAvatar(@"Content\Textures\Resources\Start\1Charactermenu.png", new Rectangle(140, 26, 1000, 642), Color.White * alpha, false, true, TextureShape.None, null);

                    lbSettingList.ForEach(lb => lb.Draw(alpha));

                    btConfigList1.ForEach(bt => bt.Draw());


                    var nsts = new NumericSetTextureF[] { nstViewDetail, nstGeneralBattleDead, nstGeneralYun, nstFeiZiYun, nstZhaoXian, nstSearchGen, nstZaiNan, nstDayInTurn, nstSiegePace };

                    foreach (var nst in nsts)
                    {
                        nst.Widthchange = -55;
                        nst.Heightchange = -5;
                        nst.leftTexture.Scale = 0.8f;
                        nst.rightTexture.Scale = 0.8f;
                        nst.Draw(alpha);
                    }

                    CacheManager.DrawString(Session.Current.Font, "粮道系统", new Vector2(left1, heightBase), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "出仕相性考虑有效", new Vector2(left1, heightBase + height * 0.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "部队速率有效", new Vector2(left1, heightBase + height * 1f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "武将可能在单挑中死亡", new Vector2(left1, heightBase + height * 1.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "年龄有效", new Vector2(left1, heightBase + height * 2f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "年龄影响能力", new Vector2(left1, heightBase + height * 2.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "武将有可能独立", new Vector2(left1, heightBase + height * 3f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "容许势力合并", new Vector2(left1, heightBase + height * 3.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "人口小于兵力时禁止征兵", new Vector2(left1, heightBase + height * 4f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "默认开启天眼", new Vector2(left1, heightBase + height * 4.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "只有异族能納妃", new Vector2(left1, heightBase + height * 5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "开启作弊功能", new Vector2(left1, heightBase + height * 5.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "硬核模式(禁止S/L)", new Vector2(left1, heightBase + height * 6f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "生成虚拟子嗣", new Vector2(left1, heightBase + height * 6.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "使用简易AI战斗算法", new Vector2(left2, heightBase + height * 0f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "资料显示详细度", new Vector2(left2 - 60, heightBase + height * 0.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "武将战死率", new Vector2(left2 - 60, heightBase + height * 1f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "武将怀孕机率", new Vector2(left2 - 60, heightBase + height * 1.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "妃子怀孕机率", new Vector2(left2 - 60, heightBase + height * 2f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "招贤成功率", new Vector2(left2 - 60, heightBase + height * 2.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "搜索武将成功率", new Vector2(left2 - 60, heightBase + height * 3f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "灾难发生几率(1/此数)", new Vector2(left2 - 60, heightBase + height * 3.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "每回天数", new Vector2(left2 - 60, heightBase + height * 4f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "攻城节奏", new Vector2(left2 - 60, heightBase + height * 4.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);
                }
                else if (CurrentSetting == "人物")
                {
                    left1 = 230;
                    height = 62;
                    CacheManager.DrawAvatar(@"Content\Textures\Resources\Start\2rulemenu.png", new Rectangle(140, 26, 1000, 642), Color.White * alpha, false, true, TextureShape.None, null);

                    lbSettingList.ForEach(lb => lb.Draw(alpha));

                    var nsts = new NumericSetTextureF[] { nstMaxExperience, nstMaxSkill, nstPiLeiUp, nstPiLeiDown, nstExperienceUp, nstTreasureDiscover,
    nstFollowAttachPlus, nstFollowDefencePlus, nstSearchTime, nstGeneralChildsMax, nstGeneralChildsAppear, nstGeneralChildsSkill, nstChildsSkill, nstForbiddenDays };

                    foreach (var nst in nsts)
                    {
                        nst.Widthchange = -55;
                        nst.Heightchange = -5;
                        nst.leftTexture.Scale = 0.8f;
                        nst.rightTexture.Scale = 0.8f;
                        nst.Draw(alpha);
                    }

                    left2 = 670;


                    CacheManager.DrawString(Session.Current.Font, "最大经验", new Vector2(left1 - 60, heightBase + height * 0f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "最大能力", new Vector2(left1 - 60, heightBase + height * 0.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "疲累度增长", new Vector2(left1 - 60, heightBase + height * 1f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "疲累度下降", new Vector2(left1 - 60, heightBase + height * 1.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "经验增长率", new Vector2(left1 - 60, heightBase + height * 2.0f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "宝物发现概率", new Vector2(left1 - 60, heightBase + height * 2.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "追随将领攻击力加成", new Vector2(left1 - 60, heightBase + height * 3f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "追随将领防御力加成", new Vector2(left1 - 60, heightBase + height * 3.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "搜索时间", new Vector2(left1 - 60, heightBase + height * 4f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "武将子女上限", new Vector2(left1 - 60, heightBase + height * 4.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "子女登场年龄", new Vector2(left1 - 60, heightBase + height * 5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "生成武将能力乘数", new Vector2(left1 - 60, heightBase + height * 5.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "生成子女能力乘数", new Vector2(left1 - 60, heightBase + height * 6f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "禁仕天数乘数", new Vector2(left1 - 60, heightBase + height * 6.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    btConfigList2.ForEach(bt => bt.Draw());
                    CacheManager.DrawString(Session.Current.Font, "虚拟子嗣能力可超越上限", new Vector2(left2, heightBase + height * 0f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "武将关系会随游戏调整", new Vector2(left2, heightBase + height * 0.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);
                }
                else if (CurrentSetting == "参数")
                {
                    CacheManager.DrawAvatar(@"Content\Textures\Resources\Start\3parametermenu.png", new Rectangle(140, 26, 1000, 642), Color.White * alpha, false, true, TextureShape.None, null);

                    lbSettingList.ForEach(lb => lb.Draw(alpha));

                    var nsts = new NumericSetTextureF[] { nstNeiZheng, nstXunLian, nstBuChong, nstZiJing, nstLiangCao, nstBuDui, nstJianZhu, nstRenKou, nstWeiCheng, nstHuoYan,
                          nstMaiLiangNongYe, nstMaiLiangShangYe, nstZiJingHuanLiang, nstLiangCaoHuanZiJing, nstJiqiaoDian, nstNeiZhengZiJing, nstBuChongZiJing, nstBuChongTongZhi, nstBuChongMinXin, nstQianDuZiJing,
                          nstShuoFuZiJing, nstBaoJiangZiJing, nstJieLaoZiJing, nstPoHuaiZiJing, nstShanDongZiJing, nstLiuYanZiJing, nstBingYiShangXian, nstBingYiZengLiang, nstBuDuiJingYan, nstTongShuaiGongJi };

                    foreach (var nst in nsts)
                    {
                        nst.Widthchange = -55;
                        nst.Heightchange = -5;
                        nst.leftTexture.Scale = 0.8f;
                        nst.rightTexture.Scale = 0.8f;
                        nst.Draw(alpha);
                    }
                    left1 = 170;
                    height = 86;
                    CacheManager.DrawString(Session.Current.Font, "内政速率", new Vector2(left1, heightBase), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "训练速率", new Vector2(left1, heightBase + height * 0.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "补充速率", new Vector2(left1, heightBase + height * 1f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "资金收入率", new Vector2(left1, heightBase + height * 1.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "粮草收入率", new Vector2(left1, heightBase + height * 2.0f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "部队伤害率", new Vector2(left1, heightBase + height * 2.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "建筑伤害率", new Vector2(left1, heightBase + height * 3f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "人口默认增长", new Vector2(left1, heightBase + height * 3.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "围城统治单位", new Vector2(left1, heightBase + height * 4f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "火焰伤害率", new Vector2(left1, heightBase + height * 4.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);


                    left2 = left1 + 313;

                    CacheManager.DrawString(Session.Current.Font, "买粮所需农业", new Vector2(left2, heightBase), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "卖粮所需商业", new Vector2(left2, heightBase + height * 0.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "资金换粮乘数", new Vector2(left2, heightBase + height * 1f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "粮草换金除数", new Vector2(left2, heightBase + height * 1.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "技巧点乘数", new Vector2(left2, heightBase + height * 2.0f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "内政资金单位", new Vector2(left2, heightBase + height * 2.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "补充资金单位", new Vector2(left2, heightBase + height * 3f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "补充最小统治", new Vector2(left2, heightBase + height * 3.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "补充最小民心", new Vector2(left2, heightBase + height * 4f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "迁都资金单位", new Vector2(left2, heightBase + height * 4.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    int left3 = left2 + 317;

                    CacheManager.DrawString(Session.Current.Font, "说服所需资金", new Vector2(left3, heightBase), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "褒奖所需资金", new Vector2(left3, heightBase + height * 0.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "劫牢所需资金", new Vector2(left3, heightBase + height * 1f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "破坏所需资金", new Vector2(left3, heightBase + height * 1.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "煽动所需资金", new Vector2(left3, heightBase + height * 2.0f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "流言所需资金", new Vector2(left3, heightBase + height * 2.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "兵役上限", new Vector2(left3, heightBase + height * 3f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "兵役增量倍数", new Vector2(left3, heightBase + height * 3.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "部队经验上限", new Vector2(left3, heightBase + height * 4f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "统率攻击影响", new Vector2(left3, heightBase + height * 4.5f), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                }
                else if (CurrentSetting == "电脑")
                {
                    heightBase = 151;
                    CacheManager.DrawAvatar(@"Content\Textures\Resources\Start\4NPCmenu.png", new Rectangle(140, 26, 1000, 642), Color.White * alpha, false, true, TextureShape.None, null);

                    lbSettingList.ForEach(lb => lb.Draw(alpha));

                    var nsts = new NumericSetTextureF[] { nstDianNaoChuZhan, nstDianNaoShengTao, nstDianNaoYinWanJiaHeBing,
            nstDianNaoZiJing1, nstDianNaoZiJing2, nstDianNaoLiangCao1, nstDianNaoLiangCao2, nstDianNaoBuDuiGongJi1, nstDianNaoBuDuiGongJi2,
            nstDianNaoFangYu1, nstDianNaoFangYu2, nstDianNaoShangHai1, nstDianNaoShangHai2, nstDianNaoXunLian1, nstDianNaoXunLian2,
            nstDianNaoZhengBing1, nstDianNaoZhengBing2, nstDianNaoWuJiangJingYan1, nstDianNaoWuJiangJingYan2, nstDianNaoBuDuiJingYan1, nstDianNaoBuDuiJingYan2,
            nstDianNaoKangJi1, nstDianNaoKangJi2, nstDianNaoKangWei1, nstDianNaoKangWei2, nstDianNaoEWai1, nstDianNaoEWai2 };

                    int i = 1;
                    foreach (var nst in nsts)
                    {
                        nst.Widthchange = -50;
                        nst.Heightchange = -5;
                        nst.leftTexture.Scale = 0.8f;
                        nst.rightTexture.Scale = 0.8f;
                        nst.Draw(alpha);
                        if (i > 3 && i % 2 == 0)
                        {
                            CacheManager.DrawString(Session.Current.Font, "基", nst.Position + new Vector2(-30, 0), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                            CacheManager.DrawString(Session.Current.Font, "增", nst.Position + new Vector2(170, 0), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);
                        }
                        i++;
                    }

                    btConfigList4.ForEach(bt =>
                    { bt.Scale = 0.8f; bt.Draw(); });

                    CacheManager.DrawString(Session.Current.Font, "难度", new Vector2(505, 110), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);
                    int inHard = 0;
                    cbAIHardList.ForEach(cb =>
                    {
                        cb.Draw(null, Color.White * alpha);

                        CacheManager.DrawString(Session.Current.Font, hards2[inHard], new Vector2(cb.Position.X + 30 - 2, cb.Position.Y), Color.White * alpha, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

                        inHard++;
                    });
                    height = 70;
                    CacheManager.DrawString(Session.Current.Font, "电脑必成功说服没势力俘虏", new Vector2(left1, heightBase), Color.White * alpha, 0f, Vector2.Zero, 0.7f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "电脑必成功说服城中在野武将", new Vector2(left1, heightBase + height * 0.5f), Color.White * alpha, 0f, Vector2.Zero, 0.7f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "电脑必成功说服玩家势力俘虏", new Vector2(left1, heightBase + height * 1f), Color.White * alpha, 0f, Vector2.Zero, 0.7f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "电脑说服俘虏限忠诚不满100", new Vector2(left1, heightBase + height * 1.5f), Color.White * alpha, 0f, Vector2.Zero, 0.7f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "电脑视玩家为最大敌人", new Vector2(left1, heightBase + 1 + height * 2f), Color.White * alpha, 0f, Vector2.Zero, 0.7f, SpriteEffects.None, 1f);
                    CacheManager.DrawString(Session.Current.Font, "收入缩减率对玩家有效", new Vector2(left1, heightBase + 1 + height * 2.5f), Color.White * alpha, 0f, Vector2.Zero, 0.7f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "收入缩减率对电脑有效", new Vector2(left1, heightBase + 1 + height * 3f), Color.White * alpha, 0f, Vector2.Zero, 0.7f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "忽略电脑君主的战略倾向", new Vector2(left1, heightBase + 2 + height * 3.5f), Color.White * alpha, 0f, Vector2.Zero, 0.7f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "电脑优先处斩能力高者", new Vector2(left1, heightBase + 2 + height * 4f), Color.White * alpha, 0f, Vector2.Zero, 0.7f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "电脑处斩机率", new Vector2(left1 - 30, heightBase + 2 + height * 4.5f), Color.White * alpha, 0f, Vector2.Zero, 0.7f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "电脑声讨玩家", new Vector2(left1 - 30, heightBase + 3 + height * 5f), Color.White * alpha, 0f, Vector2.Zero, 0.7f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "电脑因玩家合并", new Vector2(left1 - 30, heightBase + 3 + height * 5.5f), Color.White * alpha, 0f, Vector2.Zero, 0.7f, SpriteEffects.None, 1f);

                    left2 = 525;

                    CacheManager.DrawString(Session.Current.Font, "电脑资金收入率", new Vector2(left2, heightBase), Color.White * alpha, 0f, Vector2.Zero, 0.7f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "电脑粮草收入率", new Vector2(left2, heightBase + height * 0.5f), Color.White * alpha, 0f, Vector2.Zero, 0.7f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "电脑部队攻击力乘数", new Vector2(left2, heightBase + height * 1f), Color.White * alpha, 0f, Vector2.Zero, 0.7f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "电脑部队防御力乘数", new Vector2(left2, heightBase + height * 1.5f), Color.White * alpha, 0f, Vector2.Zero, 0.7f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "电脑建筑伤害率乘数", new Vector2(left2, heightBase + 1 + height * 2f), Color.White * alpha, 0f, Vector2.Zero, 0.7f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "电脑训练速度", new Vector2(left2, heightBase + 1 + height * 2.5f), Color.White * alpha, 0f, Vector2.Zero, 0.7f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "电脑征兵速度", new Vector2(left2, heightBase + 1 + height * 3f), Color.White * alpha, 0f, Vector2.Zero, 0.7f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "电脑武将经验获得率", new Vector2(left2, heightBase + 2 + height * 3.5f), Color.White * alpha, 0f, Vector2.Zero, 0.7f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "电脑部队经验获得率", new Vector2(left2, heightBase + 2 + height * 4f), Color.White * alpha, 0f, Vector2.Zero, 0.7f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "电脑部队抗计率", new Vector2(left2, heightBase + 2 + height * 4.5f), Color.White * alpha, 0f, Vector2.Zero, 0.7f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "电脑部队抗围率", new Vector2(left2, heightBase + 3 + height * 5f), Color.White * alpha, 0f, Vector2.Zero, 0.7f, SpriteEffects.None, 1f);

                    CacheManager.DrawString(Session.Current.Font, "电脑额外人才", new Vector2(left2, heightBase + 3 + height * 5.5f), Color.White * alpha, 0f, Vector2.Zero, 0.7f, SpriteEffects.None, 1f);

                }

                btScenarioList.ForEach(bt => bt.Draw(null, Color.White * alpha));
            }
            else if (MenuType == MenuType.Save)
            {
                CacheManager.DrawAvatar(@"Content\Textures\Resources\Start\bg.png", Vector2.Zero, Color.White * alpha, 1f);
                CacheManager.DrawAvatar(@"Content\Textures\Resources\Start\reloadmenu-alpha.png", new Rectangle(240, 20, 800, 660), Color.White * alpha, false, true, TextureShape.None, null);
                btSaveList.ForEach(bt => bt.Draw(null, Color.White * alpha));
                CheckBoxSetting cbs = new CheckBoxSetting() { Offset = new Vector2(5, 2), Scale = 0.8f };
                btScenarioSelectListPaged.ForEach(bt =>
                {
                    int index = btScenarioSelectList.IndexOf(bt);
                    if (index >= 0)
                    {
                        Color color = bt.Selected ? Color.Yellow : Color.White;
                        bt.Draw(cbs);
                    }
                });

                if (!String.IsNullOrEmpty(message))
                {
                    CacheManager.DrawString(Session.Current.Font, message, new Vector2(40, 560), Color.Red * alpha);
                }
            }
            else if (MenuType == MenuType.Setting)
            {
                CacheManager.DrawAvatar(@"Content\Textures\Resources\Start\bg.png", Vector2.Zero, Color.White * alpha, 1f);

                CacheManager.DrawAvatar(@"Content\Textures\Resources\Start\settingmenu-alpha.png", new Rectangle(140, 26, 1000, 642), Color.White * alpha, false, true, TextureShape.None, null);

                btSettingList.ForEach(bt => { bt.Scale = 0.8f; bt.Draw(null, Color.White * alpha); });


                int left = 50 + 620 + 55;

                CacheManager.DrawString(Session.Current.Font, "MOD:", new Vector2(250, SettingRowY(0) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);

                for (int i = 0; i < mods.Count; i++)
                {
                    var mod = mods[i];

                    CacheManager.DrawString(Session.Current.Font, mod.Name, new Vector2(410 + 120 * i, SettingRowY(0) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);
                }

                #region 头像包CheckBox的标签

                CacheManager.DrawString(Session.Current.Font, "头像包:", new Vector2(250, SettingRowY(1) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);
                for (var i = 0; i < portraitPacks.Count; i++)
                {
                    var name = portraitPacks[i];
                    var labelStr = String.IsNullOrWhiteSpace(name) ? "原版" : name;
                    CacheManager.DrawString(Session.Current.Font, labelStr, new Vector2(410 + 120 * i, SettingRowY(1) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);
                }

                #endregion

                CacheManager.DrawString(Session.Current.Font, "语言：", new Vector2(250, SettingRowY(2) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);

                CacheManager.DrawString(Session.Current.Font, "简体中文", new Vector2(410, SettingRowY(2) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);

                CacheManager.DrawString(Session.Current.Font, "繁体中文", new Vector2(530, SettingRowY(2) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);

                CacheManager.DrawString(Session.Current.Font, "界面:", new Vector2(250, SettingRowY(3) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);

                CacheManager.DrawString(Session.Current.Font, "窗口模式", new Vector2(410, SettingRowY(3) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);

                CacheManager.DrawString(Session.Current.Font, "全屏模式", new Vector2(530, SettingRowY(3) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);

                //CacheManager.DrawString(Session.Current.Font, "战斗", new Vector2(50, 120 + 60 * 2), Color.White * alpha);

                //CacheManager.DrawString(Session.Current.Font, "快速战斗的速度", new Vector2(50 + 300, 120 + 60 * 2), Color.White * alpha);

                if (!Platform.IsMobilePlatForm)
                {
                    CacheManager.DrawString(Session.Current.Font, "分辨率：", new Vector2(250, SettingRowY(4) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);

                    btnSmallResolution.Alpha = alpha;
                    btnSmallResolution.Draw();

                    string resText = Setting.Current.Resolution ?? "";
                    float resLeft = btnSmallResolution.Position.X + btnSmallResolution.Width;
                    float resWidth = TextManager.MeasureText(resText, SettingTextScale).X;
                    CacheManager.DrawString(Session.Current.Font, resText, new Vector2(resLeft + (btnLargeResolution.Position.X - resLeft - resWidth) / 2, SettingRowY(4) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);

                    btnLargeResolution.Alpha = alpha;
                    btnLargeResolution.Draw();

                    this.LayoutUIScaleRow();
                    CacheManager.DrawString(Session.Current.Font, UIScaleLabel, new Vector2(UIScaleLeft, UIScaleTop + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);
                    btnSmallUIScale.Alpha = alpha;
                    btnSmallUIScale.Draw();
                    // 数值放在两个按钮正中间
                    int[] availableScales = this.GetAvailableUIScales();
                    string scaleText = UIScaleText(availableScales[this.GetUIScaleIndex(availableScales)]);
                    float textLeft = btnSmallUIScale.Position.X + btnSmallUIScale.Width;
                    float textWidth = TextManager.MeasureText(scaleText, SettingTextScale).X;
                    CacheManager.DrawString(Session.Current.Font, scaleText, new Vector2(textLeft + (btnLargeUIScale.Position.X - textLeft - textWidth) / 2, UIScaleTop + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);
                    btnLargeUIScale.Alpha = alpha;
                    btnLargeUIScale.Draw();
                }


                //tbBattleSpeed.tranAlpha = alpha;
                //tbBattleSpeed.Draw();

                //tbGamerName.tranAlpha = alpha;
                //tbGamerName.Draw();


                CacheManager.DrawString(Session.Current.Font, "音乐：", new Vector2(250, SettingRowY(5) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);

                CacheManager.DrawString(Session.Current.Font, "声音：", new Vector2(250, SettingRowY(6) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);
                var settingSliders = new[] { nstMusic, nstSound, nstArmySpeed, nstDialogTime, nstBattleSpeed, nstAutoSaveTime, nstShowNumberAddTime, nstSpeedUp };
                foreach (var nst in settingSliders)
                {
                    nst.Widthchange = -50;
                    nst.Heightchange = -5;
                    nst.leftTexture.Scale = 0.8f;
                    nst.rightTexture.Scale = 0.8f;
                    // 滑块内部数值字号与页面文字统一为 SettingTextScale
                    float sliderScaleRatio = (nst.leftTexture.Height + nst.Heightchange) / nst.leftTexture.Height;
                    nst.NumberTextScale = SettingTextScale / sliderScaleRatio;
                    nst.Draw(alpha);
                }

                CacheManager.DrawString(Session.Current.Font, "对话窗显示时间:", new Vector2(195, SettingRowY(7) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);

                CacheManager.DrawString(Session.Current.Font, "战斗速度(越大越慢):", new Vector2(195, SettingRowY(8) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);

                CacheManager.DrawString(Session.Current.Font, "部队移动(越大越慢)", new Vector2(195, SettingRowY(9) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);

                CacheManager.DrawString(Session.Current.Font, "自动存档,密度(天數)", new Vector2(195, SettingRowY(10) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);

                CacheManager.DrawString(Session.Current.Font, "数字显示时间增量", new Vector2(195, SettingRowY(11) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);

                CacheManager.DrawString(Session.Current.Font, "游戏速度(重进生效)", new Vector2(195, SettingRowY(12) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);


                CacheManager.DrawString(Session.Current.Font, "播放一般音效", new Vector2(left, SettingRowY(2) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);

                CacheManager.DrawString(Session.Current.Font, "播放战斗音效", new Vector2(left, SettingRowY(3) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);

                CacheManager.DrawString(Session.Current.Font, "播放战斗語音", new Vector2(left, SettingRowY(4) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);

                CacheManager.DrawString(Session.Current.Font, "显示地图烟幕", new Vector2(left, SettingRowY(5) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);

                CacheManager.DrawString(Session.Current.Font, "显示部队动画", new Vector2(left, SettingRowY(6) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);

                CacheManager.DrawString(Session.Current.Font, "被攻击时暂停游戏", new Vector2(left, SettingRowY(7) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);

                CacheManager.DrawString(Session.Current.Font, "从某列表中选择单一项时单击即确定", new Vector2(left, SettingRowY(8) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);

                CacheManager.DrawString(Session.Current.Font, "不提示小型设施的建设完成", new Vector2(left, SettingRowY(9) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);

                CacheManager.DrawString(Session.Current.Font, "提示人口的迁移", new Vector2(left, SettingRowY(10) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);

                CacheManager.DrawString(Session.Current.Font, "提示1000人以下的人口迁移", new Vector2(left, SettingRowY(11) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);

                CacheManager.DrawString(Session.Current.Font, "游戏窗体失去焦点时继续运行", new Vector2(left, SettingRowY(12) + SettingTextOffsetY), Color.White * alpha, 0f, Vector2.Zero, SettingTextScale, SpriteEffects.None, 1f);


                //btnTextureAlpha.Alpha = alpha;
                //btnTextureAlpha.Draw();

                //CacheManager.DrawString(Session.Current.Font, "处理材质Alpha", new Vector2(50 + 100, 120 + height * 5f), Color.Black * alpha);



            }
            else if (MenuType == MenuType.About)
            {
                CacheManager.DrawAvatar(@"Content\Textures\Resources\Start\bg.png", Vector2.Zero, Color.White * alpha, 1f);

                DrawTextPanelBackground(alpha, isLog: false);

                btAboutList.ForEach(bt => bt.Draw(null, Color.White * alpha));

                if (frame_about != null)
                {
                    frame_about.Aplha = alpha;
                    frame_about.Draw();
                }
            }
            else if (MenuType == MenuType.Log)
            {
                CacheManager.DrawAvatar(@"Content\Textures\Resources\Start\bg.png", Vector2.Zero, Color.White * alpha, 1f);

                DrawTextPanelBackground(alpha, isLog: true);

                btAboutList.ForEach(bt => bt.Draw(null, Color.White * alpha));

                if (frame_log != null)
                {
                    frame_log.Aplha = alpha;
                    frame_log.Draw();
                }
            }

            btPre.Draw(null, Color.White * alpha);
            btNext.Draw(null, Color.White * alpha);

            btPre1.Draw(null, Color.White * alpha);
            btNext1.Draw(null, Color.White * alpha);

            if (Platform.PlatFormType == PlatFormType.Win || Platform.PlatFormType == PlatFormType.Desktop || Platform.PlatFormType == PlatFormType.UWP && !Platform.IsMobile)
            {
                if (!Platform.Current.ApplyHardwareCursor(@"Content\Textures\Resources\MouseArrow\Normal.png"))
                {
                    CacheManager.DrawAvatar(@"Content\Textures\Resources\MouseArrow\Normal.png", InputManager.Position, Color.White * alpha, 1f);
                }
            }

            //var str = @"Content/Textures/GameComponents/tupianwenzi/Data/tupian/TruceDiplomaticRelation.jpg";

            //CacheManager.DrawAvatar(str, Vector2.Zero, Color.White, 1f);

            //str = @"Content/Textures/GameComponents/tupianwenzi/Data/tupian/beiyue.jpg";

            //CacheManager.DrawAvatar(str, new Vector2(0, 300), Color.White, 1f);

            //str = @"Content/Textures/GameComponents/PersonPortrait/Images/Default/19207.jpg";

            //CacheManager.DrawAvatar(str, new Vector2(500, 200), Color.White, 1f);

        }

        public void ExitScreen()
        {

        }

        private void TestTexture2D()
        {
            /*
            GraphicsDevice gd = Platform.GraphicsDevice;
            SpriteBatch batch1 = new SpriteBatch(gd);
            RenderTarget2D renderTarget2D = new RenderTarget2D(gd, 300, 300, false, gd.PresentationParameters.BackBufferFormat, DepthFormat.Depth24);
            gd.SetRenderTarget(renderTarget2D);
            gd.DepthStencilState = new DepthStencilState() { DepthBufferEnable = true };

            ///还有一个问题，滚动条内是否可以有按钮等控件
            Texture2D t = new Texture2D(gd, 400, 200);
            Texture2D tt = Platform.Current.LoadTexture(@"Content\Textures\Resources\Start\ExitGame.png");
            Color[] c = new Color[400 * 200];
            for (int i = 0; i < 100; i++)
                for (int j = 30; j < 50; j++)
                {
                    int p = i * 400 + j;
                    //if (j < 100)
                    c[p] = Color.Yellow;
                }
            t.SetData(c);

            Color[] c2 = new Color[tt.Width * tt.Height];
            tt.GetData(c2);

            Texture2D t3 = new Texture2D(gd, tt.Width, tt.Height);
            t3.SetData(c2, 0, c2.Length);
            for (int i = 100; i < tt.Width + 100; i++)
                for (int j = 50; j < tt.Height + 50; j++)
                {
                    int p = j * t.Width + i;
                    int p2 = (j - 50) * tt.Width + i - 100;
                    c[p] = c2[p2];
                }

            //for (int i = 0; i < c2.Length; i++)
            //    c[i] = c2[i];
            t.SetData(c);
            //Session.Current.SpriteBatch.Draw(t, new Vector2(100, 200), Color.White);
            //Session.Current.SpriteBatch.Draw(t3, new Vector2(300, 400), Color.White);
            //TextContent tc = new TextContent(new Vector2(1, 1), "试试吧看看s试\n试就试试", null);
            //tc.DrawTexture();
            //

            batch1.Begin();
            //batch1.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend,SamplerState.LinearClamp, DepthStencilState.Default, RasterizerState.CullNone);
            batch1.Draw(t, new Vector2(50, 50), null, Color.White, 0f, Vector2.Zero, 0.5f, SpriteEffects.None, 0f);
            //Session.Current.SpriteBatch.Draw(t, new Vector2(50, 50), Color.White);
            //Session.Current.SpriteBatch.Draw(t3, new Vector2(50, 150), Color.White);
            batch1.End();
            gd.SetRenderTarget(null);
            //
            //Matrix m=Matrix.CreateScale()
            //Session.Current.SpriteBatch.Draw(renderTarget2D, new Vector2(400, 50),Color.White* 0.5f);
            //batch1.Begin();
            //batch1.Draw(renderTarget2D, new Vector2(400, 50), Color.White*0.5f);
            //batch1.End();

            //TextureContent textureContent = new TextureContent(new Vector2(1, 1), @"Content\Textures\Resources\Start\ExitGame.png", null);
            //textureContent.DrawTexture();
            //Session.Current.SpriteBatch.Draw(textureContent.Texture, new Vector2(0, 50), Color.White);
            */
            #region 测试Frame

            //if(frame==null)
            //frame = new Frame(new Vector2(150, 150), new Rectangle(0, 0, 100, 100), null);

            //frame.VisualFrame = new Rectangle(200, h, 100, 100);
            //frame.VisualFrame.Y = h;
            //frame.VisualFrame.X = 0;
            //Rectangle? rr = new Rectangle(0, 0, 100, 100);
            //frame.VisualFrame.Value.Offset(0, h);
            frame_about.Draw();
            //h++;
            //if (h > frame.CanvasHeight)
            //    h = 0;

            #endregion

        }
    }
}
