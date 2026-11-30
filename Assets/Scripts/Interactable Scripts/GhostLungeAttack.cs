using System.Collections;
using UnityEngine;

public class GhostLungeAttack : MonoBehaviour
{
    [Header("Range")]
    public float maxLungeRange = 10f;
    [Range(0f, 0.25f)] public float onScreenInset = 0.08f;

    [Header("Timing")]
    public float windupTime = 0.6f;
    public float lungeSpeed = 14f;
    public float overshoot = 1f;
    public float recoverTime = 0.5f;

    [Header("Damage")]
    public float damage = 20f;
    public float hitRadius = 0.6f;

    [Header("Warning Flash")]
    public SpriteRenderer ghostSprite;
    public Color warningColor = new Color(1f, 0.2f, 0.2f, 0.9f);
    public float flashSpeed = 12f;

    public bool IsLunging { get; private set; }

    private Coroutine lungeRoutine;

    void Awake()
    {
        if (ghostSprite == null) ghostSprite = GetComponentInChildren<SpriteRenderer>();
    }

    public bool CanLunge(Transform player)
    {
        if (IsLunging || player == null) return false;
        if (!GhostAIController.IsOnScreen(transform.position, onScreenInset)) return false;
        return Vector2.Distance(transform.position, player.position) <= maxLungeRange;
    }

    public void StartLunge(Transform player, IPlayerTarget target)
    {
        if (!CanLunge(player)) return;
        lungeRoutine = StartCoroutine(LungeRoutine(player, target));
    }

    IEnumerator LungeRoutine(Transform player, IPlayerTarget target)
    {
        IsLunging = true;
        AudioManager.Play(Sfx.GhostLungeWindup, transform.position);
        Color originalColor = ghostSprite != null ? ghostSprite.color : Color.white;

        float t = 0f;
        while (t < windupTime)
        {
            if (!GhostAIController.IsOnScreen(transform.position, onScreenInset))
            {
                Debug.Log("[Ghost] Lunge cancelled: ghost went off screen.");
                if (ghostSprite != null) ghostSprite.color = originalColor;
                IsLunging = false;
                lungeRoutine = null;
                yield break;
            }

            t += Time.deltaTime;
            if (ghostSprite != null)
                ghostSprite.color = Color.Lerp(originalColor, warningColor, Mathf.PingPong(t * flashSpeed, 1f));
            yield return null;
        }
        if (ghostSprite != null) ghostSprite.color = warningColor;

        Vector2 start = transform.position;
        Vector2 locked = player != null ? (Vector2)player.position : start;
        Vector2 dir = (locked - start).normalized;
        Vector2 end = locked + dir * overshoot;

        bool resolved = false;
        while ((Vector2)transform.position != end)
        {
            transform.position = Vector2.MoveTowards(transform.position, end, lungeSpeed * Time.deltaTime);

            if (!resolved && player != null &&
                Vector2.Distance(transform.position, player.position) <= hitRadius)
            {
                resolved = true;
                if (target != null && !target.IsInvulnerable)
                {
                    target.TakeDamage(damage);
                    AudioManager.Play(Sfx.GhostLungeHit, transform.position);
                    Debug.Log("[Ghost] Lunge hit the player.");
                }
                else
                {
                    Debug.Log("[Ghost] Lunge dodged.");
                    AudioManager.Play(Sfx.GhostLungeDodged, transform.position);
                }
            }

            yield return null;
        }

        if (!resolved) Debug.Log("[Ghost] Lunge missed.");

        if (ghostSprite != null) ghostSprite.color = originalColor;
        yield return new WaitForSeconds(recoverTime);

        IsLunging = false;
        lungeRoutine = null;
    }

    void OnDisable()
    {
        if (lungeRoutine != null) StopCoroutine(lungeRoutine);
        lungeRoutine = null;
        IsLunging = false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, maxLungeRange);
    }
}
