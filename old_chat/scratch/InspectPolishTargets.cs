using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public static class InspectPolishTargets
{
    public static string Run()
    {
        var sb = new StringBuilder();
        string orig = SceneManager.GetActiveScene().path;

        // 1. sumscreen
        EditorSceneManager.OpenScene("Assets/Scenes/sumscreen.unity", OpenSceneMode.Single);
        sb.AppendLine("=== sumscreen ===");
        foreach (var path in new[] { "Canvas/SafeArea/solgsum", "Canvas/SafeArea/Icon sum", "Canvas/SafeArea/SummonResultPopup", "Canvas/SafeArea/Toggle", "Canvas/SafeArea/Toggle (1)" })
        {
            var go = GameObject.Find(path);
            if (go != null) Dump(go.transform, 0, sb, 3);
        }

        // 2. UICombat SpeedButton & ResultPopup
        EditorSceneManager.OpenScene("Assets/Scenes/UICombat.unity", OpenSceneMode.Single);
        sb.AppendLine("=== UICombat ===");
        var combatSafe = GameObject.Find("Canvas/SafeArea")?.transform;
        if (combatSafe != null)
        {
            Dump(combatSafe.Find("BottomHUD"), 0, sb, 3);
            Dump(combatSafe.Find("ResultPopup"), 0, sb, 4);
        }

        // 3. MHoi1 ScrollView content & ChestRewardPopup
        EditorSceneManager.OpenScene("Assets/Scenes/MHoi1.unity", OpenSceneMode.Single);
        sb.AppendLine("=== MHoi1 ===");
        var mSafe = GameObject.Find("Canvas/SafeArea")?.transform;
        if (mSafe != null)
        {
            Dump(mSafe.Find("Map"), 0, sb, 4);
            Dump(mSafe.Find("ChestRewardPopup"), 0, sb, 4);
        }

        // 4. heroscreen XepTran, TranHinhBox, HeroStorage, Close, Scroll View
        EditorSceneManager.OpenScene("Assets/Scenes/heroscreen.unity", OpenSceneMode.Single);
        sb.AppendLine("=== heroscreen ===");
        var hSafe = GameObject.Find("Canvas/SafeArea")?.transform;
        if (hSafe != null)
        {
            foreach (var n in new[] { "Scroll View", "XepTran", "TranHinhBox", "Panel", "HeroStorage", "Close" })
                Dump(hSafe.Find(n), 0, sb, 3);
        }

        // 5. mainscreen setting
        EditorSceneManager.OpenScene("Assets/Scenes/mainscreen.unity", OpenSceneMode.Single);
        sb.AppendLine("=== mainscreen ===");
        var canvas = GameObject.Find("Canvas")?.transform;
        if (canvas != null) Dump(canvas.Find("setting"), 0, sb, 3);

        // 6. Check sprites for x1 / x2 speed or summon
        sb.AppendLine("=== Sprites matching speed/x2/x1 ===");
        foreach (var guid in AssetDatabase.FindAssets("t:Sprite", new[] { "Assets" }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (p.ToLower().Contains("speed") || p.ToLower().Contains("x2") || p.ToLower().Contains("x1"))
                sb.AppendLine("  " + p);
        }

        if (!string.IsNullOrEmpty(orig))
            EditorSceneManager.OpenScene(orig, OpenSceneMode.Single);

        string outPath = @"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\polish_targets.txt";
        System.IO.File.WriteAllText(outPath, sb.ToString(), Encoding.UTF8);
        return outPath;
    }

    private static void Dump(Transform tf, int depth, StringBuilder sb, int maxDepth)
    {
        if (tf == null || depth > maxDepth) return;
        string ind = new string(' ', depth * 2);
        var rt = tf as RectTransform;
        string s = $"{ind}- {tf.name} active={tf.gameObject.activeSelf}";
        if (rt != null)
            s += $" anch=[({rt.anchorMin.x:F2},{rt.anchorMin.y:F2})-({rt.anchorMax.x:F2},{rt.anchorMax.y:F2})] piv=({rt.pivot.x:F2},{rt.pivot.y:F2}) pos=({rt.anchoredPosition.x:F1},{rt.anchoredPosition.y:F1}) size=({rt.sizeDelta.x:F1},{rt.sizeDelta.y:F1})";
        var img = tf.GetComponent<Image>();
        if (img != null) s += $" Img({(img.sprite != null ? img.sprite.name : "null")}, color={ColorUtility.ToHtmlStringRGBA(img.color)}, type={img.type})";
        var tmp = tf.GetComponent<TMP_Text>();
        if (tmp != null) s += $" TMP(\"{tmp.text.Replace("\n"," ")}\", fs={tmp.fontSize}, color={ColorUtility.ToHtmlStringRGBA(tmp.color)}, font={(tmp.font!=null?tmp.font.name:"null")})";
        var sr = tf.GetComponent<ScrollRect>();
        if (sr != null) s += $" ScrollRect(v={sr.vertical}, h={sr.horizontal}, norm=({sr.horizontalNormalizedPosition:F2},{sr.verticalNormalizedPosition:F2}))";
        sb.AppendLine(s);
        for (int i = 0; i < tf.childCount; i++) Dump(tf.GetChild(i), depth + 1, sb, maxDepth);
    }
}
