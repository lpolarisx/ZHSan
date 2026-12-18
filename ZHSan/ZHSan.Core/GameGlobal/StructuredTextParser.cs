using System;
using System.Collections.Generic;

namespace GameGlobal
{
    public enum StructuredTextKind
    {
        Normal = 0,
        NewLine = 1,
        BadgeDanger = 2,    // 【多城叛乱】【后方反叛】【领兵反戈】【阵前倒戈】等危急事件头标
        BadgeWarning = 3,   // 【军情密报】【预警】等预警头标
        BadgeInfo = 4,      // 【旧部辞官】等其他【...】头标
        Highlight = 5,      // 仅用于少量核心专有名词（首谋、城池、目标势力），展示时去掉 []
        ActionText = 6      // 应对/建议等次级提示文本
    }

    public readonly struct StructuredTextToken
    {
        public StructuredTextKind Kind { get; }
        public string Text { get; }

        public StructuredTextToken(StructuredTextKind kind, string text)
        {
            Kind = kind;
            Text = text;
        }
    }

    /// <summary>
    /// 面向事件弹窗（FreeRichText）与 Myra 列表（年表/外交记录）的轻量级语义分词器：
    /// 保持克制配色（头标红/琥珀 + 核心实体浅金 + 正文暖白 + 次级建议淡灰），
    /// 展示层自动隐藏实体外围的 [] 符号，避免满屏方括号和过多色彩分散注意力。
    /// </summary>
    public static class StructuredTextParser
    {
        private static readonly HashSet<string> LegacyReasonTags = new(StringComparer.Ordinal)
        {
            "野心勃勃",
            "反复无常",
            "志异讨逆",
            "与主积怨",
            "道不同谋",
            "离心已显",
            "党羽众多",
            "领兵在外",
            "藩镇权重",
            "拥城自重",
            "暗蓄异志"
        };

        private static readonly string[] ActionLinePrefixes = { "应对：", "建议：", "处置：" };

        public static bool HasStructuredMarkup(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            return text.IndexOf('【') >= 0 || text.IndexOf('\n') >= 0;
        }

        public static List<StructuredTextToken> Tokenize(string text)
        {
            var tokens = new List<StructuredTextToken>();
            if (string.IsNullOrEmpty(text)) return tokens;

            bool hasBadge = text.IndexOf('【') >= 0;
            int len = text.Length;
            int i = 0;
            int plainStart = 0;
            bool inActionLine = false;
            bool atLineStart = true;

            void FlushPlain(int end)
            {
                if (end > plainStart)
                {
                    tokens.Add(new StructuredTextToken(
                        inActionLine ? StructuredTextKind.ActionText : StructuredTextKind.Normal,
                        text.Substring(plainStart, end - plainStart)));
                }
            }

            while (i < len)
            {
                char ch = text[i];

                if (ch == '\r')
                {
                    FlushPlain(i);
                    i++;
                    plainStart = i;
                    continue;
                }

                if (ch == '\n')
                {
                    FlushPlain(i);
                    tokens.Add(new StructuredTextToken(StructuredTextKind.NewLine, "\n"));
                    inActionLine = false;
                    atLineStart = true;
                    i++;
                    plainStart = i;
                    continue;
                }

                // 识别行首或空格后的「应对：/建议：/处置：」作为次级提示行
                if (hasBadge && !inActionLine && (atLineStart || (i > 0 && text[i - 1] == ' ')))
                {
                    if (StartsWithAny(text, i, ActionLinePrefixes))
                    {
                        FlushPlain(i);
                        inActionLine = true;
                        plainStart = i;
                    }
                }

                if (ch == '【')
                {
                    int close = FindClosingBracket(text, i + 1, '】', 24);
                    if (close > i + 1)
                    {
                        FlushPlain(i);
                        string inner = text.Substring(i + 1, close - i - 1);
                        string raw = text.Substring(i, close - i + 1);
                        tokens.Add(new StructuredTextToken(ClassifyBadge(inner), raw));
                        i = close + 1;
                        plainStart = i;
                        atLineStart = false;
                        continue;
                    }
                }
                else if (hasBadge && ch == '[')
                {
                    int close = FindClosingBracket(text, i + 1, ']', 48);
                    if (close > i + 1)
                    {
                        FlushPlain(i);
                        string inner = text.Substring(i + 1, close - i - 1);
                        if (inner == "应对" || inner == "建议" || inner == "处置")
                        {
                            // 兼容旧存档里的 "[应对] ..." 格式，转为简洁次级提示
                            inActionLine = true;
                            tokens.Add(new StructuredTextToken(StructuredTextKind.ActionText, inner + "："));
                            i = close + 1;
                            if (i < len && text[i] == ' ') i++;
                            plainStart = i;
                            atLineStart = false;
                            continue;
                        }

                        // 兼容旧存档里的 [野心勃勃·道不同谋]：去方括号并归入普通正文，不再另起橙色
                        StructuredTextKind kind = IsLegacyReasonTag(inner)
                            ? StructuredTextKind.Normal
                            : (inActionLine ? StructuredTextKind.ActionText : StructuredTextKind.Highlight);
                        tokens.Add(new StructuredTextToken(kind, inner));
                        i = close + 1;
                        plainStart = i;
                        atLineStart = false;
                        continue;
                    }
                }

                if (ch != ' ')
                {
                    atLineStart = false;
                }
                i++;
            }

            FlushPlain(len);
            return tokens;
        }

        private static bool StartsWithAny(string text, int index, string[] prefixes)
        {
            foreach (string p in prefixes)
            {
                if (index + p.Length <= text.Length
                    && string.Compare(text, index, p, 0, p.Length, StringComparison.Ordinal) == 0)
                {
                    return true;
                }
            }
            return false;
        }

        private static int FindClosingBracket(string text, int start, char closing, int maxSpan)
        {
            int limit = Math.Min(text.Length, start + maxSpan);
            for (int j = start; j < limit; j++)
            {
                char c = text[j];
                if (c == '\n' || c == '\r') return -1;
                if (c == closing) return j;
            }
            return -1;
        }

        private static StructuredTextKind ClassifyBadge(string inner)
        {
            if (inner.Contains("叛") || inner.Contains("反") || inner.Contains("倒戈")
                || inner.Contains("兵变") || inner.Contains("政变"))
            {
                return StructuredTextKind.BadgeDanger;
            }
            if (inner.Contains("密报") || inner.Contains("预警") || inner.Contains("警报") || inner.Contains("告急"))
            {
                return StructuredTextKind.BadgeWarning;
            }
            return StructuredTextKind.BadgeInfo;
        }

        private static bool IsLegacyReasonTag(string inner)
        {
            if (inner.StartsWith("诱因：", StringComparison.Ordinal) || inner.StartsWith("事由：", StringComparison.Ordinal))
            {
                return true;
            }
            string[] parts = inner.Split('·');
            if (parts.Length == 0) return false;
            foreach (string part in parts)
            {
                if (!LegacyReasonTags.Contains(part))
                {
                    return false;
                }
            }
            return true;
        }
    }
}
