using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public static class InspectRemainingDetails
{
    public static string Run()
    {
        var sb = new StringBuilder();
        string orig = SceneManager.GetActiveScene().path;

        // 1. Check SceneBackButton targets
        foreach (var scenePath in new[] { "Assets/Scenes/MHoi1.unity", "Assets/Scenes/updatehero.unity" })
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            sb.AppendLine($"=== {scenePath} ===");
            foreach (var back in Object.FindObjectsByType<SceneBackButton>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var so = new SerializedObject(back);
                sb.AppendLine($"  SceneBackButton on {back.name}: target='{so.FindProperty("targetSceneName").stringValue}'");
            }
            foreach (var rt in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (rt.name.Contains("Popup") || rt.name.Contains("Skip") || rt.name.Contains("Pause") || rt.name.Contains("Box") || rt.name.Contains("setting"))
                    sb.AppendLine($"  Obj '{rt.name}' activeSelf={rt.gameObject.activeSelf} parent='{rt.parent?.name}'");
            }
        }

        // 2. Check sumscreen SummonResultPopup & sum1/sumx10 & Toggle
        EditorSceneManager.OpenScene("Assets/Scenes/sumscreen.unity", OpenSceneMode.Single);
        sb.AppendLine("=== sumscreen details ===");
        foreach (var rt in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (rt.name == "SummonResultPopup" || rt.name == "sum1" || rt.name == "sumx10" || rt.name == "Toggle" || rt.name == "Toggle (1)" || rt.name == "charsum")
            {
                sb.AppendLine($"  {rt.name}: active={rt.gameObject.activeSelf}, pos={rt.anchoredPosition}, size={rt.sizeDelta}, anchorMin={rt.anchorMin}, anchorMax={rt.anchorMax}");
            }
        }

        // 3. Check UICombat details & audio
        EditorSceneManager.OpenScene("Assets/Scenes/UICombat.unity", OpenSceneMode.Single);
        sb.AppendLine("=== UICombat details ===");
        foreach (var aud in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            sb.AppendLine($"  AudioSource '{aud.name}': clip={(aud.clip != null ? aud.clip.name : "NULL")}, vol={aud.volume}, playOnAwake={aud.playOnAwake}, loop={aud.loop}");
        }
        foreach (var rt in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (rt.parent != null && (rt.parent.name == "SafeArea" || rt.parent.name == "TopHUD" || rt.parent.name == "BottomHUD" || rt.parent.name == "PauseUI"))
            {
                sb.AppendLine($"  {rt.parent.name}/{rt.name}: active={rt.gameObject.activeSelf}, anchorMin={rt.anchorMin}, anchorMax={rt.anchorMax}, pos={rt.anchoredPosition}, size={rt.sizeDelta}");
            }
        }

        // 4. Check GameView portrait/landscape resolution presets
        sb.AppendLine("=== Current Screen / PlayerSettings ===");
        sb.AppendLine($"  defaultScreenWidth={PlayerSettings.defaultScreenWidth} defaultScreenHeight={PlayerSettings.defaultScreenHeight}");
        sb.AppendLine($"  allowedAutorotateToPortrait={PlayerSettings.allowedAutorotateToPortrait} LandscapeLeft={PlayerSettings.allowedAutorotateToLandscapeLeft}");

        if (!string.IsNullOrEmpty(orig))
            EditorSceneManager.OpenScene(orig, OpenSceneMode.Single);

        string outPath = @"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\details_report.txt";
        System.IO.File.WriteAllText(outPath, sb.ToString(), Encoding.UTF8);
        return outPath;
    }
}
