using System.Threading.Tasks;
using UnityEngine;

public static class VerifyAtmosphere
{
    public static async Task<string> Check()
    {
        if (!Application.isPlaying) return "ERROR: Not in Play Mode";
        await Task.Delay(700);

        var spawner = Object.FindFirstObjectByType<SpiritEmberSpawner>();
        int emberCount = spawner != null ? spawner.transform.childCount : 0;
        var ember0 = GameObject.Find("Ember_0")?.GetComponent<RectTransform>();
        float ey1 = ember0 != null ? ember0.anchorMin.y : -1f;

        var glowCount = Object.FindObjectsByType<AmbientPulseGlow>(FindObjectsSortMode.None).Length;
        var drift = Object.FindFirstObjectByType<AmbientBackgroundDrift>();
        Vector3 bgScale1 = drift != null ? drift.transform.localScale : Vector3.zero;
        var title = GameObject.Find("GameName");
        Vector3 titleScale1 = title != null ? title.transform.localScale : Vector3.zero;

        await Task.Delay(900);

        float ey2 = ember0 != null ? ember0.anchorMin.y : -1f;
        Vector3 bgScale2 = drift != null ? drift.transform.localScale : Vector3.zero;
        Vector3 titleScale2 = title != null ? title.transform.localScale : Vector3.zero;

        return $"OK: embers={emberCount}, ember0.anchorY=({ey1:F3}->{ey2:F3}), glows={glowCount}, bgScale=({bgScale1.x:F4}->{bgScale2.x:F4}), titleScaleStatic={titleScale1 == titleScale2}";
    }
}
