using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SetupCombatWinSound
{
    public static string Go()
    {
        string winPath = "Assets/Sound/stage_win_fanfare.wav";
        string losePath = "Assets/Sound/stage_lose_sound.wav";
        AssetDatabase.ImportAsset(winPath, ImportAssetOptions.ForceUpdate);
        AssetDatabase.ImportAsset(losePath, ImportAssetOptions.ForceUpdate);

        var winClip = AssetDatabase.LoadAssetAtPath<AudioClip>(winPath);
        var loseClip = AssetDatabase.LoadAssetAtPath<AudioClip>(losePath);
        if (winClip == null) return $"ERR: AudioClip not found at {winPath}";

        var scene = EditorSceneManager.OpenScene("Assets/Scenes/UICombat.unity", OpenSceneMode.Single);
        CombatSceneUI combatUi = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            combatUi = root.GetComponentInChildren<CombatSceneUI>(true);
            if (combatUi != null) break;
        }
        if (combatUi == null) return "ERR: CombatSceneUI not found in UICombat.unity";

        var so = new SerializedObject(combatUi);
        so.FindProperty("victorySound").objectReferenceValue = winClip;
        if (loseClip != null) so.FindProperty("defeatSound").objectReferenceValue = loseClip;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return $"OK: Wired victorySound='{winClip.name}' ({winClip.length:F2}s) & defeatSound='{(loseClip != null ? loseClip.name : "NULL")}' on UICombat.unity.";
    }
}
