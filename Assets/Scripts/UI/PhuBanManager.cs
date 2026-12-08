using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Manages chapter progression on phubanscreen: darkens locked chapters (only Hồi 1 unlocked initially),
/// renders curved dotted paths between unlocked chapters, and plays a sequential dotted-path + light-up
/// unlock animation when a previous chapter is completed.
/// </summary>
public class PhuBanManager : MonoBehaviour
{
    [Serializable]
    public struct ChapterNode
    {
        public int chapterNumber;
        public RectTransform root;
        public UnityEngine.UI.Button button;
        public UnityEngine.UI.Image islandImage;
        public UnityEngine.UI.Image bannerImage;
        public TextMeshProUGUI labelText;
        public UnityEngine.UI.Image unlockGlow;
    }

    [Header("References")]
    [SerializeField] private RectTransform totalMapRoot;
    [SerializeField] private UnityEngine.UI.ScrollRect mapScrollRect;
    [SerializeField] private ChapterNode[] chapters;

    [Header("Dotted Path")]
    [SerializeField] private Sprite dotSprite;
    [SerializeField] private Sprite glowSprite;
    [SerializeField] private float dotSpacing = 44f;
    [SerializeField] private float dotSize = 18f;
    [SerializeField] private float curveBendAmount = 75f;
    [SerializeField] private float dotRevealInterval = 0.055f;

    [Header("Colors")]
    [SerializeField] private Color lockedIslandColor = new Color(0.26f, 0.28f, 0.35f, 0.90f);
    [SerializeField] private Color lockedBannerColor = new Color(0.35f, 0.35f, 0.40f, 0.85f);
    [SerializeField] private Color lockedTextColor = new Color(0.65f, 0.65f, 0.70f, 0.80f);
    [SerializeField] private Color activeDotColor = new Color(1.00f, 0.85f, 0.36f, 0.95f);
    [SerializeField] private Color frontierGlowColor = new Color(1.00f, 0.82f, 0.34f, 0.55f);

    [Header("Audio")]
    [SerializeField] private AudioClip clickSound;
    [SerializeField] private AudioClip unlockSound;

    private readonly List<List<UnityEngine.UI.Image>> pathDots = new List<List<UnityEngine.UI.Image>>();
    private RectTransform pathContainer;
    private int currentFrontierChapter = 1;
    private bool isAnimatingUnlock;

    private void Start()
    {
        if (chapters == null || chapters.Length == 0)
        {
            return;
        }

        int highestUnlocked = CampaignProgress.HighestUnlockedChapter;
        int pendingFrom = CampaignProgress.PendingUnlockFromChapter;
        bool hasPendingAnimation = pendingFrom >= 1 && pendingFrom < CampaignProgress.TotalChapters && highestUnlocked == pendingFrom + 1;

        int initialVisibleUnlocked = hasPendingAnimation ? pendingFrom : highestUnlocked;
        currentFrontierChapter = initialVisibleUnlocked;

        SetupChapterNodes(initialVisibleUnlocked);
        TrimScrollContentToActiveChapters();
        BuildAllDottedPaths(initialVisibleUnlocked);
        ScrollToChapterImmediate(initialVisibleUnlocked);

        if (hasPendingAnimation)
        {
            StartCoroutine(PlayUnlockSequence(pendingFrom, highestUnlocked));
        }
    }

    private void Update()
    {
        if (isAnimatingUnlock || chapters == null)
        {
            return;
        }

        int idx = currentFrontierChapter - 1;
        if (idx >= 0 && idx < chapters.Length && chapters[idx].unlockGlow != null && chapters[idx].unlockGlow.gameObject.activeSelf)
        {
            float pulse = (Mathf.Sin(Time.unscaledTime * 2.4f) + 1f) * 0.5f;
            Color c = frontierGlowColor;
            c.a = Mathf.Lerp(0.25f, 0.62f, pulse);
            chapters[idx].unlockGlow.color = c;
        }
    }

