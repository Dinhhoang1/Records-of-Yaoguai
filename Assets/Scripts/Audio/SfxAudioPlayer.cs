using UnityEngine;

/// <summary>
/// Script chuyên trách phát Hiệu Ứng Ngắn dùng chung (SFX):
/// - Dùng PlayOneShot để nhiều hiệu ứng (nhận quà, mở rương, mua đồ, click nút) có thể phát chồng lên nhau không cắt ngang.
/// </summary>
public class SfxAudioPlayer : MonoBehaviour
{
    private AudioSource sfxSource;
    private float masterSfxVolume = AudioManager.DefaultSfxVolume;

    /// <summary>Khởi tạo kênh SFX 2D và gán âm lượng ban đầu.</summary>
    public void Initialize(AudioSource existingSource, float initialVolume)
    {
        if (sfxSource == null)
        {
            sfxSource = existingSource != null ? existingSource : gameObject.AddComponent<AudioSource>();
        }

        sfxSource.playOnAwake = false;
        sfxSource.loop = false;
        sfxSource.spatialBlend = 0f;

        SetMasterVolume(initialVolume);
    }

    /// <summary>Cập nhật âm lượng tổng của SFX từ AudioManager.</summary>
    public void SetMasterVolume(float volume)
    {
        masterSfxVolume = Mathf.Clamp01(volume);
        if (sfxSource != null)
        {
            sfxSource.volume = masterSfxVolume;
        }
    }

    /// <summary>Phát 1 hiệu ứng ngắn theo mức SfxVolume hiện tại.</summary>
    public void PlaySFX(AudioClip clip, float volumeScale = 1f)
    {
        if (clip == null)
        {
            return;
        }

        if (sfxSource == null)
        {
            Initialize(null, masterSfxVolume);
        }

        if (sfxSource != null)
        {
            sfxSource.PlayOneShot(clip, Mathf.Clamp01(masterSfxVolume * volumeScale));
        }
    }
}
