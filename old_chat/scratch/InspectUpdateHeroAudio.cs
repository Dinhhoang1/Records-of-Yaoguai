using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using System.Text;

public static class InspectUpdateHeroAudio
{
    public static string Go()
    {
        var sb = new StringBuilder();
        EditorSceneManager.OpenScene("Assets/Scenes/updatehero.unity", OpenSceneMode.Single);
        foreach (var src in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            sb.AppendLine($"AudioSource on {src.gameObject.name}: clip={(src.clip ? AssetDatabase.GetAssetPath(src.clip) : "null")}, playOnAwake={src.playOnAwake}, vol={src.volume}");
        }
        foreach (var btn in Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            int c = btn.onClick.GetPersistentEventCount();
            for (int i = 0; i < c; i++)
            {
                var tgt = btn.onClick.GetPersistentTarget(i);
                sb.AppendLine($"Button {btn.gameObject.name}.onClick[{i}] -> {tgt?.name} ({tgt?.GetType().Name}).{btn.onClick.GetPersistentMethodName(i)}");
            }
        }
        return sb.ToString();
    }
}
