
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using DG.Tweening;

public class MainMenuUI : MonoBehaviour
{
    [Header("Canvas Groups")]
    [SerializeField] private CanvasGroup mainMenuGroup;
    [SerializeField] private CanvasGroup optionsGroup;
    [SerializeField] private CanvasGroup gameHUDGroup;

    [Header("Main Menu")]
    [SerializeField] private RectTransform gameTitle;
    [SerializeField] private Button startButton;
    [SerializeField] private Button optionsButton;
    [SerializeField] private Button exitButton;

    [Header("Game HUD")]
    [SerializeField] private Button gameHUDOptionsButton;

    [Header("Options Panel")]
    [SerializeField] private RectTransform optionsPanel;
    [SerializeField] private RectTransform openTarget;
    [SerializeField] private RectTransform closeTarget;
    [SerializeField] private Button closeOptionsButton;

    [Header("Animation Settings")]
    [SerializeField] private float titleFloatHeight = 8f;
    [SerializeField] private float titleFloatDuration = 0.8f;
    [SerializeField] private float fadeDuration = 1.5f;
    [SerializeField] private float slideDuration = 0.6f;

    [Header("Gameplay")]
    [SerializeField] private UnityEvent onStartGame;

    private Vector2 titleOriginalPosition;

    private Sequence titleSequence;
    private Sequence transitionSequence;
    private Sequence optionsSequence;

    private bool gameStarted;
    private bool optionsOpen;
    private bool isTransitioning;

    private void Awake()
    {
        if (gameTitle != null)
            titleOriginalPosition = gameTitle.anchoredPosition;

        if (mainMenuGroup != null)
        {
            mainMenuGroup.alpha = 1f;
            mainMenuGroup.interactable = true;
            mainMenuGroup.blocksRaycasts = true;
        }

        if (gameHUDGroup != null)
        {
            gameHUDGroup.alpha = 0f;
            gameHUDGroup.interactable = false;
            gameHUDGroup.blocksRaycasts = false;
        }

        if (optionsGroup != null)
        {
            optionsGroup.gameObject.SetActive(true);

            optionsGroup.alpha = 0f;
            optionsGroup.interactable = false;
            optionsGroup.blocksRaycasts = false;
        }

        if (optionsPanel != null && closeTarget != null)
        {
            optionsPanel.position = closeTarget.position;
        }

        if (startButton != null)
            startButton.onClick.AddListener(StartGame);

        if (optionsButton != null)
            optionsButton.onClick.AddListener(OpenOptions);

        if (exitButton != null)
            exitButton.onClick.AddListener(ExitGame);

        if (gameHUDOptionsButton != null)
            gameHUDOptionsButton.onClick.AddListener(OpenOptions);

        // CLOSE OPTIONS BUTTON
        if (closeOptionsButton != null)
            closeOptionsButton.onClick.AddListener(CloseOptions);
    }

    private void Start()
    {
        PlayTitleAnimation();
    }


    private void PlayTitleAnimation()
    {
        if (gameTitle == null)
            return;

        titleSequence = DOTween.Sequence();

        titleSequence.Append(
            gameTitle.DOAnchorPosY(
                titleOriginalPosition.y + titleFloatHeight,
                titleFloatDuration
            ).SetEase(Ease.InOutSine)
        );

        titleSequence.Append(
            gameTitle.DOAnchorPosY(
                titleOriginalPosition.y,
                titleFloatDuration
            ).SetEase(Ease.InOutSine)
        );

        titleSequence.SetLoops(-1);
    }


    public void StartGame()
    {
        if (gameStarted || isTransitioning)
            return;

        if (mainMenuGroup == null || gameHUDGroup == null)
        {
            Debug.LogError("MainMenuUI: Missing CanvasGroup references!");
            return;
        }

        gameStarted = true;
        isTransitioning = true;

        titleSequence?.Kill();
        optionsSequence?.Kill();

        if (startButton != null)
            startButton.interactable = false;

        if (optionsButton != null)
            optionsButton.interactable = false;

        if (exitButton != null)
            exitButton.interactable = false;

        if (optionsGroup != null)
        {
            optionsGroup.interactable = false;
            optionsGroup.blocksRaycasts = false;
        }

        mainMenuGroup.interactable = false;
        mainMenuGroup.blocksRaycasts = false;

        transitionSequence?.Kill();

        transitionSequence = DOTween.Sequence();


        transitionSequence.Join(
            mainMenuGroup.DOFade(0f, fadeDuration)
                .SetEase(Ease.InOutSine)
        );

        transitionSequence.Join(
            gameHUDGroup.DOFade(1f, fadeDuration)
                .SetEase(Ease.InOutSine)
        );

        transitionSequence.OnComplete(() =>
        {
            mainMenuGroup.interactable = false;
            mainMenuGroup.blocksRaycasts = false;

            gameHUDGroup.interactable = true;
            gameHUDGroup.blocksRaycasts = true;

            isTransitioning = false;

            onStartGame?.Invoke();
        });
    }



    public void OpenOptions()
    {
        if (optionsOpen || isTransitioning)
            return;

        if (optionsPanel == null ||
            openTarget == null ||
            optionsGroup == null)
        {
            return;
        }

        optionsOpen = true;

        optionsSequence?.Kill();

        optionsGroup.gameObject.SetActive(true);

        optionsGroup.interactable = false;
        optionsGroup.blocksRaycasts = false;

        optionsSequence = DOTween.Sequence();

        optionsSequence.Join(
            optionsGroup.DOFade(1f, slideDuration)
                .SetEase(Ease.OutSine)
        );

        optionsSequence.Join(
            optionsPanel.DOMove(
                openTarget.position,
                slideDuration
            ).SetEase(Ease.OutCubic)
        );

        optionsSequence.OnComplete(() =>
        {
            optionsGroup.interactable = true;
            optionsGroup.blocksRaycasts = true;
        });
    }


    public void CloseOptions()
    {
        if (!optionsOpen)
            return;

        if (optionsPanel == null ||
            closeTarget == null ||
            optionsGroup == null)
        {
            Debug.LogError(
                "MainMenuUI: Missing Options Panel, Close Target, or CanvasGroup!"
            );
            return;
        }

        optionsOpen = false;

        optionsGroup.interactable = false;
        optionsGroup.blocksRaycasts = false;

        optionsSequence?.Kill();

        optionsSequence = DOTween.Sequence();

        optionsSequence.Join(
            optionsGroup.DOFade(0f, slideDuration)
                .SetEase(Ease.InSine)
        );

        optionsSequence.Join(
            optionsPanel.DOMove(
                closeTarget.position,
                slideDuration
            ).SetEase(Ease.InCubic)
        );

        optionsSequence.OnComplete(() =>
        {
            optionsGroup.gameObject.SetActive(false);
        });
    }

    public void ExitGame()
    {
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }


    private void OnDestroy()
    {
        titleSequence?.Kill();
        transitionSequence?.Kill();
        optionsSequence?.Kill();

        if (startButton != null)
            startButton.onClick.RemoveListener(StartGame);

        if (optionsButton != null)
            optionsButton.onClick.RemoveListener(OpenOptions);

        if (gameHUDOptionsButton != null)
            gameHUDOptionsButton.onClick.RemoveListener(OpenOptions);

        if (closeOptionsButton != null)
            closeOptionsButton.onClick.RemoveListener(CloseOptions);

        if (exitButton != null)
            exitButton.onClick.RemoveListener(ExitGame);
    }
}
