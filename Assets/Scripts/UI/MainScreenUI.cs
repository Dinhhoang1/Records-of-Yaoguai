using UnityEngine;

/// <summary>
/// Handles non-data UI behavior on mainscreen: Settings popup, BGM/SFX volume sliders
/// synced with AudioManager/PlayerPrefs, and EXP bar setup ready for future player data.
/// </summary>
public class MainScreenUI : MonoBehaviour
{
    [Header("Settings Popup")]
    [SerializeField] private GameObject settingPopup;
    [SerializeField] private GameObject dimBackdrop;
    [SerializeField] private UnityEngine.UI.Button openSettingButton;
    [SerializeField] private UnityEngine.UI.Button closeSettingButton;
    [SerializeField] private UnityEngine.UI.Button backdropCloseButton;

    [Header("Audio Sliders")]
    [SerializeField] private UnityEngine.UI.Slider bgmSlider;
    [SerializeField] private UnityEngine.UI.Slider sfxSlider;
    [SerializeField] private AudioSource fallbackSceneMusic;
    [SerializeField] private AudioSource fallbackTapAudioSource;
    [SerializeField] private AudioClip clickSound;

    [Header("HUD Preparation")]
    [SerializeField] private UnityEngine.UI.Image expBarFill;

    [Header("Player HUD")]
    [SerializeField] private TMPro.TextMeshProUGUI playerNameText;
    [SerializeField] private TMPro.TextMeshProUGUI playerLevelText;
    [SerializeField] private TMPro.TextMeshProUGUI combatPowerText;
    [SerializeField] private TMPro.TextMeshProUGUI staminaText;
    [SerializeField] private TMPro.TextMeshProUGUI activityText;
    [SerializeField] private TMPro.TextMeshProUGUI silverText;
    [SerializeField] private TMPro.TextMeshProUGUI goldText;

    [Header("Starter Onboarding Popup")]
    [SerializeField] private GameObject starterOnboardingPopup;
    [SerializeField] private TMPro.TMP_InputField starterNameInput;
    [SerializeField] private TMPro.TextMeshProUGUI starterErrorText;
    [SerializeField] private UnityEngine.UI.Button starterConfirmButton;

    private void OnEnable()
    {
        PlayerDataManager.OnDataChanged += RefreshPlayerHUD;
        RefreshPlayerHUD();
    }

    private void OnDisable()
    {
        PlayerDataManager.OnDataChanged -= RefreshPlayerHUD;
    }

    private void Start()
    {
        if (expBarFill != null)
        {
            expBarFill.type = UnityEngine.UI.Image.Type.Filled;
            expBarFill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            expBarFill.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
        }

        SetSettingOpen(false);
        WireButtons();
        InitializeAudioSliders();
        RefreshPlayerHUD();
        InitializeStarterOnboarding();
    }

