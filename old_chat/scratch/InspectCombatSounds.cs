using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Text;

public static class InspectCombatSounds
{
    public static string Go()
    {
        var sb = new StringBuilder();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/UICombat.unity", OpenSceneMode.Single);
        foreach (var root in scene.GetRootGameObjects())
        {
            var ui = root.GetComponentInChildren<CombatSceneUI>(true);
            if (ui != null)
            {
                var so = new SerializedObject(ui);
                var it = so.GetIterator();
                while (it.NextVisible(true))
                {
                    if (it.propertyType == SerializedPropertyType.ObjectReference && (it.name.ToLower().Contains("sound") || it.name.ToLower().Contains("clip") || it.name.ToLower().Contains("audio")))
                    {
                        sb.AppendLine($"CombatSceneUI.{it.name} = {(it.objectReferenceValue != null ? AssetDatabase.GetAssetPath(it.objectReferenceValue) : "NULL")}");
                    }
                }
            }
        }
        return sb.ToString();
    }
}
