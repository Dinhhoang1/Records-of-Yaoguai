using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class SetupUICombatUniSlots
{
    public static string Execute()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/UICombat.unity", OpenSceneMode.Single);
        var uniSlotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UniSlot.prefab");
        if (uniSlotPrefab == null) return "ERR: UniSlot.prefab not found";

        var controller = GameObject.Find("CombatController");
        if (controller == null) return "ERR: CombatController not found";

        var safeArea = GameObject.Find("Canvas/SafeArea")?.transform;
        if (safeArea == null) return "ERR: SafeArea not found";

        var enemyTeam = safeArea.Find("Battlefield/EnemyTeam");
        var playerTeam = safeArea.Find("Battlefield/PlayerTeam");
        if (enemyTeam == null || playerTeam == null) return "ERR: Team roots missing";

        PopulateEditModeUniSlots(enemyTeam, uniSlotPrefab);
        PopulateEditModeUniSlots(playerTeam, uniSlotPrefab);

        var battle = controller.GetComponent<BattleController>() ?? controller.AddComponent<BattleController>();
        var so = new SerializedObject(battle);
        so.FindProperty("uniSlotPrefab").objectReferenceValue = uniSlotPrefab;
        so.FindProperty("playerTeamRoot").objectReferenceValue = playerTeam;
        so.FindProperty("enemyTeamRoot").objectReferenceValue = enemyTeam;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(controller);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        return $"OK: Setup 6+6 UniSlots in UICombat and wired BattleController.uniSlotPrefab ({uniSlotPrefab.name}).";
    }

    private static void PopulateEditModeUniSlots(Transform teamRoot, GameObject uniSlotPrefab)
    {
        for (int i = teamRoot.childCount - 1; i >= 0; i--)
        {
            Transform ch = teamRoot.GetChild(i);
            if (ch.name.Contains("DamageText"))
            {
                var le = ch.GetComponent<LayoutElement>() ?? ch.gameObject.AddComponent<LayoutElement>();
                le.ignoreLayout = true;
            }
            else if (ch.name.StartsWith("UniSlot") || ch.name.StartsWith("BattleSlot_"))
            {
                Object.DestroyImmediate(ch.gameObject);
            }
        }

        for (int i = 0; i < 6; i++)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(uniSlotPrefab, teamRoot);
            inst.name = i == 0 ? "UniSlot" : $"UniSlot ({i})";
            inst.transform.SetSiblingIndex(i);
        }
    }
}
