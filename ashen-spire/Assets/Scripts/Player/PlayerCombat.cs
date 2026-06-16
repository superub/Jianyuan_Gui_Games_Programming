using System.Collections;
using UnityEngine;

public class PlayerCombat : MonoBehaviour
{
    [Header("Normal Attack")]
    public CircleCollider2D attackHitbox;
    public int attackDamage = 1;
    public float attackCooldown = 0.35f;
    public float attackStateDuration = 0.18f;
    public float comboResetTime = 0.75f;
    public float attackStaminaCost = 10f;
    public float basePoiseDamage = 10f;
    public float comboPoiseBonusPerStep = 2f;

    [Header("Defense")]
    public KeyCode blockKey = KeyCode.L;
    public bool allowRightMouseBlock = true;
    public float blockStartStaminaCost = 4f;
    public float blockStaminaCostPerDamage = 7f;
    [Range(0f, 1f)] public float blockDamageMultiplier = 0.35f;
    public float parryWindowDuration = 0.18f;
    public float parrySuccessStateDuration = 0.22f;
    public int parryCounterDamage = 2;
    public float parryCounterPoiseDamage = 24f;
    public Vector2 parryCounterBoxSize = new Vector2(2.2f, 1.6f);
    public Vector2 parryCounterBoxOffset = new Vector2(0.9f, 0.55f);

    [Header("Charge Attack")]
    public KeyCode chargeAttackKey = KeyCode.U;
    public bool chargeAttackUnlocked;
    public float chargeMinHoldTime = 0.45f;
    public float chargeFullHoldTime = 1.25f;
    public float chargeAttackReleaseDuration = 0.35f;
    public float chargeAttackCooldown = 0.8f;
    public float chargeAttackStaminaCost = 28f;
    public float chargeAttackDamageMultiplier = 2.4f;
    public float chargeAttackPoiseMultiplier = 2.6f;
    public Vector2 chargeAttackBoxSize = new Vector2(2.6f, 1.8f);
    public Vector2 chargeAttackBoxOffset = new Vector2(1.15f, 0.55f);

    [Header("Sword Wave")]
    public KeyCode swordWaveKey = KeyCode.I;
    public bool swordWaveUnlocked;
    public float swordWaveManaCost = 14f;
    public float swordWaveCooldown = 0.7f;
    public float swordWaveStateDuration = 0.28f;
    public int swordWaveDamage = 2;
    public float swordWavePoiseDamage = 14f;
    public float swordWaveSpeed = 9f;
    public float swordWaveLifetime = 1.15f;
    public int swordWavePierceTargets = 2;
    public Vector2 swordWaveSpawnOffset = new Vector2(0.95f, 0.55f);
    public GameObject swordWavePrefab;

    [Header("Ultimate")]
    public KeyCode ultimateKey = KeyCode.O;
    public bool ultimateUnlocked;
    public float ultimateManaCost = 38f;
    public float ultimateCooldown = 6f;
    [Tooltip("How long the player stays in the ultimate animation state. Increase this if the sprite sequence is longer.")]
    public float ultimateStateDuration = 1.25f;
    [Tooltip("Safety floor used by existing scene instances whose serialized value may still be shorter than the clip.")]
    public float ultimateMinimumAnimationDuration = 1.25f;
    public float ultimateHitDelay = 0.28f;
    public int ultimateDamage = 7;
    public float ultimatePoiseDamage = 60f;
    public float ultimateRadius = 3.6f;

    [Header("Enchant")]
    public KeyCode enchantKey = KeyCode.F;
    public float enchantManaCost = 18f;
    public float enchantDuration = 5f;
    public int enchantDamageBonus = 2;
    public float enchantPoiseBonus = 6f;

    [Header("Targets")]
    public LayerMask enemyLayers;
    public bool alwaysShowDebugGizmos = false;
    public Color attackRangeGizmoColor = Color.red;
    public Color defenseGizmoColor = new Color(0.2f, 0.75f, 1f, 0.65f);
    public Color specialAttackGizmoColor = new Color(1f, 0.55f, 0.1f, 0.75f);
    public Color ultimateGizmoColor = new Color(0.85f, 0.25f, 1f, 0.45f);

