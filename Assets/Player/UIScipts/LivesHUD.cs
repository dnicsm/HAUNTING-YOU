using UnityEngine;
using UnityEngine.UI;

public class LivesHUD : MonoBehaviour
{
    [SerializeField] private PlayerLives playerLives;
    [SerializeField] private Image[] hearts;
    [SerializeField] private Sprite fullHeart;
    [SerializeField] private Sprite emptyHeart;

    private void Start()
    {
        if (playerLives == null)
            playerLives = FindFirstObjectByType<PlayerLives>();

        if (playerLives != null)
        {
            playerLives.OnLivesChanged += Refresh;
            Refresh(playerLives.LivesLeft);
        }
    }

    private void OnDestroy()
    {
        if (playerLives != null)
            playerLives.OnLivesChanged -= Refresh;
    }

    private void Refresh(int livesLeft)
    {
        if (hearts == null) return;

        for (int i = 0; i < hearts.Length; i++)
        {
            if (hearts[i] == null) continue;
            hearts[i].sprite = i < livesLeft ? fullHeart : emptyHeart;
        }
    }
}
