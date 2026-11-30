using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

// Central audio player. Call AudioManager.Play(Sfx.PlayerHurt) from anywhere.
// Calls are safe even when no AudioManager is in the scene or a slot is empty.
// Master volume is AudioListener.volume (set by the Options menu); this adds
// a separate SFX volume on top, saved between sessions.
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    public const string SfxVolumeKey = "options.sfxVolume";

    [SerializeField] private SoundLibrary library;

    [Header("Mixer groups (optional)")]
    [SerializeField] private AudioMixerGroup sfxGroup;
    [SerializeField] private AudioMixerGroup musicGroup;
    [SerializeField] private AudioMixerGroup ambienceGroup;

    [Header("Settings")]
    [SerializeField, Min(1)] private int sfxVoices = 12;
    [SerializeField, Min(0f)] private float fadeSeconds = 1.5f;

    public SoundLibrary Library => library;
    public float SfxVolume { get; private set; } = 1f;

    private readonly List<AudioSource> sfxPool = new List<AudioSource>();
    private readonly Dictionary<Sfx, float> lastPlayed = new Dictionary<Sfx, float>();
    private int nextVoice;

    private AudioSource musicSource;
    private AudioSource ambienceSource;
    private float musicTarget, ambienceTarget;
    private Coroutine musicFade, ambienceFade;

    // ---------- Static API ----------

    public static void Play(Sfx id) => Instance?.PlayInternal(id, null);
    public static void Play(Sfx id, Vector3 position) => Instance?.PlayInternal(id, position);

    public static void PlayMusic(AudioClip clip, float volume) => Instance?.Crossfade(true, clip, volume);
    public static void PlayAmbience(AudioClip clip, float volume) => Instance?.Crossfade(false, clip, volume);

    public static void RestoreDefaults()
    {
        if (Instance == null || Instance.library == null) return;
        var lib = Instance.library;
        PlayMusic(lib.defaultMusic.clip, lib.defaultMusic.volume);
        PlayAmbience(lib.defaultAmbience.clip, lib.defaultAmbience.volume);
    }

    // Switch to the Sound Library's boss music. Call RestoreDefaults() when the fight ends.
    public static void PlayBossMusic()
    {
        if (Instance == null || Instance.library == null) return;
        var boss = Instance.library.bossMusic;
        if (boss.clip != null) PlayMusic(boss.clip, boss.volume);
    }

    public static void SetSfxVolume(float value)
    {
        value = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(SfxVolumeKey, value);
        PlayerPrefs.Save();
        if (Instance != null) Instance.SfxVolume = value;
    }

    // ---------- Music volume (Options > Music slider) ----------

    public const string MusicVolumeKey = "options.musicVolume";

    public static float MusicVolume => PlayerPrefs.GetFloat(MusicVolumeKey, 1f);

    public static void SetMusicVolume(float value)
    {
        PlayerPrefs.SetFloat(MusicVolumeKey, Mathf.Clamp01(value));
        PlayerPrefs.Save();
        if (Instance != null) Instance.ApplyMusicVolume();
    }

    private void ApplyMusicVolume()
    {
        float v = MusicVolume;
        if (musicSource != null && musicFade == null) musicSource.volume = musicTarget * v;
        if (ambienceSource != null && ambienceFade == null) ambienceSource.volume = ambienceTarget * v;
    }

    public static float GetSfxVolume() =>
        Instance != null ? Instance.SfxVolume : PlayerPrefs.GetFloat(SfxVolumeKey, 1f);

    // ---------- Lifecycle ----------

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        if (transform.parent == null) DontDestroyOnLoad(gameObject);

        SfxVolume = PlayerPrefs.GetFloat(SfxVolumeKey, 1f);

        for (int i = 0; i < sfxVoices; i++)
            sfxPool.Add(CreateSource($"SFX {i}", sfxGroup, false));
        musicSource = CreateSource("Music", musicGroup, true);
        ambienceSource = CreateSource("Ambience", ambienceGroup, true);
        ApplyMusicMute();
    }

    // ---------- Music on/off (Options > BGM toggle) ----------

    public const string MusicEnabledKey = "options.musicEnabled";

    public static bool MusicEnabled => PlayerPrefs.GetInt(MusicEnabledKey, 1) == 1;

    public static void SetMusicEnabled(bool on)
    {
        PlayerPrefs.SetInt(MusicEnabledKey, on ? 1 : 0);
        PlayerPrefs.Save();
        if (Instance != null) Instance.ApplyMusicMute();
    }

    private void ApplyMusicMute()
    {
        bool mute = !MusicEnabled;
        if (musicSource != null) musicSource.mute = mute;
        if (ambienceSource != null) ambienceSource.mute = mute;
    }

    private void Start() => RestoreDefaults();

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private AudioSource CreateSource(string sourceName, AudioMixerGroup group, bool loop)
    {
        var go = new GameObject(sourceName);
        go.transform.SetParent(transform, false);
        var src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = loop;
        src.outputAudioMixerGroup = group;
        src.ignoreListenerPause = true; // menu sounds still play while paused
        return src;
    }

    // ---------- SFX ----------

    private void PlayInternal(Sfx id, Vector3? position)
    {
        if (library == null) return;
        var slot = library.Get(id);
        if (slot == null || slot.clips == null || slot.clips.Length == 0) return;

        var clip = slot.clips[Random.Range(0, slot.clips.Length)];
        if (clip == null) return;

        if (slot.cooldown > 0f)
        {
            if (lastPlayed.TryGetValue(id, out var t) && Time.unscaledTime - t < slot.cooldown) return;
            lastPlayed[id] = Time.unscaledTime;
        }

        var src = NextVoice();
        src.transform.position = position ?? transform.position;
        src.spatialBlend = position.HasValue ? slot.spatialBlend : 0f;
        src.pitch = 1f + Random.Range(-slot.pitchVariance, slot.pitchVariance);
        src.clip = clip;
        src.volume = slot.volume * SfxVolume;
        src.Play();
    }

    private AudioSource NextVoice()
    {
        // Prefer an idle voice; otherwise steal the oldest one.
        for (int i = 0; i < sfxPool.Count; i++)
        {
            var s = sfxPool[(nextVoice + i) % sfxPool.Count];
            if (!s.isPlaying)
            {
                nextVoice = (nextVoice + i + 1) % sfxPool.Count;
                return s;
            }
        }
        var stolen = sfxPool[nextVoice];
        nextVoice = (nextVoice + 1) % sfxPool.Count;
        return stolen;
    }

    // ---------- Music / ambience ----------

    private void Crossfade(bool music, AudioClip clip, float volume)
    {
        var src = music ? musicSource : ambienceSource;
        if (src == null) return;
        float scaled = volume * MusicVolume; // Options > Music volume
        if (src.clip == clip && src.isPlaying)
        {
            if (music) musicTarget = volume; else ambienceTarget = volume;
            src.volume = scaled;
            return;
        }

        if (music)
        {
            if (musicFade != null) StopCoroutine(musicFade);
            musicTarget = volume;
            musicFade = StartCoroutine(FadeTo(src, clip, scaled, true));
        }
        else
        {
            if (ambienceFade != null) StopCoroutine(ambienceFade);
            ambienceTarget = volume;
            ambienceFade = StartCoroutine(FadeTo(src, clip, scaled, false));
        }
    }

    private IEnumerator FadeTo(AudioSource src, AudioClip clip, float target, bool music)
    {
        yield return FadeRoutine(src, clip, target);
        if (music) musicFade = null; else ambienceFade = null;
        ApplyMusicVolume();
    }

    private IEnumerator FadeRoutine(AudioSource src, AudioClip clip, float target)
    {
        float half = fadeSeconds * 0.5f;
        if (src.isPlaying && half > 0f)
        {
            float start = src.volume;
            for (float t = 0f; t < half; t += Time.unscaledDeltaTime)
            {
                src.volume = Mathf.Lerp(start, 0f, t / half);
                yield return null;
            }
        }
        src.Stop();
        src.clip = clip;
        if (clip == null) yield break;

        src.volume = 0f;
        src.Play();
        if (half <= 0f) { src.volume = target; yield break; }
        for (float t = 0f; t < half; t += Time.unscaledDeltaTime)
        {
            src.volume = Mathf.Lerp(0f, target, t / half);
            yield return null;
        }
        src.volume = target;
    }
}
