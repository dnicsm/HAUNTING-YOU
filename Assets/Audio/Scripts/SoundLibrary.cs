using System;
using System.Collections.Generic;
using UnityEngine;

// Holds one slot per Sfx event plus the default music and ambience.
// Empty slots are silent, so clips can be dragged in at any time.
[CreateAssetMenu(fileName = "SoundLibrary", menuName = "Audio/Sound Library")]
public class SoundLibrary : ScriptableObject
{
    [Serializable]
    public class SfxSlot
    {
        [HideInInspector] public string name;
        public Sfx id;
        [Tooltip("One clip is picked at random each time. Leave empty for silence.")]
        public AudioClip[] clips = Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float volume = 1f;
        [Tooltip("Random pitch offset, e.g. 0.1 plays between 0.9 and 1.1.")]
        [Range(0f, 0.5f)] public float pitchVariance = 0.05f;
        [Tooltip("Minimum seconds between plays of this sound (stops spam, e.g. footsteps).")]
        [Min(0f)] public float cooldown = 0f;
        [Tooltip("0 = flat 2D, 1 = fully positional.")]
        [Range(0f, 1f)] public float spatialBlend = 0f;
    }

    [Serializable]
    public class LoopTrack
    {
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 0.6f;
    }

    [Header("Default background audio")]
    public LoopTrack defaultMusic = new LoopTrack();
    public LoopTrack defaultAmbience = new LoopTrack { volume = 0.5f };
    [Tooltip("Played by AudioManager.PlayBossMusic() when the boss fight starts.")]
    public LoopTrack bossMusic = new LoopTrack();

    [Header("Sound effects (one slot per event)")]
    public List<SfxSlot> slots = new List<SfxSlot>();

    private Dictionary<Sfx, SfxSlot> lookup;

    public SfxSlot Get(Sfx id)
    {
        if (lookup == null) BuildLookup();
        lookup.TryGetValue(id, out var slot);
        return slot;
    }

    private void BuildLookup()
    {
        lookup = new Dictionary<Sfx, SfxSlot>();
        foreach (var s in slots)
            if (s != null) lookup[s.id] = s;
    }

    private void OnEnable() => lookup = null;

    // Keeps exactly one slot for every Sfx value, adding new ones automatically.
    private void OnValidate() => SyncSlots();

    public void SyncSlots()
    {
        var existing = new HashSet<Sfx>();
        slots.RemoveAll(s => s == null || !Enum.IsDefined(typeof(Sfx), s.id) || !existing.Add(s.id));
        foreach (Sfx id in Enum.GetValues(typeof(Sfx)))
            if (!existing.Contains(id))
                slots.Add(new SfxSlot { id = id });
        slots.Sort((a, b) => ((int)a.id).CompareTo((int)b.id));
        foreach (var s in slots) s.name = s.id.ToString();
        lookup = null;
    }
}
