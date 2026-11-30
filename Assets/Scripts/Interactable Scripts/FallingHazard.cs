using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class FallingHazard : Interactable
{
    [Header("Trigger Settings")]
    public bool triggerOnWalkUnder = true;
    public int interactionsRequired = 2;
    public float impactDamage = 35f;
    public float fallGravityScale = 2.5f;

    [Header("Colliders")]
    [Tooltip("Trigger collider (on a child with FallingHazardTriggerZone) for the walk-under check.")]
    [SerializeField] private Collider2D triggerZone;

    public bool IsAvailable => !hasFallen;

    private int currentInteractions = 0;
    private bool hasFallen = false;
    private bool hasDealtDamage = false;
    private Rigidbody2D rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.bodyType = RigidbodyType2D.Kinematic;
    }

    protected override void OnInteract(IPlayerTarget player)
    {
        if (hasFallen) return;
        currentInteractions++;
        if (currentInteractions >= interactionsRequired) DropObject();
    }

    public void NotifyTriggerEntered(Collider2D other)
    {
        if (!triggerOnWalkUnder || hasFallen) return;
        if (other.GetComponentInParent<IPlayerTarget>() != null)
            DropObject();
    }

    public void DropObject()
    {
        if (hasFallen) return;

        hasFallen = true;
        isInteractable = false;
        AudioManager.Play(Sfx.FallingHazardDrop, transform.position);

        if (triggerZone != null) triggerZone.enabled = false;

        transform.SetParent(null);
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = fallGravityScale;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!hasFallen || hasDealtDamage) return;

        IPlayerTarget player = collision.collider.GetComponentInParent<IPlayerTarget>();
        if (player == null) return;

        hasDealtDamage = true;
        player.TakeDamage(impactDamage);
    }
}
