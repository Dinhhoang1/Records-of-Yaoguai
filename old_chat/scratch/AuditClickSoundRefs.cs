using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Text;

public static class AuditClickSoundRefs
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
                foreach (var gts in root.GetComponentsInChildren<GlobalTapSound>(true))
                {
                    sb.AppendLine($"  GlobalTapSound on '{gts.name}': src={(gts.audioSource != null ? gts.audioSource.name : "NULL")}, tapClip={(gts.tapSound != null ? gts.tapSound.name : "NULL")}");
                }
                foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (mb == null || mb is GlobalTapSound) continue;
                    var so = new SerializedObject(mb);
                    var it = so.GetIterator();
                    while (it.NextVisible(true))
                    {
                        if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue != null)
                        {
                            string tname = it.objectReferenceValue.GetType().Name;
                            if (tname == "AudioClip" || tname == "AudioSource")
                            {
                                sb.AppendLine($"  {mb.GetType().Name}.{it.name} ({tname}) = {it.objectReferenceValue.name}");
                            }
                        }
                    }
                }
            }
        }
        return sb.ToString();
    }
}
