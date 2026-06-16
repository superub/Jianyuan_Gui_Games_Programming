using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class DeathZone2D : MonoBehaviour
{
    public bool alwaysShowGizmos = true;
    public Color gizmoColor = new Color(1f, 0.1f, 0.1f, 0.35f);

    private BoxCollider2D zoneCollider;

    private void Awake()
    {
        EnsureTrigger();
    }

    private void Reset()
    {
        EnsureTrigger();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        KillPlayer(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        KillPlayer(other);
    }

    private void OnDrawGizmos()
    {
        if (!alwaysShowGizmos)
        {
            return;
        }

        if (zoneCollider == null)
        {
            zoneCollider = GetComponent<BoxCollider2D>();
        }

        if (zoneCollider == null)
        {
            return;
        }

        Gizmos.color = gizmoColor;
        Gizmos.DrawCube(zoneCollider.bounds.center, zoneCollider.bounds.size);
        Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 0.95f);
        Gizmos.DrawWireCube(zoneCollider.bounds.center, zoneCollider.bounds.size);
    }

    private void EnsureTrigger()
    {
        zoneCollider = GetComponent<BoxCollider2D>();
        zoneCollider.isTrigger = true;
    }

    private static void KillPlayer(Collider2D other)
    {
        PlayerHealth playerHealth = other.GetComponent<PlayerHealth>();
        if (playerHealth == null)
        {
            playerHealth = other.GetComponentInParent<PlayerHealth>();
        }

        playerHealth?.KillInstantly();
    }
}
