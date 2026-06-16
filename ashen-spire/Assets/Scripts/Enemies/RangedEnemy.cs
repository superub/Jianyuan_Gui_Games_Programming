using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class RangedEnemy : MonoBehaviour, IStatueRespawnable
{
    [Header("Stats")]
    public int maxHealth = 2;
    public float maxPoise = 16f;
    public float moveSpeed = 1.6f;
    public int ashEssenceReward = 18;
    public string questEnemyId = "ranged_enemy";

    [Header("Respawn")]
    public bool respawnAtStatue = true;

    [Header("Sight")]
    public float detectionRange = 7f;
    public float sightHeight = 2.4f;
    public bool useRearSight = true;
    public float rearDetectionRange = 1.5f;
    public float rearSightHeight = 2.2f;
    public float attackRange = 5.2f;
    public float keepAwayDistance = 2.2f;
    public bool useLineOfSight = true;
    public LayerMask obstacleLayers;

    [Header("Patrol")]
    public bool patrolWhenIdle = true;
    public float patrolDistance = 2.6f;
    public float patrolPauseTime = 0.45f;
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

    [Header("Arrow Attack")]
    public GameObject arrowPrefab;
    public int arrowDamage = 1;
    public float arrowSpeed = 8f;
    public float arrowLifetime = 2f;
    public float attackCooldown = 1.35f;
    public float attackWindup = 0.28f;
    public float attackRecover = 0.42f;
    public Vector2 arrowSpawnOffset = new Vector2(0.55f, 0.18f);
    public float arrowVisualScale = 1f;
    public LayerMask playerLayers;

    [Header("Reaction")]
    public float hurtStateDuration = 0.22f;
    public float deathDestroyDelay = 0.35f;
    public float poiseRegenDelay = 1.2f;
    public float poiseRegenPerSecond = 6f;
    public float poiseBreakVulnerabilityDuration = 10f;

    [Header("Feedback")]
    public Color hurtColor = new Color(1f, 0.45f, 0.45f, 1f);
    public float hurtFlashDuration = 0.1f;
    public Color deathTintMultiplier = new Color(1f, 0.6f, 0.6f, 1f);

    [Header("Debug")]
    public bool alwaysShowDebugGizmos = false;
    public Color sightGizmoColor = new Color(1f, 0.92f, 0.16f, 1f);
    public Color rearSightGizmoColor = new Color(1f, 0.55f, 0.15f, 0.9f);
    public Color attackGizmoColor = new Color(1f, 0.25f, 0.1f, 1f);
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
    private RangedEnemyAnimatorSync animatorSync;
    private Transform player;
    private PlayerHealth playerHealth;
    private Collider2D playerCollider;
    private bool facingRight;
    private bool hasSightOnPlayer;
    private Vector2 spawnPosition;
    private int patrolDirection = 1;
    private float patrolResumeTime;
    private EnemyState currentState;
    private float stateUntilTime;
    private float nextAttackTime;
    private float attackStartTime;
    private bool arrowFiredThisAttack;
    private float poiseRegenBlockedUntil;
    private float poiseBreakWindowEndsAt;

    private void Reset()
    {
        int groundLayer = LayerMask.NameToLayer("Ground");
        if (groundLayer >= 0)
        {
            obstacleLayers = 1 << groundLayer;
            patrolSurfaceLayers = 1 << groundLayer;
        }

        int playerLayer = LayerMask.NameToLayer("Player");
        playerLayers = playerLayer >= 0 ? 1 << playerLayer : 0;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<BoxCollider2D>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        visualEffects = SpriteVisualEffects.GetOrAdd(gameObject);
        animatorSync = GetComponent<RangedEnemyAnimatorSync>();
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
                UpdateWalkMovement();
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

        currentHealth = Mathf.Max(0, currentHealth - Mathf.Max(0, damage));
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

    private void UpdateStateMachine()
    {
        if (currentState == EnemyState.Hurt)
        {
            if (Time.time >= stateUntilTime)
            {
                SetState(EnemyState.Idle);
            }

            return;
        }

        if (currentState == EnemyState.Attack)
        {
            UpdateAttackState();
            return;
        }

        if (ShouldAttackPlayer())
        {
            StartAttack();
            return;
        }

        if (ShouldWalk())
        {
            SetState(EnemyState.Chase);
            return;
        }

        SetState(EnemyState.Idle);
    }

    private void UpdateAttackState()
    {
        FacePlayer();

        if (!arrowFiredThisAttack && Time.time >= attackStartTime + Mathf.Max(0f, attackWindup))
        {
            arrowFiredThisAttack = true;
            FireArrow();
        }

        if (Time.time >= attackStartTime + Mathf.Max(0.01f, attackWindup + attackRecover))
        {
            SetState(EnemyState.Idle);
        }
    }

    private void StartAttack()
    {
        nextAttackTime = Time.time + Mathf.Max(0.05f, attackCooldown);
        attackStartTime = Time.time;
        arrowFiredThisAttack = false;
        FacePlayer();
        SetState(EnemyState.Attack, attackWindup + attackRecover);
    }

    private void FireArrow()
    {
        float direction = facingRight ? 1f : -1f;
        Vector2 spawn = (Vector2)transform.position + new Vector2(arrowSpawnOffset.x * direction, arrowSpawnOffset.y);
        GameObject arrow = arrowPrefab != null ? Instantiate(arrowPrefab) : new GameObject("EnemyArrowProjectile");
        arrow.name = "EnemyArrowProjectile";
        arrow.transform.position = spawn;
        Vector3 arrowScale = arrow.transform.localScale;
        float visualScale = Mathf.Max(0.1f, arrowVisualScale);
        arrow.transform.localScale = new Vector3(Mathf.Abs(arrowScale.x) * direction * visualScale, Mathf.Abs(arrowScale.y) * visualScale, Mathf.Abs(arrowScale.z));

        SpriteRenderer renderer = arrow.GetComponentInChildren<SpriteRenderer>();
        if (renderer == null)
        {
            renderer = arrow.AddComponent<SpriteRenderer>();
        }

        if (renderer.color == Color.white)
        {
            renderer.color = new Color(0.9f, 0.74f, 0.42f, 1f);
        }

        EnemyArrowProjectile projectile = arrow.GetComponent<EnemyArrowProjectile>();
        if (projectile == null)
        {
            projectile = arrow.AddComponent<EnemyArrowProjectile>();
        }

        projectile.Initialize(direction, arrowSpeed, arrowLifetime, arrowDamage, playerLayers, obstacleLayers);
    }

    private bool ShouldAttackPlayer()
    {
        if (!hasSightOnPlayer || player == null || Time.time < nextAttackTime)
        {
            return false;
        }

        float distance = Mathf.Abs(player.position.x - transform.position.x);
        return distance <= Mathf.Max(0.1f, attackRange);
    }

    private bool ShouldWalk()
    {
        if (hasSightOnPlayer && player != null)
        {
            float distance = Mathf.Abs(player.position.x - transform.position.x);
            return distance > attackRange || distance < keepAwayDistance;
        }

        return ShouldPatrol();
    }

    private void UpdateWalkMovement()
    {
        int direction;
        if (hasSightOnPlayer && player != null)
        {
            float distance = Mathf.Abs(player.position.x - transform.position.x);
            if (distance < keepAwayDistance)
            {
                direction = player.position.x >= transform.position.x ? -1 : 1;
            }
            else
            {
                direction = player.position.x >= transform.position.x ? 1 : -1;
            }
        }
        else
        {
            if (!ShouldPatrol())
            {
                StopHorizontalMovement();
                return;
            }

            direction = patrolDirection;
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
        }

        if (ShouldTurnForSurface(direction))
        {
            if (!hasSightOnPlayer)
            {
                TurnPatrolAround();
            }
            else
            {
                StopHorizontalMovement();
            }

            return;
        }

        SetFacing(direction > 0);
        rb.velocity = new Vector2(direction * moveSpeed, rb.velocity.y);
    }

    private bool ShouldTurnForSurface(int direction)
    {
        if (bodyCollider == null || patrolSurfaceLayers.value == 0)
        {
            return false;
        }

        Bounds bounds = bodyCollider.bounds;
        if (turnAroundAtWalls)
        {
            Vector2 wallCenter = bounds.center + new Vector3(direction * (bounds.extents.x + patrolWallCheckDistance), 0f, 0f);
            if (Physics2D.OverlapBox(wallCenter, patrolWallCheckSize, 0f, patrolSurfaceLayers))
            {
                return true;
            }
        }

        if (turnAroundAtGroundEdges)
        {
            Vector2 groundOrigin = new Vector2(
                bounds.center.x + direction * (bounds.extents.x + patrolGroundCheckForwardOffset),
                bounds.min.y + patrolGroundCheckVerticalOffset);
            if (!Physics2D.Raycast(groundOrigin, Vector2.down, patrolGroundCheckDistance, patrolSurfaceLayers))
            {
                return true;
            }
        }

        return false;
    }

    private void UpdatePerception()
    {
        hasSightOnPlayer = false;
        if (player == null || playerHealth == null || playerHealth.IsDead)
        {
            return;
        }

        if (!IsPlayerInsideSightBounds())
        {
            return;
        }

        if (useLineOfSight && obstacleLayers.value != 0)
        {
            RaycastHit2D hit = Physics2D.Linecast(GetBodyCenter(), GetPlayerTargetPoint(), obstacleLayers);
            if (hit.collider != null)
            {
                return;
            }
        }

        hasSightOnPlayer = true;
    }

    private bool ShouldPatrol()
    {
        return patrolWhenIdle
            && patrolDistance > 0f
            && Time.time >= patrolResumeTime
            && IsPlayerInsidePatrolActivationBox();
    }

    private bool IsPlayerInsidePatrolActivationBox()
    {
        if (!requirePlayerInPatrolBox)
        {
            return true;
        }

        if (player == null || playerHealth == null || playerHealth.IsDead)
        {
            return false;
        }

        return GetPatrolActivationBounds().Contains(GetPlayerTargetPoint());
    }

    private bool IsPlayerInsideSightBounds()
    {
        if (player == null)
        {
            return false;
        }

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
        Vector2 bodyCenter = GetBodyCenter();
        float facingSign = facingRight ? 1f : -1f;
        return bodyCenter + new Vector2(facingSign * detectionRange * 0.5f, 0f);
    }

    private Vector2 GetRearSightBoxCenter()
    {
        Vector2 bodyCenter = GetBodyCenter();
        float facingSign = facingRight ? 1f : -1f;
        return bodyCenter + new Vector2(-facingSign * rearDetectionRange * 0.5f, 0f);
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

    private bool ReducePoise(float amount)
    {
        if (amount <= 0f)
        {
            return IsPoiseBreakWindowActive();
        }

        bool wasBroken = IsPoiseBreakWindowActive();
        if (wasBroken)
        {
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

        return brokePoiseNow || IsPoiseBreakWindowActive();
    }

    private void BreakPoise()
    {
        poiseBreakWindowEndsAt = Time.time + Mathf.Max(0f, poiseBreakVulnerabilityDuration);
        poiseRegenBlockedUntil = 0f;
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

    private void EnterDeadState()
    {
        SetState(EnemyState.Dead);
        QuestEvents.ReportEnemyKilled(questEnemyId);

        EnemyLootDropper lootDropper = GetComponent<EnemyLootDropper>();
        if (lootDropper != null && lootDropper.HasConfiguredDrops)
        {
            lootDropper.DropLoot();
        }
        else if (playerHealth != null)
        {
            PlayerProgression.GetOrAdd(playerHealth.gameObject)?.AddAshEssence(ashEssenceReward);
        }

        if (rb != null)
        {
            rb.velocity = Vector2.zero;
            rb.simulated = false;
        }

        if (bodyCollider != null)
        {
            bodyCollider.enabled = false;
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.color *= deathTintMultiplier;
        }

        if (respawnAtStatue)
        {
            StatueRespawnManager.DespawnAfterDelay(this, Mathf.Max(0.01f, deathDestroyDelay));
        }
        else
        {
            Destroy(gameObject, Mathf.Max(0.01f, deathDestroyDelay));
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
        patrolResumeTime = 0f;
        nextAttackTime = 0f;
        stateUntilTime = 0f;
        attackStartTime = 0f;
        arrowFiredThisAttack = false;
        poiseRegenBlockedUntil = 0f;
        poiseBreakWindowEndsAt = 0f;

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
        SetFacing(startFacingRight);
        SetState(EnemyState.Idle);
        FindPlayer();
    }

    private void StopHorizontalMovement()
    {
        if (rb != null)
        {
            rb.velocity = new Vector2(0f, rb.velocity.y);
        }
    }

    private void FacePlayer()
    {
        if (player == null)
        {
            return;
        }

        SetFacing(player.position.x >= transform.position.x);
    }

    private void TurnAround()
    {
        patrolDirection *= -1;
        SetFacing(patrolDirection > 0);
    }

    private void SetPatrolDirection(int direction)
    {
        patrolDirection = direction >= 0 ? 1 : -1;
        SetFacing(patrolDirection > 0);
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

    private void SetFacing(bool faceRight)
    {
        if (facingRight == faceRight)
        {
            return;
        }

        facingRight = faceRight;
        patrolDirection = facingRight ? 1 : -1;
        ApplyFacingVisual();
    }

    private void ApplyFacingVisual()
    {
        if (!flipSpriteToFaceDirection)
        {
            return;
        }

        Transform visual = spriteRenderer != null ? spriteRenderer.transform : transform;
        Vector3 scale = visual.localScale;
        scale.x = Mathf.Abs(scale.x) * (facingRight ? 1f : -1f);
        visual.localScale = scale;
    }

    private void SetState(EnemyState nextState, float duration = 0f)
    {
        if (currentState == nextState)
        {
            stateUntilTime = duration > 0f ? Time.time + duration : stateUntilTime;
            return;
        }

        currentState = nextState;
        stateUntilTime = duration > 0f ? Time.time + duration : 0f;
        animatorSync?.SyncAnimator();
    }

    private void EnsurePlayerReference()
    {
        if (playerHealth == null)
        {
            FindPlayer();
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

    private void OnDrawGizmosSelected()
    {
        DrawDebugGizmos();
    }

    private void OnDrawGizmos()
    {
        if (!alwaysShowDebugGizmos)
        {
            return;
        }

        DrawDebugGizmos();
    }

    private void DrawDebugGizmos()
    {
        Gizmos.color = sightGizmoColor;
        Gizmos.DrawWireCube(GetSightBoxCenter(), new Vector3(detectionRange, sightHeight, 0f));

        if (useRearSight && rearDetectionRange > 0f && rearSightHeight > 0f)
        {
            Gizmos.color = rearSightGizmoColor;
            Gizmos.DrawWireCube(GetRearSightBoxCenter(), new Vector3(rearDetectionRange, rearSightHeight, 0f));
        }

        Gizmos.color = attackGizmoColor;
        Gizmos.DrawWireCube(transform.position, new Vector3(attackRange * 2f, sightHeight * 0.85f, 0f));

        if (requirePlayerInPatrolBox && patrolActivationBoxSize.x > 0f && patrolActivationBoxSize.y > 0f)
        {
            Gizmos.color = patrolActivationGizmoColor;
            Bounds patrolActivationBounds = GetPatrolActivationBounds();
            Gizmos.DrawWireCube(patrolActivationBounds.center, patrolActivationBounds.size);
        }

        Gizmos.color = patrolSurfaceGizmoColor;
        Vector3 patrolCenter = Application.isPlaying ? (Vector3)spawnPosition : transform.position;
        Gizmos.DrawLine(patrolCenter + Vector3.left * patrolDistance, patrolCenter + Vector3.right * patrolDistance);
    }

    private void OnDestroy()
    {
        StatueRespawnManager.Unregister(this);
    }
}
