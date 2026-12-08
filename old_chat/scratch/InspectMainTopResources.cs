using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Text;

public static class InspectMainTopResources
{
    public static string Go()
    {
        var sb = new StringBuilder();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/mainscreen.unity", OpenSceneMode.Single);
        var ui = Object.FindFirstObjectByType<MainScreenUI>();
        var so = new SerializedObject(ui);
        string[] fields = { "staminaText", "activityText", "silverText", "goldText" };
        foreach (var f in fields)
        {
            var tmp = so.FindProperty(f).objectReferenceValue as TextMeshProUGUI;
            if (tmp == null) continue;
            var rt = tmp.rectTransform;
            var parentRt = tmp.transform.parent as RectTransform;
            sb.AppendLine($"=== {f}: {GetPath(tmp.transform)} ===");
            sb.AppendLine($"  textRect: pos={rt.anchoredPosition}, size={rt.sizeDelta}, anchorMin={rt.anchorMin}, anchorMax={rt.anchorMax}, pivot={rt.pivot}");
            sb.AppendLine($"  TMP: fontSize={tmp.fontSize}, autoSize={tmp.enableAutoSizing}, min={tmp.fontSizeMin}, max={tmp.fontSizeMax}, align={tmp.alignment}, wrap={tmp.textWrappingMode}, overflow={tmp.overflowMode}");
            if (parentRt != null)
            {
                sb.AppendLine($"  parent({parentRt.name}): pos={parentRt.anchoredPosition}, size={parentRt.sizeDelta}, anchorMin={parentRt.anchorMin}, anchorMax={parentRt.anchorMax}, pivot={parentRt.pivot}");
                for (int i = 0; i < parentRt.childCount; i++)
                {
                    var c = parentRt.GetChild(i) as RectTransform;
                    sb.AppendLine($"    child[{i}] {c.name}: pos={c.anchoredPosition}, size={c.sizeDelta}, anchorMin={c.anchorMin}, anchorMax={c.anchorMax}, pivot={c.pivot}");
                }
            }
            if (parentRt != null && parentRt.parent != null)
            {
                var gp = parentRt.parent as RectTransform;
                sb.AppendLine($"  grandparent({gp.name}): pos={gp.anchoredPosition}, size={gp.sizeDelta}");
                for (int i = 0; i < gp.childCount; i++)
                {
                    var c = gp.GetChild(i) as RectTransform;
                    sb.AppendLine($"    gpChild[{i}] {c.name}: pos={c.anchoredPosition}, size={c.sizeDelta}, active={c.gameObject.activeSelf}");
                }
            }
        }
        return sb.ToString();
    }

    private static string GetPath(Transform t)
    {
        string p = t.name;
        while (t.parent != null) { t = t.parent; p = t.name + "/" + p; }
        return p;
    }
}
