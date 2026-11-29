
using UnityEngine;

public class FlyingObject : MonoBehaviour
{
    [Header("Damage")]
    [SerializeField] private int damage = 20;

    [Header("Lifetime")]
    [SerializeField] private float lifetime = 4f;

    private bool hasHit;

    private void Start()
    {
        Destroy(gameObject, lifetime);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        HitPlayer(collision.gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        HitPlayer(other.gameObject);
    }

    private void HitPlayer(GameObject target)
    {
        if (hasHit)
            return;

        if (!target.CompareTag("Player"))
            return;

        hasHit = true;

        PlayerHealth health =
            target.GetComponent<PlayerHealth>();

        if (health != null)
        {
            // Requires PlayerHealth to have a TakeDamage(int) method.
            health.SendMessage(
                "TakeDamage",
                damage,
                SendMessageOptions.DontRequireReceiver
            );
        }

        Destroy(gameObject);
    }
}
