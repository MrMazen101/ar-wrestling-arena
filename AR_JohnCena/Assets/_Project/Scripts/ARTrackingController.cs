using System.Collections;
using UnityEngine;
using Vuforia;

/// <summary>
/// Listens to Vuforia. When the printed card is seen it shows the arena,
/// and when the card is gone it hides the arena again.
/// This script sits on the ImageTarget object.
/// </summary>
public class ARTrackingController : MonoBehaviour
{
    [Header("What we show and hide")]
    public GameObject arenaRoot;

    [Header("Other scripts")]
    public EntranceSequence entranceSequence;
    public ArenaAudioManager audioManager;
    public ArenaController arenaController;
    public UIController uiController;

    [Header("Tracking settings")]
    [Tooltip("Seconds we wait before hiding, so one blurry camera frame does not restart the show.")]
    public float lostGraceSeconds = 0.5f;
    [Tooltip("If the card was gone for longer than this, the entrance plays again.")]
    public float replayAfterSeconds = 10f;

    /// <summary>True while the arena is on screen.</summary>
    public bool IsArenaVisible { get; private set; }

    private ObserverBehaviour observer;     // the Vuforia component on ImageTarget
    private bool targetIsTracked;
    private bool entranceHasPlayed;
    private float timeWhenHidden;
    private Coroutine hideRoutine;

    // Awake: hide everything before the first frame is drawn.
    private void Awake()
    {
        observer = GetComponent<ObserverBehaviour>();
        arenaRoot.SetActive(false);
    }

    // Start: subscribe to the Vuforia event. Vuforia calls our method when the status changes.
    private void Start()
    {
        if (observer != null) observer.OnTargetStatusChanged += OnTargetStatusChanged;
        uiController.ShowTrackingStatus(false);
    }

    // Always unsubscribe from events when the object is destroyed.
    private void OnDestroy()
    {
        if (observer != null) observer.OnTargetStatusChanged -= OnTargetStatusChanged;
    }

    // Vuforia calls this. TRACKED means the camera can see the card right now.
    private void OnTargetStatusChanged(ObserverBehaviour behaviour, TargetStatus status)
    {
        if (status.Status == Status.TRACKED) HandleTargetFound();
        else HandleTargetLost();
    }

    /// <summary>Called when the card is detected.</summary>
    public void HandleTargetFound()
    {
        if (targetIsTracked) return;        // already tracked: do nothing twice
        targetIsTracked = true;
        uiController.ShowTrackingStatus(true);

        // The card came back during the grace time: cancel hiding and carry on.
        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
            hideRoutine = null;
            audioManager.FadeIn();
            return;
        }
        ShowArena();
    }

    /// <summary>Called when the card is no longer visible.</summary>
    public void HandleTargetLost()
    {
        if (!targetIsTracked) return;
        targetIsTracked = false;
        uiController.ShowTrackingStatus(false);
        hideRoutine = StartCoroutine(HideAfterGrace());
    }

    // Shows the arena, then chooses between the full entrance and a quick resume.
    private void ShowArena()
    {
        IsArenaVisible = true;
        arenaRoot.SetActive(true);
        arenaController.PrepareArena();
        audioManager.StartCrowd();

        bool wasGoneForLong = Time.time - timeWhenHidden > replayAfterSeconds;
        if (!entranceHasPlayed || wasGoneForLong)
        {
            entranceHasPlayed = true;
            entranceSequence.Play();
        }
        else
        {
            entranceSequence.SkipToInteractive();
        }
    }

    // Fades the sound, waits a moment, then hides the arena completely.
    private IEnumerator HideAfterGrace()
    {
        audioManager.FadeOut(lostGraceSeconds);
        yield return new WaitForSeconds(lostGraceSeconds);

        entranceSequence.Cancel();          // stops the timeline and clears particles
        audioManager.StopAll();
        uiController.HideInformation();
        arenaRoot.SetActive(false);         // everything is a child of ArenaRoot, so all of it disappears
        IsArenaVisible = false;
        timeWhenHidden = Time.time;
        hideRoutine = null;
    }
}