    private float nextAttackTime;
    private float nextSwordWaveTime;
    private float nextUltimateTime;
    private float comboResetAt = float.NegativeInfinity;
    private PlayerMovement playerMovement;
    private PlayerResources playerResources;
    private SpriteRenderer spriteRenderer;
    private int attackBonus;
    private int spellDamageBonus;
    private float poiseDamageBonus;
    private int unlockedComboCount = 1;
    private bool enchantUnlocked;
    private float enchantActiveUntil;
    private int comboStep = 1;
    private int activeAttackComboStep = 1;
    private bool activeAttackEnchanted;
    private PlayerEnchantVisual enchantVisual;
    private PlayerInventory playerInventory;
    private PlayerAudio playerAudio;
    private bool defenseActive;
    private float parryWindowEndsAt;
    private bool isChargingAttack;
    private float chargeStartedAt;
    private Coroutine ultimateRoutine;

    public int BaseAttackDamage => attackDamage;
    public int TotalAttackDamage => Mathf.Max(1, attackDamage + attackBonus);
    public int CurrentComboStep => comboStep;
    public int ActiveAttackComboStep => activeAttackComboStep;
    public int UnlockedComboCount => unlockedComboCount;
    public bool EnchantUnlocked => enchantUnlocked;
    public bool IsEnchantmentActive => enchantUnlocked && Time.time < enchantActiveUntil;
    public bool IsNextAttackEnchanted => IsEnchantmentActive;
    public bool IsActiveAttackEnchanted => activeAttackEnchanted;
    public float EnchantmentRemaining => Mathf.Max(0f, enchantActiveUntil - Time.time);
    public bool IsBlocking => defenseActive && Time.time > parryWindowEndsAt;
    public bool IsParrying => defenseActive && Time.time <= parryWindowEndsAt;
    public bool IsChargingAttack => isChargingAttack;
    public float ChargeAttackProgress => isChargingAttack
        ? Mathf.Clamp01((Time.time - chargeStartedAt) / Mathf.Max(0.01f, chargeFullHoldTime))
        : 0f;
    public bool ChargeAttackUnlocked => chargeAttackUnlocked;
    public bool SwordWaveUnlocked => swordWaveUnlocked;
    public bool UltimateUnlocked => ultimateUnlocked;

    private void Awake()
    {
        playerMovement = GetComponent<PlayerMovement>();
        playerResources = PlayerResources.GetOrAdd(gameObject);
        enchantVisual = PlayerEnchantVisual.GetOrAdd(gameObject);
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        playerInventory = GetComponent<PlayerInventory>();
        playerAudio = PlayerAudio.GetOrAdd(gameObject);
    }

