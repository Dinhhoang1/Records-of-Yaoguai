using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class VerifyStarAndSummonFragments
{
    private const string OutDir = @"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch";

    private static async Task CapturePng(string filename)
    {
        string path = Path.Combine(OutDir, filename);
        if (File.Exists(path)) File.Delete(path);
        await Task.Delay(250);
        ScreenCapture.CaptureScreenshot(path);
        for (int i = 0; i < 30; i++)
        {
            await Task.Delay(100);
            if (File.Exists(path) && new FileInfo(path).Length > 1000) break;
        }
    }

    private static int CountLitStars(GameObject cardGo)
    {
        if (cardGo == null) return -1;
        var row = cardGo.transform.Find("CardStarRow");
        if (row == null || !row.gameObject.activeSelf) return 0;
        int lit = 0;
        for (int i = 0; i < row.childCount; i++)
        {
            var img = row.GetChild(i).GetComponent<Image>();
            if (img != null && img.enabled && img.color.r > 0.5f) lit++;
        }
        return lit;
    }

    public static async Task<string> Go()
    {
        if (!Application.isPlaying) return "ERR: Must be running in Play Mode";

        string savePath = Path.Combine(Application.persistentDataPath, "player_data.json");
        bool hadSave = File.Exists(savePath);
        string backupJson = hadSave ? File.ReadAllText(savePath) : null;

        bool hasHighest = PlayerPrefs.HasKey("CAMPAIGN_HIGHEST_UNLOCKED_CHAPTER");
        int origHighest = PlayerPrefs.GetInt("CAMPAIGN_HIGHEST_UNLOCKED_CHAPTER", 1);
        bool hasPending = PlayerPrefs.HasKey("CAMPAIGN_PENDING_UNLOCK_FROM");
        int origPending = PlayerPrefs.GetInt("CAMPAIGN_PENDING_UNLOCK_FROM", -1);

        var sb = new StringBuilder();
        try
        {
            if (SceneManager.GetActiveScene().name != "dogiamscreen")
            {
                SceneManager.LoadScene("dogiamscreen");
                await Task.Delay(600);
            }

            var pdm = PlayerDataManager.EnsureInstance();
            var db = GameDatabase.Instance;
            if (pdm == null || db == null) return "ERR: Missing PlayerDataManager or GameDatabase";

            // Own every hero starting at 0 stars, activated codex so status pills show star progress cleanly
            pdm.Data.ownedHeroes.Clear();
            pdm.Data.claimedCodexHeroIds.Clear();
            string secondHeroId = null;
            foreach (var h in db.heroes)
            {
                if (h == null || string.IsNullOrEmpty(h.heroId)) continue;
                pdm.Data.ownedHeroes.Add(new OwnedHeroData
                {
                    instanceId = Guid.NewGuid().ToString("N"),
                    heroId = h.heroId,
                    level = 10,
                    breakthroughTier = 0,
                    starLevel = 0
                });
                pdm.Data.claimedCodexHeroIds.Add(h.heroId);
                if (h.heroId != "hero_yeuho" && secondHeroId == null && h.rarity == HeroRarity.SSR)
                {
                    secondHeroId = h.heroId;
                }
            }
            pdm.Data.gold = 50000;
            pdm.Data.silver = 500000;
            pdm.Data.inventory.RemoveAll(x => x.itemId == "item_summon_scroll");

            // Check star-up costs table 1..5 + cap
            var costs = new List<string>();
            for (int s = 0; s <= 5; s++)
            {
                bool ok = db.upgradeConfig.GetStarUpCost(s, out int fc, out long sc);
                costs.Add(ok ? $"{s}->{s+1}:{fc}" : $"{s}:CAP");
            }
            sb.AppendLine($"STAR_COSTS: {string.Join(", ", costs)}");

            // Give hero_yeuho enough fragments to go 0 -> 1 -> 2 (30 + 90 = 120)
            // Give second SSR hero enough fragments to go 0 -> 5 (30 + 90 + 150 + 210 + 270 = 750)
            pdm.AddItem("frag_yeuho", 150, notify: false);
            var secondFrag = db.GetFragmentForHero(secondHeroId);
            if (secondFrag != null) pdm.AddItem(secondFrag.itemId, 750, notify: false);
            pdm.Save();

            var yeuHoOwned = pdm.GetOwnedHeroByHeroId("hero_yeuho");
            var secondOwned = pdm.GetOwnedHeroByHeroId(secondHeroId);

            // Upgrade second hero to 5 stars, plus Con Hau (R) to 3 stars and Bach Muc Quy (SR) to 4 stars for visual verification
            for (int step = 0; step < 5; step++)
            {
                bool upOk = pdm.StarUpHeroWithFragments(secondOwned.instanceId);
                if (!upOk) return $"ERR: Failed upgrading {secondHeroId} at step {step}";
            }
            bool extraUp = pdm.StarUpHeroWithFragments(secondOwned.instanceId);
            sb.AppendLine($"STAR_CAP_CHECK: {secondHeroId} star={secondOwned.starLevel}, extraAfter5={extraUp}");

            var rHero = pdm.GetOwnedHeroByHeroId("hero_conhau");
            if (rHero != null) rHero.starLevel = 3;
            var srHero = pdm.GetOwnedHeroByHeroId("hero_bachmucquy");
            if (srHero != null) srHero.starLevel = 4;

            // Open dogiamscreen UI and upgrade hero_yeuho via detail popup button (0 -> 1 -> 2)
            var doGiamUi = UnityEngine.Object.FindFirstObjectByType<DoGiamUI>();
            if (doGiamUi == null) return "ERR: DoGiamUI not found";
            doGiamUi.Refresh();
            await Task.Delay(350);

            var yeuHoCard = GameObject.Find("DoGiam_hero_yeuho");
            yeuHoCard.GetComponent<Button>().onClick.Invoke();
            await Task.Delay(300);
            var popup = GameObject.Find("DoGiamDetailPopup");
            var starUpBtn = popup.transform.Find("PopupBox/StarUpBtn").GetComponent<Button>();

            // Click 1: 0 -> 1 Sao (costs 30 frags)
            starUpBtn.onClick.Invoke();
            await Task.Delay(250);
            int starAfter1 = yeuHoOwned.starLevel;
            int fragAfter1 = pdm.GetItemCount("frag_yeuho");

            // Click 2: 1 -> 2 Sao (costs 90 frags)
            starUpBtn.onClick.Invoke();
            await Task.Delay(250);
            int starAfter2 = yeuHoOwned.starLevel;
            int fragAfter2 = pdm.GetItemCount("frag_yeuho");

            sb.AppendLine($"DOGIAM_UPGRADE: yeuHo star 0->{starAfter1}->{starAfter2}, frag 150->{fragAfter1}->{fragAfter2}");
            await CapturePng("dogiam_detail_after2star.png");

            // Close detail popup & capture dogiam grid showing lit gold stars (2 on yeuHo, 5 on secondHero, 0 on others)
            popup.SetActive(false);
            await Task.Delay(300);
            int dogiamLitYeuHo = CountLitStars(GameObject.Find("DoGiam_hero_yeuho"));
            int dogiamLitSecond = CountLitStars(GameObject.Find($"DoGiam_{secondHeroId}"));
            await CapturePng("dogiam_stars_grid.png");
            sb.AppendLine($"DOGIAM_CARD_STARS: yeuHo={dogiamLitYeuHo}, {secondHeroId}={dogiamLitSecond}");

            // Check heroscreen!
            SceneManager.LoadScene("heroscreen");
            await Task.Delay(700);
            var heroUi = UnityEngine.Object.FindFirstObjectByType<HeroScreenUI>();
            if (heroUi == null) return "ERR: HeroScreenUI not found";
            int heroLitYeuHo = CountLitStars(GameObject.Find("Owned_hero_yeuho"));
            int heroLitSecond = CountLitStars(GameObject.Find($"Owned_{secondHeroId}"));
            await CapturePng("heroscreen_stars_grid.png");
            sb.AppendLine($"HEROSCREEN_CARD_STARS: yeuHo={heroLitYeuHo}, {secondHeroId}={heroLitSecond}");

            // Combat Skill Scaling check (0 -> 2 -> 5 stars)
            var yeuHoSo = db.GetHero("hero_yeuho");
            var createUnitMi = typeof(BattleSimulation).GetMethod("CreateHeroUnit", BindingFlags.NonPublic | BindingFlags.Static);
            var u0 = (BattleUnitState)createUnitMi.Invoke(null, new object[] { new OwnedHeroData { instanceId = "t0", heroId = "hero_yeuho", level = 10, starLevel = 0 }, 0, db });
            var u2 = (BattleUnitState)createUnitMi.Invoke(null, new object[] { new OwnedHeroData { instanceId = "t2", heroId = "hero_yeuho", level = 10, starLevel = 2 }, 0, db });
            var u5 = (BattleUnitState)createUnitMi.Invoke(null, new object[] { new OwnedHeroData { instanceId = "t5", heroId = "hero_yeuho", level = 10, starLevel = 5 }, 0, db });
            sb.AppendLine($"COMBAT_SCALE: star0(SkillLv{HeroDataSO.GetSkillLevel(0)})={u0.rageSkill.damageMultiplier:F3}, star2(SkillLv{HeroDataSO.GetSkillLevel(2)})={u2.rageSkill.damageMultiplier:F3}, star5(SkillLv{HeroDataSO.GetSkillLevel(5)})={u5.rageSkill.damageMultiplier:F3}");

            // Duplicate Summon = 30 fragments across ALL rarities
            int rDup = PlayerDataManager.GetDuplicateFragmentAmount(HeroRarity.R);
            int srDup = PlayerDataManager.GetDuplicateFragmentAmount(HeroRarity.SR);
            int ssrDup = PlayerDataManager.GetDuplicateFragmentAmount(HeroRarity.SSR);
            int urDup = PlayerDataManager.GetDuplicateFragmentAmount(HeroRarity.UR);
            sb.AppendLine($"DUP_AMOUNTS: R={rDup}, SR={srDup}, SSR={ssrDup}, UR={urDup}");

            int fragsBeforeSum = 0;
            foreach (var it in pdm.Data.inventory)
                if (it != null && it.itemId != null && it.itemId.StartsWith("frag_")) fragsBeforeSum += it.quantity;

            SceneManager.LoadScene("sumscreen");
            await Task.Delay(700);
            var sumUi = UnityEngine.Object.FindFirstObjectByType<SummonSceneUI>();
            sumUi.PerformSummon(10);
            await Task.Delay(450);
            await CapturePng("summon_dup_30frags.png");

            int fragsAfterSum = 0;
            foreach (var it in pdm.Data.inventory)
                if (it != null && it.itemId != null && it.itemId.StartsWith("frag_")) fragsAfterSum += it.quantity;

            var cardBadges = new List<string>();
            foreach (var tmp in UnityEngine.Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (tmp.text != null && tmp.text.Contains("Mảnh"))
                    cardBadges.Add(tmp.text.Trim());
            }
            sb.AppendLine($"SUMMON_10X_DUP: fragDelta=+{fragsAfterSum - fragsBeforeSum}, badgeCount={cardBadges.Count}, badgesSample={string.Join(", ", cardBadges.GetRange(0, Mathf.Min(5, cardBadges.Count)))}");
        }
        finally
        {
            if (hadSave) File.WriteAllText(savePath, backupJson);
            else if (File.Exists(savePath)) File.Delete(savePath);

            if (hasHighest) PlayerPrefs.SetInt("CAMPAIGN_HIGHEST_UNLOCKED_CHAPTER", origHighest);
            else PlayerPrefs.DeleteKey("CAMPAIGN_HIGHEST_UNLOCKED_CHAPTER");
            if (hasPending) PlayerPrefs.SetInt("CAMPAIGN_PENDING_UNLOCK_FROM", origPending);
            else PlayerPrefs.DeleteKey("CAMPAIGN_PENDING_UNLOCK_FROM");
            PlayerPrefs.Save();

            var pdmRestore = PlayerDataManager.EnsureInstance();
            pdmRestore?.Load();
        }

        string report = sb.ToString();
        File.WriteAllText(Path.Combine(OutDir, "star_summon_verify.txt"), report);
        return report;
    }
}
