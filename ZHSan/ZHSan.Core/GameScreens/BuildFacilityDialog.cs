using FontStashSharp;
using FontStashSharp.RichText;
using GameEnums;
using GameGlobal;
using GameManager;
using GameObjects;
using GameObjects.ArchitectureDetail;
using GameObjects.Conditions;
using Microsoft.Xna.Framework;
using Myra.Events;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using Platforms;
using System;
using System.Collections.Generic;
using System.Linq;
using static GameManager.MyraWidgets;

namespace WorldOfTheThreeKingdoms.GameScreens
{
    /// <summary>
    /// 新建设施弹窗：从建筑详情的设施页打开，同时展示可建与不可建的设施。
    /// 顶栏显示城池当前资源，左侧可按类别筛选并切换“仅看可建”，右侧显示消耗、上限、逐条建造条件与效果。
    /// </summary>
    internal class BuildFacilityDialog
    {
        private const int ScreenMarginX = 40;
        private const int ScreenMarginY = 30;
        private const int MinDialogWidth = 900;
        private const int MaxDialogWidth = 1040;
        private const int MinDialogHeight = 540;
        private const int MaxDialogHeight = 640;

        private const int DialogPadding = 28;
        private const int DialogPaddingTop = 7;
        private const int SectionSpacing = 10;
        private const int PanelPadding = 14;
        private const int PanelTitleTop = 12;
        private const int PanelTitleHeight = 28;
        private const int TitleRowHeight = 34;
        private const int ResourceBarHeight = 34;

        private const int DetailPanelWidth = 340;
        private const int ScrollBarWidth = 18;
        private const int FilterButtonWidth = 48;
        private const int FilterButtonHeight = 26;
        private const int OnlyBuildableWidth = 96;
        private const int RowHeight = 58;
        private const int RowSpacing = 4;
        private const int ThumbWidth = 64;
        private const int ThumbHeight = ThumbWidth * 91 / 165;
        private const int StatusColumnWidth = 94;

        private const int DetailPictureWidth = 110;
        private const int DetailPictureHeight = DetailPictureWidth * 91 / 165;
        private const int CostCardHeight = 50;
        private const int CostCardSpacing = 4;
        private const int StatRowHeight = 28;
        private const int ActionAreaHeight = 82;
        private const int ActionButtonWidth = 110;
        private const int DragThreshold = 6;
        private const int NoLimit = 9999;

        private static readonly Color DividerColor = new Color(58, 76, 86);
        private static readonly Color FilterColor = MyraSkin.ListRowColor;
        private static readonly Color FilterSelectedColor = MyraSkin.ListRowSelectedColor;
        private static readonly Color FilterOverColor = new Color(21, 117, 2);
        private static readonly Color UnbuildableRowColor = new Color(21, 31, 38);
        private static readonly Color UnbuildableRowOverColor = new Color(34, 49, 58);

        private readonly Architecture architecture;
        private readonly Action<FacilityKindLevel> onBuild;
        private readonly int availableTechniquePoint;
        private readonly FacilityKindLevel buildingLevel;
        private readonly List<Candidate> candidates = new List<Candidate>();
        private readonly List<Button> filterButtons = new List<Button>();
        private readonly List<ScrollViewer> dragViewers = new List<ScrollViewer>();

        private readonly int dialogWidth;
        private readonly int dialogHeight;
        private readonly int contentWidth;
        private readonly int bodyHeight;
        private readonly int listPanelWidth;
        private readonly int listInnerWidth;
        private readonly int detailInnerWidth;

        private FacilityType? filter;
        private bool onlyBuildable;
        private Candidate selected;

        private Button onlyBuildableButton;
        private Label onlyBuildableLabel;
        private Label listCountLabel;
        private VerticalStackPanel rowsPanel;
        private ScrollViewer rowsViewer;
        private VerticalStackPanel detailPanel;
        private ScrollViewer detailViewer;
        private Label actionHintLabel;
        private Button buildButton;
        private Label buildButtonLabel;

        private Widget root;
        private ScrollViewer dragViewer;
        private int? dragLastY;
        private int dragDistance;

        private BuildFacilityDialog(Architecture architecture, Action<FacilityKindLevel> onBuild)
        {
            this.architecture = architecture;
            this.onBuild = onBuild;

            Faction faction = architecture.BelongedFaction;
            this.availableTechniquePoint = faction != null
                ? faction.TechniquePoint + faction.TechniquePointForFacility + faction.TechniquePointForTechnique
                : 0;
            Session.Current.Scenario.GameCommonData.AllFacilityKindLevels.TryGetValue(architecture.BuildingFacility, out this.buildingLevel);

            Point size = MyraUI.LayoutSize;
            this.dialogWidth = MathHelper.Clamp(size.X - 2 * ScreenMarginX, MinDialogWidth, MaxDialogWidth);
            this.dialogHeight = MathHelper.Clamp(size.Y - 2 * ScreenMarginY, MinDialogHeight, MaxDialogHeight);
            this.contentWidth = this.dialogWidth - 2 * DialogPadding;
            this.bodyHeight = this.dialogHeight - DialogPaddingTop - DialogPadding - TitleRowHeight - ResourceBarHeight - 2 * SectionSpacing;
            this.listPanelWidth = this.contentWidth - DetailPanelWidth - SectionSpacing;
            this.listInnerWidth = this.listPanelWidth - 2 * PanelPadding;
            this.detailInnerWidth = DetailPanelWidth - 2 * PanelPadding;

            this.LoadCandidates();
        }

        public static void Show(Architecture architecture, Action<FacilityKindLevel> onBuild)
        {
            if (architecture == null)
            {
                return;
            }
            var dialog = new BuildFacilityDialog(architecture, onBuild);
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
            MyraUI.Close();
        }

