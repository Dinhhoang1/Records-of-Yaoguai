using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Controls the loading progress sequence, subtle title/button animations,
/// and smooth scene transition into the main screen.
/// </summary>
public class LoadingManager : MonoBehaviour
{
    [Header("Loading Bar")]
    [SerializeField] private GameObject loadingBarRoot;
    [SerializeField] private UnityEngine.UI.Image progressFillImage;
    [SerializeField] private TextMeshProUGUI loadingText;
    [SerializeField] private float simulatedLoadDuration = 2.0f;

    [Header("Enter Game Button")]
    [SerializeField] private UnityEngine.UI.Button enterGameButton;
    [SerializeField] private CanvasGroup enterButtonCanvasGroup;

    [Header("Title & Transition")]
    [SerializeField] private RectTransform gameTitleRect;
    [SerializeField] private CanvasGroup fadeOverlay;
    [SerializeField] private string nextSceneName = "mainscreen";
    [SerializeField] private float fadeDuration = 0.35f;

    [Header("Audio")]
    [SerializeField] private AudioClip clickSound;

    private bool isTransitioning;

    private void Awake()
    {
        Application.targetFrameRate = 60;
    }

    private void Start()
    {
        if (enterGameButton != null)
        {
            enterGameButton.gameObject.SetActive(false);
            enterGameButton.onClick.RemoveAllListeners();
            enterGameButton.onClick.AddListener(OnEnterGameClicked);
        }

        if (loadingBarRoot != null)
        {
            loadingBarRoot.SetActive(true);
        }

        if (progressFillImage != null)
        {
            progressFillImage.type = UnityEngine.UI.Image.Type.Filled;
            progressFillImage.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            progressFillImage.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
            progressFillImage.fillAmount = 0f;
        }

        if (fadeOverlay != null)
        {
            fadeOverlay.alpha = 1f;
            fadeOverlay.blocksRaycasts = false;
        }

        StartCoroutine(RunLoadingSequence());
    }

    private IEnumerator RunLoadingSequence()
    {
        // Fade in from black when scene starts
        if (fadeOverlay != null)
        {
            yield return FadeCanvasGroup(fadeOverlay, 1f, 0f, 0.3f);
        }

        float elapsed = 0f;
        float duration = Mathf.Max(0.4f, simulatedLoadDuration);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float normalized = Mathf.Clamp01(elapsed / duration);
            // Smooth ease-out curve for natural loading feel
            float eased = 1f - Mathf.Pow(1f - normalized, 2.2f);

            UpdateProgressUI(eased);
            yield return null;
        }

        UpdateProgressUI(1f);
        yield return new WaitForSecondsRealtime(0.15f);

        if (loadingBarRoot != null)
        {
            loadingBarRoot.SetActive(false);
        }

        ShowEnterButton();
    }

    private void UpdateProgressUI(float progress)
    {
        if (progressFillImage != null)
        {
            progressFillImage.fillAmount = progress;
        }

        if (loadingText != null)
        {
            int percent = Mathf.RoundToInt(progress * 100f);
            int dotCount = ((int)(Time.unscaledTime * 3f) % 3) + 1;
            string dots = new string('.', dotCount);
            loadingText.text = $"Loading{dots} {percent}%";
        }
    }

    private void ShowEnterButton()
    {
        if (enterGameButton == null)
        {
            return;
        }

        enterGameButton.gameObject.SetActive(true);
        enterGameButton.interactable = true;

        if (enterButtonCanvasGroup != null)
        {
            enterButtonCanvasGroup.alpha = 0f;
            StartCoroutine(FadeCanvasGroup(enterButtonCanvasGroup, 0f, 1f, 0.35f));
        }
    }

    private void OnEnterGameClicked()
    {
        if (isTransitioning)
        {
            return;
        }

        isTransitioning = true;
        if (enterGameButton != null)
        {
            enterGameButton.interactable = false;
        }

        if (AudioManager.Instance != null && clickSound != null)
        {
            AudioManager.Instance.PlayUiClick(clickSound);
        }

        StartCoroutine(TransitionToNextScene());
    }

    private IEnumerator TransitionToNextScene()
    {
        if (fadeOverlay != null)
        {
            fadeOverlay.blocksRaycasts = true;
            yield return FadeCanvasGroup(fadeOverlay, fadeOverlay.alpha, 1f, fadeDuration);
        }

        if (!Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            Debug.LogError($"[LoadingManager] Scene '{nextSceneName}' cannot be loaded. Check Build Settings.");
            isTransitioning = false;
            if (enterGameButton != null)
            {
                enterGameButton.interactable = true;
            }
            if (fadeOverlay != null)
            {
                fadeOverlay.alpha = 0f;
                fadeOverlay.blocksRaycasts = false;
            }
            yield break;
        }

        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(nextSceneName);
        while (asyncLoad != null && !asyncLoad.isDone)
        {
            yield return null;
        }
    }

    private static IEnumerator FadeCanvasGroup(CanvasGroup group, float from, float to, float duration)
    {
        if (group == null)
        {
            yield break;
        }

        if (duration <= 0f)
        {
            group.alpha = to;
            yield break;
        }

        float elapsed = 0f;
        group.alpha = from;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        group.alpha = to;
    }
}
