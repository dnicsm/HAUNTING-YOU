using UnityEngine;

// Put on a GameObject with a trigger Collider2D (e.g. the boss room).
// When the player enters, music/ambience switch to this zone's tracks;
// when they leave, the Sound Library defaults come back.
[RequireComponent(typeof(Collider2D))]
public class MusicZone : MonoBehaviour
{
    [SerializeField] private SoundLibrary.LoopTrack music = new SoundLibrary.LoopTrack();
    [SerializeField] private SoundLibrary.LoopTrack ambience = new SoundLibrary.LoopTrack { volume = 0.5f };
    [Tooltip("If off, that track is left as it is when entering this zone.")]
    [SerializeField] private bool overrideMusic = true;
    [SerializeField] private bool overrideAmbience = true;

    private void Reset() => GetComponent<Collider2D>().isTrigger = true;

    private static bool IsPlayer(Collider2D other) =>
        other.GetComponentInParent<PlayerHealth>() != null;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsPlayer(other)) return;
        if (overrideMusic) AudioManager.PlayMusic(music.clip, music.volume);
        if (overrideAmbience) AudioManager.PlayAmbience(ambience.clip, ambience.volume);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!IsPlayer(other)) return;
        AudioManager.RestoreDefaults();
    }
}
