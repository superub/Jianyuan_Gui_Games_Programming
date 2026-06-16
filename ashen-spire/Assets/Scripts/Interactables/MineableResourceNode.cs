using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class MineableResourceNode : MonoBehaviour, IStatueRespawnable
{
    [Header("Health")]
    public int maxHealth = 3;
    public bool showHealthBar = false;
    public Vector3 healthBarWorldOffset = new Vector3(0f, 0.9f, 0f);

    [Header("Respawn")]
    public bool respawnAtStatue = true;

    [Header("Drops")]
    public ItemDrop[] drops;
    public InventoryItemPickup pickupPrefab;

    [Header("Drop Physics")]
    public Vector2 dropOffset = new Vector2(0f, 0.35f);
    public float scatterRadius = 0.25f;
    public Vector2 initialVelocity = new Vector2(0.35f, 1.8f);
    public bool randomizeLaunchDirection = true;

    private int currentHealth;
    private bool depleted;
    private Vector3 spawnPosition;
    private Collider2D nodeCollider;
    private SpriteRenderer spriteRenderer;
    public bool CanRespawnAtStatue => respawnAtStatue;

    private void Awake()
    {
        spawnPosition = transform.position;
        nodeCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        StatueRespawnManager.Register(this);
        currentHealth = Mathf.Max(1, maxHealth);
        EnsureSpriteMaterial();
    }

    private void OnValidate()
    {
        maxHealth = Mathf.Max(1, maxHealth);
        scatterRadius = Mathf.Max(0f, scatterRadius);
        EnsureSpriteMaterial();
    }

    public void TakeDamage(int damage)
    {
        if (depleted || damage <= 0)
        {
            return;
        }

        currentHealth = Mathf.Max(0, currentHealth - damage);
        if (currentHealth <= 0)
        {
            depleted = true;
            DropLoot();
            if (respawnAtStatue)
            {
                DespawnForStatueRespawn();
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }

    public void DespawnForStatueRespawn()
    {
        if (!respawnAtStatue)
        {
            Destroy(gameObject);
            return;
        }

        if (nodeCollider != null)
        {
            nodeCollider.enabled = false;
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = false;
        }
    }

    public void RespawnFromStatue()
    {
        if (!respawnAtStatue)
        {
            return;
        }

        transform.position = spawnPosition;
        currentHealth = Mathf.Max(1, maxHealth);
        depleted = false;

        if (nodeCollider == null)
        {
            nodeCollider = GetComponent<Collider2D>();
        }

        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        if (nodeCollider != null)
        {
            nodeCollider.enabled = true;
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = true;
        }
    }

    private void DropLoot()
    {
        if (drops == null)
        {
            return;
        }

        foreach (ItemDrop drop in drops)
        {
            if (drop == null || drop.item == null || drop.quantity <= 0 || Random.value > drop.dropChance)
            {
                continue;
            }

            SpawnDrop(drop);
        }
    }

    private void SpawnDrop(ItemDrop drop)
    {
        Vector2 randomOffset = Random.insideUnitCircle * scatterRadius;
        Vector3 spawnPosition = transform.position + (Vector3)(dropOffset + randomOffset);

        InventoryItemPickup pickup;
        if (pickupPrefab != null)
        {
            pickup = Instantiate(pickupPrefab, spawnPosition, Quaternion.identity);
        }
        else
        {
            GameObject pickupObject = new GameObject($"{drop.item.displayName} Pickup");
            pickupObject.transform.position = spawnPosition;
            CircleCollider2D pickupCollider = pickupObject.AddComponent<CircleCollider2D>();
            pickupCollider.isTrigger = true;
            pickupCollider.radius = 0.35f;
            pickup = pickupObject.AddComponent<InventoryItemPickup>();
        }

        pickup.item = drop.item;
        pickup.quantity = drop.quantity;
        pickup.removeOnStatueRest = true;
        StatueRespawnManager.Register(pickup);
        LaunchPickup(pickup);
    }

    private void LaunchPickup(InventoryItemPickup pickup)
    {
        Rigidbody2D pickupRigidbody = pickup != null ? pickup.GetComponent<Rigidbody2D>() : null;
        if (pickupRigidbody == null)
        {
            return;
        }

        float horizontalDirection = randomizeLaunchDirection && Random.value < 0.5f ? -1f : 1f;
        pickupRigidbody.velocity = new Vector2(initialVelocity.x * horizontalDirection, initialVelocity.y);
    }

    private void OnGUI()
    {
        if (!showHealthBar || depleted || Camera.main == null)
        {
            return;
        }

        Vector3 screenPosition = Camera.main.WorldToScreenPoint(transform.position + healthBarWorldOffset);
        if (screenPosition.z <= 0f)
        {
            return;
        }

        float width = 64f;
        float height = 8f;
        Rect backRect = new Rect(screenPosition.x - width * 0.5f, Screen.height - screenPosition.y, width, height);
        float healthRatio = Mathf.Clamp01((float)currentHealth / Mathf.Max(1, maxHealth));
        Rect fillRect = new Rect(backRect.x + 1f, backRect.y + 1f, (width - 2f) * healthRatio, height - 2f);

        GUI.color = new Color(0.08f, 0.05f, 0.03f, 0.9f);
        GUI.DrawTexture(backRect, Texture2D.whiteTexture);
        GUI.color = new Color(0.9f, 0.42f, 0.18f, 0.95f);
        GUI.DrawTexture(fillRect, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    private void EnsureSpriteMaterial()
    {
        SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null || spriteRenderer.sharedMaterial != null)
        {
            return;
        }

        Shader spriteShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (spriteShader == null)
        {
            spriteShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
        }

        if (spriteShader == null)
        {
            spriteShader = Shader.Find("Sprites/Default");
        }

        if (spriteShader != null)
        {
            spriteRenderer.sharedMaterial = new Material(spriteShader);
        }
    }

    private void OnDestroy()
    {
        StatueRespawnManager.Unregister(this);
    }
}
