using GameGlobal;
using GameManager;
using GameObjects;
using GameObjects.ArchitectureDetail;
using Microsoft.Xna.Framework;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using System;

namespace WorldOfTheThreeKingdoms.GameScreens
{
    /// <summary>
    /// 城池操作确认弹窗（战时犒赏、紧急抢修、设施急建、停止施工、拆除设施）：
    /// 底板与按钮统一沿用游戏的通用贴图（MyraSkin.PanelBackground / Button），内容采用分区卡片排版。
    /// </summary>
    internal static class ArchitectureActionConfirmDialog
    {
        private const int DialogWidth = 468;
        private const int DialogPaddingX = 28;
        private const int DialogPaddingTop = 7;
        private const int DialogPaddingBottom = 26;
        private const int TitleRowHeight = 34;
        private const int ContentWidth = DialogWidth - 2 * DialogPaddingX;
        private const int CardGap = 12;
        private const int CardRowGap = 10;
        private const int CardWidth = (ContentWidth - CardGap) / 2;
        private const int CardHeight = 40;
        private const int CardPaddingX = 14;
        private const int ButtonWidth = 132;
        private const int ButtonSpacing = 28;
        private const int WartimeCooldownDays = 30;

        private static readonly Color OverlayColor = new Color(0, 0, 0, 140);
        private static readonly Color BarBlueColor = new Color(0x5E, 0x9C, 0xC8);
        private static readonly IBrush DividerBrush = new SolidBrush(MyraWidgets.LineColor * 0.55f);
        private static readonly IBrush CardBrush = new MyraWidgets.FrameBrush(MyraSkin.ListRowColor, MyraWidgets.LineColor * 0.5f, false);
        private static readonly IBrush NoteCardBrush = new MyraWidgets.FrameBrush(MyraSkin.ListRowColor, MyraWidgets.LineColor * 0.4f, false);
        private static readonly IBrush WarningCardBrush = new MyraWidgets.FrameBrush(MyraSkin.ListRowColor, MyraSkin.TextWarning * 0.65f, false);

        public static void ShowWartimeFeast(Architecture arch, Action onDone, bool standalone = false)
        {
            if (arch == null || !arch.WartimeFeastAvail())
            {
                return;
            }

            arch.GetWartimeFeastCost(out int fundCost, out int foodCost, out int combatSquads, out int totalSoldiers);
            bool hasLoyaltyTarget = HasLoyaltyTarget(arch);
            bool hasMorale = arch.Kind != null && arch.Kind.HasMorale;

            ShowStructuredDialog(
                title: "战时犒赏",
                subtitle: $"是否在「{arch.Name}」大犒三军？",
                confirmText: "确认犒赏",
                confirmTextColor: MyraSkin.TextHighlight,
                standalone: standalone,
                buildBody: body =>
                {
                    // 区域 1：犒赏消耗
                    body.Widgets.Add(CreateSectionHeader("犒赏消耗"));
                    body.Widgets.Add(MyraWidgets.CreateSpacer(10));
                    body.Widgets.Add(CreateThreeColumns(
                        ("资金", fundCost.ToString("#,0"), MyraSkin.TextHighlight),
                        ("粮草", foodCost.ToString("#,0"), MyraSkin.TextHighlight),
                        ("冷却时间", $"{WartimeCooldownDays} 天", MyraSkin.TextPrimary)));
                    body.Widgets.Add(CreateDivider(16, 14));

                    // 区域 2：部队效果
                    string armySummary = combatSquads > 0
                        ? $"{combatSquads} 支部队 · {totalSoldiers:#,0} 人"
                        : "城内暂无部队";
                    body.Widgets.Add(CreateSectionHeader("部队效果", armySummary, combatSquads > 0 ? MyraSkin.TextSecondary : MyraSkin.TextDisabled));
                    body.Widgets.Add(MyraWidgets.CreateSpacer(10));

                    if (combatSquads > 0)
                    {
                        body.Widgets.Add(CreateEffectCardRow(
                            ("士气", "+20", MyraSkin.TextFriendly),
                            ("战意", "+20", MyraSkin.TextFriendly)));
                        body.Widgets.Add(MyraWidgets.CreateSpacer(CardRowGap));
                        string healText = arch.HasTeaMedicineAccess() ? "50% (茶药)" : "30%";
                        body.Widgets.Add(CreateEffectCardRow(
                            ("疲劳", "-15", MyraSkin.TextFriendly),
                            ("伤兵立愈", healText, MyraSkin.TextFriendly)));
                    }
                    else
                    {
                        body.Widgets.Add(CreateNoteCard("当前城内无驻守作战部队，本次仅生效城池效果", MyraSkin.TextSecondary, NoteCardBrush));
                    }

                    // 区域 3：城池效果（与上方 2 列卡片文字左右对齐）
                    body.Widgets.Add(MyraWidgets.CreateSpacer(16));
                    body.Widgets.Add(CreateSectionHeader("城池效果"));
                    body.Widgets.Add(MyraWidgets.CreateSpacer(8));
                    body.Widgets.Add(CreateInlinePairRow(
                        ("武将忠诚", hasLoyaltyTarget ? "+5" : "—", hasLoyaltyTarget ? MyraSkin.TextFriendly : MyraSkin.TextDisabled),
                        ("城池民心", hasMorale ? "+10" : "—", hasMorale ? MyraSkin.TextFriendly : MyraSkin.TextDisabled)));
                },
                onConfirm: () =>
                {
                    if (arch.ExecuteWartimeFeast(out _, out _, out _))
                    {
                        onDone?.Invoke();
                    }
                });
        }

