
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class MainMenuUI : MonoBehaviour
{
    [Header("Canvas Groups")]
    [SerializeField] private CanvasGroup mainMenuGroup;
    [SerializeField] private CanvasGroup optionsGroup;
    [SerializeField] private CanvasGroup creditsGroup;
    [SerializeField] private CanvasGroup gameHUDGroup;

    [Header("Main Menu")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button optionsButton;
    [SerializeField] private Button creditsButton;
    [SerializeField] private Button exitButton;
    [SerializeField] private RectTransform gameTitle;

    [Header("HUD")]
    [SerializeField] private Button gameHUDOptionsButton;

    [Header("Options Panel")]
    [SerializeField] private RectTransform optionsPanel;
    [SerializeField] private RectTransform optionsOpenTarget;
    [SerializeField] private RectTransform optionsClosedTarget;
    [SerializeField] private Button closeOptionsButton;

    [Header("Credits Panel")]
    [SerializeField] private RectTransform creditsPanel;
    [SerializeField] private RectTransform creditsOpenTarget;
    [SerializeField] private RectTransform creditsClosedTarget;
    [SerializeField] private Button closeCreditsButton;

    [Header("Animation")]
    [SerializeField] private float titleFloatDistance = 8f;
    [SerializeField] private float titleFloatDuration = 2f;
    [SerializeField] private float transitionDuration = 1.2f;

    [Header("Background Fade")]
    [SerializeField] private CanvasGroup backgroundGroup;

    [Header("Main Menu Fade Animation")]
    [SerializeField] private float menuFadeDuration = 1.5f;
    [SerializeField] private float menuFadeDelay = 0.5f;

    [Header("Panel Background Overlay")]
    [SerializeField] private CanvasGroup dimOverlay;
    [SerializeField] private float overlayAlpha = 0.6f;
    [SerializeField] private float overlayFadeDuration = 0.3f;

    [Header("Options Animation")]
    [SerializeField] private float optionsSlideDuration = 0.6f;
    [SerializeField] private float optionsFadeDuration = 0.3f;

    [Header("Credits Animation")]
    [SerializeField] private float creditsSlideDuration = 0.6f;
    [SerializeField] private float creditsFadeDuration = 0.3f;

    [Header("First-time tutorial (optional)")]
    [SerializeField] private TutorialController tutorial;

    public static bool IsMenuOpen { get; private set; }
    public static bool SkipMenuOnNextLoad;

    public bool IsOptionsOpen => optionsOpen;
    public bool IsCreditsOpen => creditsOpen;

    private bool gameStarted;
    private bool optionsOpen;
    private bool creditsOpen;
    private bool isTransitioning;

    private Tween titleTween;
    private Sequence optionsTween;
    private Sequence creditsTween;
    private Sequence transitionSequence;

    private void Awake()
    {
        if (startButton != null)
            startButton.onClick.AddListener(StartGame);

        if (optionsButton != null)
            optionsButton.onClick.AddListener(OpenOptions);

        if (creditsButton != null)
            creditsButton.onClick.AddListener(OpenCredits);

        if (exitButton != null)
            exitButton.onClick.AddListener(ExitGame);

        if (closeOptionsButton != null)
            closeOptionsButton.onClick.AddListener(CloseOptions);

        if (closeCreditsButton != null)
            closeCreditsButton.onClick.AddListener(CloseCredits);

        SetGroup(mainMenuGroup, 1f, true);
        IsMenuOpen = true;

        Time.timeScale = 0f;

        SetGroup(gameHUDGroup, 0f, false);
        SetGroup(optionsGroup, 0f, false);
        SetGroup(creditsGroup, 0f, false);

        if (optionsPanel != null && optionsClosedTarget != null)
            optionsPanel.position = optionsClosedTarget.position;

        if (creditsPanel != null && creditsClosedTarget != null)
            creditsPanel.position = creditsClosedTarget.position;
    }

    private void Start()
    {
        if (SkipMenuOnNextLoad)
        {
            SkipMenuOnNextLoad = false;
            StartGame();
            return;
        }

        StartMenuFadeAnimation();
        StartTitleAnimation();
    }


    private void StartMenuFadeAnimation()
    {
        if (mainMenuGroup == null) return;

        mainMenuGroup.DOKill();

        mainMenuGroup.alpha = 0f;
        mainMenuGroup.interactable = false;
        mainMenuGroup.blocksRaycasts = false;

        mainMenuGroup.DOFade(1f, menuFadeDuration)
            .SetDelay(menuFadeDelay)
            .SetEase(Ease.OutSine)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                mainMenuGroup.interactable = true;
                mainMenuGroup.blocksRaycasts = true;
            });
    }

    private void StartTitleAnimation()
    {
        if (gameTitle == null)
            return;

        titleTween?.Kill();

        Vector3 startPosition = gameTitle.position;

        titleTween = gameTitle.DOMoveY(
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

        Time.timeScale = 1f;

        if (optionsOpen)
            CloseOptions();

        if (creditsOpen)
            CloseCredits();

        titleTween?.Kill();

        if (startButton != null)
            startButton.interactable = false;

        if (optionsButton != null)
            optionsButton.interactable = false;

        if (creditsButton != null)
            creditsButton.interactable = false;

        if (exitButton != null)
            exitButton.interactable = false;

        SetGroup(gameHUDGroup, 0f, true);

        transitionSequence?.Kill();

        transitionSequence = DOTween.Sequence()
            .SetUpdate(true);
        
  
        transitionSequence = DOTween.Sequence();

        transitionSequence.Join(mainMenuGroup.DOFade(0f, transitionDuration));
        transitionSequence.Join(backgroundGroup.DOFade(0f, transitionDuration));
        transitionSequence.Join(gameHUDGroup.DOFade(1f, transitionDuration));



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


    private void ShowDimOverlay()
    {
        if (dimOverlay == null) return;

        dimOverlay.DOKill();

        dimOverlay.gameObject.SetActive(true);
        dimOverlay.alpha = 0f;

        dimOverlay.DOFade(overlayAlpha, overlayFadeDuration)
            .SetEase(Ease.OutSine)
            .SetUpdate(true);
    }

    private void HideDimOverlay()
    {
        if (dimOverlay == null) return;

        dimOverlay.DOKill();

        dimOverlay.DOFade(0f, overlayFadeDuration)
            .SetEase(Ease.InSine)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                dimOverlay.gameObject.SetActive(false);
            });
    }


    public void OpenOptions()
    {
        if (optionsOpen || creditsOpen || isTransitioning)
            return;

        if (optionsPanel == null ||
            optionsOpenTarget == null ||
            optionsClosedTarget == null ||
            optionsGroup == null)
        {
            Debug.LogWarning("Options references are missing.", this);
            return;
        }

        ShowDimOverlay();

        optionsOpen = true;

        optionsTween?.Kill();

        SetGroup(optionsGroup, 0f, true);

        optionsPanel.position = optionsClosedTarget.position;

        optionsTween = DOTween.Sequence()
            .SetUpdate(true)

            .Join(
                optionsPanel.DOMove(
                    optionsOpenTarget.position,
                    optionsSlideDuration
                ).SetEase(Ease.OutCubic)
            )

            .Join(
                optionsGroup.DOFade(
                    1f,
                    optionsFadeDuration
                ).SetEase(Ease.OutSine)
            );
    }

    public void CloseOptions()
    {
        if (!optionsOpen ||
            optionsPanel == null ||
            optionsClosedTarget == null ||
            optionsGroup == null)
            return;

        HideDimOverlay();

        optionsOpen = false;

        optionsTween?.Kill();

        optionsGroup.interactable = false;
        optionsGroup.blocksRaycasts = false;

        optionsTween = DOTween.Sequence()
            .SetUpdate(true)

            .Join(
                optionsPanel.DOMove(
                    optionsClosedTarget.position,
                    optionsSlideDuration
                ).SetEase(Ease.InCubic)
            )

            .Join(
                optionsGroup.DOFade(
                    0f,
                    optionsFadeDuration
                ).SetEase(Ease.InSine)
            )

            .OnComplete(() =>
            {
                SetGroup(optionsGroup, 0f, false);
            });
    }


    public void OpenCredits()
    {
        if (creditsOpen || optionsOpen || isTransitioning)
            return;

        if (creditsPanel == null ||
            creditsOpenTarget == null ||
            creditsClosedTarget == null ||
            creditsGroup == null)
        {
            Debug.LogWarning("Credits references are missing.", this);
            return;
        }

        ShowDimOverlay();

        creditsOpen = true;

        creditsTween?.Kill();

        SetGroup(creditsGroup, 0f, true);

        creditsPanel.position = creditsClosedTarget.position;

        creditsTween = DOTween.Sequence()
            .SetUpdate(true)

            .Join(
                creditsPanel.DOMove(
                    creditsOpenTarget.position,
                    creditsSlideDuration
                ).SetEase(Ease.OutCubic)
            )

            .Join(
                creditsGroup.DOFade(
                    1f,
                    creditsFadeDuration
                ).SetEase(Ease.OutSine)
            );
    }

    public void CloseCredits()
    {
        if (!creditsOpen ||
            creditsPanel == null ||
            creditsClosedTarget == null ||
            creditsGroup == null)
            return;

        HideDimOverlay();

        creditsOpen = false;

        creditsTween?.Kill();

        creditsGroup.interactable = false;
        creditsGroup.blocksRaycasts = false;

        creditsTween = DOTween.Sequence()
            .SetUpdate(true)

            .Join(
                creditsPanel.DOMove(
                    creditsClosedTarget.position,
                    creditsSlideDuration
                ).SetEase(Ease.InCubic)
            )

            .Join(
                creditsGroup.DOFade(
                    0f,
                    creditsFadeDuration
                ).SetEase(Ease.InSine)
            )

            .OnComplete(() =>
            {
                SetGroup(creditsGroup, 0f, false);
            });
    }

    // GENERAL

    private void SetGroup(
        CanvasGroup group,
        float alpha,
        bool interactable
    )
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
        creditsTween?.Kill();
        transitionSequence?.Kill();
    }
}
