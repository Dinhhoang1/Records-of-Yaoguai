using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Text;

public static class InspectBagAndPrefab
{
    public static string Go()
    {
        var sb = new StringBuilder();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/ItemRow.prefab");
        sb.AppendLine("=== ItemRow.prefab ===");
        if (prefab != null) Dump(prefab.transform, "  ", sb, 0, 5);
        else sb.AppendLine("  NULL");

        sb.AppendLine("=== bagscreen.unity ===");
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/bagscreen.unity", OpenSceneMode.Single);
        foreach (var root in scene.GetRootGameObjects())
        {
            Dump(root.transform, "  ", sb, 0, 6);
        }
        return sb.ToString();
    }

    static void Dump(Transform t, string indent, StringBuilder sb, int depth, int maxDepth)
    {
        if (depth > maxDepth) return;
        var comps = t.GetComponents<Component>();
        var cnames = new StringBuilder();
        foreach (var c in comps) if (c != null) cnames.Append(c.GetType().Name + ",");
        var rt = t as RectTransform;
        string extra = rt != null ? $"size={rt.rect.size} anchor=({rt.anchorMin}-{rt.anchorMax}) pos={rt.anchoredPosition}" : "";
        sb.AppendLine($"{indent}{t.name} (active={t.gameObject.activeSelf}) [{cnames}] {extra}");
        if (t.GetComponent<Image>() is var img && img != null && img.sprite != null)
            sb.AppendLine($"{indent}  img sprite={img.sprite.name} color={img.color}");
        if (t.GetComponent<TextMeshProUGUI>() is var tmp && tmp != null)
            sb.AppendLine($"{indent}  TMP text='{tmp.text}' font={tmp.font?.name} size={tmp.fontSize} color={tmp.color}");
        for (int i = 0; i < t.childCount; i++) Dump(t.GetChild(i), indent + "  ", sb, depth + 1, maxDepth);
    }
}
