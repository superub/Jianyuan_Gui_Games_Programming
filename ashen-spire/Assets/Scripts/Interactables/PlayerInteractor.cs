using UnityEngine;

[DisallowMultipleComponent]
public class PlayerInteractor : MonoBehaviour
{
    [Header("Input")]
    public KeyCode interactKey = KeyCode.E;

    [Header("Detection")]
    public float interactionRadius = 1.2f;
    public LayerMask interactableLayers = ~0;
    public bool showPrompt = true;

    private readonly Collider2D[] overlapResults = new Collider2D[16];
    private PlayerInventory inventory;
    private IPlayerInteractable currentInteractable;

    public static PlayerInteractor GetOrAdd(GameObject owner)
    {
        if (owner == null)
        {
            return null;
        }

        PlayerInteractor interactor = owner.GetComponent<PlayerInteractor>();
        if (interactor == null)
        {
            interactor = owner.AddComponent<PlayerInteractor>();
        }

        return interactor;
    }

    private void Awake()
    {
        inventory = PlayerInventory.GetOrAdd(gameObject);
    }

    private void Update()
    {
        if (inventory == null)
        {
            inventory = PlayerInventory.GetOrAdd(gameObject);
        }

        currentInteractable = FindNearestInteractable();
        if (currentInteractable != null && Input.GetKeyDown(interactKey) && currentInteractable.CanInteract(inventory))
        {
            currentInteractable.Interact(inventory);
        }
    }

    private void OnGUI()
    {
        if (!showPrompt || currentInteractable == null || !currentInteractable.CanInteract(inventory) || Camera.main == null)
        {
            return;
        }

        Vector3 worldPosition = transform.position + Vector3.up * 1.2f;
        Vector3 screenPosition = Camera.main.WorldToScreenPoint(worldPosition);
        if (screenPosition.z <= 0f)
        {
            return;
        }

        Rect promptRect = new Rect(screenPosition.x - 120f, Screen.height - screenPosition.y - 20f, 240f, 22f);
        GUI.Label(promptRect, $"[{interactKey}] {currentInteractable.InteractionPrompt}");
    }

    private IPlayerInteractable FindNearestInteractable()
    {
        int hitCount = Physics2D.OverlapCircleNonAlloc(transform.position, interactionRadius, overlapResults, interactableLayers);
        IPlayerInteractable bestInteractable = null;
        float bestDistance = float.MaxValue;

        for (int index = 0; index < hitCount; index++)
        {
            Collider2D hit = overlapResults[index];
            if (hit == null)
            {
                continue;
            }

            IPlayerInteractable interactable = GetInteractableFromCollider(hit, inventory);
            if (interactable == null || !interactable.CanInteract(inventory))
            {
                continue;
            }

            float distance = Vector2.Distance(transform.position, hit.transform.position);
            if (distance < bestDistance)
            {
                bestInteractable = interactable;
                bestDistance = distance;
            }
        }

        return bestInteractable;
    }

    private static IPlayerInteractable GetInteractableFromCollider(Collider2D hit, PlayerInventory inventory)
    {
        if (hit == null)
        {
            return null;
        }

        MonoBehaviour[] behaviours = hit.GetComponentsInParent<MonoBehaviour>();
        foreach (MonoBehaviour behaviour in behaviours)
        {
            if (behaviour is IPlayerInteractable interactable && interactable.CanInteract(inventory))
            {
                return interactable;
            }
        }

        return null;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.4f, 0.9f, 1f, 0.85f);
        Gizmos.DrawWireSphere(transform.position, interactionRadius);
    }
}
