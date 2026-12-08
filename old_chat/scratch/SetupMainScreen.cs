using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SetupMainScreen
{
    private const string MainScenePath = "Assets/Scenes/mainscreen.unity";

    public static string Apply()
    {
        var active = SceneManager.GetActiveScene();
        if (active.path != MainScenePath)
        {
            if (active.isDirty)
            {
                return $"ABORT: Active scene '{active.path}' is dirty.";
            }
            EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
        }

        var canvasGo = GameObject.Find("Canvas");
        if (canvasGo == null) return "ERROR: Canvas not found";

        // 1. ResponsiveCanvasScaler on Canvas
        var responsive = canvasGo.GetComponent<ResponsiveCanvasScaler>();
        if (responsive == null) responsive = canvasGo.AddComponent<ResponsiveCanvasScaler>();
        var soScaler = new SerializedObject(responsive);
        soScaler.FindProperty("referenceResolution").vector2Value = new Vector2(1080f, 1920f);
        soScaler.ApplyModifiedPropertiesWithoutUndo();

        // 2. bg Stretch-Stretch + AspectRatioFitter (EnvelopeParent)
        var bgTf = canvasGo.transform.Find("bg");
        if (bgTf != null)
        {
            var bgRect = bgTf.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;

            var fitter = bgTf.GetComponent<AspectRatioFitter>();
            if (fitter == null) fitter = bgTf.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;

            var bgImg = bgTf.GetComponent<Image>();
            if (bgImg != null && bgImg.sprite != null && bgImg.sprite.rect.height > 0f)
            {
                fitter.aspectRatio = bgImg.sprite.rect.width / bgImg.sprite.rect.height;
            }
            else
            {
                fitter.aspectRatio = 768f / 1376f;
            }
            bgTf.SetAsFirstSibling();
        }

        // 3. SafeArea container
        var safeTf = canvasGo.transform.Find("SafeArea");
        RectTransform safeRect;
        if (safeTf == null)
        {
            var safeGo = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeAreaFitter));
            safeRect = safeGo.GetComponent<RectTransform>();
            safeRect.SetParent(canvasGo.transform, false);
            safeRect.anchorMin = Vector2.zero;
            safeRect.anchorMax = Vector2.one;
            safeRect.offsetMin = Vector2.zero;
            safeRect.offsetMax = Vector2.zero;
            safeRect.SetSiblingIndex(1);
        }
        else
        {
            safeRect = safeTf.GetComponent<RectTransform>();
            if (safeTf.GetComponent<SafeAreaFitter>() == null) safeTf.gameObject.AddComponent<SafeAreaFitter>();
        }

        // 4. TopHUD container anchored to Top-Center inside SafeArea
        var topHudTf = safeRect.Find("TopHUD");
        RectTransform topHudRect;
        if (topHudTf == null)
        {
            var topGo = new GameObject("TopHUD", typeof(RectTransform));
            topHudRect = topGo.GetComponent<RectTransform>();
            topHudRect.SetParent(safeRect, false);
            topHudRect.anchorMin = new Vector2(0.5f, 1f);
            topHudRect.anchorMax = new Vector2(0.5f, 1f);
            topHudRect.pivot = new Vector2(0.5f, 1f);
            topHudRect.anchoredPosition = Vector2.zero;
            topHudRect.sizeDelta = new Vector2(1080f, 280f);
        }
        else
        {
            topHudRect = topHudTf.GetComponent<RectTransform>();
        }

        string[] topItems = { "KhungAva", "NameandLV", "thanh exp", "lc", "TaiNguyen" };
        foreach (string itemName in topItems)
        {
            var tf = FindDirectOrSafeChild(canvasGo.transform, safeRect, itemName);
            if (tf != null && tf.parent != topHudRect)
            {
                tf.SetParent(topHudRect, true);
            }
        }

        // Ensure EXP bar fill is Image.Type.Filled (Horizontal, Left)
        Image expFillImg = null;
        var thanhExpTf = topHudRect.Find("thanh exp");
        if (thanhExpTf != null)
        {
            var expChild = thanhExpTf.Find("exp");
            if (expChild != null)
            {
                expFillImg = expChild.GetComponent<Image>();
                if (expFillImg != null)
                {
                    expFillImg.type = Image.Type.Filled;
                    expFillImg.fillMethod = Image.FillMethod.Horizontal;
                    expFillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
                }
            }
        }

        // 5. SettingBtnGroup anchored to Bottom-Right inside SafeArea
        var settingGroupTf = safeRect.Find("SettingBtnGroup");
        RectTransform settingGroupRect;
        if (settingGroupTf == null)
        {
            var sgGo = new GameObject("SettingBtnGroup", typeof(RectTransform));
            settingGroupRect = sgGo.GetComponent<RectTransform>();
            settingGroupRect.SetParent(safeRect, false);
            settingGroupRect.anchorMin = new Vector2(1f, 0f);
            settingGroupRect.anchorMax = new Vector2(1f, 0f);
            settingGroupRect.pivot = new Vector2(1f, 0f);
            settingGroupRect.anchoredPosition = new Vector2(0f, 262.4f);
            settingGroupRect.sizeDelta = new Vector2(180f, 180f);
        }
        else
        {
            settingGroupRect = settingGroupTf.GetComponent<RectTransform>();
        }

        var gearBgTf = FindDirectOrSafeChild(canvasGo.transform, safeRect, "Image");
        var gearBtnTf = FindDirectOrSafeChild(canvasGo.transform, safeRect, "Setting");
        if (gearBgTf != null && gearBgTf.parent != settingGroupRect)
        {
            gearBgTf.SetParent(settingGroupRect, true);
            var bgImg = gearBgTf.GetComponent<Image>();
            if (bgImg != null) bgImg.raycastTarget = false;
        }
        if (gearBtnTf != null && gearBtnTf.parent != settingGroupRect)
        {
            gearBtnTf.SetParent(settingGroupRect, true);
        }

        // 6. Bottom Tab Bar ("Button") inside SafeArea + BottomTabManager
        var bottomBarTf = FindDirectOrSafeChild(canvasGo.transform, safeRect, "Button");
        if (bottomBarTf != null)
        {
            if (bottomBarTf.parent != safeRect)
            {
                bottomBarTf.SetParent(safeRect, true);
            }

            // Clean nested Button conflict & fix "Chính\n" label alignment
            SetupTabButton(bottomBarTf, "bt1", "mainscreen", "Borderglow", true, true);
            SetupTabButton(bottomBarTf, "bt2", "hero", "borderglow2", false, false);
            SetupTabButton(bottomBarTf, "bt3", "phuban", "borderglow3", false, false);
            SetupTabButton(bottomBarTf, "bt4", "bag", "borderglow4", false, false);
            SetupTabButton(bottomBarTf, "bt5", "sum", "borderglow5", false, false);

            var tabMgr = bottomBarTf.GetComponent<BottomTabManager>();
            if (tabMgr == null) tabMgr = bottomBarTf.gameObject.AddComponent<BottomTabManager>();

            var clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/click-sound.wav");
            var soTab = new SerializedObject(tabMgr);
            var tabsProp = soTab.FindProperty("tabs");
            tabsProp.arraySize = 5;

            WireTabEntry(tabsProp.GetArrayElementAtIndex(0), bottomBarTf, "bt1", "Borderglow", "mainscreen");
            WireTabEntry(tabsProp.GetArrayElementAtIndex(1), bottomBarTf, "bt2", "borderglow2", "heroscreen");
            WireTabEntry(tabsProp.GetArrayElementAtIndex(2), bottomBarTf, "bt3", "borderglow3", "phubanscreen");
            WireTabEntry(tabsProp.GetArrayElementAtIndex(3), bottomBarTf, "bt4", "borderglow4", "bagscreen");
            WireTabEntry(tabsProp.GetArrayElementAtIndex(4), bottomBarTf, "bt5", "borderglow5", "sumscreen");

            if (clickClip != null)
            {
                soTab.FindProperty("tabClickSound").objectReferenceValue = clickClip;
            }
            soTab.ApplyModifiedPropertiesWithoutUndo();
        }

        // 7. Dim Panel (full Canvas) & Setting Popup (inside SafeArea)
        var dimPanelTf = canvasGo.transform.Find("Panel");
        Button backdropBtn = null;
        if (dimPanelTf != null)
        {
            dimPanelTf.SetAsLastSibling();
            var dimRect = dimPanelTf.GetComponent<RectTransform>();
            dimRect.anchorMin = Vector2.zero;
            dimRect.anchorMax = Vector2.one;
            dimRect.offsetMin = Vector2.zero;
            dimRect.offsetMax = Vector2.zero;

            backdropBtn = dimPanelTf.GetComponent<Button>();
            if (backdropBtn == null) backdropBtn = dimPanelTf.gameObject.AddComponent<Button>();
            backdropBtn.transition = Selectable.Transition.None;
            dimPanelTf.gameObject.SetActive(false);
        }

        var settingPopupTf = FindDirectOrSafeChild(canvasGo.transform, safeRect, "setting");
        if (settingPopupTf != null)
        {
            if (settingPopupTf.parent != canvasGo.transform)
            {
                settingPopupTf.SetParent(canvasGo.transform, true);
            }
            settingPopupTf.SetAsLastSibling();
            settingPopupTf.gameObject.SetActive(false);
        }

        // Clear static SetActive calls on Setting open/close buttons so MainScreenUI owns them cleanly
        Button openSettingBtn = gearBtnTf != null ? gearBtnTf.GetComponent<Button>() : null;
        ClearPersistentListeners(openSettingBtn);

        Button closeSettingBtn = null;
        Slider bgmSlider = null;
        Slider sfxSlider = null;
        if (settingPopupTf != null)
        {
            var closeTf = settingPopupTf.Find("Button");
            if (closeTf != null)
            {
                closeSettingBtn = closeTf.GetComponent<Button>();
                ClearPersistentListeners(closeSettingBtn);
            }
            var bgmTf = settingPopupTf.Find("BgMusic");
            if (bgmTf != null) bgmSlider = bgmTf.GetComponent<Slider>();
            var sfxTf = settingPopupTf.Find("GameMusic");
            if (sfxTf != null) sfxSlider = sfxTf.GetComponent<Slider>();
        }

        // 8. Create & wire MainScreenController
        var ctrlGo = GameObject.Find("MainScreenController");
        if (ctrlGo == null) ctrlGo = new GameObject("MainScreenController");
        var uiCtrl = ctrlGo.GetComponent<MainScreenUI>();
        if (uiCtrl == null) uiCtrl = ctrlGo.AddComponent<MainScreenUI>();

        var musicGo = GameObject.Find("musicbg");
        var tapGo = GameObject.Find("TapSoundManager");
        var clickClipMain = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/click-sound.wav");

        var soUi = new SerializedObject(uiCtrl);
        if (settingPopupTf != null) soUi.FindProperty("settingPopup").objectReferenceValue = settingPopupTf.gameObject;
        if (dimPanelTf != null) soUi.FindProperty("dimBackdrop").objectReferenceValue = dimPanelTf.gameObject;
        if (openSettingBtn != null) soUi.FindProperty("openSettingButton").objectReferenceValue = openSettingBtn;
        if (closeSettingBtn != null) soUi.FindProperty("closeSettingButton").objectReferenceValue = closeSettingBtn;
        if (backdropBtn != null) soUi.FindProperty("backdropCloseButton").objectReferenceValue = backdropBtn;
        if (bgmSlider != null) soUi.FindProperty("bgmSlider").objectReferenceValue = bgmSlider;
        if (sfxSlider != null) soUi.FindProperty("sfxSlider").objectReferenceValue = sfxSlider;
        if (musicGo != null) soUi.FindProperty("fallbackSceneMusic").objectReferenceValue = musicGo.GetComponent<AudioSource>();
        if (tapGo != null) soUi.FindProperty("fallbackTapAudioSource").objectReferenceValue = tapGo.GetComponent<AudioSource>();
        if (clickClipMain != null) soUi.FindProperty("clickSound").objectReferenceValue = clickClipMain;
        if (expFillImg != null) soUi.FindProperty("expBarFill").objectReferenceValue = expFillImg;
        soUi.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();

        return "OK: Optimized mainscreen UI, TopHUD, SettingBtnGroup, BottomTabManager, MainScreenUI, ResponsiveCanvasScaler, SafeArea.";
    }

    private static Transform FindDirectOrSafeChild(Transform canvas, RectTransform safeRect, string name)
    {
        var t = canvas.Find(name);
        if (t != null) return t;
        return safeRect.Find(name);
    }

    private static void SetupTabButton(Transform bar, string btName, string iconChildName, string glowName, bool activeGlow, bool fixChinhLabel)
    {
        var btTf = bar.Find(btName);
        if (btTf == null) return;

        var parentBtn = btTf.GetComponent<Button>();
        var iconTf = btTf.Find(iconChildName);
        if (iconTf != null)
        {
            // Remove duplicate nested Button from child icon so only btX handles click cleanly
            var childBtn = iconTf.GetComponent<Button>();
            if (childBtn != null) Object.DestroyImmediate(childBtn);

            var iconImg = iconTf.GetComponent<Image>();
            if (parentBtn != null && iconImg != null)
            {
                parentBtn.targetGraphic = iconImg;
            }

            if (fixChinhLabel)
            {
                var txt = iconTf.GetComponentInChildren<Text>(true);
                if (txt != null)
                {
                    txt.text = "Chính";
                    var tr = txt.GetComponent<RectTransform>();
                    tr.anchoredPosition = new Vector2(tr.anchoredPosition.x, 21f);
                }
            }
        }

        var glowTf = btTf.Find(glowName);
        if (glowTf != null)
        {
            glowTf.SetAsFirstSibling();
            var glowImg = glowTf.GetComponent<Image>();
            if (glowImg != null)
            {
                glowImg.color = new Color(1f, 0.86f, 0.48f, 0.48f);
            }
            glowTf.gameObject.SetActive(activeGlow);
        }
    }

    private static void WireTabEntry(SerializedProperty elem, Transform bar, string btName, string glowName, string targetScene)
    {
        var btTf = bar.Find(btName);
        elem.FindPropertyRelative("targetSceneName").stringValue = targetScene;
        elem.FindPropertyRelative("button").objectReferenceValue = btTf != null ? btTf.GetComponent<Button>() : null;
        var glowTf = btTf != null ? btTf.Find(glowName) : null;
        elem.FindPropertyRelative("activeGlow").objectReferenceValue = glowTf != null ? glowTf.gameObject : null;
    }

    private static void ClearPersistentListeners(Button btn)
    {
        if (btn == null) return;
        int count = btn.onClick.GetPersistentEventCount();
        for (int i = count - 1; i >= 0; i--)
        {
            UnityEventTools.RemovePersistentListener(btn.onClick, i);
        }
    }
}
