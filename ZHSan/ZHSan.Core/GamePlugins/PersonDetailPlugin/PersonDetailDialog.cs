using FontStashSharp;
using GameEnums;
using GameGlobal;
using GameManager;
using GameObjects;
using GameObjects.Conditions;
using GameObjects.Influences;
using GameObjects.PersonDetail;
using Microsoft.Xna.Framework;
using Myra.Events;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using Platforms;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using WorldOfTheThreeKingdoms.GameScreens;
using static GameManager.MyraWidgets;

namespace PersonDetailPlugin
{
    /// <summary>
    /// 人物详情。左栏固定显示头像、姓名、所在和战力，右侧页签切换总览、称号与技能、生平、档案四页。
    /// 底板和分区都用MyraSkin的底板图，与城池详情一致。左栏宽度固定，右侧随窗口大小和界面缩放变宽变窄。
    /// 称号、技能、特技、宝物的说明和旧界面一样，鼠标悬停时浮出；触屏上点一下也能看。宝物栏点击赏赐。
    /// </summary>
    internal class PersonDetailDialog
    {
        // 弹窗离窗口边缘至少留这么多
        private const int ScreenMarginX = 40;
        private const int ScreenMarginY = 30;
        private const int MinDialogWidth = 940;
        private const int MaxDialogWidth = 1060;
        private const int MinDialogHeight = 560;
        private const int MaxDialogHeight = 640;

        // 底板：内容要避开四周的花纹，上边留得少，让标题落在底板那条横线的上面。与城池详情一致
        private const int DialogPadding = 28;
        private const int DialogPaddingTop = 7;
        private const int TitleRowHeight = 34;
        private const int BodySpacing = 10;
        // 分区也用底板图，标题写在分区那条横线上面
        private const int PanelPadding = 14;
        private const int PanelTitleTop = 12;
        private const int PanelTitleHeight = 28;
        private const int PanelTitleGap = 6;

        // 左栏
        private const int LeftWidth = 312;
        private const int LeftInnerWidth = LeftWidth - 2 * PanelPadding;
        // 头部：头像在左，右边竖排姓名、字、性别生卒、性格
        private const int MaxPortraitSize = 150;
        private const int MinPortraitSize = 96;
        private const int PortraitGap = 12;
        private const int NameFontSize = 30;
        // 四个字以上的姓名用小一号的字，头像右边放得下
        private const int LongNameFontSize = 24;
        private const int HeaderTextSpacing = 6;
        // 战力：一张扁卡片，两个数并排
        private const int ForceHeight = 50;
        private const int ForceFontSize = MyraSkin.FontSizeSection;
        // 君主、所在等排成两列
        private const int InfoRowHeight = 24;
        private const int InfoRowSpacing = 6;
        private const int InfoLabelWidth = 42;
        private const int LeftGap = 10;
        // 性情：六个小格子，下面几行“名称 数值”
        private const int TemperTitleHeight = 28;
        private const int TemperCellHeight = 44;
        private const int TemperCellSpacing = 6;
        private const int TemperRowCount = 4;
        private const int TemperRowHeight = 24;
        private const int MinTemperRowHeight = 21;
        private const int MaxTemperRowHeight = 30;

        // 右侧
        private const int ColumnGap = 24;
        // 生平页内容太长时用的小页签
        private const int SubTabHeight = 34;
        private const int SubTabGap = 16;
        private const int SectionGap = 22;
        private const int ScrollBarWidth = 18;

        // 总览页
        // 能力占整个宽度：左边雷达图，右边五行，每行名称、数值、Exp和经验条排在一条线上
        private const int MaxRadarSize = 190;
        private const int AbilityGap = 24;
        private const int AbilityNameWidth = 48;
        private const int AbilityValueWidth = 50;
        // 经验条和能力数值隔开，免得看成是数值的进度条
        private const int AbilityExperienceGap = 24;
        private const int AbilityExpLabelSpacing = 8;
        private const int AbilityBarHeight = 6;
        // 宝物一行7个，两行放得下12个固定栏位和多出来的一两件
        private const int TreasureSlotsPerRow = 7;
        private const int TreasureSlotSpacing = 8;
        private const int MaxTreasureSlotSize = 80;
        private const int TreasureHintGap = 10;
        private const int TreasureHintHeight = 20;
        private const int TreasureDetailPictureSize = 52;
        private const int TemperCardSpacing = 10;

        // 称号与技能页：格子大小按数据里的种类数、行列数算，这里是上限
        private const int SlotSpacing = 8;
        private const int TitleSlotsPerRow = 6;
        private const int TitleSlotHeight = 52;
        private const int MaxSkillCellWidth = 64;
        private const int MaxSkillCellHeight = 34;
        private const int StuntSlotsPerRow = 2;
        private const int MaxStuntSlotHeight = 46;

        // 档案页
        private const int ExperienceCellHeight = 60;
        private const int ExperienceColumns = 3;
        // 与经验图标原图36×36一致，不缩放时一个像素对一个像素
        private const int ExperienceIconSize = 36;
        private const int CloseTileWidth = 64;
        private const int CloseTileSpacing = 10;
        // 经验图标，文件名是经验的英文名，开了界面缩放时有@2x图就用@2x图
        private const string ExperienceIconPath = "Content/Textures/GameComponents/PersonDetail/Data/Experience/";
        // 没有专门的经验图标时，兵种经验借用部队标题栏的兵种图标，文件名是兵种类型编号：0步兵、1弓弩、2骑兵、3水军、4器械
        private const string TroopKindIconPath = "Content/Textures/GameComponents/TroopTitle/Data/TroopKind/";
        // 经验分级的门槛，取自数据里修习称号、技能的经验条件：兵种经验条件从1000到30000，其他经验从1000到10000
        private static readonly int[] TroopExperienceGrades = { 1000, 4000, 10000, 20000 };
        private static readonly int[] OtherExperienceGrades = { 1000, 3000, 5000, 8000 };
        private static readonly string[] GradeNames = { "D", "C", "B", "A", "S" };

        private const string DefaultTreasurePicture = "Content/Textures/Resources/Treasure/9999.png";

        // 人物面板上显示的宝物栏位，与旧界面的顺序一致。不在这些种类里的宝物排在后面
        private static readonly int[] TreasureGroups = { 4000, 4100, 3214, 1100, 4700, 3200, 1200, 1300, 1700, 300, 2900, 2001 };
        private static readonly Regex InGameLine = new Regex(@"^(\d+)年(\d+)月(?:(\d+)日)?[：:，,]\s*(.*)$");
        private static readonly Regex LifeQuoteHighlight = new Regex(@"[「『][^」』]+[」』]");
        private static readonly Regex LifeTitleHighlight = new Regex(@"(?:获得了(?<t>[^，。]+?)称号|被封为(?<t>[^，。]+?)(?:。|$)|(?:出任|任命为)(?<t>[^，。]+?)(?:了)?(?:。|$)|(?:获封|自立为)(?<t>[^，。]+?)(?:爵位)?(?:。|$))");
        private static readonly Regex LifeNumberHighlight = new Regex(@"\d+(?:部|支部队|岁)");
        private static readonly Regex LifePositiveHighlight = new Regex(@"登基称帝|一统天下|统一了全国|举旗自立|将其生擒|斩之于阵前|斩之于沙场|力斩之|将其斩落马下|说降之|生擒之|对方被俘虏|对方被击杀|对方被擊殺|令对方战死沙场|义结金兰|结为伉俪|结为夫妻|结为义兄弟|结为义姊妹");
        private static readonly Regex LifeDangerHighlight = new Regex(@"力竭阵亡|阵亡|战死了|力屈被俘|被俘虏|反遭格杀|同归于尽|覆灭|灭亡了|为[^，。]+?所斩|遭[^，。]+?刺杀身亡");

        // 生平剧本页布局常量
        private const int CareerSummaryHeight = 48;
        private const int CareerSummaryGap = 10;
        private const int CareerCellSpacing = 6;
        private const int LifeAxisTrackWidth = 7;
        private const int LifeAxisCenterX = 3;
        private const int LifeAxisGap = 10;
        private const int LifeMonthWidth = 38;
        private const int LifeMonthGap = 12;

        // 配色沿用MyraSkin，与城池详情一致
        private static readonly Color CardSelectedColor = MyraSkin.ListRowSelectedColor;
        private static readonly Color DividerColor = new Color(58, 76, 86);
        private static readonly Color TextPrimary = MyraSkin.TextPrimary;
        private static readonly Color TextSecondary = MyraSkin.TextSecondary;
        private static readonly Color TextMuted = MyraSkin.TextDisabled;
        private static readonly Color Gold = MyraSkin.TextHighlight;
        private static readonly Color GoldLight = MyraSkin.TextHighlight;
        private static readonly Color Green = MyraSkin.TextFriendly;
        private static readonly Color Warning = MyraSkin.TextWarning;
        private static readonly Color Hostile = MyraSkin.TextHostile;
        // 称号等级分档的颜色，从低到高：普通、绿、蓝、紫、橙
        private static readonly Color TierGreen = new Color(0x8F, 0xBF, 0x6A);
        private static readonly Color TierBlue = new Color(0x5E, 0x9C, 0xC8);
        private static readonly Color TierViolet = new Color(0xB4, 0x8C, 0xD2);
        private static readonly Color TierOrange = new Color(0xE0, 0x9A, 0x50);
        // 经验分级的颜色，从D到S：浅灰、草绿、青蓝、雅紫、金橙
        private static readonly Color[] GradeColors =
        {
            new Color(0x9B, 0x9D, 0x97),
            new Color(0x6A, 0x9A, 0x62),
            new Color(0x62, 0x99, 0xB8),
            new Color(0xA4, 0x7A, 0xBB),
            new Color(0xD9, 0xA0, 0x40)
        };

        private readonly Person person;
        private readonly bool playVoice;
        private readonly List<Skill> skills;
        private readonly List<Tab> tabs = new List<Tab>();
        private readonly List<LifeEntry> lifeEntries;
        private readonly int conqueredEnemyCityCount;
        private readonly int conqueredEmptyCityCount;

        private LifeCategory selectedLifeCategory = LifeCategory.All;
        private bool lifeAscending;
        private Panel lifeFilterBar;
        private VerticalStackPanel lifeTimelineHost;
        private ScrollViewer lifeTimelineViewer;
        private int lifeTimelineWidth;
        private readonly List<FilterButtonItem> lifeFilterButtons = new List<FilterButtonItem>();
        private Label lifeOrderLabel;

        // 随窗口大小算出来的尺寸
        private readonly int dialogWidth;
        private readonly int dialogHeight;
        private readonly int bodyHeight;
        private readonly int rightWidth;
        private readonly int rightInnerWidth;
        private readonly int contentHeight;
        private readonly bool hasLocalOffice;
        private readonly int leftGap;
        private readonly int infoRowSpacing;
        private readonly int portraitSize;
        private readonly int temperRowHeight;

        private VerticalStackPanel treasureSlotsPanel;
        private RadarChart radarChart;
        private Label treasureCountLabel;
        private Label loyaltyValueLabel;

        private Panel mask;
        private MyraPopover popover;
        private readonly MyraDragScroll dragScroll = new MyraDragScroll();

        // 传给MyraUI的根控件，用来判断本窗口是否在最上层
        private Widget root;

        private PersonDetailDialog(Person person, bool playVoice)
        {
            this.person = person;
            this.playVoice = playVoice;
            this.skills = Session.Current.Scenario.GameCommonData.AllSkills.Values.ToList();
            this.lifeEntries = ParseLifeEntries(person.PersonBiography?.InGame, !YearTable.ShouldShowAge(person), out this.conqueredEnemyCityCount, out this.conqueredEmptyCityCount);

            Point size = MyraUI.LayoutSize;
            this.dialogWidth = MathHelper.Clamp(size.X - 2 * ScreenMarginX, MinDialogWidth, MaxDialogWidth);
            this.dialogHeight = MathHelper.Clamp(size.Y - 2 * ScreenMarginY, MinDialogHeight, MaxDialogHeight);
            this.bodyHeight = this.dialogHeight - DialogPaddingTop - TitleRowHeight - BodySpacing - DialogPadding;
            this.rightWidth = this.dialogWidth - 2 * DialogPadding - LeftWidth - BodySpacing;
            this.rightInnerWidth = this.rightWidth - 2 * PanelPadding;
            this.contentHeight = this.bodyHeight - PanelTitleTop - PanelTitleHeight - PanelTitleGap - PanelPadding;
            // 左栏先保证性情每行有默认高度，剩下的给头像；有“任职”行时同步计入高度并微调行距，避免底部“善名 / 疲劳”被裁掉
            this.hasLocalOffice = !string.IsNullOrEmpty(person.LocalOfficeTitle);
            this.leftGap = this.hasLocalOffice ? 8 : LeftGap;
            this.infoRowSpacing = this.hasLocalOffice ? 5 : InfoRowSpacing;
            int infoRowCount = this.hasLocalOffice ? 4 : 3;
            int leftFixedHeight = this.leftGap + ForceHeight + this.leftGap
                + infoRowCount * InfoRowHeight + (infoRowCount - 1) * this.infoRowSpacing
                + this.leftGap + TemperTitleHeight + 2 * TemperCellHeight + TemperCellSpacing + 8;
            int leftHeight = this.bodyHeight - 2 * PanelPadding - leftFixedHeight;
            this.portraitSize = MathHelper.Clamp(leftHeight - TemperRowCount * TemperRowHeight, MinPortraitSize, MaxPortraitSize);
            this.temperRowHeight = MathHelper.Clamp((leftHeight - this.portraitSize) / TemperRowCount, MinTemperRowHeight, MaxTemperRowHeight);
        }

