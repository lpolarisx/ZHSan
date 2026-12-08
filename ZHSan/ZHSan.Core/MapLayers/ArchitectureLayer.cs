using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using		GameGlobal;
using		GameObjects;
using GameFreeText;
using		Microsoft.Xna.Framework;
using WorldOfTheThreeKingdoms;
using Microsoft.Xna.Framework.Graphics;
using GameObjects.Animations;
using WorldOfTheThreeKingdoms.Resources;
using Platforms;
using GameManager;

namespace WorldOfTheThreeKingdoms.GameScreens.ScreenLayers

{
    public class ArchitectureLayer
    {
        //private ArchitectureList Architectures;
        
        static Point currentFrame = new Point(0, 0);
        int timeSinceLastFrame = 0;
        int millisecondsPerFrame = 180;
        Point frameSize = new Point(100, 100);
        Point sheetSize = new Point(6, 1);
        private GetDisplayRectangle cachedGetDestination;
        private readonly Dictionary<string, string> flagFirstCharCache = new Dictionary<string, string>();

        private string GetFlagFirstChar(Faction faction)
        {
            string name = faction.ToString();
            if (string.IsNullOrEmpty(name)) return string.Empty;
            if (!flagFirstCharCache.TryGetValue(name, out string firstChar))
            {
                firstChar = name.Substring(0, 1);
                flagFirstCharCache[name] = firstChar;
            }
            return firstChar;
        }

        public void Draw(Point viewportSize, GameTime gameTime)
        {
            var mainGameScreen = Session.MainGame.mainGameScreen;
            var mainMapLayer = mainGameScreen.mainMapLayer;
            var scenario = Session.Current.Scenario;
            cachedGetDestination ??= mainMapLayer.GetDestination;

            foreach (var architecture in scenario.Architectures.Values)
            {
                if (mainGameScreen.ShowArchitectureConnectedLine && mainMapLayer.TileInScreen(architecture.zhongxindian))
                {
                    this.drawArchitectureConnectedLine(architecture);
                }

                Color zainanyanse = architecture.youzainan ? Color.Red : Color.White;
                bool hasNumbers = !architecture.IncrementNumberList.IsEmpty || !architecture.DecrementNumberList.IsEmpty;
                bool archNumbersAllowed = false;
                bool archNumbersDrawn = false;
                bool anyTileOffscreen = false;
                if (hasNumbers)
                {
                    archNumbersAllowed = mainMapLayer.TileInScreen(architecture.Position)
                        && (Session.GlobalVariables.SkyEye || scenario.NoCurrentPlayer || scenario.CurrentPlayer.IsArchitectureKnown(architecture));
                }

                foreach (Point point in architecture.ArchitectureArea.Area)
                {
                    if (mainMapLayer.TileInScreen(point))
                    {
                        if ((point == architecture.zhongxindian || scenario.ScenarioMap.UseSimpleArchImages))
                        {
                            var texture = this.huoqujianzhutupian(architecture);
                            if (texture != null)
                            {
                                CacheManager.Draw(texture, mainMapLayer.huoqujianzhujuxing(point, architecture), null, zainanyanse, 0, Vector2.Zero, SpriteEffects.None, 0.8f);
                            }
                        }

                        if (point == architecture.dingdian && point.Y > 0)
                        {
                            Rectangle jianzhubiaotiPosition = mainMapLayer.GetDestination(point);

                            Rectangle jianzhubiaotibeijingweizhi = new Rectangle(
                                jianzhubiaotiPosition.X + mainMapLayer.TileWidth / 2 - architecture.CaptionTexture.Width / 2,
                                jianzhubiaotiPosition.Y + mainMapLayer.TileHeight / 2 - architecture.CaptionTexture.Height / 2,
                                architecture.CaptionTexture.Width,
                                architecture.CaptionTexture.Height);
                            CacheManager.Draw(architecture.CaptionTexture, jianzhubiaotibeijingweizhi, null, Color.White, 0, Vector2.Zero, SpriteEffects.None, 0.79996f);

                            if (architecture.ResourceKinds.Count > 0)
                            {
                                this.drawResourceKinds(architecture, jianzhubiaotibeijingweizhi);
                            }

                            if (architecture.BelongedFaction != null && mainMapLayer.TileInScreen(architecture.jianzhuqizi.qizipoint))      //不是空城的话绘制旗子
                            {
                                timeSinceLastFrame += gameTime.ElapsedGameTime.Milliseconds;
                                if (timeSinceLastFrame > millisecondsPerFrame)
                                {
                                    timeSinceLastFrame -= millisecondsPerFrame;
                                    ++currentFrame.X;
                                    if (currentFrame.X >= sheetSize.X)
                                    {
                                        currentFrame.X = 0;
                                    }
                                }

                                var des = mainMapLayer.GetDestination(architecture.jianzhuqizi.qizipoint);

                                var rec = new Rectangle(currentFrame.X * frameSize.X,
                                      currentFrame.Y * frameSize.Y,
                                      frameSize.X,
                                      frameSize.Y);

                                CacheManager.Draw(mainGameScreen.Textures.qizitupian, des, rec,
                                architecture.BelongedFaction.FactionColor, 0, Vector2.Zero, SpriteEffects.None, 0.79998f);

                                // 字号是按地图格宽100时的旗子大小定的，随旗子一起缩放
                                var scale = des.Width / 100f;

                                var text = GetFlagFirstChar(architecture.BelongedFaction);
                                var pos = mainMapLayer.huoquqizijuxing(architecture.jianzhuqizi.qizipoint);
                                var color = Color.White;

                                CacheManager.DrawString(Session.Current.Font, text, new Vector2(pos.X, pos.Y), color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0.7999f);

                                if (architecture.huangdisuozai)
                                {
                                    CacheManager.Draw(mainGameScreen.Textures.huangditupian,
                                        mainMapLayer.GetDestination(new Point(architecture.jianzhuqizi.qizipoint.X + 1, architecture.jianzhuqizi.qizipoint.Y)),
                                        null, Color.White, 0, Vector2.Zero, SpriteEffects.None, 0.8f);
                                }

                            }
                        } //end      if (point == architecture.ArchitectureArea.TopLeft && point.Y>0)

                        if (hasNumbers)
                        {
                            if (archNumbersAllowed)
                            {
                                if (!archNumbersDrawn)
                                {
                                    archNumbersDrawn = true;
                                    if (!architecture.IncrementNumberList.IsEmpty)
                                    {
                                        architecture.IncrementNumberList.Draw(scenario.GameCommonData.NumberGenerator, cachedGetDestination, mainMapLayer.TileWidth, gameTime);
                                    }
                                    if (!architecture.DecrementNumberList.IsEmpty)
                                    {
                                        architecture.DecrementNumberList.Draw(scenario.GameCommonData.NumberGenerator, cachedGetDestination, mainMapLayer.TileWidth, gameTime);
                                    }
                                }
                                if (!architecture.DecrementNumberList.IsEmpty)
                                {
                                    CacheManager.Draw(mainGameScreen.Textures.TileFrameTextures[2], mainMapLayer.GetDestination(point), null, Color.White, 0f, Vector2.Zero, SpriteEffects.None, 0.799f);
                                }
                            }
                            else
                            {
                                anyTileOffscreen = true;
                            }
                        }
                    }
                    else if (hasNumbers)
                    {
                        anyTileOffscreen = true;
                    }
                }

                if (hasNumbers && anyTileOffscreen)
                {
                    architecture.IncrementNumberList.Clear();
                    architecture.DecrementNumberList.Clear();
                }
            }
        }

