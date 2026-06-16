using System;
using UnityEngine;

[Serializable]
public class ChestReward
{
    public ItemDefinition item;
    public int quantity = 1;
}

[RequireComponent(typeof(Collider2D))]
public class ChestInteractable : MonoBehaviour, IPlayerInteractable
{
    [Header("Identity")]
    public string chestName = "Treasure Chest";
    public string openVerb = "Open";

    [Header("Rewards")]
    public ChestReward[] rewards = new ChestReward[0];
    public bool startsOpened;

    [Header("Visual")]
    public SpriteRenderer spriteRenderer;
    public Color closedColor = Color.white;
    public Color openedColor = new Color(0.72f, 0.72f, 0.72f, 1f);

    [Header("Debug")]
    public bool alwaysShowDebugGizmos = false;
    public Color interactionGizmoColor = new Color(1f, 0.82f, 0.25f, 0.9f);

    private bool isOpened;

    public string InteractionPrompt => isOpened ? $"{chestName} opened" : $"{openVerb} {chestName}";

    private void Awake()
    {
        isOpened = startsOpened;
        EnsureCollider();
        EnsureVisual();
    }

    private void Reset()
    {
        EnsureCollider();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        EnsureVisual();
    }

    private void OnValidate()
    {
        if (rewards != null)
        {
            foreach (ChestReward reward in rewards)
            {
                if (reward != null)
                {
                    reward.quantity = Mathf.Max(1, reward.quantity);
                }
            }
        }

        EnsureCollider();
        EnsureVisual();
    }

    public bool CanInteract(PlayerInventory inventory)
    {
        return inventory != null && !isOpened;
    }

    public void Interact(PlayerInventory inventory)
    {
        if (!CanInteract(inventory))
        {
            return;
        }

        if (rewards != null)
        {
            foreach (ChestReward reward in rewards)
            {
                if (reward?.item != null)
                {
                    inventory.AddItem(reward.item, Mathf.Max(1, reward.quantity));
                }
            }
        }

        isOpened = true;
        ApplyVisualState();
    }

    private void EnsureCollider()
    {
        Collider2D chestCollider = GetComponent<Collider2D>();
        if (chestCollider != null)
        {
            chestCollider.isTrigger = true;
        }
    }

    private void EnsureVisual()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        ApplyVisualState();
    }

    private void ApplyVisualState()
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.color = isOpened || startsOpened ? openedColor : closedColor;
        }
    }

    private void OnDrawGizmos()
    {
        if (!alwaysShowDebugGizmos)
        {
            return;
        }

        DrawInteractionGizmo();
    }

    private void OnDrawGizmosSelected()
    {
        DrawInteractionGizmo();
    }

    private void DrawInteractionGizmo()
    {
        Collider2D chestCollider = GetComponent<Collider2D>();
        if (chestCollider == null)
        {
            return;
        }

        Gizmos.color = interactionGizmoColor;
        Gizmos.DrawWireCube(chestCollider.bounds.center, chestCollider.bounds.size);
    }
}
