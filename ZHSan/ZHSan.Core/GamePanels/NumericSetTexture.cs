using GameManager;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Tools;

namespace GamePanels
{

    public class NumericSetTexture
    {
        public ButtonTexture leftTexture;
        public ButtonTexture rightTexture;

        public int MinNumber { get; set; }
        public int MaxNumber { get; set; }
        public int AllowNumber { get; set; }
        public int? NowNumber { get; set; }
        public Vector2 Position { get; set; }
        public int Unit { get; set; }

        public bool DisNumber = true;

        public bool DisNumberText = true;

        public string ViewText = "";

        public Color NumColor = Color.White;

        public bool IsModeS = false;

        public bool Enable = true;

        int groundTextureWidth, groundTextureHeight, fillTextureWidth, fillTextureHeight;

        public NumericSetTexture(int minNumber, int maxNumber, int allowNumber, int? nowNumber, Vector2 position, bool isModeS)
        {
            MinNumber = minNumber; MaxNumber = maxNumber; AllowNumber = allowNumber; NowNumber = nowNumber;
            Position = position;
            Unit = 10;
            IsModeS = isModeS;
            if (IsModeS)
            {
                groundTextureWidth = 147; groundTextureHeight = 32;
                fillTextureWidth = 145; fillTextureHeight = 28;
                leftTexture = new ButtonTexture(@"Content\Textures\Resources\Start\NumberSetS", "Minus", null) { Enable = Enable };
                rightTexture = new ButtonTexture(@"Content\Textures\Resources\Start\NumberSetS", "Plus", null) { Enable = Enable };
            }
            else
            {
                groundTextureWidth = 226; groundTextureHeight = 48;
                fillTextureWidth = 216; fillTextureHeight = 38;
                leftTexture = new ButtonTexture(@"Content\Textures\Resources\Start\NumberSet", "Minus", null) { Enable = Enable };
                rightTexture = new ButtonTexture(@"Content\Textures\Resources\Start\NumberSet", "Plus", null) { Enable = Enable };
            }
            SetPositions(position);
        }

        public void SetPositions(Vector2 pos)
        {
            Position = pos;
            if (IsModeS)
            {
                leftTexture.Position = Position;
                rightTexture.Position = Position + new Vector2(leftTexture.Width + 4 + groundTextureWidth, 0);
            }
            else
            {
                leftTexture.Position = Position;
                rightTexture.Position = Position + new Vector2(leftTexture.Width + 20 + groundTextureWidth, 0);
            }
        }

        public void Update(Vector2? basePos, ref int nowNumber)
        {
            bool pressed = false;
            Update(InputManager.PoX, InputManager.PoY, ref nowNumber, ref pressed, basePos);
        }

        public void Update(int poX, int poY, ref int nowNumber, ref bool pressed, Vector2? basePosition)
        {
            if (!Enable)
            {
                nowNumber = NowNumber ?? 0;
                return;
            }
            leftTexture.MouseOver = leftTexture.IsInTexture(poX, poY, basePosition);
            rightTexture.MouseOver = rightTexture.IsInTexture(poX, poY, basePosition);
            if (InputManager.IsPressed)
            {
                if (leftTexture.MouseOver)
                {
                    if (NowNumber > MinNumber) { NowNumber -= Unit; }
                }
                else if (rightTexture.MouseOver)
                {
                    if (NowNumber < AllowNumber && NowNumber < MaxNumber) { NowNumber = Math.Min(NowNumber.Value + Unit, Math.Min(AllowNumber, MaxNumber)); }//步进后不能超过上限
                }
                if (IsInTexture(poX, poY, leftTexture.Position + new Vector2(leftTexture.Width + (IsModeS ? 2 : 10), 0f) + (basePosition == null ? Vector2.Zero : (Vector2)basePosition), groundTextureWidth, groundTextureHeight))
                {
                    int width =Convert.ToInt32(poX - Convert.ToInt32(leftTexture.Position.X) - leftTexture.Width - 1 - (basePosition == null ? 0 : (int)((Vector2)basePosition).X));
                    int value = ((width * MaxNumber / groundTextureWidth) / Unit) * Unit;
                    if (value < AllowNumber && value < MaxNumber) NowNumber = value;
                    else NowNumber = AllowNumber <= MaxNumber ? AllowNumber : MaxNumber;
                }
                else
                {
                    pressed = false;
                }
            }
            if (NowNumber < MinNumber) NowNumber = MinNumber;
            nowNumber = NowNumber == null ? 0 : (int)NowNumber;
        }

