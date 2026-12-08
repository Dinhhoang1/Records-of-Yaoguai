using System.Threading.Tasks;
using UnityEngine;

public static class VerifyFlames
{
    public static async Task<string> CheckMotion()
    {
        if (!Application.isPlaying) return "ERROR: Not in Play Mode";
        var flames = Object.FindObjectsByType<FloatingFlame>(FindObjectsSortMode.None);
        if (flames.Length == 0) return "ERROR: No FloatingFlame found";

        var rt = GameObject.Find("Flame_PurpleBig")?.GetComponent<RectTransform>();
        var titleRt = GameObject.Find("gamenaem")?.GetComponent<RectTransform>();
        if (rt == null) return "ERROR: Flame_PurpleBig not found";

        float y1 = rt.anchoredPosition.y;
        Vector3 titleScale1 = titleRt != null ? titleRt.localScale : Vector3.zero;
        await Task.Delay(900);
        float y2 = rt.anchoredPosition.y;
        Vector3 titleScale2 = titleRt != null ? titleRt.localScale : Vector3.zero;
        await Task.Delay(1300);
        float y3 = rt.anchoredPosition.y;

        var enterGo = GameObject.Find("Vaogaem");
        Vector3 btnScale = enterGo != null ? enterGo.transform.localScale : Vector3.zero;
        bool btnActive = enterGo != null && enterGo.activeInHierarchy;

        return $"OK: flames={flames.Length}, PurpleBig.y=({y1:F1}, {y2:F1}, {y3:F1}), titleScaleEqual={titleScale1 == titleScale2} ({titleScale2}), btnActive={btnActive}, btnScale={btnScale}";
    }
}
