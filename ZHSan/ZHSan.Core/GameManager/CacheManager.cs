using FontStashSharp;
using GameGlobal;
using GameObjects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Platforms;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using Tools;
namespace GameManager
{
    public class PlatformTexture
    {
        public string Name { get; set; }

        public int Width { get; set; }

        public int Height { get; set; }

        internal Texture2D CachedTexture;
        internal float CachedDensity = 1f;
        internal float CachedUIScale = -1f;
        internal int CachedVersion = -1;
        internal string CachedName;
    }

    public struct PlatformColor
    {
        public static Color DarkRed = new Color(139, 0, 0); //; new Color(179, 53, 26);
        public static Color DarkRed2 = new Color(204, 0, 0); //; new Color(179, 53, 26);
        public static Color DarkBlue = new Color(18, 58, 83); //; new Color(179, 53, 26);
        public static Color DarkGreen = new Color(64, 71, 44);
        public static Color DarkGreen2 = new Color(24, 52, 36);
        public static Color DarkOrange = new Color(149, 80, 30);
        public static Color WhiteSilver = new Color(238, 231, 205);
        public static Color ShadowBlack = new Color(29, 29, 13);
        public static Color ShadowBlack2 = new Color(112, 114, 113);
        public static Color Orange = new Color(170, 92, 26);
        public static Color DarkCyan = new Color(62, 126, 144);
        public static Color CyanWhite = new Color(204, 204, 0);
        public static Color PinkRed = new Color(217, 51, 51);
        public static Color ShadowYellow = new Color(239, 224, 175);
    }

    public enum TextureShape
    {
        None,
        Circle,
        Diamond,
        Ellipse
    }

    public enum CacheType
    {
        Live,
        Scene,
        Page,
        Temp,
        None
    }

    public static class CacheManager
    {
        public static object CacheLock = new Object();

        static Dictionary<string, Texture2D> TextureDics = new Dictionary<string, Texture2D>();
        public static Dictionary<string, Texture2D> TextureTempDics = new Dictionary<string, Texture2D>();

        public static Dictionary<string, string> DicTexts = new Dictionary<string, string>();

        private static int textureCacheVersion = 0;
        private static readonly Dictionary<(int Index, int DefaultIndex, PortraitSize Size, string Pack, string Mod), string> portraitPathCache = new();
        private static readonly Dictionary<string, bool> fileExistsCache = new();

        public static void ClearPortraitPathCache()
        {
            lock (portraitPathCache)
            {
                portraitPathCache.Clear();
            }
        }

        public static Vector2 Scale = Vector2.One;

        public static FontPair FontPair = new FontPair()
        {
            Name = @"Content\Font\FZLB_GBK.TTF",
            Size = 30,
            Style = "",
            Width = 30,
            Height = 32
        };

        public static void Clear(CacheType type)
        {
            lock (CacheLock)
            {
                textureCacheVersion++;
                if (type == CacheType.Live || type == CacheType.Scene || type == CacheType.Page)
                {
                    lock (portraitPathCache)
                    {
                        portraitPathCache.Clear();
                    }
                }
                if (type == CacheType.Live)
                {
                    lock (fileExistsCache)
                    {
                        fileExistsCache.Clear();
                    }
                    lock (hiResNames)
                    {
                        hiResNames.Clear();
                    }
                    PlatformBase.ClearSoundEffectCache();
                    Platform.Current.ResetHardwareCursorCache();
                }
                if (type != CacheType.Temp && DicTexts != null)
                {
                    lock (DicTexts)
                    {
                        DicTexts.Clear();
                    }
                }

                //CoreGame.Current.AudioContent.Unload();
                foreach (var tex in TextureTempDics)
                {
                    if (tex.Value != null && !tex.Value.IsDisposed)
                    {
                        tex.Value.Dispose();
                    }
                }

                //TextureTempDics.ToList().ForEach(te => te.Value.Dispose());
                TextureTempDics.Clear();

                var dics = TextureDics.ToList();
                for (int i = dics.Count - 1; i >= 0; i--)
                {
                    var tex = dics[i];
                    var rec = Session.TextureRecs.FirstOrDefault(te => te.Key.Split('#')[0] == tex.Key).Value;
                    // Live is the top-level reset (for example, when switching MODs).
                    // Not every file texture is registered in TextureRecs, so keeping
                    // unregistered entries here would retain images from the old MOD.
                    if (type == CacheType.Live ||
                        type == CacheType.Scene && (rec.CacheType == "Scene" || rec.CacheType == "Page" || rec.CacheType == "Temp") ||
                        type == CacheType.Page && (rec.CacheType == "Page" || rec.CacheType == "Temp") ||
                        type == CacheType.Temp && (rec.CacheType == "Temp"))
                    {
                        if (tex.Value != null && !tex.Value.IsDisposed)
                        {
                            tex.Value.Dispose();
                        }
                        TextureDics.Remove(tex.Key);
                    }
                    else
                    {
                        if (String.IsNullOrEmpty(rec.CacheType))
                        {
                            //這應該是用戶材質
                            //TextureDics.Remove(tex.Key);
                        }
                        //去除空或已經失效的材質
                        if (tex.Value == null || tex.Value.IsDisposed)
                        {
                            TextureDics.Remove(tex.Key);
                        }
                    }
                }
            }
            if (type == CacheType.Page || type == CacheType.Scene)
            {
                try
                {
                    Session.Current.SoundContent.Unload();
                    //Session.Current.MusicContent.Unload();
                    Session.Current.Content.Unload();
                }
                catch (Exception ex)
                {
                    WebTools.TakeWarnMsg("清空声音缓存失败:" + type, "SoundContent.Unload:", ex);
                }
            }
        }

