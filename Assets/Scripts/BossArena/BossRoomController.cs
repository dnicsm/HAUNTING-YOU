using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class BossRoomController : MonoBehaviour
{
    [Header("Unlock condition")]
    [SerializeField] private DoorUnlock[] doors;

    [Header("Lock-in")]
    [SerializeField] private Collider2D[] exitBlockers;

    [Header("Boss")]
    [SerializeField] private GhostAIController roamingGhost;
    [SerializeField] private BossFightGhost bossGhost;
    [SerializeField] private Transform bossCentre;
    [SerializeField] private Transform playerStartPoint;

    [Header("Lamps")]
    [SerializeField] private BossLamp[] lamps;

    [Header("Atmosphere")]
    [SerializeField] private BossVignette vignette;

    [Header("Objective")]
    [SerializeField] private BossObjectiveUI objectiveUI;
    [SerializeField] private float ghostHeightAboveCentre = 3f;

    [Header("Win")]
    [SerializeField] private BossWinSequence winSequence;

    [Header("Sanity during the fight")]
    [SerializeField] private float drainPerUnlitLamp = 0.6f;
    [SerializeField] private float gustDrainMultiplier = 4f;
    [SerializeField] private float gustDrainSeconds = 3f;

    [Header("Debug")]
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

        Vector3 hallCentre = bossCentre != null ? bossCentre.position : transform.position;
        TeleportPlayer(playerStartPoint != null ? playerStartPoint.position : hallCentre);

        if (roamingGhost != null) roamingGhost.enabled = false;

        if (bossGhost != null)
        {
            bossGhost.enabled = true;
            bossGhost.BeginFight(this, hallCentre + Vector3.up * ghostHeightAboveCentre);
        }

        if (objectiveUI != null)
        {
            objectiveUI.Show();
            objectiveUI.SetCount(0, LampCount);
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

        if (objectiveUI != null) objectiveUI.SetCount(LitLamps, LampCount);

        if (gotBrighter)
            AudioManager.Play(Sfx.BossHit, bossGhost != null ? bossGhost.transform.position : transform.position);

        if (LitLamps >= LampCount)
            CompleteFight();
    }

    public void OnGust()
    {
        gustTimer = gustDrainSeconds;
        if (vignette != null) vignette.Pulse();
    }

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
        if (objectiveUI != null) objectiveUI.Hide();

        SetBlockers(false);
        AudioManager.RestoreDefaults();
        Debug.Log("[Boss] Defeated. Exits open.");

        if (winSequence != null)
            winSequence.Play(bossGhost, lamps);
    }

    private void TeleportPlayer(Vector3 position)
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;

        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.position = position;
            rb.linearVelocity = Vector2.zero;
        }
        player.transform.position = new Vector3(position.x, position.y, player.transform.position.z);

        Camera cam = Camera.main;
        if (cam != null)
            cam.transform.position = new Vector3(position.x, position.y, cam.transform.position.z);
    }

    private void SetBlockers(bool on)
    {
        if (exitBlockers == null) return;
        foreach (Collider2D blocker in exitBlockers)
            if (blocker != null) blocker.enabled = on;
    }
}
