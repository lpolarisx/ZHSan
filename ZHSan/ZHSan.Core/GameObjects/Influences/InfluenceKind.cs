using System;
using System.Collections.Generic;
using GameEnums;
using Microsoft.Xna.Framework;

namespace GameObjects.Influences;

public class InfluenceKind : GameObject
{
    #region DataMember

    /// <summary>
    /// 种类
    /// </summary>
    public InfluenceType Type { get; set; }

    /// <summary>
    /// 战斗
    /// </summary>
    public bool Combat { get; set; }

    /// <summary>
    /// 武将AI值
    /// </summary>
    public float AIPersonValue { get; set; }

    /// <summary>
    /// 武将AI值乘幂
    /// </summary>
    public float AIPersonValuePow { get; set; }

    /// <summary>
    /// 主将有效
    /// </summary>
    public bool TroopLeaderValid { get; set; }

    #endregion

    private bool AppliesToArchitecture => Type == InfluenceType.Architecture || Type == InfluenceType.ArchitectureCombat;
    private bool AppliesToTroop => Type == InfluenceType.Combat || Type == InfluenceType.ArchitectureCombat;
    private bool AppliesToPerson => Type == InfluenceType.Person;
    private bool AppliesToFaction => Type == InfluenceType.Faction;

    public virtual void DoWork(Influence influence, Architecture architecture)
    {
    }

    public virtual int GetCredit(Influence influence, Troop source, Troop destination)
    {
        return 0;
    }

    public virtual int GetCreditWithPosition(Troop source, out Point? position)
    {
        position = new Point(0, 0);
        return 0;
    }

    public virtual bool IsVaild(Influence influence, Person person)
    {
        return true;
    }

    public virtual bool IsVaild(Influence influence, Troop troop)
    {
        return true;
    }

    public virtual double AIFacilityValue(Influence influence, Architecture arch)
    {
        return 0;
    }

    /// <summary>
    /// 统一前线军事权重（CommonData 的 AIBuildConditionWeight 已施加前线 1.4~1.8x，此处保持温和倍率避免重复放大碾压经济设施）
    /// </summary>
    protected static double GetFrontlineWeight(Architecture arch)
    {
        if (arch.CriticalHostile) return 1.25;
        if (arch.HostileLine) return 1.15;
        if (arch.FrontLine) return 1.0;
        return 0.35;
    }

    /// <summary>
    /// 城池实际兵力就绪权重：空城/弱兵前线优先保证钱粮与征兵，成建制驻军后再建军营/望楼/鼓楼/兵种营
    /// </summary>
    protected static double GetArmyReadinessWeight(Architecture arch)
    {
        int qty = arch.ArmyQuantity;
        int squads = arch.EffectiveMilitaryCount;
        if (squads == 0 || qty < 2000) return 0.15;
        if (qty < 6000) return 0.45;
        if (qty < 14000) return 0.85;
        return 1.05;
    }

    /// <summary>
    /// 统一内政每日自动增长类设施评分（归一化到 0~55 区间，避免旧版动辄数百分碾压其余设施）
    /// </summary>
    protected static double GetDailyGrowthFacilityScore(int current, int ceiling, int increment, double bonusWeight = 1.0)
    {
        if (ceiling <= 0) return -1;
        var gapRatio = Math.Clamp((double)(ceiling - current) / ceiling, 0.0, 1.0);
        // 已满时保留低额维持分，避免刚开发满就被 AI 立即拆掉
        var baseScore = gapRatio <= 0.01
            ? 2.0 + Math.Min(increment, 5) * 0.6
            : gapRatio * (20.0 + Math.Min(increment, 10) * 3.0) + 3.0;
        return baseScore * bonusWeight;
    }

    /// <summary>
    /// 统一城池上限提升类设施评分（归一化到 0~45 区间，当前值越接近上限得分越高）
    /// </summary>
    protected static double GetCeilingBoostFacilityScore(int current, int ceiling, double boost, double unit, double bonusWeight = 1.0)
    {
        if (ceiling <= 0 || boost <= 0) return 0;
        var fillRatio = Math.Clamp((double)current / ceiling, 0.0, 1.0);
        var scale = Math.Clamp(boost / unit, 0.5, 3.0);
        return (0.3 + 0.7 * fillRatio * fillRatio) * scale * 16.0 * bonusWeight;
    }

    /// <summary>
    /// 统一武将属性/兵种修练设施评分（按城内武将数量与富裕程度归一化到 4~32 区间）
    /// </summary>
    protected static double GetTrainingFacilityScore(Architecture arch, double rate = 1.0)
    {
        var officerScore = Math.Clamp(arch.PersonCount * 2.5, 4.0, 26.0);
        var abundance = arch.IsFundAbundant ? 1.2 : 0.7;
        return officerScore * abundance * Math.Clamp(rate, 0.5, 1.5);
    }

