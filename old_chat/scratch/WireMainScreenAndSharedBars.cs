using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public static class WireMainScreenAndSharedBars
{
    public static string ApplyAll()
    {
        string orig = SceneManager.GetActiveScene().path;

        // 1. Wire mainscreen TopHUD -> MainScreenUI
        var mainScene = EditorSceneManager.OpenScene("Assets/Scenes/mainscreen.unity", OpenSceneMode.Single);
        var mainUi = Object.FindFirstObjectByType<MainScreenUI>();
        var topHud = GameObject.Find("Canvas/SafeArea/TopHUD")?.transform;
        if (mainUi != null && topHud != null)
        {
            var so = new SerializedObject(mainUi);
            so.FindProperty("playerNameText").objectReferenceValue = topHud.Find("NameandLV/name")?.GetComponent<TextMeshProUGUI>();
            so.FindProperty("playerLevelText").objectReferenceValue = topHud.Find("NameandLV/Text (TMP)")?.GetComponent<TextMeshProUGUI>();
            so.FindProperty("combatPowerText").objectReferenceValue = topHud.Find("lc/Text (TMP) (1)")?.GetComponent<TextMeshProUGUI>();
            so.FindProperty("staminaText").objectReferenceValue = topHud.Find("TaiNguyen/Text/theluc")?.GetComponent<TextMeshProUGUI>();
            so.FindProperty("activityText").objectReferenceValue = topHud.Find("TaiNguyen/Text/hoatluc")?.GetComponent<TextMeshProUGUI>();
            so.FindProperty("silverText").objectReferenceValue = topHud.Find("TaiNguyen/Text/bac")?.GetComponent<TextMeshProUGUI>();
            so.FindProperty("goldText").objectReferenceValue = topHud.Find("TaiNguyen/Text/vang")?.GetComponent<TextMeshProUGUI>();
            so.ApplyModifiedProperties();
            EditorSceneManager.SaveScene(mainScene);
        }

        // 2. Wire lcvangbvac -> SharedResourceBarUI across all sub-scenes
        string[] sharedScenes = new[]
        {
            "Assets/Scenes/heroscreen.unity",
            "Assets/Scenes/dogiamscreen.unity",
            "Assets/Scenes/sumscreen.unity",
            "Assets/Scenes/daocuscreen.unity",
            "Assets/Scenes/quascreen.unity",
            "Assets/Scenes/bagscreen.unity",
            "Assets/Scenes/phubanscreen.unity",
            "Assets/Scenes/MHoi1.unity",
            "Assets/Scenes/updatehero.unity"
        };

        int wiredBars = 0;
        foreach (string path in sharedScenes)
        {
            var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var barTf = GameObject.Find("Canvas/SafeArea/lcvangbvac")?.transform;
            if (barTf == null) continue;

            var bar = barTf.GetComponent<SharedResourceBarUI>();
            if (bar == null) bar = barTf.gameObject.AddComponent<SharedResourceBarUI>();

            var so = new SerializedObject(bar);
            so.FindProperty("vipText").objectReferenceValue = barTf.Find("vip")?.GetComponent<TextMeshProUGUI>();
            so.FindProperty("combatPowerText").objectReferenceValue = barTf.Find("lc")?.GetComponent<TextMeshProUGUI>();
            so.FindProperty("goldText").objectReferenceValue = barTf.Find("vang/text")?.GetComponent<TextMeshProUGUI>();
            so.FindProperty("silverText").objectReferenceValue = barTf.Find("bac/Text (TMP)")?.GetComponent<TextMeshProUGUI>();
            so.ApplyModifiedProperties();

            EditorSceneManager.SaveScene(sc);
            wiredBars++;
        }

        if (!string.IsNullOrEmpty(orig))
            EditorSceneManager.OpenScene(orig, OpenSceneMode.Single);

        AssetDatabase.SaveAssets();
        return $"OK: Wired mainscreen TopHUD and {wiredBars} SharedResourceBarUI instances.";
    }
}
