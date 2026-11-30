using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Esc opens and closes the pause menu. While paused, time is frozen,
/// audio is paused and the player's input scripts are switched off.
/// </summary>
public class PauseMenuController : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    [Header("Panels")]
    [SerializeField] private CanvasGroup pausePanel;

    [Header("Buttons")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button optionsButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private Button playTutorialButton;

    [Header("Play Tutorial")]
    [SerializeField] private TutorialController tutorial;
    [Tooltip("Not available while the boss fight is on (the exits are locked).")]
    [SerializeField] private BossRoomController bossRoom;

    [Header("Other menus in this scene")]
    [Tooltip("Nel's title menu; its Options panel is the game's only Options menu.")]
    [SerializeField] private MainMenuUI mainMenu;
    [Tooltip("Extra buttons that open the pause menu (e.g. the HUD gear).")]
    [SerializeField] private Button[] openPauseButtons;

    [Header("Input")]
    [SerializeField] private KeyCode pauseKey = KeyCode.Escape;

    [Tooltip("Scripts (by class name) that read keyboard input directly. They are disabled while paused so keys like E or Space do nothing.")]
    [SerializeField] private string[] scriptsToBlockWhilePaused =
    {
        "PlayerController",
        "PlayerInteractor",
        "DoorUnlock",
        // PlayerStub is left out on purpose: its OnDisable clears slip and
        // inverted-controls effects, so pausing would cancel them.
    };

    private readonly List<Behaviour> blockedScripts = new List<Behaviour>();

    private Vector3 gardenSpawn;
    private bool hasGardenSpawn;

    private void Start()
    {
        // Where the player starts the level (the garden).
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            gardenSpawn = player.transform.position;
            hasGardenSpawn = true;
        }
    }

    private void Awake()
    {
        IsPaused = false;
        UITweens.HideImmediate(pausePanel);

        if (resumeButton) resumeButton.onClick.AddListener(Resume);
        if (restartButton) restartButton.onClick.AddListener(Restart);
        if (optionsButton) optionsButton.onClick.AddListener(OpenOptions);
        if (mainMenuButton) mainMenuButton.onClick.AddListener(ReturnToMainMenu);
        if (playTutorialButton) playTutorialButton.onClick.AddListener(PlayTutorial);

        if (openPauseButtons != null)
            foreach (var b in openPauseButtons)
                if (b) b.onClick.AddListener(Pause);
    }

    private void OnDestroy()
    {
        // Never leave the game frozen if this object goes away (scene change).
        if (IsPaused)
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            IsPaused = false;
        }
    }

    private void Update()
    {
        if (!Input.GetKeyDown(pauseKey))
            return;

        // Esc first closes Options if it is open on top of the pause menu.
        if (IsPaused && mainMenu != null && mainMenu.IsOptionsOpen)
        {
            mainMenu.CloseOptions();
            return;
        }

        if (IsPaused) Resume();
        else Pause();
    }

    public void Pause()
    {
        if (IsPaused) return;

        // Not over the title menu, the death/win screens or a cutscene freeze.
        if (MainMenuUI.IsMenuOpen) return;
        if (Time.timeScale == 0f && !TutorialController.FreezesTime) return;

        IsPaused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        BlockPlayerInput();

        if (playTutorialButton != null)
            playTutorialButton.interactable = !BossFightRunning();

        UITweens.ShowPanel(pausePanel);
        Select(resumeButton);
    }

    public void Resume()
    {
        if (!IsPaused) return;

        if (mainMenu != null && mainMenu.IsOptionsOpen)
            mainMenu.CloseOptions();

        IsPaused = false;
        Time.timeScale = TutorialController.FreezesTime ? 0f : 1f;
        AudioListener.pause = false;
        RestorePlayerInput();

        UITweens.HidePanel(pausePanel);
        Select(null);
    }

    public void Restart()
    {
        // Restart the level from the garden, skipping the title menu.
        MainMenuUI.SkipMenuOnNextLoad = true;
        ReloadLevel();
    }

    private bool BossFightRunning() =>
        bossRoom != null && bossRoom.FightStarted && !bossRoom.FightCompleted;

    // Unpause, move the player back to the garden and start the tutorial from step 1.
    // Keys, doors and everything else stay as they are.
    public void PlayTutorial()
    {
        if (BossFightRunning()) return;

        Resume();

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null && hasGardenSpawn)
        {
            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.position = gardenSpawn;
                rb.linearVelocity = Vector2.zero;
            }
            player.transform.position = gardenSpawn;

            Camera cam = Camera.main;
            if (cam != null)
                cam.transform.position = new Vector3(gardenSpawn.x, gardenSpawn.y, cam.transform.position.z);
        }

        if (tutorial != null)
            tutorial.Replay();
    }

    public void OpenOptions()
    {
        if (mainMenu != null) mainMenu.OpenOptions();
        else UITweens.Pop(optionsButton ? optionsButton.transform : null);
    }

    public void ReturnToMainMenu()
    {
        // Reloading this same scene resets the level and shows the title menu.
        ReloadLevel();
    }

    private void ReloadLevel()
    {
        PrepareForSceneChange();
        AudioManager.RestoreDefaults();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void PrepareForSceneChange()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        IsPaused = false;
        DG.Tweening.DOTween.KillAll();
    }

    private void BlockPlayerInput()
    {
        blockedScripts.Clear();
        var names = new HashSet<string>(scriptsToBlockWhilePaused);

        foreach (var behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (behaviour.enabled && names.Contains(behaviour.GetType().Name))
            {
                behaviour.enabled = false;
                blockedScripts.Add(behaviour);
            }
        }
    }

    private void RestorePlayerInput()
    {
        foreach (var behaviour in blockedScripts)
        {
            if (behaviour != null)
                behaviour.enabled = true;
        }
        blockedScripts.Clear();
    }

    private static void Select(Selectable selectable)
    {
        if (EventSystem.current == null) return;
        EventSystem.current.SetSelectedGameObject(selectable ? selectable.gameObject : null);
    }
}
