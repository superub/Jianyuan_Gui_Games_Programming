using UnityEngine;

[DisallowMultipleComponent]
public class NpcAutoFacePlayer : MonoBehaviour
{
    public bool facePlayer = true;
    public bool spriteFacesRight = false;
    public bool onlyFaceInRange = true;
    public float faceRadius = 3.5f;
    public Transform visualRoot;

    private Transform player;

    private void Awake()
    {
        EnsureVisualRoot();
        FindPlayer();
    }

    private void Reset()
    {
        EnsureVisualRoot();
    }

    private void Update()
    {
        if (!facePlayer)
        {
            return;
        }

        if (player == null)
        {
            FindPlayer();
            return;
        }

        if (onlyFaceInRange && Vector2.Distance(transform.position, player.position) > faceRadius)
        {
            return;
        }

        FacePlayer();
    }

    private void FacePlayer()
    {
        float deltaX = player.position.x - transform.position.x;
        if (Mathf.Abs(deltaX) < 0.02f)
        {
            return;
        }

        Transform target = visualRoot != null ? visualRoot : transform;
        bool playerIsOnRight = deltaX > 0f;
        float facingScaleSign = playerIsOnRight == spriteFacesRight ? 1f : -1f;
        Vector3 scale = target.localScale;
        scale.x = Mathf.Abs(scale.x) * facingScaleSign;
        target.localScale = scale;
    }

    private void FindPlayer()
    {
        PlayerMovement playerMovement = FindObjectOfType<PlayerMovement>();
        player = playerMovement != null ? playerMovement.transform : null;
    }

    private void EnsureVisualRoot()
    {
        if (visualRoot != null)
        {
            return;
        }

        SpriteRenderer spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        visualRoot = spriteRenderer != null ? spriteRenderer.transform : transform;
    }
}
