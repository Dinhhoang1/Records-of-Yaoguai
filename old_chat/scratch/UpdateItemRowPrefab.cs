using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class UpdateItemRowPrefab
{
    public static string Go()
    {
        string prefabPath = "Assets/Prefabs/ItemRow.prefab";
        var frameSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/AssetChuan/khungqua.png");
        if (frameSprite == null) return "ERR: Assets/AssetChuan/khungqua.png not found";

        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        if (root == null) return "ERR: Failed to load ItemRow.prefab";

        try
        {
            var slotImg = root.transform.Find("ItemSlot")?.GetComponent<Image>();
            if (slotImg != null)
            {
                slotImg.sprite = frameSprite;
                slotImg.color = Color.white;
            }
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        AssetDatabase.SaveAssets();
        return "OK: Updated ItemRow.prefab ItemSlot sprite to khungqua.png";
    }
}
