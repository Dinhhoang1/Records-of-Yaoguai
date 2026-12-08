using TMPro;
using UnityEngine;

/// <summary>
/// Binds the shared top resource bar (lcvangbvac: VIP, Lực chiến, Vàng/KNB, Bạc)
/// across non-main screens to PlayerDataManager.
/// </summary>
public class SharedResourceBarUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI vipText;
    [SerializeField] private TextMeshProUGUI combatPowerText;
    [SerializeField] private TextMeshProUGUI goldText;
    [SerializeField] private TextMeshProUGUI silverText;

    private void OnEnable()
    {
        PlayerDataManager.OnDataChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        PlayerDataManager.OnDataChanged -= Refresh;
    }

    private void Start()
    {
        Refresh();
    }

    public void Refresh()
    {
        var mgr = PlayerDataManager.EnsureInstance();
        if (mgr == null || mgr.Data == null)
        {
            return;
        }

        PlayerData data = mgr.Data;

        if (vipText != null)
        {
            vipText.text = $"VIP {data.vipLevel}";
        }

        if (combatPowerText != null)
        {
            combatPowerText.text = PlayerData.FormatCompactNumber(data.combatPower);
        }

        if (goldText != null)
        {
            goldText.text = PlayerData.FormatCompactNumber(data.gold);
        }

        if (silverText != null)
        {
            silverText.text = PlayerData.FormatCompactNumber(data.silver);
        }
    }
}
