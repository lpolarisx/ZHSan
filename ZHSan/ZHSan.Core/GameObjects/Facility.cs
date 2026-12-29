using GameDatas;
using GameManager;
using GameObjects.ArchitectureDetail;
using GameObjects.Conditions;
using GameObjects.Influences;
using System;
using System.Collections.Generic;
using System.Linq;

namespace GameObjects
{
    /// <summary>
    /// 设施
    /// </summary>
    public class Facility : GameObject
    {
        /// <summary>
        /// 种类ID
        /// </summary>
        public int KindID => facilityLevel.KindId;

        public int LevelId { get; set; }

        public int Level => facilityLevel?.Level ?? 1;

        public FacilityKindLevel CurrentLevel => facilityLevel;

        public FacilityKindLevel KindLevel => facilityLevel;

        public FacilityKindLevel NextLevel
        {
            get
            {
                var cur = facilityLevel;
                if (cur == null) return null;
                var commonData = Session.Current.Scenario.GameCommonData;
                if (cachedNextLevelId == LevelId && ReferenceEquals(cachedNextLevelCommonData, commonData))
                {
                    return cachedNextLevel;
                }

                FacilityKindLevel next = null;
                if (commonData.GroupedFacilityKindLevels.TryGetValue(cur.KindId, out var levels) && levels != null)
                {
                    for (int i = 0; i < levels.Count; i++)
                    {
                        var lv = levels[i];
                        if (lv.Level > cur.Level && (next == null || lv.Level < next.Level))
                        {
                            next = lv;
                        }
                    }
                }
                cachedNextLevel = next;
                cachedNextLevelId = LevelId;
                cachedNextLevelCommonData = commonData;
                return next;
            }
        }

        /// <summary>
        /// 原地升级到指定等级
        /// </summary>
        public void UpgradeTo(FacilityKindLevel nextLevel)
        {
            if (nextLevel == null) return;
            int oldCeiling = facilityLevel?.Endurance ?? 0;
            LevelId = nextLevel.Id;
            if (oldCeiling > 0)
            {
                Endurance = Math.Min(nextLevel.Endurance, Endurance + Math.Max(0, nextLevel.Endurance - oldCeiling));
            }
            else
            {
                Endurance = nextLevel.Endurance;
            }
        }

        /// <summary>
        /// 耐久
        /// </summary>
        public int Endurance { get; private set; }

        /// <summary>
        /// 当前是否正常运作（资金不足时可按设施单独停用，免费设施始终为 true）
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// 读档/读剧本时是否带有显式 Enabled 字段（用于兼容旧存档继承 Architecture.FacilityEnabled）
        /// </summary>
        internal bool HasExplicitEnabledState { get; set; } = true;

        public Facility(FacilityConfig config)
        {
            ID = config.Id;
            LevelId = config.LevelId;
            Endurance = config.Endurance;
            HasExplicitEnabledState = config.Enabled.HasValue;
            Enabled = config.Enabled ?? true;
        }

        public FacilityConfig ToConfig()
        {
            return new FacilityConfig
            {
                Id = ID,
                LevelId = LevelId,
                Endurance = Endurance,
                Enabled = Enabled,
            };
        }

        public Facility(int id, FacilityKindLevel level)
        {
            ID = id;
            Endurance = level.Endurance;
            LevelId = level.Id;
            Enabled = true;
            HasExplicitEnabledState = true;
        }

        private FacilityKindLevel cachedFacilityLevel;
        private int cachedFacilityLevelId = int.MinValue;
        private object cachedFacilityLevelCommonData;
        private FacilityKindLevel cachedNextLevel;
        private int cachedNextLevelId = int.MinValue;
        private object cachedNextLevelCommonData;

        private FacilityKindLevel facilityLevel
        {
            get
            {
                var commonData = Session.Current.Scenario.GameCommonData;
                if (cachedFacilityLevelId == LevelId && ReferenceEquals(cachedFacilityLevelCommonData, commonData))
                {
                    return cachedFacilityLevel;
                }
                cachedFacilityLevel = commonData.AllFacilityKindLevels.GetValueOrDefault(LevelId);
                cachedFacilityLevelId = LevelId;
                cachedFacilityLevelCommonData = commonData;
                return cachedFacilityLevel;
            }
        }

        /// <summary>
        /// 耐久下降
        /// </summary>
        /// <param name="decrement"></param>
        public void DecreaseEndurance(int decrement)
        {
            Endurance -= decrement;
        }

        /// <summary>
        /// 耐久恢复
        /// </summary>
        /// <param name="extraInc"></param>
        public void RecoverEndurance(int extraInc)
        {
            // 耐久小于上限时才需要恢复
            if (Endurance < EnduranceCeiling)
            {
                int increase = EnduranceCeiling / facilityLevel.Days / 2 + extraInc;

                Endurance += Math.Max(1, increase);

                Endurance = Math.Min(Endurance, EnduranceCeiling);
            }
        }

        public void DoWork(Architecture architecture)
        {
            foreach (var influence in facilityLevel.Influences)
            {
                influence.DoWork(architecture);
            }
        }

        public int DaysText => facilityLevel.DaysText;

        public string Description => facilityLevel.Description;

        public int EnduranceCeiling => facilityLevel.Endurance;

        public List<Influence> Influences => facilityLevel.Influences;
        
        public int MaintenanceCost => facilityLevel.MaintenanceCost;

        public new string Name => facilityLevel.Name;

        public int PositionOccupied => facilityLevel.PositionOccupied;

        public int ArchitectureLimit => facilityLevel.ArchitectureLimit;

        public int FactionLimit => facilityLevel.FactionLimit;

        public bool IsDemolishable => facilityLevel.IsDemolishable;

        public Dictionary<Condition, float> AIBuildConditionWeight => facilityLevel.AIBuildConditionWeight;

        public int rongna => facilityLevel.ConcubineCapacity;

        public bool IsProfitable => facilityLevel.IsProfitable;

        public float AILevel => facilityLevel.AILevel;

        public float AiValue(Architecture architecture) => facilityLevel.AiValue(architecture, forExisting: true);

        public int TechnologyNeeded => facilityLevel.TechnologyNeeded;

        public int PointCost => facilityLevel.PointCost;

        public int FundCost => facilityLevel.FundCost;

        public string ConditionString => facilityLevel.ConditionString;
    }

    public class FacilityFactory
    {
        public Facility Create(FacilityKindLevel facilityLevel)
        {
            var facilities = Session.Current.Scenario.Facilities;
            // 剧本可能没有任何初始设施
            var id = facilities.Count > 0 ? facilities.Keys.Max() + 1 : 0;

            var facility = new Facility(id, facilityLevel);

            return facility;
        }
    }
}