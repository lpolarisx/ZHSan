using GameEnums;
using GameGlobal;
using GameManager;
using GameObjects;
using GameObjects.TroopDetail;
using Microsoft.Xna.Framework;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using static GameManager.MyraWidgets;

namespace WorldOfTheThreeKingdoms.GameScreens
{
    /// <summary>
    /// 工兵营战地构筑弹窗：统一承接攻城器械（冲车/井栏/投石车/霹雳车）与野战工事（寨/军营/城塞/箭楼/连弩楼/投石台/望楼/战鼓台/舞乐台/石兵八阵）
    /// 的现场构筑、原地升级、施工取消与拆毁收装。
    /// </summary>
    internal sealed class EngineerConstructDialog
    {
        private const int ScreenMarginX = 40;
        private const int ScreenMarginY = 30;
        private const int MinDialogWidth = 860;
        private const int MaxDialogWidth = 980;
        private const int MinDialogHeight = 540;
        private const int MaxDialogHeight = 640;

        private const int DialogPadding = 28;
        private const int DialogPaddingTop = 7;
        private const int SectionSpacing = 10;
        private const int PanelPadding = 14;
        private const int TitleRowHeight = 34;
        private const int ResourceBarHeight = 36;
        private const int BannerHeight = 46;
        private const int DetailPanelWidth = 356;
        private const int ScrollBarWidth = 18;
        private const int RowHeight = 58;
        private const int RowSpacing = 4;

        private static readonly Color DividerColor = new Color(58, 76, 86);
        private static readonly Color FilterColor = MyraSkin.ListRowColor;
        private static readonly Color FilterSelectedColor = MyraSkin.ListRowSelectedColor;
        private static readonly Color FilterOverColor = new Color(21, 117, 2);
        private static readonly Color UnbuildableRowColor = new Color(21, 31, 38);
        private static readonly Color UnbuildableRowOverColor = new Color(34, 49, 58);

        private sealed class Candidate
        {
            public EngineerBlueprint Blueprint;
            public MilitaryKind TargetKind;
            public bool IsUpgrade;
            public bool CanBuild;
            public int FundCost;
            public int FoodCost;
            public int Days;
            public List<string> Modifiers;
            public List<string> Blockers;
        }

        private readonly Troop troop;
        private readonly List<Candidate> candidates = new();
        private readonly int dialogWidth;
        private readonly int dialogHeight;
        private readonly int contentWidth;
        private readonly int listPanelWidth;
        private readonly int listInnerWidth;
        private readonly int detailInnerWidth;

        private EngineerBlueprintCategory? filter;
        private bool onlyBuildable;
        private Candidate selected;

        private Button filterAllBtn;
        private Button filterSiegeBtn;
        private Button filterFortBtn;
        private Button onlyBuildableBtn;
        private Label onlyBuildableLabel;
        private Label listCountLabel;
        private VerticalStackPanel rowsPanel;
        private VerticalStackPanel detailPanel;
        private Button actionButton;
        private Label actionButtonLabel;
        private Label actionHintLabel;

        private Widget root;
        private readonly MyraDragScroll dragScroll = new MyraDragScroll();

        private EngineerConstructDialog(Troop troop)
        {
            this.troop = troop;
            Point size = MyraUI.LayoutSize;
            this.dialogWidth = MathHelper.Clamp(size.X - 2 * ScreenMarginX, MinDialogWidth, MaxDialogWidth);
            this.dialogHeight = MathHelper.Clamp(size.Y - 2 * ScreenMarginY, MinDialogHeight, MaxDialogHeight);
            this.contentWidth = this.dialogWidth - 2 * DialogPadding;
            this.listPanelWidth = this.contentWidth - DetailPanelWidth - SectionSpacing;
            this.listInnerWidth = this.listPanelWidth - 2 * PanelPadding - ScrollBarWidth - 4;
            this.detailInnerWidth = DetailPanelWidth - 2 * PanelPadding - ScrollBarWidth - 4;

            this.BuildCandidates();
            this.selected = this.candidates.FirstOrDefault(x => x.CanBuild) ?? this.candidates.FirstOrDefault();
        }

