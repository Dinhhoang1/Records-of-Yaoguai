using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Text;

public static class InspectDaoCuAndShopItem
{
    public static string Go()
    {
        var sb = new StringBuilder();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/ShopItem.prefab");
        sb.AppendLine("=== ShopItem.prefab ===");
        Dump(prefab.transform, 0, sb);

        EditorSceneManager.OpenScene("Assets/Scenes/daocuscreen.unity", OpenSceneMode.Single);
        sb.AppendLine("=== daocuscreen Scroll View ===");
        var sv = GameObject.Find("Canvas/SafeArea/Scroll View");
        if (sv != null)
        {
            var sr = sv.GetComponent<ScrollRect>();
            var svImg = sv.GetComponent<Image>();
            sb.AppendLine($"Scroll View: offsetMin={(sv.transform as RectTransform).offsetMin}, offsetMax={(sv.transform as RectTransform).offsetMax}, imgColor={svImg?.color}, vertical={sr?.vertical}, horizontal={sr?.horizontal}");
            Dump(sv.transform, 0, sb);
        }
        return sb.ToString();
    }

    private static void Dump(Transform t, int depth, StringBuilder sb)
    {
        var rt = t as RectTransform;
        var img = t.GetComponent<Image>();
        var tmp = t.GetComponent<TextMeshProUGUI>();
        var btn = t.GetComponent<Button>();
        var vlg = t.GetComponent<VerticalLayoutGroup>();
        var grid = t.GetComponent<GridLayoutGroup>();
        var csf = t.GetComponent<ContentSizeFitter>();
        string extra = "";
        if (img != null) extra += $" Img({(img.sprite ? img.sprite.name : "null")}, c={img.color}, pa={img.preserveAspect})";
        if (tmp != null) extra += $" TMP(\"{tmp.text}\", f={tmp.fontSize}, c={tmp.color}, align={tmp.alignment}, wrap={tmp.textWrappingMode})";
        if (btn != null) extra += $" Btn";
        if (vlg != null) extra += $" VLG(pad=({vlg.padding.left},{vlg.padding.right},{vlg.padding.top},{vlg.padding.bottom}), sp={vlg.spacing}, align={vlg.childAlignment})";
        if (grid != null) extra += $" Grid(cell={grid.cellSize}, sp={grid.spacing}, count={grid.constraintCount})";
        if (csf != null) extra += $" CSF(h={csf.horizontalFit}, v={csf.verticalFit})";
        sb.AppendLine($"{new string(' ', depth * 2)}{t.name}: pos={rt.anchoredPosition}, size={rt.sizeDelta}, min={rt.anchorMin}, max={rt.anchorMax}{extra}");
        foreach (Transform c in t) Dump(c, depth + 1, sb);
    }
}
