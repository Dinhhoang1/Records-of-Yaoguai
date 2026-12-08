using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Populates OwnedGird and UnownedGrid on heroscreen from PlayerDataManager & GameDatabase,
/// and navigates to updatehero for the exact hero card clicked.
/// </summary>
public class HeroScreenUI : MonoBehaviour
{
    [Header("Prefabs & Containers")]
    [SerializeField] private GameObject heroCardPrefab;
    [SerializeField] private Transform ownedGrid;
    [SerializeField] private Transform unownedGrid;
    [SerializeField] private GameObject dividerObject;
    [SerializeField] private RectTransform scrollContent;

    [Header("Audio & Navigation")]
    [SerializeField] private AudioClip clickSound;
    [SerializeField] private string updateHeroSceneName = "updatehero";

    private readonly List<GameObject> spawnedCards = new List<GameObject>();
    private Transform safeArea;
    private ScrollRect scrollRect;
    private HeroFactionFilterBar factionFilterBar;

    private void OnEnable()
    {
        PlayerDataManager.OnDataChanged += Refresh;
    }

    private void OnDisable()
    {
        PlayerDataManager.OnDataChanged -= Refresh;
    }

    private void Start()
    {
        ResolveReferences();
        Refresh();
    }

    private void ResolveReferences()
    {
        if (safeArea == null)
        {
            var roots = gameObject.scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] == null) continue;
                var cand = roots[i].transform.Find("SafeArea");
                if (cand != null)
                {
                    safeArea = cand;
                    break;
                }
            }
        }

        if (safeArea == null) return;

        Transform svTf = safeArea.Find("Scroll View");
        if (scrollRect == null && svTf != null)
        {
            scrollRect = svTf.GetComponent<ScrollRect>();
        }
        if (scrollContent == null && svTf != null)
        {
            var rt = svTf.Find("Viewport/Content");
            if (rt != null) scrollContent = rt.GetComponent<RectTransform>();
        }

        if (scrollContent != null)
        {
            if (ownedGrid == null) ownedGrid = scrollContent.Find("OwnedGird");
            if (unownedGrid == null) unownedGrid = scrollContent.Find("UnownedGrid");
            if (dividerObject == null)
            {
                var div = scrollContent.Find("Divider");
                if (div != null) dividerObject = div.gameObject;
            }
        }

        if (factionFilterBar == null)
        {
            var font = safeArea.GetComponentInChildren<TextMeshProUGUI>(true)?.font;
            factionFilterBar = HeroFactionFilterBar.AttachAndBuild(this, safeArea, font, clickSound, HandleFactionChanged);
        }
    }

    private void HandleFactionChanged(HeroFaction? _)
    {
        Refresh();
        if (scrollRect != null)
        {
            scrollRect.verticalNormalizedPosition = 1f;
        }
    }

    public void Refresh()
    {
        ResolveReferences();
        ClearSpawnedCards();

        var db = GameDatabase.Instance;
        var pdm = PlayerDataManager.EnsureInstance();
        if (db == null || pdm == null || pdm.Data == null)
        {
            return;
        }

        var deployedSlotByInstance = HeroCardStarOverlay.BuildDeployedSlotLookup(pdm.Data);
        var ownedList = HeroCardStarOverlay.BuildSortedOwnedHeroes(pdm.Data, db, deployedSlotByInstance);
        var ownedHeroIds = new HashSet<string>();

        // 1. Owned heroes -> deployed heroes appear first with "Xuất trận" badge
        int ownedShown = 0;
        for (int i = 0; i < ownedList.Count; i++)
        {
            var owned = ownedList[i];
            var heroSo = db.GetHero(owned.heroId);
            if (heroSo == null) continue;

            ownedHeroIds.Add(heroSo.heroId);
            if (factionFilterBar != null && !factionFilterBar.Matches(heroSo)) continue;

            bool isDeployed = !string.IsNullOrEmpty(owned.instanceId) && deployedSlotByInstance.ContainsKey(owned.instanceId);
            SpawnCard(ownedGrid, heroSo, owned, isOwned: true, isDeployed: isDeployed);
            ownedShown++;
        }

        // 2. Unowned heroes -> dimmed preview cards under "Chưa sở hữu"
        int unownedCount = 0;
        if (db.heroes != null)
        {
            for (int i = 0; i < db.heroes.Count; i++)
            {
                var heroSo = db.heroes[i];
                if (heroSo == null || string.IsNullOrEmpty(heroSo.heroId)) continue;
                if (ownedHeroIds.Contains(heroSo.heroId)) continue;
                if (factionFilterBar != null && !factionFilterBar.Matches(heroSo)) continue;

                SpawnCard(unownedGrid, heroSo, null, isOwned: false);
                unownedCount++;
            }
        }

        if (ownedGrid != null) ownedGrid.gameObject.SetActive(ownedShown > 0);
        if (dividerObject != null) dividerObject.SetActive(unownedCount > 0);
        if (unownedGrid != null) unownedGrid.gameObject.SetActive(unownedCount > 0);

        if (scrollContent != null)
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(scrollContent);
        }
    }

    private void SpawnCard(Transform parent, HeroDataSO heroSo, OwnedHeroData owned, bool isOwned, bool isDeployed = false)
    {
        if (parent == null || heroSo == null) return;

        GameObject cardGo;
        if (heroCardPrefab != null)
        {
            cardGo = Instantiate(heroCardPrefab, parent, false);
        }
        else
        {
            cardGo = new GameObject($"HeroCard_{heroSo.heroId}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            cardGo.transform.SetParent(parent, false);
            var txtGo = new GameObject("Text (TMP)", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(cardGo.transform, false);
        }

        cardGo.name = isOwned ? $"Owned_{heroSo.heroId}" : $"Unowned_{heroSo.heroId}";

        var cardImg = cardGo.GetComponent<Image>();
        if (cardImg != null)
        {
            Sprite art = heroSo.cardSprite != null ? heroSo.cardSprite : heroSo.portraitSprite;
            if (art != null) cardImg.sprite = art;
            cardImg.color = isOwned ? Color.white : new Color(0.45f, 0.45f, 0.50f, 0.85f);
            cardImg.preserveAspect = true;
        }

        var badgeText = cardGo.GetComponentInChildren<TextMeshProUGUI>(true);
        if (badgeText != null)
        {
            badgeText.gameObject.SetActive(isOwned);
            if (isOwned && owned != null)
            {
                HeroCardStarOverlay.ApplyTopLeftBadgeLayout(badgeText, heroSo);
                badgeText.text = $"{owned.level}";
                badgeText.color = Color.white;
            }
        }

        var db = GameDatabase.Instance;
        HeroCardStarOverlay.ApplyCardStars(
            cardGo.transform,
            isOwned && owned != null ? owned.starLevel : 0,
            isOwned,
            db != null ? db.litStarSprite : null);

        TMP_FontAsset badgeFont = badgeText != null && badgeText.font != null
            ? badgeText.font
            : (db != null ? db.uiFont : null);
        HeroCardStarOverlay.ApplyDeployedBadge(
            cardGo.transform,
            isOwned && isDeployed,
            badgeFont,
            "Xuất trận",
            new Vector2(0.42f, 0.895f),
            new Vector2(0.955f, 0.978f));

        var btn = cardGo.GetComponent<Button>() ?? cardGo.AddComponent<Button>();
        btn.onClick.RemoveAllListeners();
        btn.interactable = isOwned;
        if (isOwned && owned != null)
        {
            OwnedHeroData capturedOwned = owned;
            btn.onClick.AddListener(() => OnOwnedHeroClicked(capturedOwned));
        }

        spawnedCards.Add(cardGo);
    }

    public void OnOwnedHeroClicked(OwnedHeroData owned)
    {
        if (owned == null || SceneTransitionManager.IsTransitioning)
        {
            return;
        }

        if (AudioManager.Instance != null && clickSound != null)
        {
            AudioManager.Instance.PlayUiClick(clickSound);
        }

        HeroSelectionContext.SelectOwnedHero(owned);
        SceneTransitionManager.LoadScene(updateHeroSceneName, 0.16f, 0.20f);
    }

    private void ClearSpawnedCards()
    {
        for (int i = 0; i < spawnedCards.Count; i++)
        {
            if (spawnedCards[i] != null)
            {
                Destroy(spawnedCards[i]);
            }
        }
        spawnedCards.Clear();
    }
}
