using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Text;

public static class InspectQuascreen
{
    public static string Go()
    {
        var sb = new StringBuilder();
        foreach (var scName in new[] { "quascreen", "daocuscreen" })
        {
            var sc = EditorSceneManager.OpenScene($"Assets/Scenes/{scName}.unity", OpenSceneMode.Single);
            sb.AppendLine($"================ {scName} ================");
            foreach (var root in sc.GetRootGameObjects())
            {
                Dump(root.transform, 0, sb);
            }
        }
        return sb.ToString();
    }

    private static void Dump(Transform t, int depth, StringBuilder sb)
    {
        if (depth > 5) return;
        var rt = t as RectTransform;
        var comps = t.GetComponents<Component>();
        var cNames = new StringBuilder();
        foreach (var c in comps)
        {
            if (c == null) continue;
            if (c is Transform || c is CanvasRenderer) continue;
            cNames.Append(c.GetType().Name).Append(",");
        }
        string rectInfo = rt != null ? $"pos={rt.anchoredPosition} size={rt.sizeDelta} min={rt.anchorMin} max={rt.anchorMax}" : "";
        sb.AppendLine($"{new string(' ', depth * 2)}{t.name} (active={t.gameObject.activeSelf}) [{cNames}] {rectInfo}");
        var grid = t.GetComponent<GridLayoutGroup>();
        if (grid != null)
        {
            sb.AppendLine($"{new string(' ', depth * 2)}  GRID: cellSize={grid.cellSize} spacing={grid.spacing} padding=({grid.padding.left},{grid.padding.right},{grid.padding.top},{grid.padding.bottom}) constraint={grid.constraint} count={grid.constraintCount} align={grid.childAlignment}");
        }
        foreach (Transform ch in t)
        {
            Dump(ch, depth + 1, sb);
        }
    }
}
