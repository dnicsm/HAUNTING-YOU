
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class GhostProjectile : MonoBehaviour
{
    [Header("Projectile Settings")]
    public float lifetime = 5f;

    private Rigidbody2D rb;
    private int damage;
    private bool initialized = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    public void Initialize(
        Vector2 direction,
        float speed,
        int damageAmount
    )
    {
        damage = damageAmount;
        rb.linearVelocity = direction.normalized * speed;
        initialized = true;

        Destroy(gameObject, lifetime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!initialized)
            return;

        PlayerHealth playerHealth =
            other.GetComponentInParent<PlayerHealth>();

        if (playerHealth != null)
        {
            playerHealth.TakeDamage(damage);
            AudioManager.Play(Sfx.GhostProjectileHit, transform.position);
            Destroy(gameObject);
        }
    }
}