    private void Update()
    {
        EnsureAttackHitboxReference();
        UpdateEnchantVisual();

        if (playerMovement == null)
        {
            playerMovement = GetComponent<PlayerMovement>();
        }

        if (playerMovement != null && playerMovement.IsDead)
        {
            StopDefense();
            CancelChargeAttack();
            return;
        }

        HandleDefenseInput();
        HandleChargeRelease();

        if (defenseActive || isChargingAttack)
        {
            return;
        }

        if (enchantUnlocked && Input.GetKeyDown(enchantKey))
        {
            TryActivateEnchant();
        }

        if (ultimateUnlocked && Input.GetKeyDown(ultimateKey))
        {
            TryUltimate();
            return;
        }

        if (swordWaveUnlocked && Input.GetKeyDown(swordWaveKey))
        {
            TrySwordWave();
            return;
        }

        if (chargeAttackUnlocked && Input.GetKeyDown(chargeAttackKey))
        {
            TryStartChargeAttack();
            return;
        }

        if (Time.time < nextAttackTime)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.J) || Input.GetMouseButtonDown(0))
        {
            TryNormalAttack();
        }
    }

    public bool TryModifyIncomingDamage(int incomingDamage, out int modifiedDamage)
    {
        modifiedDamage = Mathf.Max(1, incomingDamage);

        if (!defenseActive)
        {
            return false;
        }

        if (Time.time <= parryWindowEndsAt)
        {
            modifiedDamage = 0;
            PerformParryCounter();
            defenseActive = false;
            playerMovement?.EndHoldCombatState(PlayerState.Block);
            playerMovement?.EndHoldCombatState(PlayerState.Parry);
            playerMovement?.TryStartCombatState(PlayerState.Parry, parrySuccessStateDuration);
            return true;
        }

        float staminaCost = Mathf.Max(0f, blockStaminaCostPerDamage) * incomingDamage;
        if (!TrySpendStamina(staminaCost))
        {
            return false;
        }

        modifiedDamage = Mathf.FloorToInt(incomingDamage * Mathf.Clamp01(blockDamageMultiplier));
        return true;
    }

    public void SetAttackBonus(int bonus)
    {
        attackBonus = Mathf.Max(0, bonus);
    }

    public void SetPoiseDamageBonus(float bonus)
    {
        poiseDamageBonus = Mathf.Max(0f, bonus);
    }

    public void SetSpellDamageBonus(int bonus)
    {
        spellDamageBonus = Mathf.Max(0, bonus);
    }

    public void SetCombatSkillUnlocks(int comboCount, bool canEnchant)
    {
        SetCombatSkillUnlocks(comboCount, canEnchant, chargeAttackUnlocked, swordWaveUnlocked, ultimateUnlocked);
    }

    public void SetCombatSkillUnlocks(int comboCount, bool canEnchant, bool canChargeAttack, bool canSwordWave, bool canUltimate)
    {
        unlockedComboCount = Mathf.Clamp(comboCount, 1, 3);
        enchantUnlocked = canEnchant;
        chargeAttackUnlocked = canChargeAttack;
        swordWaveUnlocked = canSwordWave;
        ultimateUnlocked = canUltimate;

        if (!enchantUnlocked)
        {
            enchantActiveUntil = 0f;
            activeAttackEnchanted = false;
            UpdateEnchantVisual();
        }
    }

    private void TryNormalAttack()
    {
        if (playerMovement != null && !playerMovement.CanAttack)
        {
            return;
        }

        if (!TrySpendStamina(attackStaminaCost))
        {
            return;
        }

        UpdateComboStep();
        activeAttackComboStep = comboStep;
        activeAttackEnchanted = IsEnchantmentActive;

        if (playerMovement != null && !playerMovement.TryStartAttack(attackStateDuration))
        {
            return;
        }

        PlayAttackAudio();
        nextAttackTime = Time.time + attackCooldown;
        comboResetAt = Time.time + Mathf.Max(0.05f, comboResetTime);
        DealCircleDamage(GetCurrentAttackDamage(), GetCurrentPoiseDamage(), attackHitbox);
    }

    private void HandleDefenseInput()
    {
        bool defensePressed = Input.GetKeyDown(blockKey) || (allowRightMouseBlock && Input.GetMouseButtonDown(1));
        bool defenseHeld = Input.GetKey(blockKey) || (allowRightMouseBlock && Input.GetMouseButton(1));
        bool defenseReleased = Input.GetKeyUp(blockKey) || (allowRightMouseBlock && Input.GetMouseButtonUp(1));

        if (defensePressed)
        {
            TryStartDefense();
        }

        if (!defenseActive)
        {
            return;
        }

        if (!defenseHeld || defenseReleased)
        {
            StopDefense();
            return;
        }

        if (Time.time > parryWindowEndsAt && playerMovement != null && playerMovement.CurrentState == PlayerState.Parry)
        {
            playerMovement.TryStartHoldCombatState(PlayerState.Block);
        }
    }

    private void TryStartDefense()
    {
        if (playerMovement != null && !playerMovement.CanAttack)
        {
            return;
        }

        if (!TrySpendStamina(blockStartStaminaCost))
        {
            return;
        }

        defenseActive = true;
        parryWindowEndsAt = Time.time + Mathf.Max(0.01f, parryWindowDuration);
        playerMovement?.TryStartHoldCombatState(PlayerState.Parry);
    }

    private void StopDefense()
    {
        if (!defenseActive)
        {
            return;
        }

        defenseActive = false;
        playerMovement?.EndHoldCombatState(PlayerState.Block);
        playerMovement?.EndHoldCombatState(PlayerState.Parry);
    }

    private void TryStartChargeAttack()
    {
        if (Time.time < nextAttackTime || playerMovement == null || !playerMovement.CanAttack)
        {
            return;
        }

        if (!playerMovement.TryStartHoldCombatState(PlayerState.ChargeAttack))
        {
            return;
        }

        isChargingAttack = true;
        chargeStartedAt = Time.time;
    }

    private void HandleChargeRelease()
    {
        if (!isChargingAttack)
        {
            return;
        }

        if (!Input.GetKey(chargeAttackKey))
        {
            ReleaseChargeAttack();
        }
    }

    private void ReleaseChargeAttack()
    {
        float heldTime = Time.time - chargeStartedAt;
        isChargingAttack = false;
        playerMovement?.EndHoldCombatState(PlayerState.ChargeAttack);

        if (heldTime < Mathf.Max(0.05f, chargeMinHoldTime))
        {
            return;
        }

        if (!TrySpendStamina(chargeAttackStaminaCost))
        {
            return;
        }

        float chargeT = Mathf.Clamp01(heldTime / Mathf.Max(chargeMinHoldTime, chargeFullHoldTime));
        int damage = Mathf.RoundToInt(TotalAttackDamage * Mathf.Lerp(1.35f, chargeAttackDamageMultiplier, chargeT));
        float poiseDamage = (basePoiseDamage + poiseDamageBonus) * Mathf.Lerp(1.4f, chargeAttackPoiseMultiplier, chargeT);

        nextAttackTime = Time.time + Mathf.Max(attackCooldown, chargeAttackCooldown);
        if (playerMovement != null && !playerMovement.TryStartCombatState(PlayerState.ChargeAttack, chargeAttackReleaseDuration))
        {
            return;
        }

        PlayAttackAudio();
        DealBoxDamage(Mathf.Max(1, damage), Mathf.Max(0f, poiseDamage), chargeAttackBoxSize, chargeAttackBoxOffset);
    }

    private void CancelChargeAttack()
    {
        if (!isChargingAttack)
        {
            return;
        }

        isChargingAttack = false;
        playerMovement?.EndHoldCombatState(PlayerState.ChargeAttack);
    }

    private void TrySwordWave()
    {
        if (Time.time < nextSwordWaveTime || playerMovement == null || !playerMovement.CanAttack)
        {
            return;
        }

        if (!TrySpendMana(swordWaveManaCost))
        {
            return;
        }

        if (!playerMovement.TryStartCombatState(PlayerState.SwordWave, swordWaveStateDuration))
        {
            return;
        }

        nextSwordWaveTime = Time.time + Mathf.Max(0.05f, swordWaveCooldown);
        PlayAttackAudio();
        SpawnSwordWaveProjectile();
    }

    private void TryUltimate()
    {
        if (Time.time < nextUltimateTime || playerMovement == null || !playerMovement.CanAttack)
        {
            return;
        }

        if (!TrySpendMana(ultimateManaCost))
        {
            return;
        }

        float stateDuration = Mathf.Max(ultimateStateDuration, ultimateMinimumAnimationDuration);
        if (!playerMovement.TryStartCombatState(PlayerState.Ultimate, stateDuration))
        {
            return;
        }

        nextUltimateTime = Time.time + Mathf.Max(0.1f, ultimateCooldown);
        PlayAttackAudio();
        if (ultimateRoutine != null)
        {
            StopCoroutine(ultimateRoutine);
        }

        ultimateRoutine = StartCoroutine(UltimateHitRoutine());
    }

    private IEnumerator UltimateHitRoutine()
    {
        yield return new WaitForSeconds(Mathf.Max(0f, ultimateHitDelay));
        DealAreaDamage(transform.position, Mathf.Max(0.1f, ultimateRadius), Mathf.Max(1, ultimateDamage + spellDamageBonus), Mathf.Max(0f, ultimatePoiseDamage));
        ultimateRoutine = null;
    }

    private void SpawnSwordWaveProjectile()
    {
        float direction = GetFacingDirection();
        Vector2 offset = new Vector2(swordWaveSpawnOffset.x * direction, swordWaveSpawnOffset.y);
        bool usingPrefab = swordWavePrefab != null;
        GameObject projectile = usingPrefab
            ? Instantiate(swordWavePrefab)
            : new GameObject("PlayerSwordWaveProjectile");

        projectile.name = "PlayerSwordWaveProjectile";
        projectile.transform.position = (Vector2)transform.position + offset;
        projectile.transform.localScale = new Vector3(direction, 1f, 1f);

        SpriteRenderer projectileRenderer = projectile.GetComponentInChildren<SpriteRenderer>();
        if (projectileRenderer == null)
        {
            projectileRenderer = projectile.AddComponent<SpriteRenderer>();
        }

        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        if (spriteRenderer != null && projectileRenderer.sprite == null)
        {
            projectileRenderer.sprite = spriteRenderer.sprite;
            projectileRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
            projectileRenderer.sortingOrder = spriteRenderer.sortingOrder + 1;
        }

        if (!usingPrefab && projectileRenderer.color == Color.white)
        {
            projectileRenderer.color = new Color(0.45f, 0.9f, 1f, 0.72f);
        }

        Collider2D projectileCollider = projectile.GetComponent<Collider2D>();
        if (projectileCollider == null)
        {
            BoxCollider2D boxCollider = projectile.AddComponent<BoxCollider2D>();
            boxCollider.size = new Vector2(1.2f, 0.38f);
            projectileCollider = boxCollider;
        }

        projectileCollider.isTrigger = true;

        PlayerSwordWaveProjectile swordWave = projectile.GetComponent<PlayerSwordWaveProjectile>();
        if (swordWave == null)
        {
            swordWave = projectile.AddComponent<PlayerSwordWaveProjectile>();
        }

        swordWave.Initialize(
            direction,
            swordWaveSpeed,
            swordWaveLifetime,
            Mathf.Max(1, swordWaveDamage + spellDamageBonus),
            Mathf.Max(0f, swordWavePoiseDamage + poiseDamageBonus),
            enemyLayers,
            Mathf.Max(1, swordWavePierceTargets));
    }

    private void TryActivateEnchant()
    {
        if (IsEnchantmentActive)
        {
            return;
        }

        if (TrySpendMana(enchantManaCost))
        {
            enchantActiveUntil = Time.time + Mathf.Max(0.1f, enchantDuration);
            UpdateEnchantVisual();
        }
    }

    private bool TrySpendStamina(float amount)
    {
        if (playerResources == null)
        {
            playerResources = PlayerResources.GetOrAdd(gameObject);
        }

        return playerResources == null || playerResources.TrySpendStamina(amount);
    }

    private bool TrySpendMana(float amount)
    {
        if (playerResources == null)
        {
            playerResources = PlayerResources.GetOrAdd(gameObject);
        }

        return playerResources == null || playerResources.TrySpendMana(amount);
    }

    private void UpdateComboStep()
    {
        if (Time.time > comboResetAt)
        {
            comboStep = 1;
            return;
        }

        comboStep++;
        if (comboStep > unlockedComboCount)
        {
            comboStep = 1;
        }
    }

    private int GetCurrentAttackDamage()
    {
        int comboBonus = Mathf.Max(0, comboStep - 1);
        int enchantBonus = activeAttackEnchanted ? Mathf.Max(0, enchantDamageBonus + spellDamageBonus) : 0;
        return Mathf.Max(1, TotalAttackDamage + comboBonus + enchantBonus);
    }

    private float GetCurrentPoiseDamage()
    {
        float comboBonus = Mathf.Max(0, comboStep - 1) * Mathf.Max(0f, comboPoiseBonusPerStep);
        float enchantBonus = activeAttackEnchanted ? Mathf.Max(0f, enchantPoiseBonus) : 0f;
        return Mathf.Max(0f, basePoiseDamage + poiseDamageBonus + comboBonus + enchantBonus);
    }

    private void PerformParryCounter()
    {
        PlayAttackAudio();
        DealBoxDamage(
            Mathf.Max(1, parryCounterDamage + attackBonus),
            Mathf.Max(0f, parryCounterPoiseDamage + poiseDamageBonus),
            parryCounterBoxSize,
            parryCounterBoxOffset);
    }

    private void DealCircleDamage(int damage, float poiseDamage, CircleCollider2D hitbox)
    {
        if (hitbox == null)
        {
            return;
        }

        DealAreaDamage(hitbox.bounds.center, GetAttackRadius(), damage, poiseDamage);
    }

    private void DealAreaDamage(Vector2 center, float radius, int damage, float poiseDamage)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(center, radius, enemyLayers);
        ApplyDamageToHits(hits, damage, poiseDamage);
    }

    private void DealBoxDamage(int damage, float poiseDamage, Vector2 boxSize, Vector2 boxOffset)
    {
        float direction = GetFacingDirection();
        Vector2 center = (Vector2)transform.position + new Vector2(boxOffset.x * direction, boxOffset.y);
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, boxSize, 0f, enemyLayers);
        ApplyDamageToHits(hits, damage, poiseDamage);
    }

    private void ApplyDamageToHits(Collider2D[] hits, int damage, float poiseDamage)
    {
        ItemDefinition equippedWeapon = GetEquippedWeapon();
        for (int index = 0; index < hits.Length; index++)
        {
            if (ApplyDamageToTarget(hits[index], damage, poiseDamage))
            {
                ElementalStatusReceiver.TryApply(hits[index], equippedWeapon);
            }
        }
    }

    private ItemDefinition GetEquippedWeapon()
    {
        if (playerInventory == null)
        {
            playerInventory = GetComponent<PlayerInventory>();
        }

        return playerInventory != null ? playerInventory.GetEquippedItem(EquipmentSlot.Weapon) : null;
    }

    public static bool ApplyDamageToTarget(Collider2D hitEnemy, int damage, float poiseDamage)
    {
        if (hitEnemy == null)
        {
            return false;
        }

        SimpleEnemy enemy = hitEnemy.GetComponentInParent<SimpleEnemy>();
        if (enemy == null)
        {
            enemy = hitEnemy.GetComponentInChildren<SimpleEnemy>();
        }

        if (enemy != null)
        {
            enemy.TakeDamage(damage, poiseDamage);
            return true;
        }

        RangedEnemy rangedEnemy = hitEnemy.GetComponentInParent<RangedEnemy>();
        if (rangedEnemy == null)
        {
            rangedEnemy = hitEnemy.GetComponentInChildren<RangedEnemy>();
        }

        if (rangedEnemy != null)
        {
            rangedEnemy.TakeDamage(damage, poiseDamage);
            return true;
        }

        FallenKnightBoss boss = hitEnemy.GetComponentInParent<FallenKnightBoss>();
        if (boss == null)
        {
            boss = hitEnemy.GetComponentInChildren<FallenKnightBoss>();
        }

        if (boss != null)
        {
            boss.TakeDamage(damage, poiseDamage);
            return true;
        }

        MineableResourceNode resourceNode = hitEnemy.GetComponentInParent<MineableResourceNode>();
        if (resourceNode == null)
        {
            resourceNode = hitEnemy.GetComponentInChildren<MineableResourceNode>();
        }

        if (resourceNode != null)
        {
            resourceNode.TakeDamage(damage);
            return true;
        }

        return false;
    }

    private void UpdateEnchantVisual()
    {
        if (enchantVisual == null)
        {
            enchantVisual = PlayerEnchantVisual.GetOrAdd(gameObject);
        }

        enchantVisual?.RefreshVisualState(IsEnchantmentActive);
    }

    private void PlayAttackAudio()
    {
        if (playerAudio == null)
        {
            playerAudio = PlayerAudio.GetOrAdd(gameObject);
        }

        playerAudio?.PlayAttack();
    }

    private void OnDisable()
    {
        enchantVisual?.SetEnchanted(false);
        StopDefense();
        CancelChargeAttack();
    }

    private void Reset()
    {
        EnsureAttackHitboxReference();
    }

    private void OnValidate()
    {
        EnsureAttackHitboxReference();
    }

    private void EnsureAttackHitboxReference()
    {
        if (attackHitbox != null)
        {
            return;
        }

        var colliders = GetComponents<CircleCollider2D>();
        foreach (var collider in colliders)
        {
            if (collider != null && collider != attackHitbox && collider.isTrigger && collider.offset.x > 0f)
            {
                attackHitbox = collider;
                return;
            }
        }

        attackHitbox = gameObject.AddComponent<CircleCollider2D>();
        attackHitbox.isTrigger = true;
        attackHitbox.offset = new Vector2(0.68f, 0.58f);
        attackHitbox.radius = 0.95f;
    }

    private Vector3 GetAttackPointWorldPosition()
    {
        return attackHitbox != null ? attackHitbox.bounds.center : transform.position;
    }

    private float GetAttackRadius()
    {
        if (attackHitbox == null)
        {
            return 0.85f;
        }

        return attackHitbox.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y));
    }

    private float GetFacingDirection()
    {
        return playerMovement == null || playerMovement.FacingRight ? 1f : -1f;
    }

    private void OnDrawGizmos()
    {
        if (!alwaysShowDebugGizmos)
        {
            return;
        }

        Gizmos.color = attackRangeGizmoColor;
        Gizmos.DrawWireSphere(GetAttackPointWorldPosition(), GetAttackRadius());

        float direction = Application.isPlaying ? GetFacingDirection() : (transform.localScale.x >= 0f ? 1f : -1f);

        Gizmos.color = defenseGizmoColor;
        Vector2 parryCenter = (Vector2)transform.position + new Vector2(parryCounterBoxOffset.x * direction, parryCounterBoxOffset.y);
        Gizmos.DrawWireCube(parryCenter, parryCounterBoxSize);

        Gizmos.color = specialAttackGizmoColor;
        Vector2 chargeCenter = (Vector2)transform.position + new Vector2(chargeAttackBoxOffset.x * direction, chargeAttackBoxOffset.y);
        Gizmos.DrawWireCube(chargeCenter, chargeAttackBoxSize);

        Gizmos.color = ultimateGizmoColor;
        Gizmos.DrawWireSphere(transform.position, ultimateRadius);
    }
}
