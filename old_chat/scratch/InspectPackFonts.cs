using UnityEditor;
using UnityEngine;
using TMPro;
using System.Text;

public static class InspectPackFonts
{
    public static string Go()
    {
        var sb = new StringBuilder();
        var go = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PackKNB.prefab");
        foreach (var tmp in go.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            sb.AppendLine($"{tmp.transform.parent.name}/{tmp.name}: color={tmp.color}, mat={tmp.fontSharedMaterial?.name}, outlineWidth={tmp.outlineWidth}, outlineColor={tmp.outlineColor}, components={tmp.GetComponents<Component>().Length}");
            foreach (var c in tmp.GetComponents<Component>())
            {
                sb.AppendLine($"   comp: {c.GetType().Name}");
            }
        }
        return sb.ToString();
    }
}