        public static void Show(Troop troop)
        {
            if (troop == null || troop.Army == null || !troop.IsEngineerUnit)
            {
                return;
            }

            var dialog = new EngineerConstructDialog(troop);
            Session.MainGame.mainGameScreen.PushUndoneWork(new UndoneWorkItem(UndoneWorkKind.SubDialog, DialogKind.TroopDetail));
            dialog.root = dialog.Build();
            dialog.dragScroll.Attach(dialog.root, null);
            MyraUI.Show(dialog.root, dialog.Close);
        }

        private void Close()
        {
            this.dragScroll.Detach();
            MyraUI.Close(() =>
            {
                if (Session.MainGame.mainGameScreen.PopUndoneWork().Kind != UndoneWorkKind.SubDialog)
                {
                    throw new Exception("The UndoneWork is not a SubDialog.");
                }
            });
        }

        private void BuildCandidates()
        {
            this.candidates.Clear();
            var allKinds = Session.Current?.Scenario?.GameCommonData?.AllMilitaryKinds;
            if (allKinds == null) return;

            int deployedId = this.troop.Army.IsDeployed ? this.troop.Army.DeployedKindId : -1;

            foreach (var bp in EngineerBlueprint.All)
            {
                if (!allKinds.TryGetValue(bp.TargetKindId, out var targetKind)) continue;

                bool isUpgrade = deployedId > 0 && bp.UpgradeFromKindId == deployedId;
                bp.EvaluateCost(this.troop, isUpgrade, out int fundCost, out int foodCost, out int days, out var modifiers);
                bool canBuild = bp.CanConstruct(this.troop, isUpgrade, out var blockers);

                this.candidates.Add(new Candidate
                {
                    Blueprint = bp,
                    TargetKind = targetKind,
                    IsUpgrade = isUpgrade,
                    CanBuild = canBuild,
                    FundCost = fundCost,
                    FoodCost = foodCost,
                    Days = days,
                    Modifiers = modifiers,
                    Blockers = blockers
                });
            }

            this.candidates.Sort((a, b) =>
            {
                int rankA = a.IsUpgrade && a.CanBuild ? 0 : a.CanBuild ? 1 : a.IsUpgrade ? 2 : 3;
                int rankB = b.IsUpgrade && b.CanBuild ? 0 : b.CanBuild ? 1 : b.IsUpgrade ? 2 : 3;
                int cmp = rankA.CompareTo(rankB);
                if (cmp != 0) return cmp;
                cmp = a.Blueprint.Category.CompareTo(b.Blueprint.Category);
                if (cmp != 0) return cmp;
                return a.FundCost.CompareTo(b.FundCost);
            });
        }

        private bool HasStatusBanner => this.troop.IsConstructing || this.troop.IsDeployedEngineer;

        private Widget Build()
        {
            var mask = new Panel
            {
                Background = new SolidBrush(new Color(0, 0, 0, 150))
            };

            var dialog = new VerticalStackPanel
            {
                Width = this.dialogWidth,
                Height = this.dialogHeight,
                Spacing = SectionSpacing,
                Padding = new Thickness(DialogPadding, DialogPaddingTop, DialogPadding, DialogPadding),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Background = MyraSkin.PanelBackground
            };

            dialog.Widgets.Add(this.BuildTitle());
            dialog.Widgets.Add(this.BuildResourceBar());

            int usedHeight = DialogPaddingTop + TitleRowHeight + SectionSpacing + ResourceBarHeight + SectionSpacing + DialogPadding;
            if (this.HasStatusBanner)
            {
                dialog.Widgets.Add(this.BuildStatusBanner());
                usedHeight += BannerHeight + SectionSpacing;
            }

            int bodyHeight = Math.Max(260, this.dialogHeight - usedHeight);
            var body = new HorizontalStackPanel
            {
                Spacing = SectionSpacing,
                Height = bodyHeight
            };
            body.Widgets.Add(this.BuildListPanel(bodyHeight));
            body.Widgets.Add(this.BuildDetailPanel(bodyHeight));
            dialog.Widgets.Add(body);

            mask.Widgets.Add(dialog);
            this.RefreshFilterAppearance();
            this.RefreshRows();
            this.RefreshDetail();
            return mask;
        }

