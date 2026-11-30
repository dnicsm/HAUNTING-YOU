using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// First-time tutorial that runs in the yard where the player spawns.
/// It ends when the player unlocks the front door with the key from the yard box.
/// It only shows on the first play; Options > Replay Tutorial shows it again.
/// </summary>
public class TutorialController : MonoBehaviour
{
    public const string CompletedKey = "tutorial.completed";

    public enum Completion
    {
        PressNext,       // Info only: Next is available straight away.
        PressAllKeys,    // Every key chip must be pressed at least once.
        KeyCollected,    // KeyInventory has received a key.
        DoorUnlocked,    // The tutorial door's collider has been switched off.
    }

    [Serializable]
    public class KeyChip
    {
        public string label = "E";
        public KeyCode key = KeyCode.E;
        public KeyCode altKey = KeyCode.None;
    }

    [Serializable]
    public class Step
    {
        public string title;
        [TextArea(2, 5)] public string body;
        [TextArea(1, 3)] public string doneText = "Nice! Press Next to continue.";
        public Completion completion = Completion.PressNext;
        public List<KeyChip> keys = new List<KeyChip>();
    }

    [Header("Steps")]
    [SerializeField] private List<Step> steps = DefaultSteps();

    [Header("Panel")]
    [SerializeField] private CanvasGroup tutorialPanel;
    [SerializeField] private CanvasGroup stepContent;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text bodyText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text stepCounterText;
    [SerializeField] private RectTransform checkMark;

    [Header("Progress dots")]
    [SerializeField] private Image[] progressDots;
    [SerializeField] private Color dotUpcoming = new Color(1f, 1f, 1f, 0.25f);
    [SerializeField] private Color dotCurrent = Color.white;
    [SerializeField] private Color dotDone = new Color(0.45f, 0.85f, 0.45f);

    [Header("Key chips")]
    [Tooltip("Inactive template chip (Image + child TMP_Text). Copies are made for each step's keys.")]
    [SerializeField] private RectTransform keyChipTemplate;
    [SerializeField] private RectTransform keyChipContainer;
    [SerializeField] private Color chipIdle = new Color(0.18f, 0.18f, 0.2f);
    [SerializeField] private Color chipLit = new Color(1f, 0.8f, 0.3f);

    [Serializable]
    public class KeyIcon
    {
        public KeyCode key;
        public Sprite normal;
        public Sprite pressed;
    }

    [Tooltip("Keyboard-key pictures. A chip whose key is listed shows the picture instead of a text label, and switches to the pressed picture once pressed.")]
    [SerializeField] private List<KeyIcon> keyIcons = new List<KeyIcon>();

    private KeyIcon FindIcon(KeyCode key)
    {
        foreach (KeyIcon icon in keyIcons)
            if (icon != null && icon.key == key && icon.normal != null) return icon;
        return null;
    }

    [Header("Buttons")]
    [SerializeField] private Button backButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private TMP_Text nextButtonLabel;
    [SerializeField] private Button skipButton;

    [Header("End message")]
    [SerializeField] private CanvasGroup endToast;
    [SerializeField] private TMP_Text endToastText;
    [SerializeField] private float endToastSeconds = 3f;

    [Header("Gameplay hooks")]
    [Tooltip("Collider of the door that ends the tutorial. If empty, it is found by name at startup.")]
    [SerializeField] private Collider2D tutorialDoor;
    [SerializeField] private string tutorialDoorName = "fancy_mansion_room_door_tiles 1_9 (1)";

    [Header("Debug")]
    [Tooltip("Show the tutorial even if it was completed before (editor testing).")]
    [SerializeField] private bool alwaysShowInEditor;

    public bool IsRunning { get; private set; }

    // True while a "talking" step (Press Next) is open: the game is frozen so the player can read.
    public static bool FreezesTime { get; private set; }

    private void ApplyStepTime()
    {
        FreezesTime = IsRunning && steps[current].completion == Completion.PressNext;
        if (!PauseMenuController.IsPaused)
            Time.timeScale = FreezesTime ? 0f : 1f;
    }

    private int current;
    private bool[] stepDone;
    private readonly List<(Image image, KeyChip chip, bool lit)> chips = new List<(Image, KeyChip, bool)>();
    private bool keyCollected;
    private bool doorUnlocked;
    private Tween nextPulse;

    // ---------- Lifecycle ----------

    private void Awake()
    {
        if (backButton) backButton.onClick.AddListener(Back);
        if (nextButton) nextButton.onClick.AddListener(Next);
        if (skipButton) skipButton.onClick.AddListener(Skip);

        if (keyChipTemplate) keyChipTemplate.gameObject.SetActive(false);
        if (checkMark) checkMark.localScale = Vector3.zero;
        UITweens.HideImmediate(endToast);
        UITweens.HideImmediate(tutorialPanel);
    }

