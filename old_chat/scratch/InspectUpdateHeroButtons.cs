using UnityEngine;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using System.Text;

public static class InspectUpdateHeroButtons
{
    public static string Go()
    {
        var sb = new StringBuilder();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/updatehero.unity", OpenSceneMode.Single);
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var btn in root.GetComponentsInChildren<Button>(true))
            {
                int cnt = btn.onClick.GetPersistentEventCount();
                for (int i = 0; i < cnt; i++)
                {
                    var target = btn.onClick.GetPersistentTarget(i);
                    string method = btn.onClick.GetPersistentMethodName(i);
                    sb.AppendLine($"Button '{btn.name}': target={(target != null ? $"{target.name} ({target.GetType().Name})" : "NULL")} -> {method}");
                }
            }
        }
        return sb.ToString();
    }
}
