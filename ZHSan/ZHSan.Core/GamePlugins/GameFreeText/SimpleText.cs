using GameGlobal;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;


namespace GameFreeText
{

    public class SimpleText
    {
        public Font Builder = new Font()
        {
            Size = 14
        };

        public bool NewLine;
        public int Row;
        public string Text;
        public Color TextColor;
        public Rectangle TextPosition;
        //public Texture2D TextTexture;
                
        static Vector2 OneWidthHeight = new Vector2(28, 30);

        // public int Height
        // {
        //     get
        //     {
        //         return Convert.ToInt32(OneWidthHeight.Y * Builder.Scale);  // ((this.TextTexture != null) ? this.TextTexture.Height : 0);
        //     }
        // }

        // public int Width
        // {
        //     get
        //     {
        //         if (string.IsNullOrEmpty(Text)) return 0;

        //         return Convert.ToInt32(OneWidthHeight.X * Text.Length * Builder.Scale);  // ((this.TextTexture != null) ? this.TextTexture.Width : 0);
        //     }
        // }

        private string cachedWidthText;
        private float cachedWidthScale = -1f;
        private int cachedWidth;
        private float cachedHeightScale = -1f;
        private int cachedHeight;

        public int Width
        {
            get
            {
                string text = Text;
                if (string.IsNullOrEmpty(text)) return 0;
                float scale = Builder.Scale;
                if (cachedWidthScale == scale && string.Equals(cachedWidthText, text, StringComparison.Ordinal))
                {
                    return cachedWidth;
                }
                cachedWidth = (int)Math.Ceiling(GameManager.TextManager.MeasureText(text, scale).X);
                cachedWidthText = text;
                cachedWidthScale = scale;
                return cachedWidth;
            }
        }

        public int Height
        {
            get
            {
                float scale = Builder.Scale;
                if (cachedHeightScale == scale)
                {
                    return cachedHeight;
                }
                cachedHeight = (int)Math.Ceiling(GameManager.TextManager.MeasureText("国", scale).Y);
                cachedHeightScale = scale;
                return cachedHeight;
            }
        }
    }
}