        public static void RemoveTempDics(string key)
        {
            if (!String.IsNullOrEmpty(key))
            {
                lock (CacheLock)
                {
                    textureCacheVersion++;
                    if (TextureTempDics.ContainsKey(key))
                    {
                        Texture2D tex = TextureTempDics[key];
                        TextureTempDics.Remove(key);
                        if (tex != null && tex.IsDisposed)
                        {
                            tex.Dispose();
                        }
                        tex = null;
                    }
                }
            }
        }

        public static void Remove(string key)
        {
            if (!String.IsNullOrEmpty(key))
            {
                lock (CacheLock)
                {
                    textureCacheVersion++;
                    if (TextureDics.ContainsKey(key))
                    {
                        Texture2D tex = TextureDics[key];
                        TextureDics.Remove(key);
                        if (tex != null && tex.IsDisposed)
                        {
                            tex.Dispose();
                        }
                        tex = null;
                    }
                }
            }
        }

        //static void Remove(Texture2D tex)
        //{
        //    if (tex != null)
        //    {
        //        if (TextureDics.ContainsValue(tex))
        //        {
        //            var pa = (from pair in TextureDics where pair.Value == tex select pair).FirstOrDefault();
        //            TextureDics.Remove(pa.Key);
        //        }
        //        if (!tex.IsDisposed)
        //        {
        //            tex.Dispose();
        //        }
        //        tex = null;
        //    }
        //}

        public static PlatformTexture GetTempTexture(string name)
        {
            return new PlatformTexture()
            {
                Name = name
            };
        }

        //public static Texture2D LoadTempTexture(string name)
        //{
        //    return Platform.Current.LoadTexture(name, false);
        //}

        public static Texture2D LoadAvatar(string name, bool isUser, bool isTemp, TextureShape shape, float[] shapeParms)
        {
            return LoadTexture(name, isUser, isTemp, shape, shapeParms);
        }

        public static Texture2D LoadTexture(string name)
        {
            return LoadTexture(name, false, false, TextureShape.None, null);
        }

        static Texture2D LoadTexture(string name, bool isUser, bool isTemp, TextureShape shape, float[] shapeParms)
        {
            var dics = isTemp ? TextureTempDics : TextureDics;
            Texture2D tex = null;
            bool reload = false;
            lock (dics)
            {
                if (dics != null && (!dics.TryGetValue(name, out tex) || tex != null && tex.IsDisposed))
                {
                    reload = true;
                    if (tex != null) dics.Remove(name);
                }
            }
            if (reload)
            {
                string res = "";

                if (isUser)
                {
                    res = name;
                }
                else
                {
                    //res = "Textures" + Platform.Current.GetSlash + name;
                    res = name;
                    if (!name.Contains("."))
                    {
                        TextureRecs rec = Session.TextureRecs.FirstOrDefault(te => te.Key.Split('#')[0] == name).Value;
                        res = res + "." + rec.Ext;
                    }
                    else
                    {

                    }
                }

                tex = Platform.Current.LoadTexture(res, isUser);

                GameTools.ProcessTextureShape(tex, shape, shapeParms);

                lock (dics)
                {
                    if (tex == null)
                    {
                        dics.Add(name, null);
                    }
                    else
                    {
                        dics.Add(name, tex);
                    }
                }
            }
            return tex;
        }

