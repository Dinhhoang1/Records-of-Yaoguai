using UnityEngine;

/// <summary>
/// Static configuration asset for enemy monsters & chapter bosses (quai1..quai4).
/// </summary>
[CreateAssetMenu(fileName = "Monster_", menuName = "Game Data/Monster Data")]
public class MonsterDataSO : ScriptableObject
{
    [Header("Identity")]
    public string monsterId;
    public string monsterName;
    public HeroFaction faction = HeroFaction.Yeu;
    public MonsterTier tier = MonsterTier.Normal;
    public HeroRole role = HeroRole.Damage;
    [TextArea(2, 4)] public string description;

    [Header("Visuals")]
    public Sprite sprite;
    public float battleScale = 1f;

    [Header("Base Stats (Stage Lv.1)")]
    public int baseHp = 900;
    public int baseAtk = 150;
    public int baseDef = 60;
    public int baseSpd = 55;

    [Header("Scaling Per Stage Level")]
    public int hpPerLevel = 140;
    public int atkPerLevel = 22;
    public int defPerLevel = 9;
    public float spdPerLevel = 0.4f;

    [Header("Skills")]
    public string normalSkillName = "Yêu Trảo";
    [TextArea(1, 3)] public string normalSkillDesc = "Gây 100% sát thương công lên 1 mục tiêu.";
    public string rageSkillName = "Cuồng Nộ";
    [TextArea(1, 3)] public string rageSkillDesc = "Tấn công toàn hàng trước gây 160% sát thương.";
    public float rageMultiplier = 1.6f;

    [Header("Combat Skill Config")]
    public int maxRage = 100;
    public int rageGainOnAttack = 50;
    public SkillConfig normalSkill = new SkillConfig();
    public SkillConfig rageSkill = new SkillConfig();

    public void GetStats(int stageLevel, out int hp, out int atk, out int def, out int spd)
    {
        int lv = Mathf.Max(1, stageLevel);
        float hpMult = tier == MonsterTier.Boss ? 1.85f : (tier == MonsterTier.Elite ? 1.45f : 1.0f);
        float atkMult = tier == MonsterTier.Boss ? 1.42f : (tier == MonsterTier.Elite ? 1.28f : 1.0f);
        float defMult = tier == MonsterTier.Boss ? 1.35f : (tier == MonsterTier.Elite ? 1.25f : 1.0f);

        hp = Mathf.RoundToInt((baseHp + (lv - 1) * hpPerLevel) * hpMult);
        atk = Mathf.RoundToInt((baseAtk + (lv - 1) * atkPerLevel) * atkMult);
        def = Mathf.RoundToInt((baseDef + (lv - 1) * defPerLevel) * defMult);
        spd = Mathf.RoundToInt(baseSpd + (lv - 1) * spdPerLevel + (int)tier * 4);
    }

    public long CalculateCombatPower(int stageLevel)
    {
        GetStats(stageLevel, out int hp, out int atk, out int def, out int spd);
        return (hp / 5L) + (atk * 2L) + (def * 2L) + (spd * 5L);
    }
}
