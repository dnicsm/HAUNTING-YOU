using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(PlayerController))]
[RequireComponent(typeof(PlayerHealth))]
public class PlayerStub : MonoBehaviour, IPlayerTarget
{
    private const float MaxSanity = 100f;

    [Header("Preexisting Player Components")]
    public PlayerController playerController;
    public PlayerHealth playerHealth;

    [Header("Temporary Stubs (Sanity & Inventory)")]
    public float sanity = 100f;
    public List<string> inventory = new List<string>();

    [Header("2D Interaction")]
    public float interactRange = 2f;
    public LayerMask interactLayer;

    [Header("Effects")]
    [SerializeField] private float slipSpeedMultiplier = 1.6f;

    public Transform Transform => transform;
    public bool IsAirborne => playerController != null && playerController.IsAirborne;
    public bool IsInvulnerable => playerController != null && playerController.IsInvulnerable;

    private Rigidbody2D rb;
    private Coroutine slipRoutine;
    private Coroutine invertControlsRoutine;
    private Coroutine invertGravityRoutine;

    void Awake()
    {
        if (playerController == null) playerController = GetComponent<PlayerController>();
        if (playerHealth == null) playerHealth = GetComponent<PlayerHealth>();
        rb = GetComponent<Rigidbody2D>();
    }

    void OnDisable()
    {
        if (playerController != null)
        {
            playerController.SlipMultiplier = 1f;
            playerController.ControlsInverted = false;
        }
        slipRoutine = null;
        invertControlsRoutine = null;
        invertGravityRoutine = null;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.E) && (playerHealth == null || !playerHealth.IsDead))
        {
            Interactable nearest = FindNearestInteractable();
            if (nearest != null)
                nearest.Interact(this);
        }
    }

    private Interactable FindNearestInteractable()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, interactRange, interactLayer);
        Interactable best = null;
        float bestSqr = float.MaxValue;

        foreach (Collider2D hit in hits)
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform)) continue;

            Interactable candidate = hit.GetComponentInParent<Interactable>();
            if (candidate == null || !candidate.isInteractable) continue;

            float sqr = ((Vector2)candidate.transform.position - (Vector2)transform.position).sqrMagnitude;
            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                best = candidate;
            }
        }

        return best;
    }

    // public void TakeDamage(float amount, bool bypassShield = false, bool isFire = false)
    // {
    //     if (playerHealth == null || amount <= 0f) return;
    //     if (IsInvulnerable) return;

    //     // if (isFire)
    //     //     playerHealth.TakeFireDamage(amount, bypassShield);
    //     // else
    //     //     playerHealth.TakeDamage(amount, bypassShield);

    // }

    public void TakeDamage(float amount, bool bypassShield = false, bool isFire = false)
    {
        if (playerHealth == null || amount <= 0f) return;
        if (IsInvulnerable) return;

        // TEMPORARY: Use the existing one-parameter method.
        playerHealth.TakeDamage(amount);
    }

    // public void TakeContinuousDamage(float amount, bool bypassShield = false)
    // {
    //     if (playerHealth == null || amount <= 0f) return;
    //     if (IsInvulnerable) return;

    //     playerHealth.TakeDamageOverTime(amount, bypassShield);
    // }

    public void TakeContinuousDamage(float amount, bool bypassShield = false)
    {
        if (playerHealth == null || amount <= 0f) return;
        if (IsInvulnerable) return;

        playerHealth.TakeDamage(amount);
    }

    // public void BreakShield()
    // {
    //     if (playerHealth != null)
    //         playerHealth.BreakShield();
    // }

    public void BreakShield()
    {
        // TEMPORARY: Shield-breaking functionality disabled.
        Debug.Log("[Player] BreakShield temporarily disabled.");
    }

    // public bool AddShield(float amount)
    // {
    //     if (playerHealth == null || playerHealth.IsDead) return false;
    //     if (playerHealth.CurrentShield >= playerHealth.MaxShield) return false;

    //     playerHealth.AddShield(amount);
    //     return true;
    // }

    // public bool RestoreHealth(float amount)
    // {
    //     if (playerHealth == null || playerHealth.IsDead) return false;
    //     if (playerHealth.CurrentHealth >= playerHealth.MaxHealth) return false;

    //     playerHealth.RestoreHealth(amount);
    //     return true;
    // }

    public bool AddShield(float amount)
    {
        // TEMPORARY: Shield functionality disabled.
        Debug.Log("[Player] AddShield temporarily disabled.");
        return false;
    }

    public bool RestoreHealth(float amount)
    {
        // TEMPORARY: Health restoration functionality disabled.
        Debug.Log("[Player] RestoreHealth temporarily disabled.");
        return false;
    }

    public bool RestoreSanity(float amount)
    {
        if (sanity >= MaxSanity) return false;

        ModifySanity(amount);
        return true;
    }

    public void ModifySanity(float amount)
    {
        sanity = Mathf.Clamp(sanity + amount, 0f, MaxSanity);
        Debug.Log($"[Player] Sanity: {sanity}");
    }

    public void AddItem(string itemName)
    {
        if (!inventory.Contains(itemName)) inventory.Add(itemName);
        Debug.Log($"[Player] Acquired: {itemName}");
    }

    public bool HasItem(string itemName) => inventory.Contains(itemName);

    public void ApplySlip(float duration)
    {
        if (slipRoutine != null) StopCoroutine(slipRoutine);
        slipRoutine = StartCoroutine(SlipEffect(duration));
    }

    private IEnumerator SlipEffect(float duration)
    {
        playerController.SlipMultiplier = slipSpeedMultiplier;
        Debug.Log("[Player] Slipping!");
        yield return new WaitForSeconds(duration);
        playerController.SlipMultiplier = 1f;
        slipRoutine = null;
    }

    public void ApplyPush(Vector2 force)
    {
        if (playerController != null)
            playerController.ApplyExternalVelocity(force);
        Debug.Log($"[Player] Pushed by {force}");
    }

    public void InvertControls(float duration)
    {
        if (invertControlsRoutine != null) StopCoroutine(invertControlsRoutine);
        invertControlsRoutine = StartCoroutine(InvertControlsEffect(duration));
    }

    private IEnumerator InvertControlsEffect(float duration)
    {
        playerController.ControlsInverted = true;
        Debug.Log("[Player] Controls Inverted!");
        yield return new WaitForSeconds(duration);
        playerController.ControlsInverted = false;
        invertControlsRoutine = null;
    }

    public void InvertGravity(float duration)
    {
        if (invertGravityRoutine != null) StopCoroutine(invertGravityRoutine);
        invertGravityRoutine = StartCoroutine(InvertGravityEffect(duration));
    }

    private IEnumerator InvertGravityEffect(float duration)
    {
        if (rb == null) yield break;
        rb.gravityScale = -1f;
        Debug.Log("[Player] Gravity Inverted!");
        yield return new WaitForSeconds(duration);
        rb.gravityScale = 0f;
        invertGravityRoutine = null;
    }

    public void TeleportTo(Vector3 position)
    {
        transform.position = position;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        Debug.Log("[Player] Teleported!");
    }
}
