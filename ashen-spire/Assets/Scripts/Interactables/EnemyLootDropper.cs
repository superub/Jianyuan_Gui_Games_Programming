using System;
using UnityEngine;

[Serializable]
public class ItemDrop
{
    public ItemDefinition item;
    public int quantity = 1;
    [Range(0f, 1f)] public float dropChance = 1f;
}

public class EnemyLootDropper : MonoBehaviour
{
    [Header("Drops")]
    public ItemDrop[] drops;
    public InventoryItemPickup pickupPrefab;

    [Header("Spawn")]
    public Vector2 dropOffset = new Vector2(0f, 0.35f);
    public float scatterRadius = 0.25f;
    public Vector2 initialVelocity = new Vector2(0.35f, 1.8f);
    public bool randomizeLaunchDirection = true;

    public bool HasConfiguredDrops
    {
        get
        {
            if (drops == null)
            {
                return false;
            }

            foreach (ItemDrop drop in drops)
            {
                if (drop != null && drop.item != null && drop.quantity > 0 && drop.dropChance > 0f)
                {
                    return true;
                }
            }

            return false;
        }
    }

    public void DropLoot()
    {
        if (drops == null)
        {
            return;
        }

        foreach (ItemDrop drop in drops)
        {
            if (drop == null || drop.item == null || drop.quantity <= 0 || UnityEngine.Random.value > drop.dropChance)
            {
                continue;
            }

            SpawnDrop(drop);
        }
    }

    private void SpawnDrop(ItemDrop drop)
    {
        Vector2 randomOffset = UnityEngine.Random.insideUnitCircle * Mathf.Max(0f, scatterRadius);
        Vector3 spawnPosition = transform.position + (Vector3)(dropOffset + randomOffset);

        InventoryItemPickup pickup = null;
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
        if (pickup == null)
        {
            return;
        }

        Rigidbody2D pickupRigidbody = pickup.GetComponent<Rigidbody2D>();
        if (pickupRigidbody == null)
        {
            return;
        }

        float horizontalDirection = randomizeLaunchDirection && UnityEngine.Random.value < 0.5f ? -1f : 1f;
        pickupRigidbody.velocity = new Vector2(initialVelocity.x * horizontalDirection, initialVelocity.y);
    }
}