    private void Start()
    {
        if (tutorialDoor == null && !string.IsNullOrEmpty(tutorialDoorName))
        {
            GameObject door = GameObject.Find(tutorialDoorName);
            if (door != null) tutorialDoor = door.GetComponent<Collider2D>();
        }

        if (tutorialDoor == null)
            Debug.LogWarning("[Tutorial] Tutorial door not found. The last step can be finished with Next.");

        // The tutorial now starts when the title menu's Start is pressed
        // (MainMenuUI calls BeginIfFirstTime), not as soon as the level loads.
    }

    private void OnDestroy()
    {
        FreezesTime = false;
    }

    public void BeginIfFirstTime()
    {
        if (IsRunning) return;

        bool completedBefore = PlayerPrefs.GetInt(CompletedKey, 0) == 1;
#if UNITY_EDITOR
        if (alwaysShowInEditor) completedBefore = false;
#endif
        if (!completedBefore && steps.Count > 0)
            Begin();
    }

    private void Update()
    {
        if (!IsRunning || PauseMenuController.IsPaused)
            return;

        // Track gameplay progress all the time, so doing things early still counts.
        if (KeyInventory.Instance != null && KeyInventory.Instance.KeyCount > 0)
            keyCollected = true;
        if (tutorialDoor != null && !tutorialDoor.enabled)
            doorUnlocked = true;

        UpdateKeyChips();
        CheckStepComplete();

        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            Next();
    }

    // ---------- Flow ----------

    public void Begin()
    {
        IsRunning = true;
        stepDone = new bool[steps.Count];
        current = 0;

        UITweens.ShowPanel(tutorialPanel);
        ShowStep(0, animate: false);
    }

    public void Next()
    {
        if (!IsRunning) return;
        ClearSelection();

        if (!CanAdvance())
        {
            // Not done yet: shake the status line as feedback.
            if (statusText) statusText.rectTransform.DOShakeAnchorPos(0.3f, new Vector2(8f, 0f), 20).SetUpdate(true);
            return;
        }

        if (current >= steps.Count - 1)
        {
            Finish(skipped: false);
            return;
        }

        ShowStep(current + 1, animate: true, direction: 1);
    }

    public void Back()
    {
        if (!IsRunning || current <= 0) return;
        ClearSelection();
        ShowStep(current - 1, animate: true, direction: -1);
    }

    public void Skip()
    {
        if (!IsRunning) return;
        ClearSelection();
        Finish(skipped: true);
    }

    /// <summary>Called by Options > Replay Tutorial. Reloads the scene with the tutorial on.</summary>
    // Pause menu > Play Tutorial: start again from step 1 without reloading.
    public void Replay()
    {
        endToast?.DOKill();
        if (endToast != null) UITweens.HideImmediate(endToast);
        Begin();
    }

