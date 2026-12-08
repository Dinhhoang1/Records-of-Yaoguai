using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Populates daocuscreen (Đạo Cụ) using ShopItem.prefab from ShopCatalogSO.itemOffers.
/// Supports tiered KNB pricing, updates PlayerData inventory, and displays feedback toasts.
/// </summary>
public class DaoCuShopUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject shopItemPrefab;
    [SerializeField] private Transform contentRoot;
    [SerializeField] private AudioClip purchaseSound;

    private readonly List<ShopItemCardUI> spawnedCards = new List<ShopItemCardUI>();
    private CanvasGroup toastCanvasGroup;
    private RectTransform toastRect;
    private TextMeshProUGUI toastText;
    private Coroutine toastRoutine;

    private void OnEnable()
    {
        PlayerDataManager.OnDataChanged += RefreshOffers;
    }

    private void OnDisable()
    {
        PlayerDataManager.OnDataChanged -= RefreshOffers;
    }

    private void Start()
    {
        ResolveReferences();
        NormalizeScrollLayout();
        if (purchaseSound != null && purchaseSound.loadState != AudioDataLoadState.Loaded)
        {
            purchaseSound.LoadAudioData();
        }
        RefreshOffers();
    }

    public void RefreshOffers()
    {
        ResolveReferences();
        if (contentRoot == null || shopItemPrefab == null)
        {
            return;
        }

        var db = GameDatabase.Instance;
        var mgr = PlayerDataManager.EnsureInstance();
        long playerGold = mgr != null && mgr.Data != null ? mgr.Data.gold : 0L;

        Sprite frameSprite = db != null && db.rarityConfig != null
            ? db.rarityConfig.GetConfig(HeroRarity.R)?.itemFrameSprite
            : null;

        List<ShopCatalogSO.ShopOfferEntry> offers = db != null && db.shopCatalog != null
            ? db.shopCatalog.itemOffers
            : null;

        if (offers == null || offers.Count == 0)
        {
            ClearContentChildren();
            return;
        }

        // Reuse existing row instances in-place when offer count matches to avoid Destroy/Instantiate hitches on click
        if (spawnedCards.Count == offers.Count)
        {
            bool allValid = true;
            for (int i = 0; i < spawnedCards.Count; i++)
            {
                if (spawnedCards[i] == null) { allValid = false; break; }
            }

            if (allValid)
            {
                for (int i = 0; i < offers.Count; i++)
                {
                    var offer = offers[i];
                    ItemDataSO meta = db != null ? db.GetItem(offer.itemId) : null;
                    int boughtCount = mgr != null ? mgr.GetShopPurchaseCount(offer.offerId) : 0;
                    spawnedCards[i].Bind(offer, meta, boughtCount, playerGold, frameSprite, HandleBuyClicked);
                }
                return;
            }
        }

        ClearContentChildren();

        for (int i = 0; i < offers.Count; i++)
        {
            ShopCatalogSO.ShopOfferEntry offer = offers[i];
            if (offer == null || string.IsNullOrEmpty(offer.itemId))
            {
                continue;
            }

            GameObject go = Instantiate(shopItemPrefab, contentRoot, false);
            go.name = string.IsNullOrEmpty(offer.offerId) ? $"ShopItem_{offer.itemId}" : offer.offerId;
            go.SetActive(true);

            var card = go.GetComponent<ShopItemCardUI>();
            if (card == null)
            {
                card = go.AddComponent<ShopItemCardUI>();
            }

            ItemDataSO meta = db != null ? db.GetItem(offer.itemId) : null;
            int boughtCount = mgr != null ? mgr.GetShopPurchaseCount(offer.offerId) : 0;
            card.Bind(offer, meta, boughtCount, playerGold, frameSprite, HandleBuyClicked);

            spawnedCards.Add(card);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(contentRoot as RectTransform);
    }

    private void ResolveReferences()
    {
        if (contentRoot == null)
        {
            Transform t = transform.Find("Scroll View/Viewport/Content");
            if (t == null) t = GameObject.Find("Canvas/SafeArea/Scroll View/Viewport/Content")?.transform;
            contentRoot = t;
        }
    }

    private void NormalizeScrollLayout()
    {
        if (contentRoot == null)
        {
            return;
        }

        if (contentRoot.parent is RectTransform viewportRt)
        {
            viewportRt.offsetMin = Vector2.zero;
            viewportRt.offsetMax = Vector2.zero;
        }

        var vlg = contentRoot.GetComponent<VerticalLayoutGroup>();
        if (vlg != null)
        {
            vlg.padding = new RectOffset(28, 28, 20, 24);
            vlg.spacing = 20f;
            vlg.childControlWidth = true;
            vlg.childForceExpandWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandHeight = false;
            vlg.childAlignment = TextAnchor.UpperCenter;
        }
    }

    private void ClearContentChildren()
    {
        spawnedCards.Clear();
        if (contentRoot == null) return;

        for (int i = contentRoot.childCount - 1; i >= 0; i--)
        {
            GameObject child = contentRoot.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }
    }

    private void HandleBuyClicked(ShopItemCardUI card, ShopCatalogSO.ShopOfferEntry offer)
    {
        var mgr = PlayerDataManager.EnsureInstance();
        if (mgr == null || offer == null)
        {
            return;
        }

        if (mgr.TryBuyShopOffer(offer, out long paidPrice, out string failReason))
        {
            card?.PlayPurchaseBounce();

            if (AudioManager.Instance != null && purchaseSound != null)
            {
                AudioManager.Instance.PlaySFX(purchaseSound, 0.55f);
            }

            string itemName = string.IsNullOrEmpty(offer.displayName) ? offer.itemId : offer.displayName;
            ShowToast($"Đã mua {itemName} (-{paidPrice} KNB)", isError: false);
        }
        else
        {
            ShowToast(string.IsNullOrEmpty(failReason) ? "Không thể mua vật phẩm." : failReason, isError: true);
        }
    }

    private void ShowToast(string message, bool isError)
    {
        EnsureToastVisual();
        if (toastCanvasGroup == null || toastText == null)
        {
            return;
        }

        toastText.text = message;
        toastText.color = isError
            ? new Color(1f, 0.45f, 0.42f, 1f)
            : new Color(1f, 0.90f, 0.36f, 1f);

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

        var go = new GameObject("DaoCuPurchaseToast", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        go.layer = host.gameObject.layer;
        toastRect = go.GetComponent<RectTransform>();
        toastRect.SetParent(host, false);
        toastRect.anchorMin = new Vector2(0.5f, 0.5f);
        toastRect.anchorMax = new Vector2(0.5f, 0.5f);
        toastRect.pivot = new Vector2(0.5f, 0.5f);
        toastRect.anchoredPosition = new Vector2(0f, -180f);
        toastRect.sizeDelta = new Vector2(560f, 76f);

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
        txtRt.offsetMin = new Vector2(20f, 8f);
        txtRt.offsetMax = new Vector2(-20f, -8f);

        toastText = txtGo.GetComponent<TextMeshProUGUI>();
        toastText.alignment = TextAlignmentOptions.Center;
        toastText.fontSize = 32f;
        toastText.enableAutoSizing = true;
        toastText.fontSizeMin = 20f;
        toastText.fontSizeMax = 32f;
        toastText.fontStyle = FontStyles.Bold;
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

        Vector2 startPos = new Vector2(0f, -200f);
        Vector2 endPos = new Vector2(0f, -155f);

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
        yield return new WaitForSecondsRealtime(0.85f);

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
}
