using System.Collections;
using UnityEngine;

/// <summary>
/// Makes the arena itself touchable. A Raycast finds which part was tapped:
/// champion, ring, stage or audience. Every part answers with its own reaction.
/// </summary>
public class ArenaInteraction : MonoBehaviour
{
    [Header("Other scripts")]
    public ChampionInfo championInfo;
    public ChampionAnimator championAnimator;
    public RefereeController referee;
    public WrestlerAnimator wrestler;
    public CrowdController crowdController;
    public ArenaLighting arenaLighting;
    public ArenaAudioManager audioManager;
    public ARTrackingController trackingController;

    [Header("Tap areas (invisible boxes)")]
    public Collider ringZone;
    public Collider wrestlerZone;
    public Collider stageZone;
    public Collider[] crowdZones;

    [Header("Moving parts")]
    public Transform ropes;
    public ParticleSystem[] stageSparks;
    public ParticleSystem confettiBurst;
    public float ropeShakeSeconds = 1.1f;
    public float ropeShakeHeight = 0.014f;
    public float cardDelay = 1.1f;

    private const float MaxRayDistance = 50f;
    private float ropeTimeLeft;
    private Coroutine openCard;

    /// <summary>Finds the tapped object and starts its reaction. Returns true if something was hit.</summary>
    public bool HandleTap(Vector2 screenPosition)
    {
        Ray ray = championInfo.arCamera.ScreenPointToRay(screenPosition);
        if (!Physics.Raycast(ray, out RaycastHit hit, MaxRayDistance)) return false;

        if (hit.collider == championInfo.championCollider) TapChampion();
        else if (hit.collider == wrestlerZone) DoWrestlerMove();
        else if (hit.collider == stageZone) TapStage();
        else if (hit.collider == ringZone) TapRing();
        else TapCrowd();
        return true;
    }

    // Champion: spin, confetti and cheering first, then the information card.
    private void TapChampion()
    {
        championAnimator.Celebrate();
        confettiBurst.Emit(70);
        audioManager.PlayCheer();
        crowdController.React(0.9f);
        if (openCard != null) StopCoroutine(openCard);
        openCard = StartCoroutine(OpenCardLater());
    }

    private IEnumerator OpenCardLater()
    {
        yield return new WaitForSeconds(cardDelay);
        openCard = null;
        if (trackingController.IsArenaVisible) championInfo.uiController.ShowInformation();
    }

    /// <summary>Wrestler: the next move, with a cheer. Also used by the ACTION button.</summary>
    public void DoWrestlerMove()
    {
        wrestler.PlayNext();
        audioManager.PlayCheer();
        arenaLighting.FireCameraFlashes(12);
    }

    // Stage: fireworks.
    private void TapStage()
    {
        for (int i = 0; i < stageSparks.Length; i++) stageSparks[i].Play();
        audioManager.PlaySparks();
        crowdController.React(0.7f);
    }

    // Audience: a wave runs around the arena, with camera flashes.
    private void TapCrowd()
    {
        crowdController.StartWave();
        arenaLighting.FireCameraFlashes(20);
        audioManager.PlayCheer();
    }

    // Ring: the bell rings.
    private void TapRing()
    {
        audioManager.PlayBell();
        OnBell();
    }

    /// <summary>Everything that moves when the bell rings: ropes, referee and crowd.</summary>
    public void OnBell()
    {
        ShakeRopes();
        referee.Signal();
        crowdController.React(0.6f);
    }

    /// <summary>Also called by the wrestler when he lands.</summary>
    public void ShakeRopes() { ropeTimeLeft = ropeShakeSeconds; }

    // The ropes shake quickly at first and then become calm.
    private void Update()
    {
        if (ropeTimeLeft <= 0f) return;
        ropeTimeLeft = Mathf.Max(0f, ropeTimeLeft - Time.deltaTime);
        float strength = ropeTimeLeft / ropeShakeSeconds;
        ropes.localPosition = new Vector3(0f, Mathf.Sin(Time.time * 55f) * ropeShakeHeight * strength * strength, 0f);
    }
}
