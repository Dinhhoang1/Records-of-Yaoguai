using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Persistent singleton managing player profile, currencies, EXP leveling,
/// stamina/activity regeneration, and JSON save/load in persistentDataPath.
/// </summary>
public class PlayerDataManager : MonoBehaviour
{
    private const string SaveFileName = "player_data.json";
    private const int StaminaRegenIntervalSeconds = 300;  // +1 Thể lực / 5 phút
    private const int ActivityRegenIntervalSeconds = 360; // +1 Hoạt lực / 6 phút

    public static PlayerDataManager Instance { get; private set; }

    public static event Action OnDataChanged;
    public static event Action<PlayerLevelUpInfo> OnPlayerLeveledUp;

    public struct PlayerLevelUpInfo
    {
        public int oldLevel;
        public int newLevel;
        public int staminaBefore;
        public int staminaAfter;
        public int activityBefore;
        public int activityAfter;
    }

    [SerializeField] private PlayerData playerData;
    private float regenCheckTimer;

    public PlayerData Data
    {
        get
        {
            if (playerData == null)
            {
                Load();
            }
            return playerData;
        }
    }

    private static string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoBootstrap()
    {
        EnsureInstance();
    }

    public static PlayerDataManager EnsureInstance()
    {
        if (Instance != null)
        {
            return Instance;
        }

        var go = new GameObject("PlayerDataManager");
        Instance = go.AddComponent<PlayerDataManager>();
        DontDestroyOnLoad(go);
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        Load();
    }