        /// <summary>
        /// 显示人物详情
        /// </summary>
        /// <param name="person">要查看的人物</param>
        /// <param name="playVoice">打开时是否播放人物语音，取自旧界面配置里的PersonSound开关</param>
        public static void Show(Person person, bool playVoice)
        {
            if (person == null)
            {
                return;
            }
            var dialog = new PersonDetailDialog(person, playVoice);
            // 面板显示期间占住一个未完成工作，地图和工具栏就不会响应鼠标键盘
            Session.MainGame.mainGameScreen.PushUndoneWork(new UndoneWorkItem(UndoneWorkKind.SubDialog, DialogKind.PersonDetail));
            dialog.root = dialog.Build();
            dialog.dragScroll.Attach(dialog.root, dialog.popover);
            MyraUI.Show(dialog.root, dialog.Close);
            dialog.PlayVoice();
        }

        private void Close()
        {
            this.dragScroll.Detach();
            this.radarChart?.Dispose();
            MyraUI.Close(() =>
            {
                // 等鼠标键松开之后再把输入还给地图，关闭面板的这次点击才不会落到地图上
                if (Session.MainGame.mainGameScreen.PopUndoneWork().Kind != UndoneWorkKind.SubDialog)
                {
                    throw new Exception("The UndoneWork is not a SubDialog.");
                }
            });
        }

        // 与旧界面一致：大地图菜单展开时不播放
        private void PlayVoice()
        {
            if (!this.playVoice || Session.LargeContextMenu)
            {
                return;
            }
            string sound = Platform.Current.GetPersonVioce(this.person, "");
            if (sound != null && sound.EndsWith(".wav"))
            {
                Session.MainGame.mainGameScreen.PlayNormalSound(sound);
            }
        }

        private Widget Build()
        {
            this.mask = new Panel
            {
                // 半透明遮罩铺满窗口，压暗后面的游戏界面，避免底层列表文字干扰长文本阅读
                Background = new SolidBrush(new Color(0, 0, 0, 180))
            };
            var dialog = new VerticalStackPanel
            {
                Width = this.dialogWidth,
                Height = this.dialogHeight,
                Spacing = BodySpacing,
                Padding = new Thickness(DialogPadding, DialogPaddingTop, DialogPadding, DialogPadding),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Background = MyraSkin.PanelBackground
            };
            // 说明浮层按弹窗本体定位，盖在内容上面，所以最后加到遮罩里
            this.popover = new MyraPopover(this.mask, dialog);
            dialog.Widgets.Add(this.BuildTitle());
            var body = new HorizontalStackPanel
            {
                Spacing = BodySpacing,
                Height = this.bodyHeight
            };
            body.Widgets.Add(this.BuildLeft());
            body.Widgets.Add(this.BuildRight());
            dialog.Widgets.Add(body);
            this.mask.Widgets.Add(dialog);
            this.mask.Widgets.Add(this.popover.Widget);
            this.SelectTab(this.tabs[0]);
            return this.mask;
        }

        #region 左栏

        // 标题：居中写“人物详情”，右上角关闭按钮。姓名放在左栏
        private Widget BuildTitle()
        {
            var row = new Panel
            {
                Height = TitleRowHeight
            };
            Label title = CreateLabel("人物详情", MyraSkin.FontSizeTitle, MyraSkin.TextTitle);
            title.HorizontalAlignment = HorizontalAlignment.Center;
            title.VerticalAlignment = VerticalAlignment.Center;
            row.Widgets.Add(title);
            Button close = CreateCloseButton(this.Close);
            close.VerticalAlignment = VerticalAlignment.Center;
            row.Widgets.Add(close);
            return row;
        }

        // 左栏：头部是头像和姓名简介，下面战力、君主所在等两列信息，最下面性情。
        // 不要分区标题，底板用不带标题横线的
        private Widget BuildLeft()
        {
            Person p = this.person;
            var column = new VerticalStackPanel
            {
                Width = LeftWidth,
                Padding = new Thickness(PanelPadding),
                Background = MyraSkin.PlainPanelBackground
            };
            column.Widgets.Add(this.BuildHeader());
            column.Widgets.Add(CreateSpacer(this.leftGap));
            column.Widgets.Add(this.BuildForces());
            column.Widgets.Add(CreateSpacer(this.leftGap));

            int cellWidth = LeftInnerWidth / 2;
            Person leader = p.BelongedFaction?.Leader;
            var info = new VerticalStackPanel
            {
                Spacing = this.infoRowSpacing
            };
            var row = new HorizontalStackPanel();
            row.Widgets.Add(CreateInfoRow("君主", leader == null ? "无" : leader.Name, leader == null ? TextSecondary : TextPrimary, cellWidth));
            row.Widgets.Add(CreateInfoRow("所在", p.Location, TextPrimary, cellWidth));
            info.Widgets.Add(row);
            row = new HorizontalStackPanel();
            row.Widgets.Add(CreateInfoRow("工作", p.WorkKindString, TextPrimary, cellWidth));
            row.Widgets.Add(CreateInfoRow("忠诚", p.BelongedFaction == null ? "----" : p.Loyalty.ToString(), TextPrimary, cellWidth, out this.loyaltyValueLabel));
            info.Widgets.Add(row);
            if (this.hasLocalOffice)
            {
                info.Widgets.Add(CreateInfoRow("任职", p.LocalOfficeTitle, Gold, LeftInnerWidth));
            }
            info.Widgets.Add(this.CreateStatusRow());
            column.Widgets.Add(info);
            column.Widgets.Add(CreateSpacer(this.leftGap));
            column.Widgets.Add(this.BuildTemper());
            return column;
        }

        // 头部：头像在左，右边竖排姓名、字、性别生卒、性格，整体和头像竖直居中
        private Widget BuildHeader()
        {
            Person p = this.person;
            var header = new HorizontalStackPanel
            {
                Spacing = PortraitGap,
                Height = this.portraitSize
            };
            header.Widgets.Add(this.BuildPortrait());
            // 文字这一列给定宽度，宽度不定时Myra会把超宽的字居中摆放，左边被裁掉
            int textWidth = LeftInnerWidth - PortraitGap - this.portraitSize;
            var text = new VerticalStackPanel
            {
                Width = textWidth,
                Spacing = HeaderTextSpacing,
                VerticalAlignment = VerticalAlignment.Center
            };
            int nameSize = (p.Name ?? "").Length >= 4 ? LongNameFontSize : NameFontSize;
            text.Widgets.Add(CreateWrappedLabel(p.Name, nameSize, TextPrimary, textWidth));
            if (!string.IsNullOrEmpty(p.CalledName))
            {
                text.Widgets.Add(CreateLabel("字 " + p.CalledName, MyraSkin.FontSizeBody, MyraSkin.TextTitle));
            }
            // 隶变字库里没有“–”“—”这类长横线，会画成空白，用普通减号
            text.Widgets.Add(CreateLabel(p.SexString + " · " + p.YearBorn + "-" + p.YearDead, MyraSkin.FontSizeCaption, TextSecondary));
            text.Widgets.Add(CreateLabel("性格 " + p.CharacterString + (p.Alive ? "" : " · 已故"), MyraSkin.FontSizeCaption, TextSecondary));
            header.Widgets.Add(text);
            return header;
        }

        // 战力：一张扁卡片，中间一条竖线，左右各一个数
        private Widget BuildForces()
        {
            var card = new HorizontalStackPanel
            {
                Height = ForceHeight,
                Background = new FrameBrush(CardColor, LineColor, false)
            };
            int half = (LeftInnerWidth - 1) / 2;
            card.Widgets.Add(CreateForceCell("主将战力", this.person.FightingForce, Gold, half));
            card.Widgets.Add(new Panel
            {
                Width = 1,
                Margin = new Thickness(0, 8, 0, 8),
                Background = new SolidBrush(LineColor)
            });
            card.Widgets.Add(CreateForceCell("副将战力", this.person.SubFightingForce, TextPrimary, half));
            return card;
        }

        private static Widget CreateForceCell(string title, int value, Color valueColor, int width)
        {
            var cell = new Panel
            {
                Width = width,
                Padding = new Thickness(4, 0, 4, 0)
            };
            cell.Widgets.Add(CreateCellContent(title, value.ToString("#,0"), ForceFontSize, valueColor));
            return cell;
        }

        // 性情：标题、六个小格子，下面几行虚线分隔的其他数据
        private Widget BuildTemper()
        {
            Person p = this.person;
            var column = new VerticalStackPanel();
            var title = new Panel
            {
                Height = TemperTitleHeight
            };
            Label label = CreateLabel("性情", MyraSkin.FontSizeLead, MyraSkin.TextTitle);
            label.VerticalAlignment = VerticalAlignment.Center;
            title.Widgets.Add(label);
            column.Widgets.Add(title);

            int cellWidth = (LeftInnerWidth - 2 * TemperCellSpacing) / 3;
            var cells = new[]
            {
                new KeyValuePair<string, int>("勇猛", p.Braveness),
                new KeyValuePair<string, int>("冷静", p.Calmness),
                new KeyValuePair<string, int>("义理", p.PersonalLoyalty),
                new KeyValuePair<string, int>("野心", p.Ambition),
                new KeyValuePair<string, int>("相性", p.Ideal),
                new KeyValuePair<string, int>("名声", p.Reputation),
            };
            var grid = new VerticalStackPanel
            {
                Spacing = TemperCellSpacing
            };
            for (int i = 0; i < cells.Length; i += 3)
            {
                var row = new HorizontalStackPanel
                {
                    Spacing = TemperCellSpacing
                };
                for (int j = i; j < i + 3 && j < cells.Length; j++)
                {
                    row.Widgets.Add(CreateTemperCell(cells[j].Key, cells[j].Value.ToString("#,0"), cellWidth));
                }
                grid.Widgets.Add(row);
            }
            column.Widgets.Add(grid);
            column.Widgets.Add(CreateSpacer(8));

            IdealTendencyKind tendency = p.IdealTendency;
            column.Widgets.Add(this.CreateTemperRow("出仕相性考虑", tendency == null ? "----" : tendency.Name, tendency == null ? null : " · " + tendency.Offset));
            column.Widgets.Add(this.CreateTemperRow("是否会独立", p.LeaderPossibility ? "是" : "否", null));
            column.Widgets.Add(this.CreateTemperRow("功绩", p.OfficerMerit.ToString("#,0"), null));
            column.Widgets.Add(this.CreateTemperRow("善名 / 疲劳", p.Karma + " / " + p.Tiredness, null));
            return column;
        }

        private static Widget CreateTemperCell(string title, string value, int width)
        {
            var cell = new Panel
            {
                Width = width,
                Height = TemperCellHeight,
                Padding = new Thickness(4, 0, 4, 0),
                Background = new FrameBrush(CardColor, LineColor, false)
            };
            cell.Widgets.Add(CreateCellContent(title, value, MyraSkin.FontSizePrimary, TextPrimary));
            return cell;
        }

        private Widget CreateTemperRow(string title, string value, string note)
        {
            var row = new Panel
            {
                Height = this.temperRowHeight
            };
            Label label = CreateLabel(title, MyraSkin.FontSizeCaption, TextSecondary);
            label.VerticalAlignment = VerticalAlignment.Center;
            row.Widgets.Add(label);
            var values = new HorizontalStackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            values.Widgets.Add(CreateLabel(value, MyraSkin.FontSizeCaption, TextPrimary));
            if (note != null)
            {
                values.Widgets.Add(CreateLabel(note, MyraSkin.FontSizeCaption, TextSecondary));
            }
            row.Widgets.Add(values);
            row.Widgets.Add(new Panel
            {
                Height = 1,
                VerticalAlignment = VerticalAlignment.Bottom,
                Background = new DashLineBrush(LineColor)
            });
            return row;
        }

        private Widget BuildPortrait()
        {
            var frame = new Panel
            {
                Width = this.portraitSize,
                Height = this.portraitSize,
                HorizontalAlignment = HorizontalAlignment.Left,
                Background = new SolidBrush(CardColor),
                Border = new SolidBrush(LineColor),
                BorderThickness = new Thickness(1)
            };
            frame.Widgets.Add(new Image
            {
                Renderable = new DiplomacyDialog.PortraitImage(this.person, PortraitSize.Medium, this.portraitSize - 2, this.portraitSize - 2)
            });
            return frame;
        }

        private static Widget CreateInfoRow(string title, string value, Color valueColor, int width)
        {
            return CreateInfoRow(title, value, valueColor, width, out _);
        }

        private static Widget CreateInfoRow(string title, string value, Color valueColor, int width, out Label valueLabel)
        {
            var row = new HorizontalStackPanel
            {
                Width = width,
                Height = InfoRowHeight
            };
            Label label = CreateLabel(title, MyraSkin.FontSizeCaption, TextSecondary);
            label.Width = InfoLabelWidth;
            label.VerticalAlignment = VerticalAlignment.Center;
            row.Widgets.Add(label);
            valueLabel = CreateLabel(value, MyraSkin.FontSizeCaption, valueColor);
            valueLabel.VerticalAlignment = VerticalAlignment.Center;
            row.Widgets.Add(valueLabel);
            return row;
        }

        // 状态：伤病做成带底色的标签，健康绿、轻伤黄、更重的红，临时状态用红色标签跟在后面。
        // 标签左边与上面几行的数值对齐
        private Widget CreateStatusRow()
        {
            string injury = this.person.InjuryString;
            Color color = injury == "健康" ? Green : injury == "轻伤" ? Warning : Hostile;
            var row = new HorizontalStackPanel
            {
                Height = InfoRowHeight
            };
            Label label = CreateLabel("状态", MyraSkin.FontSizeCaption, TextSecondary);
            label.Width = InfoLabelWidth;
            label.VerticalAlignment = VerticalAlignment.Center;
            row.Widgets.Add(label);
            var tags = new HorizontalStackPanel
            {
                Spacing = 6,
                VerticalAlignment = VerticalAlignment.Center
            };
            tags.Widgets.Add(CreateTag(injury, color));
            foreach (string effect in this.person.GetStatusEffects())
            {
                tags.Widgets.Add(CreateTag(effect, Hostile));
            }
            row.Widgets.Add(tags);
            return row;
        }


