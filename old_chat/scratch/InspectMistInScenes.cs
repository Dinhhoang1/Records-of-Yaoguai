using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Text;

public static class InspectMistInScenes
{
    public static string Go()
    {
        var sb = new StringBuilder();
        foreach (var scenePath in new[] { "Assets/Scenes/mainscreen.unity", "Assets/Scenes/loadingscene.unity" })
        {
            sb.AppendLine($"=== {scenePath} ===");
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var mist in root.GetComponentsInChildren<ScrollingMistLayer>(true))
                {
                    var ri = mist.GetComponent<UnityEngine.UI.RawImage>();
                    var rt = mist.GetComponent<RectTransform>();
                    sb.AppendLine($"  Mist: {mist.name} tex={(ri?.texture != null ? AssetDatabase.GetAssetPath(ri.texture) : "NULL")} color={ri?.color} anchor=({rt.anchorMin}-{rt.anchorMax}) size={rt.sizeDelta} pos={rt.anchoredPosition}");
                }
                foreach (var glow in root.GetComponentsInChildren<AmbientPulseGlow>(true))
                {
                    var img = glow.GetComponent<UnityEngine.UI.Image>();
                    var so = new SerializedObject(glow);
                    sb.AppendLine($"  Glow: {glow.name} sprite={(img?.sprite != null ? AssetDatabase.GetAssetPath(img.sprite) : "NULL")} color={img?.color} minA={so.FindProperty("minAlpha").floatValue} maxA={so.FindProperty("maxAlpha").floatValue} sp1={so.FindProperty("speedPrimary").floatValue} sp2={so.FindProperty("speedSecondary").floatValue} scalePulse={so.FindProperty("scalePulse").floatValue}");
                }
            }
        }
        return sb.ToString();
    }
}
