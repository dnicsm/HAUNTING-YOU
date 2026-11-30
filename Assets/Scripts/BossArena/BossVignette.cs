using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Dark edges around the screen during the boss fight.
// Builds its own soft radial texture, so it needs no image asset.
// Put it on a full-screen RawImage on the HUD canvas.
[RequireComponent(typeof(RawImage))]
public class BossVignette : MonoBehaviour
{
    [SerializeField] private Color tint = new Color(0.05f, 0f, 0.08f, 1f);
    [Tooltip("How far in from the edges the darkness starts (0 = edges only, 1 = whole screen).")]
    [SerializeField, Range(0f, 1f)] private float innerRadius = 0.45f;
    [SerializeField, Range(0f, 1f)] private float maxAlpha = 0.85f;
    [SerializeField] private float fadeSeconds = 1.2f;
    [SerializeField] private float pulseAlpha = 1f;
    [SerializeField] private float pulseSeconds = 0.8f;

    private RawImage image;
    private float baseAlpha;
    private Coroutine fadeRoutine;

    private void Awake()
    {
        image = GetComponent<RawImage>();
        image.texture = BuildTexture(128);
        image.raycastTarget = false;
        SetAlpha(0f);
    }

    public void FadeIn() => FadeTo(maxAlpha);
    public void FadeOut() => FadeTo(0f);

    // Brief stronger darkening, used when the Gust blows a lamp out.
    public void Pulse()
    {
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(PulseRoutine());
    }

    private void FadeTo(float target)
    {
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeRoutine(target, fadeSeconds));
    }

    private IEnumerator FadeRoutine(float target, float seconds)
    {
        float start = baseAlpha;
        float t = 0f;
        while (t < seconds)
        {
            t += Time.deltaTime;
            SetAlpha(Mathf.Lerp(start, target, t / seconds));
            yield return null;
        }
        SetAlpha(target);
    }

    private IEnumerator PulseRoutine()
    {
        float resting = maxAlpha;
        yield return FadeRoutine(pulseAlpha, pulseSeconds * 0.25f);
        yield return FadeRoutine(resting, pulseSeconds * 0.75f);
    }

    private void SetAlpha(float a)
    {
        baseAlpha = a;
        Color c = tint;
        c.a = a;
        image.color = c;
        image.enabled = a > 0.001f;
    }

    private Texture2D BuildTexture(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float v = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(u * u + v * v) / 1.4142f;
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(innerRadius * 0.7f, 1f, d));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }

        tex.Apply();
        return tex;
    }
}
