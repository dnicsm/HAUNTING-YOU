
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class PlayerOrbShield : MonoBehaviour
{
    [Header("Shield Settings")]
    [SerializeField] private int maxShield = 5;
    [SerializeField] private int currentShield = 0;

    [Header("Player Light")]
    [SerializeField] private Light2D playerLight;
    [SerializeField] private float baseIntensity = 1f;
    [SerializeField] private float maxIntensity = 3f;
    [SerializeField] private float baseRadius = 3f;
    [SerializeField] private float maxRadius = 7f;

    public int CurrentShield => currentShield;
    public int MaxShield => maxShield;

    private void Start()
    {
        currentShield = Mathf.Clamp(currentShield, 0, maxShield);
        UpdatePlayerLight();
    }

    public bool CollectOrb(int amount = 1)
    {
        if (amount <= 0 || IsShieldFull())
            return false;

        int previousShield = currentShield;

        currentShield = Mathf.Clamp(
            currentShield + amount,
            0,
            maxShield
        );

        UpdatePlayerLight();

        return currentShield > previousShield;
    }

    public bool UseShield(int amount = 1)
    {
        if (amount <= 0 || currentShield < amount)
            return false;

        currentShield -= amount;
        UpdatePlayerLight();

        return true;
    }

    public bool IsShieldFull()
    {
        return currentShield >= maxShield;
    }

    private void UpdatePlayerLight()
    {
        if (playerLight == null)
            return;

        float progress = maxShield > 0
            ? (float)currentShield / maxShield
            : 0f;

        playerLight.intensity = Mathf.Lerp(
            baseIntensity,
            maxIntensity,
            progress
        );

        playerLight.pointLightOuterRadius = Mathf.Lerp(
            baseRadius,
            maxRadius,
            progress
        );
    }
}
