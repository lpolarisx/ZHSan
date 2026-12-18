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
        Entity = 5,         // [城池] [势力] [部队] [规模] 等核心实体方框
        Person = 6,         // 武将/主官/统帅/部将/旧部等后的 [人名] 方框
        Reason = 7,         // [野心勃勃·道不同谋] 等反叛诱因方框
        ActionTag = 8,      // [应对] [建议] 处置标签
        ActionText = 9      // [应对] 之后同一行的处置建议正文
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
    /// 面向事件弹窗（FreeRichText）与 Myra 列表（年表/外交记录）的统一轻量级语义分词器：
    /// 存档与编年史保持纯中文与【】/[]方框，不写入原始颜色代码；展示层按语义自动着色。
    /// </summary>
    public static class StructuredTextParser
    {
        private static readonly HashSet<string> KnownReasonTags = new(StringComparer.Ordinal)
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

        private static readonly string[] PersonRolePrefixes =
        {
            "主官", "佐官", "武将", "部将", "统帅", "主将",
            "旧部", "联合", "连同", "太守", "刺史", "州牧", "都督", "县令"
        };

        public static bool HasStructuredMarkup(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            return text.IndexOf('【') >= 0 || text.IndexOf('[') >= 0 || text.IndexOf('\n') >= 0;
        }

        public static List<StructuredTextToken> Tokenize(string text)
        {
            var tokens = new List<StructuredTextToken>();
            if (string.IsNullOrEmpty(text)) return tokens;

            int len = text.Length;
            int i = 0;
            int plainStart = 0;
            bool inActionLine = false;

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
                    i++;
                    plainStart = i;
                    continue;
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
                        continue;
                    }
                }
                else if (ch == '[')
                {
                    int close = FindClosingBracket(text, i + 1, ']', 48);
                    if (close > i + 1)
                    {
                        FlushPlain(i);
                        string inner = text.Substring(i + 1, close - i - 1);
                        string raw = text.Substring(i, close - i + 1);
                        StructuredTextKind kind = ClassifySquareBracket(text, i, inner);
                        tokens.Add(new StructuredTextToken(kind, raw));
                        if (kind == StructuredTextKind.ActionTag)
                        {
                            inActionLine = true;
                        }
                        i = close + 1;
                        plainStart = i;
                        continue;
                    }
                }

                i++;
            }

            FlushPlain(len);
            return tokens;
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

        private static StructuredTextKind ClassifySquareBracket(string fullText, int bracketIndex, string inner)
        {
            if (inner == "应对" || inner == "建议" || inner == "处置")
            {
                return StructuredTextKind.ActionTag;
            }
            if (IsReasonTag(inner))
            {
                return StructuredTextKind.Reason;
            }
            if (IsPrecededByPersonRole(fullText, bracketIndex))
            {
                return StructuredTextKind.Person;
            }
            return StructuredTextKind.Entity;
        }

        private static bool IsReasonTag(string inner)
        {
            if (inner.StartsWith("诱因：", StringComparison.Ordinal) || inner.StartsWith("事由：", StringComparison.Ordinal))
            {
                return true;
            }
            string[] parts = inner.Split('·');
            if (parts.Length == 0) return false;
            foreach (string part in parts)
            {
                if (!KnownReasonTags.Contains(part))
                {
                    return false;
                }
            }
            return true;
        }

        private static bool IsPrecededByPersonRole(string fullText, int bracketIndex)
        {
            int end = bracketIndex;
            while (end > 0 && fullText[end - 1] == ' ') end--;
            if (end < 2) return false;

            foreach (string prefix in PersonRolePrefixes)
            {
                if (end >= prefix.Length
                    && string.Compare(fullText, end - prefix.Length, prefix, 0, prefix.Length, StringComparison.Ordinal) == 0)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