        #endregion

        #region 右侧和页签

        private Widget BuildRight()
        {
            var right = new VerticalStackPanel
            {
                Width = this.rightWidth,
                Padding = new Thickness(PanelPadding, PanelTitleTop, PanelPadding, PanelPadding),
                Background = MyraSkin.PanelBackground
            };
            this.tabs.Add(new Tab("总览", this.BuildOverviewPage()));
            this.tabs.Add(new Tab("称号与技能", this.BuildAbilityPage()));
            this.tabs.Add(new Tab("生平", this.BuildLifePage()));
            this.tabs.Add(new Tab("档案", this.BuildArchivePage()));
            right.Widgets.Add(this.BuildTabBar());
            right.Widgets.Add(CreateSpacer(PanelTitleGap));

            var pages = new Panel
            {
                Height = this.contentHeight
            };
            foreach (Tab tab in this.tabs)
            {
                pages.Widgets.Add(tab.Page);
            }
            right.Widgets.Add(pages);
            return right;
        }

        // 页签写在右侧分区的标题位置，落在底板横线上面，与城池详情的页签一样
        private Widget BuildTabBar()
        {
            var bar = new Panel
            {
                Height = PanelTitleHeight
            };
            var row = new HorizontalStackPanel
            {
                Spacing = 4,
                HorizontalAlignment = HorizontalAlignment.Left
            };
            foreach (Tab tab in this.tabs)
            {
                row.Widgets.Add(CreateTabButton(tab, MyraSkin.FontSizePrimary, PanelTitleHeight, () => this.SelectTab(tab)));
            }
            bar.Widgets.Add(row);
            return bar;
        }

