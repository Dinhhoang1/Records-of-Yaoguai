using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SyncUpdateHeroEditMode
{
    public static string Execute()
    {
        string orig = SceneManager.GetActiveScene().path;
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/updatehero.unity", OpenSceneMode.Single);

        var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/Resources/Data/GameDatabase.asset");
        if (db == null) return "ERR: GameDatabase missing";

        PlayerData def = PlayerData.CreateDefault();
        HeroDataSO hero = db.GetHero("hero_yeuho") ?? (db.heroes != null && db.heroes.Count > 0 ? db.heroes[0] : null);
        if (hero == null) return "ERR: No HeroDataSO found";

        int maxLv = db.GetHeroMaxLevel(hero.rarity);
        hero.GetStats(1, 0, 1, out int hp, out int atk, out int defStat, out int spd);

        int havePills = 0;
        int haveStones = 0;
        foreach (var it in def.inventory)
        {
            if (it.itemId == "item_exp_pill") havePills = it.quantity;
            else if (it.itemId == "item_break_stone") haveStones = it.quantity;
        }

        int pillCost = 10;
        int stoneCost = 5;
        int reqLv = 10;
        if (db.upgradeConfig != null)
        {
            db.upgradeConfig.GetLevelUpCost(1, out _, out pillCost, out _);
            db.upgradeConfig.GetBreakthroughCost(0, out reqLv, out _, out stoneCost, out _);
        }

        var safeArea = GameObject.Find("SafeArea")?.transform;
        if (safeArea == null) return "ERR: SafeArea missing";

        SetTmp(safeArea.Find("HeroHUD/Text (TMP)"), hero.heroName);
        SetTmp(safeArea.Find("HeroHUD/Lv"), $"1/{maxLv}");
        SetTmp(safeArea.Find("UpgradePanelAndStats/HeroStats/StatBox/HP/Text (TMP)"), hp.ToString());
        SetTmp(safeArea.Find("UpgradePanelAndStats/HeroStats/StatBox/Attack/Text (TMP)"), atk.ToString());
        SetTmp(safeArea.Find("UpgradePanelAndStats/HeroStats/StatBox/Def/Text (TMP)"), defStat.ToString());
        SetTmp(safeArea.Find("UpgradePanelAndStats/HeroStats/StatBox/Speed/Text (TMP)"), spd.ToString());
        SetTmp(safeArea.Find("TopHUD/ResourceGroup/EXP/Text (TMP)"), PlayerData.FormatCompactNumber(havePills));
        SetTmp(safeArea.Find("TopHUD/ResourceGroup/BreakStone/Text (TMP)"), PlayerData.FormatCompactNumber(haveStones));
        SetTmp(safeArea.Find("UpgradePanelAndStats/UpgradePanel/LvUp/EXP (1)/Text (TMP)"), $"{pillCost}/{PlayerData.FormatCompactNumber(havePills)}");
        SetTmp(safeArea.Find("UpgradePanelAndStats/UpgradePanel/Break/BreakStone (1)/Text (TMP)"), $"{stoneCost}/{PlayerData.FormatCompactNumber(haveStones)} (Lv.{reqLv})");

        // Ensure cost labels auto-size cleanly if Lv requirement suffix makes string wider
        var btTmp = safeArea.Find("UpgradePanelAndStats/UpgradePanel/Break/BreakStone (1)/Text (TMP)")?.GetComponent<TextMeshProUGUI>();
        if (btTmp != null)
        {
            btTmp.enableAutoSizing = true;
            btTmp.fontSizeMin = 16f;
            btTmp.fontSizeMax = btTmp.fontSize > 0 ? btTmp.fontSize : 32f;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        if (!string.IsNullOrEmpty(orig) && orig != scene.path)
        {
            EditorSceneManager.OpenScene(orig, OpenSceneMode.Single);
        }

        return $"OK: Synced updatehero EditMode to {hero.heroName} Lv1/{maxLv}, stats=({hp},{atk},{defStat},{spd}), pills={havePills}, stones={haveStones}";
    }

    private static void SetTmp(Transform tf, string value)
    {
        if (tf == null) return;
        var tmp = tf.GetComponent<TextMeshProUGUI>();
        if (tmp != null) tmp.text = value;
    }
}
