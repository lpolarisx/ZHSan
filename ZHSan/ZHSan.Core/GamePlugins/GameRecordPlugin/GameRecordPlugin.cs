using GameGlobal;
using GameManager;
using GameObjects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Platforms;
using PluginInterface;
using PluginInterface.BaseInterface;
using System;
//using System.Drawing;
using System.Xml;
using WorldOfTheThreeKingdoms;


namespace GameRecordPlugin
{

    public class GameRecordPlugin : GameObject, IGameRecord, IBasePlugin, IPluginXML, IPluginGraphics, IScreenDisableRects
    {
        private string author = "clip_on";
        private const string DataPath = @"Content\Textures\GameComponents\GameRecord\Data\";
        private string description = "游戏记录";
        private GameRecord gameRecord = new GameRecord();
        
        private const string Path = @"Content\Textures\GameComponents\GameRecord\";
        private string pluginName = "GameRecordPlugin";
        private string version = "1.0.0";
        private const string XMLFilename = "GameRecordData.xml";

        public void AddBranch(object gameObject, string branchName, Microsoft.Xna.Framework.Point position)
        {
            this.gameRecord.AddBranch(gameObject as GameObject, branchName, position);
           // this.gameRecord.AddBranch1(gameObject as GameObject, branchName, position);
        }

        public void AddDisableRects()
        {
            this.gameRecord.AddDisableRects();
        }

        public void Clear()
        {
            this.gameRecord.Clear();
        }

        public void Dispose()
        {
        }

        public void Draw()
        {
            this.gameRecord.Draw();
        }

        public void Initialize(Screen screen)
        {
        }

