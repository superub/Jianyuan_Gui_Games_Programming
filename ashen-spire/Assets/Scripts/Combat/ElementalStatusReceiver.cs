using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class ElementalStatusReceiver : MonoBehaviour
{
    private const string FrostShaderName = "AshenSpire/Status/SpriteFrostDebuff";
    private const string BurnShaderName = "AshenSpire/Status/SpriteBurnDebuff";
    private const string PoisonShaderName = "AshenSpire/Status/SpritePoisonDebuff";
    private const string FrostMaterialPath = "StatusMaterials/FrostDebuffMaterial";
    private const string BurnMaterialPath = "StatusMaterials/BurnDebuffMaterial";
    private const string PoisonMaterialPath = "StatusMaterials/PoisonDebuffMaterial";

    private SpriteRenderer spriteRenderer;
    private Material originalMaterial;
    private Material frostMaterial;
    private Material burnMaterial;
    private Material poisonMaterial;

    private float frostEndsAt;
    private float burnEndsAt;
    private float poisonEndsAt;
    private WeaponElementType latestVisualElement = WeaponElementType.None;

    private Coroutine visualRoutine;
    private Coroutine frostRoutine;
    private Coroutine burnRoutine;
    private Coroutine poisonRoutine;

    private SimpleEnemy simpleEnemy;
    private RangedEnemy rangedEnemy;
    private FallenKnightBoss boss;
    private bool hasSpeedSnapshot;
    private float originalSimpleEnemyMoveSpeed;
    private float originalRangedEnemyMoveSpeed;
    private float originalBossPhase1MoveSpeed;
    private float originalBossPhase2MoveSpeed;

    public static ElementalStatusReceiver GetOrAdd(GameObject owner)
    {
        if (owner == null)
        {
            return null;
        }

        ElementalStatusReceiver receiver = owner.GetComponent<ElementalStatusReceiver>();
        if (receiver == null)
        {
            receiver = owner.AddComponent<ElementalStatusReceiver>();
        }

        return receiver;
    }

    public static bool TryApply(Collider2D hitCollider, ItemDefinition weapon)
    {
        if (hitCollider == null || weapon == null || weapon.weaponElement == WeaponElementType.None)
        {
            return false;
        }

        GameObject statusOwner = ResolveStatusOwner(hitCollider);
        if (statusOwner == null)
        {
            return false;
        }

        ElementalStatusReceiver receiver = GetOrAdd(statusOwner);
        receiver?.ApplyWeaponElement(weapon);
        return receiver != null;
    }

    public void ApplyWeaponElement(ItemDefinition weapon)
    {
        if (weapon == null)
        {
            return;
        }

        float duration = Mathf.Max(0.1f, weapon.elementDuration);
        switch (weapon.weaponElement)
        {
            case WeaponElementType.Frost:
                ApplyFrost(duration, weapon.frostSlowMultiplier);
                break;
            case WeaponElementType.Fire:
                ApplyBurn(duration, weapon.burnDamagePerTick, weapon.burnTickInterval);
                break;
            case WeaponElementType.Poison:
                ApplyPoison(duration, weapon.poisonDamagePerTick, weapon.poisonTickInterval);
                break;
        }
    }

    private void Awake()
    {
        ResolveReferences();
    }

    private void OnDisable()
    {
        RestoreMovementSpeed();
        RestoreOriginalMaterial();
    }

    private void ApplyFrost(float duration, float slowMultiplier)
    {
        ResolveReferences();
        frostEndsAt = Mathf.Max(frostEndsAt, Time.time + duration);
        ApplyStatusVisual(WeaponElementType.Frost);
        ApplyMovementSlow(slowMultiplier);

        if (frostRoutine == null)
        {
            frostRoutine = StartCoroutine(FrostRoutine());
        }
    }

    private void ApplyBurn(float duration, int damagePerTick, float tickInterval)
    {
        ResolveReferences();
        burnEndsAt = Mathf.Max(burnEndsAt, Time.time + duration);
        ApplyStatusVisual(WeaponElementType.Fire);

        if (burnRoutine == null)
        {
            burnRoutine = StartCoroutine(DamageOverTimeRoutine(
                WeaponElementType.Fire,
                Mathf.Max(0, damagePerTick),
                Mathf.Max(0.1f, tickInterval)));
        }
    }

    private void ApplyPoison(float duration, int damagePerTick, float tickInterval)
    {
        ResolveReferences();
        poisonEndsAt = Mathf.Max(poisonEndsAt, Time.time + duration);
        ApplyStatusVisual(WeaponElementType.Poison);

        if (poisonRoutine == null)
        {
            poisonRoutine = StartCoroutine(DamageOverTimeRoutine(
                WeaponElementType.Poison,
                Mathf.Max(0, damagePerTick),
                Mathf.Max(0.1f, tickInterval)));
        }
    }

    private IEnumerator FrostRoutine()
    {
        while (Time.time < frostEndsAt)
        {
            yield return null;
        }

        frostRoutine = null;
        RestoreMovementSpeed();
        RefreshStatusVisual();
    }

    private IEnumerator DamageOverTimeRoutine(WeaponElementType element, int damagePerTick, float tickInterval)
    {
        while (Time.time < GetStatusEndTime(element))
        {
            yield return new WaitForSeconds(tickInterval);

            if (Time.time <= GetStatusEndTime(element) && damagePerTick > 0)
            {
                ApplyDamageOverTime(damagePerTick);
            }
        }

        if (element == WeaponElementType.Fire)
        {
            burnRoutine = null;
        }
        else if (element == WeaponElementType.Poison)
        {
            poisonRoutine = null;
        }

        RefreshStatusVisual();
    }

    private void ApplyDamageOverTime(int damage)
    {
        if (simpleEnemy != null)
        {
            simpleEnemy.TakeDamage(damage, 0f);
            return;
        }

        if (rangedEnemy != null)
        {
            rangedEnemy.TakeDamage(damage, 0f);
            return;
        }

        if (boss != null)
        {
            boss.TakeDamage(damage, 0f);
        }
    }

    private void ApplyMovementSlow(float slowMultiplier)
    {
        CaptureMovementSpeed();
        float multiplier = Mathf.Clamp(slowMultiplier, 0.05f, 1f);

        if (simpleEnemy != null)
        {
            simpleEnemy.moveSpeed = originalSimpleEnemyMoveSpeed * multiplier;
        }

        if (rangedEnemy != null)
        {
            rangedEnemy.moveSpeed = originalRangedEnemyMoveSpeed * multiplier;
        }

        if (boss != null)
        {
            boss.phase1MoveSpeed = originalBossPhase1MoveSpeed * multiplier;
            boss.phase2MoveSpeed = originalBossPhase2MoveSpeed * multiplier;
        }
    }

    private void CaptureMovementSpeed()
    {
        if (hasSpeedSnapshot)
        {
            return;
        }

        originalSimpleEnemyMoveSpeed = simpleEnemy != null ? simpleEnemy.moveSpeed : 0f;
        originalRangedEnemyMoveSpeed = rangedEnemy != null ? rangedEnemy.moveSpeed : 0f;
        originalBossPhase1MoveSpeed = boss != null ? boss.phase1MoveSpeed : 0f;
        originalBossPhase2MoveSpeed = boss != null ? boss.phase2MoveSpeed : 0f;
        hasSpeedSnapshot = true;
    }

    private void RestoreMovementSpeed()
    {
        if (!hasSpeedSnapshot)
        {
            return;
        }

        if (simpleEnemy != null)
        {
            simpleEnemy.moveSpeed = originalSimpleEnemyMoveSpeed;
        }

        if (rangedEnemy != null)
        {
            rangedEnemy.moveSpeed = originalRangedEnemyMoveSpeed;
        }

        if (boss != null)
        {
            boss.phase1MoveSpeed = originalBossPhase1MoveSpeed;
            boss.phase2MoveSpeed = originalBossPhase2MoveSpeed;
        }

        hasSpeedSnapshot = false;
    }

    private void ApplyStatusVisual(WeaponElementType element)
    {
        latestVisualElement = element;
        RefreshStatusVisual();

        if (visualRoutine == null)
        {
            visualRoutine = StartCoroutine(VisualRefreshRoutine());
        }
    }

    private IEnumerator VisualRefreshRoutine()
    {
        while (HasAnyActiveVisualStatus())
        {
            RefreshStatusVisual();
            yield return null;
        }

        visualRoutine = null;
        RestoreOriginalMaterial();
    }

    private void RefreshStatusVisual()
    {
        if (EnsureSpriteRenderer() == null)
        {
            return;
        }

        WeaponElementType activeElement = ResolveActiveVisualElement();
        if (activeElement == WeaponElementType.None)
        {
            RestoreOriginalMaterial();
            return;
        }

        spriteRenderer.material = GetMaterial(activeElement);
    }

    private WeaponElementType ResolveActiveVisualElement()
    {
        if (IsStatusActive(latestVisualElement))
        {
            return latestVisualElement;
        }

        if (IsStatusActive(WeaponElementType.Poison))
        {
            return WeaponElementType.Poison;
        }

        if (IsStatusActive(WeaponElementType.Fire))
        {
            return WeaponElementType.Fire;
        }

        if (IsStatusActive(WeaponElementType.Frost))
        {
            return WeaponElementType.Frost;
        }

        return WeaponElementType.None;
    }

    private bool HasAnyActiveVisualStatus()
    {
        return IsStatusActive(WeaponElementType.Frost)
            || IsStatusActive(WeaponElementType.Fire)
            || IsStatusActive(WeaponElementType.Poison);
    }

    private bool IsStatusActive(WeaponElementType element)
    {
        return Time.time < GetStatusEndTime(element);
    }

    private float GetStatusEndTime(WeaponElementType element)
    {
        return element switch
        {
            WeaponElementType.Frost => frostEndsAt,
            WeaponElementType.Fire => burnEndsAt,
            WeaponElementType.Poison => poisonEndsAt,
            _ => 0f
        };
    }

    private Material GetMaterial(WeaponElementType element)
    {
        return element switch
        {
            WeaponElementType.Frost => frostMaterial ??= CreateStatusMaterial(FrostMaterialPath, FrostShaderName),
            WeaponElementType.Fire => burnMaterial ??= CreateStatusMaterial(BurnMaterialPath, BurnShaderName),
            WeaponElementType.Poison => poisonMaterial ??= CreateStatusMaterial(PoisonMaterialPath, PoisonShaderName),
            _ => originalMaterial
        };
    }

    private Material CreateStatusMaterial(string materialPath, string shaderName)
    {
        Material sourceMaterial = Resources.Load<Material>(materialPath);
        if (sourceMaterial != null)
        {
            return new Material(sourceMaterial)
            {
                name = sourceMaterial.name + " Instance"
            };
        }

        Shader shader = Shader.Find(shaderName);
        if (shader == null)
        {
            return originalMaterial;
        }

        return new Material(shader)
        {
            name = shaderName
        };
    }

    private SpriteRenderer EnsureSpriteRenderer()
    {
        if (spriteRenderer != null)
        {
            return spriteRenderer;
        }

        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null && originalMaterial == null)
        {
            originalMaterial = spriteRenderer.sharedMaterial;
        }

        return spriteRenderer;
    }

    private void RestoreOriginalMaterial()
    {
        if (spriteRenderer != null && originalMaterial != null)
        {
            spriteRenderer.material = originalMaterial;
        }
    }

    private void ResolveReferences()
    {
        simpleEnemy = GetComponent<SimpleEnemy>();
        rangedEnemy = GetComponent<RangedEnemy>();
        boss = GetComponent<FallenKnightBoss>();
        EnsureSpriteRenderer();
    }

    private static GameObject ResolveStatusOwner(Collider2D hitCollider)
    {
        SimpleEnemy simpleEnemy = hitCollider.GetComponentInParent<SimpleEnemy>();
        if (simpleEnemy != null)
        {
            return simpleEnemy.gameObject;
        }

        RangedEnemy rangedEnemy = hitCollider.GetComponentInParent<RangedEnemy>();
        if (rangedEnemy != null)
        {
            return rangedEnemy.gameObject;
        }

        FallenKnightBoss boss = hitCollider.GetComponentInParent<FallenKnightBoss>();
        if (boss != null)
        {
            return boss.gameObject;
        }

        return null;
    }
}
