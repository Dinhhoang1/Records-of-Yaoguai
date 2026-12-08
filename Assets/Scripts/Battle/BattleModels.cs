using System;
using System.Collections.Generic;
using UnityEngine;

public enum BattleSide
{
    Player = 0,
    Enemy = 1
}

public enum BattleEventType
{
    RoundStart = 0,
    StatusTick = 1,
    StunSkip = 2,
    SkillCast = 3,
    UnitDefeated = 4,
    BattleEnd = 5
}

[Serializable]
public class BattleStatusEffect
{
    public SkillEffectType effectType;
    public int remainingTurns;
    public float value;
    public int dotDamage;
    public string sourceUnitId;
}

[Serializable]
public class BattleUnitState
{
    public string unitId;
    public string sourceConfigId;
    public string displayName;
    public BattleSide side;
    public int slotIndex; // 0..2 = Front Row, 3..5 = Back Row

    public HeroRarity rarity = HeroRarity.R;
    public HeroFaction faction = HeroFaction.Yeu;
    public HeroRole role = HeroRole.Damage;
    public int level = 1;
    public float visualScale = 1f;
    public Sprite cardSprite;
    public Sprite portraitSprite;

    public int maxHp;
    public int currentHp;
    public int baseAtk;
    public int baseDef;
    public int speed;

    public int maxRage = 100;
    public int currentRage;
    public int rageGainOnAttack = 50;
    public int shieldAmount;

    public SkillConfig normalSkill;
    public SkillConfig rageSkill;
    public List<BattleStatusEffect> activeEffects = new List<BattleStatusEffect>();

    public bool IsAlive => currentHp > 0;
    public bool IsFrontRow => slotIndex >= 0 && slotIndex <= 2;

    public bool IsStunned
    {
        get
        {
            for (int i = 0; i < activeEffects.Count; i++)
            {
                if (activeEffects[i].effectType == SkillEffectType.Stun && activeEffects[i].remainingTurns > 0)
                {
                    return true;
                }
            }
            return false;
        }
    }

    public int EffectiveAtk
    {
        get
        {
            float bonus = 0f;
            for (int i = 0; i < activeEffects.Count; i++)
            {
                if (activeEffects[i].effectType == SkillEffectType.AttackBuff && activeEffects[i].remainingTurns > 0)
                {
                    bonus += activeEffects[i].value;
                }
            }
            return Mathf.Max(1, Mathf.RoundToInt(baseAtk * (1f + bonus)));
        }
    }

    public int EffectiveDef
    {
        get
        {
            float reduction = 0f;
            for (int i = 0; i < activeEffects.Count; i++)
            {
                if (activeEffects[i].effectType == SkillEffectType.DefenseBreak && activeEffects[i].remainingTurns > 0)
                {
                    reduction += activeEffects[i].value;
                }
            }
            reduction = Mathf.Clamp(reduction, 0f, 0.85f);
            return Mathf.Max(0, Mathf.RoundToInt(baseDef * (1f - reduction)));
        }
    }

    public BattleUnitState Clone()
    {
        var copy = (BattleUnitState)MemberwiseClone();
        copy.activeEffects = new List<BattleStatusEffect>(activeEffects.Count);
        for (int i = 0; i < activeEffects.Count; i++)
        {
            var e = activeEffects[i];
            copy.activeEffects.Add(new BattleStatusEffect
            {
                effectType = e.effectType,
                remainingTurns = e.remainingTurns,
                value = e.value,
                dotDamage = e.dotDamage,
                sourceUnitId = e.sourceUnitId
            });
        }
        return copy;
    }
}

[Serializable]
public class BattleTargetHit
{
    public string targetUnitId;
    public int damage;
    public int healed;
    public int shieldGained;
    public int rageDrained;
    public bool isCrit;
    public SkillEffectType appliedEffect;
    public bool killed;
    public int remainingHp;
    public int remainingShield;
    public int remainingRage;
}

[Serializable]
public class BattleActionEvent
{
    public BattleEventType eventType;
    public int round;
    public string actorUnitId;
    public string skillName;
    public bool isRageSkill;
    public int actorRemainingRage;
    public int actorHealed;
    public int actorShieldGained;
    public int actorRemainingHp;
    public int actorRemainingShield;
    public List<BattleTargetHit> hits = new List<BattleTargetHit>();
}

[Serializable]
public class BattleOutcome
{
    public int chapterNumber;
    public int stageNumber;
    public bool playerWon;
    public bool usedFallbackStarter;
    public int stars;
    public int roundsPlayed;
    public int maxRounds = 20;
    public int survivingPlayers;
    public int totalPlayers;

    public bool isFirstClear;
    public long expReward;
    public long silverReward;
    public long goldReward;
    public List<CampaignCatalogSO.RewardEntry> itemRewards = new List<CampaignCatalogSO.RewardEntry>();

    public List<BattleUnitState> initialPlayerUnits = new List<BattleUnitState>();
    public List<BattleUnitState> initialEnemyUnits = new List<BattleUnitState>();
    public List<BattleUnitState> finalPlayerUnits = new List<BattleUnitState>();
    public List<BattleUnitState> finalEnemyUnits = new List<BattleUnitState>();
    public List<BattleActionEvent> actionLog = new List<BattleActionEvent>();
}
