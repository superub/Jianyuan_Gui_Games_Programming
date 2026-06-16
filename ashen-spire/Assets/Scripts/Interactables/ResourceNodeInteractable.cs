using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class ResourceNodeInteractable : MonoBehaviour, IPlayerInteractable, IStatueRespawnable
{
    [Header("Resource")]
    public string nodeName = "Ore Vein";
    public ItemDefinition harvestedItem;
    public int quantityPerHarvest = 1;
    public int harvestsAvailable = 1;

    [Header("Interaction")]
    public string interactionVerb = "Mine";
    public bool destroyWhenDepleted = true;

    [Header("Respawn")]
    public bool respawnAtStatue = true;

    public string InteractionPrompt => $"{interactionVerb} {nodeName}";
    public bool CanRespawnAtStatue => respawnAtStatue;

    private int remainingHarvests;
    private Vector3 spawnPosition;
    private Collider2D nodeCollider;
    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        spawnPosition = transform.position;
        nodeCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        StatueRespawnManager.Register(this);
        remainingHarvests = Mathf.Max(1, harvestsAvailable);
    }

    private void Reset()
    {
        Collider2D nodeCollider = GetComponent<Collider2D>();
        nodeCollider.isTrigger = true;
    }

    private void OnValidate()
    {
        quantityPerHarvest = Mathf.Max(1, quantityPerHarvest);
        harvestsAvailable = Mathf.Max(1, harvestsAvailable);
    }

    public bool CanInteract(PlayerInventory inventory)
    {
        return inventory != null && harvestedItem != null && remainingHarvests > 0;
    }

    public void Interact(PlayerInventory inventory)
    {
        if (!CanInteract(inventory))
        {
            return;
        }

        if (!inventory.AddItem(harvestedItem, quantityPerHarvest))
        {
            return;
        }

        remainingHarvests--;
        if (remainingHarvests <= 0 && destroyWhenDepleted)
        {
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
        remainingHarvests = Mathf.Max(1, harvestsAvailable);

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

    private void OnDestroy()
    {
        StatueRespawnManager.Unregister(this);
    }
}