    private void InitializeStarterOnboarding()
    {
        var mgr = PlayerDataManager.EnsureInstance();
        if (starterOnboardingPopup == null)
        {
            var roots = gameObject.scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] == null) continue;
                Transform found = roots[i].transform.Find("StarterOnboardingPopup");
                if (found != null) { starterOnboardingPopup = found.gameObject; break; }
            }
        }
        if (starterOnboardingPopup == null) return;

        if (starterNameInput == null)
            starterNameInput = starterOnboardingPopup.transform.Find("StarterBox/NameInputField")?.GetComponent<TMPro.TMP_InputField>();
        if (starterErrorText == null)
            starterErrorText = starterOnboardingPopup.transform.Find("StarterBox/ErrorText")?.GetComponent<TMPro.TextMeshProUGUI>();
        if (starterConfirmButton == null)
            starterConfirmButton = starterOnboardingPopup.transform.Find("StarterBox/ConfirmButton")?.GetComponent<UnityEngine.UI.Button>();

        bool needsSetup = mgr != null && mgr.Data != null && !mgr.Data.hasCompletedStarterSetup;
        starterOnboardingPopup.SetActive(needsSetup);
        if (!needsSetup) return;

        if (starterErrorText != null) starterErrorText.text = string.Empty;
        if (starterNameInput != null)
        {
            starterNameInput.text = string.Empty;
            starterNameInput.onSubmit.RemoveAllListeners();
            starterNameInput.onSubmit.AddListener(_ => OnStarterConfirmClicked());
        }
        if (starterConfirmButton != null)
        {
            starterConfirmButton.onClick.RemoveAllListeners();
            starterConfirmButton.onClick.AddListener(OnStarterConfirmClicked);
        }
    }

    public void OnStarterConfirmClicked()
    {
        PlayClickSound();
        var mgr = PlayerDataManager.EnsureInstance();
        if (mgr == null) return;

        string entered = starterNameInput != null ? starterNameInput.text : string.Empty;
        if (!mgr.CompleteStarterSetup(entered))
        {
            if (starterErrorText != null)
            {
                starterErrorText.text = "Vui lòng nhập tên trước khi vào game!";
            }
            return;
        }

        if (starterErrorText != null) starterErrorText.text = string.Empty;
        if (starterOnboardingPopup != null) starterOnboardingPopup.SetActive(false);
        RefreshPlayerHUD();
    }

    public void RefreshPlayerHUD()
    {
        var mgr = PlayerDataManager.EnsureInstance();
        if (mgr == null)
        {
            return;
        }

        PlayerData data = mgr.Data;
        if (data == null)
        {
            return;
        }

        if (playerNameText != null)
        {
            playerNameText.text = data.playerName;
        }

        if (playerLevelText != null)
        {
            playerLevelText.text = data.level.ToString();
        }

        if (expBarFill != null)
        {
            expBarFill.fillAmount = mgr.GetExpNormalized();
        }

        if (combatPowerText != null)
        {
            combatPowerText.text = data.combatPower.ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '.');
        }

        if (staminaText != null)
        {
            staminaText.text = $"{data.stamina}/{data.maxStamina}";
        }

        if (activityText != null)
        {
            activityText.text = $"{data.activity}/{data.maxActivity}";
        }

        if (silverText != null)
        {
            silverText.text = PlayerData.FormatCompactNumber(data.silver);
        }

        if (goldText != null)
        {
            goldText.text = PlayerData.FormatCompactNumber(data.gold);
        }
    }

    private void WireButtons()
    {
        if (openSettingButton != null)
        {
            openSettingButton.onClick.RemoveAllListeners();
            openSettingButton.onClick.AddListener(OpenSettings);
        }

        if (closeSettingButton != null)
        {
            closeSettingButton.onClick.RemoveAllListeners();
            closeSettingButton.onClick.AddListener(CloseSettings);
        }

        if (backdropCloseButton != null)
        {
            backdropCloseButton.onClick.RemoveAllListeners();
            backdropCloseButton.onClick.AddListener(CloseSettings);
        }
    }

    /// <summary>Khởi tạo giá trị thanh trượt âm lượng đồng bộ với AudioManager / PlayerPrefs.</summary>
    private void InitializeAudioSliders()
    {
        float bgmVol = AudioManager.Instance != null
            ? AudioManager.Instance.BgmVolume
            : PlayerPrefs.GetFloat(AudioManager.BgmVolumeKey, AudioManager.DefaultBgmVolume);

        float sfxVol = AudioManager.Instance != null
            ? AudioManager.Instance.SfxVolume
            : PlayerPrefs.GetFloat(AudioManager.SfxVolumeKey, AudioManager.DefaultSfxVolume);

        // Dùng SetValueWithoutNotify để tránh kích hoạt lại OnValueChanged khi vừa gán giá trị ban đầu.
        if (bgmSlider != null)
        {
            bgmSlider.SetValueWithoutNotify(bgmVol);
            bgmSlider.onValueChanged.RemoveAllListeners();
            bgmSlider.onValueChanged.AddListener(OnBgmVolumeChanged);
        }

        if (sfxSlider != null)
        {
            sfxSlider.SetValueWithoutNotify(sfxVol);
            sfxSlider.onValueChanged.RemoveAllListeners();
            sfxSlider.onValueChanged.AddListener(OnSfxVolumeChanged);
        }

        ApplyFallbackVolumes(bgmVol, sfxVol);
    }

    public void OpenSettings()
    {
        PlayClickSound();

        if (bgmSlider != null && AudioManager.Instance != null)
        {
            bgmSlider.SetValueWithoutNotify(AudioManager.Instance.BgmVolume);
        }

        if (sfxSlider != null && AudioManager.Instance != null)
        {
            sfxSlider.SetValueWithoutNotify(AudioManager.Instance.SfxVolume);
        }

        SetSettingOpen(true);
    }

    public void CloseSettings()
    {
        PlayClickSound();
        SetSettingOpen(false);
    }

    private void SetSettingOpen(bool isOpen)
    {
        if (dimBackdrop != null)
        {
            dimBackdrop.SetActive(isOpen);
        }

        if (settingPopup != null)
        {
            settingPopup.SetActive(isOpen);
        }
    }

    private void OnBgmVolumeChanged(float value)
    {
        float clamped = Mathf.Clamp01(value);
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetBGMVolume(clamped);
        }
        else
        {
            PlayerPrefs.SetFloat(AudioManager.BgmVolumeKey, clamped);
        }

        ApplyFallbackVolumes(clamped, sfxSlider != null ? sfxSlider.value : AudioManager.DefaultSfxVolume);
    }

    private void OnSfxVolumeChanged(float value)
    {
        float clamped = Mathf.Clamp01(value);
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetSFXVolume(clamped);
        }
        else
        {
            PlayerPrefs.SetFloat(AudioManager.SfxVolumeKey, clamped);
        }

        ApplyFallbackVolumes(bgmSlider != null ? bgmSlider.value : AudioManager.DefaultBgmVolume, clamped);
    }

    private void ApplyFallbackVolumes(float bgmVol, float sfxVol)
    {
        if (fallbackSceneMusic != null && fallbackSceneMusic.enabled)
        {
            fallbackSceneMusic.volume = bgmVol;
        }

        if (fallbackTapAudioSource != null)
        {
            fallbackTapAudioSource.volume = sfxVol;
        }
    }

    private void PlayClickSound()
    {
        if (clickSound == null)
        {
            return;
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayUiClick(clickSound);
        }
        else if (fallbackTapAudioSource != null && AudioManager.ShouldPlayUiClickInCode(clickSound))
        {
            fallbackTapAudioSource.PlayOneShot(clickSound, PlayerPrefs.GetFloat(AudioManager.SfxVolumeKey, AudioManager.DefaultSfxVolume));
        }
    }
}
