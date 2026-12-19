using FontStashSharp;
using GameEnums;
using GameGlobal;
using GameManager;
using GameObjects;
using GameObjects.Conditions;
using GameObjects.FactionDetail;
using GameObjects.TroopDetail;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Myra.Events;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using Platforms;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using static GameManager.MyraWidgets;

namespace WorldOfTheThreeKingdoms.GameScreens
{
    /// <summary>
    /// 编队升级弹窗：整体尺寸、底板与右侧金线页签均对齐城池详情（ArchitectureDetailDialog）。
    /// 左侧为无框待升级编队列表；右侧通过「编队升级」与「升级路线」双页签切换：
    /// 编队升级页以横排兵模卡片与通栏数据带完成选型与升级；
    /// 升级路线页以带兵模小图的多阶树形图完整展示进阶路径、各阶战略资源配额状态与节点快览。
    /// </summary>
    internal class MilitaryLevelUpDialog
    {
        private const int DialogPadding = 28;
        private const int DialogPaddingTop = 7;
        private const int ContentWidth = 924;
        private const int DialogWidth = ContentWidth + 2 * DialogPadding;
        private const int SectionSpacing = 10;
        private const int PanelPadding = 14;
        private const int PanelTitleTop = 12;
        private const int PanelTitleHeight = 28;
        private const int TitleRowHeight = 34;

        private const int LeftColumnWidth = 240;
        private const int RightPanelWidth = ContentWidth - LeftColumnWidth - SectionSpacing;
        private const int LeftInnerWidth = LeftColumnWidth - 2 * PanelPadding;
        private const int RightInnerWidth = RightPanelWidth - 2 * PanelPadding;
        private const int ScrollBarWidth = 18;
        private const int TabButtonWidth = 84;

        private const int MilitaryRowHeight = 56;
        private const int BranchCardHeight = 126;
        private const int BranchCardSpacing = 8;
        private const int SpriteDisplaySize = 80;
        private const int ActionBarHeight = 44;
        private const int ConfirmButtonWidth = 112;

        // 升级路线页树形节点与底部快览栏尺寸
        private const int TreeNodeHeight = 72;
        private const int TreeNodeSpacingY = 6;
        private const int TreeNodeMinWidth = 114;
        private const int TreeSideMargin = 4;
        private const int TreeColGap = 16;
        private const int TreeSpriteSize = 60;
        private const int TreePreviewHeight = 144;
        private const int CombatMethodInfluenceKindId = 320;

        private const int DragThreshold = 6;

        private static readonly Color SoftDividerColor = new Color(58, 76, 86, 150);
        private static readonly Color TreeLineColor = new Color(76, 98, 110);
        private static readonly Color StripFillColor = new Color(20, 30, 38);
        private static readonly Color SubStripFillColor = new Color(15, 24, 31);
        private static readonly Color CardIdleFill = new Color(24, 36, 44);
        private static readonly Color CardHoverFill = new Color(34, 52, 64);
        private static readonly Color CardSelectedFill = new Color(22, 54, 74);
        private static readonly Color CardBlockedFill = new Color(22, 28, 34);
        private static readonly Color CardBlockedHoverFill = new Color(32, 42, 50);
        private static readonly Color RowSelectedFill = new Color(22, 54, 74, 220);
        private static readonly Color RowHoverFill = new Color(44, 64, 76, 120);

        private readonly Architecture architecture;
        private readonly HashSet<Military> recentlyUpgraded = new HashSet<Military>();
        private readonly List<MilitaryItem> militaryItems = new List<MilitaryItem>();
        private readonly List<ScrollViewer> dragViewers = new List<ScrollViewer>();

        private readonly int dialogHeight;
        private readonly int bodyHeight;
        private readonly int innerBodyHeight;

        private int activeTabIndex; // 0 = 编队升级，1 = 升级路线
        private Military selectedMilitary;
        private MilitaryKind selectedUpgradeKind;
        private MilitaryKind selectedRouteKind;

        private Panel mask;
        private Widget root;
        private MyraPopover popover;
        private Label listTitleLabel;
        private VerticalStackPanel militaryListPanel;
        private ScrollViewer militaryListViewer;
        private ScrollViewer treeScrollViewer;
        private Panel rightContainer;
        private ScrollViewer dragViewer;
        private int? dragLastY;
        private int dragDistance;

        private bool CanOperate =>
            this.architecture.BelongedFaction != null
            && this.architecture.BelongedFaction == Session.Current.Scenario.CurrentPlayer
            && Session.Current.Scenario.IsPlayerControlling();

        private MilitaryLevelUpDialog(Architecture architecture)
        {
            this.architecture = architecture;
            Point size = MyraUI.LayoutSize;
            this.dialogHeight = MathHelper.Clamp(size.Y - 2 * 30, 540, 616);
            this.bodyHeight = this.dialogHeight - DialogPaddingTop - DialogPadding - TitleRowHeight - SectionSpacing;
            this.innerBodyHeight = this.bodyHeight - PanelTitleTop - PanelTitleHeight - 6 - PanelPadding;
        }