        // 页签按钮：顶部的大页签和生平页里的小页签共用
        private static Button CreateTabButton(Tab tab, int fontSize, int height, Action onClick)
        {
            SpriteFontBase font = TextManager.GetFont(fontSize);
            int width = (int)Math.Ceiling(font.MeasureString(tab.Title).X) + 28;
            tab.Label = CreateLabel(tab.Title, fontSize, TextSecondary);
            tab.Label.HorizontalAlignment = HorizontalAlignment.Center;
            tab.Label.VerticalAlignment = VerticalAlignment.Center;
            tab.Line = new Panel
            {
                Height = 2,
                Margin = new Thickness(6, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Bottom
            };
            var content = new Panel();
            content.Widgets.Add(tab.Label);
            content.Widgets.Add(tab.Line);
            tab.Button = new Button
            {
                Content = content,
                Width = width,
                Height = height,
                Background = Transparent,
                FocusedBackground = Transparent,
                PressedBackground = Transparent,
                OverBackground = Transparent
            };
            tab.Button.MouseEntered += (sender, args) =>
            {
                if (!tab.Page.Visible)
                {
                    tab.Label.TextColor = TextPrimary;
                }
            };
            tab.Button.MouseLeft += (sender, args) =>
            {
                if (!tab.Page.Visible)
                {
                    tab.Label.TextColor = TextSecondary;
                }
            };
            tab.Button.Click += (sender, args) => onClick();
            return tab.Button;
        }

        private void SelectTab(Tab selected)
        {
            this.popover.Hide();
            ShowTab(this.tabs, selected);
        }

        // 选中的金字加金线，只显示它对应的页
        private static void ShowTab(List<Tab> tabs, Tab selected)
        {
            foreach (Tab tab in tabs)
            {
                bool isSelected = tab == selected;
                tab.Label.TextColor = isSelected ? MyraSkin.TextTitle : TextSecondary;
                tab.Line.Background = new SolidBrush(isSelected ? Gold : Color.Transparent);
                tab.Page.Visible = isSelected;
            }
        }

        // 生平和档案两列等宽
        private int HalfColumnWidth => (this.rightInnerWidth - ColumnGap) / 2;

        #endregion

        #region 总览页

        // 总览：上面能力，下面宝物，都占整个宽度。宝物悬停看说明，点击赏赐
        private Widget BuildOverviewPage()
        {
            int width = this.rightInnerWidth;
            var page = new VerticalStackPanel
            {
                Width = width,
                Height = this.contentHeight
            };

            // 宝物格子先按宽度算，行数多时再按高度缩小，保证不用滚动
            int slotCount = this.GetTreasureSlots().Count;
            int slotRows = Math.Max(2, (slotCount + TreasureSlotsPerRow - 1) / TreasureSlotsPerRow);
            int slotSize = Math.Min(MaxTreasureSlotSize, (width - (TreasureSlotsPerRow - 1) * TreasureSlotSpacing) / TreasureSlotsPerRow);
            int treasureFixed = SectionGap + SectionTitleHeight + TreasureHintGap + TreasureHintHeight;
            int abilityHeight = this.contentHeight - SectionTitleHeight - treasureFixed - (slotRows * slotSize + (slotRows - 1) * TreasureSlotSpacing);
            const int minAbilityHeight = 5 * 34;
            if (abilityHeight < minAbilityHeight)
            {
                abilityHeight = minAbilityHeight;
                int slotsHeight = this.contentHeight - SectionTitleHeight - treasureFixed - abilityHeight;
                slotSize = Math.Max(40, (slotsHeight - (slotRows - 1) * TreasureSlotSpacing) / slotRows);
            }

            page.Widgets.Add(CreateSectionTitle("能力", null, out _));
            page.Widgets.Add(this.BuildAbilities(width, abilityHeight));
            page.Widgets.Add(CreateSpacer(SectionGap));
            page.Widgets.Add(CreateSectionTitle("宝物", "", out this.treasureCountLabel));
            this.treasureSlotsPanel = new VerticalStackPanel
            {
                Spacing = TreasureSlotSpacing
            };
            page.Widgets.Add(this.treasureSlotsPanel);
            this.RefreshTreasures(slotSize);
            page.Widgets.Add(CreateSpacer(TreasureHintGap));
            Label hint = CreateLabel(this.CanAwardTreasure ? "悬停查看效果 · 点击栏位赏赐宝物" : "悬停查看效果", MyraSkin.FontSizeCaption, TextSecondary);
            hint.Height = TreasureHintHeight;
            page.Widgets.Add(hint);
            return page;
        }

        // 能力：左边五维雷达图，右边每项一行
        private Widget BuildAbilities(int width, int height)
        {
            Person p = this.person;
            int radarSize = Math.Min(MaxRadarSize, height);
            var row = new HorizontalStackPanel
            {
                Spacing = AbilityGap,
                Height = height
            };
            this.radarChart = new RadarChart(
                new[] { "武勇", "统率", "智谋", "政治", "魅力" },
                new[] { p.Strength, p.Command, p.Intelligence, p.Politics, p.Glamour })
            {
                Width = radarSize,
                Height = radarSize,
                VerticalAlignment = VerticalAlignment.Center
            };
            row.Widgets.Add(this.radarChart);
            int rowWidth = width - radarSize - AbilityGap;
            int rowHeight = height / 5;
            var rows = new VerticalStackPanel
            {
                VerticalAlignment = VerticalAlignment.Center
            };
            rows.Widgets.Add(CreateAbilityRow("武勇", p.Strength, p.StrengthExperience, p.StrengthLevelUpNeedExp, rowWidth, rowHeight));
            rows.Widgets.Add(CreateAbilityRow("统率", p.Command, p.CommandExperience, p.CommandLevelUpNeedExp, rowWidth, rowHeight));
            rows.Widgets.Add(CreateAbilityRow("智谋", p.Intelligence, p.IntelligenceExperience, p.IntelligenceLevelUpNeedExp, rowWidth, rowHeight));
            rows.Widgets.Add(CreateAbilityRow("政治", p.Politics, p.PoliticsExperience, p.PoliticsLevelUpNeedExp, rowWidth, rowHeight));
            rows.Widgets.Add(CreateAbilityRow("魅力", p.Glamour, p.GlamourExperience, p.GlamourLevelUpNeedExp, rowWidth, rowHeight));
            row.Widgets.Add(rows);
            return row;
        }

        // 一行：名称、数值，隔开一段后是“Exp”和升级经验条，全部在这一行里竖直居中，排在同一条水平线上。
        // 升级所需经验是升到下一级要累计到的经验，进度条按当前经验占它的比例画，
        // 颜色按比例每20%一档，与经验分级的D到S同色。差多少升级鼠标悬停时显示
        private Widget CreateAbilityRow(string title, int value, int experience, int needExperience, int width, int height)
        {
            var row = new HorizontalStackPanel
            {
                Width = width,
                Height = height
            };
            Label label = CreateLabel(title, MyraSkin.FontSizeBody, TextSecondary);
            label.Width = AbilityNameWidth;
            label.VerticalAlignment = VerticalAlignment.Center;
            row.Widgets.Add(label);
            Label number = CreateLabel(value.ToString(), MyraSkin.FontSizeSection, TextPrimary);
            number.Width = AbilityValueWidth;
            number.VerticalAlignment = VerticalAlignment.Center;
            row.Widgets.Add(number);
            // 带透明底色才接得住鼠标，悬停范围是整行高度，不只是细细的进度条
            var experienceArea = new HorizontalStackPanel
            {
                Height = height,
                Spacing = AbilityExpLabelSpacing,
                Margin = new Thickness(AbilityExperienceGap, 0, 0, 0),
                Background = Transparent
            };
            Label tag = CreateLabel("Exp", MyraSkin.FontSizeMicro, TextSecondary);
            tag.VerticalAlignment = VerticalAlignment.Center;
            experienceArea.Widgets.Add(tag);
            int barWidth = Math.Max(60, width - AbilityNameWidth - AbilityValueWidth - AbilityExperienceGap - AbilityExpLabelSpacing - (int)Math.Ceiling(tag.Font.MeasureString("Exp").X));
            float ratio = needExperience <= 0 ? 0f : MathHelper.Clamp((float)experience / needExperience, 0f, 1f);
            // 20%以内是D，40%以内是C，依此类推
            int grade = MathHelper.Clamp((int)Math.Ceiling(ratio * GradeNames.Length) - 1, 0, GradeNames.Length - 1);
            Widget bar = CreateBar(barWidth, AbilityBarHeight, experience, needExperience, GetGradeColor(grade));
            bar.VerticalAlignment = VerticalAlignment.Center;
            experienceArea.Widgets.Add(bar);
            this.popover.Attach(experienceArea, (panel, popoverWidth) => ShowAbilityExperience(panel, title, experience, needExperience, GetGradeColor(grade)));
            row.Widgets.Add(experienceArea);
            return row;
        }

        // 悬停说明：当前经验和升级所需，还差多少升级
        private static void ShowAbilityExperience(VerticalStackPanel panel, string title, int experience, int needExperience, Color color)
        {
            panel.Widgets.Add(CreateLabel(title + "经验", MyraSkin.FontSizeCaption, TextSecondary));
            var numbers = new HorizontalStackPanel
            {
                Spacing = 6
            };
            numbers.Widgets.Add(CreateLabel(experience.ToString("#,0"), MyraSkin.FontSizeHeading, color));
            Label need = CreateLabel("/ " + needExperience.ToString("#,0"), MyraSkin.FontSizeBody, TextSecondary);
            need.VerticalAlignment = VerticalAlignment.Bottom;
            numbers.Widgets.Add(need);
            panel.Widgets.Add(numbers);
            panel.Widgets.Add(CreateLabel("距升级还差 " + Math.Max(0, needExperience - experience).ToString("#,0"), MyraSkin.FontSizeCaption, Gold));
        }

        // 12个栏位全部列出，没有宝物的留空；栏位以外的宝物排在后面
        private List<KeyValuePair<int, Treasure>> GetTreasureSlots()
        {
            List<Treasure> treasures = this.person.AllEffectiveTreasures;
            var slots = new List<KeyValuePair<int, Treasure>>();
            foreach (int group in TreasureGroups)
            {
                slots.Add(new KeyValuePair<int, Treasure>(group, treasures.FirstOrDefault(x => x.TreasureGroup == group)));
            }
            foreach (Treasure treasure in treasures.Where(x => !TreasureGroups.Contains(x.TreasureGroup)))
            {
                slots.Add(new KeyValuePair<int, Treasure>(treasure.TreasureGroup, treasure));
            }
            return slots;
        }

        // 重新排宝物栏位，赏赐之后也调用这里
        private void RefreshTreasures(int slotSize)
        {
            this.treasureSlotsPanel.Widgets.Clear();
            List<KeyValuePair<int, Treasure>> slots = this.GetTreasureSlots();
            this.treasureCountLabel.Text = slots.Count(x => x.Value != null) + " / " + slots.Count;

            HorizontalStackPanel row = null;
            foreach (var slot in slots)
            {
                if (row == null || row.Widgets.Count >= TreasureSlotsPerRow)
                {
                    row = new HorizontalStackPanel
                    {
                        Spacing = TreasureSlotSpacing
                    };
                    this.treasureSlotsPanel.Widgets.Add(row);
                }
                row.Widgets.Add(this.CreateTreasureSlot(slot.Key, slot.Value, slotSize));
            }
        }

        // 有宝物的金色细框放图片，空位虚线框。悬停显示说明，可以赏赐时点击打开赏赐窗口
        private Button CreateTreasureSlot(int group, Treasure treasure, int size)
        {
            Widget content;
            if (treasure != null)
            {
                int pictureSize = size - 10;
                content = new Image
                {
                    Renderable = new ArchitectureDetailDialog.TextureImage(GetTreasurePicture(treasure), pictureSize, pictureSize),
                    Width = pictureSize,
                    Height = pictureSize,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
            }
            else
            {
                Label empty = CreateLabel("空", MyraSkin.FontSizeMicro, TextMuted);
                empty.HorizontalAlignment = HorizontalAlignment.Center;
                empty.VerticalAlignment = VerticalAlignment.Center;
                content = empty;
            }
            IBrush normal = treasure != null ? new FrameBrush(CardColor, GoldDim, false) : new FrameBrush(Color.Transparent, LineColor, true);
            Button button = CreateFlatButton(content, size, size, normal);
            this.popover.Attach(button, (panel, textWidth) => this.ShowTreasure(panel, group, textWidth));
            if (this.CanAwardTreasure)
            {
                button.Click += (sender, args) =>
                {
                    this.popover.Hide();
                    this.AwardTreasure(group, size);
                };
            }
            return button;
        }

        internal static string GetTreasurePicture(Treasure treasure)
        {
            string name = treasure.Picture?.Name;
            return !string.IsNullOrEmpty(name) && Platform.Current.FileExists(name) ? name : DefaultTreasurePicture;
        }

        private void ShowTreasure(VerticalStackPanel panel, int group, int width)
        {
            Treasure treasure = this.person.AllEffectiveTreasures.FirstOrDefault(x => x.TreasureGroup == group);
            if (treasure == null)
            {
                panel.Widgets.Add(CreateLabel("此栏尚无宝物", MyraSkin.FontSizeCaption, TextSecondary));
            }
            else
            {
                var header = new HorizontalStackPanel
                {
                    Spacing = 12
                };
                header.Widgets.Add(new Image
                {
                    Renderable = new ArchitectureDetailDialog.TextureImage(GetTreasurePicture(treasure), TreasureDetailPictureSize, TreasureDetailPictureSize),
                    Width = TreasureDetailPictureSize,
                    Height = TreasureDetailPictureSize,
                    Border = new SolidBrush(GoldDim),
                    BorderThickness = new Thickness(1)
                });
                var names = new VerticalStackPanel
                {
                    Spacing = 6,
                    VerticalAlignment = VerticalAlignment.Center
                };
                names.Widgets.Add(CreateWrappedLabel(treasure.Name, MyraSkin.FontSizeLead, TextPrimary, width - TreasureDetailPictureSize - 12));
                names.Widgets.Add(CreateLabel("价值 " + treasure.Worth, MyraSkin.FontSizeCaption, Gold));
                header.Widgets.Add(names);
                panel.Widgets.Add(header);
                if (!string.IsNullOrEmpty(treasure.Description))
                {
                    panel.Widgets.Add(CreateWrappedLabel(treasure.Description, MyraSkin.FontSizeBody, TextSecondary, width));
                }
                AddInfluences(panel, treasure.Influences.Values, width);
            }
            if (this.CanAwardTreasure)
            {
                panel.Widgets.Add(CreateDetailHeader("点击栏位赏赐宝物", width));
            }
        }

        // 与城池菜单里的“授予宝物”一致：只能赏赐给玩家势力中身在己方城池的非君主武将
        private bool CanAwardTreasure
        {
            get
            {
                Faction faction = this.person.BelongedFaction;
                return faction != null && faction.Leader != null && Session.Current.Scenario.IsCurrentPlayer(faction)
                    && faction.GetPersonsInArchitectureExceptLeader().Contains(this.person);
            }
        }

        private void AwardTreasure(int group, int slotSize)
        {
            Person p = this.person;
            AwardTreasureDialog.Show(p, group, treasure =>
            {
                // 只赏赐不收回：武将原有的同类宝物仍归他，按价值高低决定哪件生效
                p.BelongedFaction.Leader.LoseTreasure(treasure);
                p.AwardedTreasure(treasure);
                this.RefreshTreasures(slotSize);
                if (this.loyaltyValueLabel != null)
                {
                    this.loyaltyValueLabel.Text = p.BelongedFaction == null ? "----" : p.Loyalty.ToString();
                }
            });
        }

        #endregion

        #region 称号与技能页

        // 称号与技能：称号、技能、特技都有上限，全部格位摆出来，有的亮、没有的暗，版面不随人物变化，不用滚动。
        // 上面一排称号，下面左边技能格子、右边特技。鼠标停在某一项上时，旁边浮出它的说明
        private Widget BuildAbilityPage()
        {
            var page = new VerticalStackPanel
            {
                Height = this.contentHeight
            };
            CommonData common = Session.Current.Scenario.GameCommonData;

            // 称号：只列出已有的，等级高的在前，同级按种类排。一行放得下时只占一行，省下的高度给技能和特技
            List<Title> titles = this.person.Titles.Where(x => x != null).OrderByDescending(x => x.Level).ThenBy(x => x.Kind?.ID ?? 0).ToList();
            page.Widgets.Add(CreateSectionTitle("称号", titles.Count.ToString(), out _));
            int titleRows = Math.Max(1, (titles.Count + TitleSlotsPerRow - 1) / TitleSlotsPerRow);
            int titleWidth = (this.rightInnerWidth - (TitleSlotsPerRow - 1) * SlotSpacing) / TitleSlotsPerRow;
            page.Widgets.Add(this.BuildTitleSlots(titles, titleWidth));

            // 下面剩下的高度给技能格子和特技
            int lowerHeight = this.contentHeight - SectionTitleHeight - (titleRows * TitleSlotHeight + (titleRows - 1) * SlotSpacing) - SectionGap - SectionTitleHeight;
            page.Widgets.Add(CreateSpacer(SectionGap));

            int maxRow = this.skills.Count == 0 ? 0 : this.skills.Max(x => x.DisplayRow);
            int maxCol = this.skills.Count == 0 ? 0 : this.skills.Max(x => x.DisplayCol);
            int skillCellWidth = Math.Min(MaxSkillCellWidth, (this.rightInnerWidth / 2) / (maxCol + 1));
            int skillCellHeight = Math.Min(MaxSkillCellHeight, lowerHeight / (maxRow + 1));
            int skillsWidth = skillCellWidth * (maxCol + 1);
            int stuntsWidth = this.rightInnerWidth - ColumnGap - skillsWidth;

            var lower = new HorizontalStackPanel
            {
                Spacing = ColumnGap
            };
            var skillColumn = new VerticalStackPanel
            {
                Width = skillsWidth
            };
            int owned = this.skills.Count(x => this.person.HasSkill(x.ID));
            var skillTitle = new HorizontalStackPanel
            {
                Spacing = 16
            };
            skillTitle.Widgets.Add(CreateSectionTitle("技能", owned + " / " + this.skills.Count, out _));
            skillTitle.Widgets.Add(CreateLegend("已掌握", Gold));
            skillTitle.Widgets.Add(CreateLegend("可修习", Green));
            skillColumn.Widgets.Add(skillTitle);
            skillColumn.Widgets.Add(this.BuildSkillGrid(skillCellWidth, skillCellHeight, maxRow, maxCol));
            lower.Widgets.Add(skillColumn);

            // 特技按消耗的战意从小到大排
            List<Stunt> stunts = common.AllStunts.Values.OrderBy(x => x.Combativity).ThenBy(x => x.ID).ToList();
            var stuntColumn = new VerticalStackPanel
            {
                Width = stuntsWidth
            };
            stuntColumn.Widgets.Add(CreateSectionTitle("特技", this.person.Stunts.Count + " / " + stunts.Count, out _));
            stuntColumn.Widgets.Add(this.BuildStuntSlots(stunts, stuntsWidth, lowerHeight));
            lower.Widgets.Add(stuntColumn);
            page.Widgets.Add(lower);
            return page;
        }

        // 称号格位：写“种类 · 等级”和称号名。一个都没有时留一行高度写“暂无称号”
        private Widget BuildTitleSlots(List<Title> titles, int width)
        {
            var rows = new VerticalStackPanel
            {
                Spacing = SlotSpacing
            };
            if (titles.Count == 0)
            {
                var empty = new Panel
                {
                    Height = TitleSlotHeight
                };
                Label label = CreateLabel("暂无称号", MyraSkin.FontSizeCaption, TextSecondary);
                label.VerticalAlignment = VerticalAlignment.Center;
                empty.Widgets.Add(label);
                rows.Widgets.Add(empty);
                return rows;
            }
            HorizontalStackPanel row = null;
            foreach (Title title in titles)
            {
                if (row == null || row.Widgets.Count >= TitleSlotsPerRow)
                {
                    row = new HorizontalStackPanel
                    {
                        Spacing = SlotSpacing
                    };
                    rows.Widgets.Add(row);
                }
                var content = new VerticalStackPanel
                {
                    Spacing = 4,
                    VerticalAlignment = VerticalAlignment.Center
                };
                content.Widgets.Add(CreateLabel(title.KindName + " · " + title.Level + "级", MyraSkin.FontSizeMicro, TextSecondary));
                content.Widgets.Add(CreateLabel(title.Name, MyraSkin.FontSizeBody, GetTitleColor(title)));
                Button slot = CreateFlatButton(content, width, TitleSlotHeight, new FrameBrush(CardColor, GoldDim, false));
                slot.Padding = new Thickness(12, 0, 8, 0);
                this.popover.Attach(slot, (panel, textWidth) => this.ShowTitle(panel, title, textWidth));
                row.Widgets.Add(slot);
            }
            return rows;
        }

        // 称号等级的分档：4级以下普通，4起绿，7起蓝，10起紫，13起橙，与旧界面一致
        internal static Color GetTitleColor(Title title)
        {
            if (title.Level >= 13)
            {
                return TierOrange;
            }
            if (title.Level >= 10)
            {
                return TierViolet;
            }
            if (title.Level >= 7)
            {
                return TierBlue;
            }
            if (title.Level >= 4)
            {
                return TierGreen;
            }
            return TextPrimary;
        }

        // 技能格子按数据里的行列排，已掌握的金色，可修习的绿色，其他灰色
        private Widget BuildSkillGrid(int cellWidth, int cellHeight, int maxRow, int maxCol)
        {
            var grid = new Panel
            {
                Width = (maxCol + 1) * cellWidth,
                Height = (maxRow + 1) * cellHeight
            };
            int fontSize = cellHeight >= 22 && cellWidth >= 44 ? MyraSkin.FontSizeCaption : MyraSkin.FontSizeMicro;
            foreach (Skill skill in this.skills)
            {
                bool has = this.person.HasSkill(skill.ID);
                Color color = has ? GoldLight : skill.CanLearn(this.person) ? Green : TextMuted;
                Label label = CreateLabel(skill.Name, fontSize, color);
                label.HorizontalAlignment = HorizontalAlignment.Center;
                label.VerticalAlignment = VerticalAlignment.Center;
                IBrush normal = has ? new FrameBrush(CardColor, GoldDim, false) : new FrameBrush(Color.Transparent, DividerColor, false);
                // 格子之间留2像素缝
                Button cell = CreateFlatButton(label, cellWidth - 2, cellHeight - 2, normal);
                cell.HorizontalAlignment = HorizontalAlignment.Left;
                cell.VerticalAlignment = VerticalAlignment.Top;
                cell.Left = skill.DisplayCol * cellWidth;
                cell.Top = skill.DisplayRow * cellHeight;
                this.popover.Attach(cell, (panel, textWidth) => this.ShowSkill(panel, skill, textWidth));
                grid.Widgets.Add(cell);
            }
            return grid;
        }

        // 特技全部列出排成两列，已学的亮，未学的虚线框，未学的也能看修习条件
        private Widget BuildStuntSlots(List<Stunt> stunts, int width, int height)
        {
            int rowCount = Math.Max(1, (stunts.Count + StuntSlotsPerRow - 1) / StuntSlotsPerRow);
            int slotHeight = Math.Min(MaxStuntSlotHeight, (height - (rowCount - 1) * SlotSpacing) / rowCount);
            int slotWidth = (width - (StuntSlotsPerRow - 1) * SlotSpacing) / StuntSlotsPerRow;
            var rows = new VerticalStackPanel
            {
                Spacing = SlotSpacing
            };
            HorizontalStackPanel row = null;
            foreach (Stunt stunt in stunts)
            {
                if (row == null || row.Widgets.Count >= StuntSlotsPerRow)
                {
                    row = new HorizontalStackPanel
                    {
                        Spacing = SlotSpacing
                    };
                    rows.Widgets.Add(row);
                }
                bool has = this.person.Stunts.ContainsKey(stunt.ID);
                var content = new HorizontalStackPanel
                {
                    Spacing = 8,
                    VerticalAlignment = VerticalAlignment.Center
                };
                content.Widgets.Add(CreateLabel(stunt.Name, MyraSkin.FontSizeBody, has ? TextPrimary : TextMuted));
                content.Widgets.Add(CreateLabel("战意 " + stunt.Combativity, MyraSkin.FontSizeMicro, has ? TextSecondary : TextMuted));
                IBrush normal = has ? new FrameBrush(CardColor, GoldDim, false) : new FrameBrush(Color.Transparent, LineColor, true);
                Button slot = CreateFlatButton(content, slotWidth, slotHeight, normal);
                slot.Padding = new Thickness(12, 0, 8, 0);
                this.popover.Attach(slot, (panel, textWidth) => this.ShowStunt(panel, stunt, textWidth));
                row.Widgets.Add(slot);
            }
            return rows;
        }

        private void ShowTitle(VerticalStackPanel panel, Title title, int width)
        {
            panel.Widgets.Add(CreateLabel(title.Level + "级" + title.KindName, MyraSkin.FontSizeCaption, CaptionColor));
            panel.Widgets.Add(CreateWrappedLabel(title.Name, MyraSkin.FontSizeHeading, GetTitleColor(title), width));
            if (title.FundForHolder > 0)
            {
                panel.Widgets.Add(CreateLabel("俸金 " + title.FundForHolder + " / 月", MyraSkin.FontSizeCaption, Gold));
            }
            AddInfluences(panel, title.Influences.Values, width);
            var conditions = new List<KeyValuePair<string, bool?>>();
            conditions.AddRange(title.Conditions.Select(x => Check(x, x.CheckCondition(this.person))));
            Architecture architecture = this.person.LocationArchitecture;
            conditions.AddRange(title.ArchitectureConditions.Select(x => Check(x, architecture != null && x.CheckCondition(architecture))));
            Faction faction = this.person.BelongedFaction;
            conditions.AddRange(title.FactionConditions.Select(x => Check(x, faction != null && x.CheckCondition(faction))));
            AddConditions(panel, "获得条件", conditions, width);
        }

        private void ShowStunt(VerticalStackPanel panel, Stunt stunt, int width)
        {
            bool has = this.person.Stunts.ContainsKey(stunt.ID);
            panel.Widgets.Add(CreateLabel(has ? "战斗特技 · 已掌握" : "战斗特技 · 未掌握", MyraSkin.FontSizeCaption, has ? Gold : CaptionColor));
            panel.Widgets.Add(CreateWrappedLabel(stunt.Name, MyraSkin.FontSizeHeading, TextPrimary, width));
            panel.Widgets.Add(CreateLabel("战意消耗 " + stunt.Combativity + " · 持续 " + stunt.Period * Session.Parameters.DayInTurn + " 天", MyraSkin.FontSizeCaption, Gold));
            AddInfluences(panel, stunt.Influences.Values, width);
            // 只有本人正带着部队时才能判断使用条件是否满足，否则只列出条件
            Troop troop = this.person.LocationTroop;
            bool canCheck = troop != null && troop.Leader == this.person;
            AddConditions(panel, "使用条件", stunt.CastConditions.Select(x => canCheck ? Check(x, x.CheckCondition(troop)) : new KeyValuePair<string, bool?>(x.Name, null)), width);
            AddConditions(panel, "修习条件", stunt.LearnConditions.Select(x => Check(x, x.CheckCondition(this.person))), width);
        }

        private void ShowSkill(VerticalStackPanel panel, Skill skill, int width)
        {
            string state;
            Color color;
            if (this.person.HasSkill(skill.ID))
            {
                state = "已掌握";
                color = Gold;
            }
            else if (skill.CanLearn(this.person))
            {
                state = "可修习";
                color = Green;
            }
            else
            {
                state = "未掌握";
                color = CaptionColor;
            }
            panel.Widgets.Add(CreateLabel("技能 · " + state, MyraSkin.FontSizeCaption, color));
            panel.Widgets.Add(CreateWrappedLabel(skill.Name, MyraSkin.FontSizeHeading, TextPrimary, width));
            AddInfluences(panel, skill.Influences.Values, width);
            AddConditions(panel, "修习条件", skill.Conditions.Select(x => Check(x, x.CheckCondition(this.person))), width);
        }

        private static Widget CreateLegend(string text, Color color)
        {
            var legend = new HorizontalStackPanel
            {
                Spacing = 6,
                Height = SectionTitleHeight
            };
            legend.Widgets.Add(new Panel
            {
                Width = 8,
                Height = 8,
                VerticalAlignment = VerticalAlignment.Center,
                Background = new SolidBrush(color)
            });
            Label label = CreateLabel(text, MyraSkin.FontSizeCaption, TextSecondary);
            label.VerticalAlignment = VerticalAlignment.Center;
            legend.Widgets.Add(label);
            return legend;
        }

        #endregion

        #region 生平页

        // 生平：列传（史实，与本局无关）和剧本里的经历。两列都放得下且无丰富生涯统计时左右并排；
        // 否则改成两个小页签切换，剧本页顶部固定本局生涯概览条，二级页签栏右侧提供分类筛选、仅看大事与正倒序切换
        private Widget BuildLifePage()
        {
            int columnWidth = this.HalfColumnWidth;
            int columnTextWidth = columnWidth - ScrollBarWidth;
            Widget biography = this.BuildBiography(columnTextWidth, true);
            Widget scenario = this.BuildScenarioCompact(columnTextWidth);
            if (!this.HasCareerSummary && this.lifeEntries.Count <= 4
                && FitsHeight(biography, columnWidth, this.contentHeight)
                && FitsHeight(scenario, columnWidth, this.contentHeight))
            {
                var columns = new HorizontalStackPanel
                {
                    Spacing = ColumnGap,
                    Height = this.contentHeight
                };
                columns.Widgets.Add(this.CreateColumnViewer(biography, columnWidth, this.contentHeight));
                columns.Widgets.Add(this.CreateColumnViewer(scenario, columnWidth, this.contentHeight));
                return columns;
            }

            int textWidth = this.rightInnerWidth - ScrollBarWidth;
            int pageHeight = this.contentHeight - SubTabHeight - SubTabGap;
            Widget bioPage = this.CreateColumnViewer(this.BuildBiography(textWidth, false), this.rightInnerWidth, pageHeight);
            Widget scenarioPage = this.BuildScenarioTabbedPage(this.rightInnerWidth, pageHeight);
            var bioTab = new Tab("列传", bioPage);
            var scenarioTab = new Tab("剧本", scenarioPage);
            var subTabs = new List<Tab> { bioTab, scenarioTab };

            var page = new VerticalStackPanel
            {
                Height = this.contentHeight
            };
            var bar = new Panel
            {
                Height = SubTabHeight
            };
            bar.Widgets.Add(new Panel
            {
                Height = 1,
                VerticalAlignment = VerticalAlignment.Bottom,
                Background = new SolidBrush(DividerColor)
            });

            Action<Tab> selectSubTab = selected =>
            {
                this.popover.Hide();
                ShowTab(subTabs, selected);
                if (this.lifeFilterBar != null)
                {
                    this.lifeFilterBar.Visible = selected == scenarioTab && this.lifeEntries.Count > 0;
                }
            };

            var row = new HorizontalStackPanel
            {
                Spacing = 4,
                HorizontalAlignment = HorizontalAlignment.Left
            };
            foreach (Tab tab in subTabs)
            {
                Tab current = tab;
                row.Widgets.Add(CreateTabButton(current, MyraSkin.FontSizeBody, SubTabHeight, () => selectSubTab(current)));
            }
            bar.Widgets.Add(row);

            if (this.lifeEntries.Count > 0)
            {
                this.lifeFilterBar = this.BuildLifeFilterBar();
                bar.Widgets.Add(this.lifeFilterBar);
            }

            page.Widgets.Add(bar);
            page.Widgets.Add(CreateSpacer(SubTabGap));
            var pages = new Panel
            {
                Height = pageHeight
            };
            foreach (Tab tab in subTabs)
            {
                pages.Widgets.Add(tab.Page);
            }
            page.Widgets.Add(pages);

            // 若无史实列传但有本局经历/战绩，默认直达「剧本」页
            bool hasBioText = this.HasHistoricalBiography();
            selectSubTab(!hasBioText && (this.lifeEntries.Count > 0 || this.HasCareerSummary) ? scenarioTab : bioTab);
            return page;
        }

        private bool HasHistoricalBiography()
        {
            Biography data = this.person.PersonBiography;
            return data != null && (!string.IsNullOrWhiteSpace(data.Brief)
                || !string.IsNullOrWhiteSpace(data.Romance)
                || !string.IsNullOrWhiteSpace(data.History));
        }

        private int ConqueredCityCount => this.conqueredEnemyCityCount + this.conqueredEmptyCityCount;

        private bool HasCareerSummary
        {
            get
            {
                Person p = this.person;
                return p.ServedYears > 0 || this.ConqueredCityCount > 0 || p.RoutCount > 0
                    || p.TroopDamageDealt > 0 || p.OfficerKillCount > 0 || p.CaptiveCount > 0
                    || p.StratagemSuccessCount > 0;
            }
        }

        // 按给定宽度排版，看内容高度是否放得下
        private static bool FitsHeight(Widget content, int width, int height)
        {
            return content.Measure(new Point(width, int.MaxValue)).Y <= height;
        }

        // 列传：简介、演义、历史分段，最后注明是史实
        private Widget BuildBiography(int textWidth, bool withTitle)
        {
            var biography = new VerticalStackPanel
            {
                Spacing = 12
            };
            if (withTitle)
            {
                biography.Widgets.Add(CreateSectionTitle("列传", null, out _));
            }
            Biography data = this.person.PersonBiography;
            bool hasText = false;
            if (data != null)
            {
                hasText |= AddParagraphs(biography, null, data.Brief, textWidth);
                hasText |= AddParagraphs(biography, "演义", data.Romance, textWidth);
                hasText |= AddParagraphs(biography, "历史", data.History, textWidth);
            }
            if (!hasText)
            {
                biography.Widgets.Add(CreateLabel("暂无列传", MyraSkin.FontSizeCaption, TextSecondary));
            }
            else
            {
                Label note = CreateLabel("史实记载 · 与本局进程无关", MyraSkin.FontSizeMicro, TextSecondary);
                note.Margin = new Thickness(0, 4, 0, 0);
                biography.Widgets.Add(note);
            }
            return biography;
        }

        // 并排模式用的紧凑版剧本列
        private Widget BuildScenarioCompact(int textWidth)
        {
            var scenario = new VerticalStackPanel();
            scenario.Widgets.Add(CreateSectionTitle("剧本", null, out _));
            var host = new VerticalStackPanel();
            this.PopulateTimeline(host, textWidth, false);
            scenario.Widgets.Add(host);
            return scenario;
        }

        // 子页签模式：顶部固定本局生涯概览条，下方滚动展示编年史时间轴
        private Widget BuildScenarioTabbedPage(int width, int height)
        {
            var container = new VerticalStackPanel
            {
                Width = width,
                Height = height
            };
            int timelineHeight = height;
            if (this.HasCareerSummary)
            {
                container.Widgets.Add(this.BuildCareerSummaryBar(width));
                container.Widgets.Add(CreateSpacer(CareerSummaryGap));
                timelineHeight -= CareerSummaryHeight + CareerSummaryGap;
            }

            this.lifeTimelineWidth = width - ScrollBarWidth;
            this.lifeTimelineHost = new VerticalStackPanel();
            this.PopulateTimeline(this.lifeTimelineHost, this.lifeTimelineWidth, true);
            this.lifeTimelineViewer = this.CreateColumnViewer(this.lifeTimelineHost, width, timelineHeight);
            container.Widgets.Add(this.lifeTimelineViewer);
            return container;
        }

        // 本局生涯战绩概览条：6张并排小卡片，风格与左栏战力/性情格一致，悬停看明细
        private Widget BuildCareerSummaryBar(int width)
        {
            Person p = this.person;
            int cellWidth = (width - 5 * CareerCellSpacing) / 6;
            int lastWidth = width - 5 * (cellWidth + CareerCellSpacing);

            var row = new HorizontalStackPanel
            {
                Spacing = CareerCellSpacing,
                Height = CareerSummaryHeight
            };

            bool inService = p.BelongedFaction != null || p.ServedYears > 0;
            string servedText = p.ServedYears > 0 ? p.ServedYears + "年" : (inService ? "未满1年" : "--");
            row.Widgets.Add(this.CreateCareerCell("仕官", servedText, inService ? TextPrimary : TextMuted, cellWidth,
                (panel, w) =>
                {
                    panel.Widgets.Add(CreateLabel("仕官履历", MyraSkin.FontSizeCaption, TextSecondary));
                    string joinDesc;
                    if (!inService)
                    {
                        joinDesc = p.YearJoin > 0 ? p.YearJoin + "年入仕 · 当前在野" : "尚未出仕";
                    }
                    else if (p.YearJoin > 0)
                    {
                        joinDesc = p.ServedYears > 0
                            ? p.YearJoin + "年入仕 · 本局历仕 " + p.ServedYears + " 年"
                            : p.YearJoin + "年入仕 · 未满 1 年";
                    }
                    else
                    {
                        joinDesc = p.ServedYears > 0
                            ? "开局即出仕 · 本局历仕 " + p.ServedYears + " 年"
                            : "开局即出仕 · 未满 1 年";
                    }
                    panel.Widgets.Add(CreateWrappedLabel(joinDesc, MyraSkin.FontSizeBody, TextPrimary, w));
                    panel.Widgets.Add(CreateLabel("累计功绩 " + p.OfficerMerit.ToString("#,0"), MyraSkin.FontSizeCaption, Gold));
                }));

            row.Widgets.Add(this.CreateCareerCell("克城", this.ConqueredCityCount + "座", this.ConqueredCityCount > 0 ? TextPrimary : TextMuted, cellWidth,
                (panel, w) =>
                {
                    panel.Widgets.Add(CreateLabel("领军克城", MyraSkin.FontSizeCaption, TextSecondary));
                    panel.Widgets.Add(CreateWrappedLabel("攻克敌城 " + this.conqueredEnemyCityCount + " 座 · 进驻空城 " + this.conqueredEmptyCityCount + " 座", MyraSkin.FontSizeBody, TextPrimary, w));
                }));

            row.Widgets.Add(this.CreateCareerCell("击破", p.RoutCount + "队", p.RoutCount > 0 ? TextPrimary : TextMuted, cellWidth,
                (panel, w) =>
                {
                    panel.Widgets.Add(CreateLabel("击破部队", MyraSkin.FontSizeCaption, TextSecondary));
                    panel.Widgets.Add(CreateWrappedLabel("累计击溃敌军部队 " + p.RoutCount.ToString("#,0") + " 队", MyraSkin.FontSizeBody, TextPrimary, w));
                    if (p.RoutedCount > 0)
                    {
                        panel.Widgets.Add(CreateLabel("曾遭溃败 " + p.RoutedCount + " 次", MyraSkin.FontSizeCaption, TextSecondary));
                    }
                }));

            row.Widgets.Add(this.CreateCareerCell("歼敌", FormatCompactNumber(p.TroopDamageDealt), p.TroopDamageDealt > 0 ? TextPrimary : TextMuted, cellWidth,
                (panel, w) =>
                {
                    panel.Widgets.Add(CreateLabel("战场歼敌", MyraSkin.FontSizeCaption, TextSecondary));
                    panel.Widgets.Add(CreateLabel("累计歼灭敌兵 " + p.TroopDamageDealt.ToString("#,0"), MyraSkin.FontSizeBody, Gold));
                    panel.Widgets.Add(CreateLabel("承受战损 " + p.TroopBeDamageDealt.ToString("#,0"), MyraSkin.FontSizeCaption, TextSecondary));
                }));

            bool hasKillOrCaptive = p.OfficerKillCount > 0 || p.CaptiveCount > 0;
            row.Widgets.Add(this.CreateCareerCell("斩 / 俘", p.OfficerKillCount + " / " + p.CaptiveCount, hasKillOrCaptive ? TextPrimary : TextMuted, cellWidth,
                (panel, w) =>
                {
                    panel.Widgets.Add(CreateLabel("阵斩与俘敌", MyraSkin.FontSizeCaption, TextSecondary));
                    panel.Widgets.Add(CreateLabel("阵斩敌将 " + p.OfficerKillCount + " 人 · 生擒 " + p.CaptiveCount + " 人", MyraSkin.FontSizeBody, TextPrimary));
                    if (p.ExecuteCount > 0 || p.HeldCaptiveCount > 0)
                    {
                        panel.Widgets.Add(CreateLabel("处决 " + p.ExecuteCount + " 人 · 曾被俘 " + p.HeldCaptiveCount + " 次", MyraSkin.FontSizeCaption, TextSecondary));
                    }
                }));

            row.Widgets.Add(this.CreateCareerCell("计略", p.StratagemSuccessCount + "次", p.StratagemSuccessCount > 0 ? TextPrimary : TextMuted, lastWidth,
                (panel, w) =>
                {
                    panel.Widgets.Add(CreateLabel("计略谋划", MyraSkin.FontSizeCaption, TextSecondary));
                    panel.Widgets.Add(CreateLabel("计略成功 " + p.StratagemSuccessCount + " 次 · 失败 " + p.StratagemFailCount + " 次", MyraSkin.FontSizeBody, TextPrimary));
                    if (p.StratagemBeSuccessCount > 0 || p.StratagemBeFailCount > 0)
                    {
                        panel.Widgets.Add(CreateLabel("识破敌计 " + p.StratagemBeFailCount + " 次 · 中计 " + p.StratagemBeSuccessCount + " 次", MyraSkin.FontSizeCaption, TextSecondary));
                    }
                }));

            return row;
        }

        private Button CreateCareerCell(string title, string value, Color valueColor, int width, Action<VerticalStackPanel, int> popoverFill)
        {
            Widget content = CreateCellContent(title, value, MyraSkin.FontSizeBody, valueColor);
            Button cell = CreateFlatButton(content, width, CareerSummaryHeight, new FrameBrush(CardColor, LineColor, false));
            cell.Padding = new Thickness(2, 0, 2, 0);
            this.popover.Attach(cell, popoverFill);
            return cell;
        }

        private static string FormatCompactNumber(int value)
        {
            if (value >= 100000)
            {
                return (value / 10000.0).ToString("0.0") + "万";
            }
            return value.ToString("#,0");
        }

        // 二级页签栏右侧的紧凑工具栏：分类筛选 + 仅看大事 + 正/倒序切换
        private Panel BuildLifeFilterBar()
        {
            this.lifeFilterButtons.Clear();
            var bar = new Panel
            {
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Height = SubTabHeight
            };
            var controls = new HorizontalStackPanel
            {
                Spacing = 3,
                VerticalAlignment = VerticalAlignment.Center
            };

            var categories = new[]
            {
                new KeyValuePair<LifeCategory, string>(LifeCategory.All, "全部"),
                new KeyValuePair<LifeCategory, string>(LifeCategory.Battle, "征战"),
                new KeyValuePair<LifeCategory, string>(LifeCategory.Career, "仕途"),
                new KeyValuePair<LifeCategory, string>(LifeCategory.Relation, "人际")
            };
            SpriteFontBase font = TextManager.GetFont(MyraSkin.FontSizeMicro);
            foreach (var item in categories)
            {
                LifeCategory category = item.Key;
                int btnWidth = (int)Math.Ceiling(font.MeasureString(item.Value).X) + 12;
                Label lbl = CreateLabel(item.Value, MyraSkin.FontSizeMicro, TextSecondary);
                lbl.HorizontalAlignment = HorizontalAlignment.Center;
                lbl.VerticalAlignment = VerticalAlignment.Center;
                var btn = CreateFlatButton(lbl, btnWidth, 24, Transparent);
                btn.Click += (s, e) =>
                {
                    if (this.selectedLifeCategory == category) return;
                    this.selectedLifeCategory = category;
                    this.RefreshLifeTimeline();
                };
                this.lifeFilterButtons.Add(new FilterButtonItem(category, btn, lbl));
                controls.Widgets.Add(btn);
            }

            // 细竖分隔线（略微提亮并拉开间距，区分分类与排序）
            controls.Widgets.Add(new Panel
            {
                Width = 1,
                Height = 14,
                Margin = new Thickness(6, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Background = new SolidBrush(LineColor)
            });

            // 正序 / 倒序切换（统一轻按钮风格）
            int orderWidth = (int)Math.Ceiling(font.MeasureString("倒序").X) + 12;
            this.lifeOrderLabel = CreateLabel("倒序", MyraSkin.FontSizeMicro, TextSecondary);
            this.lifeOrderLabel.HorizontalAlignment = HorizontalAlignment.Center;
            this.lifeOrderLabel.VerticalAlignment = VerticalAlignment.Center;
            Button orderButton = CreateFlatButton(this.lifeOrderLabel, orderWidth, 24, Transparent);
            orderButton.Click += (s, e) =>
            {
                this.lifeAscending = !this.lifeAscending;
                this.RefreshLifeTimeline();
            };
            this.popover.Attach(orderButton, (panel, w) =>
            {
                panel.Widgets.Add(CreateLabel("切换时间排序", MyraSkin.FontSizeCaption, Gold));
                panel.Widgets.Add(CreateWrappedLabel("倒序：最新经历在前；正序：从初出茅庐顺读一生。", MyraSkin.FontSizeCaption, TextPrimary, w));
            });
            controls.Widgets.Add(orderButton);

            bar.Widgets.Add(controls);
            this.UpdateLifeFilterStyles();
            return bar;
        }

        private void UpdateLifeFilterStyles()
        {
            IBrush selectedBrush = new FrameBrush(Gold * 0.14f, GoldDim, false);
            foreach (var item in this.lifeFilterButtons)
            {
                bool active = item.Category == this.selectedLifeCategory;
                SetFlatBackground(item.Button, active ? selectedBrush : Transparent);
                item.Label.TextColor = active ? GoldLight : TextSecondary;
            }
            if (this.lifeOrderLabel != null)
            {
                this.lifeOrderLabel.Text = this.lifeAscending ? "正序" : "倒序";
                this.lifeOrderLabel.TextColor = this.lifeAscending ? GoldLight : TextSecondary;
            }
        }

        private void RefreshLifeTimeline()
        {
            this.UpdateLifeFilterStyles();
            if (this.lifeTimelineHost == null) return;
            this.lifeTimelineHost.Widgets.Clear();
            this.PopulateTimeline(this.lifeTimelineHost, this.lifeTimelineWidth, true);
            if (this.lifeTimelineViewer != null)
            {
                this.lifeTimelineViewer.ScrollPosition = Point.Zero;
            }
        }

        private ScrollViewer CreateColumnViewer(Widget content, int width, int height)
        {
            var viewer = new ScrollViewer
            {
                Content = content,
                ShowHorizontalScrollBar = false,
                Width = width,
                Height = height
            };
            this.dragScroll.Add(viewer);
            return viewer;
        }

        // 一段文字按换行拆成几段，返回是否有内容
        private static bool AddParagraphs(VerticalStackPanel panel, string title, string text, int width)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }
            if (title != null)
            {
                Label header = CreateLabel(title, MyraSkin.FontSizeBody, Gold);
                header.Margin = new Thickness(0, 6, 0, 0);
                panel.Widgets.Add(header);
            }
            foreach (string line in text.Split('\n'))
            {
                if (!string.IsNullOrWhiteSpace(line))
                {
                    panel.Widgets.Add(CreateWrappedLabel(line.Trim(), MyraSkin.FontSizeBody, TextPrimary, width));
                }
            }
            return true;
        }

        // 解析本局履历：兼容新旧存档文本，自动分类、判定重要度，并折叠同年月完全相同的重复旧条目
        private static List<LifeEntry> ParseLifeEntries(string inGame, bool hideAge, out int enemyCities, out int emptyCities)
        {
            enemyCities = 0;
            emptyCities = 0;
            var rawEntries = new List<LifeEntry>();
            if (string.IsNullOrEmpty(inGame))
            {
                return rawEntries;
            }

            int index = 0;
            foreach (string raw in inGame.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0)
                {
                    continue;
                }

                int year = 0;
                int month = 0;
                int day = 0;
                string body = line;
                Match match = InGameLine.Match(line);
                if (match.Success)
                {
                    int.TryParse(match.Groups[1].Value, out year);
                    int.TryParse(match.Groups[2].Value, out month);
                    if (match.Groups[3].Success)
                    {
                        int.TryParse(match.Groups[3].Value, out day);
                    }
                    body = match.Groups[4].Value.Trim();
                }

                if (body.StartsWith("领军攻克", StringComparison.Ordinal)
                    || (body.StartsWith("领军占领了", StringComparison.Ordinal) && body.Contains("的"))
                    || body.Contains("成功攻占了"))
                {
                    enemyCities++;
                }
                else if (body.StartsWith("领军进驻", StringComparison.Ordinal)
                    || body.StartsWith("领军占领了", StringComparison.Ordinal))
                {
                    emptyCities++;
                }

                body = NormalizeLegacyChallengeText(body);
                if (hideAge)
                {
                    body = YearTable.StripDeathAgeClause(body);
                }

                LifeCategory category = ClassifyLifeEntry(body);
                rawEntries.Add(new LifeEntry(year, month, day, body, category, index++));
            }

            // 同年月内合并完全相同的重复条目（兼容旧存档里重复记录的打跑盗贼等刷屏行）
            var merged = new List<LifeEntry>(rawEntries.Count);
            var seenInMonth = new Dictionary<string, LifeEntry>();
            foreach (LifeEntry entry in rawEntries)
            {
                if (entry.Year > 0)
                {
                    string key = entry.Year + "-" + entry.Month + "|" + entry.Text;
                    if (seenInMonth.TryGetValue(key, out LifeEntry existing))
                    {
                        existing.RepeatCount++;
                        continue;
                    }
                    seenInMonth[key] = entry;
                }
                merged.Add(entry);
            }
            return merged;
        }

