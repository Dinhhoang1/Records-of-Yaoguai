using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Handles stage/monster progression in MHoi1: hides locked stages until the previous stage
/// is cleared, updates stage stars from PlayerDataManager, and transitions into UICombat.
/// </summary>
public class StageSelectManager : MonoBehaviour
{
    [Serializable]
    public struct StageNode
    {
        public int stageNumber;
        public Button button;
        public TextMeshProUGUI labelText;
    }

    [SerializeField] private StageNode[] stages;
    [SerializeField] private ScrollRect mapScrollRect;
    [SerializeField] private AudioClip clickSound;
    [SerializeField] private string combatSceneName = "UICombat";

    private readonly Dictionary<int, Sprite[]> defaultUnlitSprites = new Dictionary<int, Sprite[]>();
    private RectTransform frontierTransform;
    private Vector3 frontierBaseScale = Vector3.one;
    private GameObject formationAlertPopup;
    private TextMeshProUGUI alertTitleText;
    private TextMeshProUGUI alertMessageText;
    private TextMeshProUGUI alertActionLabel;
    private string alertTargetScene = "heroscreen";

    private void OnEnable()
    {
        PlayerDataManager.OnDataChanged += RefreshStageStars;
    }

    private void OnDisable()
    {
        PlayerDataManager.OnDataChanged -= RefreshStageStars;
    }

    private void Start()
    {
        if (stages == null)
        {
            return;
        }

        for (int i = 0; i < stages.Length; i++)
        {
            StageNode node = stages[i];
            if (node.button == null)
            {
                continue;
            }

            int stageNum = node.stageNumber > 0 ? node.stageNumber : (i + 1);
            string monsterName = node.labelText != null ? node.labelText.text.Trim() : string.Empty;

            node.button.onClick.RemoveAllListeners();
            node.button.onClick.AddListener(() => OnStageClicked(stageNum, monsterName));
        }

        int frontierStage = RefreshStageStarsInternal();
        if (mapScrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            float normY = stages.Length > 1
                ? Mathf.Clamp01((float)(frontierStage - 1) / (stages.Length - 1))
                : 0f;
            mapScrollRect.verticalNormalizedPosition = normY;
        }
    }

    private void Update()
    {
        if (frontierTransform != null && frontierTransform.gameObject.activeInHierarchy)
        {
            float pulse = 1f + 0.045f * ((Mathf.Sin(Time.unscaledTime * 3.0f) + 1f) * 0.5f);
            frontierTransform.localScale = frontierBaseScale * pulse;
        }
    }

    public void RefreshStageStars()
    {
        RefreshStageStarsInternal();
    }

    private int RefreshStageStarsInternal()
    {
        if (stages == null) return 1;

        var pdm = PlayerDataManager.EnsureInstance();
        var db = GameDatabase.Instance;
        Sprite litStar = db != null ? db.litStarSprite : null;
        int chapter = Mathf.Max(1, CampaignProgress.SelectedChapter);

        // Reset previous frontier scale before recomputing
        if (frontierTransform != null)
        {
            frontierTransform.localScale = frontierBaseScale;
            frontierTransform = null;
        }

        // Order stages by stageNumber so sequential unlocking is exact regardless of Inspector order
        var orderedIndices = new List<int>(stages.Length);
        for (int i = 0; i < stages.Length; i++) orderedIndices.Add(i);
        orderedIndices.Sort((a, b) =>
        {
            int sa = stages[a].stageNumber > 0 ? stages[a].stageNumber : (a + 1);
            int sb = stages[b].stageNumber > 0 ? stages[b].stageNumber : (b + 1);
            return sa.CompareTo(sb);
        });

        bool chainUnlocked = true;
        int frontierStage = 1;

        for (int k = 0; k < orderedIndices.Count; k++)
        {
            int idx = orderedIndices[k];
            StageNode node = stages[idx];
            if (node.button == null) continue;

            int stageNum = node.stageNumber > 0 ? node.stageNumber : (idx + 1);
            bool unlocked = stageNum <= 1 || chainUnlocked;

            node.button.gameObject.SetActive(unlocked);
            node.button.interactable = unlocked;

            int earned = pdm != null ? pdm.GetStageStars(chapter, stageNum) : 0;
            if (unlocked)
            {
                frontierStage = stageNum;
                if (earned == 0)
                {
                    frontierTransform = node.button.GetComponent<RectTransform>();
                    if (frontierTransform != null) frontierBaseScale = Vector3.one;
                }
            }

            // Next stage is only revealed if this stage is unlocked AND cleared (> 0 stars)
            chainUnlocked = unlocked && earned > 0;

            if (!unlocked) continue;

            Transform starGrp = node.button.transform.Find("StarGrp");
            if (starGrp == null) continue;

            int count = starGrp.childCount;
            if (!defaultUnlitSprites.TryGetValue(stageNum, out var unlitArr) || unlitArr.Length != count)
            {
                unlitArr = new Sprite[count];
                for (int s = 0; s < count; s++)
                {
                    var img = starGrp.GetChild(s).GetComponent<Image>();
                    unlitArr[s] = img != null ? img.sprite : null;
                }
                defaultUnlitSprites[stageNum] = unlitArr;
            }

            for (int s = 0; s < count; s++)
            {
                var img = starGrp.GetChild(s).GetComponent<Image>();
                if (img == null) continue;

                bool lit = s < earned;
                if (lit)
                {
                    if (litStar != null) img.sprite = litStar;
                    img.color = litStar != null ? Color.white : new Color(1f, 0.85f, 0.15f, 1f);
                }
                else
                {
                    if (s < unlitArr.Length && unlitArr[s] != null) img.sprite = unlitArr[s];
                    img.color = Color.white;
                }
            }
        }

        return frontierStage;
    }