    private void SetupChapterNodes(int visibleUnlocked)
    {
        for (int i = 0; i < chapters.Length; i++)
        {
            ChapterNode node = chapters[i];
            int chNum = node.chapterNumber > 0 ? node.chapterNumber : (i + 1);
            bool inActiveCampaign = chNum <= CampaignProgress.TotalChapters;
            if (node.root != null)
            {
                node.root.gameObject.SetActive(inActiveCampaign);
            }
            if (!inActiveCampaign)
            {
                continue;
            }

            bool unlocked = chNum <= visibleUnlocked;

            ApplyChapterVisual(node, unlocked, chNum == visibleUnlocked);

            if (node.button != null)
            {
                node.button.interactable = unlocked;
                node.button.onClick.RemoveAllListeners();
                int capturedChapter = chNum;
                node.button.onClick.AddListener(() => OnChapterClicked(capturedChapter));
            }
        }
    }

    private void ApplyChapterVisual(ChapterNode node, bool unlocked, bool isFrontier)
    {
        if (node.islandImage != null)
        {
            node.islandImage.color = unlocked ? Color.white : lockedIslandColor;
        }

        if (node.bannerImage != null)
        {
            node.bannerImage.color = unlocked ? Color.white : lockedBannerColor;
        }

        if (node.labelText != null)
        {
            node.labelText.color = unlocked ? Color.white : lockedTextColor;
        }

        if (node.unlockGlow != null)
        {
            node.unlockGlow.gameObject.SetActive(isFrontier);
            if (isFrontier)
            {
                node.unlockGlow.color = frontierGlowColor;
            }
        }
    }

