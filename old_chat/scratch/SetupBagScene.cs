using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SetupBagScene
{
    public static string Go()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/bagscreen.unity", OpenSceneMode.Single);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/ItemRow.prefab");
        if (prefab == null) return "ERR: Assets/Prefabs/ItemRow.prefab not found";

        GameObject bagPanel = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            var found = root.transform.Find("SafeArea/BagPanel");
            if (found != null) { bagPanel = found.gameObject; break; }
        }
        if (bagPanel == null) return "ERR: SafeArea/BagPanel not found in bagscreen.unity";

        var scrollTf = bagPanel.transform.Find("item Scroll View");
        if (scrollTf != null)
        {
            var bgFrame = scrollTf.Find("Image");
            var viewport = scrollTf.Find("Viewport");
            if (bgFrame != null)
            {
                bgFrame.SetSiblingIndex(0);
                var img = bgFrame.GetComponent<UnityEngine.UI.Image>();
                if (img != null) img.raycastTarget = false;
            }
            if (viewport != null)
            {
                viewport.SetSiblingIndex(1);
                var vpRt = viewport.GetComponent<RectTransform>();
                vpRt.anchorMin = Vector2.zero;
                vpRt.anchorMax = Vector2.one;
                vpRt.offsetMin = new Vector2(72f, 54f);
                vpRt.offsetMax = new Vector2(-72f, -54f);
                var mask = viewport.GetComponent<UnityEngine.UI.Mask>();
                if (mask != null) mask.showMaskGraphic = false;
            }
        }

        var bagUi = bagPanel.GetComponent<BagUI>();
        if (bagUi == null) bagUi = bagPanel.AddComponent<BagUI>();

        var so = new SerializedObject(bagUi);
        so.FindProperty("itemRowPrefab").objectReferenceValue = prefab;
        so.FindProperty("contentRoot").objectReferenceValue = bagPanel.transform.Find("item Scroll View/Viewport/Content");
        so.FindProperty("filterTabs").objectReferenceValue = bagPanel.GetComponent<BagFilterTabUI>();
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "OK: Wired BagUI + ItemRow.prefab onto BagPanel in bagscreen.unity.";
    }
}
