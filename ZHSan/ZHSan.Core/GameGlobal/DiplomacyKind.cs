namespace GameGlobal
{
    /// <summary>
    /// 玩家可以主动开展的外交方式
    /// </summary>
    public enum DiplomacyKind
    {
        /// <summary>
        /// 亲善
        /// </summary>
        Enhance,

        /// <summary>
        /// 结盟
        /// </summary>
        Ally,

        /// <summary>
        /// 解除同盟
        /// </summary>
        Reset,

        /// <summary>
        /// 声讨
        /// </summary>
        Denounce,

        /// <summary>
        /// 停战
        /// </summary>
        Truce,

        /// <summary>
        /// 劝降
        /// </summary>
        QuanXiang,

        /// <summary>
        /// 谈判：按谈成的条款派使者出发
        /// </summary>
        Negotiate,

        /// <summary>
        /// 正式宣战（或撕毁停战/互不侵犯/借道条约强行宣战）
        /// </summary>
        DeclareWar,

        /// <summary>
        /// 主动终止物产通商协定
        /// </summary>
        CancelTrade,

        /// <summary>
        /// 提前撤销互不侵犯条约
        /// </summary>
        CancelNonAggression,

        /// <summary>
        /// 提前取消军事通行（借道）条约
        /// </summary>
        CancelPassage,

        /// <summary>
        /// 颁诏册封（挟天子或称帝势力对诸侯颁赐官爵）
        /// </summary>
        ConferTitle,

        /// <summary>
        /// 尊奉进贡（向挟天子势力上表进贡换取朝廷贡献与好感）
        /// </summary>
        PayHomage,

        /// <summary>
        /// 解除藩属（宗主释放藩属，或藩属反叛独立）
        /// </summary>
        CancelVassal
    }
}
