using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Dynamically adjusts CanvasScaler matchWidthOrHeight based on the current screen aspect ratio
/// so portrait 1080x1920 layouts fit cleanly on both ultra-tall phones and wider tablets.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(CanvasScaler))]
public class ResponsiveCanvasScaler : MonoBehaviour
{
    [SerializeField] private Vector2 referenceResolution = new Vector2(1080f, 1920f);

    private CanvasScaler scaler;
    private int lastWidth;
    private int lastHeight;

    private void Awake()
    {
        scaler = GetComponent<CanvasScaler>();
        ApplyScale();
    }

    private void OnEnable()
    {
        if (scaler == null)
        {
            scaler = GetComponent<CanvasScaler>();
        }

        ApplyScale();
    }

    private void Update()
    {
        if (Screen.width != lastWidth || Screen.height != lastHeight)
        {
            ApplyScale();
        }
    }

    private void ApplyScale()
    {
        if (scaler == null || Screen.height <= 0)
        {
            return;
        }

        lastWidth = Screen.width;
        lastHeight = Screen.height;

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = referenceResolution;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;

        float targetAspect = referenceResolution.x / Mathf.Max(1f, referenceResolution.y);
        float currentAspect = (float)lastWidth / Mathf.Max(1f, lastHeight);

        // Narrower/taller screens match width (0) to prevent horizontal overflow;
        // wider screens (tablets) match height (1) to prevent vertical clipping.
        scaler.matchWidthOrHeight = currentAspect < targetAspect ? 0f : 1f;
    }
}