        public static Texture2D LoadShapeTexture(string name, bool isTemp, TextureShape shape, float[] shapeParms)
        {
            var dics = isTemp ? TextureTempDics : TextureDics;
            Texture2D tex = null;
            bool reload = false;
            lock (dics)
            {
                if (dics != null && (!dics.TryGetValue(name, out tex) || tex != null && tex.IsDisposed))
                {
                    reload = true;
                    if (tex != null) dics.Remove(name);
                }
            }
            if (reload)
            {
                tex = GameTools.CreateShapeTexture(shape, Color.White, shapeParms);

                lock (dics)
                {
                    if (tex == null)
                    {
                        dics.Add(name, null);
                    }
                    else
                    {
                        dics.Add(name, tex);
                    }
                }
            }
            return tex;
        }

        // 高清图放在原图旁边，文件名在扩展名前加@2x，宽高正好是原图的两倍。
        // 只在开了界面缩放时使用；排版、点击判定仍按原图大小，画的时候再换算
        private const string HiResSuffix = "@2x";
        private const float HiResDensity = 2f;
        // 原图名对应的高清图名，没有高清图时为null。文件是否存在只查一次
        private static readonly Dictionary<string, string> hiResNames = new Dictionary<string, string>();

        private static string GetHiResName(string name)
        {
            if (String.IsNullOrEmpty(name))
            {
                return null;
            }
            lock (hiResNames)
            {
                if (hiResNames.TryGetValue(name, out string cached))
                {
                    return cached;
                }
            }
            string result = null;
            int dot = name.LastIndexOf('.');
            int slash = Math.Max(name.LastIndexOf('/'), name.LastIndexOf('\\'));
            if (dot > slash)
            {
                string candidate = name.Substring(0, dot) + HiResSuffix + name.Substring(dot);
                if (Platform.Current.FileExists(candidate))
                {
                    result = candidate;
                }
            }
            lock (hiResNames)
            {
                hiResNames[name] = result;
            }
            return result;
        }

        /// <summary>
        /// 取画图用的材质：开了界面缩放且有@2x高清图时取高清图。
        /// density是材质相对原图的倍数，自己画的地方要把裁图区域乘上它、绘制倍数除以它
        /// </summary>
        public static Texture2D LoadTextureForDraw(string name, out float density)
        {
            return LoadTextureForDraw(name, false, false, out density);
        }

        private static Texture2D LoadTextureForDraw(string name, bool isUser, bool isTemp, out float density)
        {
            density = 1f;
            if (!isUser && Session.UIScale > 1f)
            {
                string hiRes = GetHiResName(name);
                if (hiRes != null)
                {
                    Texture2D hiResTexture = LoadTexture(hiRes, false, isTemp, TextureShape.None, null);
                    if (hiResTexture != null && !hiResTexture.IsDisposed)
                    {
                        density = HiResDensity;
                        return hiResTexture;
                    }
                }
            }
            return LoadTexture(name, isUser, isTemp, TextureShape.None, null);
        }

        /// <summary>
        /// 把按原图算的裁图区域换算到高清图上
        /// </summary>
        public static Rectangle? ScaleSource(Rectangle? source, float density)
        {
            if (source == null || density == 1f)
            {
                return source;
            }
            Rectangle r = source.Value;
            return new Rectangle((int)Math.Round(r.X * density), (int)Math.Round(r.Y * density), (int)Math.Round(r.Width * density), (int)Math.Round(r.Height * density));
        }

        // 按原图的坐标和倍数画，高清图在这里换算
        private static void DrawTexture(Texture2D tex, float density, Vector2 pos, Rectangle? source, Color color, float rotation, Vector2 origin, Vector2 scale, SpriteEffects effect, float depth)
        {
            if (density != 1f)
            {
                source = ScaleSource(source, density);
                origin *= density;
                scale /= density;
            }
            Session.Current.SpriteBatch.Draw(tex, pos, source, color, rotation, origin, scale, effect, depth);
        }

        private static void DrawTexture(Texture2D tex, float density, Rectangle dest, Rectangle? source, Color color, float rotation, Vector2 origin, SpriteEffects effect, float depth)
        {
            if (density != 1f)
            {
                source = ScaleSource(source, density);
                origin *= density;
            }
            Session.Current.SpriteBatch.Draw(tex, dest, source, color, rotation, origin, effect, depth);
        }

