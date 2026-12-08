using System.IO;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class VerifyLoadingFX
{
    public static async Task<string> Go()
    {
        if (!Application.isPlaying) return "ERR: Not in Play Mode";

        string outDir = @"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch";
        SceneManager.LoadScene("loadingscene");
        float w = 0f;
        while (SceneManager.GetActiveScene().name != "loadingscene" && w < 4f) { await Task.Delay(100); w += 0.1f; }
        await Task.Delay(350);

        var bgGo = GameObject.Find("Canvas/bg");
        var bgImg = bgGo != null ? bgGo.GetComponent<Image>() : null;
        var cloudMoon = GameObject.Find("Canvas/bg/DriftingClouds/Cloud_MoonHigh")?.GetComponent<RawImage>();
        var upperGlow = GameObject.Find("Canvas/bg/TowerGlows/Glow_UpperWindow")?.GetComponent<Image>();
        var upperDim = GameObject.Find("Canvas/bg/TowerGlows/Dim_Glow_UpperWindow")?.GetComponent<Image>();

        if (bgImg == null || cloudMoon == null || upperGlow == null || upperDim == null)
        {
            return $"ERR: Missing FX objects (bg={bgImg != null}, cloudMoon={cloudMoon != null}, upperGlow={upperGlow != null}, upperDim={upperDim != null})";
        }

        float minBgR = 1f, maxBgR = 0f;
        float minGlowA = 1f, maxGlowA = 0f;
        float minDimA = 1f, maxDimA = 0f;
        float uvStart = cloudMoon.uvRect.x;
        float capDim = -1f, capBright = -1f;

        for (int i = 0; i < 40; i++)
        {
            await Task.Delay(120);
            float r = bgImg.color.r;
            float ga = upperGlow.color.a;
            float da = upperDim.color.a;
            if (r < minBgR) minBgR = r;
            if (r > maxBgR) maxBgR = r;
            if (ga < minGlowA) minGlowA = ga;
            if (ga > maxGlowA) maxGlowA = ga;
            if (da < minDimA) minDimA = da;
            if (da > maxDimA) maxDimA = da;

            if (capDim < 0f && ga < 0.18f)
            {
                capDim = ga;
                ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "loading_lamp_dim.png"));
            }
            if (capBright < 0f && ga > 0.72f)
            {
                capBright = ga;
                ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "loading_lamp_bright.png"));
            }
        }

        float uvEnd = cloudMoon.uvRect.x;
        float uvDelta = Mathf.Abs(uvEnd - uvStart);
        int issues = 0;
        if (minBgR < 0.99f) issues++;
        if (maxGlowA - minGlowA < 0.60f) issues++;
        if (maxDimA - minDimA < 0.40f) issues++;
        if (uvDelta < 0.02f) issues++;

        var sb = new StringBuilder();
        sb.AppendLine($"BgColor: r=[{minBgR:F3}..{maxBgR:F3}] (unchanged bright)");
        sb.AppendLine($"UpperLamp: glow.a=[{minGlowA:F3}..{maxGlowA:F3}], dim.a=[{minDimA:F3}..{maxDimA:F3}]");
        sb.AppendLine($"Clouds: uvStart={uvStart:F4}, uvEnd={uvEnd:F4}, uvDelta={uvDelta:F4}");
        sb.AppendLine($"Captures: dimGlowA={capDim:F3}, brightGlowA={capBright:F3}");
        sb.AppendLine($"TOTAL_ISSUES={issues}");
        File.WriteAllText(Path.Combine(outDir, "loading_fx_verify.txt"), sb.ToString());
        return $"OK: LoadingLampVerify issues={issues}";
    }
}
