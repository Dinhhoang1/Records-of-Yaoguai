using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class WireShopSfxClip
{
    public static string Go()
    {
        const string clipPath = "Assets/Sound/shop_buy_sfx.wav";
        AssetDatabase.ImportAsset(clipPath, ImportAssetOptions.ForceSynchronousImport);
        var importer = AssetImporter.GetAtPath(clipPath) as AudioImporter;
        if (importer != null)
        {
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }

        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
        if (clip == null) return "ERR: Could not load shop_buy_sfx.wav";

        var daoScene = EditorSceneManager.OpenScene("Assets/Scenes/daocuscreen.unity", OpenSceneMode.Single);
        var daoShop = Object.FindFirstObjectByType<DaoCuShopUI>();
        if (daoShop != null)
        {
            var so = new SerializedObject(daoShop);
            so.FindProperty("purchaseSound").objectReferenceValue = clip;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(daoShop);
            EditorSceneManager.MarkSceneDirty(daoScene);
            EditorSceneManager.SaveScene(daoScene);
        }

        var quaScene = EditorSceneManager.OpenScene("Assets/Scenes/quascreen.unity", OpenSceneMode.Single);
        var quaShop = Object.FindFirstObjectByType<QuaShopUI>();
        if (quaShop != null)
        {
            var so = new SerializedObject(quaShop);
            so.FindProperty("purchaseSound").objectReferenceValue = clip;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(quaShop);
            EditorSceneManager.MarkSceneDirty(quaScene);
            EditorSceneManager.SaveScene(quaScene);
        }

        return $"OK: Wired {clipPath} (samples={clip.samples}, len={clip.length:F2}s) on daocuscreen & quascreen";
    }
}
