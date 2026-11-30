using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class FurnitureHazard : MonoBehaviour
{
    private enum HazardState
    {
        Idle,
        Charging,
        Returning,
        Cooldown
    }

    [Header("Detection")]
    [SerializeField] private float detectionRadius = 4f;

    [Header("Movement")]
    [SerializeField] private float chargeSpeed = 6f;
    [SerializeField] private float returnSpeed = 3f;
    [SerializeField] private float chargeDistance = 4f;

    [Header("Attack")]
    [SerializeField] private float damage = 25f;
    [SerializeField] private float hitDistance = 0.6f;

    [Header("Recharge")]
    [SerializeField] private float rechargeDelay = 2f;

    [Header("References")]
    [SerializeField] private Transform player;

    private Rigidbody2D rb;
    private PlayerHealth playerHealth;

    private Vector2 originalPosition;
    private Vector2 chargeTarget;
    private Vector2 chargeDirection;

    private HazardState currentState = HazardState.Idle;

    private float rechargeTimer;
    private bool hasHitPlayer;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        originalPosition = rb.position;
    }

    private void Start()
    {
        if (player == null)
        {
            GameObject playerObject =
                GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
                player = playerObject.transform;
        }

        if (player != null)
            playerHealth = player.GetComponent<PlayerHealth>();
    }

    private void Update()
    {
        if (player == null || playerHealth == null)
            return;

        if (playerHealth.IsDead)
        {
            if (currentState == HazardState.Charging ||
                currentState == HazardState.Returning)
            {
                StartReturning();
            }

            return;
        }

        switch (currentState)
        {
            case HazardState.Idle:
                CheckForPlayer();
                break;

            case HazardState.Cooldown:
                UpdateRecharge();
                break;
        }
    }

    private void FixedUpdate()
    {
        switch (currentState)
        {
            case HazardState.Idle:
            case HazardState.Cooldown:
                rb.linearVelocity = Vector2.zero;
                break;

            case HazardState.Charging:
                ChargeForward();
                break;

            case HazardState.Returning:
                ReturnToOriginalPosition();
                break;
        }
    }

    private void CheckForPlayer()
    {
        float distance = Vector2.Distance(
            rb.position,
            player.position
        );

        if (distance <= detectionRadius)
        {
            StartCharge();
        }
    }

    public bool CanBeTriggered =>
        currentState == HazardState.Idle &&
        player != null &&
        playerHealth != null &&
        !playerHealth.IsDead;

    public void TriggerCharge()
    {
        if (!CanBeTriggered)
            return;

        StartCharge(limitDistance: false);
    }

    private void StartCharge(bool limitDistance = true)
    {
        chargeTarget = player.position;

        chargeDirection =
            (chargeTarget - rb.position).normalized;

        float distanceToPlayer =
            Vector2.Distance(rb.position, chargeTarget);

        if (limitDistance && distanceToPlayer > chargeDistance)
        {
            chargeTarget =
                rb.position + chargeDirection * chargeDistance;
        }

        hasHitPlayer = false;

        currentState = HazardState.Charging;
        AudioManager.Play(Sfx.FurnitureCharge, rb.position);
    }

    private void ChargeForward()
    {
        if (playerHealth == null || playerHealth.IsDead)
        {
            StartReturning();
            return;
        }

        Vector2 nextPosition = Vector2.MoveTowards(
            rb.position,
            chargeTarget,
            chargeSpeed * Time.fixedDeltaTime
        );

        rb.MovePosition(nextPosition);

        if (!hasHitPlayer)
        {
            float playerDistance = Vector2.Distance(
                nextPosition,
                player.position
            );

            if (playerDistance <= hitDistance)
            {
                hasHitPlayer = true;
                playerHealth.TakeDamage(damage);
                AudioManager.Play(Sfx.FurnitureHit, nextPosition);

                StartReturning();
                return;
            }
        }

        if (Vector2.Distance(nextPosition, chargeTarget) <= 0.02f)
        {
            StartReturning();
        }
    }

    private void StartReturning()
    {
        rb.linearVelocity = Vector2.zero;
        currentState = HazardState.Returning;
    }

    private void ReturnToOriginalPosition()
    {
        Vector2 nextPosition = Vector2.MoveTowards(
            rb.position,
            originalPosition,
            returnSpeed * Time.fixedDeltaTime
        );

        rb.MovePosition(nextPosition);

        if (Vector2.Distance(nextPosition, originalPosition) <= 0.02f)
        {
            rb.position = originalPosition;
            rb.linearVelocity = Vector2.zero;

            rechargeTimer = rechargeDelay;
            currentState = HazardState.Cooldown;
        }
    }

    private void UpdateRecharge()
    {
        rechargeTimer -= Time.deltaTime;

        if (rechargeTimer <= 0f)
        {
            rechargeTimer = 0f;
            currentState = HazardState.Idle;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, chargeDistance);
    }
}
