using GameDatas;
using GameManager;
using System;

namespace GameObjects.FactionDetail
{
    /// <summary>
    /// 势力体量平衡工具：从 CommonData.dat 内 FactionBalance.json 读取配置，
    /// 提供大势力 AI 倍率平滑衰减与远疆行政压力计算，避免体量复利失控。
    /// </summary>
    public static class FactionScaleHelper
    {
        private static readonly FactionBalanceConfig DefaultBalanceConfig = FactionBalanceConfig.CreateDefault();

        public static FactionBalanceConfig Settings =>
            Session.Current?.Scenario?.GameCommonData?.FactionBalanceConfig
            ?? CommonData.Current?.FactionBalanceConfig
            ?? DefaultBalanceConfig;

        public static ScaleBrakeConfig ScaleBrake => Settings.ScaleBrake ?? DefaultBalanceConfig.ScaleBrake;
        public static SmallFactionDiplomacyConfig Diplomacy => Settings.Diplomacy ?? DefaultBalanceConfig.Diplomacy;
        public static RebellionConfig Rebellion => Settings.Rebellion ?? DefaultBalanceConfig.Rebellion;
        public static AIStrategyConfig AIStrategy => Settings.AIStrategy ?? DefaultBalanceConfig.AIStrategy;
        public static FacilityAIConfig FacilityAI => AIStrategy.Facility ?? DefaultBalanceConfig.AIStrategy.Facility;
        public static MilitaryAIConfig MilitaryAI => AIStrategy.Military ?? DefaultBalanceConfig.AIStrategy.Military;
        public static EconomyAIConfig EconomyAI => AIStrategy.Economy ?? DefaultBalanceConfig.AIStrategy.Economy;
        public static TheaterAIConfig TheaterAI => AIStrategy.Theater ?? DefaultBalanceConfig.AIStrategy.Theater;

        private static float ScaleAIBonusRate(float baseRate, Faction faction, float largeRetention)
        {
            if (baseRate <= 1f || faction == null || faction.IsAlien) return baseRate;
            var cfg = ScaleBrake;
            if (!cfg.Enabled) return baseRate;

            int archCount = faction.ArchitectureCount;
            if (archCount <= cfg.SmallFactionArchCap) return baseRate;

            int span = Math.Max(1, cfg.LargeFactionArchCap - cfg.SmallFactionArchCap);
            float t = Math.Clamp((archCount - cfg.SmallFactionArchCap) / (float)span, 0f, 1f);
            float retention = Math.Clamp(largeRetention, 0f, 1f);
            float mult = 1f - t * (1f - retention);
            return 1f + (baseRate - 1f) * mult;
        }

        public static float GetEffectiveAIFundRate(Faction faction) =>
            ScaleAIBonusRate(Session.Parameters.AIFundRate, faction, ScaleBrake.LargeAIFundBonusRetention);

        public static float GetEffectiveAIFoodRate(Faction faction) =>
            ScaleAIBonusRate(Session.Parameters.AIFoodRate, faction, ScaleBrake.LargeAIFoodBonusRetention);

        public static float GetEffectiveAIRecruitRate(Faction faction) =>
            ScaleAIBonusRate(Session.Parameters.AIRecruitmentSpeedRate, faction, ScaleBrake.LargeAIRecruitBonusRetention);

        public static float GetEffectiveAITrainRate(Faction faction) =>
            ScaleAIBonusRate(Session.Parameters.AITrainingSpeedRate, faction, ScaleBrake.LargeAITrainBonusRetention);

        public static float GetEffectiveAIArmyExpRate(Faction faction) =>
            ScaleAIBonusRate(Session.Parameters.AIArmyExperienceRate, faction, ScaleBrake.LargeAIArmyExpBonusRetention);

        public static int GetEffectiveAdminFreeRadius()
        {
            var cfg = ScaleBrake;
            if (cfg.Enabled && cfg.AdminFreeRadiusOverride > 0)
            {
                return cfg.AdminFreeRadiusOverride;
            }
            return Math.Max(0, Session.Parameters.AdminDistanceFreeRadius);
        }

        public static float GetEffectiveAdminMaxRate()
        {
            var cfg = ScaleBrake;
            if (cfg.Enabled && cfg.AdminMaxRateOverride > 0f)
            {
                return cfg.AdminMaxRateOverride;
            }
            return Math.Max(0f, Session.Parameters.AdminDistanceMaxRate);
        }
    }
}
