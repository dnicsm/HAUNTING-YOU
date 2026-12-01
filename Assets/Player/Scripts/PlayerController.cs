using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(PlayerHealth))]
[RequireComponent(typeof(Collider2D))]
public class PlayerController : MonoBehaviour
{
    public enum State { Normal, Jumping, Dodging, Dead }

    [Header("Movement")]
    [SerializeField] private float walkSpeed = 4f;
    [SerializeField] private float runSpeed = 7.5f;
    [SerializeField] private float runStaminaCost = 1f;

    [Header("Jump")]
    [SerializeField] private float jumpDuration = 0.7f;
    [SerializeField] private float jumpStaminaCost = 10f;

    [Header("Dodge")]
    [SerializeField] private float dodgeSpeed = 12f;
    [SerializeField] private float dodgeCooldown = 0.8f;
    [SerializeField] private float dodgeDuration = 0.3f;
    [SerializeField] private float dodgeStaminaCost = 25f;

    [Header("External Forces")]
    [SerializeField] private float externalVelocityDecay = 8f;

    [Header("Stamina")]
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float staminaRegenRate = 15f;
    [SerializeField] private float staminaRegenDelay = 1.2f;

    [Header("Sticky Mud")]
    [SerializeField] private float mudWalkSpeed = 1f;
    [SerializeField] private float mudRunSpeed = 1.5f;

    private bool isInStickyMud = false;
    public float MaxStamina => maxStamina;

    [field: SerializeField] public float CurrentStamina { get; private set; }

