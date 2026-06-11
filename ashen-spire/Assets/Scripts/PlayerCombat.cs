using UnityEngine;

public class PlayerCombat : MonoBehaviour
{
    public CircleCollider2D attackHitbox;
    public int attackDamage = 1;
    public float attackCooldown = 0.35f;
    public float attackStateDuration = 0.18f;
    public LayerMask enemyLayers;
    public bool alwaysShowDebugGizmos = false;
    public Color attackRangeGizmoColor = Color.red;

    private float nextAttackTime;
    private PlayerMovement playerMovement;

    private void Awake()
    {
        playerMovement = GetComponent<PlayerMovement>();
    }

    private void Update()
    {
        EnsureAttackHitboxReference();

        if (playerMovement == null)
        {
            playerMovement = GetComponent<PlayerMovement>();
        }

        if (Time.time < nextAttackTime)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.J) || Input.GetMouseButtonDown(0))
        {
            if (playerMovement != null && !playerMovement.TryStartAttack(attackStateDuration))
            {
                return;
            }

            Attack();
        }
    }

    private void Attack()
    {
        if (attackHitbox == null)
        {
            return;
        }

        nextAttackTime = Time.time + attackCooldown;

        var results = new Collider2D[16];
        var filter = new ContactFilter2D();
        filter.SetLayerMask(enemyLayers);
        filter.useLayerMask = true;
        filter.useTriggers = true;
        var hitCount = attackHitbox.OverlapCollider(filter, results);

        for (var index = 0; index < hitCount; index++)
        {
            var hitEnemy = results[index];
            if (hitEnemy == null)
            {
                continue;
            }

            if (hitEnemy.TryGetComponent(out SimpleEnemy enemy))
            {
                enemy.TakeDamage(attackDamage);
            }
        }
    }

    private void Reset()
    {
        EnsureAttackHitboxReference();
    }

    private void OnValidate()
    {
        EnsureAttackHitboxReference();
    }

    private void EnsureAttackHitboxReference()
    {
        if (attackHitbox != null)
        {
            return;
        }

        var colliders = GetComponents<CircleCollider2D>();
        foreach (var collider in colliders)
        {
            if (collider != null && collider != attackHitbox && collider.isTrigger && collider.offset.x > 0f)
            {
                attackHitbox = collider;
                return;
            }
        }

        attackHitbox = gameObject.AddComponent<CircleCollider2D>();
        attackHitbox.isTrigger = true;
        attackHitbox.offset = new Vector2(0.68f, 0.58f);
        attackHitbox.radius = 0.95f;
    }

    private Vector3 GetAttackPointWorldPosition()
    {
        return attackHitbox != null ? attackHitbox.bounds.center : transform.position;
    }

    private float GetAttackRadius()
    {
        if (attackHitbox == null)
        {
            return 0.85f;
        }

        return attackHitbox.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y));
    }

    private void OnDrawGizmos()
    {
        if (!alwaysShowDebugGizmos)
        {
            return;
        }

        Gizmos.color = attackRangeGizmoColor;
        Gizmos.DrawWireSphere(GetAttackPointWorldPosition(), GetAttackRadius());
    }
}
