using UnityEngine;

[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(SimpleEnemy))]
public class EnemyAnimatorSync : MonoBehaviour
{
    private static readonly int StateIdHash = Animator.StringToHash("StateId");
    private static readonly int SpeedXHash = Animator.StringToHash("SpeedX");
    private static readonly int HasSightHash = Animator.StringToHash("HasSight");

    private Animator animator;
    private SimpleEnemy enemy;
    private Rigidbody2D rb;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        enemy = GetComponent<SimpleEnemy>();
        rb = GetComponent<Rigidbody2D>();
    }

    private void Update()
    {
        if (animator == null || enemy == null)
        {
            return;
        }

        float speedX = rb != null ? Mathf.Abs(rb.velocity.x) : 0f;
        animator.SetInteger(StateIdHash, (int)enemy.CurrentState);
        animator.SetFloat(SpeedXHash, speedX);
        animator.SetBool(HasSightHash, enemy.HasSightOnPlayer);
    }
}