        private static string NormalizeLegacyChallengeText(string body)
        {
            if (string.IsNullOrEmpty(body)) return body;
            if (body.StartsWith("阵前单挑胜", StringComparison.Ordinal))
            {
                if (body.EndsWith("，逐走之。", StringComparison.Ordinal))
                    return body[..^5] + "，迫其败走。";
                if (body.EndsWith("，敌援救走之。", StringComparison.Ordinal))
                    return body[..^7] + "，敌援将其救走。";
                if (body.EndsWith("，说降之。", StringComparison.Ordinal))
                    return body[..^5] + "，将其说降。";
                if (body.EndsWith("，斩之于阵前。", StringComparison.Ordinal))
                    return body[..^7] + "，将其斩杀。";
                if (body.EndsWith("，将其斩落马下。", StringComparison.Ordinal))
                    return body[..^8] + "，将其击落马下。";
            }
            else if (body.StartsWith("阵前单挑败于", StringComparison.Ordinal))
            {
                if (body.EndsWith("，败走。", StringComparison.Ordinal))
                    return body[..^4] + "，不敌败走。";
                if (body.EndsWith("，赖援将救回。", StringComparison.Ordinal))
                    return body[..^7] + "，幸得援将救回。";
                if (body.EndsWith("，遂降。", StringComparison.Ordinal))
                    return body[..^4] + "，遂即归降。";
            }
            else if (body.EndsWith("阵前恶战，力斩之。", StringComparison.Ordinal))
            {
                return body[..^9] + "阵前恶战，将其斩杀。";
            }
            return body;
        }

