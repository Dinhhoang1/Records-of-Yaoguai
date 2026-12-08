using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pure turn-based 6v6 battle simulation engine.
/// Reads HeroDataSO, MonsterDataSO, ItemDataSO equipment stats, SkillConfig, and CampaignCatalogSO.
/// </summary>
public static class BattleSimulation
{
    public const int MaxRounds = 20;
    private const float BaseCritChance = 0.15f;
    private const float CritDamageMultiplier = 1.50f;
    private const int RageOnHit = 15;

    public static BattleOutcome Simulate(int chapter, int stage, PlayerData playerData, GameDatabase db, int? randomSeed = null)
    {
        var outcome = new BattleOutcome
        {
            chapterNumber = Mathf.Max(1, chapter),
            stageNumber = Mathf.Max(1, stage),
            maxRounds = MaxRounds
        };

        if (db == null)
        {
            return outcome;
        }

        var stageCfg = db.GetStage(outcome.chapterNumber, outcome.stageNumber);
        int stageLevel = Mathf.Max(1, (outcome.chapterNumber - 1) * 10 + outcome.stageNumber);

        var players = BuildPlayerUnits(playerData, db, out bool usedFallback);
        var enemies = BuildEnemyUnits(stageCfg, stageLevel, db);
        outcome.usedFallbackStarter = usedFallback;
        outcome.totalPlayers = players.Count;

        for (int i = 0; i < players.Count; i++)
        {
            outcome.initialPlayerUnits.Add(players[i].Clone());
        }
        for (int i = 0; i < enemies.Count; i++)
        {
            outcome.initialEnemyUnits.Add(enemies[i].Clone());
        }

        if (players.Count == 0 || enemies.Count == 0)
        {
            outcome.playerWon = enemies.Count == 0 && players.Count > 0;
            FinalizeOutcome(outcome, players, enemies, stageCfg, playerData);
            return outcome;
        }

        var rng = randomSeed.HasValue ? new System.Random(randomSeed.Value) : new System.Random();
        var allUnits = new List<BattleUnitState>(players.Count + enemies.Count);
        allUnits.AddRange(players);
        allUnits.AddRange(enemies);

        for (int round = 1; round <= MaxRounds; round++)
        {
            outcome.roundsPlayed = round;
            outcome.actionLog.Add(new BattleActionEvent
            {
                eventType = BattleEventType.RoundStart,
                round = round
            });

            var turnOrder = new List<BattleUnitState>();
            for (int i = 0; i < allUnits.Count; i++)
            {
                if (allUnits[i].IsAlive)
                {
                    turnOrder.Add(allUnits[i]);
                }
            }

            turnOrder.Sort((a, b) =>
            {
                int spdCmp = b.speed.CompareTo(a.speed);
                if (spdCmp != 0) return spdCmp;
                if (a.side != b.side) return a.side == BattleSide.Player ? -1 : 1;
                return a.slotIndex.CompareTo(b.slotIndex);
            });

            for (int t = 0; t < turnOrder.Count; t++)
            {
                var actor = turnOrder[t];
                if (!actor.IsAlive)
                {
                    continue;
                }

                // 1. Start-of-turn DoTs (Burn / Poison)
                if (ProcessStartOfTurnEffects(actor, round, outcome.actionLog))
                {
                    if (CheckBattleEnded(players, enemies, out bool wonAfterDot))
                    {
                        outcome.playerWon = wonAfterDot;
                        FinalizeOutcome(outcome, players, enemies, stageCfg, playerData, rng);
                        return outcome;
                    }
                    continue;
                }

                // 2. Stun check
                if (actor.IsStunned)
                {
                    outcome.actionLog.Add(new BattleActionEvent
                    {
                        eventType = BattleEventType.StunSkip,
                        round = round,
                        actorUnitId = actor.unitId,
                        skillName = "Choáng",
                        actorRemainingHp = actor.currentHp,
                        actorRemainingShield = actor.shieldAmount,
                        actorRemainingRage = actor.currentRage
                    });
                    TickDownEffects(actor);
                    continue;
                }

                // 3. Choose skill
                bool useRage = actor.rageSkill != null && actor.currentRage >= actor.maxRage;
                var skill = useRage ? actor.rageSkill : actor.normalSkill;
                if (skill == null)
                {
                    skill = new SkillConfig
                    {
                        skillName = "Công Thường",
                        targetType = SkillTargetType.SingleFront,
                        damageMultiplier = 1.0f
                    };
                }

                if (useRage)
                {
                    actor.currentRage = Mathf.Max(0, actor.currentRage - actor.maxRage);
                }
                else
                {
                    int maxOverflow = actor.maxRage * 5;
                    actor.currentRage = Mathf.Min(maxOverflow, actor.currentRage + Mathf.Max(0, actor.rageGainOnAttack));
                }

                var allies = actor.side == BattleSide.Player ? players : enemies;
                var opponents = actor.side == BattleSide.Player ? enemies : players;
                var targets = ResolveTargets(actor, skill.targetType, allies, opponents);

                var actionEvt = new BattleActionEvent
                {
                    eventType = BattleEventType.SkillCast,
                    round = round,
                    actorUnitId = actor.unitId,
                    skillName = skill.skillName,
                    isRageSkill = useRage,
                    actorRemainingRage = actor.currentRage,
                    actorRemainingHp = actor.currentHp,
                    actorRemainingShield = actor.shieldAmount
                };

                bool isAllySkill = skill.targetType == SkillTargetType.LowestHpAlly || skill.targetType == SkillTargetType.AllAllies;
                if (isAllySkill)
                {
                    ExecuteAllySkill(actor, skill, targets, actionEvt);
                }
                else
                {
                    ExecuteOffensiveSkill(actor, skill, targets, rng, actionEvt, round, outcome.actionLog);
                }

                actionEvt.actorRemainingHp = actor.currentHp;
                actionEvt.actorRemainingShield = actor.shieldAmount;
                actionEvt.actorRemainingRage = actor.currentRage;

                // 4. Tick down statuses at end of actor's turn
                TickDownEffects(actor);
                if (actionEvt.actorShieldGained == 0 && actor.shieldAmount == 0)
                {
                    actionEvt.actorRemainingShield = 0;
                }
                outcome.actionLog.Add(actionEvt);

                if (CheckBattleEnded(players, enemies, out bool won))
                {
                    outcome.playerWon = won;
                    FinalizeOutcome(outcome, players, enemies, stageCfg, playerData, rng);
                    return outcome;
                }
            }
        }

        // Timed out at MaxRounds => Player loses
        outcome.playerWon = false;
        FinalizeOutcome(outcome, players, enemies, stageCfg, playerData, rng);
        return outcome;
    }

