using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
[RequireComponent(typeof(SpriteRenderer))]
public class SimpleEnemy : MonoBehaviour
{
    [Header("Stats")]
    public int maxHealth = 3;
    public float moveSpeed = 2f;

    [Header("Sight")]
    public float detectionRange = 4f;
    public float sightHeight = 2.2f;
    public bool useLineOfSight = true;
    public float loseSightMemoryTime = 1.2f;
    public LayerMask obstacleLayers;

    [Header("Attack")]
    public float stopDistance = 0.9f;
    public int contactDamage = 1;
    public float damageCooldown = 1f;
    public float attackWindup = 0.12f;
    public float attackRecover = 0.18f;
    public Vector2 attackBoxSize = new Vector2(1.1f, 0.9f);
    public Vector2 attackBoxOffset = new Vector2(0.75f, 0f);

    [Header("Reaction")]
    public float hurtStateDuration = 0.2f;
    public float deathDestroyDelay = 0.25f;

    [Header("Feedback")]
    public Color hurtColor = new Color(1f, 0.45f, 0.45f, 1f);
    public float hurtFlashDuration = 0.1f;
    public Color deathTintMultiplier = new Color(1f, 0.6f, 0.6f, 1f);

    [Header("Debug")]
    public bool alwaysShowDebugGizmos = false;
    public Color hurtboxGizmoColor = Color.cyan;
    public Color sightGizmoColor = new Color(1f, 0.92f, 0.16f, 1f);
    public Color attackGizmoColor = Color.red;

    public int CurrentHealth => currentHealth;
    public EnemyState CurrentState => currentState;
    public bool HasSightOnPlayer => hasSightOnPlayer;

    private int currentHealth;
    private Rigidbody2D rb;
    private BoxCollider2D bodyCollider;
    private SpriteVisualEffects visualEffects;
    private Transform player;
    private PlayerHealth playerHealth;
    private bool facingRight;
    private bool hasSightOnPlayer;
    private float nextAttackTime;
    private EnemyState currentState;
    private float stateUntilTime;
    private float attackHitTime;
    private bool attackDamageApplied;
    private float lastSeenPlayerTime = float.NegativeInfinity;
    private Vector2 lastKnownPlayerPosition;

    private void Reset()
    {
        var groundLayer = LayerMask.NameToLayer("Ground");
        if (groundLayer >= 0)
        {
            obstacleLayers = 1 << groundLayer;
        }
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<BoxCollider2D>();
        visualEffects = SpriteVisualEffects.GetOrAdd(gameObject);
        currentHealth = maxHealth;
        SetState(EnemyState.Idle);
    }

    private void Start()
    {
        FindPlayer();
    }

    private void Update()
    {
        if (currentState == EnemyState.Dead)
        {
            return;
        }

        EnsurePlayerReference();
        UpdatePerception();
        UpdateStateMachine();
    }

    private void FixedUpdate()
    {
        switch (currentState)
        {
            case EnemyState.Chase:
                UpdateChaseMovement();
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

    public void TakeDamage(int damage)
    {
        if (currentState == EnemyState.Dead)
        {
            return;
        }

        currentHealth = Mathf.Max(0, currentHealth - damage);

        visualEffects?.PlayColorFlash(hurtColor, hurtFlashDuration);

        if (currentHealth <= 0)
        {
            EnterDeadState();
            return;
        }

        SetState(EnemyState.Hurt, hurtStateDuration);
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
            SetState(EnemyState.Idle);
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

        SetState(EnemyState.Idle);
    }

    private void UpdateAttackState()
    {
        if (!attackDamageApplied && Time.time >= attackHitTime)
        {
            attackDamageApplied = true;
            ApplyAttackDamage();
        }

        if (Time.time >= stateUntilTime)
        {
            EvaluateDefaultState();
        }
    }

    private void BeginAttackState()
    {
        SetState(EnemyState.Attack, attackWindup + attackRecover);
        attackDamageApplied = false;
        attackHitTime = Time.time + attackWindup;
        nextAttackTime = Time.time + damageCooldown;
    }

    private void EnterDeadState()
    {
        SetState(EnemyState.Dead);
        currentHealth = 0;
        StopHorizontalMovement();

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

        Destroy(gameObject, deathDestroyDelay);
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
        if (Mathf.Abs(distanceX) > detectionRange)
        {
            return false;
        }

        FaceDirection(Mathf.Sign(distanceX));
        return IsPlayerInsideAttackBox();
    }

    private void ApplyAttackDamage()
    {
        var hitColliders = Physics2D.OverlapBoxAll(GetAttackBoxCenter(), attackBoxSize, 0f);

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
                break;
            }
        }
    }

    private void FindPlayer()
    {
        playerHealth = FindObjectOfType<PlayerHealth>();
        player = playerHealth != null ? playerHealth.transform : null;
    }

    private bool CanSeePlayer()
    {
        if (player == null)
        {
            return false;
        }

        var sightBounds = new Bounds(GetSightBoxCenter(), new Vector3(detectionRange, sightHeight, 0f));
        if (!sightBounds.Contains(player.position))
        {
            return false;
        }

        if (!useLineOfSight)
        {
            return true;
        }

        var origin = GetBodyCenter();
        var target = (Vector2)player.position;
        var direction = target - origin;
        var distance = direction.magnitude;

        if (distance <= 0.01f)
        {
            return true;
        }

        var hit = Physics2D.Raycast(origin, direction.normalized, distance, obstacleLayers);
        return hit.collider == null;
    }

    private bool IsPlayerInsideAttackBox()
    {
        if (player == null)
        {
            return false;
        }

        var attackBounds = new Bounds(GetAttackBoxCenter(), attackBoxSize);
        return attackBounds.Contains(player.position);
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

    private Vector2 GetAttackBoxCenter()
    {
        var bodyCenter = GetBodyCenter();
        var facingSign = GetFacingSign();
        return bodyCenter + new Vector2(attackBoxOffset.x * facingSign, attackBoxOffset.y);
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
        var scale = transform.localScale;
        scale.x *= -1f;
        transform.localScale = scale;
    }

    private void SetState(EnemyState nextState, float duration = 0f)
    {
        if (currentState == nextState && duration <= 0f)
        {
            return;
        }

        currentState = nextState;
        stateUntilTime = duration > 0f ? Time.time + duration : 0f;

        if (nextState != EnemyState.Attack)
        {
            attackDamageApplied = false;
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

        Gizmos.color = attackGizmoColor;
        Gizmos.DrawWireCube(GetAttackBoxCenter(), attackBoxSize);
    }
}
