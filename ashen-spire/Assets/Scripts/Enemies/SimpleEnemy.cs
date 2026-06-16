using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class SimpleEnemy : MonoBehaviour, IStatueRespawnable
{
    [Header("Stats")]
    public int maxHealth = 3;
    public float maxPoise = 20f;
    public float moveSpeed = 2f;
    public int ashEssenceReward = 20;
    public string questEnemyId = "basic_enemy";

    [Header("Respawn")]
    public bool respawnAtStatue = true;

    [Header("Sight")]
    public float detectionRange = 4f;
    public float sightHeight = 2.2f;
    public bool useRearSight = true;
    public float rearDetectionRange = 1.5f;
    public float rearSightHeight = 2.2f;
    public bool useLineOfSight = true;
    public float loseSightMemoryTime = 1.2f;
    public LayerMask obstacleLayers;

    [Header("Patrol")]
    public bool patrolWhenIdle = true;
    public float patrolDistance = 3f;
    public float patrolPauseTime = 0.35f;
    public bool requirePlayerInPatrolBox = true;
    public Vector2 patrolActivationBoxSize = new Vector2(7f, 3f);
    public Vector2 patrolActivationBoxOffset = Vector2.zero;
    public bool startFacingRight = true;
    public bool flipSpriteToFaceDirection = true;
    public LayerMask patrolSurfaceLayers;
    public bool turnAroundAtWalls = true;
    public bool turnAroundAtGroundEdges = true;
    public float patrolWallCheckDistance = 0.12f;
    public Vector2 patrolWallCheckSize = new Vector2(0.08f, 0.45f);
    public float patrolGroundCheckForwardOffset = 0.12f;
    public float patrolGroundCheckVerticalOffset = 0.05f;
    public float patrolGroundCheckDistance = 0.45f;

    [Header("Attack")]
    public float stopDistance = 0.9f;
    public int contactDamage = 1;
    public float damageCooldown = 1f;
    public float attackWindup = 0.12f;
    public float attackRecover = 0.18f;
    public float[] attackHitTimes = { 0.35f, 1.2f, 2.05f };
    public Vector2 attackBoxSize = new Vector2(1.1f, 0.9f);
    public Vector2 attackBoxOffset = new Vector2(0.75f, 0f);

    [Header("Reaction")]
    public float hurtStateDuration = 0.2f;
    public float deathDestroyDelay = 0.25f;
    public float poiseRegenDelay = 1.2f;
    public float poiseRegenPerSecond = 8f;
    public float poiseBreakVulnerabilityDuration = 10f;
    public bool showPoiseBar = false;
    public bool showPoiseBarWhenFull = false;
    public Vector3 poiseBarWorldOffset = new Vector3(0f, 0.75f, 0f);
    public float poiseBarVisibleDuration = 1.5f;

    [Header("Feedback")]
    public Color hurtColor = new Color(1f, 0.45f, 0.45f, 1f);
    public float hurtFlashDuration = 0.1f;
    public Color deathTintMultiplier = new Color(1f, 0.6f, 0.6f, 1f);

    [Header("Debug")]
    public bool alwaysShowDebugGizmos = false;
    public Color hurtboxGizmoColor = Color.cyan;
    public Color sightGizmoColor = new Color(1f, 0.92f, 0.16f, 1f);
    public Color rearSightGizmoColor = new Color(1f, 0.55f, 0.15f, 0.9f);
    public Color attackGizmoColor = Color.red;
    public Color patrolActivationGizmoColor = new Color(0.35f, 0.95f, 0.45f, 0.85f);
    public Color patrolSurfaceGizmoColor = new Color(0.25f, 0.7f, 1f, 0.95f);

    public int CurrentHealth => currentHealth;
    public float CurrentPoise => currentPoise;
    public float MaxPoise => Mathf.Max(1f, maxPoise);
    public EnemyState CurrentState => currentState;
    public bool HasSightOnPlayer => hasSightOnPlayer;
    public bool CanRespawnAtStatue => respawnAtStatue;

    private int currentHealth;
    private float currentPoise;
    private Rigidbody2D rb;
    private BoxCollider2D bodyCollider;
    private SpriteRenderer spriteRenderer;
    private SpriteVisualEffects visualEffects;
    private EnemyAnimatorSync animatorSync;
    private Transform player;
    private PlayerHealth playerHealth;
    private Collider2D playerCollider;
    private bool facingRight;
    private bool hasSightOnPlayer;
    private Vector2 spawnPosition;
    private int patrolDirection = 1;
    private float patrolResumeTime;
    private float nextAttackTime;
    private EnemyState currentState;
    private float stateUntilTime;
    private float attackStartTime;
    private int nextAttackHitIndex;
    private float lastSeenPlayerTime = float.NegativeInfinity;
    private Vector2 lastKnownPlayerPosition;
    private float poiseRegenBlockedUntil;
    private float poiseBreakWindowEndsAt;
    private float poiseBarVisibleUntil;

    private void Reset()
    {
        var groundLayer = LayerMask.NameToLayer("Ground");
        if (groundLayer >= 0)
        {
            obstacleLayers = 1 << groundLayer;
            patrolSurfaceLayers = 1 << groundLayer;
        }
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<BoxCollider2D>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        visualEffects = SpriteVisualEffects.GetOrAdd(gameObject);
        animatorSync = GetComponent<EnemyAnimatorSync>();
        StatueRespawnManager.Register(this);
        currentHealth = maxHealth;
        currentPoise = MaxPoise;
        if (patrolSurfaceLayers.value == 0)
        {
            patrolSurfaceLayers = obstacleLayers;
        }

        facingRight = startFacingRight;
        patrolDirection = facingRight ? 1 : -1;
        spawnPosition = transform.position;
        ApplyFacingVisual();
        SetState(EnemyState.Idle);
    }

    private void Start()
    {
        spawnPosition = transform.position;
        FindPlayer();
    }

    private void Update()
    {
        if (currentState == EnemyState.Dead)
        {
            return;
        }

        EnsurePlayerReference();
        RegeneratePoise();
        UpdatePerception();
        UpdateStateMachine();
    }

    private void FixedUpdate()
    {
        switch (currentState)
        {
            case EnemyState.Chase:
                if (ShouldChasePlayer())
                {
                    UpdateChaseMovement();
                }
                else
                {
                    UpdatePatrolMovement();
                }
                break;
            case EnemyState.Attack:
            case EnemyState.Hurt:
            case EnemyState.Dead:
            case EnemyState.Idle:
            default:
                StopHorizontalMovement();
                break;
        }
    }

    public void TakeDamage(int damage, float poiseDamage = 0f)
    {
        if (currentState == EnemyState.Dead)
        {
            return;
        }

        currentHealth = Mathf.Max(0, currentHealth - damage);
        bool shouldEnterHurt = ReducePoise(poiseDamage);

        visualEffects?.PlayColorFlash(hurtColor, hurtFlashDuration);

        if (currentHealth <= 0)
        {
            EnterDeadState();
            return;
        }

        if (shouldEnterHurt)
        {
            SetState(EnemyState.Hurt, hurtStateDuration);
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

    private void EnsurePlayerReference()
    {
        if (player != null && playerHealth != null && !playerHealth.IsDead)
        {
            return;
        }

        FindPlayer();
    }

    private void UpdatePerception()
    {
        if (player == null || playerHealth == null || playerHealth.IsDead)
        {
            hasSightOnPlayer = false;
            return;
        }

        hasSightOnPlayer = CanSeePlayer();
        if (hasSightOnPlayer)
        {
            lastSeenPlayerTime = Time.time;
            lastKnownPlayerPosition = player.position;
        }
    }

    private void UpdateStateMachine()
    {
        if (player == null || playerHealth == null || playerHealth.IsDead)
        {
            SetState(ShouldPatrol() ? EnemyState.Chase : EnemyState.Idle);
            return;
        }

        if (currentState == EnemyState.Hurt)
        {
            if (Time.time >= stateUntilTime)
            {
                EvaluateDefaultState();
            }

            return;
        }

        if (currentState == EnemyState.Attack)
        {
            UpdateAttackState();
            return;
        }

        EvaluateDefaultState();
    }

    private void EvaluateDefaultState()
    {
        if (CanStartAttack())
        {
            BeginAttackState();
            return;
        }

        if (ShouldChasePlayer())
        {
            SetState(EnemyState.Chase);
            return;
        }

        if (ShouldPatrol())
        {
            SetState(EnemyState.Chase);
            return;
        }

        SetState(EnemyState.Idle);
    }

    private void UpdateAttackState()
    {
        float elapsedAttackTime = Time.time - attackStartTime;
        while (nextAttackHitIndex < GetAttackHitCount() && elapsedAttackTime >= GetAttackHitTime(nextAttackHitIndex))
        {
            nextAttackHitIndex++;
            ApplyAttackDamage();
        }

        if (Time.time >= stateUntilTime)
        {
            EvaluateDefaultState();
        }
    }

    private void BeginAttackState()
    {
        attackStartTime = Time.time;
        nextAttackHitIndex = 0;
        SetState(EnemyState.Attack, GetAttackDuration());
        nextAttackTime = Time.time + Mathf.Max(damageCooldown, GetAttackDuration());
    }

    private void EnterDeadState()
    {
        SetState(EnemyState.Dead);
        currentHealth = 0;
        StopHorizontalMovement();
        QuestEvents.ReportEnemyKilled(questEnemyId);

        visualEffects?.ApplyBaseColorMultiplier(deathTintMultiplier);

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
        else
        {
            PlayerProgression playerProgression = FindObjectOfType<PlayerProgression>();
            if (playerProgression != null)
            {
                playerProgression.AddAshEssence(ashEssenceReward);
            }
        }

        if (respawnAtStatue)
        {
            StatueRespawnManager.DespawnAfterDelay(this, deathDestroyDelay);
        }
        else
        {
            Destroy(gameObject, deathDestroyDelay);
        }
    }

    public void DespawnForStatueRespawn()
    {
        if (!respawnAtStatue)
        {
            Destroy(gameObject);
            return;
        }

        gameObject.SetActive(false);
    }

    public void RespawnFromStatue()
    {
        if (!respawnAtStatue)
        {
            return;
        }

        gameObject.SetActive(true);

        if (rb == null)
        {
            rb = GetComponent<Rigidbody2D>();
        }

        if (bodyCollider == null)
        {
            bodyCollider = GetComponent<BoxCollider2D>();
        }

        transform.position = spawnPosition;
        currentHealth = Mathf.Max(1, maxHealth);
        currentPoise = MaxPoise;
        hasSightOnPlayer = false;
        lastSeenPlayerTime = float.NegativeInfinity;
        patrolResumeTime = 0f;
        nextAttackTime = 0f;
        stateUntilTime = 0f;
        poiseRegenBlockedUntil = 0f;
        poiseBreakWindowEndsAt = 0f;
        poiseBarVisibleUntil = 0f;
        nextAttackHitIndex = 0;

        if (bodyCollider != null)
        {
            bodyCollider.enabled = true;
        }

        if (rb != null)
        {
            rb.simulated = true;
            rb.velocity = Vector2.zero;
        }

        visualEffects?.RestoreBaseColor();
        SetPatrolDirection(startFacingRight ? 1 : -1);
        SetState(EnemyState.Idle);
        FindPlayer();
    }

    private void UpdateChaseMovement()
    {
        if (!HasValidPlayer())
        {
            StopHorizontalMovement();
            return;
        }

        Vector2 targetPosition = hasSightOnPlayer ? (Vector2)player.position : lastKnownPlayerPosition;
        float distanceX = targetPosition.x - transform.position.x;
        float absoluteDistance = Mathf.Abs(distanceX);

        if (absoluteDistance <= stopDistance)
        {
            StopHorizontalMovement();
            return;
        }

        float direction = Mathf.Sign(distanceX);
        FaceDirection(direction);
        rb.velocity = new Vector2(direction * moveSpeed, rb.velocity.y);
    }

    private void UpdatePatrolMovement()
    {
        if (!ShouldPatrol())
        {
            StopHorizontalMovement();
            return;
        }

        float distanceFromSpawn = transform.position.x - spawnPosition.x;
        if (distanceFromSpawn >= patrolDistance)
        {
            SetPatrolDirection(-1);
            PausePatrolBriefly();
            StopHorizontalMovement();
            return;
        }

        if (distanceFromSpawn <= -patrolDistance)
        {
            SetPatrolDirection(1);
            PausePatrolBriefly();
            StopHorizontalMovement();
            return;
        }

        if (ShouldTurnAroundForPatrolSurface(patrolDirection))
        {
            TurnPatrolAround();
            return;
        }

        FaceDirection(patrolDirection);
        rb.velocity = new Vector2(patrolDirection * moveSpeed, rb.velocity.y);
    }

    private void StopHorizontalMovement()
    {
        if (rb == null)
        {
            return;
        }

        rb.velocity = new Vector2(0f, rb.velocity.y);
    }

    private bool HasValidPlayer()
    {
        return player != null && playerHealth != null && !playerHealth.IsDead;
    }

    private bool ShouldChasePlayer()
    {
        if (!HasValidPlayer())
        {
            return false;
        }

        if (hasSightOnPlayer)
        {
            return true;
        }

        return Time.time - lastSeenPlayerTime <= loseSightMemoryTime;
    }

    private bool ShouldPatrol()
    {
        return patrolWhenIdle
            && patrolDistance > 0f
            && Time.time >= patrolResumeTime
            && IsPlayerInsidePatrolActivationBox();
    }

    private bool ShouldTurnAroundForPatrolSurface(int direction)
    {
        if (direction == 0 || GetPatrolSurfaceLayerMask() == 0)
        {
            return false;
        }

        if (turnAroundAtWalls && HasWallAhead(direction))
        {
            return true;
        }

        return turnAroundAtGroundEdges && !HasGroundAhead(direction);
    }

    private bool HasWallAhead(int direction)
    {
        return Physics2D.OverlapBox(GetWallCheckCenter(direction), patrolWallCheckSize, 0f, GetPatrolSurfaceLayerMask()) != null;
    }

    private bool HasGroundAhead(int direction)
    {
        return Physics2D.Raycast(GetGroundCheckOrigin(direction), Vector2.down, patrolGroundCheckDistance, GetPatrolSurfaceLayerMask()).collider != null;
    }

    private int GetPatrolSurfaceLayerMask()
    {
        if (patrolSurfaceLayers.value != 0)
        {
            return patrolSurfaceLayers.value;
        }

        return obstacleLayers.value;
    }

    private bool IsPlayerInsidePatrolActivationBox()
    {
        if (!requirePlayerInPatrolBox)
        {
            return true;
        }

        if (!HasValidPlayer())
        {
            return false;
        }

        return GetPatrolActivationBounds().Contains(GetPlayerTargetPoint());
    }

    private bool CanStartAttack()
    {
        if (!HasValidPlayer())
        {
            return false;
        }

        if (Time.time < nextAttackTime)
        {
            return false;
        }

        if (!hasSightOnPlayer)
        {
            return false;
        }

        float distanceX = player.position.x - transform.position.x;
        float maxAttackStartRange = Mathf.Max(detectionRange, useRearSight ? rearDetectionRange : 0f);
        if (Mathf.Abs(distanceX) > maxAttackStartRange)
        {
            return false;
        }

        FaceDirection(Mathf.Sign(distanceX));
        return IsPlayerInsideAttackReach();
    }

    private int GetAttackHitCount()
    {
        return attackHitTimes != null && attackHitTimes.Length > 0 ? attackHitTimes.Length : 1;
    }

    private float GetAttackHitTime(int hitIndex)
    {
        if (attackHitTimes == null || attackHitTimes.Length == 0)
        {
            return Mathf.Max(0f, attackWindup);
        }

        return Mathf.Max(0f, attackHitTimes[Mathf.Clamp(hitIndex, 0, attackHitTimes.Length - 1)]);
    }

    private float GetAttackDuration()
    {
        float finalHitTime = GetAttackHitTime(GetAttackHitCount() - 1);
        return Mathf.Max(attackWindup + attackRecover, finalHitTime + Mathf.Max(0f, attackRecover));
    }

    private void ApplyAttackDamage()
    {
        var hitColliders = Physics2D.OverlapBoxAll(GetAttackBoxCenter(), attackBoxSize, 0f);
        bool damagedPlayer = false;

        foreach (var hitCollider in hitColliders)
        {
            var hitPlayerHealth = hitCollider.GetComponent<PlayerHealth>();
            if (hitPlayerHealth == null)
            {
                hitPlayerHealth = hitCollider.GetComponentInParent<PlayerHealth>();
            }

            if (hitPlayerHealth != null)
            {
                hitPlayerHealth.TakeDamage(contactDamage);
                damagedPlayer = true;
                break;
            }
        }

        if (!damagedPlayer && IsPlayerInsideAttackReach())
        {
            playerHealth.TakeDamage(contactDamage);
        }
    }

    private void FindPlayer()
    {
        playerHealth = FindObjectOfType<PlayerHealth>();
        player = playerHealth != null ? playerHealth.transform : null;
        playerCollider = playerHealth != null ? playerHealth.GetComponent<Collider2D>() : null;
        if (playerCollider == null && playerHealth != null)
        {
            playerCollider = playerHealth.GetComponentInChildren<Collider2D>();
        }
    }

    private bool CanSeePlayer()
    {
        if (player == null)
        {
            return false;
        }

        if (!IsPlayerInsideSightBounds())
        {
            return false;
        }

        if (!useLineOfSight)
        {
            return true;
        }

        var origin = GetBodyCenter();
        var target = GetPlayerTargetPoint();
        var direction = target - origin;
        var distance = direction.magnitude;

        if (distance <= 0.01f)
        {
            return true;
        }

        var hit = Physics2D.Raycast(origin, direction.normalized, distance, obstacleLayers);
        return hit.collider == null;
    }

    private bool IsPlayerInsideSightBounds()
    {
        Vector2 playerPoint = GetPlayerTargetPoint();
        var frontSightBounds = new Bounds(GetSightBoxCenter(), new Vector3(detectionRange, sightHeight, 0f));
        if (frontSightBounds.Contains(playerPoint))
        {
            return true;
        }

        if (!useRearSight || rearDetectionRange <= 0f || rearSightHeight <= 0f)
        {
            return false;
        }

        var rearSightBounds = new Bounds(GetRearSightBoxCenter(), new Vector3(rearDetectionRange, rearSightHeight, 0f));
        return rearSightBounds.Contains(playerPoint);
    }

    private bool IsPlayerInsideAttackBox()
    {
        if (player == null)
        {
            return false;
        }

        var attackBounds = new Bounds(GetAttackBoxCenter(), attackBoxSize);
        if (playerCollider != null)
        {
            return attackBounds.Intersects(playerCollider.bounds);
        }

        return attackBounds.Contains(GetPlayerTargetPoint());
    }

    private bool IsPlayerInsideAttackReach()
    {
        if (!HasValidPlayer())
        {
            return false;
        }

        Bounds playerBounds = GetPlayerBounds();
        Bounds bodyBounds = GetBodyBounds();
        float facingSign = GetFacingSign();
        float deltaX = playerBounds.center.x - bodyBounds.center.x;
        if (Mathf.Abs(deltaX) > 0.02f && Mathf.Sign(deltaX) != facingSign)
        {
            return false;
        }

        float verticalDistance = Mathf.Abs(playerBounds.center.y - GetAttackBoxCenter().y);
        float verticalReach = attackBoxSize.y * 0.5f + playerBounds.extents.y + 0.18f;
        if (verticalDistance > verticalReach)
        {
            return false;
        }

        float playerNearX = facingSign > 0f ? playerBounds.min.x : playerBounds.max.x;
        float horizontalDistance = facingSign > 0f
            ? playerNearX - bodyBounds.center.x
            : bodyBounds.center.x - playerNearX;

        float horizontalReach = Mathf.Abs(attackBoxOffset.x) + attackBoxSize.x * 0.5f + 0.22f;
        return horizontalDistance <= Mathf.Max(stopDistance, horizontalReach);
    }

    private Bounds GetPlayerBounds()
    {
        if (playerCollider == null && playerHealth != null)
        {
            playerCollider = playerHealth.GetComponent<Collider2D>();
            if (playerCollider == null)
            {
                playerCollider = playerHealth.GetComponentInChildren<Collider2D>();
            }
        }

        return playerCollider != null
            ? playerCollider.bounds
            : new Bounds(player != null ? player.position : transform.position, Vector3.one * 0.2f);
    }

    private Vector2 GetPlayerTargetPoint()
    {
        if (playerCollider == null && playerHealth != null)
        {
            playerCollider = playerHealth.GetComponent<Collider2D>();
            if (playerCollider == null)
            {
                playerCollider = playerHealth.GetComponentInChildren<Collider2D>();
            }
        }

        return playerCollider != null ? playerCollider.bounds.center : (Vector2)player.position;
    }

    private Vector2 GetBodyCenter()
    {
        if (bodyCollider == null)
        {
            bodyCollider = GetComponent<BoxCollider2D>();
        }

        return bodyCollider != null ? bodyCollider.bounds.center : (Vector2)transform.position;
    }

    private Vector2 GetSightBoxCenter()
    {
        var bodyCenter = GetBodyCenter();
        var facingSign = GetFacingSign();
        return bodyCenter + new Vector2(facingSign * detectionRange * 0.5f, 0f);
    }

    private Vector2 GetRearSightBoxCenter()
    {
        var bodyCenter = GetBodyCenter();
        var facingSign = GetFacingSign();
        return bodyCenter + new Vector2(-facingSign * rearDetectionRange * 0.5f, 0f);
    }

    private Vector2 GetAttackBoxCenter()
    {
        var bodyCenter = GetBodyCenter();
        var facingSign = GetFacingSign();
        return bodyCenter + new Vector2(attackBoxOffset.x * facingSign, attackBoxOffset.y);
    }

    private Bounds GetPatrolActivationBounds()
    {
        Vector3 center = transform.position + (Vector3)patrolActivationBoxOffset;
        Vector3 size = new Vector3(
            Mathf.Max(0f, patrolActivationBoxSize.x),
            Mathf.Max(0f, patrolActivationBoxSize.y),
            0f);

        return new Bounds(center, size);
    }

    private Vector2 GetWallCheckCenter(int direction)
    {
        Bounds bounds = GetBodyBounds();
        float facingSign = direction >= 0 ? 1f : -1f;
        float distance = Mathf.Max(0f, patrolWallCheckDistance);
        return (Vector2)bounds.center + new Vector2(facingSign * (bounds.extents.x + distance), 0f);
    }

    private Vector2 GetGroundCheckOrigin(int direction)
    {
        Bounds bounds = GetBodyBounds();
        float facingSign = direction >= 0 ? 1f : -1f;
        float forwardOffset = Mathf.Max(0f, patrolGroundCheckForwardOffset);
        float verticalOffset = Mathf.Max(0f, patrolGroundCheckVerticalOffset);

        return (Vector2)bounds.center + new Vector2(
            facingSign * (bounds.extents.x + forwardOffset),
            -bounds.extents.y + verticalOffset);
    }

    private Bounds GetBodyBounds()
    {
        if (bodyCollider == null)
        {
            bodyCollider = GetComponent<BoxCollider2D>();
        }

        return bodyCollider != null
            ? bodyCollider.bounds
            : new Bounds(transform.position, Vector3.one);
    }

    private float GetFacingSign()
    {
        return facingRight ? 1f : -1f;
    }

    private void FaceDirection(float direction)
    {
        if (direction > 0f && !facingRight)
        {
            Flip();
        }
        else if (direction < 0f && facingRight)
        {
            Flip();
        }
    }

    private void Flip()
    {
        facingRight = !facingRight;
        ApplyFacingVisual();
    }

    private void SetPatrolDirection(int direction)
    {
        patrolDirection = direction >= 0 ? 1 : -1;
        FaceDirection(patrolDirection);
    }

    private void TurnPatrolAround()
    {
        SetPatrolDirection(-patrolDirection);
        PausePatrolBriefly();
        StopHorizontalMovement();
    }

    private void PausePatrolBriefly()
    {
        patrolResumeTime = Time.time + Mathf.Max(0f, patrolPauseTime);
    }

    private void ApplyFacingVisual()
    {
        if (!flipSpriteToFaceDirection || spriteRenderer == null)
        {
            return;
        }

        spriteRenderer.flipX = !facingRight;
    }

    private void SetState(EnemyState nextState, float duration = 0f)
    {
        if (currentState == nextState && duration <= 0f)
        {
            return;
        }

        currentState = nextState;
        stateUntilTime = duration > 0f ? Time.time + duration : 0f;
        animatorSync?.SyncAnimator();

        if (nextState != EnemyState.Attack)
        {
            nextAttackHitIndex = 0;
        }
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

        float width = 54f;
        float height = 5f;
        Rect backRect = new Rect(screenPosition.x - width * 0.5f, Screen.height - screenPosition.y, width, height);
        float poiseRatio = Mathf.Clamp01(currentPoise / MaxPoise);
        Rect fillRect = new Rect(backRect.x + 1f, backRect.y + 1f, (width - 2f) * poiseRatio, height - 2f);

        GUI.color = new Color(0.05f, 0.04f, 0.03f, 0.85f);
        GUI.DrawTexture(backRect, Texture2D.whiteTexture);
        GUI.color = new Color(0.95f, 0.82f, 0.38f, 0.95f);
        GUI.DrawTexture(fillRect, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    private bool ShouldDrawPoiseBar()
    {
        return showPoiseBar
            && currentState != EnemyState.Dead
            && (showPoiseBarWhenFull || currentPoise < MaxPoise || Time.time < poiseBarVisibleUntil);
    }

    private void DrawDebugGizmos()
    {
        var collider = bodyCollider != null ? bodyCollider : GetComponent<BoxCollider2D>();
        if (collider != null)
        {
            Gizmos.color = hurtboxGizmoColor;
            Gizmos.DrawWireCube(collider.bounds.center, collider.bounds.size);
        }

        Gizmos.color = sightGizmoColor;
        Gizmos.DrawWireCube(GetSightBoxCenter(), new Vector3(detectionRange, sightHeight, 0f));

        if (useRearSight && rearDetectionRange > 0f && rearSightHeight > 0f)
        {
            Gizmos.color = rearSightGizmoColor;
            Gizmos.DrawWireCube(GetRearSightBoxCenter(), new Vector3(rearDetectionRange, rearSightHeight, 0f));
        }

        Gizmos.color = attackGizmoColor;
        Gizmos.DrawWireCube(GetAttackBoxCenter(), attackBoxSize);

        if (requirePlayerInPatrolBox && patrolActivationBoxSize.x > 0f && patrolActivationBoxSize.y > 0f)
        {
            Gizmos.color = patrolActivationGizmoColor;
            Bounds patrolActivationBounds = GetPatrolActivationBounds();
            Gizmos.DrawWireCube(patrolActivationBounds.center, patrolActivationBounds.size);
        }

        Gizmos.color = new Color(0.4f, 0.9f, 0.35f, 0.95f);
        Vector3 patrolCenter = Application.isPlaying ? (Vector3)spawnPosition : transform.position;
        Vector3 left = patrolCenter + Vector3.left * Mathf.Max(0f, patrolDistance);
        Vector3 right = patrolCenter + Vector3.right * Mathf.Max(0f, patrolDistance);
        Gizmos.DrawLine(left, right);
        Gizmos.DrawWireSphere(left, 0.08f);
        Gizmos.DrawWireSphere(right, 0.08f);

        Gizmos.color = patrolSurfaceGizmoColor;
        int gizmoDirection = Application.isPlaying ? patrolDirection : (startFacingRight ? 1 : -1);
        Gizmos.DrawWireCube(GetWallCheckCenter(gizmoDirection), patrolWallCheckSize);
        Vector2 groundCheckOrigin = GetGroundCheckOrigin(gizmoDirection);
        Gizmos.DrawLine(groundCheckOrigin, groundCheckOrigin + Vector2.down * Mathf.Max(0f, patrolGroundCheckDistance));
    }

    private void OnDestroy()
    {
        StatueRespawnManager.Unregister(this);
    }
}