    public static List<BattleUnitState> BuildPlayerUnits(PlayerData data, GameDatabase db, out bool usedFallbackStarter)
    {
        usedFallbackStarter = false;
        var units = new List<BattleUnitState>();
        if (db == null)
        {
            return units;
        }

        if (data != null && data.formationSlots != null)
        {
            for (int slot = 0; slot < Mathf.Min(6, data.formationSlots.Length); slot++)
            {
                if (!data.IsFormationSlotUnlocked(slot))
                {
                    continue;
                }
                string instId = data.formationSlots[slot];
                if (string.IsNullOrEmpty(instId))
                {
                    continue;
                }

                var owned = FindOwnedHero(data, instId);
                if (owned == null)
                {
                    continue;
                }

                var unit = CreateHeroUnit(owned, slot, db);
                if (unit != null)
                {
                    units.Add(unit);
                }
            }
        }

        return units;
    }

    private static BattleUnitState CreateHeroUnit(OwnedHeroData owned, int slotIndex, GameDatabase db)
    {
        if (owned == null || db == null)
        {
            return null;
        }

        var heroSo = db.GetHero(owned.heroId);
        if (heroSo == null)
        {
            return null;
        }

        heroSo.GetStats(owned.level, owned.breakthroughTier, owned.starLevel, out int hp, out int atk, out int def, out int spd);

        AddEquipmentBonus(db, owned.weaponItemId, ref hp, ref atk, ref def, ref spd);
        AddEquipmentBonus(db, owned.armorItemId, ref hp, ref atk, ref def, ref spd);
        AddEquipmentBonus(db, owned.bootsItemId, ref hp, ref atk, ref def, ref spd);
        AddEquipmentBonus(db, owned.accessoryItemId, ref hp, ref atk, ref def, ref spd);

        return new BattleUnitState
        {
            unitId = $"P_{slotIndex}_{owned.instanceId}",
            sourceConfigId = heroSo.heroId,
            displayName = heroSo.heroName,
            side = BattleSide.Player,
            slotIndex = slotIndex,
            rarity = heroSo.rarity,
            faction = heroSo.faction,
            role = heroSo.role,
            level = Mathf.Max(1, owned.level),
            cardSprite = heroSo.cardSprite,
            portraitSprite = heroSo.portraitSprite != null ? heroSo.portraitSprite : heroSo.cardSprite,
            maxHp = Mathf.Max(1, hp),
            currentHp = Mathf.Max(1, hp),
            baseAtk = Mathf.Max(1, atk),
            baseDef = Mathf.Max(0, def),
            speed = Mathf.Max(1, spd),
            maxRage = Mathf.Max(1, heroSo.maxRage),
            currentRage = 0,
            rageGainOnAttack = Mathf.Max(1, heroSo.rageGainOnAttack),
            normalSkill = heroSo.GetScaledNormalSkill(owned.starLevel),
            rageSkill = heroSo.GetScaledRageSkill(owned.starLevel)
        };
    }