        public static void Draw(string name, Vector2 pos, Color color)
        {
            Texture2D tex = LoadTextureForDraw(name, out float density);
            if (tex != null && !tex.IsDisposed)
            {
                DrawTexture(tex, density, pos, null, color, 0f, Vector2.Zero, Vector2.One, SpriteEffects.None, 0f);
            }
        }

        public static void Draw(string name, Vector2 pos, Rectangle? source, Color color)
        {
            Draw(name, pos, source, color, SpriteEffects.None, 1f);
        }

        public static Bounds Draw(string name, Vector2 pos, Rectangle? source, Color color, SpriteEffects effect, float scale, float depth = 0f)
        {
            Texture2D tex = LoadTextureForDraw(name, out float density);

            if (tex != null && !tex.IsDisposed)
            {
                DrawTexture(tex, density, pos, source, color, 0f, Vector2.Zero, new Vector2(scale, scale), effect, depth);
            }

            if (source == null)
                return new Bounds();
            return new Bounds() { X = pos.X, Y = pos.Y, X2 = pos.X + source.Value.Width * scale, Y2 = pos.Y + source.Value.Height * scale };
        }

        public static void Draw(string name, Vector2 pos, Rectangle? source, Color color, SpriteEffects effect, Vector2 scale, float depth = 0f)
        {
            Texture2D tex = LoadTextureForDraw(name, out float density);
            if (tex != null && !tex.IsDisposed)
            {
                DrawTexture(tex, density, pos, source, color, 0f, Vector2.Zero, scale, effect, depth);
            }
            else
            {

            }

        }

        public static void Draw(string name, Vector2 pos, Rectangle? source, Color color, float rotation, SpriteEffects effect, Vector2 scale)
        {
            Texture2D tex = LoadTextureForDraw(name, out float density);
            if (tex != null && !tex.IsDisposed)
            {
                DrawTexture(tex, density, pos, source, color, rotation, Vector2.Zero, scale, effect, 0f);
            }
        }

        private static Texture2D LoadTextureForDraw(PlatformTexture platformTexture, out float density)
        {
            var cached = platformTexture.CachedTexture;
            if (cached != null && !cached.IsDisposed
                && platformTexture.CachedVersion == textureCacheVersion
                && platformTexture.CachedUIScale == Session.UIScale
                && ReferenceEquals(platformTexture.CachedName, platformTexture.Name))
            {
                density = platformTexture.CachedDensity;
                return cached;
            }

            Texture2D tex = LoadTextureForDraw(platformTexture.Name, out density);
            platformTexture.CachedTexture = tex;
            platformTexture.CachedDensity = density;
            platformTexture.CachedUIScale = Session.UIScale;
            platformTexture.CachedVersion = textureCacheVersion;
            platformTexture.CachedName = platformTexture.Name;
            return tex;
        }

        /// <summary>
        /// 按实际加载的贴图尺寸同步 PlatformTexture 的逻辑宽高，避免非标准尺寸图集（如 2411×1929 的野战工事）按硬编码尺寸裁切错位
        /// </summary>
        public static bool TrySyncTextureSize(PlatformTexture platformTexture)
        {
            if (platformTexture == null || String.IsNullOrEmpty(platformTexture.Name))
            {
                return false;
            }
            Texture2D tex = LoadTextureForDraw(platformTexture, out float density);
            if (tex == null || tex.IsDisposed)
            {
                return false;
            }
            int logicalWidth = (int)Math.Round(tex.Width / density);
            int logicalHeight = (int)Math.Round(tex.Height / density);
            if (logicalWidth > 0 && logicalHeight > 0)
            {
                platformTexture.Width = logicalWidth;
                platformTexture.Height = logicalHeight;
            }
            return true;
        }

        public static void Draw(PlatformTexture platformTexture, Vector2 pos, Rectangle? source, Color color, float rotation, Vector2 origin, float scale, SpriteEffects effect, float depth)
        {
            if (platformTexture != null && !String.IsNullOrEmpty(platformTexture.Name))
            {
                Texture2D tex = LoadTextureForDraw(platformTexture, out float density);
                if (tex != null && !tex.IsDisposed)
                {
                    DrawTexture(tex, density, pos, source, color, rotation, origin, new Vector2(scale, scale), effect, depth);
                }
            }
        }

