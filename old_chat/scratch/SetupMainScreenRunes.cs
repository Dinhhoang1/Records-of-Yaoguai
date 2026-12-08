using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SetupMainScreenRunes
{
    private const float ImgW = 768f;
    private const float ImgH = 1376f;

    private struct RuneSpec
    {
        public string name;
        public string path;
        public float x1, y1, x2, y2;
        public float phase;
    }

    public static string Apply()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        var specs = new[]
        {
            new RuneSpec { name = "Rune_LowerFarLeft", path = "Assets/AssetChuan/Runes/rune_lower_farleft.png", x1 = 130, y1 = 948,  x2 = 225, y2 = 1072, phase = 0.0f },
            new RuneSpec { name = "Rune_LowerLeft",    path = "Assets/AssetChuan/Runes/rune_lower_left.png",    x1 = 282, y1 = 1005, x2 = 345, y2 = 1102, phase = 0.7f },
            new RuneSpec { name = "Rune_LowerMid",     path = "Assets/AssetChuan/Runes/rune_lower_mid.png",     x1 = 435, y1 = 970,  x2 = 476, y2 = 1180, phase = 1.4f },
            new RuneSpec { name = "Rune_LowerRight",   path = "Assets/AssetChuan/Runes/rune_lower_right.png",   x1 = 572, y1 = 932,  x2 = 622, y2 = 1065, phase = 2.1f },
            new RuneSpec { name = "Rune_UpperMid",     path = "Assets/AssetChuan/Runes/rune_upper_mid.png",     x1 = 455, y1 = 455,  x2 = 550, y2 = 600,  phase = 2.8f },
            new RuneSpec { name = "Rune_UpperRight",   path = "Assets/AssetChuan/Runes/rune_upper_right.png",   x1 = 568, y1 = 380,  x2 = 626, y2 = 536,  phase = 3.5f },
        };

        foreach (var s in specs)
        {
            var imp = AssetImporter.GetAtPath(s.path) as TextureImporter;
            if (imp != null)
            {
                bool ch = false;
                if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; ch = true; }
                if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; ch = true; }
                if (imp.mipmapEnabled) { imp.mipmapEnabled = false; ch = true; }
                if (ch) imp.SaveAndReimport();
            }
        }

        if (SceneManager.GetActiveScene().path != "Assets/Scenes/mainscreen.unity")
        {
            if (SceneManager.GetActiveScene().isDirty) return "ABORT: Active scene is dirty.";
            EditorSceneManager.OpenScene("Assets/Scenes/mainscreen.unity", OpenSceneMode.Single);
        }

        var bgTf = GameObject.Find("Canvas")?.transform.Find("bg");
        if (bgTf == null) return "ERROR: Canvas/bg not found";

        var oldRunes = bgTf.Find("PillarRunes");
        if (oldRunes != null) Object.DestroyImmediate(oldRunes.gameObject);

        var runesRoot = new GameObject("PillarRunes", typeof(RectTransform));
        var rootRt = runesRoot.GetComponent<RectTransform>();
        rootRt.SetParent(bgTf, false);
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;
        // Place behind DriftingMist & Embers so mist drifts naturally in front of distant cliffs
        rootRt.SetAsFirstSibling();

        int count = 0;
        foreach (var s in specs)
        {
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(s.path);
            if (sp == null) continue;

            var go = new GameObject(s.name, typeof(RectTransform), typeof(RuneGlowPulse));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(rootRt, false);
            rt.anchorMin = new Vector2(s.x1 / ImgW, 1f - (s.y2 / ImgH));
            rt.anchorMax = new Vector2(s.x2 / ImgW, 1f - (s.y1 / ImgH));
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            // Layer 1: Base warm glow
            var baseGo = new GameObject("BaseGlow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var baseRt = baseGo.GetComponent<RectTransform>();
            baseRt.SetParent(rt, false);
            baseRt.anchorMin = Vector2.zero;
            baseRt.anchorMax = Vector2.one;
            baseRt.offsetMin = Vector2.zero;
            baseRt.offsetMax = Vector2.zero;
            var baseImg = baseGo.GetComponent<Image>();
            baseImg.sprite = sp;
            baseImg.raycastTarget = false;

            // Layer 2: Flowing energy sweep
            var sweepGo = new GameObject("SweepGlow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var sweepRt = sweepGo.GetComponent<RectTransform>();
            sweepRt.SetParent(rt, false);
            sweepRt.anchorMin = Vector2.zero;
            sweepRt.anchorMax = Vector2.one;
            sweepRt.offsetMin = Vector2.zero;
            sweepRt.offsetMax = Vector2.zero;
            var sweepImg = sweepGo.GetComponent<Image>();
            sweepImg.sprite = sp;
            sweepImg.type = Image.Type.Filled;
            sweepImg.fillMethod = Image.FillMethod.Vertical;
            sweepImg.fillOrigin = (int)Image.OriginVertical.Top;
            sweepImg.raycastTarget = false;

            var pulse = go.GetComponent<RuneGlowPulse>();
            var so = new SerializedObject(pulse);
            so.FindProperty("baseGlowImage").objectReferenceValue = baseImg;
            so.FindProperty("sweepGlowImage").objectReferenceValue = sweepImg;
            so.FindProperty("cycleDuration").floatValue = 4.5f;
            so.FindProperty("phaseOffset").floatValue = s.phase;
            so.ApplyModifiedPropertiesWithoutUndo();

            count++;
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();

        return $"OK: Created {count} animated stone-pillar rune overlays.";
    }
}
