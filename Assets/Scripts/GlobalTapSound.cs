using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Quản lý tiếng chạm màn hình toàn cục bằng AudioSource riêng (TapSoundManager),
/// đồng bộ mức âm lượng SfxVolume từ AudioManager và tự bỏ qua nếu Button vừa bấm
/// đã gắn sẵn AudioSource trên Inspector để không bị kêu 2 lần.
/// </summary>
public class GlobalTapSound : MonoBehaviour
{
    [Header("Kênh phát riêng cho tiếng chạm màn hình")]
    public AudioSource audioSource;
    public AudioClip tapSound;

    // Dùng lại list tĩnh nhằm tránh cấp phát bộ nhớ rác (GC Alloc) mỗi lần chạm màn hình.
    private static readonly List<RaycastResult> RaycastHits = new List<RaycastResult>();

    /// <summary>True khi component đang bật và có đủ AudioSource + AudioClip để phát tiếng chạm.</summary>
    public bool CanHandleTapSound =>
        isActiveAndEnabled && audioSource != null && tapSound != null;

    private void Awake()
    {
        EnsureAudioSource();
    }

    private void Update()
    {
        if (Pointer.current == null || !Pointer.current.press.wasPressedThisFrame)
        {
            return;
        }

        // Nếu người chơi bấm lên Button đã cấu hình AudioSource riêng trong onClick thì nhường cho Button đó.
        if (IsPointerOverButtonWithAudioSource())
        {
            return;
        }

        PlayTapSound();
    }

    private void EnsureAudioSource()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }
        }
        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
    }

    private void PlayTapSound()
    {
        if (tapSound == null)
        {
            return;
        }

        EnsureAudioSource();
        if (audioSource == null)
        {
            return;
        }

        float vol = AudioManager.Instance != null ? AudioManager.Instance.SfxVolume : 1f;
        audioSource.PlayOneShot(tapSound, vol);
    }

    /// <summary>
    /// Raycast vào UI tại vị trí con trỏ để kiểm tra phần tử trên cùng có thuộc Button
    /// đã gắn listener AudioSource hay không.
    /// </summary>
    private static bool IsPointerOverButtonWithAudioSource()
    {
        var ev = EventSystem.current;
        if (ev == null || Pointer.current == null)
        {
            return false;
        }

        var ped = new PointerEventData(ev)
        {
            position = Pointer.current.position.ReadValue()
        };

        RaycastHits.Clear();
        ev.RaycastAll(ped, RaycastHits);

        for (int i = 0; i < RaycastHits.Count; i++)
        {
            var go = RaycastHits[i].gameObject;
            if (go == null) continue;

            var btn = go.GetComponentInParent<Button>();
            if (btn != null && btn.interactable && AudioManager.HasPersistentAudioSourceListener(btn))
            {
                return true;
            }
            break;
        }
        return false;
    }
}
