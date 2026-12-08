using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Runtime battle playback & reward presenter for UICombat.
/// Runs BattleSimulation upfront, spawns 6v6 BattleUnitViews onto PlayerTeam/EnemyTeam,
/// animates turn events cleanly with Time.timeScale (Pause & 1x/2x compatible), and handles Skip & ResultPopup.
/// </summary>
public class BattleController : MonoBehaviour
{
    [Header("Optional Scene Overrides (auto-resolved if null)")]
    [SerializeField] private GameObject uniSlotPrefab;
    [SerializeField] private Transform playerTeamRoot;
    [SerializeField] private Transform enemyTeamRoot;
    [SerializeField] private TextMeshProUGUI roundText;
    [SerializeField] private Transform starContainer;
    [SerializeField] private Transform rewardGrid;
    [SerializeField] private TextMeshProUGUI resultTitleText;
    [SerializeField] private float turnStepDelay = 0.48f;

    [Header("Combat Audio & Rage VFX")]
    [SerializeField] private AudioClip normalAttackSfx;
    [SerializeField] private AudioClip rageSkillSfx;
    [SerializeField] [Range(0.1f, 1f)] private float combatSfxVolumeScale = 0.42f;
    [SerializeField] private Sprite chargeGlowSprite;
    [SerializeField] private Sprite allyAttackVfxSprite;
    [SerializeField] private Sprite enemyAttackVfxSprite;
    [SerializeField] private float projectileTravelDuration = 0.24f;
    [SerializeField] private float rageChargeDuration = 1.16f;
    [SerializeField] private float rageCastTailDuration = 1.28f;

    private CombatSceneUI sceneUI;
    private RectTransform fxLayer;
    private Transform safeAreaRoot;
    private GameObject ragePresentationRoot;
    private Image rageBackdropImage;
    private RectTransform rageBannerRect;
    private CanvasGroup rageBannerGroup;
    private Image rageBannerTopLine;
    private Image rageBannerBottomLine;
    private TextMeshProUGUI rageSkillNameLabel;
    // Component tách riêng chuyên xử lý âm thanh chiến đấu.
    private CombatAudioController combatAudio;
    private readonly List<GameObject> activeFxObjects = new List<GameObject>();
    private GameDatabase db;
    private TMP_FontAsset uiFont;
    private BattleOutcome currentOutcome;

    private readonly Dictionary<int, BattleUnitView> playerSlots = new Dictionary<int, BattleUnitView>();
    private readonly Dictionary<int, BattleUnitView> enemySlots = new Dictionary<int, BattleUnitView>();
    private readonly Dictionary<string, BattleUnitView> unitViewsById = new Dictionary<string, BattleUnitView>();
    private readonly List<GameObject> spawnedRewardSlots = new List<GameObject>();
    private readonly List<Sprite> unlitStarSprites = new List<Sprite>();

    private Coroutine playbackRoutine;
    private bool battleFinished;
    private bool rewardsApplied;

    public BattleOutcome CurrentOutcome => currentOutcome;

    public void BeginBattle(CombatSceneUI ownerUI)
    {
        sceneUI = ownerUI;
        db = GameDatabase.Instance;
        EnsureCombatAudio();
        ResolveSceneReferences();

        int chapter = Mathf.Max(1, CampaignProgress.SelectedChapter);
        int stage = Mathf.Max(1, CampaignProgress.SelectedStage);
        var playerData = PlayerDataManager.Instance != null ? PlayerDataManager.Instance.Data : PlayerData.CreateDefault();

        currentOutcome = BattleSimulation.Simulate(chapter, stage, playerData, db);
        battleFinished = false;
        rewardsApplied = false;

        // Only spend stamina when the player actually has deployed heroes in formation
        var stageCfg = db != null ? db.GetStage(chapter, stage) : null;
        if (currentOutcome.totalPlayers > 0 && stageCfg != null && PlayerDataManager.Instance != null && playerData.stamina >= stageCfg.staminaCost)
        {
            PlayerDataManager.Instance.TrySpendStamina(stageCfg.staminaCost);
        }

        BuildTeamSlots(playerTeamRoot, BattleSide.Player, playerSlots);
        BuildTeamSlots(enemyTeamRoot, BattleSide.Enemy, enemySlots);
        BindInitialTeams();
        UpdateRoundLabel(1);

        if (playbackRoutine != null)
        {
            StopCoroutine(playbackRoutine);
        }

        if (currentOutcome.totalPlayers <= 0)
        {
            FinishBattle();
            return;
        }

        playbackRoutine = StartCoroutine(PlayBattleRoutine());
    }

    public void SkipToResult()
    {
        if (currentOutcome == null)
        {
            return;
        }

        if (playbackRoutine != null)
        {
            StopCoroutine(playbackRoutine);
            playbackRoutine = null;
        }

        StopCombatAudioAndCharges();
        SnapToFinalState();
        FinishBattle();
    }

    private CombatAudioController EnsureCombatAudio()
    {
        if (combatAudio == null)
        {
            combatAudio = GetComponent<CombatAudioController>();
            if (combatAudio == null)
            {
                combatAudio = gameObject.AddComponent<CombatAudioController>();
            }
            combatAudio.Initialize(combatSfxVolumeScale);
        }
        return combatAudio;
    }

    private void PlayCombatSfx(AudioClip clip, float startTime = 0f)
    {
        EnsureCombatAudio().PlayCombatSfx(clip, startTime);
    }

