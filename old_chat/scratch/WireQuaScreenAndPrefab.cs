using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public static class WireQuaScreenAndPrefab
{
    public static string Go()
    {
        // 1. Update PackKNB.prefab cleanly
        const string prefabPath = "Assets/Prefabs/PackKNB.prefab";
        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
        if (prefabRoot == null) return "ERR: Could not load PackKNB.prefab";

        var cardBtn = prefabRoot.GetComponent<Button>();
        if (cardBtn == null)
        {
            cardBtn = prefabRoot.AddComponent<Button>();
        }
        cardBtn.transition = Selectable.Transition.None;

        var cardUi = prefabRoot.GetComponent<PackKnbCardUI>();
        if (cardUi == null)
        {
            cardUi = prefabRoot.AddComponent<PackKnbCardUI>();
        }

        var nameTmp = prefabRoot.transform.Find("NameUI/Text (TMP)")?.GetComponent<TextMeshProUGUI>();
        var iconImg = prefabRoot.transform.Find("KNb")?.GetComponent<Image>();
        var buyBtn = prefabRoot.transform.Find("Button")?.GetComponent<Button>();
        var priceTmp = prefabRoot.transform.Find("Button/Text (TMP)")?.GetComponent<TextMeshProUGUI>();

        if (nameTmp != null)
        {
            nameTmp.rectTransform.sizeDelta = new Vector2(276f, 56f);
            nameTmp.textWrappingMode = TextWrappingModes.NoWrap;
            nameTmp.alignment = TextAlignmentOptions.Center;
            nameTmp.enableAutoSizing = true;
            nameTmp.fontSizeMin = 28f;
            nameTmp.fontSizeMax = 46f;
        }

        if (priceTmp != null)
        {
            priceTmp.textWrappingMode = TextWrappingModes.NoWrap;
            priceTmp.alignment = TextAlignmentOptions.Center;
            priceTmp.enableAutoSizing = true;
            priceTmp.fontSizeMin = 24f;
            priceTmp.fontSizeMax = 40f;
        }

        var soCard = new SerializedObject(cardUi);
        soCard.FindProperty("titleText").objectReferenceValue = nameTmp;
        soCard.FindProperty("iconImage").objectReferenceValue = iconImg;
        soCard.FindProperty("buyButton").objectReferenceValue = buyBtn;
        soCard.FindProperty("cardButton").objectReferenceValue = cardBtn;
        soCard.FindProperty("priceText").objectReferenceValue = priceTmp;
        soCard.FindProperty("goldAmount").longValue = 60L;
        soCard.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
        PrefabUtility.UnloadPrefabContents(prefabRoot);

        // 2. Wire QuaShopUI in quascreen.unity
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/quascreen.unity", OpenSceneMode.Single);
        var safeArea = GameObject.Find("Canvas/SafeArea");
        if (safeArea == null) return "ERR: SafeArea not found in quascreen.unity";

        var vp = GameObject.Find("Canvas/SafeArea/PackScrollView/Viewport")?.GetComponent<RectTransform>();
        if (vp != null)
        {
            vp.offsetMin = Vector2.zero;
            vp.offsetMax = Vector2.zero;
            EditorUtility.SetDirty(vp);
        }

        var shopUi = safeArea.GetComponent<QuaShopUI>();
        if (shopUi == null)
        {
            shopUi = safeArea.AddComponent<QuaShopUI>();
        }

        var prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        var contentTf = GameObject.Find("Canvas/SafeArea/PackScrollView/Viewport/Content")?.transform;
        var hotSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/AssetChuan/charge_new_res__icon_hot.png");
        var sfx = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/uplv.WAV");

        var soShop = new SerializedObject(shopUi);
        soShop.FindProperty("packCardPrefab").objectReferenceValue = prefabAsset;
        soShop.FindProperty("contentRoot").objectReferenceValue = contentTf;
        soShop.FindProperty("hotBadgeSprite").objectReferenceValue = hotSprite;
        soShop.FindProperty("purchaseSound").objectReferenceValue = sfx;
        soShop.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(shopUi);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        return "OK: Wired PackKNB.prefab and quascreen.unity";
    }
}
