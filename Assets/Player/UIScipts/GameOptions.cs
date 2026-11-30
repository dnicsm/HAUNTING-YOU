using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Makes Nel's Options panel work: BGM on/off, SFX on/off, master volume and resolution.
// Settings are saved and applied again the next time the game starts.
// Opening and closing the panel is handled by MainMenuUI.
public class GameOptions : MonoBehaviour
{
    public const string MasterVolumeKey = "options.masterVolume";
    public const string SfxEnabledKey = "options.sfxEnabled";
    public const string ResolutionKey = "options.resolution";
    public const string SfxSliderKey = "options.sfxSlider";

    [Header("Controls")]
    [SerializeField] private Toggle bgmToggle;
    [SerializeField] private Toggle sfxToggle;
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private TMP_Text masterVolumeValue;
    [SerializeField] private TMP_Dropdown resolutionDropdown;
    [SerializeField] private Slider sfxVolumeSlider;
    [SerializeField] private TMP_Text sfxVolumeValue;
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private TMP_Text musicVolumeValue;

    private readonly List<Resolution> resolutions = new List<Resolution>();

    private void Awake()
    {
        BuildResolutionList();
        LoadAndApply();

        if (bgmToggle != null) bgmToggle.onValueChanged.AddListener(SetMusic);
        if (sfxToggle != null) sfxToggle.onValueChanged.AddListener(SetSfx);
        if (masterVolumeSlider != null) masterVolumeSlider.onValueChanged.AddListener(SetMasterVolume);
        if (resolutionDropdown != null) resolutionDropdown.onValueChanged.AddListener(SetResolution);
        if (sfxVolumeSlider != null) sfxVolumeSlider.onValueChanged.AddListener(SetSfxVolume);
        if (musicVolumeSlider != null) musicVolumeSlider.onValueChanged.AddListener(SetMusicVolume);
    }

    private void LoadAndApply()
    {
        float master = PlayerPrefs.GetFloat(MasterVolumeKey, 1f);
        bool sfxOn = PlayerPrefs.GetInt(SfxEnabledKey, 1) == 1;
        bool musicOn = AudioManager.MusicEnabled;

        float sfxVol = PlayerPrefs.GetFloat(SfxSliderKey, 1f);
        float musicVol = AudioManager.MusicVolume;

        AudioListener.volume = master;
        AudioManager.SetSfxVolume(sfxOn ? sfxVol : 0f);
        AudioManager.SetMusicEnabled(musicOn);
        AudioManager.SetMusicVolume(musicVol);

        InitSlider(sfxVolumeSlider, sfxVol, sfxVolumeValue);
        InitSlider(musicVolumeSlider, musicVol, musicVolumeValue);

        if (masterVolumeSlider != null)
        {
            masterVolumeSlider.minValue = 0f;
            masterVolumeSlider.maxValue = 1f;
            masterVolumeSlider.SetValueWithoutNotify(master);
        }
        UpdateVolumeLabel(master);

        if (bgmToggle != null) bgmToggle.SetIsOnWithoutNotify(musicOn);
        if (sfxToggle != null) sfxToggle.SetIsOnWithoutNotify(sfxOn);
    }

    private static void InitSlider(Slider slider, float value, TMP_Text label)
    {
        if (slider != null)
        {
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.SetValueWithoutNotify(value);
        }
        if (label != null) label.text = Mathf.RoundToInt(value * 100f).ToString();
    }

    public void SetSfxVolume(float value)
    {
        value = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(SfxSliderKey, value);
        PlayerPrefs.Save();
        bool sfxOn = PlayerPrefs.GetInt(SfxEnabledKey, 1) == 1;
        AudioManager.SetSfxVolume(sfxOn ? value : 0f);
        if (sfxVolumeValue != null) sfxVolumeValue.text = Mathf.RoundToInt(value * 100f).ToString();
    }

    public void SetMusicVolume(float value)
    {
        value = Mathf.Clamp01(value);
        AudioManager.SetMusicVolume(value);
        if (musicVolumeValue != null) musicVolumeValue.text = Mathf.RoundToInt(value * 100f).ToString();
    }

    public void SetMusic(bool on)
    {
        AudioManager.SetMusicEnabled(on);
        AudioManager.Play(Sfx.UIClick);
    }

    public void SetSfx(bool on)
    {
        PlayerPrefs.SetInt(SfxEnabledKey, on ? 1 : 0);
        PlayerPrefs.Save();
        AudioManager.SetSfxVolume(on ? PlayerPrefs.GetFloat(SfxSliderKey, 1f) : 0f);
        AudioManager.Play(Sfx.UIClick);
    }

    public void SetMasterVolume(float value)
    {
        value = Mathf.Clamp01(value);
        AudioListener.volume = value;
        PlayerPrefs.SetFloat(MasterVolumeKey, value);
        PlayerPrefs.Save();
        UpdateVolumeLabel(value);
    }

    private void UpdateVolumeLabel(float value)
    {
        if (masterVolumeValue != null)
            masterVolumeValue.text = Mathf.RoundToInt(value * 100f).ToString();
    }

    // ---------- Resolution ----------

    private void BuildResolutionList()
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

        if (resolutionDropdown == null) return;

        resolutionDropdown.ClearOptions();
        var labels = new List<string>();
        foreach (Resolution r in resolutions) labels.Add(r.width + " x " + r.height);
        resolutionDropdown.AddOptions(labels);

        int saved = PlayerPrefs.GetInt(ResolutionKey, -1);
        int current = saved >= 0 && saved < resolutions.Count ? saved : IndexOfCurrent();
        resolutionDropdown.SetValueWithoutNotify(current);
        resolutionDropdown.RefreshShownValue();
    }

    private int IndexOfCurrent()
    {
        for (int i = 0; i < resolutions.Count; i++)
            if (resolutions[i].width == Screen.width && resolutions[i].height == Screen.height)
                return i;
        return 0;
    }

    public void SetResolution(int index)
    {
        if (index < 0 || index >= resolutions.Count) return;

        Resolution r = resolutions[index];
        Screen.SetResolution(r.width, r.height, Screen.fullScreenMode);
        PlayerPrefs.SetInt(ResolutionKey, index);
        PlayerPrefs.Save();
        AudioManager.Play(Sfx.UIClick);
    }
}