        public static void Draw(string text, Rectangle rec, Rectangle? source, Color color, float rotation, Vector2 origin, SpriteEffects effect, float depth)
        {
            if (!String.IsNullOrEmpty(text))
            {
                Texture2D tex = LoadTextureForDraw(text, out float density);
                if (tex != null && !tex.IsDisposed)
                {
                    if (Scale != Vector2.One)
                    {
                        rec = new Rectangle(Convert.ToInt16(rec.X * Scale.X), Convert.ToInt16(rec.Y * Scale.Y), Convert.ToInt16(rec.Width * Scale.X), Convert.ToInt16(rec.Height * Scale.Y));
                    }
                    DrawTexture(tex, density, rec, source, color, rotation, origin, effect, depth);
                }
            }
        }


        public static void Draw(PlatformTexture platformTexture, Rectangle rec, Rectangle? source, Color color, float rotation, Vector2 origin, SpriteEffects effect, float depth)
        {
            if (platformTexture != null && !String.IsNullOrEmpty(platformTexture.Name))
            {
                Texture2D tex = LoadTextureForDraw(platformTexture, out float density);
                if (tex != null && !tex.IsDisposed)
                {
                    if (Scale != Vector2.One)
                    {
                        rec = new Rectangle(Convert.ToInt16(rec.X * Scale.X), Convert.ToInt16(rec.Y * Scale.Y), Convert.ToInt16(rec.Width * Scale.X), Convert.ToInt16(rec.Height * Scale.Y));
                    }
                    DrawTexture(tex, density, rec, source, color, rotation, origin, effect, depth);
                }
            }
        }

        public static void Draw(string name, Rectangle dest, Color color)
        {
            Texture2D tex = LoadTextureForDraw(name, out float density);
            if (tex != null && !tex.IsDisposed)
            {
                DrawTexture(tex, density, dest, null, color, 0f, Vector2.Zero, SpriteEffects.None, 0f);
            }
        }

        public static void Draw(string name, string sec, Vector2 pos, Color color)
        {
            Draw(name, sec, pos, color, new Vector2(1, 1));
        }

