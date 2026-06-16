using UnityEngine;

[RequireComponent(typeof(RangedEnemy))]
public class RangedEnemyAnimatorSync : MonoBehaviour
{
    private static readonly int StateIdHash = Animator.StringToHash("StateId");
    private static readonly int SpeedXHash = Animator.StringToHash("SpeedX");
    private static readonly int HasSightHash = Animator.StringToHash("HasSight");

    private Animator animator;
    private RangedEnemy enemy;
    private Rigidbody2D rb;

    private void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        enemy = GetComponent<RangedEnemy>();
        rb = GetComponent<Rigidbody2D>();
    }

    private void LateUpdate()
    {
        SyncAnimator(false);
    }

    public void SyncAnimator(bool forceEvaluate = true)
    {
        if (animator == null || enemy == null)
        {
            return;
        }

        float speedX = rb != null ? Mathf.Abs(rb.velocity.x) : 0f;
        animator.SetInteger(StateIdHash, (int)enemy.CurrentState);
        animator.SetFloat(SpeedXHash, speedX);
        animator.SetBool(HasSightHash, enemy.HasSightOnPlayer);

        if (forceEvaluate)
        {
            animator.Update(0f);
        }
    }
}