        public static void Show(Architecture architecture)
        {
            if (architecture == null)
            {
                return;
            }
            var dialog = new MilitaryLevelUpDialog(architecture);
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
                if (Session.MainGame.mainGameScreen.PopUndoneWork().Kind != UndoneWorkKind.SubDialog)
                {
                    throw new Exception("The UndoneWork is not a SubDialog.");
                }
            });
        }

        private Widget Build()
        {
            this.mask = new Panel
            {
                Background = new SolidBrush(new Color(0, 0, 0, 150))
            };
            this.RebuildAll();
            return this.mask;
        }

        private void RebuildAll(Military preferredMilitary = null)
        {
            this.ReloadMilitaryItems();
            this.dragViewers.Clear();
            this.treeScrollViewer = null;
            this.mask.Widgets.Clear();

            Military desired = preferredMilitary ?? this.selectedMilitary;
            MilitaryItem picked = desired != null ? this.militaryItems.FirstOrDefault(x => x.Military == desired) : null;
            if (picked == null)
            {
                picked = this.militaryItems.FirstOrDefault();
            }
            this.SelectMilitaryInternal(picked?.Military);

            var dialog = new VerticalStackPanel
            {
                Width = DialogWidth,
                Spacing = SectionSpacing,
                Padding = new Thickness(DialogPadding, DialogPaddingTop, DialogPadding, DialogPadding),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Background = MyraSkin.PanelBackground
            };
            this.popover = new MyraPopover(this.mask, dialog)
            {
                PlaceBelow = true
            };

            dialog.Widgets.Add(this.BuildTitle());

            var body = new HorizontalStackPanel
            {
                Spacing = SectionSpacing
            };
            body.Widgets.Add(this.BuildLeftPanel());
            body.Widgets.Add(this.BuildRightPanelShell());
            dialog.Widgets.Add(body);

            this.mask.Widgets.Add(dialog);
            this.mask.Widgets.Add(this.popover.Widget);

            this.RefreshLeftList();
            this.RefreshRightPanel();
        }

        private void ReloadMilitaryItems()
        {
            this.militaryItems.Clear();
            foreach (Military m in this.architecture.Militaries)
            {
                if (m?.Kind == null)
                {
                    continue;
                }
                bool hasNext = m.Kind.CanLevelUp && m.Kind.LevelUpKindID.Count > 0;
                bool expAndHealthReady = hasNext && m.InjuryQuantity == 0 && m.Experience >= m.Kind.LevelUpExperience;
                bool wasUpgradedHere = this.recentlyUpgraded.Contains(m);
                if (!expAndHealthReady && !wasUpgradedHere)
                {
                    continue;
                }
                this.militaryItems.Add(this.BuildMilitaryItem(m));
            }

            this.militaryItems.Sort((a, b) =>
            {
                int readyCmp = b.HasReadyTarget.CompareTo(a.HasReadyTarget);
                if (readyCmp != 0) return readyCmp;
                int upgradedCmp = b.JustUpgraded.CompareTo(a.JustUpgraded);
                if (upgradedCmp != 0) return upgradedCmp;
                return b.Military.Quantity.CompareTo(a.Military.Quantity);
            });
        }

        private MilitaryItem BuildMilitaryItem(Military m)
        {
            var allKinds = Session.Current.Scenario.GameCommonData.AllMilitaryKinds;
            var directChecks = new List<TargetCheck>();
            if (m.Kind.CanLevelUp && m.Kind.LevelUpKindID.Count > 0)
            {
                foreach (int targetId in m.Kind.LevelUpKindID)
                {
                    if (allKinds.TryGetValue(targetId, out MilitaryKind targetKind))
                    {
                        directChecks.Add(this.EvaluateDirectUpgrade(m, targetKind));
                    }
                }
            }

            bool hasNext = directChecks.Count > 0;
            bool hasReady = directChecks.Any(x => x.CanUpgradeNow);
            bool justUpgraded = this.recentlyUpgraded.Contains(m);

            string badge;
            Color badgeColor;
            if (!hasNext)
            {
                badge = "已升满";
                badgeColor = MyraSkin.TextFriendly;
            }
            else if (hasReady)
            {
                int readyCnt = directChecks.Count(x => x.CanUpgradeNow);
                if (directChecks.Count > 1 && readyCnt < directChecks.Count)
                {
                    badge = $"{readyCnt} / {directChecks.Count}可升";
                    badgeColor = MyraSkin.TextWarning;
                }
                else
                {
                    badge = "";
                    badgeColor = MyraSkin.TextFriendly;
                }
            }
            else if (m.Experience < m.Kind.LevelUpExperience)
            {
                badge = justUpgraded ? "已升级" : "缺经验";
                badgeColor = justUpgraded ? MyraSkin.TextFriendly : MyraSkin.TextWarning;
            }
            else
            {
                TargetCheck first = directChecks.FirstOrDefault();
                badge = first?.ShortBlocker ?? "不可升";
                badgeColor = MyraSkin.TextHostile;
            }

            return new MilitaryItem(m, directChecks, hasReady, justUpgraded && !hasReady, badge, badgeColor);
        }

        private void SelectMilitaryInternal(Military military)
        {
            this.selectedMilitary = military;
            this.selectedUpgradeKind = null;
            this.selectedRouteKind = null;

            MilitaryItem item = this.GetSelectedItem();
            if (item == null)
            {
                return;
            }

            if (item.DirectChecks.Count > 0)
            {
                TargetCheck preferred = item.DirectChecks.FirstOrDefault(x => x.CanUpgradeNow) ?? item.DirectChecks[0];
                this.selectedUpgradeKind = preferred.Target;
                this.selectedRouteKind = preferred.Target;
            }
            else
            {
                this.selectedRouteKind = item.Military.Kind;
            }
        }

        private MilitaryItem GetSelectedItem()
        {
            return this.selectedMilitary == null
                ? null
                : this.militaryItems.FirstOrDefault(x => x.Military == this.selectedMilitary);
        }

        private Widget BuildTitle()
        {
            var row = new Panel
            {
                Height = TitleRowHeight
            };
            Label title = CreateLabel($"{this.architecture.Name} · 编队升级", MyraSkin.FontSizeTitle, MyraSkin.TextTitle);
            title.HorizontalAlignment = HorizontalAlignment.Center;
            title.VerticalAlignment = VerticalAlignment.Center;
            row.Widgets.Add(title);

            Button close = CreateCloseButton(this.Close);
            close.VerticalAlignment = VerticalAlignment.Center;
            row.Widgets.Add(close);
            return row;
        }

        // 左栏：无框编队列表，选中仅用柔和底色与左侧金色竖条标识
        private Widget BuildLeftPanel()
        {
            var panel = new VerticalStackPanel
            {
                Width = LeftColumnWidth,
                Height = this.bodyHeight,
                Spacing = 6,
                Padding = new Thickness(PanelPadding, PanelTitleTop, PanelPadding, PanelPadding),
                Background = MyraSkin.PanelBackground
            };

            var titleRow = new Panel
            {
                Height = PanelTitleHeight
            };
            this.listTitleLabel = CreateLabel("待升级编队", MyraSkin.FontSizePrimary, MyraSkin.TextTitle);
            this.listTitleLabel.VerticalAlignment = VerticalAlignment.Top;
            titleRow.Widgets.Add(this.listTitleLabel);
            panel.Widgets.Add(titleRow);

            this.militaryListPanel = new VerticalStackPanel
            {
                Spacing = 0
            };
            this.militaryListViewer = new ScrollViewer
            {
                Content = this.militaryListPanel,
                ShowHorizontalScrollBar = false,
                Height = this.innerBodyHeight
            };
            this.dragViewers.Add(this.militaryListViewer);
            panel.Widgets.Add(this.militaryListViewer);

            return panel;
        }

        private void RefreshLeftList()
        {
            this.militaryListPanel.Widgets.Clear();
            this.listTitleLabel.Text = $"待升级编队（{this.militaryItems.Count}）";

            int rowWidth = LeftInnerWidth - ScrollBarWidth;
            if (this.militaryItems.Count == 0)
            {
                this.militaryListPanel.Widgets.Add(CreateWrappedLabel("当前没有待升级编队。", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary, rowWidth));
                return;
            }

            for (int i = 0; i < this.militaryItems.Count; i++)
            {
                if (i > 0)
                {
                    this.militaryListPanel.Widgets.Add(new Panel
                    {
                        Width = rowWidth,
                        Height = 1,
                        Background = new SolidBrush(SoftDividerColor)
                    });
                }
                this.militaryListPanel.Widgets.Add(this.CreateMilitaryRow(this.militaryItems[i], rowWidth));
            }
        }

        private Widget CreateMilitaryRow(MilitaryItem item, int rowWidth)
        {
            Military m = item.Military;
            bool isSelected = m == this.selectedMilitary;

            var rootRow = new Panel
            {
                Width = rowWidth,
                Height = MilitaryRowHeight
            };

            if (isSelected)
            {
                rootRow.Widgets.Add(new Panel
                {
                    Width = 3,
                    Height = MilitaryRowHeight - 10,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Center,
                    Background = new SolidBrush(MyraSkin.TextHighlight)
                });
            }

            var content = new VerticalStackPanel
            {
                Width = rowWidth - 18,
                Spacing = 4,
                Left = 10,
                VerticalAlignment = VerticalAlignment.Center
            };

            var line1 = new Panel();
            line1.Widgets.Add(CreateLabel(
                m.Name,
                MyraSkin.FontSizeBody,
                isSelected ? MyraSkin.TextHighlight : item.HasReadyTarget ? MyraSkin.TextPrimary : MyraSkin.TextSecondary));
            if (!string.IsNullOrEmpty(item.StatusBadge))
            {
                Label badgeLbl = CreateLabel(item.StatusBadge, MyraSkin.FontSizeMicro, item.StatusColor);
                badgeLbl.HorizontalAlignment = HorizontalAlignment.Right;
                badgeLbl.VerticalAlignment = VerticalAlignment.Center;
                line1.Widgets.Add(badgeLbl);
            }
            content.Widgets.Add(line1);

            var line2 = new Panel();
            line2.Widgets.Add(CreateLabel($"兵 {m.Quantity:#,0}", MyraSkin.FontSizeMicro, MyraSkin.TextSecondary));
            string expText = item.DirectChecks.Count > 0
                ? $"经 {m.Experience} / {m.Kind.LevelUpExperience}"
                : $"经 {m.Experience}";
            Label expLbl = CreateLabel(expText, MyraSkin.FontSizeMicro, MyraSkin.TextSecondary);
            expLbl.HorizontalAlignment = HorizontalAlignment.Right;
            line2.Widgets.Add(expLbl);
            content.Widgets.Add(line2);

            rootRow.Widgets.Add(content);

            IBrush normal = isSelected ? new SolidBrush(RowSelectedFill) : Transparent;
            IBrush over = new SolidBrush(isSelected ? RowSelectedFill : RowHoverFill);
            var button = new Button
            {
                Content = rootRow,
                Width = rowWidth,
                Height = MilitaryRowHeight,
                Background = normal,
                FocusedBackground = normal,
                OverBackground = over,
                PressedBackground = over
            };
            button.Click += (sender, args) =>
            {
                if (this.dragDistance > DragThreshold) return;
                this.SelectMilitaryInternal(m);
                this.RefreshLeftList();
                this.RefreshRightPanel();
            };
            return button;
        }

        private Widget BuildRightPanelShell()
        {
            this.rightContainer = new Panel
            {
                Width = RightPanelWidth,
                Height = this.bodyHeight,
                Padding = new Thickness(PanelPadding, PanelTitleTop, PanelPadding, PanelPadding),
                Background = MyraSkin.PanelBackground
            };
            return this.rightContainer;
        }

        private void RefreshRightPanel(bool preserveTreeScroll = false)
        {
            Point savedTreeScroll = preserveTreeScroll && this.treeScrollViewer != null
                ? this.treeScrollViewer.ScrollPosition
                : Point.Zero;
            this.popover?.Hide();
            this.treeScrollViewer = null;
            this.rightContainer.Widgets.Clear();
            this.dragViewers.RemoveAll(v => v != this.militaryListViewer);

            MilitaryItem item = this.GetSelectedItem();
            var stack = new VerticalStackPanel
            {
                Width = RightInnerWidth,
                Spacing = 6
            };

            // 顶部页签栏：复刻城池详情右侧「金字压金线」页签风格
            stack.Widgets.Add(this.BuildRightTabHeader(item));

            if (item == null)
            {
                stack.Widgets.Add(CreateWrappedLabel("当前城池暂无待升级编队。", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary, RightInnerWidth));
                this.rightContainer.Widgets.Add(stack);
                return;
            }

            if (this.activeTabIndex == 0)
            {
                stack.Widgets.Add(this.BuildUpgradeTabBody(item));
            }
            else
            {
                stack.Widgets.Add(this.BuildRouteTabBody(item, preserveTreeScroll ? savedTreeScroll : Point.Zero));
            }

            this.rightContainer.Widgets.Add(stack);
        }

        private Widget BuildRightTabHeader(MilitaryItem item)
        {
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
            tabRow.Widgets.Add(this.CreateTabButton("编队升级", 0));
            tabRow.Widgets.Add(this.CreateTabButton("升级路线", 1));
            headerRow.Widgets.Add(tabRow);

            if (item != null)
            {
                Military m = item.Military;
                string meta = $"{m.Name}  ·  兵力 {m.Quantity:#,0} / {m.MaxScale:#,0}  ·  经验 {m.Experience}" + (item.DirectChecks.Count > 0 ? $" / {m.Kind.LevelUpExperience}" : "");
                Label metaLbl = CreateLabel(meta, MyraSkin.FontSizeCaption, MyraSkin.TextSecondary);
                metaLbl.HorizontalAlignment = HorizontalAlignment.Right;
                metaLbl.VerticalAlignment = VerticalAlignment.Center;
                headerRow.Widgets.Add(metaLbl);
            }

            return headerRow;
        }

        private Button CreateTabButton(string title, int index)
        {
            bool isSelected = this.activeTabIndex == index;
            SpriteFontBase font = TextManager.GetFont(MyraSkin.FontSizePrimary);
            int width = Math.Max(TabButtonWidth, (int)Math.Ceiling(font.MeasureString(title).X) + 28);

            var label = new Label
            {
                Text = title,
                Font = font,
                TextColor = isSelected ? MyraSkin.TextTitle : MyraSkin.TextSecondary,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            var line = new Panel
            {
                Height = 3,
                VerticalAlignment = VerticalAlignment.Bottom,
                Background = new SolidBrush(isSelected ? MyraSkin.TextHighlight : Color.Transparent)
            };

            var content = new Panel();
            content.Widgets.Add(label);
            content.Widgets.Add(line);

            var button = new Button
            {
                Content = content,
                Width = width,
                Height = PanelTitleHeight,
                Background = Transparent,
                FocusedBackground = Transparent,
                PressedBackground = Transparent,
                OverBackground = new SolidBrush(RowHoverFill)
            };
            button.Click += (sender, args) =>
            {
                if (this.activeTabIndex == index) return;
                this.activeTabIndex = index;
                this.RefreshRightPanel();
            };
            return button;
        }

        #region 页签一：编队升级

        private Widget BuildUpgradeTabBody(MilitaryItem item)
        {
            var stack = new VerticalStackPanel
            {
                Width = RightInnerWidth,
                Spacing = 8
            };

            int usedHeight = 0;
            if (item.DirectChecks.Count > 0)
            {
                stack.Widgets.Add(this.BuildBranchCards(item));
                usedHeight += BranchCardHeight + 8;

                stack.Widgets.Add(new Panel
                {
                    Width = RightInnerWidth,
                    Height = 1,
                    Background = new SolidBrush(SoftDividerColor)
                });
                usedHeight += 1 + 8;
            }

            int detailHeight = Math.Max(150, this.innerBodyHeight - usedHeight - ActionBarHeight - 8);
            var detailContent = new VerticalStackPanel
            {
                Spacing = 6
            };
            int detailTextWidth = RightInnerWidth - ScrollBarWidth - 2;
            this.FillTargetDetail(detailContent, item, detailTextWidth);

            var detailViewer = new ScrollViewer
            {
                Content = detailContent,
                ShowHorizontalScrollBar = false,
                Height = detailHeight
            };
            this.dragViewers.Add(detailViewer);
            stack.Widgets.Add(detailViewer);

            stack.Widgets.Add(this.BuildActionBar(item));
            return stack;
        }

        private Widget BuildBranchCards(MilitaryItem item)
        {
            var checks = item.DirectChecks;
            int count = checks.Count;
            int cardWidth = count <= 3
                ? Math.Min(212, (RightInnerWidth - (count - 1) * BranchCardSpacing) / Math.Max(1, count))
                : (RightInnerWidth - (count - 1) * BranchCardSpacing) / count;

            var row = new HorizontalStackPanel
            {
                Spacing = BranchCardSpacing,
                Height = BranchCardHeight,
                HorizontalAlignment = count <= 3 ? HorizontalAlignment.Left : HorizontalAlignment.Stretch
            };

            foreach (TargetCheck check in checks)
            {
                row.Widgets.Add(this.CreateBranchCard(check, cardWidth));
            }
            return row;
        }

        private Widget CreateBranchCard(TargetCheck check, int width)
        {
            MilitaryKind target = check.Target;
            bool isSelected = this.selectedUpgradeKind == target;
            bool canUpgrade = check.CanUpgradeNow;

            var card = new Panel
            {
                Width = width,
                Height = BranchCardHeight
            };

            var content = new VerticalStackPanel
            {
                Spacing = 4,
                Padding = new Thickness(6, 6, 6, 10),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            Widget sprite = CreateTroopSpriteWidget(target, SpriteDisplaySize, canUpgrade);
            sprite.HorizontalAlignment = HorizontalAlignment.Center;
            content.Widgets.Add(sprite);

            Color nameColor = isSelected
                ? MyraSkin.TextHighlight
                : canUpgrade ? MyraSkin.TextPrimary : MyraSkin.TextSecondary;
            Label nameLbl = CreateLabel(target.Name, MyraSkin.FontSizeBody, nameColor);
            nameLbl.HorizontalAlignment = HorizontalAlignment.Center;
            content.Widgets.Add(nameLbl);

            card.Widgets.Add(content);

            // 仅在不可升级或占用战略资源配额时于右上角显示极简角标，不挤占兵模展示空间
            string cornerText = null;
            Color cornerColor = MyraSkin.TextFriendly;
            if (!canUpgrade)
            {
                cornerText = check.ShortBlocker;
                cornerColor = check.BlockedOnlyByExp ? MyraSkin.TextWarning : MyraSkin.TextHostile;
            }
            else
            {
                string poolTag = GetPoolShortTag(target.ID);
                if (!string.IsNullOrEmpty(poolTag))
                {
                    cornerText = poolTag;
                    cornerColor = MyraSkin.TextFriendly;
                }
            }
            if (!string.IsNullOrEmpty(cornerText))
            {
                Label cornerLbl = CreateLabel(cornerText, MyraSkin.FontSizeMicro, cornerColor);
                cornerLbl.HorizontalAlignment = HorizontalAlignment.Right;
                cornerLbl.VerticalAlignment = VerticalAlignment.Top;
                cornerLbl.Margin = new Thickness(0, 5, 7, 0);
                card.Widgets.Add(cornerLbl);
            }

            if (isSelected)
            {
                card.Widgets.Add(new Panel
                {
                    Width = width,
                    Height = 3,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Background = new SolidBrush(MyraSkin.TextHighlight)
                });
            }

            Color normalColor = isSelected
                ? CardSelectedFill
                : canUpgrade ? CardIdleFill : CardBlockedFill;
            Color hoverColor = isSelected
                ? CardSelectedFill
                : canUpgrade ? CardHoverFill : CardBlockedHoverFill;

            var button = new Button
            {
                Content = card,
                Width = width,
                Height = BranchCardHeight,
                Background = new SolidBrush(normalColor),
                FocusedBackground = new SolidBrush(normalColor),
                OverBackground = new SolidBrush(hoverColor),
                PressedBackground = new SolidBrush(hoverColor)
            };
            button.Click += (sender, args) =>
            {
                if (this.dragDistance > DragThreshold) return;
                this.selectedUpgradeKind = target;
                this.selectedRouteKind = target;
                this.RefreshRightPanel();
            };
            return button;
        }

        private void FillTargetDetail(VerticalStackPanel panel, MilitaryItem item, int width)
        {
            Military m = item.Military;
            MilitaryKind curKind = m.Kind;
            MilitaryKind target = this.selectedUpgradeKind ?? curKind;
            TargetCheck directCheck = item.DirectChecks.FirstOrDefault(x => x.Target == target);
            bool isDirect = directCheck != null;

            var (tags, prose) = ParseKindDescription(target);
            var combatMethods = ExtractCombatMethods(target);
            var tagWidgets = new List<Widget>();
            foreach (string t in tags)
            {
                tagWidgets.Add(CreateKindTag(t, isBlocked: false, onDarkStrip: false));
            }
            foreach (CombatMethod cm in combatMethods)
            {
                tagWidgets.Add(this.CreateCombatMethodTag(cm, onDarkStrip: false));
            }
            if (isDirect && !directCheck.CanUpgradeNow)
            {
                tagWidgets.Add(CreateKindTag("当前不可升级", isBlocked: true, onDarkStrip: false));
            }

            // 有上方兵种卡片时去掉重复的「刀兵 步兵」标题行，仅保留精简标签与战法标签；已满阶无卡片时仍显示兵种名
            if (!isDirect)
            {
                var headRow = new HorizontalStackPanel { Spacing = 6 };
                Label nameLbl = CreateLabel(target.Name, MyraSkin.FontSizeLead, MyraSkin.TextHighlight);
                nameLbl.VerticalAlignment = VerticalAlignment.Center;
                nameLbl.Margin = new Thickness(0, 0, 10, 0);
                headRow.Widgets.Add(nameLbl);
                foreach (Widget chip in tagWidgets)
                {
                    headRow.Widgets.Add(chip);
                }
                panel.Widgets.Add(headRow);
            }
            else if (tagWidgets.Count > 0)
            {
                panel.Widgets.Add(CreateWidgetTagFlow(tagWidgets, width));
            }

            if (!string.IsNullOrEmpty(prose))
            {
                panel.Widgets.Add(CreateWrappedLabel(prose, MyraSkin.FontSizeCaption, CaptionColor, width));
            }

            panel.Widgets.Add(this.CreateMetricBar(m, target, isDirect, width));

            if (isDirect)
            {
                AddCompactConditions(panel, "升级条件", directCheck.ConditionItems, width);
                if (!string.IsNullOrEmpty(directCheck.ResourceGuidance))
                {
                    panel.Widgets.Add(CreateWrappedLabel(directCheck.ResourceGuidance, MyraSkin.FontSizeCaption, MyraSkin.TextWarning, width));
                }
            }
            else if (item.DirectChecks.Count == 0)
            {
                panel.Widgets.Add(CreateWrappedLabel("该编队已升至顶阶兵种。", MyraSkin.FontSizeCaption, MyraSkin.TextFriendly, width));
            }

            var traits = GetAttackTraits(target);
            if (traits.Count > 0)
            {
                var traitRow = new HorizontalStackPanel { Spacing = 8 };
                traitRow.Widgets.Add(CreateLabel("攻击特性", MyraSkin.FontSizeCaption, MyraSkin.TextTitle));
                traitRow.Widgets.Add(CreateWrappedLabel(string.Join("  ·  ", traits), MyraSkin.FontSizeBody, MyraSkin.TextPrimary, width - 74));
                panel.Widgets.Add(traitRow);
            }

            var passiveInfs = target.Influences?.Where(x => !IsCombatMethodUnlock(x)).ToList();
            if (passiveInfs != null && passiveInfs.Count > 0)
            {
                AddCompactInfluences(panel, passiveInfs, width);
            }
        }

        private Widget CreateMetricBar(Military m, MilitaryKind target, bool isDirect, int width)
        {
            MilitaryKind cur = m.Kind;
            int offDelta = target.Offence - cur.Offence;
            int defDelta = target.Defence - cur.Defence;
            string offVal = target == cur ? target.Offence.ToString() : $"{target.Offence} ({FormatDelta(offDelta)})";
            string defVal = target == cur ? target.Defence.ToString() : $"{target.Defence} ({FormatDelta(defDelta)})";

            string lastTitle;
            string lastVal;
            if (isDirect && cur.MinScale > 0)
            {
                int afterQty = (m.Quantity * target.MinScale) / cur.MinScale;
                int afterExp = Math.Max(0, ((m.Experience - cur.LevelUpExperience) * target.MinScale) / cur.MinScale);
                lastTitle = "升后兵力 / 经验";
                lastVal = $"{afterQty:#,0} / {afterExp}";
            }
            else
            {
                lastTitle = "规模上限";
                lastVal = $"{target.MaxScale:#,0}";
            }

            var cols = new (string Title, string Value, Color Color)[]
            {
                ("攻击", offVal, DeltaColor(offDelta)),
                ("防御", defVal, DeltaColor(defDelta)),
                ("行动 / 射程", $"{target.Movability} / {target.OffenceRadius}", MyraSkin.TextPrimary),
                ("千兵月粮 / 饷", $"{FormatShort(target.EffectiveFoodPer1000Soldiers)} / {FormatShort(target.EffectiveFundPer1000Soldiers)}", MyraSkin.TextSecondary),
                (lastTitle, lastVal, MyraSkin.TextHighlight)
            };

            const int barHeight = 52;
            int colWidth = (width - (cols.Length - 1)) / cols.Length;

            var bar = new HorizontalStackPanel
            {
                Width = width,
                Height = barHeight,
                Background = new SolidBrush(StripFillColor)
            };

            for (int i = 0; i < cols.Length; i++)
            {
                if (i > 0)
                {
                    bar.Widgets.Add(new Panel
                    {
                        Width = 1,
                        Height = barHeight - 16,
                        VerticalAlignment = VerticalAlignment.Center,
                        Background = new SolidBrush(SoftDividerColor)
                    });
                }

                var cell = new VerticalStackPanel
                {
                    Width = colWidth,
                    Spacing = 3,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Label t = CreateLabel(cols[i].Title, MyraSkin.FontSizeMicro, MyraSkin.TextSecondary);
                t.HorizontalAlignment = HorizontalAlignment.Center;
                cell.Widgets.Add(t);

                Label v = CreateLabel(cols[i].Value, MyraSkin.FontSizeBody, cols[i].Color);
                v.HorizontalAlignment = HorizontalAlignment.Center;
                cell.Widgets.Add(v);

                bar.Widgets.Add(cell);
            }

            return bar;
        }

        private Widget BuildActionBar(MilitaryItem item)
        {
            var wrapper = new VerticalStackPanel { Spacing = 6 };
            wrapper.Widgets.Add(new Panel
            {
                Width = RightInnerWidth,
                Height = 1,
                Background = new SolidBrush(SoftDividerColor)
            });

            var row = new Panel { Height = ActionBarHeight - 7 };

            TargetCheck directCheck = this.selectedUpgradeKind != null
                ? item.DirectChecks.FirstOrDefault(x => x.Target == this.selectedUpgradeKind)
                : null;

            bool canClick = this.CanOperate && directCheck != null && directCheck.CanUpgradeNow;
            string hintText;
            Color hintColor;
            if (!this.CanOperate)
            {
                hintText = "当前非己方操作回合。";
                hintColor = MyraSkin.TextSecondary;
            }
            else if (item.DirectChecks.Count == 0)
            {
                hintText = "该编队已升至顶阶。";
                hintColor = MyraSkin.TextFriendly;
            }
            else if (directCheck == null)
            {
                hintText = "请选择上方下一阶兵种卡片。";
                hintColor = MyraSkin.TextWarning;
            }
            else if (directCheck.CanUpgradeNow)
            {
                string retPop = directCheck.ReturnedPopulation > 0 ? $"，退回兵役 {directCheck.ReturnedPopulation:#,0}" : "";
                hintText = $"{item.Military.Kind.Name} → {directCheck.Target.Name}（升后兵力 {directCheck.AfterQuantity:#,0}{retPop}）";
                hintColor = MyraSkin.TextFriendly;
            }
            else
            {
                hintText = "不可升级：" + string.Join("；", directCheck.BlockerSummary);
                hintColor = directCheck.BlockedOnlyByExp ? MyraSkin.TextWarning : MyraSkin.TextHostile;
            }

            Label hintLabel = CreateWrappedLabel(hintText, MyraSkin.FontSizeCaption, hintColor, RightInnerWidth - ConfirmButtonWidth - 12);
            hintLabel.VerticalAlignment = VerticalAlignment.Center;
            row.Widgets.Add(hintLabel);

            Button confirmBtn = MyraSkin.CreateButton("确认升级", ConfirmButtonWidth, out Label btnLabel);
            confirmBtn.HorizontalAlignment = HorizontalAlignment.Right;
            confirmBtn.VerticalAlignment = VerticalAlignment.Center;
            confirmBtn.Enabled = canClick;
            MyraSkin.SetButtonLook(confirmBtn, canClick ? MyraButtonLook.Normal : MyraButtonLook.Disabled);
            btnLabel.TextColor = canClick ? MyraSkin.TextHighlight : MyraSkin.TextSecondary;

            if (canClick)
            {
                Military targetMilitary = item.Military;
                MilitaryKind targetKind = directCheck.Target;
                confirmBtn.Click += (sender, args) =>
                {
                    TargetCheck recheck = this.EvaluateDirectUpgrade(targetMilitary, targetKind);
                    if (!this.CanOperate || !recheck.CanUpgradeNow)
                    {
                        this.RebuildAll(targetMilitary);
                        return;
                    }
                    this.architecture.LevelUpMilitary(targetMilitary, targetKind);
                    this.recentlyUpgraded.Add(targetMilitary);
                    this.RebuildAll(targetMilitary);
                };
            }

            row.Widgets.Add(confirmBtn);
            wrapper.Widgets.Add(row);
            return wrapper;
        }

        #endregion

        #region 页签二：升级路线（带兵模小图的多阶树 + 节点快览栏）

        private Widget BuildRouteTabBody(MilitaryItem item, Point initialScroll)
        {
            var stack = new VerticalStackPanel
            {
                Width = RightInnerWidth,
                Spacing = 8
            };

            int treeViewportHeight = Math.Max(180, this.innerBodyHeight - TreePreviewHeight - 17);
            stack.Widgets.Add(this.BuildRouteTreeCanvas(item, treeViewportHeight, initialScroll));

            stack.Widgets.Add(new Panel
            {
                Width = RightInnerWidth,
                Height = 1,
                Background = new SolidBrush(SoftDividerColor)
            });

            stack.Widgets.Add(this.BuildRoutePreviewPanel(item));
            return stack;
        }

        /// <summary>
        /// 构建「祖先链 + 当前兵种完整后续子树」：
        /// 1 阶兵种可纵览本系全部分支至顶阶；2/3 阶兵种聚焦自身来路与所有可选后续路径。
        /// </summary>
        private Widget BuildRouteTreeCanvas(MilitaryItem item, int viewportHeight, Point initialScroll)
        {
            var all = Session.Current.Scenario.GameCommonData.AllMilitaryKinds;
            MilitaryKind curKind = item.Military.Kind;

            // 向上回溯单条祖先链，避免把已无法转职的旁支混入视野
            var ancestors = new List<MilitaryKind>();
            var visitedUp = new HashSet<int> { curKind.ID };
            MilitaryKind probe = curKind;
            while (ancestors.Count < 4)
            {
                MilitaryKind parent = all.Values
                    .Where(x => x.CanLevelUp && x.LevelUpKindID.Contains(probe.ID) && !visitedUp.Contains(x.ID))
                    .OrderBy(x => x.ID)
                    .FirstOrDefault();
                if (parent == null) break;
                ancestors.Insert(0, parent);
                visitedUp.Add(parent.ID);
                probe = parent;
            }

            // 向下递归构建完整后续子树
            var visitedDown = new HashSet<int>(visitedUp);
            RouteTreeNode BuildSubtree(MilitaryKind kind, int depth)
            {
                var node = new RouteTreeNode(kind, depth);
                if (kind.CanLevelUp && kind.LevelUpKindID.Count > 0 && depth < 6)
                {
                    foreach (int childId in kind.LevelUpKindID)
                    {
                        if (all.TryGetValue(childId, out MilitaryKind child) && !visitedDown.Contains(childId))
                        {
                            visitedDown.Add(childId);
                            node.Children.Add(BuildSubtree(child, depth + 1));
                            visitedDown.Remove(childId);
                        }
                    }
                }
                return node;
            }

            RouteTreeNode currentNode = BuildSubtree(curKind, ancestors.Count);

            // 把祖先链串联到 currentNode 之前，形成统一单根树
            RouteTreeNode rootNode = currentNode;
            for (int i = ancestors.Count - 1; i >= 0; i--)
            {
                var ancNode = new RouteTreeNode(ancestors[i], i);
                ancNode.Children.Add(rootNode);
                rootNode = ancNode;
            }

            // 计算最大深度（列数）与叶子垂直位置（每片叶子占一行，父节点居中对齐其子集）
            int maxDepth = 0;
            int leafCounter = 0;
            int LayoutTree(RouteTreeNode node)
            {
                if (node.Depth > maxDepth) maxDepth = node.Depth;
                if (node.Children.Count == 0)
                {
                    int centerY = 8 + leafCounter * (TreeNodeHeight + TreeNodeSpacingY) + TreeNodeHeight / 2;
                    leafCounter++;
                    node.CenterY = centerY;
                    return centerY;
                }
                int firstY = int.MaxValue;
                int lastY = int.MinValue;
                foreach (RouteTreeNode child in node.Children)
                {
                    int cy = LayoutTree(child);
                    if (cy < firstY) firstY = cy;
                    if (cy > lastY) lastY = cy;
                }
                node.CenterY = (firstY + lastY) / 2;
                return node.CenterY;
            }

            LayoutTree(rootNode);

            int colCount = maxDepth + 1;
            int contentHeight = Math.Max(viewportHeight, leafCounter * (TreeNodeHeight + TreeNodeSpacingY) + 12);
            bool needsScroll = contentHeight > viewportHeight;
            int canvasWidth = needsScroll ? RightInnerWidth - ScrollBarWidth : RightInnerWidth;

            // 按全树最宽节点紧贴测宽并统一全树等宽，既保持四列整齐韵律，又消除多余右侧留白
            SpriteFontBase nameFont = TextManager.GetFont(MyraSkin.FontSizeCaption);
            SpriteFontBase subFont = TextManager.GetFont(MyraSkin.FontSizeMicro);
            int maxNeededWidth = TreeNodeMinWidth;
            var nodeInfoCache = new Dictionary<RouteTreeNode, TreeNodeDisplay>();
            void MeasureNodeWidths(RouteTreeNode node)
            {
                TreeNodeDisplay info = this.BuildTreeNodeDisplay(item, node.Kind, node.Depth, ancestors.Count);
                nodeInfoCache[node] = info;
                float textW = nameFont.MeasureString(node.Kind.Name).X;
                if (!string.IsNullOrEmpty(info.SubText))
                {
                    textW = Math.Max(textW, subFont.MeasureString(info.SubText).X);
                }
                if (!string.IsNullOrEmpty(info.SubText2))
                {
                    textW = Math.Max(textW, subFont.MeasureString(info.SubText2).X);
                }
                int leftPad = info.IsCurrent ? 6 : 4;
                int needed = leftPad + TreeSpriteSize + 5 + (int)Math.Ceiling(textW) + 7;
                if (needed > maxNeededWidth)
                {
                    maxNeededWidth = needed;
                }
                foreach (RouteTreeNode child in node.Children)
                {
                    MeasureNodeWidths(child);
                }
            }
            MeasureNodeWidths(rootNode);

            int usableWidth = canvasWidth - 2 * TreeSideMargin;
            int maxUniformWidth = (usableWidth - Math.Max(0, colCount - 1) * TreeColGap) / Math.Max(1, colCount);
            int nodeWidth = Math.Min(maxNeededWidth, maxUniformWidth);

            int maxColGap = colCount >= 4 ? 56 : (colCount == 3 ? 76 : 88);
            int colGap = colCount > 1
                ? MathHelper.Clamp((usableWidth - colCount * nodeWidth) / (colCount - 1), TreeColGap, maxColGap)
                : 0;
            int totalTreeWidth = colCount * nodeWidth + (colCount - 1) * colGap;
            int startX = Math.Max(TreeSideMargin, (canvasWidth - totalTreeWidth) / 2);
            int verticalOffset = needsScroll ? 0 : Math.Max(0, (viewportHeight - (leafCounter * (TreeNodeHeight + TreeNodeSpacingY) - TreeNodeSpacingY + 16)) / 2);

            var canvas = new Panel
            {
                Width = canvasWidth,
                Height = contentHeight
            };

            // 先画连线，再画节点
            void DrawEdges(RouteTreeNode node)
            {
                if (node.Children.Count == 0) return;
                int fromX = startX + node.Depth * (nodeWidth + colGap) + nodeWidth;
                int toX = startX + (node.Depth + 1) * (nodeWidth + colGap);
                int trunkX = (fromX + toX) / 2;
                int parentY = node.CenterY + verticalOffset;

                int minY = parentY;
                int maxY = parentY;
                AddLine(canvas, fromX, parentY, trunkX - fromX, 1, TreeLineColor);
                foreach (RouteTreeNode child in node.Children)
                {
                    int childY = child.CenterY + verticalOffset;
                    if (childY < minY) minY = childY;
                    if (childY > maxY) maxY = childY;
                    AddLine(canvas, trunkX, childY, toX - trunkX, 1, TreeLineColor);
                }
                if (maxY > minY)
                {
                    AddLine(canvas, trunkX, minY, 1, maxY - minY + 1, TreeLineColor);
                }

                foreach (RouteTreeNode child in node.Children)
                {
                    DrawEdges(child);
                }
            }

            void DrawNodes(RouteTreeNode node)
            {
                int x = startX + node.Depth * (nodeWidth + colGap);
                int y = node.CenterY + verticalOffset - TreeNodeHeight / 2;
                Place(canvas, this.CreateTreeNodeWidget(node.Kind, nodeInfoCache[node], nodeWidth), x, y);
                foreach (RouteTreeNode child in node.Children)
                {
                    DrawNodes(child);
                }
            }

            DrawEdges(rootNode);
            DrawNodes(rootNode);

            if (!needsScroll)
            {
                canvas.Height = viewportHeight;
                return canvas;
            }

            this.treeScrollViewer = new ScrollViewer
            {
                Content = canvas,
                ShowHorizontalScrollBar = false,
                Height = viewportHeight
            };
            if (initialScroll.Y > 0)
            {
                this.treeScrollViewer.ScrollPosition = initialScroll;
            }
            this.dragViewers.Add(this.treeScrollViewer);
            return this.treeScrollViewer;
        }

        private readonly struct TreeNodeDisplay
        {
            public readonly bool IsCurrent;
            public readonly bool IsDirect;
            public readonly bool IsSelected;
            public readonly bool SpriteActive;
            public readonly string SubText;
            public readonly string SubText2;
            public readonly Color SubColor;
            public readonly Color SubColor2;

            public TreeNodeDisplay(bool isCurrent, bool isDirect, bool isSelected, bool spriteActive, string subText, string subText2, Color subColor, Color subColor2)
            {
                this.IsCurrent = isCurrent;
                this.IsDirect = isDirect;
                this.IsSelected = isSelected;
                this.SpriteActive = spriteActive;
                this.SubText = subText;
                this.SubText2 = subText2;
                this.SubColor = subColor;
                this.SubColor2 = subColor2;
            }
        }

        private TreeNodeDisplay BuildTreeNodeDisplay(MilitaryItem item, MilitaryKind kind, int depth, int currentDepth)
        {
            bool isCurrent = kind == item.Military.Kind;
            bool isAncestor = depth < currentDepth;
            TargetCheck directCheck = item.DirectChecks.FirstOrDefault(x => x.Target == kind);
            bool isDirect = directCheck != null;
            bool isSelected = this.selectedRouteKind == kind;

            // 副行：突出实时状态或战略资源编制；攻防分行排布以配合紧凑窄卡 + 48px 大兵模
            string subText;
            string subText2 = null;
            Color subColor;
            Color subColor2 = MyraSkin.TextSecondary;
            bool spriteActive = true;

            if (isCurrent)
            {
                subText = "当前兵种";
                subColor = MyraSkin.TextHighlight;
            }
            else if (isAncestor)
            {
                subText = "前序兵种";
                subColor = MyraSkin.TextSecondary;
                spriteActive = false;
            }
            else if (isDirect)
            {
                var pool = ResourceTradeHelper.GetMilitaryQuotaPool(kind.ID);
                if (directCheck.CanUpgradeNow)
                {
                    subText = "可升级";
                    subColor = MyraSkin.TextFriendly;
                    if (pool != ResourceMilitaryPool.None && this.architecture.BelongedFaction != null)
                    {
                        int used = ResourceTradeHelper.GetFactionPoolUsed(this.architecture.BelongedFaction, pool);
                        int quota = ResourceTradeHelper.GetFactionPoolQuota(this.architecture.BelongedFaction, pool);
                        subText2 = $"{GetPoolShortTag(kind.ID)} {used} / {quota}";
                        subColor2 = MyraSkin.TextFriendly;
                    }
                }
                else
                {
                    subText = directCheck.ShortBlocker;
                    subColor = directCheck.BlockedOnlyByExp ? MyraSkin.TextWarning : MyraSkin.TextHostile;
                    spriteActive = false;
                }
            }
            else
            {
                var pool = ResourceTradeHelper.GetMilitaryQuotaPool(kind.ID);
                if (pool != ResourceMilitaryPool.None && this.architecture.BelongedFaction != null)
                {
                    int used = ResourceTradeHelper.GetFactionPoolUsed(this.architecture.BelongedFaction, pool);
                    int quota = ResourceTradeHelper.GetFactionPoolQuota(this.architecture.BelongedFaction, pool);
                    bool samePool = ResourceTradeHelper.GetMilitaryQuotaPool(item.Military.RealKindID) == pool;
                    bool ok = quota > 0 && (samePool ? used <= quota : used < quota);
                    subText = $"{GetPoolShortTag(kind.ID)} {used} / {quota}";
                    subColor = ok ? MyraSkin.TextFriendly : (quota <= 0 ? MyraSkin.TextHostile : MyraSkin.TextWarning);
                    spriteActive = ok;
                }
                else
                {
                    subText = $"攻 {kind.Offence}";
                    subText2 = $"防 {kind.Defence}";
                    subColor = MyraSkin.TextSecondary;
                    subColor2 = MyraSkin.TextSecondary;
                }
            }

            return new TreeNodeDisplay(isCurrent, isDirect, isSelected, spriteActive, subText, subText2, subColor, subColor2);
        }

        private Widget CreateTreeNodeWidget(MilitaryKind kind, TreeNodeDisplay info, int width)
        {
            var nodePanel = new Panel
            {
                Width = width,
                Height = TreeNodeHeight
            };

            // 当前编队用左侧 3px 金竖条标识；选中查看的节点用底部 2px 金线标识，延续无外框质感
            if (info.IsCurrent)
            {
                nodePanel.Widgets.Add(new Panel
                {
                    Width = 3,
                    Height = TreeNodeHeight,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Background = new SolidBrush(MyraSkin.TextHighlight)
                });
            }
            if (info.IsSelected)
            {
                nodePanel.Widgets.Add(new Panel
                {
                    Width = width,
                    Height = 2,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Background = new SolidBrush(MyraSkin.TextHighlight)
                });
            }

            var row = new HorizontalStackPanel
            {
                Spacing = 5,
                Left = info.IsCurrent ? 6 : 4,
                VerticalAlignment = VerticalAlignment.Center
            };
            Widget sprite = CreateTroopSpriteWidget(kind, TreeSpriteSize, info.SpriteActive);
            sprite.VerticalAlignment = VerticalAlignment.Center;
            row.Widgets.Add(sprite);

            var textStack = new VerticalStackPanel
            {
                Spacing = info.SubText2 != null ? 0 : 2,
                VerticalAlignment = VerticalAlignment.Center
            };
            Color nameColor = info.IsSelected || info.IsCurrent
                ? MyraSkin.TextHighlight
                : info.SpriteActive ? MyraSkin.TextPrimary : MyraSkin.TextSecondary;
            textStack.Widgets.Add(CreateLabel(kind.Name, MyraSkin.FontSizeCaption, nameColor));
            textStack.Widgets.Add(CreateLabel(info.SubText, MyraSkin.FontSizeMicro, info.SubColor));
            if (info.SubText2 != null)
            {
                textStack.Widgets.Add(CreateLabel(info.SubText2, MyraSkin.FontSizeMicro, info.SubColor2));
            }
            row.Widgets.Add(textStack);
            nodePanel.Widgets.Add(row);

            Color fill = info.IsSelected
                ? CardSelectedFill
                : info.IsCurrent ? CardHoverFill : (info.SpriteActive ? CardIdleFill : CardBlockedFill);
            Color hover = info.IsSelected
                ? CardSelectedFill
                : (info.SpriteActive ? CardHoverFill : CardBlockedHoverFill);

            var button = new Button
            {
                Content = nodePanel,
                Width = width,
                Height = TreeNodeHeight,
                Background = new SolidBrush(fill),
                FocusedBackground = new SolidBrush(fill),
                OverBackground = new SolidBrush(hover),
                PressedBackground = new SolidBrush(hover)
            };
            button.Click += (sender, args) =>
            {
                if (this.dragDistance > DragThreshold) return;
                this.selectedRouteKind = kind;
                if (info.IsDirect)
                {
                    this.selectedUpgradeKind = kind;
                }
                this.RefreshRightPanel(preserveTreeScroll: true);
            };
            return button;
        }

        // 路线页底部快览条：无滚动条，4 行定高结构化展示（标题+标签+按钮 / 四列属性带 / 配额与编制 / 优先新增特性）
        private Widget BuildRoutePreviewPanel(MilitaryItem item)
        {
            Military m = item.Military;
            MilitaryKind kind = this.selectedRouteKind ?? m.Kind;
            TargetCheck directCheck = item.DirectChecks.FirstOrDefault(x => x.Target == kind);
            bool isDirect = directCheck != null;

            var container = new Panel
            {
                Width = RightInnerWidth,
                Height = TreePreviewHeight,
                Padding = new Thickness(12, 8, 12, 8),
                Background = new SolidBrush(StripFillColor)
            };

            int innerWidth = RightInnerWidth - 24;
            var infoStack = new VerticalStackPanel
            {
                Width = innerWidth,
                Spacing = 5,
                VerticalAlignment = VerticalAlignment.Center
            };

            // 行 1（30px）：兵种名（去掉重复兵种大类文字）+ 无边框定位/升级标签 + 右侧跳转按钮
            var row1 = new Panel
            {
                Width = innerWidth,
                Height = 30
            };

            var row1Left = new HorizontalStackPanel
            {
                Spacing = 6,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            };
            Label nameLbl = CreateLabel(kind.Name, MyraSkin.FontSizeLead, MyraSkin.TextHighlight);
            nameLbl.VerticalAlignment = VerticalAlignment.Center;
            nameLbl.Margin = new Thickness(0, 0, 10, 0);
            row1Left.Widgets.Add(nameLbl);

            int row1Avail = (isDirect ? innerWidth - 110 : innerWidth)
                - (int)Math.Ceiling(TextManager.GetFont(MyraSkin.FontSizeLead).MeasureString(kind.Name).X)
                - 18;
            var (tags, prose) = ParseKindDescription(kind);
            var combatMethods = ExtractCombatMethods(kind);
            var routeTagWidgets = new List<Widget>();
            if (kind == m.Kind)
            {
                routeTagWidgets.Add(CreateKindTag("当前兵种", isBlocked: false, onDarkStrip: true));
            }
            foreach (string t in tags)
            {
                routeTagWidgets.Add(CreateKindTag(t, isBlocked: false, onDarkStrip: true));
            }
            foreach (CombatMethod cm in combatMethods)
            {
                routeTagWidgets.Add(this.CreateCombatMethodTag(cm, onDarkStrip: true));
            }
            if (isDirect && !directCheck.CanUpgradeNow)
            {
                routeTagWidgets.Add(CreateKindTag(directCheck.ShortBlocker ?? "不可升级", isBlocked: true, onDarkStrip: true));
            }
            int usedTagWidth = 0;
            foreach (Widget chip in routeTagWidgets)
            {
                int cw = chip.Measure(new Point(innerWidth, 30)).X;
                if (usedTagWidth + cw > row1Avail)
                {
                    break;
                }
                row1Left.Widgets.Add(chip);
                usedTagWidth += cw + 6;
            }
            row1.Widgets.Add(row1Left);

            if (isDirect)
            {
                string btnText = directCheck.CanUpgradeNow ? "选此升级" : "查看条件";
                Button jumpBtn = MyraSkin.CreateButton(btnText, 98, out Label jumpLbl);
                jumpBtn.HorizontalAlignment = HorizontalAlignment.Right;
                jumpBtn.VerticalAlignment = VerticalAlignment.Center;
                jumpLbl.TextColor = directCheck.CanUpgradeNow ? MyraSkin.TextHighlight : MyraSkin.TextPrimary;
                jumpBtn.Click += (sender, args) =>
                {
                    this.selectedUpgradeKind = kind;
                    this.activeTabIndex = 0;
                    this.RefreshRightPanel();
                };
                row1.Widgets.Add(jumpBtn);
            }
            infoStack.Widgets.Add(row1);

            // 行 2（42px）：四列对齐核心属性带（带涨跌配色，与编队升级页风格一致，消灭折行）
            infoStack.Widgets.Add(CreateRouteMetricBar(m.Kind, kind, innerWidth));

            // 行 3（20px）：资源限制兵种只展示配额（仅在单兵种编制已满时补充），常规兵种只展示势力编制，避免双上限干扰
            var row3 = new Panel
            {
                Width = innerWidth,
                Height = 20
            };
            Faction faction = this.architecture.BelongedFaction;
            var pool = ResourceTradeHelper.GetMilitaryQuotaPool(kind.ID);
            int curCount = faction?.Militaries.Count(x => x != null && x.RealKindID == kind.ID) ?? 0;
            bool limitOk = curCount < kind.RecruitLimit;

            string statusText;
            Color statusColor;
            if (pool != ResourceMilitaryPool.None && faction != null)
            {
                var info = ResourceTradeHelper.GetPoolDisplayInfo(pool);
                int used = ResourceTradeHelper.GetFactionPoolUsed(faction, pool);
                int quota = ResourceTradeHelper.GetFactionPoolQuota(faction, pool);
                bool samePool = ResourceTradeHelper.GetMilitaryQuotaPool(m.RealKindID) == pool;
                bool ok = quota > 0 && (samePool ? used <= quota : used < quota);
                if (!ok)
                {
                    statusText = $"× {info.PoolName}：{used} / {quota} 队 · 需{info.ResourceHint}";
                    statusColor = quota <= 0 ? MyraSkin.TextHostile : MyraSkin.TextWarning;
                }
                else if (!limitOk)
                {
                    statusText = $"× {info.PoolName}：{used} / {quota} 队 · 势力编制已满（{curCount} / {kind.RecruitLimit} 队）";
                    statusColor = MyraSkin.TextHostile;
                }
                else
                {
                    statusText = $"√ {info.PoolName}：{used} / {quota} 队";
                    statusColor = MyraSkin.TextFriendly;
                }
            }
            else
            {
                statusText = limitOk
                    ? $"√ 势力编制：{curCount} / {kind.RecruitLimit} 队"
                    : $"× 势力编制已满：{curCount} / {kind.RecruitLimit} 队";
                statusColor = limitOk ? MyraSkin.TextFriendly : MyraSkin.TextHostile;
            }
            Label statusLbl = CreateLabel(statusText, MyraSkin.FontSizeCaption, statusColor);
            statusLbl.VerticalAlignment = VerticalAlignment.Center;
            row3.Widgets.Add(statusLbl);
            infoStack.Widgets.Add(row3);

            // 行 4（20px）：展示兵种自身被动特性（战法已独立至行 1 标签），悬停可看全部特性明细
            infoStack.Widgets.Add(this.CreateRouteTraitRow(m.Kind, kind, prose, innerWidth));

            container.Widgets.Add(infoStack);
            return container;
        }

        private static Widget CreateRouteMetricBar(MilitaryKind cur, MilitaryKind kind, int width)
        {
            int offDelta = kind.Offence - cur.Offence;
            int defDelta = kind.Defence - cur.Defence;
            string offVal = kind == cur ? kind.Offence.ToString() : $"{kind.Offence} ({FormatDelta(offDelta)})";
            string defVal = kind == cur ? kind.Defence.ToString() : $"{kind.Defence} ({FormatDelta(defDelta)})";

            var cols = new (string Title, string Value, Color Color)[]
            {
                ("攻击", offVal, DeltaColor(offDelta)),
                ("防御", defVal, DeltaColor(defDelta)),
                ("行动 / 射程", $"{kind.Movability} / {kind.OffenceRadius}", MyraSkin.TextPrimary),
                ("千兵月粮 / 饷", $"{FormatShort(kind.EffectiveFoodPer1000Soldiers)} / {FormatShort(kind.EffectiveFundPer1000Soldiers)}", MyraSkin.TextSecondary)
            };

            const int barHeight = 42;
            int colWidth = (width - (cols.Length - 1)) / cols.Length;

            var bar = new HorizontalStackPanel
            {
                Width = width,
                Height = barHeight,
                Background = new SolidBrush(SubStripFillColor)
            };

            for (int i = 0; i < cols.Length; i++)
            {
                if (i > 0)
                {
                    bar.Widgets.Add(new Panel
                    {
                        Width = 1,
                        Height = barHeight - 14,
                        VerticalAlignment = VerticalAlignment.Center,
                        Background = new SolidBrush(SoftDividerColor)
                    });
                }

                var cell = new VerticalStackPanel
                {
                    Width = colWidth,
                    Spacing = 1,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Label t = CreateLabel(cols[i].Title, MyraSkin.FontSizeMicro, MyraSkin.TextSecondary);
                t.HorizontalAlignment = HorizontalAlignment.Center;
                cell.Widgets.Add(t);

                Label v = CreateLabel(cols[i].Value, MyraSkin.FontSizeCaption, cols[i].Color);
                v.HorizontalAlignment = HorizontalAlignment.Center;
                cell.Widgets.Add(v);

                bar.Widgets.Add(cell);
            }

            return bar;
        }

        private Widget CreateRouteTraitRow(MilitaryKind cur, MilitaryKind kind, string prose, int width)
        {
            var row = new HorizontalStackPanel
            {
                Width = width,
                Height = 20,
                Spacing = 8,
                Background = Transparent
            };

            // 战法解锁条目（Kind.ID == 320）已独立移至第 1 行交互标签，此处仅展示兵种自身被动特性
            var allInfs = kind.Influences?
                .Where(x => x != null && !IsCombatMethodUnlock(x) && !string.IsNullOrWhiteSpace(x.Description))
                .Select(x => (Id: x.ID, Desc: x.Description.Trim()))
                .ToList() ?? new List<(int Id, string Desc)>();

            SpriteFontBase font = TextManager.GetFont(MyraSkin.FontSizeCaption);
            if (allInfs.Count == 0)
            {
                string titleText = "兵种简介";
                Label titleLbl = CreateLabel(titleText, MyraSkin.FontSizeCaption, MyraSkin.TextTitle);
                titleLbl.VerticalAlignment = VerticalAlignment.Center;
                row.Widgets.Add(titleLbl);

                int avail = width - (int)Math.Ceiling(font.MeasureString(titleText).X) - 10;
                string body = string.IsNullOrEmpty(prose) ? "无特殊兵种特性" : TrimToWidth(prose, font, avail);
                Label bodyLbl = CreateLabel(body, MyraSkin.FontSizeCaption, MyraSkin.TextSecondary);
                bodyLbl.VerticalAlignment = VerticalAlignment.Center;
                row.Widgets.Add(bodyLbl);
                return row;
            }

            var curIds = new HashSet<int>(cur.Influences?.Where(x => x != null && !IsCombatMethodUnlock(x)).Select(x => x.ID) ?? Enumerable.Empty<int>());
            var newInfs = kind == cur
                ? new List<(int Id, string Desc)>()
                : allInfs.Where(x => !curIds.Contains(x.Id)).ToList();

            bool showingNew = newInfs.Count > 0;
            string labelTitle = showingNew ? "新增特性" : "兵种特性";
            Color labelColor = showingNew ? MyraSkin.TextFriendly : MyraSkin.TextTitle;
            Label headLbl = CreateLabel(labelTitle, MyraSkin.FontSizeCaption, labelColor);
            headLbl.VerticalAlignment = VerticalAlignment.Center;
            row.Widgets.Add(headLbl);

            int textAvail = width - (int)Math.Ceiling(font.MeasureString(labelTitle).X) - 10;
            var source = showingNew
                ? newInfs.Select(x => x.Desc).ToList()
                : allInfs.Select(x => x.Desc).ToList();

            string fitted = FitTraitSummary(source, allInfs.Count, showingNew, font, textAvail);
            Label textLbl = CreateLabel(HighlightEffect(fitted, MyraSkin.TextPrimary), MyraSkin.FontSizeCaption, MyraSkin.TextPrimary);
            textLbl.VerticalAlignment = VerticalAlignment.Center;
            row.Widgets.Add(textLbl);

            if (this.popover != null && allInfs.Count > 0)
            {
                Action<VerticalStackPanel, int> fillTraits = (p, w) => FillPassiveTraitsPopover(p, kind, allInfs, curIds, kind != cur, w);
                row.MouseEntered += (s, e) => headLbl.TextColor = MyraSkin.TextHighlight;
                row.MouseLeft += (s, e) => headLbl.TextColor = labelColor;
                row.TouchDown += (s, e) => this.popover.Show(row, fillTraits);
                this.popover.Attach(row, fillTraits);
            }
            return row;
        }

        private static float MeasureHighlightedWidth(string text, SpriteFontBase font)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            int valueTokens = Regex.Matches(text, @"\d+(?:\.\d+)?%?").Count;
            return font.MeasureString(text).X + valueTokens * font.MeasureString("  ").X;
        }

        private static string FitTraitSummary(IReadOnlyList<string> traits, int totalCount, bool showingNew, SpriteFontBase font, int maxWidth)
        {
            if (traits.Count == 0) return "";
            var picked = new List<string>();
            for (int i = 0; i < traits.Count; i++)
            {
                bool hasMore = i < traits.Count - 1;
                string suffix = hasMore
                    ? $" 等{totalCount}项"
                    : (showingNew && totalCount > traits.Count ? $"（共{totalCount}项）" : "");
                string candidate = string.Join(" · ", picked.Concat(new[] { traits[i] })) + suffix;
                if (MeasureHighlightedWidth(candidate, font) <= maxWidth)
                {
                    picked.Add(traits[i]);
                }
                else if (picked.Count == 0)
                {
                    string onlySuffix = totalCount > 1 ? $" 等{totalCount}项" : "";
                    int suffixW = (int)Math.Ceiling(MeasureHighlightedWidth(onlySuffix, font));
                    return TrimToWidth(traits[i], font, Math.Max(60, maxWidth - suffixW)) + onlySuffix;
                }
                else
                {
                    break;
                }
            }

            if (picked.Count < traits.Count)
            {
                return string.Join(" · ", picked) + $" 等{totalCount}项";
            }
            if (showingNew && totalCount > traits.Count)
            {
                string withTotal = string.Join(" · ", picked) + $"（共{totalCount}项）";
                if (MeasureHighlightedWidth(withTotal, font) <= maxWidth)
                {
                    return withTotal;
                }
            }
            return string.Join(" · ", picked);
        }

        private static string TrimToWidth(string text, SpriteFontBase font, int maxWidth)
        {
            if (string.IsNullOrEmpty(text) || font.MeasureString(text).X <= maxWidth)
            {
                return text ?? "";
            }
            for (int len = text.Length - 1; len > 1; len--)
            {
                string candidate = text.Substring(0, len) + "…";
                if (font.MeasureString(candidate).X <= maxWidth)
                {
                    return candidate;
                }
            }
            return text.Substring(0, 1) + "…";
        }

        private static (List<string> Tags, string Prose) ParseKindDescription(MilitaryKind kind)
        {
            var tags = new List<string>();
            string desc = kind?.Description?.Trim() ?? "";
            if (!string.IsNullOrEmpty(desc))
            {
                foreach (Match m in Regex.Matches(desc, "【([^】]+)】"))
                {
                    string t = m.Groups[1].Value.Trim();
                    int idx = t.IndexOf("进阶兵种：", StringComparison.Ordinal);
                    if (idx < 0) idx = t.IndexOf("进阶兵种:", StringComparison.Ordinal);
                    if (idx >= 0)
                    {
                        t = t.Substring(idx + 5).Trim();
                    }
                    if (!string.IsNullOrEmpty(t) && !tags.Contains(t))
                    {
                        tags.Add(t);
                    }
                }
            }
            string prose = string.IsNullOrEmpty(desc)
                ? ""
                : Regex.Replace(desc, "【[^】]+】", "").Trim();
            return (tags, prose);
        }

        private static bool IsCombatMethodUnlock(GameObjects.Influences.Influence influence)
        {
            return influence?.Kind != null && influence.Kind.ID == CombatMethodInfluenceKindId;
        }

        private static List<CombatMethod> ExtractCombatMethods(MilitaryKind kind)
        {
            var result = new List<CombatMethod>();
            if (kind?.Influences == null) return result;
            var allMethods = Session.Current?.Scenario?.GameCommonData?.AllCombatMethods;
            if (allMethods == null) return result;

            foreach (var inf in kind.Influences)
            {
                if (!IsCombatMethodUnlock(inf)) continue;
                if (int.TryParse(inf.Parameter, out int cmId)
                    && allMethods.TryGetValue(cmId, out CombatMethod cm)
                    && cm != null
                    && !result.Contains(cm))
                {
                    result.Add(cm);
                }
            }
            return result;
        }

        private Widget CreateCombatMethodTag(CombatMethod cm, bool onDarkStrip)
        {
            const int chipHeight = 24;
            Color fillColor = onDarkStrip ? PopoverColor : MyraSkin.ListRowColor;
            var chip = new HorizontalStackPanel
            {
                Height = chipHeight,
                Background = new SolidBrush(fillColor)
            };
            chip.Widgets.Add(new Panel
            {
                Width = 2,
                Height = chipHeight,
                Background = new SolidBrush(SkillNameColor * 0.9f)
            });
            var textHolder = new Panel
            {
                Height = chipHeight,
                Padding = new Thickness(8, 0, 10, 0)
            };
            Label lbl = CreateLabel($"战法 · {cm.Name}", MyraSkin.FontSizeCaption, SkillNameColor);
            lbl.VerticalAlignment = VerticalAlignment.Center;
            textHolder.Widgets.Add(lbl);
            chip.Widgets.Add(textHolder);

            if (this.popover != null)
            {
                Action<VerticalStackPanel, int> fill = (p, w) => FillCombatMethodPopover(p, cm, w);
                chip.MouseEntered += (s, e) => chip.Background = new SolidBrush(CardHoverFill);
                chip.MouseLeft += (s, e) => chip.Background = new SolidBrush(fillColor);
                chip.TouchDown += (s, e) => this.popover.Show(chip, fill);
                this.popover.Attach(chip, fill);
            }
            return chip;
        }

        private static void FillCombatMethodPopover(VerticalStackPanel panel, CombatMethod cm, int width)
        {
            var header = new Panel { Width = width };
            header.Widgets.Add(CreateLabel($"战法 · {cm.Name}", MyraSkin.FontSizeBody, SkillNameColor));
            Label costLbl = CreateLabel($"消耗战意 {cm.Combativity}", MyraSkin.FontSizeCaption, MyraSkin.TextHighlight);
            costLbl.HorizontalAlignment = HorizontalAlignment.Right;
            costLbl.VerticalAlignment = VerticalAlignment.Center;
            header.Widgets.Add(costLbl);
            panel.Widgets.Add(header);

            panel.Widgets.Add(new Panel
            {
                Width = width,
                Height = 1,
                Background = new SolidBrush(SoftDividerColor)
            });

            var effects = cm.Influences?
                .Where(x => x != null && !string.IsNullOrWhiteSpace(x.Description))
                .Select(x => x.Description.Trim())
                .ToList();
            if (effects != null && effects.Count > 0)
            {
                foreach (string desc in effects)
                {
                    panel.Widgets.Add(CreateWrappedLabel("· " + HighlightEffect(desc, MyraSkin.TextPrimary), MyraSkin.FontSizeCaption, MyraSkin.TextPrimary, width));
                }
            }
            else if (!string.IsNullOrWhiteSpace(cm.Description))
            {
                panel.Widgets.Add(CreateWrappedLabel(HighlightEffect(cm.Description.Trim(), MyraSkin.TextPrimary), MyraSkin.FontSizeCaption, MyraSkin.TextPrimary, width));
            }

            if (cm.ArchitectureTarget)
            {
                panel.Widgets.Add(CreateLabel("可对建筑施放", MyraSkin.FontSizeMicro, MyraSkin.TextSecondary));
            }
        }

        private static void FillPassiveTraitsPopover(
            VerticalStackPanel panel,
            MilitaryKind kind,
            IReadOnlyList<(int Id, string Desc)> allInfs,
            HashSet<int> curIds,
            bool highlightNew,
            int width)
        {
            var header = new Panel { Width = width };
            header.Widgets.Add(CreateLabel($"{kind.Name} · 兵种特性", MyraSkin.FontSizeBody, MyraSkin.TextTitle));
            Label countLbl = CreateLabel($"共 {allInfs.Count} 项", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary);
            countLbl.HorizontalAlignment = HorizontalAlignment.Right;
            countLbl.VerticalAlignment = VerticalAlignment.Center;
            header.Widgets.Add(countLbl);
            panel.Widgets.Add(header);

            panel.Widgets.Add(new Panel
            {
                Width = width,
                Height = 1,
                Background = new SolidBrush(SoftDividerColor)
            });

            var ordered = highlightNew
                ? allInfs.OrderByDescending(x => !curIds.Contains(x.Id)).ToList()
                : allInfs.ToList();
            foreach (var inf in ordered)
            {
                bool isNew = highlightNew && !curIds.Contains(inf.Id);
                Color textColor = isNew ? MyraSkin.TextPrimary : MyraSkin.TextSecondary;
                string prefix = isNew ? "＋ " : "· ";
                panel.Widgets.Add(CreateWrappedLabel(prefix + HighlightEffect(inf.Desc, textColor), MyraSkin.FontSizeCaption, textColor, width));
            }
        }

        private static Widget CreateWidgetTagFlow(IReadOnlyList<Widget> chips, int maxWidth)
        {
            const int spacing = 6;
            var flow = new VerticalStackPanel
            {
                Spacing = spacing,
                Width = maxWidth
            };
            HorizontalStackPanel row = null;
            int usedWidth = 0;
            foreach (Widget chip in chips)
            {
                int cw = chip.Measure(new Point(maxWidth, int.MaxValue)).X;
                if (row == null || (usedWidth > 0 && usedWidth + spacing + cw > maxWidth))
                {
                    row = new HorizontalStackPanel { Spacing = spacing };
                    flow.Widgets.Add(row);
                    usedWidth = 0;
                }
                row.Widgets.Add(chip);
                usedWidth += (usedWidth > 0 ? spacing : 0) + cw;
            }
            return flow;
        }

        // 无边框深底块 + 左侧 2px 细语义色条，与城池详情定位标签视觉完全统一
        private static Widget CreateKindTag(string text, bool isBlocked, bool onDarkStrip)
        {
            const int chipHeight = 24;
            Color accentColor;
            Color textColor;
            if (isBlocked)
            {
                accentColor = MyraSkin.TextHostile;
                textColor = MyraSkin.TextHostile;
            }
            else if (text == "顶阶" || text == "当前兵种")
            {
                accentColor = MyraSkin.TextHighlight;
                textColor = MyraSkin.TextHighlight;
            }
            else if (text.Contains("经验升级"))
            {
                accentColor = LineColor;
                textColor = MyraSkin.TextPrimary;
            }
            else if (text.StartsWith("相关"))
            {
                accentColor = LineColor;
                textColor = MyraSkin.TextSecondary;
            }
            else
            {
                textColor = MyraSkin.TextTitle;
                if (text.Contains("攻击") || text.Contains("暴击") || text.Contains("攻城") || text.Contains("武器"))
                {
                    accentColor = MyraSkin.TextHostile;
                }
                else if (text.Contains("防御") || text.Contains("平衡"))
                {
                    accentColor = MyraSkin.TextFriendly;
                }
                else if (text.Contains("机动") || text.Contains("射程") || text.Contains("范围") || text.Contains("适性"))
                {
                    accentColor = SkillNameColor;
                }
                else
                {
                    accentColor = MyraSkin.TextHighlight;
                }
            }

            Color fillColor = onDarkStrip ? PopoverColor : MyraSkin.ListRowColor;
            var chip = new HorizontalStackPanel
            {
                Height = chipHeight,
                Background = new SolidBrush(fillColor)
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
            Label lbl = CreateLabel(text, MyraSkin.FontSizeCaption, textColor);
            lbl.VerticalAlignment = VerticalAlignment.Center;
            textHolder.Widgets.Add(lbl);
            chip.Widgets.Add(textHolder);
            return chip;
        }

        #endregion

        #region 升级条件与资源评估

        private static void AddCompactConditions(VerticalStackPanel panel, string title, IReadOnlyList<KeyValuePair<string, bool?>> conditions, int width)
        {
            panel.Widgets.Add(CreateLabel(title, MyraSkin.FontSizeCaption, MyraSkin.TextTitle));
            if (conditions == null || conditions.Count == 0)
            {
                panel.Widgets.Add(CreateLabel("√ 满足全部升级条件", MyraSkin.FontSizeCaption, MyraSkin.TextFriendly));
                return;
            }
            foreach (var cond in conditions)
            {
                Color markColor = cond.Value == null ? MyraSkin.TextDisabled : cond.Value.Value ? MyraSkin.TextFriendly : MyraSkin.TextHostile;
                var row = new HorizontalStackPanel { Spacing = 6 };
                Label mark = CreateLabel(cond.Value == null ? "－" : cond.Value.Value ? "√" : "×", MyraSkin.FontSizeBody, markColor);
                mark.Width = 16;
                row.Widgets.Add(mark);
                row.Widgets.Add(CreateWrappedLabel(cond.Key, MyraSkin.FontSizeCaption, cond.Value == false ? MyraSkin.TextHostile : MyraSkin.TextSecondary, width - 22));
                panel.Widgets.Add(row);
            }
        }

        private static void AddCompactInfluences(VerticalStackPanel panel, IEnumerable<GameObjects.Influences.Influence> influences, int width)
        {
            var list = influences.Where(x => x != null && !string.IsNullOrWhiteSpace(x.Description)).ToList();
            if (list.Count == 0) return;

            panel.Widgets.Add(CreateLabel("兵种特性", MyraSkin.FontSizeCaption, MyraSkin.TextTitle));
            foreach (var inf in list)
            {
                string text = "· " + HighlightEffect(inf.Description, MyraSkin.TextPrimary);
                panel.Widgets.Add(CreateWrappedLabel(text, MyraSkin.FontSizeBody, MyraSkin.TextPrimary, width));
            }
        }

        private TargetCheck EvaluateDirectUpgrade(Military m, MilitaryKind target)
        {
            var items = new List<KeyValuePair<string, bool?>>();
            var blockerSummary = new List<string>();
            string shortBlocker = null;
            string resourceGuidance = null;

            void AddBlocker(string shortText, string summaryText)
            {
                blockerSummary.Add(summaryText);
                if (shortBlocker == null)
                {
                    shortBlocker = shortText;
                }
            }

            bool injuryOk = m.InjuryQuantity == 0;
            if (!injuryOk)
            {
                items.Add(new KeyValuePair<string, bool?>($"编队存在伤兵（当前伤兵 {m.InjuryQuantity:#,0}，须恢复后再升级）", false));
                AddBlocker("有伤兵", $"存在伤兵 {m.InjuryQuantity:#,0}");
            }

            int reqExp = m.Kind.LevelUpExperience;
            bool expOk = m.Experience >= reqExp;
            if (!expOk)
            {
                items.Add(new KeyValuePair<string, bool?>($"编队经验不足（{m.Experience} / {reqExp}，差 {reqExp - m.Experience}）", false));
                AddBlocker("缺经验", $"经验差 {reqExp - m.Experience}");
            }

            Faction faction = this.architecture.BelongedFaction;
            bool poolOk = true;
            var targetPool = ResourceTradeHelper.GetMilitaryQuotaPool(target.ID);
            if (targetPool != ResourceMilitaryPool.None && faction != null)
            {
                var info = ResourceTradeHelper.GetPoolDisplayInfo(targetPool);
                int quota = ResourceTradeHelper.GetFactionPoolQuota(faction, targetPool);
                int used = ResourceTradeHelper.GetFactionPoolUsed(faction, targetPool);
                bool samePool = ResourceTradeHelper.GetMilitaryQuotaPool(m.RealKindID) == targetPool;
                poolOk = quota > 0 && (samePool ? used <= quota : used < quota);

                if (poolOk)
                {
                    string extra = samePool ? "同池进阶不额外占名额" : $"余 {quota - used} 队";
                    items.Add(new KeyValuePair<string, bool?>($"{info.PoolName}：{used} / {quota} 队（{extra}）", true));
                }
                else
                {
                    string shortTag = "缺" + GetPoolShortTag(target.ID);
                    string reason = quota <= 0
                        ? $"{info.PoolName}未解锁（0 / 0 队，需开发 {info.ResourceHint}，L1+{info.PerL1}/L2+{info.PerL2}）"
                        : $"{info.PoolName}已满（{used} / {quota} 队，需扩建或新增 {info.ResourceHint}）";
                    items.Add(new KeyValuePair<string, bool?>(reason, false));
                    AddBlocker(shortTag, quota <= 0 ? $"缺{GetPoolShortTag(target.ID)}编制" : $"{info.PoolName}已满（{used} / {quota}）");
                    resourceGuidance = BuildResourceGuidance(faction, targetPool);
                }
            }

            int curSameKind = 0;
            if (faction != null)
            {
                foreach (Military other in faction.Militaries)
                {
                    if (other != null && other.RealKindID == target.ID)
                    {
                        curSameKind++;
                    }
                }
            }
            bool limitOk = curSameKind < target.RecruitLimit;
            if (targetPool == ResourceMilitaryPool.None || faction == null || !limitOk)
            {
                items.Add(new KeyValuePair<string, bool?>(
                    limitOk
                        ? $"势力编制上限：{curSameKind} / {target.RecruitLimit} 队"
                        : $"已达该兵种势力上限（{curSameKind} / {target.RecruitLimit} 队）",
                    limitOk));
            }
            if (!limitOk)
            {
                AddBlocker("编制已满", $"编制上限已满（{curSameKind} / {target.RecruitLimit}）");
            }

            bool targetCondOk = target.CheckConditions(this.architecture);
            if (target.CreateConditions != null && target.CreateConditions.Count > 0)
            {
                var evaluated = EvaluateConditions(target.CreateConditions, this.architecture).ToList();
                items.AddRange(evaluated);
                if (!targetCondOk)
                {
                    var failed = evaluated.Where(x => x.Value == false).Select(x => x.Key).ToList();
                    AddBlocker("条件未满", failed.Count > 0 ? string.Join("、", failed) : "编成条件未满足");
                }
            }

            bool selfCondOk = m.Kind.CheckConditions(this.architecture);
            if (!selfCondOk)
            {
                var failedSelf = EvaluateConditions(m.Kind.CreateConditions, this.architecture)
                    .Where(x => x.Value == false)
                    .Select(x => x.Key)
                    .ToList();
                string msg = failedSelf.Count > 0
                    ? $"当前城池不满足原兵种条件（{string.Join("、", failedSelf)}）"
                    : "当前城池不满足原兵种升级条件";
                items.Add(new KeyValuePair<string, bool?>(msg, false));
                AddBlocker("本城不符", msg);
            }

            bool canNow = injuryOk && expOk && poolOk && limitOk && targetCondOk && selfCondOk;
            bool onlyExp = !canNow && !expOk && injuryOk && poolOk && limitOk && targetCondOk && selfCondOk;

            int afterQty = m.Kind.MinScale > 0 ? (m.Quantity * target.MinScale) / m.Kind.MinScale : m.Quantity;
            int afterExp = m.Kind.MinScale > 0 ? Math.Max(0, ((m.Experience - reqExp) * target.MinScale) / m.Kind.MinScale) : 0;
            int returnedPop = m.Quantity - afterQty;

            return new TargetCheck(
                target,
                canNow,
                onlyExp,
                shortBlocker,
                blockerSummary,
                items,
                resourceGuidance,
                afterQty,
                afterExp,
                returnedPop);
        }

        private static string BuildResourceGuidance(Faction faction, ResourceMilitaryPool pool)
        {
            if (faction == null || pool == ResourceMilitaryPool.None) return null;

            int[] resourceIds = pool switch
            {
                ResourceMilitaryPool.IronEliteInfantry => new[] { 1 },
                ResourceMilitaryPool.HorseHeavyCavalry => new[] { 9 },
                ResourceMilitaryPool.CrossbowElite => new[] { 2, 10 },
                ResourceMilitaryPool.LeatherSkirmisher => new[] { 8 },
                ResourceMilitaryPool.TimberWarship => new[] { 7 },
                _ => Array.Empty<int>()
            };
            if (resourceIds.Length == 0) return null;

            var info = ResourceTradeHelper.GetPoolDisplayInfo(pool);
            var cities = new List<(Architecture Arch, int Level)>();
            foreach (Architecture arch in faction.Architectures)
            {
                if (arch.ResourceKinds == null) continue;
                foreach (int rid in resourceIds)
                {
                    if (arch.ResourceKinds.ContainsKey(rid))
                    {
                        cities.Add((arch, ResourceTradeHelper.GetArchitectureResourceFacilityLevel(arch, rid)));
                    }
                }
            }

            if (cities.Count == 0)
            {
                return $"资源提示：本势力暂无对应产区，需占领资源城并兴建{info.ResourceHint}。";
            }

            var upgradeable = cities.Where(c => c.Level < 2).OrderBy(c => c.Level).ToList();
            if (upgradeable.Count > 0)
            {
                var names = upgradeable.Take(4).Select(c => c.Level == 0 ? $"{c.Arch.Name}(未建)" : $"{c.Arch.Name}(L1可升L2)");
                string suffix = upgradeable.Count > 4 ? $" 等{upgradeable.Count}城" : "";
                return $"资源提示：可在 {string.Join("、", names)}{suffix} 兴建/升级{info.ResourceHint}。";
            }

            return $"资源提示：本势力 {cities.Count} 座产区均已满级，需拓展产区或裁减同池编队。";
        }

        private static IEnumerable<KeyValuePair<string, bool?>> EvaluateConditions(IReadOnlyList<Condition> conditions, Architecture arch)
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
                    passed = condition.CheckCondition(arch) ^ negate;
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

        private static string GetPoolShortTag(int militaryKindId)
        {
            return ResourceTradeHelper.GetMilitaryQuotaPool(militaryKindId) switch
            {
                ResourceMilitaryPool.IronEliteInfantry => "铁矿",
                ResourceMilitaryPool.HorseHeavyCavalry => "良马",
                ResourceMilitaryPool.TimberWarship => "木材",
                ResourceMilitaryPool.CrossbowElite => "铜漆",
                ResourceMilitaryPool.LeatherSkirmisher => "皮革",
                _ => ""
            };
        }

        private static List<string> GetAttackTraits(MilitaryKind kind)
        {
            var traits = new List<string>();
            if (kind.ObliqueOffence) traits.Add("斜向攻击");
            if (kind.ArrowOffence) traits.Add("箭矢攻击");
            if (kind.AirOffence) traits.Add("远程攻击");
            if (kind.ContactOffence) traits.Add("接触攻击");
            if (kind.CounterOffence) traits.Add("可反击");
            if (!kind.BeCountered) traits.Add("不被反击");
            if (kind.OffenceOnlyBeforeMove) traits.Add("移动前攻击");
            if (kind.ObliqueStratagem) traits.Add("斜向计略");
            if (kind.ObliqueView) traits.Add("斜向视野");
            return traits;
        }

        #endregion

        #region 绘图与通用辅助

        private static void AddLine(Panel canvas, int x, int y, int width, int height, Color color)
        {
            if (width <= 0 || height <= 0) return;
            Place(canvas, new Panel
            {
                Width = width,
                Height = height,
                Background = new SolidBrush(color)
            }, x, y);
        }

        private static void Place(Panel canvas, Widget widget, int x, int y)
        {
            widget.HorizontalAlignment = HorizontalAlignment.Left;
            widget.VerticalAlignment = VerticalAlignment.Top;
            widget.Left = x;
            widget.Top = y;
            canvas.Widgets.Add(widget);
        }

        private static Widget CreateTroopSpriteWidget(MilitaryKind kind, int size, bool active)
        {
            string path = ResolveMoveTexturePath(kind);
            if (!string.IsNullOrEmpty(path))
            {
                return new Image
                {
                    Renderable = new TroopSpriteImage(path, size, active),
                    Width = size,
                    Height = size
                };
            }

            var placeholder = new Panel
            {
                Width = size,
                Height = size,
                Background = new SolidBrush(StripFillColor)
            };
            Label lbl = CreateLabel(kind?.TypeName ?? "兵", Math.Max(MyraSkin.FontSizeMicro, size / 3), MyraSkin.TextSecondary);
            lbl.HorizontalAlignment = HorizontalAlignment.Center;
            lbl.VerticalAlignment = VerticalAlignment.Center;
            placeholder.Widgets.Add(lbl);
            return placeholder;
        }

        internal static string ResolveMoveTexturePath(MilitaryKind kind)
        {
            if (kind == null) return null;
            string configured = kind.Textures.MoveTextureFileName;
            if (!string.IsNullOrEmpty(configured) && Platform.Current.FileExists(configured))
            {
                return configured;
            }
            string fallback = $"Content/Textures/Resources/Troop/{kind.ID}/Move.png";
            return Platform.Current.FileExists(fallback) ? fallback : null;
        }

        private static string FormatDelta(int delta)
        {
            return delta > 0 ? "+" + delta : delta < 0 ? delta.ToString() : "±0";
        }

        private static Color DeltaColor(int delta)
        {
            return delta > 0 ? MyraSkin.TextFriendly : delta < 0 ? MyraSkin.TextHostile : MyraSkin.TextPrimary;
        }

        private static string FormatShort(int value)
        {
            if (value >= 10000)
            {
                return (value / 10000.0).ToString("0.#") + "万";
            }
            return value.ToString("#,0");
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

        /// <summary>
        /// 从兵种 Move.png 精灵表中实时裁切向右朝向的一帧，完成 Alpha 预乘并自动去透明白边居中缓存。
        /// </summary>
        internal sealed class TroopSpriteImage : IImage
        {
            private static readonly Dictionary<string, Texture2D> FrameCache = new Dictionary<string, Texture2D>();

            private readonly string texturePath;
            private readonly bool active;

            public Point Size { get; }

            public TroopSpriteImage(string texturePath, int displaySize, bool active)
            {
                this.texturePath = texturePath;
                this.active = active;
                this.Size = new Point(displaySize, displaySize);
            }

            public void Draw(RenderContext context, Rectangle dest, Color color)
            {
                Texture2D frame = GetOrCreateFrame(this.texturePath);
                if (frame == null || frame.IsDisposed)
                {
                    return;
                }

                Color tint = this.active ? color : new Color(150, 155, 160, 185);
                context.Draw(frame, dest, null, tint, 0f, 0f, TextureFiltering.Linear);
            }

            private static Texture2D GetOrCreateFrame(string path)
            {
                if (FrameCache.TryGetValue(path, out Texture2D cached) && cached != null && !cached.IsDisposed)
                {
                    return cached;
                }

                Texture2D sheet = CacheManager.LoadTextureForDraw(path, out _);
                if (sheet == null || sheet.IsDisposed || sheet.Height < 8 || sheet.Width < 8)
                {
                    return null;
                }

                int frameSize = Math.Min(sheet.Width, sheet.Height / 8);
                if (frameSize <= 0) return null;

                int row = sheet.Height >= frameSize * 5 ? 4 : 0;
                var srcRect = new Rectangle(0, row * frameSize, frameSize, frameSize);

                var raw = new Color[frameSize * frameSize];
                sheet.GetData(0, srcRect, raw, 0, raw.Length);

                int minX = frameSize, minY = frameSize, maxX = -1, maxY = -1;
                for (int y = 0; y < frameSize; y++)
                {
                    int rowOffset = y * frameSize;
                    for (int x = 0; x < frameSize; x++)
                    {
                        Color c = raw[rowOffset + x];
                        raw[rowOffset + x] = Color.FromNonPremultiplied(c.R, c.G, c.B, c.A);
                        if (c.A >= 16)
                        {
                            if (x < minX) minX = x;
                            if (x > maxX) maxX = x;
                            if (y < minY) minY = y;
                            if (y > maxY) maxY = y;
                        }
                    }
                }

                int cropW;
                int cropH;
                if (maxX >= minX && maxY >= minY)
                {
                    cropW = maxX - minX + 1;
                    cropH = maxY - minY + 1;
                }
                else
                {
                    minX = 0;
                    minY = 0;
                    cropW = frameSize;
                    cropH = frameSize;
                }

                const int pad = 2;
                int side = Math.Max(cropW, cropH) + 2 * pad;
                int offsetX = (side - cropW) / 2;
                int offsetY = (side - cropH) / 2;

                var dst = new Color[side * side];
                for (int y = 0; y < cropH; y++)
                {
                    int srcRow = (minY + y) * frameSize + minX;
                    int dstRow = (offsetY + y) * side + offsetX;
                    Array.Copy(raw, srcRow, dst, dstRow, cropW);
                }

                var result = new Texture2D(sheet.GraphicsDevice, side, side);
                result.SetData(dst);
                FrameCache[path] = result;
                return result;
            }
        }

        private sealed class RouteTreeNode
        {
            public readonly MilitaryKind Kind;
            public readonly int Depth;
            public readonly List<RouteTreeNode> Children = new List<RouteTreeNode>();
            public int CenterY;

            public RouteTreeNode(MilitaryKind kind, int depth)
            {
                this.Kind = kind;
                this.Depth = depth;
            }
        }

        private sealed class MilitaryItem
        {
            public readonly Military Military;
            public readonly List<TargetCheck> DirectChecks;
            public readonly bool HasReadyTarget;
            public readonly bool JustUpgraded;
            public readonly string StatusBadge;
            public readonly Color StatusColor;

            public MilitaryItem(
                Military military,
                List<TargetCheck> directChecks,
                bool hasReadyTarget,
                bool justUpgraded,
                string statusBadge,
                Color statusColor)
            {
                this.Military = military;
                this.DirectChecks = directChecks;
                this.HasReadyTarget = hasReadyTarget;
                this.JustUpgraded = justUpgraded;
                this.StatusBadge = statusBadge;
                this.StatusColor = statusColor;
            }
        }

        private sealed class TargetCheck
        {
            public readonly MilitaryKind Target;
            public readonly bool CanUpgradeNow;
            public readonly bool BlockedOnlyByExp;
            public readonly string ShortBlocker;
            public readonly List<string> BlockerSummary;
            public readonly List<KeyValuePair<string, bool?>> ConditionItems;
            public readonly string ResourceGuidance;
            public readonly int AfterQuantity;
            public readonly int AfterExperience;
            public readonly int ReturnedPopulation;

            public TargetCheck(
                MilitaryKind target,
                bool canUpgradeNow,
                bool blockedOnlyByExp,
                string shortBlocker,
                List<string> blockerSummary,
                List<KeyValuePair<string, bool?>> conditionItems,
                string resourceGuidance,
                int afterQuantity,
                int afterExperience,
                int returnedPopulation)
            {
                this.Target = target;
                this.CanUpgradeNow = canUpgradeNow;
                this.BlockedOnlyByExp = blockedOnlyByExp;
                this.ShortBlocker = shortBlocker;
                this.BlockerSummary = blockerSummary;
                this.ConditionItems = conditionItems;
                this.ResourceGuidance = resourceGuidance;
                this.AfterQuantity = afterQuantity;
                this.AfterExperience = afterExperience;
                this.ReturnedPopulation = returnedPopulation;
            }
        }

        #endregion
    }
}
