using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Lets the ghost mess with the HUD for a few seconds while it is close:
//   Scramble - elements shake and the bars / numbers show random wrong values
//   Hide     - elements fade out, flicker back briefly, fade out again
//   Glitch   - elements jerk sideways and flash red / cyan
// Everything snaps back to the real values afterwards.
public class GhostUIDisruptor : MonoBehaviour
{
    public enum Effect { Scramble, Hide, Glitch }

    [Header("HUD elements to disrupt")]
    [Tooltip("Every HUD element: health, sanity, stamina, orbs, keys, hearts...")]
    public RectTransform[] targets;
    [Tooltip("Bar fills that show fake values during Scramble.")]
    public Image[] scrambleFills;
    [Tooltip("Number texts that show fake values during Scramble.")]
    public TMP_Text[] scrambleTexts;

    [Header("When it happens")]
    public float range = 8f;
    public float checkInterval = 4f;
    [Range(0f, 1f)] public float chance = 0.2f;
    public float cooldown = 12f;
    public float duration = 3f;

    [Header("Boss fight")]
    public BossRoomController bossRoom;
    [Range(0f, 1f)] public float bossChance = 0.4f;
    public float bossCooldown = 6f;

    [Header("Never during")]
    public TutorialController tutorial;

    [Header("Look")]
    public float shakeStrength = 14f;
    public float glitchOffset = 28f;
    public Color glitchRed = new Color(1f, 0.25f, 0.25f, 1f);
    public Color glitchCyan = new Color(0.3f, 1f, 1f, 1f);

    public bool IsDisrupting { get; private set; }

    private Transform player;
    private float checkTimer;
    private float cooldownTimer;
    private Effect currentEffect;
    private float scrambleTimer;
    private float[] fakeFillValues;

    // Saved state so everything can be put back exactly.
    private class Saved
    {
        public RectTransform rt;
        public Vector2 pos;
        public Vector3 scale;
        public Quaternion rot;
        public CanvasGroup group;
        public float groupAlpha;
        public Graphic[] graphics;
        public Color[] colors;
    }
    private readonly List<Saved> saved = new List<Saved>();
    private readonly List<string> savedTexts = new List<string>();

