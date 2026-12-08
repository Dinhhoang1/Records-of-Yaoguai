using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Text;

public static class InspectTowerGlows
{
    public static string Go()
    {
        var sb = new StringBuilder();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/loadingscene.unity", OpenSceneMode.Single);
        foreach (var root in scene.GetRootGameObjects())
        {
            var tg = root.transform.Find("bg/TowerGlows");
            if (tg == null) continue;
            for (int i = 0; i < tg.childCount; i++)
            {
                var c = tg.GetChild(i);
                var rt = c.GetComponent<RectTransform>();
                var img = c.GetComponent<UnityEngine.UI.Image>();
                sb.AppendLine($"  {c.name}: anchor=({rt.anchorMin}-{rt.anchorMax}) pos={rt.anchoredPosition} size={rt.sizeDelta} color={img?.color}");
            }
        }
        return sb.ToString();
    }
}
