using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RunDataGenOnce
{
    public static string RunPart1AndVerify()
    {
        string res = GameDataGenerator.SyncCombatSkills();
        var sb = new System.Text.StringBuilder();
        sb.AppendLine(res);

        var db = UnityEditor.AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/Resources/Data/GameDatabase.asset");
        int issues = 0;
        if (db == null) return "ERR: GameDatabase missing";

        foreach (var h in db.heroes)
        {
            if (h == null || h.normalSkill == null || h.rageSkill == null ||
                string.IsNullOrEmpty(h.normalSkill.skillName) || string.IsNullOrEmpty(h.rageSkill.skillName) ||
                h.maxRage <= 0 || h.rageGainOnAttack <= 0)
            {
                issues++;
            }
            sb.AppendLine($"Hero {h.heroId} ({h.heroName}): rarity={h.rarity}, N={h.normalSkill?.skillName}({h.normalSkill?.targetType}), R={h.rageSkill?.skillName}({h.rageSkill?.targetType}, {h.rageSkill?.effectType})");
        }

        foreach (var m in db.monsters)
        {
            if (m == null || m.normalSkill == null || m.rageSkill == null ||
                string.IsNullOrEmpty(m.normalSkill.skillName) || string.IsNullOrEmpty(m.rageSkill.skillName) ||
                m.maxRage <= 0 || m.rageGainOnAttack <= 0)
            {
                issues++;
            }
            sb.AppendLine($"Monster {m.monsterId} ({m.monsterName}): tier={m.tier}, N={m.normalSkill?.skillName}({m.normalSkill?.targetType}), R={m.rageSkill?.skillName}({m.rageSkill?.targetType}, {m.rageSkill?.effectType})");
        }

        sb.AppendLine($"TOTAL_ISSUES={issues}");
        string outPath = @"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\part1_verify.txt";
        System.IO.File.WriteAllText(outPath, sb.ToString());
        return $"{res} | issues={issues}";
    }

    public static string RunPart2AndVerify()
    {
        string res = GameDataGenerator.SyncPart2Configs();
        var sb = new System.Text.StringBuilder();
        sb.AppendLine(res);

        var db = UnityEditor.AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/Resources/Data/GameDatabase.asset");
        int issues = 0;
        if (db == null) return "ERR: GameDatabase missing";

        if (db.rarityConfig == null || db.rarityConfig.entries == null || db.rarityConfig.entries.Count < 5)
        {
            issues++;
            sb.AppendLine("ERR: rarityConfig missing or incomplete");
        }
        else
        {
            foreach (var r in db.rarityConfig.entries)
            {
                bool hasFrame = r.cardFrameSprite != null && r.itemFrameSprite != null;
                if (!hasFrame) issues++;
                sb.AppendLine($"Rarity {r.rarity}: label={r.label}, maxLv={r.maxLevelCap}, cardFrame={(r.cardFrameSprite != null ? r.cardFrameSprite.name : "NULL")}, itemFrame={(r.itemFrameSprite != null ? r.itemFrameSprite.name : "NULL")}");
            }
        }

        if (db.upgradeConfig == null || db.upgradeConfig.breakthroughTiers.Count < 10 || db.upgradeConfig.starUpTiers.Count < 9)
        {
            issues++;
            sb.AppendLine("ERR: upgradeConfig missing or incomplete");
        }
        else
        {
            db.upgradeConfig.GetLevelUpCost(1, out var lvItem, out var lvCost, out var lvSilver);
            db.upgradeConfig.GetBreakthroughCost(0, out var reqLv, out var btItem, out var btCost, out var btSilver);
            db.upgradeConfig.GetStarUpCost(1, out var fragCost, out var starSilver);
            sb.AppendLine($"Lv1->2: item={lvItem}x{lvCost}, silver={lvSilver}");
            sb.AppendLine($"BT0->1: reqLv={reqLv}, item={btItem}x{btCost}, silver={btSilver}");
            sb.AppendLine($"Star1->2: frag={fragCost}, silver={starSilver}");
        }

        int ssr = 0, sr = 0, rCount = 0;
        foreach (var h in db.heroes)
        {
            if (h.rarity == HeroRarity.SSR) ssr++;
            else if (h.rarity == HeroRarity.SR) sr++;
            else if (h.rarity == HeroRarity.R) rCount++;
        }
        if (ssr != 6 || sr != 2 || rCount != 5) issues++;
        sb.AppendLine($"HeroRaritiesPreserved: SSR={ssr}, SR={sr}, R={rCount}");
        sb.AppendLine($"TOTAL_ISSUES={issues}");

        string outPath = @"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\part2_verify.txt";
        System.IO.File.WriteAllText(outPath, sb.ToString());
        return $"{res} | issues={issues} | SSR={ssr},SR={sr},R={rCount}";
    }

    public static string VerifyBattleSimulation()
    {
        var sb = new System.Text.StringBuilder();
        var db = UnityEditor.AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/Resources/Data/GameDatabase.asset");
        if (db == null) return "ERR: GameDatabase missing";

        int issues = 0;

        // Scenario A: 3-hero team Lv20 vs Stage 1-1
        var pDataA = PlayerData.CreateDefault();
        pDataA.ownedHeroes.Add(new OwnedHeroData { instanceId = "h1", heroId = "hero_yeuho", level = 20, breakthroughTier = 1, starLevel = 2, weaponItemId = "equip_weapon_2" });
        pDataA.ownedHeroes.Add(new OwnedHeroData { instanceId = "h2", heroId = "hero_hoyeu", level = 20, breakthroughTier = 1, starLevel = 2 });
        pDataA.ownedHeroes.Add(new OwnedHeroData { instanceId = "h3", heroId = "hero_thantrung", level = 20, breakthroughTier = 1, starLevel = 2 });
        pDataA.formationSlots = new[] { "h1", "", "", "h2", "h3", "" };

        var outA = BattleSimulation.Simulate(1, 1, pDataA, db, randomSeed: 42);
        bool hasSkillA = outA.actionLog.Exists(e => e.eventType == BattleEventType.SkillCast);
        bool hasRageA = outA.actionLog.Exists(e => e.eventType == BattleEventType.SkillCast && e.isRageSkill);
        if (!outA.playerWon || outA.stars != 3 || !hasSkillA) issues++;
        sb.AppendLine($"ScenarioA (1-1 Win): won={outA.playerWon}, stars={outA.stars}, rounds={outA.roundsPlayed}, events={outA.actionLog.Count}, rageUsed={hasRageA}, exp={outA.expReward}, silver={outA.silverReward}, gold={outA.goldReward}");

        // Scenario B: Full tactical 6-hero team Lv35 vs Stage 1-10 Boss
        var pDataB = PlayerData.CreateDefault();
        string[] heroIds = { "hero_quancu", "hero_ruayeu", "hero_yeuho", "hero_quanma", "hero_bachmuc", "hero_mamecon" };
        pDataB.formationSlots = new string[6];
        for (int i = 0; i < 6; i++)
        {
            string id = $"hb_{i}";
            pDataB.ownedHeroes.Add(new OwnedHeroData { instanceId = id, heroId = heroIds[i], level = 35, breakthroughTier = 3, starLevel = 3 });
            pDataB.formationSlots[i] = id;
        }
        var outB = BattleSimulation.Simulate(1, 10, pDataB, db, randomSeed: 99);
        bool hasEffectB = outB.actionLog.Exists(e => e.hits != null && e.hits.Exists(h => h.appliedEffect != SkillEffectType.None));
        if (outB.initialPlayerUnits.Count != 6 || outB.initialEnemyUnits.Count != 3 || !hasEffectB) issues++;
        sb.AppendLine($"ScenarioB (1-10 Boss): won={outB.playerWon}, stars={outB.stars}, rounds={outB.roundsPlayed}, effectsTriggered={hasEffectB}, enemies={outB.initialEnemyUnits.Count}");

        // Scenario C: Under-leveled 1 Lv1 hero vs Chapter 15 Stage 10 Boss (Defeat check)
        var pDataC = PlayerData.CreateDefault();
        pDataC.ownedHeroes.Add(new OwnedHeroData { instanceId = "hc1", heroId = "hero_conhau", level = 1 });
        pDataC.formationSlots = new[] { "hc1", "", "", "", "", "" };
        var outC = BattleSimulation.Simulate(15, 10, pDataC, db, randomSeed: 7);
        if (outC.playerWon || outC.stars != 0 || outC.silverReward != 0 || outC.goldReward != 0) issues++;
        sb.AppendLine($"ScenarioC (15-10 Loss): won={outC.playerWon}, stars={outC.stars}, rounds={outC.roundsPlayed}, silver={outC.silverReward}, gold={outC.goldReward}");

        // Scenario D: Fallback when formation & ownedHeroes empty
        var pDataD = PlayerData.CreateDefault();
        var outD = BattleSimulation.Simulate(1, 1, pDataD, db, randomSeed: 11);
        if (!outD.usedFallbackStarter || outD.initialPlayerUnits.Count == 0 || outD.initialEnemyUnits.Count == 0) issues++;
        sb.AppendLine($"ScenarioD (Fallback): fallback={outD.usedFallbackStarter}, pCount={outD.initialPlayerUnits.Count}, eCount={outD.initialEnemyUnits.Count}, won={outD.playerWon}");

        sb.AppendLine($"TOTAL_ISSUES={issues}");
        string outPath = @"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\battle_verify.txt";
        System.IO.File.WriteAllText(outPath, sb.ToString());
        return $"OK: BattleVerify issues={issues}";
    }

    public static string VerifyPart2PlayerUpgradeAndSaveRestore()
    {
        string savePath = System.IO.Path.Combine(Application.persistentDataPath, "player_data.json");
        string backupJson = System.IO.File.Exists(savePath) ? System.IO.File.ReadAllText(savePath) : null;

        int issues = 0;
        var sb = new System.Text.StringBuilder();

        try
        {
            var pdm = PlayerDataManager.EnsureInstance();
            pdm.ResetToDefaults();
            var h = pdm.AddOrDuplicateHero("hero_yeuho");
            int pillsBefore = pdm.GetItemCount("item_exp_pill");
            long silverBefore = pdm.Data.silver;

            if (!pdm.GetNextLevelUpCost(h.instanceId, out var lvItem, out var lvItemCost, out var lvSilverCost, out var maxLv))
            {
                issues++;
            }
            bool lvOk = pdm.LevelUpHero(h.instanceId);
            if (!lvOk || h.level != 2 || pdm.GetItemCount(lvItem) != pillsBefore - lvItemCost || pdm.Data.silver != silverBefore - lvSilverCost)
            {
                issues++;
            }
            sb.AppendLine($"LvUp1->2: ok={lvOk}, lv={h.level}, maxLv={maxLv}, pills={pillsBefore}->{pdm.GetItemCount(lvItem)}, silver={silverBefore}->{pdm.Data.silver}");

            // Breakthrough should fail at Lv2 (requires Lv10)
            bool btTooLow = pdm.BreakthroughHero(h.instanceId);
            if (btTooLow) issues++;
            sb.AppendLine($"BT_AtLv2_Blocked={!btTooLow}");

            // Insufficient silver should block LevelUp without consuming pills
            pdm.Data.silver = 10;
            int pillsCheck = pdm.GetItemCount("item_exp_pill");
            bool lvNoSilver = pdm.LevelUpHero(h.instanceId);
            if (lvNoSilver || pdm.GetItemCount("item_exp_pill") != pillsCheck) issues++;
            sb.AppendLine($"NoSilver_Blocked={!lvNoSilver}, pillsIntact={pdm.GetItemCount("item_exp_pill") == pillsCheck}");

            // Breakthrough succeeds at Lv10 with enough stones & silver
            h.level = 10;
            pdm.Data.silver = 10000;
            int stonesBefore = pdm.GetItemCount("item_break_stone");
            pdm.GetNextBreakthroughCost(h.instanceId, out var reqLv, out var btItem, out var btCost, out var btSilver);
            bool btOk = pdm.BreakthroughHero(h.instanceId);
            if (!btOk || h.breakthroughTier != 1 || pdm.GetItemCount(btItem) != stonesBefore - btCost || pdm.Data.silver != 10000 - btSilver)
            {
                issues++;
            }
            sb.AppendLine($"BT0->1_AtLv10: ok={btOk}, tier={h.breakthroughTier}, reqLv={reqLv}, stones={stonesBefore}->{pdm.GetItemCount(btItem)}, silver={pdm.Data.silver}");
        }
        finally
        {
            if (backupJson != null)
            {
                System.IO.File.WriteAllText(savePath, backupJson);
            }
            else if (System.IO.File.Exists(savePath))
            {
                System.IO.File.Delete(savePath);
            }
            if (PlayerDataManager.Instance != null)
            {
                UnityEngine.Object.DestroyImmediate(PlayerDataManager.Instance.gameObject);
            }
        }

        sb.AppendLine($"TOTAL_ISSUES={issues}");
        string outPath = @"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\part2_upgrade_verify.txt";
        System.IO.File.WriteAllText(outPath, sb.ToString());
        return $"OK: UpgradeVerify issues={issues}";
    }

    public static string RunPart3AndVerify()
    {
        string res = GameDataGenerator.SyncPart3Items();
        var db = UnityEditor.AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/Resources/Data/GameDatabase.asset");
        if (db == null) return "ERR: GameDatabase missing";

        int issues = 0;
        int frags = 0, chests = 0;
        var sb = new System.Text.StringBuilder();
        sb.AppendLine(res);

        foreach (var it in db.items)
        {
            if (it == null) { issues++; continue; }
            if (it.category == ItemCategory.Fragment)
            {
                frags++;
                if (string.IsNullOrEmpty(it.targetHeroId) || it.icon == null || it.requiredFragments <= 0) issues++;
                sb.AppendLine($"Frag {it.itemId}: target={it.targetHeroId}, rarity={it.rarity}, req={it.requiredFragments}, icon={(it.icon != null ? it.icon.name : "NULL")}");
            }
            else if (it.isChest)
            {
                chests++;
                if (it.chestRewards == null || it.chestRewards.Count == 0 || it.icon == null) issues++;
                sb.AppendLine($"Chest {it.itemId}: name={it.itemName}, rewards={it.chestRewards.Count}, silver={it.silverGrant}, gold={it.goldGrant}");
            }
        }

        int ssr = 0, sr = 0, rCount = 0;
        foreach (var h in db.heroes)
        {
            if (h.rarity == HeroRarity.SSR) ssr++;
            else if (h.rarity == HeroRarity.SR) sr++;
            else if (h.rarity == HeroRarity.R) rCount++;
        }
        if (frags != 13 || chests != 3 || db.items.Count < 34 || ssr != 6 || sr != 2 || rCount != 5) issues++;
        sb.AppendLine($"Counts: frags={frags}, chests={chests}, totalItems={db.items.Count}, SSR={ssr}, SR={sr}, R={rCount}");
        sb.AppendLine($"TOTAL_ISSUES={issues}");

        System.IO.File.WriteAllText(@"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\part3_assets_verify.txt", sb.ToString());
        return $"{res} | issues={issues} | SSR={ssr},SR={sr},R={rCount}";
    }

    public static string RunCampaignRewardsSync()
    {
        string res = GameDataGenerator.SyncCampaignRewardsSafe();
        var db = UnityEditor.AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/Resources/Data/GameDatabase.asset");
        if (db == null) return "ERR: GameDatabase missing";

        int ssr = 0, sr = 0, rCount = 0;
        foreach (var h in db.heroes)
        {
            if (h.rarity == HeroRarity.SSR) ssr++;
            else if (h.rarity == HeroRarity.SR) sr++;
            else if (h.rarity == HeroRarity.R) rCount++;
        }
        var st1 = db.GetStage(1, 1);
        return $"{res} | st1(stam={st1?.staminaCost}, exp={st1?.playerExpReward}, silver={st1?.silverReward}, gold={st1?.firstClearGold}, drops={st1?.dropRewards?.Count}) | SSR={ssr},SR={sr},R={rCount}";
    }

    public static string InspectSpriteFeet()
    {
        var db = UnityEditor.AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/Resources/Data/GameDatabase.asset");
        var sb = new System.Text.StringBuilder();
        foreach (var h in db.heroes)
        {
            var sp = h.portraitSprite;
            if (sp != null) sb.AppendLine($"{h.heroId}: rect={sp.rect.size}, texRect={sp.textureRect}, offset={sp.textureRectOffset}, pivot={sp.pivot}");
        }
        foreach (var m in db.monsters)
        {
            var sp = m.sprite;
            if (sp != null) sb.AppendLine($"{m.monsterId}: rect={sp.rect.size}, texRect={sp.textureRect}, offset={sp.textureRectOffset}, pivot={sp.pivot}");
        }
        return sb.ToString();
    }
}
