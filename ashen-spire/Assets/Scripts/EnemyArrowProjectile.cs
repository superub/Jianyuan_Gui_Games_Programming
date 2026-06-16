using UnityEngine;

public class EnemyArrowProjectile : MonoBehaviour
{
    private float direction = 1f;
    private float speed = 8f;
    private float despawnAt;
    private int damage = 1;
    private LayerMask playerLayers;
    private LayerMask obstacleLayers;
    private bool hasHit;

    private void Awake()
    {
        EnsurePhysicsSetup();
    }

    public void Initialize(float moveDirection, float moveSpeed, float lifetime, int hitDamage, LayerMask targetLayers, LayerMask blockLayers)
    {
        EnsurePhysicsSetup();
        direction = moveDirection >= 0f ? 1f : -1f;
        speed = Mathf.Max(0f, moveSpeed);
        despawnAt = Time.time + Mathf.Max(0.05f, lifetime);
        damage = Mathf.Max(1, hitDamage);
        playerLayers = targetLayers;
        obstacleLayers = blockLayers;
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
        if (hasHit)
        {
            return;
        }

        if (IsInBlockLayer(other.gameObject.layer))
        {
            hasHit = true;
            Destroy(gameObject);
            return;
        }

        if (!IsInTargetLayer(other.gameObject.layer))
        {
            return;
        }

        PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
        if (playerHealth == null)
        {
            return;
        }

        hasHit = true;
        playerHealth.TakeDamage(damage);
        Destroy(gameObject);
    }

    private bool IsInTargetLayer(int layer)
    {
        return playerLayers.value == 0 || (playerLayers.value & (1 << layer)) != 0;
    }

    private bool IsInBlockLayer(int layer)
    {
        return obstacleLayers.value != 0 && (obstacleLayers.value & (1 << layer)) != 0;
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
            box.size = new Vector2(0.7f, 0.16f);
            hitCollider = box;
        }

        hitCollider.isTrigger = true;
    }
}
