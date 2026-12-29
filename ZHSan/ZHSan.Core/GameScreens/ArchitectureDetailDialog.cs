using FontStashSharp;
using GameEnums;
using GameGlobal;
using GameManager;
using GameObjects;
using GameObjects.ArchitectureDetail;
using GameObjects.FactionDetail;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Myra.Events;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using PersonDetailPlugin;
using Platforms;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace WorldOfTheThreeKingdoms.GameScreens
{
    /// <summary>
    /// 建筑详情。顶栏是建筑图和资金、军粮、人口（含上限），左列是发展和特色，右侧页签切换设施、政务与军备、收支与运输三页。
    /// 设施采用带图卡片，点卡片在右边看说明；查看玩家当前可操作的己方城池时，可直接新建、升级、停工或拆除设施。
    /// </summary>
    internal class ArchitectureDetailDialog
    {
        // 内容离底板边缘的距离，要避开底板四周的花纹
        private const int DialogPadding = 28;
        private const int ContentWidth = 924;
        private const int DialogWidth = ContentWidth + 2 * DialogPadding;
        private const int SectionSpacing = 10;
        // 分区也用底板图做边框，内容要避开四周的花纹
        private const int PanelPadding = 14;
        // 分区标题占的高度。加上上边距和间距，正好让下面的内容从底板那条横线之下开始
        private const int PanelTitleTop = 12;
        private const int PanelTitleHeight = 28;
        private const int RowHeight = 22;

        // 顶栏：建筑图、资金军粮人口三个核心数、其他标签
        // 建筑类型图原图448x266，按比例缩小
        private const int PictureWidth = 160;
        private const int PictureHeight = PictureWidth * 266 / 448;
        private const int HeaderHeight = PictureHeight;
        // 有几张类型图底部带了十几行白边，画的时候裁掉底部16行，左右各裁一点保持比例
        private static readonly Rectangle KindPictureSource = new Rectangle(13, 0, 422, 250);
        private const int StatCardWidth = 190;
        private const int HeaderInfoWidth = ContentWidth - PictureWidth - 3 * StatCardWidth - 4 * SectionSpacing;

        // 下半部分：左列发展和特色，右侧设施和概况
        private const int BodyHeight = 440;
        private const int LeftColumnWidth = 300;
        private const int DevelopmentHeight = 222;
        private const int CharacteristicHeight = BodyHeight - DevelopmentHeight - SectionSpacing;
        private const int BarHeight = 8;
        private const int BarLabelWidth = 40;
        private const int BarValueWidth = 96;
        // 进度条和数值之间的空隙
        private const int BarValueGap = 10;
        private const int RightPanelWidth = ContentWidth - LeftColumnWidth - SectionSpacing;
        private const int RightInnerWidth = RightPanelWidth - 2 * PanelPadding;
        private const int RightBodyHeight = BodyHeight - PanelTitleTop - PanelTitleHeight - 6 - PanelPadding;
        private const int TabButtonWidth = 80;

        // 概况/收支页：每行2项
        private const int SummaryColumns = 2;
        private const int SummaryLabelWidth = 104;
        private const int SummaryRowHeight = 24;

        // 设施图原图165x91，卡片上按比例缩小
        private const int CardWidth = 100;
        private const int CardHeight = 90;
        private const int CardSpacing = 6;
        private const int CardsPerRow = 3;
        private const int CardPictureWidth = CardWidth - 8;
        private const int CardPictureHeight = CardPictureWidth * 91 / 165;
        private const int ScrollBarWidth = 18;
        private const int FacilityListWidth = CardsPerRow * CardWidth + (CardsPerRow - 1) * CardSpacing + ScrollBarWidth;
        private const int FacilityDetailWidth = RightInnerWidth - FacilityListWidth - SectionSpacing;
        private const int DetailPictureWidth = 165;
        private const int DetailPictureHeight = 91;
        private const int FilterButtonWidth = 48;
        private const int FilterButtonHeight = 26;
        private const int FacilityBodyHeight = RightBodyHeight - FilterButtonHeight - 6;
        // 设施详情底部操作栏高度（仅己方当前操作回合显示）
        private const int DetailActionHeight = 38;
        private const int NewFacilityButtonWidth = 92;
        private const int FacilityActionButtonWidth = 104;
        // 设施空间格子条最宽占多少（放在设施页筛选栏右侧）
        private const int SpaceBarMaxWidth = 120;
        // 按住拖动超过这个距离才算滑动列表，否则算点击卡片
        private const int DragThreshold = 6;

        private const string KindPicturePath = "Content/Textures/GameComponents/ArchitectureDetail/Data/TheInformationPage/ArchitectureKindPicture/";
        internal const string FacilityPicturePath = "Content/Textures/GameComponents/ArchitectureDetail/Data/TheFacilityPage/Facility/";
        internal const string ResourcePicturePath = "Content/Textures/Resources/Architecture/Resource/";
        private const int ResourceIconSize = 20;

        private static readonly Color LineColor = new Color(90, 110, 120);
        private static readonly Color DividerColor = new Color(58, 76, 86);
        private static readonly Color BarBackColor = new Color(16, 24, 30);
        private static readonly Color SpaceEmptyColor = new Color(50, 66, 76);
        // 进度条中档的蓝色，与其他文字配色一样降低了饱和度
        private static readonly Color BarBlueColor = new Color(0x5E, 0x9C, 0xC8);
        // 筛选按钮太窄，用不了底图，改用纯色，颜色取自底图的蓝和绿
        private static readonly Color FilterColor = MyraSkin.ListRowColor;
        private static readonly Color FilterSelectedColor = MyraSkin.ListRowSelectedColor;
        private static readonly Color FilterOverColor = new Color(21, 117, 2);

        private readonly Architecture architecture;
        // 正在建造的设施，没有时为null
        private FacilityKindLevel buildingLevel;
        private readonly List<FacilityItem> items = new List<FacilityItem>();
        private readonly List<Button> filterButtons = new List<Button>();
        private readonly List<ScrollViewer> dragViewers = new List<ScrollViewer>();
        private readonly List<Tab> tabs = new List<Tab>();

        // null表示全部
        private FacilityType? filter;
        private int activeTabIndex;
        private FacilityItem selected;
        private Button newFacilityButton;
        private VerticalStackPanel cardsPanel;
        private ScrollViewer cardsViewer;
        private VerticalStackPanel detailPanel;
        private ScrollViewer detailViewer;
        private Panel detailActionPanel;

        // 传给MyraUI的根控件，用来判断本窗口是否在最上层
        private Panel mask;
        private Widget root;
        private MyraPopover popover;
        private ScrollViewer dragViewer;
        private int? dragLastY;
        private int dragDistance;

        private bool CanOperateFacility =>
            this.architecture.BelongedFaction != null
            && this.architecture.BelongedFaction == Session.Current.Scenario.CurrentPlayer
            && Session.Current.Scenario.IsPlayerControlling();

        private ArchitectureDetailDialog(Architecture architecture)
        {
            this.architecture = architecture;
            this.ReloadFacilityItems();
        }

        private void ReloadFacilityItems()
        {
            this.items.Clear();
            this.buildingLevel = null;
            var common = Session.Current.Scenario.GameCommonData;
            common.AllFacilityKindLevels.TryGetValue(this.architecture.BuildingFacility, out this.buildingLevel);

            int upgradingId = this.architecture.IsUpgradingFacility ? this.architecture.UpgradingFacilityId : -1;
            bool attachedUpgrade = false;

            if (this.buildingLevel != null && upgradingId < 0)
            {
                this.items.Add(new FacilityItem(null, this.buildingLevel, null, this.architecture.BuildingDaysLeft, isDisabled: false));
            }
            foreach (Facility facility in this.architecture.Facilities)
            {
                if (common.AllFacilityKindLevels.TryGetValue(facility.LevelId, out FacilityKindLevel level))
                {
                    bool isDisabled = !this.architecture.IsFacilityEffectivelyEnabled(facility);
                    bool isTarget = this.buildingLevel != null && facility.ID == upgradingId;
                    if (isTarget)
                    {
                        attachedUpgrade = true;
                        this.items.Insert(0, new FacilityItem(facility, level, this.buildingLevel, this.architecture.BuildingDaysLeft, isDisabled));
                    }
                    else
                    {
                        this.items.Add(new FacilityItem(facility, level, null, 0, isDisabled));
                    }
                }
            }
            if (this.buildingLevel != null && upgradingId >= 0 && !attachedUpgrade)
            {
                this.items.Insert(0, new FacilityItem(null, this.buildingLevel, null, this.architecture.BuildingDaysLeft, isDisabled: false));
            }
        }

        public static void Show(Architecture architecture)
        {
            if (architecture == null)
            {
                return;
            }
            var dialog = new ArchitectureDetailDialog(architecture);
            // 面板显示期间占住一个未完成工作，地图和工具栏就不会响应鼠标键盘
            Session.MainGame.mainGameScreen.PushUndoneWork(new UndoneWorkItem(UndoneWorkKind.SubDialog, DialogKind.ArchitectureDetail));
            Desktop desktop = MyraUI.Desktop;
            desktop.TouchDown += dialog.Desktop_TouchDown;
            desktop.TouchMoved += dialog.Desktop_TouchMoved;
            desktop.TouchUp += dialog.Desktop_TouchUp;
            dialog.root = dialog.Build();
            MyraUI.Show(dialog.root, dialog.Close);
        }

        private void Close()
        {
            Desktop desktop = MyraUI.Desktop;
            desktop.TouchDown -= this.Desktop_TouchDown;
            desktop.TouchMoved -= this.Desktop_TouchMoved;
            desktop.TouchUp -= this.Desktop_TouchUp;
            MyraUI.Close(() =>
            {
                // 等鼠标键松开之后再把输入还给地图，关闭面板的这次点击才不会落到地图上
                if (Session.MainGame.mainGameScreen.PopUndoneWork().Kind != UndoneWorkKind.SubDialog)
                {
                    throw new Exception("The UndoneWork is not a SubDialog.");
                }
            });
        }

        private Widget Build()
        {
            // 半透明遮罩铺满窗口，压暗后面的游戏界面
            this.mask = new Panel
            {
                Background = new SolidBrush(new Color(0, 0, 0, 150))
            };
            this.RebuildContent();
            return this.mask;
        }

        // 新建、停工、拆除设施会影响顶栏资源/上限、左侧发展上限与右侧各页数据，统一原地重建内容并保留当前页签与筛选
        private void RebuildContent(Facility preferredFacility = null, bool selectBuilding = false)
        {
            this.ReloadFacilityItems();
            this.filterButtons.Clear();
            this.dragViewers.Clear();
            this.tabs.Clear();
            this.newFacilityButton = null;
            this.detailActionPanel = null;
            this.mask.Widgets.Clear();

            var dialog = new VerticalStackPanel
            {
                Width = DialogWidth,
                Spacing = SectionSpacing,
                // 上边留得少，让标题落在底板那条横线的上面
                Padding = new Thickness(DialogPadding, 7, DialogPadding, DialogPadding),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Background = MyraSkin.PanelBackground
            };
            // 说明浮层按弹窗本体定位，盖在内容上面，最后加入遮罩；顶栏卡片悬停时显示在卡片下方
            this.popover = new MyraPopover(this.mask, dialog)
            {
                PlaceBelow = true
            };
            dialog.Widgets.Add(this.BuildTitle());
            dialog.Widgets.Add(this.BuildHeader());

            var body = new HorizontalStackPanel
            {
                Spacing = SectionSpacing
            };
            var left = new VerticalStackPanel
            {
                Width = LeftColumnWidth,
                Spacing = SectionSpacing
            };
            left.Widgets.Add(this.BuildDevelopmentPanel());
            left.Widgets.Add(this.BuildCharacteristicPanel());
            body.Widgets.Add(left);
            body.Widgets.Add(this.BuildRightPanel());
            dialog.Widgets.Add(body);

            this.mask.Widgets.Add(dialog);
            this.mask.Widgets.Add(this.popover.Widget);

            int tabIndex = MathHelper.Clamp(this.activeTabIndex, 0, this.tabs.Count - 1);
            this.SelectTab(this.tabs[tabIndex]);

            if (selectBuilding)
            {
                this.selected = this.items.FirstOrDefault(x => x.IsBuilding);
                if (this.selected != null && this.filter != null && this.selected.Type != this.filter)
                {
                    this.filter = null;
                }
            }
            else if (preferredFacility != null)
            {
                this.selected = this.items.FirstOrDefault(x => x.Facility == preferredFacility);
            }
            else
            {
                this.selected = null;
            }
            this.RefreshCards();
        }

        // 标题：城名和标签居中，右上角一个关闭按钮
        private Widget BuildTitle()
        {
            var row = new Panel
            {
                Height = 34
            };
            var title = new HorizontalStackPanel
            {
                Spacing = 12,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            title.Widgets.Add(CreateLabel(this.architecture.Name, 24, MyraSkin.TextTitle));
            string subText = string.Join(" · ", new[] { this.architecture.StateString, this.architecture.RegionString }.Where(s => !string.IsNullOrWhiteSpace(s)));
            if (!string.IsNullOrEmpty(subText))
            {
                Label sub = CreateLabel(subText, 16, MyraSkin.TextSecondary);
                sub.VerticalAlignment = VerticalAlignment.Bottom;
                title.Widgets.Add(sub);
            }
            row.Widgets.Add(title);

            row.Widgets.Add(this.CreateCloseButton());
            return row;
        }

        // 关闭按钮只画一个“×”，不用按钮底图，鼠标移上去变成金色
        private Button CreateCloseButton()
        {
            var label = new Label
            {
                Text = "×",
                Font = TextManager.GetFont(28),
                TextColor = MyraSkin.TextSecondary,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            IBrush transparent = new SolidBrush(Color.Transparent);
            var close = new Button
            {
                Content = label,
                Width = 32,
                Height = 32,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Background = transparent,
                FocusedBackground = transparent,
                PressedBackground = transparent,
                OverBackground = transparent
            };
            close.MouseEntered += (sender, args) => label.TextColor = MyraSkin.TextHighlight;
            close.MouseLeft += (sender, args) => label.TextColor = MyraSkin.TextSecondary;
            close.Click += (sender, args) => this.Close();
            return close;
        }

        // 顶栏：建筑图、资金军粮人口（带增量）、规模等标签
        private Widget BuildHeader()
        {
            var header = new HorizontalStackPanel
            {
                Spacing = SectionSpacing,
                Height = HeaderHeight
            };
            string picture = KindPicturePath + this.architecture.Kind.ID + ".jpg";
            if (Platform.Current.FileExists(picture))
            {
                header.Widgets.Add(new Image
                {
                    Renderable = new TextureImage(picture, PictureWidth, PictureHeight, KindPictureSource),
                    Width = PictureWidth,
                    Height = PictureHeight,
                    Border = new SolidBrush(LineColor),
                    BorderThickness = new Thickness(1)
                });
            }
            else
            {
                header.Widgets.Add(CreatePlaceholder(PictureWidth, PictureHeight, this.architecture.KindString, 24));
            }

            Architecture a = this.architecture;
            header.Widgets.Add(this.CreateStatCard("资金", a.Fund, 0, "净 " + FormatIncome(a.ExpectedNetFund) + "/月", a.ExpectedNetFund, "无上限", this.FillFundPopover));
            header.Widgets.Add(this.CreateStatCard("军粮", a.Food, a.FoodCeiling, "净 " + FormatIncome(a.ExpectedNetFood) + "/月", a.ExpectedNetFood, "粮仓 ", this.FillFoodPopover));
            header.Widgets.Add(this.CreateStatCard("人口", a.Population, a.PopulationCeiling, "增长 " + a.PopulationDevelopingRateString + "‱", a.PopulationDevelopingRate, "上限 ", this.FillPopulationPopover));

            var info = new VerticalStackPanel
            {
                Width = HeaderInfoWidth,
                Spacing = 4,
                VerticalAlignment = VerticalAlignment.Center
            };
            info.Widgets.Add(CreatePair("规模", a.JianzhuGuimo.ToString()));
            info.Widgets.Add(CreatePair("要冲", a.IsStrategicCenterString));
            info.Widgets.Add(CreatePair("内政", Math.Round(a.CurrentRateOfInternal * 100) + "%"));
            info.Widgets.Add(CreatePair("超仓损", a.FoodReduceDayRateString));
            header.Widgets.Add(info);
            return header;
        }

        // 核心数值卡片：名称+上限（万/亿换算）、精确大号数值、容量进度条、底部增量+百分比。超仓红色提醒、满仓(>=90%)橙黄提醒；ceiling<=0 表示无上限
        private Widget CreateStatCard(string title, int value, int ceiling, string delta, double deltaValue, string ceilingPrefix = "上限 ", Action<VerticalStackPanel, int> fillPopover = null)
        {
            const int padX = 12;
            const int padY = 6;
            int barWidth = StatCardWidth - 2 * padX - 2;
            double rate = ceiling > 0 ? (double)value / ceiling : 0;
            bool overflow = ceiling > 0 && value > ceiling;
            bool nearFull = ceiling > 0 && rate >= 0.9;

            var card = new VerticalStackPanel
            {
                Width = StatCardWidth,
                Height = HeaderHeight,
                Spacing = 3,
                Padding = new Thickness(padX, padY, padX, padY),
                Background = new SolidBrush(MyraSkin.ListRowColor),
                Border = new SolidBrush(LineColor),
                BorderThickness = new Thickness(1)
            };

            var topRow = new Panel();
            topRow.Widgets.Add(CreateLabel(title, MyraSkin.FontSizeBody, MyraSkin.TextSecondary, HorizontalAlignment.Left));
            string ceilingText = ceiling > 0 ? ceilingPrefix + FormatCompactNumber(ceiling) : ceilingPrefix;
            Label ceilingLabel = CreateLabel(ceilingText, MyraSkin.FontSizeMicro, MyraSkin.TextSecondary, HorizontalAlignment.Right);
            ceilingLabel.VerticalAlignment = VerticalAlignment.Bottom;
            topRow.Widgets.Add(ceilingLabel);
            card.Widgets.Add(topRow);

            int valueFontSize = value >= 100000000 ? MyraSkin.FontSizeHeading : MyraSkin.FontSizeTitle;
            card.Widgets.Add(CreateLabel(value.ToString("#,0"), valueFontSize, MyraSkin.TextHighlight, HorizontalAlignment.Left));

            Color barColor = ceiling <= 0
                ? BarBlueColor
                : overflow
                    ? MyraSkin.TextHostile
                    : nearFull ? MyraSkin.TextWarning : rate >= 0.7 ? MyraSkin.TextFriendly : BarBlueColor;
            Widget bar = ceiling > 0 ? CreateBar(barWidth, 4, value, ceiling, barColor) : CreateBar(barWidth, 4, 1, 1, BarBackColor);
            bar.HorizontalAlignment = HorizontalAlignment.Left;
            card.Widgets.Add(bar);

            var bottomRow = new Panel();
            Color deltaColor = deltaValue > 0 ? MyraSkin.TextFriendly : deltaValue < 0 ? MyraSkin.TextHostile : MyraSkin.TextSecondary;
            bottomRow.Widgets.Add(CreateLabel(delta, MyraSkin.FontSizeCaption, deltaColor, HorizontalAlignment.Left));
            string percentText = ceiling <= 0
                ? ""
                : overflow
                    ? "超" + ((int)Math.Round(rate * 100)) + "%"
                    : ((int)Math.Round(rate * 100)) + "%";
            Color percentColor = overflow ? MyraSkin.TextHostile : nearFull ? MyraSkin.TextWarning : MyraSkin.TextSecondary;
            Label percentLabel = CreateLabel(percentText, MyraSkin.FontSizeMicro, percentColor, HorizontalAlignment.Right);
            percentLabel.VerticalAlignment = VerticalAlignment.Bottom;
            bottomRow.Widgets.Add(percentLabel);
            card.Widgets.Add(bottomRow);

            if (fillPopover != null && this.popover != null)
            {
                card.MouseEntered += (sender, args) => card.Border = new SolidBrush(MyraWidgets.GoldDim);
                card.MouseLeft += (sender, args) => card.Border = new SolidBrush(LineColor);
                card.TouchDown += (sender, args) => this.popover.Show(card, fillPopover);
                this.popover.Attach(card, fillPopover);
            }

            return card;
        }

        private void FillFundPopover(VerticalStackPanel panel, int width)
        {
            Architecture a = this.architecture;
            int fundIncome = a.Kind.HasCommerce ? a.ExpectedFund : 0;
            int tradeIncome = a.ExpectedTradeIncome;
            int facilityCost = a.FacilityMaintenanceCost * 30;
            int routewayCost = a.RoutewayActiveCost * 30;
            int garrisonFund = a.ExpectedGarrisonFund;
            var campaignTroops = a.GetSupportedCampaignTroops();
            int campaignFund = a.ExpectedCampaignFund;
            int salary = a.ExpectedSalary;
            int adminCost = a.ExpectedAdminCost;
            int tributeExpense = a.ExpectedTributeExpense;
            int tributeIncome = a.ExpectedTributeIncome;
            int netFund = a.ExpectedNetFund;
            bool isAlien = a.BelongedFaction != null && a.BelongedFaction.IsAlien;

            Color netColor = netFund > 0 ? MyraSkin.TextFriendly : netFund < 0 ? MyraSkin.TextHostile : MyraSkin.TextSecondary;
            panel.Widgets.Add(CreatePopoverRow("资金月净收入明细", FormatIncome(netFund) + "/月", MyraSkin.TextTitle, netColor, width, MyraSkin.FontSizeBody));
            panel.Widgets.Add(CreatePopoverDivider(width));

            string incomeLabel = a.Kind.HasCommerce ? "月资金收入" : "月资金收入（无商业）";
            panel.Widgets.Add(CreatePopoverRow(incomeLabel, FormatIncome(fundIncome) + "/月", MyraSkin.TextSecondary, fundIncome > 0 ? MyraSkin.TextFriendly : MyraSkin.TextSecondary, width));

            if (a.Kind.HasCommerce)
            {
                this.AddIncomeFactorNotes(panel, width, isFood: false);
            }

            if (a.BelongedFaction != null && a.BelongedFaction.Capital == a)
            {
                ResourceTradeHelper.GetFactionMonthlyTradeIncome(a.BelongedFaction, out int partners, out int blockedPartners, out var importedNames);
                if (tradeIncome > 0 || blockedPartners > 0)
                {
                    string partnerLabel = blockedPartners > 0
                        ? $"物产通商资金（{partners}家·{blockedPartners}家断路）"
                        : $"物产通商资金（{partners}家）";
                    panel.Widgets.Add(CreatePopoverRow(
                        partnerLabel,
                        tradeIncome > 0 ? FormatIncome(tradeIncome) + "/月" : "0/月",
                        MyraSkin.TextSecondary,
                        tradeIncome > 0 ? MyraSkin.TextFriendly : MyraSkin.TextWarning,
                        width));
                    if (importedNames.Count > 0)
                    {
                        panel.Widgets.Add(CreateWrappedLabel("  通商互补物产（纯商税资金红利）：" + string.Join("、", importedNames), MyraSkin.FontSizeMicro, MyraSkin.TextSecondary, width));
                    }
                }
            }

            if (adminCost > 0)
            {
                a.GetAdminCostBreakdown(out _, out _, out bool stateAdmin, out bool sameRegion, out float mayorDiscount, out float finalRate);
                string rateText = $"{Math.Round(finalRate * 100, 1):0.#}%";
                panel.Widgets.Add(CreatePopoverRow($"行政开销（占收入{rateText}）", FormatExpense(adminCost) + "/月", MyraSkin.TextSecondary, MyraSkin.TextWarning, width));
                if (stateAdmin)
                {
                    Faction ctrlFaction = a.LocationState?.StateAdmin?.BelongedFaction ?? a.BelongedFaction;
                    a.GetStateControlInfo(ctrlFaction, out int stOwned, out int stTotal, out float stCtrl);
                    float friendScale = ctrlFaction == a.BelongedFaction ? 1.0f : 0.5f;
                    float stQ = a.LocationState?.StateAdmin?.GetStateGovernorQualityFactor() ?? 1f;
                    float maxDisc = Architecture.CityOfficeSettings.StateControl.BaseStateAdminDiscount;
                    float stateDisc = Math.Clamp(maxDisc * stCtrl * stQ * friendScale, 0f, maxDisc);
                    int stPct = (int)Math.Round(stateDisc * 100f);
                    if (stPct > 0)
                    {
                        bool fullState = stOwned >= stTotal && stTotal > 0;
                        bool isAlly = ctrlFaction != a.BelongedFaction;
                        string stateLabel = isAlly
                            ? (fullState ? "  盟友全州治减免" : $"  盟友州治减免（占{stOwned}/{stTotal}城）")
                            : (fullState ? "  州域一统减免" : $"  州治减免（占{stOwned}/{stTotal}城）");
                        panel.Widgets.Add(CreatePopoverRow(stateLabel, $"-{stPct}%", MyraSkin.TextSecondary, MyraSkin.TextFriendly, width, MyraSkin.FontSizeMicro));
                    }
                }
                if (sameRegion)
                {
                    string regionName = a.LocationState?.LinkedRegion?.Name;
                    string regionLabel = string.IsNullOrWhiteSpace(regionName)
                        ? "  与都城同地区减免"
                        : $"  同地区减免（{regionName}）";
                    panel.Widgets.Add(CreatePopoverRow(regionLabel, "-20%", MyraSkin.TextSecondary, MyraSkin.TextFriendly, width, MyraSkin.FontSizeMicro));
                }
                if (mayorDiscount > 0.005f)
                {
                    int mayorPct = (int)Math.Round(mayorDiscount * 100f);
                    if (mayorPct > 0)
                    {
                        panel.Widgets.Add(CreatePopoverRow("  地方官治理减免", $"-{mayorPct}%", MyraSkin.TextSecondary, MyraSkin.TextFriendly, width, MyraSkin.FontSizeMicro));
                    }
                }
            }

            int garrisonSquads = a.Militaries.Count(m => m.GarrisonFundCostPerMonth > 0);
            string garrisonLabel = garrisonSquads > 0 ? $"驻军月饷（{garrisonSquads}队）" : "驻军月饷";
            panel.Widgets.Add(CreatePopoverRow(garrisonLabel, FormatExpense(garrisonFund) + "/月", MyraSkin.TextSecondary, garrisonFund > 0 ? MyraSkin.TextWarning : MyraSkin.TextSecondary, width));

            if (garrisonFund > 0)
            {
                AddGarrisonCostBreakdown(panel, a.Militaries, m => m.GarrisonFundCostPerMonth, width, maxGroups: 4);
            }

            if (campaignFund > 0)
            {
                string campaignLabel = $"出征月饷（{campaignTroops.Count}队）";
                panel.Widgets.Add(CreatePopoverRow(campaignLabel, FormatExpense(campaignFund) + "/月", MyraSkin.TextSecondary, MyraSkin.TextWarning, width));
                AddGarrisonCostBreakdown(panel, campaignTroops.Select(t => t.Army), m => m.CampaignFundCostPerMonth, width, maxGroups: 4);
                panel.Widgets.Add(CreateWrappedLabel("注：出征部队月军费为驻城月饷的 1.5 倍，不足时由都城国库兜底。", MyraSkin.FontSizeMicro, MyraSkin.TextSecondary, width));
            }

            string salaryLabel = a.PersonCount > 0 ? $"武将月俸（{a.PersonCount}人）" : "武将月俸";
            panel.Widgets.Add(CreatePopoverRow(salaryLabel, FormatExpense(salary) + "/月", MyraSkin.TextSecondary, salary > 0 ? MyraSkin.TextWarning : MyraSkin.TextSecondary, width));

            int concubineCount = isAlien ? 0 : a.GetConcubines().Count;
            string facilityLabel = concubineCount > 0 ? $"设施维持（含{concubineCount}妃）" : "设施维持";
            panel.Widgets.Add(CreatePopoverRow(facilityLabel, FormatExpense(facilityCost) + "/月", MyraSkin.TextSecondary, facilityCost > 0 ? MyraSkin.TextWarning : MyraSkin.TextSecondary, width));
            if (a.HasDisabledFacilities)
            {
                panel.Widgets.Add(CreateWrappedLabel($"  当前有 {a.DisabledFacilityCount} 座设施因缺费停用（恢复需 {a.DisabledFacilityMonthlyCost:#,0}/月）。", MyraSkin.FontSizeMicro, MyraSkin.TextHostile, width));
            }

            if (routewayCost > 0)
            {
                panel.Widgets.Add(CreatePopoverRow("粮道维持", FormatExpense(routewayCost) + "/月", MyraSkin.TextSecondary, MyraSkin.TextWarning, width));
            }

            if (tributeExpense > 0)
            {
                panel.Widgets.Add(CreatePopoverRow("外交定期贡赋", FormatExpense(tributeExpense) + "/月", MyraSkin.TextSecondary, MyraSkin.TextHostile, width));
            }

            panel.Widgets.Add(CreatePopoverDivider(width));
            panel.Widgets.Add(CreatePopoverRow("月净收入", FormatIncome(netFund) + "/月", MyraSkin.TextPrimary, netColor, width, MyraSkin.FontSizeBody));

            if (tributeIncome > 0)
            {
                panel.Widgets.Add(CreatePopoverRow("外交定期受贡（另计）", FormatIncome(tributeIncome) + "/月", MyraSkin.TextSecondary, MyraSkin.TextFriendly, width, MyraSkin.FontSizeMicro));
            }

            if (a.InformationDayCost > 0)
            {
                panel.Widgets.Add(CreatePopoverRow("情报维持（另计）", FormatExpense(a.InformationDayCost * 30) + "/月", MyraSkin.TextSecondary, MyraSkin.TextSecondary, width, MyraSkin.FontSizeMicro));
            }
            if (isAlien)
            {
                panel.Widgets.Add(CreateWrappedLabel("异族势力免除武将俸禄、驻军/出征月饷与行政开销。", MyraSkin.FontSizeMicro, MyraSkin.TextSecondary, width));
            }
        }

        private void FillFoodPopover(VerticalStackPanel panel, int width)
        {
            Architecture a = this.architecture;
            int foodIncome = a.Kind.HasAgriculture ? a.ExpectedFood : 0;
            int tradeFood = a.ExpectedTradeFoodIncome;
            int garrisonFood = a.ExpectedGarrisonFood;
            int netFood = a.ExpectedNetFood;
            bool isAlien = a.BelongedFaction != null && a.BelongedFaction.IsAlien;

            Color netColor = netFood > 0 ? MyraSkin.TextFriendly : netFood < 0 ? MyraSkin.TextHostile : MyraSkin.TextSecondary;
            panel.Widgets.Add(CreatePopoverRow("军粮月净收入明细", FormatIncome(netFood) + "/月", MyraSkin.TextTitle, netColor, width, MyraSkin.FontSizeBody));
            panel.Widgets.Add(CreatePopoverDivider(width));

            string incomeLabel = a.Kind.HasAgriculture ? "月军粮收入" : "月军粮收入（无农业）";
            panel.Widgets.Add(CreatePopoverRow(incomeLabel, FormatIncome(foodIncome) + "/月", MyraSkin.TextSecondary, foodIncome > 0 ? MyraSkin.TextFriendly : MyraSkin.TextSecondary, width));

            if (a.Kind.HasAgriculture)
            {
                this.AddIncomeFactorNotes(panel, width, isFood: true);
            }

            if (a.BelongedFaction != null && a.BelongedFaction.Capital == a)
            {
                ResourceTradeHelper.GetFactionMonthlyTradeIncome(a.BelongedFaction, out int partners, out int blockedPartners, out _);
                if (tradeFood > 0 || blockedPartners > 0)
                {
                    string partnerLabel = blockedPartners > 0
                        ? $"物产通商粮草（{partners}家·{blockedPartners}家断路）"
                        : $"物产通商粮草（{partners}家）";
                    panel.Widgets.Add(CreatePopoverRow(
                        partnerLabel,
                        tradeFood > 0 ? FormatIncome(tradeFood) + "/月" : "0/月",
                        MyraSkin.TextSecondary,
                        tradeFood > 0 ? MyraSkin.TextFriendly : MyraSkin.TextWarning,
                        width));
                }
            }

            var foodMilitaries = a.Militaries.Where(m => m.GarrisonFoodCostPerMonth > 0).ToList();
            int garrisonSoldiers = foodMilitaries.Sum(m => m.TotalQuantity);
            string garrisonLabel = foodMilitaries.Count > 0
                ? $"驻军月粮（{foodMilitaries.Count}队/{FormatCompactNumber(garrisonSoldiers)}）"
                : "驻军月粮";
            panel.Widgets.Add(CreatePopoverRow(garrisonLabel, FormatExpense(garrisonFood) + "/月", MyraSkin.TextSecondary, garrisonFood > 0 ? MyraSkin.TextWarning : MyraSkin.TextSecondary, width));

            if (garrisonFood > 0)
            {
                AddGarrisonCostBreakdown(panel, foodMilitaries, m => m.GarrisonFoodCostPerMonth, width, maxGroups: 5);
                panel.Widgets.Add(CreateWrappedLabel("注：驻城月粮按兵种「每千兵月粮」配置线性计算，野外月耗粮为驻城的 4 倍。", MyraSkin.FontSizeMicro, MyraSkin.TextSecondary, width));
            }

            panel.Widgets.Add(CreatePopoverDivider(width));
            panel.Widgets.Add(CreatePopoverRow("月净收入", FormatIncome(netFood) + "/月", MyraSkin.TextPrimary, netColor, width, MyraSkin.FontSizeBody));

            if (a.FoodOverflow > 0)
            {
                int turnsPerMonth = Math.Max(1, 30 / Math.Max(1, Session.Parameters.DayInTurn));
                long monthlyOverflowLoss = (long)a.FoodOverflowReducePerTurn * turnsPerMonth;
                panel.Widgets.Add(CreatePopoverRow(
                    $"超仓腐损（超{FormatCompactNumber(a.FoodOverflow)}）",
                    $"约-{monthlyOverflowLoss:#,0}/月",
                    MyraSkin.TextHostile,
                    MyraSkin.TextHostile,
                    width,
                    MyraSkin.FontSizeMicro));
                panel.Widgets.Add(CreateWrappedLabel(
                    $"另计腐损：-{a.FoodOverflowReducePerTurn:#,0}/回合（超仓部分 {Math.Round(a.FoodReduceDayRate * 100, 2)}%/回合）。",
                    MyraSkin.FontSizeMicro,
                    MyraSkin.TextSecondary,
                    width));
            }
            if (isAlien)
            {
                panel.Widgets.Add(CreateWrappedLabel("异族势力免除驻军月粮消耗。", MyraSkin.FontSizeMicro, MyraSkin.TextSecondary, width));
            }
        }

        private void FillPopulationPopover(VerticalStackPanel panel, int width)
        {
            Architecture a = this.architecture;
            double totalRate = a.PopulationDevelopingRate;
            Color totalColor = totalRate > 0 ? MyraSkin.TextFriendly : totalRate < 0 ? MyraSkin.TextHostile : MyraSkin.TextSecondary;

            panel.Widgets.Add(CreatePopoverRow("人口增长率明细", FormatPdr(totalRate), MyraSkin.TextTitle, totalColor, width, MyraSkin.FontSizeBody));
            panel.Widgets.Add(CreatePopoverDivider(width));

            AddPdrRow(panel, "基础增长", Session.Parameters.DefaultPopulationDevelopingRate, width);
            AddPdrRow(panel, "农业修正", a.PDRAgricultureFix, width);
            AddPdrRow(panel, "商业修正", a.PDRCommerceFix, width);
            AddPdrRow(panel, "统治修正", a.PDRDominationFix, width);
            AddPdrRow(panel, "民心修正", a.PDRMoraleFix, width);

            if (Math.Abs(a.RateIncrementOfPopulationDevelop) > 1e-9)
            {
                double eff = a.EffectiveFacilityPopulationDevelopRate;
                string label = a.RateIncrementOfPopulationDevelop > eff + 1e-9 ? "设施与特性(边际收敛)" : "设施与特性";
                AddPdrRow(panel, label, eff, width);
            }
            if (a.RecentlyHit > 0 && !a.DayAvoidInfluenceByBattle)
            {
                AddPdrRow(panel, "战乱影响", -0.0003, width);
            }
            if (Math.Abs(Session.Parameters.PopulationDevelopingRate - 1f) > 1e-6)
            {
                panel.Widgets.Add(CreatePopoverRow("全局倍率", $"×{Session.Parameters.PopulationDevelopingRate:0.##}", MyraSkin.TextSecondary, MyraSkin.TextPrimary, width));
            }

            panel.Widgets.Add(CreatePopoverDivider(width));
            panel.Widgets.Add(CreatePopoverRow("当前日增长率", FormatPdr(totalRate), MyraSkin.TextPrimary, totalColor, width, MyraSkin.FontSizeBody));

            if (a.Population >= a.PopulationCeiling)
            {
                panel.Widgets.Add(CreateWrappedLabel("已达人口上限，当前不再增长。", MyraSkin.FontSizeMicro, MyraSkin.TextWarning, width));
            }
            else if (a.PopulationCeiling > 0 && a.Population > a.PopulationCeiling * 0.75)
            {
                panel.Widgets.Add(CreateWrappedLabel("人口接近上限（>75%），已触发自然拥挤减速。", MyraSkin.FontSizeMicro, MyraSkin.TextWarning, width));
            }
            panel.Widgets.Add(CreateWrappedLabel("注：每日增幅以实际人口为主体，避免仅靠增筑上限虚增人口。", MyraSkin.FontSizeMicro, MyraSkin.TextSecondary, width));
        }

        private void AddIncomeFactorNotes(VerticalStackPanel panel, int width, bool isFood)
        {
            Architecture a = this.architecture;
            if (isFood)
            {
                GameSeason season = Session.Current.Scenario.Date.Season;
                float seasonRate = Session.Current.Scenario.Date.GetFoodRateBySeason(season);
                string seasonName = season switch
                {
                    GameSeason.Spring => "春",
                    GameSeason.Summer => "夏",
                    GameSeason.Autumn => "秋",
                    GameSeason.Winter => "冬",
                    _ => season.ToString()
                };
                Color seasonColor = seasonRate < 0.99f ? MyraSkin.TextWarning : MyraSkin.TextSecondary;
                panel.Widgets.Add(CreatePopoverRow($"  季节系数（{seasonName}）", $"{(int)Math.Round(seasonRate * 100)}%", MyraSkin.TextSecondary, seasonColor, width, MyraSkin.FontSizeMicro));
            }

            float officeBonus = a.GetCityOfficeOutputBonus(isFood);
            if (officeBonus > 0.005f)
            {
                int pct = (int)Math.Round(officeBonus * 100f);
                panel.Widgets.Add(CreatePopoverRow("  地方官政务加成", $"+{pct}%", MyraSkin.TextSecondary, MyraSkin.TextFriendly, width, MyraSkin.FontSizeMicro));
            }

            float stateDelta = a.GetEffectiveStateIncomeDelta(out int stOwned, out int stTotal, out _, out _, out bool stHostile);
            if (Math.Abs(stateDelta) > 0.005f)
            {
                int pct = (int)Math.Round(stateDelta * 100f);
                string label = !stHostile
                    ? (stOwned >= stTotal && stTotal > 0 ? "  州域一统加成" : $"  州治加成（占{stOwned}/{stTotal}城）")
                    : $"  敌占州治干扰（敌占{stOwned}/{stTotal}城）";
                Color c = !stHostile ? MyraSkin.TextFriendly : MyraSkin.TextHostile;
                panel.Widgets.Add(CreatePopoverRow(label, (pct > 0 ? "+" : "") + pct + "%", MyraSkin.TextSecondary, c, width, MyraSkin.FontSizeMicro));
            }

            a.GetCommanderyControlInfo(a.BelongedFaction, out string cmdName, out int cmdOwned, out int cmdTotal, out float cmdCtrl);
            if (cmdCtrl > 0.005f)
            {
                int pct = (int)Math.Round(Architecture.CityOfficeSettings.StateControl.CommanderyFullIncomeBonus * cmdCtrl * 100f);
                if (pct > 0)
                {
                    string cLabel = cmdOwned >= cmdTotal ? $"  全郡协治（{cmdName}）" : $"  郡域协治（{cmdName}{cmdOwned}/{cmdTotal}）";
                    panel.Widgets.Add(CreatePopoverRow(cLabel, $"+{pct}%", MyraSkin.TextSecondary, MyraSkin.TextFriendly, width, MyraSkin.FontSizeMicro));
                }
            }

            if (a.BelongedFaction != null && a.BelongedFaction.InternalSurplusRate < 0.999f)
            {
                panel.Widgets.Add(CreatePopoverRow("  势力收入缩减率", a.FactionInternalSurplusRatePercentString, MyraSkin.TextSecondary, MyraSkin.TextWarning, width, MyraSkin.FontSizeMicro));
            }
        }

        private static void AddGarrisonCostBreakdown(VerticalStackPanel panel, IEnumerable<Military> militaries, Func<Military, int> costSelector, int width, int maxGroups)
        {
            var groups = militaries
                .Select(m => new { Military = m, Cost = costSelector(m) })
                .Where(x => x.Cost > 0)
                .GroupBy(x => x.Military.Kind?.Name ?? "未知兵种")
                .Select(g => new
                {
                    Name = g.Key,
                    Count = g.Count(),
                    Soldiers = g.Sum(x => x.Military.TotalQuantity),
                    Cost = g.Sum(x => x.Cost)
                })
                .OrderByDescending(g => g.Cost)
                .ToList();

            int shown = Math.Min(maxGroups, groups.Count);
            for (int i = 0; i < shown; i++)
            {
                var g = groups[i];
                string label = $"  {g.Name}×{g.Count} ({FormatCompactNumber(g.Soldiers)})";
                panel.Widgets.Add(CreatePopoverRow(label, FormatExpense(g.Cost) + "/月", MyraSkin.TextSecondary, MyraSkin.TextPrimary, width, MyraSkin.FontSizeMicro));
            }

            if (groups.Count > shown)
            {
                int restCount = groups.Skip(shown).Sum(g => g.Count);
                int restCost = groups.Skip(shown).Sum(g => g.Cost);
                panel.Widgets.Add(CreatePopoverRow($"  其余 {restCount} 队", FormatExpense(restCost) + "/月", MyraSkin.TextSecondary, MyraSkin.TextPrimary, width, MyraSkin.FontSizeMicro));
            }
        }

        private static void AddPdrRow(VerticalStackPanel panel, string label, double rate, int width)
        {
            Color color = rate > 1e-9 ? MyraSkin.TextFriendly : rate < -1e-9 ? MyraSkin.TextHostile : MyraSkin.TextSecondary;
            panel.Widgets.Add(CreatePopoverRow(label, FormatPdr(rate), MyraSkin.TextSecondary, color, width));
        }

        private static Widget CreatePopoverRow(string left, string right, Color leftColor, Color rightColor, int width, int fontSize = MyraSkin.FontSizeCaption)
        {
            var row = new Panel
            {
                Width = width
            };
            row.Widgets.Add(CreateLabel(left, fontSize, leftColor, HorizontalAlignment.Left));
            row.Widgets.Add(CreateLabel(right, fontSize, rightColor, HorizontalAlignment.Right));
            return row;
        }

        private static Widget CreatePopoverDivider(int width)
        {
            return new Panel
            {
                Width = width,
                Height = 1,
                Background = new SolidBrush(DividerColor)
            };
        }

        private static string FormatExpense(int expense)
        {
            return expense > 0 ? "-" + expense.ToString("#,0") : "0";
        }

        private static string FormatPdr(double rate)
        {
            double bp = Math.Round(rate / 0.0001, 3);
            return bp > 0 ? $"+{bp:0.###}‱" : $"{bp:0.###}‱";
        }

        private static string FormatCompactNumber(int value)
        {
            if (value >= 100000000)
            {
                return (value / 100000000.0).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "亿";
            }
            if (value >= 10000)
            {
                return (value / 10000.0).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "万";
            }
            return value.ToString("#,0");
        }

        private static string FormatIncome(int income)
        {
            return income > 0 ? "+" + income.ToString("#,0") : income.ToString("#,0");
        }

        private Widget BuildDevelopmentPanel()
        {
            VerticalStackPanel panel = CreatePanel(LeftColumnWidth, "发展");
            panel.Height = DevelopmentHeight;
            Architecture a = this.architecture;
            panel.Widgets.Add(CreateBarRow("农业", a.Agriculture, a.AgricultureCeiling, false));
            panel.Widgets.Add(CreateBarRow("商业", a.Commerce, a.CommerceCeiling, false));
            panel.Widgets.Add(CreateBarRow("技术", a.Technology, a.TechnologyCeiling, false));
            panel.Widgets.Add(CreateBarRow("民心", a.Morale, a.MoraleCeiling, false));
            panel.Widgets.Add(CreateBarRow("统治", a.Domination, a.DominationCeiling, true));
            panel.Widgets.Add(CreateBarRow("耐久", a.Endurance, a.EnduranceCeiling, true));
            return panel;
        }

        private Widget BuildCharacteristicPanel()
        {
            bool hasResources = this.architecture.ResourceKinds.Count > 0;
            VerticalStackPanel panel = CreatePanel(LeftColumnWidth, hasResources ? "物产与特色" : "特色");
            panel.Height = CharacteristicHeight;
            var list = new VerticalStackPanel
            {
                Spacing = 6
            };
            int textWidth = LeftColumnWidth - 2 * PanelPadding - ScrollBarWidth;

            if (hasResources)
            {
                list.Widgets.Add(CreateLabel("物产", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary, HorizontalAlignment.Left));
                foreach (var resourceKind in this.architecture.ResourceKinds.Values)
                {
                    var row = new HorizontalStackPanel
                    {
                        Spacing = 6,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    string iconPath = ResourcePicturePath + resourceKind.ID + ".png";
                    if (Platform.Current.FileExists(iconPath))
                    {
                        row.Widgets.Add(new Image
                        {
                            Renderable = new TextureImage(iconPath, ResourceIconSize, ResourceIconSize, filtering: TextureFiltering.Linear, premultiply: true),
                            Width = ResourceIconSize,
                            Height = ResourceIconSize,
                            VerticalAlignment = VerticalAlignment.Center
                        });
                    }
                    Label nameLabel = CreateLabel(resourceKind.Name, MyraSkin.FontSizeBody, MyraSkin.TextHighlight, HorizontalAlignment.Left);
                    nameLabel.VerticalAlignment = VerticalAlignment.Center;
                    row.Widgets.Add(nameLabel);

                    int devLevel = ResourceTradeHelper.GetArchitectureResourceFacilityLevel(this.architecture, resourceKind.ID);
                    Label statusLabel = CreateLabel(
                        devLevel >= 1 ? $"已开发 Lv{devLevel}" : "未开发",
                        MyraSkin.FontSizeMicro,
                        devLevel >= 1 ? MyraSkin.TextFriendly : MyraSkin.TextWarning,
                        HorizontalAlignment.Left);
                    statusLabel.VerticalAlignment = VerticalAlignment.Center;
                    row.Widgets.Add(statusLabel);
                    list.Widgets.Add(row);

                    if (devLevel == 0)
                    {
                        int facKindId = ResourceTradeHelper.GetResourceFacilityKindId(resourceKind.ID);
                        string facKindName = Session.Current.Scenario.GameCommonData.AllFacilityKinds.TryGetValue(facKindId, out var facKind)
                            ? facKind.Name
                            : "资源设施";
                        list.Widgets.Add(CreateWrappedLabel($"须建成「{facKindName}」方可解锁对应科技、兵种与战略配额。", MyraSkin.FontSizeCaption, MyraSkin.TextWarning, textWidth));
                    }

                    if (!string.IsNullOrWhiteSpace(resourceKind.Description))
                    {
                        list.Widgets.Add(CreateWrappedLabel(resourceKind.Description, MyraSkin.FontSizeCaption, MyraSkin.TextSecondary, textWidth));
                    }
                }
            }

            var specTags = this.architecture.GetCitySpecializationTags();
            if (hasResources && (this.architecture.Characteristics.Count > 0 || specTags.Count > 0))
            {
                list.Widgets.Add(new Panel
                {
                    Height = 1,
                    Width = textWidth,
                    Background = new SolidBrush(DividerColor),
                    Margin = new Thickness(0, 2, 0, 2)
                });
                list.Widgets.Add(CreateLabel("特色", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary, HorizontalAlignment.Left));
            }

            if (specTags.Count > 0)
            {
                list.Widgets.Add(CreateTagFlow(specTags, textWidth));
            }
            foreach (var influence in this.architecture.Characteristics.Values)
            {
                list.Widgets.Add(CreateWrappedLabel("· " + influence.Description, MyraSkin.FontSizeBody, MyraSkin.TextPrimary, textWidth));
            }
            if (list.Widgets.Count == 0)
            {
                list.Widgets.Add(CreateLabel("无", 16, MyraSkin.TextSecondary, HorizontalAlignment.Left));
            }
            var viewer = new ScrollViewer
            {
                Content = list,
                ShowHorizontalScrollBar = false,
                Height = CharacteristicHeight - PanelTitleTop - PanelTitleHeight - 6 - PanelPadding
            };
            this.dragViewers.Add(viewer);
            panel.Widgets.Add(viewer);
            return panel;
        }

        // 右侧大块：标题行页签切换设施、政务与军备、收支与运输三页
        private Widget BuildRightPanel()
        {
            var panel = new VerticalStackPanel
            {
                Width = RightPanelWidth,
                Height = BodyHeight,
                Spacing = 6,
                Padding = new Thickness(PanelPadding, PanelTitleTop, PanelPadding, PanelPadding),
                Background = MyraSkin.PanelBackground
            };

            this.tabs.Add(new Tab("设施（" + this.architecture.Facilities.Count + "）", this.BuildFacilityPage()));
            this.tabs.Add(new Tab("政务与军备", this.BuildAffairsPage()));
            this.tabs.Add(new Tab("收支与运输", this.BuildEconomyPage()));

            var headerRow = new Panel
            {
                Height = PanelTitleHeight
            };
            var tabRow = new HorizontalStackPanel
            {
                Spacing = 6,
                Height = PanelTitleHeight,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top
            };
            foreach (Tab tab in this.tabs)
            {
                tabRow.Widgets.Add(this.CreateTabButton(tab));
            }
            headerRow.Widgets.Add(tabRow);

            if (this.CanOperateFacility)
            {
                this.newFacilityButton = MyraSkin.CreateButton("新建设施", NewFacilityButtonWidth, out _);
                this.newFacilityButton.Height = PanelTitleHeight;
                this.newFacilityButton.HorizontalAlignment = HorizontalAlignment.Right;
                this.newFacilityButton.VerticalAlignment = VerticalAlignment.Center;
                this.newFacilityButton.Click += (sender, args) => this.OpenBuildFacilityDialog();
                headerRow.Widgets.Add(this.newFacilityButton);
            }
            panel.Widgets.Add(headerRow);

            var pages = new Panel
            {
                Height = RightBodyHeight
            };
            foreach (Tab tab in this.tabs)
            {
                pages.Widgets.Add(tab.Page);
            }
            panel.Widgets.Add(pages);
            return panel;
        }

        // 页签：与人物详情一致，文字自适应宽度，选中金字压金线
        private Button CreateTabButton(Tab tab)
        {
            SpriteFontBase font = TextManager.GetFont(MyraSkin.FontSizePrimary);
            int width = Math.Max(TabButtonWidth, (int)Math.Ceiling(font.MeasureString(tab.Title).X) + 28);
            tab.Label = new Label
            {
                Text = tab.Title,
                Font = font,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            tab.Line = new Panel
            {
                Height = 3,
                VerticalAlignment = VerticalAlignment.Bottom
            };
            var content = new Panel();
            content.Widgets.Add(tab.Label);
            content.Widgets.Add(tab.Line);
            IBrush transparent = new SolidBrush(Color.Transparent);
            var button = new Button
            {
                Content = content,
                Width = width,
                Height = PanelTitleHeight,
                Background = transparent,
                FocusedBackground = transparent,
                PressedBackground = transparent,
                OverBackground = new SolidBrush(new Color(44, 64, 76, 120))
            };
            button.Click += (sender, args) => this.SelectTab(tab);
            return button;
        }

        private void SelectTab(Tab selected)
        {
            this.activeTabIndex = this.tabs.IndexOf(selected);
            foreach (Tab tab in this.tabs)
            {
                bool isSelected = tab == selected;
                tab.Label.TextColor = isSelected ? MyraSkin.TextTitle : MyraSkin.TextSecondary;
                tab.Line.Background = new SolidBrush(isSelected ? MyraSkin.TextHighlight : Color.Transparent);
                tab.Page.Visible = isSelected;
            }
            if (this.newFacilityButton != null)
            {
                this.newFacilityButton.Visible = this.activeTabIndex == 0;
            }
        }

        // 设施页：上面左侧类别筛选、右侧设施空间与维持费，下面左边卡片、右边说明
        private Widget BuildFacilityPage()
        {
            var page = new VerticalStackPanel
            {
                Spacing = 6
            };
            var topRow = new Panel
            {
                Height = FilterButtonHeight
            };
            var filters = new HorizontalStackPanel
            {
                Spacing = 6,
                Height = FilterButtonHeight,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            };
            filters.Widgets.Add(this.CreateFilterButton("全部", null));
            filters.Widgets.Add(this.CreateFilterButton(GetTypeName(FacilityType.General), FacilityType.General));
            filters.Widgets.Add(this.CreateFilterButton(GetTypeName(FacilityType.Special), FacilityType.Special));
            filters.Widgets.Add(this.CreateFilterButton(GetTypeName(FacilityType.Military), FacilityType.Military));
            topRow.Widgets.Add(filters);

            var spaceInfo = new HorizontalStackPanel
            {
                Spacing = 8,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            spaceInfo.Widgets.Add(this.CreateSpaceBar());
            spaceInfo.Widgets.Add(CreatePair("空间", $"{this.architecture.FacilityPositionCount - this.architecture.FacilityPositionLeft} / {this.architecture.FacilityPositionCount}", MyraSkin.FontSizeCaption));
            spaceInfo.Widgets.Add(CreatePair("维持", this.architecture.FacilityMaintenanceCostString, MyraSkin.FontSizeCaption));
            if (this.architecture.HasDisabledFacilities)
            {
                spaceInfo.Widgets.Add(CreateLabel($"停用{this.architecture.DisabledFacilityCount}座", MyraSkin.FontSizeCaption, MyraSkin.TextHostile, HorizontalAlignment.Left));
            }
            topRow.Widgets.Add(spaceInfo);
            page.Widgets.Add(topRow);

            var body = new HorizontalStackPanel
            {
                Spacing = SectionSpacing
            };
            this.cardsPanel = new VerticalStackPanel
            {
                Spacing = CardSpacing
            };
            this.cardsViewer = new ScrollViewer
            {
                Content = this.cardsPanel,
                ShowHorizontalScrollBar = false,
                Width = FacilityListWidth,
                Height = FacilityBodyHeight
            };
            this.dragViewers.Add(this.cardsViewer);
            body.Widgets.Add(this.cardsViewer);

            bool canOperate = this.CanOperateFacility;
            int detailViewerHeight = canOperate ? FacilityBodyHeight - DetailActionHeight : FacilityBodyHeight;

            var detailColumn = new VerticalStackPanel
            {
                Width = FacilityDetailWidth,
                Height = FacilityBodyHeight
            };
            this.detailPanel = new VerticalStackPanel
            {
                Spacing = 4
            };
            this.detailViewer = new ScrollViewer
            {
                Content = this.detailPanel,
                ShowHorizontalScrollBar = false,
                Width = FacilityDetailWidth,
                Height = detailViewerHeight
            };
            this.dragViewers.Add(this.detailViewer);
            detailColumn.Widgets.Add(this.detailViewer);

            if (canOperate)
            {
                this.detailActionPanel = new Panel
                {
                    Width = FacilityDetailWidth,
                    Height = DetailActionHeight,
                    Padding = new Thickness(0, 6, 0, 0)
                };
                detailColumn.Widgets.Add(this.detailActionPanel);
            }

            body.Widgets.Add(detailColumn);
            page.Widgets.Add(body);
            return page;
        }

        // 政务与军备页：行政人事、军备态势、地区灾情分组展示
        private Widget BuildAffairsPage()
        {
            var content = new VerticalStackPanel
            {
                Spacing = 12,
                Padding = new Thickness(0, 4, 0, 4)
            };
            int contentWidth = RightInnerWidth - ScrollBarWidth;
            Architecture a = this.architecture;

            AddSectionHeader(content, "地方实权官制", contentWidth);
            this.BuildCityOfficeSection(content, contentWidth);

            AddSectionHeader(content, "政务与人事", contentWidth);
            AddSummaryGrid(content, contentWidth, new Widget[]
            {
                CreateSummaryCell("所属军区", a.SectionString, MyraSkin.TextPrimary, contentWidth / SummaryColumns),
                CreateSummaryCell("内政效率", $"{Math.Round(a.CurrentRateOfInternal * 100):0}%", a.IsMissingRequiredGovernor ? MyraSkin.TextWarning : MyraSkin.TextPrimary, contentWidth / SummaryColumns),
                CreateSummaryCell("武将数量", a.PersonCount.ToString(), MyraSkin.TextPrimary, contentWidth / SummaryColumns),
                CreateSummaryCell("待命中", a.IdlingPersonCount.ToString(), MyraSkin.TextPrimary, contentWidth / SummaryColumns),
                CreateSummaryCell("移动中", a.MovingPersonCount.ToString(), MyraSkin.TextPrimary, contentWidth / SummaryColumns),
                CreateSummaryCell("在野数量", a.NoFactionPersonCount.ToString(), MyraSkin.TextPrimary, contentWidth / SummaryColumns),
                CreateSummaryCell("妃子空间", a.meinvkongjianzifu, MyraSkin.TextPrimary, contentWidth / SummaryColumns)
            });

            AddSectionHeader(content, "军备与态势", contentWidth);
            AddSummaryGrid(content, contentWidth, new Widget[]
            {
                CreateSummaryCell("兵役人口", a.MilitaryPopulation.ToString("#,0"), MyraSkin.TextPrimary, contentWidth / SummaryColumns),
                CreateSummaryCell("军队数量", a.ArmyQuantity.ToString("#,0"), MyraSkin.TextPrimary, contentWidth / SummaryColumns),
                CreateSummaryCell("军队规模", a.ArmyScale.ToString(), MyraSkin.TextPrimary, contentWidth / SummaryColumns),
                CreateSummaryCell("编队数量", a.MilitaryCount.ToString(), MyraSkin.TextPrimary, contentWidth / SummaryColumns),
                CreateSummaryCell("前线", a.FrontLineString, a.FrontLine ? MyraSkin.TextWarning : MyraSkin.TextPrimary, contentWidth / SummaryColumns),
                CreateSummaryCell("视野范围", a.ViewDistance.ToString(), MyraSkin.TextPrimary, contentWidth / SummaryColumns)
            });

            if (this.CanOperateFacility)
            {
                AddSectionHeader(content, "战时敕令", contentWidth);
                var wartimeRow = new HorizontalStackPanel
                {
                    Spacing = 12,
                    VerticalAlignment = VerticalAlignment.Center
                };
                bool canFeast = a.WartimeFeastAvail();
                string feastBtnText = a.FeastCooldownDays > 0 ? $"犒赏({a.FeastCooldownDays}天)" : "战时犒赏";
                Button feastBtn = MyraSkin.CreateButton(feastBtnText, 110, out Label feastLbl);
                feastBtn.Enabled = canFeast;
                feastLbl.TextColor = canFeast ? MyraSkin.TextHighlight : MyraSkin.TextSecondary;
                feastBtn.Click += (sender, args) => ShowWartimeFeastConfirm(a, () => this.RebuildContent(), standalone: false);
                wartimeRow.Widgets.Add(feastBtn);

                bool canRepair = a.EmergencyRepairAvail();
                string repairBtnText = a.EmergencyRepairCooldownDays > 0 ? $"抢修({a.EmergencyRepairCooldownDays}天)" : "紧急抢修";
                Button repairBtn = MyraSkin.CreateButton(repairBtnText, 110, out Label repairLbl);
                repairBtn.Enabled = canRepair;
                repairLbl.TextColor = canRepair ? MyraSkin.TextHighlight : MyraSkin.TextSecondary;
                repairBtn.Click += (sender, args) => ShowEmergencyRepairConfirm(a, () => this.RebuildContent(), standalone: false);
                wartimeRow.Widgets.Add(repairBtn);

                a.GetWartimeFeastCost(out int feastFund, out int feastFood, out _, out _);
                string tip = $"犒赏需金{FormatCompactNumber(feastFund)}/粮{FormatCompactNumber(feastFood)}";
                if (a.Kind.HasEndurance && a.Endurance < a.EnduranceCeiling)
                {
                    a.GetEmergencyRepairCost(out int repAmt, out int repFund);
                    tip += $"；抢修+{repAmt}需金{FormatCompactNumber(repFund)}";
                }
                Label tipLbl = CreateWrappedLabel(tip, MyraSkin.FontSizeCaption, MyraSkin.TextSecondary, Math.Max(120, contentWidth - 244));
                tipLbl.VerticalAlignment = VerticalAlignment.Center;
                wartimeRow.Widgets.Add(tipLbl);
                content.Widgets.Add(wartimeRow);
            }

            AddSectionHeader(content, "地区与灾情", contentWidth);
            var disasterCells = new List<Widget>
            {
                CreateSummaryCell("州效果", a.StateEffectString, MyraSkin.TextPrimary, contentWidth / SummaryColumns),
                CreateSummaryCell("地区效果", a.RegionEffectString, MyraSkin.TextPrimary, contentWidth / SummaryColumns)
            };
            if (a.youzainan)
            {
                disasterCells.Add(CreateSummaryCell("当前灾难", a.zainanming, MyraSkin.TextHostile, contentWidth / SummaryColumns));
                disasterCells.Add(CreateSummaryCell("剩余天数", a.zainanshengyutianshu + "天", MyraSkin.TextWarning, contentWidth / SummaryColumns));
            }
            else
            {
                disasterCells.Add(CreateSummaryCell("当前灾难", "无", MyraSkin.TextSecondary, contentWidth / SummaryColumns));
            }
            AddSummaryGrid(content, contentWidth, disasterCells);

            var viewer = new ScrollViewer
            {
                Content = content,
                ShowHorizontalScrollBar = false,
                Width = RightInnerWidth,
                Height = RightBodyHeight
            };
            this.dragViewers.Add(viewer);
            return viewer;
        }

        // 收支与运输页：收支维持费与在途资金、军粮明细
        private Widget BuildEconomyPage()
        {
            var content = new VerticalStackPanel
            {
                Spacing = 12,
                Padding = new Thickness(0, 4, 0, 4)
            };
            int contentWidth = RightInnerWidth - ScrollBarWidth;
            Architecture a = this.architecture;

            AddSectionHeader(content, "收支与维持", contentWidth);
            int fundIncome = a.Kind.HasCommerce ? a.ExpectedFund : 0;
            int foodIncome = a.Kind.HasAgriculture ? a.ExpectedFood : 0;
            int cellWidth = contentWidth / SummaryColumns;
            Color netFundColor = a.ExpectedNetFund > 0 ? MyraSkin.TextFriendly : a.ExpectedNetFund < 0 ? MyraSkin.TextHostile : MyraSkin.TextSecondary;
            Color netFoodColor = a.ExpectedNetFood > 0 ? MyraSkin.TextFriendly : a.ExpectedNetFood < 0 ? MyraSkin.TextHostile : MyraSkin.TextSecondary;
            string foodDecayText = a.FoodOverflow > 0
                ? $"{a.FoodReduceDayRateString}（超仓{Math.Round(a.FoodReduceDayRate * 100, 2)}%）"
                : $"无（超仓后 {Math.Round(a.FoodReduceDayRate * 100, 2)}%/回合）";
            string adminCostText = a.ExpectedAdminCost > 0
                ? $"{a.ExpectedAdminCost:#,0}/月（{Math.Round(a.AdminCostRate * 100, 1):0.#}%）"
                : (a.BelongedFaction?.Capital == a ? "无（都城）" : "无");
            var economyCells = new List<Widget>
            {
                this.CreateHoverSummaryCell("月资金净收入", FormatIncome(a.ExpectedNetFund) + "/月", netFundColor, cellWidth, this.FillFundPopover),
                this.CreateHoverSummaryCell("月军粮净收入", FormatIncome(a.ExpectedNetFood) + "/月", netFoodColor, cellWidth, this.FillFoodPopover),
                CreateSummaryCell("月资金收入", FormatIncome(fundIncome) + "/月", MyraSkin.TextFriendly, cellWidth),
                CreateSummaryCell("月军粮收入", FormatIncome(foodIncome) + "/月", MyraSkin.TextFriendly, cellWidth),
                this.CreateHoverSummaryCell("驻军月饷", $"{a.ExpectedGarrisonFund:#,0}/月", a.ExpectedGarrisonFund > 0 ? MyraSkin.TextWarning : MyraSkin.TextPrimary, cellWidth, this.FillFundPopover),
                this.CreateHoverSummaryCell("驻军月粮", $"{a.ExpectedGarrisonFood:#,0}/月", a.ExpectedGarrisonFood > 0 ? MyraSkin.TextWarning : MyraSkin.TextPrimary, cellWidth, this.FillFoodPopover),
                this.CreateHoverSummaryCell("出征月饷", $"{a.ExpectedCampaignFund:#,0}/月", a.ExpectedCampaignFund > 0 ? MyraSkin.TextWarning : MyraSkin.TextPrimary, cellWidth, this.FillFundPopover),
                CreateSummaryCell("武将月俸", $"{a.ExpectedSalary:#,0}/月", a.ExpectedSalary > 0 ? MyraSkin.TextWarning : MyraSkin.TextPrimary, cellWidth),
                this.CreateHoverSummaryCell("行政开销", adminCostText, a.ExpectedAdminCost > 0 ? MyraSkin.TextWarning : MyraSkin.TextPrimary, cellWidth, this.FillFundPopover),
                CreateSummaryCell("设施维持费", a.FacilityMaintenanceCostString, MyraSkin.TextPrimary, cellWidth),
                CreateSummaryCell("粮道维持费", a.RoutewayActiveCostString, MyraSkin.TextPrimary, cellWidth),
                CreateSummaryCell("情报维持费", a.InformationCostString, MyraSkin.TextPrimary, cellWidth),
                CreateSummaryCell("收入缩减率", a.FactionInternalSurplusRatePercentString, MyraSkin.TextPrimary, cellWidth),
                CreateSummaryCell("超仓粮损", foodDecayText, a.FoodOverflow > 0 ? MyraSkin.TextHostile : MyraSkin.TextPrimary, cellWidth),
                CreateSummaryCell(
                    "设施状态",
                    a.DisabledFacilityCount == 0
                        ? "全部正常"
                        : (a.DisabledFacilityCount < a.PaidFacilityCount
                            ? $"部分停用({a.DisabledFacilityCount}座)"
                            : $"全部停用({a.DisabledFacilityCount}座)"),
                    a.DisabledFacilityCount == 0
                        ? MyraSkin.TextFriendly
                        : (a.DisabledFacilityCount < a.PaidFacilityCount ? MyraSkin.TextWarning : MyraSkin.TextHostile),
                    cellWidth)
            };
            if (a.BelongedFaction != null && a.BelongedFaction.Capital == a)
            {
                int tradeIncome = a.ExpectedTradeIncome;
                economyCells.Insert(4, this.CreateHoverSummaryCell("通商月红利", FormatIncome(tradeIncome) + "/月", tradeIncome > 0 ? MyraSkin.TextFriendly : MyraSkin.TextSecondary, cellWidth, this.FillFundPopover));
            }
            AddSummaryGrid(content, contentWidth, economyCells);

            AddSectionHeader(content, "在途资金", contentWidth);
            this.AddTransportBlock(
                content,
                "正送到资金",
                a.FundInPack,
                a.FundPacks.OrderBy(x => x.Days).Select(x => (x.Fund, x.Days, x.SourceArchitectureID)),
                contentWidth);

            AddSectionHeader(content, "在途军粮", contentWidth);
            this.AddTransportBlock(
                content,
                "正送到军粮",
                a.FoodInPack,
                a.FoodPacks.OrderBy(x => x.Days).Select(x => (x.Food, x.Days, x.SourceArchitectureID)),
                contentWidth);

            var viewer = new ScrollViewer
            {
                Content = content,
                ShowHorizontalScrollBar = false,
                Width = RightInnerWidth,
                Height = RightBodyHeight
            };
            this.dragViewers.Add(viewer);
            return viewer;
        }

        private static void AddSectionHeader(VerticalStackPanel parent, string title, int width)
        {
            var header = new VerticalStackPanel
            {
                Spacing = 4,
                Width = width
            };
            header.Widgets.Add(CreateLabel(title, MyraSkin.FontSizeBody, MyraSkin.TextTitle, HorizontalAlignment.Left));
            header.Widgets.Add(new Panel
            {
                Width = width,
                Height = 1,
                Background = new SolidBrush(DividerColor)
            });
            parent.Widgets.Add(header);
        }

        private static void AddSummaryGrid(VerticalStackPanel parent, int width, IEnumerable<Widget> cells)
        {
            var grid = new VerticalStackPanel
            {
                Spacing = 6,
                Width = width
            };
            HorizontalStackPanel row = null;
            foreach (Widget cell in cells)
            {
                if (row == null || row.Widgets.Count >= SummaryColumns)
                {
                    row = new HorizontalStackPanel
                    {
                        Height = SummaryRowHeight
                    };
                    grid.Widgets.Add(row);
                }
                row.Widgets.Add(cell);
            }
            parent.Widgets.Add(grid);
        }

        private static Widget CreateSummaryCell(string title, string value, Color valueColor, int cellWidth)
        {
            var cell = new HorizontalStackPanel
            {
                Width = cellWidth
            };
            Label label = CreateLabel(title, MyraSkin.FontSizeBody, MyraSkin.TextSecondary, HorizontalAlignment.Left);
            label.Width = SummaryLabelWidth;
            label.VerticalAlignment = VerticalAlignment.Center;
            cell.Widgets.Add(label);
            Label val = CreateLabel(value, MyraSkin.FontSizeBody, valueColor, HorizontalAlignment.Left);
            val.VerticalAlignment = VerticalAlignment.Center;
            cell.Widgets.Add(val);
            return cell;
        }

        private Widget CreateHoverSummaryCell(string title, string value, Color valueColor, int cellWidth, Action<VerticalStackPanel, int> fillPopover)
        {
            var cell = new HorizontalStackPanel
            {
                Width = cellWidth,
                Height = SummaryRowHeight,
                Background = new SolidBrush(Color.Transparent)
            };
            Label label = CreateLabel(title, MyraSkin.FontSizeBody, MyraSkin.TextSecondary, HorizontalAlignment.Left);
            label.Width = SummaryLabelWidth;
            label.VerticalAlignment = VerticalAlignment.Center;
            cell.Widgets.Add(label);
            Label val = CreateLabel(value, MyraSkin.FontSizeBody, valueColor, HorizontalAlignment.Left);
            val.VerticalAlignment = VerticalAlignment.Center;
            cell.Widgets.Add(val);
            if (fillPopover != null && this.popover != null)
            {
                cell.MouseEntered += (sender, args) => label.TextColor = MyraSkin.TextHighlight;
                cell.MouseLeft += (sender, args) => label.TextColor = MyraSkin.TextSecondary;
                cell.TouchDown += (sender, args) => this.popover.Show(cell, fillPopover);
                this.popover.Attach(cell, fillPopover);
            }
            return cell;
        }

        private static Widget CreateClickableSummaryCell(string title, string value, Action onClick, int cellWidth)
        {
            var cell = new HorizontalStackPanel
            {
                Width = cellWidth
            };
            Label label = CreateLabel(title, MyraSkin.FontSizeBody, MyraSkin.TextSecondary, HorizontalAlignment.Left);
            label.Width = SummaryLabelWidth;
            label.VerticalAlignment = VerticalAlignment.Center;
            cell.Widgets.Add(label);

            Label linkLabel = CreateLabel(value, MyraSkin.FontSizeBody, MyraSkin.TextHighlight, HorizontalAlignment.Left);
            linkLabel.VerticalAlignment = VerticalAlignment.Center;
            IBrush transparent = new SolidBrush(Color.Transparent);
            var button = new Button
            {
                Content = linkLabel,
                Height = SummaryRowHeight,
                Background = transparent,
                FocusedBackground = transparent,
                PressedBackground = transparent,
                OverBackground = new SolidBrush(new Color(44, 64, 76, 120)),
                Padding = new Thickness(4, 0, 6, 0)
            };
            button.Click += (sender, args) => onClick();
            cell.Widgets.Add(button);
            return cell;
        }

        private void AddTransportBlock(VerticalStackPanel parent, string totalLabel, int totalAmount, IEnumerable<(int Amount, int Days, int SourceArchId)> packs, int width)
        {
            var block = new VerticalStackPanel
            {
                Spacing = 6,
                Width = width
            };
            var totalRow = new HorizontalStackPanel
            {
                Height = SummaryRowHeight
            };
            Label label = CreateLabel(totalLabel, MyraSkin.FontSizeBody, MyraSkin.TextSecondary, HorizontalAlignment.Left);
            label.Width = SummaryLabelWidth;
            label.VerticalAlignment = VerticalAlignment.Center;
            totalRow.Widgets.Add(label);
            Label amount = CreateLabel(
                totalAmount > 0 ? totalAmount.ToString("#,0") : "0",
                MyraSkin.FontSizeBody,
                totalAmount > 0 ? MyraSkin.TextFriendly : MyraSkin.TextSecondary,
                HorizontalAlignment.Left);
            amount.VerticalAlignment = VerticalAlignment.Center;
            totalRow.Widgets.Add(amount);
            block.Widgets.Add(totalRow);

            var list = packs.ToList();
            if (list.Count == 0)
            {
                block.Widgets.Add(CreateLabel("无在途运输", MyraSkin.FontSizeBody, MyraSkin.TextSecondary, HorizontalAlignment.Left));
            }
            else
            {
                int dayInTurn = Session.Parameters.DayInTurn;
                var architectures = Session.Current.Scenario.Architectures;
                foreach (var item in list)
                {
                    var row = new HorizontalStackPanel
                    {
                        Height = SummaryRowHeight,
                        Spacing = 6
                    };
                    Label bullet = CreateLabel("·", MyraSkin.FontSizeBody, MyraSkin.TextSecondary, HorizontalAlignment.Left);
                    bullet.VerticalAlignment = VerticalAlignment.Center;
                    row.Widgets.Add(bullet);

                    Label valueLabel = CreateLabel(item.Amount.ToString("#,0"), MyraSkin.FontSizeBody, MyraSkin.TextPrimary, HorizontalAlignment.Left);
                    valueLabel.VerticalAlignment = VerticalAlignment.Center;
                    row.Widgets.Add(valueLabel);

                    Label daysLabel = CreateLabel("/ " + (item.Days * dayInTurn) + "天", MyraSkin.FontSizeBody, MyraSkin.TextSecondary, HorizontalAlignment.Left);
                    daysLabel.VerticalAlignment = VerticalAlignment.Center;
                    row.Widgets.Add(daysLabel);

                    if (item.SourceArchId >= 0 && architectures.TryGetValue(item.SourceArchId, out Architecture srcArch))
                    {
                        Label fromLabel = CreateLabel("  自", MyraSkin.FontSizeBody, MyraSkin.TextSecondary, HorizontalAlignment.Left);
                        fromLabel.VerticalAlignment = VerticalAlignment.Center;
                        row.Widgets.Add(fromLabel);

                        Label linkLabel = CreateLabel(srcArch.Name + " ›", MyraSkin.FontSizeBody, MyraSkin.TextHighlight, HorizontalAlignment.Left);
                        linkLabel.VerticalAlignment = VerticalAlignment.Center;
                        IBrush transparent = new SolidBrush(Color.Transparent);
                        Architecture target = srcArch;
                        var button = new Button
                        {
                            Content = linkLabel,
                            Height = SummaryRowHeight,
                            Background = transparent,
                            FocusedBackground = transparent,
                            PressedBackground = transparent,
                            OverBackground = new SolidBrush(new Color(44, 64, 76, 120)),
                            Padding = new Thickness(4, 0, 6, 0)
                        };
                        button.Click += (sender, args) =>
                        {
                            if (this.dragDistance <= DragThreshold)
                            {
                                ArchitectureDetailDialog.Show(target);
                            }
                        };
                        row.Widgets.Add(button);
                    }

                    block.Widgets.Add(row);
                }
            }
            parent.Widgets.Add(block);
        }

        private Button CreateFilterButton(string text, FacilityType? type)
        {
            var button = new Button
            {
                Content = new Label
                {
                    Text = text,
                    Font = TextManager.GetFont(MyraSkin.FontSizeCaption),
                    TextColor = MyraSkin.TextPrimary,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                },
                Width = FilterButtonWidth,
                Height = FilterButtonHeight,
                VerticalAlignment = VerticalAlignment.Top,
                Tag = type
            };
            button.Click += (sender, args) =>
            {
                this.filter = type;
                this.RefreshCards();
            };
            this.filterButtons.Add(button);
            return button;
        }

        // 设施空间画成一排格子：已占用的亮、空着的暗
        private Widget CreateSpaceBar()
        {
            int total = this.architecture.FacilityPositionCount;
            int used = Math.Min(total, total - this.architecture.FacilityPositionLeft);
            var bar = new HorizontalStackPanel
            {
                Spacing = 1,
                Height = 12,
                VerticalAlignment = VerticalAlignment.Center
            };
            if (total <= 0)
            {
                return bar;
            }
            int cellWidth = MathHelper.Clamp(SpaceBarMaxWidth / total - 1, 2, 10);
            for (int i = 0; i < total; i++)
            {
                bar.Widgets.Add(new Panel
                {
                    Width = cellWidth,
                    Height = 12,
                    Background = new SolidBrush(i < used ? MyraSkin.TextHighlight : SpaceEmptyColor)
                });
            }
            return bar;
        }

        // 按筛选重新排设施卡片。选中的设施被筛掉时改选第一个
        private void RefreshCards()
        {
            foreach (Button button in this.filterButtons)
            {
                bool isSelected = (FacilityType?)button.Tag == this.filter;
                Color color = isSelected ? FilterSelectedColor : FilterColor;
                button.Background = new SolidBrush(color);
                button.FocusedBackground = new SolidBrush(color);
                button.OverBackground = new SolidBrush(FilterOverColor);
                button.PressedBackground = new SolidBrush(FilterOverColor);
            }

            this.cardsPanel.Widgets.Clear();
            List<FacilityItem> shown = this.items.Where(x => this.filter == null || x.Type == this.filter).ToList();
            HorizontalStackPanel row = null;
            foreach (FacilityItem item in shown)
            {
                if (row == null || row.Widgets.Count >= CardsPerRow)
                {
                    row = new HorizontalStackPanel
                    {
                        Spacing = CardSpacing
                    };
                    this.cardsPanel.Widgets.Add(row);
                }
                item.Card = this.CreateCard(item);
                row.Widgets.Add(item.Card);
            }
            if (shown.Count == 0)
            {
                this.cardsPanel.Widgets.Add(CreateLabel(this.items.Count == 0 ? "尚无设施" : "没有此类设施", 16, MyraSkin.TextSecondary, HorizontalAlignment.Left));
            }
            this.cardsViewer.ScrollPosition = Point.Zero;
            this.Select(shown.Contains(this.selected) ? this.selected : shown.FirstOrDefault());
        }

        private Button CreateCard(FacilityItem item)
        {
            var content = new VerticalStackPanel
            {
                Spacing = 3,
                Padding = new Thickness(4)
            };
            content.Widgets.Add(CreateFacilityPicture(item, CardPictureWidth, CardPictureHeight));
            content.Widgets.Add(new Label
            {
                Text = item.IsBuilding
                    ? (item.Level.IsUpgrade ? "升级中" : "建造中")
                    : item.IsUpgrading
                        ? "升级中"
                        : item.IsDisabled
                            ? $"[停]{item.DisplayName}"
                            : item.DisplayName,
                Font = TextManager.GetFont(MyraSkin.FontSizeCaption),
                TextColor = item.IsUnderConstruction
                    ? MyraSkin.TextWarning
                    : item.IsDisabled
                        ? MyraSkin.TextHostile
                        : MyraSkin.TextPrimary,
                HorizontalAlignment = HorizontalAlignment.Center
            });
            // 底下一条细条：建造/升级中的是工程进度，停用中显示红色警示，正常建好的是耐久
            Color barColor = item.IsUnderConstruction
                ? MyraSkin.TextWarning
                : item.IsDisabled
                    ? MyraSkin.TextHostile
                    : GetBarColor(item.BarValue, item.BarMax);
            content.Widgets.Add(CreateBar(CardPictureWidth, 4, item.BarValue, item.BarMax, barColor));

            var card = new Button
            {
                Content = content,
                Width = CardWidth,
                Height = CardHeight,
                Background = new SolidBrush(MyraSkin.ListRowColor),
                OverBackground = new SolidBrush(MyraSkin.ListRowOverColor),
                PressedBackground = new SolidBrush(MyraSkin.ListRowOverColor),
                FocusedBackground = new SolidBrush(MyraSkin.ListRowColor),
                BorderThickness = new Thickness(2)
            };
            card.Click += (sender, args) =>
            {
                // 拖动列表之后松手不算点击
                if (this.dragDistance <= DragThreshold)
                {
                    this.Select(item);
                }
            };
            return card;
        }

        private void Select(FacilityItem item)
        {
            this.selected = item;
            foreach (FacilityItem other in this.items)
            {
                if (other.Card != null)
                {
                    Color borderColor = other == item
                        ? MyraSkin.TextHighlight
                        : (other.IsDisabled ? MyraSkin.TextHostile : LineColor);
                    other.Card.Border = new SolidBrush(borderColor);
                }
            }

            this.detailPanel.Widgets.Clear();
            this.detailViewer.ScrollPosition = Point.Zero;
            BuildFacilityDialog.UpgradeCheckResult upgradeCheck = item != null && !item.IsUnderConstruction && item.NextLevel != null && this.CanOperateFacility
                ? BuildFacilityDialog.EvaluateUpgrade(this.architecture, item.Facility)
                : null;
            this.RefreshDetailActions(item, upgradeCheck);
            if (item == null)
            {
                return;
            }
            int textWidth = FacilityDetailWidth - ScrollBarWidth;
            Widget picture = CreateFacilityPicture(item, DetailPictureWidth, DetailPictureHeight);
            picture.HorizontalAlignment = HorizontalAlignment.Left;
            this.detailPanel.Widgets.Add(picture);
            this.detailPanel.Widgets.Add(CreateLabel(item.DetailTitle, MyraSkin.FontSizeLead, MyraSkin.TextTitle, HorizontalAlignment.Left));

            if (item.IsDisabled)
            {
                this.detailPanel.Widgets.Add(CreateWrappedLabel("✕ 资金不足已停用（效果暂停，补足维持费后自动恢复）", MyraSkin.FontSizeCaption, MyraSkin.TextHostile, textWidth));
            }

            FacilityKindLevel level = item.Level;
            if (item.IsBuilding)
            {
                int daysLeft = this.architecture.BuildingDaysLeft * Session.Parameters.DayInTurn;
                string actionText = level.IsUpgrade ? "升级中" : "建造中";
                this.detailPanel.Widgets.Add(CreateWrappedLabel(actionText + "，剩余" + daysLeft + "天（工期" + level.DaysText + "天）", MyraSkin.FontSizeCaption, MyraSkin.TextWarning, textWidth));
            }
            else if (item.IsUpgrading)
            {
                int daysLeft = this.architecture.BuildingDaysLeft * Session.Parameters.DayInTurn;
                int totalDays = this.architecture.GetFacilityDays(item.UpgradingLevel) * Session.Parameters.DayInTurn;
                string upgradeTargetText = item.UpgradingLevel.HasCustomName
                    ? $"{item.UpgradingLevel.Name}（Lv{item.UpgradingLevel.Level}）"
                    : $"Lv{item.UpgradingLevel.Level}";
                this.detailPanel.Widgets.Add(CreateWrappedLabel($"升级中 → {upgradeTargetText}，剩余{daysLeft}天（工期{totalDays}天）", MyraSkin.FontSizeCaption, MyraSkin.TextWarning, textWidth));
            }
            else if (item.NextLevel != null)
            {
                string nextTargetText = item.NextLevel.HasCustomName
                    ? $"{item.NextLevel.Name}（Lv{item.NextLevel.Level}）"
                    : $"Lv{item.NextLevel.Level}";
                if (upgradeCheck == null)
                {
                    this.detailPanel.Widgets.Add(CreateWrappedLabel($"可升级至 {nextTargetText}", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary, textWidth));
                }
                else if (upgradeCheck.CanUpgradeNow)
                {
                    this.detailPanel.Widgets.Add(CreateWrappedLabel($"√ 可升级至 {nextTargetText}", MyraSkin.FontSizeCaption, MyraSkin.TextHighlight, textWidth));
                }
                else
                {
                    Color reasonColor = upgradeCheck.IsOnlyBlockedByBuilding ? MyraSkin.TextWarning : MyraSkin.TextHostile;
                    this.detailPanel.Widgets.Add(CreateWrappedLabel($"暂不可升级至 {nextTargetText}", MyraSkin.FontSizeCaption, reasonColor, textWidth));
                    if (upgradeCheck.Blockers != null)
                    {
                        foreach (string blocker in upgradeCheck.Blockers)
                        {
                            var bRow = new HorizontalStackPanel { Spacing = 4 };
                            Label mark = CreateLabel("×", MyraSkin.FontSizeCaption, reasonColor, HorizontalAlignment.Left);
                            mark.Width = 14;
                            bRow.Widgets.Add(mark);
                            bRow.Widgets.Add(CreateWrappedLabel(blocker, MyraSkin.FontSizeCaption, reasonColor, textWidth - 18));
                            this.detailPanel.Widgets.Add(bRow);
                        }
                    }
                    this.detailPanel.Widgets.Add(new Panel
                    {
                        Height = 1,
                        Width = textWidth,
                        Background = new SolidBrush(DividerColor),
                        Margin = new Thickness(0, 4, 0, 2)
                    });
                }
            }
            this.detailPanel.Widgets.Add(CreateDetailRow("类别", GetTypeName(item.Type)));
            this.detailPanel.Widgets.Add(CreateDetailRow("占用空间", level.PositionOccupied.ToString()));
            this.detailPanel.Widgets.Add(CreateDetailRow("维持费", level.MaintenanceCost * 30 + "/月"));
            if (!item.IsBuilding)
            {
                this.detailPanel.Widgets.Add(CreateDetailRow(
                    "状态",
                    item.IsDisabled ? "已停用（资金不足）" : "正常运作",
                    item.IsDisabled ? MyraSkin.TextHostile : MyraSkin.TextFriendly));
                this.detailPanel.Widgets.Add(CreateDetailRow("耐久", item.Facility.Endurance + " / " + item.Facility.EnduranceCeiling));
            }
            // IsDemolishable名字起反了，数据里为true表示不可拆除，与Architecture.CanRemoveFacility一致
            this.detailPanel.Widgets.Add(CreateDetailRow("可拆除", StaticMethods.ToMark(!level.IsDemolishable)));

            this.detailPanel.Widgets.Add(CreateLabel("效果", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary, HorizontalAlignment.Left));
            if (level.ConcubineCapacity > 0)
            {
                this.detailPanel.Widgets.Add(CreateWrappedLabel("· 可以容纳" + level.ConcubineCapacity + "名美女", MyraSkin.FontSizeBody, MyraSkin.TextPrimary, textWidth));
            }
            foreach (var influence in level.Influences)
            {
                this.detailPanel.Widgets.Add(CreateWrappedLabel("· " + influence.Description, MyraSkin.FontSizeBody, MyraSkin.TextPrimary, textWidth));
            }

            if (!item.IsUnderConstruction && item.NextLevel != null)
            {
                FacilityKindLevel nextLevel = item.NextLevel;
                this.detailPanel.Widgets.Add(new Panel
                {
                    Height = 1,
                    Width = textWidth,
                    Background = new SolidBrush(DividerColor),
                    Margin = new Thickness(0, 6, 0, 4)
                });

                string nextTitle = $"下一级：{nextLevel.Name}（Lv{nextLevel.Level}）";
                this.detailPanel.Widgets.Add(CreateWrappedLabel(nextTitle, MyraSkin.FontSizeBody, MyraSkin.TextHighlight, textWidth));

                int deltaPos = this.architecture.GetUpgradeExtraSpace(item.Facility, nextLevel);
                int fundCost = this.architecture.GetFacilityFundCost(nextLevel);
                int pointCost = this.architecture.GetFacilityPointCost(nextLevel);
                int daysText = this.architecture.GetFacilityDays(nextLevel) * Session.Parameters.DayInTurn;

                string spaceDesc = deltaPos > 0 ? $"+{deltaPos}（共{nextLevel.PositionOccupied}）" : $"不变（{nextLevel.PositionOccupied}）";
                this.detailPanel.Widgets.Add(CreateDetailRow("增量空间", spaceDesc));
                string costDesc = $"资金 {fundCost:#,0}" + (pointCost > 0 ? $" · 技巧 {pointCost:#,0}" : "") + $" · {daysText}天";
                this.detailPanel.Widgets.Add(CreateWrappedLabel(costDesc, MyraSkin.FontSizeCaption, MyraSkin.TextSecondary, textWidth));

                if (nextLevel.ConcubineCapacity > level.ConcubineCapacity)
                {
                    this.detailPanel.Widgets.Add(CreateWrappedLabel("· 可容纳美女提升至" + nextLevel.ConcubineCapacity + "名", MyraSkin.FontSizeCaption, MyraSkin.TextFriendly, textWidth));
                }
                foreach (var nextInf in nextLevel.Influences)
                {
                    bool alreadyHas = level.Influences.Any(curInf => curInf.ID == nextInf.ID);
                    this.detailPanel.Widgets.Add(CreateWrappedLabel("· " + nextInf.Description, MyraSkin.FontSizeCaption, alreadyHas ? MyraSkin.TextSecondary : MyraSkin.TextFriendly, textWidth));
                }
            }
        }

        private void RefreshDetailActions(FacilityItem item, BuildFacilityDialog.UpgradeCheckResult upgradeCheck)
        {
            if (this.detailActionPanel == null)
            {
                return;
            }
            this.detailActionPanel.Widgets.Clear();
            if (item == null || !this.CanOperateFacility)
            {
                return;
            }

            if (item.IsUnderConstruction)
            {
                var constructionActions = new HorizontalStackPanel
                {
                    Spacing = 10,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Center
                };
                int rushCost = this.architecture.GetRushBuildFacilityFundCost();
                bool canRush = this.architecture.RushBuildFacilityAvail();
                string rushText = rushCost > 0 ? $"急建 {FormatCompactNumber(rushCost)}" : "急建";
                // 急建费用直接合并进按钮，避免右侧提示文字超出 FacilityDetailWidth(246) 被边框遮挡
                Button rushButton = MyraSkin.CreateButton(rushText, 136, out Label rushLabel);
                rushLabel.Font = TextManager.GetFont(MyraSkin.FontSizeCaption);
                rushButton.Enabled = canRush;
                rushLabel.TextColor = canRush ? MyraSkin.TextHighlight : MyraSkin.TextSecondary;
                rushButton.Click += (sender, args) => ShowRushBuildConfirm(this.architecture, () => this.RebuildContent());
                constructionActions.Widgets.Add(rushButton);

                Button stopButton = MyraSkin.CreateButton("停工", 92, out _);
                stopButton.Click += (sender, args) => this.ConfirmStopBuilding(item);
                constructionActions.Widgets.Add(stopButton);

                this.detailActionPanel.Widgets.Add(constructionActions);
                return;
            }

            bool hasUpgrade = item.NextLevel != null;
            bool canRemove = this.architecture.CanRemoveFacility(item.Facility);

            if (!hasUpgrade && !canRemove)
            {
                Label note = CreateLabel("此设施不可拆除", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary, HorizontalAlignment.Left);
                note.VerticalAlignment = VerticalAlignment.Center;
                this.detailActionPanel.Widgets.Add(note);
                return;
            }

            var actions = new HorizontalStackPanel
            {
                Spacing = 10,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            };

            if (hasUpgrade)
            {
                bool canUpgrade = upgradeCheck != null && upgradeCheck.CanUpgradeNow;
                Button upgradeButton = MyraSkin.CreateButton("升级", FacilityActionButtonWidth, out Label upgradeLabel);
                upgradeButton.Enabled = canUpgrade;
                upgradeLabel.TextColor = canUpgrade ? MyraSkin.TextPrimary : MyraSkin.TextSecondary;
                upgradeButton.Click += (sender, args) => this.OpenUpgradeFacilityDialog(item);
                actions.Widgets.Add(upgradeButton);
            }

            if (canRemove)
            {
                Button demolishButton = MyraSkin.CreateButton(hasUpgrade ? "拆除" : "拆除设施", FacilityActionButtonWidth, out _);
                demolishButton.Click += (sender, args) => this.ConfirmDemolish(item);
                actions.Widgets.Add(demolishButton);
            }

            this.detailActionPanel.Widgets.Add(actions);
        }

        private void OpenUpgradeFacilityDialog(FacilityItem item)
        {
            if (!this.CanOperateFacility || item == null || item.IsUnderConstruction || item.NextLevel == null || !this.architecture.CanUpgradeFacility(item.Facility))
            {
                return;
            }
            Facility facility = item.Facility;
            BuildFacilityDialog.ShowUpgrade(this.architecture, facility, nextLevel =>
            {
                if (this.CanOperateFacility && this.architecture.CanUpgradeFacility(facility))
                {
                    this.architecture.BeginToUpgradeFacility(facility, nextLevel);
                }
                this.RebuildContent(preferredFacility: facility);
            });
        }

        private void OpenBuildFacilityDialog()
        {
            if (!this.CanOperateFacility)
            {
                return;
            }
            BuildFacilityDialog.Show(this.architecture, level =>
            {
                if (!this.CanOperateFacility || !this.architecture.BuildFacilityAvail())
                {
                    this.RebuildContent();
                    return;
                }
                if (level.CanBuild(this.architecture, isUpgrade: false)
                    && this.architecture.Fund >= this.architecture.GetFacilityFundCost(level)
                    && this.architecture.FacilityPositionLeft >= level.PositionOccupied)
                {
                    this.architecture.BeginToBuildAFacility(level);
                }
                this.RebuildContent(selectBuilding: true);
            });
        }

        private void ConfirmDemolish(FacilityItem item)
        {
            if (!this.CanOperateFacility || item == null || item.IsBuilding || !this.architecture.CanRemoveFacility(item.Facility))
            {
                return;
            }
            Facility facility = item.Facility;
            ArchitectureActionConfirmDialog.ShowDemolishFacility(
                this.architecture,
                facility,
                item.DisplayName,
                () =>
                {
                    if (this.CanOperateFacility && this.architecture.Facilities.Contains(facility) && this.architecture.CanRemoveFacility(facility))
                    {
                        this.architecture.DemolishFacility(facility);
                    }
                    this.RebuildContent();
                });
        }

        private void ConfirmStopBuilding(FacilityItem item)
        {
            if (!this.CanOperateFacility || item == null || !item.IsUnderConstruction || !this.architecture.StopBuildingFacilityAvail())
            {
                return;
            }
            FacilityKindLevel targetLevel = item.IsUpgrading ? item.UpgradingLevel : item.Level;
            Facility keepSelected = item.Facility;
            ArchitectureActionConfirmDialog.ShowStopBuilding(
                this.architecture,
                item.DisplayName,
                targetLevel,
                item.IsUpgrading,
                () =>
                {
                    if (this.CanOperateFacility && this.architecture.StopBuildingFacilityAvail())
                    {
                        this.architecture.StopBuildingFacility();
                    }
                    this.RebuildContent(preferredFacility: keepSelected);
                });
        }

        internal static void ShowRushBuildConfirm(Architecture arch, Action onDone, bool standalone = false)
        {
            ArchitectureActionConfirmDialog.ShowRushBuild(arch, onDone, standalone);
        }

        internal static void ShowWartimeFeastConfirm(Architecture arch, Action onDone, bool standalone = false)
        {
            ArchitectureActionConfirmDialog.ShowWartimeFeast(arch, onDone, standalone);
        }

        internal static void ShowEmergencyRepairConfirm(Architecture arch, Action onDone, bool standalone = false)
        {
            ArchitectureActionConfirmDialog.ShowEmergencyRepair(arch, onDone, standalone);
        }

        private void BuildCityOfficeSection(VerticalStackPanel content, int contentWidth)
        {
            Architecture a = this.architecture;
            if (a.OfficeTier < 0)
            {
                content.Widgets.Add(CreateWrappedLabel("军营据点不设地方实权官。", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary, contentWidth));
                return;
            }

            bool canManage = this.CanOperateFacility && a.BelongedFaction != null && a.BelongedFaction.Leader?.BelongedCaptive == null;

            // 主官行
            string govRole = $"{a.GovernorOfficeTitle}（主官）";
            string govHolderText = a.Mayor != null
                ? $"{a.Mayor.Name}（在任{a.MayorOnDutyDays}天）"
                : (a.IsMonarchInCity ? $"{a.BelongedFaction.Leader.Name}（君主亲政）" : (a.RequiresGovernor ? "空缺（大城需主官）" : "空缺（小城可选）"));
            Color govColor = a.Mayor != null
                ? MyraSkin.TextHighlight
                : (a.IsMonarchInCity ? MyraSkin.TextFriendly : (a.IsMissingRequiredGovernor ? MyraSkin.TextHostile : MyraSkin.TextSecondary));

            content.Widgets.Add(CreateOfficeSlotRow(
                govRole,
                govHolderText,
                govColor,
                a.Mayor ?? (a.IsMonarchInCity ? a.BelongedFaction.Leader : null),
                canManage,
                canAppoint: canManage && a.GetMayorCandicates().Count > 0,
                canRecall: canManage && a.Mayor != null,
                onAppoint: () => ShowCityOfficePicker(
                    title: $"任命{a.Name}{a.GovernorOfficeTitle}",
                    subtitle: "按岗位适配度排序（主官可享内政/政务/主场与每月五维培养成长）",
                    candidates: a.GetAIMayorCandicates(),
                    onSelect: p =>
                    {
                        a.Mayor = p;
                        a.AppointMayor(p);
                        a.LastOfficeReviewDay = Session.Current.Scenario.Date.DayIndex;
                        this.RebuildContent();
                    }),
                onRecall: () =>
                {
                    a.RecallMayor();
                    this.RebuildContent();
                },
                contentWidth));

            // 固定文佐槽位
            if (a.HasCivilDeputySlot)
            {
                string cRole = $"文佐 · {a.CivilDeputyOfficeTitle}";
                string cText = a.CivilDeputy != null
                    ? $"{a.CivilDeputy.Name}（在任{a.CivilDeputyOnDutyDays}天）"
                    : "空缺（可选 · 管内政财粮）";
                Color cColor = a.CivilDeputy != null ? MyraSkin.TextFriendly : MyraSkin.TextSecondary;
                content.Widgets.Add(CreateOfficeSlotRow(
                    cRole,
                    cText,
                    cColor,
                    a.CivilDeputy,
                    canManage,
                    canAppoint: canManage && a.GetCivilDeputyCandidates().Count > 0,
                    canRecall: canManage && a.CivilDeputy != null,
                    onAppoint: () => ShowCityOfficePicker(
                        title: $"任命{a.Name}{cRole}",
                        subtitle: "固定文佐：加成内政开发、粮钱产出、减免行政开销并培养政/智/魅",
                        candidates: a.GetCivilDeputyCandidates(),
                        onSelect: p =>
                        {
                            a.AppointCivilDeputy(p);
                            this.RebuildContent();
                        }),
                    onRecall: () =>
                    {
                        a.RecallCivilDeputy();
                        this.RebuildContent();
                    },
                    contentWidth));
            }

            // 固定武佐槽位
            if (a.HasMilitaryDeputySlot)
            {
                string mRole = $"武佐 · {a.MilitaryDeputyOfficeTitle}";
                string mText = a.MilitaryDeputy != null
                    ? $"{a.MilitaryDeputy.Name}（在任{a.MilitaryDeputyOnDutyDays}天）"
                    : "空缺（可选 · 管练兵城防）";
                Color mColor = a.MilitaryDeputy != null ? MyraSkin.TextFriendly : MyraSkin.TextSecondary;
                content.Widgets.Add(CreateOfficeSlotRow(
                    mRole,
                    mText,
                    mColor,
                    a.MilitaryDeputy,
                    canManage,
                    canAppoint: canManage && a.GetMilitaryDeputyCandidates().Count > 0,
                    canRecall: canManage && a.MilitaryDeputy != null,
                    onAppoint: () => ShowCityOfficePicker(
                        title: $"任命{a.Name}{mRole}",
                        subtitle: "固定武佐：加成练兵速度、城防修筑、主场守城光环并培养统/武",
                        candidates: a.GetMilitaryDeputyCandidates(),
                        onSelect: p =>
                        {
                            a.AppointMilitaryDeputy(p);
                            this.RebuildContent();
                        }),
                    onRecall: () =>
                    {
                        a.RecallMilitaryDeputy();
                        this.RebuildContent();
                    },
                    contentWidth));
            }

            // 官制与州郡掌控状态说明
            Color statusColor = a.IsMissingRequiredGovernor ? MyraSkin.TextHostile : MyraSkin.TextSecondary;
            content.Widgets.Add(CreateWrappedLabel(a.GetOfficeStatusSummary(), MyraSkin.FontSizeCaption, statusColor, contentWidth));

            if (a.BelongedFaction != null && a.LocationState != null)
            {
                a.GetStateControlInfo(a.BelongedFaction, out int stOwned, out int stTotal, out float stCtrl);
                if (stTotal > 0)
                {
                    int stEffPct = (int)Math.Round(stCtrl * 100);
                    string stLine = stOwned >= stTotal
                        ? $"{a.LocationState.Name}掌控：{stOwned} / {stTotal}城（全州一统，州治与州牧光环100%生效）"
                        : $"{a.LocationState.Name}掌控：{stOwned} / {stTotal}城（分裂折扣，州加成仅生效{stEffPct}%；平定全州解锁100%）";
                    a.GetCommanderyControlInfo(a.BelongedFaction, out string cmdName, out int cmdOwned, out int cmdTotal, out float cmdCtrl);
                    if (cmdTotal >= 2)
                    {
                        stLine += $"；{cmdName}{cmdOwned} / {cmdTotal}城" + (cmdOwned >= cmdTotal ? "（全郡协治满效）" : $"（协治{(int)Math.Round(cmdCtrl * 100)}%）");
                    }
                    content.Widgets.Add(CreateWrappedLabel(stLine, MyraSkin.FontSizeCaption, stOwned >= stTotal ? MyraSkin.TextFriendly : MyraSkin.TextSecondary, contentWidth));
                }
            }

            // 玩家一键减负工具条
            if (canManage && a.BelongedFaction != null)
            {
                var actionRow = new HorizontalStackPanel
                {
                    Spacing = 10,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Button fillAllBtn = MyraSkin.CreateButton("一键补任大城主官", 148, out Label fillLbl);
                fillLbl.TextColor = MyraSkin.TextHighlight;
                fillAllBtn.Click += (sender, args) =>
                {
                    a.BelongedFaction.AutoFillVacantLargeCityGovernors();
                    this.RebuildContent();
                };
                actionRow.Widgets.Add(fillAllBtn);

                bool autoOn = a.BelongedFaction.AutoAppointCityOffices;
                Button autoBtn = MyraSkin.CreateButton(autoOn ? "自动补任大城：开" : "自动补任大城：关", 148, out Label autoLbl);
                autoLbl.TextColor = autoOn ? MyraSkin.TextFriendly : MyraSkin.TextSecondary;
                autoBtn.Click += (sender, args) =>
                {
                    a.BelongedFaction.AutoAppointCityOffices = !a.BelongedFaction.AutoAppointCityOffices;
                    if (a.BelongedFaction.AutoAppointCityOffices)
                    {
                        a.BelongedFaction.AutoFillVacantLargeCityGovernors();
                    }
                    this.RebuildContent();
                };
                actionRow.Widgets.Add(autoBtn);
                content.Widgets.Add(actionRow);
            }
        }

        private Widget CreateOfficeSlotRow(
            string roleTitle,
            string holderText,
            Color holderColor,
            Person incumbent,
            bool showButtons,
            bool canAppoint,
            bool canRecall,
            Action onAppoint,
            Action onRecall,
            int width)
        {
            var row = new Panel
            {
                Width = width,
                Height = 36,
                Padding = new Thickness(10, 4, 10, 4),
                Background = new SolidBrush(MyraSkin.ListRowColor)
            };

            var left = new HorizontalStackPanel
            {
                Spacing = 12,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Left
            };
            Label roleLbl = CreateLabel(roleTitle, MyraSkin.FontSizeCaption, MyraSkin.TextTitle, HorizontalAlignment.Left);
            roleLbl.Width = 144;
            roleLbl.VerticalAlignment = VerticalAlignment.Center;
            left.Widgets.Add(roleLbl);

            Label holderLbl = CreateLabel(incumbent != null ? holderText + " ›" : holderText, MyraSkin.FontSizeCaption, holderColor, HorizontalAlignment.Left);
            holderLbl.VerticalAlignment = VerticalAlignment.Center;
            if (incumbent != null)
            {
                holderLbl.TouchUp += (s, e) =>
                {
                    if (this.dragDistance <= DragThreshold)
                    {
                        PersonDetailDialog.Show(incumbent, false);
                    }
                };
            }
            left.Widgets.Add(holderLbl);
            row.Widgets.Add(left);

            if (showButtons)
            {
                var right = new HorizontalStackPanel
                {
                    Spacing = 6,
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Right
                };
                Button appBtn = MyraSkin.CreateButton(incumbent != null ? "更换" : "任命", 64, out Label appLbl);
                appBtn.Enabled = canAppoint;
                appLbl.TextColor = canAppoint ? MyraSkin.TextHighlight : MyraSkin.TextSecondary;
                appBtn.Click += (s, e) => onAppoint?.Invoke();
                right.Widgets.Add(appBtn);

                if (canRecall)
                {
                    Button recBtn = MyraSkin.CreateButton("罢免", 64, out Label recLbl);
                    recLbl.TextColor = MyraSkin.TextWarning;
                    recBtn.Click += (s, e) => onRecall?.Invoke();
                    right.Widgets.Add(recBtn);
                }
                row.Widgets.Add(right);
            }

            return row;
        }

        private static void ShowCityOfficePicker(string title, string subtitle, List<Person> candidates, Action<Person> onSelect)
        {
            if (candidates == null || candidates.Count == 0) return;

            bool closed = false;
            Action<Action> closeWith = afterClose =>
            {
                if (closed) return;
                closed = true;
                MyraUI.Close(() => afterClose?.Invoke());
            };

            const int dialogWidth = 620;
            const int innerWidth = dialogWidth - 48;

            var dialog = new VerticalStackPanel
            {
                Width = dialogWidth,
                Padding = new Thickness(24, 12, 24, 20),
                Spacing = 10,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Background = MyraSkin.PanelBackground
            };

            dialog.Widgets.Add(CreateLabel(title, MyraSkin.FontSizeHeading, MyraSkin.TextTitle, HorizontalAlignment.Center));
            dialog.Widgets.Add(CreateWrappedLabel(subtitle, MyraSkin.FontSizeCaption, MyraSkin.TextSecondary, innerWidth));

            var listStack = new VerticalStackPanel
            {
                Spacing = 6,
                Width = innerWidth - 16
            };

            foreach (var p in candidates)
            {
                Person captured = p;
                var itemPanel = new Panel
                {
                    Width = innerWidth - 16,
                    Height = 40,
                    Padding = new Thickness(10, 4, 10, 4),
                    Background = new SolidBrush(MyraSkin.ListRowColor)
                };

                int rankLv = Architecture.GetPersonOfficialRankLevel(captured);
                string rankText = rankLv > 0 ? $"{rankLv}阶" : "白身";
                string localNow = string.IsNullOrEmpty(captured.LocalOfficeTitle) ? "" : $" [{captured.LocalOfficeTitle}]";
                string info = $"{captured.Name}（{rankText}{localNow}）  政{captured.Politics} 智{captured.Intelligence} 魅{captured.Glamour} 统{captured.Command} 武{captured.Strength}";

                Label infoLbl = CreateLabel(info, MyraSkin.FontSizeCaption, MyraSkin.TextPrimary, HorizontalAlignment.Left);
                infoLbl.VerticalAlignment = VerticalAlignment.Center;
                itemPanel.Widgets.Add(infoLbl);

                Button pickBtn = MyraSkin.CreateButton("任用", 62, out Label pickLbl);
                pickLbl.TextColor = MyraSkin.TextHighlight;
                pickBtn.HorizontalAlignment = HorizontalAlignment.Right;
                pickBtn.VerticalAlignment = VerticalAlignment.Center;
                pickBtn.Click += (s, e) => closeWith(() => onSelect?.Invoke(captured));
                itemPanel.Widgets.Add(pickBtn);

                listStack.Widgets.Add(itemPanel);
            }

            var scroll = new ScrollViewer
            {
                Width = innerWidth,
                Height = Math.Min(360, Math.Max(140, candidates.Count * 46 + 8)),
                ShowHorizontalScrollBar = false,
                Content = listStack
            };
            dialog.Widgets.Add(scroll);

            Button cancelBtn = MyraSkin.CreateButton("取消", 120, out _);
            cancelBtn.HorizontalAlignment = HorizontalAlignment.Center;
            cancelBtn.Click += (s, e) => closeWith(null);
            dialog.Widgets.Add(cancelBtn);

            var overlay = new Panel
            {
                Background = new SolidBrush(new Color(0, 0, 0, 145))
            };
            overlay.Widgets.Add(dialog);
            MyraUI.Show(overlay, () => closeWith(null));
        }

        private static Widget CreateTagFlow(IReadOnlyList<string> tags, int maxWidth)
        {
            const int spacing = 6;
            var flow = new VerticalStackPanel
            {
                Spacing = spacing,
                Width = maxWidth
            };
            HorizontalStackPanel row = null;
            int usedWidth = 0;
            foreach (string tag in tags)
            {
                Widget chip = CreateSpecializationTag(tag);
                int chipWidth = chip.Measure(new Point(maxWidth, int.MaxValue)).X;
                if (row == null || (usedWidth > 0 && usedWidth + spacing + chipWidth > maxWidth))
                {
                    row = new HorizontalStackPanel
                    {
                        Spacing = spacing
                    };
                    flow.Widgets.Add(row);
                    usedWidth = 0;
                }
                row.Widgets.Add(chip);
                usedWidth += (usedWidth > 0 ? spacing : 0) + chipWidth;
            }
            return flow;
        }

        // 无边框深青灰底块 + 左侧 2px 细语义色条 + 克制金字，与整页古风深青基调及右侧筛选按钮保持一致
        private static Widget CreateSpecializationTag(string tag)
        {
            const int chipHeight = 24;
            Color accentColor = GetSpecializationAccentColor(tag);
            Color textColor = tag == "名城大都"
                ? MyraSkin.TextHighlight
                : (tag == "普通县城" || tag == "边陲县城" ? MyraSkin.TextSecondary : MyraSkin.TextTitle);

            var chip = new HorizontalStackPanel
            {
                Height = chipHeight,
                Background = new SolidBrush(MyraSkin.ListRowColor)
            };
            chip.Widgets.Add(new Panel
            {
                Width = 2,
                Height = chipHeight,
                Background = new SolidBrush(accentColor * 0.85f)
            });
            var textHolder = new Panel
            {
                Height = chipHeight,
                Padding = new Thickness(8, 0, 10, 0)
            };
            Label label = CreateLabel(tag, MyraSkin.FontSizeCaption, textColor, HorizontalAlignment.Left);
            label.VerticalAlignment = VerticalAlignment.Center;
            textHolder.Widgets.Add(label);
            chip.Widgets.Add(textHolder);
            return chip;
        }

        private static Color GetSpecializationAccentColor(string tag)
        {
            switch (tag)
            {
                case "名城大都":
                    return MyraSkin.TextHighlight;
                case "商贸重镇":
                    return MyraSkin.TextWarning;
                case "粮仓重镇":
                    return MyraSkin.TextFriendly;
                case "军工重镇":
                    return MyraSkin.TextHostile;
                case "学术重镇":
                    return MyraWidgets.SkillNameColor;
                case "边防要塞":
                    return MyraSkin.TextTitle;
                default:
                    return LineColor;
            }
        }

        internal static string GetTypeName(FacilityType type)
        {
            switch (type)
            {
                case FacilityType.Special:
                    return "专用";
                case FacilityType.Military:
                    return "军事";
                default:
                    return "内政";
            }
        }

        // 设施图按种类ID取，没有图时用一块写着名字的底色占位
        private static Widget CreateFacilityPicture(FacilityItem item, int width, int height)
        {
            string picture = FacilityPicturePath + item.Level.KindId + ".png";
            if (Platform.Current.FileExists(picture))
            {
                return new Image
                {
                    Renderable = new TextureImage(picture, width, height, premultiply: true),
                    Width = width,
                    Height = height,
                    HorizontalAlignment = HorizontalAlignment.Center
                };
            }
            return CreatePlaceholder(width, height, item.Level.Name, MyraSkin.FontSizeCaption);
        }

        private static Widget CreatePlaceholder(int width, int height, string text, int fontSize)
        {
            var placeholder = new Panel
            {
                Width = width,
                Height = height,
                HorizontalAlignment = HorizontalAlignment.Center,
                Background = new SolidBrush(new Color(50, 66, 76))
            };
            Label label = CreateLabel(text, fontSize, MyraSkin.TextSecondary);
            label.VerticalAlignment = VerticalAlignment.Center;
            placeholder.Widgets.Add(label);
            return placeholder;
        }

        private static VerticalStackPanel CreatePanel(int width, string title)
        {
            var panel = new VerticalStackPanel
            {
                Width = width,
                Spacing = 6,
                Padding = new Thickness(PanelPadding, PanelTitleTop, PanelPadding, PanelPadding),
                Background = MyraSkin.PanelBackground
            };
            panel.Widgets.Add(new Panel
            {
                Height = PanelTitleHeight,
                Widgets =
                {
                    CreateLabel(title, MyraSkin.FontSizePrimary, MyraSkin.TextTitle, HorizontalAlignment.Left)
                }
            });
            return panel;
        }

        private static Widget CreateValueRow(string title, string value, int labelWidth)
        {
            var row = new HorizontalStackPanel
            {
                Height = RowHeight
            };
            Label label = CreateLabel(title, 16, MyraSkin.TextSecondary, HorizontalAlignment.Left);
            label.Width = labelWidth;
            row.Widgets.Add(label);
            row.Widgets.Add(CreateLabel(value, 16, MyraSkin.TextHighlight, HorizontalAlignment.Left));
            return row;
        }

        private static Widget CreateDetailRow(string title, string value, Color? valueColor = null)
        {
            var row = new HorizontalStackPanel
            {
                Spacing = 8
            };
            row.Widgets.Add(CreateLabel(title, MyraSkin.FontSizeBody, MyraSkin.TextSecondary, HorizontalAlignment.Left));
            row.Widgets.Add(CreateLabel(value, MyraSkin.FontSizeBody, valueColor ?? MyraSkin.TextPrimary, HorizontalAlignment.Left));
            return row;
        }

        // 一对“名称 数值”挤在一起，用在空间紧的地方
        private static Widget CreatePair(string title, string value, int fontSize = MyraSkin.FontSizeBody)
        {
            var pair = new HorizontalStackPanel
            {
                Spacing = 4
            };
            pair.Widgets.Add(CreateLabel(title, fontSize, MyraSkin.TextSecondary, HorizontalAlignment.Left));
            pair.Widgets.Add(CreateLabel(value, fontSize, MyraSkin.TextPrimary, HorizontalAlignment.Left));
            return pair;
        }

        private static Widget CreateBarRow(string title, int value, int max, bool warnLow)
        {
            var row = new HorizontalStackPanel
            {
                Height = RowHeight
            };
            Label label = CreateLabel(title, 16, MyraSkin.TextSecondary, HorizontalAlignment.Left);
            label.Width = BarLabelWidth;
            row.Widgets.Add(label);
            int barWidth = LeftColumnWidth - 2 * PanelPadding - BarLabelWidth - BarValueWidth - BarValueGap;
            Widget bar = CreateBar(barWidth, BarHeight, value, max, GetBarColor(value, max, warnLow));
            bar.VerticalAlignment = VerticalAlignment.Center;
            row.Widgets.Add(bar);
            Color valueColor = (max > 0 && value > max) ? MyraSkin.TextWarning : MyraSkin.TextPrimary;
            Label text = CreateLabel(value + " / " + max, MyraSkin.FontSizeCaption, valueColor, HorizontalAlignment.Left);
            text.Width = BarValueWidth;
            text.Margin = new Thickness(BarValueGap, 0, 0, 0);
            row.Widgets.Add(text);
            return row;
        }

        private static Widget CreateBar(int width, int height, int value, int max, Color color)
        {
            var bar = new Panel
            {
                Width = width,
                Height = height,
                HorizontalAlignment = HorizontalAlignment.Center,
                Background = new SolidBrush(BarBackColor)
            };
            int filled = max <= 0 ? 0 : (int)Math.Round((double)width * MathHelper.Clamp(value, 0, max) / max);
            if (filled > 0)
            {
                bar.Widgets.Add(new Panel
                {
                    Width = filled,
                    Height = height,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Background = new SolidBrush(color)
                });
            }
            return bar;
        }

        // 进度条颜色：七成以上青绿，不足七成蓝色。
        // warnLow为true时不足三成用赭红提醒，用在统治、耐久这类低了有危险的数值；
        // 农业、商业、技术、民心低只是还没开发，不用红色，与旧界面的分组一致
        private static Color GetBarColor(int value, int max, bool warnLow = true)
        {
            double rate = max <= 0 ? 0 : (double)value / max;
            if (warnLow && rate < 0.3)
            {
                return MyraSkin.TextHostile;
            }
            if (rate < 0.7)
            {
                return BarBlueColor;
            }
            return MyraSkin.TextFriendly;
        }

        private static Label CreateLabel(string text, int fontSize, Color color, HorizontalAlignment alignment = HorizontalAlignment.Center)
        {
            return new Label
            {
                Text = text,
                Font = TextManager.GetFont(fontSize),
                TextColor = color,
                HorizontalAlignment = alignment
            };
        }

        private static Label CreateWrappedLabel(string text, int fontSize, Color color, int width)
        {
            return new Label
            {
                Text = text,
                Font = TextManager.GetFont(fontSize),
                TextColor = color,
                Wrap = true,
                Width = width
            };
        }

        // 按住列表上下拖动来滑动，触屏上没有滚轮，主要靠这个
        private void Desktop_TouchDown(object sender, MyraEventArgs args)
        {
            this.dragDistance = 0;
            this.dragLastY = null;
            this.dragViewer = null;
            Point? position = MyraUI.Desktop.TouchPosition;
            if (!position.HasValue || !MyraUI.IsTop(this.root))
            {
                return;
            }
            this.popover?.HideIfOutside(position.Value);
            foreach (ScrollViewer viewer in this.dragViewers)
            {
                if (MyraWidgets.IsShown(viewer) && viewer.ContainsGlobalPoint(position.Value))
                {
                    this.dragViewer = viewer;
                    this.dragLastY = position.Value.Y;
                    break;
                }
            }
        }

        private void Desktop_TouchMoved(object sender, MyraEventArgs args)
        {
            Point? position = MyraUI.Desktop.TouchPosition;
            if (!this.dragLastY.HasValue || !position.HasValue || this.dragViewer == null)
            {
                return;
            }
            int delta = position.Value.Y - this.dragLastY.Value;
            this.dragLastY = position.Value.Y;
            this.dragDistance += Math.Abs(delta);
            if (this.dragDistance > DragThreshold)
            {
                this.popover?.Hide();
                Point scroll = this.dragViewer.ScrollPosition;
                scroll.Y = MathHelper.Clamp(scroll.Y - delta, 0, this.dragViewer.ScrollMaximum.Y);
                this.dragViewer.ScrollPosition = scroll;
            }
        }

        private void Desktop_TouchUp(object sender, MyraEventArgs args)
        {
            this.dragLastY = null;
            this.dragViewer = null;
        }

        // 右侧多页签的一项
        private class Tab
        {
            public readonly string Title;
            public readonly Widget Page;
            public Label Label;
            public Panel Line;

            public Tab(string title, Widget page)
            {
                this.Title = title;
                this.Page = page;
            }
        }

        // 一张设施卡片对应的数据：已建好的设施（可能正在升级），或者正在新建的设施（Facility为null）
        private class FacilityItem
        {
            public readonly Facility Facility;
            public readonly FacilityKindLevel Level;
            public readonly FacilityKindLevel UpgradingLevel;
            public readonly FacilityKindLevel NextLevel;
            public readonly FacilityType Type;
            public readonly string DisplayName;
            public readonly string DetailTitle;
            public readonly bool IsDisabled;
            public Button Card;

            private readonly int buildingDaysLeft;

            public FacilityItem(Facility facility, FacilityKindLevel level, FacilityKindLevel upgradingLevel, int buildingDaysLeft, bool isDisabled)
            {
                this.Facility = facility;
                this.Level = level;
                this.UpgradingLevel = upgradingLevel;
                this.NextLevel = facility?.NextLevel;
                this.buildingDaysLeft = buildingDaysLeft;
                this.IsDisabled = isDisabled;
                var kinds = Session.Current.Scenario.GameCommonData.AllFacilityKinds;
                this.Type = kinds.TryGetValue(level.KindId, out FacilityKind kind) ? kind.Type : FacilityType.General;
                var grouped = Session.Current.Scenario.GameCommonData.GroupedFacilityKindLevels;
                bool hasLevels = grouped.TryGetValue(level.KindId, out var levels) && levels.Count > 1;
                bool hasDistinctLevelNames = hasLevels && levels.Select(x => x.Name).Distinct().Count() > 1;
                if (hasLevels)
                {
                    this.DisplayName = hasDistinctLevelNames ? level.Name : $"{level.Name} Lv{level.Level}";
                    this.DetailTitle = $"{level.Name}（Lv{level.Level}）";
                }
                else
                {
                    this.DisplayName = level.Name;
                    this.DetailTitle = level.Name;
                }
            }

            public bool IsBuilding => this.Facility == null;

            public bool IsUpgrading => this.Facility != null && this.UpgradingLevel != null;

            public bool IsUnderConstruction => this.IsBuilding || this.IsUpgrading;

            // 建造/升级中的是已过的工期，建好的是耐久
            public int BarValue => this.IsBuilding
                ? Math.Max(0, this.Level.Days - this.buildingDaysLeft)
                : this.IsUpgrading
                    ? Math.Max(0, this.UpgradingLevel.Days - this.buildingDaysLeft)
                    : this.Facility.Endurance;

            public int BarMax => this.IsBuilding
                ? this.Level.Days
                : this.IsUpgrading
                    ? this.UpgradingLevel.Days
                    : this.Facility.EnduranceCeiling;
        }

        // 按需加载的图片。材质可能被游戏的缓存清理掉，所以每次画之前检查一下，失效了就重新取
        internal class TextureImage : IImage
        {
            private readonly string name;
            // 只画图片的这一块，null时画整张
            private readonly Rectangle? source;
            private Texture2D texture;
            // 材质相对原图的倍数，取到@2x高清图时是2
            private float density = 1f;
            // null时用Myra默认的取最近像素；圆形等平滑图标缩放时要用线性插值，否则边缘有锯齿
            private readonly TextureFiltering? filtering;
            // 游戏按预乘透明度混合，读进来的PNG却没有预乘。半透明边缘多的图（例如设施图）直接画，边上会有一圈杂色，
            // 要先预乘一份再画。预乘的是副本，缓存里的原图不动
            private readonly bool premultiply;

            // 预乘过的副本，按原图对应，同一张图只算一次
            private static readonly ConditionalWeakTable<Texture2D, Texture2D> Premultiplied = new ConditionalWeakTable<Texture2D, Texture2D>();

            public TextureImage(string name, int width, int height, Rectangle? source = null, TextureFiltering? filtering = null, bool premultiply = false)
            {
                this.name = name;
                this.source = source;
                this.filtering = filtering;
                this.premultiply = premultiply;
                this.Size = new Point(width, height);
            }

            public Point Size { get; }

            public void Draw(RenderContext context, Rectangle dest, Color color)
            {
                if (this.texture == null || this.texture.IsDisposed)
                {
                    this.texture = CacheManager.LoadTextureForDraw(this.name, out this.density);
                }
                if (this.texture == null)
                {
                    return;
                }
                Texture2D drawn = this.premultiply ? Premultiplied.GetValue(this.texture, CreatePremultiplied) : this.texture;
                context.Draw(drawn, dest, CacheManager.ScaleSource(this.source, this.density), color, 0f, 0f, this.filtering);
            }

            private static Texture2D CreatePremultiplied(Texture2D texture)
            {
                var data = new Color[texture.Width * texture.Height];
                texture.GetData(data);
                for (int i = 0; i < data.Length; i++)
                {
                    Color c = data[i];
                    data[i] = Color.FromNonPremultiplied(c.R, c.G, c.B, c.A);
                }
                var copy = new Texture2D(texture.GraphicsDevice, texture.Width, texture.Height);
                copy.SetData(data);
                return copy;
            }
        }
    }
}
