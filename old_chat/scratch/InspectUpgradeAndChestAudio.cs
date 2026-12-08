using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Text;

public static class InspectUpgradeAndChestAudio
{
    public static string Go()
    {
        var sb = new StringBuilder();
        foreach (var scName in new[] { "phubanscreen", "MHoi1", "updatehero", "heroscreen", "bagscreen", "sumscreen" })
        {
            EditorSceneManager.OpenScene($"Assets/Scenes/{scName}.unity", OpenSceneMode.Single);
            sb.AppendLine($"=== {scName} ===");
            foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (mb == null) continue;
                var so = new SerializedObject(mb);
                var prop = so.GetIterator();
                while (prop.NextVisible(true))
                {
                    if (prop.propertyType == SerializedPropertyType.ObjectReference && prop.objectReferenceValue is AudioClip clip)
                    {
                        string path = AssetDatabase.GetAssetPath(clip);
                        sb.AppendLine($"  {mb.gameObject.name}.{mb.GetType().Name}.{prop.name} -> {path} ({clip.length:F2}s)");
                    }
                }
            }
        }
        return sb.ToString();
    }
}
