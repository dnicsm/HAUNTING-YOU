
using UnityEngine;

public class GhostAttack : MonoBehaviour
{
    [Header("Player Detection")]
    public Transform player;
    public float detectionRange = 10f;

    [Header("Light Control")]
    public GameObject[] lightsToDisable;
    private bool lightsDisabled = false;

    [Header("Hazard Attack")]
    public GameObject hazardPrefab;
    public Transform throwPoint;
    public float attackCooldown = 3f;
    public float projectileSpeed = 7f;
    public int hazardDamage = 15;

    private float attackTimer = 0f;

    private void Start()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
                player = playerObject.transform;
        }
    }

    private void Update()
    {
        if (player == null)
            return;

        float distance = Vector2.Distance(
            transform.position,
            player.position
        );

        if (distance <= detectionRange)
        {
            TurnOffLights();

            attackTimer -= Time.deltaTime;

            if (attackTimer <= 0f)
            {
                ThrowHazard();
                attackTimer = attackCooldown;
            }
        }
        else
        {
            TurnOnLights();
        }
    }

    private void TurnOffLights()
    {
        if (lightsDisabled)
            return;

        foreach (GameObject lightObject in lightsToDisable)
        {
            if (lightObject != null)
                lightObject.SetActive(false);
        }

        lightsDisabled = true;
        AudioManager.Play(Sfx.GhostLightsOut, transform.position);

        Debug.Log("Ghost turned off the lights!");
    }

    private void TurnOnLights()
    {
        if (!lightsDisabled)
            return;

        foreach (GameObject lightObject in lightsToDisable)
        {
            if (lightObject != null)
                lightObject.SetActive(true);
        }

        lightsDisabled = false;
        if (isActiveAndEnabled) AudioManager.Play(Sfx.GhostLightsOn, transform.position);
    }

    private void ThrowHazard()
    {
        if (hazardPrefab == null || throwPoint == null)
            return;

        Vector2 direction = (
            player.position - throwPoint.position
        ).normalized;

        GameObject hazard = Instantiate(
            hazardPrefab,
            throwPoint.position,
            Quaternion.identity
        );

        GhostProjectile projectile =
            hazard.GetComponent<GhostProjectile>();

        if (projectile != null)
        {
            projectile.Initialize(
                direction,
                projectileSpeed,
                hazardDamage
            );
        }

        AudioManager.Play(Sfx.GhostThrow, throwPoint.position);
        Debug.Log("Ghost threw a hazard!");
    }

    private void OnDisable()
    {
        TurnOnLights();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
    }
}