        private static LifeCategory ClassifyLifeEntry(string text)
        {
            // 分类精简为 3 项：征战（Battle）、仕途（Career，含官职/称号/修习）、人际（Relation，含生卒/亲缘/刺杀处决）

            if (text.Contains("阵亡") || text.Contains("战死了") || text.Contains("同归于尽")
                || text.Contains("单挑") || text.Contains("阵前恶战") || text.Contains("阵前死斗") || text.Contains("突击")
                || text.Contains("领军攻克") || text.Contains("领军占领") || text.Contains("领军进驻")
                || text.Contains("击破") || text.Contains("攻占") || text.Contains("守住")
                || text.Contains("守备") || text.Contains("战斗"))
            {
                return LifeCategory.Battle;
            }

            if (text.Contains("辞世") || text.Contains("逝世") || text.Contains("离开人世")
                || text.Contains("处决") || text.Contains("所斩") || text.Contains("暗杀") || text.Contains("刺杀") || text.Contains("行刺")
                || text.Contains("伉俪") || text.Contains("夫妻") || text.Contains("金兰") || text.Contains("义兄弟")
                || text.Contains("义姊妹") || text.Contains("育有") || text.Contains("诞下")
                || text.Contains("妃") || text.Contains("后宫") || text.Contains("离宫")
                || text.Contains("成年") || text.Contains("长大成人"))
            {
                return LifeCategory.Relation;
            }

            return LifeCategory.Career;
        }