        private Widget BuildTitle()
        {
            var row = new Panel
            {
                Width = this.contentWidth,
                Height = TitleRowHeight
            };

            var title = CreateLabel($"工兵构筑 · {this.troop.DisplayName}", MyraSkin.FontSizeTitle, MyraSkin.TextTitle);
            title.VerticalAlignment = VerticalAlignment.Center;
            row.Widgets.Add(title);

            var closeBtn = MyraSkin.CreateButton("关闭", 74, out _);
            closeBtn.HorizontalAlignment = HorizontalAlignment.Right;
            closeBtn.VerticalAlignment = VerticalAlignment.Center;
            closeBtn.Click += (_, _) => this.Close();
            row.Widgets.Add(closeBtn);
            return row;
        }

        private Widget BuildResourceBar()
        {
            var bar = new Panel
            {
                Width = this.contentWidth,
                Height = ResourceBarHeight,
                Padding = new Thickness(12, 0, 12, 0),
                Background = new FrameBrush(MyraSkin.ListRowColor, DividerColor, false)
            };

            var left = new HorizontalStackPanel
            {
                Spacing = 18,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            };

            int maxFund = this.troop.Army.zijinzuidazhi;
            left.Widgets.Add(CreateInlineStat("随身军资", $"{this.troop.zijin:#,0} / {maxFund:#,0}", MyraSkin.TextHighlight));
            left.Widgets.Add(CreateInlineStat("部队军粮", $"{this.troop.Food:#,0} ({this.troop.RationDaysLeft}天)", this.troop.RationDaysLeft <= 2 ? MyraSkin.TextWarning : MyraSkin.TextPrimary));

            string terrainName = Session.Current.Scenario.GetTerrainDetailByPositionNoCheck(this.troop.Position)?.Name ?? "未知";
            left.Widgets.Add(CreateInlineStat("当前地形", terrainName, MyraSkin.TextPrimary));

            var (enemyArch, dist) = EngineerBlueprint.GetNearestHostileArchitecture(this.troop);
            string enemyText = enemyArch == null ? "无敌城" : $"{enemyArch.Name} ({dist}格)";
            Color enemyColor = enemyArch != null && dist <= EngineerBlueprint.SiegeMaxEnemyArchDistance
                ? MyraSkin.TextFriendly
                : MyraSkin.TextSecondary;
            left.Widgets.Add(CreateInlineStat("最近敌城", enemyText, enemyColor));

            bar.Widgets.Add(left);

            var right = new HorizontalStackPanel
            {
                Spacing = 6,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            if (EngineerBlueprint.HasNearbyForest(this.troop.Position))
            {
                right.Widgets.Add(CreateTag("伐木加速", MyraSkin.TextFriendly));
            }
            if (EngineerBlueprint.HasWorkshopBonus(this.troop))
            {
                right.Widgets.Add(CreateTag("器械工匠", MyraSkin.TextHighlight));
            }
            if (EngineerBlueprint.GetMaxTroopIntelligence(this.troop) >= 85)
            {
                right.Widgets.Add(CreateTag("智将督造", SkillNameColor));
            }
            bar.Widgets.Add(right);

            return bar;
        }

        private Widget BuildStatusBanner()
        {
            Color borderColor = this.troop.IsConstructing ? MyraSkin.TextWarning : MyraSkin.TextFriendly;
            var banner = new Panel
            {
                Width = this.contentWidth,
                Height = BannerHeight,
                Padding = new Thickness(12, 0, 12, 0),
                Background = new FrameBrush(MyraSkin.ListRowColor, borderColor * 0.85f, false)
            };

            if (this.troop.IsConstructing)
            {
                int refund = (int)(this.troop.ConstructFundSpent * EngineerBlueprint.CancelRefundRate);
                var msg = CreateLabel(
                    $"正在构筑「{this.troop.ConstructingKindName}」· 剩余 {this.troop.ConstructDaysLeft}/{this.troop.ConstructTotalDays} 天（施工期防×0.45、不可反击、火伤×2）",
                    MyraSkin.FontSizeCaption,
                    MyraSkin.TextWarning);
                msg.VerticalAlignment = VerticalAlignment.Center;
                banner.Widgets.Add(msg);

                var cancelBtn = MyraSkin.CreateButton($"取消施工(+{refund:#,0})", 176, out var cancelLbl);
                cancelLbl.Font = TextManager.GetFont(MyraSkin.FontSizeCaption);
                cancelLbl.TextColor = MyraSkin.TextWarning;
                cancelBtn.HorizontalAlignment = HorizontalAlignment.Right;
                cancelBtn.VerticalAlignment = VerticalAlignment.Center;
                cancelBtn.Click += (_, _) =>
                {
                    this.troop.CancelEngineerConstruction();
                    this.Close();
                };
                banner.Widgets.Add(cancelBtn);
            }
            else
            {
                int refund = (int)(this.troop.ConstructFundSpent * EngineerBlueprint.DismantleRefundRate);
                var upgradeBp = EngineerBlueprint.GetUpgradeBlueprint(this.troop.Army.DeployedKindId);
                string upgradeTip = upgradeBp != null && Session.Current.Scenario.GameCommonData.AllMilitaryKinds.TryGetValue(upgradeBp.TargetKindId, out var nextKind)
                    ? $" · 可原地升级为「{nextKind.Name}」"
                    : "";
                var msg = CreateLabel($"当前已展开「{this.troop.Army.Kind.Name}」{upgradeTip}", MyraSkin.FontSizeCaption, MyraSkin.TextFriendly);
                msg.VerticalAlignment = VerticalAlignment.Center;
                banner.Widgets.Add(msg);

                var actions = new HorizontalStackPanel
                {
                    Spacing = 8,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center
                };

                var dismantleBtn = MyraSkin.CreateButton(refund > 0 ? $"拆毁收装(+{refund:#,0})" : "拆毁收装", 166, out var dismantleLbl);
                dismantleLbl.Font = TextManager.GetFont(MyraSkin.FontSizeCaption);
                dismantleLbl.TextColor = MyraSkin.TextHighlight;
                dismantleBtn.Click += (_, _) =>
                {
                    this.troop.DismantleEngineerDeployment(refund: true, consumeTurn: true);
                    this.Close();
                };
                actions.Widgets.Add(dismantleBtn);
                banner.Widgets.Add(actions);
            }

            return banner;
        }

        private Widget BuildListPanel(int panelHeight)
        {
            var panel = new VerticalStackPanel
            {
                Width = this.listPanelWidth,
                Height = panelHeight,
                Spacing = 8,
                Padding = new Thickness(PanelPadding),
                Background = MyraSkin.PlainPanelBackground
            };

            var filterRow = new Panel
            {
                Width = this.listPanelWidth - 2 * PanelPadding,
                Height = 30
            };

            var leftBtns = new HorizontalStackPanel
            {
                Spacing = 6,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            };
            this.filterAllBtn = CreateSmallFilterButton("全部", 56, () => { this.filter = null; this.RefreshFilterAppearance(); this.RefreshRows(); });
            this.filterSiegeBtn = CreateSmallFilterButton("攻城器械", 84, () => { this.filter = EngineerBlueprintCategory.SiegeEngine; this.RefreshFilterAppearance(); this.RefreshRows(); });
            this.filterFortBtn = CreateSmallFilterButton("野战工事", 84, () => { this.filter = EngineerBlueprintCategory.FieldFortification; this.RefreshFilterAppearance(); this.RefreshRows(); });
            leftBtns.Widgets.Add(this.filterAllBtn);
            leftBtns.Widgets.Add(this.filterSiegeBtn);
            leftBtns.Widgets.Add(this.filterFortBtn);
            filterRow.Widgets.Add(leftBtns);

            var rightGroup = new HorizontalStackPanel
            {
                Spacing = 8,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            this.listCountLabel = CreateLabel("", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary);
            this.listCountLabel.VerticalAlignment = VerticalAlignment.Center;
            rightGroup.Widgets.Add(this.listCountLabel);

            this.onlyBuildableLabel = CreateLabel("仅看可建", MyraSkin.FontSizeCaption, MyraSkin.TextPrimary);
            this.onlyBuildableLabel.HorizontalAlignment = HorizontalAlignment.Center;
            this.onlyBuildableLabel.VerticalAlignment = VerticalAlignment.Center;
            this.onlyBuildableBtn = new Button
            {
                Width = 84,
                Height = 28,
                Content = this.onlyBuildableLabel,
                Background = new SolidBrush(FilterColor),
                OverBackground = new SolidBrush(FilterOverColor),
                PressedBackground = new SolidBrush(FilterOverColor)
            };
            this.onlyBuildableBtn.Click += (_, _) =>
            {
                this.onlyBuildable = !this.onlyBuildable;
                this.RefreshFilterAppearance();
                this.RefreshRows();
            };
            rightGroup.Widgets.Add(this.onlyBuildableBtn);
            filterRow.Widgets.Add(rightGroup);

            panel.Widgets.Add(filterRow);

            this.rowsPanel = new VerticalStackPanel
            {
                Spacing = RowSpacing,
                Width = this.listInnerWidth
            };

            var viewer = new ScrollViewer
            {
                Width = this.listPanelWidth - 2 * PanelPadding,
                Height = panelHeight - 2 * PanelPadding - 30 - 8,
                ShowHorizontalScrollBar = false,
                Content = this.rowsPanel
            };
            panel.Widgets.Add(viewer);
            return panel;
        }

        private Widget BuildDetailPanel(int panelHeight)
        {
            var panel = new VerticalStackPanel
            {
                Width = DetailPanelWidth,
                Height = panelHeight,
                Spacing = 8,
                Padding = new Thickness(PanelPadding),
                Background = MyraSkin.PlainPanelBackground
            };

            int innerWidth = DetailPanelWidth - 2 * PanelPadding;
            int actionAreaHeight = 66;
            int scrollHeight = Math.Max(160, panelHeight - 2 * PanelPadding - actionAreaHeight - 8);

            this.detailPanel = new VerticalStackPanel
            {
                Width = this.detailInnerWidth,
                Spacing = 8
            };
            var viewer = new ScrollViewer
            {
                Width = innerWidth,
                Height = scrollHeight,
                ShowHorizontalScrollBar = false,
                Content = this.detailPanel
            };
            panel.Widgets.Add(viewer);

            var actionBox = new VerticalStackPanel
            {
                Width = innerWidth,
                Height = actionAreaHeight,
                Spacing = 6,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom
            };

            this.actionHintLabel = CreateLabel("", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary);
            this.actionHintLabel.HorizontalAlignment = HorizontalAlignment.Center;
            actionBox.Widgets.Add(this.actionHintLabel);

            this.actionButton = MyraSkin.CreateButton("开始构筑", 160, out this.actionButtonLabel);
            this.actionButton.HorizontalAlignment = HorizontalAlignment.Center;
            this.actionButton.Click += (_, _) => this.OnConfirmBuild();
            actionBox.Widgets.Add(this.actionButton);

            panel.Widgets.Add(actionBox);
            return panel;
        }

        private void OnConfirmBuild()
        {
            if (this.selected == null || !this.selected.CanBuild) return;
            if (this.troop.StartEngineerConstruction(this.selected.Blueprint.TargetKindId, this.selected.IsUpgrade, out _))
            {
                this.Close();
            }
        }

        private void RefreshFilterAppearance()
        {
            SetFilterBtnStyle(this.filterAllBtn, this.filter == null);
            SetFilterBtnStyle(this.filterSiegeBtn, this.filter == EngineerBlueprintCategory.SiegeEngine);
            SetFilterBtnStyle(this.filterFortBtn, this.filter == EngineerBlueprintCategory.FieldFortification);
            SetFilterBtnStyle(this.onlyBuildableBtn, this.onlyBuildable);
            this.onlyBuildableLabel.TextColor = this.onlyBuildable ? MyraSkin.TextHighlight : MyraSkin.TextPrimary;
        }

        private static void SetFilterBtnStyle(Button btn, bool active)
        {
            var bg = new SolidBrush(active ? FilterSelectedColor : FilterColor);
            btn.Background = bg;
            btn.FocusedBackground = bg;
            btn.OverBackground = new SolidBrush(active ? FilterSelectedColor : FilterOverColor);
            btn.PressedBackground = new SolidBrush(FilterOverColor);
        }

        private void RefreshRows()
        {
            this.rowsPanel.Widgets.Clear();
            var filtered = this.candidates.Where(c =>
                (this.filter == null || c.Blueprint.Category == this.filter.Value)
                && (!this.onlyBuildable || c.CanBuild)).ToList();

            int buildableCount = filtered.Count(x => x.CanBuild);
            this.listCountLabel.Text = $"可建 {buildableCount}/{filtered.Count}";

            if (this.selected == null || !filtered.Contains(this.selected))
            {
                this.selected = filtered.FirstOrDefault(x => x.CanBuild) ?? filtered.FirstOrDefault();
            }

            foreach (var c in filtered)
            {
                bool isSelected = c == this.selected;
                Color bgColor = isSelected
                    ? MyraSkin.ListRowSelectedColor
                    : c.CanBuild ? MyraSkin.ListRowColor : UnbuildableRowColor;
                Color overColor = isSelected
                    ? MyraSkin.ListRowSelectedColor
                    : c.CanBuild ? MyraSkin.ListRowOverColor : UnbuildableRowOverColor;

                var rowContent = new Panel
                {
                    Width = this.listInnerWidth - 16,
                    Height = RowHeight - 8,
                    Padding = new Thickness(4, 2, 4, 2)
                };

                var leftCol = new VerticalStackPanel
                {
                    Spacing = 2,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Center
                };

                var topLine = new HorizontalStackPanel { Spacing = 6 };
                topLine.Widgets.Add(CreateLabel(c.TargetKind.Name, 16, c.CanBuild ? MyraSkin.TextPrimary : MyraSkin.TextSecondary));
                string catText = c.Blueprint.Category == EngineerBlueprintCategory.SiegeEngine ? "攻城" : "工事";
                Color catColor = c.Blueprint.Category == EngineerBlueprintCategory.SiegeEngine ? MyraSkin.TextWarning : SkillNameColor;
                topLine.Widgets.Add(CreateTag(catText, catColor));
                if (c.IsUpgrade)
                {
                    topLine.Widgets.Add(CreateTag("升级", MyraSkin.TextFriendly));
                }
                leftCol.Widgets.Add(topLine);

                string costSummary = $"军资 {c.FundCost:#,0}" + (c.Blueprint.FoodDaysCost > 0 ? $" · {c.Blueprint.FoodDaysCost}天粮" : "") + $" · {c.Days}天";
                leftCol.Widgets.Add(CreateLabel(costSummary, MyraSkin.FontSizeMicro, MyraSkin.TextSecondary));
                rowContent.Widgets.Add(leftCol);

                string statusText = c.CanBuild
                    ? (c.IsUpgrade ? "可升级" : "可构筑")
                    : (c.Blockers.Count > 0 ? ShortenBlocker(c.Blockers[0]) : "不可建");
                Color statusColor = c.CanBuild ? MyraSkin.TextFriendly : MyraSkin.TextHostile;
                var statusLabel = CreateLabel(statusText, MyraSkin.FontSizeCaption, statusColor);
                statusLabel.HorizontalAlignment = HorizontalAlignment.Right;
                statusLabel.VerticalAlignment = VerticalAlignment.Center;
                rowContent.Widgets.Add(statusLabel);

                var btn = new Button
                {
                    Width = this.listInnerWidth,
                    Height = RowHeight,
                    Padding = new Thickness(6, 2, 6, 2),
                    Content = rowContent,
                    Background = new FrameBrush(bgColor, isSelected ? MyraSkin.TextHighlight : DividerColor, false),
                    FocusedBackground = new FrameBrush(bgColor, isSelected ? MyraSkin.TextHighlight : DividerColor, false),
                    OverBackground = new FrameBrush(overColor, MyraSkin.TextHighlight * 0.7f, false),
                    PressedBackground = new FrameBrush(overColor, MyraSkin.TextHighlight, false)
                };
                var captured = c;
                btn.Click += (_, _) =>
                {
                    this.selected = captured;
                    this.RefreshRows();
                    this.RefreshDetail();
                };
                this.rowsPanel.Widgets.Add(btn);
            }

            this.RefreshDetail();
        }

        private void RefreshDetail()
        {
            this.detailPanel.Widgets.Clear();
            var c = this.selected;
            if (c == null)
            {
                this.detailPanel.Widgets.Add(CreateLabel("暂无符合筛选条件的蓝图", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary));
                this.actionButton.Enabled = false;
                MyraSkin.SetButtonLook(this.actionButton, MyraButtonLook.Disabled);
                this.actionHintLabel.Text = "";
                return;
            }

            var header = new HorizontalStackPanel { Spacing = 8 };
            header.Widgets.Add(CreateLabel(c.TargetKind.Name, MyraSkin.FontSizeSection, MyraSkin.TextTitle));
            header.Widgets.Add(CreateTag(
                c.Blueprint.Category == EngineerBlueprintCategory.SiegeEngine ? "攻城器械" : "野战工事",
                c.Blueprint.Category == EngineerBlueprintCategory.SiegeEngine ? MyraSkin.TextWarning : SkillNameColor));
            if (c.IsUpgrade)
            {
                header.Widgets.Add(CreateTag("原地升级", MyraSkin.TextFriendly));
            }
            this.detailPanel.Widgets.Add(header);

            if (!string.IsNullOrEmpty(c.Blueprint.RoleSummary))
            {
                this.detailPanel.Widgets.Add(CreateWrappedLabel(c.Blueprint.RoleSummary, MyraSkin.FontSizeCaption, MyraSkin.TextPrimary, this.detailInnerWidth));
            }

            // 消耗卡片
            int cellW = (this.detailInnerWidth - 12) / 3;
            var costRow = new HorizontalStackPanel { Spacing = 6 };
            costRow.Widgets.Add(CreateMiniCard("需军资", c.FundCost.ToString("#,0"), this.troop.zijin >= c.FundCost ? MyraSkin.TextHighlight : MyraSkin.TextHostile, cellW));
            costRow.Widgets.Add(CreateMiniCard("需军粮", c.Blueprint.FoodDaysCost > 0 ? $"{c.Blueprint.FoodDaysCost}天" : "无", this.troop.Food >= c.FoodCost ? MyraSkin.TextPrimary : MyraSkin.TextHostile, cellW));
            costRow.Widgets.Add(CreateMiniCard("工期", $"{c.Days} 天", MyraSkin.TextFriendly, this.detailInnerWidth - 12 - 2 * cellW));
            this.detailPanel.Widgets.Add(costRow);

            // 目标属性卡片
            int statW = (this.detailInnerWidth - 12) / 3;
            var statRow1 = new HorizontalStackPanel { Spacing = 6 };
            statRow1.Widgets.Add(CreateMiniCard("基础攻击", c.TargetKind.Offence.ToString(), MyraSkin.TextPrimary, statW));
            statRow1.Widgets.Add(CreateMiniCard("基础防御", c.TargetKind.Defence.ToString(), MyraSkin.TextPrimary, statW));
            statRow1.Widgets.Add(CreateMiniCard("射程", c.TargetKind.OffenceRadius > 0 ? $"{c.TargetKind.OffenceRadius} 格" : "无", MyraSkin.TextPrimary, this.detailInnerWidth - 12 - 2 * statW));
            this.detailPanel.Widgets.Add(statRow1);

            var statRow2 = new HorizontalStackPanel { Spacing = 6 };
            statRow2.Widgets.Add(CreateMiniCard("移动力", c.TargetKind.Movability > 0 ? c.TargetKind.Movability.ToString() : "固定", MyraSkin.TextSecondary, statW));
            statRow2.Widgets.Add(CreateMiniCard("破城系数", c.TargetKind.ArchitectureDamageRate > 0 ? $"×{c.TargetKind.ArchitectureDamageRate:0.#}" : "—", c.TargetKind.ArchitectureDamageRate >= 2 ? MyraSkin.TextHighlight : MyraSkin.TextSecondary, statW));
            statRow2.Widgets.Add(CreateMiniCard("架设攻击", c.TargetKind.OffenceOnlyBeforeMove ? "须架设" : "常规", c.TargetKind.OffenceOnlyBeforeMove ? MyraSkin.TextWarning : MyraSkin.TextSecondary, this.detailInnerWidth - 12 - 2 * statW));
            this.detailPanel.Widgets.Add(statRow2);

            if (c.Modifiers.Count > 0)
            {
                this.detailPanel.Widgets.Add(CreateLabel("现场加成", MyraSkin.FontSizeBody, MyraSkin.TextTitle));
                foreach (var mod in c.Modifiers)
                {
                    this.detailPanel.Widgets.Add(CreateWrappedLabel("· " + mod, MyraSkin.FontSizeCaption, MyraSkin.TextFriendly, this.detailInnerWidth));
                }
            }

            if (c.TargetKind.Influences != null && c.TargetKind.Influences.Count > 0)
            {
                this.detailPanel.Widgets.Add(CreateLabel("附带特性", MyraSkin.FontSizeBody, MyraSkin.TextTitle));
                foreach (var inf in c.TargetKind.Influences.Take(5))
                {
                    string desc = string.IsNullOrWhiteSpace(inf.Description) ? inf.Name : $"{inf.Name}：{inf.Description}";
                    this.detailPanel.Widgets.Add(CreateWrappedLabel("· " + desc, MyraSkin.FontSizeCaption, MyraSkin.TextSecondary, this.detailInnerWidth));
                }
            }

            this.detailPanel.Widgets.Add(CreateLabel("构筑校验", MyraSkin.FontSizeBody, MyraSkin.TextTitle));
            if (c.CanBuild)
            {
                this.detailPanel.Widgets.Add(CreateWrappedLabel(
                    "已满足全部条件，开工后本回合结束并进入施工期（防御×0.45、不可反击、火伤×2），请确保友军掩护。",
                    MyraSkin.FontSizeCaption,
                    MyraSkin.TextFriendly,
                    this.detailInnerWidth));
            }
            else
            {
                foreach (var b in c.Blockers)
                {
                    this.detailPanel.Widgets.Add(CreateWrappedLabel("× " + b, MyraSkin.FontSizeCaption, MyraSkin.TextHostile, this.detailInnerWidth));
                }
            }

            this.actionButtonLabel.Text = c.IsUpgrade ? "原地升级" : "开始构筑";
            this.actionButton.Enabled = c.CanBuild;
            MyraSkin.SetButtonLook(this.actionButton, c.CanBuild ? MyraButtonLook.Normal : MyraButtonLook.Disabled);
            this.actionButtonLabel.TextColor = c.CanBuild ? MyraSkin.TextHighlight : MyraSkin.TextSecondary;
            this.actionHintLabel.Text = c.CanBuild
                ? $"实付 {c.FundCost:#,0} 金 · 工期 {c.Days} 天"
                : "尚不满足构筑条件";
            this.actionHintLabel.TextColor = c.CanBuild ? MyraSkin.TextFriendly : MyraSkin.TextHostile;
        }

        private static Widget CreateInlineStat(string label, string value, Color valueColor)
        {
            var panel = new HorizontalStackPanel { Spacing = 5 };
            panel.Widgets.Add(CreateLabel(label, MyraSkin.FontSizeCaption, MyraSkin.TextSecondary));
            panel.Widgets.Add(CreateLabel(value, MyraSkin.FontSizeCaption, valueColor));
            return panel;
        }

        private static Widget CreateMiniCard(string title, string value, Color valueColor, int width)
        {
            return new Panel
            {
                Width = width,
                Height = 48,
                Background = new FrameBrush(MyraSkin.ListRowColor, DividerColor, false),
                Widgets = { CreateCellContent(title, value, MyraSkin.FontSizeBody, valueColor) }
            };
        }

        private static Button CreateSmallFilterButton(string text, int width, Action onClick)
        {
            var lbl = CreateLabel(text, MyraSkin.FontSizeCaption, MyraSkin.TextPrimary);
            lbl.HorizontalAlignment = HorizontalAlignment.Center;
            lbl.VerticalAlignment = VerticalAlignment.Center;
            var btn = new Button
            {
                Width = width,
                Height = 28,
                Content = lbl,
                Background = new SolidBrush(FilterColor),
                OverBackground = new SolidBrush(FilterOverColor),
                PressedBackground = new SolidBrush(FilterOverColor)
            };
            btn.Click += (_, _) => onClick?.Invoke();
            return btn;
        }

        private static string ShortenBlocker(string blocker)
        {
            if (blocker.Contains("军资不足")) return "军资不足";
            if (blocker.Contains("军粮不足")) return "军粮不足";
            if (blocker.Contains("敌城")) return "需近敌城";
            if (blocker.Contains("科技")) return "缺科技";
            if (blocker.Contains("技术")) return "缺技术";
            if (blocker.Contains("智力")) return "智力不足";
            if (blocker.Contains("荒漠") || blocker.Contains("水域") || blocker.Contains("城池格")) return "地形不符";
            if (blocker.Contains("施工中")) return "施工中";
            if (blocker.Contains("先拆毁")) return "需先收装";
            return "条件不足";
        }
    }
}
