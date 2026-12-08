using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class DisableDuplicateMusicPlayOnAwake
{
    private static readonly string[] Scenes = new[]
    {
        "Assets/Scenes/mainscreen.unity",
        "Assets/Scenes/heroscreen.unity",
        "Assets/Scenes/phubanscreen.unity",
        "Assets/Scenes/bagscreen.unity",
        "Assets/Scenes/sumscreen.unity",
        "Assets/Scenes/dogiamscreen.unity",
        "Assets/Scenes/daocuscreen.unity",
        "Assets/Scenes/quascreen.unity",
        "Assets/Scenes/MHoi1.unity",
        "Assets/Scenes/updatehero.unity",
    };

    public static string Apply()
    {
        if (SceneManager.GetActiveScene().isDirty)
        {
            return "ABORT: Active scene is dirty.";
        }

        int count = 0;
        foreach (string path in Scenes)
        {
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var musicGo = GameObject.Find("musicbg");
            if (musicGo != null)
            {
                var src = musicGo.GetComponent<AudioSource>();
                if (src != null && src.playOnAwake)
                {
                    src.playOnAwake = false;
                    EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
                    EditorSceneManager.SaveOpenScenes();
                    count++;
                }
            }
        }

        EditorSceneManager.OpenScene("Assets/Scenes/mainscreen.unity", OpenSceneMode.Single);
        return $"OK: Disabled playOnAwake on {count} scene-local musicbg objects.";
    }
}
