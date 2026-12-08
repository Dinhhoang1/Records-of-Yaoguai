using UnityEngine;
using UnityEditor.SceneManagement;
using System.Text;

public static class InspectLoadingScene
{
    public static string Go()
    {
        var sb = new StringBuilder();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/loadingscene.unity", OpenSceneMode.Single);
        foreach (var root in scene.GetRootGameObjects())
        {
            Dump(root.transform, "", sb);
        }
        return sb.ToString();
    }

    static void Dump(Transform t, string indent, StringBuilder sb)
    {
        var comps = t.GetComponents<Component>();
        var cnames = new StringBuilder();
        foreach (var c in comps) if (c != null) cnames.Append(c.GetType().Name + ",");
        var rt = t as RectTransform;
        string extra = rt != null ? $"rect={rt.rect.size} pos={rt.anchoredPosition}" : $"localPos={t.localPosition}";
        sb.AppendLine($"{indent}{t.name} (active={t.gameObject.activeSelf}) [{cnames}] {extra}");
        for (int i = 0; i < t.childCount; i++) Dump(t.GetChild(i), indent + "  ", sb);
    }
}