        public static void ShowEmergencyRepair(Architecture arch, Action onDone, bool standalone = false)
        {
            if (arch == null || !arch.EmergencyRepairAvail())
            {
                return;
            }

            arch.GetEmergencyRepairCost(out int restoreAmount, out int fundCost);
            int beforeEndurance = arch.Endurance;
            int ceiling = arch.EnduranceCeiling;
            int afterEndurance = Math.Min(ceiling, beforeEndurance + restoreAmount);
            int afterPercent = ceiling > 0 ? (int)Math.Round(100.0 * afterEndurance / ceiling) : 100;

            ShowStructuredDialog(
                title: "紧急抢修",
                subtitle: $"是否立即抢修「{arch.Name}」城防？",
                confirmText: "确认抢修",
                confirmTextColor: MyraSkin.TextHighlight,
                standalone: standalone,
                buildBody: body =>
                {
                    // 区域 1：抢修消耗
                    body.Widgets.Add(CreateSectionHeader("抢修消耗"));
                    body.Widgets.Add(MyraWidgets.CreateSpacer(10));
                    body.Widgets.Add(CreateThreeColumns(
                        ("资金", fundCost.ToString("#,0"), MyraSkin.TextHighlight),
                        ("现有资金", arch.Fund.ToString("#,0"), MyraSkin.TextPrimary),
                        ("冷却时间", $"{WartimeCooldownDays} 天", MyraSkin.TextPrimary)));
                    body.Widgets.Add(CreateDivider(16, 14));

                    // 区域 2：抢修效果
                    body.Widgets.Add(CreateSectionHeader(
                        "城防恢复",
                        $"{beforeEndurance:#,0} → {afterEndurance:#,0} / {ceiling:#,0}",
                        MyraSkin.TextSecondary));
                    body.Widgets.Add(MyraWidgets.CreateSpacer(10));
                    body.Widgets.Add(CreateEffectCardRow(
                        ("耐久恢复", $"+{restoreAmount:#,0}", MyraSkin.TextFriendly),
                        ("修后完好", $"{afterPercent}%", MyraSkin.TextFriendly)));
                    body.Widgets.Add(MyraWidgets.CreateSpacer(10));
                    body.Widgets.Add(CreateEnduranceBar(ContentWidth, 8, beforeEndurance, ceiling));
                },
                onConfirm: () =>
                {
                    if (arch.ExecuteEmergencyRepair(out _, out _))
                    {
                        onDone?.Invoke();
                    }
                });
        }