    public void OnStageClicked(int stageNumber, string monsterName)
    {
        if (SceneTransitionManager.IsTransitioning)
        {
            return;
        }

        if (AudioManager.Instance != null && clickSound != null)
        {
            AudioManager.Instance.PlayUiClick(clickSound);
        }

        var pdm = PlayerDataManager.EnsureInstance();
        if (pdm == null || !pdm.HasDeployedHero())
        {
            bool hasOwnedHero = pdm?.Data?.ownedHeroes != null && pdm.Data.ownedHeroes.Count > 0;
            ShowFormationAlertPopup(hasOwnedHero);
            return;
        }

        int chapter = Mathf.Max(1, CampaignProgress.SelectedChapter);
        CampaignProgress.SelectedStage = stageNumber;
        CampaignProgress.SelectedStageLabel = string.IsNullOrEmpty(monsterName)
            ? $"Hồi {chapter} - Ải {stageNumber}"
            : $"Hồi {chapter} - Ải {stageNumber}: {monsterName}";

        SceneTransitionManager.LoadScene(combatSceneName, 0.18f, 0.22f);
    }

    private void ShowFormationAlertPopup(bool hasOwnedHero)
    {
        EnsureFormationAlertPopup();
        if (formationAlertPopup == null)
        {
            return;
        }

        if (hasOwnedHero)
        {
            if (alertTitleText != null) alertTitleText.text = "Đội Hình Trống";
            if (alertMessageText != null) alertMessageText.text = "Bạn chưa đưa tướng nào vào đội hình ra trận!\nHãy vào mục Tướng → Xếp Trận để chọn tướng trước khi đi ải.";
            if (alertActionLabel != null) alertActionLabel.text = "Đến Xếp Trận";
            alertTargetScene = "heroscreen";
        }
        else
        {
            if (alertTitleText != null) alertTitleText.text = "Chưa Có Tướng";
            if (alertMessageText != null) alertMessageText.text = "Tài khoản mới chưa sở hữu tướng nào!\nHãy vào Triệu Hồi để chiêu mộ tướng và Xếp Trận trước khi khiêu chiến.";
            if (alertActionLabel != null) alertActionLabel.text = "Đến Triệu Hồi";
            alertTargetScene = "sumscreen";
        }

        formationAlertPopup.transform.SetAsLastSibling();
        formationAlertPopup.SetActive(true);
    }

