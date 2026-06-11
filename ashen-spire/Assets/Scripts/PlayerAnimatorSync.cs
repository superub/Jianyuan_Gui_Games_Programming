using UnityEngine;

[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(PlayerMovement))]
public class PlayerAnimatorSync : MonoBehaviour
{
    private static readonly int StateIdHash = Animator.StringToHash("StateId");
    private static readonly int SpeedXHash = Animator.StringToHash("SpeedX");
    private static readonly int VelocityYHash = Animator.StringToHash("VelocityY");
    private static readonly int GroundedHash = Animator.StringToHash("Grounded");

    private Animator animator;
    private PlayerMovement movement;
    private Rigidbody2D rb;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        movement = GetComponent<PlayerMovement>();
        rb = GetComponent<Rigidbody2D>();
    }

    private void Update()
    {
        if (animator == null || movement == null)
        {
            return;
        }

        float speedX = rb != null ? Mathf.Abs(rb.velocity.x) : 0f;
        float velocityY = rb != null ? rb.velocity.y : 0f;

        animator.SetInteger(StateIdHash, (int)movement.CurrentState);
        animator.SetFloat(SpeedXHash, speedX);
        animator.SetFloat(VelocityYHash, velocityY);
        animator.SetBool(GroundedHash, movement.IsGrounded);
    }
}
