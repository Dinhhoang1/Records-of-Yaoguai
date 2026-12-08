using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using System.Text;

public static class AuditBottomBars
{
    public static string Go()
    {
        var sb = new StringBuilder();
        foreach (var guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            foreach (var root in scene.GetRootGameObjects())
            {
                var mgr = root.GetComponentInChildren<BottomTabManager>(true);
                if (mgr == null) continue;
                var barRt = mgr.GetComponent<RectTransform>();
                sb.AppendLine($"=== {path} === bar={mgr.name} size={barRt.rect.size} pos={barRt.anchoredPosition} anchor=({barRt.anchorMin}-{barRt.anchorMax})");
                for (int i = 0; i < mgr.transform.childCount; i++)
                {
                    var btn = mgr.transform.GetChild(i);
                    var bRt = btn.GetComponent<RectTransform>();
                    sb.Append($"  {btn.name} size={bRt.rect.size}");
                    for (int c = 0; c < btn.childCount; c++)
                    {
                        var ch = btn.GetChild(c);
                        if (ch.name.ToLower().Contains("border")) continue;
                        var cRt = ch.GetComponent<RectTransform>();
                        sb.Append($" | {ch.name}(size={cRt.rect.size},pos={cRt.anchoredPosition},anchor={cRt.anchorMin}-{cRt.anchorMax})");
                        if (ch.childCount > 0)
                        {
                            var lbl = ch.GetChild(0);
                            var lRt = lbl.GetComponent<RectTransform>();
                            var txt = lbl.GetComponent<Text>();
                            var tmp = lbl.GetComponent<TMPro.TextMeshProUGUI>();
                            string fontInfo = txt != null ? $"Text({txt.fontSize})" : (tmp != null ? $"TMP({tmp.fontSize})" : "");
                            sb.Append($"->[{lbl.name}:{fontInfo},size={lRt.rect.size},pos={lRt.anchoredPosition}]");
                        }
                    }
                    sb.AppendLine();
                }
            }
        }
        return sb.ToString();
    }
}
