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
using PersonDetailPlugin;
using System;
using System.Collections.Generic;
using System.Linq;
using static GameManager.MyraWidgets;

namespace WorldOfTheThreeKingdoms.GameScreens
{
    /// <summary>
    /// 势力封官授爵弹窗：
    /// 左侧以君主本人当前职位为最上级节点，向下展开当前有权授予的下属官职/爵位阶梯（可切换预览未解锁高阶）；
    /// 右侧采用建筑详情同款的独立竖向分条详情栏，清晰罗列任职条件与官爵效果；
    /// 点击占位卡片弹出全势力选人与免除子弹窗；另设「在任一览」集中管理全势力所有在任官爵。
    /// </summary>
    internal class OfficialAppointmentDialog
    {
        private const int DialogPadding = 28;
        private const int DialogPaddingTop = 7;
        private const int ContentWidth = 924;
        private const int DialogWidth = ContentWidth + 2 * DialogPadding;
        private const int TitleRowHeight = 34;
        private const int TabBarHeight = 34;
        private const int SectionGap = 8;
        private const int ColumnGap = 12;
        private const int ScrollBarWidth = 18;

        // 左阶梯树 + 右竖向详情栏（对齐建筑详情设施页）
        private const int LeftTreeWidth = 636;
        private const int RightDetailWidth = ContentWidth - LeftTreeWidth - ColumnGap; // 276
        private const int DetailPadding = 12;
        private const int DetailActionBarHeight = 42;

        // 左侧阶梯路线图尺寸
        private const int MonarchCardHeight = 76;
        private const int MonarchTreeGap = 0;
        private const int SpineWidth = 90;
        private const int ConnectorWidth = 18;
        private const int CardsPerRow = 3;
        private const int SeatCardWidth = 162;
        private const int SeatCardHeight = 64;
        private const int SeatGapX = 7;
        private const int SeatGapY = 7;
        private const int TierGapY = 12;
        private const int TierPadY = 12;
        private const int AvatarBoxSize = 42;
        private const int DragThreshold = 6;

        // 选人子弹窗尺寸（4列竖向半身像卡片）
        private const int PickerWidth = 720;
        private const int PickerCardCols = 4;
        private const int PickerCardGapX = 8;
        private const int PickerCardGapY = 10;

        // 界面展示条件时过滤的通用底层条件（不为在野、不为势力君主、不可习得/生成/出生标记）
        private static readonly HashSet<int> HiddenConditionKindIds = new HashSet<int> { 801, 803, 900, 901, 902 };

        private static readonly Color StripFillColor = new Color(20, 30, 38);
        private static readonly Color SubStripFillColor = new Color(15, 24, 31);
        private static readonly Color CardIdleFill = new Color(24, 36, 44);
        private static readonly Color CardHoverFill = new Color(34, 52, 64);
        private static readonly Color CardSelectedFill = new Color(22, 54, 74);
        private static readonly Color CardBlockedFill = new Color(20, 26, 32);
        private static readonly Color CardBlockedHoverFill = new Color(30, 38, 46);
        private static readonly Color TreeLineColor = new Color(82, 106, 118);
        private static readonly Color SoftDividerColor = new Color(58, 76, 86, 150);
        private static readonly Color DetailDividerColor = new Color(76, 98, 112, 175);
        private static readonly Color BadgeOverlayColor = new Color(14, 22, 28, 225);

        private static readonly (int KindId, string Name)[] HierarchyTabs =
        {
            (Title.MilitaryOfficialKindId, "武官"),
            (Title.CivilOfficialKindId, "文官"),
            (Title.PeerageKindId, "爵位"),
            (Title.FemaleOfficialKindId, "女官")
        };

        private const int IncumbentTabIndex = 4;
        private const int IncumbentFilterAll = -1;
        private const int IncumbentFilterOfficial = -2; // 武官 + 文官（同阶实职共用编制）

        private readonly Faction faction;
        private readonly int dialogHeight;
        private readonly int bodyHeight;
        private readonly List<ScrollViewer> dragViewers = new List<ScrollViewer>();

        private int activeTabIndex;
        private int incumbentKindFilter = IncumbentFilterAll;
        private bool incumbentManualOnly;
        private int? incumbentLevelFilter;
        private bool showLockedTiers;
        private Title selectedTitle;
        private List<Person> cachedMembers = new List<Person>();
        private Dictionary<int, SeatState> seatStates = new Dictionary<int, SeatState>();
        private Dictionary<int, List<Title>> titlesByKind = new Dictionary<int, List<Title>>();
        private readonly Dictionary<int, SeatCardVisual> seatCardVisuals = new Dictionary<int, SeatCardVisual>();

        private sealed class SeatCardVisual
        {
            public Button Button;
            public Label NameLabel;
            public SeatState State;
        }

        private Panel mask;
        private Widget root;
        private MyraPopover popover;
        private Panel tabBarContainer;
        private Panel contentContainer;
        private VerticalStackPanel rightDetailContent;
        private ScrollViewer rightDetailViewer;
        private Panel rightDetailActions;
        private ScrollViewer activeTreeViewer;
        private ScrollViewer dragViewer;
        private int? dragLastY;
        private int dragDistance;

        private bool CanOperate =>
            this.faction != null
            && this.faction == Session.Current.Scenario.CurrentPlayer
            && Session.Current.Scenario.IsPlayerControlling();

        private OfficialAppointmentDialog(Faction faction)
        {
            this.faction = faction;
            Point size = MyraUI.LayoutSize;
            this.dialogHeight = MathHelper.Clamp(size.Y - 56, 560, 648);
            this.bodyHeight = this.dialogHeight - DialogPaddingTop - DialogPadding - TitleRowHeight - TabBarHeight - 2 * SectionGap;
        }

