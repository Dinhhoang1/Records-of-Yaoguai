using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;

public static class SetupLoadingFX
{
    public static string Go()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/loadingscene.unity", OpenSceneMode.Single);
        var mistTex = AssetDatabase.LoadAssetAtPath<Texture>("Assets/AssetChuan/Flames/mist_tile.png");
        var glowSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/AssetChuan/Flames/soft_glow.png");
        if (mistTex == null || glowSprite == null) return "ERR: mist_tile or soft_glow not found";

        GameObject bgGo = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            var t = root.transform.Find("bg");
            if (t != null) { bgGo = t.gameObject; break; }
        }
        if (bgGo == null) return "ERR: Canvas/bg not found";

        // 1. Keep background bright (remove AmbientLightCycle / missing script and reset bg color to white)
        var oldCycle = bgGo.GetComponent("AmbientLightCycle");
        if (oldCycle != null) Object.DestroyImmediate(oldCycle);
        GameObjectUtility.RemoveMonoBehavioursWithMissingScript(bgGo);
        var bgImg = bgGo.GetComponent<Image>();
        if (bgImg != null) bgImg.color = Color.white;

        // 2. Keep DriftingClouds (3 ScrollingMistLayers)
        var oldClouds = bgGo.transform.Find("DriftingClouds");
        if (oldClouds != null) Object.DestroyImmediate(oldClouds.gameObject);

        var cloudsGo = new GameObject("DriftingClouds", typeof(RectTransform));
        var cloudsRt = cloudsGo.GetComponent<RectTransform>();
        cloudsRt.SetParent(bgGo.transform, false);
        cloudsRt.SetSiblingIndex(0);
        cloudsRt.anchorMin = Vector2.zero;
        cloudsRt.anchorMax = Vector2.one;
        cloudsRt.offsetMin = Vector2.zero;
        cloudsRt.offsetMax = Vector2.zero;

        CreateMistLayer(cloudsRt, "Cloud_MoonHigh", mistTex,
            new Vector2(0f, 0.56f), new Vector2(1f, 0.96f),
            new Color(0.78f, 0.86f, 1.00f, 0.22f),
            -0.022f, -0.001f, 1.25f, 8f, 0.35f, 0.14f, 0.30f, 0.48f, 0.0f);

        CreateMistLayer(cloudsRt, "Cloud_MidTower", mistTex,
            new Vector2(0f, 0.30f), new Vector2(1f, 0.66f),
            new Color(0.72f, 0.76f, 0.92f, 0.22f),
            -0.014f, 0.0012f, 1.15f, 10f, 0.38f, 0.15f, 0.28f, 0.38f, 2.1f);

        CreateMistLayer(cloudsRt, "Cloud_LowFog", mistTex,
            new Vector2(0f, 0.00f), new Vector2(1f, 0.38f),
            new Color(0.60f, 0.56f, 0.78f, 0.26f),
            -0.028f, -0.002f, 1.35f, 12f, 0.42f, 0.18f, 0.34f, 0.52f, 4.2f);

        // 3. Configure TowerGlows: remove Glow_AmbientSky; make tower lamps cycle dimly <-> brightly
        var towerGlows = bgGo.transform.Find("TowerGlows");
        if (towerGlows != null)
        {
            var oldWash = towerGlows.Find("Glow_AmbientSky");
            if (oldWash != null) Object.DestroyImmediate(oldWash.gameObject);

            // Clean old local dim masks before recreating
            for (int i = towerGlows.childCount - 1; i >= 0; i--)
            {
                var child = towerGlows.GetChild(i);
                if (child.name.StartsWith("Dim_")) Object.DestroyImmediate(child.gameObject);
            }

            ConfigureLamp(towerGlows, glowSprite, "Glow_UpperWindow", new Vector2(190f, 190f), new Vector2(86f, 86f),
                0.02f, 0.92f, 1.55f, 3.1f, 0.22f, 0.0f, 0.68f);
            ConfigureLamp(towerGlows, glowSprite, "Glow_LeftShrine", new Vector2(195f, 195f), new Vector2(92f, 92f),
                0.02f, 0.88f, 1.40f, 2.8f, 0.20f, 1.4f, 0.65f);
            ConfigureLamp(towerGlows, glowSprite, "Glow_RuneWall", new Vector2(215f, 215f), new Vector2(105f, 105f),
                0.02f, 0.90f, 1.35f, 2.6f, 0.22f, 2.7f, 0.62f);
            ConfigureLamp(towerGlows, glowSprite, "Glow_LowerCorridor", new Vector2(185f, 185f), new Vector2(88f, 88f),
                0.02f, 0.92f, 1.65f, 3.3f, 0.22f, 4.0f, 0.68f);

            var glowMoon = towerGlows.Find("Glow_Moon")?.GetComponent<AmbientPulseGlow>();
            if (glowMoon != null)
            {
                var soMoon = new SerializedObject(glowMoon);
                soMoon.FindProperty("minAlpha").floatValue = 0.06f;
                soMoon.FindProperty("maxAlpha").floatValue = 0.34f;
                soMoon.FindProperty("speedPrimary").floatValue = 1.0f;
                soMoon.FindProperty("speedSecondary").floatValue = 2.0f;
                soMoon.FindProperty("scalePulse").floatValue = 0.06f;
                soMoon.FindProperty("oppositeDimImage").objectReferenceValue = null;
                soMoon.FindProperty("maxDimAlpha").floatValue = 0f;
                soMoon.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "OK: Restored bright bg; wired DriftingClouds + local dim-to-bright lantern glows on loadingscene.unity.";
    }

    static void ConfigureLamp(
        Transform towerGlows,
        Sprite glowSprite,
        string glowName,
        Vector2 glowSize,
        Vector2 dimSize,
        float minA,
        float maxA,
        float sp1,
        float sp2,
        float scalePulse,
        float phase,
        float maxDimA)
    {
        var glowTf = towerGlows.Find(glowName);
        if (glowTf == null) return;

        var glowRt = glowTf.GetComponent<RectTransform>();
        glowRt.sizeDelta = glowSize;

        var dimGo = new GameObject($"Dim_{glowName}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var dimRt = dimGo.GetComponent<RectTransform>();
        dimRt.SetParent(towerGlows, false);
        dimRt.SetSiblingIndex(0);
        dimRt.anchorMin = glowRt.anchorMin;
        dimRt.anchorMax = glowRt.anchorMax;
        dimRt.pivot = glowRt.pivot;
        dimRt.anchoredPosition = glowRt.anchoredPosition;
        dimRt.sizeDelta = dimSize;

        var dimImg = dimGo.GetComponent<Image>();
        dimImg.sprite = glowSprite;
        dimImg.color = new Color(0.05f, 0.06f, 0.12f, 0.35f);
        dimImg.raycastTarget = false;

        var pulse = glowTf.GetComponent<AmbientPulseGlow>();
        if (pulse != null)
        {
            var so = new SerializedObject(pulse);
            so.FindProperty("minAlpha").floatValue = minA;
            so.FindProperty("maxAlpha").floatValue = maxA;
            so.FindProperty("speedPrimary").floatValue = sp1;
            so.FindProperty("speedSecondary").floatValue = sp2;
            so.FindProperty("scalePulse").floatValue = scalePulse;
            so.FindProperty("phaseOffset").floatValue = phase;
            so.FindProperty("oppositeDimImage").objectReferenceValue = dimImg;
            so.FindProperty("maxDimAlpha").floatValue = maxDimA;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    static void CreateMistLayer(
        Transform parent,
        string name,
        Texture tex,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Color color,
        float speedX,
        float speedY,
        float tileX,
        float ampY,
        float floatSpY,
        float minA,
        float maxA,
        float alphaSp,
        float phase)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage), typeof(ScrollingMistLayer));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var ri = go.GetComponent<RawImage>();
        ri.texture = tex;
        ri.color = color;
        ri.raycastTarget = false;

        var mist = go.GetComponent<ScrollingMistLayer>();
        var so = new SerializedObject(mist);
        so.FindProperty("scrollSpeedX").floatValue = speedX;
        so.FindProperty("scrollSpeedY").floatValue = speedY;
        so.FindProperty("uvTilingX").floatValue = tileX;
        so.FindProperty("floatAmplitudeY").floatValue = ampY;
        so.FindProperty("floatSpeedY").floatValue = floatSpY;
        so.FindProperty("minAlpha").floatValue = minA;
        so.FindProperty("maxAlpha").floatValue = maxA;
        so.FindProperty("alphaSpeed").floatValue = alphaSp;
        so.FindProperty("phaseOffset").floatValue = phase;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
