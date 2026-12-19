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
                    string summary = ResourceTradeHelper.FormatTradeSummary(this.deal.Source, this.deal.Target, allied);
                    int srcUsed = ResourceTradeHelper.GetActiveTradePactCount(this.deal.Source);
                    int srcMax = ResourceTradeHelper.GetMaxTradePacts(this.deal.Source);
                    this.detailContent.Widgets.Add(CreateInfoBox(
                        $"我方通商席位：{srcUsed}/{srcMax}\n{summary}",
                        MyraSkin.TextFriendly));
                    break;

                case DiplomacyClauseType.GiveFund:
                    this.AddAmountConfig("资金数额", this.deal.SourceArchitecture?.Fund ?? 0, FundStep, this.deal.SourceArchitecture?.Name + "现有资金");
                    break;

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

        private void AddRadioOptions(string title, (int Value, string Label)[] options, int current, Action<int> onPick, Func<int, bool> isOptionEnabled = null)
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
                var label = CreateLabel(text + (enabled ? "" : "（短于现存期限）"), 16,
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
                $"{payer}都城每月初自动支付 {this.tempMonthly:N0} 资金，累计总额 {total:N0}。若资金枯竭无力缴纳，将视作违约断贡并受损信誉。",
                MyraSkin.TextSecondary));
        }

        private void AddArchitectureChecklist(bool giving)
        {
            List<Architecture> candidates = giving ? this.deal.GetGivableArchitectures() : this.deal.GetRequestableArchitectures();
            this.detailContent.Widgets.Add(CreateLabel(giving ? "选择割让的接壤城池（可多选）" : "选择索要的接壤城池（可多选）", MyraSkin.FontSizeBody, MyraSkin.TextTitle));
            if (candidates.Count == 0)
            {
                this.detailContent.Widgets.Add(CreateLabel(giving ? "没有可割让的接壤城池（都城与发起城不可割让）。" : "对方没有与我方接壤的非都城城池。", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary));
                return;
            }
            foreach (var arch in candidates)
            {
                bool on = this.tempArchitectures.Contains(arch);
                int val = giving
                    ? (int)DiplomacyEvaluator.GetReceivedArchitectureValue(arch, this.deal.Target)
                    : DiplomacyEvaluator.GetArchitectureValue(arch);
                string sub = $"规模{arch.JianzhuGuimo}  人口{arch.Population:N0}" + (arch.IsImportant ? "  [重镇]" : "") + $"  估值{val:N0}";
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
            this.detailContent.Widgets.Add(CreateLabel(giving ? "选择释放的对方俘虏（可多选）" : "选择赎还的我方俘虏（可多选）", MyraSkin.FontSizeBody, MyraSkin.TextTitle));
            if (candidates.Count == 0)
            {
                this.detailContent.Widgets.Add(CreateLabel(giving ? "我方目前未关押该势力的俘虏。" : "对方目前未关押我方的俘虏。", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary));
                return;
            }
            foreach (var c in candidates)
            {
                bool on = this.tempCaptives.Contains(c);
                Person p = c.CaptivePerson;
                string sub = $"武{p.Strength} 统{p.Command} 智{p.Intelligence} 政{p.Politics}  功绩{p.Merit:N0}";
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
            this.detailContent.Widgets.Add(CreateLabel(giving ? "选择君主名宝赠予对方（可多选）" : "选择索取对方君主的名宝（可多选）", MyraSkin.FontSizeBody, MyraSkin.TextTitle));
            if (candidates.Count == 0)
            {
                this.detailContent.Widgets.Add(CreateLabel(giving ? "我方君主目前没有可赠予的名宝。" : "对方君主目前没有持有可索取的名宝。", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary));
                return;
            }
            foreach (var t in candidates)
            {
                bool on = this.tempTreasures.Contains(t);
                string sub = $"价值 {t.Worth}  （外交折算约 {(int)DiplomacyEvaluator.GetTreasureValue(t):N0} 资金）";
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
            this.detailContent.Widgets.Add(CreateLabel(giving ? "选择派往对方为质的武将（单选）" : "选择要求对方入质的武将（单选）", MyraSkin.FontSizeBody, MyraSkin.TextTitle));
            if (candidates.Count == 0)
            {
                this.detailContent.Widgets.Add(CreateLabel("没有符合条件的在任武将可作为质子。", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary));
                return;
            }
            foreach (var p in candidates)
            {
                bool on = this.tempHostage == p;
                string tag = p.ID == owner.PrinceID ? "[储君] " : "";
                string sub = $"{tag}功绩{p.Merit:N0}  政{p.Politics}  信誉折算约 {(int)DiplomacyEvaluator.GetHostageValue(p, this.tempDuration, owner):N0}";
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

        private void AddMarriageConfig()
        {
            var srcCandidates = DiplomacyTreatyHelper.GetEligibleMarriagePersons(this.deal.Source).Take(8).ToList();
            var dstCandidates = DiplomacyTreatyHelper.GetEligibleMarriagePersons(this.deal.Target).Take(8).ToList();
            bool canPickPair = srcCandidates.Count > 0 && dstCandidates.Count > 0;

            this.AddRadioOptions("联姻方式", new[]
            {
                (0, "宗室联姻（两家宗室互通婚好，不占具体武将配偶位）"),
                (1, canPickPair ? "指定人物联姻（双方未婚适龄人物正式结为配偶）" : "指定人物联姻（双方暂无合适未婚人物）")
            }, this.tempUseSpecificMarriage ? 1 : 0, v =>
            {
                this.tempUseSpecificMarriage = v == 1;
                if (this.tempUseSpecificMarriage)
                {
                    this.tempSourceSpouse ??= srcCandidates.FirstOrDefault();
                    this.tempTargetSpouse ??= dstCandidates.FirstOrDefault();
                }
                this.RebuildDetail();
            }, v => v == 0 || canPickPair);

            if (this.tempUseSpecificMarriage && canPickPair)
            {
                this.detailContent.Widgets.Add(CreateLabel("我方联姻人物", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary));
                foreach (var p in srcCandidates)
                {
                    Person captured = p;
                    this.detailContent.Widgets.Add(this.CreateSelectableRow(p.Name, $"{(p.Sex ? "女" : "男")}  {p.Age}岁  功绩{p.Merit:N0}", this.tempSourceSpouse == p, false, () =>
                    {
                        this.tempSourceSpouse = captured;
                        this.RebuildDetail();
                    }));
                }
                this.detailContent.Widgets.Add(CreateLabel("对方联姻人物", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary));
                foreach (var p in dstCandidates)
                {
                    Person captured = p;
                    this.detailContent.Widgets.Add(this.CreateSelectableRow(p.Name, $"{(p.Sex ? "女" : "男")}  {p.Age}岁  功绩{p.Merit:N0}", this.tempTargetSpouse == p, false, () =>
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
                DiplomacyClauseType.Marriage => !this.tempUseSpecificMarriage || (this.tempSourceSpouse != null && this.tempTargetSpouse != null),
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
                    this.tempUseSpecificMarriage = this.deal.SourceMarriagePerson != null && this.deal.TargetMarriagePerson != null;
                    this.tempSourceSpouse = this.deal.SourceMarriagePerson;
                    this.tempTargetSpouse = this.deal.TargetMarriagePerson;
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
                DiplomacyClauseType.Truce => "双方停止军事敌对行为，在约定期限内不得相互进攻。停战期间每月双方关系小幅回暖。",
                DiplomacyClauseType.NonAggression => "双方约定在期限内互不侵犯、不得擅启战端，每月关系稳步提升。适合专注他线作战时稳固侧翼。",
                DiplomacyClauseType.Alliance => "主动缔结时效性军事同盟：期间互不进攻、共享视野与战时协同夹击、允许借道通行、通商红利+25%。盟期届满将和平解除，亦可提前续约。",
                DiplomacyClauseType.MilitaryPassage => "双方允许彼此军队与补给线安全借道通行，并打通沿途商路过境。通行期间双方互不进攻。",
                DiplomacyClauseType.JointCampaign => "约定于十二个月内联手讨伐指定的第三方敌对势力，双方与该目标关系骤降，盟友 AI 将优先调兵出征该敌。",
                DiplomacyClauseType.RequestReinforce => "请求对方出兵牵制正在压迫我方的敌对势力，缓解前线压力；若双方为同盟，对方还会酌情急运援粮相助。",
                DiplomacyClauseType.Trade => "缔结地域物产通商协定：双方互补的地域物产每月为都城带来商税资金红利并温和升温关系（纯资金收益，无物产出口方仅收微薄市税，不解锁兵种与科技）。",
                DiplomacyClauseType.GiveTribute => "我方承诺在约定期限内每月初自动从都城拨付固定资金予对方，以细水长流之贡换取停战、同盟或缓和局势。",
                DiplomacyClauseType.RequestTribute => "要求对方在约定期限内每月初向我方都城缴纳固定资金作为岁贡或战败赔款。",
                DiplomacyClauseType.Marriage => "仿三国孙刘联姻之故事，两家缔结三十六个月姻亲纽带：立即大幅提升关系与君主好感、每月升温，且后续外交获大幅情面加成并降低结盟门槛。",
                DiplomacyClauseType.GiveFund => "从本城府库赠予对方一笔资金；纯赠钱粮无索求时对方必欣然接受，并显著提升双方关系。",
                DiplomacyClauseType.GiveFood => "从本城粮仓赠予对方一笔军粮，对方缺粮时估值更高。",
                DiplomacyClauseType.RequestFund => "向对方都城索要资金；若双方交情深厚且我方紧缺，对方可能慷慨接济。",
                DiplomacyClauseType.RequestFood => "向对方都城索要军粮，谈成后按两地路程运抵本城。",
                DiplomacyClauseType.GiveArchitectures => "将与对方接壤的非都城城池割让予对方（城中武将、编队与钱粮会先撤回我方都城）。注意：危城对方视作负担。",
                DiplomacyClauseType.RequestArchitectures => "要求对方割让与我方接壤的非都城城池。钱粮最多抵城池价值两成半，须以城易城或趁战局危急逼其割地求和。",
                DiplomacyClauseType.GiveCaptives => "释放我方关押的对方俘虏归返其都城，作为重要谈判筹码或示好之举。",
                DiplomacyClauseType.RequestCaptives => "要求对方释放关押的我方被俘武将归国，可搭配钱粮、俘虏互换或停战协议一并议定。",
                DiplomacyClauseType.GiveTreasures => "将我方君主所持名宝赠予对方君主，珍稀名宝在谈判中价值极高。",
                DiplomacyClauseType.RequestTreasures => "向对方君主索取其所持名宝，对方极为珍视，须以丰厚筹码相换。",
                DiplomacyClauseType.GiveHostage => "遣我方一名非君主武将赴对方为质：留质期间无法出征，但可换取极高信任筹码并每月升温关系。若我方期间背约，质子将被扣押为俘！",
                DiplomacyClauseType.RequestHostage => "要求对方遣一名重臣入质我方，以担保其不敢轻启战端并巩固双方信任。",
                DiplomacyClauseType.SourceVassal => "我方向对方称臣归附：期间双方互不进攻且可借道，我方每月初缴纳都城资金一成（封顶一万）作岁贡，以弱事强谋求休养生息。",
                DiplomacyClauseType.TargetVassal => "迫使对方称臣纳为我方藩属：对方每月向我方纳贡并持续为我方增添声望。唯实力悬殊或兵临城下时对方方肯低头。",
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
                    list.Add(new ConditionItem(!this.relation.HasMarriage,
                        this.relation.HasMarriage ? $"双方已在姻亲期内（余 {this.relation.MarriageMonths} 月）" : "双方当前未处于联姻期"));
                    list.Add(new ConditionItem(this.relation.Relation >= 20, $"双方关系达到 20 以上（当前 {this.relation.Relation}）"));
                    break;

                case DiplomacyClauseType.GiveFund:
                    list.Add(new ConditionItem((this.deal.SourceArchitecture?.Fund ?? 0) > 0, "发起城拥有可用资金"));
                    break;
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
