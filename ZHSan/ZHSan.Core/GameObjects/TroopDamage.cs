using System;
using System.Collections.Generic;

namespace GameObjects
{

    public class TroopDamage
    {
        public bool AntiArrowAttack;
        public bool AntiAttack;
        public bool AntiCounterAttack;
        public bool BeCountered;
        public Person ChallengeDestinationPerson;
        public bool ChallengeHappened;
        public int ChallengeResult;
        public Person ChallengeSourcePerson;
        public bool Chaos;
        public int DestinationCombativityChange;
        public int SourceCombativityChange;
        public bool Counter;
        public bool IsAreaSplash;
        public int CounterCombativityDown;
        public int CounterDamage;
        public int CounterInjury;
        public bool Critical;
        public int Damage;
        public int DestinationMoraleChange;
        public Troop DestinationTroop;
        public int FireDamage;
        public int Injury;
        public bool OnFire;
        public int SourceMoraleChange;
        public int SourceOffence;
        public Troop SourceTroop;
        public List<Troop> SurroudingList { get; set; } = new();
        public bool Surround;
        public bool Waylay;
        public float OfficerInjury;

        public int InjuredDamage;
        public int StealTroop;
        public int StealInjured;
        public int TirednessIncrease;
        public int StealFood;

        public bool ChallengeStarted;

        /// <summary>
        /// 一场单挑里先后几段1对1交手（有援将接棒时不止一段），为空时按上面那一对处理
        /// </summary>
        public List<ChallengeBout> ChallengeBouts = new();
    }
}

