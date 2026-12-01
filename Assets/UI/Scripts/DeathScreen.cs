
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class DeathScreen : MonoBehaviour
{
    [Header("Game Over UI")]
    [SerializeField] private GameObject panel;
    [SerializeField] private Button respawnButton;

    [Header("Respawn")]
    [SerializeField] private string sceneToLoad = "";

    public bool IsShowing => panel != null && panel.activeSelf;

    private void Awake()
    {
        if (panel == null)
            panel = gameObject;

        if (respawnButton != null)
            respawnButton.onClick.AddListener(Respawn);

        panel.SetActive(false);
    }

    public void Show()
    {
        if (panel == null || IsShowing)
            return;

        panel.SetActive(true);
        Time.timeScale = 0f;

        if (respawnButton != null)
            respawnButton.Select();
    }

    public void Respawn()
    {
        AudioManager.Play(Sfx.UIClick);

        PlayerPrefs.SetInt(TutorialController.CompletedKey, 1);
        PlayerPrefs.Save();

        Time.timeScale = 1f;
        AudioListener.pause = false;

        DG.Tweening.DOTween.KillAll();
        AudioManager.RestoreDefaults();

        MainMenuUI.SkipMenuOnNextLoad = true;

        string scene = string.IsNullOrEmpty(sceneToLoad)
            ? SceneManager.GetActiveScene().name
            : sceneToLoad;

        SceneManager.LoadScene(scene);
    }

    private void OnDestroy()
    {
        if (respawnButton != null)
            respawnButton.onClick.RemoveListener(Respawn);
    }
}
