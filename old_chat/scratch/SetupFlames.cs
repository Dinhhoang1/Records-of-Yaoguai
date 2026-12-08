using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SetupFlames
{
    private const float ImgW = 768f;
    private const float ImgH = 1376f;

    private struct FlameSpec
    {
        public string name;
        public string path;
        public float x1, y1, x2, y2;
        public float ampY, speedY, ampX, phase;
    }

    public static string Apply()
    {
        string[] texPaths = new[]
        {
            "Assets/AssetChuan/loading_bg_clean.png",
            "Assets/AssetChuan/Flames/flame_cyan_left.png",
            "Assets/AssetChuan/Flames/flame_violet_center.png",
            "Assets/AssetChuan/Flames/flame_cyan_right.png",
            "Assets/AssetChuan/Flames/flame_purple_big.png",
            "Assets/AssetChuan/Flames/flame_red_big.png",
            "Assets/AssetChuan/Flames/flame_red_small.png",
            "Assets/AssetChuan/Flames/flame_orange_small.png"
        };

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        foreach (string tp in texPaths)
        {
            var importer = AssetImporter.GetAtPath(tp) as TextureImporter;
            if (importer != null)
            {
                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    changed = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    changed = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    changed = true;
                }
                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }
        }

        var active = SceneManager.GetActiveScene();
        if (active.path != "Assets/Scenes/loadingscene.unity")
        {
            EditorSceneManager.OpenScene("Assets/Scenes/loadingscene.unity", OpenSceneMode.Single);
        }

        var canvasGo = GameObject.Find("Canvas");
        if (canvasGo == null) return "ERROR: Canvas not found";
        var bgTf = canvasGo.transform.Find("bg");
        if (bgTf == null) return "ERROR: bg not found";

        var cleanBgSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/AssetChuan/loading_bg_clean.png");
        if (cleanBgSprite == null) return "ERROR: Could not load loading_bg_clean.png sprite";

        var bgImg = bgTf.GetComponent<Image>();
        bgImg.sprite = cleanBgSprite;

        // Remove previous Flames container if re-running
        var oldFlames = bgTf.Find("Flames");
        if (oldFlames != null)
        {
            Object.DestroyImmediate(oldFlames.gameObject);
        }

        var flamesRoot = new GameObject("Flames", typeof(RectTransform));
        var rootRect = flamesRoot.GetComponent<RectTransform>();
        rootRect.SetParent(bgTf, false);
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        var specs = new[]
        {
            new FlameSpec { name = "Flame_CyanLeft",     path = "Assets/AssetChuan/Flames/flame_cyan_left.png",     x1 = 85,  y1 = 835,  x2 = 195, y2 = 955,  ampY = 120f, speedY = 1.45f, ampX = 16f, phase = 0.0f },
            new FlameSpec { name = "Flame_VioletCenter", path = "Assets/AssetChuan/Flames/flame_violet_center.png", x1 = 430, y1 = 935,  x2 = 500, y2 = 1020, ampY = 110f, speedY = 1.65f, ampX = 14f, phase = 1.3f },
            new FlameSpec { name = "Flame_CyanRight",    path = "Assets/AssetChuan/Flames/flame_cyan_right.png",    x1 = 622, y1 = 885,  x2 = 698, y2 = 975,  ampY = 115f, speedY = 1.30f, ampX = 15f, phase = 2.5f },
            new FlameSpec { name = "Flame_PurpleBig",    path = "Assets/AssetChuan/Flames/flame_purple_big.png",    x1 = 190, y1 = 1065, x2 = 295, y2 = 1225, ampY = 145f, speedY = 1.20f, ampX = 18f, phase = 3.7f },
            new FlameSpec { name = "Flame_RedBig",       path = "Assets/AssetChuan/Flames/flame_red_big.png",       x1 = 565, y1 = 1005, x2 = 665, y2 = 1135, ampY = 135f, speedY = 1.35f, ampX = 16f, phase = 4.9f },
            new FlameSpec { name = "Flame_RedSmall",     path = "Assets/AssetChuan/Flames/flame_red_small.png",     x1 = 26,  y1 = 965,  x2 = 74,  y2 = 1025, ampY = 95f,  speedY = 1.85f, ampX = 12f, phase = 5.6f },
            new FlameSpec { name = "Flame_OrangeSmall",  path = "Assets/AssetChuan/Flames/flame_orange_small.png",  x1 = 92,  y1 = 1205, x2 = 146, y2 = 1265, ampY = 100f, speedY = 1.75f, ampX = 12f, phase = 0.8f },
        };

        int created = 0;
        foreach (var s in specs)
        {
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(s.path);
            if (sp == null) continue;

            var go = new GameObject(s.name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(FloatingFlame));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(rootRect, false);
            rt.anchorMin = new Vector2(s.x1 / ImgW, 1f - (s.y2 / ImgH));
            rt.anchorMax = new Vector2(s.x2 / ImgW, 1f - (s.y1 / ImgH));
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var img = go.GetComponent<Image>();
            img.sprite = sp;
            img.preserveAspect = true;
            img.raycastTarget = false;

            var ff = go.GetComponent<FloatingFlame>();
            var so = new SerializedObject(ff);
            so.FindProperty("floatHeight").floatValue = s.ampY;
            so.FindProperty("floatSpeedY").floatValue = s.speedY;
            so.FindProperty("swayAmplitudeX").floatValue = s.ampX;
            so.FindProperty("phaseOffset").floatValue = s.phase;
            so.ApplyModifiedPropertiesWithoutUndo();

            created++;
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();

        return $"OK: Swapped clean bg and created {created} animated floating flames.";
    }
}
