using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Text;

public static class AuditAllAudioClipsInScenes
{
    public static string Go()
    {
        var sb = new StringBuilder();
        foreach (var s in EditorBuildSettings.scenes)
        {
            EditorSceneManager.OpenScene(s.path, OpenSceneMode.Single);
            foreach (var src in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (src.clip != null)
                {
                    string p = AssetDatabase.GetAssetPath(src.clip);
                    if (!p.EndsWith("click-sound.wav"))
                        sb.AppendLine($"{s.path} | AudioSource({src.gameObject.name}) -> {p}");
                }
            }
            foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (mb == null) continue;
                var so = new SerializedObject(mb);
                var prop = so.GetIterator();
                while (prop.NextVisible(true))
                {
                    if (prop.propertyType == SerializedPropertyType.ObjectReference && prop.objectReferenceValue is AudioClip clip)
                    {
                        string p = AssetDatabase.GetAssetPath(clip);
                        if (!p.EndsWith("click-sound.wav"))
                            sb.AppendLine($"{s.path} | {mb.gameObject.name}.{mb.GetType().Name}.{prop.name} -> {p}");
                    }
                }
            }
        }
        return sb.ToString();
    }
}
