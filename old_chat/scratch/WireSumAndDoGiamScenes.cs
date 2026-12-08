using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class WireSumAndDoGiamScenes
{
    public static string Run()
    {
        string prevScene = SceneManager.GetActiveScene().path;
        try
        {
            var cardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/HeroCard.prefab");
            if (cardPrefab == null) return "ERR: Missing Assets/Prefabs/HeroCard.prefab";

            // 1. Wire dogiamscreen.unity
            var dgScene = EditorSceneManager.OpenScene("Assets/Scenes/dogiamscreen.unity", OpenSceneMode.Single);
            GameObject managerGo = null;
            Transform safeArea = null;
            foreach (var r in dgScene.GetRootGameObjects())
            {
                if (r.name == "HeroSubTabManager") managerGo = r;
                if (safeArea == null) safeArea = r.transform.Find("SafeArea");
            }
            if (managerGo == null)
            {
                managerGo = new GameObject("DoGiamManager");
            }

            var dgUi = managerGo.GetComponent<DoGiamUI>() ?? managerGo.AddComponent<DoGiamUI>();
            var so = new SerializedObject(dgUi);
            so.FindProperty("heroCardPrefab").objectReferenceValue = cardPrefab;
            if (safeArea != null)
            {
                var content = safeArea.Find("Scroll View/Viewport/Content");
                var unowned = content != null ? content.Find("Unowned") : null;
                if (content != null) so.FindProperty("scrollContent").objectReferenceValue = content.GetComponent<RectTransform>();
                if (unowned != null) so.FindProperty("catalogGrid").objectReferenceValue = unowned;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(dgUi);
            var dgForm = managerGo.GetComponent<FormationUI>() ?? managerGo.AddComponent<FormationUI>();
            EditorUtility.SetDirty(dgForm);
            EditorSceneManager.MarkSceneDirty(dgScene);
            EditorSceneManager.SaveScene(dgScene);

            // 1b. Wire FormationUI on heroscreen.unity
            var heroScene = EditorSceneManager.OpenScene("Assets/Scenes/heroscreen.unity", OpenSceneMode.Single);
            GameObject heroMgrGo = null;
            foreach (var r in heroScene.GetRootGameObjects())
            {
                if (r.name == "HeroSubTabManager") heroMgrGo = r;
            }
            if (heroMgrGo != null)
            {
                var hForm = heroMgrGo.GetComponent<FormationUI>() ?? heroMgrGo.AddComponent<FormationUI>();
                EditorUtility.SetDirty(hForm);
                EditorSceneManager.MarkSceneDirty(heroScene);
                EditorSceneManager.SaveScene(heroScene);
            }

            // 2. Wire sumscreen.unity extra references if present
            var sumScene = EditorSceneManager.OpenScene("Assets/Scenes/sumscreen.unity", OpenSceneMode.Single);
            SummonSceneUI sumUi = Object.FindAnyObjectByType<SummonSceneUI>();
            Transform sumSafe = null;
            foreach (var r in sumScene.GetRootGameObjects())
            {
                if (sumSafe == null) sumSafe = r.transform.Find("SafeArea");
            }
            if (sumUi != null && sumSafe != null)
            {
                Transform charsum = sumSafe.Find("charsum");
                SummonVortexAnimator vortex = charsum != null
                    ? (charsum.GetComponent<SummonVortexAnimator>() ?? charsum.gameObject.AddComponent<SummonVortexAnimator>())
                    : null;

                var sso = new SerializedObject(sumUi);
                sso.FindProperty("x1TicketText").objectReferenceValue = sumSafe.Find("Icon sum/x1/Text (TMP)")?.GetComponent<TMPro.TextMeshProUGUI>();
                sso.FindProperty("x10TicketText").objectReferenceValue = sumSafe.Find("Icon sum/x10/Text (TMP)")?.GetComponent<TMPro.TextMeshProUGUI>();
                sso.FindProperty("exitHintText").objectReferenceValue = sumSafe.Find("SummonResultPopup/ExitHint")?.GetComponent<TMPro.TextMeshProUGUI>();
                sso.FindProperty("resultGrid").objectReferenceValue = sumSafe.Find("SummonResultPopup/ResultGrid");
                if (vortex != null) sso.FindProperty("vortexAnimator").objectReferenceValue = vortex;
                sso.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(sumUi);
                if (vortex != null) EditorUtility.SetDirty(vortex);
                EditorSceneManager.MarkSceneDirty(sumScene);
                EditorSceneManager.SaveScene(sumScene);
            }

            AssetDatabase.SaveAssets();
            return "OK: Wired dogiamscreen.unity and sumscreen.unity";
        }
        finally
        {
            if (!string.IsNullOrEmpty(prevScene))
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
        }
    }
}
