using System.Collections.Generic;
using UnityEngine;

public class GhostAIController : MonoBehaviour
{
    private enum GhostState { Roaming, FlyingToHazard, Hovering }

    [Header("Roaming")]
    public Transform playerTransform;
    public float moveSpeed = 3.5f;
    public float minRoamDistance = 5f;
    public float maxRoamDistance = 9f;
    public float catchUpDistance = 12f;
    public float catchUpSpeed = 7f;

    [Header("Hazard Activation")]
    [Range(0f, 0.25f)] public float hazardScreenInset = 0.05f;
    public float actionCooldown = 4f;
    [Range(0f, 1f)] public float hazardTriggerChance = 0.35f;
    public float hazardFlySpeed = 7f;
    public float hoverTime = 0.4f;
    public float hazardArriveDistance = 0.5f;
    public float maxHazardTravelTime = 5f;

    [Header("Lunge Attack")]
    public GhostLungeAttack lungeAttack;
    [Range(0f, 1f)] public float lungeChance = 0.35f;

    private IPlayerTarget playerTarget;
    private float actionTimer;

    private GhostState state = GhostState.Roaming;
    private Vector2 roamOffset;
    private bool hasRoamOffset;

    private Component targetHazard;
    private float stateTimer;

    void Start()
    {
        if (playerTransform == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null) playerTransform = playerObject.transform;
        }

        if (lungeAttack == null) lungeAttack = GetComponent<GhostLungeAttack>();

        if (playerTransform != null)
        {
            playerTarget = playerTransform.GetComponentInParent<IPlayerTarget>();
            if (playerTarget == null)
                Debug.LogWarning("GhostAIController: no IPlayerTarget found on playerTransform.", this);
        }