        public static void Draw(string name, string sec, Vector2 pos, Color color, Vector2 scale)
        {
            Texture2D tex = LoadTexture(name);
            if (tex != null && !tex.IsDisposed)
            {
                if (Session.TextureRecs.ContainsKey(name + "#" + sec))
                {
                    Session.Current.SpriteBatch.Draw(tex, pos, Session.TextureRecs[name + "#" + sec].Recs[0], color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
                }
            }
        }

        public static void DrawGeneralAvatar(string id, Vector2 pos, float alpha, float? scale = null, bool isTemp = true, TextureShape shape = TextureShape.None, float[] shapeParams = null)
        {
            if (String.IsNullOrEmpty(id))
            {
                CacheManager.DrawAvatar(@"Avatars\General\Custom.jpg", pos + new Vector2(3, 3), Color.White * alpha, scale == null ? 1f : (float)scale, false, isTemp, shape, shapeParams);
            }
            else if (id.StartsWith("Avatar"))
            {
                if (!id.Contains("."))
                {
                    id = id + ".jpg";
                }
                CacheManager.DrawAvatar(id, pos + new Vector2(3, 3), Color.White * alpha, scale == null ? 0.5f : 0.5f * (float)scale, true, isTemp, shape, shapeParams);
            }
            else
            {
                if (id.Contains('-'))
                {
                    id = id.Split('-')[1];
                }
                CacheManager.DrawAvatar(@"Avatars\General\" + id + ".jpg", pos + new Vector2(3, 3), Color.White * alpha, scale == null ? 1f : (float)scale, false, isTemp, shape, shapeParams);
            }
        }

        public static void DrawAvatar(string name, Vector2 pos, Color color, float scale, bool isUser = false, bool isTemp = true, TextureShape shape = TextureShape.None, float[] shapeParams = null)
        {
            if (!String.IsNullOrEmpty(name))
            {
                float density = 1f;
                Texture2D tex = shape == TextureShape.None ? LoadTextureForDraw(name, isUser, isTemp, out density) : LoadAvatar(name, isUser, isTemp, shape, shapeParams);
                if (tex != null && !tex.IsDisposed)
                {
                    DrawTexture(tex, density, pos, null, color, 0f, Vector2.Zero, new Vector2(scale, scale), SpriteEffects.None, 0f);
                }
            }
        }

        public static void DrawAvatar(string name, Rectangle pos, Color color, bool isUser = false, bool isTemp = true, TextureShape shape = TextureShape.None, float[] shapeParams = null, float depth = 0f)
        {
            if (!String.IsNullOrEmpty(name))
            {
                float density = 1f;
                Texture2D tex = shape == TextureShape.None ? LoadTextureForDraw(name, isUser, isTemp, out density) : LoadAvatar(name, isUser, isTemp, shape, shapeParams);
                if (tex != null && !tex.IsDisposed)
                {
                    if (Scale != Vector2.One)
                    {
                        pos = new Rectangle(Convert.ToInt16(pos.X * Scale.X), Convert.ToInt16(pos.Y * Scale.Y), Convert.ToInt16(pos.Width * Scale.X), Convert.ToInt16(pos.Height * Scale.Y));
                    }
                    DrawTexture(tex, density, pos, null, color, 0f, Vector2.Zero, SpriteEffects.None, depth);
                }
            }
        }

        public static void DrawAvatar(string name, Vector2 pos, Color color, Vector2 scale, Rectangle? source = null, bool isUser = false, bool isTemp = true)
        {
            Texture2D tex = LoadTextureForDraw(name, isUser, isTemp, out float density);
            if (tex != null && !tex.IsDisposed)
            {
                DrawTexture(tex, density, pos, source, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
            }
        }

        /// <summary>
        /// 获取人物头像
        /// </summary>
        /// <param name="person"></param>
        /// <param name="pos"></param>
        /// <param name="depth"></param>
        /// <param name="size"></param>
        /// <param name="color"></param>
        public static void DrawZhsanAvatar(Person person, Rectangle pos, float depth, PortraitSize size = PortraitSize.Medium, Color? color = null, PortraitDefaultType? type = null)
        {
            var path = GetPersonPortraitPath(person, type , size);

            var drawColor = color ?? Color.White;

            DrawAvatar(path, pos, drawColor, false, true, TextureShape.None, null, depth);
        }

        /// <summary>
        /// 获取人物头像
        /// </summary>
        /// <param name="index"></param>
        /// <param name="pos"></param>
        /// <param name="depth"></param>
        /// <param name="size"></param>
        /// <param name="color"></param>
        /// <param name="type"></param>
        public static void DrawZhsanAvatar(int index, Rectangle pos, float depth, PortraitSize size = PortraitSize.Medium, Color? color = null, PortraitDefaultType? type = null)
        {
            var path = GetPersonPortraitPath(index, type , size);

            var drawColor = color ?? Color.White;

            DrawAvatar(path, pos, drawColor, false, true, TextureShape.None, null, depth);
        }

        /// <summary>
        /// 获取人物头像的材质，供不经过DrawZhsanAvatar自行绘制的地方（如Myra控件）使用。
        /// 材质放在临时缓存里，可能被清理，使用前要检查IsDisposed，失效了就重新取
        /// </summary>
        /// <param name="person"></param>
        /// <param name="size"></param>
        /// <returns>找不到头像文件时返回null</returns>
        public static Texture2D LoadZhsanAvatar(Person person, PortraitSize size = PortraitSize.Medium)
        {
            var path = GetPersonPortraitPath(person, null, size);

            return String.IsNullOrEmpty(path) ? null : LoadTextureForDraw(path, false, true, out _);
        }

        /// <summary>
        /// 只查内存临时缓存里的头像材质，未加载时不读磁盘。返回true表示已命中缓存（含明确无图）
        /// </summary>
        public static bool TryGetCachedZhsanAvatar(Person person, PortraitSize size, out Texture2D texture)
        {
            var path = GetPersonPortraitPath(person, null, size);
            if (String.IsNullOrEmpty(path))
            {
                texture = null;
                return true;
            }

            string lookup = path;
            if (Session.UIScale > 1f)
            {
                string hiRes = GetHiResName(path);
                if (hiRes != null)
                {
                    lookup = hiRes;
                }
            }

            lock (TextureTempDics)
            {
                if (TextureTempDics.TryGetValue(lookup, out texture) && (texture == null || !texture.IsDisposed))
                {
                    return true;
                }
            }

            texture = null;
            return false;
        }

        /// <summary>
        /// 获取头像路径
        /// </summary>
        /// <param name="person"></param>
        /// <param name="type"></param>
        /// <param name="size"></param>
        /// <returns></returns>
        private static string GetPersonPortraitPath(Person person, PortraitDefaultType? type = null, PortraitSize size = PortraitSize.Medium)
        {
            var defaultType = type ?? (person == null ? PortraitDefaultType.Military : person.GetPortraitDefaultType());

            var id = person == null ? (int)PortraitDefaultType.Military : person.PictureIndex;
            // 兼容旧存档：此前 malefaceM/U 误含女官默认图 9997，男性武将抽中时自动纠正为对应男性默认头像
            if (person != null && !person.Sex && id == (int)PortraitDefaultType.Female)
            {
                id = (int)defaultType;
            }

            var path = GetPersonPortraitPath(id, defaultType, size);

            return path;
        }

        /// <summary>
        /// 获取头像路径
        /// </summary>
        /// <param name="index"></param>
        /// <param name="type"></param>
        /// <param name="size"></param>
        /// <returns></returns>
        private static string GetPersonPortraitPath(int index, PortraitDefaultType? type = null, PortraitSize size = PortraitSize.Medium)
        {
            var defaultIndex = (int)(type ?? PortraitDefaultType.Military);
            var portraitPack = Setting.Current?.PortraitPack ?? string.Empty;
            var mod = Setting.Current?.MODRuntime ?? string.Empty;
            var key = (index, defaultIndex, size, portraitPack, mod);

            lock (portraitPathCache)
            {
                if (portraitPathCache.TryGetValue(key, out var cachedPath))
                {
                    return cachedPath;
                }
            }

            var customDir = @"Content/Textures/GameComponents/PersonPortrait/Images/Player/";
            var defaultDir = String.IsNullOrWhiteSpace(portraitPack)
                ? @"Content/Textures/GameComponents/PersonPortrait/Images/Default/"
                : $"Portraits/{portraitPack}/";

            var suffix = size == PortraitSize.Medium ? string.Empty : "s";

            string TryFind(string dir, int picIndex, string picSuffix, bool checkMod)
            {
                var path = $"{dir}{picIndex}{picSuffix}.jpg";
                if (checkMod)
                {
                    var modPath = ReplaceModPath(path);
                    if (!String.Equals(modPath, path, StringComparison.Ordinal) && Platform.Current.FileExists(modPath))
                    {
                        return modPath;
                    }
                }
                return Platform.Current.FileExists(path) ? path : string.Empty;
            }

            // 1. 优先查玩家自定义专属图（小图缺失时回退自身大图，避免落回默认图）
            string resolved = TryFind(customDir, index, suffix, false);
            if (resolved.Length == 0 && suffix.Length > 0)
            {
                resolved = TryFind(customDir, index, string.Empty, false);
            }

            // 2. 查 MOD 与默认/头像包专属图（优先目标尺寸，小图缺失时回退专属大图）
            if (resolved.Length == 0)
            {
                resolved = TryFind(defaultDir, index, suffix, true);
            }
            if (resolved.Length == 0 && suffix.Length > 0)
            {
                resolved = TryFind(defaultDir, index, string.Empty, true);
            }

            // 3. 兜底使用默认通用头像（先按目标尺寸查小头像如 9999s.jpg，缺失时再退回大头像）
            if (resolved.Length == 0)
            {
                resolved = TryFind(defaultDir, defaultIndex, suffix, true);
            }
            if (resolved.Length == 0 && suffix.Length > 0)
            {
                resolved = TryFind(defaultDir, defaultIndex, string.Empty, true);
            }

            lock (portraitPathCache)
            {
                portraitPathCache[key] = resolved;
            }
            return resolved;
        }

        /// <summary>
        /// 替换mod路径
        /// </summary>
        /// <param name="path"></param>
        /// <returns></returns>
        private static string ReplaceModPath(string path)
        {
            var mod = Setting.Current.MODRuntime;
            if (Setting.Current != null && !String.IsNullOrEmpty(mod))
                path = path.Replace("Content", $"MODs/{mod}");

            return path;
        }

        public static void DrawShape(string name, TextureShape shape, float[] shapeParms, Vector2 pos, Color color, Vector2 scale, Rectangle? source = null, bool isTemp = true)
        {
            Texture2D tex = LoadShapeTexture(name, isTemp, shape, shapeParms);
            if (tex != null && !tex.IsDisposed)
            {
                Session.Current.SpriteBatch.Draw(tex, pos, source, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
            }
        }

        public static string CheckTextCache(SpriteFont font, string text, bool checkTradition, bool upload)
        {
            return text.NullToString();
        }

        public static void DrawString(SpriteFont font, string text, Vector2 pos, Color color, bool checkTradition = false, bool upload = false)
        {
            if (!String.IsNullOrEmpty(text))
            {
                TextManager.DrawTexts(text, FontPair, pos, color);
            }
        }

        public static void DrawString(SpriteFont font, string text, Vector2 pos, Color color, float rotation, Vector2 origin, float scale, SpriteEffects effects, float layerDepth, bool checkTradition = false, bool upload = false)
        {
            if (!String.IsNullOrEmpty(text))
            {
                TextManager.DrawTexts(text, FontPair, pos, color, 0, scale, layerDepth);
            }
        }
        
        /// <summary>
        /// 画文字并返回文字范围的矩形列表（支持多行文字）
        /// </summary>
        /// <param name="font"></param>
        /// <param name="text"></param>
        /// <param name="pos"></param>
        /// <param name="color"></param>
        /// <param name="rotation"></param>
        /// <param name="origin"></param>
        /// <param name="scale"></param>
        /// <param name="effects"></param>
        /// <param name="layerDepth"></param>
        /// <param name="checkTradition"></param>
        /// <param name="upload"></param>
        /// <returns>返回文字范围的矩形列表</returns>
        public static List<Bounds> DrawStringReturnBounds(SpriteFont font, string text, Vector2 pos, Color color, float rotation, Vector2 origin, float scale, SpriteEffects effects, float layerDepth, bool checkTradition = false, bool upload = false)
        {
            if (!String.IsNullOrEmpty(text))
            {
                return TextManager.DrawTextsReturnBounds(text, FontPair, pos, color, 0, scale, layerDepth);
            }
            return new List<Bounds>();
        }

        public static List<Bounds> DrawStringReturnBounds(SpriteBatch batch,SpriteFont font, string text, Vector2 pos, Color color, float rotation, Vector2 origin, float scale, SpriteEffects effects, float layerDepth, bool checkTradition = false, bool upload = false)
        {
            if (!String.IsNullOrEmpty(text))
            {
                return TextManager.DrawTextsReturnBounds(batch, text, FontPair, pos, color, 0, scale, layerDepth);
            }
            return new List<Bounds>();
        }

        /// <summary>
        /// 计算文字的边界范围
        /// </summary>
        /// <param name="font"></param>
        /// <param name="text"></param>
        /// <param name="pos"></param>
        /// <param name="scale"></param>
        /// <param name="checkTradition"></param>
        /// <param name="upload"></param>
        /// <returns></returns>
        public static List<Bounds> CalculateTextBounds(SpriteFont font, string text, Vector2 pos, float scale,  bool checkTradition = false, bool upload = false)
        {
            if (!String.IsNullOrEmpty(text))
            {
                return TextManager.CalcTextsBounds(text, FontPair, pos, 0, scale);
            }
            return new List<Bounds>();
        }

        /// <summary>
        /// 将文字处理成自动换行
        /// </summary>
        /// <param name="font">字体</param>
        /// <param name="text">要处理的文字</param>
        /// <param name="lineWidth">行宽度</param>
        /// <param name="scale">缩放倍数</param>
        /// <param name="checkTradition"></param>
        /// <param name="upload"></param>
        /// <returns>返回经过自动换行处理过的文字</returns>
        public static string AutoWrap(SpriteFont font,string text,float lineWidth,float scale, bool checkTradition = false, bool upload = false)
        {
            if (!String.IsNullOrEmpty(text))
            {
                return TextManager.HandleAutoWrap(text, FontPair, lineWidth, scale);
            }

            return null;
        }

        private static bool FileExistsCached(string path)
        {
            if (String.IsNullOrEmpty(path)) return false;
            lock (fileExistsCache)
            {
                if (fileExistsCache.TryGetValue(path, out bool exists))
                {
                    return exists;
                }
            }
            bool found = Platform.Current.FileExists(path);
            lock (fileExistsCache)
            {
                fileExistsCache[path] = found;
            }
            return found;
        }

        public static void DrawTreasure(Treasure treasure, Rectangle rec, Rectangle? source, Color color, float rotation, Vector2 origin, SpriteEffects effect, float depth)
        {
            if (FileExistsCached(treasure.Picture?.Name))
            {
                CacheManager.Draw(treasure.Picture, rec, source, color, rotation, origin, effect, depth);
            }
            else
            {
                try
                {
                    CacheManager.Draw("Content/Textures/Resources/Treasure/9999.png", rec, source, color, rotation, origin, effect, depth);
                }
                catch
                {
                }
            }
        }
    }
}
