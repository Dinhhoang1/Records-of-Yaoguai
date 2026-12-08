using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SetupCombatSfxAndVfx
{
    public static string Go()
    {
        var normalClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/sfxcombat.WAV");
        var rageClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/sfxcbrage.WAV");
        var glowSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/AssetChuan/Flames/soft_glow.png");
        var allyProjSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/AssetChuan/Flames/flame_cyan_left.png");
        var enemyProjSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/AssetChuan/Flames/flame_orange_small.png");
        if (normalClip == null || rageClip == null || glowSprite == null || allyProjSprite == null || enemyProjSprite == null)
        {
            return $"ERR: Missing asset (normal={normalClip != null}, rage={rageClip != null}, glow={glowSprite != null}, allyProj={allyProjSprite != null}, enemyProj={enemyProjSprite != null})";
        }

        var scene = EditorSceneManager.OpenScene("Assets/Scenes/UICombat.unity", OpenSceneMode.Single);
        CombatSceneUI combatUi = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            combatUi = root.GetComponentInChildren<CombatSceneUI>(true);
            if (combatUi != null) break;
        }
        if (combatUi == null) return "ERR: CombatSceneUI not found in UICombat.unity";

        var bc = combatUi.GetComponent<BattleController>() ?? combatUi.gameObject.AddComponent<BattleController>();
        var so = new SerializedObject(bc);
        so.FindProperty("normalAttackSfx").objectReferenceValue = normalClip;
        so.FindProperty("rageSkillSfx").objectReferenceValue = rageClip;
        so.FindProperty("chargeGlowSprite").objectReferenceValue = glowSprite;
        so.FindProperty("allyAttackVfxSprite").objectReferenceValue = allyProjSprite;
        so.FindProperty("enemyAttackVfxSprite").objectReferenceValue = enemyProjSprite;
        so.FindProperty("projectileTravelDuration").floatValue = 0.24f;
        so.FindProperty("rageChargeDuration").floatValue = 1.16f;
        so.FindProperty("rageCastTailDuration").floatValue = 1.28f;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return $"OK: Wired BattleController SFX ({normalClip.name}, {rageClip.name}) + soft_glow on UICombat.unity.";
    }
}