        public static void Show(Faction faction)
        {
            if (faction == null)
            {
                return;
            }
            var dialog = new OfficialAppointmentDialog(faction);
            Session.MainGame.mainGameScreen.PushUndoneWork(new UndoneWorkItem(UndoneWorkKind.SubDialog, DialogKind.InfoList));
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
                Session.MainGame?.mainGameScreen?.SyncNotifiedAppointableTitles();
            });
        }

        #region 势力官爵数据与资格校验（供界面与信息栏提示共用）

        internal sealed class SeatState
        {
            public Title Title;
            public bool Unlocked;
            public string LockShortReason;
            public string LockFullReason;
            public List<Person> Holders = new List<Person>();
            public List<Person> Candidates = new List<Person>();
            public int SeatLimit;
            public int TierUsed;
            public int TierQuota;
            public bool TierQuotaFull;
            public bool SeatFull;
            public bool MapLimitFull;

            public bool CanAppointNow =>
                this.Unlocked && !this.SeatFull && !this.TierQuotaFull && !this.MapLimitFull && this.Candidates.Count > 0;
        }

        internal static List<Person> GetFactionMembers(Faction faction)
        {
            var result = new List<Person>();
            if (faction == null) return result;
            var seen = new HashSet<int>();
            foreach (Person p in faction.Persons)
            {
                if (p == null || !p.Alive || p.IsDiplomaticHostage || p.Status == PersonStatus.Captive)
                {
                    continue;
                }
                if (seen.Add(p.ID))
                {
                    result.Add(p);
                }
            }
            return result;
        }

        internal static List<Title> GetAppointableManualTitlesWithCandidates(Faction faction)
        {
            var result = new List<Title>();
            if (faction == null || Session.Current?.Scenario?.GameCommonData == null)
            {
                return result;
            }
            var members = GetFactionMembers(faction);
            if (members.Count == 0)
            {
                return result;
            }

            foreach (Title title in Session.Current.Scenario.GameCommonData.AllTitles.Values)
            {
                if (title == null || !title.ManualAward || title.HasUnresolvedLearnCondition)
                {
                    continue;
                }
                SeatState state = EvaluateSeat(faction, title, members);
                if (state.CanAppointNow)
                {
                    result.Add(title);
                }
            }
            result.Sort((a, b) =>
            {
                int lvCmp = b.Level.CompareTo(a.Level);
                if (lvCmp != 0) return lvCmp;
                int kindCmp = a.KindId.CompareTo(b.KindId);
                return kindCmp != 0 ? kindCmp : a.ID.CompareTo(b.ID);
            });
            return result;
        }

        private static SeatState EvaluateSeat(Faction faction, Title title, List<Person> members)
        {
            var state = new SeatState
            {
                Title = title,
                SeatLimit = title.FactionLimit
            };

            for (int i = 0; i < members.Count; i++)
            {
                Person p = members[i];
                if (p.RealTitles.Contains(title))
                {
                    state.Holders.Add(p);
                }
            }
            state.Holders.Sort((a, b) => b.OfficerMerit.CompareTo(a.OfficerMerit));

            var (unlocked, shortReason, fullReason) = CheckFactionUnlock(faction, title);
            state.Unlocked = unlocked;
            state.LockShortReason = shortReason;
            state.LockFullReason = fullReason;

            var (tierUsed, tierQuota) = GetTierQuota(faction, title.KindId, title.Level);
            state.TierUsed = tierUsed;
            state.TierQuota = tierQuota;
            state.TierQuotaFull = tierQuota > 0 && tierQuota < int.MaxValue && tierUsed >= tierQuota;
            state.SeatFull = title.FactionLimit > 0 && state.Holders.Count >= title.FactionLimit;

            if (!state.SeatFull && title.MapLimit > 0 && title.MapLimit < 999 && Session.Current?.Scenario?.AllPersons != null)
            {
                int globalCount = 0;
                foreach (Person p in Session.Current.Scenario.AllPersons.Values)
                {
                    if ((p.Alive || p.Available) && p.RealTitles.Contains(title))
                    {
                        if (++globalCount >= title.MapLimit)
                        {
                            state.MapLimitFull = true;
                            break;
                        }
                    }
                }
            }

            if (!state.Unlocked || state.SeatFull || state.MapLimitFull)
            {
                return state;
            }

            for (int i = 0; i < members.Count; i++)
            {
                Person p = members[i];
                if (p == faction.Leader) continue;
                if (p.NvGuan && !title.IsFemaleOfficial) continue;
                if (p.RealTitles.Contains(title)) continue;
                if (p.HasHigherLevelTitle(title)) continue;
                if (title.CanLearn(p, true))
                {
                    state.Candidates.Add(p);
                }
            }

            state.Candidates.Sort((a, b) =>
            {
                int meritCmp = b.OfficerMerit.CompareTo(a.OfficerMerit);
                if (meritCmp != 0) return meritCmp;
                return b.Merit.CompareTo(a.Merit);
            });
            return state;
        }

        private static bool IsTierUnlockedByMonarchRank(Faction faction, int kindId, int level, List<Title> tierTitles)
        {
            if (faction == null) return false;
            if (kindId == Title.MilitaryOfficialKindId || kindId == Title.CivilOfficialKindId)
            {
                return level <= Title.GetMaxOfficialLevelForFaction(faction);
            }
            if (kindId == Title.PeerageKindId)
            {
                return level <= Title.GetMaxPeerageLevelForFaction(faction);
            }
            if (kindId == Title.FemaleOfficialKindId)
            {
                return tierTitles.Any(t => CheckFactionUnlock(faction, t).Unlocked);
            }
            return true;
        }

        private static (bool Unlocked, string ShortReason, string FullReason) CheckFactionUnlock(Faction faction, Title title)
        {
            if (faction == null)
            {
                return (false, "无势力", "无所属势力");
            }
            if (title.IsOfficialPost && title.Level > Title.GetMaxOfficialLevelForFaction(faction))
            {
                string rankName = GetOfficialRankName(title.RequiredFactionOfficialRank);
                return (false, ShortRankLabel(rankName), $"君主官爵需达「{rankName}」（当前：{GetOfficialRankName(faction.guanjue)}）");
            }
            if (title.IsPeerage && title.Level > Title.GetMaxPeerageLevelForFaction(faction))
            {
                string rankName = GetOfficialRankName(title.RequiredFactionOfficialRank);
                string extra = title.SupportsEmperorProxyPeerage ? "（或拥立天子且达「大司马」）" : "";
                return (false, ShortRankLabel(rankName), $"君主官爵需达「{rankName}」{extra}（当前：{GetOfficialRankName(faction.guanjue)}）");
            }
            if (title.FactionConditions != null && title.FactionConditions.Count > 0)
            {
                foreach (Condition cond in title.FactionConditions)
                {
                    if (cond != null && !cond.CheckCondition(faction))
                    {
                        return (false, ShortConditionName(cond.Name), cond.Name);
                    }
                }
            }
            return (true, null, null);
        }

        private static (int Used, int Quota) GetTierQuota(Faction faction, int kindId, int level)
        {
            if (faction == null) return (0, 0);
            if (kindId == Title.MilitaryOfficialKindId || kindId == Title.CivilOfficialKindId)
            {
                return (Title.CountFactionOfficialAtLevel(faction, level), Title.GetFactionOfficialLevelQuota(faction, level));
            }
            if (kindId == Title.PeerageKindId)
            {
                return (Title.CountFactionPeerageAtLevel(faction, level), Title.GetFactionPeerageLevelQuota(faction, level));
            }
            if (kindId == Title.FemaleOfficialKindId)
            {
                var all = Session.Current.Scenario.GameCommonData.AllTitles.Values
                    .Where(t => t != null && t.KindId == Title.FemaleOfficialKindId && t.ManualAward && t.Level == level)
                    .ToList();
                int quota = all.Sum(t => Math.Max(0, Math.Min(99, t.FactionLimit)));
                int used = 0;
                foreach (Person p in faction.Persons)
                {
                    if (p != null && p.Alive && p.RealTitles.Any(t => t != null && t.KindId == Title.FemaleOfficialKindId && t.Level == level))
                    {
                        used++;
                    }
                }
                return (used, quota);
            }
            return (0, 0);
        }

        private static string GetOfficialRankName(int rankId)
        {
            if (Session.Current?.Scenario?.GameCommonData?.AllOfficialTitleKinds != null
                && Session.Current.Scenario.GameCommonData.AllOfficialTitleKinds.TryGetValue(rankId, out var kind))
            {
                return kind.Name;
            }
            return rankId.ToString();
        }

        private static string GetMonarchHonorTitle(Faction faction)
        {
            Person leader = faction?.Leader;
            if (leader == null) return null;
            Title monarchTitle = leader.RealTitles
                .Where(t => t != null && t.KindId == 3)
                .OrderByDescending(t => t.Level)
                .FirstOrDefault();
            return monarchTitle?.Name;
        }

        private static string ShortRankLabel(string rankName)
        {
            if (rankName == "皇帝") return "需称帝";
            if (rankName == "王") return "需称王";
            return $"需「{rankName}」";
        }

        private static string ShortConditionName(string condName)
        {
            if (string.IsNullOrEmpty(condName)) return "条件未足";
            if (condName.StartsWith("势力拥有")) return "需拥" + condName.Substring(4);
            if (condName.StartsWith("势力官爵达到")) return ShortRankLabel(condName.Substring(6));
            return condName.Length <= 7 ? condName : condName.Substring(0, 6) + "…";
        }

        /// <summary>
        /// 构造逐条展示的任职条件（含君主门槛、势力条件与个人条件，过滤掉底层通用标记）
        /// </summary>
        private static List<KeyValuePair<string, bool?>> BuildConditionItems(Faction faction, Title title)
        {
            var items = new List<KeyValuePair<string, bool?>>();

            // 君主官爵已满足时不再冗长重复；未达标时不重复括号写当前官爵（左侧君主卡已有展示）
            if (title.RequiredFactionOfficialRank > 0)
            {
                bool ok = title.IsOfficialPost
                    ? title.Level <= Title.GetMaxOfficialLevelForFaction(faction)
                    : !title.IsPeerage || title.Level <= Title.GetMaxPeerageLevelForFaction(faction);
                if (!ok)
                {
                    string reqName = GetOfficialRankName(title.RequiredFactionOfficialRank);
                    string extra = title.SupportsEmperorProxyPeerage ? "（或挟天子且达大司马）" : "";
                    items.Add(new KeyValuePair<string, bool?>($"君主官爵需达「{reqName}」{extra}", false));
                }
            }

            if (title.FactionConditions != null)
            {
                foreach (Condition c in title.FactionConditions)
                {
                    if (c == null) continue;
                    bool met = c.CheckCondition(faction);
                    // 君主官爵类势力条件（3040）：已满足时跳过，避免重复；未满足且上面未展示时保留
                    if (c.Kind != null && c.Kind.ID == 3040)
                    {
                        if (met || title.RequiredFactionOfficialRank > 0) continue;
                    }
                    items.Add(new KeyValuePair<string, bool?>(c.Name, met));
                }
            }

            if (title.Conditions != null)
            {
                foreach (Condition c in title.Conditions)
                {
                    if (c == null || c.Kind == null) continue;
                    if (HiddenConditionKindIds.Contains(c.Kind.ID)) continue;
                    items.Add(new KeyValuePair<string, bool?>(c.Name, null));
                }
            }

            return items;
        }

        private static void AddBulletedConditions(VerticalStackPanel panel, List<KeyValuePair<string, bool?>> items, int width, bool includeHeader = true)
        {
            if (includeHeader)
            {
                Label head = CreateLabel("任职条件", MyraSkin.FontSizeCaption, MyraSkin.TextTitle);
                panel.Widgets.Add(head);
            }
            if (items.Count == 0)
            {
                panel.Widgets.Add(CreateLabel("· 无特殊限制", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary));
                return;
            }
            foreach (var item in items)
            {
                var row = new HorizontalStackPanel { Spacing = 4 };
                string markText;
                Color markColor;
                Color textColor;
                if (item.Value == true)
                {
                    markText = "√";
                    markColor = MyraSkin.TextFriendly;
                    textColor = MyraSkin.TextPrimary;
                }
                else if (item.Value == false)
                {
                    markText = "×";
                    markColor = MyraSkin.TextHostile;
                    textColor = MyraSkin.TextHostile;
                }
                else
                {
                    markText = "·";
                    markColor = MyraSkin.TextSecondary;
                    textColor = MyraSkin.TextPrimary;
                }
                Label mark = CreateLabel(markText, MyraSkin.FontSizeCaption, markColor);
                mark.Width = 12;
                mark.TextAlign = FontStashSharp.RichText.TextHorizontalAlignment.Center;
                row.Widgets.Add(mark);
                row.Widgets.Add(CreateWrappedLabel(item.Key, MyraSkin.FontSizeCaption, textColor, Math.Max(60, width - 16)));
                panel.Widgets.Add(row);
            }
        }

        private static void AddBulletedEffects(VerticalStackPanel panel, Title title, int width, bool includeHeader = true)
        {
            if (includeHeader)
            {
                Label head = CreateLabel("官爵效果", MyraSkin.FontSizeCaption, MyraSkin.TextTitle);
                panel.Widgets.Add(head);
            }
            List<InfluenceSection> sections = SplitInfluenceSections(title.Influences.Values);
            if (sections.Count == 0)
            {
                panel.Widgets.Add(CreateLabel("· 无特殊加成效果", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary));
                return;
            }

            bool grouped = sections.Any(x => x.Restriction != null);
            int indent = grouped ? 8 : 0;
            for (int i = 0; i < sections.Count; i++)
            {
                if (grouped)
                {
                    if (i > 0)
                    {
                        panel.Widgets.Add(CreateSpacer(4));
                    }
                    panel.Widgets.Add(CreateWrappedLabel(GetSectionTitle(sections[i]), MyraSkin.FontSizeMicro, CaptionColor, width));
                }
                foreach (Influence inf in sections[i].Effects)
                {
                    if (string.IsNullOrWhiteSpace(inf.Description)) continue;
                    var row = new HorizontalStackPanel { Spacing = 4 };
                    Label mark = CreateLabel("·", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary);
                    mark.Width = 12;
                    mark.TextAlign = FontStashSharp.RichText.TextHorizontalAlignment.Center;
                    row.Widgets.Add(mark);
                    string text = HighlightEffect(inf.Description, MyraSkin.TextPrimary);
                    row.Widgets.Add(CreateWrappedLabel(text, MyraSkin.FontSizeCaption, MyraSkin.TextPrimary, Math.Max(60, width - indent - 16)));
                    panel.Widgets.Add(Indent(row, indent));
                }
            }
        }

        #endregion

        #region 主界面构建与刷新

        private Widget Build()
        {
            this.mask = new Panel
            {
                Background = new SolidBrush(new Color(0, 0, 0, 150))
            };
            this.ReloadData();
            this.PickInitialTab();
            this.BuildShell();
            this.RefreshAll(preserveScroll: false);
            return this.mask;
        }

        private void ReloadData()
        {
            this.cachedMembers = GetFactionMembers(this.faction);
            this.seatStates.Clear();
            this.titlesByKind.Clear();

            var allTitles = Session.Current.Scenario.GameCommonData.AllTitles.Values;
            foreach (var (kindId, _) in HierarchyTabs)
            {
                var list = allTitles
                    .Where(t => t != null && t.KindId == kindId && t.ManualAward && !t.HasUnresolvedLearnCondition)
                    .OrderByDescending(t => t.Level)
                    .ThenBy(t => t.ID)
                    .ToList();
                this.titlesByKind[kindId] = list;
                foreach (Title t in list)
                {
                    this.seatStates[t.ID] = EvaluateSeat(this.faction, t, this.cachedMembers);
                }
            }
        }

        private void PickInitialTab()
        {
            // 优先停在有可授人选的页签，其次是有已解锁阶位的页签
            for (int i = 0; i < HierarchyTabs.Length; i++)
            {
                if (this.CountActionableSeats(HierarchyTabs[i].KindId) > 0)
                {
                    this.activeTabIndex = i;
                    return;
                }
            }
            for (int i = 0; i < HierarchyTabs.Length; i++)
            {
                if (this.HasAnyUnlockedTier(HierarchyTabs[i].KindId))
                {
                    this.activeTabIndex = i;
                    return;
                }
            }
            this.activeTabIndex = 0;
        }

        private bool HasAnyUnlockedTier(int kindId)
        {
            if (!this.titlesByKind.TryGetValue(kindId, out var list) || list.Count == 0) return false;
            return list
                .GroupBy(t => t.Level)
                .Any(g => IsTierUnlockedByMonarchRank(this.faction, kindId, g.Key, g.ToList()));
        }

        private int CountActionableSeats(int kindId)
        {
            if (!this.titlesByKind.TryGetValue(kindId, out var list)) return 0;
            int count = 0;
            for (int i = 0; i < list.Count; i++)
            {
                if (this.seatStates.TryGetValue(list[i].ID, out var state) && state.CanAppointNow)
                {
                    count++;
                }
            }
            return count;
        }

        private void BuildShell()
        {
            this.mask.Widgets.Clear();
            var dialog = new VerticalStackPanel
            {
                Width = DialogWidth,
                Height = this.dialogHeight,
                Spacing = SectionGap,
                Padding = new Thickness(DialogPadding, DialogPaddingTop, DialogPadding, DialogPadding),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Background = MyraSkin.PanelBackground
            };

            this.popover = new MyraPopover(this.mask, dialog)
            {
                PlaceBelow = true
            };

            dialog.Widgets.Add(this.BuildTitleRow());

            this.tabBarContainer = new Panel
            {
                Width = ContentWidth,
                Height = TabBarHeight
            };
            dialog.Widgets.Add(this.tabBarContainer);

            this.contentContainer = new Panel
            {
                Width = ContentWidth,
                Height = this.bodyHeight
            };
            dialog.Widgets.Add(this.contentContainer);

            this.mask.Widgets.Add(dialog);
            this.mask.Widgets.Add(this.popover.Widget);
        }

        private Widget BuildTitleRow()
        {
            var row = new Panel
            {
                Width = ContentWidth,
                Height = TitleRowHeight
            };
            Label title = CreateLabel("封官授爵", MyraSkin.FontSizeTitle, MyraSkin.TextTitle);
            title.HorizontalAlignment = HorizontalAlignment.Center;
            title.VerticalAlignment = VerticalAlignment.Center;
            row.Widgets.Add(title);

            Button close = CreateCloseButton(this.Close);
            close.VerticalAlignment = VerticalAlignment.Center;
            row.Widgets.Add(close);
            return row;
        }

        private void RefreshAll(bool preserveScroll)
        {
            Point savedScroll = preserveScroll && this.activeTreeViewer != null ? this.activeTreeViewer.ScrollPosition : Point.Zero;
            this.popover?.Hide();
            this.ReloadData();

            this.RefreshTabBar();
            this.RefreshBody(savedScroll);
        }

        private void RefreshTabBar()
        {
            this.tabBarContainer.Widgets.Clear();
            var bar = new Panel
            {
                Width = ContentWidth,
                Height = TabBarHeight
            };
            bar.Widgets.Add(new Panel
            {
                Width = ContentWidth,
                Height = 1,
                VerticalAlignment = VerticalAlignment.Bottom,
                Background = new SolidBrush(SoftDividerColor)
            });

            var row = new HorizontalStackPanel
            {
                Spacing = 6,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top
            };

            for (int i = 0; i < HierarchyTabs.Length; i++)
            {
                int idx = i;
                var (kindId, name) = HierarchyTabs[i];
                bool unlocked = this.HasAnyUnlockedTier(kindId);
                int actionable = this.CountActionableSeats(kindId);
                string badge = actionable > 0 ? $" ({actionable})" : "";
                Color badgeColor = actionable > 0 ? MyraSkin.TextFriendly : MyraSkin.TextSecondary;
                row.Widgets.Add(this.CreateTabButton(name, badge, badgeColor, this.activeTabIndex == idx, muted: !unlocked, () =>
                {
                    if (this.activeTabIndex != idx)
                    {
                        this.activeTabIndex = idx;
                        this.selectedTitle = null;
                        this.RefreshTabBar();
                        this.RefreshBody(Point.Zero);
                    }
                }));
            }

            int incumbentCount = this.GetAllRecallableAssignments(IncumbentFilterAll, manualOnly: false, levelFilter: null).Count;
            row.Widgets.Add(this.CreateTabButton("在任一览", $" ({incumbentCount})", MyraSkin.TextSecondary, this.activeTabIndex == IncumbentTabIndex, muted: false, () =>
            {
                if (this.activeTabIndex != IncumbentTabIndex)
                {
                    this.activeTabIndex = IncumbentTabIndex;
                    this.RefreshTabBar();
                    this.RefreshBody(Point.Zero);
                }
            }));

            bar.Widgets.Add(row);

            if (this.activeTabIndex < IncumbentTabIndex)
            {
                var toggleRow = new HorizontalStackPanel
                {
                    Spacing = 6,
                    VerticalAlignment = VerticalAlignment.Center
                };
                toggleRow.Widgets.Add(MyraSkin.CreateCheckBoxIcon(this.showLockedTiers));
                Label toggleLbl = CreateLabel("显示未解锁阶位", MyraSkin.FontSizeCaption, this.showLockedTiers ? MyraSkin.TextHighlight : MyraSkin.TextSecondary);
                toggleLbl.VerticalAlignment = VerticalAlignment.Center;
                toggleRow.Widgets.Add(toggleLbl);

                var toggleBtn = new Button
                {
                    Content = toggleRow,
                    Height = 28,
                    Padding = new Thickness(8, 0, 8, 0),
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center,
                    Background = Transparent,
                    FocusedBackground = Transparent,
                    OverBackground = new SolidBrush(new Color(44, 64, 76, 90)),
                    PressedBackground = new SolidBrush(new Color(44, 64, 76, 130))
                };
                toggleBtn.Click += (s, e) =>
                {
                    this.showLockedTiers = !this.showLockedTiers;
                    this.RefreshTabBar();
                    this.RefreshBody(Point.Zero);
                };
                bar.Widgets.Add(toggleBtn);
            }

            this.tabBarContainer.Widgets.Add(bar);
        }

        private Widget CreateTabButton(string label, string suffix, Color suffixColor, bool active, bool muted, Action onClick)
        {
            var stack = new HorizontalStackPanel
            {
                Spacing = 2,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            Color labelColor = active
                ? MyraSkin.TextHighlight
                : muted ? MyraSkin.TextDisabled : MyraSkin.TextSecondary;
            Label mainLbl = CreateLabel(label, MyraSkin.FontSizePrimary, labelColor);
            stack.Widgets.Add(mainLbl);
            if (!string.IsNullOrEmpty(suffix))
            {
                // 绿色可授角标在激活页签下也保持绿色，与“在任一览”的灰/金总数形成语义区分
                Color resolvedSuffixColor = suffixColor == MyraSkin.TextFriendly
                    ? MyraSkin.TextFriendly
                    : active ? MyraSkin.TextHighlight : suffixColor;
                Label sufLbl = CreateLabel(suffix, MyraSkin.FontSizeCaption, resolvedSuffixColor);
                sufLbl.VerticalAlignment = VerticalAlignment.Center;
                stack.Widgets.Add(sufLbl);
            }

            var content = new Panel
            {
                Height = TabBarHeight,
                Padding = new Thickness(14, 0, 14, 0)
            };
            content.Widgets.Add(stack);
            if (active)
            {
                content.Widgets.Add(new Panel
                {
                    Height = 2,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Background = new SolidBrush(MyraSkin.TextHighlight)
                });
            }

            var btn = new Button
            {
                Content = content,
                Height = TabBarHeight,
                Background = Transparent,
                FocusedBackground = Transparent,
                OverBackground = new SolidBrush(new Color(44, 64, 76, 90)),
                PressedBackground = new SolidBrush(new Color(44, 64, 76, 130))
            };
            btn.Click += (s, e) => onClick();
            return btn;
        }

        private void RefreshBody(Point savedScroll)
        {
            this.contentContainer.Widgets.Clear();
            this.dragViewers.Clear();
            this.seatCardVisuals.Clear();
            this.activeTreeViewer = null;
            this.rightDetailContent = null;
            this.rightDetailViewer = null;
            this.rightDetailActions = null;

            if (this.activeTabIndex == IncumbentTabIndex)
            {
                this.contentContainer.Widgets.Add(this.BuildIncumbentPage());
                return;
            }

            int kindId = HierarchyTabs[this.activeTabIndex].KindId;
            List<Title> allKindTitles = this.titlesByKind.TryGetValue(kindId, out var list) ? list : new List<Title>();

            var allTiers = allKindTitles
                .GroupBy(t => t.Level)
                .OrderByDescending(g => g.Key)
                .Select(g =>
                {
                    var items = g.OrderBy(x => x.ID).ToList();
                    bool unlocked = IsTierUnlockedByMonarchRank(this.faction, kindId, g.Key, items);
                    return (Level: g.Key, Titles: items, TierUnlocked: unlocked);
                })
                .ToList();

            var visibleTiers = this.showLockedTiers
                ? allTiers
                : allTiers.Where(x => x.TierUnlocked).ToList();

            var visibleTitleSet = new HashSet<Title>(visibleTiers.SelectMany(x => x.Titles));
            if (this.selectedTitle == null || !visibleTitleSet.Contains(this.selectedTitle))
            {
                this.selectedTitle = visibleTiers
                    .SelectMany(x => x.Titles)
                    .FirstOrDefault(t => this.seatStates.TryGetValue(t.ID, out var st) && st.CanAppointNow)
                    ?? visibleTiers.SelectMany(x => x.Titles).FirstOrDefault();
            }

            var split = new HorizontalStackPanel
            {
                Width = ContentWidth,
                Height = this.bodyHeight,
                Spacing = ColumnGap
            };

            split.Widgets.Add(this.BuildHierarchyCanvas(kindId, allTiers, visibleTiers, this.bodyHeight, savedScroll));
            split.Widgets.Add(this.BuildRightDetailPanel(kindId, allTiers));
            this.RefreshRightDetailPanel(kindId, allTiers);

            this.contentContainer.Widgets.Add(split);
        }

        #endregion

        #region 左侧：君主领衔的官制阶梯图

        private Widget BuildHierarchyCanvas(
            int kindId,
            List<(int Level, List<Title> Titles, bool TierUnlocked)> allTiers,
            List<(int Level, List<Title> Titles, bool TierUnlocked)> visibleTiers,
            int viewportHeight,
            Point initialScroll)
        {
            var leftStack = new VerticalStackPanel
            {
                Width = LeftTreeWidth,
                Height = viewportHeight,
                Spacing = MonarchTreeGap
            };

            // 1. 最上级：君主本人职位卡片固定于顶部，不随下属阶梯滚动
            int unlockedTierCount = allTiers.Count(x => x.TierUnlocked);
            int unlockedSeatCount = allTiers.Where(x => x.TierUnlocked).Sum(x => x.Titles.Count);
            leftStack.Widgets.Add(this.CreateMonarchRootCard(kindId, LeftTreeWidth, unlockedTierCount, unlockedSeatCount, allTiers.Count));

            int treeViewportHeight = viewportHeight - MonarchCardHeight - MonarchTreeGap;
            int canvasWidth = LeftTreeWidth - ScrollBarWidth;
            int cardsOriginX = 4 + SpineWidth + ConnectorWidth;
            int spineCenterX = 4 + SpineWidth / 2;

            int curY = TierPadY;
            var tierLayouts = new List<(int Level, List<Title> Titles, bool TierUnlocked, int TopY, int Height, int CenterY, int Rows)>();
            foreach (var tier in visibleTiers)
            {
                int rows = (tier.Titles.Count + CardsPerRow - 1) / CardsPerRow;
                int bandHeight = Math.Max(68, rows * SeatCardHeight + (rows - 1) * SeatGapY);
                int centerY = curY + bandHeight / 2;
                tierLayouts.Add((tier.Level, tier.Titles, tier.TierUnlocked, curY, bandHeight, centerY, rows));
                curY += bandHeight + TierGapY;
            }

            bool emptyVisible = visibleTiers.Count == 0;
            int emptyCardHeight = 176;
            int contentEndY = emptyVisible
                ? (TierPadY + 12 + emptyCardHeight + TierPadY)
                : (curY - TierGapY + TierPadY);
            int totalHeight = Math.Max(treeViewportHeight, contentEndY);

            var canvas = new Panel
            {
                Width = canvasWidth,
                Height = totalHeight,
                Background = new SolidBrush(SubStripFillColor)
            };

            // 2. 连线 + 下属官职阶梯（或尚未解锁时的引导卡）
            if (emptyVisible)
            {
                AddLine(canvas, spineCenterX - 1, 0, 3, 2, GoldDim);
                AddLine(canvas, spineCenterX, 0, 1, TierPadY + 12, GoldDim);
                Widget guideCard = this.CreateLockedGuideCard(kindId, allTiers, canvasWidth - 8);
                Place(canvas, guideCard, 4, TierPadY + 12);
            }
            else
            {
                int lastTierCenterY = tierLayouts[tierLayouts.Count - 1].CenterY;
                AddLine(canvas, spineCenterX, 0, 1, lastTierCenterY, TreeLineColor);
                AddLine(canvas, spineCenterX - 1, 0, 3, 2, GoldDim);

                foreach (var tl in tierLayouts)
                {
                    int badgeRightX = 4 + SpineWidth;
                    int branchMidX = badgeRightX + ConnectorWidth / 2;
                    AddLine(canvas, badgeRightX, tl.CenterY, branchMidX - badgeRightX, 1, TreeLineColor);

                    if (tl.Rows == 1)
                    {
                        int rowCenterY = tl.TopY + (tl.Height - SeatCardHeight) / 2 + SeatCardHeight / 2;
                        AddLine(canvas, branchMidX, rowCenterY, cardsOriginX - branchMidX, 1, TreeLineColor);
                    }
                    else
                    {
                        int firstRowY = tl.TopY + SeatCardHeight / 2;
                        int lastRowY = tl.TopY + (tl.Rows - 1) * (SeatCardHeight + SeatGapY) + SeatCardHeight / 2;
                        AddLine(canvas, branchMidX, firstRowY, 1, lastRowY - firstRowY + 1, TreeLineColor);
                        for (int r = 0; r < tl.Rows; r++)
                        {
                            int ry = tl.TopY + r * (SeatCardHeight + SeatGapY) + SeatCardHeight / 2;
                            AddLine(canvas, branchMidX, ry, cardsOriginX - branchMidX, 1, TreeLineColor);
                        }
                    }
                }

                // 绘制左侧品阶徽章 + 右侧 3 列官职占位卡片
                foreach (var tl in tierLayouts)
                {
                    int badgeHeight = tl.TierUnlocked ? 64 : 72;
                    Widget badge = this.CreateTierBadge(kindId, tl.Level, tl.Titles, tl.TierUnlocked, badgeHeight);
                    Place(canvas, badge, 4, tl.CenterY - badgeHeight / 2);

                    string tierLockReason = !tl.TierUnlocked
                        ? (this.seatStates[tl.Titles[0].ID].LockShortReason ?? "未解锁")
                        : null;
                    int startRowY = tl.Rows == 1 ? tl.TopY + (tl.Height - SeatCardHeight) / 2 : tl.TopY;
                    for (int i = 0; i < tl.Titles.Count; i++)
                    {
                        int r = i / CardsPerRow;
                        int c = i % CardsPerRow;
                        int x = cardsOriginX + c * (SeatCardWidth + SeatGapX);
                        int y = startRowY + r * (SeatCardHeight + SeatGapY);
                        Title title = tl.Titles[i];
                        SeatState state = this.seatStates[title.ID];
                        Place(canvas, this.CreateSeatCard(state, kindId, allTiers, tl.TierUnlocked, tierLockReason), x, y);
                    }
                }
            }

            this.activeTreeViewer = new ScrollViewer
            {
                Content = canvas,
                ShowHorizontalScrollBar = false,
                Width = LeftTreeWidth,
                Height = treeViewportHeight
            };
            if (initialScroll.Y > 0)
            {
                this.activeTreeViewer.ScrollPosition = initialScroll;
            }
            this.dragViewers.Add(this.activeTreeViewer);
            leftStack.Widgets.Add(this.activeTreeViewer);
            return leftStack;
        }

        private Widget CreateMonarchRootCard(int kindId, int width, int unlockedTiers, int unlockedSeats, int totalTiers)
        {
            Person leader = this.faction.Leader;
            string rankName = GetOfficialRankName(this.faction.guanjue);
            string honor = GetMonarchHonorTitle(this.faction);
            string tabName = HierarchyTabs.First(x => x.KindId == kindId).Name;

            var card = new Panel
            {
                Width = width,
                Height = MonarchCardHeight,
                Background = new FrameBrush(CardSelectedFill, GoldDim, false)
            };

            // 左侧金色尊贵标识条
            card.Widgets.Add(new Panel
            {
                Width = 4,
                Height = MonarchCardHeight,
                HorizontalAlignment = HorizontalAlignment.Left,
                Background = new SolidBrush(MyraSkin.TextHighlight)
            });

            var row = new HorizontalStackPanel
            {
                Spacing = 12,
                Left = 12,
                VerticalAlignment = VerticalAlignment.Center
            };

            if (leader != null)
            {
                var portraitBtn = new Button
                {
                    Width = 54,
                    Height = 54,
                    Content = new Image
                    {
                        Renderable = new DiplomacyDialog.PortraitImage(leader, PortraitSize.Small, 52, 52)
                    },
                    Background = new FrameBrush(SubStripFillColor, MyraSkin.TextHighlight, false),
                    OverBackground = new FrameBrush(CardHoverFill, MyraSkin.TextHighlight, false)
                };
                portraitBtn.Click += (s, e) =>
                {
                    if (this.dragDistance <= DragThreshold) PersonDetailDialog.Show(leader, false);
                };
                row.Widgets.Add(portraitBtn);
            }

            var textStack = new VerticalStackPanel
            {
                Spacing = 2,
                VerticalAlignment = VerticalAlignment.Center
            };

            var line1 = new HorizontalStackPanel { Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
            line1.Widgets.Add(CreateLabel($"{rankName} · {(leader != null ? leader.Name : this.faction.Name)}", MyraSkin.FontSizeLead, MyraSkin.TextHighlight));
            Widget monarchTag = CreateTag("君主", MyraSkin.TextTitle);
            monarchTag.HorizontalAlignment = HorizontalAlignment.Left;
            monarchTag.VerticalAlignment = VerticalAlignment.Center;
            line1.Widgets.Add(monarchTag);
            if (!string.IsNullOrEmpty(honor) && honor != rankName)
            {
                Widget honorTag = CreateTag(honor, MyraSkin.TextPrimary);
                honorTag.HorizontalAlignment = HorizontalAlignment.Left;
                honorTag.VerticalAlignment = VerticalAlignment.Center;
                line1.Widgets.Add(honorTag);
            }
            textStack.Widgets.Add(line1);

            textStack.Widgets.Add(CreateLabel(FormatMonarchAuthorityLine(this.faction), MyraSkin.FontSizeCaption, MyraSkin.TextPrimary));

            int totalSalary = 0;
            int totalOffices = 0;
            foreach (Person p in this.cachedMembers)
            {
                foreach (Title t in p.RealTitles)
                {
                    if (t != null && t.IsSalariedOffice)
                    {
                        totalSalary += t.FundForHolder;
                        totalOffices++;
                    }
                }
            }
            textStack.Widgets.Add(CreateLabel($"在任官爵 {totalOffices} 职（含低阶）· 月俸 {totalSalary:#,0} 金", MyraSkin.FontSizeMicro, MyraSkin.TextSecondary));

            row.Widgets.Add(textStack);
            card.Widgets.Add(row);

            // 右上角本页签授权状态徽章（显示官职种类数，避免与单官“席位”混淆）
            string badgeText = unlockedTiers > 0
                ? $"已启 {unlockedTiers}/{totalTiers} 阶 · {unlockedSeats} 职"
                : $"高阶{tabName}未开启";
            Color badgeColor = unlockedTiers > 0 ? MyraSkin.TextFriendly : MyraSkin.TextSecondary;
            var rightTag = new Panel
            {
                Padding = new Thickness(8, 2, 10, 2),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 8, 10, 0),
                Background = new SolidBrush(StripFillColor)
            };
            rightTag.Widgets.Add(CreateLabel(badgeText, MyraSkin.FontSizeMicro, badgeColor));
            card.Widgets.Add(rightTag);

            return card;
        }

        private Widget CreateLockedGuideCard(int kindId, List<(int Level, List<Title> Titles, bool TierUnlocked)> allTiers, int width)
        {
            string rankName = GetOfficialRankName(this.faction.guanjue);
            string tabName = HierarchyTabs.First(x => x.KindId == kindId).Name;

            var card = new VerticalStackPanel
            {
                Width = width,
                Spacing = 8,
                Padding = new Thickness(16, 14, 16, 14),
                Background = new FrameBrush(StripFillColor, SoftDividerColor, false)
            };

            card.Widgets.Add(CreateLabel($"当前「{rankName}」尚无可手动授予的高阶{tabName}", MyraSkin.FontSizeBody, MyraSkin.TextHighlight));

            int textW = width - 32;
            if (kindId == Title.MilitaryOfficialKindId || kindId == Title.CivilOfficialKindId)
            {
                int maxAuto = Title.GetMaxOfficialLevelForFaction(this.faction);
                int minManualLv = allTiers.Count > 0 ? allTiers.Min(x => x.Level) : 5;
                Title minTitle = allTiers.OrderBy(x => x.Level).FirstOrDefault().Titles?.FirstOrDefault();
                string unlockRank = minTitle != null ? GetOfficialRankName(minTitle.RequiredFactionOfficialRank) : "州牧";

                card.Widgets.Add(CreateWrappedLabel($"· 当前 1~{Math.Min(4, maxAuto)} 阶{tabName}会随部将功绩自动晋升，无需手动授予。", MyraSkin.FontSizeCaption, MyraSkin.TextPrimary, textW));
                card.Widgets.Add(CreateWrappedLabel($"· 君主官爵升至「{unlockRank}」后，将开启 {FormatTierName(minManualLv)}及更高{tabName}的手动授予。", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary, textW));
            }
            else if (kindId == Title.PeerageKindId)
            {
                card.Widgets.Add(CreateWrappedLabel("· 君主官爵升至「王」（或拥立天子且达「大司马」）后，开启分封列侯。", MyraSkin.FontSizeCaption, MyraSkin.TextPrimary, textW));
                card.Widgets.Add(CreateWrappedLabel("· 君主称帝后，可封万户侯、郡公及各州诸王。", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary, textW));
            }
            else
            {
                card.Widgets.Add(CreateWrappedLabel("· 当前 1~6 阶女官随条件自动晋升，无需手动授予。", MyraSkin.FontSizeCaption, MyraSkin.TextPrimary, textW));
                card.Widgets.Add(CreateWrappedLabel("· 君主升至「王」后可册封婕妤、美人等高阶女官，称帝后可册立皇后。", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary, textW));
            }

            if (allTiers.Count > 0)
            {
                var btnRow = new HorizontalStackPanel { Margin = new Thickness(0, 4, 0, 0) };
                Button previewBtn = MyraSkin.CreateButton($"预览全部高阶{tabName}", 164, out Label pLbl);
                pLbl.TextColor = MyraSkin.TextHighlight;
                previewBtn.Click += (s, e) =>
                {
                    this.showLockedTiers = true;
                    this.RefreshTabBar();
                    this.RefreshBody(Point.Zero);
                };
                btnRow.Widgets.Add(previewBtn);
                card.Widgets.Add(btnRow);
            }

            return card;
        }

        private Widget CreateTierBadge(int kindId, int level, List<Title> tierTitles, bool tierUnlocked, int height)
        {
            Title sample = tierTitles[0];
            var (used, quota) = GetTierQuota(this.faction, kindId, level);

            Color tierColor = tierUnlocked ? PersonDetailDialog.GetTitleColor(sample) : MyraSkin.TextDisabled;
            Color borderColor = tierUnlocked ? GoldDim : SoftDividerColor;
            Color fillColor = tierUnlocked ? CardIdleFill : CardBlockedFill;

            var inner = new VerticalStackPanel
            {
                Spacing = 2,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            Label lvLbl = CreateLabel(FormatTierName(level), MyraSkin.FontSizeBody, tierColor);
            lvLbl.HorizontalAlignment = HorizontalAlignment.Center;
            inner.Widgets.Add(lvLbl);

            // 仅在预览未解锁阶位时标注解锁门槛；已处于君主授权下的品阶不再显示冗长门槛字样
            if (!tierUnlocked)
            {
                string lockText = this.seatStates[sample.ID].LockShortReason ?? "未解锁";
                Label ulLbl = CreateLabel(lockText, MyraSkin.FontSizeMicro, MyraSkin.TextDisabled);
                ulLbl.HorizontalAlignment = HorizontalAlignment.Center;
                inner.Widgets.Add(ulLbl);
            }

            string quotaPrefix = (kindId == Title.MilitaryOfficialKindId || kindId == Title.CivilOfficialKindId)
                ? "实职"
                : kindId == Title.PeerageKindId ? "爵位" : "席位";
            Color quotaColor = !tierUnlocked
                ? MyraSkin.TextDisabled
                : (quota > 0 && used >= quota ? MyraSkin.TextWarning : MyraSkin.TextSecondary);
            string quotaText = quota > 0 && quota < int.MaxValue ? $"{quotaPrefix} {used}/{quota}" : $"{quotaPrefix} {used}";
            Label qLbl = CreateLabel(quotaText, MyraSkin.FontSizeMicro, quotaColor);
            qLbl.HorizontalAlignment = HorizontalAlignment.Center;
            inner.Widgets.Add(qLbl);

            var box = new Panel
            {
                Width = SpineWidth,
                Height = height,
                Padding = new Thickness(4),
                Background = new FrameBrush(fillColor, borderColor, false)
            };
            box.Widgets.Add(inner);
            this.popover?.Attach(box, (p, w) => this.FillTierQuotaPopover(p, kindId, level, used, quota, w, clickableHint: false));
            return box;
        }

        private void FillTierQuotaPopover(VerticalStackPanel panel, int kindId, int level, int used, int quota, int width, bool clickableHint)
        {
            string tierName = FormatTierName(level);
            string quotaStr = quota > 0 && quota < int.MaxValue ? $"{used}/{quota}" : $"{used}";

            if (kindId == Title.MilitaryOfficialKindId || kindId == Title.CivilOfficialKindId)
            {
                panel.Widgets.Add(CreateLabel($"{tierName}实职总编制 · {quotaStr}", MyraSkin.FontSizeBody, MyraSkin.TextHighlight));
                panel.Widgets.Add(CreateDetailDivider());
                int mil = 0;
                int civ = 0;
                foreach (Person p in this.cachedMembers)
                {
                    if (p == this.faction.Leader) continue;
                    foreach (Title t in p.RealTitles)
                    {
                        if (t == null || t.Level != level) continue;
                        if (t.KindId == Title.MilitaryOfficialKindId) { mil++; break; }
                        if (t.KindId == Title.CivilOfficialKindId) { civ++; break; }
                    }
                }
                int other = Math.Max(0, used - mil - civ);
                string breakdown = other > 0
                    ? $"· 当前在任：武官 {mil} 人 · 文官 {civ} 人（另含被俘等 {other} 人）"
                    : $"· 当前在任：武官 {mil} 人 · 文官 {civ} 人";
                panel.Widgets.Add(CreateWrappedLabel("· 同阶武官与文官共用实职总编制上限。", MyraSkin.FontSizeCaption, MyraSkin.TextPrimary, width));
                panel.Widgets.Add(CreateWrappedLabel(breakdown, MyraSkin.FontSizeCaption, MyraSkin.TextPrimary, width));
                panel.Widgets.Add(CreateWrappedLabel($"· 编制上限随势力城池数自动提升（当前 {this.faction.ArchitectureCount} 城）。", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary, width));
            }
            else if (kindId == Title.PeerageKindId)
            {
                panel.Widgets.Add(CreateLabel($"{tierName}爵位总编制 · {quotaStr}", MyraSkin.FontSizeBody, MyraSkin.TextHighlight));
                panel.Widgets.Add(CreateDetailDivider());
                panel.Widgets.Add(CreateWrappedLabel("· 同阶各类爵位共用编制上限。", MyraSkin.FontSizeCaption, MyraSkin.TextPrimary, width));
                panel.Widgets.Add(CreateWrappedLabel($"· 编制上限随势力城池数自动提升（当前 {this.faction.ArchitectureCount} 城）。", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary, width));
            }
            else
            {
                panel.Widgets.Add(CreateLabel($"{tierName}女官席位 · {quotaStr}", MyraSkin.FontSizeBody, MyraSkin.TextHighlight));
                panel.Widgets.Add(CreateDetailDivider());
                panel.Widgets.Add(CreateWrappedLabel("· 统计本阶全部可手动册封女官的合计席位。", MyraSkin.FontSizeCaption, MyraSkin.TextPrimary, width));
            }

            if (clickableHint && used > 0)
            {
                panel.Widgets.Add(CreateWrappedLabel("点击可直达「在任一览」查看本阶在任人员。", MyraSkin.FontSizeMicro, MyraSkin.TextFriendly, width));
            }
        }

        private Widget CreateSeatCard(
            SeatState state,
            int kindId,
            List<(int Level, List<Title> Titles, bool TierUnlocked)> allTiers,
            bool tierUnlocked,
            string tierLockReason)
        {
            Title title = state.Title;
            bool isSelected = this.selectedTitle == title;
            bool hasHolder = state.Holders.Count > 0;
            bool multiSeat = title.FactionLimit > 1;
            bool canAppoint = state.CanAppointNow;

            var cardPanel = new Panel
            {
                Width = SeatCardWidth,
                Height = SeatCardHeight
            };

            if (canAppoint)
            {
                cardPanel.Widgets.Add(new Panel
                {
                    Left = 1,
                    Top = 1,
                    Width = 3,
                    Height = SeatCardHeight - 2,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top,
                    Background = new SolidBrush(MyraSkin.TextFriendly)
                });
            }
            else if (hasHolder)
            {
                cardPanel.Widgets.Add(new Panel
                {
                    Left = 1,
                    Top = 1,
                    Width = 3,
                    Height = SeatCardHeight - 2,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top,
                    Background = new SolidBrush(MyraSkin.TextHighlight)
                });
            }

            var row = new HorizontalStackPanel
            {
                Spacing = 6,
                Left = 7,
                VerticalAlignment = VerticalAlignment.Center
            };

            Widget avatarSlot = this.CreateSeatAvatarSlot(state);
            row.Widgets.Add(avatarSlot);

            int textWidth = SeatCardWidth - 7 - AvatarBoxSize - 6 - 5;
            SpriteFontBase nameFont = TextManager.GetFont(MyraSkin.FontSizeCaption);
            SpriteFontBase subFont = TextManager.GetFont(MyraSkin.FontSizeMicro);

            string line2 = null;
            Color line2Color = MyraSkin.TextSecondary;
            if (!state.Unlocked)
            {
                // 左侧品阶徽章已展示该阶解锁门槛时，官职卡片不再重复显示“需**”
                if (tierUnlocked && !string.IsNullOrEmpty(state.LockShortReason) && state.LockShortReason != tierLockReason)
                {
                    line2 = state.LockShortReason;
                    line2Color = MyraSkin.TextDisabled;
                }
            }
            else if (hasHolder && !multiSeat)
            {
                line2 = state.Holders[0].Name;
                line2Color = MyraSkin.TextHighlight;
            }
            else if (hasHolder && multiSeat)
            {
                string limText = title.FactionLimit < 999 ? $"/{title.FactionLimit}" : "人";
                line2 = canAppoint
                    ? $"已封{state.Holders.Count}{limText}·可增"
                    : $"已封 {state.Holders.Count}{limText}";
                line2Color = canAppoint ? MyraSkin.TextFriendly : MyraSkin.TextHighlight;
            }
            else if (canAppoint)
            {
                // 左侧“+ 授予”槽位已标明可授，右侧详情栏已显示可授人数，卡片保持简洁不再重复
                line2 = null;
            }
            else if (state.TierQuotaFull)
            {
                line2 = "同阶编制已满";
                line2Color = MyraSkin.TextWarning;
            }
            else if (state.MapLimitFull)
            {
                line2 = "天下已满";
                line2Color = MyraSkin.TextWarning;
            }
            else
            {
                line2 = "暂无人选";
                line2Color = MyraSkin.TextSecondary;
            }

            var textStack = new VerticalStackPanel
            {
                Width = textWidth,
                Spacing = string.IsNullOrEmpty(line2) ? 4 : 1,
                VerticalAlignment = VerticalAlignment.Center
            };

            Color nameColor = !state.Unlocked
                ? MyraSkin.TextDisabled
                : isSelected ? MyraSkin.TextHighlight : PersonDetailDialog.GetTitleColor(title);
            Label nameLabel = CreateLabel(TrimToWidth(title.Name, nameFont, textWidth), MyraSkin.FontSizeCaption, nameColor);
            textStack.Widgets.Add(nameLabel);

            if (!string.IsNullOrEmpty(line2))
            {
                textStack.Widgets.Add(CreateLabel(TrimToWidth(line2, subFont, textWidth), MyraSkin.FontSizeMicro, line2Color));
            }

            string line3 = (hasHolder && !multiSeat)
                ? $"{state.Holders[0].Location} · 俸{title.FundForHolder}"
                : $"月俸 {title.FundForHolder} 金";
            textStack.Widgets.Add(CreateLabel(TrimToWidth(line3, subFont, textWidth), MyraSkin.FontSizeMicro, state.Unlocked ? MyraSkin.TextSecondary : MyraSkin.TextDisabled));

            row.Widgets.Add(textStack);
            cardPanel.Widgets.Add(row);

            IBrush idleBg = isSelected
                ? new FrameBrush(CardSelectedFill, MyraSkin.TextHighlight, false)
                : new SolidBrush(state.Unlocked ? CardIdleFill : CardBlockedFill);
            IBrush hoverBg = isSelected
                ? new FrameBrush(CardSelectedFill, MyraSkin.TextHighlight, false)
                : new SolidBrush(state.Unlocked ? CardHoverFill : CardBlockedHoverFill);

            var button = new Button
            {
                Content = cardPanel,
                Width = SeatCardWidth,
                Height = SeatCardHeight,
                Background = idleBg,
                FocusedBackground = idleBg,
                OverBackground = hoverBg,
                PressedBackground = hoverBg
            };

            this.seatCardVisuals[title.ID] = new SeatCardVisual
            {
                Button = button,
                NameLabel = nameLabel,
                State = state
            };

            // 单击选中卡片查看右侧详情；点“+ 授予”槽位或再次点击已选卡片直接打开任免人选
            button.Click += (s, e) =>
            {
                if (this.dragDistance > DragThreshold) return;
                Point? pos = MyraUI.Desktop.TouchPosition;
                bool clickedGrantSlot = state.CanAppointNow && pos.HasValue && avatarSlot.ContainsGlobalPoint(pos.Value);
                if (this.selectedTitle == title)
                {
                    this.OpenSeatPicker(title);
                }
                else if (clickedGrantSlot)
                {
                    this.SelectTitle(title, kindId, allTiers);
                    this.OpenSeatPicker(title);
                }
                else
                {
                    this.SelectTitle(title, kindId, allTiers);
                }
            };
            return button;
        }

        private void SelectTitle(Title title, int kindId, List<(int Level, List<Title> Titles, bool TierUnlocked)> allTiers)
        {
            if (this.selectedTitle == title)
            {
                return;
            }
            Title previous = this.selectedTitle;
            this.selectedTitle = title;
            if (previous != null)
            {
                this.UpdateSeatCardVisual(previous.ID, selected: false);
            }
            if (title != null)
            {
                this.UpdateSeatCardVisual(title.ID, selected: true);
            }
            this.RefreshRightDetailPanel(kindId, allTiers);
        }

        private void UpdateSeatCardVisual(int titleId, bool selected)
        {
            if (!this.seatCardVisuals.TryGetValue(titleId, out var visual))
            {
                return;
            }
            SeatState state = visual.State;
            IBrush idleBg = selected
                ? new FrameBrush(CardSelectedFill, MyraSkin.TextHighlight, false)
                : new SolidBrush(state.Unlocked ? CardIdleFill : CardBlockedFill);
            IBrush hoverBg = selected
                ? new FrameBrush(CardSelectedFill, MyraSkin.TextHighlight, false)
                : new SolidBrush(state.Unlocked ? CardHoverFill : CardBlockedHoverFill);

            visual.Button.Background = idleBg;
            visual.Button.FocusedBackground = idleBg;
            visual.Button.OverBackground = hoverBg;
            visual.Button.PressedBackground = hoverBg;
            visual.NameLabel.TextColor = !state.Unlocked
                ? (selected ? MyraSkin.TextPrimary : MyraSkin.TextDisabled)
                : (selected ? MyraSkin.TextHighlight : PersonDetailDialog.GetTitleColor(state.Title));
        }

        private static string FormatMonarchAuthorityLine(Faction faction)
        {
            int maxOff = Title.GetMaxOfficialLevelForFaction(faction);
            int maxPeer = Title.GetMaxPeerageLevelForFaction(faction);
            string offPart = maxOff >= 9
                ? "可封百官至九阶"
                : maxOff >= 5
                    ? (maxOff == 5 ? "可封五阶官职" : $"可封五至{FormatTierName(maxOff)}官职")
                    : $"部下自动晋升至{FormatTierName(maxOff)}";

            string peerPart;
            if (maxPeer >= 9)
            {
                peerPart = "可封诸王列侯";
            }
            else if (maxPeer > 0)
            {
                bool proxy = faction != null && faction.guanjue >= 11 && faction.guanjue < 13 && !faction.IsAlien && faction.HasEmperor();
                peerPart = proxy ? $"挟天子表封{FormatTierName(maxPeer)}以下侯爵" : $"可封{FormatTierName(maxPeer)}以下侯爵";
            }
            else
            {
                peerPart = "尚不可封爵";
            }
            return $"{offPart} · {peerPart}";
        }

        private Widget CreateSeatAvatarSlot(SeatState state)
        {
            bool hasHolder = state.Holders.Count > 0;
            bool multiSeat = state.Title.FactionLimit > 1;

            var slot = new Panel
            {
                Width = AvatarBoxSize,
                Height = AvatarBoxSize,
                VerticalAlignment = VerticalAlignment.Center
            };

            if (hasHolder)
            {
                slot.Background = new FrameBrush(SubStripFillColor, GoldDim, false);
                slot.Widgets.Add(new Image
                {
                    Renderable = new DiplomacyDialog.PortraitImage(state.Holders[0], PortraitSize.Small, AvatarBoxSize - 2, AvatarBoxSize - 2),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                });
                if (multiSeat && state.Holders.Count > 1)
                {
                    var badge = new Panel
                    {
                        Padding = new Thickness(3, 0, 3, 0),
                        HorizontalAlignment = HorizontalAlignment.Right,
                        VerticalAlignment = VerticalAlignment.Bottom,
                        Background = new SolidBrush(BadgeOverlayColor)
                    };
                    badge.Widgets.Add(CreateLabel($"×{state.Holders.Count}", MyraSkin.FontSizeMicro, MyraSkin.TextHighlight));
                    slot.Widgets.Add(badge);
                }
                return slot;
            }

            if (state.CanAppointNow)
            {
                slot.Background = new FrameBrush(new Color(22, 46, 38), MyraSkin.TextFriendly, true);
                var inner = new VerticalStackPanel
                {
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Spacing = -3
                };
                Label plus = CreateLabel("+", MyraSkin.FontSizeLead, MyraSkin.TextFriendly);
                plus.HorizontalAlignment = HorizontalAlignment.Center;
                inner.Widgets.Add(plus);
                Label cap = CreateLabel("授予", MyraSkin.FontSizeMicro, MyraSkin.TextFriendly);
                cap.HorizontalAlignment = HorizontalAlignment.Center;
                inner.Widgets.Add(cap);
                slot.Widgets.Add(inner);
                return slot;
            }

            if (state.Unlocked)
            {
                slot.Background = new FrameBrush(SubStripFillColor, LineColor, true);
                Label lbl = CreateLabel("空缺", MyraSkin.FontSizeMicro, MyraSkin.TextSecondary);
                lbl.HorizontalAlignment = HorizontalAlignment.Center;
                lbl.VerticalAlignment = VerticalAlignment.Center;
                slot.Widgets.Add(lbl);
                return slot;
            }

            slot.Background = new FrameBrush(new Color(14, 18, 22), SoftDividerColor, false);
            Label lockLbl = CreateLabel("锁定", MyraSkin.FontSizeMicro, MyraSkin.TextDisabled);
            lockLbl.HorizontalAlignment = HorizontalAlignment.Center;
            lockLbl.VerticalAlignment = VerticalAlignment.Center;
            slot.Widgets.Add(lockLbl);
            return slot;
        }

        #endregion

        #region 右侧：建筑详情同款竖向分条详情栏

        private Widget BuildRightDetailPanel(int kindId, List<(int Level, List<Title> Titles, bool TierUnlocked)> allTiers)
        {
            var container = new VerticalStackPanel
            {
                Width = RightDetailWidth,
                Height = this.bodyHeight,
                Spacing = 8,
                Padding = new Thickness(DetailPadding),
                Background = new FrameBrush(StripFillColor, SoftDividerColor, false)
            };

            int innerWidth = RightDetailWidth - 2 * DetailPadding;
            int scrollHeight = this.bodyHeight - 2 * DetailPadding - DetailActionBarHeight - 8;

            this.rightDetailContent = new VerticalStackPanel
            {
                Width = innerWidth - ScrollBarWidth,
                Spacing = 5
            };
            this.rightDetailViewer = new ScrollViewer
            {
                Content = this.rightDetailContent,
                ShowHorizontalScrollBar = false,
                Width = innerWidth,
                Height = scrollHeight
            };
            this.dragViewers.Add(this.rightDetailViewer);
            container.Widgets.Add(this.rightDetailViewer);

            this.rightDetailActions = new Panel
            {
                Width = innerWidth,
                Height = DetailActionBarHeight
            };
            container.Widgets.Add(this.rightDetailActions);

            return container;
        }

        private void RefreshRightDetailPanel(int kindId, List<(int Level, List<Title> Titles, bool TierUnlocked)> allTiers)
        {
            if (this.rightDetailContent == null || this.rightDetailActions == null) return;
            this.rightDetailContent.Widgets.Clear();
            this.rightDetailActions.Widgets.Clear();
            if (this.rightDetailViewer != null)
            {
                this.rightDetailViewer.ScrollPosition = Point.Zero;
            }

            int textW = RightDetailWidth - 2 * DetailPadding - ScrollBarWidth;

            if (this.selectedTitle == null || !this.seatStates.TryGetValue(this.selectedTitle.ID, out var state))
            {
                this.FillMonarchOverviewDetail(this.rightDetailContent, kindId, allTiers, textW);
                return;
            }

            Title title = state.Title;

            // 1. 官名 + 紧凑品阶标签（自动贴合文字宽，不拉伸整行）
            string tagText = $"{FormatTierName(title.Level)}{title.KindName}";
            Widget tierTag = CreateTag(tagText, state.Unlocked ? MyraSkin.TextTitle : MyraSkin.TextDisabled);
            tierTag.HorizontalAlignment = HorizontalAlignment.Left;
            tierTag.VerticalAlignment = VerticalAlignment.Center;

            int nameWidth = (int)Math.Ceiling(TextManager.GetFont(MyraSkin.FontSizeHeading).MeasureString(title.Name).X);
            int tagWidth = (int)Math.Ceiling(TextManager.GetFont(MyraSkin.FontSizeCaption).MeasureString(tagText).X) + 18;
            if (nameWidth + 8 + tagWidth <= textW)
            {
                var titleHeader = new HorizontalStackPanel
                {
                    Spacing = 8,
                    VerticalAlignment = VerticalAlignment.Center
                };
                titleHeader.Widgets.Add(CreateLabel(title.Name, MyraSkin.FontSizeHeading, PersonDetailDialog.GetTitleColor(title)));
                titleHeader.Widgets.Add(tierTag);
                this.rightDetailContent.Widgets.Add(titleHeader);
            }
            else
            {
                this.rightDetailContent.Widgets.Add(CreateLabel(title.Name, MyraSkin.FontSizeHeading, PersonDetailDialog.GetTitleColor(title)));
                this.rightDetailContent.Widgets.Add(tierTag);
            }
            this.rightDetailContent.Widgets.Add(CreateSpacer(2));

            // 2. 紧凑三格属性带（月俸 / 席位 / 同阶编制）
            string seatVal = title.FactionLimit < 999
                ? $"{state.Holders.Count}/{title.FactionLimit}"
                : $"{state.Holders.Count}人";
            var metrics = new List<(string Label, string Value, Color Color, Action<VerticalStackPanel, int> Popover, Action OnClick)>
            {
                ("月俸", $"{title.FundForHolder} 金", MyraSkin.TextHighlight, null, null),
                ("席位", seatVal, state.SeatFull ? MyraSkin.TextWarning : MyraSkin.TextPrimary, null, null)
            };
            if (state.TierQuota > 0 && state.TierQuota < int.MaxValue)
            {
                int capturedKind = kindId;
                int capturedLevel = title.Level;
                int capturedUsed = state.TierUsed;
                int capturedQuota = state.TierQuota;
                Action onQuotaClick = capturedUsed > 0
                    ? () => this.JumpToIncumbentTier(capturedKind, capturedLevel)
                    : null;
                metrics.Add((
                    "同阶编制",
                    $"{state.TierUsed}/{state.TierQuota}",
                    state.TierQuotaFull ? MyraSkin.TextWarning : MyraSkin.TextPrimary,
                    (p, w) => this.FillTierQuotaPopover(p, capturedKind, capturedLevel, capturedUsed, capturedQuota, w, clickableHint: capturedUsed > 0),
                    onQuotaClick));
            }
            this.rightDetailContent.Widgets.Add(this.CreateCompactMetricStrip(metrics, textW));

            if (!state.SeatFull && state.MapLimitFull)
            {
                var warnBox = new Panel
                {
                    Width = textW,
                    Padding = new Thickness(8, 5, 8, 5),
                    Background = new SolidBrush(SubStripFillColor)
                };
                warnBox.Widgets.Add(CreateWrappedLabel("此官职天下上限已满（已被他国授予）。", MyraSkin.FontSizeMicro, MyraSkin.TextWarning, textW - 16));
                this.rightDetailContent.Widgets.Add(warnBox);
            }

            // 3. 任职条件（逐条分行）
            this.rightDetailContent.Widgets.Add(CreateDetailDivider());
            AddBulletedConditions(this.rightDetailContent, BuildConditionItems(this.faction, title), textW, includeHeader: true);

            // 4. 官爵效果（逐条分行 + 数值高亮）
            this.rightDetailContent.Widgets.Add(CreateDetailDivider());
            AddBulletedEffects(this.rightDetailContent, title, textW, includeHeader: true);

            // 5. 下半区：当前在任快览
            if (state.Holders.Count > 0)
            {
                this.rightDetailContent.Widgets.Add(CreateDetailDivider());
                this.rightDetailContent.Widgets.Add(CreateLabel($"当前在任（{state.Holders.Count} 人）", MyraSkin.FontSizeCaption, MyraSkin.TextTitle));
                int shownHolders = Math.Min(3, state.Holders.Count);
                for (int i = 0; i < shownHolders; i++)
                {
                    this.rightDetailContent.Widgets.Add(this.CreateQuickHolderRow(state.Holders[i], textW));
                }
                if (state.Holders.Count > shownHolders)
                {
                    this.rightDetailContent.Widgets.Add(CreateLabel($"另有 {state.Holders.Count - shownHolders} 人，点下方「任免管理」查看", MyraSkin.FontSizeMicro, MyraSkin.TextSecondary));
                }
            }

            // 6. 底部固定操作栏
            var actionPanel = new Panel
            {
                Width = RightDetailWidth - 2 * DetailPadding,
                Height = DetailActionBarHeight
            };
            actionPanel.Widgets.Add(new Panel
            {
                Height = 1,
                VerticalAlignment = VerticalAlignment.Top,
                Background = new SolidBrush(DetailDividerColor)
            });

            var btnRow = new HorizontalStackPanel
            {
                Spacing = 8,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            string primaryText = state.CanAppointNow
                ? $"授予人选 ({state.Candidates.Count})"
                : state.Holders.Count > 0 ? "任免管理" : "查看人选";
            int primaryW = (state.Holders.Count == 1 && this.CanOperate) ? 148 : 186;
            Button primaryBtn = MyraSkin.CreateButton(primaryText, primaryW, out Label pLbl);
            pLbl.TextColor = state.CanAppointNow ? MyraSkin.TextHighlight : MyraSkin.TextPrimary;
            primaryBtn.Click += (s, e) => this.OpenSeatPicker(title);
            btnRow.Widgets.Add(primaryBtn);

            if (state.Holders.Count == 1 && this.CanOperate)
            {
                Person holder = state.Holders[0];
                Button dismissBtn = MyraSkin.CreateButton("免除", 78, out Label dLbl);
                WireConfirmDismissButton(dismissBtn, dLbl, "确认免除", () =>
                {
                    holder.RemoveTitle(title);
                    this.RefreshAll(preserveScroll: true);
                });
                btnRow.Widgets.Add(dismissBtn);
            }

            var btnHolder = new Panel
            {
                Top = 1,
                Width = RightDetailWidth - 2 * DetailPadding,
                Height = DetailActionBarHeight - 1
            };
            btnHolder.Widgets.Add(btnRow);
            actionPanel.Widgets.Add(btnHolder);
            this.rightDetailActions.Widgets.Add(actionPanel);
        }

        private Widget CreateQuickHolderRow(Person holder, int width)
        {
            const int rowH = 42;
            const int avatarSize = 30;
            int textW = width - 12 - avatarSize - 6;
            SpriteFontBase capFont = TextManager.GetFont(MyraSkin.FontSizeCaption);
            SpriteFontBase microFont = TextManager.GetFont(MyraSkin.FontSizeMicro);

            var content = new HorizontalStackPanel
            {
                Spacing = 6,
                Padding = new Thickness(6, 3, 6, 3),
                VerticalAlignment = VerticalAlignment.Center
            };

            var avatarFrame = new Panel
            {
                Width = avatarSize,
                Height = avatarSize,
                VerticalAlignment = VerticalAlignment.Center,
                Background = new FrameBrush(SubStripFillColor, GoldDim, false)
            };
            avatarFrame.Widgets.Add(new Image
            {
                Renderable = new DiplomacyDialog.PortraitImage(holder, PortraitSize.Small, avatarSize - 2, avatarSize - 2),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });
            content.Widgets.Add(avatarFrame);

            var textStack = new VerticalStackPanel
            {
                Width = textW,
                Spacing = 0,
                VerticalAlignment = VerticalAlignment.Center
            };

            var topLine = new Panel { Width = textW, Height = 17 };
            string loc = holder.Location ?? "";
            int locW = (int)Math.Ceiling(microFont.MeasureString(loc).X);
            Label nameLbl = CreateLabel(TrimToWidth(holder.Name, capFont, Math.Max(48, textW - locW - 6)), MyraSkin.FontSizeCaption, MyraSkin.TextHighlight);
            nameLbl.HorizontalAlignment = HorizontalAlignment.Left;
            nameLbl.VerticalAlignment = VerticalAlignment.Center;
            topLine.Widgets.Add(nameLbl);
            Label locLbl = CreateLabel(loc, MyraSkin.FontSizeMicro, MyraSkin.TextSecondary);
            locLbl.HorizontalAlignment = HorizontalAlignment.Right;
            locLbl.VerticalAlignment = VerticalAlignment.Center;
            topLine.Widgets.Add(locLbl);
            textStack.Widgets.Add(topLine);

            textStack.Widgets.Add(CreateLabel($"功绩 {holder.OfficerMerit:#,0}", MyraSkin.FontSizeMicro, MyraSkin.TextSecondary));
            content.Widgets.Add(textStack);

            Button rowBtn = CreateFlatButton(content, width, rowH, new FrameBrush(CardSelectedFill, GoldDim * 0.7f, false));
            rowBtn.Click += (s, e) =>
            {
                if (this.dragDistance <= DragThreshold) PersonDetailDialog.Show(holder, false);
            };
            return rowBtn;
        }

        private void JumpToIncumbentTier(int kindId, int level)
        {
            this.popover?.Hide();
            this.activeTabIndex = IncumbentTabIndex;
            this.incumbentKindFilter = (kindId == Title.MilitaryOfficialKindId || kindId == Title.CivilOfficialKindId)
                ? IncumbentFilterOfficial
                : kindId;
            this.incumbentLevelFilter = level;
            this.incumbentManualOnly = false;
            this.RefreshTabBar();
            this.RefreshBody(Point.Zero);
        }

        private void FillMonarchOverviewDetail(
            VerticalStackPanel panel,
            int kindId,
            List<(int Level, List<Title> Titles, bool TierUnlocked)> allTiers,
            int textW)
        {
            string rankName = GetOfficialRankName(this.faction.guanjue);
            string tabName = HierarchyTabs.First(x => x.KindId == kindId).Name;

            panel.Widgets.Add(CreateLabel($"君主官爵：{rankName}", MyraSkin.FontSizeLead, MyraSkin.TextHighlight));
            panel.Widgets.Add(CreateSpacer(2));

            int maxOff = Title.GetMaxOfficialLevelForFaction(this.faction);
            int maxPeer = Title.GetMaxPeerageLevelForFaction(this.faction);
            panel.Widgets.Add(CreateKeyValueRow("实职上限", $"{maxOff} 阶", MyraSkin.TextPrimary, textW));
            panel.Widgets.Add(CreateKeyValueRow("爵位上限", maxPeer > 0 ? $"{maxPeer} 阶" : "未开启", maxPeer > 0 ? MyraSkin.TextPrimary : MyraSkin.TextSecondary, textW));

            panel.Widgets.Add(CreateDetailDivider());
            panel.Widgets.Add(CreateLabel($"各阶{tabName}解锁门槛", MyraSkin.FontSizeCaption, MyraSkin.TextTitle));
            foreach (var tier in allTiers)
            {
                Title sample = tier.Titles[0];
                string req = tier.TierUnlocked ? "已解锁" : (this.seatStates[sample.ID].LockShortReason ?? "未解锁");
                Color color = tier.TierUnlocked ? MyraSkin.TextFriendly : MyraSkin.TextSecondary;
                panel.Widgets.Add(CreateKeyValueRow($"{FormatTierName(tier.Level)}（{tier.Titles.Count}职）", req, color, textW));
            }

            if (allTiers.Count > 0 && !this.showLockedTiers)
            {
                Button previewBtn = MyraSkin.CreateButton($"预览全部{tabName}", 168, out Label pLbl);
                pLbl.TextColor = MyraSkin.TextHighlight;
                previewBtn.HorizontalAlignment = HorizontalAlignment.Center;
                previewBtn.VerticalAlignment = VerticalAlignment.Bottom;
                previewBtn.Click += (s, e) =>
                {
                    this.showLockedTiers = true;
                    this.RefreshTabBar();
                    this.RefreshBody(Point.Zero);
                };
                this.rightDetailActions.Widgets.Add(previewBtn);
            }
        }

        private Widget CreateCompactMetricStrip(
            List<(string Label, string Value, Color Color, Action<VerticalStackPanel, int> Popover, Action OnClick)> items,
            int width)
        {
            const int height = 42;
            int colW = (width - Math.Max(0, items.Count - 1)) / Math.Max(1, items.Count);
            var bar = new HorizontalStackPanel
            {
                Width = width,
                Height = height,
                Background = new SolidBrush(SubStripFillColor)
            };
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (i > 0)
                {
                    bar.Widgets.Add(new Panel
                    {
                        Width = 1,
                        Height = height - 14,
                        VerticalAlignment = VerticalAlignment.Center,
                        Background = new SolidBrush(SoftDividerColor)
                    });
                }
                var cellStack = new VerticalStackPanel
                {
                    Spacing = 1,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Label l = CreateLabel(item.Label, MyraSkin.FontSizeMicro, MyraSkin.TextSecondary);
                l.HorizontalAlignment = HorizontalAlignment.Center;
                cellStack.Widgets.Add(l);
                Label v = CreateLabel(item.Value, MyraSkin.FontSizeCaption, item.Color);
                v.HorizontalAlignment = HorizontalAlignment.Center;
                cellStack.Widgets.Add(v);

                if (item.OnClick != null)
                {
                    var cellBtn = new Button
                    {
                        Content = cellStack,
                        Width = colW,
                        Height = height,
                        Background = Transparent,
                        FocusedBackground = Transparent,
                        OverBackground = new SolidBrush(CardHoverFill),
                        PressedBackground = new SolidBrush(CardSelectedFill)
                    };
                    if (item.Popover != null && this.popover != null)
                    {
                        Action<VerticalStackPanel, int> popFill = item.Popover;
                        cellBtn.MouseEntered += (s, e) => this.popover.Show(cellBtn, popFill);
                        cellBtn.MouseLeft += (s, e) => this.popover.Hide(cellBtn);
                    }
                    Action clickAction = item.OnClick;
                    cellBtn.Click += (s, e) =>
                    {
                        if (this.dragDistance <= DragThreshold) clickAction();
                    };
                    bar.Widgets.Add(cellBtn);
                }
                else
                {
                    var cell = new Panel
                    {
                        Width = colW,
                        Height = height
                    };
                    cell.Widgets.Add(cellStack);
                    if (item.Popover != null)
                    {
                        this.popover?.Attach(cell, item.Popover);
                    }
                    bar.Widgets.Add(cell);
                }
            }
            return bar;
        }

        private static Widget CreateDetailDivider()
        {
            var holder = new Panel
            {
                Padding = new Thickness(0, 5, 0, 3)
            };
            holder.Widgets.Add(new Panel
            {
                Height = 1,
                Background = new SolidBrush(DetailDividerColor)
            });
            return holder;
        }

        /// <summary>
        /// 免除按钮二次点击防误触：首击切换为确认态，移出鼠标自动复位，次击执行免除
        /// </summary>
        private static void WireConfirmDismissButton(Button button, Label label, string confirmText, Action onConfirm)
        {
            bool armed = false;
            label.Text = "免除";
            label.TextColor = MyraSkin.TextHostile;
            MyraSkin.SetButtonLook(button, MyraButtonLook.Normal);

            button.MouseLeft += (s, e) =>
            {
                if (!armed) return;
                armed = false;
                label.Text = "免除";
                label.TextColor = MyraSkin.TextHostile;
                MyraSkin.SetButtonLook(button, MyraButtonLook.Normal);
            };

            button.Click += (s, e) =>
            {
                if (!armed)
                {
                    armed = true;
                    label.Text = confirmText;
                    label.TextColor = MyraSkin.TextWarning;
                    MyraSkin.SetButtonLook(button, MyraButtonLook.Selected);
                    return;
                }
                armed = false;
                onConfirm?.Invoke();
            };
        }

        private static Widget CreateKeyValueRow(string label, string value, Color valueColor, int width)
        {
            var row = new Panel
            {
                Width = width,
                Height = 22
            };
            Label l = CreateLabel(label, MyraSkin.FontSizeCaption, MyraSkin.TextSecondary);
            l.HorizontalAlignment = HorizontalAlignment.Left;
            l.VerticalAlignment = VerticalAlignment.Center;
            row.Widgets.Add(l);

            Label v = CreateLabel(value, MyraSkin.FontSizeCaption, valueColor);
            v.HorizontalAlignment = HorizontalAlignment.Right;
            v.VerticalAlignment = VerticalAlignment.Center;
            row.Widgets.Add(v);
            return row;
        }

        #endregion

        #region 「在任一览」页（统一查看与免除全势力官爵，含低中阶自动晋升官职）

        private List<(Person Holder, Title Title)> GetAllRecallableAssignments(int kindFilter, bool manualOnly, int? levelFilter)
        {
            var result = new List<(Person Holder, Title Title)>();
            foreach (Person p in this.cachedMembers)
            {
                if (p == this.faction.Leader) continue;
                foreach (Title t in p.RealTitles)
                {
                    if (t == null || t.Kind == null || !t.Kind.Recallable) continue;
                    if (manualOnly && !t.ManualAward) continue;
                    if (levelFilter.HasValue && t.Level != levelFilter.Value) continue;
                    if (kindFilter == IncumbentFilterOfficial)
                    {
                        if (!t.IsOfficialPost) continue;
                    }
                    else if (kindFilter >= 0 && t.KindId != kindFilter)
                    {
                        continue;
                    }
                    result.Add((p, t));
                }
            }
            result.Sort((a, b) =>
            {
                int lvCmp = b.Title.Level.CompareTo(a.Title.Level);
                if (lvCmp != 0) return lvCmp;
                int kindCmp = a.Title.KindId.CompareTo(b.Title.KindId);
                if (kindCmp != 0) return kindCmp;
                return b.Holder.OfficerMerit.CompareTo(a.Holder.OfficerMerit);
            });
            return result;
        }

        private Widget BuildIncumbentPage()
        {
            var page = new VerticalStackPanel
            {
                Width = ContentWidth,
                Height = this.bodyHeight,
                Spacing = 8
            };

            var filterBar = new Panel
            {
                Width = ContentWidth,
                Height = 32
            };
            var filters = new HorizontalStackPanel
            {
                Spacing = 6,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            };
            var options = new (int FilterId, string Name)[]
            {
                (IncumbentFilterAll, "全部"),
                (Title.MilitaryOfficialKindId, "武官"),
                (Title.CivilOfficialKindId, "文官"),
                (Title.PeerageKindId, "爵位"),
                (Title.FemaleOfficialKindId, "女官")
            };
            foreach (var (fid, fname) in options)
            {
                int captured = fid;
                bool active = this.incumbentKindFilter == captured;
                IBrush bg = active
                    ? new FrameBrush(CardSelectedFill, MyraSkin.TextHighlight, false)
                    : new FrameBrush(CardIdleFill, SoftDividerColor, false);
                Label lbl = CreateLabel(fname, MyraSkin.FontSizeCaption, active ? MyraSkin.TextHighlight : MyraSkin.TextPrimary);
                lbl.HorizontalAlignment = HorizontalAlignment.Center;
                lbl.VerticalAlignment = VerticalAlignment.Center;
                Button chip = CreateFlatButton(lbl, 58, 28, bg);
                chip.Click += (s, e) =>
                {
                    if (this.incumbentKindFilter != captured)
                    {
                        this.incumbentKindFilter = captured;
                        this.RefreshBody(Point.Zero);
                    }
                };
                filters.Widgets.Add(chip);
            }

            // 仅看手动高阶开关，方便在百人列表中迅速定位手动授予的实职与爵位
            var manualRow = new HorizontalStackPanel
            {
                Spacing = 5,
                VerticalAlignment = VerticalAlignment.Center
            };
            manualRow.Widgets.Add(MyraSkin.CreateCheckBoxIcon(this.incumbentManualOnly));
            Label manualLbl = CreateLabel("仅看手动高阶", MyraSkin.FontSizeCaption, this.incumbentManualOnly ? MyraSkin.TextHighlight : MyraSkin.TextSecondary);
            manualLbl.VerticalAlignment = VerticalAlignment.Center;
            manualRow.Widgets.Add(manualLbl);
            var manualBtn = new Button
            {
                Content = manualRow,
                Height = 28,
                Padding = new Thickness(8, 0, 8, 0),
                Margin = new Thickness(4, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Background = Transparent,
                FocusedBackground = Transparent,
                OverBackground = new SolidBrush(new Color(44, 64, 76, 90)),
                PressedBackground = new SolidBrush(new Color(44, 64, 76, 130))
            };
            manualBtn.Click += (s, e) =>
            {
                this.incumbentManualOnly = !this.incumbentManualOnly;
                this.RefreshBody(Point.Zero);
            };
            filters.Widgets.Add(manualBtn);

            // 从“同阶编制”直达时显示可一键清除的阶位筛选标签
            if (this.incumbentLevelFilter.HasValue || this.incumbentKindFilter == IncumbentFilterOfficial)
            {
                string tagName = this.incumbentLevelFilter.HasValue
                    ? (this.incumbentKindFilter == IncumbentFilterOfficial
                        ? $"{FormatTierName(this.incumbentLevelFilter.Value)}实职 ×"
                        : $"{FormatTierName(this.incumbentLevelFilter.Value)} ×")
                    : "文武实职 ×";
                Label tierChipLbl = CreateLabel(tagName, MyraSkin.FontSizeCaption, MyraSkin.TextHighlight);
                tierChipLbl.HorizontalAlignment = HorizontalAlignment.Center;
                tierChipLbl.VerticalAlignment = VerticalAlignment.Center;
                int chipW = Math.Max(78, (int)Math.Ceiling(TextManager.GetFont(MyraSkin.FontSizeCaption).MeasureString(tagName).X) + 18);
                Button tierChip = CreateFlatButton(tierChipLbl, chipW, 28, new FrameBrush(CardSelectedFill, MyraSkin.TextHighlight, false));
                tierChip.Click += (s, e) =>
                {
                    this.incumbentLevelFilter = null;
                    if (this.incumbentKindFilter == IncumbentFilterOfficial)
                    {
                        this.incumbentKindFilter = IncumbentFilterAll;
                    }
                    this.RefreshBody(Point.Zero);
                };
                filters.Widgets.Add(tierChip);
            }

            filterBar.Widgets.Add(filters);

            var assignments = this.GetAllRecallableAssignments(this.incumbentKindFilter, this.incumbentManualOnly, this.incumbentLevelFilter);
            int filteredSalary = assignments.Sum(x => x.Title.FundForHolder);
            string scopeNote = (this.incumbentManualOnly || this.incumbentLevelFilter.HasValue) ? "" : "（含低阶）";
            Label summaryLbl = CreateLabel($"共 {assignments.Count} 席 · 月俸 {filteredSalary:#,0} 金{scopeNote}", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary);
            summaryLbl.HorizontalAlignment = HorizontalAlignment.Right;
            summaryLbl.VerticalAlignment = VerticalAlignment.Center;
            filterBar.Widgets.Add(summaryLbl);
            page.Widgets.Add(filterBar);

            int listHeight = this.bodyHeight - 32 - 8;
            if (assignments.Count == 0)
            {
                var empty = new Panel
                {
                    Width = ContentWidth,
                    Height = listHeight,
                    Background = new SolidBrush(SubStripFillColor)
                };
                Label lbl = CreateLabel("暂无在任官爵", MyraSkin.FontSizeBody, MyraSkin.TextSecondary);
                lbl.HorizontalAlignment = HorizontalAlignment.Center;
                lbl.VerticalAlignment = VerticalAlignment.Center;
                empty.Widgets.Add(lbl);
                page.Widgets.Add(empty);
                return page;
            }

            int rowWidth = ContentWidth - ScrollBarWidth;
            var listPanel = new VerticalStackPanel
            {
                Width = rowWidth,
                Spacing = 6,
                Padding = new Thickness(0, 2, 0, 4)
            };

            foreach (var (holder, title) in assignments)
            {
                listPanel.Widgets.Add(this.CreateIncumbentRow(holder, title, rowWidth));
            }

            var viewer = new ScrollViewer
            {
                Content = listPanel,
                ShowHorizontalScrollBar = false,
                Width = ContentWidth,
                Height = listHeight
            };
            this.dragViewers.Add(viewer);
            page.Widgets.Add(viewer);
            return page;
        }

        private Widget CreateIncumbentRow(Person holder, Title title, int width)
        {
            var rowPanel = new Panel
            {
                Width = width,
                Height = 54,
                Padding = new Thickness(10, 4, 10, 4),
                Background = new SolidBrush(CardIdleFill)
            };

            var left = new HorizontalStackPanel
            {
                Spacing = 10,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            };

            var avatarBtn = new Button
            {
                Width = 42,
                Height = 42,
                Content = new Image
                {
                    Renderable = new DiplomacyDialog.PortraitImage(holder, PortraitSize.Small, 40, 40)
                },
                Background = new FrameBrush(SubStripFillColor, LineColor, false),
                OverBackground = new FrameBrush(SubStripFillColor, MyraSkin.TextHighlight, false)
            };
            avatarBtn.Click += (s, e) =>
            {
                if (this.dragDistance <= DragThreshold) PersonDetailDialog.Show(holder, false);
            };
            left.Widgets.Add(avatarBtn);

            var personCol = new VerticalStackPanel
            {
                Width = 148,
                Spacing = 1,
                VerticalAlignment = VerticalAlignment.Center
            };
            personCol.Widgets.Add(CreateLabel(holder.Name, MyraSkin.FontSizeBody, MyraSkin.TextPrimary));
            personCol.Widgets.Add(CreateLabel($"{holder.Location} · 功绩 {holder.OfficerMerit:#,0}", MyraSkin.FontSizeMicro, MyraSkin.TextSecondary));
            left.Widgets.Add(personCol);

            var titleCol = new VerticalStackPanel
            {
                Width = 176,
                Spacing = 1,
                VerticalAlignment = VerticalAlignment.Center
            };
            titleCol.Widgets.Add(CreateLabel(title.Name, MyraSkin.FontSizeBody, PersonDetailDialog.GetTitleColor(title)));
            string manualTag = title.ManualAward ? "手动授予" : "自动晋升";
            titleCol.Widgets.Add(CreateLabel($"{FormatTierName(title.Level)}{title.KindName} · {manualTag}", MyraSkin.FontSizeMicro, MyraSkin.TextSecondary));
            left.Widgets.Add(titleCol);

            Label salaryLbl = CreateLabel($"月俸 {title.FundForHolder} 金", MyraSkin.FontSizeCaption, MyraSkin.TextHighlight);
            salaryLbl.Width = 96;
            salaryLbl.VerticalAlignment = VerticalAlignment.Center;
            left.Widgets.Add(salaryLbl);

            int effW = Math.Max(120, width - 20 - 42 - 148 - 176 - 96 - 160 - 40);
            string brief = BuildCompactEffectOneLine(title);
            Label effLbl = CreateLabel(TrimToWidth(brief, TextManager.GetFont(MyraSkin.FontSizeMicro), effW), MyraSkin.FontSizeMicro, MyraSkin.TextSecondary);
            effLbl.VerticalAlignment = VerticalAlignment.Center;
            left.Widgets.Add(effLbl);

            rowPanel.Widgets.Add(left);

            var right = new HorizontalStackPanel
            {
                Spacing = 8,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            Button detailBtn = MyraSkin.CreateButton("详情", 64, out _);
            detailBtn.Click += (s, e) => PersonDetailDialog.Show(holder, false);
            right.Widgets.Add(detailBtn);

            if (this.CanOperate)
            {
                Button dismissBtn = MyraSkin.CreateButton("免除", 74, out Label dLbl);
                WireConfirmDismissButton(dismissBtn, dLbl, "确认免除", () =>
                {
                    holder.RemoveTitle(title);
                    this.RefreshAll(preserveScroll: false);
                });
                right.Widgets.Add(dismissBtn);
            }
            rowPanel.Widgets.Add(right);

            this.popover?.Attach(titleCol, (p, w) => FillTitlePopover(p, this.faction, title, w));
            return rowPanel;
        }

        private static string BuildCompactEffectOneLine(Title title)
        {
            var sections = SplitInfluenceSections(title.Influences.Values);
            if (sections.Count == 0) return "无特殊加成";
            var parts = new List<string>();
            foreach (var sec in sections)
            {
                foreach (var inf in sec.Effects)
                {
                    if (!string.IsNullOrWhiteSpace(inf.Description)) parts.Add(inf.Description);
                }
            }
            return parts.Count == 0 ? "无特殊加成" : string.Join("、", parts);
        }

        private static void FillTitlePopover(VerticalStackPanel panel, Faction faction, Title title, int width)
        {
            panel.Widgets.Add(CreateLabel($"{FormatTierName(title.Level)}{title.KindName} · 月俸 {title.FundForHolder} 金", MyraSkin.FontSizeCaption, CaptionColor));
            panel.Widgets.Add(CreateWrappedLabel(title.Name, MyraSkin.FontSizeHeading, PersonDetailDialog.GetTitleColor(title), width));
            panel.Widgets.Add(CreateSectionDivider());
            AddBulletedConditions(panel, BuildConditionItems(faction, title), width, includeHeader: true);
            panel.Widgets.Add(CreateSectionDivider());
            AddBulletedEffects(panel, title, width, includeHeader: true);
        }

        #endregion

        #region 选人与席位管理子弹窗（顶部双栏分条 + 全势力人选）

        private void OpenSeatPicker(Title title)
        {
            SeatPickerDialog.Show(
                this.faction,
                title,
                this.CanOperate,
                () => this.RefreshAll(preserveScroll: true),
                (kindId, level) => this.JumpToIncumbentTier(kindId, level));
        }

        private static Title FindConflictingTitle(Person person, Title newTitle)
        {
            foreach (Title t in person.RealTitles)
            {
                if (t == null) continue;
                bool conflict = newTitle.IsOfficialPost
                    ? t.IsOfficialPost
                    : t.KindId == newTitle.KindId;
                if (conflict) return t;
            }
            return null;
        }

        private static bool HasStatConditions(Title title)
        {
            if (title?.Conditions == null) return false;
            foreach (Condition c in title.Conditions)
            {
                if (c?.Kind == null) continue;
                int id = c.Kind.ID;
                if (id == 150 || id == 160 || id == 170 || id == 180 || id == 190 || id == 300)
                {
                    return true;
                }
            }
            return false;
        }

        private static int ComputeRelevantStatScore(Person p, Title title)
        {
            int score = 0;
            var seen = new HashSet<int>();
            if (title?.Conditions != null)
            {
                foreach (Condition c in title.Conditions)
                {
                    if (c?.Kind == null || !seen.Add(c.Kind.ID)) continue;
                    switch (c.Kind.ID)
                    {
                        case 150: score += p.Strength; break;
                        case 160: score += p.Command; break;
                        case 170: score += p.Intelligence; break;
                        case 180: score += p.Politics; break;
                        case 190: score += p.Glamour; break;
                        case 300: score += p.Reputation / 100; break;
                    }
                }
            }
            return score;
        }

        private sealed class SeatPickerDialog
        {
            private readonly Faction faction;
            private readonly Title title;
            private readonly bool canOperate;
            private readonly Action onChanged;
            private readonly Action<int, int> onJumpToTierIncumbents;
            private readonly int dialogHeight;
            private readonly List<ScrollViewer> dragViewers = new List<ScrollViewer>();

            private bool sortByStats;
            private Panel mask;
            private Widget root;
            private ScrollViewer dragViewer;
            private int? dragLastY;
            private int dragDistance;

            private SeatPickerDialog(Faction faction, Title title, bool canOperate, Action onChanged, Action<int, int> onJumpToTierIncumbents)
            {
                this.faction = faction;
                this.title = title;
                this.canOperate = canOperate;
                this.onChanged = onChanged;
                this.onJumpToTierIncumbents = onJumpToTierIncumbents;
                Point size = MyraUI.LayoutSize;
                this.dialogHeight = MathHelper.Clamp(size.Y - 84, 480, 588);
            }

            public static void Show(Faction faction, Title title, bool canOperate, Action onChanged, Action<int, int> onJumpToTierIncumbents = null)
            {
                var picker = new SeatPickerDialog(faction, title, canOperate, onChanged, onJumpToTierIncumbents);
                Desktop desktop = MyraUI.Desktop;
                desktop.TouchDown += picker.Desktop_TouchDown;
                desktop.TouchMoved += picker.Desktop_TouchMoved;
                desktop.TouchUp += picker.Desktop_TouchUp;
                picker.root = picker.Build();
                MyraUI.Show(picker.root, picker.Close);
            }

            private void Close()
            {
                Desktop desktop = MyraUI.Desktop;
                desktop.TouchDown -= this.Desktop_TouchDown;
                desktop.TouchMoved -= this.Desktop_TouchMoved;
                desktop.TouchUp -= this.Desktop_TouchUp;
                MyraUI.Close();
            }

            private Widget Build()
            {
                this.mask = new Panel
                {
                    Background = new SolidBrush(new Color(0, 0, 0, 120))
                };
                this.Rebuild();
                return this.mask;
            }

            private void Rebuild()
            {
                this.mask.Widgets.Clear();
                this.dragViewers.Clear();

                List<Person> members = GetFactionMembers(this.faction);
                SeatState state = EvaluateSeat(this.faction, this.title, members);

                int innerW = PickerWidth - 2 * DialogPadding;
                var dialog = new VerticalStackPanel
                {
                    Width = PickerWidth,
                    Height = this.dialogHeight,
                    Spacing = 10,
                    Padding = new Thickness(DialogPadding, DialogPaddingTop, DialogPadding, DialogPadding),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Background = MyraSkin.PanelBackground
                };

                // 标题行（职位概况与条件效果已在主界面右侧展示，此处不再重复堆叠，把空间留给人物卡片）
                var header = new Panel
                {
                    Width = innerW,
                    Height = TitleRowHeight
                };
                Label titleLbl = CreateLabel($"{this.title.Name} · 人选与任免", MyraSkin.FontSizeHeading, PersonDetailDialog.GetTitleColor(this.title));
                titleLbl.HorizontalAlignment = HorizontalAlignment.Center;
                titleLbl.VerticalAlignment = VerticalAlignment.Center;
                header.Widgets.Add(titleLbl);
                Button closeBtn = CreateCloseButton(this.Close);
                closeBtn.VerticalAlignment = VerticalAlignment.Center;
                header.Widgets.Add(closeBtn);
                dialog.Widgets.Add(header);

                // 状态提示条（仅未解锁/席位满/编制满时给一行精简红色提醒）
                int noticeH = 0;
                if (!state.Unlocked)
                {
                    string reqText = string.IsNullOrEmpty(state.LockFullReason) ? "势力条件尚未满足" : state.LockFullReason;
                    // 去掉“（当前：xxx）”后缀，保持简洁
                    int idx = reqText.IndexOf("（当前：");
                    if (idx > 0) reqText = reqText.Substring(0, idx);
                    var noticeBar = new Panel
                    {
                        Width = innerW,
                        Padding = new Thickness(12, 6, 12, 6),
                        Background = new SolidBrush(StripFillColor)
                    };
                    noticeBar.Widgets.Add(CreateWrappedLabel($"× {reqText}，暂不可授予此职位", MyraSkin.FontSizeCaption, MyraSkin.TextHostile, innerW - 24));
                    dialog.Widgets.Add(noticeBar);
                    noticeH = noticeBar.Measure(new Point(innerW, int.MaxValue)).Y + 10;
                }
                else if (state.SeatFull)
                {
                    var noticeBar = new Panel
                    {
                        Width = innerW,
                        Padding = new Thickness(12, 6, 12, 6),
                        Background = new SolidBrush(StripFillColor)
                    };
                    noticeBar.Widgets.Add(CreateLabel("此职位已满，请先免除现任后再改派。", MyraSkin.FontSizeCaption, MyraSkin.TextWarning));
                    dialog.Widgets.Add(noticeBar);
                    noticeH = noticeBar.Measure(new Point(innerW, int.MaxValue)).Y + 10;
                }
                else if (state.MapLimitFull)
                {
                    var noticeBar = new Panel
                    {
                        Width = innerW,
                        Padding = new Thickness(12, 6, 12, 6),
                        Background = new SolidBrush(StripFillColor)
                    };
                    noticeBar.Widgets.Add(CreateLabel("此官职天下上限已满（已被他国授予），暂不可再封。", MyraSkin.FontSizeCaption, MyraSkin.TextWarning));
                    dialog.Widgets.Add(noticeBar);
                    noticeH = noticeBar.Measure(new Point(innerW, int.MaxValue)).Y + 10;
                }
                else if (state.TierQuotaFull)
                {
                    var noticeBar = new Panel
                    {
                        Width = innerW,
                        Height = 36,
                        Padding = new Thickness(12, 0, 12, 0),
                        Background = new SolidBrush(StripFillColor)
                    };
                    Label noticeLbl = CreateLabel($"同阶总编制已满（{state.TierUsed}/{state.TierQuota}），请先免除同阶其他职位。", MyraSkin.FontSizeCaption, MyraSkin.TextWarning);
                    noticeLbl.HorizontalAlignment = HorizontalAlignment.Left;
                    noticeLbl.VerticalAlignment = VerticalAlignment.Center;
                    noticeBar.Widgets.Add(noticeLbl);
                    if (this.onJumpToTierIncumbents != null)
                    {
                        Label jumpLbl = CreateLabel("查看同阶在任", MyraSkin.FontSizeMicro, MyraSkin.TextHighlight);
                        jumpLbl.HorizontalAlignment = HorizontalAlignment.Center;
                        jumpLbl.VerticalAlignment = VerticalAlignment.Center;
                        Button jumpBtn = CreateFlatButton(jumpLbl, 96, 24, new FrameBrush(CardSelectedFill, GoldDim, false));
                        jumpBtn.HorizontalAlignment = HorizontalAlignment.Right;
                        jumpBtn.VerticalAlignment = VerticalAlignment.Center;
                        jumpBtn.Click += (s, e) =>
                        {
                            this.Close();
                            this.onJumpToTierIncumbents.Invoke(this.title.KindId, this.title.Level);
                        };
                        noticeBar.Widgets.Add(jumpBtn);
                    }
                    dialog.Widgets.Add(noticeBar);
                    noticeH = 36 + 10;
                }

                // 主体滚动区：4列大半身像人物卡片
                int scrollH = Math.Max(260, this.dialogHeight - DialogPaddingTop - DialogPadding - TitleRowHeight - noticeH - 10);
                int gridW = innerW - ScrollBarWidth;
                int cardW = (gridW - (PickerCardCols - 1) * PickerCardGapX) / PickerCardCols;

                var bodyStack = new VerticalStackPanel
                {
                    Width = gridW,
                    Spacing = 10,
                    Padding = new Thickness(0, 2, 0, 8)
                };

                if (state.Holders.Count > 0)
                {
                    bodyStack.Widgets.Add(CreateLabel($"当前在任（{state.Holders.Count} 人）", MyraSkin.FontSizeBody, MyraSkin.TextTitle));
                    bodyStack.Widgets.Add(BuildCardGrid(state.Holders.Select(h => this.CreateHolderCard(h, cardW)).ToList()));
                    bodyStack.Widgets.Add(CreateSectionDivider());
                }

                if (!state.Unlocked)
                {
                    this.AppendPreviewCards(bodyStack, members, state.Holders, cardW);
                }
                else if (!state.SeatFull && !state.TierQuotaFull && !state.MapLimitFull)
                {
                    if (state.Candidates.Count > 0)
                    {
                        var sortedCandidates = new List<Person>(state.Candidates);
                        bool canSortByStats = sortedCandidates.Count > 1 && HasStatConditions(this.title);
                        if (this.sortByStats && canSortByStats)
                        {
                            sortedCandidates.Sort((a, b) =>
                            {
                                int statCmp = ComputeRelevantStatScore(b, this.title).CompareTo(ComputeRelevantStatScore(a, this.title));
                                if (statCmp != 0) return statCmp;
                                return b.OfficerMerit.CompareTo(a.OfficerMerit);
                            });
                        }

                        var candHeader = new Panel { Width = gridW, Height = 26 };
                        Label candTitle = CreateLabel($"可授予人选（{sortedCandidates.Count} 人）", MyraSkin.FontSizeBody, MyraSkin.TextTitle);
                        candTitle.HorizontalAlignment = HorizontalAlignment.Left;
                        candTitle.VerticalAlignment = VerticalAlignment.Center;
                        candHeader.Widgets.Add(candTitle);

                        if (canSortByStats)
                        {
                            var sortRow = new HorizontalStackPanel
                            {
                                Spacing = 6,
                                HorizontalAlignment = HorizontalAlignment.Right,
                                VerticalAlignment = VerticalAlignment.Center
                            };
                            sortRow.Widgets.Add(this.CreateSortChip("按功绩", !this.sortByStats, () =>
                            {
                                if (this.sortByStats)
                                {
                                    this.sortByStats = false;
                                    this.Rebuild();
                                }
                            }));
                            sortRow.Widgets.Add(this.CreateSortChip("按属性", this.sortByStats, () =>
                            {
                                if (!this.sortByStats)
                                {
                                    this.sortByStats = true;
                                    this.Rebuild();
                                }
                            }));
                            candHeader.Widgets.Add(sortRow);
                        }

                        bodyStack.Widgets.Add(candHeader);
                        bodyStack.Widgets.Add(BuildCardGrid(sortedCandidates.Select(c => this.CreateCandidateCard(c, cardW)).ToList()));
                    }
                    else
                    {
                        this.AppendNearMissOnly(bodyStack, members, state.Holders, cardW);
                    }
                }

                var viewer = new ScrollViewer
                {
                    Content = bodyStack,
                    ShowHorizontalScrollBar = false,
                    Width = innerW,
                    Height = scrollH
                };
                this.dragViewers.Add(viewer);
                dialog.Widgets.Add(viewer);

                this.mask.Widgets.Add(dialog);
            }

            private static Widget BuildCardGrid(List<Widget> cards)
            {
                var grid = new VerticalStackPanel
                {
                    Spacing = PickerCardGapY
                };
                HorizontalStackPanel row = null;
                for (int i = 0; i < cards.Count; i++)
                {
                    if (row == null || row.Widgets.Count >= PickerCardCols)
                    {
                        row = new HorizontalStackPanel { Spacing = PickerCardGapX };
                        grid.Widgets.Add(row);
                    }
                    row.Widgets.Add(cards[i]);
                }
                return grid;
            }

            private Widget CreatePortraitWithOfficeBadge(Person person, int size, Color borderColor, bool highlightReplace)
            {
                Person captured = person;
                var box = new Panel
                {
                    Width = size,
                    Height = size
                };

                var avatarBtn = new Button
                {
                    Width = size,
                    Height = size,
                    Content = new Image
                    {
                        Renderable = new DiplomacyDialog.PortraitImage(captured, PortraitSize.Medium, size - 2, size - 2, lazyLoad: true)
                    },
                    Background = new FrameBrush(SubStripFillColor, borderColor, false),
                    OverBackground = new FrameBrush(SubStripFillColor, MyraSkin.TextHighlight, false)
                };
                avatarBtn.Click += (s, e) =>
                {
                    if (this.dragDistance <= DragThreshold) PersonDetailDialog.Show(captured, false);
                };
                box.Widgets.Add(avatarBtn);

                // 半身像底部压一条深色半透明条展示现有官爵
                string officeText = FormatCurrentOfficeSummary(captured, this.title, size - 10, out bool hasConflict, out bool hasAnyOffice);
                Color officeColor = (highlightReplace && hasConflict)
                    ? MyraSkin.TextWarning
                    : hasAnyOffice ? MyraSkin.TextHighlight : MyraSkin.TextSecondary;
                var strip = new Panel
                {
                    Width = size - 2,
                    Height = 20,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Margin = new Thickness(0, 0, 0, 1),
                    Background = new SolidBrush(BadgeOverlayColor)
                };
                Label officeLbl = CreateLabel(officeText, MyraSkin.FontSizeMicro, officeColor);
                officeLbl.HorizontalAlignment = HorizontalAlignment.Center;
                officeLbl.VerticalAlignment = VerticalAlignment.Center;
                strip.Widgets.Add(officeLbl);
                box.Widgets.Add(strip);

                return box;
            }

            private Widget CreateSortChip(string text, bool active, Action onClick)
            {
                IBrush bg = active
                    ? new FrameBrush(CardSelectedFill, MyraSkin.TextHighlight, false)
                    : new FrameBrush(CardIdleFill, SoftDividerColor, false);
                Label lbl = CreateLabel(text, MyraSkin.FontSizeMicro, active ? MyraSkin.TextHighlight : MyraSkin.TextSecondary);
                lbl.HorizontalAlignment = HorizontalAlignment.Center;
                lbl.VerticalAlignment = VerticalAlignment.Center;
                Button chip = CreateFlatButton(lbl, 60, 24, bg);
                chip.Click += (s, e) => onClick();
                return chip;
            }

            private Widget CreateHolderCard(Person holder, int width)
            {
                int innerW = width - 16;
                var stack = new VerticalStackPanel
                {
                    Width = innerW,
                    Spacing = 4
                };

                stack.Widgets.Add(this.CreatePortraitWithOfficeBadge(holder, innerW, GoldDim, highlightReplace: false));
                stack.Widgets.Add(CreateNameCityRow(holder, innerW, MyraSkin.TextHighlight));
                stack.Widgets.Add(CreateLabel(FormatMeritOrFameLine(holder, this.title), MyraSkin.FontSizeMicro, MyraSkin.TextPrimary));
                stack.Widgets.Add(CreateLabel(TrimToWidth(FormatRelevantStats(holder, this.title), TextManager.GetFont(MyraSkin.FontSizeMicro), innerW), MyraSkin.FontSizeMicro, MyraSkin.TextSecondary));

                if (this.canOperate)
                {
                    Button dismissBtn = MyraSkin.CreateButton("免除", innerW, out Label dLbl);
                    dismissBtn.Margin = new Thickness(0, 2, 0, 0);
                    WireConfirmDismissButton(dismissBtn, dLbl, "确认免除", () =>
                    {
                        holder.RemoveTitle(this.title);
                        this.onChanged?.Invoke();
                        this.Rebuild();
                    });
                    stack.Widgets.Add(dismissBtn);
                }

                var card = new Panel
                {
                    Width = width,
                    Padding = new Thickness(8),
                    Background = new FrameBrush(CardSelectedFill, GoldDim, false)
                };
                card.Widgets.Add(stack);
                return card;
            }

            private Widget CreateCandidateCard(Person cand, int width)
            {
                int innerW = width - 16;
                var stack = new VerticalStackPanel
                {
                    Width = innerW,
                    Spacing = 4
                };

                stack.Widgets.Add(this.CreatePortraitWithOfficeBadge(cand, innerW, LineColor, highlightReplace: true));
                stack.Widgets.Add(CreateNameCityRow(cand, innerW, MyraSkin.TextPrimary));
                stack.Widgets.Add(CreateLabel(FormatMeritOrFameLine(cand, this.title), MyraSkin.FontSizeMicro, MyraSkin.TextHighlight));
                stack.Widgets.Add(CreateLabel(TrimToWidth(FormatRelevantStats(cand, this.title), TextManager.GetFont(MyraSkin.FontSizeMicro), innerW), MyraSkin.FontSizeMicro, MyraSkin.TextSecondary));

                if (this.canOperate)
                {
                    Button appointBtn = MyraSkin.CreateButton("授予", innerW, out Label aLbl);
                    aLbl.TextColor = MyraSkin.TextHighlight;
                    appointBtn.Margin = new Thickness(0, 2, 0, 0);
                    appointBtn.Click += (s, e) =>
                    {
                        cand.AwardTitle(this.title);
                        this.onChanged?.Invoke();
                        // 多席位官职仍有空位与人选时留在弹窗内继续授予；已满或单席则自动收起
                        SeatState after = EvaluateSeat(this.faction, this.title, GetFactionMembers(this.faction));
                        if (after.CanAppointNow)
                        {
                            this.Rebuild();
                        }
                        else
                        {
                            this.Close();
                        }
                    };
                    stack.Widgets.Add(appointBtn);
                }

                var card = new Panel
                {
                    Width = width,
                    Padding = new Thickness(8),
                    Background = new FrameBrush(CardIdleFill, SoftDividerColor, false)
                };
                card.Widgets.Add(stack);
                return card;
            }

            private void AppendPreviewCards(VerticalStackPanel bodyStack, List<Person> members, List<Person> holders, int cardW)
            {
                var qualified = new List<Person>();
                var nearMiss = new List<(Person Person, List<string> Gaps)>();
                this.CollectPreviewGroups(members, holders, qualified, nearMiss);

                if (qualified.Count > 0)
                {
                    bodyStack.Widgets.Add(CreateLabel($"个人条件已满足（{qualified.Count} 人）", MyraSkin.FontSizeBody, MyraSkin.TextTitle));
                    bodyStack.Widgets.Add(BuildCardGrid(qualified.Select(p => this.CreateQualifiedPreviewCard(p, cardW)).ToList()));
                }

                // 已有足够已达标人选（>=4人）时不再塞入未达标人选，避免冗杂
                if (qualified.Count < 4 && nearMiss.Count > 0)
                {
                    if (qualified.Count > 0)
                    {
                        bodyStack.Widgets.Add(CreateSectionDivider());
                    }
                    int maxNear = qualified.Count == 0 ? 8 : Math.Max(4, 8 - qualified.Count);
                    var shown = nearMiss.Take(maxNear).ToList();
                    bodyStack.Widgets.Add(CreateLabel($"接近达标（{shown.Count} 人）", MyraSkin.FontSizeBody, MyraSkin.TextTitle));
                    bodyStack.Widgets.Add(BuildCardGrid(shown.Select(x => this.CreateNearMissCard(x.Person, x.Gaps, cardW)).ToList()));
                }

                if (qualified.Count == 0 && nearMiss.Count == 0)
                {
                    bodyStack.Widgets.Add(CreateLabel("当前全势力尚无接近此职位条件的人物。", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary));
                }
            }

            private void AppendNearMissOnly(VerticalStackPanel bodyStack, List<Person> members, List<Person> holders, int cardW)
            {
                var qualified = new List<Person>();
                var nearMiss = new List<(Person Person, List<string> Gaps)>();
                this.CollectPreviewGroups(members, holders, qualified, nearMiss);

                if (nearMiss.Count == 0)
                {
                    bodyStack.Widgets.Add(CreateLabel("当前全势力尚无接近此职位条件的人物。", MyraSkin.FontSizeCaption, MyraSkin.TextSecondary));
                    return;
                }

                var shown = nearMiss.Take(8).ToList();
                bodyStack.Widgets.Add(CreateLabel($"接近达标（{shown.Count} 人）", MyraSkin.FontSizeBody, MyraSkin.TextTitle));
                bodyStack.Widgets.Add(BuildCardGrid(shown.Select(x => this.CreateNearMissCard(x.Person, x.Gaps, cardW)).ToList()));
            }

            private void CollectPreviewGroups(
                List<Person> members,
                List<Person> holders,
                List<Person> qualified,
                List<(Person Person, List<string> Gaps)> nearMiss)
            {
                foreach (Person p in members)
                {
                    if (p == this.faction.Leader || holders.Contains(p)) continue;
                    if (p.NvGuan && !this.title.IsFemaleOfficial) continue;
                    if (this.title.IsFemaleOfficial && !p.Sex) continue;
                    if (p.HasHigherLevelTitle(this.title)) continue;

                    var gaps = new List<string>();
                    bool allClose = true;
                    if (this.title.Conditions != null)
                    {
                        foreach (Condition c in this.title.Conditions)
                        {
                            if (c == null || c.Kind == null) continue;
                            if (HiddenConditionKindIds.Contains(c.Kind.ID)) continue;
                            if (!c.CheckCondition(p))
                            {
                                gaps.Add(FormatConditionGap(c, p));
                                if (!IsConditionCloseEnough(c, p))
                                {
                                    allClose = false;
                                }
                            }
                        }
                    }

                    if (gaps.Count == 0)
                    {
                        qualified.Add(p);
                    }
                    else if (allClose && gaps.Count <= 2)
                    {
                        nearMiss.Add((p, gaps));
                    }
                }

                qualified.Sort((a, b) =>
                {
                    int meritCmp = b.OfficerMerit.CompareTo(a.OfficerMerit);
                    return meritCmp != 0 ? meritCmp : b.Merit.CompareTo(a.Merit);
                });
                nearMiss.Sort((a, b) =>
                {
                    int missCmp = a.Gaps.Count.CompareTo(b.Gaps.Count);
                    if (missCmp != 0) return missCmp;
                    return b.Person.OfficerMerit.CompareTo(a.Person.OfficerMerit);
                });
            }

            private static bool IsConditionCloseEnough(Condition c, Person p)
            {
                int target = c.GetIntParam();
                return c.Kind.ID switch
                {
                    150 => target - p.Strength <= 10,
                    160 => target - p.Command <= 10,
                    170 => target - p.Intelligence <= 10,
                    180 => target - p.Politics <= 10,
                    190 => target - p.Glamour <= 10,
                    300 => p.Reputation * 2 >= target,
                    310 => p.OfficerMerit * 2 >= target,
                    _ => true
                };
            }

            private Widget CreateQualifiedPreviewCard(Person p, int width)
            {
                int innerW = width - 16;
                var stack = new VerticalStackPanel
                {
                    Width = innerW,
                    Spacing = 4
                };

                stack.Widgets.Add(this.CreatePortraitWithOfficeBadge(p, innerW, MyraSkin.TextFriendly * 0.7f, highlightReplace: false));
                stack.Widgets.Add(CreateNameCityRow(p, innerW, MyraSkin.TextPrimary));
                stack.Widgets.Add(CreateLabel(FormatMeritOrFameLine(p, this.title), MyraSkin.FontSizeMicro, MyraSkin.TextHighlight));
                stack.Widgets.Add(CreateLabel(TrimToWidth(FormatRelevantStats(p, this.title), TextManager.GetFont(MyraSkin.FontSizeMicro), innerW), MyraSkin.FontSizeMicro, MyraSkin.TextSecondary));

                var card = new Panel
                {
                    Width = width,
                    Padding = new Thickness(8),
                    Background = new FrameBrush(CardIdleFill, MyraSkin.TextFriendly * 0.45f, false)
                };
                card.Widgets.Add(stack);
                return card;
            }

            private Widget CreateNearMissCard(Person p, List<string> gaps, int width)
            {
                int innerW = width - 16;
                var stack = new VerticalStackPanel
                {
                    Width = innerW,
                    Spacing = 4
                };

                stack.Widgets.Add(this.CreatePortraitWithOfficeBadge(p, innerW, SoftDividerColor, highlightReplace: false));
                stack.Widgets.Add(CreateNameCityRow(p, innerW, MyraSkin.TextPrimary));

                SpriteFontBase microFont = TextManager.GetFont(MyraSkin.FontSizeMicro);
                int maxLines = Math.Min(2, gaps.Count);
                for (int i = 0; i < maxLines; i++)
                {
                    stack.Widgets.Add(CreateLabel(TrimToWidth(gaps[i], microFont, innerW), MyraSkin.FontSizeMicro, MyraSkin.TextHostile));
                }
                if (maxLines == 1)
                {
                    stack.Widgets.Add(CreateLabel(FormatMeritOrFameLine(p, this.title), MyraSkin.FontSizeMicro, MyraSkin.TextSecondary));
                }

                var card = new Panel
                {
                    Width = width,
                    Padding = new Thickness(8),
                    Background = new FrameBrush(CardBlockedFill, SoftDividerColor, false)
                };
                card.Widgets.Add(stack);
                return card;
            }

            private static Widget CreateNameCityRow(Person p, int width, Color nameColor)
            {
                var row = new Panel { Width = width, Height = 21 };
                SpriteFontBase bodyFont = TextManager.GetFont(MyraSkin.FontSizeBody);
                SpriteFontBase microFont = TextManager.GetFont(MyraSkin.FontSizeMicro);
                string loc = p.Location ?? "";
                int locW = (int)Math.Ceiling(microFont.MeasureString(loc).X);

                Label nameLbl = CreateLabel(TrimToWidth(p.Name, bodyFont, Math.Max(48, width - locW - 6)), MyraSkin.FontSizeBody, nameColor);
                nameLbl.HorizontalAlignment = HorizontalAlignment.Left;
                nameLbl.VerticalAlignment = VerticalAlignment.Center;
                row.Widgets.Add(nameLbl);

                Label locLbl = CreateLabel(loc, MyraSkin.FontSizeMicro, MyraSkin.TextSecondary);
                locLbl.HorizontalAlignment = HorizontalAlignment.Right;
                locLbl.VerticalAlignment = VerticalAlignment.Center;
                row.Widgets.Add(locLbl);
                return row;
            }

            private static string FormatMeritOrFameLine(Person p, Title targetTitle)
            {
                if (targetTitle.IsFemaleOfficial)
                {
                    return $"名声 {p.Reputation:#,0} · 魅 {p.Glamour}";
                }
                return $"功绩 {p.OfficerMerit:#,0}";
            }

            private static string FormatCurrentOfficeSummary(Person p, Title targetTitle, int maxWidth, out bool hasConflict, out bool hasAnyOffice)
            {
                Title curOfficial = null;
                Title curPeerage = null;
                Title curFemale = null;
                foreach (Title t in p.RealTitles)
                {
                    if (t == null) continue;
                    if (t.IsOfficialPost && (curOfficial == null || t.Level > curOfficial.Level)) curOfficial = t;
                    else if (t.IsPeerage && (curPeerage == null || t.Level > curPeerage.Level)) curPeerage = t;
                    else if (t.IsFemaleOfficial && (curFemale == null || t.Level > curFemale.Level)) curFemale = t;
                }

                Title conflict = FindConflictingTitle(p, targetTitle);
                hasConflict = conflict != null;

                var ordered = new List<string>();
                if (targetTitle.IsOfficialPost)
                {
                    if (curOfficial != null) ordered.Add(curOfficial.Name);
                    if (curPeerage != null) ordered.Add(curPeerage.Name);
                }
                else if (targetTitle.IsPeerage)
                {
                    if (curPeerage != null) ordered.Add(curPeerage.Name);
                    if (curOfficial != null) ordered.Add(curOfficial.Name);
                }
                else if (targetTitle.IsFemaleOfficial)
                {
                    if (curFemale != null) ordered.Add(curFemale.Name);
                    if (curOfficial != null) ordered.Add(curOfficial.Name);
                    if (curPeerage != null) ordered.Add(curPeerage.Name);
                }

                hasAnyOffice = ordered.Count > 0;
                if (!hasAnyOffice)
                {
                    return "无官爵";
                }

                SpriteFontBase font = TextManager.GetFont(MyraSkin.FontSizeMicro);
                if (ordered.Count >= 2)
                {
                    string combined = $"{ordered[0]}·{ordered[1]}";
                    if (font.MeasureString(combined).X <= maxWidth)
                    {
                        return combined;
                    }
                }
                return TrimToWidth(ordered[0], font, maxWidth);
            }

            private static string FormatConditionGap(Condition c, Person p)
            {
                int target = c.GetIntParam();
                return c.Kind.ID switch
                {
                    150 => $"武勇 {p.Strength}/{target}",
                    160 => $"统率 {p.Command}/{target}",
                    170 => $"智谋 {p.Intelligence}/{target}",
                    180 => $"政治 {p.Politics}/{target}",
                    190 => $"魅力 {p.Glamour}/{target}",
                    300 => $"名声 {p.Reputation:#,0}/{target:#,0}",
                    310 => $"功绩 {p.OfficerMerit:#,0}/{target:#,0}",
                    _ => c.Name
                };
            }

            private static string FormatRelevantStats(Person p, Title title)
            {
                var parts = new List<string>();
                var seen = new HashSet<int>();
                if (title.Conditions != null)
                {
                    foreach (Condition c in title.Conditions)
                    {
                        if (c == null || c.Kind == null || !seen.Add(c.Kind.ID)) continue;
                        switch (c.Kind.ID)
                        {
                            case 160: parts.Add($"统 {p.Command}"); break;
                            case 150: parts.Add($"武 {p.Strength}"); break;
                            case 170: parts.Add($"智 {p.Intelligence}"); break;
                            case 180: parts.Add($"政 {p.Politics}"); break;
                            case 190: parts.Add($"魅 {p.Glamour}"); break;
                            case 300: parts.Add($"名声 {p.Reputation:#,0}"); break;
                        }
                    }
                }
                if (parts.Count == 0)
                {
                    parts.Add($"统 {p.Command}");
                    parts.Add($"武 {p.Strength}");
                    parts.Add($"智 {p.Intelligence}");
                    parts.Add($"政 {p.Politics}");
                }
                return string.Join(" · ", parts);
            }

            private void Desktop_TouchDown(object sender, MyraEventArgs args)
            {
                this.dragDistance = 0;
                this.dragLastY = null;
                this.dragViewer = null;
                Point? pos = MyraUI.Desktop.TouchPosition;
                if (!pos.HasValue || !MyraUI.IsTop(this.root)) return;
                foreach (ScrollViewer viewer in this.dragViewers)
                {
                    if (IsShown(viewer) && viewer.ContainsGlobalPoint(pos.Value))
                    {
                        this.dragViewer = viewer;
                        this.dragLastY = pos.Value.Y;
                        break;
                    }
                }
            }

            private void Desktop_TouchMoved(object sender, MyraEventArgs args)
            {
                Point? pos = MyraUI.Desktop.TouchPosition;
                if (!this.dragLastY.HasValue || !pos.HasValue || this.dragViewer == null) return;
                int delta = pos.Value.Y - this.dragLastY.Value;
                this.dragLastY = pos.Value.Y;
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
        }

        #endregion

        #region 工具方法与拖拽滚动

        private static string FormatTierName(int level)
        {
            return level switch
            {
                10 => "十阶",
                9 => "九阶",
                8 => "八阶",
                7 => "七阶",
                6 => "六阶",
                5 => "五阶",
                4 => "四阶",
                3 => "三阶",
                2 => "二阶",
                1 => "一阶",
                _ => level + "阶"
            };
        }

        private static void AddLine(Panel canvas, int x, int y, int width, int height, Color color)
        {
            var line = new Panel
            {
                Left = x,
                Top = y,
                Width = Math.Max(1, width),
                Height = Math.Max(1, height),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Background = new SolidBrush(color)
            };
            canvas.Widgets.Add(line);
        }

        private static void Place(Panel canvas, Widget widget, int x, int y)
        {
            widget.Left = x;
            widget.Top = y;
            widget.HorizontalAlignment = HorizontalAlignment.Left;
            widget.VerticalAlignment = VerticalAlignment.Top;
            canvas.Widgets.Add(widget);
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

        private void Desktop_TouchDown(object sender, MyraEventArgs args)
        {
            this.dragDistance = 0;
            this.dragLastY = null;
            this.dragViewer = null;
            Point? pos = MyraUI.Desktop.TouchPosition;
            if (!pos.HasValue || !MyraUI.IsTop(this.root)) return;
            this.popover?.HideIfOutside(pos.Value);
            foreach (ScrollViewer viewer in this.dragViewers)
            {
                if (IsShown(viewer) && viewer.ContainsGlobalPoint(pos.Value))
                {
                    this.dragViewer = viewer;
                    this.dragLastY = pos.Value.Y;
                    break;
                }
            }
        }

        private void Desktop_TouchMoved(object sender, MyraEventArgs args)
        {
            Point? pos = MyraUI.Desktop.TouchPosition;
            if (!this.dragLastY.HasValue || !pos.HasValue || this.dragViewer == null) return;
            int delta = pos.Value.Y - this.dragLastY.Value;
            this.dragLastY = pos.Value.Y;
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

        #endregion
    }
}