        public static void ShowRushBuild(Architecture arch, Action onDone, bool standalone = false)
        {
            if (arch == null || !arch.RushBuildFacilityAvail())
            {
                return;
            }

            int cost = arch.GetRushBuildFacilityFundCost();
            int afterFund = Math.Max(0, arch.Fund - cost);
            int daysLeft = arch.BuildingDaysLeft * Session.Parameters.DayInTurn;
            string name = arch.BuildingFacilityName;
            string actionLabel = arch.IsUpgradingFacility ? "升级" : "建造";

            ShowStructuredDialog(
                title: "设施急建",
                subtitle: $"是否加急完成「{name}」的{actionLabel}？",
                confirmText: "确认急建",
                confirmTextColor: MyraSkin.TextHighlight,
                standalone: standalone,
                buildBody: body =>
                {
                    // 区域 1：急建消耗
                    body.Widgets.Add(CreateSectionHeader("急建消耗"));
                    body.Widgets.Add(MyraWidgets.CreateSpacer(10));
                    body.Widgets.Add(CreateThreeColumns(
                        ("加急资金", cost.ToString("#,0"), MyraSkin.TextHighlight),
                        ("现有资金", arch.Fund.ToString("#,0"), MyraSkin.TextPrimary),
                        ("余后资金", afterFund.ToString("#,0"), MyraSkin.TextSecondary)));
                    body.Widgets.Add(CreateDivider(16, 14));

                    // 区域 2：急建效果
                    body.Widgets.Add(CreateSectionHeader("工程效果", arch.Name, MyraSkin.TextSecondary));
                    body.Widgets.Add(MyraWidgets.CreateSpacer(10));
                    body.Widgets.Add(CreateEffectCardRow(
                        ("节省工期", $"{daysLeft} 天", MyraSkin.TextFriendly),
                        ("工程进度", "立即完工", MyraSkin.TextFriendly)));
                },
                onConfirm: () =>
                {
                    if (arch.ExecuteRushBuildFacility(out _, out _))
                    {
                        onDone?.Invoke();
                    }
                });
        }

        public static void ShowStopBuilding(Architecture arch, string displayName, FacilityKindLevel targetLevel, bool isUpgrading, Action onConfirm)
        {
            if (arch == null || targetLevel == null || !arch.StopBuildingFacilityAvail())
            {
                return;
            }

            int totalDays = Math.Max(1, targetLevel.Days);
            int refund = (int)(arch.GetFacilityFundCost(targetLevel) * 0.5 * arch.BuildingDaysLeft / totalDays);
            int daysLeft = arch.BuildingDaysLeft * Session.Parameters.DayInTurn;
            string title = isUpgrading ? "停止升级" : "停止建造";
            string subtitle = isUpgrading
                ? $"是否停止升级「{displayName} → Lv{targetLevel.Level}」？"
                : $"是否停止建造「{displayName}」？";
            string note = isUpgrading
                ? "升级进度将被取消，原设施及其效果将保持不变。"
                : "建造进度将被取消，并按剩余工期比例退还部分资金。";

            ShowStructuredDialog(
                title: title,
                subtitle: subtitle,
                confirmText: "确认停工",
                confirmTextColor: MyraSkin.TextWarning,
                standalone: false,
                buildBody: body =>
                {
                    body.Widgets.Add(CreateSectionHeader("停工结算"));
                    body.Widgets.Add(MyraWidgets.CreateSpacer(10));
                    body.Widgets.Add(CreateThreeColumns(
                        ("退还资金", refund.ToString("#,0"), MyraSkin.TextHighlight),
                        ("剩余工期", $"{daysLeft} 天", MyraSkin.TextPrimary),
                        ("原设施", isUpgrading ? "保留" : "无", isUpgrading ? MyraSkin.TextFriendly : MyraSkin.TextSecondary)));
                    body.Widgets.Add(CreateDivider(16, 14));

                    body.Widgets.Add(CreateSectionHeader("停工说明"));
                    body.Widgets.Add(MyraWidgets.CreateSpacer(10));
                    body.Widgets.Add(CreateNoteCard(note, MyraSkin.TextSecondary, NoteCardBrush));
                },
                onConfirm: onConfirm);
        }

