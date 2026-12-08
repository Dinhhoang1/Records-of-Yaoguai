using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Text;

public static class AuditAllSceneAudio
{
    public static string Go()
    {
        var sb = new StringBuilder();
        foreach (var guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            sb.AppendLine($"=== {path} ===");
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var src in root.GetComponentsInChildren<AudioSource>(true))
                {
                    var gts = src.GetComponent<GlobalTapSound>();
                    sb.AppendLine($"  AudioSource '{GetPath(src.transform)}' active={src.gameObject.activeInHierarchy} enabled={src.enabled} clip={(src.clip != null ? src.clip.name : "NULL")} res={(src.resource != null ? src.resource.name : "NULL")} playOnAwake={src.playOnAwake} vol={src.volume} GlobalTap={(gts != null)}");
                }
                foreach (var gts in root.GetComponentsInChildren<GlobalTapSound>(true))
                {
                    if (gts.GetComponent<AudioSource>() == null)
                        sb.AppendLine($"  GlobalTapSound (no AudioSource) '{GetPath(gts.transform)}'");
                }
            }
        }
        return sb.ToString();
    }

    static string GetPath(Transform t)
    {
        string p = t.name;
        while (t.parent != null) { t = t.parent; p = t.name + "/" + p; }
        return p;
    }
}
