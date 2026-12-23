using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using FontStashSharp;
using GameManager;
using Tools;

namespace GamePanels.Scrollbar
{
    class TextContent : IFrameContent
    {
        public string ID { get; set; }
        public string Name { get; set; }
        public Vector2 OffsetPos { get; set; }
        public float Scale { get; set; }
        public float Depth { get; set; }
        public List<Bounds> bounds { get; set; }
        public float Width { get; set; }
        public float Height { get; set; }
        public Frame baseFrame { get; set; }
        /// <summary>
        /// 要绘制的文本
        /// </summary>
        public string Text;
        /// <summary>
        /// 文本的颜色
        /// </summary>
        public Color color { get; set; }
        public float Alpha { get; set; }
        public SpriteFont Font;
        /// <summary>
        /// 是否自动换行
        /// </summary>
        public bool AutoWrap = false;

        // 直接按屏幕像素字号绘制（不随主菜单整体缩放放大），配合 Frame.UseScreenPixelCanvas 使用
        private readonly bool useScreenPixelFont;
        private readonly float pixelFontSize;
        private readonly float rightPaddingPx;
        private Vector2 pixelDrawScale = Vector2.One;
        private List<string> wrappedPixelLines;
        private float pixelLineHeight;

        private static Vector2 GetValidDrawScale()
        {
            Vector2 scale = Session.CurrentDrawScale;
            if (scale.X <= 0f) scale.X = 1f;
            if (scale.Y <= 0f) scale.Y = 1f;
            return scale;
        }

        public void DrawToCanvas(SpriteBatch batch)
        {
            if (useScreenPixelFont)
            {
                if (wrappedPixelLines == null || wrappedPixelLines.Count == 0)
                {
                    return;
                }
                SpriteFontBase drawFont = TextManager.GetUnscaledFont(pixelFontSize);
                float startX = (float)Math.Round(OffsetPos.X * pixelDrawScale.X);
                float startY = (float)Math.Round(OffsetPos.Y * pixelDrawScale.Y);
                Color drawColor = color * Alpha;
                for (int i = 0; i < wrappedPixelLines.Count; i++)
                {
                    string line = wrappedPixelLines[i];
                    if (!string.IsNullOrEmpty(line))
                    {
                        batch.DrawString(drawFont, line, new Vector2(startX, startY + i * pixelLineHeight), drawColor,
                            rotation: 0f, origin: Vector2.Zero, scale: Vector2.One, layerDepth: Depth);
                    }
                }
                return;
            }

            CacheManager.DrawStringReturnBounds(batch, Font, Text, OffsetPos, color * Alpha, 0f, Vector2.Zero, Scale, SpriteEffects.None, Depth);
        }

        public void CalculateControlSize()
        {
            if (useScreenPixelFont)
            {
                SpriteFontBase drawFont = TextManager.GetUnscaledFont(pixelFontSize);
                pixelDrawScale = GetValidDrawScale();
                pixelLineHeight = MathF.Ceiling(Math.Max(drawFont.LineHeight, pixelFontSize * 1.25f));

                string normalized = (Text ?? "").Replace("\r\n", "\n").Replace("\r", "\n");
                if (AutoWrap && baseFrame != null && OffsetPos.X < baseFrame.VisualFrame.Width)
                {
                    float maxWidthPx = Math.Max(pixelFontSize, (baseFrame.VisualFrame.Width - OffsetPos.X) * pixelDrawScale.X - rightPaddingPx);
                    wrappedPixelLines = WrapTextForPixelFont(drawFont, normalized, maxWidthPx);
                }
                else
                {
                    wrappedPixelLines = normalized.Split('\n').ToList();
                }

                float maxLineWidthPx = 0f;
                for (int i = 0; i < wrappedPixelLines.Count; i++)
                {
                    string line = wrappedPixelLines[i];
                    if (!string.IsNullOrEmpty(line))
                    {
                        float w = drawFont.MeasureString(line).X;
                        if (w > maxLineWidthPx)
                        {
                            maxLineWidthPx = w;
                        }
                    }
                }

                Width = (maxLineWidthPx + 4f) / pixelDrawScale.X;
                Height = (wrappedPixelLines.Count * pixelLineHeight + 4f) / pixelDrawScale.Y;
                return;
            }

            bounds = CacheManager.CalculateTextBounds(Font, Text, OffsetPos, Scale);
            if (bounds.Count == 0)//文本为空
            {
                Width = Height = 0;
                return;
            }
            //宽高是从控件位置到所有行最右、最下边界的距离，框架据此计算画布大小
            Width = bounds.Max(b => b.X2) - OffsetPos.X;
            Height = bounds.Max(b => b.Y2) - OffsetPos.Y;
        }

