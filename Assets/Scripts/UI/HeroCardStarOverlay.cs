using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shared helper that renders 5 unified star slots (gold for achieved stars, dark silhouette
/// for unachieved slots) in the card star bar across both heroscreen and dogiamscreen.
/// </summary>
public static class HeroCardStarOverlay
{
    public const int MaxDisplayStars = 5;

    private static readonly Color LitGoldColor = Color.white;
    private static readonly Color UnlitDarkColor = new Color(0.15f, 0.15f, 0.17f, 0.90f);

    public static void ApplyCardStars(
        Transform cardRoot,
        int starLevel,
        bool isOwned,
        Sprite starSprite,
        int maxStars = MaxDisplayStars)
    {
        if (cardRoot == null)
        {
            return;
        }

        int starCap = Mathf.Clamp(maxStars, 1, MaxDisplayStars);
        int litCount = isOwned ? Mathf.Clamp(starLevel, 0, starCap) : 0;

        Transform existingRow = cardRoot.Find("CardStarRow");
        GameObject rowGo;
        if (existingRow != null)
        {
            rowGo = existingRow.gameObject;
        }
        else
        {
            rowGo = new GameObject("CardStarRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            var rowRt = rowGo.GetComponent<RectTransform>();
            rowRt.SetParent(cardRoot, false);
            rowRt.anchorMin = new Vector2(0.18f, 0.156f);
            rowRt.anchorMax = new Vector2(0.82f, 0.234f);
            rowRt.offsetMin = Vector2.zero;
            rowRt.offsetMax = Vector2.zero;

            var layout = rowGo.GetComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 2f;
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            for (int i = 0; i < MaxDisplayStars; i++)
            {
                var slotGo = new GameObject($"Star_{i + 1}", typeof(RectTransform), typeof(Image));
                slotGo.transform.SetParent(rowRt, false);
                var img = slotGo.GetComponent<Image>();
                img.preserveAspect = true;
                img.raycastTarget = false;
            }
        }

        rowGo.SetActive(true);

        Transform rowTransform = rowGo.transform;
        for (int i = 0; i < rowTransform.childCount; i++)
        {
            var img = rowTransform.GetChild(i).GetComponent<Image>();
            if (img == null) continue;

            if (starSprite != null) img.sprite = starSprite;
            bool isLit = i < litCount;
            img.color = isLit
                ? (starSprite != null ? LitGoldColor : new Color(1f, 0.85f, 0.18f, 1f))
                : UnlitDarkColor;
            img.enabled = true;
        }
    }

    /// <summary>
    /// Centers the top-left level/rarity badge text cleanly inside the card's corner ribbon,
    /// adapting to the exact ribbon bounds of Cyan (R), Purple (SR), and Orange (SSR/UR) card frames.
    /// </summary>
    public static void ApplyTopLeftBadgeLayout(TMP_Text badgeText, HeroDataSO hero = null)
    {
        if (badgeText == null)
        {
            return;
        }

        // All hero card sprites are normalized to uniform 1610x2400 outer frame bounds,
        // so the top-left corner ribbon aligns identically across R, SR, and SSR cards.
        Vector2 aMin = new Vector2(0.072f, 0.914f);
        Vector2 aMax = new Vector2(0.306f, 0.978f);
        float maxFont = 28f;

        var rt = badgeText.rectTransform;
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        badgeText.margin = Vector4.zero;
        badgeText.alignment = TextAlignmentOptions.Center;
        badgeText.textWrappingMode = TextWrappingModes.NoWrap;
        badgeText.enableAutoSizing = true;
        badgeText.fontSizeMin = 18f;
        badgeText.fontSizeMax = maxFont;
        badgeText.fontStyle = FontStyles.Bold;
        badgeText.outlineWidth = 0.25f;
        badgeText.outlineColor = Color.black;
        badgeText.raycastTarget = false;
    }
}
