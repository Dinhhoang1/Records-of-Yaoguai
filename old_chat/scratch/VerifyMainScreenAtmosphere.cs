using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

public static class VerifyMainScreenAtmosphere
{
    public static async Task<string> Check()
    {
        if (!Application.isPlaying) return "ERROR: Not in Play Mode";
        await Task.Delay(500);

        var mist = GameObject.Find("Mist_MidValley")?.GetComponent<RawImage>();
        var spawner = GameObject.Find("MainScreenEmbers")?.GetComponent<SpiritEmberSpawner>();
        var ember0 = GameObject.Find("Ember_0")?.GetComponent<RectTransform>();
        int glows = Object.FindObjectsByType<AmbientPulseGlow>(FindObjectsSortMode.None).Length;

        float uvx1 = mist != null ? mist.uvRect.x : -1f;
        Vector2 ep1 = ember0 != null ? ember0.anchorMin : Vector2.zero;

        await Task.Delay(1200);

        float uvx2 = mist != null ? mist.uvRect.x : -1f;
        Vector2 ep2 = ember0 != null ? ember0.anchorMin : Vector2.zero;

        int mistCount = GameObject.Find("DriftingMist")?.transform.childCount ?? 0;
        int emberCount = spawner != null ? spawner.transform.childCount : 0;

        return $"OK: mistLayers={mistCount}, uvX=({uvx1:F4}->{uvx2:F4}), embers={emberCount}, ember0=({ep1.x:F3},{ep1.y:F3})->({ep2.x:F3},{ep2.y:F3}), glows={glows}";
    }
}