        // 填充编年史时间轴：年份+虚岁分组、同月合并，统一透明净底，年份处保留原版 7x7 古金小方块
        private void PopulateTimeline(VerticalStackPanel host, int width, bool allowFilter)
        {
            if (this.lifeEntries.Count == 0)
            {
                host.Widgets.Add(CreateLabel("尚无经历", MyraSkin.FontSizeCaption, TextSecondary));
                return;
            }

            IEnumerable<LifeEntry> query = this.lifeEntries;
            if (allowFilter && this.selectedLifeCategory != LifeCategory.All)
            {
                query = query.Where(x => x.Category == this.selectedLifeCategory);
            }

            List<LifeEntry> filtered = (allowFilter && this.lifeAscending
                ? query.OrderByDescending(x => x.OriginalIndex)
                : query.OrderBy(x => x.OriginalIndex)).ToList();

            if (filtered.Count == 0)
            {
                host.Widgets.Add(CreateLabel("当前筛选条件下暂无经历", MyraSkin.FontSizeCaption, TextSecondary));
                return;
            }

            var timeline = new VerticalStackPanel
            {
                Spacing = 8,
                Padding = new Thickness(0, 2, 0, 8),
                Background = new TimelineBrush(DividerColor, LifeAxisCenterX, 10)
            };

            int lastYear = int.MinValue;
            int lastMonth = int.MinValue;
            bool firstGroup = true;
            foreach (LifeEntry entry in filtered)
            {
                if (entry.Year != lastYear)
                {
                    if (!firstGroup)
                    {
                        timeline.Widgets.Add(CreateSpacer(10));
                    }
                    timeline.Widgets.Add(this.CreateYearGroupHeader(entry.Year, width));
                    lastYear = entry.Year;
                    lastMonth = int.MinValue;
                    firstGroup = false;
                }

                bool showMonth = entry.Year > 0 && entry.Month > 0 && entry.Month != lastMonth;
                if (entry.Year > 0 && entry.Month > 0)
                {
                    lastMonth = entry.Month;
                }

                timeline.Widgets.Add(this.CreateTimelineEntryRow(entry, showMonth, width));
            }

            host.Widgets.Add(timeline);
        }