    private void BuildAllDottedPaths(int visibleUnlocked)
    {
        if (totalMapRoot == null || dotSprite == null)
        {
            return;
        }

        if (pathContainer == null)
        {
            Transform existing = totalMapRoot.Find("DottedPaths");
            if (existing != null)
            {
                Destroy(existing.gameObject);
            }

            var containerGo = new GameObject("DottedPaths", typeof(RectTransform));
            pathContainer = containerGo.GetComponent<RectTransform>();
            pathContainer.SetParent(totalMapRoot, false);
            pathContainer.anchorMin = new Vector2(0.5f, 0.5f);
            pathContainer.anchorMax = new Vector2(0.5f, 0.5f);
            pathContainer.anchoredPosition = Vector2.zero;
            pathContainer.sizeDelta = Vector2.zero;
            // Draw behind all map islands
            pathContainer.SetAsFirstSibling();
        }

        pathDots.Clear();

        for (int i = 0; i < chapters.Length - 1; i++)
        {
            int fromCh = chapters[i].chapterNumber > 0 ? chapters[i].chapterNumber : (i + 1);
            int toCh = chapters[i + 1].chapterNumber > 0 ? chapters[i + 1].chapterNumber : (i + 2);
            RectTransform fromRt = chapters[i].root;
            RectTransform toRt = chapters[i + 1].root;
            var segDots = new List<UnityEngine.UI.Image>();

            if (fromCh <= CampaignProgress.TotalChapters && toCh <= CampaignProgress.TotalChapters && fromRt != null && toRt != null)
            {
                Vector2 p0 = fromRt.anchoredPosition;
                Vector2 p2 = toRt.anchoredPosition;
                Vector2 dir = p2 - p0;
                float dist = dir.magnitude;

                if (dist > 40f)
                {
                    Vector2 dirNorm = dir / dist;
                    Vector2 perp = new Vector2(-dirNorm.y, dirNorm.x);
                    float bendSign = (i % 2 == 0) ? 1f : -1f;
                    Vector2 p1 = ((p0 + p2) * 0.5f) + (perp * (curveBendAmount * bendSign));

                    // Trim inside island centers so dots emerge cleanly from island edges
                    float trimStart = Mathf.Min(105f, dist * 0.25f);
                    float trimEnd = Mathf.Min(105f, dist * 0.25f);
                    float usable = Mathf.Max(20f, dist - trimStart - trimEnd);
                    int count = Mathf.Max(3, Mathf.RoundToInt(usable / Mathf.Max(16f, dotSpacing)));

                    bool segmentUnlocked = (i + 1) < visibleUnlocked;

                    for (int d = 0; d < count; d++)
                    {
                        float t = Mathf.Lerp(trimStart / dist, 1f - (trimEnd / dist), count == 1 ? 0.5f : (float)d / (count - 1));
                        Vector2 pos = EvaluateQuadraticBezier(p0, p1, p2, t);

                        var dotGo = new GameObject($"Dot_{i + 1}_{d}", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
                        var dotRt = dotGo.GetComponent<RectTransform>();
                        dotRt.SetParent(pathContainer, false);
                        dotRt.anchorMin = new Vector2(0.5f, 0.5f);
                        dotRt.anchorMax = new Vector2(0.5f, 0.5f);
                        dotRt.anchoredPosition = pos;
                        dotRt.sizeDelta = new Vector2(dotSize, dotSize);

                        var dotImg = dotGo.GetComponent<UnityEngine.UI.Image>();
                        dotImg.sprite = dotSprite;
                        dotImg.raycastTarget = false;

                        if (segmentUnlocked)
                        {
                            dotImg.color = activeDotColor;
                            dotRt.localScale = Vector3.one;
                        }
                        else
                        {
                            dotImg.color = new Color(activeDotColor.r, activeDotColor.g, activeDotColor.b, 0f);
                            dotRt.localScale = Vector3.zero;
                        }

                        segDots.Add(dotImg);
                    }
                }
            }

            pathDots.Add(segDots);
        }
    }

    private static Vector2 EvaluateQuadraticBezier(Vector2 p0, Vector2 p1, Vector2 p2, float t)
    {
        float u = 1f - t;
        return (u * u * p0) + (2f * u * t * p1) + (t * t * p2);
    }

    private IEnumerator PlayUnlockSequence(int fromChapter, int toChapter)
    {
        isAnimatingUnlock = true;
        yield return new WaitForSecondsRealtime(0.25f);

        yield return SmoothScrollToChapter(toChapter, 0.35f);

        // 1. Sequentially reveal dotted path connecting fromChapter -> toChapter
        int segIndex = fromChapter - 1;
        if (segIndex >= 0 && segIndex < pathDots.Count)
        {
            List<UnityEngine.UI.Image> dots = pathDots[segIndex];
            for (int i = 0; i < dots.Count; i++)
            {
                if (dots[i] != null)
                {
                    StartCoroutine(AnimateDotPop(dots[i]));
                }
                yield return new WaitForSecondsRealtime(dotRevealInterval);
            }
        }

        yield return new WaitForSecondsRealtime(0.12f);

        // 2. Light up the newly unlocked chapter island with glow + pop
        int toIdx = toChapter - 1;
        if (toIdx >= 0 && toIdx < chapters.Length)
        {
            if (AudioManager.Instance != null && unlockSound != null)
            {
                AudioManager.Instance.PlaySFX(unlockSound);
            }

            // Dim previous frontier glow
            int fromIdx = fromChapter - 1;
            if (fromIdx >= 0 && fromIdx < chapters.Length && chapters[fromIdx].unlockGlow != null)
            {
                chapters[fromIdx].unlockGlow.gameObject.SetActive(false);
            }

            yield return AnimateChapterLightUp(chapters[toIdx]);
            currentFrontierChapter = toChapter;
        }

        CampaignProgress.ClearPendingUnlock();
        isAnimatingUnlock = false;
    }

    private IEnumerator AnimateDotPop(UnityEngine.UI.Image dot)
    {
        RectTransform rt = dot.rectTransform;
        float dur = 0.22f;
        float elapsed = 0f;

        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(elapsed / dur);
            // Pop up to 1.4x then settle to 1.0x
            float scale = p < 0.55f
                ? Mathf.Lerp(0f, 1.4f, p / 0.55f)
                : Mathf.Lerp(1.4f, 1.0f, (p - 0.55f) / 0.45f);
            rt.localScale = Vector3.one * scale;

            Color c = activeDotColor;
            c.a = Mathf.Lerp(0f, activeDotColor.a, Mathf.Clamp01(p * 1.5f));
            dot.color = c;
            yield return null;
        }

        rt.localScale = Vector3.one;
        dot.color = activeDotColor;
    }