    private void EnsureFormationAlertPopup()
    {
        if (formationAlertPopup != null)
        {
            return;
        }

        Transform parent = FindSceneUiRoot();
        var font = ResolveReadableUiFont();

        formationAlertPopup = new GameObject("FormationRequiredPopup", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        var ovRt = formationAlertPopup.GetComponent<RectTransform>();
        ovRt.SetParent(parent, false);
        ovRt.anchorMin = Vector2.zero;
        ovRt.anchorMax = Vector2.one;
        ovRt.offsetMin = Vector2.zero;
        ovRt.offsetMax = Vector2.zero;

        var dim = formationAlertPopup.GetComponent<Image>();
        dim.color = new Color(0.02f, 0.03f, 0.06f, 0.78f);
        var bgBtn = formationAlertPopup.GetComponent<Button>();
        bgBtn.transition = Selectable.Transition.None;
        bgBtn.onClick.AddListener(CloseFormationAlertPopup);

        var cardGo = new GameObject("AlertCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        var cardRt = cardGo.GetComponent<RectTransform>();
        cardRt.SetParent(ovRt, false);
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(820f, 450f);
        var cardImg = cardGo.GetComponent<Image>();
        cardImg.color = new Color(0.09f, 0.14f, 0.22f, 0.98f);
        cardGo.GetComponent<Button>().transition = Selectable.Transition.None;

        var borderGo = new GameObject("InnerBorder", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var bRt = borderGo.GetComponent<RectTransform>();
        bRt.SetParent(cardRt, false);
        bRt.anchorMin = Vector2.zero;
        bRt.anchorMax = Vector2.one;
        bRt.offsetMin = new Vector2(8f, 8f);
        bRt.offsetMax = new Vector2(-8f, -8f);
        var bImg = borderGo.GetComponent<Image>();
        bImg.color = new Color(0.86f, 0.68f, 0.28f, 0.14f);
        bImg.raycastTarget = false;

        alertTitleText = CreatePopupLabel(cardRt, "Title", new Vector2(0f, 146f), new Vector2(720f, 64f), 42f, FontStyles.Bold, new Color(1f, 0.85f, 0.36f, 1f), font);
        alertMessageText = CreatePopupLabel(cardRt, "Message", new Vector2(0f, 18f), new Vector2(720f, 160f), 29f, FontStyles.Normal, new Color(0.92f, 0.95f, 1f, 1f), font);
        alertMessageText.textWrappingMode = TextWrappingModes.Normal;

        alertActionLabel = CreatePopupButton(cardRt, "BtnGoTarget", new Vector2(-170f, -142f), new Vector2(290f, 76f), new Color(0.14f, 0.56f, 0.36f, 1f), "Đi Ngay", font, () =>
        {
            if (AudioManager.Instance != null && clickSound != null) AudioManager.Instance.PlayUiClick(clickSound);
            CloseFormationAlertPopup();
            SceneTransitionManager.LoadScene(alertTargetScene, 0.18f, 0.22f);
        });

        CreatePopupButton(cardRt, "BtnClose", new Vector2(170f, -142f), new Vector2(250f, 76f), new Color(0.55f, 0.20f, 0.18f, 1f), "Đóng", font, () =>
        {
            if (AudioManager.Instance != null && clickSound != null) AudioManager.Instance.PlayUiClick(clickSound);
            CloseFormationAlertPopup();
        });

        formationAlertPopup.SetActive(false);
    }

    private Transform FindSceneUiRoot()
    {
        var roots = gameObject.scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            var go = roots[i];
            if (go == null) continue;
            var safe = go.transform.Find("SafeArea");
            if (safe != null) return safe;
            if (go.GetComponent<Canvas>() != null) return go.transform;
        }
        return transform.root;
    }

    private TMP_FontAsset ResolveReadableUiFont()
    {
        var loaded = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (loaded != null) return loaded;
        if (TMP_Settings.defaultFontAsset != null) return TMP_Settings.defaultFontAsset;
        return GetComponentInChildren<TextMeshProUGUI>(true)?.font;
    }

    private void CloseFormationAlertPopup()
    {
        if (formationAlertPopup != null)
        {
            formationAlertPopup.SetActive(false);
        }
    }

    private static TextMeshProUGUI CreatePopupLabel(RectTransform parent, string name, Vector2 pos, Vector2 size, float fontSize, FontStyles style, Color color, TMP_FontAsset font)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.outlineWidth = 0.22f;
        tmp.outlineColor = Color.black;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static TextMeshProUGUI CreatePopupButton(RectTransform parent, string name, Vector2 pos, Vector2 size, Color bgColor, string text, TMP_FontAsset font, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        go.GetComponent<Image>().color = bgColor;
        var btn = go.GetComponent<Button>();
        btn.onClick.AddListener(onClick);

        var lblGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        var lblRt = lblGo.GetComponent<RectTransform>();
        lblRt.SetParent(rt, false);
        lblRt.anchorMin = Vector2.zero;
        lblRt.anchorMax = Vector2.one;
        lblRt.offsetMin = Vector2.zero;
        lblRt.offsetMax = Vector2.zero;
        var tmp = lblGo.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = 30f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.outlineWidth = 0.22f;
        tmp.outlineColor = Color.black;
        tmp.raycastTarget = false;
        return tmp;
    }
}