        // 年份分段头：沿用最早的 7x7 古金实心小方块 + 年份 + 虚岁 + 延伸细横线
        private Widget CreateYearGroupHeader(int year, int width)
        {
            var row = new HorizontalStackPanel
            {
                Width = width
            };
            var nodeTrack = new Panel
            {
                Width = LifeAxisTrackWidth,
                VerticalAlignment = VerticalAlignment.Center
            };
            nodeTrack.Widgets.Add(new Panel
            {
                Width = LifeAxisTrackWidth,
                Height = LifeAxisTrackWidth,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Background = new SolidBrush(GoldDim)
            });
            row.Widgets.Add(nodeTrack);
            row.Widgets.Add(new Panel { Width = LifeAxisGap });

            string yearText = year > 0 ? year + "年" : "其他经历";
            Label yearLabel = CreateLabel(yearText, MyraSkin.FontSizePrimary, Gold);
            yearLabel.VerticalAlignment = VerticalAlignment.Center;
            row.Widgets.Add(yearLabel);

            int usedWidth = LifeAxisTrackWidth + LifeAxisGap
                + (int)Math.Ceiling(TextManager.GetFont(MyraSkin.FontSizePrimary).MeasureString(yearText).X);

            // 与全游戏 Person.Age / DisplayedAge 口径一致：仅开启武将寿命且非不老不死时显示周岁
            if (year > 0 && Session.GlobalVariables.PersonNaturalDeath == true && !this.person.Immortal
                && this.person.YearBorn > 0 && year >= this.person.YearBorn)
            {
                int age = year - this.person.YearBorn;
                if (age > 0)
                {
                    string ageText = " · " + age + "岁";
                    Label ageLabel = CreateLabel(ageText, MyraSkin.FontSizeCaption, TextSecondary);
                    ageLabel.VerticalAlignment = VerticalAlignment.Center;
                    row.Widgets.Add(ageLabel);
                    usedWidth += (int)Math.Ceiling(TextManager.GetFont(MyraSkin.FontSizeCaption).MeasureString(ageText).X);
                }
            }

            int lineWidth = width - usedWidth - 14;
            if (lineWidth >= 16)
            {
                row.Widgets.Add(new Panel
                {
                    Width = lineWidth,
                    Height = 1,
                    Margin = new Thickness(10, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Background = new SolidBrush(DividerColor * 0.55f)
                });
            }
            return row;
        }

        // 单条履历行：左侧只留安静的时间轴引导线（不再堆砌杂点），统一透明净底，右对齐月份 + 克制高亮正文
        private Widget CreateTimelineEntryRow(LifeEntry entry, bool showMonth, int width)
        {
            var row = new HorizontalStackPanel
            {
                Width = width
            };
            row.Widgets.Add(new Panel { Width = LifeAxisTrackWidth + LifeAxisGap + 2 });

            string monthText = showMonth ? entry.Month + "月" : "";
            Label monthLabel = CreateLabel(monthText, MyraSkin.FontSizeCaption, TextSecondary);
            monthLabel.Width = LifeMonthWidth;
            monthLabel.TextAlign = FontStashSharp.RichText.TextHorizontalAlignment.Right;
            monthLabel.VerticalAlignment = VerticalAlignment.Top;
            monthLabel.Margin = new Thickness(0, 1, 0, 0);
            row.Widgets.Add(monthLabel);
            row.Widgets.Add(new Panel { Width = LifeMonthGap });

            int bodyWidth = width - (LifeAxisTrackWidth + LifeAxisGap + 2) - LifeMonthWidth - LifeMonthGap - 6;
            string richText = HighlightLifeText(entry.Text, entry.RepeatCount);
            Label bodyLabel = CreateWrappedLabel(richText, MyraSkin.FontSizeBody, TextPrimary, Math.Max(100, bodyWidth));
            bodyLabel.VerticalAlignment = VerticalAlignment.Top;
            row.Widgets.Add(bodyLabel);
            return row;
        }

        // 对单条履历做克制的关键词富文本着色（全篇只用古金与暗赭红，保持史书观感）
        private static string HighlightLifeText(string text, int repeatCount)
        {
            string safe = (text ?? "").Replace("/", "／");
            var spans = new List<(int Start, int Length, Color Color)>();

            foreach (Match m in LifeQuoteHighlight.Matches(safe))
            {
                spans.Add((m.Index, m.Length, GoldLight));
            }
            foreach (Match m in LifeTitleHighlight.Matches(safe))
            {
                Group g = m.Groups["t"];
                if (g.Success && g.Length > 0 && g.Length <= 12)
                {
                    spans.Add((g.Index, g.Length, GoldLight));
                }
            }
            foreach (Match m in LifeNumberHighlight.Matches(safe))
            {
                spans.Add((m.Index, m.Length, GoldLight));
            }
            foreach (Match m in LifePositiveHighlight.Matches(safe))
            {
                spans.Add((m.Index, m.Length, GoldLight));
            }
            foreach (Match m in LifeDangerHighlight.Matches(safe))
            {
                spans.Add((m.Index, m.Length, Hostile));
            }

            string normal = FormatColorCode(TextPrimary);
            var sb = new StringBuilder(safe.Length + 64);
            sb.Append(normal);

            if (spans.Count == 0)
            {
                sb.Append(safe);
            }
            else
            {
                // 起点在前优先，同起点较长优先，自动跳过重叠区间
                spans.Sort((a, b) => a.Start != b.Start ? a.Start.CompareTo(b.Start) : b.Length.CompareTo(a.Length));
                int cursor = 0;
                foreach (var span in spans)
                {
                    if (span.Start < cursor)
                    {
                        continue;
                    }
                    if (span.Start > cursor)
                    {
                        sb.Append(safe, cursor, span.Start - cursor);
                    }
                    sb.Append(FormatColorCode(span.Color))
                        .Append(safe, span.Start, span.Length)
                        .Append(normal);
                    cursor = span.Start + span.Length;
                }
                if (cursor < safe.Length)
                {
                    sb.Append(safe, cursor, safe.Length - cursor);
                }
            }

            if (repeatCount > 1)
            {
                sb.Append(FormatColorCode(TextSecondary)).Append("（共").Append(repeatCount).Append("次）");
            }
            return sb.Append("/cd").ToString();
        }

        private static string FormatColorCode(Color color)
        {
            return "/c[#" + color.R.ToString("X2") + color.G.ToString("X2") + color.B.ToString("X2") + "]";
        }

        #endregion

        #region 档案页

        // 档案：左边兵种和其他经验的分级，右边家族和亲近的人，都带头像
        private Widget BuildArchivePage()
        {
            Person p = this.person;
            int columnWidth = this.HalfColumnWidth;
            var page = new HorizontalStackPanel
            {
                Spacing = ColumnGap,
                Height = this.contentHeight
            };

            var left = new VerticalStackPanel();
            int textWidth = columnWidth - ScrollBarWidth;
            left.Widgets.Add(CreateSectionTitle("兵种经验", null, out _));
            left.Widgets.Add(this.CreateExperienceGrid(new[]
            {
                new Experience("步兵", "Bubing", (int)MilitaryType.Infantry, p.BubingExperience),
                new Experience("弓弩", "Nubing", (int)MilitaryType.Crossbow, p.NubingExperience),
                new Experience("骑兵", "Qibing", (int)MilitaryType.Cavalry, p.QibingExperience),
                new Experience("水军", "Shuijun", (int)MilitaryType.Navy, p.ShuijunExperience),
                new Experience("器械", "Qixie", (int)MilitaryType.SiegeEquipment, p.QixieExperience),
            }, TroopExperienceGrades, textWidth));
            left.Widgets.Add(CreateSpacer(SectionGap));
            left.Widgets.Add(CreateSectionTitle("其他经验", null, out _));
            left.Widgets.Add(this.CreateExperienceGrid(new[]
            {
                new Experience("内政", "Internal", -1, p.InternalExperience),
                new Experience("策略", "Tactics", -1, p.TacticsExperience),
                new Experience("计略", "Stratagem", -1, p.StratagemExperience),
            }, OtherExperienceGrades, textWidth));
            left.Widgets.Add(CreateSpacer(12));
            // 这些经验只会累积，没有等级，游戏里用作修习称号、技能的条件
            left.Widgets.Add(CreateWrappedLabel("经验只会累积，分级按修习条件里常见的门槛划分；", MyraSkin.FontSizeMicro, TextSecondary, textWidth));
            left.Widgets.Add(CreateSpacer(4));
            left.Widgets.Add(CreateWrappedLabel("修习称号和技能时，常以某项经验达到多少作为条件。", MyraSkin.FontSizeMicro, TextSecondary, textWidth));
            page.Widgets.Add(this.CreateColumnViewer(left, columnWidth, this.contentHeight));

            // 家族和亲近用同一种头像小块：关系写在头像上面，姓名写在下面
            var right = new VerticalStackPanel();
            right.Widgets.Add(CreateSectionTitle("家族", null, out _));
            var family = new HorizontalStackPanel
            {
                Spacing = CloseTileSpacing
            };
            family.Widgets.Add(CreatePersonTile(p.Father, "父"));
            family.Widgets.Add(CreatePersonTile(p.Mother, "母"));
            family.Widgets.Add(CreatePersonTile(p.Spouse, "配偶"));
            right.Widgets.Add(family);
            right.Widgets.Add(CreateSpacer(SectionGap));
            List<Person> closePersons = p.GetClosePersons().Where(x => x != null).ToList();
            right.Widgets.Add(CreateSectionTitle("亲近", closePersons.Count == 0 ? null : closePersons.Count.ToString(), out _));
            right.Widgets.Add(closePersons.Count == 0
                ? (Widget)CreateLabel("尚无亲近之人", MyraSkin.FontSizeCaption, TextSecondary)
                : CreateCloseTiles(closePersons, textWidth));
            page.Widgets.Add(this.CreateColumnViewer(right, columnWidth, this.contentHeight));
            return page;
        }

        // 一项经验：显示名、图标文件名、数值
        private class Experience
        {
            public readonly string Name;
            public readonly string Icon;
            // 对应的兵种类型编号，不是兵种经验时为-1
            public readonly int TroopKind;
            public readonly int Value;

            public Experience(string name, string icon, int troopKind, int value)
            {
                this.Name = name;
                this.Icon = icon;
                this.TroopKind = troopKind;
                this.Value = value;
            }

            // 优先用经验目录里的图标，没有时兵种经验用部队的兵种图标，都没有返回null
            public string IconFile
            {
                get
                {
                    string icon = ExperienceIconPath + this.Icon + ".png";
                    if (Platform.Current.FileExists(icon))
                    {
                        return icon;
                    }
                    icon = TroopKindIconPath + this.TroopKind + ".png";
                    return this.TroopKind >= 0 && Platform.Current.FileExists(icon) ? icon : null;
                }
            }
        }

        // 达到第几个门槛就是第几级，0是D，4是S
        private static int GetGrade(int value, int[] thresholds)
        {
            int grade = 0;
            while (grade < thresholds.Length && value >= thresholds[grade])
            {
                grade++;
            }
            return grade;
        }

        private static Color GetGradeColor(int grade)
        {
            return GradeColors[grade];
        }

        // 经验排成每行3个的格子：左边图标，右边名称和大字的分级。具体数值鼠标悬停时显示
        private Widget CreateExperienceGrid(Experience[] values, int[] thresholds, int width)
        {
            int cellWidth = (width - (ExperienceColumns - 1) * TemperCellSpacing) / ExperienceColumns;
            var grid = new VerticalStackPanel
            {
                Spacing = TemperCellSpacing
            };
            HorizontalStackPanel row = null;
            foreach (Experience value in values)
            {
                if (row == null || row.Widgets.Count >= ExperienceColumns)
                {
                    row = new HorizontalStackPanel
                    {
                        Spacing = TemperCellSpacing
                    };
                    grid.Widgets.Add(row);
                }
                int grade = GetGrade(value.Value, thresholds);
                var content = new HorizontalStackPanel
                {
                    Spacing = 10,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                string icon = value.IconFile;
                if (icon != null)
                {
                    content.Widgets.Add(new Image
                    {
                        Renderable = new ArchitectureDetailDialog.TextureImage(icon, ExperienceIconSize, ExperienceIconSize, null, TextureFiltering.Linear),
                        Width = ExperienceIconSize,
                        Height = ExperienceIconSize,
                        VerticalAlignment = VerticalAlignment.Center
                    });
                }
                var text = new VerticalStackPanel
                {
                    Spacing = 0,
                    VerticalAlignment = VerticalAlignment.Center
                };
                text.Widgets.Add(CreateLabel(value.Name, MyraSkin.FontSizeMicro, TextSecondary));
                text.Widgets.Add(CreateLabel(GradeNames[grade], MyraSkin.FontSizeTitle, GetGradeColor(grade)));
                content.Widgets.Add(text);
                Button cell = CreateFlatButton(content, cellWidth, ExperienceCellHeight, new FrameBrush(CardColor, LineColor, false));
                this.popover.Attach(cell, (panel, popoverWidth) => ShowExperience(panel, value, thresholds, grade));
                row.Widgets.Add(cell);
            }
            return grid;
        }

        // 悬停说明：数值、离下一级还差多少、各级门槛
        private static void ShowExperience(VerticalStackPanel panel, Experience value, int[] thresholds, int grade)
        {
            panel.Widgets.Add(CreateLabel(value.Name + "经验", MyraSkin.FontSizeCaption, TextSecondary));
            var title = new HorizontalStackPanel
            {
                Spacing = 10
            };
            title.Widgets.Add(CreateLabel(GradeNames[grade], MyraSkin.FontSizeHeading, GetGradeColor(grade)));
            Label number = CreateLabel(value.Value.ToString("#,0"), MyraSkin.FontSizeHeading, TextPrimary);
            title.Widgets.Add(number);
            panel.Widgets.Add(title);
            panel.Widgets.Add(CreateLabel(grade >= thresholds.Length
                ? "已达最高级"
                : "距 " + GradeNames[grade + 1] + " 级还差 " + (thresholds[grade] - value.Value).ToString("#,0"), MyraSkin.FontSizeCaption, Gold));
            var levels = new List<string>();
            for (int i = 0; i < thresholds.Length; i++)
            {
                levels.Add(GradeNames[i + 1] + " " + thresholds[i].ToString("#,0"));
            }
            panel.Widgets.Add(CreateDetailHeader("分级门槛", MyraPopover.TextWidth));
            panel.Widgets.Add(CreateWrappedLabel(string.Join(" · ", levels), MyraSkin.FontSizeCaption, TextPrimary, MyraPopover.TextWidth));
        }

        // 人物头像，细框、不加底色。没有这个人或还没登场时只画一个空的虚线框；已登场的点击打开该人物的详情，叠在本窗口上面
        private Widget CreateRelativePortrait(Person relative, int size)
        {
            bool shown = relative != null && relative.Available;
            var frame = new Panel
            {
                Width = size,
                Height = size,
                HorizontalAlignment = HorizontalAlignment.Center,
                Padding = new Thickness(1),
                Background = new FrameBrush(Color.Transparent, LineColor, !shown)
            };
            if (shown)
            {
                frame.Widgets.Add(new Image
                {
                    Renderable = new DiplomacyDialog.PortraitImage(relative, PortraitSize.Medium, size - 2, size - 2)
                });
                Button button = CreateFlatButton(frame, size, size, new SolidBrush(Color.Transparent));
                button.HorizontalAlignment = HorizontalAlignment.Center;
                button.Click += (sender, args) =>
                {
                    this.popover.Hide();
                    Show(relative, this.playVoice);
                };
                return button;
            }
            return frame;
        }

        // 头像小块：可选的关系写在头像上面，头像下面写姓名；没有这个人写“无”，数据里有但还没登场写“未登场”
        private Widget CreatePersonTile(Person person, string relation)
        {
            bool shown = person != null && person.Available;
            var tile = new VerticalStackPanel
            {
                Width = CloseTileWidth,
                Spacing = 4
            };
            if (relation != null)
            {
                Label label = CreateLabel(relation, MyraSkin.FontSizeMicro, TextSecondary);
                label.HorizontalAlignment = HorizontalAlignment.Center;
                tile.Widgets.Add(label);
            }
            tile.Widgets.Add(CreateRelativePortrait(person, CloseTileWidth));
            Label name = CreateLabel(shown ? person.Name : person == null ? "无" : "未登场", MyraSkin.FontSizeCaption, shown ? TextPrimary : TextMuted);
            name.HorizontalAlignment = HorizontalAlignment.Center;
            tile.Widgets.Add(name);
            return tile;
        }

        // 亲近的人：头像下面写姓名，排满一行换行
        private Widget CreateCloseTiles(List<Person> persons, int width)
        {
            int perRow = Math.Max(1, (width + CloseTileSpacing) / (CloseTileWidth + CloseTileSpacing));
            var grid = new VerticalStackPanel
            {
                Spacing = CloseTileSpacing
            };
            HorizontalStackPanel row = null;
            foreach (Person closePerson in persons)
            {
                if (row == null || row.Widgets.Count >= perRow)
                {
                    row = new HorizontalStackPanel
                    {
                        Spacing = CloseTileSpacing
                    };
                    grid.Widgets.Add(row);
                }
                row.Widgets.Add(CreatePersonTile(closePerson, null));
            }
            return grid;
        }

        #endregion

        // 一个页签：顶部的按钮和对应的页
        private class Tab
        {
            public readonly string Title;
            public readonly Widget Page;
            public Button Button;
            public Label Label;
            public Panel Line;

            public Tab(string title, Widget page)
            {
                this.Title = title;
                this.Page = page;
            }
        }

        private enum LifeCategory
        {
            All,
            Battle,
            Career,
            Relation
        }

        private class LifeEntry
        {
            public readonly int Year;
            public readonly int Month;
            public readonly int Day;
            public readonly string Text;
            public readonly LifeCategory Category;
            public readonly int OriginalIndex;
            public int RepeatCount = 1;

            public LifeEntry(int year, int month, int day, string text, LifeCategory category, int originalIndex)
            {
                this.Year = year;
                this.Month = month;
                this.Day = day;
                this.Text = text;
                this.Category = category;
                this.OriginalIndex = originalIndex;
            }
        }

        private class FilterButtonItem
        {
            public readonly LifeCategory Category;
            public readonly Button Button;
            public readonly Label Label;

            public FilterButtonItem(LifeCategory category, Button button, Label label)
            {
                this.Category = category;
                this.Button = button;
                this.Label = label;
            }
        }

        // 时间线左边的竖线，画在节点中心，顶部从首个年份框内起笔不向上冒尖
        private class TimelineBrush : IBrush
        {
            private readonly Color line;
            private readonly int x;
            private readonly int topOffset;

            public TimelineBrush(Color line, int x, int topOffset = 0)
            {
                this.line = line;
                this.x = x;
                this.topOffset = topOffset;
            }

            public void Draw(RenderContext context, Rectangle dest, Color color)
            {
                int height = dest.Height - this.topOffset;
                if (height <= 0) return;
                context.FillRectangle(new Rectangle(dest.X + this.x, dest.Y + this.topOffset, 1, height), this.line);
            }
        }

        // 五维雷达图：外圈和半径一半处各一个五边形做刻度，数值连成半透明的金色多边形，满值按100算。
        // Myra画斜线没有抗锯齿，所以图形先按屏幕像素大小生成一张带抗锯齿的图片再画上去，文字仍然直接画
        private class RadarChart : Widget
        {
            private const int LabelSpace = 26;
            private const float FullValue = 100f;
            private const float GridWidth = 1f;
            private const float OutlineWidth = 1.5f;
            private static readonly Color GridColor = new Color(70, 90, 100);
            // 游戏按预乘透明度混合，半透明色用颜色乘系数得到
            private static readonly Color FillColor = MyraSkin.TextHighlight * 0.25f;

            private readonly string[] labels;
            private readonly int[] values;
            private Microsoft.Xna.Framework.Graphics.Texture2D texture;
            private Point textureSize;

            public RadarChart(string[] labels, int[] values)
            {
                this.labels = labels;
                this.values = values;
            }

            public void Dispose()
            {
                this.texture?.Dispose();
                this.texture = null;
            }

            private Vector2 Direction(int i)
            {
                // 第一项在正上方，顺时针排
                double angle = -Math.PI / 2 + 2 * Math.PI * i / this.values.Length;
                return new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle));
            }

            public override void InternalRender(RenderContext context)
            {
                Rectangle bounds = this.ActualBounds;
                float radius = Math.Min(bounds.Width, bounds.Height) / 2f - LabelSpace;
                if (radius <= 0)
                {
                    return;
                }
                Vector2 scale = MyraUI.Scale;
                var size = new Point((int)Math.Ceiling(bounds.Width * scale.X), (int)Math.Ceiling(bounds.Height * scale.Y));
                if (this.texture == null || this.texture.IsDisposed || this.textureSize != size)
                {
                    this.texture?.Dispose();
                    this.texture = this.CreateTexture(size, radius * Math.Min(scale.X, scale.Y), Math.Min(scale.X, scale.Y));
                    this.textureSize = size;
                }
                context.Draw(this.texture, bounds, null, Color.White, 0f, 0f, TextureFiltering.Linear);

                var center = new Vector2(bounds.X + bounds.Width / 2f, bounds.Y + bounds.Height / 2f);
                SpriteFontBase font = TextManager.GetFont(MyraSkin.FontSizeMicro);
                for (int i = 0; i < this.values.Length; i++)
                {
                    Vector2 labelSize = font.MeasureString(this.labels[i]);
                    Vector2 position = center + this.Direction(i) * (radius + LabelSpace / 2f + 4) - labelSize / 2;
                    context.DrawString(font, this.labels[i], position, TextSecondary, 0f);
                }
            }

            // 逐个像素算覆盖了多少：线按到线段的距离、填充按到边的距离，在边缘半个像素内渐变，就没有锯齿。
            // 颜色都是预乘透明度的，从下往上一层层叠
            private Microsoft.Xna.Framework.Graphics.Texture2D CreateTexture(Point size, float radius, float pixelScale)
            {
                int count = this.values.Length;
                var center = new Vector2(size.X / 2f, size.Y / 2f);
                var outer = new Vector2[count];
                var inner = new Vector2[count];
                var points = new Vector2[count];
                for (int i = 0; i < count; i++)
                {
                    Vector2 direction = this.Direction(i);
                    outer[i] = center + direction * radius;
                    inner[i] = center + direction * radius / 2;
                    points[i] = center + direction * radius * MathHelper.Clamp(this.values[i] / FullValue, 0f, 1f);
                }
                float gridHalf = GridWidth * pixelScale / 2;
                float outlineHalf = OutlineWidth * pixelScale / 2;
                Vector4 grid = GridColor.ToVector4();
                Vector4 fill = FillColor.ToVector4();
                Vector4 outline = Gold.ToVector4();

                var data = new Color[size.X * size.Y];
                for (int y = 0; y < size.Y; y++)
                {
                    for (int x = 0; x < size.X; x++)
                    {
                        var pixel = new Vector2(x + 0.5f, y + 0.5f);
                        Vector4 result = Vector4.Zero;
                        result = Blend(result, grid, LineCoverage(pixel, outer, gridHalf));
                        result = Blend(result, grid, LineCoverage(pixel, inner, gridHalf));
                        result = Blend(result, fill, FillCoverage(pixel, points));
                        result = Blend(result, outline, LineCoverage(pixel, points, outlineHalf));
                        data[y * size.X + x] = new Color(result.X, result.Y, result.Z, result.W);
                    }
                }
                var texture = new Microsoft.Xna.Framework.Graphics.Texture2D(Platform.GraphicsDevice, size.X, size.Y);
                texture.SetData(data);
                return texture;
            }

            private static Vector4 Blend(Vector4 below, Vector4 color, float coverage)
            {
                if (coverage <= 0)
                {
                    return below;
                }
                Vector4 top = color * coverage;
                return top + below * (1 - top.W);
            }

            private static float LineCoverage(Vector2 pixel, Vector2[] polygon, float halfWidth)
            {
                float distance = DistanceToEdges(pixel, polygon);
                return MathHelper.Clamp(halfWidth + 0.5f - distance, 0f, 1f);
            }

            private static float FillCoverage(Vector2 pixel, Vector2[] polygon)
            {
                float distance = DistanceToEdges(pixel, polygon);
                return MathHelper.Clamp(IsInside(pixel, polygon) ? 0.5f + distance : 0.5f - distance, 0f, 1f);
            }

            private static float DistanceToEdges(Vector2 pixel, Vector2[] polygon)
            {
                float best = float.MaxValue;
                for (int i = 0; i < polygon.Length; i++)
                {
                    Vector2 a = polygon[i];
                    Vector2 b = polygon[(i + 1) % polygon.Length];
                    Vector2 ab = b - a;
                    float lengthSquared = ab.LengthSquared();
                    float t = lengthSquared == 0 ? 0 : MathHelper.Clamp(Vector2.Dot(pixel - a, ab) / lengthSquared, 0f, 1f);
                    best = Math.Min(best, Vector2.Distance(pixel, a + ab * t));
                }
                return best;
            }

            private static bool IsInside(Vector2 pixel, Vector2[] polygon)
            {
                bool inside = false;
                for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
                {
                    Vector2 a = polygon[i];
                    Vector2 b = polygon[j];
                    if ((a.Y > pixel.Y) != (b.Y > pixel.Y) && pixel.X < (b.X - a.X) * (pixel.Y - a.Y) / (b.Y - a.Y) + a.X)
                    {
                        inside = !inside;
                    }
                }
                return inside;
            }
        }
    }
}
