
using UnityEngine;

public class OrbPickup : MonoBehaviour
{
    [Header("Orb Settings")]
    [SerializeField] private int shieldAmount = 1;

    private bool collected;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected)
            return;

        Debug.Log("Orb touched by: " + other.name);

        // Find the shield script on the player or its parent
        PlayerOrbShield shield =
            other.GetComponentInParent<PlayerOrbShield>();

        if (shield == null)
        {
            Debug.Log("PlayerOrbShield not found!");
            return;
        }

        // Check for available shield slots
        if (shield.IsShieldFull())
        {
            Debug.Log("Shield is full! Cannot collect orb.");
            return;
        }

        // Collect orb
        if (shield.CollectOrb(shieldAmount))
        {
            collected = true;

            Debug.Log("Orb successfully collected!");

            Destroy(gameObject);
        }
    }
}
