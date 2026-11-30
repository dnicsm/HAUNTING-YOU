
using UnityEngine;

public class PlayerHUDConnector : MonoBehaviour
{
    [Header("Player References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerOrbShield playerOrbShield;

    [Header("Sanity")]
    [SerializeField] private float maximumSanity = 100f;

    private float currentSanity = 100f;

    private void Awake()
    {
        if (playerHealth == null)
            playerHealth = GetComponent<PlayerHealth>();

        if (playerController == null)
            playerController = GetComponent<PlayerController>();

        if (playerOrbShield == null)
            playerOrbShield = GetComponent<PlayerOrbShield>();
    }

    private void Update()
    {
        if (GameHUD.Instance == null)
            return;

        if (playerHealth != null)
        {
            GameHUD.Instance.SetHealth(
                playerHealth.CurrentHealth,
                playerHealth.MaxHealth
            );
        }

        if (playerController != null)
        {
            GameHUD.Instance.SetStamina(
                playerController.CurrentStamina,
                playerController.MaxStamina
            );
        }

        if (playerOrbShield != null)
        {
            GameHUD.Instance.SetShield(
                playerOrbShield.CurrentShield,
                playerOrbShield.MaxShield
            );
        }
    }

    // Call this from your Sanity system whenever sanity changes.
    public void SetSanity(float current, float maximum)
    {
        currentSanity = Mathf.Clamp(current, 0f, maximum);
        maximumSanity = Mathf.Max(1f, maximum);

        if (GameHUD.Instance != null)
        {
            GameHUD.Instance.SetSanity(
                currentSanity,
                maximumSanity
            );
        }
    }
}
