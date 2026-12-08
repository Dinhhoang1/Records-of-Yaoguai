using UnityEngine;

/// <summary>
/// Trung tâm điều phối và lưu cấu hình âm lượng toàn game (Singleton + DontDestroyOnLoad):
/// - Lưu / đọc mức âm lượng BgmVolume và SfxVolume qua PlayerPrefs.
/// - Điều phối sang 2 script chuyên trách gắn cùng object: BgmAudioPlayer (nhạc nền) và SfxAudioPlayer (hiệu ứng chung).
/// - Cung cấp hàm kiểm tra chống phát đúp tiếng click UI cho các nút bấm.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public const string BgmVolumeKey = "BGM_VOLUME";
    public const string SfxVolumeKey = "SFX_VOLUME";
    public const float DefaultBgmVolume = 0.62f;
    public const float DefaultSfxVolume = 1.0f;

    public static AudioManager Instance { get; private set; }

    [Header("Tham chiếu Inspector dự phòng (tự truyền xuống Player con)")]
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip defaultBgmClip;

    private BgmAudioPlayer bgmPlayer;
    private SfxAudioPlayer sfxPlayer;

    public float BgmVolume { get; private set; }
    public float SfxVolume { get; private set; }

    /// <summary>
    /// Tự động khởi tạo AudioManager trước khi load scene đầu tiên,
    /// đảm bảo chạy từ bất kỳ scene nào cũng có AudioManager.Instance.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoBootstrap()
    {
        if (Instance != null)
        {
            return;
        }

        var go = new GameObject("AudioManager");
        go.AddComponent<AudioManager>();
    }

    private void Awake()
    {
        // Chống trùng lặp Singleton nếu scene có đặt sẵn AudioManager; giữ lại instance đang chạy để nhạc không bị ngắt.
        if (Instance != null && Instance != this)
        {
            Instance.EnsurePlayers();
            Instance.bgmPlayer.AdoptClipIfNeeded(bgmSource != null ? bgmSource.clip : defaultBgmClip);

            if (gameObject.name.Equals("musicbg", System.StringComparison.OrdinalIgnoreCase))
            {
                if (bgmSource != null) bgmSource.Stop();
                Destroy(gameObject);
            }
            else
            {
                Destroy(this);
            }
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        BgmVolume = PlayerPrefs.GetFloat(BgmVolumeKey, DefaultBgmVolume);
        SfxVolume = PlayerPrefs.GetFloat(SfxVolumeKey, DefaultSfxVolume);
        EnsurePlayers();
    }

    private void EnsurePlayers()
    {
        if (bgmPlayer == null)
        {
            bgmPlayer = GetComponent<BgmAudioPlayer>();
            if (bgmPlayer == null)
            {
                bgmPlayer = gameObject.AddComponent<BgmAudioPlayer>();
            }
            bgmPlayer.Initialize(bgmSource, defaultBgmClip, BgmVolume);
        }

        if (sfxPlayer == null)
        {
            sfxPlayer = GetComponent<SfxAudioPlayer>();
            if (sfxPlayer == null)
            {
                sfxPlayer = gameObject.AddComponent<SfxAudioPlayer>();
            }
            sfxPlayer.Initialize(sfxSource, SfxVolume);
        }
    }

    /// <summary>Phát nhạc nền thông qua BgmAudioPlayer.</summary>
    public void PlayBGM(AudioClip clip, bool restartIfSame = false)
    {
        EnsurePlayers();
        bgmPlayer.PlayBGM(clip, restartIfSame);
    }

    /// <summary>Dừng nhạc nền thông qua BgmAudioPlayer.</summary>
    public void StopBGM()
    {
        if (bgmPlayer != null)
        {
            bgmPlayer.StopBGM();
        }
    }

    /// <summary>
    /// Kiểm tra xem Button có gắn sẵn AudioSource trực tiếp trong Inspector (Button.onClick) hay không.
    /// </summary>
    public static bool HasPersistentAudioSourceListener(UnityEngine.UI.Button btn)
    {
        if (btn == null) return false;
        int count = btn.onClick.GetPersistentEventCount();
        for (int i = 0; i < count; i++)
        {
            if (btn.onClick.GetPersistentTarget(i) is AudioSource)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Tránh phát đúp tiếng click UI khi nút đó đã được xử lý bởi GlobalTapSound hoặc AudioSource gắn trên Inspector.
    /// </summary>
    public static bool ShouldPlayUiClickInCode(AudioClip clip)
    {
        if (clip == null) return false;

        var gts = FindFirstObjectByType<GlobalTapSound>();
        if (gts != null && gts.CanHandleTapSound)
        {
            return false;
        }

        var ev = UnityEngine.EventSystems.EventSystem.current;
        var selectedGo = ev != null ? ev.currentSelectedGameObject : null;
        var btn = selectedGo != null ? selectedGo.GetComponentInParent<UnityEngine.UI.Button>() : null;
        if (btn != null && HasPersistentAudioSourceListener(btn))
        {
            return false;
        }

        return true;
    }

    /// <summary>Phát âm thanh bấm nút UI sau khi kiểm tra chống phát trùng.</summary>
    public void PlayUiClick(AudioClip clip)
    {
        if (ShouldPlayUiClickInCode(clip))
        {
            PlaySFX(clip);
        }
    }

    /// <summary>Phát hiệu ứng ngắn thông qua SfxAudioPlayer.</summary>
    public void PlaySFX(AudioClip clip, float volumeScale = 1f)
    {
        if (clip == null) return;
        EnsurePlayers();
        sfxPlayer.PlaySFX(clip, volumeScale);
    }

    /// <summary>Cập nhật và lưu mức âm lượng nhạc nền (không gọi PlayerPrefs.Save mỗi khung hình kéo slider để tránh khựng FPS).</summary>
    public void SetBGMVolume(float volume)
    {
        BgmVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(BgmVolumeKey, BgmVolume);
        EnsurePlayers();
        bgmPlayer.SetMasterVolume(BgmVolume);
    }

    /// <summary>Cập nhật và lưu mức âm lượng hiệu ứng (SFX).</summary>
    public void SetSFXVolume(float volume)
    {
        SfxVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(SfxVolumeKey, SfxVolume);
        EnsurePlayers();
        sfxPlayer.SetMasterVolume(SfxVolume);
    }
}
