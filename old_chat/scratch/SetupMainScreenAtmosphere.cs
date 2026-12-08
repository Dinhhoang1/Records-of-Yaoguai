using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SetupMainScreenAtmosphere
{
    private const float ImgW = 768f;
    private const float ImgH = 1376f;

    public static string Apply()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // Import mainscreen_bg_clean.png as Sprite (no mipmaps)
        const string cleanBgPath = "Assets/AssetChuan/mainscreen_bg_clean.png";
        var bgImp = AssetImporter.GetAtPath(cleanBgPath) as TextureImporter;
        if (bgImp != null)
        {
            bool ch = false;
            if (bgImp.textureType != TextureImporterType.Sprite) { bgImp.textureType = TextureImporterType.Sprite; ch = true; }
            if (bgImp.mipmapEnabled) { bgImp.mipmapEnabled = false; ch = true; }
            if (ch) bgImp.SaveAndReimport();
        }

        // Import mist_tile.png with Repeat wrapMode so RawImage UV scrolling loops seamlessly
        const string mistPath = "Assets/AssetChuan/Flames/mist_tile.png";
        var mistImp = AssetImporter.GetAtPath(mistPath) as TextureImporter;
        if (mistImp != null)
        {
            bool ch = false;
            if (mistImp.textureType != TextureImporterType.Default) { mistImp.textureType = TextureImporterType.Default; ch = true; }
            if (mistImp.wrapMode != TextureWrapMode.Repeat) { mistImp.wrapMode = TextureWrapMode.Repeat; ch = true; }
            if (mistImp.mipmapEnabled) { mistImp.mipmapEnabled = false; ch = true; }
            if (ch) mistImp.SaveAndReimport();
        }

        if (SceneManager.GetActiveScene().path != "Assets/Scenes/mainscreen.unity")
        {
            if (SceneManager.GetActiveScene().isDirty) return "ABORT: Active scene is dirty.";
            EditorSceneManager.OpenScene("Assets/Scenes/mainscreen.unity", OpenSceneMode.Single);
        }

        var canvasGo = GameObject.Find("Canvas");
        if (canvasGo == null) return "ERROR: Canvas not found";
        var bgTf = canvasGo.transform.Find("bg");
        if (bgTf == null) return "ERROR: bg not found";

        var cleanBgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(cleanBgPath);
        if (cleanBgSprite != null)
        {
            bgTf.GetComponent<Image>().sprite = cleanBgSprite;
        }

        // Subtle ambient breathing on bg
        var drift = bgTf.GetComponent<AmbientBackgroundDrift>();
        if (drift == null) drift = bgTf.gameObject.AddComponent<AmbientBackgroundDrift>();
        var soDrift = new SerializedObject(drift);
        soDrift.FindProperty("minScale").floatValue = 1.015f;
        soDrift.FindProperty("maxScale").floatValue = 1.038f;
        soDrift.FindProperty("zoomSpeed").floatValue = 0.28f;
        soDrift.FindProperty("driftAmplitudeX").floatValue = 5f;
        soDrift.FindProperty("driftAmplitudeY").floatValue = 4f;
        soDrift.ApplyModifiedPropertiesWithoutUndo();

        // 1. Drifting Mist Layers (left -> right & slightly upward matching the wind in art)
        var mistTex = AssetDatabase.LoadAssetAtPath<Texture2D>(mistPath);
        var oldMist = bgTf.Find("DriftingMist");
        if (oldMist != null) Object.DestroyImmediate(oldMist.gameObject);

        var mistRoot = new GameObject("DriftingMist", typeof(RectTransform));
        var mistRootRt = mistRoot.GetComponent<RectTransform>();
        mistRootRt.SetParent(bgTf, false);
        mistRootRt.anchorMin = Vector2.zero;
        mistRootRt.anchorMax = Vector2.one;
        mistRootRt.offsetMin = Vector2.zero;
        mistRootRt.offsetMax = Vector2.zero;

        if (mistTex != null)
        {
            CreateMistLayer(mistRootRt, mistTex, "Mist_LowerValley", 0.20f, 0.48f, -0.015f, -0.002f, 1.30f, 0.16f, 0.28f, 0.0f);
            CreateMistLayer(mistRootRt, mistTex, "Mist_MidValley",   0.38f, 0.68f, -0.010f, -0.0015f, 1.10f, 0.18f, 0.30f, 2.1f);
            CreateMistLayer(mistRootRt, mistTex, "Mist_UpperGorge",  0.58f, 0.88f, -0.006f, -0.001f, 1.45f, 0.12f, 0.22f, 4.3f);
        }

        // 2. Torch, Temple & Moon Glows
        var glowSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/AssetChuan/Flames/soft_glow.png");
        var oldGlows = bgTf.Find("SceneGlows");
        if (oldGlows != null) Object.DestroyImmediate(oldGlows.gameObject);

        var glowsRoot = new GameObject("SceneGlows", typeof(RectTransform));
        var glowsRect = glowsRoot.GetComponent<RectTransform>();
        glowsRect.SetParent(bgTf, false);
        glowsRect.anchorMin = Vector2.zero;
        glowsRect.anchorMax = Vector2.one;
        glowsRect.offsetMin = Vector2.zero;
        glowsRect.offsetMax = Vector2.zero;

        if (glowSprite != null)
        {
            CreateGlow(glowsRect, glowSprite, "Glow_MoonCloud",    500f,  118f, 340f, new Color(0.85f, 0.88f, 1.00f), 0.08f, 0.18f, 0.60f, 1.20f, 0.04f, 0.0f);
            CreateGlow(glowsRect, glowSprite, "Glow_LeftTemple",   144f,  504f,  90f, new Color(1.00f, 0.65f, 0.25f), 0.16f, 0.42f, 2.10f, 4.80f, 0.08f, 1.1f);
            CreateGlow(glowsRect, glowSprite, "Glow_RightTemple",  692f,  379f,  95f, new Color(1.00f, 0.65f, 0.25f), 0.16f, 0.42f, 2.30f, 5.10f, 0.08f, 2.4f);
            CreateGlow(glowsRect, glowSprite, "Glow_ShrineCenter", 619f, 1206f, 115f, new Color(1.00f, 0.50f, 0.16f), 0.22f, 0.56f, 2.50f, 5.60f, 0.10f, 3.2f);
            CreateGlow(glowsRect, glowSprite, "Glow_ShrineTorchL", 441f, 1214f,  95f, new Color(1.00f, 0.58f, 0.18f), 0.24f, 0.62f, 2.80f, 6.20f, 0.12f, 4.1f);
            CreateGlow(glowsRect, glowSprite, "Glow_ShrineTorchR", 715f, 1185f,  95f, new Color(1.00f, 0.58f, 0.18f), 0.24f, 0.62f, 2.60f, 5.90f, 0.12f, 5.0f);
        }

        // 3. Slow Directional Spirit Embers drifting left-to-right & upward along the valley wind
        var oldEmbers = bgTf.Find("MainScreenEmbers");
        if (oldEmbers != null) Object.DestroyImmediate(oldEmbers.gameObject);

        var embersGo = new GameObject("MainScreenEmbers", typeof(RectTransform), typeof(SpiritEmberSpawner));
        var embersRect = embersGo.GetComponent<RectTransform>();
        embersRect.SetParent(bgTf, false);
        embersRect.anchorMin = Vector2.zero;
        embersRect.anchorMax = Vector2.one;
        embersRect.offsetMin = Vector2.zero;
        embersRect.offsetMax = Vector2.zero;

        string[] wispPaths = new[]
        {
            "Assets/AssetChuan/Flames/flame_cyan_left.png",
            "Assets/AssetChuan/Flames/flame_cyan_right.png",
            "Assets/AssetChuan/Flames/flame_violet_center.png",
            "Assets/AssetChuan/Flames/flame_orange_small.png",
            "Assets/AssetChuan/Flames/soft_glow.png"
        };

        var spawner = embersGo.GetComponent<SpiritEmberSpawner>();
        var soS = new SerializedObject(spawner);
        var arrProp = soS.FindProperty("emberSprites");
        arrProp.arraySize = wispPaths.Length;
        for (int i = 0; i < wispPaths.Length; i++)
        {
            arrProp.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(wispPaths[i]);
        }
        soS.FindProperty("emberCount").intValue = 20;
        soS.FindProperty("minStartY").floatValue = 0.16f;
        soS.FindProperty("maxStartY").floatValue = 0.44f;
        soS.FindProperty("endY").floatValue = 0.88f;
        soS.FindProperty("minX").floatValue = -0.05f;
        soS.FindProperty("maxX").floatValue = 0.85f;
        soS.FindProperty("minRiseDuration").floatValue = 14.0f;
        soS.FindProperty("maxRiseDuration").floatValue = 23.0f;
        soS.FindProperty("minSize").floatValue = 12f;
        soS.FindProperty("maxSize").floatValue = 30f;
        soS.FindProperty("windDriftX").floatValue = 0.22f;
        soS.FindProperty("swayAmplitudeX").floatValue = 0.025f;
        soS.FindProperty("maxTiltDeg").floatValue = 12f;
        soS.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();

        return "OK: Added clean bg, 3 drifting mist layers, 6 glows, and 20 slow directional wisps to mainscreen.";
    }

    private static void CreateMistLayer(
        RectTransform parent,
        Texture2D tex,
        string name,
        float minY,
        float maxY,
        float speedX,
        float speedY,
        float tilingX,
        float minAlpha,
        float maxAlpha,
        float phase)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage), typeof(ScrollingMistLayer));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(0f, minY);
        rt.anchorMax = new Vector2(1f, maxY);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var raw = go.GetComponent<RawImage>();
        raw.texture = tex;
        raw.color = new Color(1f, 1f, 1f, (minAlpha + maxAlpha) * 0.5f);
        raw.raycastTarget = false;

        var layer = go.GetComponent<ScrollingMistLayer>();
        var so = new SerializedObject(layer);
        so.FindProperty("scrollSpeedX").floatValue = speedX;
        so.FindProperty("scrollSpeedY").floatValue = speedY;
        so.FindProperty("uvTilingX").floatValue = tilingX;
        so.FindProperty("minAlpha").floatValue = minAlpha;
        so.FindProperty("maxAlpha").floatValue = maxAlpha;
        so.FindProperty("phaseOffset").floatValue = phase;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateGlow(
        RectTransform parent,
        Sprite sprite,
        string name,
        float px,
        float py,
        float size,
        Color color,
        float minA,
        float maxA,
        float spd1,
        float spd2,
        float scalePulse,
        float phase)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(AmbientPulseGlow));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);

        Vector2 anchor = new Vector2(px / ImgW, 1f - (py / ImgH));
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(size, size);

        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;

        var pulse = go.GetComponent<AmbientPulseGlow>();
        var so = new SerializedObject(pulse);
        so.FindProperty("minAlpha").floatValue = minA;
        so.FindProperty("maxAlpha").floatValue = maxA;
        so.FindProperty("speedPrimary").floatValue = spd1;
        so.FindProperty("speedSecondary").floatValue = spd2;
        so.FindProperty("scalePulse").floatValue = scalePulse;
        so.FindProperty("phaseOffset").floatValue = phase;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
