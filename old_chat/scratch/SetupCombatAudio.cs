using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SetupCombatAudio
{
    public static string Apply()
    {
        if (SceneManager.GetActiveScene().isDirty)
        {
            return "ABORT: Active scene has unsaved changes.";
        }

        EditorSceneManager.OpenScene("Assets/Scenes/UICombat.unity", OpenSceneMode.Single);
        var musicCb = GameObject.Find("MusicCb");
        if (musicCb == null) return "ERROR: MusicCb not found in UICombat";

        var src = musicCb.GetComponent<AudioSource>();
        if (src == null) return "ERROR: AudioSource not found on MusicCb";

        src.volume = 0.35f;
        src.loop = true;
        src.playOnAwake = false;

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        EditorSceneManager.OpenScene("Assets/Scenes/MHoi1.unity", OpenSceneMode.Single);

        return $"OK: MusicCb configured (volume={src.volume:F2}, loop={src.loop}, playOnAwake={src.playOnAwake}).";
    }
}