        private void LoadCandidates()
        {
            var common = Session.Current.Scenario.GameCommonData;
            Faction faction = this.architecture.BelongedFaction;
            bool isBuildingOther = this.architecture.BuildingFacility >= 0;

            foreach (var entry in common.GroupedFacilityKindLevels.OrderBy(x => x.Key))
            {
                FacilityKindLevel level = entry.Value.FirstOrDefault();
                if (level == null)
                {
                    continue;
                }
                // 与 Architecture.GetBuildableFacilities 一致：未启用后宫时不展示纯后宫设施
                if (faction != null && !faction.hougongValid && level.ConcubineCapacity > 0 && level.Influences.Count == 0)
                {
                    continue;
                }

                common.AllFacilityKinds.TryGetValue(level.KindId, out FacilityKind kind);
                FacilityType type = kind?.Type ?? FacilityType.General;
                bool hasLevels = entry.Value.Count > 1;
                string displayName = hasLevels ? level.Name + " Lv" + level.Level : level.Name;

                int archCount = this.architecture.GetFacilityKindCount(level.KindId);
                int factionCount = faction?.GetFacilityKindCount(level.KindId) ?? 0;

                int fundCost = this.architecture.GetFacilityFundCost(level);
                int pointCost = this.architecture.GetFacilityPointCost(level);

                bool noSpaceTotal = level.PositionOccupied > 0 && this.architecture.FacilityPositionCount == 0;
                bool populationBlocked = kind != null && kind.PopulationRelated && !this.architecture.Kind.HasPopulation;
                bool archLimitReached = level.ArchitectureLimit < NoLimit && level.ArchitectureLimit <= archCount;
                bool factionLimitReached = level.FactionLimit < NoLimit && level.FactionLimit <= factionCount;
                bool spaceInsufficient = !noSpaceTotal && this.architecture.FacilityPositionLeft < level.PositionOccupied;
                bool techInsufficient = this.architecture.Technology < level.TechnologyNeeded;
                bool fundInsufficient = this.architecture.Fund < fundCost;
                bool pointInsufficient = this.availableTechniquePoint < pointCost;
                bool conditionsFailed = !Condition.CheckConditionList(level.Conditions, this.architecture);

                var blockers = new List<string>();
                string shortReason = null;

                void AddBlocker(string shortText, string detailText)
                {
                    blockers.Add(detailText);
                    if (shortReason == null)
                    {
                        shortReason = shortText;
                    }
                }

                if (populationBlocked)
                {
                    AddBlocker("无人口", "本城无人口，不可建人口相关设施");
                }
                if (noSpaceTotal)
                {
                    AddBlocker("无空间", "本城无设施空间");
                }
                if (archLimitReached)
                {
                    AddBlocker("本城上限", $"已达本城数量上限（{archCount} / {level.ArchitectureLimit}）");
                }
                if (factionLimitReached)
                {
                    AddBlocker("势力上限", $"已达势力数量上限（{factionCount} / {level.FactionLimit}）");
                }
                if (conditionsFailed)
                {
                    var failed = SummarizeFailedConditions(level.Conditions, this.architecture);
                    AddBlocker("条件未满", failed.Count > 0 ? string.Join("；", failed) : "建造条件未满足");
                }
                if (spaceInsufficient)
                {
                    AddBlocker("空间不足", $"空间不足（余{this.architecture.FacilityPositionLeft} / 需{level.PositionOccupied}）");
                }
                if (techInsufficient)
                {
                    AddBlocker("技术不足", $"技术不足（{this.architecture.Technology} / {level.TechnologyNeeded}）");
                }
                if (pointInsufficient)
                {
                    AddBlocker("技巧不足", $"技巧不足（{this.availableTechniquePoint} / {pointCost}）");
                }
                if (fundInsufficient)
                {
                    AddBlocker("资金不足", $"资金不足（{this.architecture.Fund:#,0} / {fundCost:#,0}）");
                }
                if (isBuildingOther)
                {
                    string buildingName = this.buildingLevel != null ? this.buildingLevel.Name : "设施";
                    if (this.architecture.IsUpgradingFacility)
                    {
                        AddBlocker("升级中", $"正在升级「{buildingName}」");
                    }
                    else
                    {
                        AddBlocker("建造中", $"正在建造「{buildingName}」");
                    }
                }

                // 严格以游戏底层方法为准，确保不会绕过任何建造校验
                bool meetsFacilityRules = level.CanBuild(this.architecture, isUpgrade: false)
                    && this.architecture.Fund >= fundCost
                    && this.architecture.FacilityPositionLeft >= level.PositionOccupied;
                bool canBuildNow = !isBuildingOther && meetsFacilityRules;
                if (!canBuildNow && blockers.Count == 0)
                {
                    AddBlocker("不可建", "当前不满足建造条件");
                }

                int actualDays = this.architecture.GetFacilityDays(level) * Session.Parameters.DayInTurn;

                this.candidates.Add(new Candidate
                {
                    Level = level,
                    Type = type,
                    DisplayName = displayName,
                    ArchCount = archCount,
                    FactionCount = factionCount,
                    ActualDaysText = actualDays,
                    MeetsFacilityRules = meetsFacilityRules,
                    CanBuildNow = canBuildNow,
                    SpaceInsufficient = noSpaceTotal || spaceInsufficient,
                    TechInsufficient = techInsufficient,
                    PointInsufficient = pointInsufficient,
                    FundInsufficient = fundInsufficient,
                    ArchLimitReached = archLimitReached,
                    FactionLimitReached = factionLimitReached,
                    Blockers = blockers,
                    ShortReason = shortReason
                });
            }

            // 排序：可建的排前面，其次是仅受“正在建造其他设施”阻挡的，再次按不可建原因数量与种类ID排序
            this.candidates.Sort((a, b) =>
            {
                int rankA = a.CanBuildNow ? 0 : a.MeetsFacilityRules ? 1 : 2;
                int rankB = b.CanBuildNow ? 0 : b.MeetsFacilityRules ? 1 : 2;
                int cmp = rankA.CompareTo(rankB);
                if (cmp != 0) return cmp;
                if (rankA == 2)
                {
                    cmp = a.Blockers.Count.CompareTo(b.Blockers.Count);
                    if (cmp != 0) return cmp;
                }
                return a.Level.KindId.CompareTo(b.Level.KindId);
            });
        }

        private Widget Build()
        {
            var dialog = new VerticalStackPanel
            {
                Width = this.dialogWidth,
                Spacing = SectionSpacing,
                Padding = new Thickness(DialogPadding, DialogPaddingTop, DialogPadding, DialogPadding),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Background = MyraSkin.PanelBackground
            };

            dialog.Widgets.Add(this.BuildTitle());
            dialog.Widgets.Add(this.BuildResourceBar());

            var body = new HorizontalStackPanel
            {
                Spacing = SectionSpacing
            };
            body.Widgets.Add(this.BuildListPanel());
            body.Widgets.Add(this.BuildDetailPanel());
            dialog.Widgets.Add(body);

            this.RefreshList();

            var mask = new Panel
            {
                Background = new SolidBrush(new Color(0, 0, 0, 150))
            };
            mask.Widgets.Add(dialog);
            return mask;
        }

