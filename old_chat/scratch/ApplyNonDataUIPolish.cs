using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public static class ApplyNonDataUIPolish
{
    private static AudioClip FindClickClip()
    {
        foreach (var path in new[]
        {
            "Assets/Audio/click.mp3",
            "Assets/Audio/click.wav",
            "Assets/Audio/tap.mp3",
            "Assets/Audio/tap.wav"
        })
        {
            var c = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (c != null) return c;
        }
        foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets" }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (p.ToLower().Contains("click") || p.ToLower().Contains("tap") || p.ToLower().Contains("button"))
                return AssetDatabase.LoadAssetAtPath<AudioClip>(p);
        }
        return null;
    }

    public static string ApplyAll()
    {
        string orig = SceneManager.GetActiveScene().path;
        AudioClip fallbackClick = FindClickClip();

        PolishSumScreen(fallbackClick);
        PolishCombatScreen(fallbackClick);
        PolishHeroFormationScene("Assets/Scenes/heroscreen.unity");
        PolishHeroFormationScene("Assets/Scenes/dogiamscreen.unity");
        PolishMHoi1();
        PolishMainScreen();
        PolishUpdateHero(fallbackClick);

        if (!string.IsNullOrEmpty(orig))
            EditorSceneManager.OpenScene(orig, OpenSceneMode.Single);

        AssetDatabase.SaveAssets();
        return "OK: Applied non-data UI polish across sumscreen, UICombat, heroscreen, dogiamscreen, MHoi1, mainscreen, updatehero.";
    }

    private static void PolishSumScreen(AudioClip fallbackClick)
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/sumscreen.unity", OpenSceneMode.Single);
        var safe = GameObject.Find("Canvas/SafeArea")?.transform;
        if (safe == null) return;

        // 1. Clean up duplicate smeared red badge rectangles in solgsum
        var solg = safe.Find("solgsum");
        if (solg != null)
        {
            var dup1 = solg.Find("x1 (1)");
            if (dup1 != null) Object.DestroyImmediate(dup1.gameObject);
            var dup10 = solg.Find("x10(2)");
            if (dup10 != null) Object.DestroyImmediate(dup10.gameObject);

            var bg1 = solg.Find("x1") as RectTransform;
            if (bg1 != null)
            {
                bg1.anchoredPosition = new Vector2(-285f, -271f);
                bg1.sizeDelta = new Vector2(236f, 74f);
                var img = bg1.GetComponent<Image>();
                if (img != null) img.color = new Color(0.18f, 0.08f, 0.08f, 0.52f);
            }

            var bg10 = solg.Find("x10") as RectTransform;
            if (bg10 != null)
            {
                bg10.anchoredPosition = new Vector2(280f, -278f);
                bg10.sizeDelta = new Vector2(236f, 74f);
                var img = bg10.GetComponent<Image>();
                if (img != null) img.color = new Color(0.18f, 0.08f, 0.08f, 0.52f);
            }
        }

        // 2. Polish SummonResultPopup & attach SummonSceneUI
        var popup = safe.Find("SummonResultPopup") as RectTransform;
        RectTransform boxRt = null;
        Button closeBtn = null;
        TMP_Text titleTxt = null;

        if (popup != null)
        {
            var dimImg = popup.GetComponent<Image>();
            if (dimImg != null)
            {
                dimImg.color = new Color(0f, 0f, 0f, 0.88f);
                dimImg.raycastTarget = true;
            }

            closeBtn = popup.GetComponent<Button>();
            if (closeBtn == null) closeBtn = popup.gameObject.AddComponent<Button>();
            closeBtn.transition = Selectable.Transition.None;

            boxRt = popup.Find("Image") as RectTransform;
            if (boxRt != null)
            {
                boxRt.anchoredPosition = new Vector2(0f, 55f);
                boxRt.sizeDelta = new Vector2(940f, 620f);
                var boxImg = boxRt.GetComponent<Image>();
                if (boxImg != null) boxImg.type = Image.Type.Sliced;
            }

            titleTxt = popup.Find("Text (TMP)")?.GetComponent<TMP_Text>();
            if (titleTxt != null)
            {
                var trt = titleTxt.rectTransform;
                trt.anchorMin = new Vector2(0.5f, 0.5f);
                trt.anchorMax = new Vector2(0.5f, 0.5f);
                trt.pivot = new Vector2(0.5f, 0.5f);
                trt.anchoredPosition = new Vector2(0f, 415f);
                trt.sizeDelta = new Vector2(820f, 80f);
                titleTxt.margin = Vector4.zero;
                titleTxt.alignment = TextAlignmentOptions.Center;
                titleTxt.fontSize = 52f;
            }

            var grid = popup.Find("ResultGrid") as RectTransform;
            if (grid != null)
            {
                grid.anchoredPosition = new Vector2(0f, 55f);
                grid.sizeDelta = new Vector2(820f, 500f);
            }

            var hintTf = popup.Find("ExitHint");
            if (hintTf == null)
            {
                var hintGo = new GameObject("ExitHint", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                hintTf = hintGo.transform;
                hintTf.SetParent(popup, false);
            }
            var hintRt = hintTf as RectTransform;
            hintRt.anchorMin = new Vector2(0.5f, 0.5f);
            hintRt.anchorMax = new Vector2(0.5f, 0.5f);
            hintRt.pivot = new Vector2(0.5f, 0.5f);
            hintRt.anchoredPosition = new Vector2(0f, -305f);
            hintRt.sizeDelta = new Vector2(620f, 60f);
            var hintTmp = hintTf.GetComponent<TMP_Text>();
            hintTmp.text = "Ấn bất kì để thoát";
            hintTmp.fontSize = 40f;
            hintTmp.alignment = TextAlignmentOptions.Center;
            hintTmp.color = Color.white;
            hintTmp.raycastTarget = false;
            if (titleTxt != null && titleTxt.font != null) hintTmp.font = titleTxt.font;
        }

        // Get click clip from BottomTabManager if available
        AudioClip clickClip = fallbackClick;
        var btm = safe.Find("Button")?.GetComponent<BottomTabManager>();
        if (btm != null)
        {
            var btmSo = new SerializedObject(btm);
            var c = btmSo.FindProperty("tabClickSound")?.objectReferenceValue as AudioClip;
            if (c != null) clickClip = c;
        }

        var ctrl = GameObject.Find("SummonController");
        if (ctrl == null) ctrl = new GameObject("SummonController");
        var ui = ctrl.GetComponent<SummonSceneUI>();
        if (ui == null) ui = ctrl.AddComponent<SummonSceneUI>();

        var so = new SerializedObject(ui);
        so.FindProperty("summonOneButton").objectReferenceValue = safe.Find("SumButton/sum1")?.GetComponent<Button>();
        so.FindProperty("summonTenButton").objectReferenceValue = safe.Find("SumButton/sumx10")?.GetComponent<Button>();
        so.FindProperty("skipReminderToggle").objectReferenceValue = safe.Find("Toggle")?.GetComponent<Toggle>();
        so.FindProperty("skipAnimToggle").objectReferenceValue = safe.Find("Toggle (1)")?.GetComponent<Toggle>();
        so.FindProperty("summonResultPopup").objectReferenceValue = popup != null ? popup.gameObject : null;
        so.FindProperty("popupBoxTransform").objectReferenceValue = boxRt;
        so.FindProperty("closePopupButton").objectReferenceValue = closeBtn;
        so.FindProperty("popupTitleText").objectReferenceValue = titleTxt;
        so.FindProperty("clickSound").objectReferenceValue = clickClip;
        so.ApplyModifiedProperties();

        EditorSceneManager.SaveScene(scene);
    }

    private static void PolishCombatScreen(AudioClip fallbackClick)
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/UICombat.unity", OpenSceneMode.Single);
        var safe = GameObject.Find("Canvas/SafeArea")?.transform;
        if (safe == null) return;

        // 1. SpeedButton: swap sprite to blank ink-wash speed-Photoroom & position SpeedLabel crisply (leave PauseUI untouched!)
        var speedSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/AssetChuan/speed-Photoroom.png");
        var speedBtnTf = safe.Find("BottomHUD/SpeedButton");
        if (speedBtnTf != null && speedSprite != null)
        {
            var speedImg = speedBtnTf.GetComponent<Image>();
            if (speedImg != null) speedImg.sprite = speedSprite;
            var srt = speedBtnTf as RectTransform;
            srt.sizeDelta = new Vector2(128f, 128f);

            var lbl = speedBtnTf.Find("SpeedLabel")?.GetComponent<TMP_Text>();
            if (lbl != null)
            {
                var lrt = lbl.rectTransform;
                lrt.anchorMin = Vector2.zero;
                lrt.anchorMax = Vector2.one;
                lrt.offsetMin = Vector2.zero;
                lrt.offsetMax = Vector2.zero;
                lbl.alignment = TextAlignmentOptions.BottomRight;
                lbl.fontSize = 40f;
                lbl.fontStyle = FontStyles.Bold;
                lbl.outlineWidth = 0.28f;
                lbl.outlineColor = new Color32(15, 15, 15, 255);
            }
        }

        // 2. Polish ResultPopup & wire SkipButton + ResultPopup to CombatSceneUI
        var resultPopup = safe.Find("ResultPopup") as RectTransform;
        RectTransform boxRt = null;
        Button closeResultBtn = null;
        if (resultPopup != null)
        {
            var dimImg = resultPopup.GetComponent<Image>();
            if (dimImg != null)
            {
                dimImg.color = new Color(0f, 0f, 0f, 0.78f);
                dimImg.raycastTarget = true;
            }

            closeResultBtn = resultPopup.GetComponent<Button>();
            if (closeResultBtn == null) closeResultBtn = resultPopup.gameObject.AddComponent<Button>();
            closeResultBtn.transition = Selectable.Transition.None;

            boxRt = resultPopup.Find("PopupBox") as RectTransform;
            if (boxRt != null)
            {
                boxRt.anchoredPosition = new Vector2(0f, 20f);
                boxRt.sizeDelta = new Vector2(820f, 700f);
                var boxImg = boxRt.GetComponent<Image>();
                if (boxImg != null) boxImg.type = Image.Type.Sliced;

                var starPb = boxRt.Find("StarPB") as RectTransform;
                if (starPb != null)
                {
                    starPb.anchoredPosition = new Vector2(0f, -135f);
                }

                // First TMP is "Chiến Thắng", second TMP is "Ấn bất kì để thoát"
                var tmps = boxRt.GetComponentsInChildren<TMP_Text>(true);
                for (int i = 0; i < tmps.Length; i++)
                {
                    var t = tmps[i];
                    if (t.text.Contains("Chiến Thắng"))
                    {
                        var trt = t.rectTransform;
                        trt.anchorMin = new Vector2(0.5f, 1f);
                        trt.anchorMax = new Vector2(0.5f, 1f);
                        trt.pivot = new Vector2(0.5f, 0.5f);
                        trt.anchoredPosition = new Vector2(0f, -68f);
                        trt.sizeDelta = new Vector2(620f, 74f);
                        t.margin = Vector4.zero;
                        t.alignment = TextAlignmentOptions.Center;
                        t.fontSize = 54f;
                        t.fontStyle = FontStyles.Bold;
                        t.color = new Color32(102, 34, 14, 255);
                    }
                    else if (t.text.Contains("thoát"))
                    {
                        var trt = t.rectTransform;
                        trt.anchorMin = new Vector2(0.5f, 0f);
                        trt.anchorMax = new Vector2(0.5f, 0f);
                        trt.pivot = new Vector2(0.5f, 0.5f);
                        trt.anchoredPosition = new Vector2(0f, -55f);
                        trt.sizeDelta = new Vector2(600f, 60f);
                        t.alignment = TextAlignmentOptions.Center;
                        t.fontSize = 38f;
                        t.color = Color.white;
                        t.raycastTarget = false;
                    }
                }
            }
        }

        var ui = Object.FindFirstObjectByType<CombatSceneUI>();
        if (ui != null)
        {
            var so = new SerializedObject(ui);
            so.FindProperty("skipButton").objectReferenceValue = safe.Find("BottomHUD/SkipButton")?.GetComponent<Button>();
            so.FindProperty("resultPopup").objectReferenceValue = resultPopup != null ? resultPopup.gameObject : null;
            so.FindProperty("resultBoxTransform").objectReferenceValue = boxRt;
            so.FindProperty("closeResultButton").objectReferenceValue = closeResultBtn;
            if (so.FindProperty("clickSound").objectReferenceValue == null && fallbackClick != null)
            {
                so.FindProperty("clickSound").objectReferenceValue = fallbackClick;
            }
            so.ApplyModifiedProperties();
        }

        EditorSceneManager.SaveScene(scene);
    }

    private static void PolishHeroFormationScene(string scenePath)
    {
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var safe = GameObject.Find("Canvas/SafeArea")?.transform;
        if (safe == null) return;

        // 1. Fix XepTran anchor (replace negative stretch sizeDelta with centered anchor)
        var xepTran = safe.Find("XepTran") as RectTransform;
        if (xepTran != null)
        {
            xepTran.anchorMin = new Vector2(0.5f, 0.5f);
            xepTran.anchorMax = new Vector2(0.5f, 0.5f);
            xepTran.pivot = new Vector2(0.5f, 0.5f);
            xepTran.anchoredPosition = new Vector2(435f, -615f);
            xepTran.sizeDelta = new Vector2(134f, 136f);
        }

        // 2. Find inactive dim Panel (distinct from the active ScrollView backing Panel)
        Transform dimPanel = null;
        for (int i = 0; i < safe.childCount; i++)
        {
            var c = safe.GetChild(i);
            if ((c.name == "Panel" || c.name == "Panel (1)") && !c.gameObject.activeSelf)
            {
                dimPanel = c;
                break;
            }
        }

        if (dimPanel != null)
        {
            var img = dimPanel.GetComponent<Image>();
            if (img != null) img.color = new Color(0f, 0f, 0f, 0.68f);

            var bottomTab = safe.Find("Button");
            if (bottomTab != null)
            {
                dimPanel.SetSiblingIndex(bottomTab.GetSiblingIndex() + 1);
            }
        }

        var tranHinhBox = safe.Find("TranHinhBox") as RectTransform;
        if (tranHinhBox != null && dimPanel != null)
        {
            tranHinhBox.SetSiblingIndex(dimPanel.GetSiblingIndex() + 1);
        }

        var heroStorage = safe.Find("HeroStorage") as RectTransform;
        if (heroStorage != null)
        {
            var hsScroll = heroStorage.Find("Scroll View") as RectTransform;
            if (hsScroll != null)
            {
                hsScroll.anchorMin = new Vector2(0f, 0f);
                hsScroll.anchorMax = new Vector2(1f, 1f);
                hsScroll.offsetMin = new Vector2(28f, 28f);
                hsScroll.offsetMax = new Vector2(-28f, -28f);
            }
            if (tranHinhBox != null) heroStorage.SetSiblingIndex(tranHinhBox.GetSiblingIndex() + 1);
        }

        var closeBtn = safe.Find("Close") as RectTransform;
        if (closeBtn != null)
        {
            closeBtn.anchoredPosition = new Vector2(470f, 675f);
            closeBtn.sizeDelta = new Vector2(110f, 110f);
            closeBtn.SetAsLastSibling();
        }

        // 3. XepTran opens dimPanel, TranHinhBox, Close (keep HeroStorage hidden until a '+' slot is clicked).
        //    Close hides ALL of them cleanly.
        var xepBtn = xepTran != null ? xepTran.GetComponent<Button>() : null;
        if (xepBtn != null && dimPanel != null && tranHinhBox != null && heroStorage != null && closeBtn != null)
        {
            ClearPersistentListeners(xepBtn);
            UnityEventTools.AddBoolPersistentListener(xepBtn.onClick, dimPanel.gameObject.SetActive, true);
            UnityEventTools.AddBoolPersistentListener(xepBtn.onClick, tranHinhBox.gameObject.SetActive, true);
            UnityEventTools.AddBoolPersistentListener(xepBtn.onClick, heroStorage.gameObject.SetActive, false);
            UnityEventTools.AddBoolPersistentListener(xepBtn.onClick, closeBtn.gameObject.SetActive, true);

            var closeBtnComp = closeBtn.GetComponent<Button>();
            if (closeBtnComp != null)
            {
                ClearPersistentListeners(closeBtnComp);
                UnityEventTools.AddBoolPersistentListener(closeBtnComp.onClick, dimPanel.gameObject.SetActive, false);
                UnityEventTools.AddBoolPersistentListener(closeBtnComp.onClick, tranHinhBox.gameObject.SetActive, false);
                UnityEventTools.AddBoolPersistentListener(closeBtnComp.onClick, heroStorage.gameObject.SetActive, false);
                UnityEventTools.AddBoolPersistentListener(closeBtnComp.onClick, closeBtn.gameObject.SetActive, false);
            }
        }

        EditorSceneManager.SaveScene(scene);
    }

    private static void ClearPersistentListeners(Button btn)
    {
        for (int i = btn.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
        {
            UnityEventTools.RemovePersistentListener(btn.onClick, i);
        }
    }

    private static void PolishMHoi1()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MHoi1.unity", OpenSceneMode.Single);
        var safe = GameObject.Find("Canvas/SafeArea")?.transform;
        if (safe == null) return;

        // 1. Frame Map ScrollView cleanly below top VIP bar & assign ScrollRect to StageSelectManager
        var mapRt = safe.Find("Map") as RectTransform;
        var scrollView = safe.Find("Map/Scroll View")?.GetComponent<ScrollRect>();
        if (mapRt != null)
        {
            mapRt.anchoredPosition = new Vector2(0f, 38f);
            mapRt.sizeDelta = new Vector2(1080f, 1465f);
        }

        if (scrollView != null)
        {
            scrollView.verticalNormalizedPosition = 0f;
            var ssm = Object.FindFirstObjectByType<StageSelectManager>();
            if (ssm != null)
            {
                var so = new SerializedObject(ssm);
                so.FindProperty("mapScrollRect").objectReferenceValue = scrollView;
                so.ApplyModifiedProperties();
            }
        }

        // 2. Polish ChestRewardPopup proportions & readability
        var chestPopup = safe.Find("ChestRewardPopup") as RectTransform;
        if (chestPopup != null)
        {
            var dim = chestPopup.GetComponent<Image>();
            if (dim != null) dim.color = new Color(0f, 0f, 0f, 0.78f);

            var box = chestPopup.Find("PopupBox") as RectTransform;
            if (box != null)
            {
                box.anchoredPosition = new Vector2(0f, -15f);
                box.sizeDelta = new Vector2(840f, 400f);
                var img = box.GetComponent<Image>();
                if (img != null) img.type = Image.Type.Sliced;

                var art = box.Find("OpenChestArt") as RectTransform;
                if (art != null)
                {
                    art.anchoredPosition = new Vector2(0f, 145f);
                    art.sizeDelta = new Vector2(320f, 320f);
                }

                var title = box.Find("PopupTitle")?.GetComponent<TMP_Text>();
                if (title != null)
                {
                    title.rectTransform.anchoredPosition = new Vector2(0f, -68f);
                    title.rectTransform.sizeDelta = new Vector2(720f, 70f);
                    title.fontSize = 44f;
                    title.color = new Color32(92, 34, 12, 255);
                }

                var grid = box.Find("RewardGird") as RectTransform;
                if (grid != null)
                {
                    grid.anchoredPosition = new Vector2(0f, -38f);
                    grid.sizeDelta = new Vector2(720f, 210f);
                }
            }

            var exitTxt = chestPopup.Find("Button/Text (TMP)")?.GetComponent<TMP_Text>();
            if (exitTxt != null)
            {
                var ert = exitTxt.rectTransform;
                ert.anchorMin = new Vector2(0.5f, 0.5f);
                ert.anchorMax = new Vector2(0.5f, 0.5f);
                ert.pivot = new Vector2(0.5f, 0.5f);
                ert.anchoredPosition = new Vector2(0f, -275f);
                ert.sizeDelta = new Vector2(600f, 64f);
                exitTxt.fontSize = 40f;
                exitTxt.alignment = TextAlignmentOptions.Center;
            }
        }

        EditorSceneManager.SaveScene(scene);
    }

    private static void PolishMainScreen()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/mainscreen.unity", OpenSceneMode.Single);
        var canvas = GameObject.Find("Canvas")?.transform;
        if (canvas == null) return;

        var setting = canvas.Find("setting") as RectTransform;
        if (setting != null)
        {
            setting.anchoredPosition = new Vector2(0f, 10f);
            setting.sizeDelta = new Vector2(880f, 520f);
            var img = setting.GetComponent<Image>();
            if (img != null) img.type = Image.Type.Sliced;

            var bgSlider = setting.Find("BgMusic") as RectTransform;
            if (bgSlider != null)
            {
                bgSlider.anchoredPosition = new Vector2(140f, 52f);
                bgSlider.sizeDelta = new Vector2(360f, 52f);
            }

            var sfxSlider = setting.Find("GameMusic") as RectTransform;
            if (sfxSlider != null)
            {
                sfxSlider.anchoredPosition = new Vector2(140f, -72f);
                sfxSlider.sizeDelta = new Vector2(360f, 52f);
            }

            var closeBtn = setting.Find("Button") as RectTransform;
            if (closeBtn != null)
            {
                closeBtn.anchoredPosition = new Vector2(378f, 200f);
                closeBtn.sizeDelta = new Vector2(96f, 96f);
            }

            var tmps = setting.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < tmps.Length; i++)
            {
                var t = tmps[i];
                if (t.text.Contains("Cài đặt"))
                {
                    t.rectTransform.anchoredPosition = new Vector2(0f, 188f);
                    t.rectTransform.sizeDelta = new Vector2(380f, 68f);
                    t.alignment = TextAlignmentOptions.Center;
                    t.fontSize = 52f;
                }
                else if (t.text.Contains("Nhạc nền"))
                {
                    t.rectTransform.anchoredPosition = new Vector2(-215f, 52f);
                    t.rectTransform.sizeDelta = new Vector2(320f, 56f);
                    t.alignment = TextAlignmentOptions.Left;
                    t.fontSize = 34f;
                }
                else if (t.text.Contains("Âm thanh"))
                {
                    t.rectTransform.anchoredPosition = new Vector2(-205f, -72f);
                    t.rectTransform.sizeDelta = new Vector2(340f, 62f);
                    t.alignment = TextAlignmentOptions.Left;
                    t.fontSize = 34f;
                }
            }
        }

        EditorSceneManager.SaveScene(scene);
    }

    private static void PolishUpdateHero(AudioClip fallbackClick)
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/updatehero.unity", OpenSceneMode.Single);
        var safe = GameObject.Find("Canvas/SafeArea")?.transform;
        if (safe == null) return;

        var ctrl = GameObject.Find("UpdateHeroController");
        if (ctrl == null) ctrl = new GameObject("UpdateHeroController");
        var ui = ctrl.GetComponent<UpdateHeroUI>();
        if (ui == null) ui = ctrl.AddComponent<UpdateHeroUI>();

        var btnList = new List<Button>();
        AudioClip clip = fallbackClick;
        foreach (var path in new[]
        {
            "Equip/EquipmentSlot/Button",
            "Equip/EquipmentSlot/Button (1)",
            "Equip/EquipmentSlot/Button (2)",
            "Equip/EquipmentSlot/Button (3)",
            "UpgradePanelAndStats/UpgradePanel/LvUp",
            "UpgradePanelAndStats/UpgradePanel/Break",
            "HeroHUD/Previous",
            "HeroHUD/Next"
        })
        {
            var tf = safe.Find(path);
            if (tf != null)
            {
                var btn = tf.GetComponent<Button>();
                if (btn != null) btnList.Add(btn);
            }
        }

        var backComp = safe.Find("TopHUD/Btn_Back")?.GetComponent<SceneBackButton>();
        if (backComp != null)
        {
            var bso = new SerializedObject(backComp);
            var c = bso.FindProperty("clickSound")?.objectReferenceValue as AudioClip;
            if (c != null) clip = c;
        }

        var so = new SerializedObject(ui);
        var arr = so.FindProperty("buttons");
        arr.arraySize = btnList.Count;
        for (int i = 0; i < btnList.Count; i++)
        {
            arr.GetArrayElementAtIndex(i).objectReferenceValue = btnList[i];
        }
        so.FindProperty("clickSound").objectReferenceValue = clip;
        so.ApplyModifiedProperties();

        EditorSceneManager.SaveScene(scene);
    }
}
