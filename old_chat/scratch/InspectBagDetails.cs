using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Text;

public static class InspectBagDetails
{
    public static string Go()
    {
        var sb = new StringBuilder();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/ItemRow.prefab");
        sb.AppendLine("=== ItemRow.prefab details ===");
        Dump(prefab.transform, sb);

        var scene = EditorSceneManager.OpenScene("Assets/Scenes/bagscreen.unity", OpenSceneMode.Single);
        var bagPanel = GameObject.Find("Canvas/SafeArea/BagPanel");
        var content = bagPanel.transform.Find("item Scroll View/Viewport/Content");
        var vlg = content.GetComponent<VerticalLayoutGroup>();
        var csf = content.GetComponent<ContentSizeFitter>();
        sb.AppendLine($"=== Content VLG: padding={vlg.padding} spacing={vlg.spacing} childCtrlW={vlg.childControlWidth} H={vlg.childControlHeight} forceW={vlg.childForceExpandWidth} H={vlg.childForceExpandHeight} CSF=({csf.horizontalFit},{csf.verticalFit})");
        var topTabs = bagPanel.transform.Find("TopTabs");
        for (int i = 0; i < topTabs.childCount; i++)
        {
            var c = topTabs.GetChild(i);
            sb.AppendLine($"  Tab[{i}]={c.name} text='{c.GetComponentInChildren<TextMeshProUGUI>()?.text}'");
        }
        return sb.ToString();
    }

    static void Dump(Transform t, StringBuilder sb)
    {
        var rt = t as RectTransform;
        sb.AppendLine($"  {t.name}: pivot={rt.pivot} anchorMin={rt.anchorMin} anchorMax={rt.anchorMax} offsetMin={rt.offsetMin} offsetMax={rt.offsetMax} sizeDelta={rt.sizeDelta}");
        if (t.GetComponent<TextMeshProUGUI>() is var tmp && tmp != null)
            sb.AppendLine($"    TMP alignment={tmp.alignment} wrap={tmp.textWrappingMode} color={tmp.color} fontSize={tmp.fontSize}");
        for (int i = 0; i < t.childCount; i++) Dump(t.GetChild(i), sb);
    }
}
