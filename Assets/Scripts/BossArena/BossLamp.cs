using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// A lamp in the boss hall. During the boss fight the player walks up to it
// and presses E to light it. The boss's Extinguishing Gust can blow it out again.
[RequireComponent(typeof(Collider2D))]
public class BossLamp : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Light2D lampLight;
    [SerializeField] private SpriteRenderer lampSprite;
    [SerializeField] private InteractionPrompt prompt;

    [Header("Interaction")]
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [SerializeField] private string promptMessage = "[E] Light the lamp";

    [Header("Look")]
    [SerializeField] private Color litColor = Color.white;
    [SerializeField] private Color unlitColor = new Color(0.35f, 0.35f, 0.4f, 1f);
    [SerializeField] private float litIntensity = 0.9f;

    public bool IsLit { get; private set; }

    // Fired whenever this lamp is lit or blown out.
    public event Action<BossLamp> OnChanged;

    private bool interactable;
    private bool playerInRange;

    private void Awake()
    {
        if (lampLight == null) lampLight = GetComponentInChildren<Light2D>(true);
        if (lampSprite == null) lampSprite = GetComponentInChildren<SpriteRenderer>();

        GetComponent<Collider2D>().isTrigger = true;
        ApplyLook();
    }

    private void Update()
    {
        if (!interactable || IsLit || !playerInRange)
            return;

        if (Input.GetKeyDown(interactKey))
            Light();
    }

    // Hidden in the hall until the boss fight starts.
    public void SetVisible(bool visible)
    {
        if (lampSprite != null) lampSprite.enabled = visible;
        if (!visible && lampLight != null) lampLight.enabled = false;
        GetComponent<Collider2D>().enabled = visible;
        if (!visible) { playerInRange = false; RefreshPrompt(); }
    }

    // Lamps only accept input while the boss fight is running.
    public void SetInteractable(bool value)
    {
        interactable = value;
        RefreshPrompt();
    }

    public void Light()
    {
        if (IsLit) return;

        IsLit = true;
        ApplyLook();
        RefreshPrompt();
        AudioManager.Play(Sfx.LampLit, transform.position);
        OnChanged?.Invoke(this);
    }

    public void Extinguish()
    {
        if (!IsLit) return;

        IsLit = false;
        ApplyLook();
        RefreshPrompt();
        OnChanged?.Invoke(this);
    }

    // Puts the lamp back to unlit without raising events (fight reset).
    public void ResetLamp()
    {
        IsLit = false;
        ApplyLook();
        RefreshPrompt();
    }

    // Brightness multiplier used by the win cutscene (1 = normal).
    public void SetFlare(float multiplier)
    {
        if (lampLight != null)
            lampLight.intensity = litIntensity * multiplier;
    }

    private void ApplyLook()
    {
        if (lampLight != null)
        {
            lampLight.enabled = IsLit;
            lampLight.intensity = litIntensity;
        }

        if (lampSprite != null)
            lampSprite.color = IsLit ? litColor : unlitColor;
    }

    private void RefreshPrompt()
    {
        if (prompt == null) return;

        if (interactable && !IsLit && playerInRange)
            prompt.Show(promptMessage);
        else
            prompt.Hide();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        playerInRange = true;
        RefreshPrompt();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        playerInRange = false;
        RefreshPrompt();
    }
}
