using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using System.Text;

public static class InspectFormationBoxes
{
    public static string Go()
    {
        var sb = new StringBuilder();
        foreach (var sc in new[] { "heroscreen", "dogiamscreen" })
        {
            EditorSceneManager.OpenScene($"Assets/Scenes/{sc}.unity", OpenSceneMode.Single);
            sb.AppendLine($"=== {sc} ===");
            var th = GameObject.Find("Canvas/SafeArea/TranHinhBox");
            if (th != null) Dump(th.transform, 0, sb);
            var hs = GameObject.Find("Canvas/SafeArea/HeroStorage");
            if (hs != null) Dump(hs.transform, 0, sb);
        }
        return sb.ToString();
    }

    private static void Dump(Transform t, int depth, StringBuilder sb)
    {
        if (depth > 4) return;
        var rt = t as RectTransform;
        var sr = t.GetComponent<ScrollRect>();
        var m = t.GetComponent<Mask>();
        var rm = t.GetComponent<RectMask2D>();
        var img = t.GetComponent<Image>();
        string extra = "";
        if (img != null) extra += $" Img({(img.sprite ? img.sprite.name : "null")}, pa={img.preserveAspect})";
        if (sr != null) extra += $" SR(v={sr.vertical}, h={sr.horizontal})";
        if (m != null) extra += $" Mask";
        if (rm != null) extra += $" RectMask2D";
        sb.AppendLine($"{new string(' ', depth * 2)}{t.name}: pos={rt.anchoredPosition}, size={rt.sizeDelta}, min={rt.anchorMin}, max={rt.anchorMax}, offMin={rt.offsetMin}, offMax={rt.offsetMax}{extra}");
        foreach (Transform ch in t) Dump(ch, depth + 1, sb);
    }
}
