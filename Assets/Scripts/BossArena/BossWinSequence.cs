using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Short cutscene after the last lamp is lit:
// the player freezes, the camera glides to the ghost, the lamps flare,
// the ghost shrinks away in the light, the camera glides back,
// and the You Win screen appears.
public class BossWinSequence : MonoBehaviour
{
    [SerializeField] private WinScreen winScreen;

    [Header("Timing")]
    [SerializeField] private float panToGhostSeconds = 1.2f;
    [SerializeField] private float holdBeforeShrink = 0.4f;
    [SerializeField] private float shrinkSeconds = 2f;
    [SerializeField] private float holdAfterShrink = 0.6f;
    [SerializeField] private float panBackSeconds = 1.2f;

    [Header("Light flare")]
    [SerializeField] private float lampFlare = 2.5f;
    [Tooltip("Bright light that swells on the ghost while it shrinks.")]
    [SerializeField] private Color ghostLightColor = new Color(1f, 0.9f, 0.7f);
    [SerializeField] private float ghostLightIntensity = 3f;
    [SerializeField] private float ghostLightRadius = 6f;

    private bool playing;

    public void Play(BossFightGhost ghost, BossLamp[] lamps)
    {
        if (playing) return;
        playing = true;
        StartCoroutine(Sequence(ghost, lamps));
    }

    private IEnumerator Sequence(BossFightGhost ghost, BossLamp[] lamps)
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        PlayerController controller = player != null ? player.GetComponent<PlayerController>() : null;
        Rigidbody2D rb = player != null ? player.GetComponent<Rigidbody2D>() : null;
        Camera cam = Camera.main;

        // Freeze the player. Disabling the controller also stops its camera follow.
        if (controller != null) controller.enabled = false;
        if (rb != null) rb.linearVelocity = Vector2.zero;

        if (cam != null && ghost != null)
        {
            yield return Pan(cam.transform, ghost.transform.position, panToGhostSeconds);
            yield return new WaitForSeconds(holdBeforeShrink);

            // Light swells on the ghost and the lamps flare while it shrinks.
            var lightGo = new GameObject("WinLight");
            lightGo.transform.position = ghost.transform.position;
            var light = lightGo.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = ghostLightColor;
            light.pointLightOuterRadius = ghostLightRadius;
            light.intensity = 0f;

            StartCoroutine(ghost.ShrinkInLight(shrinkSeconds));

            float t = 0f;
            while (t < shrinkSeconds)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / shrinkSeconds);
                float swell = Mathf.Sin(k * Mathf.PI); // up then back down
                light.intensity = ghostLightIntensity * swell;
                foreach (BossLamp lamp in lamps)
                    if (lamp != null) lamp.SetFlare(Mathf.Lerp(1f, lampFlare, swell));
                yield return null;
            }

            foreach (BossLamp lamp in lamps)
                if (lamp != null) lamp.SetFlare(1f);
            Destroy(lightGo);

            yield return new WaitForSeconds(holdAfterShrink);

            if (player != null)
                yield return Pan(cam.transform, player.transform.position, panBackSeconds);
        }

        if (controller != null) controller.enabled = true;

        if (winScreen != null)
            winScreen.Show();
    }

    private IEnumerator Pan(Transform cam, Vector3 target, float seconds)
    {
        Vector3 start = cam.position;
        Vector3 end = new Vector3(target.x, target.y, start.z);
        float t = 0f;
        while (t < seconds)
        {
            t += Time.deltaTime;
            cam.position = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, t / seconds));
            yield return null;
        }
        cam.position = end;
    }
}