    private void Update()
    {
        regenCheckTimer += Time.unscaledDeltaTime;
        if (regenCheckTimer >= 5f)
        {
            regenCheckTimer = 0f;
            if (ProcessTimeRegeneration())
            {
                Save();
                NotifyChanged();
            }
        }
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            Save();
        }
        else if (ProcessTimeRegeneration())
        {
            Save();
            NotifyChanged();
        }
    }

    private void OnApplicationQuit()
    {
        Save();
    }

    public void Load()
    {
        string path = SavePath;
        if (File.Exists(path))
        {
            try
            {
                string json = File.ReadAllText(path);
                playerData = JsonUtility.FromJson<PlayerData>(json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[PlayerDataManager] Failed to load save file, resetting defaults: {ex.Message}");
                playerData = null;
            }
        }

        if (playerData == null || playerData.level <= 0)
        {
            playerData = PlayerData.CreateDefault();
            Save();
        }
        else
        {
            SanitizeLoadedData();
            if (ProcessTimeRegeneration())
            {
                Save();
            }
        }
    }

    private void SanitizeLoadedData()
    {
        if (string.IsNullOrWhiteSpace(playerData.playerName))
        {
            playerData.playerName = "Yêu Sư";
        }
        playerData.level = Mathf.Max(1, playerData.level);
        playerData.maxStamina = Mathf.Max(1, playerData.maxStamina);
        playerData.stamina = Mathf.Max(0, playerData.stamina);
        playerData.maxActivity = Mathf.Max(1, playerData.maxActivity);
        playerData.activity = Mathf.Max(0, playerData.activity);
        playerData.silver = Math.Max(0L, playerData.silver);
        playerData.gold = Math.Max(0L, playerData.gold);
        playerData.combatPower = Math.Max(0L, playerData.combatPower);

        long nowTicks = DateTime.UtcNow.Ticks;
        if (playerData.lastStaminaRegenUtcTicks <= 0)
        {
            playerData.lastStaminaRegenUtcTicks = nowTicks;
        }
        if (playerData.lastActivityRegenUtcTicks <= 0)
        {
            playerData.lastActivityRegenUtcTicks = nowTicks;
        }

        if (playerData.ownedHeroes == null)
        {
            playerData.ownedHeroes = new System.Collections.Generic.List<OwnedHeroData>();
        }
        if (playerData.claimedCodexHeroIds == null)
        {
            playerData.claimedCodexHeroIds = new System.Collections.Generic.List<string>();
        }
        if (playerData.formationSlots == null || playerData.formationSlots.Length != 6)
        {
            var fixedSlots = new string[6];
            if (playerData.formationSlots != null)
            {
                Array.Copy(playerData.formationSlots, fixedSlots, Mathf.Min(6, playerData.formationSlots.Length));
            }
            playerData.formationSlots = fixedSlots;
        }

        // Clear formation slots referencing missing heroes
        for (int i = 0; i < 6; i++)
        {
            string instId = playerData.formationSlots[i];
            if (!string.IsNullOrEmpty(instId) && !HasOwnedInstance(playerData, instId))
            {
                playerData.formationSlots[i] = string.Empty;
            }
        }
        if (playerData.inventory == null)
        {
            playerData.inventory = new System.Collections.Generic.List<InventoryItemData>();
        }
        if (playerData.shopPurchases == null)
        {
            playerData.shopPurchases = new System.Collections.Generic.List<ShopPurchaseRecord>();
        }
        if (playerData.campaignChapters == null || playerData.campaignChapters.Count == 0)
        {
            playerData.campaignChapters = new System.Collections.Generic.List<ChapterProgressData>
            {
                new ChapterProgressData { chapterNumber = 1, unlocked = true }
            };
        }
    }

    private bool ProcessTimeRegeneration()
    {
        if (playerData == null)
        {
            return false;
        }

        bool changed = false;
        long nowTicks = DateTime.UtcNow.Ticks;

        changed |= RegenerateResource(
            ref playerData.stamina,
            playerData.maxStamina,
            ref playerData.lastStaminaRegenUtcTicks,
            StaminaRegenIntervalSeconds,
            nowTicks);

        changed |= RegenerateResource(
            ref playerData.activity,
            playerData.maxActivity,
            ref playerData.lastActivityRegenUtcTicks,
            ActivityRegenIntervalSeconds,
            nowTicks);

        return changed;
    }

    private static bool RegenerateResource(ref int current, int max, ref long lastUtcTicks, int intervalSeconds, long nowTicks)
    {
        if (current >= max)
        {
            lastUtcTicks = nowTicks;
            return false;
        }

        double elapsedSec = new TimeSpan(Math.Max(0L, nowTicks - lastUtcTicks)).TotalSeconds;
        int gained = (int)(elapsedSec / intervalSeconds);
        if (gained <= 0)
        {
            return false;
        }

        int prev = current;
        current = Mathf.Min(max, current + gained);
        if (current >= max)
        {
            lastUtcTicks = nowTicks;
        }
        else
        {
            lastUtcTicks += TimeSpan.FromSeconds((double)gained * intervalSeconds).Ticks;
        }

        return current != prev;
    }

    public void Save()
    {
        if (playerData == null)
        {
            return;
        }

        try
        {
            string dir = Path.GetDirectoryName(SavePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            string json = JsonUtility.ToJson(playerData, true);
            File.WriteAllText(SavePath, json);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[PlayerDataManager] Failed to save player data: {ex.Message}");
        }
    }

    public float GetExpNormalized()
    {
        long required = Math.Max(1L, PlayerData.GetExpRequiredForLevel(Data.level));
        return Mathf.Clamp01((float)Data.currentExp / required);
    }

    public void SetPlayerName(string newName)
    {
        if (string.IsNullOrWhiteSpace(newName))
        {
            return;
        }

        Data.playerName = newName.Trim();
        Save();
        NotifyChanged();
    }

    public bool CompleteStarterSetup(string chosenName)
    {
        string trimmed = string.IsNullOrWhiteSpace(chosenName) ? string.Empty : chosenName.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return false;
        }

        Data.playerName = trimmed;
        if (!Data.hasCompletedStarterSetup)
        {
            Data.hasCompletedStarterSetup = true;
            AddItem("item_summon_ticket", 10, notify: false);
        }

        Save();
        NotifyChanged();
        return true;
    }

    public void AddExp(long amount)
    {
        if (amount <= 0)
        {
            return;
        }

        int oldLevel = Data.level;
        int staminaBefore = Data.stamina;
        int activityBefore = Data.activity;

        Data.currentExp += amount;
        bool leveledUp = false;

        while (Data.currentExp >= PlayerData.GetExpRequiredForLevel(Data.level))
        {
            Data.currentExp -= PlayerData.GetExpRequiredForLevel(Data.level);
            Data.level++;
            Data.stamina = Mathf.Max(Data.stamina, Data.maxStamina);
            Data.activity = Mathf.Max(Data.activity, Data.maxActivity);
            leveledUp = true;
        }

        if (leveledUp)
        {
            Data.lastStaminaRegenUtcTicks = DateTime.UtcNow.Ticks;
            Data.lastActivityRegenUtcTicks = DateTime.UtcNow.Ticks;
        }

        Save();
        NotifyChanged();

        if (leveledUp)
        {
            OnPlayerLeveledUp?.Invoke(new PlayerLevelUpInfo
            {
                oldLevel = oldLevel,
                newLevel = Data.level,
                staminaBefore = staminaBefore,
                staminaAfter = Data.stamina,
                activityBefore = activityBefore,
                activityAfter = Data.activity
            });
        }
    }

    public void SetCombatPower(long power)
    {
        Data.combatPower = Math.Max(0L, power);
        Save();
        NotifyChanged();
    }

    public void AddSilver(long amount)
    {
        if (amount <= 0)
        {
            return;
        }

        Data.silver += amount;
        Save();
        NotifyChanged();
    }

    public bool SpendSilver(long amount)
    {
        if (amount <= 0)
        {
            return true;
        }

        if (Data.silver < amount)
        {
            return false;
        }

        Data.silver -= amount;
        Save();
        NotifyChanged();
        return true;
    }

    public void AddGold(long amount)
    {
        if (amount <= 0)
        {
            return;
        }

        Data.gold += amount;
        Save();
        NotifyChanged();
    }

    public bool SpendGold(long amount)
    {
        if (amount <= 0)
        {
            return true;
        }

        if (Data.gold < amount)
        {
            return false;
        }

        Data.gold -= amount;
        Save();
        NotifyChanged();
        return true;
    }

    public bool TrySpendStamina(int amount)
    {
        if (amount <= 0)
        {
            return true;
        }

        ProcessTimeRegeneration();
        if (Data.stamina < amount)
        {
            return false;
        }

        bool wasFull = Data.stamina >= Data.maxStamina;
        Data.stamina -= amount;
        if (wasFull && Data.stamina < Data.maxStamina)
        {
            Data.lastStaminaRegenUtcTicks = DateTime.UtcNow.Ticks;
        }

        Save();
        NotifyChanged();
        return true;
    }

    public void AddStamina(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        Data.stamina += amount;
        Save();
        NotifyChanged();
    }

    public bool TrySpendActivity(int amount)
    {
        if (amount <= 0)
        {
            return true;
        }

        ProcessTimeRegeneration();
        if (Data.activity < amount)
        {
            return false;
        }

        bool wasFull = Data.activity >= Data.maxActivity;
        Data.activity -= amount;
        if (wasFull && Data.activity < Data.maxActivity)
        {
            Data.lastActivityRegenUtcTicks = DateTime.UtcNow.Ticks;
        }

        Save();
        NotifyChanged();
        return true;
    }

    public void ResetToDefaults()
    {
        playerData = PlayerData.CreateDefault();
        CampaignProgress.ResetProgress();
        Save();
        NotifyChanged();
    }

    // === HERO ROSTER & FORMATION ===

    public OwnedHeroData GetOwnedHero(string instanceId)
    {
        if (string.IsNullOrEmpty(instanceId))
        {
            return null;
        }

        for (int i = 0; i < Data.ownedHeroes.Count; i++)
        {
            if (Data.ownedHeroes[i] != null && Data.ownedHeroes[i].instanceId == instanceId)
            {
                return Data.ownedHeroes[i];
            }
        }
        return null;
    }

    public OwnedHeroData GetOwnedHeroByHeroId(string heroId)
    {
        if (string.IsNullOrEmpty(heroId))
        {
            return null;
        }

        for (int i = 0; i < Data.ownedHeroes.Count; i++)
        {
            if (Data.ownedHeroes[i] != null && Data.ownedHeroes[i].heroId == heroId)
            {
                return Data.ownedHeroes[i];
            }
        }
        return null;
    }

    public OwnedHeroData AddOrDuplicateHero(string heroId, int duplicateStarGain = 1)
    {
        if (string.IsNullOrEmpty(heroId))
        {
            return null;
        }

        var existing = GetOwnedHeroByHeroId(heroId);
        if (existing != null)
        {
            existing.starLevel = Mathf.Min(5, existing.starLevel + Mathf.Max(1, duplicateStarGain));
            RecalculateCombatPower(false);
            Save();
            NotifyChanged();
            return existing;
        }

        var hero = new OwnedHeroData
        {
            instanceId = Guid.NewGuid().ToString("N"),
            heroId = heroId,
            level = 1,
            breakthroughTier = 0,
            starLevel = 0
        };
        Data.ownedHeroes.Add(hero);
        Save();
        NotifyChanged();
        return hero;
    }

    public bool IsWaitingForBreakthrough(string instanceId, out int requiredLevel)
    {
        requiredLevel = 0;
        var hero = GetOwnedHero(instanceId);
        if (hero == null) return false;
        if (!GetNextBreakthroughCost(instanceId, out requiredLevel, out _, out _, out _))
        {
            return false;
        }
        return hero.level >= requiredLevel;
    }

    public bool GetNextLevelUpCost(string instanceId, out string itemId, out int itemCost, out long silverCost, out int maxLevel)
    {
        itemId = "item_exp_pill";
        itemCost = 0;
        silverCost = 0;
        maxLevel = 100;

        var hero = GetOwnedHero(instanceId);
        if (hero == null)
        {
            return false;
        }

        if (IsWaitingForBreakthrough(instanceId, out _))
        {
            return false;
        }

        var db = GameDatabase.Instance;
        var heroSo = db != null ? db.GetHero(hero.heroId) : null;
        maxLevel = db != null && heroSo != null
            ? db.GetHeroMaxLevel(heroSo.rarity, hero.starLevel)
            : 100 + Mathf.Clamp(hero.starLevel, 0, 5) * 20;
        if (hero.level >= maxLevel)
        {
            return false;
        }

        if (db != null && db.upgradeConfig != null)
        {
            return db.upgradeConfig.GetLevelUpCost(hero.level, out itemId, out itemCost, out silverCost, maxLevel);
        }

        itemCost = 30 + (hero.level - 1) * 15;
        return true;
    }

    public bool LevelUpHero(string instanceId, string expItemId = "item_exp_pill", int expCost = 30)
    {
        var hero = GetOwnedHero(instanceId);
        if (hero == null || IsWaitingForBreakthrough(instanceId, out _))
        {
            return false;
        }

        string requiredItemId = expItemId;
        int scaledCost = expCost + (hero.level - 1) * 15;
        long silverCost = 0;
        int maxLevel = 100 + Mathf.Clamp(hero.starLevel, 0, 5) * 20;

        var db = GameDatabase.Instance;
        if (db != null && db.upgradeConfig != null)
        {
            if (!GetNextLevelUpCost(instanceId, out requiredItemId, out scaledCost, out silverCost, out maxLevel))
            {
                return false;
            }
            if (!string.IsNullOrEmpty(expItemId) && expItemId != "item_exp_pill")
            {
                requiredItemId = expItemId;
            }
        }
        else if (hero.level >= maxLevel)
        {
            return false;
        }

        if (Data.silver < silverCost || GetItemCount(requiredItemId) < scaledCost)
        {
            return false;
        }

        if (!ConsumeItem(requiredItemId, scaledCost, notify: false))
        {
            return false;
        }

        if (silverCost > 0)
        {
            Data.silver -= silverCost;
        }

        hero.level++;
        RecalculateCombatPower(false);
        Save();
        NotifyChanged();
        return true;
    }

    public bool GetNextBreakthroughCost(string instanceId, out int requiredLevel, out string itemId, out int stoneCost, out long silverCost)
    {
        requiredLevel = 1;
        itemId = "item_break_stone";
        stoneCost = 0;
        silverCost = 0;

        var hero = GetOwnedHero(instanceId);
        if (hero == null)
        {
            return false;
        }

        var db = GameDatabase.Instance;
        if (db != null && db.upgradeConfig != null)
        {
            return db.upgradeConfig.GetBreakthroughCost(hero.breakthroughTier, out requiredLevel, out itemId, out stoneCost, out silverCost);
        }

        if (hero.breakthroughTier >= 10)
        {
            return false;
        }

        requiredLevel = (hero.breakthroughTier + 1) * 20;
        stoneCost = 15 * (hero.breakthroughTier + 1);
        return true;
    }

    public bool BreakthroughHero(string instanceId, string stoneItemId = "item_break_stone", int stoneCost = 15)
    {
        var hero = GetOwnedHero(instanceId);
        if (hero == null)
        {
            return false;
        }

        int requiredLevel = 1;
        string requiredItemId = stoneItemId;
        int scaledCost = stoneCost * (hero.breakthroughTier + 1);
        long silverCost = 0;

        var db = GameDatabase.Instance;
        if (db != null && db.upgradeConfig != null)
        {
            if (!GetNextBreakthroughCost(instanceId, out requiredLevel, out requiredItemId, out scaledCost, out silverCost))
            {
                return false;
            }
            if (!string.IsNullOrEmpty(stoneItemId) && stoneItemId != "item_break_stone")
            {
                requiredItemId = stoneItemId;
            }
        }
        else if (hero.breakthroughTier >= 10)
        {
            return false;
        }

        if (hero.level < requiredLevel || Data.silver < silverCost || GetItemCount(requiredItemId) < scaledCost)
        {
            return false;
        }

        if (!ConsumeItem(requiredItemId, scaledCost, notify: false))
        {
            return false;
        }

        if (silverCost > 0)
        {
            Data.silver -= silverCost;
        }

        hero.breakthroughTier++;
        RecalculateCombatPower(false);
        Save();
        NotifyChanged();
        return true;
    }

    public bool AssignFormationSlot(int slotIndex, string heroInstanceId)
    {
        if (slotIndex < 0 || slotIndex >= 6)
        {
            return false;
        }

        if (!string.IsNullOrEmpty(heroInstanceId) && !Data.IsFormationSlotUnlocked(slotIndex))
        {
            return false;
        }

        if (!string.IsNullOrEmpty(heroInstanceId))
        {
            // Prevent same hero instance in multiple slots by clearing previous slot
            for (int i = 0; i < 6; i++)
            {
                if (Data.formationSlots[i] == heroInstanceId)
                {
                    Data.formationSlots[i] = string.Empty;
                }
            }
        }

        Data.formationSlots[slotIndex] = heroInstanceId ?? string.Empty;
        RecalculateCombatPower(false);
        Save();
        NotifyChanged();
        return true;
    }

    public int GetDeployedFormationCount()
    {
        if (Data == null || Data.formationSlots == null)
        {
            return 0;
        }

        int count = 0;
        for (int i = 0; i < Mathf.Min(6, Data.formationSlots.Length); i++)
        {
            if (!Data.IsFormationSlotUnlocked(i))
            {
                continue;
            }
            string instId = Data.formationSlots[i];
            if (!string.IsNullOrEmpty(instId) && GetOwnedHero(instId) != null)
            {
                count++;
            }
        }
        return count;
    }

    public bool HasDeployedHero()
    {
        return GetDeployedFormationCount() > 0;
    }

    private static bool HasOwnedInstance(PlayerData data, string instanceId)
    {
        if (data?.ownedHeroes == null || string.IsNullOrEmpty(instanceId))
        {
            return false;
        }

        for (int i = 0; i < data.ownedHeroes.Count; i++)
        {
            if (data.ownedHeroes[i] != null && data.ownedHeroes[i].instanceId == instanceId)
            {
                return true;
            }
        }
        return false;
    }

    public void RecalculateCombatPower(bool saveAndNotify = true)
    {
        var db = GameDatabase.Instance;
        if (db == null)
        {
            return;
        }

        long total = 0;
        for (int i = 0; i < 6; i++)
        {
            if (!Data.IsFormationSlotUnlocked(i))
            {
                continue;
            }
            string instId = Data.formationSlots[i];
            if (string.IsNullOrEmpty(instId))
            {
                continue;
            }

            var owned = GetOwnedHero(instId);
            if (owned == null)
            {
                continue;
            }

            var heroSo = db.GetHero(owned.heroId);
            if (heroSo != null)
            {
                total += heroSo.CalculateCombatPower(owned.level, owned.breakthroughTier, owned.starLevel);
            }

            total += GetItemEquipPower(db, owned.weaponItemId);
            total += GetItemEquipPower(db, owned.armorItemId);
            total += GetItemEquipPower(db, owned.bootsItemId);
            total += GetItemEquipPower(db, owned.accessoryItemId);
        }

        Data.combatPower = total;
        if (saveAndNotify)
        {
            Save();
            NotifyChanged();
        }
    }

    private static long GetItemEquipPower(GameDatabase db, string itemId)
    {
        var item = db.GetItem(itemId);
        return item != null ? item.GetEquipmentPower() : 0L;
    }

    // === EQUIPMENT & FRAGMENT STAR-UP ===

    public static string GetEquippedItemId(OwnedHeroData hero, EquipmentSlotType slot)
    {
        if (hero == null) return string.Empty;
        return slot switch
        {
            EquipmentSlotType.Weapon => hero.weaponItemId ?? string.Empty,
            EquipmentSlotType.Armor => hero.armorItemId ?? string.Empty,
            EquipmentSlotType.Boots => hero.bootsItemId ?? string.Empty,
            EquipmentSlotType.Accessory => hero.accessoryItemId ?? string.Empty,
            _ => string.Empty
        };
    }

    private static void SetEquippedItemId(OwnedHeroData hero, EquipmentSlotType slot, string itemId)
    {
        if (hero == null) return;
        string val = itemId ?? string.Empty;
        switch (slot)
        {
            case EquipmentSlotType.Weapon: hero.weaponItemId = val; break;
            case EquipmentSlotType.Armor: hero.armorItemId = val; break;
            case EquipmentSlotType.Boots: hero.bootsItemId = val; break;
            case EquipmentSlotType.Accessory: hero.accessoryItemId = val; break;
        }
    }

    public bool EquipItem(string heroInstanceId, string equipItemId)
    {
        var hero = GetOwnedHero(heroInstanceId);
        var db = GameDatabase.Instance;
        var item = db != null ? db.GetItem(equipItemId) : null;
        if (hero == null || item == null || item.category != ItemCategory.Equipment || item.equipSlot == EquipmentSlotType.None)
        {
            return false;
        }

        if (!ConsumeItem(equipItemId, 1, notify: false))
        {
            return false;
        }

        string previousItemId = GetEquippedItemId(hero, item.equipSlot);
        if (!string.IsNullOrEmpty(previousItemId))
        {
            AddItem(previousItemId, 1, notify: false);
        }

        SetEquippedItemId(hero, item.equipSlot, equipItemId);
        RecalculateCombatPower(false);
        Save();
        NotifyChanged();
        return true;
    }

    public bool UnequipItem(string heroInstanceId, EquipmentSlotType slot)
    {
        var hero = GetOwnedHero(heroInstanceId);
        if (hero == null || slot == EquipmentSlotType.None)
        {
            return false;
        }

        string currentItemId = GetEquippedItemId(hero, slot);
        if (string.IsNullOrEmpty(currentItemId))
        {
            return false;
        }

        SetEquippedItemId(hero, slot, string.Empty);
        AddItem(currentItemId, 1, notify: false);
        RecalculateCombatPower(false);
        Save();
        NotifyChanged();
        return true;
    }

    /// <summary>
    /// Chuyển trang bị đang mặc từ tướng source sang tướng target;
    /// nếu tướng target đang mặc món cũ ở ô đó thì trả món cũ về túi đồ.
    /// </summary>
    public bool EquipItemFromHero(string targetHeroInstanceId, string sourceHeroInstanceId, string equipItemId)
    {
        if (string.IsNullOrEmpty(targetHeroInstanceId)
            || string.IsNullOrEmpty(sourceHeroInstanceId)
            || targetHeroInstanceId == sourceHeroInstanceId)
        {
            return false;
        }

        var targetHero = GetOwnedHero(targetHeroInstanceId);
        var sourceHero = GetOwnedHero(sourceHeroInstanceId);
        var db = GameDatabase.Instance;
        var item = db != null ? db.GetItem(equipItemId) : null;
        if (targetHero == null || sourceHero == null || item == null || item.category != ItemCategory.Equipment || item.equipSlot == EquipmentSlotType.None)
        {
            return false;
        }

        string sourceCurrentId = GetEquippedItemId(sourceHero, item.equipSlot);
        if (sourceCurrentId != equipItemId)
        {
            return false;
        }

        SetEquippedItemId(sourceHero, item.equipSlot, string.Empty);

        string previousTargetId = GetEquippedItemId(targetHero, item.equipSlot);
        if (!string.IsNullOrEmpty(previousTargetId))
        {
            AddItem(previousTargetId, 1, notify: false);
        }

        SetEquippedItemId(targetHero, item.equipSlot, equipItemId);
        RecalculateCombatPower(false);
        Save();
        NotifyChanged();
        return true;
    }

    /// <summary>
    /// Trả về danh sách tên các tướng đang mặc món trang bị có mã equipItemId.
    /// </summary>
    public List<string> GetEquippedHeroNames(string equipItemId)
    {
        var names = new List<string>();
        if (string.IsNullOrEmpty(equipItemId) || playerData?.ownedHeroes == null)
        {
            return names;
        }

        var db = GameDatabase.Instance;
        for (int i = 0; i < playerData.ownedHeroes.Count; i++)
        {
            var owned = playerData.ownedHeroes[i];
            if (owned == null) continue;

            if (owned.weaponItemId == equipItemId
                || owned.armorItemId == equipItemId
                || owned.bootsItemId == equipItemId
                || owned.accessoryItemId == equipItemId)
            {
                var heroSo = db != null ? db.GetHero(owned.heroId) : null;
                names.Add(heroSo != null && !string.IsNullOrEmpty(heroSo.heroName) ? heroSo.heroName : owned.heroId);
            }
        }

        return names;
    }

    public OwnedHeroData SynthesizeHeroFromFragment(string fragmentItemId)
    {
        var db = GameDatabase.Instance;
        var frag = db != null ? db.GetItem(fragmentItemId) : null;
        if (frag == null || frag.category != ItemCategory.Fragment || string.IsNullOrEmpty(frag.targetHeroId))
        {
            return null;
        }

        if (GetOwnedHeroByHeroId(frag.targetHeroId) != null)
        {
            return null;
        }

        int required = Mathf.Max(1, frag.requiredFragments);
        if (!ConsumeItem(fragmentItemId, required, notify: false))
        {
            return null;
        }

        var created = new OwnedHeroData
        {
            instanceId = Guid.NewGuid().ToString("N"),
            heroId = frag.targetHeroId,
            level = 1,
            breakthroughTier = 0,
            starLevel = 0
        };
        Data.ownedHeroes.Add(created);
        Save();
        NotifyChanged();
        return created;
    }

    public bool CanStarUpHero(
        string heroInstanceId,
        out int fragCost,
        out long silverCost,
        out int haveFragments,
        out int nextStar)
    {
        fragCost = 0;
        silverCost = 0;
        haveFragments = 0;
        nextStar = 0;

        var hero = GetOwnedHero(heroInstanceId);
        var db = GameDatabase.Instance;
        if (hero == null || db == null)
        {
            return false;
        }

        var frag = db.GetFragmentForHero(hero.heroId);
        if (frag == null || frag.category != ItemCategory.Fragment)
        {
            return false;
        }

        haveFragments = GetItemCount(frag.itemId);
        nextStar = hero.starLevel + 1;

        if (db.upgradeConfig != null)
        {
            if (!db.upgradeConfig.GetStarUpCost(hero.starLevel, out fragCost, out silverCost))
            {
                return false;
            }
        }
        else
        {
            if (hero.starLevel >= 5) return false;
            fragCost = 30 + Mathf.Max(0, hero.starLevel) * 60;
            silverCost = 5000L * (Mathf.Max(0, hero.starLevel) + 1);
        }

        return Data.silver >= silverCost && haveFragments >= fragCost;
    }

    public bool StarUpHeroWithFragments(string heroInstanceId, string fragmentItemId = null)
    {
        var hero = GetOwnedHero(heroInstanceId);
        var db = GameDatabase.Instance;
        if (hero == null || db == null)
        {
            return false;
        }

        ItemDataSO frag = !string.IsNullOrEmpty(fragmentItemId)
            ? db.GetItem(fragmentItemId)
            : db.GetFragmentForHero(hero.heroId);

        if (frag == null || frag.category != ItemCategory.Fragment ||
            !string.Equals(frag.targetHeroId, hero.heroId, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        int fragCost = 30 + Mathf.Max(0, hero.starLevel) * 60;
        long silverCost = 5000L * (Mathf.Max(0, hero.starLevel) + 1);
        if (db.upgradeConfig != null)
        {
            if (!db.upgradeConfig.GetStarUpCost(hero.starLevel, out fragCost, out silverCost))
            {
                return false;
            }
        }
        else if (hero.starLevel >= 5)
        {
            return false;
        }

        if (Data.silver < silverCost || GetItemCount(frag.itemId) < fragCost)
        {
            return false;
        }

        if (!ConsumeItem(frag.itemId, fragCost, notify: false))
        {
            return false;
        }

        if (silverCost > 0)
        {
            Data.silver -= silverCost;
        }

        hero.starLevel++;
        RecalculateCombatPower(false);
        Save();
        NotifyChanged();
        return true;
    }

    public bool UseConsumableItem(string itemId, int count = 1)
    {
        if (count <= 0)
        {
            return false;
        }

        var db = GameDatabase.Instance;
        var item = db != null ? db.GetItem(itemId) : null;
        if (item == null || item.category != ItemCategory.Consumable)
        {
            return false;
        }

        if (!ConsumeItem(itemId, count, notify: false))
        {
            return false;
        }

        if (item.staminaRestore > 0) Data.stamina += item.staminaRestore * count;
        if (item.activityRestore > 0) Data.activity += item.activityRestore * count;
        if (item.silverGrant > 0) Data.silver += item.silverGrant * count;
        if (item.goldGrant > 0) Data.gold += item.goldGrant * count;
        if (item.expGrant > 0) AddExp(item.expGrant * count);

        if (item.isChest && item.chestRewards != null)
        {
            for (int i = 0; i < item.chestRewards.Count; i++)
            {
                var r = item.chestRewards[i];
                if (r != null && !string.IsNullOrEmpty(r.itemId) && r.quantity > 0)
                {
                    AddItem(r.itemId, r.quantity * count, notify: false);
                }
            }
        }

        Save();
        NotifyChanged();
        return true;
    }

    // === SHOP PURCHASES ===

    public int GetShopPurchaseCount(string offerId)
    {
        if (string.IsNullOrEmpty(offerId) || Data.shopPurchases == null)
        {
            return 0;
        }

        for (int i = 0; i < Data.shopPurchases.Count; i++)
        {
            var rec = Data.shopPurchases[i];
            if (rec != null && rec.offerId == offerId)
            {
                return Math.Max(0, rec.count);
            }
        }
        return 0;
    }

    private void IncrementShopPurchaseCount(string offerId, int delta)
    {
        if (string.IsNullOrEmpty(offerId) || delta <= 0)
        {
            return;
        }

        if (Data.shopPurchases == null)
        {
            Data.shopPurchases = new System.Collections.Generic.List<ShopPurchaseRecord>();
        }

        for (int i = 0; i < Data.shopPurchases.Count; i++)
        {
            var rec = Data.shopPurchases[i];
            if (rec != null && rec.offerId == offerId)
            {
                rec.count += delta;
                return;
            }
        }

        Data.shopPurchases.Add(new ShopPurchaseRecord { offerId = offerId, count = delta });
    }

    public bool TryBuyShopOffer(ShopCatalogSO.ShopOfferEntry offer, out long paidPrice, out string failReason)
    {
        paidPrice = 0L;
        failReason = string.Empty;

        if (offer == null || string.IsNullOrEmpty(offer.itemId))
        {
            failReason = "Vật phẩm không hợp lệ.";
            return false;
        }

        int purchasedCount = GetShopPurchaseCount(offer.offerId);
        paidPrice = offer.GetCurrentPrice(purchasedCount);
        int grantQty = Mathf.Max(1, offer.grantQuantity);

        if (paidPrice > 0L)
        {
            if (offer.currency == ShopCurrencyType.Gold)
            {
                if (Data.gold < paidPrice)
                {
                    failReason = $"Không đủ KNB (cần {paidPrice} KNB).";
                    return false;
                }
                Data.gold -= paidPrice;
            }
            else
            {
                if (Data.silver < paidPrice)
                {
                    failReason = $"Không đủ Bạc (cần {PlayerData.FormatCompactNumber(paidPrice)} Bạc).";
                    return false;
                }
                Data.silver -= paidPrice;
            }
        }

        AddItem(offer.itemId, grantQty, notify: false);
        IncrementShopPurchaseCount(offer.offerId, 1);
        Save();
        NotifyChanged();
        return true;
    }

    // === BAG INVENTORY ===

    public int GetItemCount(string itemId)
    {
        if (string.IsNullOrEmpty(itemId))
        {
            return 0;
        }

        for (int i = 0; i < Data.inventory.Count; i++)
        {
            if (Data.inventory[i] != null && Data.inventory[i].itemId == itemId)
            {
                return Data.inventory[i].quantity;
            }
        }
        return 0;
    }

    public void AddItem(string itemId, int quantity, bool notify = true)
    {
        if (string.IsNullOrEmpty(itemId) || quantity <= 0)
        {
            return;
        }

        for (int i = 0; i < Data.inventory.Count; i++)
        {
            if (Data.inventory[i] != null && Data.inventory[i].itemId == itemId)
            {
                Data.inventory[i].quantity += quantity;
                if (notify)
                {
                    Save();
                    NotifyChanged();
                }
                return;
            }
        }

        Data.inventory.Add(new InventoryItemData { itemId = itemId, quantity = quantity });
        if (notify)
        {
            Save();
            NotifyChanged();
        }
    }

    public bool ConsumeItem(string itemId, int quantity, bool notify = true)
    {
        if (quantity <= 0)
        {
            return true;
        }
        if (string.IsNullOrEmpty(itemId))
        {
            return false;
        }

        for (int i = 0; i < Data.inventory.Count; i++)
        {
            var entry = Data.inventory[i];
            if (entry != null && entry.itemId == itemId)
            {
                if (entry.quantity < quantity)
                {
                    return false;
                }

                entry.quantity -= quantity;
                if (entry.quantity <= 0)
                {
                    Data.inventory.RemoveAt(i);
                }

                if (notify)
                {
                    Save();
                    NotifyChanged();
                }
                return true;
            }
        }
        return false;
    }

    // === CAMPAIGN STARS & CHESTS ===

    public ChapterProgressData GetOrCreateChapterProgress(int chapterNumber)
    {
        for (int i = 0; i < Data.campaignChapters.Count; i++)
        {
            if (Data.campaignChapters[i] != null && Data.campaignChapters[i].chapterNumber == chapterNumber)
            {
                return Data.campaignChapters[i];
            }
        }

        var ch = new ChapterProgressData
        {
            chapterNumber = chapterNumber,
            unlocked = chapterNumber == 1
        };
        Data.campaignChapters.Add(ch);
        return ch;
    }

    public int GetStageStars(int chapterNumber, int stageNumber)
    {
        if (stageNumber < 1 || stageNumber > 10)
        {
            return 0;
        }
        var ch = GetOrCreateChapterProgress(chapterNumber);
        return ch.stageStars != null && ch.stageStars.Length >= stageNumber ? ch.stageStars[stageNumber - 1] : 0;
    }

    public int GetChapterTotalStars(int chapterNumber)
    {
        var ch = GetOrCreateChapterProgress(chapterNumber);
        int sum = 0;
        if (ch.stageStars != null)
        {
            for (int i = 0; i < ch.stageStars.Length; i++)
            {
                sum += Mathf.Clamp(ch.stageStars[i], 0, 3);
            }
        }
        return sum;
    }

    public void RecordStageClear(int chapterNumber, int stageNumber, int stars)
    {
        if (stageNumber < 1 || stageNumber > 10)
        {
            return;
        }

        var ch = GetOrCreateChapterProgress(chapterNumber);
        ch.unlocked = true;
        if (ch.stageStars == null || ch.stageStars.Length < 10)
        {
            ch.stageStars = new int[10];
        }

        int clampedStars = Mathf.Clamp(stars, 1, 3);
        if (clampedStars > ch.stageStars[stageNumber - 1])
        {
            ch.stageStars[stageNumber - 1] = clampedStars;
        }

        if (stageNumber >= 10 && chapterNumber < CampaignProgress.TotalChapters)
        {
            var next = GetOrCreateChapterProgress(chapterNumber + 1);
            next.unlocked = true;
            CampaignProgress.CompleteChapter(chapterNumber);
        }

        Save();
        NotifyChanged();
    }

    public bool ClaimChapterChest(int chapterNumber, int chestIndex)
    {
        if (chestIndex < 0 || chestIndex >= 3)
        {
            return false;
        }

        var ch = GetOrCreateChapterProgress(chapterNumber);
        if (ch.claimedChests == null || ch.claimedChests.Length < 3)
        {
            ch.claimedChests = new bool[3];
        }

        int requiredStars = (chestIndex + 1) * 10;
        if (ch.claimedChests[chestIndex] || GetChapterTotalStars(chapterNumber) < requiredStars)
        {
            return false;
        }

        ch.claimedChests[chestIndex] = true;
        Save();
        NotifyChanged();
        return true;
    }

    public struct SummonPullOutcome
    {
        public string heroId;
        public HeroRarity rarity;
        public bool isHeroDrop;
        public bool isNew;
        public int newStarLevel;
        public string convertedFragmentId;
        public int convertedFragmentAmount;
    }

    public static int GetDuplicateFragmentAmount(HeroRarity rarity)
    {
        return 30;
    }

    /// <summary>
    /// Performs 1x or 10x hero summons from SummonPoolSO, consuming summon tickets first
    /// (falling back to Gold/KNB if allowed), updating pity, adding new heroes or converting duplicates to fragments.
    /// </summary>
    public bool SummonHeroes(
        int count,
        bool allowGoldFallback,
        out List<SummonPullOutcome> results,
        out bool spentGold,
        out long goldSpentAmount,
        out string failReason)
    {
        results = new List<SummonPullOutcome>();
        spentGold = false;
        goldSpentAmount = 0L;
        failReason = string.Empty;

        int pullCount = count >= 10 ? 10 : 1;
        var db = GameDatabase.Instance;
        var pool = db != null ? db.summonPool : null;
        if (db == null || pool == null || pool.entries == null || pool.entries.Count == 0)
        {
            failReason = "Chưa có dữ liệu Triệu Hồi.";
            return false;
        }

        string ticketId = string.IsNullOrEmpty(pool.ticketItemId) ? "item_summon_ticket" : pool.ticketItemId;
        int ownedTickets = GetItemCount(ticketId);
        long goldCost = pullCount >= 10 ? pool.tenPullGoldCost : pool.singlePullGoldCost;

        if (ownedTickets >= pullCount)
        {
            if (!ConsumeItem(ticketId, pullCount, notify: false))
            {
                failReason = "Không thể trừ Chiêu Yêu Phiên.";
                return false;
            }
        }
        else if (allowGoldFallback && goldCost > 0 && Data.gold >= goldCost)
        {
            Data.gold -= goldCost;
            spentGold = true;
            goldSpentAmount = goldCost;
        }
        else
        {
            failReason = $"Cần {pullCount} Chiêu Yêu Phiên (đang có {ownedTickets}) hoặc {PlayerData.FormatCompactNumber(goldCost)} KNB!";
            return false;
        }

        for (int i = 0; i < pullCount; i++)
        {
            var picked = pool.RollOne(Data.summonPityCount);
            if (picked == null || string.IsNullOrEmpty(picked.heroId))
            {
                continue;
            }

            var heroSo = db.GetHero(picked.heroId);
            HeroRarity rarity = heroSo != null ? heroSo.rarity : picked.rarity;
            var frag = db.GetFragmentForHero(picked.heroId);
            bool dropFullHero = pool.ShouldDropFullHero(Data.summonPityCount) || frag == null;
            Data.summonPityCount = (dropFullHero && rarity >= HeroRarity.SSR) ? 0 : Data.summonPityCount + 1;

            var existingHero = GetOwnedHeroByHeroId(picked.heroId);
            bool wasOwned = existingHero != null;
            bool grantedNewHero = false;
            string fragId = string.Empty;
            int fragAmount = 0;
            OwnedHeroData ownedHero = existingHero;

            if (dropFullHero)
            {
                if (wasOwned)
                {
                    fragAmount = GetDuplicateFragmentAmount(rarity);
                    if (frag != null)
                    {
                        fragId = frag.itemId;
                        AddItem(frag.itemId, fragAmount, notify: false);
                    }
                }
                else
                {
                    ownedHero = AddOrDuplicateHero(picked.heroId, 0);
                    grantedNewHero = true;
                }
            }
            else
            {
                fragAmount = pool.RollFragmentDropAmount();
                fragId = frag.itemId;
                AddItem(frag.itemId, fragAmount, notify: false);
            }

            results.Add(new SummonPullOutcome
            {
                heroId = picked.heroId,
                rarity = rarity,
                isHeroDrop = dropFullHero,
                isNew = grantedNewHero,
                newStarLevel = ownedHero != null ? ownedHero.starLevel : 0,
                convertedFragmentId = fragId,
                convertedFragmentAmount = fragAmount
            });
        }

        RecalculateCombatPower(false);
        Save();
        NotifyChanged();
        return results.Count > 0;
    }

    public const long CodexActivationGoldReward = 100L;

    public bool IsCodexActivated(string heroId)
    {
        if (string.IsNullOrEmpty(heroId) || Data.claimedCodexHeroIds == null)
        {
            return false;
        }
        return Data.claimedCodexHeroIds.Contains(heroId);
    }

    public bool CanActivateCodex(string heroId)
    {
        return !string.IsNullOrEmpty(heroId)
            && GetOwnedHeroByHeroId(heroId) != null
            && !IsCodexActivated(heroId);
    }

    public bool TryActivateCodex(string heroId, out long goldGranted)
    {
        goldGranted = 0L;
        if (!CanActivateCodex(heroId))
        {
            return false;
        }

        if (Data.claimedCodexHeroIds == null)
        {
            Data.claimedCodexHeroIds = new List<string>();
        }

        Data.claimedCodexHeroIds.Add(heroId);
        Data.gold += CodexActivationGoldReward;
        goldGranted = CodexActivationGoldReward;
        Save();
        NotifyChanged();
        return true;
    }

    private void NotifyChanged()
    {
        OnDataChanged?.Invoke();
    }
}
