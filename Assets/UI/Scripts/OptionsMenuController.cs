using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// Options panel: master volume, brightness (gamma), resolution and fullscreen.
/// Settings are saved in PlayerPrefs and applied on startup, even if the panel
/// is never opened.
///
/// Master volume: AudioListener.volume (0..1), PlayerPrefs key "options.masterVolume".
/// SFX volume: AudioManager.SetSfxVolume (0..1), PlayerPrefs key "options.sfxVolume".
/// </summary>
public class OptionsMenuController : MonoBehaviour
{
    public const string MasterVolumeKey = "options.masterVolume";
    public const string BrightnessKey = "options.brightness";
    public const string ResolutionKey = "options.resolution";
    public const string FullscreenKey = "options.fullscreen";

    [Header("Panel")]
    [SerializeField] private CanvasGroup optionsPanel;

    [Header("Controls")]
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private TMP_Text masterVolumeValue;
    [SerializeField] private Slider sfxVolumeSlider;
    [SerializeField] private TMP_Text sfxVolumeValue;
    [SerializeField] private Slider brightnessSlider;
    [SerializeField] private TMP_Text brightnessValue;
    [SerializeField] private TMP_Dropdown resolutionDropdown;
    [SerializeField] private Toggle fullscreenToggle;
    [SerializeField] private Button replayTutorialButton;
    [SerializeField] private Button backButton;

    [Header("Brightness")]
    [Tooltip("Global Volume whose Lift Gamma Gain override is driven by the brightness slider.")]
    [SerializeField] private Volume brightnessVolume;
    [Tooltip("Gamma offset at slider min / max. 0 is neutral.")]
    [SerializeField] private float minGamma = -0.5f;
    [SerializeField] private float maxGamma = 0.5f;

    [Header("Tutorial")]
    [SerializeField] private TutorialController tutorial;

    public bool IsOpen { get; private set; }

    private LiftGammaGain liftGammaGain;
    private readonly List<Resolution> resolutions = new List<Resolution>();
    private Action onClosed;

    private void Awake()
    {
        UITweens.HideImmediate(optionsPanel);
        SetupBrightness();
        SetupResolutions();
        LoadAndApply();

        if (masterVolumeSlider) masterVolumeSlider.onValueChanged.AddListener(SetMasterVolume);
        if (sfxVolumeSlider) sfxVolumeSlider.onValueChanged.AddListener(SetSfxVolume);
        if (brightnessSlider) brightnessSlider.onValueChanged.AddListener(SetBrightness);
        if (resolutionDropdown) resolutionDropdown.onValueChanged.AddListener(SetResolution);
        if (fullscreenToggle) fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
        if (replayTutorialButton) replayTutorialButton.onClick.AddListener(ReplayTutorial);
        if (backButton) backButton.onClick.AddListener(Close);
    }

    private void Start()
    {
        // Brightness needs post-processing on the main camera. Turn it on at
        // runtime so the gameplay scene doesn't have to be edited.
        if (Camera.main != null &&
            Camera.main.TryGetComponent(out UniversalAdditionalCameraData cameraData))
        {
            cameraData.renderPostProcessing = true;
        }
    }

    // ---------- Open / close ----------

    public void Open(Action onClosed = null)
    {
        this.onClosed = onClosed;
        IsOpen = true;
        UITweens.ShowPanel(optionsPanel);

        if (masterVolumeSlider && UnityEngine.EventSystems.EventSystem.current)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(masterVolumeSlider.gameObject);
    }

    public void Close()
    {
        if (!IsOpen) return;

        IsOpen = false;
        PlayerPrefs.Save();
        UITweens.HidePanel(optionsPanel);

        var callback = onClosed;
        onClosed = null;
        callback?.Invoke();
    }

    public void CloseImmediate()
    {
        IsOpen = false;
        onClosed = null;
        PlayerPrefs.Save();
        UITweens.HideImmediate(optionsPanel);
    }

    // ---------- Settings ----------