        // 资源图标画在城名左侧并与城名垂直居中，压住城名左端一点，多个资源依次向左排
        private void drawResourceKinds(Architecture architecture, Rectangle captionPosition)
        {
            const int spacing = 2;
            const int overlap = 4;
            // 与城名等高，和城名一样不随地图缩放
            int size = captionPosition.Height;
            int x = captionPosition.X + overlap - size;
            int y = captionPosition.Y + captionPosition.Height / 2 - size / 2;

            foreach (var resourceKind in architecture.ResourceKinds.Values)
            {
                var texture = Session.MainGame.mainGameScreen.Textures.GetResourceKindTexture(resourceKind.ID);
                if (texture != null)
                {
                    CacheManager.Draw(texture, new Rectangle(x, y, size, size), null, Color.White, 0, Vector2.Zero, SpriteEffects.None, 0.79995f);
                }
                x -= size + spacing;
            }
        }

        private void drawArchitectureConnectedLine(Architecture architecture)
        {
            int linkType;
            foreach (var connectedArchitecture in architecture.AILandLinks)
            {
                linkType = connectedArchitecture.AILandLinks.Contains(architecture) ? 0 : 2;
                drawConnectedLineArchitectureToArchitecture(architecture, connectedArchitecture, linkType);

            }
            foreach (var connectedArchitecture in architecture.AIWaterLinks)
            {
                linkType = connectedArchitecture.AIWaterLinks.Contains(architecture) ? 1 : 2;
                drawConnectedLineArchitectureToArchitecture(architecture, connectedArchitecture, linkType);
            }
        }

