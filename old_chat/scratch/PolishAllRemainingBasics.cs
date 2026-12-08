using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class PolishAllRemainingBasics
{
    public static string ApplyAll()
    {
        if (SceneManager.GetActiveScene().isDirty)
        {
            return "ABORT: Active scene has unsaved changes.";
        }

        // Remove 0-byte incomplete download artifact if present
        string crdownload = "Assets/AssetChuan/Unconfirmed 21758.crdownload";
        if (File.Exists(crdownload) && new FileInfo(crdownload).Length == 0)
        {
            AssetDatabase.DeleteAsset(crdownload);
        }

        AudioClip clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/click-sound.wav");
        AudioClip unlockClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/uplv.WAV");
        Sprite openChestSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/AssetChuan/open_chest_reward.png");
        TMP_FontAsset vnFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Fonts/Fz-Thu-Phap-Giao-Long-Full SDF.asset");

        // 1. Shop / Summon sub-tab group: sumscreen, daocuscreen, quascreen
        foreach (string s in new[] { "Assets/Scenes/sumscreen.unity", "Assets/Scenes/daocuscreen.unity", "Assets/Scenes/quascreen.unity" })
        {
            EditorSceneManager.OpenScene(s, OpenSceneMode.Single);
            var canvas = GameObject.Find("Canvas");
            EnsureResponsiveAndSafeArea(canvas);
            var shopGo = GameObject.Find("shop");
            if (shopGo != null)
            {
                SetupSubTabs(shopGo, new[]
                {
                    ("sumscreen", "batyeu"),
                    ("daocuscreen", "daocu"),
                    ("quascreen", "qua")
                }, clickClip);
            }
            SaveCurrentScene();
        }

        // 2. Hero / DoGiam sub-tab group + HeroCard -> updatehero + fix XepTran broken OnClick in dogiamscreen
        foreach (string s in new[] { "Assets/Scenes/heroscreen.unity", "Assets/Scenes/dogiamscreen.unity" })
        {
            EditorSceneManager.OpenScene(s, OpenSceneMode.Single);
            var canvas = GameObject.Find("Canvas");
            EnsureResponsiveAndSafeArea(canvas);

            var heroSubParent = canvas != null ? canvas : GameObject.Find("yeuma");
            if (GameObject.Find("yeuma") != null && GameObject.Find("dogiam") != null)
            {
                var holder = GameObject.Find("HeroSubTabManager") ?? new GameObject("HeroSubTabManager");
                SetupSubTabs(holder, new[]
                {
                    ("heroscreen", "yeuma"),
                    ("dogiamscreen", "dogiam")
                }, clickClip);
            }

            if (s.EndsWith("dogiamscreen.unity"))
            {
                FixDoGiamXepTran();
            }

            if (s.EndsWith("heroscreen.unity"))
            {
                var sampleCard = GameObject.Find("test2");
                if (sampleCard == null)
                {
                    var ownedGrid = GameObject.Find("OwnedGird");
                    if (ownedGrid != null && ownedGrid.transform.childCount > 0)
                    {
                        sampleCard = ownedGrid.transform.GetChild(0).gameObject;
                    }
                }
                if (sampleCard != null)
                {
                    var cardBtn = sampleCard.GetComponent<Button>() ?? sampleCard.AddComponent<Button>();
                    var nav = sampleCard.GetComponent<SceneBackButton>() ?? sampleCard.AddComponent<SceneBackButton>();
                    var soN = new SerializedObject(nav);
                    soN.FindProperty("targetSceneName").stringValue = "updatehero";
                    if (clickClip != null) soN.FindProperty("clickSound").objectReferenceValue = clickClip;
                    soN.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            SaveCurrentScene();
        }

        // 3. updatehero.unity: Responsive, SafeArea, GlobalTapSound, Btn_Back -> heroscreen
        EditorSceneManager.OpenScene("Assets/Scenes/updatehero.unity", OpenSceneMode.Single);
        EnsureResponsiveAndSafeArea(GameObject.Find("Canvas"));
        var tapGoUpdate = GameObject.Find("TapSound");
        if (tapGoUpdate != null)
        {
            var src = tapGoUpdate.GetComponent<AudioSource>();
            var gts = tapGoUpdate.GetComponent<GlobalTapSound>() ?? tapGoUpdate.AddComponent<GlobalTapSound>();
            gts.audioSource = src;
            if (clickClip != null) gts.tapSound = clickClip;
        }
        var btnBackUpdate = GameObject.Find("Btn_Back");
        if (btnBackUpdate != null)
        {
            ClearPersistentListeners(btnBackUpdate.GetComponent<Button>());
            var backComp = btnBackUpdate.GetComponent<SceneBackButton>() ?? btnBackUpdate.AddComponent<SceneBackButton>();
            var soB = new SerializedObject(backComp);
            soB.FindProperty("targetSceneName").stringValue = "heroscreen";
            if (clickClip != null) soB.FindProperty("clickSound").objectReferenceValue = clickClip;
            soB.ApplyModifiedPropertiesWithoutUndo();
        }
        SaveCurrentScene();

        // 4. bagscreen.unity: SafeArea, BagFilterTabUI, TapSoundManager (GlobalTapSound)
        EditorSceneManager.OpenScene("Assets/Scenes/bagscreen.unity", OpenSceneMode.Single);
        EnsureResponsiveAndSafeArea(GameObject.Find("Canvas"));
        if (Object.FindFirstObjectByType<GlobalTapSound>() == null)
        {
            var tapMgr = new GameObject("TapSoundManager", typeof(AudioSource), typeof(GlobalTapSound));
            var src = tapMgr.GetComponent<AudioSource>();
            src.playOnAwake = false;
            var gts = tapMgr.GetComponent<GlobalTapSound>();
            gts.audioSource = src;
            if (clickClip != null) gts.tapSound = clickClip;
        }
        var bagPanel = GameObject.Find("BagPanel");
        if (bagPanel != null)
        {
            var filterUi = bagPanel.GetComponent<BagFilterTabUI>() ?? bagPanel.AddComponent<BagFilterTabUI>();
            var soF = new SerializedObject(filterUi);
            var arr = soF.FindProperty("filterButtons");
            arr.arraySize = 3;
            arr.GetArrayElementAtIndex(0).objectReferenceValue = GameObject.Find("Btn all")?.GetComponent<Button>();
            arr.GetArrayElementAtIndex(1).objectReferenceValue = GameObject.Find("btn chess")?.GetComponent<Button>();
            arr.GetArrayElementAtIndex(2).objectReferenceValue = GameObject.Find("Btn meter")?.GetComponent<Button>();
            if (clickClip != null) soF.FindProperty("clickSound").objectReferenceValue = clickClip;
            soF.ApplyModifiedPropertiesWithoutUndo();
        }
        SaveCurrentScene();

        // 5. phubanscreen.unity: SafeArea
        EditorSceneManager.OpenScene("Assets/Scenes/phubanscreen.unity", OpenSceneMode.Single);
        EnsureResponsiveAndSafeArea(GameObject.Find("Canvas"));
        SaveCurrentScene();

        // 6. MHoi1.unity: SafeArea + StageChestUI with open_chest_reward.png
        EditorSceneManager.OpenScene("Assets/Scenes/MHoi1.unity", OpenSceneMode.Single);
        EnsureResponsiveAndSafeArea(GameObject.Find("Canvas"));
        SetupMHoi1Chests(openChestSprite, vnFont, unlockClip, clickClip);
        SaveCurrentScene();

        // 7. UICombat.unity: SafeArea + Pause/Speed wiring in CombatSceneUI
        EditorSceneManager.OpenScene("Assets/Scenes/UICombat.unity", OpenSceneMode.Single);
        EnsureResponsiveAndSafeArea(GameObject.Find("Canvas"));
        SetupUICombatControls(vnFont);
        SaveCurrentScene();

        // Return to mainscreen cleanly
        EditorSceneManager.OpenScene("Assets/Scenes/mainscreen.unity", OpenSceneMode.Single);
        AssetDatabase.SaveAssets();

        return "OK: Polished sub-tabs, dogiam XepTran, updatehero back/responsive, bagscreen tabs/audio, MHoi1 open chest popup, UICombat pause/speed, and SafeArea across all scenes.";
    }

    private static void SetupSubTabs(GameObject host, (string scene, string btnName)[] defs, AudioClip clickClip)
    {
        var mgr = host.GetComponent<SubTabGroupManager>() ?? host.AddComponent<SubTabGroupManager>();
        var so = new SerializedObject(mgr);
        var arr = so.FindProperty("subTabs");
        arr.arraySize = defs.Length;

        for (int i = 0; i < defs.Length; i++)
        {
            var go = GameObject.Find(defs[i].btnName);
            var elem = arr.GetArrayElementAtIndex(i);
            elem.FindPropertyRelative("targetSceneName").stringValue = defs[i].scene;
            elem.FindPropertyRelative("button").objectReferenceValue = go != null ? go.GetComponent<Button>() : null;
            elem.FindPropertyRelative("highlightGraphic").objectReferenceValue = go != null ? go.GetComponent<Graphic>() : null;
        }

        if (clickClip != null) so.FindProperty("clickSound").objectReferenceValue = clickClip;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void FixDoGiamXepTran()
    {
        var xepBtn = GameObject.Find("XepTran")?.GetComponent<Button>();
        if (xepBtn == null) return;
        ClearPersistentListeners(xepBtn);

        var panel1 = FindSceneObjectIncludingInactive("Panel (1)");
        var box = FindSceneObjectIncludingInactive("TranHinhBox");
        var close = FindSceneObjectIncludingInactive("Close");

        if (panel1 != null) UnityEventTools.AddBoolPersistentListener(xepBtn.onClick, panel1.SetActive, true);
        if (box != null) UnityEventTools.AddBoolPersistentListener(xepBtn.onClick, box.SetActive, true);
        if (close != null) UnityEventTools.AddBoolPersistentListener(xepBtn.onClick, close.SetActive, true);
    }

    private static void SetupMHoi1Chests(Sprite openChestSprite, TMP_FontAsset vnFont, AudioClip unlockClip, AudioClip clickClip)
    {
        var popupGo = FindSceneObjectIncludingInactive("ChestRewardPopup");
        if (popupGo == null) return;

        var popupBox = popupGo.transform.Find("PopupBox") as RectTransform;
        var closeBtnTf = popupGo.transform.Find("Button");
        Button closeBtn = closeBtnTf != null ? closeBtnTf.GetComponent<Button>() : null;
        ClearPersistentListeners(closeBtn);

        Image openChestImg = null;
        TextMeshProUGUI titleTmp = null;

        if (popupBox != null)
        {
            // Add/update OpenChestArt inside PopupBox
            var chestArtTf = popupBox.Find("OpenChestArt");
            if (chestArtTf == null)
            {
                var artGo = new GameObject("OpenChestArt", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                chestArtTf = artGo.transform;
                chestArtTf.SetParent(popupBox, false);
            }
            var artRt = chestArtTf.GetComponent<RectTransform>();
            artRt.anchorMin = new Vector2(0.5f, 1f);
            artRt.anchorMax = new Vector2(0.5f, 1f);
            artRt.pivot = new Vector2(0.5f, 0.5f);
            artRt.anchoredPosition = new Vector2(0f, 35f);
            artRt.sizeDelta = new Vector2(360f, 360f);

            openChestImg = chestArtTf.GetComponent<Image>();
            if (openChestSprite != null) openChestImg.sprite = openChestSprite;
            openChestImg.preserveAspect = true;
            openChestImg.raycastTarget = false;

            // Add/update PopupTitle
            var titleTf = popupBox.Find("PopupTitle");
            if (titleTf == null)
            {
                var tGo = new GameObject("PopupTitle", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                titleTf = tGo.transform;
                titleTf.SetParent(popupBox, false);
            }
            var titleRt = titleTf.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 1f);
            titleRt.anchorMax = new Vector2(0.5f, 1f);
            titleRt.pivot = new Vector2(0.5f, 0.5f);
            titleRt.anchoredPosition = new Vector2(0f, -155f);
            titleRt.sizeDelta = new Vector2(620f, 70f);

            titleTmp = titleTf.GetComponent<TextMeshProUGUI>();
            if (vnFont != null) titleTmp.font = vnFont;
            titleTmp.fontSize = 46f;
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.color = new Color(1f, 0.88f, 0.45f, 1f);
            titleTmp.text = "Rương Mốc 10 Sao";
            titleTmp.raycastTarget = false;
        }

        var chestCtrl = GameObject.Find("StageChestController") ?? new GameObject("StageChestController");
        var chestUi = chestCtrl.GetComponent<StageChestUI>() ?? chestCtrl.AddComponent<StageChestUI>();

        var so = new SerializedObject(chestUi);
        var arr = so.FindProperty("chestButtons");
        arr.arraySize = 3;
        arr.GetArrayElementAtIndex(0).objectReferenceValue = GameObject.Find("Chest 10")?.GetComponent<Button>();
        arr.GetArrayElementAtIndex(1).objectReferenceValue = GameObject.Find("Chest 10 (1)")?.GetComponent<Button>();
        arr.GetArrayElementAtIndex(2).objectReferenceValue = GameObject.Find("Chest 10 (2)")?.GetComponent<Button>();

        so.FindProperty("chestRewardPopup").objectReferenceValue = popupGo;
        so.FindProperty("popupBoxTransform").objectReferenceValue = popupBox;
        so.FindProperty("openChestArtImage").objectReferenceValue = openChestImg;
        so.FindProperty("closePopupButton").objectReferenceValue = closeBtn;
        so.FindProperty("popupTitleText").objectReferenceValue = titleTmp;
        if (unlockClip != null) so.FindProperty("openChestSound").objectReferenceValue = unlockClip;
        if (clickClip != null) so.FindProperty("closeSound").objectReferenceValue = clickClip;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetupUICombatControls(TMP_FontAsset vnFont)
    {
        var combatUi = Object.FindFirstObjectByType<CombatSceneUI>();
        if (combatUi == null) return;

        var pauseBtn = GameObject.Find("PauseButton")?.GetComponent<Button>();
        var continueBtn = FindSceneObjectIncludingInactive("ContinueBtn")?.GetComponent<Button>();
        var closeBtn = FindSceneObjectIncludingInactive("CloseBtn")?.GetComponent<Button>();
        var pausePopup = FindSceneObjectIncludingInactive("PauseUI");
        var speedBtnGo = GameObject.Find("SpeedButton");
        var speedBtn = speedBtnGo != null ? speedBtnGo.GetComponent<Button>() : null;

        ClearPersistentListeners(pauseBtn);
        ClearPersistentListeners(continueBtn);
        ClearPersistentListeners(closeBtn);

        TextMeshProUGUI speedTmp = null;
        if (speedBtnGo != null)
        {
            speedTmp = speedBtnGo.GetComponentInChildren<TextMeshProUGUI>(true);
            if (speedTmp == null)
            {
                var lblGo = new GameObject("SpeedLabel", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                lblGo.transform.SetParent(speedBtnGo.transform, false);
                var rt = lblGo.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                speedTmp = lblGo.GetComponent<TextMeshProUGUI>();
                if (vnFont != null) speedTmp.font = vnFont;
                speedTmp.fontSize = 36f;
                speedTmp.fontStyle = FontStyles.Bold;
                speedTmp.alignment = TextAlignmentOptions.Center;
                speedTmp.color = Color.white;
                speedTmp.text = "x1";
                speedTmp.raycastTarget = false;
            }
        }

        var so = new SerializedObject(combatUi);
        if (pausePopup != null) so.FindProperty("pausePopup").objectReferenceValue = pausePopup;
        if (pauseBtn != null) so.FindProperty("pauseButton").objectReferenceValue = pauseBtn;
        if (continueBtn != null) so.FindProperty("continueButton").objectReferenceValue = continueBtn;
        if (closeBtn != null) so.FindProperty("closePauseButton").objectReferenceValue = closeBtn;
        if (speedBtn != null) so.FindProperty("speedButton").objectReferenceValue = speedBtn;
        if (speedTmp != null) so.FindProperty("speedLabel").objectReferenceValue = speedTmp;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void EnsureResponsiveAndSafeArea(GameObject canvasGo)
    {
        if (canvasGo == null) return;

        var resp = canvasGo.GetComponent<ResponsiveCanvasScaler>() ?? canvasGo.AddComponent<ResponsiveCanvasScaler>();
        var soR = new SerializedObject(resp);
        soR.FindProperty("referenceResolution").vector2Value = new Vector2(1080f, 1920f);
        soR.ApplyModifiedPropertiesWithoutUndo();

        var bgTf = canvasGo.transform.Find("bg");
        if (bgTf != null)
        {
            var bgImg = bgTf.GetComponent<Image>();
            // Only apply full-bleed stretch if bg covers full canvas (avoid squeezing top-only bg panels)
            var bgRect = bgTf.GetComponent<RectTransform>();
            if (bgRect.sizeDelta.y >= 1600f || bgRect.anchorMax.y - bgRect.anchorMin.y > 0.8f)
            {
                bgRect.anchorMin = Vector2.zero;
                bgRect.anchorMax = Vector2.one;
                bgRect.offsetMin = Vector2.zero;
                bgRect.offsetMax = Vector2.zero;

                var fitter = bgTf.GetComponent<AspectRatioFitter>() ?? bgTf.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                if (bgImg != null && bgImg.sprite != null && bgImg.sprite.rect.height > 0f)
                {
                    fitter.aspectRatio = bgImg.sprite.rect.width / bgImg.sprite.rect.height;
                }
            }
            bgTf.SetAsFirstSibling();
        }

        // Wrap direct Canvas UI children (except bg and full-screen dim Panel) inside SafeArea
        var safeTf = canvasGo.transform.Find("SafeArea");
        RectTransform safeRt;
        if (safeTf == null)
        {
            var safeGo = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeAreaFitter));
            safeRt = safeGo.GetComponent<RectTransform>();
            safeRt.SetParent(canvasGo.transform, false);
            safeRt.anchorMin = Vector2.zero;
            safeRt.anchorMax = Vector2.one;
            safeRt.offsetMin = Vector2.zero;
            safeRt.offsetMax = Vector2.zero;
            safeRt.SetSiblingIndex(bgTf != null ? 1 : 0);

            for (int i = canvasGo.transform.childCount - 1; i >= 0; i--)
            {
                var ch = canvasGo.transform.GetChild(i);
                if (ch == bgTf || ch == safeRt || ch.name == "Panel") continue;
                ch.SetParent(safeRt, true);
            }
            // Keep logical sibling order (restore reversal from backward iteration)
            for (int i = 0; i < safeRt.childCount / 2; i++)
            {
                safeRt.GetChild(i).SetSiblingIndex(safeRt.childCount - 1 - i);
            }
        }
        else if (safeTf.GetComponent<SafeAreaFitter>() == null)
        {
            safeTf.gameObject.AddComponent<SafeAreaFitter>();
        }
    }

    private static GameObject FindSceneObjectIncludingInactive(string name)
    {
        foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
        {
            if (t.name == name && t.gameObject.scene.IsValid())
            {
                return t.gameObject;
            }
        }
        return null;
    }

    private static void ClearPersistentListeners(Button btn)
    {
        if (btn == null) return;
        for (int i = btn.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
        {
            UnityEventTools.RemovePersistentListener(btn.onClick, i);
        }
    }

    private static void SaveCurrentScene()
    {
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
    }
}
