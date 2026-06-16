using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class RoomBoundaryTrigger : MonoBehaviour
{
    public CameraRoom2D leftRoom;
    public CameraRoom2D rightRoom;
    public bool alwaysShowGizmos = true;
    public Color gizmoColor = new Color(1f, 0.7f, 0.2f, 0.9f);

    private BoxCollider2D triggerCollider;

    private void Awake()
    {
        triggerCollider = GetComponent<BoxCollider2D>();
        triggerCollider.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryTransition(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryTransition(other);
    }

    private void OnDrawGizmos()
    {
        if (!alwaysShowGizmos)
        {
            return;
        }

        if (triggerCollider == null)
        {
            triggerCollider = GetComponent<BoxCollider2D>();
        }

        if (triggerCollider == null)
        {
            return;
        }

        Gizmos.color = gizmoColor;
        Gizmos.DrawWireCube(triggerCollider.bounds.center, triggerCollider.bounds.size);
    }

    private void TryTransition(Collider2D other)
    {
        PlayerMovement player = other.GetComponent<PlayerMovement>();
        if (player == null)
        {
            player = other.GetComponentInParent<PlayerMovement>();
        }

        if (player == null)
        {
            return;
        }

        CameraFollow2D cameraFollow = FindObjectOfType<CameraFollow2D>();
        if (cameraFollow == null)
        {
            return;
        }

        CameraRoom2D targetRoom = ResolveTargetRoom(player);
        if (targetRoom == null || cameraFollow.CurrentRoom == targetRoom)
        {
            return;
        }

        cameraFollow.TransitionToRoom(targetRoom);
    }

    private CameraRoom2D ResolveTargetRoom(PlayerMovement player)
    {
        Rigidbody2D playerRb = player.GetComponent<Rigidbody2D>();
        if (playerRb != null)
        {
            if (playerRb.velocity.x > 0.05f)
            {
                return rightRoom;
            }

            if (playerRb.velocity.x < -0.05f)
            {
                return leftRoom;
            }
        }

        float triggerCenterX = triggerCollider != null ? triggerCollider.bounds.center.x : transform.position.x;
        return player.transform.position.x >= triggerCenterX ? rightRoom : leftRoom;
    }
}