        public static void ShowDemolishFacility(Architecture arch, Facility facility, string displayName, Action onConfirm)
        {
            if (arch == null || facility == null || !arch.CanRemoveFacility(facility))
            {
                return;
            }

            int monthlyMaintenance = facility.MaintenanceCost * 30;

            ShowStructuredDialog(
                title: "拆除设施",
                subtitle: $"是否拆除「{displayName}」？",
                confirmText: "确认拆除",
                confirmTextColor: MyraSkin.TextWarning,
                standalone: false,
                buildBody: body =>
                {
                    body.Widgets.Add(CreateSectionHeader("拆除变更", arch.Name, MyraSkin.TextSecondary));
                    body.Widgets.Add(MyraWidgets.CreateSpacer(10));
                    body.Widgets.Add(CreateEffectCardRow(
                        ("释放空间", $"+{facility.PositionOccupied}", MyraSkin.TextFriendly),
                        ("节省维持", monthlyMaintenance > 0 ? $"{monthlyMaintenance:#,0}/月" : "无", monthlyMaintenance > 0 ? MyraSkin.TextFriendly : MyraSkin.TextSecondary)));
                    body.Widgets.Add(MyraWidgets.CreateSpacer(14));
                    body.Widgets.Add(CreateNoteCard("拆除后设施效果将立即失效，且不退还建造费用。", MyraSkin.TextWarning, WarningCardBrush));
                },
                onConfirm: onConfirm);
        }

