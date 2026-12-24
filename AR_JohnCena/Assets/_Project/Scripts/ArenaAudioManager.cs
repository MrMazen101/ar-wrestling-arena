using UnityEngine;

/// <summary>
/// Plays every sound. There are four AudioSources: crowd, bell, entrance and effects.
/// Each source has one job, so the same kind of sound never overlaps with itself.
/// </summary>
public class ArenaAudioManager : MonoBehaviour
{
    [Header("Audio sources")]
    public AudioSource crowdSource;
    public AudioSource bellSource;
    public AudioSource entranceSource;
    public AudioSource effectsSource;
    [Tooltip("Outside ArenaRoot, so buttons still click while the arena is hidden.")]
    public AudioSource buttonSource;

    [Header("Sound files")]
    public AudioClip crowdAmbience;
    public AudioClip crowdCheer;
    public AudioClip applause;
    public AudioClip ringBell;
    public AudioClip entranceWhoosh;
    public AudioClip sparksFirework;
    public AudioClip buttonClick;
    public AudioClip entranceSting;
    [Tooltip("Optional. Put your own licensed music here and it replaces the entrance sting.")]
    public AudioClip customEntranceMusic;

    [Header("Volume")]
    [Range(0f, 1f)] public float masterVolume = 0.8f;
    public float crowdChangeSpeed = 0.7f;

    public bool IsMuted { get; private set; }

    private float crowdNow, crowdWanted;    // crowd volume moves smoothly
    private float fadeNow = 1f, fadeWanted = 1f, fadeSpeed = 4f;    // used when tracking is lost

    private void Update()
    {
        crowdNow = Mathf.MoveTowards(crowdNow, crowdWanted, crowdChangeSpeed * Time.deltaTime);
        fadeNow = Mathf.MoveTowards(fadeNow, fadeWanted, fadeSpeed * Time.deltaTime);
        ApplyVolumes();
    }

    private void ApplyVolumes()
    {
        float volume = masterVolume * fadeNow;
        crowdSource.volume = crowdNow * volume;
        bellSource.volume = 0.9f * volume;
        entranceSource.volume = 1f * volume;
        effectsSource.volume = 0.8f * volume;
    }

    // ---------- Crowd ----------

    /// <summary>Starts the looping crowd sound if it is not already playing.</summary>
    public void StartCrowd()
    {
        fadeNow = fadeWanted = 1f;
        crowdNow = 0f;
        crowdSource.clip = crowdAmbience;
        crowdSource.loop = true;
        if (!crowdSource.isPlaying) crowdSource.Play();
    }

    public void SetCrowdLevel(float level) { crowdWanted = Mathf.Clamp01(level); }

    // ---------- One-shot sounds ----------

    // Play() restarts the source, so pressing Bell quickly does not stack ten bells.
    public void PlayBell() { bellSource.clip = ringBell; bellSource.Play(); }

    public void PlayEntrance()
    {
        entranceSource.clip = customEntranceMusic != null ? customEntranceMusic : entranceSting;
        entranceSource.Play();
    }

    // PlayOneShot lets different short effects (cheer, sparks, applause) sound together.
    public void PlayWhoosh() { effectsSource.PlayOneShot(entranceWhoosh, 0.7f); }
    public void PlaySparks() { effectsSource.PlayOneShot(sparksFirework, 0.8f); }
    public void PlayApplause() { effectsSource.PlayOneShot(applause, 0.6f); }
    public void PlayButtonClick() { buttonSource.PlayOneShot(buttonClick, 0.6f); }

    public void PlayCheer()
    {
        effectsSource.Stop();               // stop the old cheer first
        effectsSource.PlayOneShot(crowdCheer, 1f);
    }

    // ---------- Mute, fade and stop ----------

    /// <summary>Switches the sound on or off. Returns true when muted.</summary>
    public bool ToggleMute()
    {
        IsMuted = !IsMuted;
        crowdSource.mute = bellSource.mute = entranceSource.mute = IsMuted;
        effectsSource.mute = buttonSource.mute = IsMuted;
        return IsMuted;
    }

    /// <summary>Makes everything silent in the given number of seconds.</summary>
    public void FadeOut(float seconds)
    {
        fadeWanted = 0f;
        fadeSpeed = 1f / Mathf.Max(0.05f, seconds);
    }

    public void FadeIn() { fadeWanted = 1f; fadeSpeed = 4f; }

    public void StopEffects()
    {
        bellSource.Stop();
        entranceSource.Stop();
        effectsSource.Stop();
    }

    public void StopAll()
    {
        StopEffects();
        crowdSource.Stop();
    }
}