    private void LoadAndApply()
    {
        float volume = PlayerPrefs.GetFloat(MasterVolumeKey, 1f);
        float sfxVolume = AudioManager.GetSfxVolume();
        float brightness = PlayerPrefs.GetFloat(BrightnessKey, 0.5f);
        bool fullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
        int resIndex = PlayerPrefs.GetInt(ResolutionKey, CurrentResolutionIndex());
        resIndex = Mathf.Clamp(resIndex, 0, Mathf.Max(0, resolutions.Count - 1));

        if (masterVolumeSlider) masterVolumeSlider.SetValueWithoutNotify(volume);
        if (sfxVolumeSlider) sfxVolumeSlider.SetValueWithoutNotify(sfxVolume);
        if (brightnessSlider) brightnessSlider.SetValueWithoutNotify(brightness);
        if (fullscreenToggle) fullscreenToggle.SetIsOnWithoutNotify(fullscreen);
        if (resolutionDropdown) resolutionDropdown.SetValueWithoutNotify(resIndex);

        ApplyMasterVolume(volume);
        ShowSfxVolume(sfxVolume);
        ApplyBrightness(brightness);
        // Resolution and fullscreen are left as the player last set them; the
        // OS/player settings already restore those between launches.
    }

    public void SetMasterVolume(float value)
    {
        PlayerPrefs.SetFloat(MasterVolumeKey, value);
        ApplyMasterVolume(value);
    }

    private void ApplyMasterVolume(float value)
    {
        AudioListener.volume = Mathf.Clamp01(value);
        if (masterVolumeValue) masterVolumeValue.text = Mathf.RoundToInt(value * 100f) + "%";
    }

    public void SetSfxVolume(float value)
    {
        AudioManager.SetSfxVolume(value);
        ShowSfxVolume(value);
    }

    private void ShowSfxVolume(float value)
    {
        if (sfxVolumeValue) sfxVolumeValue.text = Mathf.RoundToInt(value * 100f) + "%";
    }

    public void SetBrightness(float value)
    {
        PlayerPrefs.SetFloat(BrightnessKey, value);
        ApplyBrightness(value);
    }

    private void ApplyBrightness(float value)
    {
        if (liftGammaGain != null)
        {
            float gamma = Mathf.Lerp(minGamma, maxGamma, value);
            liftGammaGain.gamma.Override(new Vector4(1f, 1f, 1f, gamma));
        }

        if (brightnessValue) brightnessValue.text = Mathf.RoundToInt(value * 100f) + "%";
    }

    public void SetResolution(int index)
    {
        if (index < 0 || index >= resolutions.Count) return;

        Resolution r = resolutions[index];
        Screen.SetResolution(r.width, r.height, Screen.fullScreenMode);
        PlayerPrefs.SetInt(ResolutionKey, index);
    }

    public void SetFullscreen(bool fullscreen)
    {
        Screen.fullScreenMode = fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        PlayerPrefs.SetInt(FullscreenKey, fullscreen ? 1 : 0);
    }

    public void ReplayTutorial()
    {
        PlayerPrefs.Save();
        if (tutorial != null) tutorial.ReplayFromOptions();
        else TutorialController.ResetCompletion();
    }

    // ---------- Setup ----------

    private void SetupBrightness()
    {
        if (brightnessVolume == null) return;

        // volume.profile makes a runtime copy so the profile asset isn't changed.
        VolumeProfile profile = brightnessVolume.profile;
        if (!profile.TryGet(out liftGammaGain))
            liftGammaGain = profile.Add<LiftGammaGain>(true);

        liftGammaGain.active = true;
    }

    private void SetupResolutions()
    {
        resolutions.Clear();
        var seen = new HashSet<string>();

        // Unique width x height, largest first.
        Resolution[] all = Screen.resolutions;
        for (int i = all.Length - 1; i >= 0; i--)
        {
            string key = all[i].width + "x" + all[i].height;
            if (seen.Add(key)) resolutions.Add(all[i]);
        }

        if (resolutions.Count == 0)
            resolutions.Add(Screen.currentResolution);

        if (resolutionDropdown == null) return;

        resolutionDropdown.ClearOptions();
        var labels = new List<string>();
        foreach (Resolution r in resolutions)
            labels.Add(r.width + " x " + r.height);
        resolutionDropdown.AddOptions(labels);
    }

    private int CurrentResolutionIndex()
    {
        for (int i = 0; i < resolutions.Count; i++)
        {
            if (resolutions[i].width == Screen.width && resolutions[i].height == Screen.height)
                return i;
        }
        return 0;
    }
}