        public static bool IsInTexture(int poX, int poY, Vector2 position, int width, int height)
        {
            if (position.X <= poX && poX <= position.X + width && position.Y <= poY && poY <= position.Y + height)
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        public void Draw()
        {
            Draw(1f);
        }

        public void Draw(float alpha)
        {
            Draw(Vector2.Zero, alpha);
        }

        public void Draw(Vector2 basePosition, float alpha)
        {
            Vector2 pos = Position + new Vector2(leftTexture.Width + (IsModeS ? 2 : 10), 0);
            CacheManager.Draw(IsModeS ? @"Content\Textures\Resources\Start\NumberSetS-Bottom" : @"Content\Textures\Resources\Start\NumberSet-Bottom", pos + basePosition, Color.White * alpha);
            if (NowNumber == null) NowNumber = 0;
            int width = 0;
            if (MaxNumber != 0) width = (int)NowNumber * fillTextureWidth / MaxNumber;
            else width = 0;

            CacheManager.Draw(IsModeS ? @"Content\Textures\Resources\Start\NumberSetS-Fill" : @"Content\Textures\Resources\Start\NumberSet-Fill", new Vector2(Convert.ToInt32(pos.X + basePosition.X) + 2, Convert.ToInt32(pos.Y + basePosition.Y) + 3), new Rectangle(0, 0, width, fillTextureHeight - 3), Color.Orange * alpha);

            rightTexture.Draw(basePosition, Color.White * alpha);
            leftTexture.Draw(basePosition, Color.White * alpha);

            if (DisNumber)
            {
                CacheManager.DrawString(Session.Current.Font, MinNumber.ToString(), leftTexture.Position + basePosition + new Vector2(0, 50), NumColor * alpha);
                CacheManager.DrawString(Session.Current.Font, NowNumber.ToString(), leftTexture.Position + basePosition + new Vector2(64, 50), NumColor * alpha);
                CacheManager.DrawString(Session.Current.Font, MaxNumber.ToString(), leftTexture.Position + basePosition + new Vector2(64 + groundTextureWidth, 50), NumColor * alpha);
            }
            else
            {
                CacheManager.DrawString(Session.Current.Font, DisNumberText ? ViewText + NowNumber.ToString() : NowNumber.ToString(), leftTexture.Position + basePosition + (IsModeS ? new Vector2(55, 3) : new Vector2(156, 8)), Color.Black * alpha);
            }
        }

    }

    public class NumericSetTextureF
    {
        public ButtonTexture leftTexture;
        public ButtonTexture rightTexture;

        public bool IntMode { get; set; }

        public int FloatNum { get; set; }

        public float MinNumber { get; set; }
        public float MaxNumber { get; set; }
        public float AllowNumber { get; set; }
        public float? NowNumber { get; set; }
        public Vector2 Position { get; set; }

        public float Unit { get; set; }

        public bool DisNumber = true;

        public bool DisNumberText = true;

        public float NumberTextScale { get; set; } = 1f;

        public string ViewText = "";

        /// <summary>
        /// 可选离散文本档位列表（非空时隐藏进度条与数字，改为居中显示对应档位文案，且点击文本框可循环切换）
        /// </summary>
        public string[] OptionLabels { get; set; }

        public Color NumColor = Color.White;

        public bool IsModeS = false;

        public bool Enable = true;
        public bool ChangedByInput { get; private set; }
        public int Heightchange = 0;
        public int Widthchange = 0;
        int groundTextureWidth, groundTextureHeight, fillTextureWidth, fillTextureHeight;

        public NumericSetTextureF(float minNumber, float maxNumber, float allowNumber, float? nowNumber, Vector2 position, bool isModeS)
        {
            MinNumber = minNumber; MaxNumber = maxNumber; AllowNumber = allowNumber; NowNumber = nowNumber;
            Position = position;
            Unit = 10f;
            IsModeS = isModeS;
            if (IsModeS)
            {
                groundTextureWidth = 147 + Widthchange; groundTextureHeight = 32 + Heightchange;
                fillTextureWidth = 143 + Widthchange; fillTextureHeight = 32 + Heightchange;
                leftTexture = new ButtonTexture(@"Content\Textures\Resources\Start\NumberSetS", "Minus", null) { Enable = Enable };
                rightTexture = new ButtonTexture(@"Content\Textures\Resources\Start\NumberSetS", "Plus", null) { Enable = Enable };
            }
            else
            {
                groundTextureWidth = 226 + Widthchange; groundTextureHeight = 48 + Heightchange;
                fillTextureWidth = 216 + Widthchange; fillTextureHeight = 38 + Heightchange;
                leftTexture = new ButtonTexture(@"Content\Textures\Resources\Start\NumberSet", "Minus", null) { Enable = Enable };
                rightTexture = new ButtonTexture(@"Content\Textures\Resources\Start\NumberSet", "Plus", null) { Enable = Enable };
            }
            SetPositions(position);
        }

