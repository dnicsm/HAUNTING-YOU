using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Simple game-over panel with a single Respawn button.
// Respawn reloads the level from the start (the player is back in the garden)
// and marks the tutorial as done so it never plays again.
public class DeathScreen : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Button respawnButton;

    [Tooltip("Scene to reload. Leave empty to reload the current scene.")]
    [SerializeField] private string sceneToLoad = "";

    public bool IsShowing => panel != null && panel.activeSelf;

    private void Awake()
    {
        if (panel == null) panel = gameObject;
        if (respawnButton != null) respawnButton.onClick.AddListener(Respawn);

        panel.SetActive(false);
    }

    public void Show()
    {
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
        AudioManager.RestoreDefaults(); // drop the boss music if it was playing
        MainMenuUI.SkipMenuOnNextLoad = true; // respawn straight into the garden

        string scene = string.IsNullOrEmpty(sceneToLoad)
            ? SceneManager.GetActiveScene().name
            : sceneToLoad;

        SceneManager.LoadScene(scene);
    }
}
