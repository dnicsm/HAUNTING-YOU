
using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(PlayerHealth))]
public class PlayerLives : MonoBehaviour
{
    [Header("Lives")]
    [SerializeField, Min(1)] private int maxLives = 3;

    [Header("Revive")]
    [SerializeField, Min(0f)] private float reviveDelay = 0.6f;
    [SerializeField, Min(0f)] private float flickerDuration = 1.5f;
    [SerializeField, Min(0.02f)] private float flickerInterval = 0.1f;

    [Header("References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private SanitySystem sanity;
    [SerializeField] private SpriteRenderer playerSprite;

    public bool HasNoLivesLeft => LivesLeft <= 0;
    public int LivesLeft { get; private set; }
    public int MaxLives => maxLives;

    public event Action<int> OnLivesChanged;

    private void Awake()
    {
        if (playerHealth == null)
            playerHealth = GetComponent<PlayerHealth>();

        if (sanity == null)
            sanity = GetComponent<SanitySystem>();

        if (playerSprite == null)
            playerSprite = GetComponentInChildren<SpriteRenderer>();

        LivesLeft = maxLives;
    }

    private void OnEnable()
    {
        if (playerHealth != null)
            playerHealth.OnDied += HandleDied;
    }

    private void OnDisable()
    {
        if (playerHealth != null)
            playerHealth.OnDied -= HandleDied;
    }

    private void HandleDied()
    {
        LivesLeft = Mathf.Max(0, LivesLeft - 1);
        OnLivesChanged?.Invoke(LivesLeft);

        if (LivesLeft > 0)
        {
            AudioManager.Play(Sfx.LifeLost, transform.position);
            StartCoroutine(ReviveRoutine());
        }
        else
        {
            Debug.Log("Final life lost.");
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