        private static List<string> WrapTextForPixelFont(SpriteFontBase drawFont, string normalizedText, float maxWidthPx)
        {
            var result = new List<string>();
            string[] paragraphs = normalizedText.Split('\n');
            for (int i = 0; i < paragraphs.Length; i++)
            {
                string paragraph = paragraphs[i];
                if (string.IsNullOrEmpty(paragraph))
                {
                    result.Add("");
                    continue;
                }

                int lineStart = 0;
                for (int j = 0; j < paragraph.Length; j++)
                {
                    int charStart = j;
                    if (char.IsHighSurrogate(paragraph[j]) && j + 1 < paragraph.Length && char.IsLowSurrogate(paragraph[j + 1]))
                    {
                        j++;
                    }

                    string candidate = paragraph.Substring(lineStart, j - lineStart + 1);
                    if (drawFont.MeasureString(candidate).X > maxWidthPx && charStart > lineStart)
                    {
                        result.Add(paragraph.Substring(lineStart, charStart - lineStart));
                        lineStart = charStart;
                        j = charStart - 1;
                    }
                }

                result.Add(paragraph.Substring(lineStart));
            }

            return result;
        }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="offsetPos">文字在画布内的偏移量坐标</param>
        /// <param name="text">文字文本</param>
        /// <param name="baseframe">包含文本控件的框架</param>
        /// <param name="textColor">文本的颜色</param>
        /// <param name="scale">文本的缩放倍数</param>
        /// <param name="depth">深度</param>
        public TextContent(Vector2 offsetPos, string text, Frame baseframe, Color? textColor,bool autoWrap=false, float scale = 1f, float depth = 0, string id = null, string name = null,SpriteFont font=null)
        {
            ID = id;
            Name = name;
            OffsetPos = offsetPos;
            Text = text;
            baseFrame = baseframe;
            Scale = scale;
            Depth = depth;
            Alpha = 1f;
            color = textColor ?? Color.White;
            Font = font ?? Session.Current.Font;
            AutoWrap = autoWrap;
            if (AutoWrap)
                AutoWrapText();
        }

        private TextContent(Vector2 offsetPos, string text, Frame baseframe, float pixelFontSize, Color? textColor, bool autoWrap, float rightPaddingPx, float depth)
        {
            OffsetPos = offsetPos;
            Text = text;
            baseFrame = baseframe;
            this.useScreenPixelFont = true;
            this.pixelFontSize = pixelFontSize;
            this.rightPaddingPx = rightPaddingPx;
            Scale = 1f;
            Depth = depth;
            Alpha = 1f;
            color = textColor ?? Color.White;
            AutoWrap = autoWrap;
        }

        /// <summary>
        /// 创建按实际屏幕像素字号绘制的文本控件（不随主菜单整体缩放放大）
        /// </summary>
        public static TextContent CreateUnscaled(Vector2 offsetPos, string text, Frame baseframe, float pixelFontSize, Color? textColor = null, bool autoWrap = true, float rightPaddingPx = 16f, float depth = 0f)
        {
            return new TextContent(offsetPos, text, baseframe, pixelFontSize, textColor, autoWrap, rightPaddingPx, depth);
        }

        public void UpdateCanvas()
        {

        }

        public void AutoWrapText()
        {
            if (baseFrame != null && OffsetPos.X < baseFrame.VisualFrame.X + baseFrame.VisualFrame.Width)//自动换行以当前可视框架为范围，超过框架范围则无法自动换行
                Text=CacheManager.AutoWrap(Font, Text, baseFrame.VisualFrame.X + baseFrame.VisualFrame.Width - OffsetPos.X, Scale);
        }
    }
}
