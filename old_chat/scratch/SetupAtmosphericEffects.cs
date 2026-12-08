using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SetupAtmosphericEffects
{
    private const float ImgW = 768f;
    private const float ImgH = 1376f;

    public static string Apply()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        const string glowPath = "Assets/AssetChuan/Flames/soft_glow.png";
        var importer = AssetImporter.GetAtPath(glowPath) as TextureImporter;
        if (importer != null)
        {
            bool changed = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }
            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                changed = true;
            }
            if (changed) importer.SaveAndReimport();
        }

        var glowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(glowPath);
        if (glowSprite == null) return "ERROR: soft_glow.png sprite not loaded";

        var canvasGo = GameObject.Find("Canvas");
        if (canvasGo == null) return "ERROR: Canvas not found";
        var bgTf = canvasGo.transform.Find("bg");
        if (bgTf == null) return "ERROR: bg not found";

        // 1. Add AmbientBackgroundDrift on bg
        var drift = bgTf.GetComponent<AmbientBackgroundDrift>();
        if (drift == null) drift = bgTf.gameObject.AddComponent<AmbientBackgroundDrift>();
        var soDrift = new SerializedObject(drift);
        soDrift.FindProperty("minScale").floatValue = 1.02f;
        soDrift.FindProperty("maxScale").floatValue = 1.055f;
        soDrift.FindProperty("zoomSpeed").floatValue = 0.35f;
        soDrift.FindProperty("driftAmplitudeX").floatValue = 8f;
        soDrift.FindProperty("driftAmplitudeY").floatValue = 6f;
        soDrift.ApplyModifiedPropertiesWithoutUndo();

        // 2. Boost main Flames floatHeight slightly higher toward chains & lower tower
        var flamesTf = bgTf.Find("Flames");
        if (flamesTf != null)
        {
            for (int i = 0; i < flamesTf.childCount; i++)
            {
                var ff = flamesTf.GetChild(i).GetComponent<FloatingFlame>();
                if (ff != null)
                {
                    var soFf = new SerializedObject(ff);
                    var hProp = soFf.FindProperty("floatHeight");
                    if (hProp.floatValue < 170f)
                    {
                        hProp.floatValue *= 1.55f;
                        soFf.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
            }
        }

        // 3. Create TowerGlows inside bg (for moon halo, tower windows, rune wall)
        var oldGlows = bgTf.Find("TowerGlows");
        if (oldGlows != null) Object.DestroyImmediate(oldGlows.gameObject);

        var glowsRoot = new GameObject("TowerGlows", typeof(RectTransform));
        var glowsRect = glowsRoot.GetComponent<RectTransform>();
        glowsRect.SetParent(bgTf, false);
        glowsRect.anchorMin = Vector2.zero;
        glowsRect.anchorMax = Vector2.one;
        glowsRect.offsetMin = Vector2.zero;
        glowsRect.offsetMax = Vector2.zero;

        CreateGlow(glowsRect, glowSprite, "Glow_Moon",          319f, 305f, 440f, new Color(0.76f, 0.88f, 1.00f), 0.08f, 0.22f, 0.70f, 1.30f, 0.04f, 0.0f);
        CreateGlow(glowsRect, glowSprite, "Glow_UpperWindow",   507f, 325f, 150f, new Color(1.00f, 0.56f, 0.16f), 0.25f, 0.68f, 2.60f, 6.10f, 0.12f, 0.8f);
        CreateGlow(glowsRect, glowSprite, "Glow_LeftShrine",    361f, 365f, 160f, new Color(1.00f, 0.58f, 0.20f), 0.16f, 0.45f, 2.10f, 4.90f, 0.09f, 2.1f);
        CreateGlow(glowsRect, glowSprite, "Glow_RuneWall",      481f, 540f, 185f, new Color(1.00f, 0.42f, 0.35f), 0.12f, 0.40f, 1.60f, 3.70f, 0.10f, 3.4f);
        CreateGlow(glowsRect, glowSprite, "Glow_LowerCorridor", 633f, 660f, 155f, new Color(1.00f, 0.52f, 0.16f), 0.22f, 0.58f, 2.80f, 5.70f, 0.11f, 4.7f);

        // 4. Create SpiritEmbers inside bg (rising from lower clouds all the way to the top sky)
        var oldEmbers = bgTf.Find("SpiritEmbers");
        if (oldEmbers != null) Object.DestroyImmediate(oldEmbers.gameObject);

        var embersGo = new GameObject("SpiritEmbers", typeof(RectTransform), typeof(SpiritEmberSpawner));
        var embersRect = embersGo.GetComponent<RectTransform>();
        embersRect.SetParent(bgTf, false);
        embersRect.anchorMin = Vector2.zero;
        embersRect.anchorMax = Vector2.one;
        embersRect.offsetMin = Vector2.zero;
        embersRect.offsetMax = Vector2.zero;

        string[] flamePaths = new[]
        {
            "Assets/AssetChuan/Flames/flame_cyan_left.png",
            "Assets/AssetChuan/Flames/flame_violet_center.png",
            "Assets/AssetChuan/Flames/flame_cyan_right.png",
            "Assets/AssetChuan/Flames/flame_purple_big.png",
            "Assets/AssetChuan/Flames/flame_red_big.png",
            "Assets/AssetChuan/Flames/flame_red_small.png",
            "Assets/AssetChuan/Flames/flame_orange_small.png"
        };

        var spawner = embersGo.GetComponent<SpiritEmberSpawner>();
        var soSpawner = new SerializedObject(spawner);
        var arrProp = soSpawner.FindProperty("emberSprites");
        arrProp.arraySize = flamePaths.Length;
        for (int i = 0; i < flamePaths.Length; i++)
        {
            arrProp.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(flamePaths[i]);
        }
        soSpawner.FindProperty("emberCount").intValue = 22;
        soSpawner.FindProperty("minSize").floatValue = 18f;
        soSpawner.FindProperty("maxSize").floatValue = 44f;
        soSpawner.ApplyModifiedPropertiesWithoutUndo();

        // 5. Re-link GameName to LoadingManager.gameTitleRect cleanly if user renamed gamenaem -> GameName
        var loadingMgr = Object.FindFirstObjectByType<LoadingManager>();
        var gameNameGo = GameObject.Find("GameName");
        if (loadingMgr != null && gameNameGo != null)
        {
            var soMgr = new SerializedObject(loadingMgr);
            soMgr.FindProperty("gameTitleRect").objectReferenceValue = gameNameGo.GetComponent<RectTransform>();
            soMgr.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();

        return "OK: Atmospheric effects (TowerGlows, SpiritEmbers, AmbientBackgroundDrift) added and scene saved.";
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
