using UnityEngine;

public class HazardDamage : MonoBehaviour
{
    [Header("Hazard Settings")]
    public float damageAmount = 20f;
    public float damageInterval = 1f;
    public bool fireDamage = false;

    private float nextDamageTime = 0f;

    private void OnTriggerEnter2D(Collider2D other)
    {
        DealDamage(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (Time.time >= nextDamageTime)
        {
            DealDamage(other);
        }
    }

    private void DealDamage(Collider2D other)
    {
        PlayerHealth health =
            other.GetComponentInParent<PlayerHealth>();

        if (health == null || Time.time < nextDamageTime)
            return;

        if (fireDamage)
        {
            health.TakeFireDamage(damageAmount);
        }
        else
        {
            health.TakeDamage(damageAmount);
        }

        AudioManager.Play(fireDamage ? Sfx.HazardFireZone : Sfx.HazardDamageZone, transform.position);
        nextDamageTime = Time.time + damageInterval;
    }
}
