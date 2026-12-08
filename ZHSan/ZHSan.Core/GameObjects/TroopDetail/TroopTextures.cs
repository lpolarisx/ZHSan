using GameManager;
using Microsoft.Xna.Framework.Graphics;
using Platforms;
using System;
using System.Runtime.InteropServices;
using WorldOfTheThreeKingdoms;



namespace GameObjects.TroopDetail
{

    [StructLayout(LayoutKind.Sequential)]
    public struct TroopTextures
    {
        public string MoveTextureFileName;
        private PlatformTexture moveTexture;
        public string AttackTextureFileName;
        private PlatformTexture attackTexture;
        public string BeAttackedTextureFileName;
        private PlatformTexture beAttackedTexture;
        public string CastTextureFileName;
        private PlatformTexture castTexture;
        public string BeCastedTextureFileName;
        private PlatformTexture beCastedTexture;

        public int TextureWidth
        {
            get
            {
                return 1280;  // Platform.IsMobilePlatForm ? 600 : 1280;
            }
        }

        public int TextureHeight
        {
            get
            {
                return 1024;  // Platform.IsMobilePlatForm ? 480 : 1024;
            }
        }

        private PlatformTexture GetOrSyncTexture(ref PlatformTexture field, string fileName)
        {
            if (field == null)
            {
                field = CacheManager.GetTempTexture(fileName);
                field.Width = TextureWidth;
                field.Height = TextureHeight;
            }
            CacheManager.TrySyncTextureSize(field);
            return field;
        }

        public PlatformTexture MoveTexture
        {
            get => this.GetOrSyncTexture(ref this.moveTexture, this.MoveTextureFileName);
        }
        public PlatformTexture AttackTexture
        {
            get => this.GetOrSyncTexture(ref this.attackTexture, this.AttackTextureFileName);
        }
        public PlatformTexture BeAttackedTexture
        {
            get => this.GetOrSyncTexture(ref this.beAttackedTexture, this.BeAttackedTextureFileName);
        }
        public PlatformTexture CastTexture
        {
            get
            {
                if (this.castTexture == null && this.CastTextureFileName == this.AttackTextureFileName)
                {
                    this.castTexture = this.AttackTexture;
                    return this.castTexture;
                }
                return this.GetOrSyncTexture(ref this.castTexture, this.CastTextureFileName);
            }
        }
        public PlatformTexture BeCastedTexture
        {
            get
            {
                if (this.beCastedTexture == null && this.BeCastedTextureFileName == this.BeAttackedTextureFileName)
                {
                    this.beCastedTexture = this.BeAttackedTexture;
                    return this.beCastedTexture;
                }
                return this.GetOrSyncTexture(ref this.beCastedTexture, this.BeCastedTextureFileName);
            }
        }
        //public void Dispose()
        //{
        //    if (this.moveTexture != null)
        //    {
        //        this.moveTexture.Dispose();
        //        this.moveTexture = null;
        //    }
        //    if (this.attackTexture != null)
        //    {
        //        this.attackTexture.Dispose();
        //        this.attackTexture = null;
        //    }
        //    if (this.beAttackedTexture != null)
        //    {
        //        this.beAttackedTexture.Dispose();
        //        this.beAttackedTexture = null;
        //    }
        //    if (this.castTexture != null)
        //    {
        //        this.castTexture.Dispose();
        //        this.castTexture = null;
        //    }
        //    if (this.beCastedTexture != null)
        //    {
        //        this.beCastedTexture.Dispose();
        //        this.beCastedTexture = null;
        //    }
        //}
    }
}

