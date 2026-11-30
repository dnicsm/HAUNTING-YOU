using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float defaultNormalDamage = 25f;
    [Tooltip("Every hit the player takes is multiplied by this (1.5 = 50% more damage).")]
    [SerializeField] private float damageMultiplier = 1.5f;

    [Header("Shield Reference")]
    [Tooltip("Collected orbs. Each orb blocks one whole hit before any health is lost.")]
    [SerializeField] private PlayerOrbShield playerOrbShield;

    [field: SerializeField]
    public float CurrentHealth { get; private set; }

    public float MaxHealth => maxHealth;

    public bool IsDead => CurrentHealth <= 0f;

    public event Action OnHurt;
    public event Action OnDied;
    public event Action OnRevived;

    // While Time.time is below this, all damage is ignored (used after a revive).
    private float invulnerableUntil;
    public bool IsTemporarilyInvulnerable => Time.time < invulnerableUntil;

    private void OnValidate()
    {
        maxHealth = Mathf.Max(1f, maxHealth);
        defaultNormalDamage = Mathf.Max(0f, defaultNormalDamage);
    }

    private void Awake()
    {
        CurrentHealth = maxHealth;

        if (playerOrbShield == null)
            playerOrbShield = GetComponent<PlayerOrbShield>();
    }

    public void TakeDamage(float amount = -1f)
    {
        if (IsDead || IsTemporarilyInvulnerable)
            return;

        float damage = amount < 0f
            ? defaultNormalDamage
            : amount;

        if (damage <= 0f)
            return;

        damage *= damageMultiplier;

        // Shield orbs absorb the whole hit before HP.
        if (playerOrbShield != null &&
            playerOrbShield.CurrentShield > 0)
        {
            playerOrbShield.UseShield(1);
            return;
        }

        if (LoseHealth(damage))
            OnHurt?.Invoke();
    }

    // Fire damage currently follows the normal damage rules.
    public void TakeFireDamage(float amount = -1f)
    {
        TakeDamage(amount);
    }

    // Called every frame by SanitySystem while sanity is depleted.
    // Drains health quietly: no orbs used, no OnHurt each frame. Death still fires OnDied.
    public void TakeSanityDamageOverTime(float amount)
    {
        if (IsDead || IsTemporarilyInvulnerable || amount <= 0f)
            return;

        LoseHealth(amount);
    }

    // Returns true if the player is still alive after the hit.
    private bool LoseHealth(float amount)
    {
        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);

        if (CurrentHealth <= 0f)
        {
            Die();
            return false;
        }

        return true;
    }

    public void RestoreHealth(float amount)
    {
        if (amount <= 0f || IsDead)
            return;

        CurrentHealth = Mathf.Min(
            CurrentHealth + amount,
            maxHealth
        );
    }

    // Brings the player back with full health. Used by PlayerLives.
    public void Revive(float invulnerableSeconds = 0f)
    {
        CurrentHealth = maxHealth;
        diedFired = false;
        invulnerableUntil = Time.time + Mathf.Max(0f, invulnerableSeconds);
        OnRevived?.Invoke();
    }

    public void Die()
    {
        // Note: health is already 0 when called from LoseHealth, so this must not
        // bail out on IsDead. Guard against firing twice instead.
        if (diedFired)
            return;

        diedFired = true;
        CurrentHealth = 0f;
        OnDied?.Invoke();
    }

    private bool diedFired;
}
