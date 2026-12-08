using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Text;

public static class InspectQuaDetails
{
    public static string Go()
    {
        var sb = new StringBuilder();
        EditorSceneManager.OpenScene("Assets/Scenes/quascreen.unity", OpenSceneMode.Single);
        var packScroll = GameObject.Find("Canvas/SafeArea/PackScrollView");
        var sr = packScroll.GetComponent<ScrollRect>();
        sb.AppendLine($"PackScrollView: active={packScroll.activeSelf}, vertical={sr.vertical}, horizontal={sr.horizontal}, content={sr.content?.name}, viewport={sr.viewport?.name}");
        var bg1 = GameObject.Find("Canvas/SafeArea/bg (1)");
        if (bg1 != null)
        {
            var img = bg1.GetComponent<Image>();
            sb.AppendLine($"bg (1): pos={(bg1.transform as RectTransform).anchoredPosition}, size={(bg1.transform as RectTransform).sizeDelta}, sprite={(img && img.sprite ? img.sprite.name : "none")}, color={img?.color}");
        }
        var content = sr.content;
        sb.AppendLine($"Content children ({content.childCount}):");
        foreach (Transform ch in content)
        {
            sb.AppendLine($"  {ch.name} (active={ch.gameObject.activeSelf})");
            foreach (Transform c2 in ch)
            {
                var img2 = c2.GetComponent<Image>();
                var tmp2 = c2.GetComponent<TextMeshProUGUI>();
                var btn2 = c2.GetComponent<Button>();
                sb.AppendLine($"    {c2.name}: pos={(c2 as RectTransform).anchoredPosition}, size={(c2 as RectTransform).sizeDelta}, sprite={(img2 && img2.sprite ? img2.sprite.name : "none")}, btn={(btn2 != null)}, tmp={(tmp2 ? tmp2.text : "-")}");
                foreach (Transform c3 in c2)
                {
                    var tmp3 = c3.GetComponent<TextMeshProUGUI>();
                    sb.AppendLine($"      {c3.name}: tmp={(tmp3 ? tmp3.text : "-")}, fontSize={(tmp3 ? tmp3.fontSize.ToString() : "-")}, color={(tmp3 ? tmp3.color.ToString() : "-")}");
                }
            }
        }
        var csf = content.GetComponent<ContentSizeFitter>();
        if (csf != null) sb.AppendLine($"CSF: h={csf.horizontalFit}, v={csf.verticalFit}");
        return sb.ToString();
    }
}