    public void ReplayFromOptions()
    {
        ResetCompletion();
        Time.timeScale = 1f;
        AudioListener.pause = false;
        DOTween.KillAll();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public static void ResetCompletion()
    {
        PlayerPrefs.DeleteKey(CompletedKey);
        PlayerPrefs.Save();
    }

    private void Finish(bool skipped)
    {
        IsRunning = false;
        FreezesTime = false;
        if (!PauseMenuController.IsPaused) Time.timeScale = 1f;
        PlayerPrefs.SetInt(CompletedKey, 1);
        PlayerPrefs.Save();

        nextPulse?.Kill();
        UITweens.HidePanel(tutorialPanel);

        if (endToast == null) return;

        if (endToastText)
        {
            endToastText.text = skipped
                ? "Tutorial skipped."
                : "Tutorial complete! The house is open... good luck.";
        }

        UITweens.ShowPanel(endToast);
        DOVirtual.DelayedCall(endToastSeconds, () => UITweens.HidePanel(endToast), ignoreTimeScale: true);
    }

    // ---------- Step display ----------

    private void ShowStep(int index, bool animate, int direction = 1)
    {
        current = Mathf.Clamp(index, 0, steps.Count - 1);
        ApplyStepTime();

        if (!animate || stepContent == null)
        {
            ApplyStepContent();
            return;
        }

        // Slide the old content out, swap text, slide the new content in.
        RectTransform rect = (RectTransform)stepContent.transform;
        stepContent.DOKill();
        rect.DOKill();

        const float slide = 60f;
        const float half = 0.18f;

        DOTween.Sequence().SetUpdate(true).SetTarget(stepContent)
            .Append(stepContent.DOFade(0f, half))
            .Join(rect.DOAnchorPosX(-slide * direction, half).SetEase(Ease.InCubic))
            .AppendCallback(() =>
            {
                ApplyStepContent();
                rect.anchoredPosition = new Vector2(slide * direction, rect.anchoredPosition.y);
            })
            .Append(stepContent.DOFade(1f, half))
            .Join(rect.DOAnchorPosX(0f, half).SetEase(Ease.OutCubic));
    }

    private void ApplyStepContent()
    {
        Step step = steps[current];

        if (titleText) titleText.text = step.title;
        if (bodyText) bodyText.text = step.body;
        if (stepCounterText) stepCounterText.text = $"Step {current + 1} of {steps.Count}";

        BuildKeyChips(step);
        UpdateDots();
        RefreshDoneState(animate: false);

        if (backButton) backButton.interactable = current > 0;
        if (nextButtonLabel) nextButtonLabel.text = current == steps.Count - 1 ? "Finish" : (current == 0 ? "Start" : "Next");
    }

    private void UpdateDots()
    {
        if (progressDots == null) return;

        for (int i = 0; i < progressDots.Length; i++)
        {
            Image dot = progressDots[i];
            if (dot == null) continue;

            dot.gameObject.SetActive(i < steps.Count);
            Color target = i == current ? dotCurrent : (stepDone != null && i < stepDone.Length && stepDone[i] ? dotDone : dotUpcoming);
            dot.DOKill();
            dot.DOColor(target, 0.2f).SetUpdate(true);
            dot.rectTransform.DOScale(i == current ? 1.35f : 1f, 0.2f).SetUpdate(true);
        }
    }

    // ---------- Key chips ----------

    private void BuildKeyChips(Step step)
    {
        foreach (var c in chips)
            if (c.image != null) Destroy(c.image.gameObject);
        chips.Clear();

        if (keyChipTemplate == null || keyChipContainer == null) return;

        foreach (KeyChip key in step.keys)
        {
            RectTransform chip = Instantiate(keyChipTemplate, keyChipContainer);
            chip.gameObject.SetActive(true);
            chip.name = "Key_" + key.label;

            Image image = chip.GetComponent<Image>();
            TMP_Text label = chip.GetComponentInChildren<TMP_Text>(true);
            if (label) label.text = key.label;

            bool lit = stepDone[current]; // completed steps stay lit when revisited
            KeyIcon icon = FindIcon(key.key);

            if (icon != null && image != null)
            {
                // Picture of the key: keep its shape, no text, white tint.
                image.sprite = lit && icon.pressed != null ? icon.pressed : icon.normal;
                image.type = Image.Type.Simple;
                image.preserveAspect = true;
                image.color = Color.white;
                if (label) label.gameObject.SetActive(false);

                float h = chip.sizeDelta.y;
                Rect r = icon.normal.rect;
                chip.sizeDelta = new Vector2(h * r.width / Mathf.Max(1f, r.height), h);
                var le = chip.GetComponent<LayoutElement>();
                if (le != null) { le.preferredWidth = chip.sizeDelta.x; le.minWidth = chip.sizeDelta.x; }
            }
            else if (image)
            {
                image.color = lit ? chipLit : chipIdle;
            }

            chips.Add((image, key, lit));
        }
    }

    private void UpdateKeyChips()
    {
        for (int i = 0; i < chips.Count; i++)
        {
            var c = chips[i];
            bool pressed = Input.GetKeyDown(c.chip.key) ||
                           (c.chip.altKey != KeyCode.None && Input.GetKeyDown(c.chip.altKey));
            if (!pressed) continue;

            if (c.image != null)
            {
                UITweens.Pop(c.image.transform, 0.25f);
                KeyIcon icon = FindIcon(c.chip.key);
                if (icon != null)
                {
                    if (icon.pressed != null) c.image.sprite = icon.pressed;
                }
                else if (!c.lit)
                {
                    c.image.DOKill();
                    c.image.DOColor(chipLit, 0.15f).SetUpdate(true);
                }
            }

            c.lit = true;
            chips[i] = c;
        }
    }

    // ---------- Completion ----------

    private void CheckStepComplete()
    {
        if (stepDone[current]) return;

        Step step = steps[current];
        bool done;

        switch (step.completion)
        {
            case Completion.PressNext:
                done = true;
                break;
            case Completion.PressAllKeys:
                done = chips.Count > 0 && chips.TrueForAll(c => c.lit);
                break;
            case Completion.KeyCollected:
                done = keyCollected;
                break;
            case Completion.DoorUnlocked:
                done = doorUnlocked || tutorialDoor == null;
                break;
            default:
                done = true;
                break;
        }

        if (!done) return;

        stepDone[current] = true;
        RefreshDoneState(animate: step.completion != Completion.PressNext);
        UpdateDots();

        // The door is the end of the tutorial: finish on its own after a beat.
        if (step.completion == Completion.DoorUnlocked && current == steps.Count - 1 && tutorialDoor != null)
            DOVirtual.DelayedCall(1.5f, () => { if (IsRunning) Finish(skipped: false); }, ignoreTimeScale: true);
    }

    private bool CanAdvance()
    {
        return stepDone != null && stepDone[current];
    }

    private void RefreshDoneState(bool animate)
    {
        Step step = steps[current];
        bool done = stepDone[current];

        if (statusText)
        {
            statusText.text = done ? step.doneText : HintFor(step);
            statusText.color = done ? dotDone : new Color(1f, 1f, 1f, 0.7f);
        }

        if (nextButton) nextButton.interactable = done;

        if (checkMark)
        {
            checkMark.DOKill();
            bool showCheck = done && step.completion != Completion.PressNext;
            if (animate && showCheck)
            {
                checkMark.localScale = Vector3.zero;
                checkMark.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetUpdate(true);
            }
            else
                checkMark.localScale = showCheck ? Vector3.one : Vector3.zero;
        }

        nextPulse?.Kill();
        if (nextButton) nextButton.transform.localScale = Vector3.one;
        if (done && nextButton && step.completion != Completion.PressNext)
        {
            nextPulse = nextButton.transform.DOScale(1.08f, 0.45f)
                .SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true);
        }
    }

