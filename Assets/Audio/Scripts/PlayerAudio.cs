using UnityEngine;

// Put on the Player (next to PlayerController / PlayerHealth).
// Plays player sounds by watching existing state, so the player scripts
// themselves don't need any audio code.
public class PlayerAudio : MonoBehaviour
{
    [SerializeField] private PlayerController controller;
    [SerializeField] private PlayerHealth health;
    [SerializeField] private PlayerOrbShield orbShield;

    [Header("Footsteps")]
    [SerializeField, Min(0.05f)] private float walkStepInterval = 0.45f;
    [SerializeField, Min(0.05f)] private float runStepInterval = 0.28f;
    [Tooltip("Player must move faster than this (units/sec) for footsteps.")]
    [SerializeField, Min(0f)] private float minStepSpeed = 0.1f;

    private Rigidbody2D rb;
    private PlayerController.State lastState;
    private int lastOrbs;
    private float stepTimer;

    private void Awake()
    {
        if (controller == null) controller = GetComponentInParent<PlayerController>();
        if (health == null) health = GetComponentInParent<PlayerHealth>();
        if (orbShield == null) orbShield = GetComponentInParent<PlayerOrbShield>();
        if (controller != null) rb = controller.GetComponent<Rigidbody2D>();
    }

    private void OnEnable()
    {
        if (health != null)
        {
            health.OnHurt += HandleHurt;
            health.OnDied += HandleDied;
        }
    }

    private void OnDisable()
    {
        if (health != null)
        {
            health.OnHurt -= HandleHurt;
            health.OnDied -= HandleDied;
        }
    }

    private void Start()
    {
        if (controller != null) lastState = controller.CurrentState;
        if (orbShield != null) lastOrbs = orbShield.CurrentShield;
    }

    private void HandleHurt() => AudioManager.Play(Sfx.PlayerHurt, transform.position);
    private void HandleDied() => AudioManager.Play(Sfx.PlayerDeath, transform.position);

    private void Update()
    {
        WatchState();
        WatchShields();
        Footsteps();
    }

    private void WatchState()
    {
        if (controller == null) return;
        var state = controller.CurrentState;
        if (state == lastState) return;

        if (state == PlayerController.State.Jumping) AudioManager.Play(Sfx.PlayerJump, transform.position);
        else if (state == PlayerController.State.Dodging) AudioManager.Play(Sfx.PlayerDodge, transform.position);

        lastState = state;
    }

    private void WatchShields()
    {
        // Orb shield: going up = orb picked up, going down = orb used to block.
        if (orbShield != null)
        {
            int orbs = orbShield.CurrentShield;
            if (orbs > lastOrbs) AudioManager.Play(Sfx.OrbPickup, transform.position);
            else if (orbs < lastOrbs) AudioManager.Play(Sfx.ShieldBlock, transform.position);
            lastOrbs = orbs;
        }
    }

    private void Footsteps()
    {
        if (controller == null || rb == null || controller.CurrentState != PlayerController.State.Normal)
        {
            stepTimer = 0f;
            return;
        }

        if (rb.linearVelocity.magnitude < minStepSpeed)
        {
            stepTimer = 0f;
            return;
        }

        stepTimer -= Time.deltaTime;
        if (stepTimer > 0f) return;

        bool running = controller.IsRunning;
        AudioManager.Play(running ? Sfx.FootstepRun : Sfx.FootstepWalk, transform.position);
        stepTimer = running ? runStepInterval : walkStepInterval;
    }
}
