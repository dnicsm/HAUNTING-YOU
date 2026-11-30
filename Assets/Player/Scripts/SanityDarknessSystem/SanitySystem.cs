    using UnityEngine;
using UnityEngine.UI;

public class SanitySystem : MonoBehaviour
{
    [Header("Sanity Settings")]
    public float maxSanity = 100f;
    public float currentSanity = 100f;

    [Header("Sanity Drain")]
    public float darknessDrainRate = 2f;
    public float ghostDrainRate = 5f;
    public float regenerationRate = 3f;

    [Header("Sanity UI")]
    public Slider sanityBar;

    [Header("Health Integration")]
    [SerializeField] private PlayerHealth playerHealth;
    [Min(0f)] public float healthDrainRateWhenSanityDepleted = 2f;

    [Header("Light from orbs")]
    [Tooltip("Your light comes from shield orbs. With no orbs sanity drains this fast (like darkness)...")]
    public float noOrbDrainRate = 2f;
    [Tooltip("...each orb reduces it, and at this many orbs there's no drain at all.")]
    public int orbsForFullLight = 3;
    [SerializeField] private PlayerOrbShield orbShield;

    [Header("Environment")]
    public bool isInDarkness = false;
    public bool ghostNearby = false;

    [Header("Shield Orb")]
    public bool shieldActive = false;
    public float shieldDuration = 5f;
    public float shieldCooldown = 10f;

    private float shieldTimer = 0f;
    private float cooldownTimer = 0f;
    private bool sanityDepletionLogged = false;

    void Awake()
    {
        if (playerHealth == null)
            playerHealth = GetComponent<PlayerHealth>();

        if (orbShield == null)
            orbShield = GetComponent<PlayerOrbShield>();
    }

    void Start()
    {
        currentSanity = maxSanity;

        if (sanityBar != null)
        {
            sanityBar.maxValue = maxSanity;
            sanityBar.value = currentSanity;
        }
    }

    void Update()
    {
        HandleSanity();
        HandleShield();
        UpdateSanityUI();
    }

    void HandleSanity()
    {
        // Once sanity reaches zero, keep draining health even while the Shield Orb is active.
        if (currentSanity <= 0f)
        {
            OnSanityDepleted();
            return;
        }

        if (shieldActive)
            return;

        float drain = 0f;

        if (isInDarkness)
            drain += darknessDrainRate;

        // Low light from too few orbs drains sanity too.
        if (orbShield != null && orbsForFullLight > 0)
        {
            float missing = 1f - Mathf.Clamp01((float)orbShield.CurrentShield / orbsForFullLight);
            drain += noOrbDrainRate * missing;
        }

        if (ghostNearby)
            drain += ghostDrainRate;

        if (drain > 0)
        {
            currentSanity -= drain * Time.deltaTime;
        }
        else
        {
            currentSanity += regenerationRate * Time.deltaTime;
        }

        currentSanity = Mathf.Clamp(currentSanity, 0f, maxSanity);

        if (currentSanity <= 0f)
        {
            currentSanity = 0f;
            OnSanityDepleted();
        }
        else
        {
            sanityDepletionLogged = false;
        }
    }

    void HandleShield()
    {
        if (shieldActive)
        {
            shieldTimer -= Time.deltaTime;

            if (shieldTimer <= 0)
            {
                shieldActive = false;
                Debug.Log("Shield expired!");
            }
        }

        if (cooldownTimer > 0)
        {
            cooldownTimer -= Time.deltaTime;
        }
    }

    public void ActivateShield()
    {
        if (shieldActive || cooldownTimer > 0)
            return;

        shieldActive = true;
        shieldTimer = shieldDuration;
        cooldownTimer = shieldCooldown;

        Debug.Log("Shield Orb Activated!");
    }

    void UpdateSanityUI()
    {
        if (sanityBar != null)
        {
            sanityBar.value = currentSanity;
        }

        // Nel's game HUD sanity bar.
        if (GameHUD.Instance != null)
            GameHUD.Instance.SetSanity(currentSanity, maxSanity);
    }

    void OnSanityDepleted()
    {
        if (!sanityDepletionLogged)
        {
            Debug.Log("Sanity Depleted! Player is losing their mind.");
            sanityDepletionLogged = true;
        }

        if (playerHealth != null && healthDrainRateWhenSanityDepleted > 0f)
        {
            playerHealth.TakeSanityDamageOverTime(
                healthDrainRateWhenSanityDepleted * Time.deltaTime);
        }
    }

    public bool IsShieldProtecting()
    {
        return shieldActive;
    }
}