using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Persistent singleton providing smooth fade-out / async-load / fade-in scene transitions.
/// Auto-initializes at runtime so any scene can trigger smooth transitions without scene setup.
/// </summary>
public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance { get; private set; }

    private CanvasGroup fadeGroup;
    private bool isTransitioning;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        EnsureInstance();
    }

    public static SceneTransitionManager EnsureInstance()
    {
        if (Instance != null)
        {
            return Instance;
        }

        var go = new GameObject("SceneTransitionManager");
        Instance = go.AddComponent<SceneTransitionManager>();
        DontDestroyOnLoad(go);
        Instance.BuildOverlay();
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        if (fadeGroup == null)
        {
            BuildOverlay();
        }
    }

    private void BuildOverlay()
    {
        var canvasGo = new GameObject("TransitionCanvas", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);

        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 9999;

        var imgGo = new GameObject("FadeOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image), typeof(CanvasGroup));
        imgGo.transform.SetParent(canvasGo.transform, false);

        var rt = imgGo.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var img = imgGo.GetComponent<UnityEngine.UI.Image>();
        img.color = Color.black;
        img.raycastTarget = true;

        fadeGroup = imgGo.GetComponent<CanvasGroup>();
        fadeGroup.alpha = 0f;
        fadeGroup.blocksRaycasts = false;
    }

    public static bool IsTransitioning => Instance != null && Instance.isTransitioning;

    public static void LoadScene(string sceneName, float fadeOutDuration = 0.18f, float fadeInDuration = 0.22f)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogWarning($"[SceneTransitionManager] Scene '{sceneName}' is not in Build Settings.");
            return;
        }

        var mgr = EnsureInstance();
        if (mgr.isTransitioning)
        {
            return;
        }

        mgr.StartCoroutine(mgr.TransitionRoutine(sceneName, fadeOutDuration, fadeInDuration));
    }

    private IEnumerator TransitionRoutine(string sceneName, float fadeOutDuration, float fadeInDuration)
    {
        isTransitioning = true;
        fadeGroup.blocksRaycasts = true;

        yield return Fade(0f, 1f, fadeOutDuration);

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        while (op != null && !op.isDone)
        {
            yield return null;
        }

        // Let the new scene run Start() and layout before revealing
        yield return null;

        yield return Fade(1f, 0f, fadeInDuration);

        fadeGroup.blocksRaycasts = false;
        isTransitioning = false;
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        if (fadeGroup == null)
        {
            yield break;
        }

        if (duration <= 0f)
        {
            fadeGroup.alpha = to;
            yield break;
        }

        float elapsed = 0f;
        fadeGroup.alpha = from;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            fadeGroup.alpha = Mathf.Lerp(from, to, t);
            yield return null;
        }

        fadeGroup.alpha = to;
    }
}
