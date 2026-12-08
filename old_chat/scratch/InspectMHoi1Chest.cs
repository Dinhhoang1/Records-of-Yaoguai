using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Text;

public static class InspectMHoi1Chest
{
    public static string Go()
    {
        var sb = new StringBuilder();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MHoi1.unity", OpenSceneMode.Single);
        foreach (var root in scene.GetRootGameObjects())
        {
            var ui = root.GetComponentInChildren<StageChestUI>(true);
            if (ui != null)
            {
                sb.AppendLine($"Found StageChestUI on: {GetPath(ui.transform)}");
                var so = new SerializedObject(ui);
                sb.AppendLine($"  chestRewardPopup: {so.FindProperty("chestRewardPopup").objectReferenceValue?.name}");
                sb.AppendLine($"  popupBoxTransform: {so.FindProperty("popupBoxTransform").objectReferenceValue?.name}");
                sb.AppendLine($"  openChestArtImage: {so.FindProperty("openChestArtImage").objectReferenceValue?.name}");
                sb.AppendLine($"  closePopupButton: {so.FindProperty("closePopupButton").objectReferenceValue?.name}");
                sb.AppendLine($"  popupTitleText: {so.FindProperty("popupTitleText").objectReferenceValue?.name}");
                sb.AppendLine($"  rewardGrid: {so.FindProperty("rewardGrid").objectReferenceValue?.name}");
                var chestArr = so.FindProperty("chestButtons");
                sb.AppendLine($"  chestButtons.size: {chestArr.arraySize}");
                for (int i = 0; i < chestArr.arraySize; i++)
                {
                    var b = chestArr.GetArrayElementAtIndex(i).objectReferenceValue as Button;
                    sb.AppendLine($"    [{i}] {(b != null ? b.name : "NULL")} children={(b != null ? b.transform.childCount : 0)}");
                    if (b != null)
                        for (int c = 0; c < b.transform.childCount; c++)
                            sb.AppendLine($"      - {b.transform.GetChild(c).name}");
                }
                var popup = so.FindProperty("chestRewardPopup").objectReferenceValue as GameObject;
                if (popup != null)
                {
                    sb.AppendLine("  Popup hierarchy:");
                    Dump(popup.transform, "    ", sb);
                }
            }
        }
        return sb.ToString();
    }

    static string GetPath(Transform t)
    {
        string p = t.name;
        while (t.parent != null) { t = t.parent; p = t.name + "/" + p; }
        return p;
    }

    static void Dump(Transform t, string indent, StringBuilder sb)
    {
        var comps = t.GetComponents<Component>();
        var cnames = new StringBuilder();
        foreach (var c in comps) if (c != null) cnames.Append(c.GetType().Name + ",");
        var rt = t as RectTransform;
        string size = rt != null ? $"size={rt.rect.size} anchor=({rt.anchorMin}-{rt.anchorMax}) pos={rt.anchoredPosition}" : "";
        sb.AppendLine($"{indent}{t.name} (active={t.gameObject.activeSelf}) [{cnames}] {size}");
        if (t.GetComponent<TextMeshProUGUI>() is var tmp && tmp != null)
            sb.AppendLine($"{indent}  TMP text='{tmp.text}' font={tmp.font?.name} size={tmp.fontSize}");
        for (int i = 0; i < t.childCount; i++) Dump(t.GetChild(i), indent + "  ", sb);
    }
}
