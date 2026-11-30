
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

public class PlayerOrbShield : MonoBehaviour
{
    [Header("Shield Settings")]
    [SerializeField] private int maxShield = 5;
    [SerializeField] private int currentShield = 0;

    [Header("Shield UI")]
    [SerializeField] private Slider shieldSlider;
    [SerializeField] private Image[] shieldOrbs;

    [Header("Orb Sprites")]
    [SerializeField] private Sprite emptyOrb;
    [SerializeField] private Sprite filledOrb;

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

        if (shieldSlider != null)
        {
            shieldSlider.minValue = 0;
            shieldSlider.maxValue = maxShield;
            shieldSlider.wholeNumbers = true;
            shieldSlider.interactable = false;
        }

        UpdateShieldUI();
        UpdatePlayerLight();
    }

    // Collect an orb
    public bool CollectOrb(int amount = 1)
    {
        if (currentShield >= maxShield)
            return false;

        currentShield = Mathf.Clamp(
            currentShield + amount,
            0,
            maxShield
        );

        UpdateShieldUI();
        UpdatePlayerLight();

        return true;
    }

    // Lose shield when damaged
    public bool UseShield(int amount = 1)
    {
        if (currentShield < amount)
            return false;

        currentShield -= amount;

        UpdateShieldUI();
        UpdatePlayerLight();

        return true;
    }

    public bool IsShieldFull()
    {
        return currentShield >= maxShield;
    }

    private void UpdateShieldUI()
    {
        if (shieldSlider != null)
            shieldSlider.value = currentShield;

        if (shieldOrbs != null)
        {
            for (int i = 0; i < shieldOrbs.Length; i++)
            {
                if (shieldOrbs[i] == null)
                    continue;

                shieldOrbs[i].sprite =
                    i < currentShield ? filledOrb : emptyOrb;
            }
        }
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