    private IEnumerator AnimateChapterLightUp(ChapterNode node)
    {
        if (node.unlockGlow != null)
        {
            node.unlockGlow.gameObject.SetActive(true);
            node.unlockGlow.color = new Color(1f, 0.90f, 0.45f, 0f);
        }

        Vector3 baseScale = node.root != null ? node.root.localScale : Vector3.one;
        float dur = 0.55f;
        float elapsed = 0f;

        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(elapsed / dur);
            float ease = Mathf.SmoothStep(0f, 1f, p);

            if (node.islandImage != null)
            {
                node.islandImage.color = Color.Lerp(lockedIslandColor, Color.white, ease);
            }
            if (node.bannerImage != null)
            {
                node.bannerImage.color = Color.Lerp(lockedBannerColor, Color.white, ease);
            }
            if (node.labelText != null)
            {
                node.labelText.color = Color.Lerp(lockedTextColor, Color.white, ease);
            }

            if (node.root != null)
            {
                float bounce = 1f + Mathf.Sin(p * Mathf.PI) * 0.14f;
                node.root.localScale = baseScale * bounce;
            }

            if (node.unlockGlow != null)
            {
                float glowAlpha = p < 0.45f
                    ? Mathf.Lerp(0f, 0.95f, p / 0.45f)
                    : Mathf.Lerp(0.95f, frontierGlowColor.a, (p - 0.45f) / 0.55f);
                Color gc = frontierGlowColor;
                gc.a = glowAlpha;
                node.unlockGlow.color = gc;
                node.unlockGlow.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.85f, 1.15f, Mathf.Sin(p * Mathf.PI * 0.5f));
            }