    private static void AddEquipmentBonus(GameDatabase db, string itemId, ref int hp, ref int atk, ref int def, ref int spd)
    {
        var item = db.GetItem(itemId);
        if (item == null || item.category != ItemCategory.Equipment)
        {
            return;
        }
        hp += item.bonusHp;
        atk += item.bonusAtk;
        def += item.bonusDef;
        spd += item.bonusSpd;
    }

    public static List<BattleUnitState> BuildEnemyUnits(CampaignCatalogSO.StageConfig stageCfg, int stageLevel, GameDatabase db)
    {
        var units = new List<BattleUnitState>();
        if (db == null)
        {
            return units;
        }

        var enemyIds = stageCfg != null && stageCfg.enemyMonsterIds != null && stageCfg.enemyMonsterIds.Count > 0
            ? stageCfg.enemyMonsterIds
            : new List<string> { "monster_yeuco", "monster_yeuco" };

        int count = Mathf.Min(6, enemyIds.Count);
        var usedSlots = new HashSet<int>();
        int[] frontPreference = { 1, 0, 2, 4, 3, 5 };
        int[] backPreference = { 4, 3, 5, 1, 0, 2 };
        int[] minionAroundBossOrder = { 1, 0, 2, 3, 5 };

        bool isBossStage = stageCfg != null && (stageCfg.stageNumber == 5 || stageCfg.stageNumber == 10);
        var firstMonster = db.GetMonster(enemyIds[0]);
        bool isBossEncounter = isBossStage || (firstMonster != null && stageCfg == null &&
            (firstMonster.tier == MonsterTier.Boss || firstMonster.tier == MonsterTier.Elite));

        for (int i = 0; i < count; i++)
        {
            var monster = db.GetMonster(enemyIds[i]);
            if (monster == null)
            {
                continue;
            }

            int assignedSlot = i;
            if (isBossEncounter && i == 0)
            {
                // Stages 5 & 10 always place the Boss in back row center (slot 4)
                assignedSlot = 4;
            }
            else if (isBossEncounter)
            {
                for (int s = 0; s < minionAroundBossOrder.Length; s++)
                {
                    if (!usedSlots.Contains(minionAroundBossOrder[s]))
                    {
                        assignedSlot = minionAroundBossOrder[s];
                        break;
                    }
                }
            }
            else if (count == 1)
            {
                assignedSlot = 1;
            }
            else
            {
                bool preferBack = (monster.role == HeroRole.Control || monster.role == HeroRole.Support)
                    || (monster.normalSkill != null && monster.normalSkill.targetType == SkillTargetType.SingleBack && count >= 2);
                int[] order = preferBack ? backPreference : frontPreference;

                for (int s = 0; s < order.Length; s++)
                {
                    if (!usedSlots.Contains(order[s]))
                    {
                        assignedSlot = order[s];
                        break;
                    }
                }
            }
            usedSlots.Add(assignedSlot);

            monster.GetStats(stageLevel, out int hp, out int atk, out int def, out int spd);

            HeroRarity mappedRarity = monster.tier == MonsterTier.Boss
                ? HeroRarity.SSR
                : (monster.tier == MonsterTier.Elite ? HeroRarity.SR : HeroRarity.R);

            bool isStageBoss = isBossEncounter && i == 0;
            float unitVisualScale = isStageBoss
                ? Mathf.Clamp(monster.battleScale, 1.38f, 1.48f)
                : Mathf.Clamp(monster.battleScale, 0.82f, 0.94f);

            units.Add(new BattleUnitState
            {
                unitId = $"E_{assignedSlot}_{monster.monsterId}_{i}",
                sourceConfigId = monster.monsterId,
                displayName = monster.monsterName,
                side = BattleSide.Enemy,
                slotIndex = assignedSlot,
                rarity = mappedRarity,
                faction = monster.faction,
                role = monster.role,
                level = stageLevel,
                visualScale = unitVisualScale,
                cardSprite = monster.sprite,
                portraitSprite = monster.sprite,
                maxHp = Mathf.Max(1, hp),
                currentHp = Mathf.Max(1, hp),
                baseAtk = Mathf.Max(1, atk),
                baseDef = Mathf.Max(0, def),
                speed = Mathf.Max(1, spd),
                maxRage = Mathf.Max(1, monster.maxRage),
                currentRage = 0,
                rageGainOnAttack = Mathf.Max(1, monster.rageGainOnAttack),
                normalSkill = monster.normalSkill != null && !string.IsNullOrEmpty(monster.normalSkill.skillName)
                    ? monster.normalSkill
                    : new SkillConfig { skillName = monster.normalSkillName, targetType = SkillTargetType.SingleFront, damageMultiplier = 1.0f },
                rageSkill = monster.rageSkill != null && !string.IsNullOrEmpty(monster.rageSkill.skillName)
                    ? monster.rageSkill
                    : new SkillConfig { skillName = monster.rageSkillName, targetType = SkillTargetType.FrontRow, damageMultiplier = monster.rageMultiplier }
            });
        }

        return units;
    }

