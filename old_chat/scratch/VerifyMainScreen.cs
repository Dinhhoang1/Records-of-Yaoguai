using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class VerifyMainScreen
{
    public static async Task<string> TestAll()
    {
        if (!Application.isPlaying) return "ERROR: Not in Play Mode";
        await Task.Delay(300);

        // 1. Check Borderglow active only on bt1
        var glow1 = GameObject.Find("Borderglow");
        bool glow1Active = glow1 != null && glow1.activeInHierarchy;

        // 2. Open Setting popup via button
        var openBtn = GameObject.Find("Setting")?.GetComponent<Button>();
        if (openBtn == null) return "ERROR: Setting button not found";
        openBtn.onClick.Invoke();
        await Task.Delay(150);

        var settingPopup = GameObject.Find("setting");
        var dimPanel = GameObject.Find("Panel");
        bool popupOpened = settingPopup != null && settingPopup.activeInHierarchy && dimPanel != null && dimPanel.activeInHierarchy;

        // 3. Test BgMusic slider
        var bgmSlider = settingPopup != null ? settingPopup.transform.Find("BgMusic")?.GetComponent<Slider>() : null;
        float savedBgm = -1f;
        if (bgmSlider != null)
        {
            bgmSlider.value = 0.45f;
            savedBgm = PlayerPrefs.GetFloat("BGM_VOLUME", -1f);
        }

        // 4. Close via backdrop button
        var backdropBtn = dimPanel != null ? dimPanel.GetComponent<Button>() : null;
        if (backdropBtn != null) backdropBtn.onClick.Invoke();
        await Task.Delay(150);
        bool popupClosed = GameObject.Find("setting") == null; // inactive -> Find returns null

        // 5. Click bt2 (heroscreen) via BottomTabManager
        var bt2 = GameObject.Find("bt2")?.GetComponent<Button>();
        if (bt2 == null) return "ERROR: bt2 not found";
        bt2.onClick.Invoke();

        float waited = 0f;
        while (SceneManager.GetActiveScene().name != "heroscreen" && waited < 3.0f)
        {
            await Task.Delay(100);
            waited += 0.1f;
        }

        string nextScene = SceneManager.GetActiveScene().name;
        PlayerPrefs.DeleteKey("BGM_VOLUME");
        return $"OK: glow1={glow1Active}, popupOpened={popupOpened}, savedBgm={savedBgm:F2}, popupClosed={popupClosed}, tabTargetScene={nextScene}";
    }
}
