using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class WireZeroLatencyStageAndHeroSfx
{
    public static string Go()
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/shop_buy_sfx.wav");
        if (clip == null) return "ERR: shop_buy_sfx.wav not found";

        // 1. MHoi1.unity -> StageChestUI.openChestSound
        var mhoiScene = EditorSceneManager.OpenScene("Assets/Scenes/MHoi1.unity", OpenSceneMode.Single);
        var chestUi = Object.FindFirstObjectByType<StageChestUI>(FindObjectsInactive.Include);
        if (chestUi != null)
        {
            var so = new SerializedObject(chestUi);
            so.FindProperty("openChestSound").objectReferenceValue = clip;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(chestUi);
            EditorSceneManager.MarkSceneDirty(mhoiScene);
            EditorSceneManager.SaveScene(mhoiScene);
        }

        // 2. phubanscreen.unity -> PhuBanManager.unlockSound
        var pbScene = EditorSceneManager.OpenScene("Assets/Scenes/phubanscreen.unity", OpenSceneMode.Single);
        var pbMgr = Object.FindFirstObjectByType<PhuBanManager>(FindObjectsInactive.Include);
        if (pbMgr != null)
        {
            var so = new SerializedObject(pbMgr);
            so.FindProperty("unlockSound").objectReferenceValue = clip;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pbMgr);
            EditorSceneManager.MarkSceneDirty(pbScene);
            EditorSceneManager.SaveScene(pbScene);
        }

        // 3. updatehero.unity -> AudioSource(UpLVAndBreak).clip
        var uhScene = EditorSceneManager.OpenScene("Assets/Scenes/updatehero.unity", OpenSceneMode.Single);
        var upGo = GameObject.Find("UpLVAndBreak");
        var src = upGo != null ? upGo.GetComponent<AudioSource>() : null;
        if (src != null)
        {
            src.clip = clip;
            EditorUtility.SetDirty(src);
            EditorSceneManager.MarkSceneDirty(uhScene);
            EditorSceneManager.SaveScene(uhScene);
        }

        return $"OK: Wired shop_buy_sfx.wav to MHoi1 (chest={chestUi != null}), phubanscreen (pb={pbMgr != null}), updatehero (src={src != null})";
    }
}