    private static bool ProcessStartOfTurnEffects(BattleUnitState actor, int round, List<BattleActionEvent> log)
    {
        int totalDot = 0;
        for (int i = 0; i < actor.activeEffects.Count; i++)
        {
            var eff = actor.activeEffects[i];
            if (eff.remainingTurns <= 0) continue;
            if (eff.effectType == SkillEffectType.Burn || eff.effectType == SkillEffectType.Poison)
            {
                totalDot += Mathf.Max(1, eff.dotDamage);
            }
        }

        if (totalDot <= 0)
        {
            return false;
        }

        int absorbed = Mathf.Min(actor.shieldAmount, totalDot);
        actor.shieldAmount -= absorbed;
        int hpDmg = totalDot - absorbed;
        actor.currentHp = Mathf.Max(0, actor.currentHp - hpDmg);

        bool killed = !actor.IsAlive;
        log.Add(new BattleActionEvent
        {
            eventType = BattleEventType.StatusTick,
            round = round,
            actorUnitId = actor.unitId,
            skillName = "Thiêu Đốt / Trúng Độc",
            hits = new List<BattleTargetHit>
            {
                new BattleTargetHit
                {
                    targetUnitId = actor.unitId,
                    damage = totalDot,
                    killed = killed,
                    remainingHp = actor.currentHp,
                    remainingShield = actor.shieldAmount,
                    remainingRage = actor.currentRage
                }
            }
        });

        if (killed)
        {
            TickDownEffects(actor);
        }
        return killed;
    }

