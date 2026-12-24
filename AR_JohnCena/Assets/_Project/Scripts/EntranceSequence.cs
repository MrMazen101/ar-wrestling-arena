using System.Collections;
using UnityEngine;

/// <summary>
/// The 8 second show. One Coroutine runs the steps in order and waits between them.
/// </summary>
public class EntranceSequence : MonoBehaviour
{
    [Header("Other scripts")]
    public ArenaLighting arenaLighting;
    public ArenaAudioManager audioManager;
    public CrowdController crowdController;
    public ArenaInteraction arenaInteraction;

    [Header("Effects")]
    public GameObject championDisplay;
    public GameObject wrestler;             // NILE FALCON, the moving 3D wrestler
    public ParticleSystem[] smoke;
    public ParticleSystem[] sparks;
    public ParticleSystem confetti;
    public ParticleSystem dust;

    /// <summary>True while the timeline is running.</summary>
    public bool IsPlaying { get; private set; }

    private Coroutine timeline;

    /// <summary>Starts the show from the beginning. Also used by the Replay button.</summary>
    public void Play()
    {
        Cancel();                           // never let two shows run together
        timeline = StartCoroutine(RunTimeline());
    }

    /// <summary>Stops the show safely and removes all particles.</summary>
    public void Cancel()
    {
        if (timeline != null) StopCoroutine(timeline);
        timeline = null;
        IsPlaying = false;
        audioManager.StopEffects();
        StopAndClear(smoke);
        StopAndClear(sparks);
        confetti.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        arenaLighting.StopCameraFlashes();
    }

    /// <summary>Goes straight to the finished arena, for a short loss of tracking.</summary>
    public void SkipToInteractive()
    {
        Cancel();
        championDisplay.SetActive(true);
        wrestler.SetActive(true);
        arenaLighting.ShowFullArena();
        EnterInteractiveMode();
    }

    // A Coroutine can pause with "yield return" and continue later without freezing the app.
    private IEnumerator RunTimeline()
    {
        IsPlaying = true;

        // 0 - 1 s: dark arena, low crowd, small LED lights.
        championDisplay.SetActive(false);
        wrestler.SetActive(false);
        arenaLighting.StartDark();
        crowdController.SetIntensity(0.15f);
        audioManager.SetCrowdLevel(0.25f);
        yield return new WaitForSeconds(1f);

        // 1 - 3 s: spotlights sweep, crowd wakes up, LED screens and smoke start.
        arenaLighting.StartSpotlights();
        arenaLighting.TurnOnScreens();
        crowdController.SetIntensity(0.55f);
        audioManager.SetCrowdLevel(0.6f);
        audioManager.PlayWhoosh();
        PlayAll(smoke);
        dust.Play();
        yield return new WaitForSeconds(0.6f);
        audioManager.PlayEntrance();        // this sound builds up for 1.4 s, then hits at second 3
        yield return new WaitForSeconds(1.4f);

        // 3 - 5 s: the name appears, sparks fly, the champion display is revealed.
        arenaLighting.RevealName();
        PlayAll(sparks);
        audioManager.PlaySparks();
        yield return new WaitForSeconds(0.8f);
        arenaLighting.LightTheRing();
        championDisplay.SetActive(true);
        yield return new WaitForSeconds(1.2f);

        // 5 - 8 s: the biggest cheer, camera flashes, confetti, all lights, then the bell.
        crowdController.SetIntensity(1f);
        audioManager.SetCrowdLevel(0.9f);
        audioManager.PlayCheer();
        arenaLighting.StartCameraFlashes();
        arenaLighting.ShowFullArena();
        confetti.Play();
        wrestler.SetActive(true);           // he jumps into the ring
        yield return new WaitForSeconds(2f);
        audioManager.PlayBell();
        arenaInteraction.OnBell();
        audioManager.PlayApplause();
        yield return new WaitForSeconds(1f);

        EnterInteractiveMode();
    }

    // After the show the arena stays alive, but calmer, so the presenter can speak.
    private void EnterInteractiveMode()
    {
        IsPlaying = false;
        timeline = null;
        crowdController.SetIntensity(0.35f);
        audioManager.SetCrowdLevel(0.3f);
        arenaLighting.StopCameraFlashes();
        if (!dust.isPlaying) dust.Play();
        if (!smoke[0].isPlaying) PlayAll(smoke);
    }

    private void PlayAll(ParticleSystem[] systems)
    {
        for (int i = 0; i < systems.Length; i++) systems[i].Play();
    }

    private void StopAndClear(ParticleSystem[] systems)
    {
        for (int i = 0; i < systems.Length; i++)
            systems[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
}
