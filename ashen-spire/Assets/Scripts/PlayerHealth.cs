using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 5;
    public float invulnerabilityTime = 0.8f;
    public float hurtStateDuration = 0.22f;
    public float hurtFlashDuration = 0.12f;
    public Color hurtColor = new Color(1f, 0.45f, 0.45f, 1f);

    public event Action<int, int> HealthChanged;
    public event Action Died;

    public int CurrentHealth => currentHealth;
    public bool IsDead => isDead;

    private int currentHealth;
    private bool isDead;
    private float nextDamageTime;
    private Rigidbody2D rb;
    private SpriteVisualEffects visualEffects;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        visualEffects = SpriteVisualEffects.GetOrAdd(gameObject);
        currentHealth = maxHealth;
    }

    private void Start()
    {
        HealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public bool TakeDamage(int damage)
    {
        if (isDead || Time.time < nextDamageTime)
        {
            return false;
        }

        nextDamageTime = Time.time + invulnerabilityTime;
        currentHealth = Mathf.Max(0, currentHealth - damage);
        HealthChanged?.Invoke(currentHealth, maxHealth);

        if (TryGetComponent(out PlayerMovement movement))
        {
            movement.TryStartHurt(hurtStateDuration);
        }

        visualEffects?.PlayColorFlash(hurtColor, hurtFlashDuration);

        if (currentHealth <= 0)
        {
            Die();
        }

        return true;
    }

    private void Die()
    {
        isDead = true;

        if (TryGetComponent(out PlayerMovement movement))
        {
            movement.EnterDeadState();
        }

        if (TryGetComponent(out PlayerCombat combat))
        {
            combat.enabled = false;
        }

        if (rb != null)
        {
            rb.velocity = Vector2.zero;
            rb.simulated = false;
        }

        Died?.Invoke();
    }
}
