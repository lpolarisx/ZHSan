using FontStashSharp.RichText;
using GameManager;
using GameObjects;
using GameObjects.FactionDetail;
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
    /// 添加条款弹窗的打开模式：对应主界面的“我方提供”“对方提供”与“双方条约”
    /// </summary>
    internal enum DiplomacyClauseMode
    {
        OurOffer,
        TheirOffer,
        MutualTreaty
    }

    /// <summary>
    /// 外交谈判支持的所有条款类型
    /// </summary>
    internal enum DiplomacyClauseType
    {
        // 我方提供
        GiveFund,
        GiveFood,
        GiveArchitectures,
        GiveTribute,
        GiveCaptives,
        GiveTreasures,
        GiveHostage,
        SourceVassal,

        // 对方提供
        RequestFund,
        RequestFood,
        RequestArchitectures,
        RequestTribute,
        RequestCaptives,
        RequestTreasures,
        RequestHostage,
        TargetVassal,
        RequestReinforce,

        // 双方条约
        Truce,
        NonAggression,
        Alliance,
        MilitaryPassage,
        JointCampaign,
        Trade,
        Marriage
    }

    /// <summary>
    /// 添加条约/条款分类弹窗：左侧按军事条约、经济条约、政治与特殊条约、资源与领土分组列表，
    /// 右侧显示条约说明、期限/数量/人选配置与逐条签订条件。
    /// 沿用通用 MyraSkin 窗口底板、边框与按钮样式。
    /// </summary>
    internal class DiplomacyClauseDialog
    {
        private const int DialogWidth = 780;
        private const int DialogPadding = 28;
        private const int DialogPaddingTop = 7;
        private const int ContentWidth = DialogWidth - 2 * DialogPadding;
        private const int BodyHeight = 436;
        private const int SidebarWidth = 250;
        private const int DetailWidth = ContentWidth - SidebarWidth - 12;
        private const int ScrollBarWidth = 18;
        private const int SidebarInnerWidth = SidebarWidth - ScrollBarWidth - 4;
        private const int DetailPadding = 16;
        private const int DetailInnerWidth = DetailWidth - 2 * DetailPadding - ScrollBarWidth;
        private const int ButtonWidth = 96;

        private const int FundStep = 5000;
        private const int FoodStep = 100000;
        private const int SliderKnobWidth = 12;
        private const int SliderKnobHeight = 20;

        private static readonly Color SubCardColor = new Color(22, 33, 41);
        private static readonly Color SubtleBorder = new Color(68, 86, 98);
        private static readonly Color ActiveRowColor = new Color(38, 72, 92);
        private static readonly Color StepButtonColor = MyraSkin.ListRowSelectedColor;
        private static readonly Color StepButtonOverColor = new Color(21, 117, 2);

        private readonly DiplomacyDeal deal;
        private readonly DiplomaticRelation relation;
        private readonly DiplomacyClauseMode mode;
        private readonly Action onChanged;
        private readonly List<ClauseEntry> entries = new List<ClauseEntry>();
        private readonly Dictionary<DiplomacyClauseType, (Button Button, Label NameLabel, Label TagLabel)> sidebarRows = new();
        private readonly MyraDragScroll dragScroll = new MyraDragScroll();

        private Widget root;
        private DiplomacyClauseType selectedType;
        private VerticalStackPanel detailContent;
        private Label footerStatusLabel;
        private Button removeButton;
        private Button confirmButton;
        private Label confirmLabel;

        // 当前右侧正在编辑的临时值（点击“确认添加/更新”时才写回 deal）
        private int tempAmount;
        private int tempDuration;
        private int tempMonthly;
        private HashSet<Architecture> tempArchitectures = new HashSet<Architecture>();
        private HashSet<Captive> tempCaptives = new HashSet<Captive>();
        private HashSet<Treasure> tempTreasures = new HashSet<Treasure>();
        private Person tempHostage;
        private Faction tempTargetFaction;
        private bool tempUseSpecificMarriage;
        private Person tempSourceSpouse;
        private Person tempTargetSpouse;

        private DiplomacyClauseDialog(DiplomacyDeal deal, DiplomaticRelation relation, DiplomacyClauseMode mode, DiplomacyClauseType? initialType, Action onChanged)
        {
            this.deal = deal;
            this.relation = relation;
            this.mode = mode;
            this.onChanged = onChanged;
            this.BuildEntries();
            this.selectedType = initialType.HasValue && this.entries.Any(e => e.Type == initialType.Value)
                ? initialType.Value
                : this.entries[0].Type;
            this.LoadTempFromDeal(this.selectedType);
        }

        public static void Show(DiplomacyDeal deal, DiplomaticRelation relation, DiplomacyClauseMode mode, DiplomacyClauseType? initialType, Action onChanged)
        {
            if (deal == null || relation == null) return;
            var dialog = new DiplomacyClauseDialog(deal, relation, mode, initialType, onChanged);
            dialog.root = dialog.Build();
            dialog.dragScroll.Attach(dialog.root, null);
            MyraUI.Show(dialog.root, dialog.Close);
        }

        private void Close()
        {
            this.dragScroll.Detach();
            MyraUI.Close();
        }

        private void BuildEntries()
        {
            this.entries.Clear();
            if (this.mode == DiplomacyClauseMode.MutualTreaty)
            {
                Add("军事条约", DiplomacyClauseType.Truce, "停战协议");
                Add("军事条约", DiplomacyClauseType.NonAggression, "互不侵犯");
                Add("军事条约", DiplomacyClauseType.Alliance, "军事同盟");
                Add("军事条约", DiplomacyClauseType.MilitaryPassage, "军事通行");
                Add("军事条约", DiplomacyClauseType.JointCampaign, "共同讨伐");
                Add("经济条约", DiplomacyClauseType.Trade, "开通商路");
                Add("经济条约", DiplomacyClauseType.GiveTribute, "我方定期贡赋");
                Add("经济条约", DiplomacyClauseType.RequestTribute, "对方定期贡赋");
                Add("政治条约", DiplomacyClauseType.Marriage, "联姻");
                Add("政治条约", DiplomacyClauseType.SourceVassal, "我方称臣归附");
                Add("政治条约", DiplomacyClauseType.TargetVassal, "纳对方为藩属");
            }
            else if (this.mode == DiplomacyClauseMode.OurOffer)
            {
                Add("资源与领土", DiplomacyClauseType.GiveFund, "资金赠予");
                Add("资源与领土", DiplomacyClauseType.GiveFood, "粮草赠予");
                Add("资源与领土", DiplomacyClauseType.GiveArchitectures, "割让城池");
                Add("资源与领土", DiplomacyClauseType.GiveTreasures, "名宝赠予");
                Add("经济条约", DiplomacyClauseType.GiveTribute, "定期贡赋");
                Add("经济条约", DiplomacyClauseType.Trade, "开通商路");
                Add("军事条约", DiplomacyClauseType.Truce, "停战协议");
                Add("军事条约", DiplomacyClauseType.NonAggression, "互不侵犯");
                Add("军事条约", DiplomacyClauseType.Alliance, "军事同盟");
                Add("军事条约", DiplomacyClauseType.MilitaryPassage, "军事通行");
                Add("军事条约", DiplomacyClauseType.JointCampaign, "共同讨伐");
                Add("政治与特殊", DiplomacyClauseType.GiveCaptives, "释放俘虏");
                Add("政治与特殊", DiplomacyClauseType.GiveHostage, "派遣质子");
                Add("政治与特殊", DiplomacyClauseType.Marriage, "联姻");
                Add("政治与特殊", DiplomacyClauseType.SourceVassal, "称臣归附");
            }
            else
            {
                Add("资源与领土", DiplomacyClauseType.RequestFund, "索要资金");
                Add("资源与领土", DiplomacyClauseType.RequestFood, "索要粮草");
                Add("资源与领土", DiplomacyClauseType.RequestArchitectures, "索要城池");
                Add("资源与领土", DiplomacyClauseType.RequestTreasures, "索取名宝");
                Add("经济条约", DiplomacyClauseType.RequestTribute, "定期贡赋");
                Add("经济条约", DiplomacyClauseType.Trade, "开通商路");
                Add("军事条约", DiplomacyClauseType.RequestReinforce, "请求援军");
                Add("军事条约", DiplomacyClauseType.Truce, "停战协议");
                Add("军事条约", DiplomacyClauseType.NonAggression, "互不侵犯");
                Add("军事条约", DiplomacyClauseType.Alliance, "军事同盟");
                Add("军事条约", DiplomacyClauseType.MilitaryPassage, "军事通行");
                Add("军事条约", DiplomacyClauseType.JointCampaign, "共同讨伐");
                Add("政治与特殊", DiplomacyClauseType.RequestCaptives, "赎还俘虏");
                Add("政治与特殊", DiplomacyClauseType.RequestHostage, "索取人质");
                Add("政治与特殊", DiplomacyClauseType.Marriage, "联姻");
                Add("政治与特殊", DiplomacyClauseType.TargetVassal, "纳为藩属");
            }

            void Add(string category, DiplomacyClauseType type, string name)
            {
                this.entries.Add(new ClauseEntry(category, type, name));
            }
        }

        private Widget Build()
        {
            var dialog = new VerticalStackPanel
            {
                Width = DialogWidth,
                Spacing = 12,
                Padding = new Thickness(DialogPadding, DialogPaddingTop, DialogPadding, DialogPadding),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Background = MyraSkin.PanelBackground
            };

            string title = this.mode switch
            {
                DiplomacyClauseMode.OurOffer => "添加条款 · 我方提供",
                DiplomacyClauseMode.TheirOffer => "添加条款 · 对方提供",
                _ => "添加条约"
            };
            dialog.Widgets.Add(new Label
            {
                Text = title,
                Font = TextManager.GetFont(MyraSkin.FontSizeTitle),
                TextColor = MyraSkin.TextTitle,
                HorizontalAlignment = HorizontalAlignment.Center
            });

            var body = new HorizontalStackPanel
            {
                Spacing = 12,
                Height = BodyHeight
            };
            body.Widgets.Add(this.BuildSidebar());
            body.Widgets.Add(this.BuildDetailPane());
            dialog.Widgets.Add(body);
            dialog.Widgets.Add(this.BuildFooter());

            this.RefreshSidebar();
            this.RebuildDetail();
            return dialog;
        }

        private Widget BuildSidebar()
        {
            var list = new VerticalStackPanel
            {
                Spacing = 6,
                Padding = new Thickness(0, 2, 4, 2)
            };

            string currentCategory = null;
            foreach (var entry in this.entries)
            {
                if (entry.Category != currentCategory)
                {
                    if (currentCategory != null)
                    {
                        list.Widgets.Add(CreateSpacer(4));
                    }
                    currentCategory = entry.Category;
                    list.Widgets.Add(CreateLabel(currentCategory, MyraSkin.FontSizeCaption, MyraSkin.TextTitle));
                }

                var rowContent = new Panel
                {
                    Width = SidebarInnerWidth - 20,
                    Height = 32,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Center
                };
                var nameLabel = CreateLabel(entry.Name, MyraSkin.FontSizeBody, MyraSkin.TextPrimary);
                nameLabel.VerticalAlignment = VerticalAlignment.Center;
                rowContent.Widgets.Add(nameLabel);

                var tagLabel = new Label
                {
                    Text = "",
                    Font = TextManager.GetFont(MyraSkin.FontSizeMicro),
                    TextColor = MyraSkin.TextHighlight,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center
                };
                rowContent.Widgets.Add(tagLabel);

                var btn = new Button
                {
                    Content = rowContent,
                    Width = SidebarInnerWidth,
                    Height = 38,
                    Padding = new Thickness(10, 0, 10, 0),
                    OverBackground = new FrameBrush(MyraSkin.ListRowOverColor, SubtleBorder, false),
                    PressedBackground = new FrameBrush(ActiveRowColor, MyraSkin.TextHighlight, false)
                };
                DiplomacyClauseType captured = entry.Type;
                btn.Click += (s, a) =>
                {
                    if (this.selectedType != captured)
                    {
                        this.selectedType = captured;
                        this.LoadTempFromDeal(captured);
                        this.RefreshSidebar();
                        this.RebuildDetail();
                    }
                };
                this.sidebarRows[entry.Type] = (btn, nameLabel, tagLabel);
                list.Widgets.Add(btn);
            }

            var viewer = new ScrollViewer
            {
                Content = list,
                ShowHorizontalScrollBar = false,
                Width = SidebarWidth,
                Height = BodyHeight
            };
            this.dragScroll.Add(viewer);
            return viewer;
        }

        private Widget BuildDetailPane()
        {
            this.detailContent = new VerticalStackPanel
            {
                Spacing = 10,
                Width = DetailInnerWidth
            };
            var viewer = new ScrollViewer
            {
                Content = this.detailContent,
                ShowHorizontalScrollBar = false,
                Width = DetailWidth - 2 * DetailPadding,
                Height = BodyHeight - 2 * DetailPadding
            };
            this.dragScroll.Add(viewer);

            var frame = new Panel
            {
                Width = DetailWidth,
                Height = BodyHeight,
                Padding = new Thickness(DetailPadding),
                Background = new FrameBrush(SubCardColor, SubtleBorder, false)
            };
            frame.Widgets.Add(viewer);
            return frame;
        }

        private Widget BuildFooter()
        {
            var row = new Panel
            {
                Width = ContentWidth,
                Height = MyraSkin.ButtonHeight + 4
            };

            this.footerStatusLabel = new Label
            {
                Text = "",
                Font = TextManager.GetFont(MyraSkin.FontSizeCaption),
                TextColor = MyraSkin.TextSecondary,
                Width = ContentWidth - 3 * ButtonWidth - 32,
                Wrap = true,
                VerticalAlignment = VerticalAlignment.Center
            };
            row.Widgets.Add(this.footerStatusLabel);

            var buttons = new HorizontalStackPanel
            {
                Spacing = 10,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };

            this.removeButton = MyraSkin.CreateButton("移除条款", ButtonWidth, out _);
            this.removeButton.Click += (s, a) =>
            {
                this.ClearClauseFromDeal(this.selectedType);
                this.onChanged?.Invoke();
                this.Close();
            };
            buttons.Widgets.Add(this.removeButton);

            this.confirmButton = MyraSkin.CreateButton("加入条款", ButtonWidth, out this.confirmLabel);
            this.confirmButton.Click += (s, a) =>
            {
                if (!this.CanConfirmCurrent()) return;
                this.ApplyTempToDeal(this.selectedType);
                this.onChanged?.Invoke();
                this.Close();
            };
            buttons.Widgets.Add(this.confirmButton);

            Button cancelButton = MyraSkin.CreateButton("取消", ButtonWidth, out _);
            cancelButton.Click += (s, a) => this.Close();
            buttons.Widgets.Add(cancelButton);

            row.Widgets.Add(buttons);
            return row;
        }

        private void RefreshSidebar()
        {
            foreach (var entry in this.entries)
            {
                if (!this.sidebarRows.TryGetValue(entry.Type, out var row)) continue;
                bool isSelected = entry.Type == this.selectedType;
                bool isAdded = this.IsClauseInDeal(entry.Type);
                bool conditionsMet = this.GetConditions(entry.Type).All(c => c.Satisfied);

                IBrush bg = isSelected
                    ? new FrameBrush(ActiveRowColor, MyraSkin.TextHighlight, false)
                    : new FrameBrush(SubCardColor, isAdded ? GoldDim : SubtleBorder, false);
                row.Button.Background = bg;
                row.Button.FocusedBackground = bg;

                row.NameLabel.TextColor = isSelected
                    ? MyraSkin.TextHighlight
                    : conditionsMet ? MyraSkin.TextPrimary : MyraSkin.TextDisabled;
                row.TagLabel.Text = isAdded ? "已添" : (!conditionsMet ? "未满足" : "");
                row.TagLabel.TextColor = isAdded ? MyraSkin.TextHighlight : MyraSkin.TextDisabled;
            }
        }

        private void RebuildDetail()
        {
            this.detailContent.Widgets.Clear();
            var entry = this.entries.First(e => e.Type == this.selectedType);

            // 标题 + 分割线
            this.detailContent.Widgets.Add(CreateLabel(entry.Name, MyraSkin.FontSizeSection, MyraSkin.TextTitle));
            this.detailContent.Widgets.Add(CreateThinLine());

            // 说明文字
            this.detailContent.Widgets.Add(CreateWrappedLabel(this.GetDescription(this.selectedType), MyraSkin.FontSizeBody, MyraSkin.TextPrimary, DetailInnerWidth));

            // 专属配置控件区
            this.BuildConfigSection(this.selectedType);

            // 签订条件区（对照参考图1）
            this.detailContent.Widgets.Add(CreateThinLine());
            this.detailContent.Widgets.Add(CreateLabel("签订条件", MyraSkin.FontSizeBody, MyraSkin.TextTitle));
            var conditions = this.GetConditions(this.selectedType);
            if (conditions.Count == 0)
            {
                this.detailContent.Widgets.Add(CreateLabel("无特殊前提条件", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary));
            }
            else
            {
                foreach (var cond in conditions)
                {
                    var condRow = new HorizontalStackPanel { Spacing = 6 };
                    Color markColor = cond.Satisfied ? MyraSkin.TextFriendly : MyraSkin.TextHostile;
                    var mark = CreateLabel(cond.Satisfied ? "√" : "×", MyraSkin.FontSizeBody, markColor);
                    mark.Width = 16;
                    condRow.Widgets.Add(mark);
                    condRow.Widgets.Add(CreateWrappedLabel(cond.Text, MyraSkin.FontSizeCaption, cond.Satisfied ? MyraSkin.TextPrimary : MyraSkin.TextSecondary, DetailInnerWidth - 24));
                    this.detailContent.Widgets.Add(condRow);
                }
            }

            this.RefreshFooter();
        }

        private void BuildConfigSection(DiplomacyClauseType type)
        {
            switch (type)
            {
                case DiplomacyClauseType.Truce:
                    this.AddRadioOptions("条约期限", new[]
                    {
                        (90, "三个月"),
                        (180, "六个月"),
                        (360, "十二个月"),
                        (720, "二十四个月")
                    }, this.tempDuration, v => { this.tempDuration = v; this.RebuildDetail(); },
                    v => v > this.relation.Truce);
                    break;

                case DiplomacyClauseType.NonAggression:
                    this.AddRadioOptions("条约期限", new[]
                    {
                        (6, "六个月"),
                        (12, "十二个月"),
                        (24, "二十四个月")
                    }, this.tempDuration, v => { this.tempDuration = v; this.RebuildDetail(); },
                    v => v > this.relation.NonAggressionMonths);
                    break;

                case DiplomacyClauseType.Alliance:
                    this.AddRadioOptions("盟约期限", new[]
                    {
                        (6, "六个月"),
                        (12, "十二个月"),
                        (24, "二十四个月"),
                        (36, "三十六个月")
                    }, this.tempDuration, v => { this.tempDuration = v; this.RebuildDetail(); },
                    v => !this.relation.IsAlliance || v > this.relation.AllianceMonths);
                    break;

                case DiplomacyClauseType.MilitaryPassage:
                    this.AddRadioOptions("通行期限", new[]
                    {
                        (6, "六个月"),
                        (12, "十二个月"),
                        (24, "二十四个月")
                    }, this.tempDuration, v => { this.tempDuration = v; this.RebuildDetail(); },
                    v => v > this.relation.MilitaryPassageMonths);
                    break;

                case DiplomacyClauseType.Trade:
                    this.AddRadioOptions("通商期限", new[]
                    {
                        (6, "六个月"),
                        (12, "十二个月"),
                        (24, "二十四个月")
                    }, this.tempDuration, v => { this.tempDuration = v; this.RebuildDetail(); },
                    v => !this.relation.IsTrading || v > this.relation.TradeMonths);

                    bool allied = this.relation.IsAlliance || this.deal.AllianceMonths > 0;
                    this.detailContent.Widgets.Add(DiplomacyDialog.BuildTradeSummaryCard(
                        this.deal.Source, this.deal.Target, allied, DetailInnerWidth, showSlots: true));
                    break;

                case DiplomacyClauseType.GiveFund:
                {
                    int reservedFee = this.deal.GetMarriageBetrothalFee();
                    int availFund = Math.Max(0, (this.deal.SourceArchitecture?.Fund ?? 0) - reservedFee);
                    string fundTitle = reservedFee > 0
                        ? $"{this.deal.SourceArchitecture?.Name}可赠资金（已预留联姻礼金 {reservedFee:N0}）"
                        : this.deal.SourceArchitecture?.Name + "现有资金";
                    this.AddAmountConfig("资金数额", availFund, FundStep, fundTitle);
                    break;
                }

                case DiplomacyClauseType.GiveFood:
                    this.AddAmountConfig("粮草数额", this.deal.SourceArchitecture?.Food ?? 0, FoodStep, this.deal.SourceArchitecture?.Name + "现有粮草");
                    break;

                case DiplomacyClauseType.RequestFund:
                    this.AddAmountConfig("索要资金", this.deal.Target.Capital?.Fund ?? 0, FundStep, "对方都城现有资金");
                    break;

                case DiplomacyClauseType.RequestFood:
                    this.AddAmountConfig("索要粮草", this.deal.Target.Capital?.Food ?? 0, FoodStep, "对方都城现有粮草");
                    break;

                case DiplomacyClauseType.GiveTribute:
                case DiplomacyClauseType.RequestTribute:
                    this.AddTributeConfig(type == DiplomacyClauseType.GiveTribute);
                    break;

                case DiplomacyClauseType.GiveArchitectures:
                    this.AddArchitectureChecklist(true);
                    break;

                case DiplomacyClauseType.RequestArchitectures:
                    this.AddArchitectureChecklist(false);
                    break;

                case DiplomacyClauseType.GiveCaptives:
                    this.AddCaptiveChecklist(true);
                    break;

                case DiplomacyClauseType.RequestCaptives:
                    this.AddCaptiveChecklist(false);
                    break;

                case DiplomacyClauseType.GiveTreasures:
                    this.AddTreasureChecklist(true);
                    break;

                case DiplomacyClauseType.RequestTreasures:
                    this.AddTreasureChecklist(false);
                    break;

                case DiplomacyClauseType.GiveHostage:
                    this.AddHostageConfig(true);
                    break;

                case DiplomacyClauseType.RequestHostage:
                    this.AddHostageConfig(false);
                    break;

                case DiplomacyClauseType.JointCampaign:
                    this.AddTargetFactionSelector("选择讨伐目标势力", DiplomacyTreatyHelper.GetJointCampaignTargets(this.deal.Source, this.deal.Target));
                    break;

                case DiplomacyClauseType.RequestReinforce:
                    this.AddTargetFactionSelector("选择请求牵制的敌方势力", DiplomacyTreatyHelper.GetReinforceTargets(this.deal.Source, this.deal.Target));
                    break;

                case DiplomacyClauseType.Marriage:
                    this.AddMarriageConfig();
                    break;

                case DiplomacyClauseType.SourceVassal:
                case DiplomacyClauseType.TargetVassal:
                    this.AddRadioOptions("藩属期限", new[]
                    {
                        (12, "十二个月"),
                        (24, "二十四个月"),
                        (36, "三十六个月")
                    }, this.tempDuration, v => { this.tempDuration = v; this.RebuildDetail(); });
                    break;
            }
        }

        private void AddRadioOptions(string title, (int Value, string Label)[] options, int current, Action<int> onPick, Func<int, bool> isOptionEnabled = null, string disabledSuffix = "（短于现存期限）")
        {
            this.detailContent.Widgets.Add(CreateLabel(title, MyraSkin.FontSizeBody, MyraSkin.TextTitle));
            var list = new VerticalStackPanel { Spacing = 6 };
            foreach (var (value, text) in options)
            {
                bool selected = value == current;
                bool enabled = isOptionEnabled == null || isOptionEnabled(value);
                var row = new HorizontalStackPanel
                {
                    Spacing = 10,
                    Width = DetailInnerWidth - 8,
                    Height = 28,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Center
                };
                row.Widgets.Add(MyraSkin.CreateCheckBoxIcon(selected, enabled));
                var label = CreateLabel(text + (enabled ? "" : disabledSuffix), 16,
                    !enabled ? MyraSkin.TextDisabled : selected ? MyraSkin.TextHighlight : MyraSkin.TextPrimary);
                label.VerticalAlignment = VerticalAlignment.Center;
                row.Widgets.Add(label);

                var btn = new Button
                {
                    Content = row,
                    Width = DetailInnerWidth,
                    Height = 30,
                    Padding = new Thickness(4, 0, 4, 0),
                    Background = Transparent,
                    FocusedBackground = Transparent,
                    OverBackground = enabled ? new SolidBrush(MyraSkin.ListRowOverColor * 0.6f) : Transparent,
                    PressedBackground = enabled ? new SolidBrush(ActiveRowColor * 0.7f) : Transparent,
                    Enabled = enabled
                };
                int captured = value;
                btn.Click += (s, a) => onPick(captured);
                list.Widgets.Add(btn);
            }
            this.detailContent.Widgets.Add(list);
        }

        private void AddAmountConfig(string header, int maxStock, int step, string stockTitle)
        {
            this.detailContent.Widgets.Add(CreateLabel(header, MyraSkin.FontSizeBody, MyraSkin.TextTitle));
            this.detailContent.Widgets.Add(CreateLabel($"{stockTitle}：{maxStock:N0}", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary));

            int clamped = Math.Clamp(this.tempAmount, 0, Math.Max(0, maxStock));
            this.tempAmount = clamped;

            var valueLabel = CreateLabel(clamped.ToString("N0"), 20, clamped > 0 ? MyraSkin.TextHighlight : MyraSkin.TextSecondary);
            this.detailContent.Widgets.Add(valueLabel);

            var sliderRow = new HorizontalStackPanel { Spacing = 8, Height = 30 };
            Button minus = CreateMiniStepButton("-", () =>
            {
                this.tempAmount = Math.Clamp(this.tempAmount - step, 0, maxStock);
                this.RebuildDetail();
            });
            Button plus = CreateMiniStepButton("+", () =>
            {
                this.tempAmount = Math.Clamp(this.tempAmount + step, 0, maxStock);
                this.RebuildDetail();
            });

            int sliderWidth = DetailInnerWidth - 2 * 30 - 16;
            var slider = new HorizontalSlider
            {
                Width = sliderWidth,
                Height = SliderKnobHeight,
                VerticalAlignment = VerticalAlignment.Center,
                Minimum = 0,
                Maximum = Math.Max(1, maxStock),
                Value = Math.Min(clamped, Math.Max(1, maxStock)),
                WheelStep = step,
                Enabled = maxStock > 0,
                Background = new SimpleTrackBrush(LineColor, MyraSkin.TextHighlight, () => maxStock <= 0 ? 0f : (float)this.tempAmount / maxStock)
            };
            slider.ImageButton.Content = null;
            slider.ImageButton.Width = SliderKnobWidth;
            slider.ImageButton.Height = SliderKnobHeight;
            slider.ImageButton.Background = new SolidBrush(StepButtonColor);
            slider.ImageButton.OverBackground = new SolidBrush(StepButtonOverColor);
            slider.ImageButton.PressedBackground = new SolidBrush(StepButtonOverColor);
            slider.ImageButton.Border = new SolidBrush(MyraSkin.TextPrimary);
            slider.ImageButton.BorderThickness = new Thickness(1);
            slider.ValueChangedByUser += (s, a) =>
            {
                int amt = slider.Value >= slider.Maximum ? maxStock : (int)Math.Round(slider.Value / step) * step;
                amt = Math.Clamp(amt, 0, maxStock);
                if (amt != this.tempAmount)
                {
                    this.tempAmount = amt;
                    valueLabel.Text = amt.ToString("N0");
                    valueLabel.TextColor = amt > 0 ? MyraSkin.TextHighlight : MyraSkin.TextSecondary;
                    this.RefreshFooter();
                }
            };

            sliderRow.Widgets.Add(minus);
            sliderRow.Widgets.Add(slider);
            sliderRow.Widgets.Add(plus);
            this.detailContent.Widgets.Add(sliderRow);

            // 快捷档位按钮
            var presets = new HorizontalStackPanel { Spacing = 8 };
            foreach (var (label, pct) in new[] { ("10%", 0.1), ("25%", 0.25), ("50%", 0.5), ("满额", 1.0) })
            {
                int presetVal = pct >= 1.0 ? maxStock : Math.Clamp((int)Math.Round(maxStock * pct / step) * step, 0, maxStock);
                if (presetVal == 0 && maxStock > 0 && pct < 1.0) presetVal = Math.Min(step, maxStock);
                Button pBtn = CreatePresetChip(label, presetVal > 0 && presetVal == this.tempAmount, maxStock > 0);
                int capturedVal = presetVal;
                pBtn.Click += (s, a) =>
                {
                    this.tempAmount = capturedVal;
                    this.RebuildDetail();
                };
                presets.Widgets.Add(pBtn);
            }
            this.detailContent.Widgets.Add(presets);
        }

        private void AddTributeConfig(bool giving)
        {
            this.detailContent.Widgets.Add(CreateLabel("每月贡赋资金", MyraSkin.FontSizeBody, MyraSkin.TextTitle));
            var amtRow = new HorizontalStackPanel { Spacing = 8 };
            foreach (int amt in DiplomacyDeal.TributeAmountOptions)
            {
                Button chip = CreatePresetChip($"{amt:N0}/月", this.tempMonthly == amt, true);
                int captured = amt;
                chip.Click += (s, a) =>
                {
                    this.tempMonthly = captured;
                    this.RebuildDetail();
                };
                amtRow.Widgets.Add(chip);
            }
            this.detailContent.Widgets.Add(amtRow);

            this.AddRadioOptions("贡赋期限", new[]
            {
                (6, "六个月"),
                (12, "十二个月"),
                (24, "二十四个月")
            }, this.tempDuration, v => { this.tempDuration = v; this.RebuildDetail(); });

            int total = this.tempMonthly * this.tempDuration;
            string payer = giving ? this.deal.Source.Name : this.deal.Target.Name;
            this.detailContent.Widgets.Add(CreateInfoBox(
                $"{payer}都城每月初按约献纳 {this.tempMonthly:N0} 金，合计 {total:N0} 金。若库藏空虚无力奉贡，便算背约失信。",
                MyraSkin.TextSecondary));
        }

        private void AddArchitectureChecklist(bool giving)
        {
            List<Architecture> candidates = giving ? this.deal.GetGivableArchitectures() : this.deal.GetRequestableArchitectures();
            this.detailContent.Widgets.Add(CreateLabel(giving ? "择定割让的边城（可多选）" : "择定索求的边城（可多选）", MyraSkin.FontSizeBody, MyraSkin.TextTitle));
            if (candidates.Count == 0)
            {
                this.detailContent.Widgets.Add(CreateLabel(giving ? "暂无可割让的接壤边城（都城与本城不可割让）。" : "对方暂无与我接壤的边城。", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary));
                return;
            }
            foreach (var arch in candidates)
            {
                bool on = this.tempArchitectures.Contains(arch);
                string sub = $"规模 {arch.JianzhuGuimo} · 人口 {arch.Population:N0}" + (arch.IsImportant ? " · 重镇" : "");
                Architecture captured = arch;
                this.detailContent.Widgets.Add(this.CreateSelectableRow(arch.Name, sub, on, true, () =>
                {
                    if (!this.tempArchitectures.Add(captured)) this.tempArchitectures.Remove(captured);
                    this.RebuildDetail();
                }));
            }
        }

        private void AddCaptiveChecklist(bool giving)
        {
            List<Captive> candidates = giving
                ? DiplomacyTreatyHelper.GetCaptivesHeldBy(this.deal.Source, this.deal.Target)
                : DiplomacyTreatyHelper.GetCaptivesHeldBy(this.deal.Target, this.deal.Source);
            this.detailContent.Widgets.Add(CreateLabel(giving ? "择定礼送归国的对方降俘（可多选）" : "择定赎还的我方被俘将士（可多选）", MyraSkin.FontSizeBody, MyraSkin.TextTitle));
            if (candidates.Count == 0)
            {
                this.detailContent.Widgets.Add(CreateLabel(giving ? "我方目前并未关押对方将士。" : "对方目前并未关押我方将士。", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary));
                return;
            }
            foreach (var c in candidates)
            {
                bool on = this.tempCaptives.Contains(c);
                Person p = c.CaptivePerson;
                string sub = $"武{p.Strength} 统{p.Command} 智{p.Intelligence} 政{p.Politics} · 功绩 {p.Merit:N0}";
                Captive captured = c;
                this.detailContent.Widgets.Add(this.CreateSelectableRow(p.Name, sub, on, true, () =>
                {
                    if (!this.tempCaptives.Add(captured)) this.tempCaptives.Remove(captured);
                    this.RebuildDetail();
                }));
            }
        }

        private void AddTreasureChecklist(bool giving)
        {
            List<Treasure> candidates = DiplomacyTreatyHelper.GetTradableTreasures(giving ? this.deal.Source : this.deal.Target);
            this.detailContent.Widgets.Add(CreateLabel(giving ? "择定赠予对方的珍宝（可多选）" : "择定向对方求取的珍宝（可多选）", MyraSkin.FontSizeBody, MyraSkin.TextTitle));
            if (candidates.Count == 0)
            {
                this.detailContent.Widgets.Add(CreateLabel(giving ? "我方主公囊中暂无可赠之珍宝。" : "对方君主手中暂无可求之珍宝。", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary));
                return;
            }
            foreach (var t in candidates)
            {
                bool on = this.tempTreasures.Contains(t);
                string sub = $"宝物价值 {t.Worth}";
                Treasure captured = t;
                this.detailContent.Widgets.Add(this.CreateSelectableRow(t.Name, sub, on, true, () =>
                {
                    if (!this.tempTreasures.Add(captured)) this.tempTreasures.Remove(captured);
                    this.RebuildDetail();
                }));
            }
        }

        private void AddHostageConfig(bool giving)
        {
            this.AddRadioOptions("留质期限", new[]
            {
                (12, "十二个月"),
                (24, "二十四个月")
            }, this.tempDuration, v => { this.tempDuration = v; this.RebuildDetail(); });

            Faction owner = giving ? this.deal.Source : this.deal.Target;
            List<Person> candidates = DiplomacyTreatyHelper.GetEligibleHostageCandidates(owner).Take(16).ToList();
            this.detailContent.Widgets.Add(CreateLabel(giving ? "择定派赴对方为质的臣将（单选）" : "择定令对方入质的臣将（单选）", MyraSkin.FontSizeBody, MyraSkin.TextTitle));
            if (candidates.Count == 0)
            {
                this.detailContent.Widgets.Add(CreateLabel("暂无合宜的在任臣将可遣为质。", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary));
                return;
            }
            foreach (var p in candidates)
            {
                bool on = this.tempHostage == p;
                string tag = p.ID == owner.PrinceID ? "储君 · " : "";
                string sub = $"{tag}功绩 {p.Merit:N0} · 政治 {p.Politics}";
                Person captured = p;
                this.detailContent.Widgets.Add(this.CreateSelectableRow(p.Name, sub, on, false, () =>
                {
                    this.tempHostage = captured;
                    this.RebuildDetail();
                }));
            }
        }

        private void AddTargetFactionSelector(string title, List<Faction> candidates)
        {
            this.detailContent.Widgets.Add(CreateLabel(title, MyraSkin.FontSizeBody, MyraSkin.TextTitle));
            if (candidates.Count == 0)
            {
                this.detailContent.Widgets.Add(CreateLabel("当前没有符合条件的第三方目标势力。", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary));
                return;
            }
            foreach (var f in candidates)
            {
                bool on = this.tempTargetFaction == f;
                int targetRel = Session.Current.Scenario.GetDiplomaticRelation(this.deal.Target.ID, f.ID);
                string adj = this.deal.Target.adjacentTo(f) ? "与对方接壤" : "未接壤";
                string sub = $"城池{f.ArchitectureCount}  实力{f.Power:N0}  与{this.deal.Target.Name}关系 {targetRel}（{adj}）";
                Faction captured = f;
                this.detailContent.Widgets.Add(this.CreateSelectableRow(f.Name, sub, on, false, () =>
                {
                    this.tempTargetFaction = captured;
                    this.RebuildDetail();
                }));
            }
        }

        private int GetTempMarriageFee()
        {
            return this.tempUseSpecificMarriage
                ? DiplomacyTreatyHelper.GetMarriageBetrothalFee(this.deal.Source, this.tempSourceSpouse, this.deal.Target, this.tempTargetSpouse)
                : DiplomacyTreatyHelper.GetMarriageBetrothalFee(this.deal.Source, null, this.deal.Target, null);
        }

        private void AddMarriageConfig()
        {
            var srcCandidates = DiplomacyTreatyHelper.SampleMarriageCandidates(this.deal.Source, this.deal.Target, this.deal.SourceMarriagePerson);
            bool canPickPair = srcCandidates.Count > 0;
            if (this.tempUseSpecificMarriage && !canPickPair)
            {
                this.tempUseSpecificMarriage = false;
                this.tempSourceSpouse = null;
                this.tempTargetSpouse = null;
            }

            List<Person> dstCandidates = new List<Person>();
            if (this.tempUseSpecificMarriage && canPickPair)
            {
                if (this.tempSourceSpouse == null || !srcCandidates.Contains(this.tempSourceSpouse))
                {
                    this.tempSourceSpouse = srcCandidates[0];
                }
                dstCandidates = DiplomacyTreatyHelper.SampleMarriagePartners(this.tempSourceSpouse, this.deal.Source, this.deal.Target, this.deal.TargetMarriagePerson);
                if (this.tempTargetSpouse == null || !dstCandidates.Contains(this.tempTargetSpouse))
                {
                    this.tempTargetSpouse = dstCandidates.FirstOrDefault();
                }
            }

            int royalFee = DiplomacyTreatyHelper.GetMarriageBetrothalFee(this.deal.Source, null, this.deal.Target, null);
            this.AddRadioOptions("联姻方式", new[]
            {
                (0, $"宗室联姻（备礼 {royalFee:N0}）"),
                (1, canPickPair ? "指定人物联姻（女方远嫁男方帐下）" : "指定人物联姻（暂无合适婚配人选）")
            }, this.tempUseSpecificMarriage ? 1 : 0, v =>
            {
                this.tempUseSpecificMarriage = v == 1;
                if (this.tempUseSpecificMarriage && canPickPair)
                {
                    if (this.tempSourceSpouse == null || !srcCandidates.Contains(this.tempSourceSpouse))
                    {
                        this.tempSourceSpouse = srcCandidates[0];
                    }
                    var partners = DiplomacyTreatyHelper.SampleMarriagePartners(this.tempSourceSpouse, this.deal.Source, this.deal.Target, this.deal.TargetMarriagePerson);
                    if (this.tempTargetSpouse == null || !partners.Contains(this.tempTargetSpouse))
                    {
                        this.tempTargetSpouse = partners.FirstOrDefault();
                    }
                }
                this.RebuildDetail();
            }, v => v == 0 || canPickPair, disabledSuffix: "");

            if (!this.tempUseSpecificMarriage)
            {
                this.detailContent.Widgets.Add(CreateInfoBox(
                    $"【宗室联姻】宗室互通婚好，不另动帐下将吏，结三年姻亲之谊。须自本城备办聘礼 {royalFee:N0}（使者启程时拨付，议不成则全数退还）。",
                    MyraSkin.TextPrimary));
            }
            else if (this.tempSourceSpouse != null && this.tempTargetSpouse != null)
            {
                if (!this.tempSourceSpouse.Sex && this.tempTargetSpouse.Sex)
                {
                    int fee = DiplomacyTreatyHelper.GetMarriageBetrothalFee(this.deal.Source, this.tempSourceSpouse, this.deal.Target, this.tempTargetSpouse);
                    bool toHougong = this.tempSourceSpouse == this.deal.Source.Leader && this.deal.Source.hougongValid;
                    string roleDesc = toHougong
                        ? $"入主公{this.tempSourceSpouse.Name}后宫，不预兵事"
                        : $"归{this.tempSourceSpouse.Name}为妻（{(this.tempTargetSpouse.NvGuan ? "侍奉内帷，不预兵事" : "仍可随军任事")}）";
                    this.detailContent.Widgets.Add(CreateInfoBox(
                        $"【求亲迎娶】对方 {this.tempTargetSpouse.Name} 将远嫁我方帐下，{roleDesc}。\n须备聘礼 {fee:N0} 奉予女方都城。",
                        MyraSkin.TextHighlight));
                }
                else if (this.tempSourceSpouse.Sex && !this.tempTargetSpouse.Sex)
                {
                    bool toHougong = this.tempTargetSpouse == this.deal.Target.Leader && this.deal.Target.hougongValid;
                    string roleDesc = toHougong ? $"入{this.tempTargetSpouse.Name}后宫" : $"归{this.tempTargetSpouse.Name}为妻";
                    this.detailContent.Widgets.Add(CreateInfoBox(
                        $"【嫁女和亲】我方 {this.tempSourceSpouse.Name} 将远嫁{this.deal.Target.Name}帐下，{roleDesc}。\n无须另备聘金，足见我方修好之诚。",
                        MyraSkin.TextFriendly));
                }
            }

            if (this.tempUseSpecificMarriage && canPickPair)
            {
                this.detailContent.Widgets.Add(CreateLabel("我方婚配人选（择男求娶 / 择女和亲）", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary));
                foreach (var p in srcCandidates)
                {
                    Person captured = p;
                    string sub = DiplomacyTreatyHelper.GetMarriagePersonSubtitle(p, this.deal.Source);
                    this.detailContent.Widgets.Add(this.CreateSelectableRow(p.Name, sub, this.tempSourceSpouse == p, false, () =>
                    {
                        this.tempSourceSpouse = captured;
                        var nextPartners = DiplomacyTreatyHelper.SampleMarriagePartners(captured, this.deal.Source, this.deal.Target, this.deal.TargetMarriagePerson);
                        if (this.tempTargetSpouse == null || !nextPartners.Contains(this.tempTargetSpouse))
                        {
                            this.tempTargetSpouse = nextPartners.FirstOrDefault();
                        }
                        this.RebuildDetail();
                    }));
                }

                string dstTitle = this.tempSourceSpouse != null && this.tempSourceSpouse.Sex
                    ? "对方男方人选"
                    : "对方女方人选";
                this.detailContent.Widgets.Add(CreateLabel(dstTitle, MyraSkin.FontSizeCaption, MyraSkin.TextSecondary));
                foreach (var p in dstCandidates)
                {
                    Person captured = p;
                    string sub = DiplomacyTreatyHelper.GetMarriagePersonSubtitle(p, this.deal.Target);
                    this.detailContent.Widgets.Add(this.CreateSelectableRow(p.Name, sub, this.tempTargetSpouse == p, false, () =>
                    {
                        this.tempTargetSpouse = captured;
                        this.RebuildDetail();
                    }));
                }
            }
        }

        private Widget CreateSelectableRow(string title, string sub, bool selected, bool multi, Action onClick)
        {
            var inner = new HorizontalStackPanel
            {
                Spacing = 8,
                Width = DetailInnerWidth - 16,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            };
            inner.Widgets.Add(MyraSkin.CreateCheckBoxIcon(selected, true));

            var textCol = new VerticalStackPanel { Spacing = 2 };
            textCol.Widgets.Add(CreateLabel(title, MyraSkin.FontSizeBody, selected ? MyraSkin.TextHighlight : MyraSkin.TextPrimary));
            textCol.Widgets.Add(CreateLabel(sub, MyraSkin.FontSizeMicro, MyraSkin.TextSecondary));
            inner.Widgets.Add(textCol);

            IBrush bg = selected
                ? new FrameBrush(ActiveRowColor, MyraSkin.TextHighlight, false)
                : new FrameBrush(MyraSkin.ListRowColor, SubtleBorder, false);
            var btn = new Button
            {
                Content = inner,
                Width = DetailInnerWidth,
                Padding = new Thickness(8, 5, 8, 5),
                Background = bg,
                FocusedBackground = bg,
                OverBackground = new FrameBrush(MyraSkin.ListRowOverColor, SubtleBorder, false),
                PressedBackground = new FrameBrush(ActiveRowColor, MyraSkin.TextHighlight, false)
            };
            btn.Click += (s, a) => onClick();
            return btn;
        }

        private static Widget CreateInfoBox(string text, Color color)
        {
            var box = new Panel
            {
                Width = DetailInnerWidth,
                Padding = new Thickness(10, 8, 10, 8),
                Background = new FrameBrush(new Color(18, 28, 36), SubtleBorder, false)
            };
            box.Widgets.Add(CreateWrappedLabel(text, MyraSkin.FontSizeCaption, color, DetailInnerWidth - 20));
            return box;
        }

        private static Widget CreateThinLine()
        {
            return new Panel
            {
                Height = 1,
                Width = DetailInnerWidth,
                Background = new SolidBrush(SubtleBorder)
            };
        }

        private static Button CreateMiniStepButton(string text, Action onClick)
        {
            var btn = new Button
            {
                Content = new Label
                {
                    Text = text,
                    Font = TextManager.GetFont(16),
                    TextColor = MyraSkin.TextPrimary,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                },
                Width = 30,
                Height = 26,
                VerticalAlignment = VerticalAlignment.Center,
                Background = new SolidBrush(StepButtonColor),
                FocusedBackground = new SolidBrush(StepButtonColor),
                OverBackground = new SolidBrush(StepButtonOverColor),
                PressedBackground = new SolidBrush(StepButtonOverColor),
                Border = new SolidBrush(LineColor),
                BorderThickness = new Thickness(1)
            };
            btn.Click += (s, a) => onClick();
            return btn;
        }

        private static Button CreatePresetChip(string text, bool selected, bool enabled)
        {
            IBrush bg = selected
                ? new FrameBrush(ActiveRowColor, MyraSkin.TextHighlight, false)
                : new FrameBrush(MyraSkin.ListRowColor, SubtleBorder, false);
            return new Button
            {
                Content = new Label
                {
                    Text = text,
                    Font = TextManager.GetFont(MyraSkin.FontSizeCaption),
                    TextColor = !enabled ? MyraSkin.TextDisabled : selected ? MyraSkin.TextHighlight : MyraSkin.TextPrimary,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                },
                Padding = new Thickness(10, 4, 10, 4),
                Height = 28,
                Enabled = enabled,
                Background = bg,
                FocusedBackground = bg,
                OverBackground = new FrameBrush(MyraSkin.ListRowOverColor, SubtleBorder, false),
                PressedBackground = new FrameBrush(ActiveRowColor, MyraSkin.TextHighlight, false)
            };
        }

        private void RefreshFooter()
        {
            bool inDeal = this.IsClauseInDeal(this.selectedType);
            bool canConfirm = this.CanConfirmCurrent();
            this.removeButton.Visible = inDeal;
            this.confirmButton.Enabled = canConfirm;
            this.confirmLabel.Text = inDeal ? "更新条款" : "加入条款";
            this.confirmLabel.TextColor = canConfirm ? MyraSkin.TextPrimary : MyraSkin.TextSecondary;

            var failed = this.GetConditions(this.selectedType).FirstOrDefault(c => !c.Satisfied);
            if (failed != null)
            {
                this.footerStatusLabel.Text = "※ " + failed.Text;
                this.footerStatusLabel.TextColor = MyraSkin.TextWarning;
            }
            else if (!this.HasValidSelection(this.selectedType))
            {
                this.footerStatusLabel.Text = "请先在上方设置数额或勾选至少一项。";
                this.footerStatusLabel.TextColor = MyraSkin.TextSecondary;
            }
            else
            {
                this.footerStatusLabel.Text = inDeal ? "点击「更新条款」应用改动，或点「移除条款」撤回。" : "满足签订条件，点击「加入条款」写入谈判议案。";
                this.footerStatusLabel.TextColor = MyraSkin.TextFriendly;
            }
        }

        private bool CanConfirmCurrent()
        {
            return this.GetConditions(this.selectedType).All(c => c.Satisfied) && this.HasValidSelection(this.selectedType);
        }

        private bool HasValidSelection(DiplomacyClauseType type)
        {
            return type switch
            {
                DiplomacyClauseType.GiveFund or DiplomacyClauseType.GiveFood
                    or DiplomacyClauseType.RequestFund or DiplomacyClauseType.RequestFood => this.tempAmount > 0,
                DiplomacyClauseType.GiveTribute or DiplomacyClauseType.RequestTribute => this.tempMonthly > 0 && this.tempDuration > 0,
                DiplomacyClauseType.GiveArchitectures or DiplomacyClauseType.RequestArchitectures => this.tempArchitectures.Count > 0,
                DiplomacyClauseType.GiveCaptives or DiplomacyClauseType.RequestCaptives => this.tempCaptives.Count > 0,
                DiplomacyClauseType.GiveTreasures or DiplomacyClauseType.RequestTreasures => this.tempTreasures.Count > 0,
                DiplomacyClauseType.GiveHostage or DiplomacyClauseType.RequestHostage => this.tempHostage != null && this.tempDuration > 0,
                DiplomacyClauseType.JointCampaign or DiplomacyClauseType.RequestReinforce => this.tempTargetFaction != null,
                DiplomacyClauseType.Marriage => !this.tempUseSpecificMarriage
                    || (this.tempSourceSpouse != null && this.tempTargetSpouse != null
                        && DiplomacyTreatyHelper.CanMarryDiplomatically(this.tempSourceSpouse, this.deal.Source, this.tempTargetSpouse, this.deal.Target, out _)),
                DiplomacyClauseType.Truce => this.tempDuration > this.relation.Truce,
                DiplomacyClauseType.NonAggression => this.tempDuration > this.relation.NonAggressionMonths,
                DiplomacyClauseType.Alliance => this.tempDuration > (this.relation.IsAlliance ? this.relation.AllianceMonths : 0),
                DiplomacyClauseType.MilitaryPassage => this.tempDuration > this.relation.MilitaryPassageMonths,
                DiplomacyClauseType.Trade => this.tempDuration > (this.relation.IsTrading ? this.relation.TradeMonths : 0),
                DiplomacyClauseType.SourceVassal or DiplomacyClauseType.TargetVassal => this.tempDuration > 0,
                _ => false
            };
        }

        private bool IsClauseInDeal(DiplomacyClauseType type)
        {
            return type switch
            {
                DiplomacyClauseType.GiveFund => this.deal.GiveFund > 0,
                DiplomacyClauseType.GiveFood => this.deal.GiveFood > 0,
                DiplomacyClauseType.GiveArchitectures => this.deal.GiveArchitectures.Count > 0,
                DiplomacyClauseType.GiveTribute => this.deal.HasGiveTribute,
                DiplomacyClauseType.GiveCaptives => this.deal.GiveCaptives.Count > 0,
                DiplomacyClauseType.GiveTreasures => this.deal.GiveTreasures.Count > 0,
                DiplomacyClauseType.GiveHostage => this.deal.GiveHostagePerson != null,
                DiplomacyClauseType.SourceVassal => this.deal.SourceBecomesVassal,

                DiplomacyClauseType.RequestFund => this.deal.RequestFund > 0,
                DiplomacyClauseType.RequestFood => this.deal.RequestFood > 0,
                DiplomacyClauseType.RequestArchitectures => this.deal.RequestArchitectures.Count > 0,
                DiplomacyClauseType.RequestTribute => this.deal.HasRequestTribute,
                DiplomacyClauseType.RequestCaptives => this.deal.RequestCaptives.Count > 0,
                DiplomacyClauseType.RequestTreasures => this.deal.RequestTreasures.Count > 0,
                DiplomacyClauseType.RequestHostage => this.deal.RequestHostagePerson != null,
                DiplomacyClauseType.TargetVassal => this.deal.TargetBecomesVassal,
                DiplomacyClauseType.RequestReinforce => this.deal.RequestReinforceTarget != null,

                DiplomacyClauseType.Truce => this.deal.TruceDays > 0,
                DiplomacyClauseType.NonAggression => this.deal.NonAggressionMonths > 0,
                DiplomacyClauseType.Alliance => this.deal.AllianceMonths > 0,
                DiplomacyClauseType.MilitaryPassage => this.deal.MilitaryPassageMonths > 0,
                DiplomacyClauseType.JointCampaign => this.deal.JointCampaignTarget != null,
                DiplomacyClauseType.Trade => this.deal.TradeMonths > 0,
                DiplomacyClauseType.Marriage => this.deal.Marriage,
                _ => false
            };
        }

        private void LoadTempFromDeal(DiplomacyClauseType type)
        {
            this.tempAmount = 0;
            this.tempDuration = 12;
            this.tempMonthly = 5000;
            this.tempArchitectures.Clear();
            this.tempCaptives.Clear();
            this.tempTreasures.Clear();
            this.tempHostage = null;
            this.tempTargetFaction = null;
            this.tempUseSpecificMarriage = false;
            this.tempSourceSpouse = null;
            this.tempTargetSpouse = null;

            switch (type)
            {
                case DiplomacyClauseType.GiveFund:
                    this.tempAmount = this.deal.GiveFund > 0 ? this.deal.GiveFund : Math.Min(10000, this.deal.SourceArchitecture?.Fund ?? 0);
                    break;
                case DiplomacyClauseType.GiveFood:
                    this.tempAmount = this.deal.GiveFood > 0 ? this.deal.GiveFood : Math.Min(100000, this.deal.SourceArchitecture?.Food ?? 0);
                    break;
                case DiplomacyClauseType.RequestFund:
                    this.tempAmount = this.deal.RequestFund > 0 ? this.deal.RequestFund : Math.Min(10000, this.deal.Target.Capital?.Fund ?? 0);
                    break;
                case DiplomacyClauseType.RequestFood:
                    this.tempAmount = this.deal.RequestFood > 0 ? this.deal.RequestFood : Math.Min(100000, this.deal.Target.Capital?.Food ?? 0);
                    break;
                case DiplomacyClauseType.GiveTribute:
                    this.tempMonthly = this.deal.HasGiveTribute ? this.deal.GiveTributeFund : 5000;
                    this.tempDuration = this.deal.HasGiveTribute ? this.deal.GiveTributeMonths : 12;
                    break;
                case DiplomacyClauseType.RequestTribute:
                    this.tempMonthly = this.deal.HasRequestTribute ? this.deal.RequestTributeFund : 5000;
                    this.tempDuration = this.deal.HasRequestTribute ? this.deal.RequestTributeMonths : 12;
                    break;
                case DiplomacyClauseType.GiveArchitectures:
                    this.tempArchitectures = new HashSet<Architecture>(this.deal.GiveArchitectures);
                    break;
                case DiplomacyClauseType.RequestArchitectures:
                    this.tempArchitectures = new HashSet<Architecture>(this.deal.RequestArchitectures);
                    break;
                case DiplomacyClauseType.GiveCaptives:
                    this.tempCaptives = new HashSet<Captive>(this.deal.GiveCaptives);
                    break;
                case DiplomacyClauseType.RequestCaptives:
                    this.tempCaptives = new HashSet<Captive>(this.deal.RequestCaptives);
                    break;
                case DiplomacyClauseType.GiveTreasures:
                    this.tempTreasures = new HashSet<Treasure>(this.deal.GiveTreasures);
                    break;
                case DiplomacyClauseType.RequestTreasures:
                    this.tempTreasures = new HashSet<Treasure>(this.deal.RequestTreasures);
                    break;
                case DiplomacyClauseType.GiveHostage:
                    this.tempHostage = this.deal.GiveHostagePerson ?? DiplomacyTreatyHelper.GetEligibleHostageCandidates(this.deal.Source).FirstOrDefault();
                    this.tempDuration = this.deal.HostageMonths > 0 ? this.deal.HostageMonths : 12;
                    break;
                case DiplomacyClauseType.RequestHostage:
                    this.tempHostage = this.deal.RequestHostagePerson ?? DiplomacyTreatyHelper.GetEligibleHostageCandidates(this.deal.Target).FirstOrDefault();
                    this.tempDuration = this.deal.HostageMonths > 0 ? this.deal.HostageMonths : 12;
                    break;
                case DiplomacyClauseType.JointCampaign:
                    this.tempTargetFaction = this.deal.JointCampaignTarget ?? DiplomacyTreatyHelper.GetJointCampaignTargets(this.deal.Source, this.deal.Target).FirstOrDefault();
                    break;
                case DiplomacyClauseType.RequestReinforce:
                    this.tempTargetFaction = this.deal.RequestReinforceTarget ?? DiplomacyTreatyHelper.GetReinforceTargets(this.deal.Source, this.deal.Target).FirstOrDefault();
                    break;
                case DiplomacyClauseType.Truce:
                    this.tempDuration = this.deal.TruceDays > 0 ? this.deal.TruceDays : DiplomacyDeal.TruceOptions.FirstOrDefault(d => d > this.relation.Truce);
                    if (this.tempDuration == 0) this.tempDuration = 360;
                    break;
                case DiplomacyClauseType.NonAggression:
                    this.tempDuration = this.deal.NonAggressionMonths > 0 ? this.deal.NonAggressionMonths : DiplomacyDeal.NonAggressionOptions.FirstOrDefault(m => m > this.relation.NonAggressionMonths);
                    if (this.tempDuration == 0) this.tempDuration = 12;
                    break;
                case DiplomacyClauseType.Alliance:
                    int minCur = this.relation.IsAlliance ? this.relation.AllianceMonths : 0;
                    this.tempDuration = this.deal.AllianceMonths > 0 ? this.deal.AllianceMonths : DiplomacyDeal.AllianceMonthOptions.FirstOrDefault(m => m > minCur && m >= 12);
                    if (this.tempDuration == 0) this.tempDuration = DiplomacyDeal.AllianceMonthOptions.FirstOrDefault(m => m > minCur);
                    if (this.tempDuration == 0) this.tempDuration = 24;
                    break;
                case DiplomacyClauseType.MilitaryPassage:
                    this.tempDuration = this.deal.MilitaryPassageMonths > 0 ? this.deal.MilitaryPassageMonths : DiplomacyDeal.PassageMonthOptions.FirstOrDefault(m => m > this.relation.MilitaryPassageMonths);
                    if (this.tempDuration == 0) this.tempDuration = 12;
                    break;
                case DiplomacyClauseType.Trade:
                    int curTrade = this.relation.IsTrading ? this.relation.TradeMonths : 0;
                    this.tempDuration = this.deal.TradeMonths > 0 ? this.deal.TradeMonths : DiplomacyDeal.TradeOptions.FirstOrDefault(m => m > curTrade && m >= 12);
                    if (this.tempDuration == 0) this.tempDuration = DiplomacyDeal.TradeOptions.FirstOrDefault(m => m > curTrade);
                    if (this.tempDuration == 0) this.tempDuration = 12;
                    break;
                case DiplomacyClauseType.Marriage:
                    if (this.deal.SourceMarriagePerson != null && this.deal.TargetMarriagePerson != null
                        && DiplomacyTreatyHelper.CanMarryDiplomatically(this.deal.SourceMarriagePerson, this.deal.Source, this.deal.TargetMarriagePerson, this.deal.Target, out _))
                    {
                        this.tempUseSpecificMarriage = true;
                        this.tempSourceSpouse = this.deal.SourceMarriagePerson;
                        this.tempTargetSpouse = this.deal.TargetMarriagePerson;
                    }
                    else
                    {
                        this.tempUseSpecificMarriage = false;
                        this.tempSourceSpouse = null;
                        this.tempTargetSpouse = null;
                    }
                    break;
                case DiplomacyClauseType.SourceVassal:
                case DiplomacyClauseType.TargetVassal:
                    this.tempDuration = this.deal.VassalMonths > 0 ? this.deal.VassalMonths : DiplomacyDeal.DefaultVassalMonths;
                    break;
            }
        }

        private void ApplyTempToDeal(DiplomacyClauseType type)
        {
            switch (type)
            {
                case DiplomacyClauseType.GiveFund: this.deal.GiveFund = this.tempAmount; break;
                case DiplomacyClauseType.GiveFood: this.deal.GiveFood = this.tempAmount; break;
                case DiplomacyClauseType.RequestFund: this.deal.RequestFund = this.tempAmount; break;
                case DiplomacyClauseType.RequestFood: this.deal.RequestFood = this.tempAmount; break;
                case DiplomacyClauseType.GiveTribute:
                    this.deal.GiveTributeFund = this.tempMonthly;
                    this.deal.GiveTributeMonths = this.tempDuration;
                    this.deal.RequestTributeFund = 0;
                    this.deal.RequestTributeMonths = 0;
                    break;
                case DiplomacyClauseType.RequestTribute:
                    this.deal.RequestTributeFund = this.tempMonthly;
                    this.deal.RequestTributeMonths = this.tempDuration;
                    this.deal.GiveTributeFund = 0;
                    this.deal.GiveTributeMonths = 0;
                    break;
                case DiplomacyClauseType.GiveArchitectures:
                    this.deal.GiveArchitectures = this.tempArchitectures.ToList();
                    break;
                case DiplomacyClauseType.RequestArchitectures:
                    this.deal.RequestArchitectures = this.tempArchitectures.ToList();
                    break;
                case DiplomacyClauseType.GiveCaptives:
                    this.deal.GiveCaptives = this.tempCaptives.ToList();
                    break;
                case DiplomacyClauseType.RequestCaptives:
                    this.deal.RequestCaptives = this.tempCaptives.ToList();
                    break;
                case DiplomacyClauseType.GiveTreasures:
                    this.deal.GiveTreasures = this.tempTreasures.ToList();
                    break;
                case DiplomacyClauseType.RequestTreasures:
                    this.deal.RequestTreasures = this.tempTreasures.ToList();
                    break;
                case DiplomacyClauseType.GiveHostage:
                    this.deal.GiveHostagePerson = this.tempHostage;
                    this.deal.RequestHostagePerson = null;
                    this.deal.HostageMonths = this.tempDuration;
                    break;
                case DiplomacyClauseType.RequestHostage:
                    this.deal.RequestHostagePerson = this.tempHostage;
                    this.deal.GiveHostagePerson = null;
                    this.deal.HostageMonths = this.tempDuration;
                    break;
                case DiplomacyClauseType.JointCampaign:
                    this.deal.JointCampaignTarget = this.tempTargetFaction;
                    break;
                case DiplomacyClauseType.RequestReinforce:
                    this.deal.RequestReinforceTarget = this.tempTargetFaction;
                    break;
                case DiplomacyClauseType.Truce:
                    this.deal.TruceDays = this.tempDuration;
                    break;
                case DiplomacyClauseType.NonAggression:
                    this.deal.NonAggressionMonths = this.tempDuration;
                    break;
                case DiplomacyClauseType.Alliance:
                    this.deal.AllianceMonths = this.tempDuration;
                    // 同盟已包含互不侵犯与军事通行，自动清理重复条目
                    this.deal.NonAggressionMonths = 0;
                    this.deal.MilitaryPassageMonths = 0;
                    break;
                case DiplomacyClauseType.MilitaryPassage:
                    this.deal.MilitaryPassageMonths = this.tempDuration;
                    break;
                case DiplomacyClauseType.Trade:
                    this.deal.TradeMonths = this.tempDuration;
                    break;
                case DiplomacyClauseType.Marriage:
                    this.deal.Marriage = true;
                    this.deal.PaidMarriageFee = 0;
                    this.deal.SourceMarriagePerson = this.tempUseSpecificMarriage ? this.tempSourceSpouse : null;
                    this.deal.TargetMarriagePerson = this.tempUseSpecificMarriage ? this.tempTargetSpouse : null;
                    break;
                case DiplomacyClauseType.SourceVassal:
                    this.deal.SourceBecomesVassal = true;
                    this.deal.TargetBecomesVassal = false;
                    this.deal.VassalMonths = this.tempDuration;
                    break;
                case DiplomacyClauseType.TargetVassal:
                    this.deal.TargetBecomesVassal = true;
                    this.deal.SourceBecomesVassal = false;
                    this.deal.VassalMonths = this.tempDuration;
                    break;
            }
        }

        private void ClearClauseFromDeal(DiplomacyClauseType type)
        {
            switch (type)
            {
                case DiplomacyClauseType.GiveFund: this.deal.GiveFund = 0; break;
                case DiplomacyClauseType.GiveFood: this.deal.GiveFood = 0; break;
                case DiplomacyClauseType.RequestFund: this.deal.RequestFund = 0; break;
                case DiplomacyClauseType.RequestFood: this.deal.RequestFood = 0; break;
                case DiplomacyClauseType.GiveTribute:
                    this.deal.GiveTributeFund = 0;
                    this.deal.GiveTributeMonths = 0;
                    break;
                case DiplomacyClauseType.RequestTribute:
                    this.deal.RequestTributeFund = 0;
                    this.deal.RequestTributeMonths = 0;
                    break;
                case DiplomacyClauseType.GiveArchitectures: this.deal.GiveArchitectures.Clear(); break;
                case DiplomacyClauseType.RequestArchitectures: this.deal.RequestArchitectures.Clear(); break;
                case DiplomacyClauseType.GiveCaptives: this.deal.GiveCaptives.Clear(); break;
                case DiplomacyClauseType.RequestCaptives: this.deal.RequestCaptives.Clear(); break;
                case DiplomacyClauseType.GiveTreasures: this.deal.GiveTreasures.Clear(); break;
                case DiplomacyClauseType.RequestTreasures: this.deal.RequestTreasures.Clear(); break;
                case DiplomacyClauseType.GiveHostage: this.deal.GiveHostagePerson = null; break;
                case DiplomacyClauseType.RequestHostage: this.deal.RequestHostagePerson = null; break;
                case DiplomacyClauseType.JointCampaign: this.deal.JointCampaignTarget = null; break;
                case DiplomacyClauseType.RequestReinforce: this.deal.RequestReinforceTarget = null; break;
                case DiplomacyClauseType.Truce: this.deal.TruceDays = 0; break;
                case DiplomacyClauseType.NonAggression: this.deal.NonAggressionMonths = 0; break;
                case DiplomacyClauseType.Alliance: this.deal.AllianceMonths = 0; break;
                case DiplomacyClauseType.MilitaryPassage: this.deal.MilitaryPassageMonths = 0; break;
                case DiplomacyClauseType.Trade: this.deal.TradeMonths = 0; break;
                case DiplomacyClauseType.Marriage:
                    this.deal.Marriage = false;
                    this.deal.PaidMarriageFee = 0;
                    this.deal.SourceMarriagePerson = null;
                    this.deal.TargetMarriagePerson = null;
                    break;
                case DiplomacyClauseType.SourceVassal: this.deal.SourceBecomesVassal = false; break;
                case DiplomacyClauseType.TargetVassal: this.deal.TargetBecomesVassal = false; break;
            }
        }

        private string GetDescription(DiplomacyClauseType type)
        {
            return type switch
            {
                DiplomacyClauseType.Truce => "暂息干戈，约期之内互不动兵；休战期间交情亦会渐渐缓和。",
                DiplomacyClauseType.NonAggression => "立约互不相犯，各守疆界、不擅兴兵，久而久之邦交自会日渐深厚。",
                DiplomacyClauseType.Alliance => "歃血结盟，共御外敌：盟期内互通军情、互允借道、临战相援，通商往来亦更有厚利；盟满自然解约，亦可提前续盟。",
                DiplomacyClauseType.MilitaryPassage => "彼此假道而行，准许对方军马粮道经境通行，沿途商旅亦可借道往来；约期之内互不相犯。",
                DiplomacyClauseType.JointCampaign => "与对方相约一年之内共举义兵，合击同一强敌；议定之后同仇敌忾，对方亦会整军进讨。",
                DiplomacyClauseType.RequestReinforce => "致书请对方出兵牵制犯境之敌，以解我方燃眉之急；若早有盟约，对方仓廪宽裕时更会急运军粮驰援。",
                DiplomacyClauseType.Trade => "互通有无、开市贸易，凭各自土产物资往来兴商，按月为国库添增商税，亦可渐渐增进邦交。",
                DiplomacyClauseType.GiveTribute => "约期之内每月初遣人自都城奉上岁币，以长久厚礼示好，换取息兵修好或共结盟约。",
                DiplomacyClauseType.RequestTribute => "令对方约期之内按月向我方都城献纳岁币，以充军资，或作败军之偿。",
                DiplomacyClauseType.Marriage => "结秦晋之好，缔三年姻亲之谊：既可厚增邦交、拉近君主情分，日后议盟叙事亦更易相从。若定具体婚配，女方须远嫁男方帐下（归君主则入后宫，归臣将则为佳偶）；求娶须备重聘，嫁女和亲则无须另备聘金。",
                DiplomacyClauseType.GiveFund => "自本城府库拨出一笔金帛馈赠对方，礼轻情重，若无别求，最能博得对方欢心、厚增交情。",
                DiplomacyClauseType.GiveFood => "自本城仓廪拨出一批军粮相赠，若对方正值缺粮之时，更似雪中送炭。",
                DiplomacyClauseType.RequestFund => "致书向对方都城求借金帛；若素来交厚、我方又值拮据，对方或肯解囊相助。",
                DiplomacyClauseType.RequestFood => "向对方都城求取军粮，议定之后便依程运抵本城仓廪。",
                DiplomacyClauseType.GiveArchitectures => "将与对方接壤的边城割让予彼（城中将吏、军马与钱粮会先撤回我方都城）。若是孤悬危城，对方多半不愿接手。",
                DiplomacyClauseType.RequestArchitectures => "索求对方与我接壤的边城。寸土尺地乃立国之本，单凭金帛粮秣极难换得，多须以城易城，或趁其势危逼其割地求和。",
                DiplomacyClauseType.GiveCaptives => "将我方所擒对方将士礼送归国，既显宽仁大度，亦足见修好之诚意。",
                DiplomacyClauseType.RequestCaptives => "向对方赎回我方被俘将士，可佐以金粮、互换俘虏或借和议一并商定。",
                DiplomacyClauseType.GiveTreasures => "将主公所藏珍宝赠予对方君主，稀世奇珍最能打动人心。",
                DiplomacyClauseType.RequestTreasures => "向对方君主求取所藏珍宝，此等器物彼多爱若性命，非厚礼诚意难以动之。",
                DiplomacyClauseType.GiveHostage => "遣我方一员臣将赴对方都城为质：留质期间不得出阵，却最能取信于彼、令邦交日深；倘若我方半途背约，质子必为彼所拘！",
                DiplomacyClauseType.RequestHostage => "令对方遣一员臣将入质我方都城，以为盟信之凭，使彼不敢轻动刀兵。",
                DiplomacyClauseType.SourceVassal => "我方向对方俯首称臣、奉为宗主：约期内两不相犯且可借道，我方按月献纳都城库藏一成为岁贡，以弱事强、暂图休养生息。",
                DiplomacyClauseType.TargetVassal => "令对方俯首称臣、纳为藩属：此后对方按月入贡，更令我方威望日隆。唯大势所趋或兵临城下之际，诸侯方肯屈膝。",
                _ => ""
            };
        }

        private List<ConditionItem> GetConditions(DiplomacyClauseType type)
        {
            var list = new List<ConditionItem>();
            switch (type)
            {
                case DiplomacyClauseType.Truce:
                    list.Add(new ConditionItem(this.relation.Truce < 720,
                        this.relation.Truce > 0 ? $"新停战期须长于当前剩余（现余 {this.relation.Truce} 天）" : "双方当前未处于最长停战期"));
                    break;

                case DiplomacyClauseType.NonAggression:
                    list.Add(new ConditionItem(!this.relation.IsAlliance && this.deal.AllianceMonths == 0, "双方尚未缔结军事同盟"));
                    list.Add(new ConditionItem(this.relation.Relation >= -100, $"双方关系达到 -100 及以上（当前 {this.relation.Relation}）"));
                    if (this.relation.IsNonAggression)
                    {
                        list.Add(new ConditionItem(this.relation.NonAggressionMonths < 24, $"续约期限须长于现存（余 {this.relation.NonAggressionMonths} 月）"));
                    }
                    break;

                case DiplomacyClauseType.Alliance:
                    list.Add(new ConditionItem(this.relation.AllianceCooldown == 0,
                        this.relation.AllianceCooldown == 0 ? "未处于背盟冷却期" : $"背盟冷却尚余 {this.relation.AllianceCooldown} 个月"));
                    int reqRel = DiplomacyEvaluator.GetRequiredAllianceRelation(this.relation, this.deal.Marriage);
                    if (!this.relation.IsAlliance)
                    {
                        list.Add(new ConditionItem(this.relation.Relation >= reqRel,
                            $"双方关系达到 {reqRel} 以上（当前 {this.relation.Relation}；联姻后降至 {DiplomacyEvaluator.AllyRelationWithMarriage}）"));
                    }
                    else
                    {
                        list.Add(new ConditionItem(this.relation.AllianceMonths < 36, $"续约盟期须长于当前剩余（现余 {this.relation.AllianceMonths} 月）"));
                    }
                    break;

                case DiplomacyClauseType.MilitaryPassage:
                    list.Add(new ConditionItem(!this.relation.IsAlliance && this.deal.AllianceMonths == 0, "双方未结军事同盟（同盟自带借道）"));
                    list.Add(new ConditionItem(this.relation.Relation >= 0 || this.relation.IsNonAggression || this.deal.NonAggressionMonths > 0,
                        $"双方关系达到中立（≥0）或签有互不侵犯（当前 {this.relation.Relation}）"));
                    if (this.relation.IsMilitaryPassage)
                    {
                        list.Add(new ConditionItem(this.relation.MilitaryPassageMonths < 24, $"续约期限须长于现存（余 {this.relation.MilitaryPassageMonths} 月）"));
                    }
                    break;

                case DiplomacyClauseType.JointCampaign:
                    list.Add(new ConditionItem(DiplomacyTreatyHelper.GetJointCampaignTargets(this.deal.Source, this.deal.Target).Count > 0,
                        "存在双方均未结盟的第三方势力可供讨伐"));
                    break;

                case DiplomacyClauseType.RequestReinforce:
                    list.Add(new ConditionItem(this.relation.IsAlliance || this.deal.AllianceMonths > 0 || this.relation.Relation >= 30,
                        $"双方须为同盟或关系达到 30 以上（当前 {this.relation.Relation}）"));
                    list.Add(new ConditionItem(DiplomacyTreatyHelper.GetReinforceTargets(this.deal.Source, this.deal.Target).Count > 0,
                        "当前存在正在进攻或敌对接壤的第三方敌军"));
                    break;

                case DiplomacyClauseType.Trade:
                    list.Add(new ConditionItem(this.relation.Relation >= 0 || this.relation.IsAlliance || this.deal.AllianceMonths > 0,
                        $"双方关系达到中立及以上（当前 {this.relation.Relation}）"));
                    bool allied = this.relation.IsAlliance || this.deal.AllianceMonths > 0;
                    ResourceTradeHelper.GetTradePairSummary(this.deal.Source, this.deal.Target, allied, out var exports, out var imports, out _, out var route);
                    list.Add(new ConditionItem(route.IsReachable,
                        route.IsReachable ? $"商路畅通（{ResourceTradeHelper.FormatRouteTag(route)}）" : ResourceTradeHelper.FormatRouteTag(route)));
                    list.Add(new ConditionItem(exports.Count + imports.Count > 0, "双方拥有可互补交易的地域物产"));
                    if (!this.relation.IsTrading)
                    {
                        int sU = ResourceTradeHelper.GetActiveTradePactCount(this.deal.Source);
                        int sM = ResourceTradeHelper.GetMaxTradePacts(this.deal.Source);
                        int tU = ResourceTradeHelper.GetActiveTradePactCount(this.deal.Target);
                        int tM = ResourceTradeHelper.GetMaxTradePacts(this.deal.Target);
                        list.Add(new ConditionItem(sU < sM && tU < tM, $"双方均未达通商上限（我方 {sU}/{sM}，对方 {tU}/{tM}）"));
                    }
                    else
                    {
                        list.Add(new ConditionItem(this.relation.TradeMonths < 24, $"续约期限须长于现存（余 {this.relation.TradeMonths} 月）"));
                    }
                    break;

                case DiplomacyClauseType.Marriage:
                {
                    list.Add(new ConditionItem(!this.relation.HasMarriage,
                        this.relation.HasMarriage ? $"已在姻亲期内（尚余 {this.relation.MarriageMonths} 个月）" : "当前未结姻亲"));
                    list.Add(new ConditionItem(this.relation.Relation >= 20, $"交情须达 20 以上（当前 {this.relation.Relation}）"));

                    int avail = Math.Max(0, (this.deal.SourceArchitecture?.Fund ?? 0) - this.deal.GiveFund);
                    if (this.selectedType != DiplomacyClauseType.Marriage)
                    {
                        int royalFee = DiplomacyTreatyHelper.GetMarriageBetrothalFee(this.deal.Source, null, this.deal.Target, null);
                        bool canMarryOutFree = DiplomacyTreatyHelper.GetEligibleMarriagePersons(this.deal.Source, this.deal.Target).Any(p => p.Sex);
                        list.Add(new ConditionItem(avail >= royalFee || canMarryOutFree,
                            canMarryOutFree ? "可择嫁女和亲（免备聘礼）或行宗室联姻" : $"本城可用资金须足备礼金 {royalFee:N0}（当前余 {avail:N0}）"));
                        break;
                    }

                    int marriageFee = this.GetTempMarriageFee();
                    if (marriageFee > 0)
                    {
                        list.Add(new ConditionItem(avail >= marriageFee,
                            $"本城可用资金须足备礼金 {marriageFee:N0}（当前余 {avail:N0}）"));
                    }
                    else if (this.tempUseSpecificMarriage && this.tempSourceSpouse != null && this.tempSourceSpouse.Sex)
                    {
                        list.Add(new ConditionItem(true, "嫁女和亲无须另备聘金"));
                    }
                    if (this.tempUseSpecificMarriage)
                    {
                        string pairReason = null;
                        bool pairOk = this.tempSourceSpouse != null && this.tempTargetSpouse != null
                            && DiplomacyTreatyHelper.CanMarryDiplomatically(
                                this.tempSourceSpouse, this.deal.Source, this.tempTargetSpouse, this.deal.Target, out pairReason);
                        if (!pairOk)
                        {
                            list.Add(new ConditionItem(false, pairReason ?? "请择定合礼适龄的男女婚配人选"));
                        }
                        else
                        {
                            bool isEnvoy = this.deal.Envoys != null && this.deal.Envoys.Contains(this.tempSourceSpouse);
                            list.Add(new ConditionItem(!isEnvoy,
                                isEnvoy ? $"{this.tempSourceSpouse.Name}正奉命出使，不便兼作婚配当事人" : "已择定合礼适龄的婚配人选"));
                        }
                    }
                    break;
                }

                case DiplomacyClauseType.GiveFund:
                {
                    int reserved = this.deal.GetMarriageBetrothalFee();
                    int availFund = Math.Max(0, (this.deal.SourceArchitecture?.Fund ?? 0) - reserved);
                    list.Add(new ConditionItem(availFund > 0, reserved > 0 ? $"发起城扣除联姻礼金({reserved:N0})后仍有可用资金" : "发起城拥有可用资金"));
                    break;
                }
                case DiplomacyClauseType.GiveFood:
                    list.Add(new ConditionItem((this.deal.SourceArchitecture?.Food ?? 0) > 0, "发起城拥有可用粮草"));
                    break;
                case DiplomacyClauseType.RequestFund:
                    list.Add(new ConditionItem((this.deal.Target.Capital?.Fund ?? 0) > 0, "对方都城拥有资金"));
                    break;
                case DiplomacyClauseType.RequestFood:
                    list.Add(new ConditionItem((this.deal.Target.Capital?.Food ?? 0) > 0, "对方都城拥有粮草"));
                    break;
                case DiplomacyClauseType.GiveArchitectures:
                    list.Add(new ConditionItem(this.deal.GetGivableArchitectures().Count > 0, "存在与对方接壤的非都城、非发起城池"));
                    break;
                case DiplomacyClauseType.RequestArchitectures:
                    list.Add(new ConditionItem(this.deal.GetRequestableArchitectures().Count > 0, "对方存在与我方接壤的非都城城池"));
                    break;
                case DiplomacyClauseType.GiveCaptives:
                    list.Add(new ConditionItem(DiplomacyTreatyHelper.GetCaptivesHeldBy(this.deal.Source, this.deal.Target).Count > 0, "我方关押有对方的俘虏"));
                    break;
                case DiplomacyClauseType.RequestCaptives:
                    list.Add(new ConditionItem(DiplomacyTreatyHelper.GetCaptivesHeldBy(this.deal.Target, this.deal.Source).Count > 0, "对方关押有我方的俘虏"));
                    break;
                case DiplomacyClauseType.GiveTreasures:
                    list.Add(new ConditionItem(DiplomacyTreatyHelper.GetTradableTreasures(this.deal.Source).Count > 0, "我方君主持有可赠予的名宝"));
                    break;
                case DiplomacyClauseType.RequestTreasures:
                    list.Add(new ConditionItem(DiplomacyTreatyHelper.GetTradableTreasures(this.deal.Target).Count > 0, "对方君主持有可索取的名宝"));
                    break;
                case DiplomacyClauseType.GiveHostage:
                    list.Add(new ConditionItem(!this.relation.HasHostage, "双方当前未有质子在约"));
                    list.Add(new ConditionItem(DiplomacyTreatyHelper.GetEligibleHostageCandidates(this.deal.Source).Count > 0, "我方存在可遣为质的在任非君主武将"));
                    break;
                case DiplomacyClauseType.RequestHostage:
                    list.Add(new ConditionItem(!this.relation.HasHostage, "双方当前未有质子在约"));
                    list.Add(new ConditionItem(DiplomacyTreatyHelper.GetEligibleHostageCandidates(this.deal.Target).Count > 0, "对方存在可入质的在任非君主武将"));
                    break;
                case DiplomacyClauseType.SourceVassal:
                case DiplomacyClauseType.TargetVassal:
                    list.Add(new ConditionItem(!this.relation.HasVassal, "双方当前尚未确立藩属关系"));
                    break;
            }
            return list;
        }

        private class ClauseEntry
        {
            public readonly string Category;
            public readonly DiplomacyClauseType Type;
            public readonly string Name;

            public ClauseEntry(string category, DiplomacyClauseType type, string name)
            {
                this.Category = category;
                this.Type = type;
                this.Name = name;
            }
        }

        private class ConditionItem
        {
            public readonly bool Satisfied;
            public readonly string Text;

            public ConditionItem(bool satisfied, string text)
            {
                this.Satisfied = satisfied;
                this.Text = text;
            }
        }

        private class SimpleTrackBrush : IBrush
        {
            private readonly Color trackColor;
            private readonly Color fillColor;
            private readonly Func<float> getRatio;

            public SimpleTrackBrush(Color trackColor, Color fillColor, Func<float> getRatio)
            {
                this.trackColor = trackColor;
                this.fillColor = fillColor;
                this.getRatio = getRatio;
            }

            public void Draw(RenderContext context, Rectangle dest, Color color)
            {
                var track = new Rectangle(dest.X, dest.Y + (dest.Height - 4) / 2, dest.Width, 4);
                context.FillRectangle(track, this.trackColor);
                int filled = (int)(track.Width * MathHelper.Clamp(this.getRatio(), 0f, 1f));
                if (filled > 0)
                {
                    context.FillRectangle(new Rectangle(track.X, track.Y, filled, track.Height), this.fillColor);
                }
            }
        }
    }
}
