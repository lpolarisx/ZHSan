using System;
using System.Collections.Generic;
using System.Linq;

namespace GameDatas;

/// <summary>
/// 攻城破墙节奏配置（存放于 CommonData.dat 内 SiegeBalance.json，缺失时使用内置默认）。
/// 支持在 fast（快节奏）/ restrained（克制平衡）/ hardcore（硬核攻坚）三档间一键切换，也可直接微调各档公式参数或新增自定义档位。
/// </summary>
public class SiegeBalanceConfig
{
    public const string PresetFast = "fast";
    public const string PresetRestrained = "restrained";
    public const string PresetHardcore = "hardcore";

    public int Version { get; set; } = 1;

    public string Description { get; set; } =
        "攻城破墙节奏配置：修改 ActivePreset 可在 fast（快节奏）/ restrained（克制平衡）/ hardcore（硬核攻坚）三档间切换，也可直接调整各档参数或新增自定义档位。";

    /// <summary>
    /// 当前生效档位键名（默认 restrained：克制平衡；可选 fast / restrained / hardcore 或自定义键名）
    /// </summary>
    public string ActivePreset { get; set; } = PresetRestrained;

    /// <summary>
    /// 各档位参数表
    /// </summary>
    public Dictionary<string, SiegePacePreset> Presets { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 解析当前配置默认生效的攻城节奏档位
    /// </summary>
    public SiegePacePreset GetActivePreset() => GetPreset(ActivePreset);

    /// <summary>
    /// 按指定档位键名解析攻城节奏参数（为空时回退至 ActivePreset，忽略大小写并兼容中文别名）
    /// </summary>
    public SiegePacePreset GetPreset(string presetKey)
    {
        string raw = string.IsNullOrWhiteSpace(presetKey) ? ActivePreset : presetKey;
        if (Presets != null && Presets.Count > 0)
        {
            string key = NormalizePresetAlias(raw);
            if (TryGetPresetCaseInsensitive(Presets, key, out var matched))
            {
                return matched;
            }
            if (!string.Equals(key, raw, StringComparison.OrdinalIgnoreCase)
                && TryGetPresetCaseInsensitive(Presets, raw, out var rawMatched))
            {
                return rawMatched;
            }
            if (TryGetPresetCaseInsensitive(Presets, PresetRestrained, out var restrained))
            {
                return restrained;
            }
            var first = Presets.Values.FirstOrDefault(v => v != null);
            if (first != null)
            {
                return first;
            }
        }

        var fallbackCfg = CreateDefault();
        string fallbackKey = NormalizePresetAlias(raw);
        return TryGetPresetCaseInsensitive(fallbackCfg.Presets, fallbackKey, out var defaultMatched)
            ? defaultMatched
            : fallbackCfg.Presets[PresetRestrained];
    }

    public static string NormalizePresetKey(string raw)
    {
        string normalized = NormalizePresetAlias(raw);
        return normalized.ToLowerInvariant() switch
        {
            PresetFast => PresetFast,
            PresetHardcore => PresetHardcore,
            _ => PresetRestrained
        };
    }

    private static string NormalizePresetAlias(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return PresetRestrained;
        string trimmed = raw.Trim();
        return trimmed switch
        {
            "快" or "快速" or "快节奏" or "爽快" or "爽快推进" => PresetFast,
            "克制" or "克制平衡" or "平衡" or "标准" or "默认" => PresetRestrained,
            "硬核" or "硬核攻坚" or "慢节奏" => PresetHardcore,
            _ => trimmed
        };
    }

    private static bool TryGetPresetCaseInsensitive(Dictionary<string, SiegePacePreset> map, string key, out SiegePacePreset preset)
    {
        preset = null!;
        if (string.IsNullOrWhiteSpace(key) || map == null) return false;
        if (map.TryGetValue(key, out var exact) && exact != null)
        {
            preset = exact;
            return true;
        }
        foreach (var kv in map)
        {
            if (string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase) && kv.Value != null)
            {
                preset = kv.Value;
                return true;
            }
        }
        return false;
    }

