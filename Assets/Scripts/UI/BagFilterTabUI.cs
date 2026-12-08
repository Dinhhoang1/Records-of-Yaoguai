using UnityEngine;

/// <summary>
/// Highlights the selected filter tab on bagscreen (Tất Cả / Vật Phẩm / Nguyên Liệu).
/// </summary>
public class BagFilterTabUI : MonoBehaviour
{
    [SerializeField] private UnityEngine.UI.Button[] filterButtons;
    [SerializeField] private AudioClip clickSound;
    [SerializeField] private Color activeColor = Color.white;
    [SerializeField] private Color inactiveColor = new Color(0.68f, 0.68f, 0.74f, 0.90f);
    [SerializeField] private float activeScale = 1.08f;

    public int ActiveTabIndex { get; private set; }
    public event System.Action<int> OnTabChanged;

    private void Start()
    {
        if (filterButtons == null || filterButtons.Length == 0)
        {
            return;
        }

        for (int i = 0; i < filterButtons.Length; i++)
        {
            if (filterButtons[i] == null) continue;
            int idx = i;
            filterButtons[i].onClick.RemoveAllListeners();
            filterButtons[i].onClick.AddListener(() => SelectTab(idx, true));
        }

        SelectTab(0, false);
    }

    public void SelectTab(int index, bool playSound)
    {
        ActiveTabIndex = index;

        if (playSound && AudioManager.Instance != null && clickSound != null)
        {
            AudioManager.Instance.PlayUiClick(clickSound);
        }

        for (int i = 0; i < filterButtons.Length; i++)
        {
            if (filterButtons[i] == null) continue;
            bool selected = (i == index);
            filterButtons[i].transform.localScale = selected ? Vector3.one * activeScale : Vector3.one;
            var img = filterButtons[i].GetComponent<UnityEngine.UI.Image>();
            if (img != null)
            {
                img.color = selected ? activeColor : inactiveColor;
            }
        }

        OnTabChanged?.Invoke(index);
    }
}
