using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SetupPhuBan
{
    public static string Apply()
    {
        if (SceneManager.GetActiveScene().isDirty)
        {
            return "ABORT: Active scene has unsaved changes.";
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        const string dotPath = "Assets/AssetChuan/Flames/path_dot.png";
        var dotImp = AssetImporter.GetAtPath(dotPath) as TextureImporter;
        if (dotImp != null)
        {
            bool ch = false;
            if (dotImp.textureType != TextureImporterType.Sprite) { dotImp.textureType = TextureImporterType.Sprite; ch = true; }
            if (dotImp.spriteImportMode != SpriteImportMode.Single) { dotImp.spriteImportMode = SpriteImportMode.Single; ch = true; }
            if (dotImp.mipmapEnabled) { dotImp.mipmapEnabled = false; ch = true; }
            if (ch) dotImp.SaveAndReimport();
        }

        Sprite dotSprite = AssetDatabase.LoadAssetAtPath<Sprite>(dotPath);
        Sprite glowSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/AssetChuan/Flames/soft_glow.png");
        AudioClip clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/click-sound.wav");
        AudioClip unlockClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/uplv.WAV");

        // 1. Setup MHoi1 BackButton cleanly
        EditorSceneManager.OpenScene("Assets/Scenes/MHoi1.unity", OpenSceneMode.Single);
        var mhoiCanvas = GameObject.Find("Canvas");
        if (mhoiCanvas != null)
        {
            var resp = mhoiCanvas.GetComponent<ResponsiveCanvasScaler>();
            if (resp == null) resp = mhoiCanvas.AddComponent<ResponsiveCanvasScaler>();
            var soR = new SerializedObject(resp);
            soR.FindProperty("referenceResolution").vector2Value = new Vector2(1080f, 1920f);
            soR.ApplyModifiedPropertiesWithoutUndo();
        }
        var backBtnGo = GameObject.Find("BackButton");
        if (backBtnGo != null)
        {
            var btn = backBtnGo.GetComponent<Button>();
            if (btn != null)
            {
                for (int i = btn.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
                {
                    UnityEventTools.RemovePersistentListener(btn.onClick, i);
                }
            }
            var backComp = backBtnGo.GetComponent<SceneBackButton>();
            if (backComp == null) backComp = backBtnGo.AddComponent<SceneBackButton>();
            var soB = new SerializedObject(backComp);
            soB.FindProperty("targetSceneName").stringValue = "phubanscreen";
            if (clickClip != null) soB.FindProperty("clickSound").objectReferenceValue = clickClip;
            soB.ApplyModifiedPropertiesWithoutUndo();
        }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();

        // 2. Setup phubanscreen.unity
        EditorSceneManager.OpenScene("Assets/Scenes/phubanscreen.unity", OpenSceneMode.Single);

        var canvasGo = GameObject.Find("Canvas");
        if (canvasGo == null) return "ERROR: Canvas not found in phubanscreen";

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
        }

        var scrollRect = Object.FindFirstObjectByType<ScrollRect>();
        var totalMapGo = GameObject.Find("total map");
        if (totalMapGo == null) return "ERROR: total map not found";
        var totalMapRt = totalMapGo.GetComponent<RectTransform>();

        var mgrGo = GameObject.Find("PhuBanManager");
        if (mgrGo == null) mgrGo = new GameObject("PhuBanManager");
        var mgr = mgrGo.GetComponent<PhuBanManager>();
        if (mgr == null) mgr = mgrGo.AddComponent<PhuBanManager>();

        Color lockedIsland = new Color(0.26f, 0.28f, 0.35f, 0.90f);
        Color lockedBanner = new Color(0.35f, 0.35f, 0.40f, 0.85f);
        Color lockedText = new Color(0.65f, 0.65f, 0.70f, 0.80f);

        var soMgr = new SerializedObject(mgr);
        soMgr.FindProperty("totalMapRoot").objectReferenceValue = totalMapRt;
        soMgr.FindProperty("mapScrollRect").objectReferenceValue = scrollRect;
        if (dotSprite != null) soMgr.FindProperty("dotSprite").objectReferenceValue = dotSprite;
        if (glowSprite != null) soMgr.FindProperty("glowSprite").objectReferenceValue = glowSprite;
        if (clickClip != null) soMgr.FindProperty("clickSound").objectReferenceValue = clickClip;
        if (unlockClip != null) soMgr.FindProperty("unlockSound").objectReferenceValue = unlockClip;

        var chaptersProp = soMgr.FindProperty("chapters");
        chaptersProp.arraySize = 15;

        for (int i = 0; i < 15; i++)
        {
            string nodeName = i == 0 ? "map1" : $"map1 ({i})";
            Transform nodeTf = totalMapRt.Find(nodeName);
            if (nodeTf == null) return $"ERROR: Missing chapter node '{nodeName}'";

            int chNum = i + 1;
            var nodeRt = nodeTf.GetComponent<RectTransform>();
            var btn = nodeTf.GetComponent<Button>();
            var islandImg = nodeTf.GetComponent<Image>();
            var bannerTf = nodeTf.Find("Image");
            var bannerImg = bannerTf != null ? bannerTf.GetComponent<Image>() : null;
            var labelTmp = nodeTf.GetComponentInChildren<TextMeshProUGUI>(true);
            if (labelTmp != null)
            {
                labelTmp.text = $"Hồi {chNum}";
            }

            // Ensure UnlockGlow child behind island
            var glowTf = nodeTf.Find("UnlockGlow");
            if (glowTf == null)
            {
                var glowGo = new GameObject("UnlockGlow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                glowTf = glowGo.transform;
                glowTf.SetParent(nodeTf, false);
            }
            glowTf.SetAsFirstSibling();
            var glowRt = glowTf.GetComponent<RectTransform>();
            glowRt.anchorMin = new Vector2(0.5f, 0.5f);
            glowRt.anchorMax = new Vector2(0.5f, 0.5f);
            glowRt.anchoredPosition = Vector2.zero;
            glowRt.sizeDelta = new Vector2(390f, 310f);

            var glowImg = glowTf.GetComponent<Image>();
            if (glowSprite != null) glowImg.sprite = glowSprite;
            glowImg.color = new Color(1.00f, 0.82f, 0.34f, 0.55f);
            glowImg.raycastTarget = false;

            // Default Edit Mode preview: only Hồi 1 unlocked & lit, Hồi 2..15 darkened
            bool isFirst = (chNum == 1);
            if (islandImg != null) islandImg.color = isFirst ? Color.white : lockedIsland;
            if (bannerImg != null) bannerImg.color = isFirst ? Color.white : lockedBanner;
            if (labelTmp != null) labelTmp.color = isFirst ? Color.white : lockedText;
            if (btn != null) btn.interactable = isFirst;
            glowTf.gameObject.SetActive(isFirst);

            var elem = chaptersProp.GetArrayElementAtIndex(i);
            elem.FindPropertyRelative("chapterNumber").intValue = chNum;
            elem.FindPropertyRelative("root").objectReferenceValue = nodeRt;
            elem.FindPropertyRelative("button").objectReferenceValue = btn;
            elem.FindPropertyRelative("islandImage").objectReferenceValue = islandImg;
            elem.FindPropertyRelative("bannerImage").objectReferenceValue = bannerImg;
            elem.FindPropertyRelative("labelText").objectReferenceValue = labelTmp;
            elem.FindPropertyRelative("unlockGlow").objectReferenceValue = glowImg;
        }

        soMgr.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();

        return "OK: Configured PhuBanManager (15 chapters, Hồi 1 lit, Hồi 2..15 darkened, dotted path & glow ready) and MHoi1 BackButton.";
    }
}