        private Widget BuildTitle()
        {
            var row = new Panel
            {
                Height = TitleRowHeight
            };
            var title = new HorizontalStackPanel
            {
                Spacing = 12,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            title.Widgets.Add(CreateCenterLabel("新建设施", MyraSkin.FontSizeTitle, MyraSkin.TextTitle));
            Label sub = CreateCenterLabel(this.architecture.Name, MyraSkin.FontSizeBody, MyraSkin.TextSecondary);
            sub.VerticalAlignment = VerticalAlignment.Bottom;
            title.Widgets.Add(sub);
            if (this.buildingLevel != null)
            {
                string tagPrefix = this.architecture.IsUpgradingFacility ? "升级中：" : "建造中：";
                string targetName = this.buildingLevel.Level > 1 ? $"{this.buildingLevel.Name} Lv{this.buildingLevel.Level}" : this.buildingLevel.Name;
                title.Widgets.Add(CreateTag(tagPrefix + targetName, MyraSkin.TextWarning));
            }
            row.Widgets.Add(title);
            row.Widgets.Add(CreateCloseButton(this.Close));
            return row;
        }

        private Widget BuildResourceBar()
        {
            var bar = new Panel
            {
                Height = ResourceBarHeight,
                Padding = new Thickness(12, 0, 12, 0),
                Background = new FrameBrush(MyraSkin.ListRowColor, LineColor, false)
            };

            var left = new HorizontalStackPanel
            {
                Spacing = 22,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            };
            left.Widgets.Add(CreateResourcePair("资金", this.architecture.Fund.ToString("#,0"), MyraSkin.TextHighlight));
            left.Widgets.Add(CreateResourcePair("势力技巧", this.availableTechniquePoint.ToString("#,0"), MyraSkin.TextPrimary));
            left.Widgets.Add(CreateResourcePair("技术", this.architecture.Technology.ToString(), MyraSkin.TextPrimary));
            Color spaceColor = this.architecture.FacilityPositionLeft > 0 ? MyraSkin.TextFriendly : MyraSkin.TextWarning;
            left.Widgets.Add(CreateResourcePair("剩余空间", $"{this.architecture.FacilityPositionLeft} / {this.architecture.FacilityPositionCount}", spaceColor));
            bar.Widgets.Add(left);

            if (this.buildingLevel != null)
            {
                int daysLeft = this.architecture.BuildingDaysLeft * Session.Parameters.DayInTurn;
                string actionWord = this.architecture.IsUpgradingFacility ? "正在升级" : "正在建造";
                string targetName = this.buildingLevel.Level > 1 ? $"{this.buildingLevel.Name} Lv{this.buildingLevel.Level}" : this.buildingLevel.Name;
                Label notice = CreateLabel($"{actionWord}「{targetName}」（余 {daysLeft} 天）", MyraSkin.FontSizeCaption, MyraSkin.TextWarning);
                notice.HorizontalAlignment = HorizontalAlignment.Right;
                notice.VerticalAlignment = VerticalAlignment.Center;
                bar.Widgets.Add(notice);
            }
            return bar;
        }

        private static Widget CreateResourcePair(string title, string value, Color valueColor)
        {
            var pair = new HorizontalStackPanel
            {
                Spacing = 6,
                VerticalAlignment = VerticalAlignment.Center
            };
            Label l = CreateLabel(title, MyraSkin.FontSizeCaption, MyraSkin.TextSecondary);
            l.VerticalAlignment = VerticalAlignment.Center;
            Label v = CreateLabel(value, MyraSkin.FontSizeBody, valueColor);
            v.VerticalAlignment = VerticalAlignment.Center;
            pair.Widgets.Add(l);
            pair.Widgets.Add(v);
            return pair;
        }

        private Widget BuildListPanel()
        {
            var panel = new VerticalStackPanel
            {
                Width = this.listPanelWidth,
                Height = this.bodyHeight,
                Spacing = 6,
                Padding = new Thickness(PanelPadding, PanelTitleTop, PanelPadding, PanelPadding),
                Background = MyraSkin.PanelBackground
            };

            var titleRow = new Panel
            {
                Height = PanelTitleHeight
            };
            titleRow.Widgets.Add(CreateLabel("设施列表", MyraSkin.FontSizePrimary, MyraSkin.TextTitle));
            this.listCountLabel = CreateLabel("", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary);
            this.listCountLabel.HorizontalAlignment = HorizontalAlignment.Right;
            this.listCountLabel.VerticalAlignment = VerticalAlignment.Center;
            titleRow.Widgets.Add(this.listCountLabel);
            panel.Widgets.Add(titleRow);

            var filterRow = new Panel
            {
                Height = FilterButtonHeight
            };
            var filters = new HorizontalStackPanel
            {
                Spacing = 6,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            };
            filters.Widgets.Add(this.CreateFilterButton("全部", null));
            filters.Widgets.Add(this.CreateFilterButton(ArchitectureDetailDialog.GetTypeName(FacilityType.General), FacilityType.General));
            filters.Widgets.Add(this.CreateFilterButton(ArchitectureDetailDialog.GetTypeName(FacilityType.Special), FacilityType.Special));
            filters.Widgets.Add(this.CreateFilterButton(ArchitectureDetailDialog.GetTypeName(FacilityType.Military), FacilityType.Military));
            filterRow.Widgets.Add(filters);

            this.onlyBuildableLabel = CreateCenterLabel("仅看可建", MyraSkin.FontSizeCaption, MyraSkin.TextPrimary);
            this.onlyBuildableButton = new Button
            {
                Content = this.onlyBuildableLabel,
                Width = OnlyBuildableWidth,
                Height = FilterButtonHeight,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            this.onlyBuildableButton.Click += (sender, args) =>
            {
                this.onlyBuildable = !this.onlyBuildable;
                this.RefreshList();
            };
            filterRow.Widgets.Add(this.onlyBuildableButton);
            panel.Widgets.Add(filterRow);

            int viewerHeight = this.bodyHeight - PanelTitleTop - PanelPadding - PanelTitleHeight - FilterButtonHeight - 2 * 6;
            this.rowsPanel = new VerticalStackPanel
            {
                Spacing = RowSpacing
            };
            this.rowsViewer = new ScrollViewer
            {
                Content = this.rowsPanel,
                ShowHorizontalScrollBar = false,
                Width = this.listInnerWidth,
                Height = viewerHeight
            };
            this.dragViewers.Add(this.rowsViewer);
            panel.Widgets.Add(this.rowsViewer);
            return panel;
        }

        private Widget BuildDetailPanel()
        {
            var panel = new VerticalStackPanel
            {
                Width = DetailPanelWidth,
                Height = this.bodyHeight,
                Spacing = 6,
                Padding = new Thickness(PanelPadding, PanelTitleTop, PanelPadding, PanelPadding),
                Background = MyraSkin.PanelBackground
            };

            panel.Widgets.Add(new Panel
            {
                Height = PanelTitleHeight,
                Widgets =
                {
                    CreateLabel("设施详情", MyraSkin.FontSizePrimary, MyraSkin.TextTitle)
                }
            });

            int viewerHeight = this.bodyHeight - PanelTitleTop - PanelPadding - PanelTitleHeight - ActionAreaHeight - 2 * 6;
            this.detailPanel = new VerticalStackPanel
            {
                Spacing = 6
            };
            this.detailViewer = new ScrollViewer
            {
                Content = this.detailPanel,
                ShowHorizontalScrollBar = false,
                Width = this.detailInnerWidth,
                Height = viewerHeight
            };
            this.dragViewers.Add(this.detailViewer);
            panel.Widgets.Add(this.detailViewer);

            // 底部固定操作区：提示信息 + 建造/取消按钮
            var actionArea = new VerticalStackPanel
            {
                Height = ActionAreaHeight,
                Spacing = 6
            };
            actionArea.Widgets.Add(new Panel
            {
                Width = this.detailInnerWidth,
                Height = 1,
                Background = new SolidBrush(DividerColor)
            });

            this.actionHintLabel = new Label
            {
                Text = "",
                Font = TextManager.GetFont(MyraSkin.FontSizeCaption),
                TextColor = MyraSkin.TextWarning,
                Wrap = true,
                Width = this.detailInnerWidth,
                Height = 42,
                VerticalAlignment = VerticalAlignment.Center
            };
            actionArea.Widgets.Add(this.actionHintLabel);

            var buttons = new HorizontalStackPanel
            {
                Spacing = 16,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            this.buildButton = MyraSkin.CreateButton("建造", ActionButtonWidth, out this.buildButtonLabel);
            this.buildButton.Click += (sender, args) =>
            {
                if (this.selected == null || !this.selected.CanBuildNow)
                {
                    return;
                }
                FacilityKindLevel chosen = this.selected.Level;
                this.Close();
                this.onBuild?.Invoke(chosen);
            };
            Button cancelButton = MyraSkin.CreateButton("取消", ActionButtonWidth, out _);
            cancelButton.Click += (sender, args) => this.Close();
            buttons.Widgets.Add(this.buildButton);
            buttons.Widgets.Add(cancelButton);
            actionArea.Widgets.Add(buttons);

            panel.Widgets.Add(actionArea);
            return panel;
        }

        private Button CreateFilterButton(string text, FacilityType? type)
        {
            var button = new Button
            {
                Content = CreateCenterLabel(text, MyraSkin.FontSizeCaption, MyraSkin.TextPrimary),
                Width = FilterButtonWidth,
                Height = FilterButtonHeight,
                Tag = type
            };
            button.Click += (sender, args) =>
            {
                this.filter = type;
                this.RefreshList();
            };
            this.filterButtons.Add(button);
            return button;
        }

        private void RefreshList()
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

            Color toggleColor = this.onlyBuildable ? FilterSelectedColor : FilterColor;
            this.onlyBuildableButton.Background = new SolidBrush(toggleColor);
            this.onlyBuildableButton.FocusedBackground = new SolidBrush(toggleColor);
            this.onlyBuildableButton.OverBackground = new SolidBrush(FilterOverColor);
            this.onlyBuildableButton.PressedBackground = new SolidBrush(FilterOverColor);
            this.onlyBuildableLabel.Text = this.onlyBuildable ? "√ 仅看可建" : "仅看可建";

            List<Candidate> typeMatched = this.candidates
                .Where(x => this.filter == null || x.Type == this.filter)
                .ToList();
            int buildableCount = typeMatched.Count(x => x.CanBuildNow);
            this.listCountLabel.Text = $"可建 {buildableCount} / 共 {typeMatched.Count}";

            List<Candidate> shown = this.onlyBuildable
                ? typeMatched.Where(x => x.CanBuildNow).ToList()
                : typeMatched;

            this.rowsPanel.Widgets.Clear();
            int rowWidth = this.listInnerWidth - ScrollBarWidth;
            foreach (Candidate candidate in shown)
            {
                candidate.RowButton = this.CreateRow(candidate, rowWidth);
                this.rowsPanel.Widgets.Add(candidate.RowButton);
            }
            if (shown.Count == 0)
            {
                string emptyText = this.onlyBuildable ? "当前没有可直接建造的设施" : "没有此类设施";
                Label empty = CreateLabel(emptyText, MyraSkin.FontSizeBody, MyraSkin.TextSecondary);
                empty.Margin = new Thickness(6, 10, 0, 0);
                this.rowsPanel.Widgets.Add(empty);
            }

            this.rowsViewer.ScrollPosition = Point.Zero;
            this.Select(shown.Contains(this.selected) ? this.selected : shown.FirstOrDefault());
        }

        private Button CreateRow(Candidate candidate, int rowWidth)
        {
            var row = new HorizontalStackPanel
            {
                Spacing = 10,
                Padding = new Thickness(6, 4, 8, 4),
                VerticalAlignment = VerticalAlignment.Center
            };

            Widget thumb = CreateFacilityPicture(candidate.Level, ThumbWidth, ThumbHeight);
            thumb.VerticalAlignment = VerticalAlignment.Center;
            row.Widgets.Add(thumb);

            int middleWidth = Math.Max(140, rowWidth - 14 - ThumbWidth - 10 - StatusColumnWidth - 10);
            var middle = new VerticalStackPanel
            {
                Width = middleWidth,
                Spacing = 3,
                VerticalAlignment = VerticalAlignment.Center
            };

            var line1 = new HorizontalStackPanel
            {
                Spacing = 6,
                VerticalAlignment = VerticalAlignment.Center
            };
            Color nameColor = candidate.CanBuildNow ? MyraSkin.TextPrimary
                : candidate.MeetsFacilityRules ? MyraSkin.TextSecondary
                : MyraSkin.TextDisabled;
            line1.Widgets.Add(CreateLabel(candidate.DisplayName, MyraSkin.FontSizeBody, nameColor));
            Label typeLabel = CreateLabel(ArchitectureDetailDialog.GetTypeName(candidate.Type), MyraSkin.FontSizeMicro, MyraSkin.TextSecondary);
            typeLabel.VerticalAlignment = VerticalAlignment.Bottom;
            line1.Widgets.Add(typeLabel);
            if (candidate.ArchCount > 0)
            {
                Label ownedLabel = CreateLabel($"已有×{candidate.ArchCount}", MyraSkin.FontSizeMicro, MyraSkin.TextHighlight);
                ownedLabel.VerticalAlignment = VerticalAlignment.Bottom;
                line1.Widgets.Add(ownedLabel);
            }
            middle.Widgets.Add(line1);

            FacilityKindLevel level = candidate.Level;
            var line2 = new HorizontalStackPanel
            {
                Spacing = 10,
                VerticalAlignment = VerticalAlignment.Center
            };
            int fundCost = this.architecture.GetFacilityFundCost(level);
            int pointCost = this.architecture.GetFacilityPointCost(level);
            line2.Widgets.Add(CreateLabel("资金 " + fundCost.ToString("#,0"), MyraSkin.FontSizeMicro, candidate.FundInsufficient ? MyraSkin.TextHostile : MyraSkin.TextSecondary));
            line2.Widgets.Add(CreateLabel("空间 " + level.PositionOccupied, MyraSkin.FontSizeMicro, candidate.SpaceInsufficient ? MyraSkin.TextHostile : MyraSkin.TextSecondary));
            line2.Widgets.Add(CreateLabel("工期 " + candidate.ActualDaysText + "天", MyraSkin.FontSizeMicro, MyraSkin.TextSecondary));
            if (pointCost > 0)
            {
                line2.Widgets.Add(CreateLabel("技巧 " + pointCost, MyraSkin.FontSizeMicro, candidate.PointInsufficient ? MyraSkin.TextHostile : MyraSkin.TextSecondary));
            }
            if (level.TechnologyNeeded > 0)
            {
                line2.Widgets.Add(CreateLabel("技术 " + level.TechnologyNeeded, MyraSkin.FontSizeMicro, candidate.TechInsufficient ? MyraSkin.TextHostile : MyraSkin.TextSecondary));
            }
            middle.Widgets.Add(line2);
            row.Widgets.Add(middle);

            string statusText = candidate.CanBuildNow ? "可建" : (candidate.ShortReason ?? "不可建");
            Color statusColor = candidate.CanBuildNow ? MyraSkin.TextFriendly
                : candidate.MeetsFacilityRules ? MyraSkin.TextWarning
                : MyraSkin.TextHostile;
            var statusLabel = new Label
            {
                Text = statusText,
                Font = TextManager.GetFont(MyraSkin.FontSizeCaption),
                TextColor = statusColor,
                Width = StatusColumnWidth,
                TextAlign = TextHorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            row.Widgets.Add(statusLabel);

            Color normalBg = candidate.CanBuildNow ? MyraSkin.ListRowColor : UnbuildableRowColor;
            Color overBg = candidate.CanBuildNow ? MyraSkin.ListRowOverColor : UnbuildableRowOverColor;
            var button = new Button
            {
                Content = row,
                Width = rowWidth,
                Height = RowHeight,
                Background = new SolidBrush(normalBg),
                FocusedBackground = new SolidBrush(normalBg),
                OverBackground = new SolidBrush(overBg),
                PressedBackground = new SolidBrush(overBg),
                BorderThickness = new Thickness(1),
                Border = new SolidBrush(LineColor * 0.6f)
            };
            button.Click += (sender, args) =>
            {
                if (this.dragDistance <= DragThreshold)
                {
                    this.Select(candidate);
                }
            };
            return button;
        }

        private void Select(Candidate candidate)
        {
            this.selected = candidate;
            foreach (Candidate other in this.candidates)
            {
                if (other.RowButton == null)
                {
                    continue;
                }
                bool isSelected = other == candidate;
                Color bg = isSelected
                    ? MyraSkin.ListRowSelectedColor
                    : other.CanBuildNow ? MyraSkin.ListRowColor : UnbuildableRowColor;
                other.RowButton.Background = new SolidBrush(bg);
                other.RowButton.FocusedBackground = new SolidBrush(bg);
                other.RowButton.Border = new SolidBrush(isSelected ? MyraSkin.TextHighlight : LineColor * 0.6f);
            }

            this.detailPanel.Widgets.Clear();
            this.detailViewer.ScrollPosition = Point.Zero;

            if (candidate == null)
            {
                this.actionHintLabel.Text = "";
                this.buildButton.Enabled = false;
                this.buildButtonLabel.TextColor = MyraSkin.TextSecondary;
                return;
            }

            FacilityKindLevel level = candidate.Level;
            int textWidth = this.detailInnerWidth - ScrollBarWidth;

            // 头部：图片 + 类别与名称
            var header = new HorizontalStackPanel
            {
                Spacing = 10
            };
            Widget picture = CreateFacilityPicture(level, DetailPictureWidth, DetailPictureHeight);
            picture.VerticalAlignment = VerticalAlignment.Center;
            header.Widgets.Add(picture);

            var names = new VerticalStackPanel
            {
                Spacing = 4,
                VerticalAlignment = VerticalAlignment.Center
            };
            int nameWidth = Math.Max(100, textWidth - DetailPictureWidth - 10);
            names.Widgets.Add(CreateLabel("设施 · " + ArchitectureDetailDialog.GetTypeName(candidate.Type), MyraSkin.FontSizeCaption, MyraSkin.TextSecondary));
            names.Widgets.Add(CreateWrappedLabel(candidate.DisplayName, MyraSkin.FontSizeSection, MyraSkin.TextTitle, nameWidth));
            header.Widgets.Add(names);
            this.detailPanel.Widgets.Add(header);

            int fundCost = this.architecture.GetFacilityFundCost(level);
            int pointCost = this.architecture.GetFacilityPointCost(level);

            // 五项核心指标卡片
            this.detailPanel.Widgets.Add(CreateCostCards(new[]
            {
                ("空间", level.PositionOccupied.ToString(), candidate.SpaceInsufficient ? MyraSkin.TextHostile : MyraSkin.TextPrimary),
                ("技术", level.TechnologyNeeded.ToString(), candidate.TechInsufficient ? MyraSkin.TextHostile : MyraSkin.TextPrimary),
                ("技巧", pointCost.ToString(), candidate.PointInsufficient ? MyraSkin.TextHostile : MyraSkin.TextPrimary),
                ("工期", candidate.ActualDaysText + "天", MyraSkin.TextPrimary),
                ("资金", fundCost.ToString(), candidate.FundInsufficient ? MyraSkin.TextHostile : MyraSkin.TextHighlight)
            }, textWidth));

            // 基础参数
            var stats = new List<(string Name, string Value, Color ValueColor)>
            {
                ("维持费", level.MaintenanceCost * 30 + " / 月", MyraSkin.TextPrimary),
                ("耐久", level.Endurance.ToString(), MyraSkin.TextPrimary),
                // IsDemolishable 命名相反，true 表示不可拆除
                ("可拆除", level.IsDemolishable ? "否" : "是", MyraSkin.TextPrimary),
                ("本城数量", $"{candidate.ArchCount} / {FormatLimit(level.ArchitectureLimit)}", candidate.ArchLimitReached ? MyraSkin.TextHostile : MyraSkin.TextPrimary),
                ("势力数量", $"{candidate.FactionCount} / {FormatLimit(level.FactionLimit)}", candidate.FactionLimitReached ? MyraSkin.TextHostile : MyraSkin.TextPrimary)
            };
            if (level.ConcubineCapacity > 0)
            {
                stats.Add(("可容纳美女", level.ConcubineCapacity + " 名", MyraSkin.TextPrimary));
            }
            this.detailPanel.Widgets.Add(CreateStatList(stats, textWidth));

            // 效果
            if (level.Influences.Count > 0 || level.ConcubineCapacity > 0)
            {
                if (level.Influences.Count > 0)
                {
                    AddInfluences(this.detailPanel, level.Influences, textWidth);
                }
                else
                {
                    this.detailPanel.Widgets.Add(CreateDetailHeader("效果", textWidth));
                    this.detailPanel.Widgets.Add(CreateWrappedLabel("· 可以容纳 " + level.ConcubineCapacity + " 名美女", MyraSkin.FontSizeBody, MyraSkin.TextPrimary, textWidth));
                }
            }

            // 建造条件（逐条检查当前城池是否满足，完全由 CommonData 条件配置驱动）
            AddConditions(this.detailPanel, "建造条件", this.EvaluateConditions(level.Conditions), textWidth);

            // 底部提示与按钮状态
            this.buildButton.Enabled = candidate.CanBuildNow;
            this.buildButtonLabel.TextColor = candidate.CanBuildNow ? MyraSkin.TextPrimary : MyraSkin.TextSecondary;
            if (candidate.CanBuildNow)
            {
                this.actionHintLabel.Text = $"确认后将立即扣除资金 {fundCost:#,0}" + (pointCost > 0 ? $"、技巧 {pointCost}" : "") + " 并开始建造";
                this.actionHintLabel.TextColor = MyraSkin.TextSecondary;
            }
            else
            {
                this.actionHintLabel.Text = "不可建造：" + string.Join("；", candidate.Blockers);
                this.actionHintLabel.TextColor = candidate.MeetsFacilityRules ? MyraSkin.TextWarning : MyraSkin.TextHostile;
            }
        }

        private IEnumerable<KeyValuePair<string, bool?>> EvaluateConditions(IReadOnlyList<Condition> conditions)
        {
            return EvaluateConditions(conditions, this.architecture);
        }

        private static IEnumerable<KeyValuePair<string, bool?>> EvaluateConditions(IReadOnlyList<Condition> conditions, Architecture architecture)
        {
            if (conditions == null || conditions.Count == 0)
            {
                yield break;
            }
            bool negate = false;
            foreach (Condition condition in conditions)
            {
                if (condition.Kind == null)
                {
                    negate = false;
                    yield return new KeyValuePair<string, bool?>(condition.Name, false);
                    continue;
                }
                if (condition.Kind.ID == ConditionKindIds.Negate)
                {
                    negate = true;
                    continue;
                }
                if (condition.Kind.ID == ConditionKindIds.Or)
                {
                    negate = false;
                    yield return new KeyValuePair<string, bool?>("── 或 ──", null);
                    continue;
                }
                bool passed;
                try
                {
                    passed = condition.CheckCondition(architecture) ^ negate;
                }
                catch
                {
                    passed = false;
                }
                string name = negate ? "非：" + condition.Name : condition.Name;
                negate = false;
                yield return new KeyValuePair<string, bool?>(name, passed);
            }
        }

        /// <summary>
        /// 按 OR 分支整理未满足的前置条件：单分支（且）逐条列出；多分支（或）保留「或」语义并合并“城池为”等重复前缀
        /// </summary>
        private static List<string> SummarizeFailedConditions(IReadOnlyList<Condition> conditions, Architecture architecture)
        {
            var branches = new List<List<(string Name, bool Passed)>>();
            var current = new List<(string Name, bool Passed)>();
            foreach (var item in EvaluateConditions(conditions, architecture))
            {
                if (item.Value == null)
                {
                    if (current.Count > 0)
                    {
                        branches.Add(current);
                        current = new List<(string Name, bool Passed)>();
                    }
                    continue;
                }
                current.Add((item.Key, item.Value.Value));
            }
            if (current.Count > 0)
            {
                branches.Add(current);
            }
            if (branches.Count == 0)
            {
                return new List<string>();
            }
            if (branches.Count == 1)
            {
                return branches[0].Where(x => !x.Passed).Select(x => x.Name).Distinct().ToList();
            }

            var branchTexts = new List<string>();
            foreach (var branch in branches)
            {
                var failed = branch.Where(x => !x.Passed).Select(x => x.Name).Distinct().ToList();
                if (failed.Count == 0)
                {
                    continue;
                }
                string expr = string.Join("且", failed);
                if (!branchTexts.Contains(expr))
                {
                    branchTexts.Add(expr);
                }
            }
            if (branchTexts.Count == 0)
            {
                return new List<string>();
            }
            if (branchTexts.Count == 1)
            {
                return branchTexts;
            }
            // 多条“城池为X 或 城池为Y”精简为“城池为X或Y”
            const string cityPrefix = "城池为";
            if (branchTexts.All(x => x.StartsWith(cityPrefix) && !x.Contains("且") && x.Length > cityPrefix.Length))
            {
                return new List<string> { cityPrefix + string.Join("或", branchTexts.Select(x => x.Substring(cityPrefix.Length))) };
            }
            return new List<string> { string.Join(" 或 ", branchTexts) };
        }

        internal sealed class UpgradeCheckResult
        {
            public FacilityKindLevel NextLevel;
            public FacilityType Type;
            public int AvailablePoints;
            public int ExtraSpace;
            public int ActualDays;
            public bool IsBuildingOther;
            public bool NoSpaceTotal;
            public bool SpaceInsufficient;
            public bool TechInsufficient;
            public bool FundInsufficient;
            public bool PointInsufficient;
            public bool CanUpgradeNow;
            public List<string> Blockers;

            public bool IsOnlyBlockedByBuilding => this.IsBuildingOther && this.Blockers.Count == 1;
        }

        /// <summary>
        /// 统一判定已有设施当前是否可升级，以及不可升级时的具体原因
        /// </summary>
        internal static UpgradeCheckResult EvaluateUpgrade(Architecture architecture, Facility facility)
        {
            FacilityKindLevel nextLevel = facility?.NextLevel;
            if (architecture == null || facility == null || nextLevel == null)
            {
                return null;
            }

            var common = Session.Current.Scenario.GameCommonData;
            common.AllFacilityKinds.TryGetValue(nextLevel.KindId, out FacilityKind kind);
            FacilityType type = kind?.Type ?? FacilityType.General;
            Faction faction = architecture.BelongedFaction;
            int availablePoints = faction != null
                ? faction.TechniquePoint + faction.TechniquePointForFacility + faction.TechniquePointForTechnique
                : 0;
            int extraSpace = architecture.GetUpgradeExtraSpace(facility, nextLevel);
            int actualDays = architecture.GetFacilityDays(nextLevel) * Session.Parameters.DayInTurn;
            int fundCost = architecture.GetFacilityFundCost(nextLevel);
            int pointCost = architecture.GetFacilityPointCost(nextLevel);

            bool isBuildingOther = architecture.BuildingFacility >= 0;
            bool noSpaceTotal = nextLevel.PositionOccupied > 0 && architecture.FacilityPositionCount == 0;
            bool populationBlocked = kind != null && kind.PopulationRelated && !architecture.Kind.HasPopulation;
            bool spaceInsufficient = !noSpaceTotal && architecture.FacilityPositionLeft < extraSpace;
            bool techInsufficient = architecture.Technology < nextLevel.TechnologyNeeded;
            bool fundInsufficient = architecture.Fund < fundCost;
            bool pointInsufficient = availablePoints < pointCost;
            bool conditionsFailed = !Condition.CheckConditionList(nextLevel.Conditions, architecture);

            var blockers = new List<string>();
            if (populationBlocked) blockers.Add("本城无人口");
            if (noSpaceTotal) blockers.Add("本城无设施空间");
            if (conditionsFailed)
            {
                var failedConditions = SummarizeFailedConditions(nextLevel.Conditions, architecture);
                if (failedConditions.Count > 0)
                {
                    blockers.AddRange(failedConditions);
                }
                else
                {
                    blockers.Add("升级前置条件未满足");
                }
            }
            if (spaceInsufficient) blockers.Add($"空间不足（余{architecture.FacilityPositionLeft} / 需+{extraSpace}）");
            if (techInsufficient) blockers.Add($"技术不足（{architecture.Technology} / {nextLevel.TechnologyNeeded}）");
            if (pointInsufficient) blockers.Add($"技巧不足（{availablePoints} / {pointCost}）");
            if (fundInsufficient) blockers.Add($"资金不足（{architecture.Fund:#,0} / {fundCost:#,0}）");
            if (isBuildingOther)
            {
                string currentName = common.AllFacilityKindLevels.TryGetValue(architecture.BuildingFacility, out FacilityKindLevel bLevel)
                    ? bLevel.Name
                    : "设施";
                string verb = architecture.IsUpgradingFacility ? "升级" : "建造";
                blockers.Add($"正在{verb}「{currentName}」");
            }

            bool canUpgradeNow = architecture.CanUpgradeFacility(facility);
            if (!canUpgradeNow && blockers.Count == 0)
            {
                blockers.Add("当前不满足升级条件");
            }

            return new UpgradeCheckResult
            {
                NextLevel = nextLevel,
                Type = type,
                AvailablePoints = availablePoints,
                ExtraSpace = extraSpace,
                ActualDays = actualDays,
                IsBuildingOther = isBuildingOther,
                NoSpaceTotal = noSpaceTotal,
                SpaceInsufficient = spaceInsufficient,
                TechInsufficient = techInsufficient,
                FundInsufficient = fundInsufficient,
                PointInsufficient = pointInsufficient,
                CanUpgradeNow = canUpgradeNow,
                Blockers = blockers
            };
        }

        /// <summary>
        /// 设施升级确认与预览弹窗：展示升级消耗、前后属性对比、新等级效果与逐条升级条件
        /// </summary>
        public static void ShowUpgrade(Architecture architecture, Facility facility, Action<FacilityKindLevel> onUpgrade)
        {
            UpgradeCheckResult check = EvaluateUpgrade(architecture, facility);
            if (check == null)
            {
                return;
            }

            FacilityKindLevel nextLevel = check.NextLevel;
            FacilityType type = check.Type;
            int availablePoints = check.AvailablePoints;
            int extraSpace = check.ExtraSpace;
            int actualDays = check.ActualDays;
            bool isBuildingOther = check.IsBuildingOther;
            bool noSpaceTotal = check.NoSpaceTotal;
            bool spaceInsufficient = check.SpaceInsufficient;
            bool techInsufficient = check.TechInsufficient;
            bool fundInsufficient = check.FundInsufficient;
            bool pointInsufficient = check.PointInsufficient;
            bool canUpgradeNow = check.CanUpgradeNow;
            List<string> blockers = check.Blockers;

            const int upgradeDialogWidth = 560;
            Point layoutSize = MyraUI.LayoutSize;
            int maxHeight = MathHelper.Clamp(layoutSize.Y - 2 * ScreenMarginY, 460, 620);
            int innerWidth = upgradeDialogWidth - 2 * DialogPadding;
            int scrollTextWidth = innerWidth - ScrollBarWidth;

            var dragScroll = new MyraDragScroll();
            void CloseDialog()
            {
                dragScroll.Detach();
                MyraUI.Close();
            }

            var dialog = new VerticalStackPanel
            {
                Width = upgradeDialogWidth,
                Spacing = 10,
                Padding = new Thickness(DialogPadding, DialogPaddingTop, DialogPadding, DialogPadding),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Background = MyraSkin.PanelBackground
            };

            // 标题栏
            var titleRow = new Panel
            {
                Height = TitleRowHeight
            };
            var titlePanel = new HorizontalStackPanel
            {
                Spacing = 10,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            titlePanel.Widgets.Add(CreateCenterLabel("升级设施", MyraSkin.FontSizeTitle, MyraSkin.TextTitle));
            Label sub = CreateCenterLabel(architecture.Name, MyraSkin.FontSizeBody, MyraSkin.TextSecondary);
            sub.VerticalAlignment = VerticalAlignment.Bottom;
            titlePanel.Widgets.Add(sub);
            titleRow.Widgets.Add(titlePanel);
            titleRow.Widgets.Add(CreateCloseButton(CloseDialog));
            dialog.Widgets.Add(titleRow);

            // 城池资源概览
            var resBar = new Panel
            {
                Height = 30,
                Padding = new Thickness(10, 0, 10, 0),
                Background = new FrameBrush(MyraSkin.ListRowColor, LineColor, false)
            };
            var resRow = new HorizontalStackPanel
            {
                Spacing = 16,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            };
            resRow.Widgets.Add(CreateResourcePair("资金", architecture.Fund.ToString("#,0"), MyraSkin.TextHighlight));
            resRow.Widgets.Add(CreateResourcePair("技巧", availablePoints.ToString("#,0"), MyraSkin.TextPrimary));
            resRow.Widgets.Add(CreateResourcePair("技术", architecture.Technology.ToString(), MyraSkin.TextPrimary));
            resRow.Widgets.Add(CreateResourcePair("余空间", architecture.FacilityPositionLeft.ToString(), architecture.FacilityPositionLeft >= extraSpace ? MyraSkin.TextFriendly : MyraSkin.TextWarning));
            resBar.Widgets.Add(resRow);
            dialog.Widgets.Add(resBar);

            // 可滚动详情主体
            var content = new VerticalStackPanel
            {
                Spacing = 8
            };

            var header = new HorizontalStackPanel
            {
                Spacing = 12
            };
            Widget picture = CreateFacilityPicture(nextLevel, DetailPictureWidth, DetailPictureHeight);
            picture.VerticalAlignment = VerticalAlignment.Center;
            header.Widgets.Add(picture);

            var names = new VerticalStackPanel
            {
                Spacing = 4,
                VerticalAlignment = VerticalAlignment.Center
            };
            names.Widgets.Add(CreateLabel("设施 · " + ArchitectureDetailDialog.GetTypeName(type), MyraSkin.FontSizeCaption, MyraSkin.TextSecondary));
            string upgradeHeaderTitle = facility.Name != nextLevel.Name
                ? $"{facility.Name} Lv{facility.Level} → {nextLevel.Name} Lv{nextLevel.Level}"
                : $"{facility.Name}  Lv{facility.Level} → Lv{nextLevel.Level}";
            names.Widgets.Add(CreateWrappedLabel(upgradeHeaderTitle, MyraSkin.FontSizeSection, MyraSkin.TextTitle, scrollTextWidth - DetailPictureWidth - 12));
            header.Widgets.Add(names);
            content.Widgets.Add(header);

            int fundCost = architecture.GetFacilityFundCost(nextLevel);
            int pointCost = architecture.GetFacilityPointCost(nextLevel);
            content.Widgets.Add(CreateCostCards(new[]
            {
                ("新增空间", extraSpace.ToString(), (noSpaceTotal || spaceInsufficient) ? MyraSkin.TextHostile : MyraSkin.TextPrimary),
                ("技术", nextLevel.TechnologyNeeded.ToString(), techInsufficient ? MyraSkin.TextHostile : MyraSkin.TextPrimary),
                ("技巧", pointCost.ToString(), pointInsufficient ? MyraSkin.TextHostile : MyraSkin.TextPrimary),
                ("工期", actualDays + "天", MyraSkin.TextPrimary),
                ("资金", fundCost.ToString(), fundInsufficient ? MyraSkin.TextHostile : MyraSkin.TextHighlight)
            }, scrollTextWidth));

            var stats = new List<(string Name, string Value, Color ValueColor)>
            {
                ("占用空间", $"{facility.PositionOccupied} → {nextLevel.PositionOccupied}", (noSpaceTotal || spaceInsufficient) ? MyraSkin.TextHostile : MyraSkin.TextPrimary),
                ("维持费", $"{facility.MaintenanceCost * 30}/月 → {nextLevel.MaintenanceCost * 30}/月", MyraSkin.TextPrimary),
                ("耐久上限", $"{facility.EnduranceCeiling} → {nextLevel.Endurance}", MyraSkin.TextPrimary)
            };
            if (facility.rongna > 0 || nextLevel.ConcubineCapacity > 0)
            {
                stats.Add(("可容纳美女", $"{facility.rongna} → {nextLevel.ConcubineCapacity} 名", MyraSkin.TextPrimary));
            }
            content.Widgets.Add(CreateStatList(stats, scrollTextWidth));

            if (nextLevel.Influences.Count > 0)
            {
                AddInfluences(content, nextLevel.Influences, scrollTextWidth);
            }
            else if (nextLevel.ConcubineCapacity > 0)
            {
                content.Widgets.Add(CreateDetailHeader("效果", scrollTextWidth));
                content.Widgets.Add(CreateWrappedLabel("· 可以容纳 " + nextLevel.ConcubineCapacity + " 名美女", MyraSkin.FontSizeBody, MyraSkin.TextPrimary, scrollTextWidth));
            }

            AddConditions(content, "升级条件", EvaluateConditions(nextLevel.Conditions, architecture), scrollTextWidth);

            int scrollHeight = Math.Max(220, maxHeight - DialogPaddingTop - DialogPadding - TitleRowHeight - 30 - ActionAreaHeight - 4 * 10);
            var viewer = new ScrollViewer
            {
                Content = content,
                ShowHorizontalScrollBar = false,
                Width = innerWidth,
                Height = scrollHeight
            };
            dragScroll.Add(viewer);
            dialog.Widgets.Add(viewer);

            // 底部固定操作区
            var actionArea = new VerticalStackPanel
            {
                Height = ActionAreaHeight,
                Spacing = 6
            };
            actionArea.Widgets.Add(new Panel
            {
                Width = innerWidth,
                Height = 1,
                Background = new SolidBrush(DividerColor)
            });

            string hintText = canUpgradeNow
                ? $"确认后将扣除资金 {fundCost:#,0}" + (pointCost > 0 ? $"、技巧 {pointCost}" : "") + "，原设施效果在升级期间继续生效"
                : "不可升级：" + string.Join("；", blockers);
            Color hintColor = canUpgradeNow ? MyraSkin.TextSecondary : (isBuildingOther && blockers.Count == 1 ? MyraSkin.TextWarning : MyraSkin.TextHostile);
            actionArea.Widgets.Add(new Label
            {
                Text = hintText,
                Font = TextManager.GetFont(MyraSkin.FontSizeCaption),
                TextColor = hintColor,
                Wrap = true,
                Width = innerWidth,
                Height = 42,
                VerticalAlignment = VerticalAlignment.Center
            });

            var buttons = new HorizontalStackPanel
            {
                Spacing = 24,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            Button confirmButton = MyraSkin.CreateButton("确认升级", ActionButtonWidth, out Label confirmLabel);
            confirmButton.Enabled = canUpgradeNow;
            confirmLabel.TextColor = canUpgradeNow ? MyraSkin.TextPrimary : MyraSkin.TextSecondary;
            confirmButton.Click += (sender, args) =>
            {
                if (!architecture.CanUpgradeFacility(facility))
                {
                    CloseDialog();
                    return;
                }
                CloseDialog();
                onUpgrade?.Invoke(nextLevel);
            };
            Button cancelButton = MyraSkin.CreateButton("取消", ActionButtonWidth, out _);
            cancelButton.Click += (sender, args) => CloseDialog();
            buttons.Widgets.Add(confirmButton);
            buttons.Widgets.Add(cancelButton);
            actionArea.Widgets.Add(buttons);
            dialog.Widgets.Add(actionArea);

            var overlay = new Panel
            {
                Background = new SolidBrush(new Color(0, 0, 0, 150))
            };
            overlay.Widgets.Add(dialog);
            dragScroll.Attach(overlay, null);
            MyraUI.Show(overlay, CloseDialog);
        }

        private static Widget CreateCostCards(IReadOnlyList<(string Title, string Value, Color ValueColor)> items, int width)
        {
            var row = new HorizontalStackPanel
            {
                Spacing = CostCardSpacing,
                Height = CostCardHeight
            };
            int cardWidth = (width - (items.Count - 1) * CostCardSpacing) / items.Count;
            foreach (var item in items)
            {
                var card = new Panel
                {
                    Width = cardWidth,
                    Height = CostCardHeight,
                    Background = new FrameBrush(MyraSkin.ListRowColor, LineColor * 0.7f, false)
                };
                card.Widgets.Add(CreateCellContent(item.Title, item.Value, MyraSkin.FontSizeBody, item.ValueColor));
                row.Widgets.Add(card);
            }
            return row;
        }

        private static Widget CreateStatList(IReadOnlyList<(string Name, string Value, Color ValueColor)> stats, int width)
        {
            var list = new VerticalStackPanel();
            foreach (var stat in stats)
            {
                var row = new Panel
                {
                    Width = width,
                    Height = StatRowHeight
                };
                Label name = CreateLabel(stat.Name, MyraSkin.FontSizeCaption, MyraSkin.TextSecondary);
                name.VerticalAlignment = VerticalAlignment.Center;
                row.Widgets.Add(name);

                Label val = CreateLabel(stat.Value, MyraSkin.FontSizeCaption, stat.ValueColor);
                val.HorizontalAlignment = HorizontalAlignment.Right;
                val.VerticalAlignment = VerticalAlignment.Center;
                row.Widgets.Add(val);

                list.Widgets.Add(row);
                list.Widgets.Add(new Panel
                {
                    Width = width,
                    Height = 1,
                    Background = new SolidBrush(DividerColor * 0.7f)
                });
            }
            return list;
        }

        private static Widget CreateFacilityPicture(FacilityKindLevel level, int width, int height)
        {
            string picture = ArchitectureDetailDialog.FacilityPicturePath + level.KindId + ".png";
            if (Platform.Current.FileExists(picture))
            {
                return new Image
                {
                    Renderable = new ArchitectureDetailDialog.TextureImage(picture, width, height, premultiply: true),
                    Width = width,
                    Height = height,
                    HorizontalAlignment = HorizontalAlignment.Center
                };
            }
            var placeholder = new Panel
            {
                Width = width,
                Height = height,
                HorizontalAlignment = HorizontalAlignment.Center,
                Background = new SolidBrush(new Color(50, 66, 76))
            };
            Label label = CreateCenterLabel(level.Name, MyraSkin.FontSizeMicro, MyraSkin.TextSecondary);
            placeholder.Widgets.Add(label);
            return placeholder;
        }

        private static Label CreateCenterLabel(string text, int fontSize, Color color)
        {
            return new Label
            {
                Text = text,
                Font = TextManager.GetFont(fontSize),
                TextColor = color,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        private static string FormatLimit(int limit)
        {
            return limit >= NoLimit ? "不限" : limit.ToString();
        }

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
            foreach (ScrollViewer viewer in this.dragViewers)
            {
                if (IsShown(viewer) && viewer.ContainsGlobalPoint(position.Value))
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

        private class Candidate
        {
            public FacilityKindLevel Level;
            public FacilityType Type;
            public string DisplayName;
            public int ArchCount;
            public int FactionCount;
            public int ActualDaysText;
            public bool MeetsFacilityRules;
            public bool CanBuildNow;
            public bool SpaceInsufficient;
            public bool TechInsufficient;
            public bool PointInsufficient;
            public bool FundInsufficient;
            public bool ArchLimitReached;
            public bool FactionLimitReached;
            public List<string> Blockers;
            public string ShortReason;
            public Button RowButton;
        }
    }
}
