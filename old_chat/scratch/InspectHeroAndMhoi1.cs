using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class InspectHeroAndMhoi1
{
    public static string Run()
    {
        var sb = new StringBuilder();
        string orig = SceneManager.GetActiveScene().path;

        EditorSceneManager.OpenScene("Assets/Scenes/heroscreen.unity", OpenSceneMode.Single);
        sb.AppendLine("=== heroscreen XepTran & Close listeners ===");
        foreach (var btnName in new[] { "Canvas/SafeArea/XepTran", "Canvas/SafeArea/Close" })
        {
            var go = GameObject.Find(btnName);
            if (go != null)
            {
                var btn = go.GetComponent<Button>();
                for (int i = 0; i < btn.onClick.GetPersistentEventCount(); i++)
                {
                    var tgt = btn.onClick.GetPersistentTarget(i);
                    sb.AppendLine($"  {btnName} [{i}] -> target={(tgt != null ? tgt.name + " (" + tgt.GetType().Name + ")" : "NULL")} method={btn.onClick.GetPersistentMethodName(i)}");
                }
            }
        }
        var hs = GameObject.Find("Canvas/SafeArea/HeroStorage");
        if (hs != null)
        {
            var sr = hs.GetComponentInChildren<ScrollRect>(true);
            sb.AppendLine($"  HeroStorage ScrollRect active={hs.activeSelf}, childScrollActive={(sr != null ? sr.gameObject.activeSelf.ToString() : "null")}, contentChildCount={(sr != null && sr.content != null ? sr.content.childCount : -1)}");
        }

        EditorSceneManager.OpenScene("Assets/Scenes/MHoi1.unity", OpenSceneMode.Single);
        sb.AppendLine("=== MHoi1 Map Content children ===");
        var content = GameObject.Find("Canvas/SafeArea/Map/Scroll View/Viewport/Content")?.transform;
        if (content != null)
        {
            var rt = content as RectTransform;
            sb.AppendLine($"  Content anch=({rt.anchorMin})-({rt.anchorMax}) piv={rt.pivot} pos={rt.anchoredPosition} size={rt.sizeDelta}");
            for (int i = 0; i < content.childCount; i++)
            {
                var c = content.GetChild(i) as RectTransform;
                sb.AppendLine($"  [{i}] {c.name}: pos={c.anchoredPosition}, size={c.sizeDelta}, active={c.gameObject.activeSelf}");
            }
        }
        var sv = GameObject.Find("Canvas/SafeArea/Map/Scroll View")?.GetComponent<ScrollRect>();
        var vp = GameObject.Find("Canvas/SafeArea/Map/Scroll View/Viewport");
        sb.AppendLine($"  Viewport Mask={(vp != null && vp.GetComponent<Mask>() != null ? vp.GetComponent<Mask>().enabled.ToString() : "NONE")}, RectMask2D={(vp != null && vp.GetComponent<RectMask2D>() != null)}");
        if (sv != null) sb.AppendLine($"  ScrollRect norm={sv.verticalNormalizedPosition}");

        if (!string.IsNullOrEmpty(orig))
            EditorSceneManager.OpenScene(orig, OpenSceneMode.Single);

        string outPath = @"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\hero_mhoi1_details.txt";
        System.IO.File.WriteAllText(outPath, sb.ToString(), System.Text.Encoding.UTF8);
        return outPath;
    }
}
