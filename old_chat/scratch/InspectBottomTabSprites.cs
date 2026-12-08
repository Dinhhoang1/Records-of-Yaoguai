using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using System.Text;

public static class InspectBottomTabSprites
{
    public static string Go()
    {
        var sb = new StringBuilder();
        foreach (var path in new[] { "Assets/Scenes/mainscreen.unity", "Assets/Scenes/bagscreen.unity" })
        {
            sb.AppendLine($"=== {path} ===");
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var mgr = Object.FindFirstObjectByType<BottomTabManager>(FindObjectsInactive.Include);
            var hlg = mgr.GetComponent<HorizontalLayoutGroup>();
            sb.AppendLine($"HLG: ctrlW={hlg?.childControlWidth} H={hlg?.childControlHeight} forceW={hlg?.childForceExpandWidth} H={hlg?.childForceExpandHeight}");
            for (int i = 0; i < mgr.transform.childCount; i++)
            {
                var bt = mgr.transform.GetChild(i);
                for (int c = 0; c < bt.childCount; c++)
                {
                    var ch = bt.GetChild(c);
                    if (ch.name.ToLower().Contains("border")) continue;
                    var img = ch.GetComponent<Image>();
                    var lbl = ch.childCount > 0 ? ch.GetChild(0).GetComponent<Text>() : null;
                    var lRt = ch.childCount > 0 ? ch.GetChild(0).GetComponent<RectTransform>() : null;
                    sb.AppendLine($"  {bt.name}/{ch.name}: sprite={img?.sprite?.name} ({img?.sprite?.rect.size}) preserve={img?.preserveAspect} | lbl align={lbl?.alignment} anchor=({lRt?.anchorMin}-{lRt?.anchorMax}) pos={lRt?.anchoredPosition} size={lRt?.sizeDelta}");
                }
            }
        }
        return sb.ToString();
    }
}
