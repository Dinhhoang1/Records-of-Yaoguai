using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SetupLoadingScene
{
    private const string LoadingScenePath = "Assets/Scenes/loadingscene.unity";

    public static string CheckActiveScene()
    {
        var active = SceneManager.GetActiveScene();
        return $"Active={active.path}, isDirty={active.isDirty}";
    }

    public static string Apply()
    {
        var active = SceneManager.GetActiveScene();
        if (active.path != LoadingScenePath)
        {
            if (active.isDirty)
            {
                return $"ABORT: Active scene '{active.path}' has unsaved changes. Please save or switch to loadingscene first.";
            }
            EditorSceneManager.OpenScene(LoadingScenePath, OpenSceneMode.Single);
        }

        // 1. Setup Canvas & ResponsiveCanvasScaler
        var canvasGo = GameObject.Find("Canvas");
        if (canvasGo == null) return "ERROR: Canvas not found";

        var canvas = canvasGo.GetComponent<Canvas>();
        var mainCam = Camera.main;
        if (canvas != null && mainCam != null)
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = mainCam;
            canvas.planeDistance = 100f;
        }

        var responsive = canvasGo.GetComponent<ResponsiveCanvasScaler>();
        if (responsive == null)
        {
            responsive = canvasGo.AddComponent<ResponsiveCanvasScaler>();
        }
        var soScaler = new SerializedObject(responsive);
        soScaler.FindProperty("referenceResolution").vector2Value = new Vector2(1080f, 1920f);
        soScaler.ApplyModifiedPropertiesWithoutUndo();

        // 2. Setup bg full-bleed with AspectRatioFitter
        var bgTransform = canvasGo.transform.Find("bg");
        if (bgTransform != null)
        {
            var bgRect = bgTransform.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;

            var fitter = bgTransform.GetComponent<AspectRatioFitter>();
            if (fitter == null) fitter = bgTransform.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;

            var bgImg = bgTransform.GetComponent<Image>();
            if (bgImg != null && bgImg.sprite != null)
            {
                var rect = bgImg.sprite.rect;
                if (rect.height > 0f)
                {
                    fitter.aspectRatio = rect.width / rect.height;
                }
            }
            bgTransform.SetAsFirstSibling();
        }

        // 3. Create or reuse SafeArea container
        var safeAreaTransform = canvasGo.transform.Find("SafeArea");
        RectTransform safeAreaRect;
        if (safeAreaTransform == null)
        {
            var safeGo = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeAreaFitter));
            safeAreaRect = safeGo.GetComponent<RectTransform>();
            safeAreaRect.SetParent(canvasGo.transform, false);
            safeAreaRect.anchorMin = Vector2.zero;
            safeAreaRect.anchorMax = Vector2.one;
            safeAreaRect.offsetMin = Vector2.zero;
            safeAreaRect.offsetMax = Vector2.zero;
            safeAreaRect.SetSiblingIndex(1);
        }
        else
        {
            safeAreaRect = safeAreaTransform.GetComponent<RectTransform>();
            if (safeAreaTransform.GetComponent<SafeAreaFitter>() == null)
            {
                safeAreaTransform.gameObject.AddComponent<SafeAreaFitter>();
            }
        }

        // Move UI elements into SafeArea while preserving world/anchored positions
        Transform titleTf = FindChildRecursive(canvasGo.transform, "gamenaem");
        Transform loadingTf = FindChildRecursive(canvasGo.transform, "loading");
        Transform enterTf = FindChildRecursive(canvasGo.transform, "Vaogaem");

        if (titleTf != null && titleTf.parent != safeAreaRect) titleTf.SetParent(safeAreaRect, true);
        if (loadingTf != null && loadingTf.parent != safeAreaRect) loadingTf.SetParent(safeAreaRect, true);
        if (enterTf != null && enterTf.parent != safeAreaRect) enterTf.SetParent(safeAreaRect, true);

        // 4. Upgrade loading bar (dark track + light fill + centered/clean TMP text)
        Image fillImg = null;
        TextMeshProUGUI loadingTmp = null;
        if (loadingTf != null)
        {
            var darkSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/AssetChuan/formation_inspire_progress_dark.png");
            var lightSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/AssetChuan/formation_inspire_progress_light.png");

            var trackImg = loadingTf.GetComponent<Image>();
            if (trackImg != null && darkSprite != null)
            {
                trackImg.sprite = darkSprite;
                trackImg.type = Image.Type.Simple;
                trackImg.preserveAspect = true;
            }

            var fillTf = loadingTf.Find("ProgressFill");
            if (fillTf == null)
            {
                var fillGo = new GameObject("ProgressFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                fillTf = fillGo.transform;
                fillTf.SetParent(loadingTf, false);
                fillTf.SetAsFirstSibling();
            }

            var fillRect = fillTf.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            fillImg = fillTf.GetComponent<Image>();
            if (lightSprite != null) fillImg.sprite = lightSprite;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImg.fillAmount = 0f;
            fillImg.preserveAspect = true;

            loadingTmp = loadingTf.GetComponentInChildren<TextMeshProUGUI>(true);
            if (loadingTmp != null)
            {
                loadingTmp.transform.SetAsLastSibling();
                var txtRect = loadingTmp.GetComponent<RectTransform>();
                txtRect.anchorMin = new Vector2(0.5f, 1f);
                txtRect.anchorMax = new Vector2(0.5f, 1f);
                txtRect.pivot = new Vector2(0.5f, 0f);
                txtRect.anchoredPosition = new Vector2(0f, 12f);
                txtRect.sizeDelta = new Vector2(500f, 60f);
                loadingTmp.margin = Vector4.zero;
                loadingTmp.alignment = TextAlignmentOptions.Center;
                loadingTmp.text = "Loading... 0%";
            }
        }

        // 5. Setup Vaogaem button + CanvasGroup + clear redundant AudioSource.Play persistent call
        Button enterBtn = null;
        CanvasGroup enterCg = null;
        if (enterTf != null)
        {
            enterBtn = enterTf.GetComponent<Button>();
            enterCg = enterTf.GetComponent<CanvasGroup>();
            if (enterCg == null) enterCg = enterTf.gameObject.AddComponent<CanvasGroup>();

            if (enterBtn != null)
            {
                int count = enterBtn.onClick.GetPersistentEventCount();
                for (int i = count - 1; i >= 0; i--)
                {
                    if (enterBtn.onClick.GetPersistentMethodName(i) == "Play")
                    {
                        UnityEventTools.RemovePersistentListener(enterBtn.onClick, i);
                    }
                }
            }
            enterTf.gameObject.SetActive(false);
        }

        // 6. Create FadeOverlay at top of Canvas
        CanvasGroup fadeCg = null;
        var fadeTf = canvasGo.transform.Find("FadeOverlay");
        if (fadeTf == null)
        {
            var fadeGo = new GameObject("FadeOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
            fadeTf = fadeGo.transform;
            fadeTf.SetParent(canvasGo.transform, false);
        }
        var fadeRect = fadeTf.GetComponent<RectTransform>();
        fadeRect.anchorMin = Vector2.zero;
        fadeRect.anchorMax = Vector2.one;
        fadeRect.offsetMin = Vector2.zero;
        fadeRect.offsetMax = Vector2.zero;
        fadeTf.SetAsLastSibling();

        var fadeImg = fadeTf.GetComponent<Image>();
        fadeImg.color = Color.black;
        fadeImg.raycastTarget = true;

        fadeCg = fadeTf.GetComponent<CanvasGroup>();
        fadeCg.alpha = 0f;
        fadeCg.blocksRaycasts = false;

        // 7. Setup AudioManager on musicbg
        var musicGo = GameObject.Find("musicbg");
        if (musicGo != null)
        {
            var bgmSource = musicGo.GetComponent<AudioSource>();
            if (bgmSource != null)
            {
                bgmSource.loop = true;
                bgmSource.playOnAwake = false;
            }
            var audioMgr = musicGo.GetComponent<AudioManager>();
            if (audioMgr == null) audioMgr = musicGo.AddComponent<AudioManager>();

            var bgmClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/nhac-nen.ogg");
            var soAudio = new SerializedObject(audioMgr);
            soAudio.FindProperty("bgmSource").objectReferenceValue = bgmSource;
            if (bgmClip != null)
            {
                soAudio.FindProperty("defaultBgmClip").objectReferenceValue = bgmClip;
            }
            soAudio.ApplyModifiedPropertiesWithoutUndo();
        }

        // 8. Setup LoadingManager
        var mgrGo = GameObject.Find("LoadingManager");
        if (mgrGo == null)
        {
            mgrGo = new GameObject("LoadingManager");
        }
        var loadingMgr = mgrGo.GetComponent<LoadingManager>();
        if (loadingMgr == null) loadingMgr = mgrGo.AddComponent<LoadingManager>();

        var clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/click-sound.wav");
        var soMgr = new SerializedObject(loadingMgr);
        if (loadingTf != null) soMgr.FindProperty("loadingBarRoot").objectReferenceValue = loadingTf.gameObject;
        if (fillImg != null) soMgr.FindProperty("progressFillImage").objectReferenceValue = fillImg;
        if (loadingTmp != null) soMgr.FindProperty("loadingText").objectReferenceValue = loadingTmp;
        if (enterBtn != null) soMgr.FindProperty("enterGameButton").objectReferenceValue = enterBtn;
        if (enterCg != null) soMgr.FindProperty("enterButtonCanvasGroup").objectReferenceValue = enterCg;
        if (titleTf != null) soMgr.FindProperty("gameTitleRect").objectReferenceValue = titleTf.GetComponent<RectTransform>();
        if (fadeCg != null) soMgr.FindProperty("fadeOverlay").objectReferenceValue = fadeCg;
        if (clickClip != null) soMgr.FindProperty("clickSound").objectReferenceValue = clickClip;
        soMgr.FindProperty("nextSceneName").stringValue = "mainscreen";
        soMgr.FindProperty("simulatedLoadDuration").floatValue = 2.0f;
        soMgr.FindProperty("fadeDuration").floatValue = 0.35f;
        soMgr.ApplyModifiedPropertiesWithoutUndo();

        // 9. Update EditorBuildSettings with all scenes (loadingscene first, mainscreen second)
        string[] orderedScenes = new[]
        {
            "Assets/Scenes/loadingscene.unity",
            "Assets/Scenes/mainscreen.unity",
            "Assets/Scenes/heroscreen.unity",
            "Assets/Scenes/updatehero.unity",
            "Assets/Scenes/dogiamscreen.unity",
            "Assets/Scenes/sumscreen.unity",
            "Assets/Scenes/daocuscreen.unity",
            "Assets/Scenes/quascreen.unity",
            "Assets/Scenes/bagscreen.unity",
            "Assets/Scenes/phubanscreen.unity",
            "Assets/Scenes/MHoi1.unity",
            "Assets/Scenes/UICombat.unity"
        };
        var buildScenes = new List<EditorBuildSettingsScene>();
        foreach (var path in orderedScenes)
        {
            if (File.Exists(path))
            {
                buildScenes.Add(new EditorBuildSettingsScene(path, true));
            }
        }
        EditorBuildSettings.scenes = buildScenes.ToArray();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();

        return $"OK: Updated loadingscene & BuildSettings ({buildScenes.Count} scenes).";
    }

    private static Transform FindChildRecursive(Transform root, string name)
    {
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            var found = FindChildRecursive(root.GetChild(i), name);
            if (found != null) return found;
        }
        return null;
    }
}
