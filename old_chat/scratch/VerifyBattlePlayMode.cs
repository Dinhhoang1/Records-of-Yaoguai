using System.IO;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class VerifyBattlePlayMode
{
    public static async Task<string> RunAll()
    {
        if (!Application.isPlaying) return "ERR: Not in Play Mode";

        string savePath = Path.Combine(Application.persistentDataPath, "player_data.json");
        string backupJson = File.Exists(savePath) ? File.ReadAllText(savePath) : null;
        int prevChapter = CampaignProgress.SelectedChapter;
        int prevStage = CampaignProgress.SelectedStage;
        int prevUnlocked = CampaignProgress.HighestUnlockedChapter;
        int issues = 0;
        var sb = new StringBuilder();

        try
        {
            // 1. Verify Part 2 Upgrade Logic in real Play Mode
            var pdm = PlayerDataManager.EnsureInstance();
            pdm.ResetToDefaults();

            var h1 = pdm.AddOrDuplicateHero("hero_yeuho");
            var h2 = pdm.AddOrDuplicateHero("hero_hoyeu");
            var h3 = pdm.AddOrDuplicateHero("hero_thantrung");
            pdm.AssignFormationSlot(0, h1.instanceId);
            pdm.AssignFormationSlot(3, h2.instanceId);
            pdm.AssignFormationSlot(4, h3.instanceId);

            int pillsBefore = pdm.GetItemCount("item_exp_pill");
            long silverBefore = pdm.Data.silver;
            pdm.GetNextLevelUpCost(h1.instanceId, out var lvItem, out var lvCost, out var lvSilver, out var maxLv);
            bool lvOk = pdm.LevelUpHero(h1.instanceId);
            if (!lvOk || h1.level != 2 || pdm.GetItemCount(lvItem) != pillsBefore - lvCost || pdm.Data.silver != silverBefore - lvSilver)
            {
                issues++;
            }
            sb.AppendLine($"Part2_LvUp: ok={lvOk}, lv={h1.level}, maxLv={maxLv}, pills={pillsBefore}->{pdm.GetItemCount(lvItem)}, silver={silverBefore}->{pdm.Data.silver}");

            bool btTooLow = pdm.BreakthroughHero(h1.instanceId);
            if (btTooLow) issues++;
            sb.AppendLine($"Part2_BT_BlockedAtLv2={!btTooLow}");

            long savedSilver = pdm.Data.silver;
            pdm.Data.silver = 10;
            int pillsCheck = pdm.GetItemCount("item_exp_pill");
            bool lvNoSilver = pdm.LevelUpHero(h1.instanceId);
            if (lvNoSilver || pdm.GetItemCount("item_exp_pill") != pillsCheck) issues++;
            pdm.Data.silver = savedSilver;
            sb.AppendLine($"Part2_NoSilverBlocked={!lvNoSilver}");

            h1.level = 10;
            pdm.Data.silver = 20000;
            int stonesBefore = pdm.GetItemCount("item_break_stone");
            pdm.GetNextBreakthroughCost(h1.instanceId, out var reqLv, out var btItem, out var btCost, out var btSilver);
            bool btOk = pdm.BreakthroughHero(h1.instanceId);
            if (!btOk || h1.breakthroughTier != 1 || pdm.GetItemCount(btItem) != stonesBefore - btCost || pdm.Data.silver != 20000 - btSilver)
            {
                issues++;
            }
            sb.AppendLine($"Part2_BT0To1: ok={btOk}, tier={h1.breakthroughTier}, reqLv={reqLv}, stones={stonesBefore}->{pdm.GetItemCount(btItem)}, silver={pdm.Data.silver}");

            // Boost team a little so Stage 1-1 plays cleanly and wins
            h2.level = 10;
            h3.level = 10;
            pdm.RecalculateCombatPower(true);

            // 2. Load UICombat runtime and verify BattleController
            CampaignProgress.SelectedChapter = 1;
            CampaignProgress.SelectedStage = 1;
            CampaignProgress.SelectedStageLabel = "Hồi 1 - Ải 1: Yêu Cò";

            SceneManager.LoadScene("UICombat");
            float waited = 0f;
            while (SceneManager.GetActiveScene().name != "UICombat" && waited < 4f)
            {
                await Task.Delay(100);
                waited += 0.1f;
            }
            await Task.Delay(500);

            var combatUI = Object.FindAnyObjectByType<CombatSceneUI>();
            var battleCtrl = Object.FindAnyObjectByType<BattleController>();
            if (combatUI == null || battleCtrl == null)
            {
                issues++;
                sb.AppendLine("ERR: CombatSceneUI or BattleController missing in UICombat");
                return $"ERR issues={issues}";
            }

            var pTeam = GameObject.Find("PlayerTeam");
            var eTeam = GameObject.Find("EnemyTeam");
            int pSlots = 0, eSlots = 0;
            if (pTeam != null)
            {
                foreach (Transform c in pTeam.transform)
                    if (c.name.StartsWith("BattleSlot_")) pSlots++;
            }
            if (eTeam != null)
            {
                foreach (Transform c in eTeam.transform)
                    if (c.name.StartsWith("BattleSlot_")) eSlots++;
            }
            if (pSlots != 6 || eSlots != 6) issues++;
            sb.AppendLine($"UICombat_Slots: player={pSlots}, enemy={eSlots}, activeRound='{GameObject.Find("RoundText")?.GetComponent<TextMeshProUGUI>()?.text}'");

            // Let battle run 1 second, then test Skip -> ResultPopup
            await Task.Delay(900);

            var skipBtn = GameObject.Find("SkipButton")?.GetComponent<Button>();
            if (skipBtn == null)
            {
                issues++;
                sb.AppendLine("ERR: SkipButton missing");
            }
            else
            {
                skipBtn.onClick.Invoke();
                await Task.Delay(350);
            }

            var resultPopup = GameObject.Find("ResultPopup");
            var rewardGrid = GameObject.Find("RewardGrid");
            var starPb = GameObject.Find("StarPB");
            bool popupActive = resultPopup != null && resultPopup.activeInHierarchy;
            int rewardCount = rewardGrid != null ? rewardGrid.transform.childCount : 0;
            int litStars = 0;
            if (starPb != null)
            {
                for (int i = 0; i < starPb.transform.childCount; i++)
                {
                    var img = starPb.transform.GetChild(i).GetComponent<Image>();
                    if (img != null && img.color.a > 0.9f) litStars++;
                }
            }

            if (!popupActive || rewardCount == 0 || !battleCtrl.CurrentOutcome.playerWon || litStars != 3) issues++;
            sb.AppendLine($"UICombat_Result: popupActive={popupActive}, won={battleCtrl.CurrentOutcome.playerWon}, stars={litStars}, rewardSlots={rewardCount}");
        }
        finally
        {
            Time.timeScale = 1f;
            if (backupJson != null)
            {
                File.WriteAllText(savePath, backupJson);
            }
            else if (File.Exists(savePath))
            {
                File.Delete(savePath);
            }
            CampaignProgress.SelectedChapter = prevChapter;
            CampaignProgress.SelectedStage = prevStage;
            if (prevUnlocked <= 1) CampaignProgress.ResetProgress();
        }

        sb.AppendLine($"TOTAL_ISSUES={issues}");
        File.WriteAllText(@"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\playmode_battle_verify.txt", sb.ToString());
        return $"OK: PlayModeVerify issues={issues}";
    }

    public static async Task<string> VerifyPart3Only()
    {
        if (!Application.isPlaying) return "ERR: Not in Play Mode";

        string savePath = Path.Combine(Application.persistentDataPath, "player_data.json");
        string backupJson = File.Exists(savePath) ? File.ReadAllText(savePath) : null;
        int issues = 0;
        var sb = new StringBuilder();

        try
        {
            var pdm = PlayerDataManager.EnsureInstance();
            pdm.ResetToDefaults();
            var h1 = pdm.AddOrDuplicateHero("hero_yeuho");
            pdm.AssignFormationSlot(0, h1.instanceId);
            long cpBase = pdm.Data.combatPower;

            // 1. Open Starter Chest & Equip Chest R
            pdm.AddItem("chest_starter", 1);
            long silver0 = pdm.Data.silver;
            long gold0 = pdm.Data.gold;
            int pills0 = pdm.GetItemCount("item_exp_pill");
            bool openStarter = pdm.UseConsumableItem("chest_starter");
            if (!openStarter || pdm.GetItemCount("chest_starter") != 0 ||
                pdm.Data.silver != silver0 + 10000 || pdm.Data.gold != gold0 + 50 ||
                pdm.GetItemCount("item_exp_pill") != pills0 + 30)
            {
                issues++;
            }
            sb.AppendLine($"StarterChest: ok={openStarter}, silver={silver0}->{pdm.Data.silver}, gold={gold0}->{pdm.Data.gold}, pills={pills0}->{pdm.GetItemCount("item_exp_pill")}");

            pdm.AddItem("chest_equip_r", 1);
            bool openEquipR = pdm.UseConsumableItem("chest_equip_r");
            if (!openEquipR || pdm.GetItemCount("equip_weapon_1") != 1 || pdm.GetItemCount("equip_armor_1") != 1 ||
                pdm.GetItemCount("equip_boots_1") != 1 || pdm.GetItemCount("equip_acc_1") != 1)
            {
                issues++;
            }
            sb.AppendLine($"EquipChestR: ok={openEquipR}, w1={pdm.GetItemCount("equip_weapon_1")}, a1={pdm.GetItemCount("equip_armor_1")}");

            // 2. Equip -> Swap -> Unequip
            bool eq1 = pdm.EquipItem(h1.instanceId, "equip_weapon_1");
            long cpEq1 = pdm.Data.combatPower;
            if (!eq1 || h1.weaponItemId != "equip_weapon_1" || pdm.GetItemCount("equip_weapon_1") != 0 || cpEq1 <= cpBase)
            {
                issues++;
            }

            pdm.AddItem("equip_weapon_2", 1);
            bool eq2 = pdm.EquipItem(h1.instanceId, "equip_weapon_2");
            long cpEq2 = pdm.Data.combatPower;
            if (!eq2 || h1.weaponItemId != "equip_weapon_2" || pdm.GetItemCount("equip_weapon_1") != 1 || pdm.GetItemCount("equip_weapon_2") != 0 || cpEq2 <= cpEq1)
            {
                issues++;
            }

            bool uneq = pdm.UnequipItem(h1.instanceId, EquipmentSlotType.Weapon);
            if (!uneq || !string.IsNullOrEmpty(h1.weaponItemId) || pdm.GetItemCount("equip_weapon_2") != 1 || pdm.Data.combatPower != cpBase)
            {
                issues++;
            }
            sb.AppendLine($"EquipSwapUnequip: eq1={eq1}, eq2={eq2}, uneq={uneq}, cpBase={cpBase}, cpEq1={cpEq1}, cpEq2={cpEq2}, cpAfterUneq={pdm.Data.combatPower}");

            // 3. Synthesize hero from fragment + Star Up from fragment
            pdm.AddItem("frag_conhau", 20);
            var syn = pdm.SynthesizeHeroFromFragment("frag_conhau");
            var synDup = pdm.SynthesizeHeroFromFragment("frag_conhau"); // should fail because already owned
            if (syn == null || syn.heroId != "hero_conhau" || pdm.GetItemCount("frag_conhau") != 0 || synDup != null)
            {
                issues++;
            }
            sb.AppendLine($"Synthesize: created={(syn != null ? syn.heroId : "null")}, dupBlocked={synDup == null}");

            pdm.AddItem("frag_yeuho", 25);
            long silverPreStar = pdm.Data.silver;
            bool starOk = pdm.StarUpHeroWithFragments(h1.instanceId);
            if (!starOk || h1.starLevel != 2 || pdm.GetItemCount("frag_yeuho") != 5 || pdm.Data.silver != silverPreStar - 5000 || pdm.Data.combatPower <= cpBase)
            {
                issues++;
            }
            sb.AppendLine($"StarUpWithFrag: ok={starOk}, star={h1.starLevel}, remFrag={pdm.GetItemCount("frag_yeuho")}, cpAfterStar={pdm.Data.combatPower}");

            // 4. Stamina peach consumable
            pdm.AddItem("item_stamina_peach", 1);
            int stam0 = pdm.Data.stamina;
            bool peachOk = pdm.UseConsumableItem("item_stamina_peach");
            if (!peachOk || pdm.Data.stamina != stam0 + 30) issues++;
            sb.AppendLine($"ConsumablePeach: ok={peachOk}, stamina={stam0}->{pdm.Data.stamina}");

            await Task.Yield();
        }
        finally
        {
            if (backupJson != null) File.WriteAllText(savePath, backupJson);
            else if (File.Exists(savePath)) File.Delete(savePath);
        }

        sb.AppendLine($"TOTAL_ISSUES={issues}");
        File.WriteAllText(@"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\part3_runtime_verify.txt", sb.ToString());
        return $"OK: Part3Runtime issues={issues}";
    }

    public static async Task<string> VerifyHeroToUpdateFlow()
    {
        if (!Application.isPlaying) return "ERR: Not in Play Mode";

        string savePath = Path.Combine(Application.persistentDataPath, "player_data.json");
        string backupJson = File.Exists(savePath) ? File.ReadAllText(savePath) : null;
        int issues = 0;
        var sb = new StringBuilder();

        try
        {
            HeroSelectionContext.Clear();
            var pdm = PlayerDataManager.EnsureInstance();
            pdm.ResetToDefaults();
            var h1 = pdm.AddOrDuplicateHero("hero_yeuho");
            var h2 = pdm.AddOrDuplicateHero("hero_hoyeu");
            h2.level = 5;
            pdm.Save();

            SceneManager.LoadScene("heroscreen");
            float waited = 0f;
            while (SceneManager.GetActiveScene().name != "heroscreen" && waited < 4f)
            {
                await Task.Delay(100);
                waited += 0.1f;
            }
            await Task.Delay(350);

            var ownedGrid = GameObject.Find("OwnedGird")?.transform;
            var unownedGrid = GameObject.Find("UnownedGrid")?.transform;
            int ownedCount = ownedGrid != null ? ownedGrid.childCount : 0;
            int unownedCount = unownedGrid != null ? unownedGrid.childCount : 0;
            if (ownedCount != 2 || unownedCount != 11) issues++;
            sb.AppendLine($"HeroScreen: ownedCards={ownedCount}, unownedCards={unownedCount}");

            var hoyeuCard = ownedGrid != null ? ownedGrid.Find("Owned_hero_hoyeu") : null;
            var btn = hoyeuCard != null ? hoyeuCard.GetComponent<Button>() : null;
            if (btn == null)
            {
                issues++;
                sb.AppendLine("ERR: Owned_hero_hoyeu button missing");
            }
            else
            {
                btn.onClick.Invoke();
                waited = 0f;
                while (SceneManager.GetActiveScene().name != "updatehero" && waited < 4f)
                {
                    await Task.Delay(100);
                    waited += 0.1f;
                }
                await Task.Delay(400);
            }

            string activeScene = SceneManager.GetActiveScene().name;
            string displayedName = GameObject.Find("SafeArea/HeroHUD/Text (TMP)")?.GetComponent<TextMeshProUGUI>()?.text ?? "";
            string displayedLv = GameObject.Find("SafeArea/HeroHUD/Lv")?.GetComponent<TextMeshProUGUI>()?.text ?? "";
            var charImg = GameObject.Find("SafeArea/HeroStage/Char/Image")?.GetComponent<Image>();
            string spriteName = charImg != null && charImg.sprite != null ? charImg.sprite.name : "NULL";

            if (activeScene != "updatehero" || displayedName != "Hồ Yêu" || !displayedLv.StartsWith("5/"))
            {
                issues++;
            }
            sb.AppendLine($"UpdateHeroOpened: scene={activeScene}, name='{displayedName}', lv='{displayedLv}', sprite={spriteName}");

            var lvBtn = GameObject.Find("SafeArea/UpgradePanelAndStats/UpgradePanel/LvUp")?.GetComponent<Button>();
            if (lvBtn != null)
            {
                lvBtn.onClick.Invoke();
                await Task.Delay(150);
            }
            string lvAfter = GameObject.Find("SafeArea/HeroHUD/Lv")?.GetComponent<TextMeshProUGUI>()?.text ?? "";
            if (!lvAfter.StartsWith("6/")) issues++;
            sb.AppendLine($"AfterLvUp: lv='{lvAfter}'");
        }
        finally
        {
            HeroSelectionContext.Clear();
            if (backupJson != null) File.WriteAllText(savePath, backupJson);
            else if (File.Exists(savePath)) File.Delete(savePath);
        }

        sb.AppendLine($"TOTAL_ISSUES={issues}");
        File.WriteAllText(@"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\hero_to_update_verify.txt", sb.ToString());
        return $"OK: HeroToUpdateVerify issues={issues}";
    }

    public static async Task<string> VerifyUpdateHeroStatsAndMaterials()
    {
        if (!Application.isPlaying) return "ERR: Not in Play Mode";

        string savePath = Path.Combine(Application.persistentDataPath, "player_data.json");
        string backupJson = File.Exists(savePath) ? File.ReadAllText(savePath) : null;
        int issues = 0;
        var sb = new StringBuilder();

        try
        {
            var pdm = PlayerDataManager.EnsureInstance();
            pdm.ResetToDefaults();
            var h = pdm.AddOrDuplicateHero("hero_yeuho");
            pdm.AssignFormationSlot(0, h.instanceId);
            HeroSelectionContext.SelectOwnedHero(h);

            SceneManager.LoadScene("updatehero");
            float waited = 0f;
            while (SceneManager.GetActiveScene().name != "updatehero" && waited < 4f)
            {
                await Task.Delay(100);
                waited += 0.1f;
            }
            await Task.Delay(350);

            string lv1 = GameObject.Find("SafeArea/HeroHUD/Lv")?.GetComponent<TextMeshProUGUI>()?.text;
            string topExp1 = GameObject.Find("SafeArea/TopHUD/ResourceGroup/EXP/Text (TMP)")?.GetComponent<TextMeshProUGUI>()?.text;
            string topStone1 = GameObject.Find("SafeArea/TopHUD/ResourceGroup/BreakStone/Text (TMP)")?.GetComponent<TextMeshProUGUI>()?.text;
            string hp1 = GameObject.Find("SafeArea/UpgradePanelAndStats/HeroStats/StatBox/HP/Text (TMP)")?.GetComponent<TextMeshProUGUI>()?.text;
            string atk1 = GameObject.Find("SafeArea/UpgradePanelAndStats/HeroStats/StatBox/Attack/Text (TMP)")?.GetComponent<TextMeshProUGUI>()?.text;
            string def1 = GameObject.Find("SafeArea/UpgradePanelAndStats/HeroStats/StatBox/Def/Text (TMP)")?.GetComponent<TextMeshProUGUI>()?.text;
            string spd1 = GameObject.Find("SafeArea/UpgradePanelAndStats/HeroStats/StatBox/Speed/Text (TMP)")?.GetComponent<TextMeshProUGUI>()?.text;
            string lvCost1 = GameObject.Find("SafeArea/UpgradePanelAndStats/UpgradePanel/LvUp/EXP (1)/Text (TMP)")?.GetComponent<TextMeshProUGUI>()?.text;
            string btCost1 = GameObject.Find("SafeArea/UpgradePanelAndStats/UpgradePanel/Break/BreakStone (1)/Text (TMP)")?.GetComponent<TextMeshProUGUI>()?.text;
            var btBtn = GameObject.Find("SafeArea/UpgradePanelAndStats/UpgradePanel/Break")?.GetComponent<Button>();

            if (topExp1 != "100" || topStone1 != "20" || lvCost1 != "10/100" || btCost1 != "5/20 (Lv.10)" ||
                btBtn == null || btBtn.interactable || string.IsNullOrEmpty(hp1) || hp1 == "10000")
            {
                issues++;
            }
            sb.AppendLine($"Initial Lv1: lv={lv1}, topExp={topExp1}, topStone={topStone1}, stats=({hp1},{atk1},{def1},{spd1}), lvCost={lvCost1}, btCost={btCost1}, btInteractable={btBtn?.interactable}");

            // Click LvUp
            GameObject.Find("SafeArea/UpgradePanelAndStats/UpgradePanel/LvUp")?.GetComponent<Button>()?.onClick.Invoke();
            await Task.Delay(150);

            string lv2 = GameObject.Find("SafeArea/HeroHUD/Lv")?.GetComponent<TextMeshProUGUI>()?.text;
            string topExp2 = GameObject.Find("SafeArea/TopHUD/ResourceGroup/EXP/Text (TMP)")?.GetComponent<TextMeshProUGUI>()?.text;
            string hp2 = GameObject.Find("SafeArea/UpgradePanelAndStats/HeroStats/StatBox/HP/Text (TMP)")?.GetComponent<TextMeshProUGUI>()?.text;
            string lvCost2 = GameObject.Find("SafeArea/UpgradePanelAndStats/UpgradePanel/LvUp/EXP (1)/Text (TMP)")?.GetComponent<TextMeshProUGUI>()?.text;
            if (lv2 != "2/120" || topExp2 != "90" || lvCost2 != "15/90" || int.Parse(hp2) <= int.Parse(hp1))
            {
                issues++;
            }
            sb.AppendLine($"After LvUp: lv={lv2}, topExp={topExp2}, hp={hp1}->{hp2}, lvCost={lvCost2}");

            // Equip weapon via slot button click
            pdm.AddItem("equip_weapon_1", 1);
            string atkPreEq = GameObject.Find("SafeArea/UpgradePanelAndStats/HeroStats/StatBox/Attack/Text (TMP)")?.GetComponent<TextMeshProUGUI>()?.text;
            var weaponBtn = GameObject.Find("SafeArea/Equip/EquipmentSlot")?.transform.GetChild(0).GetComponent<Button>();
            weaponBtn?.onClick.Invoke();
            await Task.Delay(150);
            string atkPostEq = GameObject.Find("SafeArea/UpgradePanelAndStats/HeroStats/StatBox/Attack/Text (TMP)")?.GetComponent<TextMeshProUGUI>()?.text;
            if (h.weaponItemId != "equip_weapon_1" || int.Parse(atkPostEq) <= int.Parse(atkPreEq)) issues++;
            sb.AppendLine($"After EquipSlotClick: weapon={h.weaponItemId}, atk={atkPreEq}->{atkPostEq}");

            // Set Lv10 and click Break
            h.level = 10;
            var ui = Object.FindAnyObjectByType<UpdateHeroUI>();
            ui?.RefreshDisplay();
            await Task.Delay(100);
            string hpPreBt = GameObject.Find("SafeArea/UpgradePanelAndStats/HeroStats/StatBox/HP/Text (TMP)")?.GetComponent<TextMeshProUGUI>()?.text;

            btBtn?.onClick.Invoke();
            await Task.Delay(150);

            string topStoneAfter = GameObject.Find("SafeArea/TopHUD/ResourceGroup/BreakStone/Text (TMP)")?.GetComponent<TextMeshProUGUI>()?.text;
            string hpPostBt = GameObject.Find("SafeArea/UpgradePanelAndStats/HeroStats/StatBox/HP/Text (TMP)")?.GetComponent<TextMeshProUGUI>()?.text;
            string btCostAfter = GameObject.Find("SafeArea/UpgradePanelAndStats/UpgradePanel/Break/BreakStone (1)/Text (TMP)")?.GetComponent<TextMeshProUGUI>()?.text;
            if (topStoneAfter != "15" || !btCostAfter.StartsWith("10/15") || int.Parse(hpPostBt) <= int.Parse(hpPreBt))
            {
                issues++;
            }
            sb.AppendLine($"After Break: topStone={topStoneAfter}, hp={hpPreBt}->{hpPostBt}, btCost={btCostAfter}");
        }
        finally
        {
            HeroSelectionContext.Clear();
            if (backupJson != null) File.WriteAllText(savePath, backupJson);
            else if (File.Exists(savePath)) File.Delete(savePath);
        }

        sb.AppendLine($"TOTAL_ISSUES={issues}");
        File.WriteAllText(@"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\updatehero_fields_verify.txt", sb.ToString());
        return $"OK: UpdateHeroFields issues={issues}";
    }

    public static async Task<string> VerifyAllFiveFixes()
    {
        if (!Application.isPlaying) return "ERR: Not in Play Mode";

        string savePath = Path.Combine(Application.persistentDataPath, "player_data.json");
        string backupJson = File.Exists(savePath) ? File.ReadAllText(savePath) : null;
        int prevChap = CampaignProgress.SelectedChapter;
        int prevStage = CampaignProgress.SelectedStage;
        int issues = 0;
        var sb = new StringBuilder();

        try
        {
            var pdm = PlayerDataManager.EnsureInstance();
            pdm.ResetToDefaults();
            var h = pdm.AddOrDuplicateHero("hero_yeuho");
            h.level = 10;
            pdm.AssignFormationSlot(0, h.instanceId);
            HeroSelectionContext.SelectOwnedHero(h);

            // 1. Test UpdateHero equipping ALL 4 slots (Weapon, Armor, Boots, Accessory)
            SceneManager.LoadScene("updatehero");
            float w = 0f;
            while (SceneManager.GetActiveScene().name != "updatehero" && w < 4f) { await Task.Delay(100); w += 0.1f; }
            await Task.Delay(350);

            var equipSlot = GameObject.Find("SafeArea/Equip/EquipmentSlot")?.transform;
            if (equipSlot == null || equipSlot.childCount < 4)
            {
                issues++;
                sb.AppendLine("ERR: EquipmentSlot children < 4");
            }
            else
            {
                for (int i = 0; i < 4; i++)
                {
                    equipSlot.GetChild(i).GetComponent<Button>()?.onClick.Invoke();
                    await Task.Delay(60);
                }
                if (h.weaponItemId != "equip_weapon_1" || h.armorItemId != "equip_armor_1" ||
                    h.bootsItemId != "equip_boots_1" || h.accessoryItemId != "equip_acc_1")
                {
                    issues++;
                }
                string size0 = equipSlot.GetChild(0).GetComponent<RectTransform>().rect.size.ToString();
                sb.AppendLine($"All4Equips: w={h.weaponItemId}, a={h.armorItemId}, b={h.bootsItemId}, acc={h.accessoryItemId}, slotSize={size0}");
            }

            // 2. Test UICombat Stage 1-1: 5 stamina cost on battle start, lit gold stars, no KNB -> EXP/Silver/BreakStone
            int stamBefore = pdm.Data.stamina;
            int levelBefore = pdm.Data.level;
            long silverBefore = pdm.Data.silver;
            long goldBefore = pdm.Data.gold;
            int stonesBefore = pdm.GetItemCount("item_break_stone");
            CampaignProgress.SelectedChapter = 1;
            CampaignProgress.SelectedStage = 1;

            SceneManager.LoadScene("UICombat");
            w = 0f;
            while (SceneManager.GetActiveScene().name != "UICombat" && w < 4f) { await Task.Delay(100); w += 0.1f; }
            await Task.Delay(400);

            int stamAfterStart = pdm.Data.stamina;

            var skipBtn = GameObject.Find("SkipButton")?.GetComponent<Button>();
            skipBtn?.onClick.Invoke();
            await Task.Delay(350);

            int stonesAfter = pdm.GetItemCount("item_break_stone");
            if (stamBefore - stamAfterStart != 5 || pdm.Data.level <= levelBefore || pdm.Data.gold != goldBefore || pdm.Data.silver <= silverBefore || stonesAfter <= stonesBefore)
            {
                issues++;
            }

            var starPb = GameObject.Find("StarPB")?.transform;
            int goldStarCount = 0;
            var db = GameDatabase.Instance;
            if (starPb != null && db?.litStarSprite != null)
            {
                for (int i = 0; i < starPb.childCount; i++)
                {
                    var img = starPb.GetChild(i).GetComponent<Image>();
                    if (img != null && img.sprite == db.litStarSprite && img.color == Color.white) goldStarCount++;
                }
            }
            if (goldStarCount != 3) issues++;
            sb.AppendLine($"CombatRewards: stam={stamBefore}->{stamAfterStart}, playerLv={levelBefore}->{pdm.Data.level}, silver={silverBefore}->{pdm.Data.silver}, gold={goldBefore}->{pdm.Data.gold}, stones={stonesBefore}->{stonesAfter}, litGoldStars={goldStarCount}");

            // 3. Test MHoi1 updates StarRewardBar ("3/30", fillAmount=0.1) and Stage1 StarGrp (3 lit stars)
            SceneManager.LoadScene("MHoi1");
            w = 0f;
            while (SceneManager.GetActiveScene().name != "MHoi1" && w < 4f) { await Task.Delay(100); w += 0.1f; }
            await Task.Delay(350);

            string starBarText = GameObject.Find("SafeArea/StarRewardBox/StarRewardBar/StarCountGrp/Text (TMP)")?.GetComponent<TextMeshProUGUI>()?.text;
            float fillAmt = GameObject.Find("SafeArea/StarRewardBox/StarRewardBar/ProgressBarBG/ProgressFill")?.GetComponent<Image>()?.fillAmount ?? -1f;
            var st1Stars = GameObject.Find("SafeArea/Map/Scroll View/Viewport/Content/Stage1/StarGrp")?.transform;
            int st1Lit = 0;
            if (st1Stars != null && db?.litStarSprite != null)
            {
                for (int i = 0; i < st1Stars.childCount; i++)
                {
                    var img = st1Stars.GetChild(i).GetComponent<Image>();
                    if (img != null && img.sprite == db.litStarSprite) st1Lit++;
                }
            }
            if (starBarText != "3/30" || Mathf.Abs(fillAmt - 0.1f) > 0.01f || st1Lit != 3) issues++;
            sb.AppendLine($"MHoi1_Stars: barText='{starBarText}', fill={fillAmt:F2}, stage1LitStars={st1Lit}");
        }
        finally
        {
            Time.timeScale = 1f;
            HeroSelectionContext.Clear();
            CampaignProgress.SelectedChapter = prevChap;
            CampaignProgress.SelectedStage = prevStage;
            if (backupJson != null) File.WriteAllText(savePath, backupJson);
            else if (File.Exists(savePath)) File.Delete(savePath);
        }

        sb.AppendLine($"TOTAL_ISSUES={issues}");
        File.WriteAllText(@"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\all_five_fixes_verify.txt", sb.ToString());
        return $"OK: VerifyAllFiveFixes issues={issues}";
    }

    public static async Task<string> VerifyArmorLockAndRewards()
    {
        if (!Application.isPlaying) return "ERR: Not in Play Mode";

        string savePath = Path.Combine(Application.persistentDataPath, "player_data.json");
        string backupJson = File.Exists(savePath) ? File.ReadAllText(savePath) : null;
        int prevChap = CampaignProgress.SelectedChapter;
        int prevStage = CampaignProgress.SelectedStage;
        int issues = 0;
        var sb = new StringBuilder();

        try
        {
            var pdm = PlayerDataManager.EnsureInstance();
            pdm.ResetToDefaults();
            pdm.AddItem("item_exp_pill", 200);
            var h = pdm.AddOrDuplicateHero("hero_yeuho");
            h.level = 10;
            pdm.AssignFormationSlot(0, h.instanceId);
            HeroSelectionContext.SelectOwnedHero(h);

            // 1. Verify Armor icon sprite size + LvUp lock when ready for Breakthrough
            var db = GameDatabase.Instance;
            var armorItem = db.GetItem("equip_armor_1");
            var armorRect = armorItem?.icon != null ? armorItem.icon.rect.size : Vector2.zero;
            if (armorRect.x < 250 || Mathf.Abs(armorRect.x - armorRect.y) > 2f) issues++;
            sb.AppendLine($"ArmorIconSize: {armorRect}");

            SceneManager.LoadScene("updatehero");
            float w = 0f;
            while (SceneManager.GetActiveScene().name != "updatehero" && w < 4f) { await Task.Delay(100); w += 0.1f; }
            await Task.Delay(350);

            var lvBtn = GameObject.Find("SafeArea/UpgradePanelAndStats/UpgradePanel/LvUp")?.GetComponent<Button>();
            var btBtn = GameObject.Find("SafeArea/UpgradePanelAndStats/UpgradePanel/Break")?.GetComponent<Button>();
            string lvTextAt10 = GameObject.Find("SafeArea/UpgradePanelAndStats/UpgradePanel/LvUp/EXP (1)/Text (TMP)")?.GetComponent<TextMeshProUGUI>()?.text;

            bool blockedInData = !pdm.LevelUpHero(h.instanceId);
            if (lvBtn == null || lvBtn.interactable || lvTextAt10 != "Cần Đột phá" || !blockedInData || btBtn == null || !btBtn.interactable)
            {
                issues++;
            }
            sb.AppendLine($"LockedAtLv10: lvBtn={lvBtn?.interactable}, lvText='{lvTextAt10}', dataBlocked={blockedInData}, btBtn={btBtn?.interactable}");

            // Click Break -> LevelUp unlocks immediately & levels hero to Lv11
            btBtn?.onClick.Invoke();
            await Task.Delay(150);
            string lvTextPostBt = GameObject.Find("SafeArea/UpgradePanelAndStats/UpgradePanel/LvUp/EXP (1)/Text (TMP)")?.GetComponent<TextMeshProUGUI>()?.text;
            bool unlockedAfterBt = lvBtn != null && lvBtn.interactable;
            lvBtn?.onClick.Invoke();
            await Task.Delay(150);
            if (!unlockedAfterBt || h.breakthroughTier != 1 || h.level != 11) issues++;
            sb.AppendLine($"UnlockedAfterBreak: unlocked={unlockedAfterBt}, lvText='{lvTextPostBt}', tier={h.breakthroughTier}, lv={h.level}");

            // 2. Verify UICombat RewardGrid: ONLY 2 large slots (EXP pill + BreakStone)
            CampaignProgress.SelectedChapter = 1;
            CampaignProgress.SelectedStage = 1;
            SceneManager.LoadScene("UICombat");
            w = 0f;
            while (SceneManager.GetActiveScene().name != "UICombat" && w < 4f) { await Task.Delay(100); w += 0.1f; }
            await Task.Delay(350);

            GameObject.Find("SkipButton")?.GetComponent<Button>()?.onClick.Invoke();
            await Task.Delay(350);

            var grid = GameObject.Find("RewardGrid")?.transform;
            int count = grid != null ? grid.childCount : 0;
            string names = "";
            Vector2 slotSize = Vector2.zero;
            if (grid != null)
            {
                for (int i = 0; i < grid.childCount; i++)
                {
                    var child = grid.GetChild(i);
                    names += child.name + (i < grid.childCount - 1 ? ", " : "");
                    if (i == 0) slotSize = child.GetComponent<RectTransform>().sizeDelta;
                }
            }
            if (count != 2 || slotSize.x < 160f) issues++;
            sb.AppendLine($"RewardGrid: count={count}, size={slotSize}, items=[{names}]");
        }
        finally
        {
            Time.timeScale = 1f;
            HeroSelectionContext.Clear();
            CampaignProgress.SelectedChapter = prevChap;
            CampaignProgress.SelectedStage = prevStage;
            if (backupJson != null) File.WriteAllText(savePath, backupJson);
            else if (File.Exists(savePath)) File.Delete(savePath);
        }

        sb.AppendLine($"TOTAL_ISSUES={issues}");
        File.WriteAllText(@"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\armor_lock_rewards_verify.txt", sb.ToString());
        return $"OK: VerifyArmorLockAndRewards issues={issues}";
    }

    public static async Task<string> VerifyUniSlotCombatAndExpReward()
    {
        if (!Application.isPlaying) return "ERR: Not in Play Mode";

        string savePath = Path.Combine(Application.persistentDataPath, "player_data.json");
        string backupJson = File.Exists(savePath) ? File.ReadAllText(savePath) : null;
        int prevChap = CampaignProgress.SelectedChapter;
        int prevStage = CampaignProgress.SelectedStage;
        int issues = 0;
        var sb = new StringBuilder();

        try
        {
            var pdm = PlayerDataManager.EnsureInstance();
            pdm.ResetToDefaults();
            var h1 = pdm.AddOrDuplicateHero("hero_yeuho");
            var h2 = pdm.AddOrDuplicateHero("hero_ruayeu");
            var h3 = pdm.AddOrDuplicateHero("hero_hoyeu");
            h1.level = 10; h2.level = 10; h3.level = 10;
            pdm.AssignFormationSlot(0, h1.instanceId);
            pdm.AssignFormationSlot(1, h2.instanceId);
            pdm.AssignFormationSlot(4, h3.instanceId);

            var ruaData = GameDatabase.Instance?.GetHero("hero_ruayeu");
            var hoData = GameDatabase.Instance?.GetHero("hero_hoyeu");
            if (ruaData == null || ruaData.heroName != "Rùa Yêu" || ruaData.portraitSprite == null || !ruaData.portraitSprite.name.StartsWith("yeu2") ||
                hoData == null || hoData.heroName != "Hồ Yêu" || hoData.portraitSprite == null || !hoData.portraitSprite.name.StartsWith("yeu5"))
            {
                issues++;
            }
            sb.AppendLine($"HeroCheck: ruayeu='{ruaData?.heroName}'({ruaData?.portraitSprite?.name}), hoyeu='{hoData?.heroName}'({hoData?.portraitSprite?.name})");

            CampaignProgress.SelectedChapter = 1;
            CampaignProgress.SelectedStage = 1;
            SceneManager.LoadScene("UICombat");
            float w = 0f;
            while (SceneManager.GetActiveScene().name != "UICombat" && w < 4f) { await Task.Delay(100); w += 0.1f; }
            await Task.Delay(450);

            var pTeam = GameObject.Find("SafeArea/Battlefield/PlayerTeam")?.transform;
            var eTeam = GameObject.Find("SafeArea/Battlefield/EnemyTeam")?.transform;
            int pViews = pTeam != null ? pTeam.GetComponentsInChildren<BattleUnitView>(true).Length : 0;
            int eViews = eTeam != null ? eTeam.GetComponentsInChildren<BattleUnitView>(true).Length : 0;
            int activePlayers = 0;
            int hiddenEmptyPlayers = 0;
            if (pTeam != null)
            {
                foreach (var v in pTeam.GetComponentsInChildren<BattleUnitView>(true))
                {
                    var charTf = v.transform.Find("CharacterImage");
                    bool charActive = charTf != null && charTf.gameObject.activeSelf;
                    if (v.IsOccupied && charActive) activePlayers++;
                    else if (!v.IsOccupied && !charActive) hiddenEmptyPlayers++;
                }
            }
            if (pViews != 6 || eViews != 6 || activePlayers != 3 || hiddenEmptyPlayers != 3) issues++;
            sb.AppendLine($"UniSlotTeams: pViews={pViews}, eViews={eViews}, activePlayers={activePlayers}, hiddenEmptyPlayers={hiddenEmptyPlayers}");

            ScreenCapture.CaptureScreenshot(@"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\combat_unislot_battle.png");
            await Task.Delay(250);

            GameObject.Find("SkipButton")?.GetComponent<Button>()?.onClick.Invoke();
            await Task.Delay(400);

            int pillsAfter = pdm.GetItemCount("item_exp_pill");
            int pillsGained = pillsAfter - 100;
            if (pillsGained < 1000 || pillsGained > 2000) issues++;
            sb.AppendLine($"ExpPillsGained={pillsGained} (total={pillsAfter})");

            var grid = GameObject.Find("RewardGrid")?.transform;
            int count = grid != null ? grid.childCount : 0;
            string items = "";
            Vector2 slotSize = Vector2.zero;
            if (grid != null)
            {
                for (int i = 0; i < grid.childCount; i++)
                {
                    var ch = grid.GetChild(i);
                    items += ch.name + (i < grid.childCount - 1 ? ", " : "");
                    if (i == 0) slotSize = ch.GetComponent<RectTransform>().sizeDelta;
                }
            }
            if (count != 3 || slotSize.x < 160f || !items.Contains("Reward_EXP") || !items.Contains("Reward_Yêu Linh Đan") || !items.Contains("Reward_Đá Đột Phá"))
            {
                issues++;
            }
            sb.AppendLine($"RewardGrid: count={count}, size={slotSize}, items=[{items}]");

            ScreenCapture.CaptureScreenshot(@"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\combat_unislot_result.png");
            await Task.Delay(200);
        }
        finally
        {
            Time.timeScale = 1f;
            CampaignProgress.SelectedChapter = prevChap;
            CampaignProgress.SelectedStage = prevStage;
            if (backupJson != null) File.WriteAllText(savePath, backupJson);
            else if (File.Exists(savePath)) File.Delete(savePath);
        }

        sb.AppendLine($"TOTAL_ISSUES={issues}");
        File.WriteAllText(@"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\unislot_combat_verify.txt", sb.ToString());
        return $"OK: UniSlotCombatVerify issues={issues}";
    }

    public static async Task<string> VerifyRarityStatsAndBossStages()
    {
        if (!Application.isPlaying) return "ERR: Not in Play Mode";

        string savePath = Path.Combine(Application.persistentDataPath, "player_data.json");
        string backupJson = File.Exists(savePath) ? File.ReadAllText(savePath) : null;
        int prevChap = CampaignProgress.SelectedChapter;
        int prevStage = CampaignProgress.SelectedStage;
        int issues = 0;
        var sb = new StringBuilder();

        try
        {
            var db = GameDatabase.Instance;
            if (db == null) return "ERR: GameDatabase null";

            int ssr = 0, sr = 0, r = 0;
            int minSsrAtk = int.MaxValue, maxSrAtk = 0, maxRAtk = 0;
            int minSsrHp = int.MaxValue, maxSrHp = 0, maxRHp = 0;
            foreach (var h in db.heroes)
            {
                if (h == null) continue;
                h.GetStats(10, 1, 1, out int hp, out int atk, out int def, out int spd);
                sb.AppendLine($"Hero {h.heroId} ({h.heroName}) [{h.rarity}/{h.role}]: Lv1=({h.baseHp},{h.baseAtk},{h.baseDef},{h.baseSpd}) Lv10+1=({hp},{atk},{def},{spd})");
                if (h.rarity == HeroRarity.SSR) { ssr++; minSsrHp = Mathf.Min(minSsrHp, hp); minSsrAtk = Mathf.Min(minSsrAtk, atk); }
                else if (h.rarity == HeroRarity.SR) { sr++; maxSrHp = Mathf.Max(maxSrHp, hp); maxSrAtk = Mathf.Max(maxSrAtk, atk); }
                else if (h.rarity == HeroRarity.R) { r++; maxRHp = Mathf.Max(maxRHp, hp); maxRAtk = Mathf.Max(maxRAtk, atk); }
            }
            if (ssr != 6 || sr != 2 || r != 5) issues++;
            sb.AppendLine($"RarityCounts: SSR={ssr}, SR={sr}, R={r}");

            foreach (var m in db.monsters)
            {
                if (m == null) continue;
                m.GetStats(5, out int hp5, out int atk5, out int def5, out int spd5);
                m.GetStats(10, out int hp10, out int atk10, out int def10, out int spd10);
                sb.AppendLine($"Monster {m.monsterId} ({m.monsterName}) [{m.tier}, scale={m.battleScale}]: Lv5=({hp5},{atk5},{def5},{spd5}) Lv10=({hp10},{atk10},{def10},{spd10})");
            }

            int bossStageChecks = 0;
            foreach (var ch in db.campaignCatalog.chapters)
            {
                var s5 = db.GetStage(ch.chapterNumber, 5);
                var s10 = db.GetStage(ch.chapterNumber, 10);
                if (s5 == null || s5.enemyMonsterIds == null || s5.enemyMonsterIds.Count != 3 || s5.enemyMonsterIds[0] != "monster_lanyeu") issues++;
                if (s10 == null || s10.enemyMonsterIds == null || s10.enemyMonsterIds.Count != 5 ||
                    (s10.enemyMonsterIds[0] != "monster_chuotquy" && s10.enemyMonsterIds[0] != "monster_quytuong")) issues++;
                bossStageChecks++;
            }
            sb.AppendLine($"CampaignBossStagesChecked={bossStageChecks}");

            var pdm = PlayerDataManager.EnsureInstance();
            pdm.ResetToDefaults();
            var h1 = pdm.AddOrDuplicateHero("hero_yeuho");
            var h2 = pdm.AddOrDuplicateHero("hero_ruayeu");
            var h3 = pdm.AddOrDuplicateHero("hero_hoyeu");
            h1.level = 12; h2.level = 12; h3.level = 12;
            h1.breakthroughTier = 1; h2.breakthroughTier = 1; h3.breakthroughTier = 1;
            pdm.AssignFormationSlot(0, h1.instanceId);
            pdm.AssignFormationSlot(1, h2.instanceId);
            pdm.AssignFormationSlot(4, h3.instanceId);

            // Capture Stage 5 Solo Boss (Lân Yêu)
            CampaignProgress.SelectedChapter = 1;
            CampaignProgress.SelectedStage = 5;
            SceneManager.LoadScene("UICombat");
            float w = 0f;
            while (SceneManager.GetActiveScene().name != "UICombat" && w < 4f) { await Task.Delay(100); w += 0.1f; }
            await Task.Delay(500);

            var eTeam5 = GameObject.Find("SafeArea/Battlefield/EnemyTeam")?.transform;
            int active5 = 0;
            string boss5Info = "";
            if (eTeam5 != null)
            {
                foreach (var v in eTeam5.GetComponentsInChildren<BattleUnitView>(true))
                {
                    if (v.IsOccupied)
                    {
                        active5++;
                        boss5Info = $"{v.UnitId} cardSize={v.CardRect.sizeDelta}";
                    }
                }
            }
            if (active5 != 3) issues++;
            sb.AppendLine($"Stage5ActiveEnemies={active5} ({boss5Info})");
            ScreenCapture.CaptureScreenshot(@"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\combat_boss_stage5.png");
            await Task.Delay(300);

            // Capture Stage 10 Boss + 4 Minions (Chuột Quỷ)
            CampaignProgress.SelectedChapter = 1;
            CampaignProgress.SelectedStage = 10;
            SceneManager.LoadScene("UICombat");
            w = 0f;
            while (SceneManager.GetActiveScene().name != "UICombat" && w < 4f) { await Task.Delay(100); w += 0.1f; }
            await Task.Delay(500);

            var eTeam10 = GameObject.Find("SafeArea/Battlefield/EnemyTeam")?.transform;
            int active10 = 0;
            string boss10Info = "";
            if (eTeam10 != null)
            {
                foreach (var v in eTeam10.GetComponentsInChildren<BattleUnitView>(true))
                {
                    if (v.IsOccupied)
                    {
                        active10++;
                        boss10Info = $"{v.UnitId} cardSize={v.CardRect.sizeDelta}";
                    }
                }
            }
            if (active10 != 5) issues++;
            sb.AppendLine($"Stage10ActiveEnemies={active10} ({boss10Info})");
            ScreenCapture.CaptureScreenshot(@"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\combat_boss_stage10.png");
            await Task.Delay(300);
        }
        finally
        {
            Time.timeScale = 1f;
            CampaignProgress.SelectedChapter = prevChap;
            CampaignProgress.SelectedStage = prevStage;
            if (backupJson != null) File.WriteAllText(savePath, backupJson);
            else if (File.Exists(savePath)) File.Delete(savePath);
        }

        sb.AppendLine($"TOTAL_ISSUES={issues}");
        File.WriteAllText(@"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\rarity_boss_verify.txt", sb.ToString());
        return $"OK: VerifyRarityStatsAndBossStages issues={issues}";
    }

    public static async Task<string> Preview6EnemiesWithBigBoss()
    {
        if (!Application.isPlaying) return "ERR: Not in Play Mode";

        string savePath = Path.Combine(Application.persistentDataPath, "player_data.json");
        string backupJson = File.Exists(savePath) ? File.ReadAllText(savePath) : null;
        int prevChap = CampaignProgress.SelectedChapter;
        int prevStage = CampaignProgress.SelectedStage;

        var db = GameDatabase.Instance;
        var s5 = db.GetStage(1, 5);
        var s10 = db.GetStage(1, 10);
        var orig5 = new System.Collections.Generic.List<string>(s5.enemyMonsterIds);
        var orig10 = new System.Collections.Generic.List<string>(s10.enemyMonsterIds);

        try
        {
            var pdm = PlayerDataManager.EnsureInstance();
            pdm.ResetToDefaults();
            var h1 = pdm.AddOrDuplicateHero("hero_yeuho");
            var h2 = pdm.AddOrDuplicateHero("hero_ruayeu");
            var h3 = pdm.AddOrDuplicateHero("hero_hoyeu");
            h1.level = 12; h2.level = 12; h3.level = 12;
            pdm.AssignFormationSlot(0, h1.instanceId);
            pdm.AssignFormationSlot(1, h2.instanceId);
            pdm.AssignFormationSlot(4, h3.instanceId);

            s5.enemyMonsterIds = new System.Collections.Generic.List<string>
            {
                "monster_lanyeu", "monster_yeuco", "monster_yeuco", "monster_yeuco", "monster_yeuco", "monster_yeuco"
            };
            s10.enemyMonsterIds = new System.Collections.Generic.List<string>
            {
                "monster_chuotquy", "monster_yeuco", "monster_yeuco", "monster_yeuco", "monster_yeuco", "monster_yeuco"
            };

            CampaignProgress.SelectedChapter = 1;
            CampaignProgress.SelectedStage = 5;
            SceneManager.LoadScene("UICombat");
            float w = 0f;
            while (SceneManager.GetActiveScene().name != "UICombat" && w < 4f) { await Task.Delay(100); w += 0.1f; }
            await Task.Delay(500);
            ScreenCapture.CaptureScreenshot(@"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\combat_boss_6enemies_stage5.png");
            await Task.Delay(300);

            CampaignProgress.SelectedChapter = 1;
            CampaignProgress.SelectedStage = 10;
            SceneManager.LoadScene("UICombat");
            w = 0f;
            while (SceneManager.GetActiveScene().name != "UICombat" && w < 4f) { await Task.Delay(100); w += 0.1f; }
            await Task.Delay(500);
            ScreenCapture.CaptureScreenshot(@"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\combat_boss_6enemies_stage10.png");
            await Task.Delay(300);

            return "OK: Captured 6-enemy Boss previews";
        }
        finally
        {
            s5.enemyMonsterIds = orig5;
            s10.enemyMonsterIds = orig10;
            Time.timeScale = 1f;
            CampaignProgress.SelectedChapter = prevChap;
            CampaignProgress.SelectedStage = prevStage;
            if (backupJson != null) File.WriteAllText(savePath, backupJson);
            else if (File.Exists(savePath)) File.Delete(savePath);
        }
    }

    public static async Task<string> VerifySumAndDoGiam()
    {
        if (!Application.isPlaying) return "ERR: Not in Play Mode";

        string savePath = Path.Combine(Application.persistentDataPath, "player_data.json");
        string backupJson = File.Exists(savePath) ? File.ReadAllText(savePath) : null;
        int issues = 0;
        var sb = new StringBuilder();

        try
        {
            var pdm = PlayerDataManager.EnsureInstance();
            pdm.ResetToDefaults();
            pdm.Data.gold = 3000;

            // 1. Test sumscreen
            SceneManager.LoadScene("sumscreen");
            float w = 0f;
            while (SceneManager.GetActiveScene().name != "sumscreen" && w < 4f) { await Task.Delay(100); w += 0.1f; }
            await Task.Delay(400);

            var sumUi = Object.FindAnyObjectByType<SummonSceneUI>();
            var x1Txt = GameObject.Find("SafeArea/Icon sum/x1/Text (TMP)")?.GetComponent<TextMeshProUGUI>();
            var x10Txt = GameObject.Find("SafeArea/Icon sum/x10/Text (TMP)")?.GetComponent<TextMeshProUGUI>();
            if (sumUi == null || x1Txt == null || x10Txt == null || x1Txt.text != "1/1" || x10Txt.text != "10/10") issues++;
            sb.AppendLine($"SumInit: x1='{x1Txt?.text}', x10='{x10Txt?.text}'");

            // Pull x1 with ticket (10 -> 9)
            sumUi.PerformSummon(1);
            await Task.Delay(350);
            int ticketsAfter1 = pdm.GetItemCount("item_summon_ticket");
            var gridTf = GameObject.Find("SafeArea/SummonResultPopup/ResultGrid")?.transform;
            int cards1 = gridTf != null ? gridTf.childCount : 0;
            if (ticketsAfter1 != 9 || cards1 != 1 || x1Txt.text != "1/1" || x10Txt.text != "<color=#FF4444>9</color>/10") issues++;
            sb.AppendLine($"SumX1: tickets={ticketsAfter1}, resultCards={cards1}, x1='{x1Txt?.text}', x10='{x10Txt?.text}'");
            sumUi.CloseSummonResult();
            await Task.Delay(150);

            // Pull x10 when tickets=9 -> falls back to 1800 KNB (3000 -> 1200)
            sumUi.PerformSummon(10);
            await Task.Delay(350);
            int ticketsAfter10 = pdm.GetItemCount("item_summon_ticket");
            long goldAfter10 = pdm.Data.gold;
            int cards10 = gridTf != null ? gridTf.childCount : 0;
            if (ticketsAfter10 != 9 || goldAfter10 != 1200 || cards10 != 10) issues++;
            sb.AppendLine($"SumX10GoldFallback: tickets={ticketsAfter10}, gold={goldAfter10}, resultCards={cards10}");
            ScreenCapture.CaptureScreenshot(@"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\sumscreen_result_x10.png");
            await Task.Delay(200);

            sumUi.CloseSummonResult();
            pdm.ConsumeItem("item_summon_ticket", 9);
            await Task.Delay(200);
            if (x1Txt.text != "<color=#FF4444>0</color>/1" || x10Txt.text != "<color=#FF4444>0</color>/10") issues++;
            sb.AppendLine($"SumZeroTickets: x1='{x1Txt?.text}', x10='{x10Txt?.text}'");
            ScreenCapture.CaptureScreenshot(@"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\sumscreen_zero_tickets.png");
            await Task.Delay(200);

            // 2. Test dogiamscreen
            pdm.ResetToDefaults();
            pdm.AddOrDuplicateHero("hero_yeuho");
            pdm.AddOrDuplicateHero("hero_ruayeu");
            pdm.AddOrDuplicateHero("hero_hoyeu");
            long goldBeforeCodex = pdm.Data.gold;

            SceneManager.LoadScene("dogiamscreen");
            w = 0f;
            while (SceneManager.GetActiveScene().name != "dogiamscreen" && w < 4f) { await Task.Delay(100); w += 0.1f; }
            await Task.Delay(450);

            var dgUi = Object.FindAnyObjectByType<DoGiamUI>();
            var dgGrid = GameObject.Find("SafeArea/Scroll View/Viewport/Content/Unowned")?.transform;
            int totalCards = dgGrid != null ? dgGrid.childCount : 0;
            if (dgUi == null || totalCards != 13) issues++;

            var yeuhoCard = dgGrid?.Find("DoGiam_hero_yeuho");
            var quancuCard = dgGrid?.Find("DoGiam_hero_quancu");
            string yeuhoStatus = yeuhoCard?.Find("CodexStatus/Label")?.GetComponent<TextMeshProUGUI>()?.text;
            string quancuStatus = quancuCard?.Find("CodexStatus/Label")?.GetComponent<TextMeshProUGUI>()?.text;
            if (yeuhoStatus != "Kích hoạt +100 KNB" || quancuStatus != "Chưa nhận") issues++;
            sb.AppendLine($"DoGiamGrid: total={totalCards}, yeuho='{yeuhoStatus}', quancu='{quancuStatus}'");
            ScreenCapture.CaptureScreenshot(@"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\dogiam_grid.png");
            await Task.Delay(250);

            // Activate hero_yeuho codex via CodexStatus button -> +100 KNB
            yeuhoCard?.Find("CodexStatus")?.GetComponent<Button>()?.onClick.Invoke();
            await Task.Delay(300);
            yeuhoCard = GameObject.Find("SafeArea/Scroll View/Viewport/Content/Unowned/DoGiam_hero_yeuho")?.transform;
            string yeuhoAfter = yeuhoCard?.Find("CodexStatus/Label")?.GetComponent<TextMeshProUGUI>()?.text;
            bool reActivate = pdm.TryActivateCodex("hero_yeuho", out _);
            if (pdm.Data.gold != goldBeforeCodex + 100 || yeuhoAfter != "Đã kích hoạt" || reActivate) issues++;
            sb.AppendLine($"DoGiamActivate: gold={goldBeforeCodex}->{pdm.Data.gold}, yeuhoAfter='{yeuhoAfter}', reActivateBlocked={!reActivate}");
            ScreenCapture.CaptureScreenshot(@"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\dogiam_detail_activated.png");
            await Task.Delay(250);
        }
        finally
        {
            Time.timeScale = 1f;
            if (backupJson != null) File.WriteAllText(savePath, backupJson);
            else if (File.Exists(savePath)) File.Delete(savePath);
        }

        sb.AppendLine($"TOTAL_ISSUES={issues}");
        File.WriteAllText(@"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\sum_dogiam_verify.txt", sb.ToString());
        return $"OK: VerifySumAndDoGiam issues={issues}";
    }

    public static async Task<string> VerifyFormationUI()
    {
        if (!Application.isPlaying) return "ERR: Not in Play Mode";

        string savePath = Path.Combine(Application.persistentDataPath, "player_data.json");
        string backupJson = File.Exists(savePath) ? File.ReadAllText(savePath) : null;
        int issues = 0;
        var sb = new StringBuilder();

        try
        {
            var pdm = PlayerDataManager.EnsureInstance();
            pdm.ResetToDefaults();
            var h1 = pdm.AddOrDuplicateHero("hero_yeuho");
            var h2 = pdm.AddOrDuplicateHero("hero_ruayeu");
            var h3 = pdm.AddOrDuplicateHero("hero_hoyeu");
            var h4 = pdm.AddOrDuplicateHero("hero_thantrung");
            var h5 = pdm.AddOrDuplicateHero("hero_yeuke");
            h1.level = 12; h2.level = 8; h3.level = 10; h4.level = 5; h5.level = 3;

            SceneManager.LoadScene("heroscreen");
            float w = 0f;
            while (SceneManager.GetActiveScene().name != "heroscreen" && w < 4f) { await Task.Delay(100); w += 0.1f; }
            await Task.Delay(400);

            var xepTranBtn = GameObject.Find("SafeArea/XepTran")?.GetComponent<Button>();
            if (xepTranBtn == null) return "ERR: XepTran button not found";
            xepTranBtn.onClick.Invoke();
            await Task.Delay(350);

            var heroStor = GameObject.Find("SafeArea/HeroStorage/Scroll View/Viewport/Content/HeroStor")?.transform;
            int activeStorageCount = 0;
            if (heroStor != null)
            {
                for (int i = 0; i < heroStor.childCount; i++)
                {
                    if (heroStor.GetChild(i).gameObject.activeSelf) activeStorageCount++;
                }
            }
            if (activeStorageCount != 5) issues++;
            sb.AppendLine($"OpenXepTran: activeOwnedInStorage={activeStorageCount}");

            // Tap 3 owned heroes to place in Slot1, Slot2, Slot3
            heroStor?.Find($"Stor_{h1.heroId}_{h1.instanceId}")?.GetComponent<Button>()?.onClick.Invoke();
            await Task.Delay(120);
            heroStor = GameObject.Find("SafeArea/HeroStorage/Scroll View/Viewport/Content/HeroStor")?.transform;
            heroStor?.Find($"Stor_{h2.heroId}_{h2.instanceId}")?.GetComponent<Button>()?.onClick.Invoke();
            await Task.Delay(120);
            heroStor = GameObject.Find("SafeArea/HeroStorage/Scroll View/Viewport/Content/HeroStor")?.transform;
            heroStor?.Find($"Stor_{h3.heroId}_{h3.instanceId}")?.GetComponent<Button>()?.onClick.Invoke();
            await Task.Delay(250);

            if (pdm.Data.formationSlots[0] != h1.instanceId ||
                pdm.Data.formationSlots[1] != h2.instanceId ||
                pdm.Data.formationSlots[2] != h3.instanceId ||
                pdm.Data.combatPower <= 0)
            {
                issues++;
            }
            sb.AppendLine($"AfterDeploy3: slot0={pdm.Data.formationSlots[0] == h1.instanceId}, slot1={pdm.Data.formationSlots[1] == h2.instanceId}, slot2={pdm.Data.formationSlots[2] == h3.instanceId}, cp={pdm.Data.combatPower}");

            ScreenCapture.CaptureScreenshot(@"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\xep_tran_assigned.png");
            await Task.Delay(250);

            // Remove hero in Slot2
            var slot2Rm = GameObject.Find("SafeArea/TranHinhBox/TranHinhSlot/Slot2/RemoveBadge")?.GetComponent<Button>();
            slot2Rm?.onClick.Invoke();
            await Task.Delay(200);
            if (!string.IsNullOrEmpty(pdm.Data.formationSlots[1])) issues++;
            sb.AppendLine($"AfterRemoveSlot2: slot1Empty={string.IsNullOrEmpty(pdm.Data.formationSlots[1])}, cp={pdm.Data.combatPower}");

            // Enter UICombat and verify remaining 2 deployed heroes spawn
            CampaignProgress.SelectedChapter = 1;
            CampaignProgress.SelectedStage = 1;
            SceneManager.LoadScene("UICombat");
            w = 0f;
            while (SceneManager.GetActiveScene().name != "UICombat" && w < 4f) { await Task.Delay(100); w += 0.1f; }
            await Task.Delay(400);

            var pTeam = GameObject.Find("SafeArea/Battlefield/PlayerTeam")?.transform;
            int activePlayers = 0;
            if (pTeam != null)
            {
                foreach (var v in pTeam.GetComponentsInChildren<BattleUnitView>(true))
                {
                    if (v.IsOccupied) activePlayers++;
                }
            }
            if (activePlayers != 2) issues++;
            sb.AppendLine($"CombatActivePlayers={activePlayers}");
        }
        finally
        {
            Time.timeScale = 1f;
            if (backupJson != null) File.WriteAllText(savePath, backupJson);
            else if (File.Exists(savePath)) File.Delete(savePath);
        }

        sb.AppendLine($"TOTAL_ISSUES={issues}");
        File.WriteAllText(@"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\xep_tran_verify.txt", sb.ToString());
        return $"OK: VerifyFormationUI issues={issues}";
    }

    public static async Task<string> VerifyStageUnlockProgression()
    {
        if (!Application.isPlaying) return "ERR: Not in Play Mode";

        string savePath = Path.Combine(Application.persistentDataPath, "player_data.json");
        string backupJson = File.Exists(savePath) ? File.ReadAllText(savePath) : null;
        int prevChap = CampaignProgress.SelectedChapter;
        int issues = 0;
        var sb = new StringBuilder();

        try
        {
            var pdm = PlayerDataManager.EnsureInstance();
            pdm.ResetToDefaults();
            CampaignProgress.SelectedChapter = 1;

            SceneManager.LoadScene("MHoi1");
            float w = 0f;
            while (SceneManager.GetActiveScene().name != "MHoi1" && w < 4f) { await Task.Delay(100); w += 0.1f; }
            await Task.Delay(400);

            var mgr = Object.FindAnyObjectByType<StageSelectManager>();
            if (mgr == null) return "ERR: StageSelectManager missing";

            var btns = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int CountVisibleStages()
            {
                int vis = 0;
                var all = Resources.FindObjectsOfTypeAll<Button>();
                // Count via StarGrp parents inside active scene
                foreach (var b in mgr.GetComponentsInChildren<Button>(true)) { }
                var rootObjs = SceneManager.GetActiveScene().GetRootGameObjects();
                foreach (var r in rootObjs)
                {
                    foreach (var t in r.GetComponentsInChildren<Transform>(true))
                    {
                        if (t.name == "StarGrp" && t.parent != null && t.parent.gameObject.activeSelf) vis++;
                    }
                }
                return vis;
            }

            int v0 = CountVisibleStages();
            if (v0 != 1) issues++;
            sb.AppendLine($"FreshSaveVisibleStages={v0}");
            ScreenCapture.CaptureScreenshot(@"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\mhoi1_stage1_only.png");
            await Task.Delay(200);

            pdm.RecordStageClear(1, 1, 3);
            await Task.Delay(200);
            int v1 = CountVisibleStages();
            if (v1 != 2) issues++;
            sb.AppendLine($"AfterClear1VisibleStages={v1}");

            pdm.RecordStageClear(1, 2, 3);
            pdm.RecordStageClear(1, 3, 2);
            pdm.RecordStageClear(1, 4, 3);
            await Task.Delay(250);
            int v4 = CountVisibleStages();
            if (v4 != 5) issues++;
            sb.AppendLine($"AfterClear4VisibleStages={v4}");
            ScreenCapture.CaptureScreenshot(@"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\mhoi1_stage1_to_5.png");
            await Task.Delay(200);
        }
        finally
        {
            CampaignProgress.SelectedChapter = prevChap;
            Time.timeScale = 1f;
            if (backupJson != null) File.WriteAllText(savePath, backupJson);
            else if (File.Exists(savePath)) File.Delete(savePath);
        }

        sb.AppendLine($"TOTAL_ISSUES={issues}");
        File.WriteAllText(@"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\mhoi1_unlock_verify.txt", sb.ToString());
        return $"OK: VerifyStageUnlockProgression issues={issues}";
    }

    public static async Task<string> VerifyFloatingDamageSize()
    {
        if (!Application.isPlaying) return "ERR: Not in Play Mode";

        string savePath = Path.Combine(Application.persistentDataPath, "player_data.json");
        string backupJson = File.Exists(savePath) ? File.ReadAllText(savePath) : null;
        int prevChap = CampaignProgress.SelectedChapter;
        int prevStage = CampaignProgress.SelectedStage;
        int issues = 0;
        float maxFontSize = 0f;
        string sampleText = "";

        try
        {
            var pdm = PlayerDataManager.EnsureInstance();
            pdm.ResetToDefaults();
            var h1 = pdm.AddOrDuplicateHero("hero_yeuho");
            var h2 = pdm.AddOrDuplicateHero("hero_hoyeu");
            h1.level = 12; h2.level = 12;
            pdm.AssignFormationSlot(0, h1.instanceId);
            pdm.AssignFormationSlot(1, h2.instanceId);

            CampaignProgress.SelectedChapter = 1;
            CampaignProgress.SelectedStage = 1;
            SceneManager.LoadScene("UICombat");
            float w = 0f;
            while (SceneManager.GetActiveScene().name != "UICombat" && w < 4f) { await Task.Delay(100); w += 0.1f; }

            // Poll briefly until FloatingDmg appears during first hit
            for (int tick = 0; tick < 35; tick++)
            {
                await Task.Delay(80);
                var dmgObj = GameObject.Find("FloatingDmg");
                if (dmgObj != null)
                {
                    var tmp = dmgObj.GetComponent<TextMeshProUGUI>();
                    if (tmp != null && tmp.text.Contains("-"))
                    {
                        maxFontSize = tmp.fontSize;
                        sampleText = tmp.text;
                        ScreenCapture.CaptureScreenshot(@"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\combat_big_damage_text.png");
                        await Task.Delay(150);
                        break;
                    }
                }
            }

            if (maxFontSize < 50f) issues++;
        }
        finally
        {
            Time.timeScale = 1f;
            CampaignProgress.SelectedChapter = prevChap;
            CampaignProgress.SelectedStage = prevStage;
            if (backupJson != null) File.WriteAllText(savePath, backupJson);
            else if (File.Exists(savePath)) File.Delete(savePath);
        }

        return $"OK: VerifyFloatingDamageSize font={maxFontSize}, text='{sampleText}', issues={issues}";
    }
}
