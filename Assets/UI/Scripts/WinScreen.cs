using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class WinScreen : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Button mainMenuButton;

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
