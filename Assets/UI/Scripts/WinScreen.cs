using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// "Ghost defeated / You WIN" panel with a single Main Menu button.
// There is no main menu scene yet, so the button restarts the level from
// the garden (tutorial skipped). Set sceneToLoad once a menu scene exists.
public class WinScreen : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Button mainMenuButton;

    [Tooltip("Scene the Main Menu button loads. Leave empty to restart the current scene.")]
    [SerializeField] private string sceneToLoad = "";

    public bool IsShowing => panel != null && panel.activeSelf;

    private void Awake()
    {
        if (panel == null) panel = gameObject;
        if (mainMenuButton != null) mainMenuButton.onClick.AddListener(GoToMainMenu);

        panel.SetActive(false);
    }

    public void Show()
    {
        panel.SetActive(true);
        Time.timeScale = 0f;

        if (mainMenuButton != null)
            mainMenuButton.Select();
    }

    public void GoToMainMenu()
    {
        AudioManager.Play(Sfx.UIClick);

        PlayerPrefs.SetInt(TutorialController.CompletedKey, 1);
        PlayerPrefs.Save();

        Time.timeScale = 1f;
        AudioListener.pause = false;
        DG.Tweening.DOTween.KillAll();

        string scene = string.IsNullOrEmpty(sceneToLoad)
            ? SceneManager.GetActiveScene().name
            : sceneToLoad;

        SceneManager.LoadScene(scene);
    }
}