        actionTimer = actionCooldown;
    }

    void Update()
    {
        if (playerTransform == null) return;

        if (lungeAttack != null && lungeAttack.IsLunging)
        {
            hasRoamOffset = false;
            return;
        }

        switch (state)
        {
            case GhostState.Roaming:
                Roam();
                actionTimer -= Time.deltaTime;
                if (actionTimer <= 0f)
                {
                    actionTimer = actionCooldown;
                    TakeAction();
                }
                break;

            case GhostState.FlyingToHazard:
                FlyToHazard();
                break;

            case GhostState.Hovering:
                HoverAtHazard();
                break;
        }
    }

    void Roam()
    {
        Vector2 playerPos = playerTransform.position;
        float distToPlayer = Vector2.Distance(transform.position, playerPos);

        if (!hasRoamOffset) PickRoamOffset();

        Vector2 roamPoint = playerPos + roamOffset;
        float speed = distToPlayer > catchUpDistance ? catchUpSpeed : moveSpeed;

        transform.position = Vector2.MoveTowards(transform.position, roamPoint, speed * Time.deltaTime);

        if (Vector2.Distance(transform.position, roamPoint) <= 0.2f)
            PickRoamOffset();
    }

    void PickRoamOffset()
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float dist = Random.Range(minRoamDistance, maxRoamDistance);
        roamOffset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * dist;
        hasRoamOffset = true;
    }

    void TakeAction()
    {
        if (lungeAttack != null && Random.value <= lungeChance && lungeAttack.CanLunge(playerTransform))
        {
            lungeAttack.StartLunge(playerTransform, playerTarget);
            return;
        }

        if (Random.value <= hazardTriggerChance)
        {
            Component hazard = PickRandomHazard();
            if (hazard != null)
            {
                targetHazard = hazard;
                stateTimer = 0f;
                state = GhostState.FlyingToHazard;
            }
        }
    }

    void FlyToHazard()
    {
        if (!IsHazardAvailable(targetHazard))
        {
            ReturnToRoaming();
            return;
        }

        Vector2 hazardPos = HazardPosition(targetHazard);

        stateTimer += Time.deltaTime;
        if (stateTimer > maxHazardTravelTime || !IsOnScreen(hazardPos, hazardScreenInset))
        {
            ReturnToRoaming();
            return;
        }

        transform.position = Vector2.MoveTowards(transform.position, hazardPos, hazardFlySpeed * Time.deltaTime);

        if (Vector2.Distance(transform.position, hazardPos) <= hazardArriveDistance)
        {
            stateTimer = 0f;
            state = GhostState.Hovering;
        }
    }

    void HoverAtHazard()
    {
        if (!IsHazardAvailable(targetHazard) || !IsOnScreen(HazardPosition(targetHazard), hazardScreenInset))
        {
            ReturnToRoaming();
            return;
        }

        stateTimer += Time.deltaTime;
        if (stateTimer >= hoverTime)
        {
            ActivateHazard(targetHazard);
            ReturnToRoaming();
        }
    }

    void ReturnToRoaming()
    {
        targetHazard = null;
        hasRoamOffset = false;
        actionTimer = actionCooldown;
        state = GhostState.Roaming;
    }

    Component PickRandomHazard()
    {
        List<Component> validHazards = new List<Component>();

        AddCandidates(FindObjectsByType<FurnitureHazard>(FindObjectsSortMode.None), validHazards);
        AddCandidates(FindObjectsByType<CabinetInteractable>(FindObjectsSortMode.None), validHazards);
        AddCandidates(FindObjectsByType<GhostInterferenceHazard>(FindObjectsSortMode.None), validHazards);
        AddCandidates(FindObjectsByType<FallingHazard>(FindObjectsSortMode.None), validHazards);

        if (validHazards.Count == 0) return null;
        return validHazards[Random.Range(0, validHazards.Count)];
    }

    void AddCandidates<T>(T[] hazards, List<Component> results) where T : Behaviour
    {
        foreach (T hazard in hazards)
        {
            if (!IsHazardAvailable(hazard)) continue;

            if (IsOnScreen(HazardPosition(hazard), hazardScreenInset))
                results.Add(hazard);
        }
    }

    static bool IsHazardAvailable(Component hazard)
    {
        if (hazard == null) return false;
        if (hazard is Behaviour b && !b.isActiveAndEnabled) return false;

        if (hazard is FurnitureHazard furniture) return furniture.CanBeTriggered;
        if (hazard is CabinetInteractable cabinet) return cabinet.CanGhostLaunch;
        if (hazard is GhostInterferenceHazard haunt) return haunt.IsAvailable;
        if (hazard is FallingHazard falling) return falling.IsAvailable;
        return false;
    }

    public static bool IsOnScreen(Vector2 worldPos, float inset = 0f)
    {
        Camera cam = Camera.main;
        if (cam == null) return false;

        Vector3 vp = cam.WorldToViewportPoint(worldPos);
        return vp.z > 0f &&
               vp.x >= inset && vp.x <= 1f - inset &&
               vp.y >= inset && vp.y <= 1f - inset;
    }

    static Vector2 HazardPosition(Component hazard)
    {
        Collider2D col = hazard.GetComponentInChildren<Collider2D>();
        if (col != null) return col.bounds.center;

        Renderer rend = hazard.GetComponentInChildren<Renderer>();
        if (rend != null) return rend.bounds.center;

        return hazard.transform.position;
    }

    void ActivateHazard(Component hazard)
    {
        Debug.Log($"[Ghost] Triggered hazard: {hazard.name}", hazard);

        if (hazard is FurnitureHazard furniture)
            furniture.TriggerCharge();
        else if (hazard is CabinetInteractable cabinet)
            cabinet.GhostLaunch(playerTransform);
        else if (hazard is GhostInterferenceHazard haunt)
            haunt.TriggerHaunt(playerTarget);
        else if (hazard is FallingHazard falling)
            falling.DropObject();
    }

    void OnDrawGizmosSelected()
    {
        if (playerTransform != null)
        {
            Gizmos.color = new Color(0.6f, 0.8f, 1f);
            Gizmos.DrawWireSphere(playerTransform.position, minRoamDistance);
            Gizmos.DrawWireSphere(playerTransform.position, maxRoamDistance);
        }
    }
}