        public void SetPositions(Vector2 pos)
        {
            Position = pos;
            if (IsModeS)
            {
                leftTexture.Position = Position;
                rightTexture.Position = Position + new Vector2(leftTexture.Width + 4 + groundTextureWidth, 0);
            }
            else
            {
                leftTexture.Position = Position;
                rightTexture.Position = Position + new Vector2(leftTexture.Width + 20 + groundTextureWidth, 0);
            }
        }

        public void Update(Vector2? basePos, ref float nowNumber)
        {
            bool pressed = false;
            Update(InputManager.PoX, InputManager.PoY, ref nowNumber, ref pressed, basePos);
        }

        public void Update(int poX, int poY, ref float nowNumber, ref bool pressed, Vector2? basePosition)
        {
            ChangedByInput = false;
            if (!Enable)
            {
                nowNumber = NowNumber ?? 0;
                return;
            }
            Vector2 basePos = basePosition ?? Vector2.Zero;
            leftTexture.MouseOver = leftTexture.IsInTexture(poX, poY, basePosition);
            //右按钮的偏移要与Draw保持一致
            rightTexture.MouseOver = rightTexture.IsInTexture(poX, poY, new Vector2(basePos.X + Widthchange, basePos.Y));
            if (InputManager.IsPressed)
            {
                float? beforeInput = NowNumber;
                if (leftTexture.MouseOver)
                {
                    if (NowNumber > MinNumber) { NowNumber -= Unit; }
                }
                else if (rightTexture.MouseOver)
                {
                    if (NowNumber < AllowNumber && NowNumber < MaxNumber) { NowNumber = Math.Min(NowNumber.Value + Unit, Math.Min(AllowNumber, MaxNumber)); }//步进后不能超过上限
                }
                if (IsInTexture(poX, poY, leftTexture.Position + new Vector2(leftTexture.Width + (IsModeS ? 2 : 10), 0f) + (basePosition == null ? Vector2.Zero : (Vector2)basePosition), groundTextureWidth + Widthchange, groundTextureHeight + Heightchange))
                {
                    if (OptionLabels != null && OptionLabels.Length > 0)
                    {
                        int curIdx = (int)Math.Round(NowNumber ?? 0f);
                        NowNumber = (curIdx + 1) % OptionLabels.Length;
                    }
                    else
                    {
                        int width = Convert.ToInt32(poX - Convert.ToInt32(leftTexture.Position.X) - leftTexture.Width - 1 - (basePosition == null ? 0 : (int)((Vector2)basePosition).X));
                        float value = ((width * MaxNumber / (groundTextureWidth + Widthchange)) / Unit) * Unit;
                        if (value < AllowNumber && value < MaxNumber) NowNumber = value;
                        else NowNumber = AllowNumber <= MaxNumber ? AllowNumber : MaxNumber;
                    }
                }
                else
                {
                    pressed = false;
                }
                if (NowNumber != beforeInput)
                {
                    ChangedByInput = true;
                }
            }
            if (NowNumber < MinNumber)
            {
                NowNumber = MinNumber;
            }

            if (IntMode)
            {
                nowNumber = NowNumber == null ? 0 : (int)NowNumber;
            }
            else
            {
                if (FloatNum == 0)
                {
                    nowNumber = NowNumber == null ? 0 : (float)NowNumber;
                }
                else
                {
                    nowNumber = NowNumber == null ? 0 : Convert.ToSingle(Decimal.Round((Decimal)NowNumber, FloatNum));
                }
            }
            NowNumber = nowNumber;
        }

