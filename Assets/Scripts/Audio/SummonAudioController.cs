using UnityEngine;

/// <summary>
/// Script chuyên trách âm thanh cho màn Triệu Hồi (Gacha):
/// - Tự quản lý 1 AudioSource riêng để dễ tua đến đoạn rơi thẻ hoặc ngắt ngay khi tick Bỏ qua / đóng popup.
/// - Lấy mức âm lượng chung từ AudioManager.Instance.SfxVolume.
/// </summary>
public class SummonAudioController : MonoBehaviour
{
    private AudioSource summonAudioSource;

    private void EnsureAudioSource()
    {
        if (summonAudioSource != null) return;
        summonAudioSource = gameObject.AddComponent<AudioSource>();
        summonAudioSource.playOnAwake = false;
        summonAudioSource.loop = false;
        summonAudioSource.spatialBlend = 0f;
    }

    /// <summary>
    /// Phát nhạc hiệu ứng triệu hồi; không phát nếu người chơi đang tick Bỏ qua.
    /// </summary>
    public void PlaySummon(
        AudioClip summonClip,
        bool startAtDrop,
        float skipDropOffsetSeconds,
        bool skipEnabled,
        AudioClip fallbackClickClip = null)
    {
        if (skipEnabled)
        {
            StopSummon();
            return;
        }

        if (summonClip == null)
        {
            if (AudioManager.Instance != null && fallbackClickClip != null)
            {
                AudioManager.Instance.PlaySFX(fallbackClickClip);
            }
            return;
        }

        EnsureAudioSource();
        summonAudioSource.Stop();
        summonAudioSource.clip = summonClip;
        summonAudioSource.volume = AudioManager.Instance != null ? AudioManager.Instance.SfxVolume : 1f;
        summonAudioSource.time = startAtDrop && summonClip.length > skipDropOffsetSeconds + 0.1f
            ? skipDropOffsetSeconds
            : 0f;
        summonAudioSource.Play();
    }

    /// <summary>Dừng ngay âm thanh triệu hồi đang chạy.</summary>
    public void StopSummon()
    {
        if (summonAudioSource != null && summonAudioSource.isPlaying)
        {
            summonAudioSource.Stop();
        }
    }
}
