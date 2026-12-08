using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// View/interaction controller for a single ShopItem row in daocuscreen.
/// Binds ShopOfferEntry + ItemDataSO metadata, renders current tiered price, and triggers purchases.
/// </summary>
public class ShopItemCardUI : MonoBehaviour
{
    [Header("Row UI")]
    [SerializeField] private Image frameImage;
    [SerializeField] private Image itemIconImage;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI descText;
    [SerializeField] private Image priceIconImage;
    [SerializeField] private TextMeshProUGUI priceText;
    [SerializeField] private Button buyButton;
    [SerializeField] private TextMeshProUGUI buyButtonText;

    private ShopCatalogSO.ShopOfferEntry boundOffer;
    private Action<ShopItemCardUI, ShopCatalogSO.ShopOfferEntry> onBuyClicked;
    private Coroutine punchRoutine;

    private void Awake()
    {
        ResolveReferences();
        ConfigureLayout();
        WireButton();
    }

    public void Bind(
        ShopCatalogSO.ShopOfferEntry offer,
        ItemDataSO itemMeta,
        int purchasedCount,
        long playerGold,
        Sprite frameSprite,
        Action<ShopItemCardUI, ShopCatalogSO.ShopOfferEntry> onBuy)
    {
        ResolveReferences();
        ConfigureLayout();
        WireButton();

        boundOffer = offer;
        onBuyClicked = onBuy;

        if (frameImage != null && frameSprite != null)
        {
            frameImage.sprite = frameSprite;
            frameImage.color = Color.white;
        }

        if (itemIconImage != null)
        {
            Sprite icon = offer != null && offer.overrideIcon != null
                ? offer.overrideIcon
                : (itemMeta != null ? itemMeta.icon : null);
            itemIconImage.sprite = icon;
            itemIconImage.color = icon != null ? Color.white : new Color(1f, 1f, 1f, 0.25f);
            itemIconImage.preserveAspect = true;
        }

        if (nameText != null)
        {
            string title = offer != null && !string.IsNullOrEmpty(offer.displayName)
                ? offer.displayName
                : (itemMeta != null ? itemMeta.itemName : offer?.itemId);
            nameText.text = title;
        }

        long currentPrice = offer != null ? offer.GetCurrentPrice(purchasedCount) : 0L;

        if (descText != null)
        {
            descText.text = BuildDescription(offer, itemMeta, purchasedCount, currentPrice);
        }

        if (priceText != null)
        {
            priceText.text = PlayerData.FormatCompactNumber(currentPrice);
            priceText.color = playerGold >= currentPrice
                ? new Color(1f, 0.92f, 0.16f, 1f)
                : new Color(1f, 0.42f, 0.42f, 1f);
            AlignPriceGroup();
        }

        if (buyButtonText != null)
        {
            buyButtonText.text = "Mua";
        }
    }

    public void PlayPurchaseBounce()
    {
        if (!gameObject.activeInHierarchy || buyButton == null)
        {
            return;
        }

        if (punchRoutine != null)
        {
            StopCoroutine(punchRoutine);
        }
        punchRoutine = StartCoroutine(PunchBounceRoutine());
    }

    private static string BuildDescription(
        ShopCatalogSO.ShopOfferEntry offer,
        ItemDataSO itemMeta,
        int purchasedCount,
        long currentPrice)
    {
        string baseDesc = itemMeta != null && !string.IsNullOrEmpty(itemMeta.description)
            ? itemMeta.description
            : "Vật phẩm cửa hàng.";

        if (offer != null && offer.tier1Limit > 0 && offer.tier1Price > 0 && offer.tier2Price > 0)
        {
            int remainingDiscount = Mathf.Max(0, offer.tier1Limit - purchasedCount);
            if (remainingDiscount > 0)
            {
                return $"{baseDesc}\nƯu đãi {offer.tier1Price} KNB: còn {remainingDiscount}/{offer.tier1Limit} lượt đầu.";
            }
            return $"{baseDesc}\nĐã hết ưu đãi, giá hiện tại: {currentPrice} KNB.";
        }

        return baseDesc;
    }

