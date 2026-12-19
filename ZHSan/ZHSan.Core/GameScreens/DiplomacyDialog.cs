using FontStashSharp.RichText;
using GameGlobal;
using GameManager;
using GameObjects;
using GameObjects.FactionDetail;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Myra.Events;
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
    /// 外交主面板（参考现代策略游戏宽敞双栏+四分页布局，背景、边框与按钮沿用 MyraSkin 通用样式）：
    /// 左侧：势力筛选/排序条 + 三列君主头像卡片网格（带关系值与条约角标）。
    /// 右侧：顶部双方名旗与君主头像、关系等级及条约状态标签；中间四分页（关系概览 / 外交谈判 / 外交行动 / 外交记录）。
    /// 外交谈判采用左右并排“我方提供 / 对方提供”条款框 + 双方条约栏，点击「+ 添加条款 / + 添加条约」弹出分类条款窗口。
    /// 底部：说明与回应栏 + 「依其所请」「提出议案 / 缔约」「关闭」。
    /// </summary>
    internal class DiplomacyDialog
    {
        private const int ScreenMarginX = 36;
        private const int ScreenMarginY = 24;
        private const int MinDialogWidth = 980;
        private const int MaxDialogWidth = 1120;
        private const int MinDialogHeight = 580;
        private const int MaxDialogHeight = 660;

        private const int DialogPadding = 28;
        private const int DialogPaddingTop = 7;
        private const int PanelPadding = 14;
        private const int PanelTitleTop = 12;
        private const int PanelTitleHeight = 28;
        private const int SectionSpacing = 12;
        private const int ScrollBarWidth = 18;

        // 左侧三列势力卡片尺寸
        private const int CardWidth = 92;
        private const int CardHeight = 142;
        private const int CardSpacing = 6;
        private const int CardsPerRow = 3;
        private const int CardPortraitWidth = 64;
        private const int CardPortraitHeight = 76;
        private const int LeftInnerWidth = CardsPerRow * CardWidth + (CardsPerRow - 1) * CardSpacing + ScrollBarWidth;
        private const int LeftPanelWidth = LeftInnerWidth + 2 * PanelPadding;
        private const int FilterBarHeight = 32;

        // 右侧顶栏名旗与君主头像
        private const string NameBannerTexture = "Content/Textures/GameComponents/Diplomacy/NameBanner.png";
        private const int BannerWidth = 30;
        private const int BannerHeight = 78;
        private const int HeaderPortraitWidth = 62;
        private const int HeaderPortraitHeight = 78;
        private const int HeaderHeight = 82;
        private const int TabBarHeight = 34;
        private const int FooterHeight = 50;
        private const int BottomButtonWidth = 96;
        private const int DragThreshold = 6;

        private static readonly Color SubCardColor = new Color(22, 33, 41);
        private static readonly Color DarkBoxColor = new Color(18, 28, 36);
        private static readonly Color SubtleBorder = new Color(68, 86, 98);
        private static readonly Color ActiveTabColor = new Color(38, 72, 92);

        private enum FactionFilterKind
        {
            All,
            Adjacent,
            Allied,
            HasTreaty,
            Friendly,
            Hostile
        }

        private enum FactionSortKind
        {
            Relation,
            Power,
            Cities
        }

        private enum RightTabKind
        {
            Overview = 0,
            Negotiation = 1,
            Actions = 2,
            Records = 3
        }

        private enum RecordFilterKind
        {
            Pair,
            OurFaction,
            Breaches,
            Global
        }

        private readonly Architecture architecture;
        private readonly Faction faction;
        private readonly DiplomacyDeal proposal;
        private readonly Action<DiplomacyKind, DiplomaticRelation, DiplomacyDeal> onConfirm;
        private readonly Action<DiplomacyDeal> onConclude;
        private readonly Action onCancel;
        private readonly List<DiplomaticRelation> allRelations;
        private readonly List<Person> envoys;

        private readonly int dialogWidth;
        private readonly int dialogHeight;
        private readonly int contentWidth;
        private readonly int bodyHeight;
        private readonly int rightPanelWidth;
        private readonly int rightInnerWidth;
        private readonly int rightTabContentHeight;

        private FactionFilterKind factionFilter = FactionFilterKind.All;
        private FactionSortKind factionSort = FactionSortKind.Relation;
        private RightTabKind activeTab = RightTabKind.Negotiation;
        private RecordFilterKind recordFilter = RecordFilterKind.Pair;

        private List<DiplomaticRelation> visibleRelations = new List<DiplomaticRelation>();
        private DiplomaticRelation selectedRelation;
        private List<Person> selectedEnvoys = new List<Person>();
        private DiplomacyDeal deal;
        private DiplomacyResponse response;
        private bool accepted;
        // 需要二次点击确认的高风险单方面行动（如解除同盟、撕毁条约宣战）
        private DiplomacyKind? pendingConfirmAction;

        // UI 引用
        private Panel mask;
        private Widget root;
        private MyraPicker picker;
        private Label leftTitleLabel;
        private Label filterBtnLabel;
        private Label sortBtnLabel;
        private FactionListViewer leftScrollViewer;
        private VerticalStackPanel cardsRows;
        private readonly Dictionary<DiplomaticRelation, Button> cardButtons = new();

        private Widget targetSide;
        private Image targetBannerImage;
        private Label targetBannerLabel;
        private Image targetPortraitImage;
        private Label relationHeaderLabel;
        private Label statusTagsLabel;

        private readonly Dictionary<RightTabKind, (Button Button, Label Label)> tabButtons = new();
        private Panel tabContentHost;

        private Label hintLabel;
        private Label reasonLabel;
        private Image warningIcon;
        private Button agreeButton;
        private Button okButton;
        private Label okLabel;

        // 触屏拖拽滚动
        private readonly List<ScrollViewer> dragViewers = new List<ScrollViewer>();
        private ScrollViewer activeDragViewer;
        private int? dragLastY;
        private int dragDistance;

        private bool IsCounter => this.proposal != null;

        private DiplomacyDialog(Architecture architecture, DiplomaticRelation selected, Action<DiplomacyKind, DiplomaticRelation, DiplomacyDeal> onConfirm)
        {
            this.architecture = architecture;
            this.faction = architecture.BelongedFaction;
            this.onConfirm = onConfirm;
            this.allRelations = architecture.GetEnhanceDiplomaticRelationList().ToList();
            var diplomaticPersons = architecture.GetDiplomaticPersons();
            this.envoys = architecture.GetPersonsExcludeNvGuan()
                .Where(x => diplomaticPersons.Contains(x))
                .OrderByDescending(x => x.Politics)
                .ToList();
            this.selectedEnvoys = this.envoys.Take(1).ToList();

            this.ComputeDimensions(out this.dialogWidth, out this.dialogHeight, out this.contentWidth, out this.bodyHeight, out this.rightPanelWidth, out this.rightInnerWidth, out this.rightTabContentHeight);
            this.ApplyFilterAndSort();

            if (selected != null && this.allRelations.Contains(selected))
            {
                this.SelectRelation(selected);
            }
            else if (this.visibleRelations.Count > 0)
            {
                this.SelectRelation(this.visibleRelations[0]);
            }
        }

        private DiplomacyDialog(DiplomacyDeal proposal, Action<DiplomacyDeal> onConclude, Action onCancel)
        {
            this.proposal = proposal;
            this.faction = proposal.Target;
            this.architecture = proposal.Target.Capital;
            this.onConclude = onConclude;
            this.onCancel = onCancel;
            this.envoys = new List<Person>();
            Session.Current.Scenario.TryGetDiplomaticRelation(proposal.Source.ID, proposal.Target.ID, out var relation);
            this.allRelations = relation != null ? new List<DiplomaticRelation> { relation } : new List<DiplomaticRelation>();
            this.visibleRelations = new List<DiplomaticRelation>(this.allRelations);
            this.selectedRelation = relation;
            this.deal = proposal.Reverse(this.architecture);
            this.deal.ReplyEagerness = Math.Max(0, -DiplomacyEvaluator.Evaluate(this.deal));

            this.ComputeDimensions(out this.dialogWidth, out this.dialogHeight, out this.contentWidth, out this.bodyHeight, out this.rightPanelWidth, out this.rightInnerWidth, out this.rightTabContentHeight);
        }

        private void ComputeDimensions(out int dW, out int dH, out int cW, out int bH, out int rW, out int rInnerW, out int tabH)
        {
            Point size = MyraUI.LayoutSize;
            dW = MathHelper.Clamp(size.X - 2 * ScreenMarginX, MinDialogWidth, MaxDialogWidth);
            dH = MathHelper.Clamp(size.Y - 2 * ScreenMarginY, MinDialogHeight, MaxDialogHeight);
            cW = dW - 2 * DialogPadding;
            // 顶部标题约 34px + 间距 10*2 + 底部栏 FooterHeight
            bH = dH - DialogPaddingTop - DialogPadding - 34 - FooterHeight - 20;
            rW = cW - LeftPanelWidth - SectionSpacing;
            rInnerW = rW - 2 * PanelPadding;
            // 右侧采用 PlainPanelBackground，上下内边距各 PanelPadding，内部含 HeaderHeight + TabBarHeight + 间距
            tabH = bH - 2 * PanelPadding - HeaderHeight - TabBarHeight - 22;
        }

        public static void Show(Architecture architecture, DiplomaticRelation selected, Action<DiplomacyKind, DiplomaticRelation, DiplomacyDeal> onConfirm)
        {
            new DiplomacyDialog(architecture, selected, onConfirm).Open();
        }

        public static void ShowCounter(DiplomacyDeal proposal, Action<DiplomacyDeal> onConclude, Action onCancel)
        {
            new DiplomacyDialog(proposal, onConclude, onCancel).Open();
        }

        private void Open()
        {
            Session.MainGame.mainGameScreen.PushUndoneWork(new UndoneWorkItem(UndoneWorkKind.SubDialog, DialogKind.Diplomacy));
            Desktop desktop = MyraUI.Desktop;
            desktop.TouchDown += this.Desktop_TouchDown;
            desktop.TouchMoved += this.Desktop_TouchMoved;
            desktop.TouchUp += this.Desktop_TouchUp;
            this.root = this.Build();
            MyraUI.Show(this.root, () =>
            {
                if (this.picker != null && this.picker.IsOpen)
                {
                    this.picker.Close();
                }
                else
                {
                    this.Close(this.onCancel);
                }
            });
        }

        private void Close(Action afterClose)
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
                afterClose?.Invoke();
            });
        }

        private Widget Build()
        {
            var dialog = new VerticalStackPanel
            {
                Width = this.dialogWidth,
                Height = this.dialogHeight,
                Spacing = 10,
                Padding = new Thickness(DialogPadding, DialogPaddingTop, DialogPadding, DialogPadding),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Background = MyraSkin.PanelBackground
            };

            dialog.Widgets.Add(new Label
            {
                Text = this.IsCounter ? "回复来使" : "外交",
                Font = TextManager.GetFont(MyraSkin.FontSizeTitle),
                TextColor = MyraSkin.TextTitle,
                HorizontalAlignment = HorizontalAlignment.Center,
                Height = 34
            });

            var body = new HorizontalStackPanel
            {
                Spacing = SectionSpacing,
                Height = this.bodyHeight
            };
            body.Widgets.Add(this.BuildLeftFactionPanel());
            body.Widgets.Add(this.BuildRightMainPanel());
            dialog.Widgets.Add(body);
            dialog.Widgets.Add(this.BuildBottomFooter());

            this.RefreshAll();

            this.mask = new Panel
            {
                Background = new SolidBrush(new Color(0, 0, 0, 150))
            };
            this.mask.Widgets.Add(dialog);
            return this.mask;
        }

        #region Left Faction Panel

        private Widget BuildLeftFactionPanel()
        {
            var panel = new VerticalStackPanel
            {
                Width = LeftPanelWidth,
                Height = this.bodyHeight,
                Spacing = 8,
                Padding = new Thickness(PanelPadding, PanelTitleTop, PanelPadding, PanelPadding),
                Background = MyraSkin.PanelBackground
            };

            var titleRow = new Panel { Height = PanelTitleHeight };
            this.leftTitleLabel = CreateLabel("", MyraSkin.FontSizePrimary, MyraSkin.TextTitle);
            titleRow.Widgets.Add(this.leftTitleLabel);
            panel.Widgets.Add(titleRow);

            // 筛选与排序条（对照参考图2：“全部势力 | 关系排序 v”）
            if (!this.IsCounter)
            {
                var filterBar = new HorizontalStackPanel
                {
                    Width = LeftInnerWidth,
                    Height = FilterBarHeight,
                    Background = new FrameBrush(DarkBoxColor, SubtleBorder, false)
                };

                int halfW = (LeftInnerWidth - 1) / 2;
                this.filterBtnLabel = new Label
                {
                    Text = "",
                    Font = TextManager.GetFont(MyraSkin.FontSizeCaption),
                    TextColor = MyraSkin.TextPrimary,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                var filterBtn = new Button
                {
                    Content = this.filterBtnLabel,
                    Width = halfW,
                    Height = FilterBarHeight,
                    Background = Transparent,
                    FocusedBackground = Transparent,
                    OverBackground = new SolidBrush(MyraSkin.ListRowOverColor),
                    PressedBackground = new SolidBrush(ActiveTabColor)
                };
                filterBtn.Click += (s, a) =>
                {
                    this.factionFilter = (FactionFilterKind)(((int)this.factionFilter + 1) % Enum.GetValues(typeof(FactionFilterKind)).Length);
                    this.ApplyFilterAndSort();
                    if (this.visibleRelations.Count > 0 && (this.selectedRelation == null || !this.visibleRelations.Contains(this.selectedRelation)))
                    {
                        this.SelectRelation(this.visibleRelations[0]);
                    }
                    this.RebuildFactionCards();
                    this.RefreshAll();
                };

                this.sortBtnLabel = new Label
                {
                    Text = "",
                    Font = TextManager.GetFont(MyraSkin.FontSizeCaption),
                    TextColor = MyraSkin.TextHighlight,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                var sortBtn = new Button
                {
                    Content = this.sortBtnLabel,
                    Width = LeftInnerWidth - halfW - 1,
                    Height = FilterBarHeight,
                    Background = Transparent,
                    FocusedBackground = Transparent,
                    OverBackground = new SolidBrush(MyraSkin.ListRowOverColor),
                    PressedBackground = new SolidBrush(ActiveTabColor)
                };
                sortBtn.Click += (s, a) =>
                {
                    this.factionSort = (FactionSortKind)(((int)this.factionSort + 1) % Enum.GetValues(typeof(FactionSortKind)).Length);
                    this.ApplyFilterAndSort();
                    this.RebuildFactionCards();
                };

                filterBar.Widgets.Add(filterBtn);
                filterBar.Widgets.Add(new Panel { Width = 1, Height = FilterBarHeight - 8, VerticalAlignment = VerticalAlignment.Center, Background = new SolidBrush(SubtleBorder) });
                filterBar.Widgets.Add(sortBtn);
                panel.Widgets.Add(filterBar);
            }

            this.cardsRows = new VerticalStackPanel { Spacing = CardSpacing };
            int listHeight = this.bodyHeight - PanelTitleTop - PanelTitleHeight - PanelPadding - 16 - (this.IsCounter ? 0 : FilterBarHeight + 8);
            this.leftScrollViewer = new FactionListViewer
            {
                Content = this.cardsRows,
                ShowHorizontalScrollBar = false,
                Width = LeftInnerWidth,
                Height = Math.Max(160, listHeight)
            };
            this.dragViewers.Add(this.leftScrollViewer);
            panel.Widgets.Add(this.leftScrollViewer);

            this.RebuildFactionCards();
            return panel;
        }

        private void ApplyFilterAndSort()
        {
            if (this.IsCounter)
            {
                this.visibleRelations = new List<DiplomaticRelation>(this.allRelations);
                return;
            }

            IEnumerable<DiplomaticRelation> query = this.allRelations;
            query = this.factionFilter switch
            {
                FactionFilterKind.Adjacent => query.Where(r => this.faction.adjacentTo(r.GetDiplomaticFaction(this.faction.ID))),
                FactionFilterKind.Allied => query.Where(r => r.IsAlliance),
                FactionFilterKind.HasTreaty => query.Where(r => r.HasAnyTreaty),
                FactionFilterKind.Friendly => query.Where(r => r.Relation > 0),
                FactionFilterKind.Hostile => query.Where(r => r.Relation < 0),
                _ => query
            };

            query = this.factionSort switch
            {
                FactionSortKind.Power => query.OrderByDescending(r => r.GetDiplomaticFaction(this.faction.ID)?.Power ?? 0).ThenByDescending(r => r.Relation),
                FactionSortKind.Cities => query.OrderByDescending(r => r.GetDiplomaticFaction(this.faction.ID)?.ArchitectureCount ?? 0).ThenByDescending(r => r.Relation),
                _ => query.OrderByDescending(r => r.Relation).ThenByDescending(r => r.IsAlliance ? 1 : 0)
            };

            this.visibleRelations = query.ToList();
        }

        private void RebuildFactionCards()
        {
            this.cardsRows.Widgets.Clear();
            this.cardButtons.Clear();

            if (this.leftTitleLabel != null)
            {
                this.leftTitleLabel.Text = this.IsCounter ? "来使势力" : $"外交势力（{this.visibleRelations.Count}）";
            }
            if (this.filterBtnLabel != null)
            {
                this.filterBtnLabel.Text = this.factionFilter switch
                {
                    FactionFilterKind.Adjacent => "接壤势力",
                    FactionFilterKind.Allied => "同盟势力",
                    FactionFilterKind.HasTreaty => "条约势力",
                    FactionFilterKind.Friendly => "友好势力",
                    FactionFilterKind.Hostile => "敌对势力",
                    _ => "全部势力"
                };
            }
            if (this.sortBtnLabel != null)
            {
                this.sortBtnLabel.Text = this.factionSort switch
                {
                    FactionSortKind.Power => "实力排序",
                    FactionSortKind.Cities => "城池排序",
                    _ => "关系排序"
                };
            }

            if (this.visibleRelations.Count == 0)
            {
                this.cardsRows.Widgets.Add(CreateSpacer(24));
                var empty = CreateLabel("暂无符合筛选条件的势力", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary);
                empty.HorizontalAlignment = HorizontalAlignment.Center;
                this.cardsRows.Widgets.Add(empty);
                return;
            }

            HorizontalStackPanel row = null;
            foreach (var rel in this.visibleRelations)
            {
                if (row == null || row.Widgets.Count >= CardsPerRow)
                {
                    row = new HorizontalStackPanel { Spacing = CardSpacing };
                    this.cardsRows.Widgets.Add(row);
                }
                Button card = this.CreateFactionCard(rel);
                this.cardButtons[rel] = card;
                row.Widgets.Add(card);
            }

            int idx = this.selectedRelation != null ? this.visibleRelations.IndexOf(this.selectedRelation) : -1;
            if (idx >= 0)
            {
                int selectedRow = idx / CardsPerRow;
                this.leftScrollViewer.PendingScrollY = Math.Max(0, selectedRow - 1) * (CardHeight + CardSpacing);
            }
            this.RefreshCardBorders();
        }

        private Button CreateFactionCard(DiplomaticRelation relation)
        {
            Faction target = relation.GetDiplomaticFaction(this.faction.ID);
            var content = new VerticalStackPanel
            {
                Spacing = 2,
                Padding = new Thickness(4, 5, 4, 4)
            };

            var portraitBox = new Panel
            {
                Width = CardPortraitWidth,
                Height = CardPortraitHeight,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            portraitBox.Widgets.Add(new Image
            {
                Renderable = new PortraitImage(target.Leader, PortraitSize.Small, CardPortraitWidth, CardPortraitHeight),
                Width = CardPortraitWidth,
                Height = CardPortraitHeight
            });

            string badge = DiplomacyTreatyHelper.GetCardBadgeText(relation);
            if (!string.IsNullOrEmpty(badge))
            {
                var badgePanel = new Panel
                {
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Top,
                    Padding = new Thickness(3, 0, 3, 0),
                    Background = new SolidBrush(new Color(14, 24, 32, 220))
                };
                badgePanel.Widgets.Add(new Label
                {
                    Text = badge,
                    Font = TextManager.GetFont(MyraSkin.FontSizeMicro),
                    TextColor = relation.IsAlliance ? MyraSkin.TextFriendly : MyraSkin.TextHighlight
                });
                portraitBox.Widgets.Add(badgePanel);
            }
            content.Widgets.Add(portraitBox);

            content.Widgets.Add(new Panel
            {
                Width = CardPortraitWidth,
                Height = 3,
                HorizontalAlignment = HorizontalAlignment.Center,
                Background = new SolidBrush(target.FactionColor)
            });

            var nameLabel = new Label
            {
                Text = TextManager.TruncateText(target.Name, CardWidth - 8, (float)MyraSkin.FontSizeBody / 30f),
                Font = TextManager.GetFont(MyraSkin.FontSizeBody),
                TextColor = MyraSkin.TextPrimary,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            content.Widgets.Add(nameLabel);

            var relLabel = new Label
            {
                Text = relation.Relation.ToString(),
                Font = TextManager.GetFont(MyraSkin.FontSizeMicro),
                TextColor = GetStatusColor(relation),
                HorizontalAlignment = HorizontalAlignment.Center
            };
            content.Widgets.Add(relLabel);

            var card = new Button
            {
                Content = content,
                Width = CardWidth,
                Height = CardHeight,
                Background = new SolidBrush(MyraSkin.ListRowColor),
                FocusedBackground = new SolidBrush(MyraSkin.ListRowColor),
                OverBackground = new SolidBrush(MyraSkin.ListRowOverColor),
                PressedBackground = new SolidBrush(MyraSkin.ListRowOverColor),
                BorderThickness = new Thickness(2)
            };
            card.Click += (s, a) =>
            {
                if (this.dragDistance <= DragThreshold && !this.IsCounter)
                {
                    this.SelectRelation(relation);
                    this.RefreshAll();
                }
            };
            return card;
        }

        private void RefreshCardBorders()
        {
            foreach (var kv in this.cardButtons)
            {
                bool isSel = kv.Key == this.selectedRelation;
                kv.Value.Border = new SolidBrush(isSel ? MyraSkin.TextHighlight : SubtleBorder);
                kv.Value.Background = new SolidBrush(isSel ? ActiveTabColor : MyraSkin.ListRowColor);
                kv.Value.FocusedBackground = kv.Value.Background;
            }
        }

        #endregion

        #region Right Main Panel (Header + 4 Tabs + Body)

        private Widget BuildRightMainPanel()
        {
            var panel = new VerticalStackPanel
            {
                Width = this.rightPanelWidth,
                Height = this.bodyHeight,
                Spacing = 10,
                Padding = new Thickness(PanelPadding),
                Background = MyraSkin.PlainPanelBackground
            };

            panel.Widgets.Add(this.BuildRightHeader());
            panel.Widgets.Add(this.BuildTabBar());

            this.tabContentHost = new Panel
            {
                Width = this.rightInnerWidth,
                Height = this.rightTabContentHeight
            };
            panel.Widgets.Add(this.tabContentHost);
            return panel;
        }

        private Widget BuildRightHeader()
        {
            var header = new Panel
            {
                Width = this.rightInnerWidth,
                Height = HeaderHeight
            };

            // 左侧：我方名旗 + 君主头像
            var ourSide = new HorizontalStackPanel
            {
                Spacing = 6,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            };
            ourSide.Widgets.Add(CreateBanner(this.faction, out _, out _));
            ourSide.Widgets.Add(CreateHeaderPortrait(this.faction.Leader));
            header.Widgets.Add(ourSide);

            // 右侧：对方君主头像 + 名旗
            var tSide = new HorizontalStackPanel
            {
                Spacing = 6,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            this.targetPortraitImage = CreateHeaderPortrait(null);
            tSide.Widgets.Add(this.targetPortraitImage);
            tSide.Widgets.Add(CreateBanner(null, out this.targetBannerImage, out this.targetBannerLabel));
            this.targetSide = tSide;
            header.Widgets.Add(tSide);

            // 中间：关系等级·数值 + 条约状态标签行（对照参考图2）
            var center = new VerticalStackPanel
            {
                Spacing = 6,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Width = this.rightInnerWidth - 2 * (BannerWidth + HeaderPortraitWidth + 16)
            };
            this.relationHeaderLabel = new Label
            {
                Text = "",
                Font = TextManager.GetFont(MyraSkin.FontSizeHeading),
                TextColor = MyraSkin.TextPrimary,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            this.statusTagsLabel = new Label
            {
                Text = "",
                Font = TextManager.GetFont(MyraSkin.FontSizeCaption),
                TextColor = MyraSkin.TextSecondary,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlign = TextHorizontalAlignment.Center,
                Wrap = true,
                Width = this.rightInnerWidth - 2 * (BannerWidth + HeaderPortraitWidth + 20)
            };
            center.Widgets.Add(this.relationHeaderLabel);
            center.Widgets.Add(this.statusTagsLabel);
            header.Widgets.Add(center);

            return header;
        }

        private Widget BuildTabBar()
        {
            var bar = new HorizontalStackPanel
            {
                Width = this.rightInnerWidth,
                Height = TabBarHeight,
                Spacing = 4
            };

            var tabs = new[]
            {
                (RightTabKind.Overview, "关系概览"),
                (RightTabKind.Negotiation, "外交谈判"),
                (RightTabKind.Actions, "外交行动"),
                (RightTabKind.Records, "外交记录")
            };

            int tabW = (this.rightInnerWidth - 3 * 4) / 4;
            for (int i = 0; i < tabs.Length; i++)
            {
                var (kind, name) = tabs[i];
                int w = i == tabs.Length - 1 ? this.rightInnerWidth - 3 * (tabW + 4) : tabW;
                var label = new Label
                {
                    Text = name,
                    Font = TextManager.GetFont(MyraSkin.FontSizeBody),
                    TextColor = MyraSkin.TextPrimary,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                var btn = new Button
                {
                    Content = label,
                    Width = w,
                    Height = TabBarHeight,
                    OverBackground = new FrameBrush(MyraSkin.ListRowOverColor, SubtleBorder, false),
                    PressedBackground = new FrameBrush(ActiveTabColor, MyraSkin.TextHighlight, false)
                };
                if (this.IsCounter && kind == RightTabKind.Actions)
                {
                    btn.Enabled = false;
                }
                RightTabKind captured = kind;
                btn.Click += (s, a) =>
                {
                    if (this.activeTab != captured)
                    {
                        this.activeTab = captured;
                        this.pendingConfirmAction = null;
                        this.RefreshHeaderAndTabs();
                        this.RefreshFooter();
                    }
                };
                this.tabButtons[kind] = (btn, label);
                bar.Widgets.Add(btn);
            }
            return bar;
        }

        private void RefreshTabButtons()
        {
            foreach (var kv in this.tabButtons)
            {
                bool active = kv.Key == this.activeTab;
                bool enabled = kv.Value.Button.Enabled;
                IBrush bg = active
                    ? new FrameBrush(ActiveTabColor, MyraSkin.TextHighlight, false)
                    : new FrameBrush(SubCardColor, SubtleBorder, false);
                kv.Value.Button.Background = bg;
                kv.Value.Button.FocusedBackground = bg;
                kv.Value.Label.TextColor = !enabled ? MyraSkin.TextDisabled : active ? MyraSkin.TextHighlight : MyraSkin.TextPrimary;
            }
        }

        private void RebuildActiveTabContent()
        {
            this.tabContentHost.Widgets.Clear();
            // 重置拖拽列表，仅保留左侧势力列表
            this.dragViewers.Clear();
            if (this.leftScrollViewer != null) this.dragViewers.Add(this.leftScrollViewer);

            if (this.selectedRelation == null)
            {
                var empty = CreateLabel("请在左侧选择一个外交势力。", 16, MyraSkin.TextSecondary);
                empty.HorizontalAlignment = HorizontalAlignment.Center;
                empty.VerticalAlignment = VerticalAlignment.Center;
                this.tabContentHost.Widgets.Add(empty);
                return;
            }

            switch (this.activeTab)
            {
                case RightTabKind.Overview:
                    this.tabContentHost.Widgets.Add(this.BuildOverviewTab());
                    break;
                case RightTabKind.Negotiation:
                    this.tabContentHost.Widgets.Add(this.BuildNegotiationTab());
                    break;
                case RightTabKind.Actions:
                    this.tabContentHost.Widgets.Add(this.BuildActionsTab());
                    break;
                case RightTabKind.Records:
                    this.tabContentHost.Widgets.Add(this.BuildRecordsTab());
                    break;
            }
        }

        #endregion

        #region Tab 0: 关系概览与外交情报

        private Widget BuildOverviewTab()
        {
            int innerW = this.rightInnerWidth - ScrollBarWidth - 4;
            var stack = new VerticalStackPanel { Spacing = 10, Width = innerW };
            Faction target = this.selectedRelation.GetDiplomaticFaction(this.faction.ID);
            DiplomaticRelation rel = this.selectedRelation;

            // 1. 当前生效条约卡片
            var treatyCard = CreateSectionBox(innerW, "当前生效条约");
            var treatyList = new VerticalStackPanel { Spacing = 6, Width = innerW - 24 };
            int activeCount = 0;

            void AddTreatyRow(string badge, Color color, string detail, Action onRenew = null)
            {
                activeCount++;
                var row = new Panel { Width = innerW - 24, Height = 30 };
                var left = new HorizontalStackPanel { Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
                left.Widgets.Add(CreateTag(badge, color));
                var lbl = CreateLabel(detail, MyraSkin.FontSizeCaption, MyraSkin.TextPrimary);
                lbl.VerticalAlignment = VerticalAlignment.Center;
                left.Widgets.Add(lbl);
                row.Widgets.Add(left);
                if (onRenew != null && !this.IsCounter)
                {
                    var renewBtn = CreateCompactButton("续约", 56, onRenew);
                    renewBtn.HorizontalAlignment = HorizontalAlignment.Right;
                    renewBtn.VerticalAlignment = VerticalAlignment.Center;
                    row.Widgets.Add(renewBtn);
                }
                treatyList.Widgets.Add(row);
            }

            if (rel.IsAlliance)
            {
                AddTreatyRow("军事同盟", MyraSkin.TextFriendly,
                    $"剩余 {rel.AllianceMonths} 个月（共享视野、协同夹击、允许借道、通商红利+25%）",
                    rel.AllianceMonths < 36 ? () => this.JumpToClause(DiplomacyClauseMode.MutualTreaty, DiplomacyClauseType.Alliance) : null);
            }
            if (rel.Truce > 0)
            {
                AddTreatyRow("停战协议", MyraSkin.TextHighlight, $"剩余 {rel.Truce} 天（期间互不进攻，每月缓和关系）",
                    rel.Truce < 720 ? () => this.JumpToClause(DiplomacyClauseMode.MutualTreaty, DiplomacyClauseType.Truce) : null);
            }
            if (rel.IsNonAggression)
            {
                AddTreatyRow("互不侵犯", MyraSkin.TextFriendly, $"剩余 {rel.NonAggressionMonths} 个月（期间不得开战，每月升温关系）",
                    rel.NonAggressionMonths < 24 ? () => this.JumpToClause(DiplomacyClauseMode.MutualTreaty, DiplomacyClauseType.NonAggression) : null);
            }
            if (rel.IsMilitaryPassage)
            {
                AddTreatyRow("军事通行", MyraSkin.TextHighlight, $"剩余 {rel.MilitaryPassageMonths} 个月（军队与补给线自由借道，打通商路）",
                    rel.MilitaryPassageMonths < 24 ? () => this.JumpToClause(DiplomacyClauseMode.MutualTreaty, DiplomacyClauseType.MilitaryPassage) : null);
            }
            if (rel.IsTrading)
            {
                var route = ResourceTradeHelper.EvaluateTradeRoute(this.faction, target);
                string routeDesc = route.IsReachable ? ResourceTradeHelper.FormatRouteTag(route) : "商路受阻（暂停红利）";
                AddTreatyRow("物产通商", route.IsReachable ? MyraSkin.TextFriendly : MyraSkin.TextWarning,
                    $"剩余 {rel.TradeMonths} 个月 · {routeDesc}",
                    rel.TradeMonths < 24 ? () => this.JumpToClause(DiplomacyClauseMode.MutualTreaty, DiplomacyClauseType.Trade) : null);
            }
            if (rel.HasMarriage)
            {
                string note = string.IsNullOrEmpty(rel.MarriageNote) ? "宗室联姻" : rel.MarriageNote;
                AddTreatyRow("政治联姻", MyraSkin.TextHighlight, $"{note} · 姻亲纽带剩余 {rel.MarriageMonths} 个月（每月关系+3，谈判情面大增）");
            }
            if (rel.HasTribute)
            {
                string dir = rel.TributeFromFactionID == this.faction.ID ? $"我方向{target.Name}进贡" : $"{target.Name}向我方进贡";
                AddTreatyRow("定期贡赋", MyraSkin.TextWarning, $"{dir}：每月 {rel.TributeMonthlyFund:N0} 资金，剩余 {rel.TributeMonths} 个月");
            }
            if (rel.HasJointCampaign && rel.JointCampaignTarget != null)
            {
                AddTreatyRow("共同讨伐", MyraSkin.TextHostile, $"联合讨伐「{rel.JointCampaignTarget.Name}」，剩余 {rel.JointCampaignMonths} 个月");
            }
            if (rel.HasVassal)
            {
                string vText = rel.VassalFactionID == this.faction.ID
                    ? $"我方向{target.Name}称臣归附（每月岁贡都城资金一成），剩余 {rel.VassalMonths} 个月"
                    : $"{target.Name}向我方称臣归附（每月纳贡并增我方声望），剩余 {rel.VassalMonths} 个月";
                AddTreatyRow("藩属称臣", MyraSkin.TextTitle, vText);
            }
            if (rel.HasHostage && rel.HostagePerson != null)
            {
                string hText = rel.HostageOwnerFactionID == this.faction.ID
                    ? $"我方「{rel.HostagePerson.Name}」在{target.Name}为质，剩余 {rel.HostageMonths} 个月"
                    : $"对方「{rel.HostagePerson.Name}」在我方为质，剩余 {rel.HostageMonths} 个月";
                AddTreatyRow("质子担保", MyraSkin.TextHighlight, hText);
            }

            if (activeCount == 0)
            {
                treatyList.Widgets.Add(CreateLabel("当前双方尚未缔结任何外交条约，可在「外交谈判」中拟定条约。", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary));
            }
            treatyCard.Widgets.Add(treatyList);
            stack.Widgets.Add(treatyCard);

            // 2. 双方态势对比卡片
            var statCard = CreateSectionBox(innerW, "双方态势与外交信息");
            int colW = (innerW - 24 - 16) / 2;
            var grid = new HorizontalStackPanel { Spacing = 16 };
            var leftCol = new VerticalStackPanel { Spacing = 4, Width = colW };
            var rightCol = new VerticalStackPanel { Spacing = 4, Width = colW };

            int idealOff = this.faction.Leader != null && target.Leader != null ? Person.GetIdealOffset(this.faction.Leader, target.Leader) : 0;
            string leaderAttitude = target.Leader != null && this.faction.Leader != null
                ? (target.Leader.Hates(this.faction.Leader) ? "厌恶" : target.Leader.IsCloseTo(this.faction.Leader) ? "亲近" : "普通")
                : "普通";
            int ourHeldTargetCap = DiplomacyTreatyHelper.GetCaptivesHeldBy(this.faction, target).Count;
            int targetHeldOurCap = DiplomacyTreatyHelper.GetCaptivesHeldBy(target, this.faction).Count;
            int ourBreach = Session.Current.Scenario.GetRecentBreachCount(this.faction.ID);
            int targetBreach = Session.Current.Scenario.GetRecentBreachCount(target.ID);
            int leftNegs = Math.Max(0, DiplomacyEvaluator.MaxNegotiationsPerMonth - rel.NegotiationCount);

            AddStatPair(leftCol, "势力城池", $"我方 {this.faction.ArchitectureCount} 城  /  对方 {target.ArchitectureCount} 城");
            AddStatPair(leftCol, "实力对比", $"我方 {this.faction.Power:N0}  /  对方 {target.Power:N0}");
            AddStatPair(leftCol, "疆域接壤", this.faction.adjacentTo(target) ? "疆域相接" : "暂未接壤");
            AddStatPair(leftCol, "君主关系", $"相性差 {idealOff}（对方君主{leaderAttitude}我方）");
            AddStatPair(leftCol, "俘虏羁押", $"我押对方 {ourHeldTargetCap} 人  /  对方押我 {targetHeldOurCap} 人");

            AddStatPair(rightCol, "本城库存", $"{this.architecture?.Name} 资 {this.architecture?.Fund:N0} / 粮 {this.architecture?.Food:N0}");
            AddStatPair(rightCol, "对方都城", $"{target.Capital?.Name} 资 {target.Capital?.Fund:N0} / 粮 {target.Capital?.Food:N0}");
            AddStatPair(rightCol, "本月可谈", $"剩余 {leftNegs} / {DiplomacyEvaluator.MaxNegotiationsPerMonth} 次");
            AddStatPair(rightCol, "外交信誉", $"我方 {DiplomacyTreatyHelper.GetCreditText(ourBreach)}({ourBreach})  /  对方 {DiplomacyTreatyHelper.GetCreditText(targetBreach)}({targetBreach})");
            AddStatPair(rightCol, "商路概览", ResourceTradeHelper.FormatTradeSummary(this.faction, target, rel.IsAlliance));

            grid.Widgets.Add(leftCol);
            grid.Widgets.Add(rightCol);
            statCard.Widgets.Add(grid);
            stack.Widgets.Add(statCard);

            // 3. 外交情报：对方与其他势力的关系
            var intelCard = CreateSectionBox(innerW, $"外交情报 · {target.Name}的他国关系");
            var otherRels = Session.Current.Scenario.GetDiplomaticRelationListByFactionID(target.ID)
                .Where(r => r != rel && r.GetDiplomaticFaction(target.ID) != null && r.GetDiplomaticFaction(target.ID).ArchitectureCount > 0)
                .ToList();
            var allies = otherRels.Where(r => r.IsAlliance).Select(r => $"{r.GetDiplomaticFaction(target.ID).Name}({r.AllianceMonths}月)").ToList();
            var enemies = otherRels.Where(r => !r.IsPeaceTreatyActive && r.Relation <= -100)
                .OrderBy(r => r.Relation).Take(5).Select(r => $"{r.GetDiplomaticFaction(target.ID).Name}({r.Relation})").ToList();
            var traders = otherRels.Where(r => r.IsTrading).Select(r => r.GetDiplomaticFaction(target.ID).Name).ToList();
            var truces = otherRels.Where(r => r.Truce > 0 || r.IsNonAggression).Take(5).Select(r => r.GetDiplomaticFaction(target.ID).Name).ToList();

            var intelStack = new VerticalStackPanel { Spacing = 4, Width = innerW - 24 };
            AddStatPair(intelStack, "现有盟友", allies.Count > 0 ? string.Join("、", allies) : "无", MyraSkin.TextFriendly);
            AddStatPair(intelStack, "主要宿敌", enemies.Count > 0 ? string.Join("、", enemies) : "无", MyraSkin.TextHostile);
            AddStatPair(intelStack, "通商伙伴", traders.Count > 0 ? string.Join("、", traders) : "无", MyraSkin.TextHighlight);
            AddStatPair(intelStack, "停战/和约", truces.Count > 0 ? string.Join("、", truces) : "无", MyraSkin.TextSecondary);
            intelCard.Widgets.Add(intelStack);
            stack.Widgets.Add(intelCard);

            var viewer = new ScrollViewer
            {
                Content = stack,
                ShowHorizontalScrollBar = false,
                Width = this.rightInnerWidth,
                Height = this.rightTabContentHeight
            };
            this.dragViewers.Add(viewer);
            return viewer;
        }

        private static void AddStatPair(VerticalStackPanel container, string key, string val, Color? valColor = null)
        {
            var row = new HorizontalStackPanel { Spacing = 6 };
            var k = CreateLabel(key + "：", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary);
            k.Width = 80;
            row.Widgets.Add(k);
            row.Widgets.Add(CreateWrappedLabel(val, MyraSkin.FontSizeCaption, valColor ?? MyraSkin.TextPrimary, Math.Max(120, (container.Width ?? 300) - 88)));
            container.Widgets.Add(row);
        }

        #endregion

        #region Tab 1: 外交谈判（对照参考图2）

        private Widget BuildNegotiationTab()
        {
            var layout = new VerticalStackPanel
            {
                Spacing = 8,
                Width = this.rightInnerWidth,
                Height = this.rightTabContentHeight
            };

            // 1. 使者行（对照参考图2：“使者：xxx（政治 xx）  [更换使者]”）
            var envoyRow = new Panel
            {
                Width = this.rightInnerWidth,
                Height = 32
            };
            string envoyText;
            if (this.IsCounter)
            {
                envoyText = "使者：对方使者已在都城，谈成即刻交割";
            }
            else if (this.envoys.Count == 0)
            {
                envoyText = "使者：本城无可派遣的武将";
            }
            else if (this.deal?.LeadEnvoy == null)
            {
                envoyText = "使者：未选择";
            }
            else
            {
                Person lead = this.deal.LeadEnvoy;
                int count = this.deal.Envoys.Count;
                envoyText = $"使者：{lead.Name}（政治 {lead.Politics}）" + (count > 1 ? $" 等 {count} 人" : "");
            }
            var envoyLbl = CreateLabel(envoyText, MyraSkin.FontSizeBody, this.deal?.LeadEnvoy != null || this.IsCounter ? MyraSkin.TextPrimary : MyraSkin.TextWarning);
            envoyLbl.VerticalAlignment = VerticalAlignment.Center;
            envoyRow.Widgets.Add(envoyLbl);

            if (!this.IsCounter)
            {
                Button changeEnvoyBtn = MyraSkin.CreateButton("更换使者", 92, out _);
                changeEnvoyBtn.HorizontalAlignment = HorizontalAlignment.Right;
                changeEnvoyBtn.VerticalAlignment = VerticalAlignment.Center;
                changeEnvoyBtn.Enabled = this.envoys.Count > 0;
                changeEnvoyBtn.Click += (s, a) => this.PickEnvoys();
                envoyRow.Widgets.Add(changeEnvoyBtn);
            }
            layout.Widgets.Add(envoyRow);

            // 2. 并排“我方提供”与“对方提供”条款框（对照参考图2）
            int mutualStripHeight = 48;
            int statusBlockHeight = 50;
            int boxesHeight = Math.Max(155, this.rightTabContentHeight - 32 - mutualStripHeight - statusBlockHeight - 26);
            int halfBoxWidth = (this.rightInnerWidth - 12) / 2;

            var columns = new HorizontalStackPanel
            {
                Spacing = 12,
                Width = this.rightInnerWidth,
                Height = boxesHeight
            };
            columns.Widgets.Add(this.BuildOfferBox(true, halfBoxWidth, boxesHeight));
            columns.Widgets.Add(this.BuildOfferBox(false, this.rightInnerWidth - halfBoxWidth - 12, boxesHeight));
            layout.Widgets.Add(columns);

            // 3. 双方条约栏（军事/经济/政治双向条约 + 「+ 添加条约」）
            layout.Widgets.Add(this.BuildMutualStrip(mutualStripHeight));

            // 4. 底部评估信息行（对照参考图2：“对方态度：xxx” + “预计使者行程：X天”）
            var statusBlock = new VerticalStackPanel
            {
                Spacing = 4,
                Width = this.rightInnerWidth,
                Height = statusBlockHeight
            };

            var attRow = new Panel { Width = this.rightInnerWidth, Height = 26 };
            var attLeft = new HorizontalStackPanel { Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
            attLeft.Widgets.Add(CreateLabel("对方态度：", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary));
            if (this.deal == null || this.deal.IsEmpty)
            {
                attLeft.Widgets.Add(CreateLabel("尚未评估", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary));
            }
            else
            {
                int level = DiplomacyEvaluator.GetAttitudeLevel(this.deal);
                attLeft.Widgets.Add(CreateLabel(DiplomacyEvaluator.GetAttitudeText(level), MyraSkin.FontSizeCaption, GetAttitudeColor(level)));
            }
            attRow.Widgets.Add(attLeft);

            if (this.deal != null && !this.deal.IsEmpty)
            {
                var clearBtn = CreateCompactButton("清空条款", 76, () =>
                {
                    this.ChangeDeal(() => this.deal.ClearTerms());
                });
                clearBtn.HorizontalAlignment = HorizontalAlignment.Right;
                clearBtn.VerticalAlignment = VerticalAlignment.Center;
                attRow.Widgets.Add(clearBtn);
            }
            statusBlock.Widgets.Add(attRow);

            string travelText;
            if (this.IsCounter)
            {
                travelText = "预计使者行程：当场交割（对方使者已在城中）";
            }
            else if (this.deal == null || this.selectedRelation == null)
            {
                travelText = "预计使者行程：—";
            }
            else
            {
                int days = DiplomacyDeal.EstimateTravelDays(this.architecture, this.deal.Target);
                travelText = $"预计使者行程：单程约 {days} 天（往返约 {days * 2} 天）";
            }
            statusBlock.Widgets.Add(CreateLabel(travelText, MyraSkin.FontSizeCaption, MyraSkin.TextSecondary));
            layout.Widgets.Add(statusBlock);

            return layout;
        }

        private Widget BuildOfferBox(bool isOurOffer, int boxWidth, int boxHeight)
        {
            int innerW = boxWidth - 20;
            var box = new Panel
            {
                Width = boxWidth,
                Height = boxHeight,
                Padding = new Thickness(10, 8, 10, 8),
                Background = new FrameBrush(SubCardColor, SubtleBorder, false)
            };

            var stack = new VerticalStackPanel
            {
                Spacing = 6,
                Width = innerW,
                Height = boxHeight - 16
            };

            // 框头：标题 + 钱粮简明库存
            var headerRow = new Panel { Width = innerW, Height = 24 };
            headerRow.Widgets.Add(CreateLabel(isOurOffer ? "我方提供" : "对方提供", MyraSkin.FontSizePrimary, MyraSkin.TextTitle));
            Architecture stockArch = isOurOffer ? this.deal?.SourceArchitecture : this.deal?.Target?.Capital;
            if (stockArch != null)
            {
                var stockLbl = new Label
                {
                    Text = $"资{FormatCompactNum(stockArch.Fund)} 粮{FormatCompactNum(stockArch.Food)}",
                    Font = TextManager.GetFont(MyraSkin.FontSizeMicro),
                    TextColor = MyraSkin.TextSecondary,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center
                };
                headerRow.Widgets.Add(stockLbl);
            }
            stack.Widgets.Add(headerRow);
            stack.Widgets.Add(new Panel { Height = 1, Width = innerW, Background = new SolidBrush(SubtleBorder) });

            // 中间条款列表（可滚动）
            var items = this.BuildSideClauseItems(isOurOffer);
            int listH = Math.Max(60, boxHeight - 16 - 24 - 1 - MyraSkin.ButtonHeight - 18);

            if (items.Count == 0)
            {
                var emptyBox = new Panel { Width = innerW, Height = listH };
                var emptyLbl = CreateLabel("暂无谈判条款", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary);
                emptyLbl.HorizontalAlignment = HorizontalAlignment.Center;
                emptyLbl.VerticalAlignment = VerticalAlignment.Center;
                emptyBox.Widgets.Add(emptyLbl);
                stack.Widgets.Add(emptyBox);
            }
            else
            {
                var rows = new VerticalStackPanel { Spacing = 4, Width = innerW - ScrollBarWidth };
                foreach (var item in items)
                {
                    rows.Widgets.Add(this.CreateClauseItemRow(item, innerW - ScrollBarWidth, isOurOffer ? DiplomacyClauseMode.OurOffer : DiplomacyClauseMode.TheirOffer));
                }
                var viewer = new ScrollViewer
                {
                    Content = rows,
                    ShowHorizontalScrollBar = false,
                    Width = innerW,
                    Height = listH
                };
                this.dragViewers.Add(viewer);
                stack.Widgets.Add(viewer);
            }

            // 底部「+ 添加条款」按钮（对照参考图2）
            Button addBtn = MyraSkin.CreateButton("+ 添加条款", innerW, out _);
            addBtn.HorizontalAlignment = HorizontalAlignment.Center;
            addBtn.Click += (s, a) =>
            {
                DiplomacyClauseDialog.Show(this.deal, this.selectedRelation,
                    isOurOffer ? DiplomacyClauseMode.OurOffer : DiplomacyClauseMode.TheirOffer,
                    null, () => this.OnDealEdited());
            };
            stack.Widgets.Add(addBtn);

            box.Widgets.Add(stack);
            return box;
        }

        private Widget BuildMutualStrip(int stripHeight)
        {
            var box = new Panel
            {
                Width = this.rightInnerWidth,
                Height = stripHeight,
                Padding = new Thickness(10, 6, 10, 6),
                Background = new FrameBrush(SubCardColor, SubtleBorder, false)
            };

            var mutualItems = this.BuildMutualClauseItems();
            int btnW = 104;
            int chipsMaxW = this.rightInnerWidth - 20 - 76 - btnW - 12;

            var leftRow = new HorizontalStackPanel
            {
                Spacing = 8,
                VerticalAlignment = VerticalAlignment.Center
            };
            var lbl = CreateLabel("双方条约", MyraSkin.FontSizeBody, MyraSkin.TextTitle);
            lbl.Width = 72;
            lbl.VerticalAlignment = VerticalAlignment.Center;
            leftRow.Widgets.Add(lbl);

            if (mutualItems.Count == 0)
            {
                var empty = CreateLabel("暂无双方条约（停战、互不侵犯、同盟、借道、通商、共讨、联姻）", MyraSkin.FontSizeMicro, MyraSkin.TextSecondary);
                empty.VerticalAlignment = VerticalAlignment.Center;
                leftRow.Widgets.Add(empty);
            }
            else
            {
                var chipsRow = new HorizontalStackPanel { Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
                int usedW = 0;
                foreach (var item in mutualItems)
                {
                    var chip = this.CreateMutualChip(item);
                    usedW += 120;
                    if (usedW > chipsMaxW && chipsRow.Widgets.Count >= 3)
                    {
                        var moreLbl = CreateLabel($"等{mutualItems.Count}项", MyraSkin.FontSizeCaption, MyraSkin.TextHighlight);
                        moreLbl.VerticalAlignment = VerticalAlignment.Center;
                        chipsRow.Widgets.Add(moreLbl);
                        break;
                    }
                    chipsRow.Widgets.Add(chip);
                }
                leftRow.Widgets.Add(chipsRow);
            }
            box.Widgets.Add(leftRow);

            Button addTreatyBtn = MyraSkin.CreateButton("+ 添加条约", btnW, out _);
            addTreatyBtn.HorizontalAlignment = HorizontalAlignment.Right;
            addTreatyBtn.VerticalAlignment = VerticalAlignment.Center;
            addTreatyBtn.Click += (s, a) =>
            {
                DiplomacyClauseDialog.Show(this.deal, this.selectedRelation,
                    DiplomacyClauseMode.MutualTreaty, null, () => this.OnDealEdited());
            };
            box.Widgets.Add(addTreatyBtn);

            return box;
        }

        private Widget CreateClauseItemRow(ClauseDisplayItem item, int width, DiplomacyClauseMode editMode)
        {
            var row = new Panel
            {
                Width = width,
                Height = 32,
                Padding = new Thickness(6, 2, 4, 2),
                Background = new FrameBrush(DarkBoxColor, SubtleBorder, false)
            };

            var editBtn = new Button
            {
                Content = new Label
                {
                    Text = $"{item.Title}：{item.Detail}",
                    Font = TextManager.GetFont(MyraSkin.FontSizeCaption),
                    TextColor = MyraSkin.TextHighlight,
                    Width = width - 32,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Center
                },
                Width = width - 30,
                Height = 26,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Background = Transparent,
                FocusedBackground = Transparent,
                OverBackground = new SolidBrush(MyraSkin.ListRowOverColor * 0.5f),
                PressedBackground = new SolidBrush(ActiveTabColor * 0.6f)
            };
            editBtn.Click += (s, a) =>
            {
                DiplomacyClauseDialog.Show(this.deal, this.selectedRelation, editMode, item.Type, () => this.OnDealEdited());
            };
            row.Widgets.Add(editBtn);

            var delBtn = new Button
            {
                Content = new Label
                {
                    Text = "×",
                    Font = TextManager.GetFont(MyraSkin.FontSizeBody),
                    TextColor = MyraSkin.TextSecondary,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                },
                Width = 22,
                Height = 22,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Background = Transparent,
                FocusedBackground = Transparent,
                OverBackground = new SolidBrush(new Color(110, 42, 42)),
                PressedBackground = new SolidBrush(new Color(140, 48, 48))
            };
            delBtn.Click += (s, a) => this.ChangeDeal(item.OnRemove);
            row.Widgets.Add(delBtn);

            return row;
        }

        private Widget CreateMutualChip(ClauseDisplayItem item)
        {
            var container = new HorizontalStackPanel
            {
                Spacing = 4,
                Height = 28,
                Padding = new Thickness(8, 0, 4, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Background = new FrameBrush(ActiveTabColor, MyraSkin.TextHighlight, false)
            };
            var lblBtn = new Button
            {
                Content = new Label
                {
                    Text = $"{item.Title} {item.Detail}",
                    Font = TextManager.GetFont(MyraSkin.FontSizeMicro),
                    TextColor = MyraSkin.TextHighlight,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                },
                Height = 24,
                Padding = Thickness.Zero,
                VerticalAlignment = VerticalAlignment.Center,
                Background = Transparent,
                FocusedBackground = Transparent,
                OverBackground = Transparent,
                PressedBackground = Transparent
            };
            lblBtn.Click += (s, a) =>
            {
                DiplomacyClauseDialog.Show(this.deal, this.selectedRelation, DiplomacyClauseMode.MutualTreaty, item.Type, () => this.OnDealEdited());
            };
            var del = new Button
            {
                Content = new Label
                {
                    Text = "×",
                    Font = TextManager.GetFont(16),
                    TextColor = MyraSkin.TextPrimary,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                },
                Width = 22,
                Height = 24,
                Padding = Thickness.Zero,
                VerticalAlignment = VerticalAlignment.Center,
                Background = Transparent,
                FocusedBackground = Transparent,
                OverBackground = new SolidBrush(new Color(120, 46, 46)),
                PressedBackground = new SolidBrush(new Color(140, 48, 48))
            };
            del.Click += (s, a) => this.ChangeDeal(item.OnRemove);
            container.Widgets.Add(lblBtn);
            container.Widgets.Add(del);
            return container;
        }

        private List<ClauseDisplayItem> BuildSideClauseItems(bool isOurOffer)
        {
            var list = new List<ClauseDisplayItem>();
            if (this.deal == null) return list;

            if (isOurOffer)
            {
                if (this.deal.GiveFund > 0)
                    list.Add(new ClauseDisplayItem(DiplomacyClauseType.GiveFund, "资金", this.deal.GiveFund.ToString("N0"), () => this.deal.GiveFund = 0));
                if (this.deal.GiveFood > 0)
                    list.Add(new ClauseDisplayItem(DiplomacyClauseType.GiveFood, "粮草", this.deal.GiveFood.ToString("N0"), () => this.deal.GiveFood = 0));
                if (this.deal.GiveArchitectures.Count > 0)
                    list.Add(new ClauseDisplayItem(DiplomacyClauseType.GiveArchitectures, "割城", FormatNameList(this.deal.GiveArchitectures.Select(x => x.Name).ToList()), () => this.deal.GiveArchitectures.Clear()));
                if (this.deal.HasGiveTribute)
                    list.Add(new ClauseDisplayItem(DiplomacyClauseType.GiveTribute, "定期贡赋", $"{this.deal.GiveTributeFund:N0}/月×{this.deal.GiveTributeMonths}月", () => { this.deal.GiveTributeFund = 0; this.deal.GiveTributeMonths = 0; }));
                if (this.deal.GiveCaptives.Count > 0)
                    list.Add(new ClauseDisplayItem(DiplomacyClauseType.GiveCaptives, "释俘", FormatNameList(this.deal.GiveCaptives.Select(x => x.Name).ToList()), () => this.deal.GiveCaptives.Clear()));
                if (this.deal.GiveTreasures.Count > 0)
                    list.Add(new ClauseDisplayItem(DiplomacyClauseType.GiveTreasures, "名宝", FormatNameList(this.deal.GiveTreasures.Select(x => x.Name).ToList()), () => this.deal.GiveTreasures.Clear()));
                if (this.deal.GiveHostagePerson != null)
                    list.Add(new ClauseDisplayItem(DiplomacyClauseType.GiveHostage, "遣质", $"{this.deal.GiveHostagePerson.Name}({this.deal.HostageMonths}月)", () => this.deal.GiveHostagePerson = null));
                if (this.deal.SourceBecomesVassal)
                    list.Add(new ClauseDisplayItem(DiplomacyClauseType.SourceVassal, "称臣", $"{this.deal.VassalMonths}个月", () => this.deal.SourceBecomesVassal = false));
            }
            else
            {
                if (this.deal.RequestFund > 0)
                    list.Add(new ClauseDisplayItem(DiplomacyClauseType.RequestFund, "资金", this.deal.RequestFund.ToString("N0"), () => this.deal.RequestFund = 0));
                if (this.deal.RequestFood > 0)
                    list.Add(new ClauseDisplayItem(DiplomacyClauseType.RequestFood, "粮草", this.deal.RequestFood.ToString("N0"), () => this.deal.RequestFood = 0));
                if (this.deal.RequestArchitectures.Count > 0)
                    list.Add(new ClauseDisplayItem(DiplomacyClauseType.RequestArchitectures, "割城", FormatNameList(this.deal.RequestArchitectures.Select(x => x.Name).ToList()), () => this.deal.RequestArchitectures.Clear()));
                if (this.deal.HasRequestTribute)
                    list.Add(new ClauseDisplayItem(DiplomacyClauseType.RequestTribute, "定期贡赋", $"{this.deal.RequestTributeFund:N0}/月×{this.deal.RequestTributeMonths}月", () => { this.deal.RequestTributeFund = 0; this.deal.RequestTributeMonths = 0; }));
                if (this.deal.RequestCaptives.Count > 0)
                    list.Add(new ClauseDisplayItem(DiplomacyClauseType.RequestCaptives, "赎俘", FormatNameList(this.deal.RequestCaptives.Select(x => x.Name).ToList()), () => this.deal.RequestCaptives.Clear()));
                if (this.deal.RequestTreasures.Count > 0)
                    list.Add(new ClauseDisplayItem(DiplomacyClauseType.RequestTreasures, "名宝", FormatNameList(this.deal.RequestTreasures.Select(x => x.Name).ToList()), () => this.deal.RequestTreasures.Clear()));
                if (this.deal.RequestHostagePerson != null)
                    list.Add(new ClauseDisplayItem(DiplomacyClauseType.RequestHostage, "入质", $"{this.deal.RequestHostagePerson.Name}({this.deal.HostageMonths}月)", () => this.deal.RequestHostagePerson = null));
                if (this.deal.TargetBecomesVassal)
                    list.Add(new ClauseDisplayItem(DiplomacyClauseType.TargetVassal, "称臣", $"{this.deal.VassalMonths}个月", () => this.deal.TargetBecomesVassal = false));
                if (this.deal.RequestReinforceTarget != null)
                    list.Add(new ClauseDisplayItem(DiplomacyClauseType.RequestReinforce, "援军牵制", this.deal.RequestReinforceTarget.Name, () => this.deal.RequestReinforceTarget = null));
            }
            return list;
        }

        private List<ClauseDisplayItem> BuildMutualClauseItems()
        {
            var list = new List<ClauseDisplayItem>();
            if (this.deal == null) return list;
            if (this.deal.TruceDays > 0)
                list.Add(new ClauseDisplayItem(DiplomacyClauseType.Truce, "停战", DiplomacyDeal.TruceText(this.deal.TruceDays), () => this.deal.TruceDays = 0));
            if (this.deal.NonAggressionMonths > 0)
                list.Add(new ClauseDisplayItem(DiplomacyClauseType.NonAggression, "互不侵犯", DiplomacyDeal.MonthsText(this.deal.NonAggressionMonths), () => this.deal.NonAggressionMonths = 0));
            if (this.deal.AllianceMonths > 0)
                list.Add(new ClauseDisplayItem(DiplomacyClauseType.Alliance, "同盟", DiplomacyDeal.MonthsText(this.deal.AllianceMonths), () => this.deal.AllianceMonths = 0));
            if (this.deal.MilitaryPassageMonths > 0)
                list.Add(new ClauseDisplayItem(DiplomacyClauseType.MilitaryPassage, "借道", DiplomacyDeal.MonthsText(this.deal.MilitaryPassageMonths), () => this.deal.MilitaryPassageMonths = 0));
            if (this.deal.TradeMonths > 0)
                list.Add(new ClauseDisplayItem(DiplomacyClauseType.Trade, "通商", DiplomacyDeal.TradeText(this.deal.TradeMonths), () => this.deal.TradeMonths = 0));
            if (this.deal.JointCampaignTarget != null)
                list.Add(new ClauseDisplayItem(DiplomacyClauseType.JointCampaign, "共讨", this.deal.JointCampaignTarget.Name, () => this.deal.JointCampaignTarget = null));
            if (this.deal.Marriage)
                list.Add(new ClauseDisplayItem(DiplomacyClauseType.Marriage, "联姻",
                    this.deal.SourceMarriagePerson != null && this.deal.TargetMarriagePerson != null ? $"{this.deal.SourceMarriagePerson.Name}×{this.deal.TargetMarriagePerson.Name}" : "宗室",
                    () => { this.deal.Marriage = false; this.deal.SourceMarriagePerson = null; this.deal.TargetMarriagePerson = null; }));
            return list;
        }

        #endregion

        #region Tab 2: 外交行动（军事、条约管理、政治外交）

        private Widget BuildActionsTab()
        {
            int innerW = this.rightInnerWidth - ScrollBarWidth - 4;
            var stack = new VerticalStackPanel { Spacing = 10, Width = innerW };
            DiplomaticRelation rel = this.selectedRelation;
            Faction target = rel.GetDiplomaticFaction(this.faction.ID);

            // === 1. 军事外交 ===
            stack.Widgets.Add(CreateLabel("军事外交", MyraSkin.FontSizeBody, MyraSkin.TextTitle));

            bool warIsBreach = rel.Truce > 0 || rel.IsNonAggression || rel.IsMilitaryPassage || rel.HasVassal;
            string warBlocker = rel.IsAlliance ? "双方尚在同盟中，须先「解除同盟」。" : null;
            stack.Widgets.Add(this.CreateActionCard(innerW,
                warIsBreach ? "撕毁条约宣战" : "正式宣战",
                "立即生效",
                warIsBreach
                    ? $"强行撕毁现存停战/互不侵犯/借道条约并开战！双方关系骤降，君主德行受损并记入毁约记录，各势力关系下降 {DiplomacyTreatyHelper.WarBreachPenalty}。"
                    : $"正式向{target.Name}宣战，关系大幅下降，双方进入交战状态。",
                warBlocker, warIsBreach, DiplomacyKind.DeclareWar, warIsBreach ? "强行宣战" : "宣战"));

            string denounceBlocker = rel.IsAlliance
                ? "不能声讨同盟势力。"
                : this.architecture.Fund > DiplomacyEvaluator.DenounceFee ? null : $"本城资金须超过 {DiplomacyEvaluator.DenounceFee:N0}。";
            stack.Widgets.Add(this.CreateActionCard(innerW,
                "传檄声讨",
                $"花费 {DiplomacyEvaluator.DenounceFee:N0}",
                $"花费资金声讨{target.Name}，双方关系大跌，其他势力对其好感下降并可能触发多方包围圈。",
                denounceBlocker, false, DiplomacyKind.Denounce, "声讨"));

            // === 2. 条约管理 ===
            stack.Widgets.Add(CreateLabel("条约管理", MyraSkin.FontSizeBody, MyraSkin.TextTitle));

            string resetBlocker = !rel.IsAlliance
                ? "双方当前未缔结军事同盟。"
                : this.faction.TroopCountExcludeTransport > 0 ? "本势力尚有战斗部队在外，不能解除同盟。" : null;
            stack.Widgets.Add(this.CreateActionCard(innerW,
                "解除同盟",
                "立即生效 · 毁约",
                $"提前背弃军事同盟：关系降为 {DiplomacyEvaluator.BetrayalRelation}，君主德行受损，天下诸侯关系下降 {DiplomacyEvaluator.BetrayalPenalty}，{DiplomacyEvaluator.AllianceCooldownMonths}个月内不可复盟。",
                resetBlocker, true, DiplomacyKind.Reset, "解除同盟"));

            if (rel.IsTrading)
            {
                stack.Widgets.Add(this.CreateActionCard(innerW,
                    "终止通商",
                    "立即生效",
                    $"主动终止与{target.Name}的物产通商协定（余 {rel.TradeMonths} 月），释放一个通商席位，双方关系下降 10。",
                    null, false, DiplomacyKind.CancelTrade, "终止通商"));
            }
            if (rel.IsNonAggression)
            {
                stack.Widgets.Add(this.CreateActionCard(innerW,
                    "撤销互不侵犯",
                    "立即生效 · 毁约",
                    $"提前废除互不侵犯条约（余 {rel.NonAggressionMonths} 月），关系下降 35 并记入毁约记录，天下好感降 8。",
                    null, true, DiplomacyKind.CancelNonAggression, "撤销条约"));
            }
            if (rel.IsMilitaryPassage)
            {
                stack.Widgets.Add(this.CreateActionCard(innerW,
                    "取消军事通行",
                    "立即生效",
                    $"提前收回与{target.Name}的借道通行权（余 {rel.MilitaryPassageMonths} 月），双方关系下降 15。",
                    null, false, DiplomacyKind.CancelPassage, "取消借道"));
            }
            if (rel.HasVassal)
            {
                bool weAreVassal = rel.VassalFactionID == this.faction.ID;
                stack.Widgets.Add(this.CreateActionCard(innerW,
                    weAreVassal ? "脱藩自立" : "放归藩属",
                    weAreVassal ? "立即生效 · 毁约" : "立即生效",
                    weAreVassal
                        ? $"不再向{target.Name}称臣纳贡，立即独立！双方关系骤降 80 并记入毁约记录。"
                        : $"主动解除{target.Name}的藩属义务，双方关系略降 10。",
                    null, weAreVassal, DiplomacyKind.CancelVassal, weAreVassal ? "自立" : "解除"));
            }

            // === 3. 政治外交 ===
            stack.Widgets.Add(CreateLabel("政治外交", MyraSkin.FontSizeBody, MyraSkin.TextTitle));

            Person lead = this.deal?.LeadEnvoy;
            string persuadeAvailBlocker = this.GetQuanXiangUnavailableReason(rel);
            string persuadeNote = persuadeAvailBlocker;
            if (persuadeAvailBlocker == null)
            {
                string warn = lead == null ? "请先在「外交谈判」中选择主使。" : DiplomacyEvaluator.GetPersuadeBlocker(this.faction, target, lead);
                int level = lead == null ? 0 : DiplomacyEvaluator.GetPersuadeLevel(this.faction, target, lead);
                persuadeNote = $"主使：{lead?.Name ?? "未选"} · 预估态度：{DiplomacyEvaluator.GetPersuadeText(level)}" + (warn != null ? $"（{warn}）" : "");
            }
            stack.Widgets.Add(this.CreateActionCard(innerW,
                "遣使劝降",
                $"派遣主使 · 费 {DiplomacyEvaluator.PersuadeFee:N0}",
                $"派当前主使前往{target.Name}都城劝其举国归降。成功则整国并入我方，失败则关系 -100。",
                persuadeAvailBlocker, false, DiplomacyKind.QuanXiang, "派遣劝降",
                persuadeAvailBlocker == null ? persuadeNote : null));

            string conferBlocker = DiplomacyTreatyHelper.GetConferBlocker(this.architecture, rel);
            stack.Widgets.Add(this.CreateActionCard(innerW,
                "颁诏册封",
                $"立即生效 · 费 {DiplomacyTreatyHelper.ConferFee:N0}",
                $"挟天子或称帝势力向{target.Name}颁赐官爵，大幅增进关系 +40、提升我方声望 +200（{DiplomacyTreatyHelper.ConferCooldownMonths}个月冷却）。",
                conferBlocker, false, DiplomacyKind.ConferTitle, "颁诏册封"));

            string homageBlocker = DiplomacyTreatyHelper.GetHomageBlocker(this.architecture, rel);
            stack.Widgets.Add(this.CreateActionCard(innerW,
                "尊奉拥立 · 上表进贡",
                $"立即生效 · 费 {DiplomacyTreatyHelper.HomageFee:N0}",
                $"向拥立天子的{target.Name}上表朝廷进贡，获得朝廷贡献度 +300、声望 +150，并改善双方关系 +25（{DiplomacyTreatyHelper.HomageCooldownMonths}个月冷却）。",
                homageBlocker, false, DiplomacyKind.PayHomage, "上表进贡"));

            var viewer = new ScrollViewer
            {
                Content = stack,
                ShowHorizontalScrollBar = false,
                Width = this.rightInnerWidth,
                Height = this.rightTabContentHeight
            };
            this.dragViewers.Add(viewer);
            return viewer;
        }

        private Widget CreateActionCard(int width, string title, string methodTag, string desc, string blocker, bool dangerous, DiplomacyKind kind, string btnText, string extraStatus = null)
        {
            bool available = blocker == null;
            bool awaitingConfirm = this.pendingConfirmAction == kind;

            var card = new Panel
            {
                Width = width,
                Padding = new Thickness(12, 8, 12, 8),
                Background = new FrameBrush(SubCardColor, awaitingConfirm ? MyraSkin.TextHostile : SubtleBorder, false)
            };

            int textW = width - 24 - 110;
            var left = new VerticalStackPanel { Spacing = 3, Width = textW };

            var head = new HorizontalStackPanel { Spacing = 8 };
            head.Widgets.Add(CreateLabel(title, MyraSkin.FontSizeBody, available ? MyraSkin.TextTitle : MyraSkin.TextDisabled));
            head.Widgets.Add(CreateTag(methodTag, dangerous ? MyraSkin.TextHostile : MyraSkin.TextSecondary));
            left.Widgets.Add(head);

            left.Widgets.Add(CreateWrappedLabel(desc, MyraSkin.FontSizeCaption, available ? MyraSkin.TextPrimary : MyraSkin.TextSecondary, textW));
            if (blocker != null)
            {
                left.Widgets.Add(CreateWrappedLabel("※ " + blocker, MyraSkin.FontSizeCaption, MyraSkin.TextWarning, textW));
            }
            else if (!string.IsNullOrEmpty(extraStatus))
            {
                left.Widgets.Add(CreateWrappedLabel(extraStatus, MyraSkin.FontSizeCaption, MyraSkin.TextHighlight, textW));
            }
            card.Widgets.Add(left);

            string displayBtn = awaitingConfirm ? "确认执行" : btnText;
            Button btn = MyraSkin.CreateButton(displayBtn, 96, out Label btnLabel);
            btn.HorizontalAlignment = HorizontalAlignment.Right;
            btn.VerticalAlignment = VerticalAlignment.Center;
            btn.Enabled = available;
            btnLabel.TextColor = !available ? MyraSkin.TextSecondary : awaitingConfirm ? MyraSkin.TextHighlight : MyraSkin.TextPrimary;
            if (awaitingConfirm)
            {
                MyraSkin.SetButtonLook(btn, MyraButtonLook.Selected);
            }
            btn.Click += (s, a) =>
            {
                if (!available) return;
                if (dangerous && this.pendingConfirmAction != kind)
                {
                    this.pendingConfirmAction = kind;
                    this.RebuildActiveTabContent();
                    this.ShowHint($"此行动属于毁约行为，请再次点击「确认执行」以{title}。", MyraSkin.TextWarning);
                    return;
                }
                this.pendingConfirmAction = null;
                if (this.TryExecuteImmediateActionInPlace(kind, out string resultMsg))
                {
                    this.ApplyFilterAndSort();
                    this.RebuildFactionCards();
                    this.RefreshAll();
                    if (!string.IsNullOrEmpty(resultMsg))
                    {
                        this.ShowHint(resultMsg, dangerous ? MyraSkin.TextWarning : MyraSkin.TextFriendly);
                    }
                    return;
                }
                DiplomacyDeal payload = kind == DiplomacyKind.QuanXiang ? this.deal : null;
                DiplomaticRelation targetRel = this.selectedRelation;
                this.Close(() => this.onConfirm(kind, targetRel, payload));
            };
            card.Widgets.Add(btn);
            return card;
        }

        private bool TryExecuteImmediateActionInPlace(DiplomacyKind kind, out string resultMessage)
        {
            resultMessage = null;
            if (this.selectedRelation == null) return false;

            switch (kind)
            {
                case DiplomacyKind.DeclareWar:
                    resultMessage = DiplomacyTreatyHelper.ExecuteDeclareWar(this.faction, this.selectedRelation);
                    return true;
                case DiplomacyKind.CancelTrade:
                    resultMessage = DiplomacyTreatyHelper.ExecuteCancelTrade(this.faction, this.selectedRelation);
                    return true;
                case DiplomacyKind.CancelNonAggression:
                    resultMessage = DiplomacyTreatyHelper.ExecuteCancelNonAggression(this.faction, this.selectedRelation);
                    return true;
                case DiplomacyKind.CancelPassage:
                    resultMessage = DiplomacyTreatyHelper.ExecuteCancelPassage(this.faction, this.selectedRelation);
                    return true;
                case DiplomacyKind.ConferTitle:
                    resultMessage = DiplomacyTreatyHelper.ExecuteConferTitle(this.architecture, this.selectedRelation);
                    return true;
                case DiplomacyKind.PayHomage:
                    resultMessage = DiplomacyTreatyHelper.ExecutePayHomage(this.architecture, this.selectedRelation);
                    return true;
                case DiplomacyKind.CancelVassal:
                    resultMessage = DiplomacyTreatyHelper.ExecuteCancelVassal(this.faction, this.selectedRelation);
                    return true;
                default:
                    return false;
            }
        }

        private string GetQuanXiangUnavailableReason(DiplomaticRelation relation)
        {
            if (!Session.GlobalVariables.PermitQuanXiang) return "当前游戏设置不允许劝降。";
            if (relation.IsAlliance) return "不能劝降同盟势力。";
            Faction target = relation.GetDiplomaticFaction(this.faction.ID);
            if (!this.faction.GetPersuadableFactions().Contains(target)) return "只能劝降与本势力领地相接且有路线相连的势力。";
            if (this.architecture.Fund <= DiplomacyEvaluator.PersuadeFee) return $"资金不足，需要超过 {DiplomacyEvaluator.PersuadeFee:N0}。";
            if (this.architecture.GetPersonsExcludeNvGuan().Count == 0) return "城中没有可以派遣的武将。";
            if (this.deal?.LeadEnvoy == null) return "请先选择使者。";
            return null;
        }

        #endregion

        #region Tab 3: 外交记录与毁约情报

        private Widget BuildRecordsTab()
        {
            var layout = new VerticalStackPanel
            {
                Spacing = 8,
                Width = this.rightInnerWidth,
                Height = this.rightTabContentHeight
            };

            Faction target = this.selectedRelation.GetDiplomaticFaction(this.faction.ID);
            int ourBreach = Session.Current.Scenario.GetRecentBreachCount(this.faction.ID);
            int targetBreach = Session.Current.Scenario.GetRecentBreachCount(target.ID);

            // 信誉速览条
            var creditBar = new Panel
            {
                Width = this.rightInnerWidth,
                Padding = new Thickness(10, 6, 10, 6),
                Background = new FrameBrush(SubCardColor, SubtleBorder, false)
            };
            var creditRow = new HorizontalStackPanel { Spacing = 18 };
            creditRow.Widgets.Add(CreateLabel($"我方信誉：{DiplomacyTreatyHelper.GetCreditText(ourBreach)}（近5年毁约 {ourBreach} 次）", MyraSkin.FontSizeCaption,
                ourBreach == 0 ? MyraSkin.TextFriendly : MyraSkin.TextWarning));
            creditRow.Widgets.Add(CreateLabel($"{target.Name}信誉：{DiplomacyTreatyHelper.GetCreditText(targetBreach)}（近5年毁约 {targetBreach} 次）", MyraSkin.FontSizeCaption,
                targetBreach == 0 ? MyraSkin.TextFriendly : MyraSkin.TextHostile));
            creditBar.Widgets.Add(creditRow);
            layout.Widgets.Add(creditBar);

            // 记录筛选按钮行
            var filterRow = new HorizontalStackPanel { Spacing = 8, Height = 32 };
            foreach (var (fk, text) in new[]
            {
                (RecordFilterKind.Pair, "双方往来"),
                (RecordFilterKind.OurFaction, "本势力全部"),
                (RecordFilterKind.Breaches, "天下毁约记录"),
                (RecordFilterKind.Global, "天下外交大事")
            })
            {
                bool active = this.recordFilter == fk;
                var chip = new Button
                {
                    Content = new Label
                    {
                        Text = text,
                        Font = TextManager.GetFont(MyraSkin.FontSizeCaption),
                        TextColor = active ? MyraSkin.TextHighlight : MyraSkin.TextPrimary,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    },
                    Padding = new Thickness(12, 3, 12, 3),
                    Height = 30,
                    Background = new FrameBrush(active ? ActiveTabColor : SubCardColor, active ? MyraSkin.TextHighlight : SubtleBorder, false),
                    FocusedBackground = new FrameBrush(active ? ActiveTabColor : SubCardColor, active ? MyraSkin.TextHighlight : SubtleBorder, false),
                    OverBackground = new FrameBrush(MyraSkin.ListRowOverColor, SubtleBorder, false),
                    PressedBackground = new FrameBrush(ActiveTabColor, MyraSkin.TextHighlight, false)
                };
                RecordFilterKind captured = fk;
                chip.Click += (s, a) =>
                {
                    this.recordFilter = captured;
                    this.RebuildActiveTabContent();
                };
                filterRow.Widgets.Add(chip);
            }
            layout.Widgets.Add(filterRow);

            // 记录列表
            var all = Session.Current.Scenario.GetDiplomacyRecordsSnapshot();
            IEnumerable<DiplomacyRecord> filtered = this.recordFilter switch
            {
                RecordFilterKind.Pair => all.Where(r => r.InvolvesPair(this.faction.ID, target.ID)),
                RecordFilterKind.OurFaction => all.Where(r => r.Involves(this.faction.ID)),
                RecordFilterKind.Breaches => all.Where(r => r.IsBreach),
                _ => all
            };
            var records = filtered.Reverse().Take(80).ToList();

            int listH = Math.Max(140, this.rightTabContentHeight - 32 - 28 - 20);
            int rowW = this.rightInnerWidth - ScrollBarWidth - 4;
            var rows = new VerticalStackPanel { Spacing = 6, Width = rowW };

            if (records.Count == 0)
            {
                rows.Widgets.Add(CreateSpacer(20));
                var empty = CreateLabel("暂无相关外交记录。", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary);
                empty.HorizontalAlignment = HorizontalAlignment.Center;
                rows.Widgets.Add(empty);
            }
            else
            {
                foreach (var rec in records)
                {
                    var card = new Panel
                    {
                        Width = rowW,
                        Padding = new Thickness(10, 6, 10, 6),
                        Background = new FrameBrush(SubCardColor, rec.IsBreach || rec.Kind == "Rebellion" ? MyraSkin.TextHostile : SubtleBorder, false)
                    };
                    var itemStack = new VerticalStackPanel { Spacing = 3, Width = rowW - 20 };
                    var top = new HorizontalStackPanel { Spacing = 8 };
                    top.Widgets.Add(CreateLabel(rec.DateText, MyraSkin.FontSizeMicro, MyraSkin.TextSecondary));
                    Color tagColor = rec.IsBreach || rec.Kind == "Rebellion" ? MyraSkin.TextHostile
                        : rec.Kind == "Alliance" ? MyraSkin.TextFriendly
                        : rec.Kind == "War" || rec.Kind == "Denounce" ? MyraSkin.TextWarning
                        : MyraSkin.TextHighlight;
                    top.Widgets.Add(CreateTag(rec.KindDisplayName, tagColor));
                    itemStack.Widgets.Add(top);
                    Color summaryColor = rec.IsBreach ? MyraSkin.TextWarning : MyraSkin.TextPrimary;
                    itemStack.Widgets.Add(CreateWrappedLabel(HighlightEventText(rec.Summary, summaryColor), MyraSkin.FontSizeCaption, summaryColor, rowW - 20));
                    card.Widgets.Add(itemStack);
                    rows.Widgets.Add(card);
                }
            }

            var viewer = new ScrollViewer
            {
                Content = rows,
                ShowHorizontalScrollBar = false,
                Width = this.rightInnerWidth,
                Height = listH
            };
            this.dragViewers.Add(viewer);
            layout.Widgets.Add(viewer);
            return layout;
        }

        #endregion

        #region Bottom Footer & Actions

        private Widget BuildBottomFooter()
        {
            var row = new Panel
            {
                Width = this.contentWidth,
                Height = FooterHeight
            };

            int hintWidth = this.contentWidth - 3 * BottomButtonWidth - 36;
            var hintBox = new VerticalStackPanel
            {
                Width = hintWidth,
                Height = FooterHeight,
                Spacing = 2,
                VerticalAlignment = VerticalAlignment.Center
            };
            this.hintLabel = new Label
            {
                Font = TextManager.GetFont(MyraSkin.FontSizeCaption),
                SupportsCommands = true,
                Wrap = true,
                Width = hintWidth
            };
            var reasonRow = new HorizontalStackPanel { Spacing = 4, Height = 22 };
            this.warningIcon = MyraSkin.CreateWarningIcon();
            if (this.warningIcon != null)
            {
                this.warningIcon.VerticalAlignment = VerticalAlignment.Center;
                reasonRow.Widgets.Add(this.warningIcon);
            }
            this.reasonLabel = new Label
            {
                Font = TextManager.GetFont(MyraSkin.FontSizeCaption),
                TextColor = MyraSkin.TextWarning,
                VerticalAlignment = VerticalAlignment.Center
            };
            reasonRow.Widgets.Add(this.reasonLabel);
            hintBox.Widgets.Add(this.hintLabel);
            hintBox.Widgets.Add(reasonRow);
            row.Widgets.Add(hintBox);

            var buttons = new HorizontalStackPanel
            {
                Spacing = 10,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };

            this.agreeButton = MyraSkin.CreateButton("依其所请", BottomButtonWidth, out _);
            this.agreeButton.Click += this.AgreeButton_Click;
            buttons.Widgets.Add(this.agreeButton);

            this.okButton = MyraSkin.CreateButton("提出议案", BottomButtonWidth, out this.okLabel);
            this.okButton.Click += this.OkButton_Click;
            buttons.Widgets.Add(this.okButton);

            Button cancelButton = MyraSkin.CreateButton(this.IsCounter ? "回绝" : "关闭", BottomButtonWidth, out _);
            cancelButton.Click += (s, a) => this.Close(this.onCancel);
            buttons.Widgets.Add(cancelButton);

            row.Widgets.Add(buttons);
            return row;
        }

        private void SelectRelation(DiplomaticRelation relation)
        {
            this.selectedRelation = relation;
            this.pendingConfirmAction = null;
            Faction target = relation.GetDiplomaticFaction(this.faction.ID);
            this.deal = new DiplomacyDeal(this.faction, target, this.architecture)
            {
                Envoys = new List<Person>(this.selectedEnvoys)
            };
            this.response = null;
            this.accepted = false;
        }

        private void OnDealEdited()
        {
            this.response = null;
            this.accepted = false;
            this.RefreshHeaderAndTabs();
            this.RefreshFooter();
        }

        private void ChangeDeal(Action change)
        {
            if (this.selectedRelation == null || this.deal == null) return;
            change();
            this.OnDealEdited();
        }

        private void JumpToClause(DiplomacyClauseMode mode, DiplomacyClauseType type)
        {
            this.activeTab = RightTabKind.Negotiation;
            this.RefreshHeaderAndTabs();
            this.RefreshFooter();
            DiplomacyClauseDialog.Show(this.deal, this.selectedRelation, mode, type, () => this.OnDealEdited());
        }

        private void PickEnvoys()
        {
            if (this.deal == null) return;
            Person leader = this.deal.Target.Leader;
            var columns = new[]
            {
                new MyraPickerColumn<Person>("姓名", 110, p => p.Name),
                new MyraPickerColumn<Person>("政治", 60, p => p.Politics.ToString()),
                new MyraPickerColumn<Person>("相性差", 70, p => Person.GetIdealOffset(p, leader).ToString()),
                new MyraPickerColumn<Person>("与对方君主", 100, p => leader.Hates(p) ? "厌恶" : leader.IsCloseTo(p) ? "亲近" : "—")
            };
            this.picker = MyraPicker.Show(this.mask, "选择使者", columns, this.envoys, this.deal.Envoys,
                chosen =>
                {
                    this.selectedEnvoys = chosen.OrderByDescending(x => x.Politics).ToList();
                    this.deal.Envoys = new List<Person>(this.selectedEnvoys);
                    this.OnDealEdited();
                },
                "最得力者为主使，随行的按各自能力添一半情面（最多算两人）；对方君主厌恶的人同去反而坏事。");
        }

        private void RefreshAll()
        {
            this.RefreshCardBorders();
            this.RefreshHeaderAndTabs();
            this.RefreshFooter();
        }

        private void RefreshHeaderAndTabs()
        {
            bool hasTarget = this.selectedRelation != null;
            if (!hasTarget)
            {
                this.targetSide.Visible = false;
                this.relationHeaderLabel.Text = "未选择势力";
                this.relationHeaderLabel.TextColor = MyraSkin.TextSecondary;
                this.statusTagsLabel.Text = "请在左侧列表点击目标势力";
            }
            else
            {
                Faction target = this.selectedRelation.GetDiplomaticFaction(this.faction.ID);
                this.targetSide.Visible = true;
                SetBanner(this.targetBannerImage, this.targetBannerLabel, target);
                this.targetPortraitImage.Renderable = new PortraitImage(target.Leader, PortraitSize.Small, HeaderPortraitWidth, HeaderPortraitHeight);

                string tier = DiplomacyTreatyHelper.GetRelationTierText(this.selectedRelation.Relation);
                this.relationHeaderLabel.Text = $"{tier} · {this.selectedRelation.Relation}";
                this.relationHeaderLabel.TextColor = GetStatusColor(this.selectedRelation);

                var tags = DiplomacyTreatyHelper.GetHeaderStatusTags(this.selectedRelation, this.faction);
                this.statusTagsLabel.Text = string.Join("  |  ", tags);
                this.statusTagsLabel.TextColor = this.selectedRelation.IsAlliance ? MyraSkin.TextFriendly : MyraSkin.TextSecondary;
            }

            this.RefreshTabButtons();
            this.RebuildActiveTabContent();
        }

        private void RefreshFooter()
        {
            bool hasTarget = this.selectedRelation != null;
            bool onNegotiation = this.activeTab == RightTabKind.Negotiation;

            this.okButton.Visible = onNegotiation;
            this.agreeButton.Visible = onNegotiation && this.response != null && this.response.Kind == DiplomacyResponseKind.Counter;

            if (onNegotiation)
            {
                this.okLabel.Text = this.accepted ? "正式缔约" : "提出议案";
                bool canConfirm = hasTarget && this.deal != null && !this.deal.IsEmpty && this.GetNegotiationBlocker() == null;
                this.okButton.Enabled = canConfirm;
                this.okLabel.TextColor = canConfirm ? MyraSkin.TextPrimary : MyraSkin.TextSecondary;
            }

            this.ShowDefaultHint();
        }

        private string GetNegotiationBlocker()
        {
            if (!this.IsCounter && this.envoys.Count == 0) return "城中没有可以派遣的武将，无法遣使谈判。";
            if (!this.IsCounter && (this.deal?.Envoys.Count ?? 0) == 0) return "请选择使者。";
            if (this.deal == null || this.deal.IsEmpty) return null;
            return this.deal.GetInvalidReason(false);
        }

        private void ShowDefaultHint()
        {
            if (this.allRelations.Count == 0)
            {
                this.ShowHint("目前没有可以打交道的势力。", MyraSkin.TextSecondary);
            }
            else if (this.selectedRelation == null)
            {
                this.ShowHint("请先在左侧选择一个势力。", MyraSkin.TextSecondary);
            }
            else if (this.activeTab == RightTabKind.Overview)
            {
                this.ShowHint("查看双方生效条约、实力态势与他国关系情报；点击「续约」可直接延长条约期限。", MyraSkin.TextSecondary);
            }
            else if (this.activeTab == RightTabKind.Actions)
            {
                this.ShowHint("执行宣战、声讨、解除同盟、终止通商、劝降、颁诏册封、尊奉进贡等外交行动。", MyraSkin.TextSecondary);
            }
            else if (this.activeTab == RightTabKind.Records)
            {
                this.ShowHint("记录天下诸侯缔约、盟期届满与毁约历史；频繁毁约将严重降低他国谈判情面。", MyraSkin.TextSecondary);
            }
            else if (this.response != null)
            {
                Color color = this.response.Kind == DiplomacyResponseKind.Accept ? MyraSkin.TextFriendly
                    : this.response.Kind == DiplomacyResponseKind.Counter ? MyraSkin.TextHighlight
                    : MyraSkin.TextHostile;
                this.ShowHint(this.deal.Target.Leader.Name + "：" + this.response.Text, color);
            }
            else
            {
                string text = this.IsCounter
                    ? "改动条款后点「提出议案」，看对方是否接受；点「回绝」则拒绝来使。"
                    : "拟定外交条款，派遣使者与对方势力进行谈判。";
                this.ShowHint(text, MyraSkin.TextSecondary, this.GetNegotiationBlocker());
            }
        }

        private void ShowHint(string text, Color color, string reason = null)
        {
            this.hintLabel.Text = text;
            this.hintLabel.TextColor = color;
            if (this.warningIcon != null)
            {
                this.warningIcon.Visible = reason != null;
                this.reasonLabel.Text = reason ?? "";
            }
            else
            {
                this.reasonLabel.Text = reason == null ? "" : "※ " + reason;
            }
        }

        private void OkButton_Click(object sender, MyraEventArgs args)
        {
            if (this.selectedRelation == null || this.deal == null || this.activeTab != RightTabKind.Negotiation) return;

            if (this.accepted)
            {
                if (this.GetNegotiationBlocker() != null)
                {
                    this.accepted = false;
                    this.response = null;
                    this.RefreshFooter();
                    return;
                }
                DiplomacyDeal concluded = this.deal;
                DiplomaticRelation rel = this.selectedRelation;
                if (this.IsCounter)
                {
                    this.Close(() => this.onConclude(concluded));
                }
                else
                {
                    this.Close(() => this.onConfirm(DiplomacyKind.Negotiate, rel, concluded));
                }
                return;
            }

            this.response = DiplomacyEvaluator.Respond(this.deal);
            if (this.response.Kind == DiplomacyResponseKind.Accept)
            {
                this.accepted = true;
            }
            else if (this.response.Kind != DiplomacyResponseKind.Refuse)
            {
                DiplomacyEvaluator.RecordFailure(this.deal);
            }
            this.RefreshFooter();
        }

        private void AgreeButton_Click(object sender, MyraEventArgs args)
        {
            if (this.response == null || this.response.Kind != DiplomacyResponseKind.Counter) return;
            this.deal.GiveFund += this.response.ExtraFund;
            this.deal.GiveFood += this.response.ExtraFood;
            this.response = new DiplomacyResponse { Kind = DiplomacyResponseKind.Accept, Text = "既如此，便依此缔约。" };
            this.accepted = true;
            this.RefreshHeaderAndTabs();
            this.RefreshFooter();
        }

        #endregion

        #region Helpers & Shared Visuals

        internal static Color GetStatusColor(DiplomaticRelation relation)
        {
            if (relation == null) return MyraSkin.TextSecondary;
            if (relation.Relation > 0) return MyraSkin.TextFriendly;
            return relation.Relation < 0 ? MyraSkin.TextHostile : MyraSkin.TextSecondary;
        }

        private static Color GetAttitudeColor(int level)
        {
            return level switch
            {
                3 => MyraSkin.TextFriendly,
                2 => MyraSkin.TextHighlight,
                1 => MyraSkin.TextWarning,
                _ => MyraSkin.TextHostile
            };
        }

        private static string FormatCompactNum(int n)
        {
            if (n >= 1000000) return (n / 10000.0).ToString("0.#") + "万";
            if (n >= 10000) return (n / 10000.0).ToString("0.#") + "万";
            return n.ToString("N0");
        }

        private static string FormatNameList(List<string> names)
        {
            if (names.Count == 0) return "无";
            return names.Count <= 2 ? string.Join("、", names) : $"{names[0]}等{names.Count}项";
        }

        private static VerticalStackPanel CreateSectionBox(int width, string title)
        {
            var box = new VerticalStackPanel
            {
                Width = width,
                Spacing = 6,
                Padding = new Thickness(12, 8, 12, 10),
                Background = new FrameBrush(SubCardColor, SubtleBorder, false)
            };
            box.Widgets.Add(CreateLabel(title, MyraSkin.FontSizeBody, MyraSkin.TextTitle));
            box.Widgets.Add(new Panel { Height = 1, Width = width - 24, Background = new SolidBrush(SubtleBorder) });
            return box;
        }

        private static Button CreateCompactButton(string text, int width, Action onClick)
        {
            var btn = new Button
            {
                Content = new Label
                {
                    Text = text,
                    Font = TextManager.GetFont(MyraSkin.FontSizeMicro),
                    TextColor = MyraSkin.TextPrimary,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                },
                Width = width,
                Height = 26,
                Background = new FrameBrush(MyraSkin.ListRowSelectedColor, SubtleBorder, false),
                FocusedBackground = new FrameBrush(MyraSkin.ListRowSelectedColor, SubtleBorder, false),
                OverBackground = new FrameBrush(new Color(21, 117, 2), MyraSkin.TextHighlight, false),
                PressedBackground = new FrameBrush(new Color(21, 117, 2), MyraSkin.TextHighlight, false)
            };
            btn.Click += (s, a) => onClick();
            return btn;
        }

        private static Panel CreateBanner(Faction faction, out Image image, out Label label)
        {
            var panel = new Panel { Width = BannerWidth, Height = BannerHeight };
            image = new Image { Width = BannerWidth, Height = BannerHeight };
            label = new Label
            {
                Font = TextManager.GetFont(MyraSkin.FontSizeBody),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                TextAlign = TextHorizontalAlignment.Center,
                Top = 6
            };
            panel.Widgets.Add(image);
            panel.Widgets.Add(label);
            SetBanner(image, label, faction);
            return panel;
        }

        private static void SetBanner(Image image, Label label, Faction faction)
        {
            image.Renderable = faction == null ? null : new BannerImage(faction.FactionColor);
            if (faction == null)
            {
                label.Text = "";
                return;
            }
            string name = faction.Name.Length > 4 ? faction.Name.Substring(0, 4) : faction.Name;
            label.Font = TextManager.GetFont(name.Length > 3 ? MyraSkin.FontSizeMicro : MyraSkin.FontSizeBody);
            label.Text = string.Join("\n", name.ToCharArray());
            label.TextColor = GetBannerTextColor(faction.FactionColor);
        }

        private static Color GetBannerTextColor(Color color)
        {
            float luminance = 0.299f * color.R + 0.587f * color.G + 0.114f * color.B;
            return luminance > 150 ? new Color(30, 30, 30) : MyraSkin.TextPrimary;
        }

        private static Image CreateHeaderPortrait(Person leader)
        {
            return new Image
            {
                Width = HeaderPortraitWidth,
                Height = HeaderPortraitHeight,
                Renderable = leader == null ? null : new PortraitImage(leader, PortraitSize.Small, HeaderPortraitWidth, HeaderPortraitHeight)
            };
        }

        #endregion

        #region Touch Drag Scroll

        private void Desktop_TouchDown(object sender, MyraEventArgs args)
        {
            this.dragDistance = 0;
            this.dragLastY = null;
            this.activeDragViewer = null;
            if ((this.picker != null && this.picker.IsOpen) || !MyraUI.IsTop(this.root)) return;
            Point? position = MyraUI.Desktop.TouchPosition;
            if (!position.HasValue) return;
            foreach (var v in this.dragViewers)
            {
                if (IsShown(v) && v.ContainsGlobalPoint(position.Value))
                {
                    this.activeDragViewer = v;
                    this.dragLastY = position.Value.Y;
                    break;
                }
            }
        }

        private void Desktop_TouchMoved(object sender, MyraEventArgs args)
        {
            Point? position = MyraUI.Desktop.TouchPosition;
            if (!this.dragLastY.HasValue || !position.HasValue || this.activeDragViewer == null) return;
            int delta = position.Value.Y - this.dragLastY.Value;
            this.dragLastY = position.Value.Y;
            this.dragDistance += Math.Abs(delta);
            if (this.dragDistance > DragThreshold)
            {
                Point scroll = this.activeDragViewer.ScrollPosition;
                scroll.Y = MathHelper.Clamp(scroll.Y - delta, 0, this.activeDragViewer.ScrollMaximum.Y);
                this.activeDragViewer.ScrollPosition = scroll;
            }
        }

        private void Desktop_TouchUp(object sender, MyraEventArgs args)
        {
            this.dragLastY = null;
            this.activeDragViewer = null;
        }

        #endregion

        #region Nested Types

        private class ClauseDisplayItem
        {
            public readonly DiplomacyClauseType Type;
            public readonly string Title;
            public readonly string Detail;
            public readonly Action OnRemove;

            public ClauseDisplayItem(DiplomacyClauseType type, string title, string detail, Action onRemove)
            {
                this.Type = type;
                this.Title = title;
                this.Detail = detail;
                this.OnRemove = onRemove;
            }
        }

        private class FactionListViewer : ScrollViewer
        {
            public int? PendingScrollY { get; set; }

            protected override void InternalArrange()
            {
                base.InternalArrange();
                if (this.PendingScrollY.HasValue && this.ScrollMaximum.Y > 0)
                {
                    int y = MathHelper.Clamp(this.PendingScrollY.Value, 0, this.ScrollMaximum.Y);
                    this.PendingScrollY = null;
                    this.ScrollPosition = new Point(this.ScrollPosition.X, y);
                }
            }
        }

        private class BannerImage : IImage
        {
            private readonly Color color;
            private Texture2D texture;

            public BannerImage(Color color)
            {
                this.color = color;
            }

            public Point Size => new Point(BannerWidth, BannerHeight);

            public void Draw(RenderContext context, Rectangle dest, Color color)
            {
                if ((this.texture == null || this.texture.IsDisposed) && Platforms.Platform.Current.FileExists(NameBannerTexture))
                {
                    this.texture = CacheManager.LoadTexture(NameBannerTexture);
                }
                if (this.texture == null || this.texture.IsDisposed)
                {
                    context.FillRectangle(dest, this.color);
                }
                else
                {
                    context.Draw(this.texture, dest, null, this.color, 0f, 0f, null);
                }
            }
        }

        /// <summary>
        /// 头像材质放在游戏的临时缓存里，面板开着的时候可能被清掉，所以每次画之前检查一下，失效了就重新取。
        /// 列表场景下开启 lazyLoad 时，仅在视口可见且本帧解码额度未用完时从磁盘加载，避免翻页卡顿
        /// </summary>
        internal class PortraitImage : IImage
        {
            private const int MaxUncachedLoadsPerFrame = 6;
            private static int lastLoadFrameId = -1;
            private static int frameLoadsUsed;

            private readonly Person person;
            private readonly PortraitSize portraitSize;
            private readonly bool lazyLoad;
            private Texture2D texture;
            private bool missing;

            public Func<bool> IsVisible { get; set; }

            public PortraitImage(Person person, PortraitSize portraitSize, int width, int height, bool lazyLoad = false)
            {
                this.person = person;
                this.portraitSize = portraitSize;
                this.lazyLoad = lazyLoad;
                this.Size = new Point(width, height);
            }

            public Point Size { get; }

            public void Draw(RenderContext context, Rectangle dest, Color color)
            {
                if (this.texture == null || this.texture.IsDisposed)
                {
                    if (this.missing && this.texture == null)
                    {
                        return;
                    }
                    if (!this.lazyLoad)
                    {
                        this.texture = CacheManager.LoadZhsanAvatar(this.person, this.portraitSize);
                        this.missing = this.texture == null;
                    }
                    else if (CacheManager.TryGetCachedZhsanAvatar(this.person, this.portraitSize, out var cached))
                    {
                        this.texture = cached;
                        this.missing = cached == null;
                    }
                    else if (this.IsVisible == null || this.IsVisible())
                    {
                        int frameId = MyraUI.RenderFrameId;
                        if (lastLoadFrameId != frameId)
                        {
                            lastLoadFrameId = frameId;
                            frameLoadsUsed = 0;
                        }
                        if (frameLoadsUsed < MaxUncachedLoadsPerFrame)
                        {
                            frameLoadsUsed++;
                            this.texture = CacheManager.LoadZhsanAvatar(this.person, this.portraitSize);
                            this.missing = this.texture == null;
                        }
                    }
                }
                if (this.texture != null && !this.texture.IsDisposed)
                {
                    context.Draw(this.texture, dest, null, color, 0f, 0f, null);
                }
            }
        }

        #endregion
    }
}