    #region 应用影响

    public virtual void ApplyInfluenceKind(Influence influence, Architecture arch) {}

    public virtual void ApplyInfluenceKind(Influence influence, Faction faction) {}

    public virtual void ApplyInfluenceKind(Influence influence, Person person) {}

    public virtual void ApplyInfluenceKind(Influence influence, Troop troop) {}

    private bool TryApplyArchitecture(Influence influence, Architecture arch, Applier applier, int id)
    {
        return influence.ApplyArchitectures.Add(new ApplyArchitecture(arch, applier, id));
    }

    private bool TryApplyPerson(Influence influence, Person person, Applier applier, int id)
    {
        return influence.ApplyPersons.Add(new ApplyPerson(person, applier, id));
    }

    private bool TryApplyTroop(Influence influence, Troop troop, Applier applier, int id)
    {
        return influence.ApplyTroops.Add(new ApplyTroop(troop, applier, id));   
    }

    private bool AllowsRepeatedTroopApply => (ID >= 390 && ID <= 399) || ID == 720 || ID == 721;

    private bool TryApplyFaction(Influence influence, Faction faction, Applier applier, int id)
    {
        return influence.ApplyFactions.Add(new ApplyFaction(faction, applier, id));
    }

    private void ApplyToArchitecture(Influence influence, Architecture arch, Applier applier, int id)
    {
        if (TryApplyArchitecture(influence, arch, applier, id))
        {
            ApplyInfluenceKind(influence, arch);
        }
    }

    private void ApplyToPerson(Influence influence, Person person, Applier applier, int id)
    {
        if (TryApplyPerson(influence, person, applier, id))
        {
            ApplyInfluenceKind(influence, person);
        }
    }

    private void ApplyToTroop(Influence influence, Troop troop, Applier applier, int id)
    {
        if (TryApplyTroop(influence, troop, applier, id) || AllowsRepeatedTroopApply)
        {
            troop.InfluencesApplying.Add(influence);
            ApplyInfluenceKind(influence, troop);
        }
    }

    private void ApplyToFaction(Influence influence, Faction faction, Applier applier, int id)
    {
        if (TryApplyFaction(influence, faction, applier, id))
        {
            ApplyInfluenceKind(influence, faction);
        }
    }

    private void ApplyToPersons(Influence influence, List<Person> persons, Applier applier, int applierID)
    {
        foreach (Person person in persons)
        {
            ApplyFromEntry(person, influence, applier, applierID);
        }
    }

    private void ApplyToTroops(Influence influence, List<Troop> troops, Applier applier, int id)
    {
        foreach (var troop in troops)
        {
            ApplyToTroop(influence, troop, applier, id);
        }
    }

    private void ApplyToArchitectures(Influence influence, List<Architecture> architectures, Applier applier, int id)
    {
        foreach (var architecture in architectures)
        {
            ApplyFromEntry(architecture, influence, applier, id);
        }
    }

    public void ApplyFromEntry(Architecture arch, Influence influence, Applier applier, int id)
    {
        if (AppliesToArchitecture)
        {
            ApplyToArchitecture(influence, arch, applier, id);
            return;
        }

        if (AppliesToPerson)
        {
            ApplyToPersons(influence, arch.Persons, applier, id);
        }
    }

    public void ApplyFromEntry(Faction faction, Influence influence, Applier applier, int id)
    {
        if (AppliesToFaction)
        {
            ApplyToFaction(influence, faction, applier, id);
            return;
        }

        // 建筑战斗从势力入口先走建筑展开，不继续走部队展开。
        if (AppliesToArchitecture)
        {
            ApplyToArchitectures(influence, faction.Architectures, applier, id);
            return;
        }

        if (AppliesToTroop)
        {
            ApplyToTroops(influence, faction.Troops, applier, id);
        }

        if (AppliesToPerson)
        {
            ApplyToPersons(influence, faction.Persons, applier, id);
        }
    }

    public void ApplyFromEntry(Person person, Influence influence, Applier applier, int id)
    {
        if (AppliesToPerson)
        {
            ApplyToPerson(influence, person, applier, id);
        }

        if (AppliesToTroop && person.LocationTroop != null)
        {
            ApplyToTroop(influence, person.LocationTroop, applier, id);
        }

        if (AppliesToArchitecture && person.LocationArchitecture != null)
        {
            ApplyToArchitecture(influence, person.LocationArchitecture, applier, id);
        }
    }

    public void ApplyFromEntry(Troop troop, Influence influence, Applier applier, int id)
    {
        if (AppliesToTroop)
        {
            ApplyToTroop(influence, troop, applier, id);
        }
    }

