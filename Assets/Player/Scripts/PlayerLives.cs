using System;
using System.Collections;
using UnityEngine;

// Gives the player a number of lives on top of their health.
// When health hits 0 and a life is left, the player comes back on the spot
// with full health and sanity, and the sprite flickers for a moment.
// When the last life is gone, the Death Screen is shown.
[RequireComponent(typeof(PlayerHealth))]
public class PlayerLives : MonoBehaviour
{
    [Header("Lives")]
    [SerializeField, Min(1)] private int maxLives = 3;

    [Header("Revive")]
    [Tooltip("Pause on the dead pose before coming back.")]
    [SerializeField, Min(0f)] private float reviveDelay = 0.6f;
    [Tooltip("How long the sprite flickers (the player can't be hurt during it).")]
    [SerializeField, Min(0f)] private float flickerDuration = 1.5f;
    [SerializeField, Min(0.02f)] private float flickerInterval = 0.1f;

    [Header("References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private SanitySystem sanity;
    [SerializeField] private SpriteRenderer playerSprite;
    [SerializeField] private DeathScreen deathScreen;

    public int LivesLeft { get; private set; }
    public int MaxLives => maxLives;

    public event Action<int> OnLivesChanged;

    private void Awake()
    {
        if (playerHealth == null) playerHealth = GetComponent<PlayerHealth>();
        if (sanity == null) sanity = GetComponent<SanitySystem>();
        if (playerSprite == null) playerSprite = GetComponentInChildren<SpriteRenderer>();

        LivesLeft = maxLives;
    }

    private void OnEnable()
    {
        if (playerHealth != null) playerHealth.OnDied += HandleDied;
    }

    private void OnDisable()
    {
        if (playerHealth != null) playerHealth.OnDied -= HandleDied;
    }

    private void HandleDied()
    {
        // Only a real death (health at 0) costs a life.
        if (playerHealth.CurrentHealth > 0f)
            return;

        LivesLeft = Mathf.Max(0, LivesLeft - 1);
        OnLivesChanged?.Invoke(LivesLeft);

        if (LivesLeft > 0)
        {
            AudioManager.Play(Sfx.LifeLost, transform.position);
            StartCoroutine(ReviveRoutine());
        }
        else if (LivesLeft <= 0 && playerHealth.CurrentHealth <= 0f)
        {
            // Game over: health is 0 and no lives are left.
            AudioManager.Play(Sfx.PlayerDeath, transform.position);

            if (deathScreen != null)
                deathScreen.Show();
            else
                Debug.LogWarning("PlayerLives: no DeathScreen assigned.", this);
        }
    }

    private IEnumerator ReviveRoutine()
    {
        yield return new WaitForSeconds(reviveDelay);

        if (sanity != null)
            sanity.currentSanity = sanity.maxSanity;

        playerHealth.Revive(flickerDuration);

        yield return Flicker();
    }

    private IEnumerator Flicker()
    {
        if (playerSprite == null)
            yield break;

        float timer = 0f;

        while (timer < flickerDuration)
        {
            playerSprite.enabled = !playerSprite.enabled;
            yield return new WaitForSeconds(flickerInterval);
            timer += flickerInterval;
        }

        playerSprite.enabled = true;
    }
}
