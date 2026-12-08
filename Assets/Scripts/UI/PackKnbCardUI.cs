using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// View/interaction controller for a single PackKNB card.
/// Supports catalog binding from QuaShopUI and standalone click-to-grant fallback.
/// </summary>
public class PackKnbCardUI : MonoBehaviour
{
    [Header("Card UI")]
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private Image iconImage;
    [SerializeField] private Button buyButton;
    [SerializeField] private Button cardButton;
    [SerializeField] private TextMeshProUGUI priceText;
    [SerializeField] private GameObject hotBadge;

    [Header("Standalone Fallback Data")]
    [SerializeField] private long goldAmount = 60;

    private Action<PackKnbCardUI, long> onPurchasedCallback;
    private Coroutine punchRoutine;
    private bool isBound;

    private void Awake()
    {
        ResolveReferences();
        ConfigureTexts();
        WireButtons();
    }

    private void Start()
    {
        if (!isBound && goldAmount <= 0 && titleText != null)
        {
            goldAmount = ParseLeadingGold(titleText.text, 60L);
        }
    }

    public void Bind(
        string packTitle,
        long grantGold,
        string priceLabel,
        bool isHot,
        Action<PackKnbCardUI, long> onPurchased,
        Sprite overrideIcon = null)
    {
        ResolveReferences();
        ConfigureTexts();
        WireButtons();

        isBound = true;
        goldAmount = Math.Max(1L, grantGold);
        onPurchasedCallback = onPurchased;

        if (titleText != null)
        {
            titleText.text = string.IsNullOrEmpty(packTitle) ? $"{goldAmount} KNB" : packTitle;
        }

        if (priceText != null)
        {
            priceText.text = string.IsNullOrEmpty(priceLabel) ? "Nhận" : priceLabel;
        }

        if (iconImage != null && overrideIcon != null)
        {
            iconImage.sprite = overrideIcon;
            iconImage.preserveAspect = true;
        }

        if (hotBadge != null)
        {
            hotBadge.SetActive(isHot);
        }
    }

    public void PlayPurchaseBounce()
    {
        if (!gameObject.activeInHierarchy)
        {
            return;
        }

        if (punchRoutine != null)
        {
            StopCoroutine(punchRoutine);
        }
        punchRoutine = StartCoroutine(PunchBounceRoutine());
    }

    private void ResolveReferences()
    {
        if (titleText == null)
        {
            Transform t = transform.Find("NameUI/Text (TMP)");
            if (t != null) titleText = t.GetComponent<TextMeshProUGUI>();
        }

        if (iconImage == null)
        {
            Transform t = transform.Find("KNb");
            if (t != null) iconImage = t.GetComponent<Image>();
        }

        if (buyButton == null)
        {
            Transform t = transform.Find("Button");
            if (t != null) buyButton = t.GetComponent<Button>();
        }

        if (priceText == null && buyButton != null)
        {
            priceText = buyButton.GetComponentInChildren<TextMeshProUGUI>(true);
        }

        if (hotBadge == null)
        {
            Transform t = transform.Find("HotBadge");
            if (t != null) hotBadge = t.gameObject;
        }

        if (cardButton == null)
        {
            cardButton = GetComponent<Button>();
            if (cardButton == null)
            {
                cardButton = gameObject.AddComponent<Button>();
                cardButton.transition = Selectable.Transition.None;
            }
        }
    }

    private void ConfigureTexts()
    {
        if (titleText != null)
        {
            var rt = titleText.rectTransform;
            if (rt.sizeDelta.x < 260f)
            {
                rt.sizeDelta = new Vector2(276f, Mathf.Max(54f, rt.sizeDelta.y));
            }
            titleText.textWrappingMode = TextWrappingModes.NoWrap;
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.enableAutoSizing = true;
            titleText.fontSizeMin = 28f;
            titleText.fontSizeMax = 46f;
        }

        if (priceText != null)
        {
            priceText.textWrappingMode = TextWrappingModes.NoWrap;
            priceText.alignment = TextAlignmentOptions.Center;
            priceText.enableAutoSizing = true;
            priceText.fontSizeMin = 24f;
            priceText.fontSizeMax = 40f;
        }
    }

    private void WireButtons()
    {
        if (buyButton != null)
        {
            buyButton.onClick.RemoveListener(HandleClick);
            buyButton.onClick.AddListener(HandleClick);
        }

        if (cardButton != null)
        {
            cardButton.onClick.RemoveListener(HandleClick);
            cardButton.onClick.AddListener(HandleClick);
        }
    }

    private void HandleClick()
    {
        if (onPurchasedCallback != null)
        {
            onPurchasedCallback.Invoke(this, goldAmount);
            return;
        }

        // Standalone fallback when placed directly in a scene without QuaShopUI
        var mgr = PlayerDataManager.EnsureInstance();
        mgr?.AddGold(goldAmount);
        PlayPurchaseBounce();
    }

    private IEnumerator PunchBounceRoutine()
    {
        Transform target = transform;
        target.localScale = new Vector3(0.95f, 0.95f, 1f);
        float t = 0f;
        while (t < 0.09f)
        {
            t += Time.unscaledDeltaTime;
            float s = Mathf.Lerp(0.95f, 1.04f, t / 0.09f);
            target.localScale = new Vector3(s, s, 1f);
            yield return null;
        }

        t = 0f;
        while (t < 0.09f)
        {
            t += Time.unscaledDeltaTime;
            float s = Mathf.Lerp(1.04f, 1f, t / 0.09f);
            target.localScale = new Vector3(s, s, 1f);
            yield return null;
        }

        target.localScale = Vector3.one;
        punchRoutine = null;
    }

    private static long ParseLeadingGold(string text, long fallback)
    {
        if (string.IsNullOrEmpty(text))
        {
            return fallback;
        }

        long value = 0;
        bool hasDigit = false;
        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            if (char.IsDigit(ch))
            {
                hasDigit = true;
                value = value * 10L + (ch - '0');
            }
            else if (hasDigit)
            {
                break;
            }
        }

        return hasDigit && value > 0 ? value : fallback;
    }
}