    private static void TickDownEffects(BattleUnitState unit)
    {
        for (int i = unit.activeEffects.Count - 1; i >= 0; i--)
        {
            unit.activeEffects[i].remainingTurns--;
            if (unit.activeEffects[i].remainingTurns <= 0)
            {
                if (unit.activeEffects[i].effectType == SkillEffectType.Shield)
                {
                    unit.shieldAmount = 0;
                }
                unit.activeEffects.RemoveAt(i);
            }
        }
    }

    public static List<BattleUnitState> ResolveTargets(
        BattleUnitState actor,
        SkillTargetType targetType,
        List<BattleUnitState> allies,
        List<BattleUnitState> enemies)
    {
        var result = new List<BattleUnitState>();
        switch (targetType)
        {
            case SkillTargetType.LowestHpAlly:
            {
                var lowest = FindLowestHpUnit(allies);
                if (lowest != null) result.Add(lowest);
                break;
            }
            case SkillTargetType.AllAllies:
            {
                for (int i = 0; i < allies.Count; i++)
                {
                    if (allies[i].IsAlive) result.Add(allies[i]);
                }
                break;
            }
            case SkillTargetType.SingleLowestHp:
            {
                var lowest = FindLowestHpUnit(enemies);
                if (lowest != null) result.Add(lowest);
                break;
            }
            case SkillTargetType.FrontRow:
            {
                AddRowUnits(enemies, frontRow: true, result);
                if (result.Count == 0) AddRowUnits(enemies, frontRow: false, result);
                break;
            }
            case SkillTargetType.BackRow:
            {
                AddRowUnits(enemies, frontRow: false, result);
                if (result.Count == 0) AddRowUnits(enemies, frontRow: true, result);
                break;
            }
            case SkillTargetType.AllEnemies:
            {
                for (int i = 0; i < enemies.Count; i++)
                {
                    if (enemies[i].IsAlive) result.Add(enemies[i]);
                }
                break;
            }
            case SkillTargetType.SingleBack:
            {
                var target = FindSingleTarget(actor.slotIndex, enemies, preferFront: false);
                if (target != null) result.Add(target);
                break;
            }
            case SkillTargetType.SingleFront:
            default:
            {
                var target = FindSingleTarget(actor.slotIndex, enemies, preferFront: true);
                if (target != null) result.Add(target);
                break;
            }
        }
        return result;
    }

    private static BattleUnitState FindSingleTarget(int actorSlot, List<BattleUnitState> enemies, bool preferFront)
    {
        int col = actorSlot % 3;
        int[] colOrder = col == 0 ? new[] { 0, 1, 2 } : (col == 2 ? new[] { 2, 1, 0 } : new[] { 1, 0, 2 });
        int[] rowStarts = preferFront ? new[] { 0, 3 } : new[] { 3, 0 };

        for (int r = 0; r < rowStarts.Length; r++)
        {
            for (int c = 0; c < colOrder.Length; c++)
            {
                int targetSlot = rowStarts[r] + colOrder[c];
                for (int i = 0; i < enemies.Count; i++)
                {
                    if (enemies[i].IsAlive && enemies[i].slotIndex == targetSlot)
                    {
                        return enemies[i];
                    }
                }
            }
        }

        for (int i = 0; i < enemies.Count; i++)
        {
            if (enemies[i].IsAlive) return enemies[i];
        }
        return null;
    }

