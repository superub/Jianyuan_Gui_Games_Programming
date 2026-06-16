using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class FallenKnightBoss : MonoBehaviour
{
    [Header("Identity")]
    public string bossName = "Fallen Knight";

    public string questBossId = "fallen_knight";

    [Header("Stats")]
    public int maxHealth = 30;
    public float maxPoise = 80f;
    [Range(0.1f, 0.9f)] public float phase2HealthRatio = 0.5f;
    public float phaseTransitionDuration = 1.4f;
    public float deathDestroyDelay = 1.4f;

    [Header("Movement")]
    public float phase1MoveSpeed = 2.2f;
    public float phase2MoveSpeed = 2.9f;
    public float engageRange = 10f;
    public float preferredAttackRange = 1.45f;
    public float stopDistance = 1.05f;
    public bool startFacingRight = false;
    public bool flipSpriteToFaceDirection = true;
    public LayerMask obstacleLayers;

    [Header("Phase 1 Attacks")]
    public float attack1Cooldown = 1.25f;
    public float attack1Duration = 0.75f;
    public float attack1HitTime = 0.32f;
    public int attack1Damage = 2;
    public Vector2 attack1BoxSize = new Vector2(1.45f, 1f);
    public Vector2 attack1BoxOffset = new Vector2(0.95f, 0.05f);

    [Header("Dodge Attack")]
    public float dodgeAttackCooldown = 3.5f;
    public float dodgeAttackDuration = 0.9f;
    public float dodgeAttackHitTime = 0.5f;
    public float dodgeAttackDashSpeed = 4.6f;
    public int dodgeAttackDamage = 2;
    public Vector2 dodgeAttackBoxSize = new Vector2(1.35f, 1f);
    public Vector2 dodgeAttackBoxOffset = new Vector2(0.9f, 0.05f);

    [Header("Phase 2 Attacks")]
    public float phase2Attack1Cooldown = 0.95f;
    public float phase2Attack1Duration = 0.7f;
    public float phase2Attack1HitTime = 0.26f;
    public int phase2Attack1Damage = 3;
    public Vector2 phase2Attack1BoxSize = new Vector2(1.6f, 1.05f);
    public Vector2 phase2Attack1BoxOffset = new Vector2(1.05f, 0.05f);

    public float phase2TripleAttackCooldown = 4.2f;
    public float phase2TripleAttackDuration = 1.65f;
    public float[] phase2TripleHitTimes = { 0.28f, 0.78f, 1.22f };
    public int phase2TripleAttackDamage = 2;
    public Vector2 phase2TripleAttackBoxSize = new Vector2(1.7f, 1.05f);
    public Vector2 phase2TripleAttackBoxOffset = new Vector2(1.05f, 0.05f);

    public float phase2AoeCooldown = 7f;
    public float phase2AoeDuration = 1.55f;
    public float phase2AoeHitTime = 1.05f;
    public int phase2AoeDamage = 4;
    public float phase2AoeRadius = 2.6f;
    [Tooltip("Use the boss collider bottom-center as the AOE origin. This matches Bottom Center sprite pivots.")]
    public bool phase2AoeOriginAtBodyBottomCenter = true;
    public Vector2 phase2AoeCenterOffset = Vector2.zero;
    public bool phase2AoeOffsetFollowsFacing = false;

    [Header("Phase 2 AOE VFX")]
    public GameObject phase2AoeVfxPrefab;
    public float phase2AoeVfxLifetime = 1.6f;
    public bool scaleAoeVfxToDamageRadius = true;
    public float phase2AoeVfxBaseDiameter = 1f;
    public Vector3 phase2AoeVfxScaleMultiplier = Vector3.one;

    [Header("Cutscenes")]
    public Texture2D preBossCg;
    public Texture2D victoryCg;
    public bool playPreBossCg = true;
    public bool playVictoryCg = true;

    [Header("Audio")]
    public AudioClip bossMusic;
    public bool switchToBossMusicOnEngage = true;
    public bool restoreSceneMusicOnDeath = true;

    [Header("Reaction")]
    public float hurtStateDuration = 0.22f;
    public float poiseRegenDelay = 1.5f;
    public float poiseRegenPerSecond = 14f;
    public float poiseBreakVulnerabilityDuration = 10f;
    public bool showPoiseBar = false;
    public bool showPoiseBarWhenFull = false;
    public Vector3 poiseBarWorldOffset = new Vector3(0f, 1.1f, 0f);
    public float poiseBarVisibleDuration = 2f;
    public Color hurtColor = new Color(1f, 0.45f, 0.45f, 1f);
    public float hurtFlashDuration = 0.12f;
    public Color deathTintMultiplier = new Color(1f, 0.55f, 0.55f, 1f);

    [Header("Debug")]
    public bool alwaysShowDebugGizmos = false;
    public Color attackGizmoColor = Color.red;
    public Color engageGizmoColor = new Color(1f, 0.75f, 0.2f, 0.9f);
    public Color aoeGizmoColor = new Color(1f, 0.25f, 0.05f, 0.7f);

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public float CurrentPoise => currentPoise;
    public float MaxPoise => Mathf.Max(1f, maxPoise);
    public bool IsPhase2 => isPhase2;
    public BossState CurrentState => currentState;
    public bool IsDead => currentState == BossState.Death;

    private int currentHealth;
    private float currentPoise;
    private Rigidbody2D rb;
    private BoxCollider2D bodyCollider;
    private SpriteRenderer spriteRenderer;
    private SpriteVisualEffects visualEffects;
    private BossAnimatorSync animatorSync;
    private Transform player;
    private PlayerHealth playerHealth;
    private BossState currentState;
    private bool isPhase2;
    private bool facingRight;
    private float stateEndTime;
    private float nextAttack1Time;
    private float nextDodgeAttackTime;
    private float nextTripleAttackTime;
    private float nextAoeTime;
    private float actionStartTime;
    private bool actionHitApplied;
    private int nextComboHitIndex;
    private float poiseRegenBlockedUntil;
    private float poiseBreakWindowEndsAt;
    private float poiseBarVisibleUntil;
    private GameObject activeAoeVfx;
    private bool preBossCgPlayed;
    private bool preBossCgPlaying;
    private bool bossMusicStarted;

    private static readonly string[] PreBossCgPages =
    {
        "The air ahead begins to burn, as if an old suit of armor is breathing in the dark.",
        "The Ashen Knight was once the village's guardian. Now he is the source of every monster that crawls back from the ash.",
        "Check your health, stamina, and mana. Break his poise and strike the opening; if the fire rises, leave the center at once."
    };

    private static readonly string[] VictoryCgPages =
    {
        "When the knight falls, the ash does not vanish at once. It drifts slowly back to the ground, as if it has finally found a place to rest.",
        "The village is still broken, and the lost will not return. But the monsters' growls fade into the distance, and the flame before the statue burns quietly for the first time.",
        "You have fulfilled this village's fate. Ash is no longer only a curse; it can also mark the beginning of rebirth."
    };

    private void Reset()
    {
        int groundLayer = LayerMask.NameToLayer("Ground");
        if (groundLayer >= 0)
        {
            obstacleLayers = 1 << groundLayer;
        }
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<BoxCollider2D>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        visualEffects = SpriteVisualEffects.GetOrAdd(gameObject);
        animatorSync = GetComponent<BossAnimatorSync>();
        currentHealth = Mathf.Max(1, maxHealth);
        currentPoise = MaxPoise;
        facingRight = startFacingRight;
        ApplyFacingVisual();
        SetState(BossState.Idle);
    }

    private void Start()
    {
        FindPlayer();
    }

    private void Update()
    {
        if (IsDead)
        {
            return;
        }

        EnsurePlayerReference();
        RegeneratePoise();

        if (preBossCgPlaying || CgCutscenePlayer.IsPlaying)
        {
            StopHorizontalMovement();
            return;
        }

        UpdateState();
    }

    private void FixedUpdate()
    {
        if (IsDead)
        {
            StopHorizontalMovement();
            return;
        }

        if (currentState == BossState.Run || currentState == BossState.Phase2Run)
        {
            UpdateRunMovement();
            return;
        }

        if (currentState == BossState.DodgeAttack || currentState == BossState.Phase2DodgeAttack)
        {
            rb.velocity = new Vector2(GetFacingSign() * dodgeAttackDashSpeed, rb.velocity.y);
            return;
        }

        StopHorizontalMovement();
    }

    public void TakeDamage(int damage, float poiseDamage = 0f)
    {
        if (damage <= 0 || IsDead || currentState == BossState.PhaseTransition)
        {
            return;
        }

        currentHealth = Mathf.Max(0, currentHealth - damage);
        bool shouldEnterHurt = ReducePoise(poiseDamage);
        visualEffects?.PlayColorFlash(hurtColor, hurtFlashDuration);

        if (currentHealth <= 0)
        {
            EnterDeath();
            return;
        }

        if (!isPhase2 && currentHealth <= Mathf.CeilToInt(maxHealth * phase2HealthRatio))
        {
            BeginPhaseTransition();
            return;
        }

        if (shouldEnterHurt)
        {
            SetState(isPhase2 ? BossState.Phase2Hurt : BossState.Hurt, hurtStateDuration);
        }
    }

    private bool ReducePoise(float amount)
    {
        amount = Mathf.Max(0f, amount);
        if (amount <= 0f)
        {
            return IsPoiseBreakWindowActive();
        }

        bool wasBroken = IsPoiseBreakWindowActive();
        if (wasBroken)
        {
            poiseBarVisibleUntil = Time.time + Mathf.Max(0.1f, poiseBarVisibleDuration);
            return true;
        }

        currentPoise = Mathf.Clamp(currentPoise - amount, 0f, MaxPoise);
        bool brokePoiseNow = !wasBroken && currentPoise <= 0f;
        if (brokePoiseNow)
        {
            BreakPoise();
        }
        else if (!wasBroken)
        {
            poiseRegenBlockedUntil = Time.time + Mathf.Max(0f, poiseRegenDelay);
        }

        poiseBarVisibleUntil = Time.time + Mathf.Max(0.1f, poiseBarVisibleDuration);
        return brokePoiseNow || IsPoiseBreakWindowActive();
    }

    private void BreakPoise()
    {
        poiseBreakWindowEndsAt = Time.time + Mathf.Max(0f, poiseBreakVulnerabilityDuration);
        poiseRegenBlockedUntil = 0f;
        poiseBarVisibleUntil = Time.time + Mathf.Max(0.1f, poiseBarVisibleDuration);
    }

    private bool IsPoiseBreakWindowActive()
    {
        return Time.time < poiseBreakWindowEndsAt;
    }

    private void RegeneratePoise()
    {
        if (currentPoise >= MaxPoise || Time.time < poiseRegenBlockedUntil || poiseRegenPerSecond <= 0f)
        {
            return;
        }

        currentPoise = Mathf.Min(MaxPoise, currentPoise + poiseRegenPerSecond * Time.deltaTime);
    }

    private void UpdateState()
    {
        switch (currentState)
        {
            case BossState.Hurt:
            case BossState.Phase2Hurt:
            case BossState.PhaseTransition:
                if (Time.time >= stateEndTime)
                {
                    EvaluateDefaultState();
                }

                break;
            case BossState.Attack1:
                UpdateSingleHitAttack(attack1HitTime, attack1Damage, attack1BoxSize, attack1BoxOffset);
                break;
            case BossState.DodgeAttack:
                UpdateSingleHitAttack(dodgeAttackHitTime, dodgeAttackDamage, dodgeAttackBoxSize, dodgeAttackBoxOffset);
                break;
            case BossState.Phase2Attack1:
                UpdateSingleHitAttack(phase2Attack1HitTime, phase2Attack1Damage, phase2Attack1BoxSize, phase2Attack1BoxOffset);
                break;
            case BossState.Phase2DodgeAttack:
                UpdateSingleHitAttack(dodgeAttackHitTime, dodgeAttackDamage, dodgeAttackBoxSize, dodgeAttackBoxOffset);
                break;
            case BossState.Phase2TripleAttack:
                UpdateTripleAttack();
                break;
            case BossState.Phase2AoeAttack:
                UpdateAoeAttack();
                break;
            case BossState.Idle:
            case BossState.Run:
            case BossState.Phase2Idle:
            case BossState.Phase2Run:
            default:
                EvaluateDefaultState();
                break;
        }
    }

    private void EvaluateDefaultState()
    {
        if (!HasValidPlayer() || !IsPlayerInsideEngageRange())
        {
            SetState(isPhase2 ? BossState.Phase2Idle : BossState.Idle);
            return;
        }

        if (TryPlayPreBossCg())
        {
            return;
        }

        TryStartBossMusic();
        FacePlayer();
        float distance = Vector2.Distance(transform.position, player.position);
        if (TryStartAttack(distance))
        {
            return;
        }

        SetState(isPhase2 ? BossState.Phase2Run : BossState.Run);
    }

    private bool TryStartAttack(float distance)
    {
        if (isPhase2)
        {
            if (Time.time >= nextAoeTime && distance <= phase2AoeRadius * 0.9f)
            {
                BeginAction(BossState.Phase2AoeAttack, phase2AoeDuration);
                nextAoeTime = Time.time + phase2AoeCooldown;
                return true;
            }

            if (Time.time >= nextTripleAttackTime && distance <= preferredAttackRange + 0.55f)
            {
                BeginAction(BossState.Phase2TripleAttack, phase2TripleAttackDuration);
                nextTripleAttackTime = Time.time + phase2TripleAttackCooldown;
                return true;
            }

            if (Time.time >= nextDodgeAttackTime && distance <= preferredAttackRange + 1.2f)
            {
                BeginAction(BossState.Phase2DodgeAttack, dodgeAttackDuration);
                nextDodgeAttackTime = Time.time + dodgeAttackCooldown * 0.85f;
                return true;
            }

            if (Time.time >= nextAttack1Time && distance <= preferredAttackRange)
            {
                BeginAction(BossState.Phase2Attack1, phase2Attack1Duration);
                nextAttack1Time = Time.time + phase2Attack1Cooldown;
                return true;
            }
        }
        else
        {
            if (Time.time >= nextDodgeAttackTime && distance <= preferredAttackRange + 0.9f)
            {
                BeginAction(BossState.DodgeAttack, dodgeAttackDuration);
                nextDodgeAttackTime = Time.time + dodgeAttackCooldown;
                return true;
            }

            if (Time.time >= nextAttack1Time && distance <= preferredAttackRange)
            {
                BeginAction(BossState.Attack1, attack1Duration);
                nextAttack1Time = Time.time + attack1Cooldown;
                return true;
            }
        }

        return false;
    }

    private void BeginAction(BossState state, float duration)
    {
        actionStartTime = Time.time;
        actionHitApplied = false;
        nextComboHitIndex = 0;
        SetState(state, duration);

        if (state == BossState.Phase2AoeAttack)
        {
            SpawnAoeVfx();
        }
    }

    private void UpdateSingleHitAttack(float hitTime, int damage, Vector2 boxSize, Vector2 boxOffset)
    {
        if (!actionHitApplied && Time.time - actionStartTime >= hitTime)
        {
            actionHitApplied = true;
            ApplyBoxDamage(damage, boxSize, boxOffset);
        }

        if (Time.time >= stateEndTime)
        {
            EvaluateDefaultState();
        }
    }

    private void UpdateTripleAttack()
    {
        while (phase2TripleHitTimes != null
            && nextComboHitIndex < phase2TripleHitTimes.Length
            && Time.time - actionStartTime >= phase2TripleHitTimes[nextComboHitIndex])
        {
            nextComboHitIndex++;
            ApplyBoxDamage(phase2TripleAttackDamage, phase2TripleAttackBoxSize, phase2TripleAttackBoxOffset);
        }

        if (Time.time >= stateEndTime)
        {
            EvaluateDefaultState();
        }
    }

    private void UpdateAoeAttack()
    {
        if (!actionHitApplied && Time.time - actionStartTime >= phase2AoeHitTime)
        {
            actionHitApplied = true;
            ApplyAoeDamage();
        }

        if (Time.time >= stateEndTime)
        {
            EvaluateDefaultState();
        }
    }

    private void BeginPhaseTransition()
    {
        isPhase2 = true;
        nextAttack1Time = Time.time + 0.5f;
        nextDodgeAttackTime = Time.time + 1f;
        nextTripleAttackTime = Time.time + 1.6f;
        nextAoeTime = Time.time + 2.4f;
        SetState(BossState.PhaseTransition, phaseTransitionDuration);
    }

    private void EnterDeath()
    {
        currentHealth = 0;
        SetState(BossState.Death);
        QuestEvents.ReportBossDefeated(questBossId);
        StopHorizontalMovement();
        visualEffects?.ApplyBaseColorMultiplier(deathTintMultiplier);

        if (activeAoeVfx != null)
        {
            Destroy(activeAoeVfx);
            activeAoeVfx = null;
        }

        if (restoreSceneMusicOnDeath)
        {
            AudioMusicManager.PlaySceneMusic();
        }

        if (bodyCollider != null)
        {
            bodyCollider.enabled = false;
        }

        if (rb != null)
        {
            rb.velocity = Vector2.zero;
            rb.simulated = false;
        }

        EnemyLootDropper lootDropper = GetComponent<EnemyLootDropper>();
        if (lootDropper != null && lootDropper.HasConfiguredDrops)
        {
            lootDropper.DropLoot();
        }

        Destroy(gameObject, Mathf.Max(0f, deathDestroyDelay));

        if (playVictoryCg && victoryCg != null)
        {
            CgCutscenePlayer.Play(
                victoryCg,
                "After the Embers",
                "Act III: The Village Hears the Wind Again",
                VictoryCgPages,
                null,
                true);
        }
    }

    private bool TryPlayPreBossCg()
    {
        if (!playPreBossCg || preBossCgPlayed || preBossCg == null)
        {
            return false;
        }

        preBossCgPlayed = true;
        preBossCgPlaying = true;
        StopHorizontalMovement();
        SetState(isPhase2 ? BossState.Phase2Idle : BossState.Idle);

        CgCutscenePlayer.Play(
            preBossCg,
            "Before the Ashen Knight",
            "The Fire Beyond the Door Still Burns",
            PreBossCgPages,
            OnPreBossCgComplete,
            true);

        return true;
    }

    private void OnPreBossCgComplete()
    {
        preBossCgPlaying = false;
        TryStartBossMusic();
        nextAttack1Time = Time.time + 0.45f;
        nextDodgeAttackTime = Time.time + 0.85f;
        nextTripleAttackTime = Time.time + 1.2f;
        nextAoeTime = Time.time + 1.5f;
    }

    private void TryStartBossMusic()
    {
        if (bossMusicStarted || !switchToBossMusicOnEngage)
        {
            return;
        }

        bossMusicStarted = true;
        AudioMusicManager.PlayBossMusic(bossMusic);
    }

    private void UpdateRunMovement()
    {
        if (!HasValidPlayer())
        {
            StopHorizontalMovement();
            return;
        }

        float distanceX = player.position.x - transform.position.x;
        float absoluteDistanceX = Mathf.Abs(distanceX);
        if (absoluteDistanceX <= stopDistance)
        {
            StopHorizontalMovement();
            return;
        }

        FaceDirection(Mathf.Sign(distanceX));
        float speed = isPhase2 ? phase2MoveSpeed : phase1MoveSpeed;
        rb.velocity = new Vector2(GetFacingSign() * speed, rb.velocity.y);
    }

    private void ApplyBoxDamage(int damage, Vector2 boxSize, Vector2 boxOffset)
    {
        Vector2 center = GetAttackBoxCenter(boxOffset);
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, boxSize, 0f);
        ApplyDamageToFirstPlayer(hits, damage);
    }

    private void ApplyAoeDamage()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(GetAoeCenter(), phase2AoeRadius);
        ApplyDamageToFirstPlayer(hits, phase2AoeDamage);
    }

    private void SpawnAoeVfx()
    {
        if (phase2AoeVfxPrefab == null)
        {
            return;
        }

        if (activeAoeVfx != null)
        {
            Destroy(activeAoeVfx);
        }

        activeAoeVfx = Instantiate(phase2AoeVfxPrefab, GetAoeCenter(), Quaternion.identity);
        activeAoeVfx.transform.localScale = GetAoeVfxScale();

        BossAoeVfx aoeVfx = activeAoeVfx.GetComponent<BossAoeVfx>();
        if (aoeVfx == null)
        {
            aoeVfx = activeAoeVfx.AddComponent<BossAoeVfx>();
        }

        aoeVfx.Play(GetAoeVfxLifetime());
    }

    private static void ApplyDamageToFirstPlayer(Collider2D[] hits, int damage)
    {
        foreach (Collider2D hit in hits)
        {
            PlayerHealth hitPlayerHealth = hit.GetComponent<PlayerHealth>();
            if (hitPlayerHealth == null)
            {
                hitPlayerHealth = hit.GetComponentInParent<PlayerHealth>();
            }

            if (hitPlayerHealth != null)
            {
                hitPlayerHealth.TakeDamage(damage);
                return;
            }
        }
    }

    private void EnsurePlayerReference()
    {
        if (player != null && playerHealth != null && !playerHealth.IsDead)
        {
            return;
        }

        FindPlayer();
    }

    private void FindPlayer()
    {
        playerHealth = FindObjectOfType<PlayerHealth>();
        player = playerHealth != null ? playerHealth.transform : null;
    }

    private bool HasValidPlayer()
    {
        return player != null && playerHealth != null && !playerHealth.IsDead;
    }

    private bool IsPlayerInsideEngageRange()
    {
        return HasValidPlayer() && Vector2.Distance(transform.position, player.position) <= engageRange;
    }

    private void FacePlayer()
    {
        if (!HasValidPlayer())
        {
            return;
        }

        FaceDirection(Mathf.Sign(player.position.x - transform.position.x));
    }

    private void FaceDirection(float direction)
    {
        if (direction > 0f && !facingRight)
        {
            facingRight = true;
            ApplyFacingVisual();
        }
        else if (direction < 0f && facingRight)
        {
            facingRight = false;
            ApplyFacingVisual();
        }
    }

    private void ApplyFacingVisual()
    {
        if (!flipSpriteToFaceDirection || spriteRenderer == null)
        {
            return;
        }

        spriteRenderer.flipX = !facingRight;
    }

    private float GetFacingSign()
    {
        return facingRight ? 1f : -1f;
    }

    private Vector2 GetBodyCenter()
    {
        if (bodyCollider == null)
        {
            bodyCollider = GetComponent<BoxCollider2D>();
        }

        return bodyCollider != null ? bodyCollider.bounds.center : (Vector2)transform.position;
    }

    private Vector2 GetAttackBoxCenter(Vector2 boxOffset)
    {
        return GetBodyCenter() + new Vector2(boxOffset.x * GetFacingSign(), boxOffset.y);
    }

    private Vector2 GetAoeCenter()
    {
        float offsetX = phase2AoeOffsetFollowsFacing ? phase2AoeCenterOffset.x * GetFacingSign() : phase2AoeCenterOffset.x;
        Vector2 origin = phase2AoeOriginAtBodyBottomCenter ? GetBodyBottomCenter() : (Vector2)transform.position;
        return origin + new Vector2(offsetX, phase2AoeCenterOffset.y);
    }

    private Vector2 GetBodyBottomCenter()
    {
        if (bodyCollider == null)
        {
            bodyCollider = GetComponent<BoxCollider2D>();
        }

        if (bodyCollider == null)
        {
            return transform.position;
        }

        Bounds bounds = bodyCollider.bounds;
        return new Vector2(bounds.center.x, bounds.min.y);
    }

    private Vector3 GetAoeVfxScale()
    {
        float radiusScale = 1f;
        if (scaleAoeVfxToDamageRadius)
        {
            radiusScale = phase2AoeRadius * 2f / Mathf.Max(0.01f, phase2AoeVfxBaseDiameter);
        }

        return new Vector3(
            phase2AoeVfxScaleMultiplier.x * radiusScale,
            phase2AoeVfxScaleMultiplier.y * radiusScale,
            phase2AoeVfxScaleMultiplier.z);
    }

    private float GetAoeVfxLifetime()
    {
        if (phase2AoeVfxLifetime > 0f)
        {
            return phase2AoeVfxLifetime;
        }

        return Mathf.Max(phase2AoeDuration, phase2AoeHitTime);
    }

    private void StopHorizontalMovement()
    {
        if (rb == null)
        {
            return;
        }

        rb.velocity = new Vector2(0f, rb.velocity.y);
    }

    private void SetState(BossState nextState, float duration = 0f)
    {
        if (currentState == nextState && duration <= 0f)
        {
            return;
        }

        currentState = nextState;
        stateEndTime = duration > 0f ? Time.time + duration : 0f;
        animatorSync?.SyncAnimator();
    }

    private void OnDrawGizmos()
    {
        if (!alwaysShowDebugGizmos)
        {
            return;
        }

        DrawDebugGizmos();
    }

    private void OnDrawGizmosSelected()
    {
        DrawDebugGizmos();
    }

    private void OnGUI()
    {
        if (!ShouldDrawPoiseBar() || Camera.main == null)
        {
            return;
        }

        Vector3 screenPosition = Camera.main.WorldToScreenPoint(transform.position + poiseBarWorldOffset);
        if (screenPosition.z <= 0f)
        {
            return;
        }

        float width = 96f;
        float height = 7f;
        Rect backRect = new Rect(screenPosition.x - width * 0.5f, Screen.height - screenPosition.y, width, height);
        float poiseRatio = Mathf.Clamp01(currentPoise / MaxPoise);
        Rect fillRect = new Rect(backRect.x + 1f, backRect.y + 1f, (width - 2f) * poiseRatio, height - 2f);

        GUI.color = new Color(0.05f, 0.04f, 0.03f, 0.88f);
        GUI.DrawTexture(backRect, Texture2D.whiteTexture);
        GUI.color = new Color(0.95f, 0.82f, 0.38f, 0.96f);
        GUI.DrawTexture(fillRect, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    private bool ShouldDrawPoiseBar()
    {
        return showPoiseBar
            && !IsDead
            && (showPoiseBarWhenFull || currentPoise < MaxPoise || Time.time < poiseBarVisibleUntil);
    }

    private void DrawDebugGizmos()
    {
        Gizmos.color = engageGizmoColor;
        Gizmos.DrawWireSphere(transform.position, engageRange);

        Gizmos.color = attackGizmoColor;
        Gizmos.DrawWireCube(GetAttackBoxCenter(isPhase2 ? phase2Attack1BoxOffset : attack1BoxOffset), isPhase2 ? phase2Attack1BoxSize : attack1BoxSize);

        Gizmos.color = aoeGizmoColor;
        Gizmos.DrawWireSphere(GetAoeCenter(), phase2AoeRadius);
    }
}