    private void StopCombatAudioAndCharges()
    {
        if (combatAudio != null)
        {
            combatAudio.StopCombatAudio();
        }
        foreach (var kv in unitViewsById)
        {
            kv.Value?.StopChargeVisual();
        }
        for (int i = activeFxObjects.Count - 1; i >= 0; i--)
        {
            if (activeFxObjects[i] != null) Destroy(activeFxObjects[i]);
        }
        activeFxObjects.Clear();
        HideRagePresentation();
    }

    private void ResolveSceneReferences()
    {
        Transform safeArea = null;
        var roots = gameObject.scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i] == null) continue;
            var candidate = roots[i].transform.Find("SafeArea");
            if (candidate != null)
            {
                safeArea = candidate;
                break;
            }
            if (roots[i].GetComponent<Canvas>() != null && roots[i].transform.Find("Battlefield") != null)
            {
                safeArea = roots[i].transform;
                break;
            }
        }

        if (safeArea != null)
        {
            safeAreaRoot = safeArea;
            if (playerTeamRoot == null)
            {
                playerTeamRoot = safeArea.Find("Battlefield/PlayerTeam");
            }
            if (enemyTeamRoot == null)
            {
                enemyTeamRoot = safeArea.Find("Battlefield/EnemyTeam");
            }
            if (roundText == null)
            {
                var rtObj = safeArea.Find("TopHUD/RoundText");
                if (rtObj != null) roundText = rtObj.GetComponent<TextMeshProUGUI>();
            }
            if (starContainer == null)
            {
                starContainer = safeArea.Find("ResultPopup/PopupBox/StarPB");
            }
            if (rewardGrid == null)
            {
                rewardGrid = safeArea.Find("ResultPopup/PopupBox/RewardGrid");
            }
            if (resultTitleText == null)
            {
                var popupBox = safeArea.Find("ResultPopup/PopupBox");
                if (popupBox != null)
                {
                    var tmps = popupBox.GetComponentsInChildren<TextMeshProUGUI>(true);
                    for (int i = 0; i < tmps.Length; i++)
                    {
                        if (tmps[i].text.Contains("Chiến") || tmps[i].text.Contains("Thất"))
                        {
                            resultTitleText = tmps[i];
                            break;
                        }
                    }
                    if (resultTitleText == null && tmps.Length > 0)
                    {
                        resultTitleText = tmps[0];
                    }
                }
            }
        }

        if (uiFont == null)
        {
            if (roundText != null) uiFont = roundText.font;
            else if (resultTitleText != null) uiFont = resultTitleText.font;
        }
    }

    private void BuildTeamSlots(Transform teamRoot, BattleSide side, Dictionary<int, BattleUnitView> slotMap)
    {
        if (teamRoot == null)
        {
            return;
        }

        // Player grid top-to-bottom: Front(0,1,2) then Back(3,4,5)
        // Enemy grid top-to-bottom: Back(3,4,5) then Front(0,1,2) so Front rows face each other
        int[] visualOrder = side == BattleSide.Player
            ? new[] { 0, 1, 2, 3, 4, 5 }
            : new[] { 3, 4, 5, 0, 1, 2 };

        var existingSlots = new List<Transform>();
        for (int i = 0; i < teamRoot.childCount; i++)
        {
            Transform child = teamRoot.GetChild(i);
            if (child.name.Contains("DamageText"))
            {
                var le = child.GetComponent<LayoutElement>() ?? child.gameObject.AddComponent<LayoutElement>();
                le.ignoreLayout = true;
            }
            else if (child.name.StartsWith("UniSlot") || child.name.StartsWith("BattleSlot_"))
            {
                existingSlots.Add(child);
            }
        }

        slotMap.Clear();

        if (existingSlots.Count >= 6)
        {
            for (int i = 0; i < 6; i++)
            {
                int logicalSlot = visualOrder[i];
                var slotGo = existingSlots[i].gameObject;
                var view = slotGo.GetComponent<BattleUnitView>() ?? slotGo.AddComponent<BattleUnitView>();
                view.InitializeStructure(uiFont);
                slotMap[logicalSlot] = view;
            }
            return;
        }

        for (int i = existingSlots.Count - 1; i >= 0; i--)
        {
            Destroy(existingSlots[i].gameObject);
        }

        for (int i = 0; i < visualOrder.Length; i++)
        {
            int logicalSlot = visualOrder[i];
            GameObject slotGo = uniSlotPrefab != null
                ? Instantiate(uniSlotPrefab, teamRoot, false)
                : new GameObject($"BattleSlot_{side}_{logicalSlot}", typeof(RectTransform));
            if (uniSlotPrefab == null) slotGo.transform.SetParent(teamRoot, false);
            slotGo.name = $"BattleSlot_{side}_{logicalSlot}";

            var view = slotGo.GetComponent<BattleUnitView>() ?? slotGo.AddComponent<BattleUnitView>();
            view.InitializeStructure(uiFont);
            slotMap[logicalSlot] = view;
        }
    }

    private void BindInitialTeams()
    {
        unitViewsById.Clear();

        foreach (var kv in playerSlots) kv.Value.SetEmpty();
        foreach (var kv in enemySlots) kv.Value.SetEmpty();

        for (int i = 0; i < currentOutcome.initialPlayerUnits.Count; i++)
        {
            var u = currentOutcome.initialPlayerUnits[i];
            if (playerSlots.TryGetValue(u.slotIndex, out var view))
            {
                view.BindUnit(u, db);
                unitViewsById[u.unitId] = view;
            }
        }

        for (int i = 0; i < currentOutcome.initialEnemyUnits.Count; i++)
        {
            var u = currentOutcome.initialEnemyUnits[i];
            if (enemySlots.TryGetValue(u.slotIndex, out var view))
            {
                view.BindUnit(u, db);
                unitViewsById[u.unitId] = view;
            }
        }
    }

    private IEnumerator PlayBattleRoutine()
    {
        yield return new WaitForSeconds(0.35f);

        var log = currentOutcome.actionLog;
        for (int i = 0; i < log.Count; i++)
        {
            var evt = log[i];
            switch (evt.eventType)
            {
                case BattleEventType.RoundStart:
                    UpdateRoundLabel(evt.round);
                    yield return new WaitForSeconds(0.18f);
                    break;

                case BattleEventType.StunSkip:
                    if (unitViewsById.TryGetValue(evt.actorUnitId, out var stunnedView))
                    {
                        stunnedView.UpdateVitals(evt.actorRemainingHp, evt.actorRemainingShield, evt.actorRemainingRage, "CHOÁNG");
                        SpawnFloatingText(stunnedView.CardRect, "CHOÁNG!", new Color(1f, 0.85f, 0.25f, 1f));
                    }
                    yield return new WaitForSeconds(turnStepDelay * 0.7f);
                    break;

                case BattleEventType.StatusTick:
                    for (int h = 0; h < evt.hits.Count; h++)
                    {
                        var hit = evt.hits[h];
                        if (unitViewsById.TryGetValue(hit.targetUnitId, out var dotView))
                        {
                            dotView.UpdateVitals(hit.remainingHp, hit.remainingShield, hit.remainingRage, hit.killed ? "BẠI" : "THIÊU/ĐỘC");
                            dotView.PlayHitMotion();
                            SpawnFloatingText(dotView.transform as RectTransform, $"-{hit.damage}", new Color(1f, 0.45f, 0.15f, 1f), 54f);
                        }
                    }
                    yield return new WaitForSeconds(turnStepDelay * 0.7f);
                    break;

                case BattleEventType.SkillCast:
                    yield return PlaySkillCastRoutine(evt);
                    break;

                case BattleEventType.BattleEnd:
                    break;
            }
        }

        SnapToFinalState();
        yield return new WaitForSeconds(0.35f);
        FinishBattle();
    }

    private IEnumerator PlaySkillCastRoutine(BattleActionEvent evt)
    {
        unitViewsById.TryGetValue(evt.actorUnitId, out var actorView);
        bool isPlayerActor = !string.IsNullOrEmpty(evt.actorUnitId) && evt.actorUnitId.StartsWith("P_");

        if (evt.isRageSkill)
        {
            // Stage 1: Darken background + show dramatic Skill Name banner during charge-up, then clear as Stage 2 unleashes
            PlayCombatSfx(rageSkillSfx);

            if (actorView != null)
            {
                actorView.PlayRageChargeMotion(rageChargeDuration, isPlayerActor, chargeGlowSprite);
            }

            yield return PlayRageCutInRoutine(evt.skillName, isPlayerActor, rageChargeDuration);

            // Stage 2: Skill name finished -> screen brightens back & Rage attack unleashes!
            if (actorView != null)
            {
                actorView.PlayAttackMotion(isPlayerActor, 58f, 0.14f);
            }

            yield return FlyAttackEffectsAndImpact(actorView, evt, isPlayerActor, true);

            if (actorView != null)
            {
                actorView.UpdateVitals(evt.actorRemainingHp, evt.actorRemainingShield, evt.actorRemainingRage, evt.skillName);
                SpawnActorSelfEffects(actorView, evt);
            }

            ApplySkillHitsVisual(evt);
            yield return new WaitForSeconds(rageCastTailDuration);
        }
        else
        {
            // Normal attack: lunge + launch projectile silently; play sfxcombat ONLY when projectile touches enemy
            if (actorView != null)
            {
                actorView.PlayAttackMotion(isPlayerActor, 36f, 0.14f);
            }

            yield return FlyAttackEffectsAndImpact(actorView, evt, isPlayerActor, false);

            if (HasDamagingHit(evt))
            {
                PlayCombatSfx(normalAttackSfx, 0.28f);
            }

            if (actorView != null)
            {
                actorView.UpdateVitals(evt.actorRemainingHp, evt.actorRemainingShield, evt.actorRemainingRage, string.Empty);
                SpawnActorSelfEffects(actorView, evt);
            }

            ApplySkillHitsVisual(evt);
            yield return new WaitForSeconds(Mathf.Max(0.20f, turnStepDelay - projectileTravelDuration));
        }
    }

    private static bool HasDamagingHit(BattleActionEvent evt)
    {
        if (evt?.hits == null) return false;
        for (int i = 0; i < evt.hits.Count; i++)
        {
            if (evt.hits[i] != null && evt.hits[i].damage > 0) return true;
        }
        return false;
    }

    private void EnsureRagePresentation()
    {
        if (ragePresentationRoot != null) return;
        Transform parent = safeAreaRoot != null
            ? safeAreaRoot
            : (playerTeamRoot != null && playerTeamRoot.parent != null ? playerTeamRoot.parent.parent : transform);
        if (parent == null) return;

        ragePresentationRoot = new GameObject("RagePresentationRoot", typeof(RectTransform));
        var rootRt = ragePresentationRoot.GetComponent<RectTransform>();
        rootRt.SetParent(parent, false);
        rootRt.anchorMin = new Vector2(-0.25f, -0.25f);
        rootRt.anchorMax = new Vector2(1.25f, 1.25f);
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        // Place right above Battlefield (index 0) and below TopHUD / Popups
        Transform bf = parent.Find("Battlefield");
        int insertIdx = bf != null ? Mathf.Min(bf.GetSiblingIndex() + 1, parent.childCount - 1) : 1;
        rootRt.SetSiblingIndex(insertIdx);

        // Fullscreen dark backdrop dimming the arena behind the rage banner
        var dimGo = new GameObject("DarkBackdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var dimRt = dimGo.GetComponent<RectTransform>();
        dimRt.SetParent(rootRt, false);
        dimRt.anchorMin = Vector2.zero;
        dimRt.anchorMax = Vector2.one;
        dimRt.offsetMin = Vector2.zero;
        dimRt.offsetMax = Vector2.zero;
        rageBackdropImage = dimGo.GetComponent<Image>();
        rageBackdropImage.color = new Color(0f, 0f, 0f, 0f);
        rageBackdropImage.raycastTarget = false;

        // Dramatic horizontal cut-in ribbon across center of screen
        var bannerGo = new GameObject("SkillCutInBanner", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        rageBannerRect = bannerGo.GetComponent<RectTransform>();
        rageBannerRect.SetParent(rootRt, false);
        rageBannerRect.anchorMin = new Vector2(0f, 0.5f);
        rageBannerRect.anchorMax = new Vector2(1f, 0.5f);
        rageBannerRect.anchoredPosition = new Vector2(0f, 68f);
        rageBannerRect.sizeDelta = new Vector2(0f, 132f);
        var bannerBg = bannerGo.GetComponent<Image>();
        bannerBg.color = new Color(0.05f, 0.04f, 0.08f, 0.90f);
        bannerBg.raycastTarget = false;
        rageBannerGroup = bannerGo.GetComponent<CanvasGroup>();
        rageBannerGroup.alpha = 0f;
        rageBannerGroup.blocksRaycasts = false;
        rageBannerGroup.interactable = false;

        rageBannerTopLine = CreateBannerEdgeLine(rageBannerRect, "TopAccent", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2f), 4f);
        rageBannerBottomLine = CreateBannerEdgeLine(rageBannerRect, "BottomAccent", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 2f), 4f);

        var skillGo = new GameObject("SkillNameLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
        var skillRt = skillGo.GetComponent<RectTransform>();
        skillRt.SetParent(rageBannerRect, false);
        skillRt.anchorMin = new Vector2(0.06f, 0.12f);
        skillRt.anchorMax = new Vector2(0.94f, 0.88f);
        skillRt.offsetMin = Vector2.zero;
        skillRt.offsetMax = Vector2.zero;
        rageSkillNameLabel = skillGo.GetComponent<TextMeshProUGUI>();
        if (uiFont != null) rageSkillNameLabel.font = uiFont;
        rageSkillNameLabel.fontSize = 56f;
        rageSkillNameLabel.enableAutoSizing = true;
        rageSkillNameLabel.fontSizeMin = 30f;
        rageSkillNameLabel.fontSizeMax = 58f;
        rageSkillNameLabel.fontStyle = FontStyles.Bold;
        rageSkillNameLabel.alignment = TextAlignmentOptions.Center;
        rageSkillNameLabel.textWrappingMode = TextWrappingModes.NoWrap;
        rageSkillNameLabel.outlineWidth = 0.36f;
        rageSkillNameLabel.outlineColor = Color.black;
        rageSkillNameLabel.raycastTarget = false;

        ragePresentationRoot.SetActive(false);
    }

    private static Image CreateBannerEdgeLine(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, float height)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = new Vector2(0f, height);
        var img = go.GetComponent<Image>();
        img.raycastTarget = false;
        return img;
    }

    private void HideRagePresentation()
    {
        if (rageBackdropImage != null) rageBackdropImage.color = new Color(0f, 0f, 0f, 0f);
        if (rageBannerGroup != null) rageBannerGroup.alpha = 0f;
        if (ragePresentationRoot != null) ragePresentationRoot.SetActive(false);
    }

    private IEnumerator PlayRageCutInRoutine(string skillName, bool isPlayerActor, float duration)
    {
        EnsureRagePresentation();
        if (ragePresentationRoot == null)
        {
            yield return new WaitForSeconds(duration);
            yield break;
        }

        Color accent = isPlayerActor
            ? new Color(1f, 0.82f, 0.25f, 1f)
            : new Color(1f, 0.30f, 0.36f, 1f);
        if (rageBannerTopLine != null) rageBannerTopLine.color = accent;
        if (rageBannerBottomLine != null) rageBannerBottomLine.color = accent;
        if (rageSkillNameLabel != null)
        {
            rageSkillNameLabel.text = string.IsNullOrEmpty(skillName) ? "NỘ KHÍ BỘC PHÁT" : skillName.ToUpperInvariant();
            rageSkillNameLabel.color = isPlayerActor ? new Color(1f, 0.94f, 0.48f, 1f) : new Color(1f, 0.56f, 0.42f, 1f);
        }

        ragePresentationRoot.SetActive(true);
        float total = Mathf.Max(0.45f, duration);
        float fadeInDur = Mathf.Min(0.18f, total * 0.25f);
        float fadeOutDur = Mathf.Min(0.18f, total * 0.25f);
        float elapsed = 0f;

        while (elapsed < total)
        {
            elapsed += Time.deltaTime;
            float alpha = 1f;
            float scale = 1.02f;

            if (elapsed < fadeInDur)
            {
                float p = Mathf.Clamp01(elapsed / fadeInDur);
                float ease = 1f - Mathf.Pow(1f - p, 3f);
                alpha = ease;
                scale = Mathf.Lerp(1.34f, 1.0f, ease);
            }
            else if (elapsed > total - fadeOutDur)
            {
                float p = Mathf.Clamp01((total - elapsed) / fadeOutDur);
                alpha = p;
                scale = Mathf.Lerp(1.10f, 1.04f, p);
            }
            else
            {
                float midP = Mathf.Clamp01((elapsed - fadeInDur) / Mathf.Max(0.01f, total - fadeInDur - fadeOutDur));
                scale = Mathf.Lerp(1.0f, 1.04f, midP);
            }

            if (rageBackdropImage != null)
            {
                rageBackdropImage.color = new Color(0f, 0f, 0f, 0.84f * alpha);
            }
            if (rageBannerGroup != null)
            {
                rageBannerGroup.alpha = alpha;
            }
            if (rageBannerRect != null)
            {
                rageBannerRect.localScale = new Vector3(1f, scale, 1f);
            }
            yield return null;
        }

        HideRagePresentation();
    }

    private RectTransform EnsureFxLayer()
    {
        if (fxLayer != null) return fxLayer;

        Transform battlefield = playerTeamRoot != null ? playerTeamRoot.parent : transform;
        if (battlefield == null) return null;

        Transform existing = battlefield.Find("AttackFXLayer");
        if (existing != null)
        {
            fxLayer = existing as RectTransform;
            return fxLayer;
        }

        var go = new GameObject("AttackFXLayer", typeof(RectTransform));
        fxLayer = go.GetComponent<RectTransform>();
        fxLayer.SetParent(battlefield, false);
        fxLayer.anchorMin = Vector2.zero;
        fxLayer.anchorMax = Vector2.one;
        fxLayer.offsetMin = Vector2.zero;
        fxLayer.offsetMax = Vector2.zero;
        fxLayer.SetAsLastSibling();
        return fxLayer;
    }

    private Vector2 WorldToFxLocal(RectTransform layer, RectTransform targetRt)
    {
        if (layer == null || targetRt == null) return Vector2.zero;
        Vector3 worldPos = targetRt.TransformPoint(targetRt.rect.center);
        return layer.InverseTransformPoint(worldPos);
    }

    private IEnumerator FlyAttackEffectsAndImpact(BattleUnitView actorView, BattleActionEvent evt, bool isPlayerActor, bool isRage)
    {
        RectTransform layer = EnsureFxLayer();
        if (layer == null || actorView == null || evt.hits == null || evt.hits.Count == 0)
        {
            yield break;
        }

        Vector2 startPos = WorldToFxLocal(layer, actorView.CardRect);
        var targets = new List<Vector2>();
        bool anyDamage = HasDamagingHit(evt);

        for (int i = 0; i < evt.hits.Count; i++)
        {
            var hit = evt.hits[i];
            if (hit == null) continue;
            if (unitViewsById.TryGetValue(hit.targetUnitId, out var tView) && tView != null)
            {
                targets.Add(WorldToFxLocal(layer, tView.CardRect));
            }
        }

        if (targets.Count == 0)
        {
            yield break;
        }

        Sprite projSprite = isPlayerActor
            ? (allyAttackVfxSprite != null ? allyAttackVfxSprite : chargeGlowSprite)
            : (enemyAttackVfxSprite != null ? enemyAttackVfxSprite : chargeGlowSprite);
        Color projColor = !anyDamage
            ? new Color(0.35f, 0.95f, 0.55f, 1f)
            : (isPlayerActor
                ? (isRage ? new Color(1f, 0.82f, 0.24f, 1f) : new Color(0.45f, 0.90f, 1f, 1f))
                : new Color(1f, 0.36f, 0.24f, 1f));

        float sizePx = isRage ? 128f : 86f;
        var projectiles = new List<RectTransform>(targets.Count);

        for (int i = 0; i < targets.Count; i++)
        {
            var projGo = new GameObject(isRage ? "RageAttackVFX" : "NormalAttackVFX", typeof(RectTransform));
            var projRt = projGo.GetComponent<RectTransform>();
            projRt.SetParent(layer, false);
            projRt.sizeDelta = new Vector2(sizePx, sizePx);
            projRt.anchoredPosition = startPos;

            Vector2 dir = targets[i] - startPos;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            projRt.localRotation = Quaternion.Euler(0f, 0f, angle);

            var haloGo = new GameObject("Halo", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var haloRt = haloGo.GetComponent<RectTransform>();
            haloRt.SetParent(projRt, false);
            haloRt.anchorMin = new Vector2(-0.35f, -0.35f);
            haloRt.anchorMax = new Vector2(1.35f, 1.35f);
            haloRt.offsetMin = Vector2.zero;
            haloRt.offsetMax = Vector2.zero;
            var haloImg = haloGo.GetComponent<Image>();
            haloImg.sprite = chargeGlowSprite;
            haloImg.color = new Color(projColor.r, projColor.g, projColor.b, 0.85f);
            haloImg.raycastTarget = false;

            var coreGo = new GameObject("Core", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var coreRt = coreGo.GetComponent<RectTransform>();
            coreRt.SetParent(projRt, false);
            coreRt.anchorMin = Vector2.zero;
            coreRt.anchorMax = Vector2.one;
            coreRt.offsetMin = Vector2.zero;
            coreRt.offsetMax = Vector2.zero;
            var coreImg = coreGo.GetComponent<Image>();
            coreImg.sprite = projSprite;
            coreImg.color = projColor;
            coreImg.preserveAspect = true;
            coreImg.raycastTarget = false;

            projectiles.Add(projRt);
            activeFxObjects.Add(projGo);
        }

        float dur = Mathf.Max(0.10f, projectileTravelDuration);
        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float p = Mathf.Clamp01(elapsed / dur);
            float ease = p * p * (3f - 2f * p);

            for (int i = 0; i < projectiles.Count; i++)
            {
                if (projectiles[i] == null) continue;
                Vector2 pos = Vector2.Lerp(startPos, targets[i], ease);
                float arc = Mathf.Sin(p * Mathf.PI) * (isRage ? 42f : 22f) * (i % 2 == 0 ? 1f : -1f);
                pos.x += arc;
                projectiles[i].anchoredPosition = pos;
                float s = isRage ? Mathf.Lerp(0.85f, 1.25f, p) : Mathf.Lerp(0.8f, 1.1f, p);
                projectiles[i].localScale = Vector3.one * s;
            }
            yield return null;
        }

        // Arrived at target -> clean up projectiles & trigger Impact Burst
        for (int i = 0; i < projectiles.Count; i++)
        {
            if (projectiles[i] != null)
            {
                activeFxObjects.Remove(projectiles[i].gameObject);
                Destroy(projectiles[i].gameObject);
            }
            SpawnImpactBurst(layer, targets[i], projColor, isRage);
        }
    }

    private void SpawnImpactBurst(RectTransform layer, Vector2 pos, Color burstColor, bool isRage)
    {
        var burstGo = new GameObject(isRage ? "RageImpactBurst" : "NormalImpactBurst", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var rt = burstGo.GetComponent<RectTransform>();
        rt.SetParent(layer, false);
        rt.anchoredPosition = pos;
        float baseSize = isRage ? 240f : 155f;
        rt.sizeDelta = new Vector2(baseSize, baseSize);

        var img = burstGo.GetComponent<Image>();
        img.sprite = chargeGlowSprite;
        img.color = Color.white;
        img.raycastTarget = false;

        activeFxObjects.Add(burstGo);
        StartCoroutine(AnimateImpactBurst(rt, img, burstColor, isRage));
    }

    private IEnumerator AnimateImpactBurst(RectTransform rt, Image img, Color burstColor, bool isRage)
    {
        float dur = isRage ? 0.34f : 0.22f;
        float t = 0f;
        while (t < dur && rt != null && img != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / dur);
            float scale = Mathf.Lerp(0.45f, isRage ? 1.85f : 1.45f, 1f - Mathf.Pow(1f - p, 2f));
            rt.localScale = Vector3.one * scale;
            Color c = Color.Lerp(Color.white, burstColor, Mathf.Min(1f, p * 2f));
            c.a = Mathf.Lerp(0.95f, 0f, p);
            img.color = c;
            yield return null;
        }

        if (rt != null)
        {
            activeFxObjects.Remove(rt.gameObject);
            Destroy(rt.gameObject);
        }
    }

    private void SpawnActorSelfEffects(BattleUnitView actorView, BattleActionEvent evt)
    {
        if (evt.actorHealed > 0)
        {
            SpawnFloatingText(actorView.transform as RectTransform, $"+{evt.actorHealed}", new Color(0.3f, 0.95f, 0.45f, 1f), 52f, 25f);
        }
        if (evt.actorShieldGained > 0)
        {
            SpawnFloatingText(actorView.transform as RectTransform, $"+Khiên {evt.actorShieldGained}", new Color(0.42f, 0.90f, 1f, 1f), 42f, 25f);
        }
    }

    private void ApplySkillHitsVisual(BattleActionEvent evt)
    {
        for (int i = 0; i < evt.hits.Count; i++)
        {
            var hit = evt.hits[i];
            if (!unitViewsById.TryGetValue(hit.targetUnitId, out var targetView))
            {
                continue;
            }

            string badge = hit.killed ? "BẠI" : EffectToShortLabel(hit.appliedEffect);
            targetView.UpdateVitals(hit.remainingHp, hit.remainingShield, hit.remainingRage, badge);

            RectTransform slotRt = targetView.transform as RectTransform;
            if (hit.damage > 0)
            {
                targetView.PlayHitMotion();
                Color dmgColor = hit.isCrit ? new Color(1f, 0.26f, 0.10f, 1f) : new Color(1f, 0.96f, 0.88f, 1f);
                string dmgTxt = hit.isCrit ? $"BẠO -{hit.damage}!" : $"-{hit.damage}";
                SpawnFloatingText(slotRt, dmgTxt, dmgColor, hit.isCrit ? 70f : 56f, 30f, hit.isCrit ? 1.50f : 1.32f);
            }
            else if (hit.healed > 0)
            {
                SpawnFloatingText(slotRt, $"+{hit.healed}", new Color(0.30f, 0.95f, 0.45f, 1f), 52f, 30f);
            }
            else if (hit.shieldGained > 0)
            {
                SpawnFloatingText(slotRt, $"+Khiên {hit.shieldGained}", new Color(0.42f, 0.90f, 1f, 1f), 42f, 30f);
            }
            else if (hit.appliedEffect == SkillEffectType.AttackBuff)
            {
                SpawnFloatingText(slotRt, "+CÔNG", new Color(1f, 0.78f, 0.25f, 1f), 42f, 30f);
            }
        }
    }

    private void SnapToFinalState()
    {
        if (currentOutcome == null) return;
        UpdateRoundLabel(Mathf.Max(1, currentOutcome.roundsPlayed));

        for (int i = 0; i < currentOutcome.finalPlayerUnits.Count; i++)
        {
            var u = currentOutcome.finalPlayerUnits[i];
            if (unitViewsById.TryGetValue(u.unitId, out var view))
            {
                view.UpdateVitals(u.currentHp, u.shieldAmount, u.currentRage, u.IsAlive ? string.Empty : "BẠI");
            }
        }
        for (int i = 0; i < currentOutcome.finalEnemyUnits.Count; i++)
        {
            var u = currentOutcome.finalEnemyUnits[i];
            if (unitViewsById.TryGetValue(u.unitId, out var view))
            {
                view.UpdateVitals(u.currentHp, u.shieldAmount, u.currentRage, u.IsAlive ? string.Empty : "BẠI");
            }
        }
    }

    private void FinishBattle()
    {
        if (battleFinished) return;
        battleFinished = true;
        StopCombatAudioAndCharges();

        if (!rewardsApplied && currentOutcome != null && currentOutcome.playerWon)
        {
            rewardsApplied = true;
            BattleSimulation.ApplyOutcome(currentOutcome);
        }

        PopulateResultPopup();
        if (sceneUI != null)
        {
            sceneUI.ShowBattleResult(currentOutcome);
        }
    }

    private void PopulateResultPopup()
    {
        if (currentOutcome == null) return;

        if (resultTitleText != null)
        {
            resultTitleText.text = currentOutcome.totalPlayers <= 0
                ? "Chưa Xếp Tướng"
                : (currentOutcome.playerWon ? "Chiến Thắng" : "Thất Bại");
            resultTitleText.color = currentOutcome.playerWon
                ? new Color(1f, 0.88f, 0.42f, 1f)
                : new Color(0.92f, 0.36f, 0.34f, 1f);
        }

        if (starContainer != null)
        {
            int childCount = starContainer.childCount;
            if (unlitStarSprites.Count != childCount)
            {
                unlitStarSprites.Clear();
                for (int i = 0; i < childCount; i++)
                {
                    var img = starContainer.GetChild(i).GetComponent<Image>();
                    unlitStarSprites.Add(img != null ? img.sprite : null);
                }
            }

            Sprite goldStar = db != null ? db.litStarSprite : null;
            for (int i = 0; i < childCount; i++)
            {
                var img = starContainer.GetChild(i).GetComponent<Image>();
                if (img != null)
                {
                    bool lit = currentOutcome.playerWon && i < currentOutcome.stars;
                    if (lit)
                    {
                        if (goldStar != null) img.sprite = goldStar;
                        img.color = goldStar != null ? Color.white : new Color(1f, 0.85f, 0.15f, 1f);
                    }
                    else
                    {
                        if (i < unlitStarSprites.Count && unlitStarSprites[i] != null)
                        {
                            img.sprite = unlitStarSprites[i];
                        }
                        img.color = new Color(0.55f, 0.55f, 0.58f, 0.75f);
                    }
                }
            }
        }

        PopulateRewards();
    }

    private void PopulateRewards()
    {
        for (int i = 0; i < spawnedRewardSlots.Count; i++)
        {
            if (spawnedRewardSlots[i] != null) Destroy(spawnedRewardSlots[i]);
        }
        spawnedRewardSlots.Clear();

        if (rewardGrid == null || currentOutcome == null || !currentOutcome.playerWon)
        {
            return;
        }

        var hlg = rewardGrid.GetComponent<HorizontalLayoutGroup>();
        if (hlg != null)
        {
            hlg.spacing = 36f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
        }

        Sprite frameSprite = db != null && db.rarityConfig != null
            ? db.rarityConfig.GetConfig(HeroRarity.R)?.itemFrameSprite
            : null;

        if (currentOutcome.expReward > 0)
        {
            CreateRewardSlot(frameSprite, null, $"+{currentOutcome.expReward}", "EXP");
        }

        if (currentOutcome.itemRewards != null)
        {
            for (int i = 0; i < currentOutcome.itemRewards.Count; i++)
            {
                var entry = currentOutcome.itemRewards[i];
                if (entry == null || entry.quantity <= 0) continue;
                if (entry.itemId != "item_exp_pill" && entry.itemId != "item_break_stone") continue;
                var item = db != null ? db.GetItem(entry.itemId) : null;
                CreateRewardSlot(frameSprite, item != null ? item.icon : null,
                    $"x{PlayerData.FormatCompactNumber(entry.quantity)}", item != null ? item.itemName : entry.itemId);
            }
        }
    }

    private void CreateRewardSlot(Sprite frameSprite, Sprite iconSprite, string amountText, string fallbackLabel)
    {
        var slotGo = new GameObject($"Reward_{fallbackLabel}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
        slotGo.transform.SetParent(rewardGrid, false);

        var slotRt = slotGo.GetComponent<RectTransform>();
        slotRt.sizeDelta = new Vector2(165f, 165f);

        var le = slotGo.GetComponent<LayoutElement>();
        le.preferredWidth = 165f;
        le.preferredHeight = 165f;

        var bg = slotGo.GetComponent<Image>();
        bg.sprite = frameSprite;
        bg.color = frameSprite != null ? Color.white : new Color(0.22f, 0.20f, 0.28f, 0.9f);
        bg.preserveAspect = true;

        if (iconSprite != null)
        {
            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.SetParent(slotGo.transform, false);
            iconRt.anchorMin = new Vector2(0.12f, 0.20f);
            iconRt.anchorMax = new Vector2(0.88f, 0.90f);
            iconRt.offsetMin = Vector2.zero;
            iconRt.offsetMax = Vector2.zero;
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = iconSprite;
            iconImg.preserveAspect = true;
        }
        else
        {
            var badgeGo = new GameObject("BadgeLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            var badgeRt = badgeGo.GetComponent<RectTransform>();
            badgeRt.SetParent(slotGo.transform, false);
            badgeRt.anchorMin = new Vector2(0.10f, 0.34f);
            badgeRt.anchorMax = new Vector2(0.90f, 0.88f);
            badgeRt.offsetMin = Vector2.zero;
            badgeRt.offsetMax = Vector2.zero;
            var badgeTmp = badgeGo.GetComponent<TextMeshProUGUI>();
            if (uiFont != null) badgeTmp.font = uiFont;
            badgeTmp.text = fallbackLabel;
            badgeTmp.fontSize = 38f;
            badgeTmp.fontStyle = FontStyles.Bold;
            badgeTmp.alignment = TextAlignmentOptions.Center;
            badgeTmp.color = new Color(1f, 0.84f, 0.20f, 1f);
            badgeTmp.outlineWidth = 0.28f;
            badgeTmp.outlineColor = Color.black;
        }

        var txtGo = new GameObject("Amount", typeof(RectTransform), typeof(TextMeshProUGUI));
        var txtRt = txtGo.GetComponent<RectTransform>();
        txtRt.SetParent(slotGo.transform, false);
        txtRt.anchorMin = new Vector2(0f, 0f);
        txtRt.anchorMax = new Vector2(1f, 0.34f);
        txtRt.offsetMin = Vector2.zero;
        txtRt.offsetMax = Vector2.zero;
        var tmp = txtGo.GetComponent<TextMeshProUGUI>();
        if (uiFont != null) tmp.font = uiFont;
        tmp.text = amountText;
        tmp.fontSize = 28f;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 18f;
        tmp.fontSizeMax = 30f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.outlineWidth = 0.28f;
        tmp.outlineColor = Color.black;

        spawnedRewardSlots.Add(slotGo);
    }

    private void SpawnFloatingText(
        RectTransform targetRect,
        string text,
        Color color,
        float fontSize = 54f,
        float startYOffset = 30f,
        float popScale = 1.30f)
    {
        if (targetRect == null || string.IsNullOrEmpty(text)) return;

        var go = new GameObject("FloatingDmg", typeof(RectTransform), typeof(TextMeshProUGUI));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(targetRect, false);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, startYOffset);
        rt.sizeDelta = new Vector2(310f, 100f);
        rt.SetAsLastSibling();

        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (uiFont != null) tmp.font = uiFont;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 22f;
        tmp.fontSizeMax = Mathf.Max(22f, fontSize);
        tmp.fontStyle = FontStyles.Bold;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.outlineWidth = 0.34f;
        tmp.outlineColor = Color.black;
        tmp.raycastTarget = false;

        StartCoroutine(AnimateFloatingText(rt, tmp, popScale));
    }

    private static IEnumerator AnimateFloatingText(RectTransform rt, TextMeshProUGUI tmp, float popScale)
    {
        float dur = 0.78f;
        float t = 0f;
        Vector2 start = rt.anchoredPosition;
        Color baseColor = tmp.color;

        while (t < dur && rt != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / dur);
            float scale = p < 0.16f
                ? Mathf.Lerp(popScale, 1.0f, p / 0.16f)
                : 1.0f;
            rt.localScale = Vector3.one * scale;
            rt.anchoredPosition = start + new Vector2(0f, 76f * p);
            baseColor.a = p > 0.65f ? Mathf.Lerp(1f, 0f, (p - 0.65f) / 0.35f) : 1f;
            tmp.color = baseColor;
            yield return null;
        }

        if (rt != null) Destroy(rt.gameObject);
    }

    private void UpdateRoundLabel(int round)
    {
        if (roundText != null)
        {
            roundText.text = $"Hiệp {Mathf.Clamp(round, 1, BattleSimulation.MaxRounds)}/{BattleSimulation.MaxRounds}";
        }
    }

    private static string EffectToShortLabel(SkillEffectType effect)
    {
        return effect switch
        {
            SkillEffectType.Stun => "CHOÁNG",
            SkillEffectType.Burn => "THIÊU ĐỐT",
            SkillEffectType.Poison => "TRÚNG ĐỘC",
            SkillEffectType.DefenseBreak => "PHÁ GIÁP",
            SkillEffectType.AttackBuff => "+CÔNG",
            SkillEffectType.Shield => "KHIÊN",
            SkillEffectType.RageDrain => "-NỘ",
            _ => string.Empty
        };
    }
}
