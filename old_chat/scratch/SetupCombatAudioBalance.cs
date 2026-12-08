using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SetupCombatAudioBalance
{
    public static string Go()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/UICombat.unity", OpenSceneMode.Single);
        var musicCb = GameObject.Find("MusicCb")?.GetComponent<AudioSource>();
        if (musicCb == null) return "ERR: MusicCb AudioSource not found";
        musicCb.volume = 0.65f;

        var bc = Object.FindFirstObjectByType<BattleController>(FindObjectsInactive.Include);
        if (bc != null)
        {
            var so = new SerializedObject(bc);
            so.FindProperty("combatSfxVolumeScale").floatValue = 0.42f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return $"OK: Set MusicCb.volume=0.65 and BattleController.combatSfxVolumeScale=0.42 in UICombat.unity.";
    }
}
