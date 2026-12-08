using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Script chuyên trách phát Nhạc Nền (BGM):
/// - Giữ 1 AudioSource riêng chạy lặp liên tục (loop = true) xuyên suốt các scene.
/// - Tự động đồng bộ các object "musicbg" / "MusicCb" khi đổi scene để tránh phát chồng hoặc reset bài đang chạy.
/// </summary>
public class BgmAudioPlayer : MonoBehaviour
{
    private AudioSource bgmSource;
    private float masterBgmVolume = AudioManager.DefaultBgmVolume;
    private float trackScale = 1f;

    public AudioClip CurrentClip => bgmSource != null ? bgmSource.clip : null;
    public AudioSource Source => bgmSource;

    /// <summary>Khởi tạo kênh BGM, gán clip mặc định và phát nếu chưa có nhạc đang chạy.</summary>
    public void Initialize(AudioSource existingSource, AudioClip defaultClip, float initialVolume)
    {
        if (bgmSource == null)
        {
            bgmSource = existingSource != null ? existingSource : GetComponent<AudioSource>();
            if (bgmSource == null)
            {
                bgmSource = gameObject.AddComponent<AudioSource>();
            }
        }

        bgmSource.playOnAwake = false;
        bgmSource.loop = true;
        bgmSource.spatialBlend = 0f;

        if (bgmSource.clip == null && defaultClip != null)
        {
            bgmSource.clip = defaultClip;
        }

        masterBgmVolume = Mathf.Clamp01(initialVolume);
        ApplyVolume();

        if (bgmSource.clip != null && !bgmSource.isPlaying)
        {
            bgmSource.Play();
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    /// <summary>Cập nhật âm lượng tổng của nhạc nền từ AudioManager.</summary>
    public void SetMasterVolume(float volume)
    {
        masterBgmVolume = Mathf.Clamp01(volume);
        ApplyVolume();
    }

    private void ApplyVolume()
    {
        if (bgmSource != null)
        {
            bgmSource.volume = Mathf.Clamp01(masterBgmVolume * trackScale);
        }
    }

    /// <summary>Nếu chưa có nhạc nền nào đang gắn thì nhận clip truyền vào để phát.</summary>
    public void AdoptClipIfNeeded(AudioClip clip)
    {
        if (clip != null && bgmSource != null && bgmSource.clip == null)
        {
            PlayBGM(clip);
        }
    }

    /// <summary>Phát một bài nhạc nền mới; giữ nguyên nếu đúng bài đang phát (trừ khi restartIfSame = true).</summary>
    public void PlayBGM(AudioClip clip, bool restartIfSame = false)
    {
        if (clip == null || bgmSource == null)
        {
            return;
        }

        if (bgmSource.clip == clip && bgmSource.isPlaying && !restartIfSame)
        {
            return;
        }

        bgmSource.clip = clip;
        bgmSource.loop = true;
        ApplyVolume();
        bgmSource.Play();
    }

    /// <summary>Dừng phát nhạc nền hiện tại.</summary>
    public void StopBGM()
    {
        if (bgmSource != null && bgmSource.isPlaying)
        {
            bgmSource.Stop();
        }
    }

    /// <summary>
    /// Khi chuyển scene: đọc AudioClip từ object "musicbg" hoặc "MusicCb" trong scene mới.
    /// Nếu trùng bài đang phát thì giữ nguyên, nếu khác bài (như vào combat) thì đổi bài,
    /// đồng thời tắt AudioSource cục bộ để không bao giờ phát chồng 2 bài nhạc nền.
    /// </summary>
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (bgmSource == null) return;

        AudioSource[] sources = FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
        for (int i = 0; i < sources.Length; i++)
        {
            AudioSource src = sources[i];
            if (src == null || src.gameObject == gameObject)
            {
                continue;
            }

            bool isStandardBgm = src.gameObject.name.Equals("musicbg", System.StringComparison.OrdinalIgnoreCase);
            bool isCombatBgm = src.gameObject.name.Equals("MusicCb", System.StringComparison.OrdinalIgnoreCase);

            if (isStandardBgm || isCombatBgm)
            {
                AudioClip sceneClip = src.clip;
                if (sceneClip == null && src.resource is AudioClip resClip)
                {
                    sceneClip = resClip;
                }

                float targetScale = isCombatBgm ? Mathf.Clamp01(src.volume) : 1f;

                if (sceneClip != null)
                {
                    if (bgmSource.clip == null || !bgmSource.isPlaying || sceneClip != bgmSource.clip)
                    {
                        trackScale = targetScale;
                        PlayBGM(sceneClip);
                    }
                    else
                    {
                        trackScale = targetScale;
                        ApplyVolume();
                    }
                }

                src.Stop();
                src.enabled = false;
            }
        }
    }
}
