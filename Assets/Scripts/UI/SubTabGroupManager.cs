using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Manages sub-tab navigation between related screens (e.g. sumscreen/daocuscreen/quascreen
/// or heroscreen/dogiamscreen), highlighting the active sub-tab and transitioning smoothly.
/// </summary>
public class SubTabGroupManager : MonoBehaviour
{
    [Serializable]
    public struct SubTab
    {
        public string targetSceneName;
        public UnityEngine.UI.Button button;
        public UnityEngine.UI.Graphic highlightGraphic;
    }

    [SerializeField] private SubTab[] subTabs;
    [SerializeField] private AudioClip clickSound;
    [SerializeField] private Color activeColor = Color.white;
    [SerializeField] private Color inactiveColor = new Color(0.72f, 0.72f, 0.78f, 0.92f);
    [SerializeField] private float activeScale = 1.07f;

    private void Start()
    {
        if (subTabs == null)
        {
            return;
        }

        string activeScene = SceneManager.GetActiveScene().name;

        for (int i = 0; i < subTabs.Length; i++)
        {
            SubTab tab = subTabs[i];
            bool isCurrent = string.Equals(tab.targetSceneName, activeScene, StringComparison.OrdinalIgnoreCase);

            if (tab.highlightGraphic != null)
            {
                tab.highlightGraphic.color = isCurrent ? activeColor : inactiveColor;
            }

            if (tab.button != null)
            {
                tab.button.transform.localScale = isCurrent ? Vector3.one * activeScale : Vector3.one;

                string target = tab.targetSceneName;
                tab.button.onClick.RemoveAllListeners();
                tab.button.onClick.AddListener(() => OnSubTabClicked(target));
            }
        }
    }

    public void OnSubTabClicked(string targetScene)
    {
        if (SceneTransitionManager.IsTransitioning || string.IsNullOrEmpty(targetScene))
        {
            return;
        }

        if (string.Equals(SceneManager.GetActiveScene().name, targetScene, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (AudioManager.Instance != null && clickSound != null)
        {
            AudioManager.Instance.PlayUiClick(clickSound);
        }

        SceneTransitionManager.LoadScene(targetScene, 0.16f, 0.20f);
    }
}
