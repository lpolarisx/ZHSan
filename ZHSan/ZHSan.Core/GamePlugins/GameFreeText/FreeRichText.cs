using GameGlobal;
using GameManager;
using GameObjects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;


namespace GameFreeText
{

    public class FreeRichText
    {
        //public FreeTextBuilder Builder;

        public Font Builder = new Font();

        public int ClientHeight;
        public int ClientWidth;
        private int currentPageIndex;
        private int currentRow;
        public Color DefaultColor;
        public Point DisplayOffset;
        public bool MultiPage;
        public bool OnePage;
        private List<int> PageIndexs;
        public int RowMargin;
        public List<SimpleText> Texts;

        public Color TitleColor;
        public Color SubTitleColor;
        public Color SubTitleColor2;
        public Color SubTitleColor3;
        public Color PositiveColor;
        public Color NegativeColor;

        public FreeRichText()
        {
            this.Texts = new List<SimpleText>();
            this.PageIndexs = new List<int>();
            this.ClientWidth = 200;
            this.ClientHeight = 600;
            //this.Builder = new FreeTextBuilder();
        }

        public int GetTextWidth(string text)
        {
            return (int)Math.Ceiling(TextManager.MeasureText(text, Builder.Scale).X);

            // float scale = Builder == null ? 1f : Builder.Size / 20;
            // return Convert.ToInt32(28 * text.Length * scale);
            //return this.myDrawing.MeasureString(text, this.font).ToSize().Width;
        }

        //public FreeRichText(FreeTextBuilder builder)
        //{
        //    this.Texts = new List<SimpleText>();
        //    this.PageIndexs = new List<int>();
        //    this.ClientWidth = 200;
        //    this.ClientHeight = 600;
        //    //this.Builder = builder;
        //}

        public void AddGameObjectTextBranch(GameObject gameObject, GameObjectTextBranch branch)
        {
            AddGameObjectTextBranch(gameObject, branch, true);
        }

        public void AddGameObjectTextBranch(GameObject gameObject, GameObjectTextBranch branch, bool resort)
        {
            if ((branch != null) && (branch.Leaves.Count != 0))
            {
                foreach (GameObjectTextLeaf leaf in branch.Leaves)
                {
                    if ((gameObject != null) && (leaf.Property != ""))
                    {
                        this.AddText(StaticMethods.GetPropertyValue(gameObject, leaf.Property).ToString(), leaf.TextColor);
                    }
                    else
                    {
                        this.AddText(leaf.Text, leaf.TextColor);
                    }
                }
                if (resort)
                {
                    this.ResortTexts();
                }
            }
        }

        public void AddNewLine()
        {
            SimpleText item = new SimpleText {
                Text = @"\n",
                Builder = Builder
            };
            this.Texts.Add(item);
        }

        public void AddNewLine(int pos)
        {
            SimpleText item = new SimpleText {
                Text = @"\n",
                Builder = Builder
            };
            this.Texts.Insert(pos, item);
        }

        public void AddText(string text)
        {
            SimpleText item = new SimpleText {
                Text = text,
                Builder = Builder
            };
            this.Texts.Add(item);
        }

        public void AddText(string text, Color color)
        {
            SimpleText item = new SimpleText {
                Text = text,
                TextColor = color,
                Builder = Builder
            };
            this.Texts.Add(item);
        }

        private static readonly Color StyledBadgeDangerColor = new Color(255, 110, 102);
        private static readonly Color StyledBadgeWarningColor = new Color(255, 184, 77);
        private static readonly Color StyledBadgeInfoColor = new Color(242, 208, 122);
        private static readonly Color StyledEntityColor = new Color(255, 224, 130);
        private static readonly Color StyledPersonColor = new Color(126, 212, 255);
        private static readonly Color StyledReasonColor = new Color(255, 160, 92);
        private static readonly Color StyledActionTagColor = new Color(118, 220, 152);
        private static readonly Color StyledActionTextColor = new Color(196, 238, 210);