        private static void ShowStructuredDialog(
            string title,
            string subtitle,
            string confirmText,
            Color confirmTextColor,
            bool standalone,
            Action<VerticalStackPanel> buildBody,
            Action onConfirm)
        {
            if (standalone)
            {
                Session.MainGame.mainGameScreen.PushUndoneWork(new UndoneWorkItem(UndoneWorkKind.SubDialog, DialogKind.ArchitectureDetail));
            }

            bool closed = false;
            Action<Action> closeWith = afterClose =>
            {
                if (closed)
                {
                    return;
                }
                closed = true;
                MyraUI.Close(() =>
                {
                    if (standalone && Session.MainGame.mainGameScreen.PopUndoneWork().Kind != UndoneWorkKind.SubDialog)
                    {
                        throw new Exception("The UndoneWork is not a SubDialog.");
                    }
                    afterClose?.Invoke();
                });
            };

            var dialog = new VerticalStackPanel
            {
                Width = DialogWidth,
                Padding = new Thickness(DialogPaddingX, DialogPaddingTop, DialogPaddingX, DialogPaddingBottom),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Background = MyraSkin.PanelBackground
            };

            // 标题栏：对齐 Panel.png 的标题区，与建筑详情弹窗保持一致
            var titleRow = new Panel
            {
                Width = ContentWidth,
                Height = TitleRowHeight
            };
            Label titleLabel = CreateLabel(title, 22, MyraSkin.TextTitle, HorizontalAlignment.Center);
            titleLabel.VerticalAlignment = VerticalAlignment.Center;
            titleRow.Widgets.Add(titleLabel);
            dialog.Widgets.Add(titleRow);

            // 副标题与顶部分割线
            dialog.Widgets.Add(MyraWidgets.CreateSpacer(10));
            dialog.Widgets.Add(CreateLabel(subtitle, 18, MyraSkin.TextPrimary, HorizontalAlignment.Center));
            dialog.Widgets.Add(CreateDivider(14, 14));

            // 业务分区内容
            buildBody(dialog);

            // 底部分割线与通用贴图按钮
            dialog.Widgets.Add(CreateDivider(16, 18));
            var buttons = new HorizontalStackPanel
            {
                Spacing = ButtonSpacing,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            Button confirmButton = MyraSkin.CreateButton(confirmText, ButtonWidth, out Label okLabel);
            okLabel.TextColor = confirmTextColor;
            confirmButton.Click += (sender, args) => closeWith(onConfirm);

            Button cancelButton = MyraSkin.CreateButton("取消", ButtonWidth, out _);
            cancelButton.Click += (sender, args) => closeWith(null);

            buttons.Widgets.Add(confirmButton);
            buttons.Widgets.Add(cancelButton);
            dialog.Widgets.Add(buttons);

            var overlay = new Panel
            {
                Background = new SolidBrush(OverlayColor)
            };
            overlay.Widgets.Add(dialog);
            MyraUI.Show(overlay, () => closeWith(null));
        }

        private static bool HasLoyaltyTarget(Architecture arch)
        {
            foreach (Person p in arch.Persons)
            {
                if (p != null && !p.IsFactionLeader)
                {
                    return true;
                }
            }
            return false;
        }

        private static Widget CreateSectionHeader(string title, string rightText = null, Color? rightColor = null)
        {
            var row = new Panel
            {
                Width = ContentWidth,
                Height = 24
            };
            Label titleLabel = CreateLabel(title, MyraSkin.FontSizePrimary, MyraSkin.TextTitle, HorizontalAlignment.Left);
            titleLabel.VerticalAlignment = VerticalAlignment.Center;
            row.Widgets.Add(titleLabel);

            if (!string.IsNullOrEmpty(rightText))
            {
                Label summaryLabel = CreateLabel(rightText, MyraSkin.FontSizeCaption, rightColor ?? MyraSkin.TextSecondary, HorizontalAlignment.Right);
                summaryLabel.VerticalAlignment = VerticalAlignment.Center;
                row.Widgets.Add(summaryLabel);
            }
            return row;
        }

        private static Widget CreateThreeColumns(
            (string Title, string Value, Color ValueColor) col1,
            (string Title, string Value, Color ValueColor) col2,
            (string Title, string Value, Color ValueColor) col3)
        {
            int w1 = 140;
            int w2 = 140;
            int w3 = ContentWidth - w1 - w2;
            var row = new HorizontalStackPanel
            {
                Width = ContentWidth
            };
            row.Widgets.Add(CreateMetricColumn(col1.Title, col1.Value, col1.ValueColor, w1));
            row.Widgets.Add(CreateMetricColumn(col2.Title, col2.Value, col2.ValueColor, w2));
            row.Widgets.Add(CreateMetricColumn(col3.Title, col3.Value, col3.ValueColor, w3));
            return row;
        }

        private static Widget CreateMetricColumn(string title, string value, Color valueColor, int width)
        {
            var col = new VerticalStackPanel
            {
                Width = width,
                Spacing = 4
            };
            col.Widgets.Add(CreateLabel(title, MyraSkin.FontSizeCaption, MyraSkin.TextSecondary, HorizontalAlignment.Left));
            col.Widgets.Add(CreateLabel(value, MyraSkin.FontSizeHeading, valueColor, HorizontalAlignment.Left));
            return col;
        }

        private static Widget CreateEffectCardRow(
            (string Label, string Value, Color ValueColor) left,
            (string Label, string Value, Color ValueColor) right)
        {
            var row = new HorizontalStackPanel
            {
                Width = ContentWidth,
                Spacing = CardGap
            };
            row.Widgets.Add(CreateEffectCard(left.Label, left.Value, left.ValueColor));
            row.Widgets.Add(CreateEffectCard(right.Label, right.Value, right.ValueColor));
            return row;
        }

        private static Widget CreateEffectCard(string label, string value, Color valueColor)
        {
            var card = new Panel
            {
                Width = CardWidth,
                Height = CardHeight,
                Padding = new Thickness(CardPaddingX, 0, CardPaddingX, 0),
                Background = CardBrush
            };
            Label nameLabel = CreateLabel(label, 16, MyraSkin.TextPrimary, HorizontalAlignment.Left);
            nameLabel.VerticalAlignment = VerticalAlignment.Center;
            card.Widgets.Add(nameLabel);

            Label valueLabel = CreateLabel(value, 17, valueColor, HorizontalAlignment.Right);
            valueLabel.VerticalAlignment = VerticalAlignment.Center;
            card.Widgets.Add(valueLabel);
            return card;
        }

        private static Widget CreateInlinePairRow(
            (string Label, string Value, Color ValueColor) left,
            (string Label, string Value, Color ValueColor) right)
        {
            var row = new HorizontalStackPanel
            {
                Width = ContentWidth,
                Spacing = CardGap
            };
            row.Widgets.Add(CreateInlinePairCell(left.Label, left.Value, left.ValueColor));
            row.Widgets.Add(CreateInlinePairCell(right.Label, right.Value, right.ValueColor));
            return row;
        }

        private static Widget CreateInlinePairCell(string label, string value, Color valueColor)
        {
            var cell = new Panel
            {
                Width = CardWidth,
                Height = 28,
                Padding = new Thickness(CardPaddingX, 0, CardPaddingX, 0)
            };
            Label nameLabel = CreateLabel(label, 16, MyraSkin.TextPrimary, HorizontalAlignment.Left);
            nameLabel.VerticalAlignment = VerticalAlignment.Center;
            cell.Widgets.Add(nameLabel);

            Label valueLabel = CreateLabel(value, 17, valueColor, HorizontalAlignment.Right);
            valueLabel.VerticalAlignment = VerticalAlignment.Center;
            cell.Widgets.Add(valueLabel);
            return cell;
        }

        private static Widget CreateNoteCard(string text, Color textColor, IBrush background)
        {
            var card = new Panel
            {
                Width = ContentWidth,
                Padding = new Thickness(CardPaddingX, 10, CardPaddingX, 10),
                Background = background
            };
            Label label = new Label
            {
                Text = text,
                Font = TextManager.GetFont(MyraSkin.FontSizeCaption),
                TextColor = textColor,
                Wrap = true,
                Width = ContentWidth - 2 * CardPaddingX,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            };
            card.Widgets.Add(label);
            return card;
        }

        private static Widget CreateEnduranceBar(int width, int height, int value, int max)
        {
            double rate = max <= 0 ? 0 : (double)value / max;
            Color fillColor = rate < 0.3
                ? MyraSkin.TextHostile
                : rate < 0.7 ? BarBlueColor : MyraSkin.TextFriendly;
            return MyraWidgets.CreateBar(width, height, value, max, fillColor);
        }

        private static Widget CreateDivider(int topSpace, int bottomSpace)
        {
            var holder = new Panel
            {
                Width = ContentWidth,
                Padding = new Thickness(0, topSpace, 0, bottomSpace)
            };
            holder.Widgets.Add(new Panel
            {
                Width = ContentWidth,
                Height = 1,
                Background = DividerBrush
            });
            return holder;
        }

        private static Label CreateLabel(string text, int fontSize, Color color, HorizontalAlignment alignment)
        {
            return new Label
            {
                Text = text,
                Font = TextManager.GetFont(fontSize),
                TextColor = color,
                HorizontalAlignment = alignment
            };
        }
    }
}
