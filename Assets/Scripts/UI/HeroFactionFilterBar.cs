using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shared lower sub-bar layout normalizer and 4-icon HeroFaction filter bar
/// (Tất cả / Yêu / Ma / Quỷ) used by both heroscreen and dogiamscreen.
/// </summary>
public class HeroFactionFilterBar : MonoBehaviour
{
    private struct FilterOption
    {
        public string label;
        public string resourcePath;
        public HeroFaction? faction;
    }

    private static readonly FilterOption[] Options =
    {
        new FilterOption { label = "Tất cả", resourcePath = "UI/FactionIcons/faction_all", faction = null },
        new FilterOption { label = "Yêu", resourcePath = "UI/FactionIcons/faction_yeu", faction = HeroFaction.Yeu },
        new FilterOption { label = "Ma", resourcePath = "UI/FactionIcons/faction_ma", faction = HeroFaction.Ma },
        new FilterOption { label = "Quỷ", resourcePath = "UI/FactionIcons/faction_quy", faction = HeroFaction.Quy }
    };

    private static readonly Color ActiveIconColor = Color.white;
    private static readonly Color InactiveIconColor = new Color(0.68f, 0.70f, 0.75f, 0.78f);

    private readonly List<Button> filterButtons = new List<Button>(4);
    private readonly List<Image> filterImages = new List<Image>(4);

    private HeroFaction? selectedFaction;
    private Action<HeroFaction?> onFilterChanged;
    private AudioClip clickSound;
    private bool built;

    public HeroFaction? SelectedFaction => selectedFaction;

    /// <summary>
    /// Ensures a HeroFactionFilterBar exists on the controller, normalizes the lower sub-bar
    /// sizing, and builds the 4 circular faction filter icons inside SafeArea.
    /// </summary>
    public static HeroFactionFilterBar AttachAndBuild(
        MonoBehaviour owner,
        Transform safeArea,
        TMP_FontAsset fontAsset,
        AudioClip clickSfx,
        Action<HeroFaction?> onChanged)
    {
        if (owner == null || safeArea == null)
        {
            return null;
        }

        var bar = owner.GetComponent<HeroFactionFilterBar>() ?? owner.gameObject.AddComponent<HeroFactionFilterBar>();
        bar.Initialize(safeArea, clickSfx, onChanged);
        return bar;
    }

    /// <summary>
    /// Resizes and centers the lower parchment bar (vien2@2x), Yêu Ma / Đồ giám / Xếp Trận
    /// buttons, and tightens the Scroll View bottom boundary so nothing overlaps.
    /// </summary>
    public static void ApplyLowerBarLayout(Transform safeArea)
    {
        if (safeArea == null)
        {
            return;
        }

        if (safeArea.Find("Image") is RectTransform barRt)
        {
            barRt.anchorMin = new Vector2(0f, 0f);
            barRt.anchorMax = new Vector2(1f, 0f);
            barRt.pivot = new Vector2(0.5f, 0.5f);
            barRt.anchoredPosition = new Vector2(0f, 335.5f);
            barRt.sizeDelta = new Vector2(0f, 147f);

            var barImg = barRt.GetComponent<Image>();
            if (barImg != null)
            {
                barImg.sprite = null;
                barImg.type = Image.Type.Simple;
                barImg.color = new Color(0f, 0f, 0f, 0.58f);
                barImg.raycastTarget = true;
            }

            Transform oldExtraBg = safeArea.Find("LowerSubBarBg");
            if (oldExtraBg != null)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(oldExtraBg.gameObject);
                else UnityEngine.Object.DestroyImmediate(oldExtraBg.gameObject);
            }
        }

        ConfigureSubTabButton(safeArea.Find("yeuma"), new Vector2(-155f, 336f), new Vector2(236f, 94f));
        ConfigureSubTabButton(safeArea.Find("dogiam"), new Vector2(125f, 336f), new Vector2(236f, 94f));

        if (safeArea.Find("XepTran") is RectTransform xepRt)
        {
            xepRt.anchorMin = new Vector2(0.5f, 0f);
            xepRt.anchorMax = new Vector2(0.5f, 0f);
            xepRt.pivot = new Vector2(0.5f, 0.5f);
            xepRt.anchoredPosition = new Vector2(378f, 342f);
            xepRt.sizeDelta = new Vector2(102f, 102f);
        }