        /// <summary>
        /// 按语义自动解析【】事件头标、[]方框与换行符并分段着色；普通无标记文本保持原样。
        /// </summary>
        public void AddStyledText(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (!StructuredTextParser.HasStructuredMarkup(text))
            {
                this.AddText(text);
                return;
            }

            foreach (var token in StructuredTextParser.Tokenize(text))
            {
                switch (token.Kind)
                {
                    case StructuredTextKind.NewLine:
                        this.AddNewLine();
                        break;
                    case StructuredTextKind.BadgeDanger:
                        this.AddText(token.Text, StyledBadgeDangerColor);
                        break;
                    case StructuredTextKind.BadgeWarning:
                        this.AddText(token.Text, StyledBadgeWarningColor);
                        break;
                    case StructuredTextKind.BadgeInfo:
                        this.AddText(token.Text, StyledBadgeInfoColor);
                        break;
                    case StructuredTextKind.Entity:
                        this.AddText(token.Text, StyledEntityColor);
                        break;
                    case StructuredTextKind.Person:
                        this.AddText(token.Text, StyledPersonColor);
                        break;
                    case StructuredTextKind.Reason:
                        this.AddText(token.Text, StyledReasonColor);
                        break;
                    case StructuredTextKind.ActionTag:
                        this.AddText(token.Text, StyledActionTagColor);
                        break;
                    case StructuredTextKind.ActionText:
                        this.AddText(token.Text, StyledActionTextColor);
                        break;
                    default:
                        this.AddText(token.Text);
                        break;
                }
            }
        }

        public void AddText(int pos, string text, Color color)
        {
            SimpleText item = new SimpleText {
                Text = text,
                TextColor = color,
                Builder = Builder
            };
            this.Texts.Insert(pos, item);
        }

        private void BuildRows()
        {
            int rowHeight = this.RowHeight;
            int maxRowsPerPage = Math.Max(1, this.ClientHeight / rowHeight);
            int lineWidth = 0;
            this.currentRow = 0;

            for (int i = 0; i < this.Texts.Count; i++)
            {
                SimpleText item = this.Texts[i];

                if (item.NewLine)
                {
                    this.currentRow++;
                    item.Row = this.currentRow;
                    lineWidth = 0;
                    if (this.currentRow >= maxRowsPerPage)
                    {
                        this.currentRow = 0;
                        if (i + 1 < this.Texts.Count)
                        {
                            this.MultiPage = true;
                            this.PageIndexs.Add(i + 1);
                        }
                    }
                    continue;
                }

                if (this.currentRow >= maxRowsPerPage)
                {
                    this.currentRow = 0;
                    lineWidth = 0;
                    if (i > this.PageIndexs[this.PageIndexs.Count - 1])
                    {
                        this.MultiPage = true;
                        this.PageIndexs.Add(i);
                    }
                }

                int w = item.Width;
                if (lineWidth + w < this.ClientWidth)
                {
                    item.Row = this.currentRow;
                    lineWidth += w;
                    continue;
                }

                item.Row = this.currentRow;
                if (this.DevideText(i, lineWidth))
                {
                    this.currentRow++;
                    lineWidth = 0;
                    if (this.currentRow >= maxRowsPerPage)
                    {
                        this.currentRow = 0;
                        if (i + 1 < this.Texts.Count)
                        {
                            this.MultiPage = true;
                            this.PageIndexs.Add(i + 1);
                        }
                    }
                }
                else
                {
                    this.currentRow++;
                    lineWidth = 0;
                    if (this.currentRow >= maxRowsPerPage)
                    {
                        this.currentRow = 0;
                        if (i > this.PageIndexs[this.PageIndexs.Count - 1])
                        {
                            this.MultiPage = true;
                            this.PageIndexs.Add(i);
                        }
                    }
                    i--;
                }
            }
        }

        private void BuildTextTextures()
        {
            foreach (SimpleText text in this.Texts)
            {
                if (text.Text == @"\n")
                {
                    text.NewLine = true;
                }
                else
                {
                    //text.TextTexture = this.Builder.CreateTextTexture(text.Text);
                }
            }
        }

        public void Clear()
        {
            this.Texts.Clear();
            this.PageIndexs.Clear();
        }