    private void ResolveReferences()
    {
        Transform slotTf = transform.Find("ItemIcon");
        if (slotTf != null)
        {
            if (frameImage == null) frameImage = slotTf.GetComponent<Image>();

            Transform innerIcon = slotTf.Find("Icon");
            if (innerIcon == null)
            {
                var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconGo.layer = slotTf.gameObject.layer;
                var rt = iconGo.GetComponent<RectTransform>();
                rt.SetParent(slotTf, false);
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(16f, 16f);
                rt.offsetMax = new Vector2(-16f, -16f);
                innerIcon = rt;
            }

            if (itemIconImage == null) itemIconImage = innerIcon.GetComponent<Image>();
        }

        Transform infoTf = transform.Find("InfoGrp");
        if (infoTf != null)
        {
            if (nameText == null) nameText = infoTf.Find("Text (TMP)")?.GetComponent<TextMeshProUGUI>();
            if (descText == null) descText = infoTf.Find("Text (TMP) (1)")?.GetComponent<TextMeshProUGUI>();
        }

        if (buyButton == null)
        {
            buyButton = transform.Find("Buy")?.GetComponent<Button>();
        }
        if (buyButtonText == null && buyButton != null)
        {
            buyButtonText = buyButton.GetComponentInChildren<TextMeshProUGUI>(true);
        }

        Transform priceTf = transform.Find("Price");
        if (priceTf != null)
        {
            if (priceIconImage == null) priceIconImage = priceTf.GetComponent<Image>();
            if (priceText == null) priceText = priceTf.Find("Text (TMP)")?.GetComponent<TextMeshProUGUI>();
        }
    }

