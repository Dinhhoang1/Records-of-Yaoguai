using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Central static configuration for hero/item rarity frames, display labels, colors, and level caps.
/// </summary>
[CreateAssetMenu(fileName = "RarityConfig", menuName = "Game Data/Rarity Config")]
public class RarityConfigSO : ScriptableObject
{
    [Serializable]
    public class RarityEntry
    {
        public HeroRarity rarity = HeroRarity.R;
        public string label = "R";
        public Color primaryColor = new Color(0.24f, 0.72f, 0.85f, 1f);
        public Color textColor = Color.white;
        public Sprite cardFrameSprite;
        public Sprite itemFrameSprite;
        public int maxLevelCap = 100;

        [Header("Stat Profile By Rarity")]
        public int baseHp = 1450;
        public int baseAtk = 215;
        public int baseDef = 82;
        public int baseSpd = 64;
        public int hpPerLevel = 75;
        public int atkPerLevel = 13;
        public int defPerLevel = 6;
        public float spdPerLevel = 0.45f;
        public float breakthroughBonusPerTier = 0.16f;
        public float starBonusPerStar = 0.11f;
    }

    public List<RarityEntry> entries = new List<RarityEntry>();

    public RarityEntry GetConfig(HeroRarity rarity)
    {
        if (entries != null)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i] != null && entries[i].rarity == rarity)
                {
                    return entries[i];
                }
            }
        }
        return null;
    }

    public int GetMaxLevelCap(HeroRarity rarity)
    {
        var cfg = GetConfig(rarity);
        return cfg != null && cfg.maxLevelCap > 0 ? cfg.maxLevelCap : 100;
    }

    public Color GetColor(HeroRarity rarity)
    {
        var cfg = GetConfig(rarity);
        return cfg != null ? cfg.primaryColor : Color.white;
    }

    public static void GetDefaultRoleModifiers(HeroRole role, out float hpMult, out float atkMult, out float defMult, out float spdMult)
    {
        switch (role)
        {
            case HeroRole.Tank:
                hpMult = 1.22f; atkMult = 0.80f; defMult = 1.28f; spdMult = 0.88f;
                break;
            case HeroRole.Damage:
                hpMult = 0.94f; atkMult = 1.16f; defMult = 0.90f; spdMult = 1.03f;
                break;
            case HeroRole.Control:
                hpMult = 0.92f; atkMult = 1.04f; defMult = 0.90f; spdMult = 1.12f;
                break;
            case HeroRole.Support:
            default:
                hpMult = 1.06f; atkMult = 0.96f; defMult = 1.04f; spdMult = 1.04f;
                break;
        }
    }

    public bool ComputeHeroProfile(
        HeroRarity rarity,
        HeroRole role,
        out int hp,
        out int atk,
        out int def,
        out int spd,
        out int hpLv,
        out int atkLv,
        out int defLv,
        out float spdLv)
    {
        var cfg = GetConfig(rarity);
        if (cfg == null)
        {
            hp = 1450; atk = 215; def = 82; spd = 64;
            hpLv = 75; atkLv = 13; defLv = 6; spdLv = 0.45f;
            return false;
        }

        GetDefaultRoleModifiers(role, out float hpM, out float atkM, out float defM, out float spdM);
        hp = Mathf.RoundToInt(cfg.baseHp * hpM);
        atk = Mathf.RoundToInt(cfg.baseAtk * atkM);
        def = Mathf.RoundToInt(cfg.baseDef * defM);
        spd = Mathf.RoundToInt(cfg.baseSpd * spdM);
        hpLv = Mathf.Max(1, Mathf.RoundToInt(cfg.hpPerLevel * hpM));
        atkLv = Mathf.Max(1, Mathf.RoundToInt(cfg.atkPerLevel * atkM));
        defLv = Mathf.Max(1, Mathf.RoundToInt(cfg.defPerLevel * defM));
        spdLv = Mathf.Round(cfg.spdPerLevel * (role == HeroRole.Control ? 1.10f : role == HeroRole.Tank ? 0.90f : 1.0f) * 100f) / 100f;
        return true;
    }
}