        private bool DevideText(int index, int currentWidth)
        {
            string str = this.Texts[index].Text;
            if (string.IsNullOrEmpty(str))
            {
                return false;
            }
            int length = 0;//能放进当前行的char数
            bool hasSurrogate = false;
            for (int c = 0; c < str.Length; c++)
            {
                if (char.IsSurrogate(str[c]))
                {
                    hasSurrogate = true;
                    break;
                }
            }
            if (!hasSurrogate)
            {
                int lo = 0;
                int hi = str.Length;
                while (lo < hi)
                {
                    int mid = (lo + hi + 1) >> 1;
                    if ((currentWidth + GetTextWidth(str.Substring(0, mid))) < this.ClientWidth)
                    {
                        lo = mid;
                    }
                    else
                    {
                        hi = mid - 1;
                    }
                }
                length = lo;
            }
            else
            {
                while (length < str.Length)
                {
                    //扩展区生僻字占两个char（代理对），要一起取，不能拆开
                    int next = length + (char.IsHighSurrogate(str[length]) && length + 1 < str.Length ? 2 : 1);
                    int textWidth = GetTextWidth(str.Substring(0, next));
                    if ((currentWidth + textWidth) >= this.ClientWidth)
                    {
                        break;
                    }
                    length = next;
                }
            }
            if (length == 0)
            {
                if (currentWidth == 0)
                {
                    // 单字符宽度已超过 ClientWidth 时，至少保留 1 个完整字符避免死循环
                    length = (char.IsHighSurrogate(str[0]) && str.Length > 1) ? 2 : 1;
                }
                else
                {
                    return false;
                }
            }
            if (length >= str.Length)
            {
                return true;
            }
            SimpleText text = new SimpleText {
                Text = str.Substring(length),
                TextColor = this.Texts[index].TextColor,
                Row = this.Texts[index].Row + 1,
                Builder = this.Builder,
            };
            this.Texts.Insert(index + 1, text);
            this.Texts[index].Text = str.Substring(0, length);
            return true;
        }

        public void Draw(float Depth)
        {
            if (this.PageIndexs.Count > 0)
            {
                for (int i = this.PageIndexs[this.currentPageIndex]; i < this.CurrentPageEndIndex; i++)
                {
                    if (!this.Texts[i].NewLine)  // && (this.Texts[i].TextTexture != null))
                    {
                        var pos = new Vector2(this.TextDisplayPosition(i).X, this.TextDisplayPosition(i).Y);

                        CacheManager.DrawString(Session.Current.Font, this.Texts[i].Text, pos, this.TextDisplayColor(i), 0f, Vector2.Zero, Builder.Scale, SpriteEffects.None, Depth);

                    }
                }
            }
        }

        public void FirstPage()
        {
            this.currentPageIndex = 0;
        }

        public void NextPage()
        {
            if (this.currentPageIndex < (this.PageIndexs.Count - 1))
            {
                this.currentPageIndex++;
            }
        }

        private void RepositionTexts()
        {
            int row = 0;
            int x = 0;
            int rowHeight = this.RowHeight;
            int pagePtr = 1;
            int nextPageStart = this.PageIndexs.Count > 1 ? this.PageIndexs[1] : -1;
            for (int i = 0; i < this.Texts.Count; i++)
            {
                if (i == nextPageStart)
                {
                    x = 0;
                    row = 0;
                    pagePtr++;
                    nextPageStart = pagePtr < this.PageIndexs.Count ? this.PageIndexs[pagePtr] : -1;
                }
                var item = this.Texts[i];
                if (!item.NewLine)
                {
                    if (row != item.Row)
                    {
                        x = 0;
                    }
                    int w = item.Width;
                    item.TextPosition = new Rectangle(x, item.Row * rowHeight, w, item.Height);
                    x += w;
                    row = item.Row;
                }
            }
        }

        public void ResortTexts()
        {
            if ((this.Texts.Count != 0) && ((this.ClientWidth > 0) && (this.ClientHeight > 0)))
            {
                this.MultiPage = false;
                this.currentPageIndex = 0;
                this.PageIndexs.Clear();
                this.PageIndexs.Add(0);
                this.BuildTextTextures();
                this.currentRow = 0;
                this.BuildRows();
                if (this.OnePage && (this.PageIndexs.Count > 1))
                {
                    this.Texts.RemoveRange(this.PageIndexs[1], this.Texts.Count - this.PageIndexs[1]);
                    this.PageIndexs.RemoveRange(1, this.PageIndexs.Count - 1);
                    this.MultiPage = false;
                }
                this.RepositionTexts();
            }
        }