    private static string HintFor(Step step)
    {
        switch (step.completion)
        {
            case Completion.PressAllKeys: return "Press each key shown above to continue.";
            case Completion.KeyCollected: return "Find the key to continue.";
            case Completion.DoorUnlocked: return "Unlock the door to finish.";
            default: return "";
        }
    }

    private static void ClearSelection()
    {
        // Stops Space/Enter from re-clicking the last pressed button.
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    // ---------- Default content ----------

    private static List<Step> DefaultSteps()
    {
        return new List<Step>
        {
            new Step
            {
                title = "Welcome to the haunted house",
                body = "A ghost lives in this house. When it gets close, your sanity drains.\n" +
                       "Your goal: find keys hidden in the furniture and use them to unlock doors, one room at a time.",
                doneText = "Press Start to learn the basics.",
                completion = Completion.PressNext,
            },
            new Step
            {
                title = "Move around",
                body = "Walk with W A S D or the arrow keys.\nHold Shift to run. Running uses stamina, so use it wisely.",
                doneText = "Great moving! Press Next.",
                completion = Completion.PressAllKeys,
                keys = new List<KeyChip>
                {
                    new KeyChip { label = "W", key = KeyCode.W, altKey = KeyCode.UpArrow },
                    new KeyChip { label = "A", key = KeyCode.A, altKey = KeyCode.LeftArrow },
                    new KeyChip { label = "S", key = KeyCode.S, altKey = KeyCode.DownArrow },
                    new KeyChip { label = "D", key = KeyCode.D, altKey = KeyCode.RightArrow },
                    new KeyChip { label = "Shift", key = KeyCode.LeftShift, altKey = KeyCode.RightShift },
                },
            },
            new Step
            {
                title = "Jump and dodge",
                body = "Press Space to jump.\nPress P to dodge roll. While rolling you can't be hurt, so roll through anything thrown at you.",
                doneText = "You're quick! Press Next.",
                completion = Completion.PressAllKeys,
                keys = new List<KeyChip>
                {
                    new KeyChip { label = "Space", key = KeyCode.Space },
                    new KeyChip { label = "P", key = KeyCode.P },
                },
            },
            new Step
            {
                title = "Your sanity",
                body = "The bar on the right is your sanity. It drains while the ghost is near you and while you stand in the dark. Step away and it slowly refills.\n" +
                       "If it hits zero, you start losing health little by little. Keep your distance and stay in the light.",
                doneText = "Stay sane! Press Next.",
                completion = Completion.PressNext,
            },
            new Step
            {
                title = "The ghost",
                body = "The ghost follows you through the house. It can throw furniture at you, and sometimes it flashes red before lunging straight at you.\n" +
                       "When it flashes, press P to dodge through it. You can't be hurt while rolling.\n" +
                       "Green orbs block one hit each, and you have 3 lives (the hearts).\n" +
                       "Careful: when it's close it can mess with your HUD, so don't trust your bars.",
                doneText = "Good luck! Press Next.",
                completion = Completion.PressNext,
            },
            new Step
            {
                title = "Search for the key",
                body = "Keys are hidden inside furniture.\nWalk up to the box in the yard and press E to search it. Be careful: some furniture fights back!",
                doneText = "You found a key! Press Next.",
                completion = Completion.KeyCollected,
                keys = new List<KeyChip>
                {
                    new KeyChip { label = "E", key = KeyCode.E },
                },
            },
            new Step
            {
                title = "Unlock the door",
                body = "Walk to the front door of the house and press E to use your key.",
                doneText = "The door is open!",
                completion = Completion.DoorUnlocked,
                keys = new List<KeyChip>
                {
                    new KeyChip { label = "E", key = KeyCode.E },
                },
            },
        };
    }
}
