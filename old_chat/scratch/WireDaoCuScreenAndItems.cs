using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class WireDaoCuScreenAndItems
{
    public static string Go()
    {
        // 1. Ensure sprites are imported cleanly
        Sprite longChauSprite = EnsureSpriteImport("Assets/AssetChuan/longchau.png");
        Sprite honDangSprite = EnsureSpriteImport("Assets/AssetChuan/hondang.png");
        var ticketItem = AssetDatabase.LoadAssetAtPath<ItemDataSO>("Assets/Resources/Data/Items/item_summon_ticket.asset");
        Sprite ticketSprite = ticketItem != null ? ticketItem.icon : AssetDatabase.LoadAssetAtPath<Sprite>("Assets/AssetChuan/chieuhonphien.png");
        if (longChauSprite == null || honDangSprite == null)
        {
            return "ERR: Could not import longchau.png or hondang.png sprites";
        }

        // 2. Create/update ItemDataSO assets
        var longChauItem = CreateOrUpdateItem(
            "Assets/Resources/Data/Items/item_long_chau.asset",
            "item_long_chau",
            "Long Châu",
            ItemCategory.Consumable,
            HeroRarity.SR,
            longChauSprite,
            "Dùng để hồi ngay 25 Thể lực.",
            staminaRestore: 25,
            activityRestore: 0);

        var honDangItem = CreateOrUpdateItem(
            "Assets/Resources/Data/Items/item_hon_dang.asset",
            "item_hon_dang",
            "Hồn Đăng",
            ItemCategory.Consumable,
            HeroRarity.SR,
            honDangSprite,
            "Dùng để khôi phục ngay 10 Pháp lực.",
            staminaRestore: 0,
            activityRestore: 10);

        // 3. Register items in GameDatabase.asset
        var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/Resources/Data/GameDatabase.asset");
        if (db == null) return "ERR: GameDatabase.asset not found";
        if (db.items == null) db.items = new List<ItemDataSO>();
        if (!db.items.Contains(longChauItem)) db.items.Add(longChauItem);
        if (!db.items.Contains(honDangItem)) db.items.Add(honDangItem);
        db.BuildLookup();
        EditorUtility.SetDirty(db);

        // 4. Update ShopCatalog.asset itemOffers (keeping kbnPacks intact)
        var catalog = AssetDatabase.LoadAssetAtPath<ShopCatalogSO>("Assets/Resources/Data/ShopCatalog.asset");
        if (catalog == null) return "ERR: ShopCatalog.asset not found";
        catalog.itemOffers = new List<ShopCatalogSO.ShopOfferEntry>
        {
            new ShopCatalogSO.ShopOfferEntry
            {
                offerId = "shop_ticket",
                itemId = "item_summon_ticket",
                displayName = "Chiêu Yêu Phiên",
                grantQuantity = 1,
                currency = ShopCurrencyType.Gold,
                price = 200L,
                dailyLimit = 0,
                overrideIcon = ticketSprite
            },
            new ShopCatalogSO.ShopOfferEntry
            {
                offerId = "shop_long_chau",
                itemId = "item_long_chau",
                displayName = "Long Châu",
                grantQuantity = 1,
                currency = ShopCurrencyType.Gold,
                price = 25L,
                tier1Limit = 5,
                tier1Price = 25L,
                tier2Price = 50L,
                dailyLimit = 0,
                overrideIcon = longChauSprite
            },
            new ShopCatalogSO.ShopOfferEntry
            {
                offerId = "shop_hon_dang",
                itemId = "item_hon_dang",
                displayName = "Hồn Đăng",
                grantQuantity = 1,
                currency = ShopCurrencyType.Gold,
                price = 25L,
                tier1Limit = 5,
                tier1Price = 25L,
                tier2Price = 50L,
                dailyLimit = 0,
                overrideIcon = honDangSprite
            }
        };
        EditorUtility.SetDirty(catalog);

        // 5. Update ShopItem.prefab cleanly
        const string prefabPath = "Assets/Prefabs/ShopItem.prefab";
        var prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
        if (prefabRoot == null) return "ERR: Could not load ShopItem.prefab";

        var cardUi = prefabRoot.GetComponent<ShopItemCardUI>();
        if (cardUi == null) cardUi = prefabRoot.AddComponent<ShopItemCardUI>();

        var slotTf = prefabRoot.transform.Find("ItemIcon");
        if (slotTf != null)
        {
            Transform inner = slotTf.Find("Icon");
            if (inner == null)
            {
                var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconGo.layer = slotTf.gameObject.layer;
                var rt = iconGo.GetComponent<RectTransform>();
                rt.SetParent(slotTf, false);
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(16f, 16f);
                rt.offsetMax = new Vector2(-16f, -16f);
                inner = rt;
            }
        }

        PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
        PrefabUtility.UnloadPrefabContents(prefabRoot);

        // 6. Wire DaoCuShopUI in daocuscreen.unity
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/daocuscreen.unity", OpenSceneMode.Single);
        var safeArea = GameObject.Find("Canvas/SafeArea");
        if (safeArea == null) return "ERR: SafeArea not found in daocuscreen.unity";

        var vp = GameObject.Find("Canvas/SafeArea/Scroll View/Viewport")?.GetComponent<RectTransform>();
        if (vp != null)
        {
            vp.offsetMin = Vector2.zero;
            vp.offsetMax = Vector2.zero;
            EditorUtility.SetDirty(vp);
        }

        var daoCuUi = safeArea.GetComponent<DaoCuShopUI>();
        if (daoCuUi == null) daoCuUi = safeArea.AddComponent<DaoCuShopUI>();

        var prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        var contentTf = GameObject.Find("Canvas/SafeArea/Scroll View/Viewport/Content")?.transform;
        var sfx = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/uplv.WAV");

        var so = new SerializedObject(daoCuUi);
        so.FindProperty("shopItemPrefab").objectReferenceValue = prefabAsset;
        so.FindProperty("contentRoot").objectReferenceValue = contentTf;
        so.FindProperty("purchaseSound").objectReferenceValue = sfx;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(daoCuUi);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        return "OK: Wired items, ShopCatalog, ShopItem.prefab, and daocuscreen.unity";
    }

    private static Sprite EnsureSpriteImport(string assetPath)
    {
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
        var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            bool dirty = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                dirty = true;
            }
            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                dirty = true;
            }
            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                dirty = true;
            }
            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                dirty = true;
            }
            if (dirty) importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static ItemDataSO CreateOrUpdateItem(
        string assetPath,
        string itemId,
        string itemName,
        ItemCategory category,
        HeroRarity rarity,
        Sprite icon,
        string description,
        int staminaRestore,
        int activityRestore)
    {
        var item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(assetPath);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemDataSO>();
            AssetDatabase.CreateAsset(item, assetPath);
        }

        item.itemId = itemId;
        item.itemName = itemName;
        item.category = category;
        item.rarity = rarity;
        item.icon = icon;
        item.maxStack = 9999;
        item.description = description;
        item.staminaRestore = staminaRestore;
        item.activityRestore = activityRestore;
        EditorUtility.SetDirty(item);
        return item;
    }
}
