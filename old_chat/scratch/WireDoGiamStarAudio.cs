using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class WireDoGiamStarAudio
{
    public static string Go()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/dogiamscreen.unity", OpenSceneMode.Single);
        var ui = Object.FindFirstObjectByType<DoGiamUI>(FindObjectsInactive.Include);
        if (ui == null) return "ERR: DoGiamUI not found in dogiamscreen";

        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/shop_buy_sfx.wav");
        if (clip == null) return "ERR: shop_buy_sfx.wav not found";

        var so = new SerializedObject(ui);
        var prop = so.FindProperty("starUpSound");
        if (prop == null) return "ERR: starUpSound property not found on DoGiamUI";

        prop.objectReferenceValue = clip;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(ui);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        return $"OK: Wired DoGiamUI.starUpSound = {clip.name}";
    }
}
