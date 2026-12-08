using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Text;

public static class InspectTopBarDetails
{
    public static string Go()
    {
        var sb = new StringBuilder();
        EditorSceneManager.OpenScene("Assets/Scenes/mainscreen.unity", OpenSceneMode.Single);
        var tn = GameObject.Find("Canvas/SafeArea/TopHUD/TaiNguyen");
        if (tn != null)
        {
            foreach (Transform child in tn.transform)
            {
                var img = child.GetComponent<Image>();
                sb.AppendLine($"TN child {child.name}: childCount={child.childCount}, sprite={(img && img.sprite ? img.sprite.name : "none")}, size={(child as RectTransform).sizeDelta}");
                foreach (Transform gc in child)
                {
                    var gimg = gc.GetComponent<Image>();
                    var gtmp = gc.GetComponent<TextMeshProUGUI>();
                    sb.AppendLine($"   grandchild {gc.name}: pos={(gc as RectTransform).anchoredPosition}, size={(gc as RectTransform).sizeDelta}, sprite={(gimg && gimg.sprite ? gimg.sprite.name : "none")}, text={(gtmp ? gtmp.text : "-")}");
                }
            }
        }

        string[] otherScenes = { "heroscreen", "dogiamscreen", "phubanscreen", "bagscreen", "sumscreen", "daocuscreen", "quascreen", "updatehero", "MHoi1" };
        foreach (var sc in otherScenes)
        {
            EditorSceneManager.OpenScene($"Assets/Scenes/{sc}.unity", OpenSceneMode.Single);
            var bar = Object.FindFirstObjectByType<SharedResourceBarUI>();
            if (bar == null) { sb.AppendLine($"{sc}: no SharedResourceBarUI"); continue; }
            var so = new SerializedObject(bar);
            var s = so.FindProperty("silverText").objectReferenceValue as TextMeshProUGUI;
            var g = so.FindProperty("goldText").objectReferenceValue as TextMeshProUGUI;
            var c = so.FindProperty("combatPowerText").objectReferenceValue as TextMeshProUGUI;
            sb.AppendLine($"{sc}: silver={(s ? $"{s.rectTransform.sizeDelta} f={s.fontSize} auto={s.enableAutoSizing} wrap={s.textWrappingMode} align={s.alignment}" : "null")} | gold={(g ? $"{g.rectTransform.sizeDelta} f={g.fontSize} auto={g.enableAutoSizing} wrap={g.textWrappingMode}" : "null")} | cp={(c ? $"{c.rectTransform.sizeDelta} f={c.fontSize} auto={c.enableAutoSizing} wrap={c.textWrappingMode}" : "null")}");
        }
        return sb.ToString();
    }
}
