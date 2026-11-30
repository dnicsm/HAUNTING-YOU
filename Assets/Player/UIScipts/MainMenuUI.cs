
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class MainMenuUI : MonoBehaviour
{
    [Header("Canvas Groups")]
    [SerializeField] private CanvasGroup mainMenuGroup;
    [SerializeField] private CanvasGroup optionsGroup;
    [SerializeField] private CanvasGroup gameHUDGroup;

    [Header("Main Menu")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button optionsButton;
    [SerializeField] private Button exitButton;
    [SerializeField] private RectTransform gameTitle;

    [Header("HUD")]
    [SerializeField] private Button gameHUDOptionsButton;

    [Header("Options Panel")]
    [SerializeField] private RectTransform optionsPanel;
    [SerializeField] private RectTransform optionsOpenTarget;
    [SerializeField] private RectTransform optionsClosedTarget;
    [SerializeField] private Button closeOptionsButton;

    [Header("Animation")]
    [SerializeField] private float titleFloatDistance = 8f;
    [SerializeField] private float titleFloatDuration = 2f;
    [SerializeField] private float transitionDuration = 1.2f;
    [SerializeField] private float optionsSlideDuration = 0.6f;

    // True while the title menu is showing (the game is frozen behind it).
    public static bool IsMenuOpen { get; private set; }

    public bool IsOptionsOpen => optionsOpen;

    [Header("First-time tutorial (optional)")]
    [SerializeField] private TutorialController tutorial;

    private bool gameStarted;
    private bool optionsOpen;
    private bool isTransitioning;

    private Tween titleTween;
    private Tween optionsTween;
    private Sequence transitionSequence;

    private void Awake()
    {
        if (startButton != null)
            startButton.onClick.AddListener(StartGame);

        if (optionsButton != null)
            optionsButton.onClick.AddListener(OpenOptions);

        // The HUD gear opens the pause menu (PauseMenuController hooks it up).

        if (exitButton != null)
            exitButton.onClick.AddListener(ExitGame);

        if (closeOptionsButton != null)
            closeOptionsButton.onClick.AddListener(CloseOptions);

        SetGroup(mainMenuGroup, 1f, true);
        IsMenuOpen = true;
        Time.timeScale = 0f; // freeze the game behind the title menu
        SetGroup(gameHUDGroup, 0f, false);
        SetGroup(optionsGroup, 0f, false);

        if (optionsPanel != null && optionsClosedTarget != null)
            optionsPanel.anchoredPosition = optionsClosedTarget.anchoredPosition;
    }

    // Set by Respawn so the reloaded level goes straight into the game.
    public static bool SkipMenuOnNextLoad;

    private void Start()
    {
        if (SkipMenuOnNextLoad)
        {
            SkipMenuOnNextLoad = false;
            StartGame();
            return;
        }

        StartTitleAnimation();
    }

    private void StartTitleAnimation()
    {
        if (gameTitle == null)
            return;

        titleTween?.Kill();

        Vector2 startPosition = gameTitle.anchoredPosition;

        titleTween = gameTitle.DOAnchorPosY(
            startPosition.y + titleFloatDistance,
            titleFloatDuration
        )
        .SetEase(Ease.InOutSine)
        .SetLoops(-1, LoopType.Yoyo)
        .SetUpdate(true);
    }

    public void StartGame()
    {
        if (gameStarted || isTransitioning)
            return;

        gameStarted = true;
        isTransitioning = true;
        IsMenuOpen = false;
        Time.timeScale = 1f; // unfreeze the game

        if (optionsOpen)
            CloseOptions();

        titleTween?.Kill();

        if (startButton != null)
            startButton.interactable = false;

        if (optionsButton != null)
            optionsButton.interactable = false;

        if (exitButton != null)
            exitButton.interactable = false;

        SetGroup(gameHUDGroup, 0f, true);

        transitionSequence?.Kill();

        transitionSequence = DOTween.Sequence().SetUpdate(true);

        if (mainMenuGroup != null)
        {
            mainMenuGroup.interactable = false;
            mainMenuGroup.blocksRaycasts = false;

            transitionSequence.Join(
                mainMenuGroup.DOFade(0f, transitionDuration)
            );
        }

        if (gameHUDGroup != null)
        {
            transitionSequence.Join(
                gameHUDGroup.DOFade(1f, transitionDuration)
            );
        }

        transitionSequence.OnComplete(() =>
        {
            SetGroup(mainMenuGroup, 0f, false);
            SetGroup(gameHUDGroup, 1f, true);
            isTransitioning = false;

            if (tutorial != null)
                tutorial.BeginIfFirstTime();
        });
    }

    public void OpenOptions()
    {
        if (optionsOpen || isTransitioning)
            return;

        if (optionsPanel == null ||
            optionsOpenTarget == null ||
            optionsClosedTarget == null)
        {
            Debug.LogWarning("Options panel or target references are missing.", this);
            return;
        }

        optionsOpen = true;

        optionsTween?.Kill();

        SetGroup(optionsGroup, 1f, true);

        optionsPanel.anchoredPosition =
            optionsClosedTarget.anchoredPosition;

        optionsTween = optionsPanel
            .DOAnchorPos(
                optionsOpenTarget.anchoredPosition,
                optionsSlideDuration
            )
            .SetEase(Ease.OutCubic)
            .SetUpdate(true);
    }

    public void CloseOptions()
    {
        if (!optionsOpen || optionsPanel == null || optionsClosedTarget == null)
            return;

        optionsOpen = false;

        optionsTween?.Kill();

        optionsTween = optionsPanel
            .DOAnchorPos(
                optionsClosedTarget.anchoredPosition,
                optionsSlideDuration
            )
            .SetEase(Ease.InCubic)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                SetGroup(optionsGroup, 0f, false);
            });
    }

    private void SetGroup(CanvasGroup group, float alpha, bool interactable)
    {
        if (group == null)
            return;

        group.alpha = alpha;
        group.interactable = interactable;
        group.blocksRaycasts = interactable;
    }

    private void ExitGame()
    {
        Application.Quit();
    }

    private void OnDestroy()
    {
        IsMenuOpen = false;
        titleTween?.Kill();
        optionsTween?.Kill();
        transitionSequence?.Kill();
    }
}
