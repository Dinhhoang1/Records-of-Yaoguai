using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public static class InspectHierarchyDeep
{
    public static string Run()
    {
        var sb = new StringBuilder();
        string orig = SceneManager.GetActiveScene().path;

        DumpScene("Assets/Scenes/loadingscene.unity", sb);
        DumpScene("Assets/Scenes/mainscreen.unity", sb);
        DumpScene("Assets/Scenes/phubanscreen.unity", sb);
        DumpScene("Assets/Scenes/MHoi1.unity", sb);
        DumpScene("Assets/Scenes/UICombat.unity", sb);
        DumpScene("Assets/Scenes/sumscreen.unity", sb);
        DumpScene("Assets/Scenes/heroscreen.unity", sb);
        DumpScene("Assets/Scenes/updatehero.unity", sb);

        if (!string.IsNullOrEmpty(orig))
            EditorSceneManager.OpenScene(orig, OpenSceneMode.Single);

        string outPath = @"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\hierarchy_deep.txt";
        System.IO.File.WriteAllText(outPath, sb.ToString(), Encoding.UTF8);
        return outPath;
    }

    private static void DumpScene(string path, StringBuilder sb)
    {
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        sb.AppendLine($"=== {scene.name} ===");
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.GetComponent<Canvas>() != null)
            {
                DumpTree(root.transform, 0, sb, 4);
            }
        }
    }

    private static void DumpTree(Transform tf, int depth, StringBuilder sb, int maxDepth)
    {
        if (depth > maxDepth) return;
        string indent = new string(' ', depth * 2);
        var rt = tf as RectTransform;
        string info = $"{indent}- {tf.name} (active={tf.gameObject.activeSelf})";
        if (rt != null)
        {
            info += $" anchor=[({rt.anchorMin.x:F2},{rt.anchorMin.y:F2})-({rt.anchorMax.x:F2},{rt.anchorMax.y:F2})] pos=({rt.anchoredPosition.x:F0},{rt.anchoredPosition.y:F0}) size=({rt.sizeDelta.x:F0},{rt.sizeDelta.y:F0})";
        }
        var hlg = tf.GetComponent<HorizontalLayoutGroup>();
        var vlg = tf.GetComponent<VerticalLayoutGroup>();
        var glg = tf.GetComponent<GridLayoutGroup>();
        if (hlg != null) info += " [HLG]";
        if (vlg != null) info += " [VLG]";
        if (glg != null) info += " [GLG]";
        var tmp = tf.GetComponent<TMP_Text>();
        if (tmp != null) info += $" [TMP:\"{tmp.text.Replace("\n", " ")}\"]";
        var img = tf.GetComponent<Image>();
        if (img != null) info += $" [Img:{(img.sprite != null ? img.sprite.name : "null")} a={img.color.a:F2}]";
        sb.AppendLine(info);

        for (int i = 0; i < tf.childCount; i++)
        {
            DumpTree(tf.GetChild(i), depth + 1, sb, maxDepth);
        }
    }
}
