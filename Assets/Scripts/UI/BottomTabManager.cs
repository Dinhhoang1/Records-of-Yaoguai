using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Shared bottom navigation bar controller across main screens.
/// Highlights the active tab's border glow, enlarges/lifts its icon, and loads target scenes.
/// </summary>
public class BottomTabManager : MonoBehaviour
{
    [Serializable]
    public struct TabSlot
    {
        public string targetSceneName;
        public UnityEngine.UI.Button button;
        public GameObject activeGlow;
        public RectTransform iconTransform;
    }

    [Header("Tabs")]
    [SerializeField] private TabSlot[] tabs;
    [SerializeField] private AudioClip tabClickSound;

    [Header("Active Tab Visual")]
    [SerializeField] private float activeIconScale = 1.07f;
    [SerializeField] private float activeIconLiftY = 4f;
    [SerializeField] private float glowMinAlpha = 0.38f;
    [SerializeField] private float glowMaxAlpha = 0.62f;
    [SerializeField] private float glowPulseSpeed = 2.2f;

    private UnityEngine.UI.Image activeGlowImage;
    private Color activeGlowBaseColor = new Color(1f, 0.86f, 0.48f, 0.5f);

    private void Start()
    {
        if (tabs == null || tabs.Length == 0)
        {
            AutoDiscoverTabs();
        }

        string activeScene = SceneManager.GetActiveScene().name;
        string highlightedScene = ResolveHighlightedTabScene(activeScene);

        for (int i = 0; i < tabs.Length; i++)
        {
            TabSlot slot = tabs[i];
            bool isCurrent = string.Equals(slot.targetSceneName, highlightedScene, StringComparison.OrdinalIgnoreCase);

            if (slot.activeGlow != null)
            {
                slot.activeGlow.SetActive(isCurrent);
                if (isCurrent)
                {
                    activeGlowImage = slot.activeGlow.GetComponent<UnityEngine.UI.Image>();
                    if (activeGlowImage != null)
                    {
                        activeGlowBaseColor = activeGlowImage.color;
                    }
                }
            }

            if (slot.iconTransform != null)
            {
                if (isCurrent)
                {
                    slot.iconTransform.localScale = Vector3.one * activeIconScale;
                    Vector2 pos = slot.iconTransform.anchoredPosition;
                    slot.iconTransform.anchoredPosition = new Vector2(pos.x, pos.y + activeIconLiftY);
                }
                else
                {
                    slot.iconTransform.localScale = Vector3.one;
                }
            }

            if (slot.button != null)
            {
                string sceneTarget = slot.targetSceneName;
                slot.button.onClick.RemoveAllListeners();
                slot.button.onClick.AddListener(() => OnTabClicked(sceneTarget));
            }
        }
    }

    private void Update()
    {
        if (activeGlowImage != null)
        {
            float pulse = (Mathf.Sin(Time.unscaledTime * glowPulseSpeed) + 1f) * 0.5f;
            Color c = activeGlowBaseColor;
            c.a = Mathf.Lerp(glowMinAlpha, glowMaxAlpha, pulse);
            activeGlowImage.color = c;
        }
    }

    private void AutoDiscoverTabs()
    {
        tabs = new[]
        {
            BuildTab("bt1", "mainscreen", "mainscreen", "Borderglow"),
            BuildTab("bt2", "heroscreen", "hero", "borderglow2"),
            BuildTab("bt3", "phubanscreen", "phuban", "borderglow3"),
            BuildTab("bt4", "bagscreen", "bag", "borderglow4"),
            BuildTab("bt5", "sumscreen", "sum", "borderglow5")
        };
    }

    private TabSlot BuildTab(string containerName, string targetScene, string iconName, string glowName)
    {
        Transform container = transform.Find(containerName);
        if (container == null)
        {
            return new TabSlot { targetSceneName = targetScene };
        }

        UnityEngine.UI.Button btn = container.GetComponent<UnityEngine.UI.Button>();
        if (btn == null)
        {
            btn = container.GetComponentInChildren<UnityEngine.UI.Button>(true);
        }

        Transform iconTf = container.Find(iconName);
        Transform glowTf = container.Find(glowName);
        if (glowTf == null)
        {
            glowTf = container.Find("Borderglow");
        }

        return new TabSlot
        {
            targetSceneName = targetScene,
            button = btn,
            activeGlow = glowTf != null ? glowTf.gameObject : null,
            iconTransform = iconTf != null ? iconTf.GetComponent<RectTransform>() : null
        };
    }

    private static string ResolveHighlightedTabScene(string activeScene)
    {
        switch (activeScene)
        {
            case "dogiamscreen":
            case "updatehero":
                return "heroscreen";
            case "MHoi1":
                return "phubanscreen";
            case "daocuscreen":
            case "quascreen":
                return "sumscreen";
            default:
                return activeScene;
        }
    }

    public void OnTabClicked(string targetScene)
    {
        if (SceneTransitionManager.IsTransitioning || string.IsNullOrEmpty(targetScene))
        {
            return;
        }

        string current = SceneManager.GetActiveScene().name;
        if (string.Equals(current, targetScene, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (AudioManager.Instance != null && tabClickSound != null)
        {
            AudioManager.Instance.PlayUiClick(tabClickSound);
        }

        SceneTransitionManager.LoadScene(targetScene, 0.16f, 0.20f);
    }
}
