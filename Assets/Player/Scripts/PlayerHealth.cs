
using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [Header("Health & Shield Settings")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float maxShield = 50f;

    [Header("Default Damage Values")]
    [SerializeField] private float defaultNormalDamage = 25f;

    [field: SerializeField] public float CurrentHealth { get; private set; }
    [field: SerializeField] public float CurrentShield { get; private set; }

    public bool IsDead => CurrentHealth <= 0f;
    public float MaxHealth => maxHealth;

    public event Action OnHurt;
    public event Action OnDied;


    private void OnValidate()
    {
        maxHealth = Mathf.Max(1f, maxHealth);
        maxShield = Mathf.Max(0f, maxShield);
        defaultNormalDamage = Mathf.Max(0f, defaultNormalDamage);
    }


    private void Awake()
    {
        CurrentHealth = maxHealth;
        CurrentShield = 0f;
    }


    public void TakeDamage(float amount = -1f)
    {
        float damage = amount < 0f ? defaultNormalDamage : amount;

        if (ApplyDamageMath(damage))
        {
            OnHurt?.Invoke();
        }
    }


    private bool ApplyDamageMath(float amount)
    {
        if (IsDead || amount <= 0f)
            return false;

        if (CurrentShield > 0f)
        {
            if (CurrentShield >= amount)
            {
                CurrentShield -= amount;
                return false;
            }
            else
            {
                amount -= CurrentShield;
                CurrentShield = 0f;
            }
        }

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

        CurrentHealth = Mathf.Min(CurrentHealth + amount, maxHealth);
    }


    public void AddShield(float amount)
    {
        if (amount <= 0f || IsDead)
            return;

        CurrentShield = Mathf.Min(CurrentShield + amount, maxShield);
    }


    public void Die()
    {
        CurrentHealth = 0f;
        CurrentShield = 0f;
        OnDied?.Invoke();
    }
}
