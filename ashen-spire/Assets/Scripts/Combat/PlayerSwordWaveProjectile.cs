using System.Collections.Generic;
using UnityEngine;

public class PlayerSwordWaveProjectile : MonoBehaviour
{
    private readonly HashSet<int> damagedTargets = new HashSet<int>();

    private float direction = 1f;
    private float speed = 9f;
    private float despawnAt;
    private int damage = 1;
    private float poiseDamage;
    private LayerMask targetLayers;
    private int remainingHits = 1;

    private void Awake()
    {
        EnsurePhysicsSetup();
    }

    public void Initialize(float moveDirection, float moveSpeed, float lifetime, int hitDamage, float hitPoiseDamage, LayerMask layers, int pierceTargets)
    {
        EnsurePhysicsSetup();
        direction = moveDirection >= 0f ? 1f : -1f;
        speed = Mathf.Max(0f, moveSpeed);
        despawnAt = Time.time + Mathf.Max(0.05f, lifetime);
        damage = Mathf.Max(1, hitDamage);
        poiseDamage = Mathf.Max(0f, hitPoiseDamage);
        targetLayers = layers;
        remainingHits = Mathf.Max(1, pierceTargets);
    }

    private void Update()
    {
        transform.position += Vector3.right * (direction * speed * Time.deltaTime);

        if (Time.time >= despawnAt)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsInTargetLayer(other.gameObject.layer))
        {
            return;
        }

        int targetId = ResolveTargetId(other);
        if (damagedTargets.Contains(targetId))
        {
            return;
        }

        if (!PlayerCombat.ApplyDamageToTarget(other, damage, poiseDamage))
        {
            return;
        }

        damagedTargets.Add(targetId);
        remainingHits--;

        if (remainingHits <= 0)
        {
            Destroy(gameObject);
        }
    }

    private bool IsInTargetLayer(int layer)
    {
        return (targetLayers.value & (1 << layer)) != 0;
    }

    private void EnsurePhysicsSetup()
    {
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody2D>();
        }

        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.simulated = true;

        Collider2D hitCollider = GetComponent<Collider2D>();
        if (hitCollider == null)
        {
            BoxCollider2D box = gameObject.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.2f, 0.38f);
            hitCollider = box;
        }

        hitCollider.isTrigger = true;
    }

    private static int ResolveTargetId(Collider2D other)
    {
        SimpleEnemy enemy = other.GetComponentInParent<SimpleEnemy>();
        if (enemy != null)
        {
            return enemy.GetInstanceID();
        }

        RangedEnemy rangedEnemy = other.GetComponentInParent<RangedEnemy>();
        if (rangedEnemy != null)
        {
            return rangedEnemy.GetInstanceID();
        }

        FallenKnightBoss boss = other.GetComponentInParent<FallenKnightBoss>();
        if (boss != null)
        {
            return boss.GetInstanceID();
        }

        MineableResourceNode resourceNode = other.GetComponentInParent<MineableResourceNode>();
        if (resourceNode != null)
        {
            return resourceNode.GetInstanceID();
        }

        return other.GetInstanceID();
    }
}
