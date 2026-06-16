using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class InventoryItemPickup : MonoBehaviour, IPlayerInteractable, IStatueRespawnable
{
    [Header("Item")]
    public ItemDefinition item;
    public int quantity = 1;

    [Header("Interaction")]
    public bool autoPickupOnTrigger = false;
    public string customPrompt;
    public bool destroyWhenCollected = true;
    public bool removeOnStatueRest = false;

    [Header("Visual")]
    public SpriteRenderer spriteRenderer;

    public string InteractionPrompt
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(customPrompt))
            {
                return customPrompt;
            }

            string itemName = item != null ? item.displayName : "Item";
            return $"Pick up {itemName}";
        }
    }
    public bool CanRespawnAtStatue => removeOnStatueRest;

    private void Awake()
    {
        if (removeOnStatueRest)
        {
            StatueRespawnManager.Register(this);
        }

        EnsureVisual();
        IgnorePlayerCollisions();
    }

    private void Start()
    {
        IgnorePlayerCollisions();
    }

    private void Reset()
    {
        Collider2D itemCollider = GetComponent<Collider2D>();
        itemCollider.isTrigger = true;
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    private void OnValidate()
    {
        quantity = Mathf.Max(1, quantity);
        EnsureVisual();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
        if (playerHealth != null)
        {
            IgnoreCollisionsWithPlayer(playerHealth);
        }

        if (!autoPickupOnTrigger)
        {
            return;
        }

        PlayerInventory inventory = playerHealth != null
            ? PlayerInventory.GetOrAdd(playerHealth.gameObject)
            : other.GetComponentInParent<PlayerInventory>();
        if (inventory != null)
        {
            Interact(inventory);
        }
    }

    public bool CanInteract(PlayerInventory inventory)
    {
        return inventory != null && item != null && quantity > 0;
    }

    public void Interact(PlayerInventory inventory)
    {
        if (!CanInteract(inventory))
        {
            return;
        }

        if (inventory.AddItem(item, quantity) && destroyWhenCollected)
        {
            Destroy(gameObject);
        }
    }

    public void DespawnForStatueRespawn()
    {
        if (removeOnStatueRest)
        {
            Destroy(gameObject);
        }
    }

    public void RespawnFromStatue()
    {
        if (removeOnStatueRest)
        {
            Destroy(gameObject);
        }
    }

    private void EnsureVisual()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        if (spriteRenderer == null)
        {
            return;
        }

        if (item != null && item.icon != null)
        {
            spriteRenderer.sprite = item.icon;
        }

        if (spriteRenderer.sharedMaterial == null)
        {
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
    }

    private void IgnorePlayerCollisions()
    {
        PlayerHealth[] players = FindObjectsOfType<PlayerHealth>();
        foreach (PlayerHealth player in players)
        {
            IgnoreCollisionsWithPlayer(player);
        }
    }

    private void IgnoreCollisionsWithPlayer(PlayerHealth playerHealth)
    {
        if (playerHealth == null)
        {
            return;
        }

        Collider2D[] pickupColliders = GetComponents<Collider2D>();
        Collider2D[] playerColliders = playerHealth.GetComponentsInChildren<Collider2D>();

        foreach (Collider2D pickupCollider in pickupColliders)
        {
            if (pickupCollider == null || pickupCollider.isTrigger)
            {
                continue;
            }

            foreach (Collider2D playerCollider in playerColliders)
            {
                if (playerCollider != null)
                {
                    Physics2D.IgnoreCollision(pickupCollider, playerCollider, true);
                }
            }
        }
    }

    private void OnDestroy()
    {
        StatueRespawnManager.Unregister(this);
    }
}