    private void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        checkTimer = checkInterval;
    }

    private void Update()
    {
        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;
        if (IsDisrupting || !CanDisruptNow()) return;

        checkTimer -= Time.deltaTime;
        if (checkTimer > 0f) return;
        checkTimer = checkInterval;

        bool boss = bossRoom != null && bossRoom.FightStarted && !bossRoom.FightCompleted;
        if (cooldownTimer > 0f) return;
        if (Random.value > (boss ? bossChance : chance)) return;

        TriggerUIDisruption(duration);
        cooldownTimer = boss ? bossCooldown : cooldown;
    }

    private bool CanDisruptNow()
    {
        if (player == null || targets == null || targets.Length == 0) return false;
        if (MainMenuUI.IsMenuOpen || PauseMenuController.IsPaused || Time.timeScale == 0f) return false;
        if (tutorial != null && tutorial.IsRunning) return false;
        return Vector2.Distance(transform.position, player.position) <= range;
    }

    public void TriggerUIDisruption(float seconds = 3f)
    {
        TriggerUIDisruption(seconds, (Effect)Random.Range(0, 3));
    }

    public void TriggerUIDisruption(float seconds, Effect effect)
    {
        if (IsDisrupting) return;
        StartCoroutine(Run(effect, seconds));
    }

    private IEnumerator Run(Effect effect, float seconds)
    {
        IsDisrupting = true;
        currentEffect = effect;
        SaveState();
        AudioManager.Play(Sfx.GhostUIDisruption);

        float t = 0f;
        float step = 0f;
        while (t < seconds)
        {
            t += Time.deltaTime;
            step -= Time.deltaTime;
            float k = t / seconds;

            foreach (Saved s in saved)
            {
                switch (effect)
                {
                    case Effect.Scramble:
                        s.rt.anchoredPosition = s.pos + Random.insideUnitCircle * shakeStrength;
                        break;

                    case Effect.Hide:
                        s.group.alpha = s.groupAlpha * HideAlpha(k);
                        break;

                    case Effect.Glitch:
                        if (step <= 0f)
                        {
                            bool jump = Random.value < 0.6f;
                            s.rt.anchoredPosition = s.pos + (jump ? new Vector2(Random.Range(-glitchOffset, glitchOffset), Random.Range(-4f, 4f)) : Vector2.zero);
                            Color tint = Random.value < 0.5f ? glitchRed : glitchCyan;
                            for (int i = 0; i < s.graphics.Length; i++)
                            {
                                if (s.graphics[i] == null) continue;
                                Color c = jump ? tint : s.colors[i];
                                c.a = s.graphics[i].color.a; // keep the HUD's own fades
                                s.graphics[i].color = c;
                            }
                        }
                        break;

                }
            }

            if (step <= 0f) step = Random.Range(0.06f, 0.12f);
            yield return null;
        }

        RestoreState();
        IsDisrupting = false;
    }

    // Fade out, two quick flickers back, fade back in at the end.
    private static float HideAlpha(float k)
    {
        if (k < 0.15f) return 1f - k / 0.15f;
        if (k > 0.85f) return (k - 0.85f) / 0.15f;
        if ((k > 0.40f && k < 0.44f) || (k > 0.62f && k < 0.65f)) return 0.8f;
        return 0f;
    }

    // Scramble shows fake numbers after the HUD has drawn its real ones this frame.
    private void LateUpdate()
    {
        if (!IsDisrupting || currentEffect != Effect.Scramble) return;

        scrambleTimer -= Time.deltaTime;
        if (scrambleTimer <= 0f)
        {
            scrambleTimer = 0.12f;
            if (fakeFillValues == null || fakeFillValues.Length != scrambleFills.Length)
                fakeFillValues = new float[scrambleFills.Length];
            for (int i = 0; i < fakeFillValues.Length; i++) fakeFillValues[i] = Random.value;

            foreach (TMP_Text text in scrambleTexts)
                if (text != null) text.text = Random.Range(0, 100).ToString();
        }

        for (int i = 0; i < scrambleFills.Length; i++)
            if (scrambleFills[i] != null) scrambleFills[i].fillAmount = fakeFillValues[i];
    }

    private void SaveState()
    {
        saved.Clear();
        foreach (RectTransform rt in targets)
        {
            if (rt == null) continue;

            CanvasGroup group = rt.GetComponent<CanvasGroup>();
            if (group == null) group = rt.gameObject.AddComponent<CanvasGroup>();

            // Skip dark placeholder labels (e.g. a button's unused "Button" text)
            // so tinting doesn't make them suddenly visible.
            var picked = new List<Graphic>();
            foreach (Graphic g in rt.GetComponentsInChildren<Graphic>(true))
            {
                Color gc = g.color;
                if (g is TMP_Text && gc.r + gc.g + gc.b < 0.75f) continue;
                picked.Add(g);
            }
            Graphic[] graphics = picked.ToArray();
            Color[] colors = new Color[graphics.Length];
            for (int i = 0; i < graphics.Length; i++) colors[i] = graphics[i].color;

            saved.Add(new Saved
            {
                rt = rt,
                pos = rt.anchoredPosition,
                scale = rt.localScale,
                rot = rt.localRotation,
                group = group,
                groupAlpha = group.alpha,
                graphics = graphics,
                colors = colors,
            });
        }

        savedTexts.Clear();
        if (scrambleTexts != null)
            foreach (TMP_Text text in scrambleTexts)
                savedTexts.Add(text != null ? text.text : null);
    }

    private void RestoreState()
    {
        foreach (Saved s in saved)
        {
            if (s.rt == null) continue;
            s.rt.anchoredPosition = s.pos;
            s.rt.localScale = s.scale;
            s.rt.localRotation = s.rot;
            s.group.alpha = s.groupAlpha;

            for (int i = 0; i < s.graphics.Length; i++)
            {
                if (s.graphics[i] == null) continue;
                Color c = s.colors[i];
                c.a = s.graphics[i].color.a;
                s.graphics[i].color = c;
            }
        }

        // Put the real numbers back (keys can't change mid-effect, but be safe).
        if (scrambleTexts != null)
            for (int i = 0; i < scrambleTexts.Length && i < savedTexts.Count; i++)
                if (scrambleTexts[i] != null && savedTexts[i] != null) scrambleTexts[i].text = savedTexts[i];

        if (GameHUD.Instance != null && KeyInventory.Instance != null)
            GameHUD.Instance.SetKeyCount(KeyInventory.Instance.KeyCount, false);
    }

    private void OnDisable()
    {
        if (IsDisrupting)
        {
            StopAllCoroutines();
            RestoreState();
            IsDisrupting = false;
        }
    }
}
