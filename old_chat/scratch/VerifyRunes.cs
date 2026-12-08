using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

public static class VerifyRunes
{
    public static async Task<string> Check()
    {
        if (!Application.isPlaying) return "ERROR: Not in Play Mode";
        await Task.Delay(400);

        var runes = Object.FindObjectsByType<RuneGlowPulse>(FindObjectsSortMode.None);
        var sweep = GameObject.Find("Rune_LowerRight")?.transform.Find("SweepGlow")?.GetComponent<Image>();
        var baseImg = GameObject.Find("Rune_LowerRight")?.transform.Find("BaseGlow")?.GetComponent<Image>();
        if (sweep == null || baseImg == null) return "ERROR: Rune_LowerRight children not found";

        float f1 = sweep.fillAmount;
        float a1 = baseImg.color.a;
        await Task.Delay(1000);
        float f2 = sweep.fillAmount;
        float a2 = baseImg.color.a;

        return $"OK: runePillars={runes.Length}, fill=({f1:F2}->{f2:F2}), alpha=({a1:F2}->{a2:F2})";
    }
}
