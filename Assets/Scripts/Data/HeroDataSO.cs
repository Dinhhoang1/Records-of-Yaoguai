using UnityEngine;

/// <summary>
/// Static configuration asset for a playable hero / demon card.
/// </summary>
[CreateAssetMenu(fileName = "Hero_", menuName = "Game Data/Hero Data")]
public class HeroDataSO : ScriptableObject
{
    [Header("Identity")]
    public string heroId;
    public string heroName;
    public HeroFaction faction;
    public HeroRarity rarity = HeroRarity.SR;
    public HeroRole role = HeroRole.Damage;
    [TextArea(2, 4)] public string description;

    [Header("Visuals")]
    public Sprite cardSprite;
    public Sprite portraitSprite;
    public Sprite avatarSprite;

    [Header("Base Stats (Lv.1)")]
    public int baseHp = 1200;
    public int baseAtk = 220;
    public int baseDef = 80;
    public int baseSpd = 65;

    [Header("Growth Per Level")]
    public int hpPerLevel = 95;
    public int atkPerLevel = 18;
    public int defPerLevel = 7;
    public float spdPerLevel = 0.5f;

    [Header("Skills")]
    public string normalSkillName = "Tà Trảm";
    [TextArea(1, 3)] public string normalSkillDesc = "Gây 100% sát thương công lên 1 mục tiêu.";
    public string rageSkillName = "Yêu Hồn Phá";
    [TextArea(1, 3)] public string rageSkillDesc = "Gây 185% sát thương công lên hàng trước.";
    public float rageMultiplier = 1.85f;

    [Header("Combat Skill Config")]
    public int maxRage = 100;
    public int rageGainOnAttack = 50;
    public SkillConfig normalSkill = new SkillConfig();
    public SkillConfig rageSkill = new SkillConfig();

    public void GetStats(int level, int breakthroughTier, int starLevel, out int hp, out int atk, out int def, out int spd)
    {
        int lv = Mathf.Max(1, level);
        float breakPerTier = GetBreakthroughBonusPerTier(rarity);
        float starBonus = GetStarBonusPerStar(rarity);
        float tierMult = 1f + Mathf.Max(0, breakthroughTier) * breakPerTier + Mathf.Clamp(starLevel, 0, 5) * starBonus;

        hp = Mathf.RoundToInt((baseHp + (lv - 1) * hpPerLevel) * tierMult);
        atk = Mathf.RoundToInt((baseAtk + (lv - 1) * atkPerLevel) * tierMult);
        def = Mathf.RoundToInt((baseDef + (lv - 1) * defPerLevel) * tierMult);
        spd = Mathf.RoundToInt(baseSpd + (lv - 1) * spdPerLevel + breakthroughTier * 3);
    }

    private static float GetBreakthroughBonusPerTier(HeroRarity r)
    {
        var cfg = GameDatabase.Instance != null ? GameDatabase.Instance.GetRarityConfig(r) : null;
        if (cfg != null && cfg.breakthroughBonusPerTier > 0f) return cfg.breakthroughBonusPerTier;
        return r switch
        {
            HeroRarity.UR => 0.22f,
            HeroRarity.SSR => 0.20f,
            HeroRarity.SR => 0.18f,
            HeroRarity.R => 0.16f,
            _ => 0.15f
        };
    }

    private static float GetStarBonusPerStar(HeroRarity r)
    {
        var cfg = GameDatabase.Instance != null ? GameDatabase.Instance.GetRarityConfig(r) : null;
        if (cfg != null && cfg.starBonusPerStar > 0f) return cfg.starBonusPerStar;
        return r switch
        {
            HeroRarity.UR => 0.16f,
            HeroRarity.SSR => 0.14f,
            HeroRarity.SR => 0.12f,
            HeroRarity.R => 0.11f,
            _ => 0.10f
        };
    }

    public long CalculateCombatPower(int level, int breakthroughTier, int starLevel)
    {
        GetStats(level, breakthroughTier, starLevel, out int hp, out int atk, out int def, out int spd);
        return (hp / 5L) + (atk * 2L) + (def * 2L) + (spd * 5L);
    }

    public static int GetSkillLevel(int starLevel)
    {
        return Mathf.Clamp(starLevel + 1, 1, 6);
    }

    public static float GetSkillPowerScale(int starLevel)
    {
        int skillLv = GetSkillLevel(starLevel);
        return 1f + (skillLv - 1) * 0.10f;
    }

    public SkillConfig GetScaledNormalSkill(int starLevel)
    {
        var src = normalSkill != null && !string.IsNullOrEmpty(normalSkill.skillName)
            ? normalSkill
            : new SkillConfig { skillName = normalSkillName, targetType = SkillTargetType.SingleFront, damageMultiplier = 1.0f };
        return ScaleSkillConfig(src, starLevel);
    }

    public SkillConfig GetScaledRageSkill(int starLevel)
    {
        var src = rageSkill != null && !string.IsNullOrEmpty(rageSkill.skillName)
            ? rageSkill
            : new SkillConfig { skillName = rageSkillName, targetType = SkillTargetType.FrontRow, damageMultiplier = rageMultiplier };
        return ScaleSkillConfig(src, starLevel);
    }

    private static SkillConfig ScaleSkillConfig(SkillConfig src, int starLevel)
    {
        float scale = GetSkillPowerScale(starLevel);
        return new SkillConfig
        {
            skillName = src.skillName,
            description = src.description,
            icon = src.icon,
            targetType = src.targetType,
            damageMultiplier = src.damageMultiplier * scale,
            effectType = src.effectType,
            effectChance = src.effectChance,
            effectValue = src.effectValue * scale,
            effectDuration = src.effectDuration
        };
    }
}
