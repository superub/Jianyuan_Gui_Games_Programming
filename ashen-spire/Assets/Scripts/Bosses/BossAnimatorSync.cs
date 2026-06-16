using UnityEngine;

[RequireComponent(typeof(FallenKnightBoss))]
public class BossAnimatorSync : MonoBehaviour
{
    private static readonly int StateIdHash = Animator.StringToHash("StateId");
    private static readonly int SpeedXHash = Animator.StringToHash("SpeedX");
    private static readonly int PhaseHash = Animator.StringToHash("Phase");
    private static readonly int IsDeadHash = Animator.StringToHash("IsDead");

    private Animator animator;
    private FallenKnightBoss boss;
    private Rigidbody2D rb;
    private BossState lastState;
    private bool hasState;

    private void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        boss = GetComponent<FallenKnightBoss>();
        rb = GetComponent<Rigidbody2D>();
    }

    private void LateUpdate()
    {
        SyncAnimator(false);
    }

    public void SyncAnimator(bool forceEvaluate = true)
    {
        if (animator == null || boss == null)
        {
            return;
        }

        float speedX = rb != null ? Mathf.Abs(rb.velocity.x) : 0f;
        animator.SetInteger(StateIdHash, (int)boss.CurrentState);
        animator.SetFloat(SpeedXHash, speedX);
        animator.SetInteger(PhaseHash, boss.IsPhase2 ? 2 : 1);
        animator.SetBool(IsDeadHash, boss.IsDead);

        if (!hasState || lastState != boss.CurrentState)
        {
            animator.CrossFade(boss.CurrentState.ToString(), 0.05f, 0);
            lastState = boss.CurrentState;
            hasState = true;
        }

        if (forceEvaluate)
        {
            animator.Update(0f);
        }
    }
}
