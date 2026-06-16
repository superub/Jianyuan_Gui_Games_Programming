using UnityEngine;

[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(PlayerMovement))]
public class PlayerAnimatorSync : MonoBehaviour
{
    private static readonly int StateIdHash = Animator.StringToHash("StateId");
    private static readonly int SpeedXHash = Animator.StringToHash("SpeedX");
    private static readonly int VelocityYHash = Animator.StringToHash("VelocityY");
    private static readonly int GroundedHash = Animator.StringToHash("Grounded");
    private static readonly int AttackComboStepHash = Animator.StringToHash("AttackComboStep");
    private static readonly int UnlockedComboCountHash = Animator.StringToHash("UnlockedComboCount");
    private static readonly int AttackIsEnchantedHash = Animator.StringToHash("AttackIsEnchanted");
    private static readonly int EnchantReadyHash = Animator.StringToHash("EnchantReady");
    private static readonly int DashUnlockedHash = Animator.StringToHash("DashUnlocked");
    private static readonly int DoubleJumpUnlockedHash = Animator.StringToHash("DoubleJumpUnlocked");
    private static readonly int EnchantUnlockedHash = Animator.StringToHash("EnchantUnlocked");
    private static readonly int IsBlockingHash = Animator.StringToHash("IsBlocking");
    private static readonly int IsParryingHash = Animator.StringToHash("IsParrying");
    private static readonly int ChargeAttackProgressHash = Animator.StringToHash("ChargeAttackProgress");
    private static readonly int ChargeAttackUnlockedHash = Animator.StringToHash("ChargeAttackUnlocked");
    private static readonly int SwordWaveUnlockedHash = Animator.StringToHash("SwordWaveUnlocked");
    private static readonly int UltimateUnlockedHash = Animator.StringToHash("UltimateUnlocked");

    private Animator animator;
    private PlayerMovement movement;
    private PlayerCombat combat;
    private Rigidbody2D rb;
    private bool hasAttackComboStep;
    private bool hasUnlockedComboCount;
    private bool hasAttackIsEnchanted;
    private bool hasEnchantReady;
    private bool hasDashUnlocked;
    private bool hasDoubleJumpUnlocked;
    private bool hasEnchantUnlocked;
    private bool hasIsBlocking;
    private bool hasIsParrying;
    private bool hasChargeAttackProgress;
    private bool hasChargeAttackUnlocked;
    private bool hasSwordWaveUnlocked;
    private bool hasUltimateUnlocked;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        movement = GetComponent<PlayerMovement>();
        combat = GetComponent<PlayerCombat>();
        rb = GetComponent<Rigidbody2D>();
        CacheOptionalParameters();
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

        if (hasDashUnlocked)
        {
            animator.SetBool(DashUnlockedHash, movement.DashUnlocked);
        }

        if (hasDoubleJumpUnlocked)
        {
            animator.SetBool(DoubleJumpUnlockedHash, movement.DoubleJumpUnlocked);
        }

        if (combat == null)
        {
            combat = GetComponent<PlayerCombat>();
        }

        if (combat == null)
        {
            return;
        }

        if (hasAttackComboStep)
        {
            animator.SetInteger(AttackComboStepHash, combat.ActiveAttackComboStep);
        }

        if (hasUnlockedComboCount)
        {
            animator.SetInteger(UnlockedComboCountHash, combat.UnlockedComboCount);
        }

        if (hasAttackIsEnchanted)
        {
            animator.SetBool(AttackIsEnchantedHash, movement.CurrentState == PlayerState.Attack && combat.IsActiveAttackEnchanted);
        }

        if (hasEnchantReady)
        {
            animator.SetBool(EnchantReadyHash, combat.IsNextAttackEnchanted);
        }

        if (hasEnchantUnlocked)
        {
            animator.SetBool(EnchantUnlockedHash, combat.EnchantUnlocked);
        }

        if (hasIsBlocking)
        {
            animator.SetBool(IsBlockingHash, combat.IsBlocking);
        }

        if (hasIsParrying)
        {
            animator.SetBool(IsParryingHash, combat.IsParrying);
        }

        if (hasChargeAttackProgress)
        {
            animator.SetFloat(ChargeAttackProgressHash, combat.ChargeAttackProgress);
        }

        if (hasChargeAttackUnlocked)
        {
            animator.SetBool(ChargeAttackUnlockedHash, combat.ChargeAttackUnlocked);
        }

        if (hasSwordWaveUnlocked)
        {
            animator.SetBool(SwordWaveUnlockedHash, combat.SwordWaveUnlocked);
        }

        if (hasUltimateUnlocked)
        {
            animator.SetBool(UltimateUnlockedHash, combat.UltimateUnlocked);
        }
    }

    private void CacheOptionalParameters()
    {
        if (animator == null)
        {
            return;
        }

        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            int nameHash = parameter.nameHash;
            hasAttackComboStep |= nameHash == AttackComboStepHash;
            hasUnlockedComboCount |= nameHash == UnlockedComboCountHash;
            hasAttackIsEnchanted |= nameHash == AttackIsEnchantedHash;
            hasEnchantReady |= nameHash == EnchantReadyHash;
            hasDashUnlocked |= nameHash == DashUnlockedHash;
            hasDoubleJumpUnlocked |= nameHash == DoubleJumpUnlockedHash;
            hasEnchantUnlocked |= nameHash == EnchantUnlockedHash;
            hasIsBlocking |= nameHash == IsBlockingHash;
            hasIsParrying |= nameHash == IsParryingHash;
            hasChargeAttackProgress |= nameHash == ChargeAttackProgressHash;
            hasChargeAttackUnlocked |= nameHash == ChargeAttackUnlockedHash;
            hasSwordWaveUnlocked |= nameHash == SwordWaveUnlockedHash;
            hasUltimateUnlocked |= nameHash == UltimateUnlockedHash;
        }
    }
}
