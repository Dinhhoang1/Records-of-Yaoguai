using UnityEditor;
using UnityEngine;
using TMPro;

public static class UpdatePackPriceColor
{
    public static string Go()
    {
        const string prefabPath = "Assets/Prefabs/PackKNB.prefab";
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        if (root == null) return "ERR: Could not load PackKNB.prefab";

        var priceTmp = root.transform.Find("Button/Text (TMP)")?.GetComponent<TextMeshProUGUI>();
        if (priceTmp == null)
        {
            PrefabUtility.UnloadPrefabContents(root);
            return "ERR: Button/Text (TMP) not found";
        }

        // Bright warm ivory-white pairs cleanly with the existing dark TMP outline on the golden button
        priceTmp.color = new Color(1f, 0.97f, 0.86f, 1f);
        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        PrefabUtility.UnloadPrefabContents(root);
        return "OK: Updated PackKNB Button/Text (TMP) color";
    }
}
