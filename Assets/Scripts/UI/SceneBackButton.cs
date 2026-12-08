using UnityEngine;

/// <summary>
/// Reusable back button handler that plays click SFX and transitions smoothly to a target scene.
/// </summary>
public class SceneBackButton : MonoBehaviour
{
    [SerializeField] private string targetSceneName = "phubanscreen";
    [SerializeField] private AudioClip clickSound;

    private void Awake()
    {
        var btn = GetComponent<UnityEngine.UI.Button>();
        if (btn != null)
        {
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(OnBackClicked);
        }
    }

    public void OnBackClicked()
    {
        if (SceneTransitionManager.IsTransitioning)
        {
            return;
        }

        if (AudioManager.Instance != null && clickSound != null)
        {
            AudioManager.Instance.PlayUiClick(clickSound);
        }

        SceneTransitionManager.LoadScene(targetSceneName, 0.16f, 0.20f);
    }
}
