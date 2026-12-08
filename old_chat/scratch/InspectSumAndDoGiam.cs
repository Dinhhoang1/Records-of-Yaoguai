using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public static class InspectSumAndDoGiam
{
    public static string Run()
    {
        var sb = new StringBuilder();
        var active = SceneManager.GetActiveScene().path;
        try
        {
            InspectScene(sb, "Assets/Scenes/sumscreen.unity");
            InspectScene(sb, "Assets/Scenes/daocuscreen.unity");
            InspectScene(sb, "Assets/Scenes/quascreen.unity");
            InspectScene(sb, "Assets/Scenes/dogiamscreen.unity");
            InspectScene(sb, "Assets/Scenes/heroscreen.unity");
        }
        finally
        {
            if (!string.IsNullOrEmpty(active))
                EditorSceneManager.OpenScene(active, OpenSceneMode.Single);
        }

        string outPath = @"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\sum_dogiam_inspect.txt";
        System.IO.File.WriteAllText(outPath, sb.ToString());
        return "OK: wrote " + outPath;
    }

    private static void InspectScene(StringBuilder sb, string scenePath)
    {
        var sc = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        sb.AppendLine($"=== SCENE {scenePath} ===");
        foreach (var root in sc.GetRootGameObjects())
        {
            DumpTree(sb, root.transform, "");
        }
    }

    private static void DumpTree(StringBuilder sb, Transform t, string indent)
    {
        var comps = new StringBuilder();
        foreach (var c in t.GetComponents<Component>())
        {
            if (c == null) { comps.Append("MISSING,"); continue; }
            if (c is Transform) continue;
            comps.Append(c.GetType().Name);
            if (c is TextMeshProUGUI tmp) comps.Append($"('{tmp.text.Replace("\n"," ")}')");
            else if (c is Image img && img.sprite != null) comps.Append($"(spr:{img.sprite.name})");
            comps.Append(",");
        }
        var rt = t as RectTransform;
        string rectInfo = rt != null ? $" pos={rt.anchoredPosition} size={rt.sizeDelta}" : "";
        string act = t.gameObject.activeSelf ? "" : " [INACTIVE]";
        sb.AppendLine($"{indent}{t.name}{act}{rectInfo} [{comps.ToString().TrimEnd(',')}]");
        for (int i = 0; i < t.childCount; i++)
            DumpTree(sb, t.GetChild(i), indent + "  ");
    }
}