    #endregion

    #region 移除影响

    public virtual void PurifyInfluenceKind(Influence influence, Architecture architecture) {}

    public virtual void PurifyInfluenceKind(Influence influence, Faction faction) {}

    public virtual void PurifyInfluenceKind(Influence influence, Person person) {}

    public virtual void PurifyInfluenceKind(Influence influence, Troop troop) {}

    private bool TryPurifyArchitecture(Influence influence, Architecture arch, Applier applier, int id)
    {
        return influence.ApplyArchitectures.Remove(new ApplyArchitecture(arch, applier, id));
    }

    private bool TryPurifyPerson(Influence influence, Person person, Applier applier, int id)
    {
        return influence.ApplyPersons.Remove(new ApplyPerson(person, applier, id));
    }

    private bool TryPurifyTroop(Influence influence, Troop troop, Applier applier, int id)
    {
        return influence.ApplyTroops.Remove(new ApplyTroop(troop, applier, id));
    }

    private bool TryPurifyFaction(Influence influence, Faction faction, Applier applier, int id)
    {
        return influence.ApplyFactions.Remove(new ApplyFaction(faction, applier, id));
    }

    private void PurifyFromArchitecture(Influence influence, Architecture arch, Applier applier, int id)
    {
        if (TryPurifyArchitecture(influence, arch, applier, id))
        {
            PurifyInfluenceKind(influence, arch);
        }
    }

    private void PurifyFromPerson(Influence influence, Person person, Applier applier, int id )
    {
        if (TryPurifyPerson(influence, person, applier, id))
        {
            PurifyInfluenceKind(influence, person);
        }
    }

    private void PurifyFromTroop(Influence influence, Troop troop, Applier applier, int id)
    {
        if (TryPurifyTroop(influence, troop, applier, id))
        {
            PurifyInfluenceKind(influence, troop);
        }
    }
    
    private void PurifyFromFaction(Influence influence, Faction faction, Applier applier, int id)
    {
        if (TryPurifyFaction(influence, faction, applier, id))
        {
            PurifyInfluenceKind(influence, faction);
        }
    }

    private void PurifyFromArchitectures(Influence influence, List<Architecture> architectures, Applier applier, int id)
    {
        foreach (var architecture in architectures)
        {
            PurifyFromArchitecture(influence, architecture, applier, id);
        }
    }

    private void PurifyFromPersons(Influence influence, List<Person> persons, Applier applier, int id)
    {
        foreach (Person person in persons)
        {
            PurifyFromPerson(influence, person, applier, id);
        }
    }

    private void PurifyFromTroops(Influence influence, List<Troop> troops, Applier applier, int id)
    {
        foreach (var troop in troops)
        {
            PurifyFromTroop(influence, troop, applier, id);
        }
    }

    public void PurifyFromEntry(Architecture arch, Influence influence, Applier applier, int id)
    {
        if (AppliesToArchitecture)
        {
            PurifyFromArchitecture(influence, arch, applier, id);
            return;
        }

        if (AppliesToPerson)
        {
            PurifyFromPersons(influence, arch.Persons, applier, id);
        }
    }

    public void PurifyFromEntry(Faction faction, Influence influence, Applier applier, int id)
    {
        // 与 ApplyFromEntry(Faction) 对称：势力入口施加时会展开到建筑/部队/人物，移除时也要同样展开
        if (AppliesToFaction)
        {
            PurifyFromFaction(influence, faction, applier, id);
            return;
        }

        if (AppliesToArchitecture)
        {
            PurifyFromArchitectures(influence, faction.Architectures, applier, id);
            return;
        }

        if (AppliesToTroop)
        {
            PurifyFromTroops(influence, faction.Troops, applier, id);
        }

        if (AppliesToPerson)
        {
            PurifyFromPersons(influence, faction.Persons, applier, id);
        }
    }

    public void PurifyFromEntry(Person person, Influence influence, Applier applier, int id)
    {
        if (AppliesToPerson)
        {
            PurifyFromPerson(influence, person, applier, id);
            return;
        }

        // 建筑战斗从个人 Purify 优先按部队移除，不继续按建筑移除。
        if (AppliesToTroop && person.LocationTroop != null)
        {
            PurifyFromTroop(influence, person.LocationTroop, applier, id);
            return;
        }

        if (AppliesToArchitecture && person.LocationArchitecture != null)
        {
            PurifyFromArchitecture(influence, person.LocationArchitecture, applier, id);
        }
    }

    public void PurifyFromEntry(Troop troop, Influence influence, Applier applier, int id)
    {
        if (AppliesToTroop)
        {
            PurifyFromTroop(influence, troop, applier, id);
        }
    }

    #endregion
}