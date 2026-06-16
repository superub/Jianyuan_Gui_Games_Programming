using System.Collections;
using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CapsuleCollider2D))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Move")]
    public float moveSpeed = 5f;
    public float jumpForce = 12f;
    public int maxJumpCount = 2;

    [Header("Resource Costs")]
    public float jumpStaminaCost = 12f;
    public float doubleJumpStaminaCost = 18f;
    public float dashStaminaCost = 25f;

    [Header("Dash")]
    public float dashSpeed = 11f;
    public float dashDuration = 0.18f;
    public float dashCooldown = 0.45f;
    public bool allowAirDash = true;
    public bool dashStopsVerticalVelocity = true;

    [Header("Wall Slide")]
    public bool enableWallSlide = true;
    public LayerMask wallLayer;
    public float wallCheckDistance = 0.1f;
    public float wallSlideSpeed = 0.01f;
    public float wallCheckHeightMultiplier = 0.82f;
    public float wallJumpHorizontalForce = 7.5f;
    public float wallJumpVerticalForce = 12.5f;
    public float wallJumpInputLockTime = 0.12f;

    [Header("Ground Check")]
    public CircleCollider2D groundProbe;
    public LayerMask groundLayer;
    public bool alwaysShowDebugGizmos = false;
    public Color groundCheckGizmoColor = Color.green;
    public Color bodyBoundsGizmoColor = Color.cyan;
    public Color wallCheckGizmoColor = Color.yellow;

    [Header("Landing")]
    public float landingStateDuration = 0.08f;
    public float landingTriggerVelocity = -6f;

    [Header("Combat Movement")]
    [Range(0f, 1f)] public float attackMoveSpeedMultiplier = 0.5f;

    private Rigidbody2D rb;
    private CapsuleCollider2D capsuleCollider;
    private float moveInput;
    private bool isGrounded;
    private bool facingRight = true;
    private bool isDashing;
    private int jumpsUsed;
    private float nextDashTime;
    private float dashDirection = 1f;
    private float defaultGravityScale;
    private PlayerState currentState;
    private PlayerState lockedState;
    private bool hasLockedState;
    private float stateLockUntil;
    private bool isTouchingWallLeft;
    private bool isTouchingWallRight;
    private bool isWallSliding;
    private bool usedDoubleJumpThisAir;
    private float wallJumpInputLockUntil;
    private float landingStateUntil;
    private PlayerProgression playerProgression;
    private PlayerResources playerResources;
    private bool dashUnlocked;
    private bool doubleJumpUnlocked;
    private float progressionMoveSpeedBonus;

    public event Action<PlayerState> StateChanged;

    public bool FacingRight => facingRight;
    public bool IsGrounded => isGrounded;
    public bool IsDashing => isDashing;
    public int RemainingJumps => Mathf.Max(0, maxJumpCount - jumpsUsed);
    public PlayerState CurrentState => currentState;
    public bool IsDead => currentState == PlayerState.Dead;
    public bool IsWallSliding => isWallSliding;
    public bool DashUnlocked => dashUnlocked;
    public bool DoubleJumpUnlocked => doubleJumpUnlocked;
    public bool CanAcceptMoveInput => !IsDead && !IsMovementLocked();
    public bool CanAttack => CanStartCombatAction();
    public bool CanJump => !IsDead && !IsMovementLocked() && !isDashing;
    public bool CanDash => dashUnlocked && !IsDead && !IsMovementLocked() && !isDashing;

    private void Awake()
    {
        EnsureGroundProbeReference();
        rb = GetComponent<Rigidbody2D>();
        capsuleCollider = GetComponent<CapsuleCollider2D>();
        playerProgression = PlayerProgression.GetOrAdd(gameObject);
        playerResources = PlayerResources.GetOrAdd(gameObject);
        defaultGravityScale = rb.gravityScale;
        SetState(PlayerState.Idle);
    }

    private void Reset()
    {
        EnsureGroundProbeReference();
    }

    private void OnValidate()
    {
        EnsureGroundProbeReference();
    }

    private void Update()
    {
        float verticalVelocityBeforeGroundCheck = rb != null ? rb.velocity.y : 0f;
        bool wasGroundedBeforeCheck = isGrounded;
        UpdateGroundedState();
        UpdateLandingState(wasGroundedBeforeCheck, verticalVelocityBeforeGroundCheck);
        UpdateStateLock();

        float rawMoveInput = Time.time < wallJumpInputLockUntil ? 0f : Input.GetAxisRaw("Horizontal");
        moveInput = CanAcceptMoveInput || CanMoveDuringAttackLock() ? rawMoveInput : 0f;
        UpdateWallState(rawMoveInput);

        if (IsDead)
        {
            RefreshState();
            return;
        }

        if (CanJump && Input.GetButtonDown("Jump"))
        {
            TryJump();
        }

        if (CanDash && (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift) || Input.GetKeyDown(KeyCode.K)))
        {
            TryDash();
        }

        if (!isDashing && !IsLockedIn(PlayerState.Hurt))
        {
            Flip(rawMoveInput);
        }

        RefreshState();
    }

    private void FixedUpdate()
    {
        if (IsDead)
        {
            rb.velocity = Vector2.zero;
            return;
        }

        if (isDashing)
        {
            rb.velocity = new Vector2(dashDirection * dashSpeed, dashStopsVerticalVelocity ? 0f : rb.velocity.y);
            return;
        }

        if (isWallSliding)
        {
            rb.velocity = new Vector2(0f, -wallSlideSpeed);
            return;
        }

        float horizontalVelocity = 0f;
        if (CanAcceptMoveInput)
        {
            horizontalVelocity = moveInput * GetCurrentMoveSpeed();
        }
        else if (CanMoveDuringAttackLock())
        {
            horizontalVelocity = moveInput * GetCurrentMoveSpeed() * Mathf.Clamp01(attackMoveSpeedMultiplier);
        }

        rb.velocity = new Vector2(horizontalVelocity, rb.velocity.y);
    }

    private void UpdateGroundedState()
    {
        if (groundProbe == null)
        {
            isGrounded = false;
            return;
        }

        isGrounded = groundProbe.IsTouchingLayers(groundLayer);

        if (isGrounded && rb.velocity.y <= 0.05f)
        {
            jumpsUsed = 0;
            usedDoubleJumpThisAir = false;
        }
    }

    private void TryJump()
    {
        int allowedJumpCount = GetAllowedJumpCount();
        if (!CanJump || allowedJumpCount <= 0)
        {
            return;
        }

        if (isWallSliding)
        {
            if (jumpsUsed >= allowedJumpCount)
            {
                return;
            }

            PerformWallJump();
            return;
        }

        if (isGrounded && rb.velocity.y <= 0.05f)
        {
            jumpsUsed = 0;
        }

        if (jumpsUsed >= allowedJumpCount)
        {
            return;
        }

        bool isExtraJump = !isGrounded && jumpsUsed > 0;
        float staminaCost = isExtraJump ? doubleJumpStaminaCost : jumpStaminaCost;
        if (!TrySpendStamina(staminaCost))
        {
            return;
        }

        jumpsUsed++;
        if (isExtraJump)
        {
            usedDoubleJumpThisAir = true;
        }

        ClearLandingState();
        isWallSliding = false;
        rb.velocity = new Vector2(rb.velocity.x, jumpForce);
        isGrounded = false;
        RefreshState();
    }

    private void PerformWallJump()
    {
        if (!TrySpendStamina(jumpStaminaCost))
        {
            return;
        }

        float jumpDirection;

        if (isTouchingWallLeft)
        {
            jumpDirection = 1f;
        }
        else if (isTouchingWallRight)
        {
            jumpDirection = -1f;
        }
        else
        {
            jumpDirection = facingRight ? -1f : 1f;
        }

        ClearLandingState();
        isWallSliding = false;
        isGrounded = false;
        jumpsUsed++;
        usedDoubleJumpThisAir = jumpsUsed > 1;
        wallJumpInputLockUntil = Time.time + Mathf.Max(0f, wallJumpInputLockTime);
        rb.velocity = new Vector2(jumpDirection * wallJumpHorizontalForce, wallJumpVerticalForce);

        if ((jumpDirection > 0f && !facingRight) || (jumpDirection < 0f && facingRight))
        {
            Turn();
        }

        RefreshState();
    }

    private void TryDash()
    {
        if (!CanDash)
        {
            return;
        }

        if (Time.time < nextDashTime)
        {
            return;
        }

        if (!allowAirDash && !isGrounded)
        {
            return;
        }

        if (!TrySpendStamina(dashStaminaCost))
        {
            return;
        }

        nextDashTime = Time.time + dashCooldown;
        dashDirection = moveInput != 0f ? Mathf.Sign(moveInput) : (facingRight ? 1f : -1f);
        ClearLandingState();
        LockState(PlayerState.Dash, dashDuration);
        StartCoroutine(DashRoutine());
    }

    private IEnumerator DashRoutine()
    {
        isDashing = true;
        rb.gravityScale = 0f;

        if (dashStopsVerticalVelocity)
        {
            rb.velocity = new Vector2(dashDirection * dashSpeed, 0f);
        }

        yield return new WaitForSeconds(dashDuration);

        rb.gravityScale = defaultGravityScale;
        isDashing = false;
        RefreshState();
    }

    public bool TryStartAttack(float attackDuration)
    {
        if (!CanStartCombatAction())
        {
            return false;
        }

        ClearLandingState();
        LockState(PlayerState.Attack, attackDuration);
        RefreshState();
        return true;
    }

    public bool TryStartCombatState(PlayerState state, float duration)
    {
        if (!CanStartCombatAction() || !IsCombatActionState(state))
        {
            return false;
        }

        ClearLandingState();
        LockState(state, duration);
        moveInput = 0f;
        RefreshState();
        return true;
    }

    public bool TryStartHoldCombatState(PlayerState state)
    {
        if ((!CanStartCombatAction() && !IsLockedIn(PlayerState.Block) && !IsLockedIn(PlayerState.Parry) && !IsLockedIn(PlayerState.ChargeAttack))
            || !IsCombatActionState(state))
        {
            return false;
        }

        ClearLandingState();
        hasLockedState = true;
        lockedState = state;
        stateLockUntil = float.PositiveInfinity;
        moveInput = 0f;
        RefreshState();
        return true;
    }

    public void EndHoldCombatState(PlayerState state)
    {
        if (!IsLockedIn(state))
        {
            return;
        }

        hasLockedState = false;
        RefreshState();
    }

    public void SetAbilityUnlocks(bool canDash, bool canDoubleJump)
    {
        dashUnlocked = canDash;
        doubleJumpUnlocked = canDoubleJump;
    }

    public void SetProgressionMoveSpeedBonus(float moveSpeedBonus)
    {
        progressionMoveSpeedBonus = Mathf.Max(0f, moveSpeedBonus);
    }

    public bool TryStartHurt(float hurtDuration)
    {
        if (IsDead)
        {
            return false;
        }

        CancelDash();
        ClearLandingState();
        LockState(PlayerState.Hurt, hurtDuration);
        moveInput = 0f;
        rb.velocity = new Vector2(0f, rb.velocity.y);
        RefreshState();
        return true;
    }

    public void EnterDeadState()
    {
        CancelDash();
        ClearLandingState();
        moveInput = 0f;
        hasLockedState = true;
        lockedState = PlayerState.Dead;
        stateLockUntil = float.PositiveInfinity;
        SetState(PlayerState.Dead);
    }

    private void Flip(float rawMoveInput)
    {
        if (rawMoveInput > 0f && !facingRight)
        {
            Turn();
        }
        else if (rawMoveInput < 0f && facingRight)
        {
            Turn();
        }
    }

    private void Turn()
    {
        facingRight = !facingRight;
        var scale = transform.localScale;
        scale.x *= -1f;
        transform.localScale = scale;
    }

    private Vector3 GetGroundCheckWorldPosition()
    {
        return groundProbe != null ? groundProbe.bounds.center : transform.position;
    }

    private void UpdateWallState(float rawMoveInput)
    {
        isTouchingWallLeft = false;
        isTouchingWallRight = false;
        isWallSliding = false;

        if (!enableWallSlide)
        {
            return;
        }

        if (capsuleCollider == null)
        {
            capsuleCollider = GetComponent<CapsuleCollider2D>();
        }

        if (capsuleCollider == null || isGrounded || isDashing || IsDead)
        {
            return;
        }

        isTouchingWallLeft = CheckWall(Vector2.left);
        isTouchingWallRight = CheckWall(Vector2.right);

        bool pushingLeft = rawMoveInput < -0.05f && isTouchingWallLeft;
        bool pushingRight = rawMoveInput > 0.05f && isTouchingWallRight;
        bool shouldSlide = (pushingLeft || pushingRight) && !isGrounded;

        isWallSliding = shouldSlide;
    }

    private float GetGroundCheckRadius()
    {
        if (groundProbe == null)
        {
            return 0.15f;
        }

        return groundProbe.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y));
    }

    private void EnsureGroundProbeReference()
    {
        if (groundProbe != null)
        {
            return;
        }

        var colliders = GetComponents<CircleCollider2D>();
        foreach (var collider in colliders)
        {
            if (collider != null && collider != groundProbe && collider.isTrigger && collider.offset.y <= 0f)
            {
                groundProbe = collider;
                return;
            }
        }

        groundProbe = gameObject.AddComponent<CircleCollider2D>();
        groundProbe.isTrigger = true;
        groundProbe.offset = new Vector2(0f, -0.05f);
        groundProbe.radius = 0.18f;
    }

    private int GetAllowedJumpCount()
    {
        return doubleJumpUnlocked ? Mathf.Max(2, maxJumpCount) : 1;
    }

    private bool TrySpendStamina(float amount)
    {
        if (playerResources == null)
        {
            playerResources = PlayerResources.GetOrAdd(gameObject);
        }

        return playerResources == null || playerResources.TrySpendStamina(amount);
    }

    private float GetCurrentMoveSpeed()
    {
        return Mathf.Max(0f, moveSpeed + progressionMoveSpeedBonus);
    }

    private bool CheckWall(Vector2 direction)
    {
        Bounds bounds = capsuleCollider.bounds;
        float boxWidth = Mathf.Max(0.04f, wallCheckDistance);
        float boxHeight = bounds.size.y * Mathf.Clamp(wallCheckHeightMultiplier, 0.2f, 1f);
        Vector2 boxSize = new Vector2(boxWidth, boxHeight);
        Vector2 center = bounds.center + new Vector3(direction.x * (bounds.extents.x + boxWidth * 0.5f), 0f, 0f);
        LayerMask activeWallLayer = wallLayer.value != 0 ? wallLayer : groundLayer;
        return Physics2D.OverlapBox(center, boxSize, 0f, activeWallLayer);
    }

    private Vector3 GetWallCheckWorldPosition(Vector2 direction)
    {
        if (capsuleCollider == null)
        {
            capsuleCollider = GetComponent<CapsuleCollider2D>();
        }

        if (capsuleCollider == null)
        {
            return transform.position;
        }

        Bounds bounds = capsuleCollider.bounds;
        float boxWidth = Mathf.Max(0.04f, wallCheckDistance);
        return bounds.center + new Vector3(direction.x * (bounds.extents.x + boxWidth * 0.5f), 0f, 0f);
    }

    private Vector2 GetWallCheckSize()
    {
        if (capsuleCollider == null)
        {
            capsuleCollider = GetComponent<CapsuleCollider2D>();
        }

        if (capsuleCollider == null)
        {
            return new Vector2(wallCheckDistance, 0.5f);
        }

        return new Vector2(Mathf.Max(0.04f, wallCheckDistance), capsuleCollider.bounds.size.y * Mathf.Clamp(wallCheckHeightMultiplier, 0.2f, 1f));
    }

    private void UpdateStateLock()
    {
        if (!hasLockedState || lockedState == PlayerState.Dead)
        {
            return;
        }

        if (Time.time >= stateLockUntil)
        {
            hasLockedState = false;
        }
    }

    private void UpdateLandingState(bool wasGroundedBeforeCheck, float verticalVelocityBeforeGroundCheck)
    {
        if (IsDead)
        {
            ClearLandingState();
            return;
        }

        bool justLanded = !wasGroundedBeforeCheck && isGrounded;
        if (!justLanded)
        {
            return;
        }

        if (verticalVelocityBeforeGroundCheck > landingTriggerVelocity)
        {
            return;
        }

        if (hasLockedState || isDashing)
        {
            return;
        }

        landingStateUntil = Time.time + Mathf.Max(0.01f, landingStateDuration);
    }

    private void RefreshState()
    {
        SetState(ResolveCurrentState());
    }

    private PlayerState ResolveCurrentState()
    {
        if (hasLockedState)
        {
            return lockedState;
        }

        if (isWallSliding)
        {
            return PlayerState.WallSlide;
        }

        if (!isGrounded)
        {
            if (rb.velocity.y >= 0f)
            {
                return usedDoubleJumpThisAir ? PlayerState.DoubleJump : PlayerState.Jump;
            }

            return PlayerState.Fall;
        }

        if (Time.time < landingStateUntil)
        {
            return PlayerState.Landing;
        }

        if (Mathf.Abs(moveInput) > 0.01f)
        {
            return PlayerState.Run;
        }

        return PlayerState.Idle;
    }

    private void SetState(PlayerState nextState)
    {
        if (currentState == nextState)
        {
            return;
        }

        currentState = nextState;
        StateChanged?.Invoke(currentState);
    }

    private void LockState(PlayerState state, float duration)
    {
        hasLockedState = true;
        lockedState = state;
        stateLockUntil = Time.time + Mathf.Max(0.01f, duration);
    }

    private bool IsLockedIn(PlayerState state)
    {
        return hasLockedState && lockedState == state;
    }

    private bool CanStartCombatAction()
    {
        return !IsDead && !isDashing && !IsMovementLocked();
    }

    private bool IsMovementLocked()
    {
        return hasLockedState && lockedState != PlayerState.Dead;
    }

    private bool CanMoveDuringAttackLock()
    {
        return hasLockedState
            && lockedState == PlayerState.Attack
            && !IsDead
            && !isDashing
            && attackMoveSpeedMultiplier > 0f;
    }

    private static bool IsCombatActionState(PlayerState state)
    {
        return state == PlayerState.Attack
            || state == PlayerState.Block
            || state == PlayerState.Parry
            || state == PlayerState.ChargeAttack
            || state == PlayerState.SwordWave
            || state == PlayerState.Ultimate;
    }

    private void ClearLandingState()
    {
        landingStateUntil = 0f;
    }

    private void CancelDash()
    {
        if (!isDashing)
        {
            return;
        }

        StopAllCoroutines();
        isDashing = false;
        rb.gravityScale = defaultGravityScale;
    }

    private void OnDrawGizmos()
    {
        if (!alwaysShowDebugGizmos)
        {
            return;
        }

        if (capsuleCollider == null)
        {
            capsuleCollider = GetComponent<CapsuleCollider2D>();
        }

        if (capsuleCollider != null)
        {
            Gizmos.color = bodyBoundsGizmoColor;
            Gizmos.DrawWireCube(capsuleCollider.bounds.center, capsuleCollider.bounds.size);
        }

        Gizmos.color = groundCheckGizmoColor;
        Gizmos.DrawWireSphere(GetGroundCheckWorldPosition(), GetGroundCheckRadius());

        Gizmos.color = wallCheckGizmoColor;
        Vector2 wallCheckSize = GetWallCheckSize();
        Gizmos.DrawWireCube(GetWallCheckWorldPosition(Vector2.left), wallCheckSize);
        Gizmos.DrawWireCube(GetWallCheckWorldPosition(Vector2.right), wallCheckSize);
    }
}
