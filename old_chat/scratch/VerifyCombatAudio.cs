using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class VerifyCombatAudio
{
    public static async Task<string> TestAudioSwitch()
    {
        if (!Application.isPlaying) return "ERROR: Not in Play Mode";
        await Task.Delay(500);

        var bgmSrc = AudioManager.Instance?.GetComponent<AudioSource>();
        if (bgmSrc == null) return "ERROR: AudioManager AudioSource not found";

        string clipInMap = bgmSrc.clip != null ? bgmSrc.clip.name : "null";
        float volInMap = bgmSrc.volume;

        // Click stage 1 to enter UICombat
        var stage1 = GameObject.Find("Stage1")?.GetComponent<Button>();
        if (stage1 == null) return "ERROR: Stage1 button not found";
        stage1.onClick.Invoke();

        float waited = 0f;
        while (SceneManager.GetActiveScene().name != "UICombat" && waited < 3.0f)
        {
            await Task.Delay(100);
            waited += 0.1f;
        }
        await Task.Delay(400);

        string clipInCombat = bgmSrc.clip != null ? bgmSrc.clip.name : "null";
        float volInCombat = bgmSrc.volume;
        bool playingCombat = bgmSrc.isPlaying;
        var dupCombatSrc = GameObject.Find("MusicCb")?.GetComponent<AudioSource>();
        bool dupStopped = dupCombatSrc == null || !dupCombatSrc.isPlaying;

        // Open PauseUI & click BackToMap
        GameObject.Find("PauseButton")?.GetComponent<Button>()?.onClick.Invoke();
        await Task.Delay(150);
        GameObject.Find("BackToMap")?.GetComponent<Button>()?.onClick.Invoke();

        waited = 0f;
        while (SceneManager.GetActiveScene().name != "MHoi1" && waited < 3.0f)
        {
            await Task.Delay(100);
            waited += 0.1f;
        }
        await Task.Delay(400);

        string clipBackInMap = bgmSrc.clip != null ? bgmSrc.clip.name : "null";
        float volBackInMap = bgmSrc.volume;

        return $"OK: map=({clipInMap}@{volInMap:F2}) -> combat=({clipInCombat}@{volInCombat:F2},playing={playingCombat},dupStopped={dupStopped}) -> back=({clipBackInMap}@{volBackInMap:F2})";
    }
}
