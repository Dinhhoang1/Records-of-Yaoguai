using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class WireHeroScreen
{
    public static string Execute()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "heroscreen")
        {
            scene = EditorSceneManager.OpenScene("Assets/Scenes/heroscreen.unity", OpenSceneMode.Single);
        }

        var controller = GameObject.Find("HeroSubTabManager");
        if (controller == null) return "ERR: HeroSubTabManager not found";

        var ui = controller.GetComponent<HeroScreenUI>() ?? controller.AddComponent<HeroScreenUI>();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/HeroCard.prefab");
        if (prefab == null) return "ERR: HeroCard.prefab not found";

        var content = GameObject.Find("SafeArea/Scroll View/Viewport/Content")?.GetComponent<RectTransform>();
        var ownedGrid = content != null ? content.Find("OwnedGird") : null;
        var unownedGrid = content != null ? content.Find("UnownedGrid") : null;
        var divider = content != null ? content.Find("Divider")?.gameObject : null;
        var subTab = controller.GetComponent<SubTabGroupManager>();

        var so = new SerializedObject(ui);
        so.FindProperty("heroCardPrefab").objectReferenceValue = prefab;
        so.FindProperty("ownedGrid").objectReferenceValue = ownedGrid;
        so.FindProperty("unownedGrid").objectReferenceValue = unownedGrid;
        so.FindProperty("dividerObject").objectReferenceValue = divider;
        so.FindProperty("scrollContent").objectReferenceValue = content;

        if (subTab != null)
        {
            var subSo = new SerializedObject(subTab);
            var snd = subSo.FindProperty("clickSound")?.objectReferenceValue;
            if (snd != null) so.FindProperty("clickSound").objectReferenceValue = snd;
        }
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(controller);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return $"OK: Wired HeroScreenUI onto {controller.name} in {scene.name} (prefab={prefab.name})";
    }
}