        if (safeArea.Find("Scroll View") is RectTransform scrollRt)
        {
            scrollRt.anchorMin = new Vector2(0.5f, 0f);
            scrollRt.anchorMax = new Vector2(0.5f, 1f);
            scrollRt.pivot = new Vector2(0.5f, 0.5f);
            scrollRt.offsetMin = new Vector2(-540f, 514f);
            scrollRt.offsetMax = new Vector2(540f, -293f);
        }
    }

    private static void ConfigureSubTabButton(Transform btnTf, Vector2 pos, Vector2 size)
    {
        if (!(btnTf is RectTransform rt))
        {
            return;
        }

        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var tmp = btnTf.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null)
        {
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 24f;
            tmp.fontSizeMax = 36f;
        }
    }

    public bool Matches(HeroDataSO hero)
    {
        if (hero == null) return false;
        return !selectedFaction.HasValue || hero.faction == selectedFaction.Value;
    }

    public void SelectFaction(HeroFaction? faction, bool notify = true)
    {
        selectedFaction = faction;
        UpdateButtonVisuals();
        if (notify)
        {
            onFilterChanged?.Invoke(selectedFaction);
        }
    }

    private void Initialize(
        Transform safeArea,
        AudioClip clickSfx,
        Action<HeroFaction?> onChanged)
    {
        onFilterChanged = onChanged;
        clickSound = clickSfx;

        ApplyLowerBarLayout(safeArea);

        if (built)
        {
            UpdateButtonVisuals();
            return;
        }

        Transform existing = safeArea.Find("FactionFilterBar");
        if (existing != null)
        {
            Destroy(existing.gameObject);
        }

        var barGo = new GameObject("FactionFilterBar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var barRt = barGo.GetComponent<RectTransform>();
        barRt.SetParent(safeArea, false);
        barRt.anchorMin = new Vector2(0f, 0f);
        barRt.anchorMax = new Vector2(1f, 0f);
        barRt.pivot = new Vector2(0.5f, 0.5f);
        barRt.anchoredPosition = new Vector2(0f, 460f);
        barRt.sizeDelta = new Vector2(0f, 102f);

        // Place right above the lower parchment bar and keep below modal overlays (TranHinhBox, Close, etc.)
        Transform subBarImg = safeArea.Find("Image");
        if (subBarImg != null)
        {
            barRt.SetSiblingIndex(subBarImg.GetSiblingIndex());
        }

        var barBg = barGo.GetComponent<Image>();
        barBg.color = new Color(0f, 0f, 0f, 0.58f);
        barBg.raycastTarget = true;

        var hlg = barGo.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(0, 0, 4, 4);
        hlg.spacing = 60f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        filterButtons.Clear();
        filterImages.Clear();

        for (int i = 0; i < Options.Length; i++)
        {
            FilterOption opt = Options[i];
            var btnGo = new GameObject($"Filter_{i}_{opt.label}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            var btnRt = btnGo.GetComponent<RectTransform>();
            btnRt.SetParent(barRt, false);
            btnRt.sizeDelta = new Vector2(92f, 92f);

            var img = btnGo.GetComponent<Image>();
            Sprite emblemSprite = Resources.Load<Sprite>(opt.resourcePath);
            if (emblemSprite != null)
            {
                img.sprite = emblemSprite;
                img.type = Image.Type.Simple;
                img.preserveAspect = true;
            }

            var btn = btnGo.GetComponent<Button>();
            btn.transition = Selectable.Transition.None;
            HeroFaction? captured = opt.faction;
            btn.onClick.AddListener(() =>
            {
                if (AudioManager.Instance != null && clickSound != null)
                {
                    AudioManager.Instance.PlayUiClick(clickSound);
                }
                SelectFaction(captured, notify: true);
            });

            filterButtons.Add(btn);
            filterImages.Add(img);
        }

        built = true;
        UpdateButtonVisuals();
    }

    private void UpdateButtonVisuals()
    {
        for (int i = 0; i < Options.Length && i < filterImages.Count; i++)
        {
            bool active = Options[i].faction == selectedFaction;
            if (filterImages[i] != null)
            {
                filterImages[i].color = active ? ActiveIconColor : InactiveIconColor;
            }
            if (filterButtons[i] != null)
            {
                filterButtons[i].transform.localScale = active ? new Vector3(1.10f, 1.10f, 1f) : new Vector3(0.92f, 0.92f, 1f);
            }
        }
    }
}
