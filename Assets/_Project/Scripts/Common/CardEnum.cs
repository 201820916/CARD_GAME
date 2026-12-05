using UnityEngine;

    public enum CardType
    {
        Attack,
        Skill,
        Power
    }

    public enum CardTargetType
    {
        SingleEnemy,
        MultiEnemy,
        Self
    }

    public enum CardRarity
    {
        Starter,
        Normal,
        Rare,
        Unique
    }

    public enum CardEffectType
    {
        Damage,
        GetShield,
        Heal,
        Buff,
        DeBuff,
        NextTurnDraw,
        NextTurnEnergy,
        Draw,
        GainEnergy,
        SelfDamage
    }


    public enum StatusType
    {
        Overclock,  // 공격 피해 +N
        Exposed,    // 받는 피해 +50% (턴 종료 시 -1)
        Weak,       // 가하는 피해 -25% (턴 종료 시 -1)
        Virus       // 턴 종료 시 실드 무시 피해 N 후 -1
    }

    public enum EnemyTier
    {
        Normal,
        Elite,
        Boss
    }

    public enum EnemyIntentType
    {
        Attack,
        Defend,
        Buff,
        Debuff,
        AttackAndDefend,
        AttackAndDebuff
    }
