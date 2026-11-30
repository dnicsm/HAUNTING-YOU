using System.Collections.Generic;
using UnityEngine;

public class GhostAIController : MonoBehaviour
{
    [Header("Follow Settings")]
    public Transform playerTransform;
    public float moveSpeed = 3.5f;
    public float stopDistance = 1.5f;

    [Header("Hazard Activation")]
    public float scanRadius = 25f;
    public float nearPlayerThreshold = 6f;
    [Range(0f, 1f)] public float farHazardChance = 0.05f;
    public float actionCooldown = 4f;

    private IPlayerTarget playerTarget;
    private float actionTimer;

    void Start()
    {
        if (playerTransform != null)
        {
            playerTarget = playerTransform.GetComponentInParent<IPlayerTarget>();
            if (playerTarget == null)
                Debug.LogWarning("GhostAIController: no IPlayerTarget found on playerTransform.", this);
        }
    }

    void Update()
    {
        if (playerTransform == null) return;

        FollowPlayer();

        actionTimer -= Time.deltaTime;
        if (actionTimer <= 0f)
        {
            actionTimer = actionCooldown;
            TryActivateRandomHazard();
        }
    }

    void FollowPlayer()
    {
        Vector2 toPlayer = (Vector2)playerTransform.position - (Vector2)transform.position;
        if (toPlayer.magnitude > stopDistance)
        {
            Vector2 dir = toPlayer.normalized;
            transform.position += (Vector3)(dir * moveSpeed * Time.deltaTime);
        }
    }

    void TryActivateRandomHazard()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, scanRadius);
        List<Component> validHazards = new List<Component>();
        HashSet<Component> seen = new HashSet<Component>();

        foreach (var hit in hits)
        {
            Component hazard = GetTriggerableHazard(hit);
            if (hazard == null || !seen.Add(hazard)) continue;

            float distToPlayer = Vector2.Distance(hazard.transform.position, playerTransform.position);
            bool isNearPlayer = distToPlayer <= nearPlayerThreshold;

            if (isNearPlayer || Random.value <= farHazardChance)
            {
                validHazards.Add(hazard);
            }
        }

        if (validHazards.Count == 0) return;

        Component chosen = validHazards[Random.Range(0, validHazards.Count)];
        ActivateHazard(chosen);
    }

    Component GetTriggerableHazard(Collider2D col)
    {
        GhostInterferenceHazard haunt = col.GetComponentInParent<GhostInterferenceHazard>();
        if (haunt != null) return haunt.IsAvailable ? haunt : null;

        FallingHazard falling = col.GetComponentInParent<FallingHazard>();
        if (falling != null) return falling.IsAvailable ? falling : null;

        ActiveEnemyHazard active = col.GetComponentInParent<ActiveEnemyHazard>();
        if (active != null) return active.IsAvailable ? active : null;

        return null;
    }

    void ActivateHazard(Component hazard)
    {
        if (hazard is GhostInterferenceHazard haunt)
            haunt.TriggerHaunt(playerTarget);
        else if (hazard is FallingHazard falling)
            falling.DropObject();
        else if (hazard is ActiveEnemyHazard active)
            active.ActivateHazard(playerTransform);
    }
}
