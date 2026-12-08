using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public static class InspectMainScreenHUD
{
    public static string Run()
    {
        var sb = new StringBuilder();
        string orig = SceneManager.GetActiveScene().path;

        EditorSceneManager.OpenScene("Assets/Scenes/mainscreen.unity", OpenSceneMode.Single);
        var topHud = GameObject.Find("Canvas/SafeArea/TopHUD")?.transform;
        if (topHud != null) Dump(topHud, 0, sb);

        // Also inspect lcvangbvac in heroscreen to see shared resource bar structure
        EditorSceneManager.OpenScene("Assets/Scenes/heroscreen.unity", OpenSceneMode.Single);
        sb.AppendLine("\n=== Shared Top Bar (lcvangbvac in heroscreen) ===");
        var lcBar = GameObject.Find("Canvas/SafeArea/lcvangbvac")?.transform;
        if (lcBar != null) Dump(lcBar, 0, sb);

        if (!string.IsNullOrEmpty(orig))
            EditorSceneManager.OpenScene(orig, OpenSceneMode.Single);

        string outPath = @"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\main_hud_detail.txt";
        System.IO.File.WriteAllText(outPath, sb.ToString(), Encoding.UTF8);
        return outPath;
    }

    private static void Dump(Transform tf, int depth, StringBuilder sb)
    {
        string ind = new string(' ', depth * 2);
        string s = $"{ind}- {tf.name}";
        var tmp = tf.GetComponent<TMP_Text>();
        if (tmp != null) s += $" [TMP: \"{tmp.text}\"]";
        var img = tf.GetComponent<Image>();
        if (img != null) s += $" [Img: {(img.sprite != null ? img.sprite.name : "null")} type={img.type} fill={img.fillAmount:F2}]";
        sb.AppendLine(s);
        for (int i = 0; i < tf.childCount; i++) Dump(tf.GetChild(i), depth + 1, sb);
    }
}