    private void ConfigureLayout()
    {
        var rowRt = transform as RectTransform;
        if (rowRt != null)
        {
            rowRt.sizeDelta = new Vector2(rowRt.sizeDelta.x, 196f);
        }

        if (frameImage != null)
        {
            var rt = frameImage.rectTransform;
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(20f, 0f);
            rt.sizeDelta = new Vector2(156f, 156f);
            frameImage.preserveAspect = true;
            frameImage.raycastTarget = false;
        }

        if (itemIconImage != null)
        {
            itemIconImage.preserveAspect = true;
            itemIconImage.raycastTarget = false;
        }

        Transform infoTf = transform.Find("InfoGrp");
        if (infoTf is RectTransform infoRt)
        {
            infoRt.anchorMin = new Vector2(0f, 0.5f);
            infoRt.anchorMax = new Vector2(1f, 0.5f);
            infoRt.pivot = new Vector2(0.5f, 0.5f);
            infoRt.offsetMin = new Vector2(196f, -74f);
            infoRt.offsetMax = new Vector2(-248f, 74f);
        }

        if (nameText != null)
        {
            var rt = nameText.rectTransform;
            rt.anchorMin = new Vector2(0f, 0.58f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            nameText.margin = Vector4.zero;
            nameText.alignment = TextAlignmentOptions.MidlineLeft;
            nameText.textWrappingMode = TextWrappingModes.NoWrap;
            nameText.enableAutoSizing = true;
            nameText.fontSizeMin = 28f;
            nameText.fontSizeMax = 42f;
            nameText.fontStyle = FontStyles.Bold;
            nameText.color = new Color(1f, 0.92f, 0.16f, 1f);
            nameText.raycastTarget = false;
        }

        if (descText != null)
        {
            var rt = descText.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0.56f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            descText.margin = Vector4.zero;
            descText.alignment = TextAlignmentOptions.TopLeft;
            descText.textWrappingMode = TextWrappingModes.Normal;
            descText.enableAutoSizing = true;
            descText.fontSizeMin = 20f;
            descText.fontSizeMax = 28f;
            descText.fontStyle = FontStyles.Bold;
            descText.color = new Color(1f, 0.98f, 0.92f, 1f);
            descText.raycastTarget = false;
        }

        if (buyButton != null)
        {
            var rt = buyButton.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = new Vector2(-36f, -30f);
            rt.sizeDelta = new Vector2(188f, 76f);
        }

        if (buyButtonText != null)
        {
            var rt = buyButtonText.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            buyButtonText.margin = Vector4.zero;
            buyButtonText.alignment = TextAlignmentOptions.Center;
            buyButtonText.textWrappingMode = TextWrappingModes.NoWrap;
            buyButtonText.enableAutoSizing = true;
            buyButtonText.fontSizeMin = 26f;
            buyButtonText.fontSizeMax = 38f;
            buyButtonText.color = Color.white;
        }

        if (priceIconImage != null)
        {
            priceIconImage.preserveAspect = true;
            priceIconImage.raycastTarget = false;
        }

        if (priceText != null)
        {
            priceText.margin = Vector4.zero;
            priceText.alignment = TextAlignmentOptions.MidlineLeft;
            priceText.textWrappingMode = TextWrappingModes.NoWrap;
            priceText.enableAutoSizing = true;
            priceText.fontSizeMin = 24f;
            priceText.fontSizeMax = 36f;
            priceText.fontStyle = FontStyles.Bold;
            priceText.raycastTarget = false;
        }

        AlignPriceGroup();
    }

    private void AlignPriceGroup()
    {
        if (priceIconImage == null)
        {
            return;
        }

        const float rightMargin = -36f;
        const float buyWidth = 188f;
        const float groupCenterX = rightMargin - buyWidth * 0.5f; // -130f, centered over Buy button
        const float groupY = 34f;
        const float iconW = 42f;
        const float iconH = 36f;
        const float gap = 8f;

        float textW = 64f;
        if (priceText != null)
        {
            var textRt = priceText.rectTransform;
            textRt.anchorMin = new Vector2(1f, 0.5f);
            textRt.anchorMax = new Vector2(1f, 0.5f);
            textRt.pivot = new Vector2(0f, 0.5f);
            textRt.anchoredPosition = new Vector2(gap, 0f);
            textRt.sizeDelta = new Vector2(130f, 44f);
            priceText.ForceMeshUpdate();
            float pref = priceText.GetPreferredValues(priceText.text, 130f, 44f).x;
            textW = Mathf.Clamp(Mathf.Ceil(pref) + 4f, 28f, 130f);
            textRt.sizeDelta = new Vector2(textW, 44f);
        }

        float totalW = priceText != null ? (iconW + gap + textW) : iconW;
        var iconRt = priceIconImage.rectTransform;
        iconRt.anchorMin = new Vector2(1f, 0.5f);
        iconRt.anchorMax = new Vector2(1f, 0.5f);
        iconRt.pivot = new Vector2(0f, 0.5f);
        iconRt.sizeDelta = new Vector2(iconW, iconH);
        iconRt.anchoredPosition = new Vector2(groupCenterX - totalW * 0.5f, groupY);
    }

    private void WireButton()
    {
        if (buyButton != null)
        {
            buyButton.onClick.RemoveListener(HandleClick);
            buyButton.onClick.AddListener(HandleClick);
        }
    }

    private void HandleClick()
    {
        if (boundOffer == null)
        {
            return;
        }
        onBuyClicked?.Invoke(this, boundOffer);
    }

    private IEnumerator PunchBounceRoutine()
    {
        Transform target = buyButton.transform;
        target.localScale = new Vector3(0.93f, 0.93f, 1f);
        float t = 0f;
        while (t < 0.08f)
        {
            t += Time.unscaledDeltaTime;
            float s = Mathf.Lerp(0.93f, 1.05f, t / 0.08f);
            target.localScale = new Vector3(s, s, 1f);
            yield return null;
        }

        t = 0f;
        while (t < 0.08f)
        {
            t += Time.unscaledDeltaTime;
            float s = Mathf.Lerp(1.05f, 1f, t / 0.08f);
            target.localScale = new Vector3(s, s, 1f);
            yield return null;
        }

        target.localScale = Vector3.one;
        punchRoutine = null;
    }
}
