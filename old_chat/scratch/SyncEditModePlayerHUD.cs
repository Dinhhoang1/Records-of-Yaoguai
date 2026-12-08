using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public static class SyncEditModePlayerHUD
{
    public static string ApplyAll()
    {
        string orig = SceneManager.GetActiveScene().path;
        PlayerData def = PlayerData.CreateDefault();
        long reqExp = System.Math.Max(1L, PlayerData.GetExpRequiredForLevel(def.level));
        float expFill = Mathf.Clamp01((float)def.currentExp / reqExp);
        string powerStr = def.combatPower.ToString("N0", CultureInfo.InvariantCulture).Replace(',', '.');
        string powerCompact = PlayerData.FormatCompactNumber(def.combatPower);
        string silverStr = PlayerData.FormatCompactNumber(def.silver);
        string goldStr = PlayerData.FormatCompactNumber(def.gold);

        // 1. Sync mainscreen TopHUD
        var mainScene = EditorSceneManager.OpenScene("Assets/Scenes/mainscreen.unity", OpenSceneMode.Single);
        var topHud = GameObject.Find("Canvas/SafeArea/TopHUD")?.transform;
        if (topHud != null)
        {
            SetTmp(topHud.Find("NameandLV/name"), def.playerName);
            SetTmp(topHud.Find("NameandLV/Text (TMP)"), def.level.ToString());
            var expImg = topHud.Find("thanh exp/exp")?.GetComponent<Image>();
            if (expImg != null)
            {
                expImg.type = Image.Type.Filled;
                expImg.fillMethod = Image.FillMethod.Horizontal;
                expImg.fillOrigin = (int)Image.OriginHorizontal.Left;
                expImg.fillAmount = expFill;
            }
            SetTmp(topHud.Find("lc/Text (TMP) (1)"), powerStr);
            SetTmp(topHud.Find("TaiNguyen/Text/theluc"), $"{def.stamina}/{def.maxStamina}");
            SetTmp(topHud.Find("TaiNguyen/Text/hoatluc"), $"{def.activity}/{def.maxActivity}");
            SetTmp(topHud.Find("TaiNguyen/Text/bac"), silverStr);
            SetTmp(topHud.Find("TaiNguyen/Text/vang"), goldStr);
            EditorSceneManager.SaveScene(mainScene);
        }

        // 2. Sync lcvangbvac across all 9 sub-scenes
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

        int syncedCount = 0;
        foreach (string path in sharedScenes)
        {
            var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var bar = GameObject.Find("Canvas/SafeArea/lcvangbvac")?.transform;
            if (bar == null) continue;

            SetTmp(bar.Find("vip"), $"VIP {def.vipLevel}");
            SetTmp(bar.Find("lc"), powerCompact);
            SetTmp(bar.Find("vang/text"), goldStr);
            SetTmp(bar.Find("bac/Text (TMP)"), silverStr);
            EditorSceneManager.SaveScene(sc);
            syncedCount++;
        }

        // 3. Remove stale local player_data.json from earlier test so first Play loads new defaults (combatPower = 0)
        string savePath = Path.Combine(Application.persistentDataPath, "player_data.json");
        if (File.Exists(savePath))
        {
            File.Delete(savePath);
        }

        if (!string.IsNullOrEmpty(orig))
            EditorSceneManager.OpenScene(orig, OpenSceneMode.Single);

        AssetDatabase.SaveAssets();
        return $"OK: Synced Edit Mode defaults (combatPower={powerStr}) across mainscreen + {syncedCount} scenes.";
    }

    private static void SetTmp(Transform tf, string text)
    {
        if (tf == null) return;
        var tmp = tf.GetComponent<TMP_Text>();
        if (tmp != null) tmp.text = text;
    }
}