    [Header("References")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private Collider2D playerCollider;
    [SerializeField] private Animator animator;
    [SerializeField] private Transform playerVisual;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private string deathStatePath = "Base Layer.Death";
    [SerializeField] private PlayerLives playerLives;

    [Header("Camera Follow")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float cameraSmoothSpeed = 5f;
    [SerializeField] private Vector3 cameraOffset = new Vector3(0f, 0f, -10f);

    [Header("State (Read-Only Debug)")]
    [field: SerializeField] public State CurrentState { get; private set; } = State.Normal;

    public bool IsRunning { get; private set; }
    public bool IsBusy => CurrentState != State.Normal;
    public PlayerHealth Health => playerHealth;

    public bool IsInvulnerable => CurrentState == State.Dodging || CurrentState == State.Dead;
    public bool IsAirborne => CurrentState == State.Jumping;

    public float SlipMultiplier { get; set; } = 1f;
    public bool ControlsInverted { get; set; }

    private Vector2 moveInput;
    private Vector2 facingDirection = Vector2.down;
    private Vector2 dodgeDirection;

    private float activeMoveSpeed;
    private float staminaRegenTimer;
    private float lastDodgeTime = -10f;
    private float dodgeTimer;
    private float jumpTimer;
    private Vector3 originalVisualPosition;
    private Vector2 externalVelocity;
    public DeathScreen deathScreen;

    private static readonly int MoveXHash = Animator.StringToHash("MoveX");
    private static readonly int MoveYHash = Animator.StringToHash("MoveY");
    private static readonly int LastMoveXHash = Animator.StringToHash("LastMoveX");
    private static readonly int LastMoveYHash = Animator.StringToHash("LastMoveY");
    private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
    private static readonly int IsRunningHash = Animator.StringToHash("IsRunning");
    private static readonly int IsJumpingHash = Animator.StringToHash("IsJumping");
    private static readonly int IsDodgingHash = Animator.StringToHash("IsDodging");
    private static readonly int DodgeXHash = Animator.StringToHash("DodgeX");
    private static readonly int DodgeYHash = Animator.StringToHash("DodgeY");
    private static readonly int IsDeadHash = Animator.StringToHash("IsDead");

    private void LateUpdate()
    {
        if (cameraTransform == null)
            return;

        Vector3 targetPosition = transform.position + cameraOffset;

        cameraTransform.position = Vector3.Lerp(
            cameraTransform.position,
            targetPosition,
            cameraSmoothSpeed * Time.deltaTime
        );
    }

    private void OnValidate()
    {
        walkSpeed = Mathf.Max(0f, walkSpeed);
        runSpeed = Mathf.Max(0f, runSpeed);
        runStaminaCost = Mathf.Max(0f, runStaminaCost);
        jumpDuration = Mathf.Max(0.01f, jumpDuration);
        jumpStaminaCost = Mathf.Max(0f, jumpStaminaCost);
        dodgeSpeed = Mathf.Max(0f, dodgeSpeed);
        dodgeCooldown = Mathf.Max(0f, dodgeCooldown);
        dodgeDuration = Mathf.Max(0.01f, dodgeDuration);
        dodgeStaminaCost = Mathf.Max(0f, dodgeStaminaCost);
        maxStamina = Mathf.Max(0f, maxStamina);
        staminaRegenRate = Mathf.Max(0f, staminaRegenRate);
        staminaRegenDelay = Mathf.Max(0f, staminaRegenDelay);
    }

    private void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (playerHealth == null)
            playerHealth = GetComponent<PlayerHealth>();

        if (playerCollider == null)
            playerCollider = GetComponent<Collider2D>();

        if (playerVisual != null)
        {
            originalVisualPosition = playerVisual.localPosition;

            if (animator == null)
                animator = playerVisual.GetComponent<Animator>();
        }

        if (playerLives == null)
        playerLives = GetComponent<PlayerLives>();

        CurrentStamina = maxStamina;
        activeMoveSpeed = walkSpeed;

        playerCollider.enabled = true;
        playerCollider.isTrigger = false;

        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    private void OnEnable()
    {
        if (playerHealth != null)
        {
            playerHealth.OnDied += HandleDied;
            playerHealth.OnRevived += HandleRevived;
        }
    }

    private void OnDisable()
    {
        if (playerHealth != null)
        {
            playerHealth.OnDied -= HandleDied;
            playerHealth.OnRevived -= HandleRevived;
        }
    }

    private void Update()
    {
        if (CurrentState == State.Dead)
            return;

        HandleInput();
        UpdateJumpState();
        UpdateDodgeState();
        UpdateStamina();
        UpdateAnimations();
    }

    public void SetStickyMud(bool inMud)
    {
        isInStickyMud = inMud;

        if (inMud)
        {
            activeMoveSpeed = mudWalkSpeed;
        }
        else
        {
            activeMoveSpeed = IsRunning ? runSpeed : walkSpeed;
        }
    }

    private void FixedUpdate()
    {
        Vector2 velocity;
        switch (CurrentState)
        {
            case State.Dodging:
                velocity = dodgeDirection * dodgeSpeed;
                break;

            case State.Normal:
            case State.Jumping:
                velocity = moveInput * activeMoveSpeed * SlipMultiplier;
                break;

            default:
                velocity = Vector2.zero;
                break;
        }

        if (CurrentState != State.Dead && CurrentState != State.Dodging)
            velocity += externalVelocity;

        externalVelocity = Vector2.Lerp(
            externalVelocity, Vector2.zero, externalVelocityDecay * Time.fixedDeltaTime);

        rb.linearVelocity = velocity;
    }

    public void ApplyExternalVelocity(Vector2 velocity)
    {
        externalVelocity += velocity;
    }

    private void HandleInput()
    {
        if (CurrentState == State.Dodging)
        {
            moveInput = Vector2.zero;
            IsRunning = false;
            return;
        }

        float rawX = Input.GetAxisRaw("Horizontal");
        float rawY = Input.GetAxisRaw("Vertical");

        if (ControlsInverted)
        {
            rawX = -rawX;
            rawY = -rawY;
        }

        if (rawX != 0f)
            moveInput = new Vector2(Mathf.Sign(rawX), 0f);
        else if (rawY != 0f)
            moveInput = new Vector2(0f, Mathf.Sign(rawY));
        else
            moveInput = Vector2.zero;

        if (moveInput != Vector2.zero)
            facingDirection = moveInput;

        bool holdingRunKey =
            Input.GetKey(KeyCode.LeftShift) ||
            Input.GetKey(KeyCode.RightShift);

        if (holdingRunKey && moveInput != Vector2.zero && CurrentStamina > 0f)
        {
            IsRunning = true;
            activeMoveSpeed = runSpeed;

            CurrentStamina = Mathf.Max(
                0f,
                CurrentStamina - runStaminaCost * Time.deltaTime
            );

            staminaRegenTimer = staminaRegenDelay;
        }
        else
        {
            IsRunning = false;
            activeMoveSpeed = walkSpeed;
        }

        if (isInStickyMud)
        {
            activeMoveSpeed = IsRunning ? mudRunSpeed : mudWalkSpeed;
        }

        if (CurrentState == State.Normal)
        {
            if (Input.GetKeyDown(KeyCode.Space))
                StartJump();
            else if (Input.GetKeyDown(KeyCode.P))
                StartDodge();
        }
    }

    private void HandleDied()
    {
        if (CurrentState == State.Dead)
            return;

        // Stop movement immediately.
        CurrentState = State.Dead;

        moveInput = Vector2.zero;
        externalVelocity = Vector2.zero;
        IsRunning = false;
        activeMoveSpeed = 0f;

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        ClearActionAnimationFlags();

        // Wait one frame so PlayerLives can deduct the lost life.
        StartCoroutine(CheckFinalDeath());
    }

    private System.Collections.IEnumerator CheckFinalDeath()
    {
        yield return null;

        // If lives remain, PlayerLives will handle revival.
        if (playerLives != null && !playerLives.HasNoLivesLeft)
        {
            Debug.Log("Player lost a life. Waiting for revival.");
            yield break;
        }

        // Final death.
        Debug.Log("No lives remaining. Playing final death animation.");

        if (animator == null)
        {
            Debug.LogError("Death Animator reference is missing!");
            yield break;
        }

        animator.enabled = true;
        animator.speed = 1f;
        animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        int deathHash = Animator.StringToHash(deathStatePath);

        if (!animator.HasState(0, deathHash))
        {
            Debug.LogError("Death state not found: " + deathStatePath);
            yield break;
        }

        animator.Play(deathHash, 0, 0f);
        animator.Update(0f);

        Debug.Log("Final death animation started!");
    }

    public void AnimationEvent_DeathFinished()
    {
        Debug.Log("Death animation finished!");

        if (deathScreen != null)
        {
            deathScreen.Show();
        }
        else
        {
            Debug.LogWarning("DeathScreen reference is missing!");
        }
    }
    private void HandleRevived()
    {
        CurrentState = State.Normal;

        moveInput = Vector2.zero;
        externalVelocity = Vector2.zero;

        IsRunning = false;
        activeMoveSpeed = isInStickyMud ? mudWalkSpeed : walkSpeed;

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        if (playerCollider != null)
            playerCollider.enabled = true;

        if (animator != null)
        {
            animator.SetBool(IsDeadHash, false);
            animator.Rebind();
            animator.Update(0f);
        }

        Debug.Log("Player revived. Movement enabled.");
    }

    private void UpdateStamina()
    {
        if (staminaRegenTimer > 0f)
        {
            staminaRegenTimer -= Time.deltaTime;
            return;
        }

        if (CurrentStamina < maxStamina &&
            CurrentState != State.Dodging &&
            !IsRunning)
        {
            CurrentStamina = Mathf.Min(
                CurrentStamina + staminaRegenRate * Time.deltaTime,
                maxStamina
            );
        }
    }

    public bool UseStamina(float amount)
    {
        if (amount < 0f || CurrentStamina < amount)
            return false;

        CurrentStamina -= amount;
        staminaRegenTimer = staminaRegenDelay;

        return true;
    }

    public void RestoreStamina(float amount)
    {
        if (amount <= 0f)
            return;

        CurrentStamina = Mathf.Min(CurrentStamina + amount, maxStamina);
    }

    public void StartJump()
    {
        if (IsBusy || !UseStamina(jumpStaminaCost))
            return;

        CurrentState = State.Jumping;
        jumpTimer = 0f;

        SetAnimBool(IsJumpingHash, true);
    }

    private void UpdateJumpState()
    {
        if (CurrentState != State.Jumping)
            return;

        jumpTimer += Time.deltaTime;

        if (jumpTimer >= jumpDuration)
            AnimationEvent_EndJump();
    }

    public void AnimationEvent_EndJump()
    {
        if (CurrentState != State.Jumping)
            return;

        jumpTimer = 0f;
        CurrentState = State.Normal;

        SetAnimBool(IsJumpingHash, false);
    }

    public void StartDodge()
    {
        if (IsBusy || Time.time < lastDodgeTime + dodgeCooldown)
            return;

        if (!UseStamina(dodgeStaminaCost))
            return;

        lastDodgeTime = Time.time;

        dodgeDirection = moveInput != Vector2.zero
            ? moveInput
            : facingDirection;

        CurrentState = State.Dodging;
        dodgeTimer = 0f;
        IsRunning = false;

        if (animator != null)
        {
            animator.SetFloat(DodgeXHash, dodgeDirection.x);
            animator.SetFloat(DodgeYHash, dodgeDirection.y);
            animator.SetBool(IsDodgingHash, true);
        }
    }

    private void UpdateDodgeState()
    {
        if (CurrentState != State.Dodging)
            return;

        dodgeTimer += Time.deltaTime;

        if (dodgeTimer >= dodgeDuration)
            AnimationEvent_EndDodge();
    }

    public void AnimationEvent_EndDodge()
    {
        if (CurrentState != State.Dodging)
            return;

        dodgeTimer = 0f;
        CurrentState = State.Normal;
        rb.linearVelocity = Vector2.zero;

        SetAnimBool(IsDodgingHash, false);
    }

    private void UpdateAnimations()
    {
        if (animator == null)
            return;

        animator.SetFloat(MoveXHash, moveInput.x);
        animator.SetFloat(MoveYHash, moveInput.y);
        animator.SetFloat(LastMoveXHash, facingDirection.x);
        animator.SetFloat(LastMoveYHash, facingDirection.y);
        animator.SetBool(IsMovingHash, moveInput != Vector2.zero);
        animator.SetBool(IsRunningHash, IsRunning);
    }

    private void ClearActionAnimationFlags()
    {
        SetAnimBool(IsJumpingHash, false);
        SetAnimBool(IsDodgingHash, false);
        SetAnimBool(IsRunningHash, false);
        SetAnimBool(IsMovingHash, false);
    }

    private void SetAnimBool(int parameterHash, bool value)
    {
        if (animator != null)
            animator.SetBool(parameterHash, value);
    }
}
