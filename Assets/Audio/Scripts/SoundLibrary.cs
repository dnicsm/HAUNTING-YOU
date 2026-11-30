using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "SoundLibrary", menuName = "Audio/Sound Library")]
public class SoundLibrary : ScriptableObject
{
    [Serializable]
    public class SfxSlot
    {
        [HideInInspector] public string name;
        public Sfx id;
        public AudioClip[] clips = Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float volume = 1f;
        [Range(0f, 0.5f)] public float pitchVariance = 0.05f;
        [Min(0f)] public float cooldown = 0f;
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
