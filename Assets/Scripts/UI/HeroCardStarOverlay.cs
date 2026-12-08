using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shared helper that renders 5 unified star slots, top-left level badge,
/// and deployed ("Xuất trận") badge/sorting across heroscreen, formation, and dogiamscreen.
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

    public static Dictionary<string, int> BuildDeployedSlotLookup(PlayerData data)
    {
        var lookup = new Dictionary<string, int>(StringComparer.Ordinal);
        if (data == null || data.formationSlots == null)
        {
            return lookup;
        }

        for (int s = 0; s < data.formationSlots.Length; s++)
        {
            if (!data.IsFormationSlotUnlocked(s)) continue;
            string id = data.formationSlots[s];
            if (!string.IsNullOrEmpty(id) && !lookup.ContainsKey(id))
            {
                lookup[id] = s;
            }
        }

        return lookup;
    }

    public static List<OwnedHeroData> BuildSortedOwnedHeroes(
        PlayerData data,
        GameDatabase db,
        Dictionary<string, int> deployedSlotByInstance)
    {
        var result = new List<OwnedHeroData>();
        if (data?.ownedHeroes == null || db == null)
        {
            return result;
        }

        for (int i = 0; i < data.ownedHeroes.Count; i++)
        {
            var oh = data.ownedHeroes[i];
            if (oh != null && !string.IsNullOrEmpty(oh.heroId) && db.GetHero(oh.heroId) != null)
            {
                result.Add(oh);
            }
        }

        result.Sort((a, b) =>
        {
            int slotA = !string.IsNullOrEmpty(a.instanceId) && deployedSlotByInstance != null && deployedSlotByInstance.TryGetValue(a.instanceId, out int sa) ? sa : -1;
            int slotB = !string.IsNullOrEmpty(b.instanceId) && deployedSlotByInstance != null && deployedSlotByInstance.TryGetValue(b.instanceId, out int sb) ? sb : -1;

            bool depA = slotA >= 0;
            bool depB = slotB >= 0;
            if (depA != depB) return depA ? -1 : 1;
            if (depA && depB && slotA != slotB) return slotA.CompareTo(slotB);

            var ha = db.GetHero(a.heroId);
            var hb = db.GetHero(b.heroId);
            int rCmp = hb.rarity.CompareTo(ha.rarity);
            if (rCmp != 0) return rCmp;
            int lvCmp = b.level.CompareTo(a.level);
            if (lvCmp != 0) return lvCmp;
            return string.Compare(ha.heroName, hb.heroName, StringComparison.Ordinal);
        });

        return result;
    }

    public static void ApplyDeployedBadge(
        Transform cardRoot,
        bool isDeployed,
        TMP_FontAsset font,
        string label = "Xuất trận",
        Vector2? anchorMin = null,
        Vector2? anchorMax = null)
    {
        if (cardRoot == null)
        {
            return;
        }

        Transform existing = cardRoot.Find("DeployedTag");
        if (!isDeployed)
        {
            if (existing != null) existing.gameObject.SetActive(false);
            return;
        }

        GameObject depGo;
        if (existing != null)
        {
            depGo = existing.gameObject;
        }
        else
        {
            depGo = new GameObject("DeployedTag", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
            var depRt = depGo.GetComponent<RectTransform>();
            depRt.SetParent(cardRoot, false);
            depRt.anchorMin = anchorMin ?? new Vector2(0.42f, 0.895f);
            depRt.anchorMax = anchorMax ?? new Vector2(0.955f, 0.978f);
            depRt.offsetMin = Vector2.zero;
            depRt.offsetMax = Vector2.zero;

            var bg = depGo.GetComponent<Image>();
            bg.color = new Color(0.08f, 0.52f, 0.27f, 0.96f);
            bg.raycastTarget = false;

            var outline = depGo.GetComponent<Outline>();
            outline.effectColor = new Color(0.96f, 0.82f, 0.36f, 0.90f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            var depTxtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            var depTxtRt = depTxtGo.GetComponent<RectTransform>();
            depTxtRt.SetParent(depRt, false);
            depTxtRt.anchorMin = new Vector2(0.06f, 0.04f);
            depTxtRt.anchorMax = new Vector2(0.94f, 0.96f);
            depTxtRt.offsetMin = Vector2.zero;
            depTxtRt.offsetMax = Vector2.zero;

            var txt = depTxtGo.GetComponent<TextMeshProUGUI>();
            txt.alignment = TextAlignmentOptions.Center;
            txt.textWrappingMode = TextWrappingModes.NoWrap;
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 12f;
            txt.fontSizeMax = 22f;
            txt.fontStyle = FontStyles.Bold;
            txt.color = Color.white;
            txt.outlineWidth = 0.22f;
            txt.outlineColor = Color.black;
            txt.raycastTarget = false;
        }

        depGo.SetActive(true);
        depGo.transform.SetAsLastSibling();

        var depTmp = depGo.GetComponentInChildren<TextMeshProUGUI>(true);
        if (depTmp != null)
        {
            if (font != null) depTmp.font = font;
            depTmp.text = label;
        }
    }
}
