using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Populates quascreen (Nạp / Quà) with PackKNB cards from ShopCatalogSO.kbnPacks.
/// Clicking any pack grants its KNB gold immediately and updates PlayerDataManager + top bar.
/// </summary>
public class QuaShopUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject packCardPrefab;
    [SerializeField] private Transform contentRoot;
    [SerializeField] private Sprite hotBadgeSprite;
    [SerializeField] private AudioClip purchaseSound;

    private readonly List<GameObject> spawnedCards = new List<GameObject>();
    private CanvasGroup toastCanvasGroup;
    private RectTransform toastRect;
    private TextMeshProUGUI toastText;
    private Coroutine toastRoutine;

    private void Start()
    {
        ResolveReferences();
        NormalizeScrollLayout();
        if (purchaseSound != null && purchaseSound.loadState != AudioDataLoadState.Loaded)
        {
            purchaseSound.LoadAudioData();
        }
        PopulatePacks();
    }

    public void PopulatePacks()
    {
        ResolveReferences();
        if (contentRoot == null || packCardPrefab == null)
        {
            return;
        }

        ClearContentChildren();

        var db = GameDatabase.Instance;
        List<ShopCatalogSO.GiftPackEntry> packs = db != null && db.shopCatalog != null ? db.shopCatalog.kbnPacks : null;

        if (packs == null || packs.Count == 0)
        {
            packs = BuildFallbackPacks();
        }

        for (int i = 0; i < packs.Count; i++)
        {
            ShopCatalogSO.GiftPackEntry entry = packs[i];
            if (entry == null) continue;

            GameObject go = Instantiate(packCardPrefab, contentRoot);
            go.name = string.IsNullOrEmpty(entry.packId) ? $"PackKNB_{entry.goldAmount}" : entry.packId;
            go.transform.localScale = Vector3.one;

            EnsureHotBadge(go.transform);

            var card = go.GetComponent<PackKnbCardUI>();
            if (card == null)
            {
                card = go.AddComponent<PackKnbCardUI>();
            }

            // Keep PackKNB's framed ingot art when catalog icon is a narrow text strip (e.g. 80x27)
            Sprite iconOverride = IsSquareArtIcon(entry.icon) ? entry.icon : null;
            card.Bind(entry.packTitle, entry.goldAmount, entry.priceLabel, entry.isHot, HandlePackPurchased, iconOverride);
            spawnedCards.Add(go);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(contentRoot as RectTransform);
    }

    private void ResolveReferences()
    {
        if (contentRoot == null)
        {
            Transform t = transform.Find("PackScrollView/Viewport/Content");
            if (t == null) t = GameObject.Find("Canvas/SafeArea/PackScrollView/Viewport/Content")?.transform;
            contentRoot = t;
        }
    }

    private void NormalizeScrollLayout()
    {
        Transform scrollTf = contentRoot != null && contentRoot.parent != null ? contentRoot.parent.parent : null;
        if (scrollTf == null)
        {
            return;
        }

        if (contentRoot.parent is RectTransform viewportRt)
        {
            viewportRt.offsetMin = Vector2.zero;
            viewportRt.offsetMax = Vector2.zero;
        }

        var grid = contentRoot.GetComponent<GridLayoutGroup>();
        if (grid != null)
        {
            grid.cellSize = new Vector2(485f, 540f);
            grid.spacing = new Vector2(40f, 35f);
            grid.padding = new RectOffset(35, 35, 20, 30);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.UpperCenter;
        }

        var sr = scrollTf.GetComponent<ScrollRect>();
        if (sr != null)
        {
            sr.vertical = true;
            sr.horizontal = false;
        }
    }

    private void ClearContentChildren()
    {
        spawnedCards.Clear();
        if (contentRoot == null) return;

        for (int i = contentRoot.childCount - 1; i >= 0; i--)
        {
            var child = contentRoot.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }
    }

    private void EnsureHotBadge(Transform cardRoot)
    {
        if (hotBadgeSprite == null || cardRoot.Find("HotBadge") != null)
        {
            return;
        }

        var badgeGo = new GameObject("HotBadge", typeof(RectTransform), typeof(Image));
        badgeGo.layer = cardRoot.gameObject.layer;
        var rt = badgeGo.GetComponent<RectTransform>();
        rt.SetParent(cardRoot, false);
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        // khungpackknb is square (485x485) centered in a 485x540 cell, so its top border starts ~28px below cell top.
        rt.anchoredPosition = new Vector2(-14f, -46f);
        rt.sizeDelta = new Vector2(118f, 48f);

        var img = badgeGo.GetComponent<Image>();
        img.sprite = hotBadgeSprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
        badgeGo.SetActive(false);
    }

    private void HandlePackPurchased(PackKnbCardUI card, long goldGranted)
    {
        if (goldGranted <= 0)
        {
            return;
        }

        var mgr = PlayerDataManager.EnsureInstance();
        mgr?.AddGold(goldGranted);

        card?.PlayPurchaseBounce();

        if (AudioManager.Instance != null && purchaseSound != null)
        {
            AudioManager.Instance.PlaySFX(purchaseSound, 0.55f);
        }

        ShowToast($"+{goldGranted.ToString("N0", CultureInfo.InvariantCulture).Replace(',', '.')} KNB");
    }

    private void ShowToast(string message)
    {
        EnsureToastVisual();
        if (toastCanvasGroup == null || toastText == null)
        {
            return;
        }

        toastText.text = message;
        if (toastRoutine != null)
        {
            StopCoroutine(toastRoutine);
        }
        toastRoutine = StartCoroutine(ToastRoutine());
    }

    private void EnsureToastVisual()
    {
        if (toastCanvasGroup != null)
        {
            return;
        }

        Canvas canvas = GetComponentInParent<Canvas>();
        Transform host = canvas != null ? canvas.transform : transform;

        var go = new GameObject("KnbPurchaseToast", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        go.layer = host.gameObject.layer;
        toastRect = go.GetComponent<RectTransform>();
        toastRect.SetParent(host, false);
        toastRect.anchorMin = new Vector2(0.5f, 0.5f);
        toastRect.anchorMax = new Vector2(0.5f, 0.5f);
        toastRect.pivot = new Vector2(0.5f, 0.5f);
        toastRect.anchoredPosition = new Vector2(0f, 645f);
        toastRect.sizeDelta = new Vector2(360f, 76f);

        var bg = go.GetComponent<Image>();
        bg.color = new Color(0.08f, 0.05f, 0.04f, 0.92f);
        bg.raycastTarget = false;

        toastCanvasGroup = go.GetComponent<CanvasGroup>();
        toastCanvasGroup.alpha = 0f;
        toastCanvasGroup.blocksRaycasts = false;
        toastCanvasGroup.interactable = false;

        var txtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(Shadow));
        txtGo.layer = go.layer;
        var txtRt = txtGo.GetComponent<RectTransform>();
        txtRt.SetParent(toastRect, false);
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = new Vector2(16f, 8f);
        txtRt.offsetMax = new Vector2(-16f, -8f);

        toastText = txtGo.GetComponent<TextMeshProUGUI>();
        toastText.alignment = TextAlignmentOptions.Center;
        toastText.fontSize = 36f;
        toastText.fontStyle = FontStyles.Bold;
        toastText.color = new Color(1f, 0.88f, 0.35f, 1f);
        toastText.textWrappingMode = TextWrappingModes.NoWrap;
        toastText.raycastTarget = false;
        var shadow = txtGo.GetComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
        shadow.effectDistance = new Vector2(2f, -3f);
        go.SetActive(false);
    }

    private IEnumerator ToastRoutine()
    {
        toastCanvasGroup.gameObject.SetActive(true);
        toastCanvasGroup.transform.SetAsLastSibling();

        Vector2 startPos = new Vector2(0f, 625f);
        Vector2 endPos = new Vector2(0f, 665f);

        toastCanvasGroup.alpha = 1f;
        float elapsed = 0f;
        while (elapsed < 0.14f)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / 0.14f);
            float scale = Mathf.Lerp(0.88f, 1f, t);
            toastRect.localScale = new Vector3(scale, scale, 1f);
            toastRect.anchoredPosition = Vector2.Lerp(startPos, endPos, t * 0.45f);
            yield return null;
        }

        toastRect.localScale = Vector3.one;
        yield return new WaitForSecondsRealtime(0.8f);

        elapsed = 0f;
        while (elapsed < 0.3f)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / 0.3f);
            toastCanvasGroup.alpha = 1f - t;
            toastRect.anchoredPosition = Vector2.Lerp(startPos, endPos, 0.45f + t * 0.55f);
            yield return null;
        }

        toastCanvasGroup.alpha = 0f;
        toastCanvasGroup.gameObject.SetActive(false);
        toastRoutine = null;
    }

    private static bool IsSquareArtIcon(Sprite sprite)
    {
        if (sprite == null) return false;
        Rect r = sprite.rect;
        return r.height > 0f && (r.width / r.height) < 1.8f && r.height >= 40f;
    }

    private static List<ShopCatalogSO.GiftPackEntry> BuildFallbackPacks()
    {
        return new List<ShopCatalogSO.GiftPackEntry>
        {
            new ShopCatalogSO.GiftPackEntry { packId = "pack_60", packTitle = "60 KNB", goldAmount = 60, priceLabel = "22.000đ" },
            new ShopCatalogSO.GiftPackEntry { packId = "pack_300", packTitle = "300 KNB", goldAmount = 300, priceLabel = "109.000đ" },
            new ShopCatalogSO.GiftPackEntry { packId = "pack_680", packTitle = "680 KNB", goldAmount = 680, priceLabel = "249.000đ", isHot = true },
            new ShopCatalogSO.GiftPackEntry { packId = "pack_1280", packTitle = "1280 KNB", goldAmount = 1280, priceLabel = "449.000đ" },
            new ShopCatalogSO.GiftPackEntry { packId = "pack_2880", packTitle = "2880 KNB", goldAmount = 2880, priceLabel = "999.000đ" },
            new ShopCatalogSO.GiftPackEntry { packId = "pack_5480", packTitle = "5480 KNB", goldAmount = 5480, priceLabel = "1.799.000đ" },
            new ShopCatalogSO.GiftPackEntry { packId = "pack_6480", packTitle = "6480 KNB", goldAmount = 6480, priceLabel = "2.199.000đ", isHot = true },
        };
    }
}
