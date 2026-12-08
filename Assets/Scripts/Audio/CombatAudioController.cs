using UnityEngine;

/// <summary>
/// Script chuyên trách âm thanh trong Chiến Đấu (Combat):
/// - Tự quản lý AudioSource riêng cho tiếng đánh thường / tuyệt kỹ.
/// - Tự động đồng bộ trạng thái Pause/UnPause và tốc độ phát (x1 / x2) theo Time.timeScale.
/// - Lấy mức âm lượng chung từ AudioManager.Instance.SfxVolume.
/// </summary>
public class CombatAudioController : MonoBehaviour
{
    private AudioSource combatSfxSource;
    private float volumeScale = 0.42f;
    private bool wasPausedByTimeScale;

    /// <summary>Khởi tạo AudioSource riêng cho trận đấu với hệ số âm lượng mặc định.</summary>
    public void Initialize(float combatSfxVolumeScale)
    {
        volumeScale = Mathf.Clamp01(combatSfxVolumeScale);
        EnsureAudioSource();
    }

    private void EnsureAudioSource()
    {
        if (combatSfxSource != null) return;
        combatSfxSource = gameObject.GetComponent<AudioSource>();
        if (combatSfxSource == null)
        {
            combatSfxSource = gameObject.AddComponent<AudioSource>();
        }
        combatSfxSource.playOnAwake = false;
        combatSfxSource.loop = false;
        combatSfxSource.spatialBlend = 0f;
    }

    private void Update()
    {
        if (combatSfxSource == null) return;

        // Đồng bộ trạng thái tạm dừng và tốc độ x1/x2 của âm thanh kỹ năng theo Time.timeScale.
        bool pausedNow = Time.timeScale <= 0.001f;
        if (pausedNow && !wasPausedByTimeScale && combatSfxSource.isPlaying)
        {
            combatSfxSource.Pause();
            wasPausedByTimeScale = true;
        }
        else if (!pausedNow && wasPausedByTimeScale)
        {
            combatSfxSource.UnPause();
            wasPausedByTimeScale = false;
        }

        if (!pausedNow && combatSfxSource.isPlaying)
        {
            combatSfxSource.pitch = Mathf.Clamp(Time.timeScale, 0.5f, 2f);
            float sfxVol = AudioManager.Instance != null ? AudioManager.Instance.SfxVolume : 1f;
            combatSfxSource.volume = Mathf.Clamp01(sfxVol * volumeScale);
        }
    }

    /// <summary>Phát SFX đánh thường hoặc chiêu nộ tại thời điểm startTime.</summary>
    public void PlayCombatSfx(AudioClip clip, float startTime = 0f)
    {
        if (clip == null) return;
        EnsureAudioSource();

        wasPausedByTimeScale = false;
        combatSfxSource.Stop();
        combatSfxSource.clip = clip;
        combatSfxSource.time = Mathf.Clamp(startTime, 0f, Mathf.Max(0f, clip.length - 0.05f));
        combatSfxSource.pitch = Mathf.Clamp(Time.timeScale > 0f ? Time.timeScale : 1f, 0.5f, 2f);
        float baseVol = AudioManager.Instance != null ? AudioManager.Instance.SfxVolume : 1f;
        combatSfxSource.volume = Mathf.Clamp01(baseVol * volumeScale);
        combatSfxSource.Play();
    }

    /// <summary>Dừng âm thanh chiêu thức khi người chơi bấm Skip hoặc kết thúc trận.</summary>
    public void StopCombatAudio()
    {
        wasPausedByTimeScale = false;
        if (combatSfxSource != null)
        {
            combatSfxSource.Stop();
        }
    }
}
