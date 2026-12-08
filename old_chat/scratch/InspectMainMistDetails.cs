using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Text;

public static class InspectMainMistDetails
{
    public static string Go()
    {
        var sb = new StringBuilder();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/mainscreen.unity", OpenSceneMode.Single);
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var mist in root.GetComponentsInChildren<ScrollingMistLayer>(true))
            {
                var so = new SerializedObject(mist);
                var ri = mist.GetComponent<UnityEngine.UI.RawImage>();
                sb.AppendLine($"Mist {mist.name}: parent={mist.transform.parent.name}, sibIdx={mist.transform.GetSiblingIndex()}, color={ri.color}, speedX={so.FindProperty("scrollSpeedX").floatValue}, speedY={so.FindProperty("scrollSpeedY").floatValue}, tileX={so.FindProperty("uvTilingX").floatValue}, ampY={so.FindProperty("floatAmplitudeY").floatValue}, spY={so.FindProperty("floatSpeedY").floatValue}, minA={so.FindProperty("minAlpha").floatValue}, maxA={so.FindProperty("maxAlpha").floatValue}, alphaSp={so.FindProperty("alphaSpeed").floatValue}, phase={so.FindProperty("phaseOffset").floatValue}");
            }
        }
        return sb.ToString();
    }
}
