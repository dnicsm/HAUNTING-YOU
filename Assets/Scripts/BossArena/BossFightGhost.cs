using System.Collections;
using UnityEngine;

// The roaming ghost's boss behaviour. Disabled until BossRoomController starts the fight.
// It floats around the middle of the hall and cycles through three attacks:
//   Furniture Barrage      - throws a spread of furniture at the player
//   Gale Force Pull        - drags the player toward it for a moment
//   Extinguishing Gust     - blows out one lit lamp and makes sanity drain fast
// Every lamp the player lights makes it attack faster.
public class BossFightGhost : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SpriteRenderer ghostSprite;
    [SerializeField] private GhostLungeAttack lungeAttack;

    [Header("Movement")]
    [SerializeField] private float flyInSpeed = 6f;
    [SerializeField] private float driftRadius = 3f;
    [SerializeField] private float driftSpeed = 0.6f;

    [Header("Pacing")]
    [Tooltip("Pause between attacks at the start of the fight.")]
    [SerializeField] private float baseRestTime = 2.2f;
    [Tooltip("Each lit lamp shortens pauses and windups by this fraction.")]
    [SerializeField, Range(0f, 0.2f)] private float speedUpPerLamp = 0.1f;
    [SerializeField] private float windupTime = 0.8f;
    [SerializeField] private Color windupColor = new Color(1f, 0.25f, 0.25f, 0.9f);
    [SerializeField] private float flashSpeed = 12f;

    [Header("Furniture Barrage")]
    [SerializeField] private GhostProjectile furniturePrefab;
    [SerializeField] private int baseVolleyCount = 3;
    [SerializeField] private float spreadAngle = 35f;
    [SerializeField] private float projectileSpeed = 7f;
    [SerializeField] private int projectileDamage = 12;
    [SerializeField] private int volleys = 2;
    [SerializeField] private float timeBetweenVolleys = 0.5f;

    [Header("Gale Force Pull")]
    [SerializeField] private float pullDuration = 2f;
    [Tooltip("How hard the player is pulled. Walking speed is 4, so the player can still fight it.")]
    [SerializeField] private float pullSpeed = 2.8f;
    [SerializeField] private float pullContactRadius = 1f;
    [SerializeField] private float pullContactDamage = 15f;

    [Header("Extinguishing Gust")]
    [SerializeField] private float gustWindupTime = 1.2f;
    [Tooltip("How many lit lamps one Gust blows out.")]
    [SerializeField, Min(1)] private int lampsPerGust = 2;

    [Header("Getting faster over time")]
    [Tooltip("Every this many seconds of fight, pauses between attacks get shorter...")]
    [SerializeField] private float speedUpInterval = 10f;
    [Tooltip("...by this fraction.")]
    [SerializeField, Range(0f, 0.2f)] private float speedUpPerInterval = 0.03f;
    [Tooltip("Pauses between attacks never get shorter than this.")]
    [SerializeField] private float minRestTime = 0.6f;

    [Header("Wind visuals")]
    [SerializeField] private ParticleSystem vortexFx;
    [SerializeField] private ParticleSystem gustFx;
    [SerializeField] private ParticleSystem lampSmokePrefab;

    private BossRoomController room;
    private Transform player;
    private PlayerController playerController;
    private PlayerHealth playerHealth;
    private Vector3 centre;
    private Color baseColor = Color.white;
    private Coroutine fightRoutine;
    private bool attacking;
    private bool pulling;
    private float driftTime;
    private float fightTime;

    private void Awake()
    {
        if (ghostSprite == null) ghostSprite = GetComponentInChildren<SpriteRenderer>();
        if (lungeAttack == null) lungeAttack = GetComponent<GhostLungeAttack>();
        if (ghostSprite != null) baseColor = ghostSprite.color;
    }

    public void BeginFight(BossRoomController controller, Vector3 hallCentre)
    {
        room = controller;
        centre = hallCentre;

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            player = p.transform;
            playerController = p.GetComponent<PlayerController>();
            playerHealth = p.GetComponent<PlayerHealth>();
        }

        if (fightRoutine != null) StopCoroutine(fightRoutine);
        fightRoutine = StartCoroutine(FightLoop());
    }

    // Stops every attack and freezes the ghost in place (start of the win cutscene).
    public void StopAttacks()
    {
        StopAllCoroutines();
        fightRoutine = null;
        pulling = false;
        attacking = true;
        if (ghostSprite != null) ghostSprite.color = baseColor;
        if (vortexFx != null) vortexFx.Stop(true, ParticleSystemStopBehavior.StopEmitting);

        foreach (GhostProjectile p in FindObjectsByType<GhostProjectile>(FindObjectsSortMode.None))
            Destroy(p.gameObject);
    }

    // The ghost shrinks away in the light, then disappears.
    public IEnumerator ShrinkInLight(float seconds)
    {
        AudioManager.Play(Sfx.BossDeath, transform.position);
        AudioManager.Play(Sfx.BossShrink, transform.position);

        Vector3 startScale = transform.localScale;
        float t = 0f;
        while (t < seconds)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / seconds);

            // Shudder while shrinking.
            float shake = (1f - k) * 0.08f;
            transform.localScale = startScale * Mathf.Lerp(1f, 0f, k * k) + new Vector3(Random.Range(-shake, shake), Random.Range(-shake, shake), 0f);

            if (ghostSprite != null)
            {
                Color c = Color.Lerp(baseColor, Color.white, k);
                c.a = Mathf.Lerp(baseColor.a, 0f, k * k);
                ghostSprite.color = c;
            }
            yield return null;
        }

        gameObject.SetActive(false);
    }

    private float Pace => 1f / (1f + speedUpPerLamp * (room != null ? room.LitLamps : 0));

    // Shrinks over the length of the fight.
    private float TimeFactor => Mathf.Pow(1f - speedUpPerInterval, fightTime / Mathf.Max(1f, speedUpInterval));

    private IEnumerator FightLoop()
    {
        // Let a lunge that was already running finish first.
        while (lungeAttack != null && lungeAttack.IsLunging)
            yield return null;
        if (lungeAttack != null) lungeAttack.enabled = false;

        // Fly to the middle of the hall.
        while (Vector2.Distance(transform.position, centre) > 0.1f)
        {
            transform.position = Vector2.MoveTowards(transform.position, centre, flyInSpeed * Time.deltaTime);
            yield return null;
        }

        yield return new WaitForSeconds(1f);

        while (true)
        {
            yield return FurnitureBarrage();
            yield return Rest();
            yield return GaleForcePull();
            yield return Rest();
            yield return ExtinguishingGust();
            yield return Rest();
        }
    }

    private void Update()
    {
        if (room == null) return;
        fightTime += Time.deltaTime;
        if (attacking) return;

        // Gentle drift around the middle of the hall between attacks.
        driftTime += Time.deltaTime * driftSpeed;
        Vector3 target = centre + new Vector3(Mathf.Sin(driftTime) * driftRadius, Mathf.Sin(driftTime * 2f) * driftRadius * 0.4f, 0f);
        transform.position = Vector2.MoveTowards(transform.position, target, flyInSpeed * 0.5f * Time.deltaTime);
    }

    private void FixedUpdate()
    {
        if (!pulling || player == null || playerController == null) return;

        Vector2 toGhost = (Vector2)(transform.position - player.position);
        if (toGhost.sqrMagnitude < 0.01f) return;

        // PlayerController decays external velocity at about 8 per second,
        // so feeding it this much each step settles at roughly pullSpeed.
        playerController.ApplyExternalVelocity(toGhost.normalized * pullSpeed * 8f * Time.fixedDeltaTime);
    }

    private IEnumerator Rest()
    {
        yield return new WaitForSeconds(Mathf.Max(minRestTime, baseRestTime * Pace * TimeFactor));
    }

    private IEnumerator Windup(float seconds)
    {
        attacking = true;
        float t = 0f;
        while (t < seconds)
        {
            t += Time.deltaTime;
            if (ghostSprite != null)
                ghostSprite.color = Color.Lerp(baseColor, windupColor, (Mathf.Sin(t * flashSpeed) + 1f) * 0.5f);
            yield return null;
        }
        if (ghostSprite != null) ghostSprite.color = baseColor;
    }

    // ATTACK 1: FURNITURE BARRAGE
    private IEnumerator FurnitureBarrage()
    {
        yield return Windup(windupTime * Pace);

        int count = baseVolleyCount + (room != null ? room.LitLamps / 2 : 0);

        for (int v = 0; v < volleys; v++)
        {
            if (player != null && furniturePrefab != null)
            {
                Vector2 aim = (player.position - transform.position).normalized;
                AudioManager.Play(Sfx.GhostThrow, transform.position);

                for (int i = 0; i < count; i++)
                {
                    float angle = count == 1 ? 0f : Mathf.Lerp(-spreadAngle, spreadAngle, i / (float)(count - 1));
                    Vector2 dir = Quaternion.Euler(0f, 0f, angle) * aim;

                    GhostProjectile projectile = Instantiate(furniturePrefab, transform.position, Quaternion.identity);
                    projectile.Initialize(dir, projectileSpeed, projectileDamage);
                }
            }

            yield return new WaitForSeconds(timeBetweenVolleys * Pace);
        }

        attacking = false;
    }

    // ATTACK 2: GALE FORCE PULL
    private IEnumerator GaleForcePull()
    {
        yield return Windup(windupTime * Pace);

        AudioManager.Play(Sfx.GalePull, transform.position);
        if (vortexFx != null) vortexFx.Play();
        AudioManager.Play(Sfx.WindVortex, transform.position);
        pulling = true;
        bool hit = false;
        float t = 0f;

        while (t < pullDuration)
        {
            t += Time.deltaTime;

            if (!hit && player != null && playerHealth != null &&
                Vector2.Distance(transform.position, player.position) <= pullContactRadius &&
                (playerController == null || !playerController.IsInvulnerable))
            {
                playerHealth.TakeDamage(pullContactDamage);
                hit = true;
            }

            yield return null;
        }

        pulling = false;
        if (vortexFx != null) vortexFx.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        attacking = false;
    }

    // ATTACK 3: EXTINGUISHING GUST
    private IEnumerator ExtinguishingGust()
    {
        yield return Windup(gustWindupTime * Pace);

        AudioManager.Play(Sfx.GustBlow, transform.position);
        if (gustFx != null) gustFx.Play();

        if (room != null)
        {
            foreach (BossLamp lamp in room.ExtinguishRandomLamps(lampsPerGust))
            {
                if (lampSmokePrefab == null) continue;
                AudioManager.Play(Sfx.LampSmoke, lamp.transform.position);
                ParticleSystem smoke = Instantiate(lampSmokePrefab, lamp.transform.position, Quaternion.identity);
                smoke.Play();
                Destroy(smoke.gameObject, 3f);
            }
            room.OnGust();
        }

        attacking = false;
    }
}