        private void drawConnectedLineArchitectureToArchitecture(Architecture architecture, Architecture connectedArchitecture, int linkType)
        {
            this.drawPointToPointLine(Session.MainGame.mainGameScreen.mainMapLayer.GetCenterCoordinate(architecture.zhongxindian), Session.MainGame.mainGameScreen.mainMapLayer.GetCenterCoordinate(connectedArchitecture.zhongxindian), linkType);
        }

        private void drawPointToPointLine(Point point1, Point point2, int linkType)
        {

            if (Math.Abs(point2.Y - point1.Y) <= Math.Abs(point2.X - point1.X))
            {
                int x, x1, x2;
                if (point1.X < point2.X)
                {
                    x1 = point1.X;
                    x2 = point2.X;
                }
                else
                {
                    x1 = point2.X;
                    x2 = point1.X;
                }
                for (x = x1; x < x2; x += 2)
                {
                    Rectangle rectangle = new Rectangle(x, (x - point1.X) * (point2.Y - point1.Y) / (point2.X - point1.X) + point1.Y, 3, 3);

                    this.drawLinkLinePoint(linkType, rectangle);

                }
            }
            else
            {
                int y, y1, y2;
                if (point1.Y  < point2.Y )
                {
                    y1 = point1.Y ;
                    y2 = point2.Y ;
                }
                else
                {
                    y1 = point2.Y ;
                    y2 = point1.Y ;
                }
                for (y = y1; y < y2; y += 2)
                {
                    Rectangle rectangle = new Rectangle((y - point1.Y) * (point2.X - point1.X) / (point2.Y - point1.Y) + point1.X , y, 3, 3);

                    this.drawLinkLinePoint(linkType, rectangle);
                }
            }
        }

        private void drawLinkLinePoint(int linkType, Rectangle rectangle)
        {
            if (linkType == 0)
            {
                CacheManager.Draw(Session.MainGame.mainGameScreen.Textures.LandConnect, rectangle, null, Color.White, 0, Vector2.Zero, SpriteEffects.None, 0.7999f);

            }
            else if (linkType == 1)
            {
                CacheManager.Draw(Session.MainGame.mainGameScreen.Textures.WaterConnect , rectangle, null, Color.White, 0, Vector2.Zero, SpriteEffects.None, 0.7999f);

            }
            else if (linkType == 2)
            {
                CacheManager.Draw(Session.MainGame.mainGameScreen.Textures.SingleConnect , rectangle, null, Color.White, 0, Vector2.Zero, SpriteEffects.None, 0.7999f);
            }
        }


        private PlatformTexture huoqujianzhutupian(Architecture architecture)
        {
            PlatformTexture tupian = architecture.Texture;
            if (Session.Current.Scenario.ScenarioMap.UseSimpleArchImages)
            {
                return tupian;
            }

            if (architecture.Kind.ID == 2)
            {
                if (architecture.JianzhuGuimo == 1)
                {
                    tupian = architecture.Texture;
                }
                else if (architecture.JianzhuGuimo == 3)//小关
                {
                    if (architecture.ArchitectureArea.Area[0].X == architecture.ArchitectureArea.Area[1].X) //竖关
                    {

                        tupian = Session.MainGame.mainGameScreen.Textures.guandetupian[1];
                    }
                    else //横关
                    {

                        tupian = Session.MainGame.mainGameScreen.Textures.guandetupian[0];
                    }
                }
                else if (architecture.JianzhuGuimo == 5)//大关
                {
                    if (architecture.ArchitectureArea.Area[0].X == architecture.ArchitectureArea.Area[1].X) //竖关
                    {
                        tupian = Session.MainGame.mainGameScreen.Textures.guandetupian[2];

                    }
                    else //横关
                    {
                        tupian = architecture.Texture;

                    }

                }

            }
            else
            {
                //try
                //{
                if ((architecture.JianzhuGuimo >= 9) && Session.MainGame.mainGameScreen.Textures.largeCityImg.ContainsKey(architecture.Kind.ID))
                {
                    tupian = Session.MainGame.mainGameScreen.Textures.largeCityImg[architecture.Kind.ID];
                }
                else if ((architecture.JianzhuGuimo >= 4 && architecture.JianzhuGuimo < 9)&& Session.MainGame.mainGameScreen.Textures.mediumCityImg.ContainsKey(architecture.Kind.ID))
                {
                    tupian = Session.MainGame.mainGameScreen.Textures.mediumCityImg[architecture.Kind.ID];
                }
                else
                {
                    tupian = architecture.Texture;
                }
                //}
                //catch (KeyNotFoundException)
                //{
                //    tupian = architecture.Texture;
                //}
            }

            return tupian;
        }

        public void Initialize()
        {
        }
    } 

}