        public void SetGameObjectTextBranch(GameObject gameObject, GameObjectTextBranch branch)
        {
            if ((branch != null) && (branch.Leaves.Count != 0))
            {
                this.Clear();
                foreach (GameObjectTextLeaf leaf in branch.Leaves)
                {
                    if ((gameObject != null) && (leaf.Property != ""))
                    {
                        this.AddText(StaticMethods.GetPropertyValue(gameObject, leaf.Property).ToString(), leaf.TextColor);
                    }
                    else
                    {
                        this.AddText(leaf.Text, leaf.TextColor);
                    }
                }
                this.ResortTexts();
            }
        }

        private Color TextDisplayColor(int index)
        {
            return ((this.Texts[index].TextColor == new Color()) ? this.DefaultColor : this.Texts[index].TextColor);
        }

        private Rectangle TextDisplayPosition(int index)
        {
            return new Rectangle(this.Texts[index].TextPosition.X + this.DisplayOffset.X, this.Texts[index].TextPosition.Y + this.DisplayOffset.Y, this.Texts[index].TextPosition.Width, this.Texts[index].TextPosition.Height);
        }

        public int TopAddGameObjectTextBranch(GameObject gameObject, GameObjectTextBranch branch)
        {
            if (branch != null)
            {
                if (branch.Leaves.Count == 0)
                {
                    return 0;
                }
                for (int i = branch.Leaves.Count - 1; i >= 0; i--)
                {
                    GameObjectTextLeaf leaf = branch.Leaves[i];
                    if ((gameObject != null) && (leaf.Property != ""))
                    {
                        this.AddText(0, StaticMethods.GetPropertyValue(gameObject, leaf.Property).ToString(), leaf.TextColor);
                    }
                    else
                    {
                        this.AddText(0, leaf.Text, leaf.TextColor);
                    }
                }
                this.ResortTexts();
                foreach (SimpleText text in this.Texts)
                {
                    if (text.NewLine)
                    {
                        return text.Row;
                    }
                }
            }
            return 0;
        }

        private int CurrentPageEndIndex
        {
            get
            {
                return ((this.PageIndexs.Count > (this.currentPageIndex + 1)) ? this.PageIndexs[this.currentPageIndex + 1] : this.Texts.Count);
            }
            set
            {
                //this = value;
            }
        }

        public int CurrentPageIndex
        {
            get
            {
                return this.currentPageIndex;
            }
        }

        public int PageCount
        {
            get
            {
                return this.PageIndexs.Count;
            }
        }

        public int RealHeight
        {
            get
            {
                if (this.PageCount == 1)
                {
                    return (this.RowHeight * (this.Texts[this.Texts.Count - 1].Row + 1));
                }
                return this.ClientHeight;
            }
        }

        // public int RowHeight
        // {
        //     get
        //     {
        //         if (this.Texts != null && this.Texts.Count > 0)
        //         {
        //             return this.Texts[0].Height;
        //         }
        //         else
        //         {
        //             return 0;
        //         }
        //         //if (this.Texts.Count > 0 && this.Texts[0].TextTexture != null)
        //         //{
        //         //    return (this.Texts[0].TextTexture.Height + this.RowMargin);
        //         //}
        //         //return (int) this.Builder.font.Size;
        //     }
        // }

        private float cachedRowHeightScale = -1f;
        private int cachedRowHeightMargin = int.MinValue;
        private int cachedRowHeight;

        public int RowHeight
        {
            get
            {
                float scale = Builder.Scale;
                if (cachedRowHeightScale == scale && cachedRowHeightMargin == RowMargin)
                {
                    return cachedRowHeight;
                }
                cachedRowHeight = Math.Max(1, (int)Math.Ceiling(TextManager.MeasureText("国", scale).Y) + RowMargin);
                cachedRowHeightScale = scale;
                cachedRowHeightMargin = RowMargin;
                return cachedRowHeight;
            }
        }
    }
}