        public void LoadDataFromXMLDocument(string filename)
        {
            Font font;
            Microsoft.Xna.Framework.Color color;
            XmlDocument document = new XmlDocument();
            string xml = Platform.Current.LoadText(filename);
            document.LoadXml(xml);
            XmlNode nextSibling = document.FirstChild.NextSibling;
            XmlNode node = nextSibling.ChildNodes.Item(0);
            this.gameRecord.Align = (ToolAlign) Enum.Parse(typeof(ToolAlign), node.Attributes.GetNamedItem("Align").Value);
            this.gameRecord.Width = int.Parse(node.Attributes.GetNamedItem("Width").Value);
            node = nextSibling.ChildNodes.Item(1);
            this.gameRecord.ToolTexture = CacheManager.GetTempTexture(@"Content\Textures\GameComponents\GameRecord\Data\" + node.Attributes.GetNamedItem("FileName").Value);
            this.gameRecord.ToolSelectedTexture = CacheManager.GetTempTexture(@"Content\Textures\GameComponents\GameRecord\Data\" + node.Attributes.GetNamedItem("Selected").Value);
            this.gameRecord.ToolDisplayTexture = this.gameRecord.ToolTexture;
            this.gameRecord.ToolClient = StaticMethods.LoadRectangleFromXMLNode(node);
            node = nextSibling.ChildNodes.Item(2);
            this.gameRecord.PopSoundFile = @"Content\Sound\" + node.Attributes.GetNamedItem("PopSoundFile").Value;
            this.gameRecord.RecordBackgroundTexture = CacheManager.GetTempTexture(@"Content\Textures\GameComponents\GameRecord\Data\" + node.Attributes.GetNamedItem("FileName").Value);
            this.gameRecord.RecordBackgroundClient = StaticMethods.LoadRectangleFromXMLNode(node);
            this.gameRecord.RecordShowPosition = (ShowPosition) Enum.Parse(typeof(ShowPosition), node.Attributes.GetNamedItem("Position").Value);
            node = nextSibling.ChildNodes.Item(3);
            this.gameRecord.Record.ClientWidth = this.gameRecord.RecordBackgroundClient.Width;
            this.gameRecord.Record.ClientHeight = 600;
            this.gameRecord.Record.RowMargin = int.Parse(node.Attributes.GetNamedItem("RowMargin").Value);
            StaticMethods.LoadFontAndColorFromXMLNode(node, out font, out color);
            this.gameRecord.Record.Builder = font;  //.SetFreeTextBuilder(font);
            this.gameRecord.Record.DefaultColor = color;
            this.gameRecord.TextTree.LoadFromXmlFile(@"Content\Data\Plugins\RecordTextTree.xml");
            EnsureDefaultRecordBranches();
            node = nextSibling.ChildNodes.Item(4);
            this.gameRecord.Tool1Texture = CacheManager.GetTempTexture(@"Content\Textures\GameComponents\GameRecord\Data\" + node.Attributes.GetNamedItem("FileName").Value);
            this.gameRecord.Tool1SelectedTexture = CacheManager.GetTempTexture(@"Content\Textures\GameComponents\GameRecord\Data\" + node.Attributes.GetNamedItem("Selected").Value);
            this.gameRecord.Tool1DisplayTexture = this.gameRecord.Tool1Texture;
            this.gameRecord.Tool1Client = StaticMethods.LoadRectangleFromXMLNode(node);
        }

        public void RemoveDisableRects()
        {
            this.gameRecord.RemoveDisableRects();
        }

        private void EnsureDefaultRecordBranches()
        {
            if (this.gameRecord.TextTree.HasItem("PersonCanStudy"))
            {
                return;
            }

            var branch = new GameFreeText.GameObjectTextBranch
            {
                BranchName = "PersonCanStudy"
            };
            branch.Leaves.Add(CreatePropertyLeaf("TextDestinationString", 4291469309u));
            branch.Leaves.Add(CreateTextLeaf("的", 4292730333u));
            branch.Leaves.Add(CreatePropertyLeaf("Name", 4286890495u));
            branch.Leaves.Add(CreateTextLeaf("可修习", 4292730333u));
            branch.Leaves.Add(CreatePropertyLeaf("TextResultString", 4293771363u));
            branch.Leaves.Add(CreateTextLeaf("。", 4292730333u));
            branch.Leaves.Add(CreateTextLeaf(@"\n", 4292730333u));
            this.gameRecord.TextTree.AddItem(branch.BranchName, branch);
        }

        private static GameFreeText.GameObjectTextLeaf CreatePropertyLeaf(string property, uint argb)
        {
            return new GameFreeText.GameObjectTextLeaf
            {
                Property = property,
                TextColor = ColorFromArgb(argb)
            };
        }

        private static GameFreeText.GameObjectTextLeaf CreateTextLeaf(string text, uint argb)
        {
            return new GameFreeText.GameObjectTextLeaf
            {
                Text = text,
                TextColor = ColorFromArgb(argb)
            };
        }

        private static Color ColorFromArgb(uint argb)
        {
            return new Color
            {
                PackedValue = (argb & 0xFF000000u) | ((argb & 0x00FF0000u) >> 16) | (argb & 0x0000FF00u) | ((argb & 0x000000FFu) << 16)
            };
        }

        public void ResetRecordShowPosition()
        {
            this.gameRecord.SetDisplayOffset(this.gameRecord.RecordShowPosition);
        }

        public void SetGraphicsDevice()
        {
            this.LoadDataFromXMLDocument(@"Content\Data\Plugins\GameRecordData.xml");
        }

        public void SetScreen(Screen screen)
        {
            this.gameRecord.Initialize(screen);
        }

        public void Update(GameTime gameTime)
        {
            this.gameRecord.Update();
        }

        public string Author
        {
            get
            {
                return this.author;
            }
        }

        public string Description
        {
            get
            {
                return this.description;
            }
        }

        public object Instance
        {
            get
            {
                return this;
            }
        }

        public bool IsRecordShowing
        {
            get
            {
                return this.gameRecord.IsRecordShowing;
            }
        }

        public string PluginName
        {
            get
            {
                return this.pluginName;
            }
        }

        public object ToolInstance
        {
            get
            {
                return this.gameRecord;
            }
        }

        public string Version
        {
            get
            {
                return this.version;
            }
        }
    }
}