    public static SiegeBalanceConfig CreateDefault()
    {
        return new SiegeBalanceConfig
        {
            Version = 1,
            ActivePreset = PresetRestrained,
            Presets = new Dictionary<string, SiegePacePreset>(StringComparer.OrdinalIgnoreCase)
            {
                [PresetFast] = new SiegePacePreset
                {
                    Name = "快节奏（爽快推进）",
                    Description = "常规部队与器械整体约原版 2.1~2.5 倍。普通小城约 10~12 天、有墙城无器械 17 天/配冲车 10 天、虎牢关无器械 21 天/配器械 9 天、洛阳无器械 21 天/配器械 13~15 天。",
                    BaseMultiplier = 24.0,
                    OffenceDominationExponent = 0.62,
                    ArchitectureDamageRateExponent = 0.64,
                    StuntDamageRateExponent = 0.72,
                    DominationOffset = 10.0,
                    CapitalDamageMultiplier = 0.80f,
                    MaxEnduranceDamageDropRate = 0.65f,
                    CriticalBaseMultiplier = 1.50f,
                    CriticalConvergeStart = 2.00f,
                    CriticalConvergeSlope = 0.45f,
                    CriticalMultiplierCap = 2.80f
                },
                [PresetRestrained] = new SiegePacePreset
                {
                    Name = "克制平衡（推荐）",
                    Description = "常规部队适度提升（约原版 1.5 倍），专用攻城器械维持强力（约原版 2.2 倍）。普通小城约 15~18 天、有墙城无器械 23 天/配冲车 11 天、虎牢关无器械 29 天/配器械 10 天、洛阳无器械 32 天/配器械 15~18 天。",
                    BaseMultiplier = 19.5,
                    OffenceDominationExponent = 0.62,
                    ArchitectureDamageRateExponent = 0.75,
                    StuntDamageRateExponent = 0.80,
                    DominationOffset = 10.0,
                    CapitalDamageMultiplier = 0.72f,
                    MaxEnduranceDamageDropRate = 0.65f,
                    CriticalBaseMultiplier = 1.50f,
                    CriticalConvergeStart = 2.00f,
                    CriticalConvergeSlope = 0.45f,
                    CriticalMultiplierCap = 2.80f
                },
                [PresetHardcore] = new SiegePacePreset
                {
                    Name = "硬核攻坚（重防慢节奏）",
                    Description = "常规部队温和提升（约原版 1.35 倍），突出城防与工兵营器械价值。普通小城约 16~20 天、有墙城无器械 26 天/配冲车 13 天、虎牢关无器械 31 天/配器械 11 天、洛阳无器械 34 天/配器械 16~20 天。",
                    BaseMultiplier = 17.5,
                    OffenceDominationExponent = 0.62,
                    ArchitectureDamageRateExponent = 0.74,
                    StuntDamageRateExponent = 0.80,
                    DominationOffset = 10.0,
                    CapitalDamageMultiplier = 0.72f,
                    MaxEnduranceDamageDropRate = 0.65f,
                    CriticalBaseMultiplier = 1.50f,
                    CriticalConvergeStart = 2.00f,
                    CriticalConvergeSlope = 0.45f,
                    CriticalMultiplierCap = 2.80f
                }
            }
        };
    }
}

/// <summary>
/// 单个攻城破墙节奏档位参数：
/// 基础耐久伤害 = (Offence / (Domination + DominationOffset))^OffenceDominationExponent
///               * ArchitectureDamageRate^ArchitectureDamageRateExponent
///               * StuntArchitectureDamageRate^StuntDamageRateExponent
///               * BaseMultiplier * Parameters.ArchitectureDamageRate
/// </summary>
public class SiegePacePreset
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// 基准破城倍率（原版为 11.6；数值越大整体破城越快）
    /// </summary>
    public double BaseMultiplier { get; set; } = 19.5;

    /// <summary>
    /// 攻击/城池统治比值幂次（默认 0.62，与野战部队伤害幂次一致）
    /// </summary>
    public double OffenceDominationExponent { get; set; } = 0.62;

    /// <summary>
    /// 兵种建筑伤害率幂次（越高则冲车/投石/霹雳车相对常规步弓骑的优势越大）
    /// </summary>
    public double ArchitectureDamageRateExponent { get; set; } = 0.75;

    /// <summary>
    /// 特技/科技建筑伤害加成幂次（如攻城演练、破坏城墙）
    /// </summary>
    public double StuntDamageRateExponent { get; set; } = 0.80;

    /// <summary>
    /// 城池统治度分母平滑偏置（默认 10，防止低统治城池伤害剧烈暴走）
    /// </summary>
    public double DominationOffset { get; set; } = 10.0;

    /// <summary>
    /// 都城额外耐久伤害乘数（原版为 0.667 即 ×2/3；0.72 表示都城减伤 28%）
    /// </summary>
    public float CapitalDamageMultiplier { get; set; } = 0.72f;

    /// <summary>
    /// 城墙/科技耐久破坏减免上限（默认 0.65，防止糯胶筑城+满级城墙叠出免疫）
    /// </summary>
    public float MaxEnduranceDamageDropRate { get; set; } = 0.65f;

    /// <summary>
    /// 暴击攻城基础倍率（默认 1.5）
    /// </summary>
    public float CriticalBaseMultiplier { get; set; } = 1.50f;

    /// <summary>
    /// 暴击攻城总倍率开始边际收敛的阈值（默认 2.0）
    /// </summary>
    public float CriticalConvergeStart { get; set; } = 2.00f;

    /// <summary>
    /// 超过收敛阈值后的保留斜率（默认 0.45）
    /// </summary>
    public float CriticalConvergeSlope { get; set; } = 0.45f;

    /// <summary>
    /// 暴击攻城总倍率封顶（默认 2.8，防止顶级霹雳车叠多层粉碎一炮秒城）
    /// </summary>
    public float CriticalMultiplierCap { get; set; } = 2.80f;
}
