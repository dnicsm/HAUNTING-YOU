
using UnityEngine;

// Put on the ghost. While the player is within detectionRadius,
// SanitySystem drains faster. Uses a distance check instead of a trigger
// collider so the ghost doesn't set off orbs, mud or other trigger pickups.
public class GhostDetection : MonoBehaviour
{
    public SanitySystem playerSanity;
    public float detectionRadius = 3f;

    private bool isNearby;

    private void Start()
    {
        if (playerSanity == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
                playerSanity = playerObject.GetComponentInParent<SanitySystem>();
        }

        if (playerSanity == null)
            Debug.LogWarning("GhostDetection: no SanitySystem found on the Player.", this);
    }

    private void Update()
    {
        if (playerSanity == null) return;

        bool nearby = Vector2.Distance(transform.position, playerSanity.transform.position) <= detectionRadius;
        if (nearby == isNearby) return;

        isNearby = nearby;
        playerSanity.ghostNearby = nearby;
        if (nearby) AudioManager.Play(Sfx.GhostNearby, transform.position);
        Debug.Log(nearby ? "Ghost detected! Sanity draining." : "Ghost no longer nearby.");
    }

    private void OnDisable()
    {
        if (playerSanity != null && isNearby)
            playerSanity.ghostNearby = false;

        isNearby = false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.6f, 0.4f, 1f);
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
    }
}
