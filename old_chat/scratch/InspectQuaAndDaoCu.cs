using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Text;

public static class InspectQuaAndDaoCu
{
    public static string Go()
    {
        var sb = new StringBuilder();
        EditorSceneManager.OpenScene("Assets/Scenes/quascreen.unity", OpenSceneMode.Single);
        var psv = GameObject.Find("Canvas/SafeArea/PackScrollView");
        var psvImg = psv.GetComponent<Image>();
        sb.AppendLine($"PackScrollView imgColor={psvImg.color}, sprite={(psvImg.sprite ? psvImg.sprite.name : "null")}");
        for (int i = 0; i < psv.transform.childCount; i++)
        {
            var c = psv.transform.GetChild(i) as RectTransform;
            sb.AppendLine($"  psvChild[{i}] {c.name}: active={c.gameObject.activeSelf}, pos={c.anchoredPosition}, size={c.sizeDelta}, min={c.anchorMin}, max={c.anchorMax}");
        }

        // Check PackKNB prefab TMP font asset & Text settings
        var content = GameObject.Find("Canvas/SafeArea/PackScrollView/Viewport/Content");
        if (content.transform.childCount > 0)
        {
            var pack = content.transform.GetChild(0);
            var n = pack.Find("NameUI/Text (TMP)").GetComponent<TextMeshProUGUI>();
            var b = pack.Find("Button/Text (TMP)").GetComponent<TextMeshProUGUI>();
            sb.AppendLine($"NameTMP: text={n.text}, font={n.font?.name}, auto={n.enableAutoSizing}, wrap={n.textWrappingMode}, size={(n.transform as RectTransform).sizeDelta}");
            sb.AppendLine($"BtnTMP: text={b.text}, font={b.font?.name}, auto={b.enableAutoSizing}, wrap={b.textWrappingMode}, size={(b.transform as RectTransform).sizeDelta}");
        }

        // Also check daocuscreen to compare shop layout
        EditorSceneManager.OpenScene("Assets/Scenes/daocuscreen.unity", OpenSceneMode.Single);
        var sa = GameObject.Find("Canvas/SafeArea");
        sb.AppendLine("=== daocuscreen SafeArea children ===");
        for (int i = 0; i < sa.transform.childCount; i++)
        {
            var c = sa.transform.GetChild(i) as RectTransform;
            sb.AppendLine($"  [{i}] {c.name}: active={c.gameObject.activeSelf}, pos={c.anchoredPosition}, size={c.sizeDelta}, offsetMin={c.offsetMin}, offsetMax={c.offsetMax}");
        }
        return sb.ToString();
    }
}
