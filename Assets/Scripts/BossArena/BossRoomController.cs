using System.Collections;
using UnityEngine;

// Turns the hall into the boss room.
//
// The hall is a normal room until every door in the house has been unlocked.
// After that, the next time the player walks into the hall the fight starts:
// every exit is blocked, the roaming ghost becomes the boss, and the player
// has to light all the lamps to win. Put this on a trigger that covers the hall floor.
[RequireComponent(typeof(Collider2D))]
public class BossRoomController : MonoBehaviour
{
    [Header("Unlock condition")]
    [Tooltip("Every door in the house. The fight is armed once all of them are unlocked.")]
    [SerializeField] private DoorUnlock[] doors;

    [Header("Lock-in")]
    [Tooltip("Invisible walls across every exit of the hall. Off until the fight starts.")]
    [SerializeField] private Collider2D[] exitBlockers;

    [Header("Boss")]
    [SerializeField] private GhostAIController roamingGhost;
    [SerializeField] private BossFightGhost bossGhost;
    [SerializeField] private Transform bossCentre;

    [Header("Lamps")]
    [SerializeField] private BossLamp[] lamps;

    [Header("Atmosphere")]
    [SerializeField] private BossVignette vignette;

    [Header("Win")]
    [SerializeField] private BossWinSequence winSequence;

    [Header("Sanity during the fight")]
    [Tooltip("Sanity drain per second while the hall is dark (fewer lamps lit = darker).")]
    [SerializeField] private float drainPerUnlitLamp = 0.6f;
    [Tooltip("Extra drain multiplier for a few seconds after an Extinguishing Gust.")]
    [SerializeField] private float gustDrainMultiplier = 4f;
    [SerializeField] private float gustDrainSeconds = 3f;

    [Header("Debug")]
    [Tooltip("Editor testing only: treat every door as unlocked.")]
    [SerializeField] private bool debugAllDoorsOpen = false;

    public bool FightStarted { get; private set; }
    public bool FightCompleted { get; private set; }
    public int LitLamps { get; private set; }
    public int LampCount => lamps != null ? lamps.Length : 0;

    private Collider2D playerCollider;
    private SanitySystem sanity;
    private float originalDarknessRate;
    private bool originalInDarkness;
    private float gustTimer;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        SetBlockers(false);

        if (bossGhost != null) bossGhost.enabled = false;

        foreach (BossLamp lamp in lamps)
        {
            if (lamp == null) continue;
            lamp.ResetLamp();
            lamp.SetInteractable(false);
            lamp.SetVisible(false);
            lamp.OnChanged += HandleLampChanged;
        }
    }

    private void Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            PlayerController controller = player.GetComponent<PlayerController>();
            playerCollider = controller != null
                ? controller.GetComponent<Collider2D>()
                : player.GetComponent<Collider2D>();
            sanity = player.GetComponent<SanitySystem>();
        }
    }

    private void Update()
    {
        if (!FightStarted || FightCompleted || sanity == null)
            return;

        // The hall gets darker (and drains sanity faster) the fewer lamps are lit,
        // and much faster for a moment after a Gust.
        if (gustTimer > 0f) gustTimer -= Time.deltaTime;

        int unlit = LampCount - LitLamps;
        float rate = drainPerUnlitLamp * unlit;
        if (gustTimer > 0f) rate *= gustDrainMultiplier;

        sanity.isInDarkness = rate > 0f;
        sanity.darknessDrainRate = rate;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (FightStarted || FightCompleted)
            return;

        if (playerCollider != null ? other != playerCollider : !other.CompareTag("Player"))
            return;

        // Only an entry that happens after the last door was opened starts the fight,
        // so the player who opens the last door while standing in the hall
        // has to step out and come back in.
        if (AllDoorsOpen())
            StartFight();
    }

    public bool AllDoorsOpen()
    {
        if (debugAllDoorsOpen) return true;
        if (doors == null || doors.Length == 0) return false;

        foreach (DoorUnlock door in doors)
        {
            if (door == null) continue;

            // DoorUnlock switches its own collider off once it is unlocked.
            Collider2D doorCollider = door.GetComponent<Collider2D>();
            if (doorCollider != null && doorCollider.enabled)
                return false;
        }

        return true;
    }

    private void StartFight()
    {
        FightStarted = true;
        LitLamps = 0;

        SetBlockers(true);

        foreach (BossLamp lamp in lamps)
        {
            if (lamp == null) continue;
            lamp.SetVisible(true);
            lamp.ResetLamp();
            lamp.SetInteractable(true);
        }

        if (sanity != null)
        {
            originalDarknessRate = sanity.darknessDrainRate;
            originalInDarkness = sanity.isInDarkness;
        }

        if (roamingGhost != null) roamingGhost.enabled = false;

        if (bossGhost != null)
        {
            bossGhost.enabled = true;
            bossGhost.BeginFight(this, bossCentre != null ? bossCentre.position : transform.position);
        }

        if (vignette != null) vignette.FadeIn();

        AudioManager.Play(Sfx.BossFightStart, transform.position);
        AudioManager.PlayBossMusic();
        Debug.Log("[Boss] Fight started.");
    }

    private void HandleLampChanged(BossLamp lamp)
    {
        if (!FightStarted || FightCompleted) return;

        int lit = 0;
        foreach (BossLamp l in lamps)
            if (l != null && l.IsLit) lit++;

        bool gotBrighter = lit > LitLamps;
        LitLamps = lit;

        if (gotBrighter)
            AudioManager.Play(Sfx.BossHit, bossGhost != null ? bossGhost.transform.position : transform.position);

        if (LitLamps >= LampCount)
            CompleteFight();
    }

    // Called by the boss when an Extinguishing Gust lands.
    public void OnGust()
    {
        gustTimer = gustDrainSeconds;
        if (vignette != null) vignette.Pulse();
    }

    // Blows out up to `count` random lit lamps. Returns the lamps it blew out.
    public System.Collections.Generic.List<BossLamp> ExtinguishRandomLamps(int count)
    {
        var lit = new System.Collections.Generic.List<BossLamp>();
        foreach (BossLamp l in lamps) if (l != null && l.IsLit) lit.Add(l);

        var blown = new System.Collections.Generic.List<BossLamp>();
        while (blown.Count < count && lit.Count > 0)
        {
            int i = Random.Range(0, lit.Count);
            blown.Add(lit[i]);
            lit.RemoveAt(i);
        }

        foreach (BossLamp l in blown) l.Extinguish();
        return blown;
    }

    private void CompleteFight()
    {
        FightCompleted = true;

        foreach (BossLamp lamp in lamps)
            if (lamp != null) lamp.SetInteractable(false);

        if (bossGhost != null) bossGhost.StopAttacks();

        if (sanity != null)
        {
            sanity.darknessDrainRate = originalDarknessRate;
            sanity.isInDarkness = originalInDarkness;
        }

        if (vignette != null) vignette.FadeOut();

        SetBlockers(false);
        AudioManager.RestoreDefaults();
        Debug.Log("[Boss] Defeated. Exits open.");

        if (winSequence != null)
            winSequence.Play(bossGhost, lamps);
    }

    private void SetBlockers(bool on)
    {
        if (exitBlockers == null) return;
        foreach (Collider2D blocker in exitBlockers)
            if (blocker != null) blocker.enabled = on;
    }
}