        public static bool IsInTexture(int poX, int poY, Vector2 position, int width, int height)
        {
            if (position.X <= poX && poX <= position.X + width && position.Y <= poY && poY <= position.Y + height)
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        public void Draw()
        {
            Draw(1f);
        }

        public void Draw(float alpha)
        {
            Draw(Vector2.Zero, alpha);
        }

        public void Draw(Vector2 basePosition, float alpha)
        {
            Vector2 pos = Position + new Vector2(leftTexture.Width + (IsModeS ? 2 : 10), 0);
            CacheManager.Draw(IsModeS ? @"Content\Textures\Resources\Start\NumberSetS-Bottom" : @"Content\Textures\Resources\Start\NumberSet-Bottom", new Rectangle(Convert.ToInt32(pos.X + basePosition.X), Convert.ToInt32(pos.Y + basePosition.Y), groundTextureWidth + Widthchange, groundTextureHeight + Heightchange),null, Color.White * alpha, 0f, Vector2.Zero, SpriteEffects.None, 0f);
            if (NowNumber == null) NowNumber = 0;
            int width = 0;
            if (MaxNumber != 0) width = Convert.ToInt32(NowNumber * (groundTextureWidth + Widthchange) / MaxNumber);
            else width = 0;

            //CacheManager.Draw(IsModeS ? @"Content\Textures\Resources\Start\NumberSetS-Fill" : @"Content\Textures\Resources\Start\NumberSet-Fill", new Vector2(Convert.ToInt32(pos.X + basePosition.X) + 2, Convert.ToInt32(pos.Y + basePosition.Y) + 3), new Rectangle(0, 0, width, fillTextureHeight + Heightchange - 3), Color.Orange * alpha);
            //数值很小时width - 4为负，负宽度会在滑槽左侧画出一小段镜像的填充
            bool isOptionMode = OptionLabels != null && OptionLabels.Length > 0;
            if (!isOptionMode && width > 4)
            {
                CacheManager.Draw(IsModeS ? @"Content\Textures\Resources\Start\NumberSetS-Fill" : @"Content\Textures\Resources\Start\NumberSet-Fill", new Rectangle(Convert.ToInt32(pos.X + basePosition.X) + 2, Convert.ToInt32(pos.Y + basePosition.Y), width - 4, fillTextureHeight + Heightchange), null, Color.White * alpha, 0f, Vector2.Zero, SpriteEffects.None, 0f);
            }

            rightTexture.Draw(new Vector2(basePosition.X + Widthchange, basePosition.Y), Color.White * alpha);
            leftTexture.Draw(basePosition, Color.White * alpha);

            if (isOptionMode)
            {
                int idx = Math.Clamp((int)Math.Round(NowNumber ?? 0f), 0, OptionLabels.Length - 1);
                string label = OptionLabels[idx] ?? "";
                int boxW = Math.Max(1, groundTextureWidth + Widthchange);
                int boxH = Math.Max(1, groundTextureHeight + Heightchange);
                float drawScale = Math.Max(0.4f, (float)(leftTexture.Height + Heightchange) / Math.Max(1, leftTexture.Height) * NumberTextScale);
                var boundsList = CacheManager.CalculateTextBounds(Session.Current.Font, label, Vector2.Zero, drawScale);
                Vector2 textPos = pos + basePosition + new Vector2(8, 2);
                if (boundsList != null && boundsList.Count > 0)
                {
                    var tb = boundsList[0];
                    if (tb.Width() > boxW - 10 && tb.Width() > 0)
                    {
                        drawScale = drawScale * (boxW - 10) / tb.Width();
                        tb = CacheManager.CalculateTextBounds(Session.Current.Font, label, Vector2.Zero, drawScale)[0];
                    }
                    textPos = pos + basePosition + new Vector2(
                        (boxW - tb.Width()) / 2f - tb.X,
                        (boxH - tb.Height()) / 2f - tb.Y);
                }
                CacheManager.DrawString(Session.Current.Font, label, textPos, Color.White * alpha, 0f, Vector2.Zero, drawScale, SpriteEffects.None, 0f);
            }
            else if (DisNumber)
            {
                CacheManager.DrawString(Session.Current.Font, MinNumber.ToString(), leftTexture.Position + basePosition + new Vector2(0, 50), NumColor * alpha);
                CacheManager.DrawString(Session.Current.Font, NowNumber.ToString(), leftTexture.Position + basePosition + new Vector2(64, 50), NumColor * alpha);
                CacheManager.DrawString(Session.Current.Font, MaxNumber.ToString(), leftTexture.Position + basePosition + new Vector2(64 + groundTextureWidth + Widthchange, 50), NumColor * alpha);
            }
            else
            {
                Vector2 textPos = leftTexture.Position + basePosition + (IsModeS ? new Vector2(55, 3) : new Vector2(156, 8)) + new Vector2(0, Heightchange);
                CacheManager.DrawString(Session.Current.Font, DisNumberText ? ViewText + NowNumber.ToString() : NowNumber.ToString(), textPos, Color.White * alpha, 0f, Vector2.Zero, (leftTexture.Height + Heightchange) / leftTexture.Height * NumberTextScale, SpriteEffects.None, 0f);
            }
        }

    }
}