            yield return null;
        }

        ApplyChapterVisual(node, true, true);
        if (node.root != null) node.root.localScale = baseScale;
        if (node.unlockGlow != null) node.unlockGlow.rectTransform.localScale = Vector3.one;
        if (node.button != null) node.button.interactable = true;
    }

    private void ScrollToChapterImmediate(int chapter)
    {
        if (mapScrollRect == null || chapters == null || chapters.Length == 0)
        {
            return;
        }

        mapScrollRect.verticalNormalizedPosition = ComputeTargetScrollNorm(chapter);
    }

    private IEnumerator SmoothScrollToChapter(int chapter, float duration)
    {
        if (mapScrollRect == null)
        {
            yield break;
        }

        float start = mapScrollRect.verticalNormalizedPosition;
        float target = ComputeTargetScrollNorm(chapter);
        if (Mathf.Abs(target - start) < 0.02f)
        {
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            mapScrollRect.verticalNormalizedPosition = Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration)));
            yield return null;
        }

        mapScrollRect.verticalNormalizedPosition = target;
    }

    private void TrimScrollContentToActiveChapters()
    {
        if (mapScrollRect == null || mapScrollRect.content == null || chapters == null)
        {
            return;
        }

        // Stop scroll cleanly at Map 10 instead of over-stretching into empty space above hidden chapters 11..15.
        mapScrollRect.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;

        RectTransform content = mapScrollRect.content;
        RectTransform topChapterRoot = null;
        for (int i = 0; i < chapters.Length; i++)
        {
            int chNum = chapters[i].chapterNumber > 0 ? chapters[i].chapterNumber : (i + 1);
            if (chNum <= CampaignProgress.TotalChapters && chapters[i].root != null)
            {
                if (topChapterRoot == null || chapters[i].root.anchoredPosition.y > topChapterRoot.anchoredPosition.y)
                {
                    topChapterRoot = chapters[i].root;
                }
            }
        }

        if (topChapterRoot == null)
        {
            return;
        }

        Canvas.ForceUpdateCanvases();

        Vector3 topEdgeWorld = topChapterRoot.TransformPoint(new Vector3(0f, topChapterRoot.rect.yMax, 0f));
        Vector3 topEdgeInContent = content.InverseTransformPoint(topEdgeWorld);
        float topPadding = 110f;
        float distanceFromContentTop = content.rect.yMax - topEdgeInContent.y;
        float trimTop = distanceFromContentTop - topPadding;

        RectTransform viewport = mapScrollRect.viewport != null
            ? mapScrollRect.viewport
            : mapScrollRect.GetComponent<RectTransform>();
        float minContentHeight = viewport != null ? viewport.rect.height + 20f : 0f;
        float maxTrimAllowed = Mathf.Max(0f, content.sizeDelta.y - minContentHeight);
        trimTop = Mathf.Clamp(trimTop, 0f, maxTrimAllowed);

        if (trimTop <= 1f)
        {
            return;
        }

        content.sizeDelta = new Vector2(content.sizeDelta.x, content.sizeDelta.y - trimTop);
        if (totalMapRoot != null && totalMapRoot != content)
        {
            // totalMapRoot stretches (anchor 0..1) inside content, so shrinking content height moves its center up by trimTop/2;
            // adding trimTop * 0.5f shifts all chapters upward by the full trimTop relative to the content top.
            totalMapRoot.anchoredPosition += new Vector2(0f, trimTop * 0.5f);
        }

        Canvas.ForceUpdateCanvases();
    }

    private float ComputeTargetScrollNorm(int chapter)
    {
        if (mapScrollRect == null || mapScrollRect.content == null || chapters == null || chapters.Length == 0)
        {
            return 0f;
        }

        int maxActiveIdx = Mathf.Clamp(CampaignProgress.TotalChapters - 1, 0, chapters.Length - 1);
        int idx = Mathf.Clamp(chapter - 1, 0, maxActiveIdx);
        RectTransform targetRoot = chapters[idx].root;
        if (targetRoot == null)
        {
            return 0f;
        }

        RectTransform content = mapScrollRect.content;
        RectTransform viewport = mapScrollRect.viewport != null
            ? mapScrollRect.viewport
            : mapScrollRect.GetComponent<RectTransform>();
        float viewH = viewport != null ? viewport.rect.height : 0f;
        float contentH = content.rect.height;
        float scrollable = Mathf.Max(1f, contentH - viewH);

        Vector3 centerInContent = content.InverseTransformPoint(targetRoot.TransformPoint(targetRoot.rect.center));
        float distFromTop = content.rect.yMax - centerInContent.y;
        float desiredTopOffset = Mathf.Clamp(distFromTop - viewH * 0.5f, 0f, scrollable);
        return Mathf.Clamp01(1f - (desiredTopOffset / scrollable));
    }

    public void OnChapterClicked(int chapterNumber)
    {
        if (isAnimatingUnlock || SceneTransitionManager.IsTransitioning)
        {
            return;
        }

        if (!CampaignProgress.IsChapterUnlocked(chapterNumber))
        {
            return;
        }

        if (AudioManager.Instance != null && clickSound != null)
        {
            AudioManager.Instance.PlayUiClick(clickSound);
        }

        CampaignProgress.SelectedChapter = chapterNumber;
        string targetScene = $"MHoi{chapterNumber}";
        if (!Application.CanStreamedLevelBeLoaded(targetScene))
        {
            targetScene = "MHoi1";
        }

        SceneTransitionManager.LoadScene(targetScene, 0.16f, 0.20f);
    }

    /// <summary>
    /// ContextMenu helper for quickly previewing the chapter clear + dotted-path unlock animation in Editor Play Mode.
    /// </summary>
    [ContextMenu("Test Clear Current Chapter (Unlock Next)")]
    public void TestClearCurrentChapter()
    {
        if (!Application.isPlaying || isAnimatingUnlock)
        {
            return;
        }

        int current = CampaignProgress.HighestUnlockedChapter;
        if (CampaignProgress.CompleteChapter(current))
        {
            int next = CampaignProgress.HighestUnlockedChapter;
            StartCoroutine(PlayUnlockSequence(current, next));
        }
    }

    [ContextMenu("Reset Chapter Progress (Back to Hoi 1)")]
    public void TestResetChapterProgress()
    {
        CampaignProgress.ResetProgress();
        if (Application.isPlaying)
        {
            currentFrontierChapter = 1;
            SetupChapterNodes(1);
            BuildAllDottedPaths(1);
            ScrollToChapterImmediate(1);
        }
    }
}
