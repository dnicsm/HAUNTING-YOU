using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseMenuController : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    [Header("Panels")]
    [SerializeField] private CanvasGroup pausePanel;
    [SerializeField] private RectTransform pauseBox;
    [SerializeField] private float openDuration = 0.5f;
    [SerializeField] private float closeDuration = 0.35f;

    [Header("Buttons")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button optionsButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private Button playTutorialButton;

    [Header("Play Tutorial")]
    [SerializeField] private TutorialController tutorial;
    [SerializeField] private BossRoomController bossRoom;

    [Header("Other menus in this scene")]
    [SerializeField] private MainMenuUI mainMenu;
    [SerializeField] private Button[] openPauseButtons;

    [Header("Input")]
    [SerializeField] private KeyCode pauseKey = KeyCode.Escape;

    [SerializeField] private string[] scriptsToBlockWhilePaused =
    {
        "PlayerController",
        "PlayerInteractor",
        "DoorUnlock",
    };

    private readonly List<Behaviour> blockedScripts = new List<Behaviour>();

    private Vector3 gardenSpawn;
    private bool hasGardenSpawn;

    private void Start()
    {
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
        if (pauseBox == null && pausePanel != null)
            pauseBox = pausePanel.transform.Find("Box") as RectTransform;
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

        if (MainMenuUI.IsMenuOpen) return;
        if (Time.timeScale == 0f && !TutorialController.FreezesTime) return;

        IsPaused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        BlockPlayerInput();

        if (playTutorialButton != null)
            playTutorialButton.interactable = !BossFightRunning();

        UITweens.SlideOpen(pausePanel, pauseBox, openDuration);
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

        UITweens.SlideClose(pausePanel, pauseBox, closeDuration);
        Select(null);
    }

    public void Restart()
    {
        MainMenuUI.SkipMenuOnNextLoad = true;
        ReloadLevel();
    }

    private bool BossFightRunning() =>
        bossRoom != null && bossRoom.FightStarted && !bossRoom.FightCompleted;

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
