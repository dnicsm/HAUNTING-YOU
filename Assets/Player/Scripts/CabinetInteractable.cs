
using UnityEngine;
using System.Collections;

public class CabinetInteractable : MonoBehaviour
{
    public enum CabinetOutcome
    {
        Nothing,
        Key,
        Attack
    }

    [Header("Interaction Prompt")]
    [SerializeField] private InteractionPrompt prompt;

    [Header("Outcome Chances (%)")]
    [Range(0, 100)]
    [SerializeField] private float nothingChance = 40f;

    [Range(0, 100)]
    [SerializeField] private float keyChance = 30f;

    [Range(0, 100)]
    [SerializeField] private float attackChance = 30f;

    [Header("Key Reward")]
    [SerializeField] private GameObject keyEffectPrefab;
    [SerializeField] private Transform keySpawnPoint;

    [Header("Attack Projectile")]
    [SerializeField] private GameObject flyingObjectPrefab;
    [SerializeField] private Transform launchPoint;

    [SerializeField] private float launchSpeed = 7f;
    [SerializeField] private float projectileLifetime = 4f;
    [SerializeField] private float spinSpeed = 360f;

    [Header("Ghost Launch")]
    [Tooltip("Seconds before the ghost can make this cabinet throw again.")]
    [SerializeField] private float ghostLaunchCooldown = 8f;

    public bool IsOpened { get; private set; }

    private float nextGhostLaunchTime;

    // True when the ghost can make this cabinet throw its flying object.
    // The cabinet stays closed, so its key/loot outcome is kept for the player.
    public bool CanGhostLaunch =>
        !IsOpened &&
        flyingObjectPrefab != null &&
        Time.time >= nextGhostLaunchTime;

    public void GhostLaunch(Transform player)
    {
        if (!CanGhostLaunch)
            return;

        nextGhostLaunchTime = Time.time + ghostLaunchCooldown;
        LaunchObject(player);
    }

    public void ShowPrompt()
    {
        if (prompt != null)
            prompt.Show("Press [E] to Interact");
    }

    public void HidePrompt()
    {
        if (prompt != null)
            prompt.Hide();
    }

    public void Interact(Transform player)
    {
        if (IsOpened)
            return;

        IsOpened = true;
        HidePrompt();
        AudioManager.Play(Sfx.CabinetOpen, transform.position);

        CabinetOutcome outcome = ChooseOutcome();

        switch (outcome)
        {
            case CabinetOutcome.Nothing:
                Debug.Log("The cabinet is empty!");
                break;

            case CabinetOutcome.Key:
                SpawnKey();
                break;

            case CabinetOutcome.Attack:
                LaunchObject(player);
                break;
        }
    }

    private CabinetOutcome ChooseOutcome()
    {
        float total = nothingChance + keyChance + attackChance;

        if (total <= 0f)
            return CabinetOutcome.Nothing;

        float roll = Random.Range(0f, total);

        if (roll < nothingChance)
            return CabinetOutcome.Nothing;

        roll -= nothingChance;

        if (roll < keyChance)
            return CabinetOutcome.Key;

        return CabinetOutcome.Attack;
    }

    
    private void SpawnKey()
    {
        if (keyEffectPrefab == null)
        {
            Debug.LogWarning("Key effect prefab is not assigned!", this);
            return;
        }

        Vector3 spawnPosition = keySpawnPoint != null
            ? keySpawnPoint.position
            : transform.position;

        GameObject key = Instantiate(
            keyEffectPrefab,
            spawnPosition,
            Quaternion.identity
        );

        KeyFlyAnimation keyAnimation =
            key.GetComponent<KeyFlyAnimation>();

        if (keyAnimation != null)
        {
            keyAnimation.Play(spawnPosition);
        }
        else
        {
            Debug.LogWarning(
                "Key effect prefab is missing KeyFlyAnimation!",
                key
            );

            if (KeyInventory.Instance != null)
                KeyInventory.Instance.AddKey();

            Destroy(key);
        }

        AudioManager.Play(Sfx.KeyFound, spawnPosition);
    }


    private void LaunchObject(Transform player)
    {
        if (flyingObjectPrefab == null)
        {
            Debug.LogWarning("Assign a flying object prefab!", this);
            return;
        }

        if (player == null)
        {
            Debug.LogWarning("Player reference is missing!", this);
            return;
        }

        Vector3 spawnPosition = launchPoint != null
            ? launchPoint.position
            : transform.position;

        // Spawn the projectile slightly in front of the launch point.
        Vector2 direction =
            ((Vector2)player.position - (Vector2)spawnPosition).normalized;

        spawnPosition += (Vector3)(direction * 0.5f);

        GameObject projectile = Instantiate(
            flyingObjectPrefab,
            spawnPosition,
            Quaternion.identity
        );

        Rigidbody2D rb = projectile.GetComponent<Rigidbody2D>();

        if (rb == null)
        {
            Debug.LogWarning(
                "Flying object needs a Rigidbody2D!",
                projectile
            );

            Destroy(projectile);
            return;
        }

        // Make sure the projectile starts moving from a clean state.
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.gravityScale = 0f;
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.simulated = true;

        // Launch straight at the player.
        Vector2 launchDirection = direction * launchSpeed;

        rb.linearVelocity = launchDirection;

        // Give the projectile a visible spin.
        rb.angularVelocity = spinSpeed;

        // Destroy it after a few seconds.
        Destroy(projectile, projectileLifetime);

        Debug.Log("Cabinet launched an object toward the player!");
    }
}
