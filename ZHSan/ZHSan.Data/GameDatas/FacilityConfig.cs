
namespace GameDatas;

public class FacilityConfig
{
    public int Id { get; set; }

    /// <summary>
    /// 设施等级Id
    /// </summary>
    public int LevelId { get; set; }

    /// <summary>
    /// 耐久
    /// </summary>
    public int Endurance { get; set; }

    /// <summary>
    /// 是否处于正常运作状态（旧存档/剧本缺失时为 null，加载后兼容继承城池的 FacilityEnabled）
    /// </summary>
    public bool? Enabled { get; set; }
}