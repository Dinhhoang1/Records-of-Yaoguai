using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Manages basic UI wiring on UICombat: displays stage name, Pause/Resume timeScale,
/// 1x/2x combat speed toggle, Skip -> Victory Result popup, and returning cleanly to the stage map.
/// </summary>
public class CombatSceneUI : MonoBehaviour
{
    [Header("HUD")]
    [SerializeField] private TextMeshProUGUI stageNameText;
    [SerializeField] private GameObject pausePopup;

    [Header("Buttons")]
    [SerializeField] private UnityEngine.UI.Button pauseButton;
    [SerializeField] private UnityEngine.UI.Button continueButton;
    [SerializeField] private UnityEngine.UI.Button closePauseButton;
    [SerializeField] private UnityEngine.UI.Button backToMapButton;
    [SerializeField] private UnityEngine.UI.Button speedButton;
    [SerializeField] private TextMeshProUGUI speedLabel;

    [Header("Skip & Result")]
    [SerializeField] private UnityEngine.UI.Button skipButton;
    [SerializeField] private GameObject resultPopup;
    [SerializeField] private RectTransform resultBoxTransform;
    [SerializeField] private UnityEngine.UI.Button closeResultButton;
    [SerializeField] private AudioClip victorySound;
    [SerializeField] private AudioClip defeatSound;

    [Header("Audio & Scene")]
    [SerializeField] private AudioClip clickSound;
    [SerializeField] private string stageMapSceneName = "MHoi1";

    private BattleController battleController;
    private bool isPaused;
    private bool isFastSpeed;
    private Coroutine resultAnimRoutine;

    private void Start()
    {
        Time.timeScale = 1f;

        if (stageNameText != null && !string.IsNullOrEmpty(CampaignProgress.SelectedStageLabel))
        {
            stageNameText.text = CampaignProgress.SelectedStageLabel;
        }

        if (pausePopup != null)
        {
            pausePopup.SetActive(false);
        }

        if (resultPopup != null)
        {
            resultPopup.SetActive(false);
        }

        if (pauseButton != null)
        {
            pauseButton.onClick.RemoveAllListeners();
            pauseButton.onClick.AddListener(OpenPause);
        }

        if (continueButton != null)
        {
            continueButton.onClick.RemoveAllListeners();
            continueButton.onClick.AddListener(ClosePause);
        }

        if (closePauseButton != null)
        {
            closePauseButton.onClick.RemoveAllListeners();
            closePauseButton.onClick.AddListener(ClosePause);
        }

        if (backToMapButton != null)
        {
            backToMapButton.onClick.RemoveAllListeners();
            backToMapButton.onClick.AddListener(OnBackToMapClicked);
        }

        if (speedButton != null)
        {
            speedButton.onClick.RemoveAllListeners();
            speedButton.onClick.AddListener(ToggleSpeed);
        }

        if (skipButton != null)
        {
            skipButton.onClick.RemoveAllListeners();
            skipButton.onClick.AddListener(OnSkipClicked);
        }

        if (closeResultButton != null)
        {
            closeResultButton.onClick.RemoveAllListeners();
            closeResultButton.onClick.AddListener(OnCloseResultClicked);
        }

        UpdateSpeedVisual();

        battleController = GetComponent<BattleController>() ?? gameObject.AddComponent<BattleController>();
        battleController.BeginBattle(this);
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    public void OpenPause()
    {
        PlayClick();
        isPaused = true;
        Time.timeScale = 0f;
        if (pausePopup != null)
        {
            pausePopup.SetActive(true);
        }
    }

    public void ClosePause()
    {
        PlayClick();
        isPaused = false;
        Time.timeScale = isFastSpeed ? 2f : 1f;
        if (pausePopup != null)
        {
            pausePopup.SetActive(false);
        }
    }

    public void ToggleSpeed()
    {
        PlayClick();
        isFastSpeed = !isFastSpeed;
        if (!isPaused)
        {
            Time.timeScale = isFastSpeed ? 2f : 1f;
        }
        UpdateSpeedVisual();
    }

    public void OnSkipClicked()
    {
        PlayClick();
        if (battleController != null)
        {
            battleController.SkipToResult();
        }
        else
        {
            OpenResultPopup();
        }
    }

    public void ShowBattleResult(BattleOutcome outcome)
    {
        OpenResultPopupInternal(outcome);
    }

    public void OpenResultPopup()
    {
        OpenResultPopupInternal(battleController != null ? battleController.CurrentOutcome : null);
    }

    private void OpenResultPopupInternal(BattleOutcome outcome)
    {
        if (resultPopup == null || SceneTransitionManager.IsTransitioning)
        {
            return;
        }

        if (pausePopup != null && pausePopup.activeSelf)
        {
            pausePopup.SetActive(false);
        }

        isPaused = false;
        Time.timeScale = 1f;

        bool won = outcome == null || outcome.playerWon;
        if (won && CampaignProgress.SelectedStage >= 10)
        {
            CampaignProgress.CompleteChapter(CampaignProgress.SelectedChapter);
        }

        AudioClip sfx = won
            ? (victorySound != null ? victorySound : clickSound)
            : (defeatSound != null ? defeatSound : clickSound);
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopBGM();
            if (sfx != null)
            {
                AudioManager.Instance.PlaySFX(sfx);
            }
        }

        resultPopup.SetActive(true);

        if (resultAnimRoutine != null)
        {
            StopCoroutine(resultAnimRoutine);
        }

        if (resultBoxTransform != null)
        {
            resultAnimRoutine = StartCoroutine(AnimateResultOpen());
        }
    }

    public void OnCloseResultClicked()
    {
        OnBackToMapClicked();
    }

    private IEnumerator AnimateResultOpen()
    {
        float dur = 0.24f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(elapsed / dur);
            float scale = Mathf.Lerp(0.80f, 1.0f, Mathf.SmoothStep(0f, 1f, p));
            resultBoxTransform.localScale = Vector3.one * scale;
            yield return null;
        }

        resultBoxTransform.localScale = Vector3.one;
    }

    private void UpdateSpeedVisual()
    {
        if (speedLabel != null)
        {
            speedLabel.text = isFastSpeed ? "x2" : "x1";
            speedLabel.color = isFastSpeed ? new Color(1f, 0.86f, 0.35f, 1f) : Color.white;
        }

        if (speedButton != null)
        {
            var img = speedButton.GetComponent<UnityEngine.UI.Image>();
            if (img != null)
            {
                img.color = isFastSpeed ? new Color(1f, 0.90f, 0.55f, 1f) : Color.white;
            }
        }
    }

    public void OnBackToMapClicked()
    {
        if (SceneTransitionManager.IsTransitioning)
        {
            return;
        }

        isPaused = false;
        isFastSpeed = false;
        Time.timeScale = 1f;
        PlayClick();

        SceneTransitionManager.LoadScene(stageMapSceneName, 0.16f, 0.20f);
    }

    private void PlayClick()
    {
        if (AudioManager.Instance != null && clickSound != null)
        {
            AudioManager.Instance.PlayUiClick(clickSound);
        }
    }
}
