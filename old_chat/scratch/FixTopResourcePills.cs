using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Text;

public static class FixTopResourcePills
{
    public static string Go()
    {
        var sb = new StringBuilder();

        // 1. Fix mainscreen.unity 2x2 top-right resource grid (Khungnen / icon / Text)
        var mainScene = EditorSceneManager.OpenScene("Assets/Scenes/mainscreen.unity", OpenSceneMode.Single);
        var tn = GameObject.Find("Canvas/SafeArea/TopHUD/TaiNguyen");
        if (tn == null) return "ERR: TaiNguyen not found";

        var bgGroup = tn.transform.Find("Khungnen");
        var iconGroup = tn.transform.Find("icon");
        var textGroup = tn.transform.Find("Text");

        var slots = new[]
        {
            new { name = "theluc",  cx = -100f, cy =  81.12f, iconW = 70f, iconH = 76f, iconDx = -66f, iconDy =  0.5f },
            new { name = "hoatluc", cx =  122f, cy =  81.12f, iconW = 78f, iconH = 78f, iconDx = -66f, iconDy =  1.5f },
            new { name = "bac",     cx = -100f, cy = -20.00f, iconW = 66f, iconH = 66f, iconDx = -66f, iconDy =  0.0f },
            new { name = "vang",    cx =  122f, cy = -20.00f, iconW = 66f, iconH = 66f, iconDx = -66f, iconDy =  0.0f },
        };

        foreach (var s in slots)
        {
            var bgRt = bgGroup.Find(s.name) as RectTransform;
            if (bgRt != null)
            {
                bgRt.anchoredPosition = new Vector2(s.cx, s.cy);
                bgRt.sizeDelta = new Vector2(191.23f, 71.72f);
                EditorUtility.SetDirty(bgRt);
            }

            var iconTf = iconGroup.Find(s.name);
            if (iconTf != null)
            {
                var iconRt = iconTf as RectTransform;
                iconRt.anchoredPosition = new Vector2(s.cx + s.iconDx, s.cy + s.iconDy);
                iconRt.sizeDelta = new Vector2(s.iconW, s.iconH);
                var img = iconTf.GetComponent<Image>();
                if (img != null)
                {
                    img.preserveAspect = true;
                    EditorUtility.SetDirty(img);
                }
                EditorUtility.SetDirty(iconRt);
            }

            var textTf = textGroup.Find(s.name);
            if (textTf != null)
            {
                var textRt = textTf as RectTransform;
                // Capsule spans [cx - 95.6, cx + 95.6]. Icon sits around cx - 66 (right edge ~ cx - 33).
                // Text box spans [cx - 28, cx + 84] => center cx + 28, width 112, height 44.
                textRt.anchoredPosition = new Vector2(s.cx + 28f, s.cy + 1f);
                textRt.sizeDelta = new Vector2(112f, 44f);
                EditorUtility.SetDirty(textRt);

                var tmp = textTf.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                {
                    tmp.alignment = TextAlignmentOptions.MidlineLeft;
                    tmp.textWrappingMode = TextWrappingModes.NoWrap;
                    tmp.overflowMode = TextOverflowModes.Overflow;
                    tmp.enableAutoSizing = true;
                    tmp.fontSizeMin = 17f;
                    tmp.fontSizeMax = 25f;
                    tmp.fontSize = 25f;
                    EditorUtility.SetDirty(tmp);
                }
            }
        }

        EditorSceneManager.MarkSceneDirty(mainScene);
        EditorSceneManager.SaveScene(mainScene);
        sb.AppendLine("Fixed & saved Assets/Scenes/mainscreen.unity");

        // 2. Also prevent line-wrapping on SharedResourceBarUI in the 9 non-main scenes
        string[] otherScenes = { "heroscreen", "dogiamscreen", "phubanscreen", "bagscreen", "sumscreen", "daocuscreen", "quascreen", "updatehero", "MHoi1" };
        foreach (var scName in otherScenes)
        {
            string path = $"Assets/Scenes/{scName}.unity";
            var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var bar = Object.FindFirstObjectByType<SharedResourceBarUI>();
            if (bar == null) continue;
            var so = new SerializedObject(bar);
            bool changed = false;
            foreach (var field in new[] { "silverText", "goldText", "combatPowerText" })
            {
                var tmp = so.FindProperty(field).objectReferenceValue as TextMeshProUGUI;
                if (tmp == null) continue;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = 22f;
                tmp.fontSizeMax = 36f;
                EditorUtility.SetDirty(tmp);
                changed = true;
            }
            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(sc);
                EditorSceneManager.SaveScene(sc);
                sb.AppendLine($"Updated NoWrap+AutoSize in {path}");
            }
        }

        return sb.ToString();
    }
}
