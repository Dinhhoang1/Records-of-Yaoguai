using UnityEngine;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Text;

public static class InspectMainScreen
{
    public static string Go()
    {
        var sb = new StringBuilder();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/mainscreen.unity", OpenSceneMode.Single);
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == "Canvas" || root.GetComponent<Canvas>() != null)
            {
                Dump(root.transform, "", sb, 0);
            }
        }
        return sb.ToString();
    }

    static void Dump(Transform t, string indent, StringBuilder sb, int depth)
    {
        if (depth > 4) return;
        var comps = t.GetComponents<Component>();
        var cnames = new StringBuilder();
        foreach (var c in comps) if (c != null) cnames.Append(c.GetType().Name + ",");
        var rt = t as RectTransform;
        string extra = rt != null ? $"size={rt.rect.size} pos={rt.anchoredPosition}" : "";
        sb.AppendLine($"{indent}{t.name} (active={t.gameObject.activeSelf}) [{cnames}] {extra}");
        if (t.GetComponent<Image>() is var img && img != null && img.sprite != null)
            sb.AppendLine($"{indent}  sprite={img.sprite.name} color={img.color}");
        if (t.GetComponent<TextMeshProUGUI>() is var tmp && tmp != null)
            sb.AppendLine($"{indent}  TMP text='{tmp.text}' font={tmp.font?.name} size={tmp.fontSize}");
        for (int i = 0; i < t.childCount; i++) Dump(t.GetChild(i), indent + "  ", sb, depth + 1);
    }
}