    private static void AddRowUnits(List<BattleUnitState> list, bool frontRow, List<BattleUnitState> output)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].IsAlive && list[i].IsFrontRow == frontRow)
            {
                output.Add(list[i]);
            }
        }
    }

    private static BattleUnitState FindLowestHpUnit(List<BattleUnitState> list)
    {
        BattleUnitState best = null;
        float bestRatio = float.MaxValue;
        for (int i = 0; i < list.Count; i++)
        {
            var u = list[i];
            if (!u.IsAlive) continue;
            float ratio = (float)u.currentHp / Mathf.Max(1, u.maxHp);
            if (best == null || ratio < bestRatio)
            {
                best = u;
                bestRatio = ratio;
            }
        }
        return best;
    }

    private static void ExecuteAllySkill(BattleUnitState actor, SkillConfig skill, List<BattleUnitState> targets, BattleActionEvent actionEvt)
    {
        int effAtk = actor.EffectiveAtk;
        for (int i = 0; i < targets.Count; i++)
        {
            var target = targets[i];
            var hit = new BattleTargetHit { targetUnitId = target.unitId };

            // Heal component
            float healMult = skill.effectType == SkillEffectType.Heal
                ? (skill.effectValue > 0f ? skill.effectValue : skill.damageMultiplier)
                : skill.damageMultiplier;
            if (healMult > 0f)
            {
                int healAmt = Mathf.Max(1, Mathf.RoundToInt(effAtk * healMult));
                int before = target.currentHp;
                target.currentHp = Mathf.Min(target.maxHp, target.currentHp + healAmt);
                hit.healed = target.currentHp - before;
                hit.appliedEffect = SkillEffectType.Heal;
            }

            // Shield or AttackBuff
            if (skill.effectType == SkillEffectType.Shield && skill.effectValue > 0f)
            {
                int shieldGain = Mathf.Max(1, Mathf.RoundToInt(effAtk * skill.effectValue));
                target.shieldAmount += shieldGain;
                ApplyOrRefreshEffect(target, SkillEffectType.Shield, Mathf.Max(1, skill.effectDuration), skill.effectValue, 0, actor.unitId);
                hit.shieldGained = shieldGain;
                hit.appliedEffect = SkillEffectType.Shield;
            }
            else if (skill.effectType == SkillEffectType.AttackBuff && skill.effectValue > 0f)
            {
                // Support rage skills like Ma Mẹ Con ("Hồi 150% ATK cho đồng minh và tăng 20% công 2 lượt")
                if (hit.healed == 0 && actor.role == HeroRole.Support)
                {
                    int supportHeal = Mathf.Max(1, Mathf.RoundToInt(effAtk * 1.25f));
                    int before = target.currentHp;
                    target.currentHp = Mathf.Min(target.maxHp, target.currentHp + supportHeal);
                    hit.healed = target.currentHp - before;
                }
                ApplyOrRefreshEffect(target, SkillEffectType.AttackBuff, Mathf.Max(1, skill.effectDuration), skill.effectValue, 0, actor.unitId);
                hit.appliedEffect = SkillEffectType.AttackBuff;
            }

            hit.remainingHp = target.currentHp;
            hit.remainingShield = target.shieldAmount;
            hit.remainingRage = target.currentRage;
            actionEvt.hits.Add(hit);
        }
    }

    private static void ExecuteOffensiveSkill(
        BattleUnitState actor,
        SkillConfig skill,
        List<BattleUnitState> targets,
        System.Random rng,
        BattleActionEvent actionEvt,
        int round,
        List<BattleActionEvent> log)
    {
        int effAtk = actor.EffectiveAtk;
        int totalDamageDealt = 0;

        for (int i = 0; i < targets.Count; i++)
        {
            var target = targets[i];
            float variance = 0.95f + (float)rng.NextDouble() * 0.10f;
            bool isCrit = rng.NextDouble() < BaseCritChance;

            float raw = effAtk * Mathf.Max(0.1f, skill.damageMultiplier) * variance;
            if (isCrit) raw *= CritDamageMultiplier;

            float mitigation = 300f / (300f + Mathf.Max(0, target.EffectiveDef));
            int finalDamage = Mathf.Max(1, Mathf.RoundToInt(raw * mitigation));

            int absorbed = Mathf.Min(target.shieldAmount, finalDamage);
            target.shieldAmount -= absorbed;
            int hpDmg = finalDamage - absorbed;
            target.currentHp = Mathf.Max(0, target.currentHp - hpDmg);

            if (target.IsAlive)
            {
                int targetMaxOverflow = target.maxRage * 5;
                target.currentRage = Mathf.Min(targetMaxOverflow, target.currentRage + RageOnHit);
            }

            totalDamageDealt += finalDamage;

            var hit = new BattleTargetHit
            {
                targetUnitId = target.unitId,
                damage = finalDamage,
                isCrit = isCrit,
                killed = !target.IsAlive,
                remainingHp = target.currentHp,
                remainingShield = target.shieldAmount,
                remainingRage = target.currentRage
            };

            if (target.IsAlive && skill.effectType != SkillEffectType.None && skill.effectType != SkillEffectType.Shield && skill.effectType != SkillEffectType.Lifesteal)
            {
                if (rng.NextDouble() <= Mathf.Clamp01(skill.effectChance))
                {
                    if (skill.effectType == SkillEffectType.RageDrain)
                    {
                        int drain = Mathf.Max(1, Mathf.RoundToInt(skill.effectValue));
                        int beforeRage = target.currentRage;
                        target.currentRage = Mathf.Max(0, target.currentRage - drain);
                        hit.rageDrained = beforeRage - target.currentRage;
                        hit.remainingRage = target.currentRage;
                        hit.appliedEffect = SkillEffectType.RageDrain;
                    }
                    else
                    {
                        int dotDmg = (skill.effectType == SkillEffectType.Burn || skill.effectType == SkillEffectType.Poison)
                            ? Mathf.Max(1, Mathf.RoundToInt(effAtk * skill.effectValue))
                            : 0;
                        ApplyOrRefreshEffect(target, skill.effectType, Mathf.Max(1, skill.effectDuration), skill.effectValue, dotDmg, actor.unitId);
                        hit.appliedEffect = skill.effectType;
                    }
                }
            }

            actionEvt.hits.Add(hit);
        }

        // Lifesteal heals caster
        if (skill.effectType == SkillEffectType.Lifesteal && totalDamageDealt > 0 && skill.effectValue > 0f && actor.IsAlive)
        {
            int heal = Mathf.Max(1, Mathf.RoundToInt(totalDamageDealt * skill.effectValue));
            int before = actor.currentHp;
            actor.currentHp = Mathf.Min(actor.maxHp, actor.currentHp + heal);
            actionEvt.actorHealed = actor.currentHp - before;
        }

        // Offensive skill with self-shield (e.g. Quy Yêu, Quỷ Giáp Tướng) shields caster
        if (skill.effectType == SkillEffectType.Shield && skill.effectValue > 0f && actor.IsAlive)
        {
            int selfShield = Mathf.Max(1, Mathf.RoundToInt(effAtk * skill.effectValue));
            actor.shieldAmount += selfShield;
            ApplyOrRefreshEffect(actor, SkillEffectType.Shield, Mathf.Max(1, skill.effectDuration), skill.effectValue, 0, actor.unitId);
            actionEvt.actorShieldGained = selfShield;
        }
    }

    private static void ApplyOrRefreshEffect(BattleUnitState target, SkillEffectType type, int duration, float value, int dotDmg, string sourceId)
    {
        for (int i = 0; i < target.activeEffects.Count; i++)
        {
            if (target.activeEffects[i].effectType == type)
            {
                target.activeEffects[i].remainingTurns = Mathf.Max(target.activeEffects[i].remainingTurns, duration);
                target.activeEffects[i].value = Mathf.Max(target.activeEffects[i].value, value);
                target.activeEffects[i].dotDamage = Mathf.Max(target.activeEffects[i].dotDamage, dotDmg);
                return;
            }
        }

        target.activeEffects.Add(new BattleStatusEffect
        {
            effectType = type,
            remainingTurns = duration,
            value = value,
            dotDamage = dotDmg,
            sourceUnitId = sourceId
        });
    }

    private static bool CheckBattleEnded(List<BattleUnitState> players, List<BattleUnitState> enemies, out bool playerWon)
    {
        bool anyPlayerAlive = false;
        for (int i = 0; i < players.Count; i++)
        {
            if (players[i].IsAlive) { anyPlayerAlive = true; break; }
        }

        bool anyEnemyAlive = false;
        for (int i = 0; i < enemies.Count; i++)
        {
            if (enemies[i].IsAlive) { anyEnemyAlive = true; break; }
        }

        if (!anyEnemyAlive && anyPlayerAlive)
        {
            playerWon = true;
            return true;
        }
        if (!anyPlayerAlive)
        {
            playerWon = false;
            return true;
        }

        playerWon = false;
        return false;
    }

    private static void FinalizeOutcome(
        BattleOutcome outcome,
        List<BattleUnitState> players,
        List<BattleUnitState> enemies,
        CampaignCatalogSO.StageConfig stageCfg,
        PlayerData playerData,
        System.Random rng = null)
    {
        int aliveCount = 0;
        for (int i = 0; i < players.Count; i++)
        {
            if (players[i].IsAlive) aliveCount++;
            outcome.finalPlayerUnits.Add(players[i].Clone());
        }
        for (int i = 0; i < enemies.Count; i++)
        {
            outcome.finalEnemyUnits.Add(enemies[i].Clone());
        }

        outcome.survivingPlayers = aliveCount;

        if (outcome.playerWon)
        {
            int deadCount = Mathf.Max(0, outcome.totalPlayers - aliveCount);
            outcome.stars = deadCount == 0 ? 3 : (deadCount == 1 ? 2 : 1);

            bool firstClear = true;
            if (playerData != null && playerData.campaignChapters != null)
            {
                for (int i = 0; i < playerData.campaignChapters.Count; i++)
                {
                    var ch = playerData.campaignChapters[i];
                    if (ch != null && ch.chapterNumber == outcome.chapterNumber &&
                        ch.stageStars != null && outcome.stageNumber - 1 < ch.stageStars.Length &&
                        ch.stageStars[outcome.stageNumber - 1] > 0)
                    {
                        firstClear = false;
                        break;
                    }
                }
            }
            outcome.isFirstClear = firstClear;

            if (stageCfg != null)
            {
                outcome.expReward = stageCfg.playerExpReward;
                outcome.silverReward = stageCfg.silverReward;
                outcome.goldReward = firstClear ? stageCfg.firstClearGold : 0L;
                if (stageCfg.dropRewards != null)
                {
                    var dropRng = rng ?? new System.Random();
                    bool isBossStage = outcome.stageNumber == 5 || outcome.stageNumber == 10;
                    for (int i = 0; i < stageCfg.dropRewards.Count; i++)
                    {
                        var drop = stageCfg.dropRewards[i];
                        if (drop != null && !string.IsNullOrEmpty(drop.itemId) && drop.quantity > 0)
                        {
                            int qty = drop.itemId == "item_exp_pill"
                                ? dropRng.Next(isBossStage ? 1500 : 1000, isBossStage ? 2001 : 1801)
                                : drop.quantity;
                            outcome.itemRewards.Add(new CampaignCatalogSO.RewardEntry
                            {
                                itemId = drop.itemId,
                                quantity = qty
                            });
                        }
                    }
                }
            }
        }
        else
        {
            outcome.stars = 0;
        }

        outcome.actionLog.Add(new BattleActionEvent
        {
            eventType = BattleEventType.BattleEnd,
            round = outcome.roundsPlayed
        });
    }

    public static void ApplyOutcome(BattleOutcome outcome)
    {
        if (outcome == null || !outcome.playerWon || PlayerDataManager.Instance == null)
        {
            return;
        }

        var pdm = PlayerDataManager.Instance;
        if (outcome.expReward > 0) pdm.AddExp(outcome.expReward);
        if (outcome.silverReward > 0) pdm.AddSilver(outcome.silverReward);
        if (outcome.goldReward > 0) pdm.AddGold(outcome.goldReward);

        if (outcome.itemRewards != null)
        {
            for (int i = 0; i < outcome.itemRewards.Count; i++)
            {
                var r = outcome.itemRewards[i];
                if (r != null && !string.IsNullOrEmpty(r.itemId) && r.quantity > 0)
                {
                    pdm.AddItem(r.itemId, r.quantity, notify: i == outcome.itemRewards.Count - 1);
                }
            }
        }

        pdm.RecordStageClear(outcome.chapterNumber, outcome.stageNumber, outcome.stars);
    }

    private static OwnedHeroData FindOwnedHero(PlayerData data, string instanceId)
    {
        if (data?.ownedHeroes == null) return null;
        for (int i = 0; i < data.ownedHeroes.Count; i++)
        {
            if (data.ownedHeroes[i] != null && data.ownedHeroes[i].instanceId == instanceId)
            {
                return data.ownedHeroes[i];
            }
        }
        return null;
    }
}
