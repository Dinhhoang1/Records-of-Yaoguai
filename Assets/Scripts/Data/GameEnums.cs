using System;
using UnityEngine;

/// <summary>
/// Shared enums and skill configuration struct for Hero, Item, Monster, Shop, and Campaign static data.
/// </summary>
public enum HeroFaction
{
    Yeu = 0,
    Ma = 1,
    Quy = 2
}

public enum HeroRarity
{
    N = 0,
    R = 1,
    SR = 2,
    SSR = 3,
    UR = 4
}

public enum HeroRole
{
    Tank = 0,
    Damage = 1,
    Support = 2,
    Control = 3
}

public enum ItemCategory
{
    Consumable = 0,
    Material = 1,
    Equipment = 2,
    Fragment = 3
}

public enum EquipmentSlotType
{
    None = 0,
    Weapon = 1,
    Armor = 2,
    Boots = 3,
    Accessory = 4
}

public enum ShopCurrencyType
{
    Silver = 0,
    Gold = 1,
    RealMoneyVND = 2
}

public enum MonsterTier
{
    Normal = 0,
    Elite = 1,
    Boss = 2
}

public enum SkillTargetType
{
    SingleFront = 0,
    SingleBack = 1,
    SingleLowestHp = 2,
    FrontRow = 3,
    BackRow = 4,
    AllEnemies = 5,
    LowestHpAlly = 6,
    AllAllies = 7
}

public enum SkillEffectType
{
    None = 0,
    Heal = 1,
    Stun = 2,
    Burn = 3,
    Poison = 4,
    DefenseBreak = 5,
    AttackBuff = 6,
    Shield = 7,
    Lifesteal = 8,
    RageDrain = 9
}

[Serializable]
public class SkillConfig
{
    public string skillName;
    public string description;
    public Sprite icon;
    public SkillTargetType targetType = SkillTargetType.SingleFront;
    public float damageMultiplier = 1.0f;
    public SkillEffectType effectType = SkillEffectType.None;
    public float effectChance = 0f;
    public int effectDuration = 0;
    public float effectValue = 0f;
}
