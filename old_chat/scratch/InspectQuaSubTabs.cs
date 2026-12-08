using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using System.Text;

public static class InspectQuaSubTabs
{
    public static string Go()
    {
        var sb = new StringBuilder();
        foreach (var s in new[] { "sumscreen", "quascreen" })
        {
            EditorSceneManager.OpenScene($"Assets/Scenes/{s}.unity", OpenSceneMode.Single);
            var shop = GameObject.Find("Canvas/SafeArea/shop");
            sb.AppendLine($"=== {s} shop ===");
            if (shop != null)
            {
                foreach (Transform c in shop.transform)
                {
                    var img = c.GetComponent<Image>();
                    var rt = c as RectTransform;
                    sb.AppendLine($"  {c.name}: pos={rt.anchoredPosition}, size={rt.sizeDelta}, sprite={(img && img.sprite ? img.sprite.name : "none")}");
                }
            }
            var sv = GameObject.Find("Canvas/SafeArea/PackScrollView") ?? GameObject.Find("Canvas/SafeArea/Scroll View");
            if (sv != null)
            {
                var rt = sv.transform as RectTransform;
                sb.AppendLine($"  ScrollView({sv.name}): min={rt.anchorMin}, max={rt.anchorMax}, offsetMin={rt.offsetMin}, offsetMax={rt.offsetMax}");
            }
        }
        return sb.ToString();
    }
}
