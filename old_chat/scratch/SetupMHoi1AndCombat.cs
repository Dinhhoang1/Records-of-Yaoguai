using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SetupMHoi1AndCombat
{
    public static string Apply()
    {
        if (SceneManager.GetActiveScene().isDirty)
        {
            return "ABORT: Active scene has unsaved changes.";
        }

        AudioClip clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/click-sound.wav");

        // 1. Setup UICombat.unity
        EditorSceneManager.OpenScene("Assets/Scenes/UICombat.unity", OpenSceneMode.Single);
        var combatCanvas = GameObject.Find("Canvas");
        if (combatCanvas != null)
        {
            var resp = combatCanvas.GetComponent<ResponsiveCanvasScaler>();
            if (resp == null) resp = combatCanvas.AddComponent<ResponsiveCanvasScaler>();
            var soR = new SerializedObject(resp);
            soR.FindProperty("referenceResolution").vector2Value = new Vector2(1080f, 1920f);
            soR.ApplyModifiedPropertiesWithoutUndo();

            SetupBgFitter(combatCanvas.transform.Find("bg"));
        }

        var backToMapGo = FindInactive("BackToMap");
        Button backToMapBtn = backToMapGo != null ? backToMapGo.GetComponent<Button>() : null;
        if (backToMapBtn != null)
        {
            for (int i = backToMapBtn.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            {
                UnityEventTools.RemovePersistentListener(backToMapBtn.onClick, i);
            }
        }

        var stageNameGo = GameObject.Find("StageNameText");
        var stageNameTmp = stageNameGo != null ? stageNameGo.GetComponent<TextMeshProUGUI>() : null;

        var combatCtrlGo = GameObject.Find("CombatController");
        if (combatCtrlGo == null) combatCtrlGo = new GameObject("CombatController");
        var combatUi = combatCtrlGo.GetComponent<CombatSceneUI>();
        if (combatUi == null) combatUi = combatCtrlGo.AddComponent<CombatSceneUI>();

        var soC = new SerializedObject(combatUi);
        if (stageNameTmp != null) soC.FindProperty("stageNameText").objectReferenceValue = stageNameTmp;
        if (backToMapBtn != null) soC.FindProperty("backToMapButton").objectReferenceValue = backToMapBtn;
        if (clickClip != null) soC.FindProperty("clickSound").objectReferenceValue = clickClip;
        soC.FindProperty("stageMapSceneName").stringValue = "MHoi1";
        soC.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();

        // 2. Setup MHoi1.unity
        EditorSceneManager.OpenScene("Assets/Scenes/MHoi1.unity", OpenSceneMode.Single);
        var mhoiCanvas = GameObject.Find("Canvas");
        if (mhoiCanvas != null)
        {
            SetupBgFitter(mhoiCanvas.transform.Find("bg"));
        }

        var contentGo = GameObject.Find("Content");
        if (contentGo == null) return "ERROR: Content not found in MHoi1";
        Transform contentTf = contentGo.transform;

        var mgrGo = GameObject.Find("StageSelectManager");
        if (mgrGo == null) mgrGo = new GameObject("StageSelectManager");
        var mgr = mgrGo.GetComponent<StageSelectManager>();
        if (mgr == null) mgr = mgrGo.AddComponent<StageSelectManager>();

        string[] stageNames = { "Stage1", "stage2", "3", "4", "5", "6", "7", "8", "9", "10" };
        var soM = new SerializedObject(mgr);
        var stagesProp = soM.FindProperty("stages");
        stagesProp.arraySize = stageNames.Length;

        for (int i = 0; i < stageNames.Length; i++)
        {
            Transform stTf = contentTf.Find(stageNames[i]);
            if (stTf == null) return $"ERROR: Missing stage '{stageNames[i]}' in MHoi1";

            var elem = stagesProp.GetArrayElementAtIndex(i);
            elem.FindPropertyRelative("stageNumber").intValue = i + 1;
            elem.FindPropertyRelative("button").objectReferenceValue = stTf.GetComponent<Button>();
            elem.FindPropertyRelative("labelText").objectReferenceValue = stTf.GetComponentInChildren<TextMeshProUGUI>(true);
        }

        if (clickClip != null) soM.FindProperty("clickSound").objectReferenceValue = clickClip;
        soM.FindProperty("combatSceneName").stringValue = "UICombat";
        soM.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();

        return "OK: Wired all 10 MHoi1 monster stages -> UICombat and UICombat BackToMap -> MHoi1.";
    }

    private static void SetupBgFitter(Transform bgTf)
    {
        if (bgTf == null) return;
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

    private static GameObject FindInactive(string name)
    {
        var all = Resources.FindObjectsOfTypeAll<Transform>();
        foreach (var t in all)
        {
            if (t.name == name && t.gameObject.scene.IsValid())
            {
                return t.gameObject;
            }
        }
        return null;
    }
}
