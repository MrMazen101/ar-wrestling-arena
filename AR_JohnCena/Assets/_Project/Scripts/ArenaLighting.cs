using UnityEngine;

/// <summary>
/// Controls every light. Only a few are real Unity lights, because real lights are
/// slow on phones. The beams and LED screens are glowing meshes, and they read
/// their brightness from three global shader numbers that this script changes.
/// </summary>
public class ArenaLighting : MonoBehaviour
{
    [Header("Real lights")]
    public Light mainLight;                 // the Directional Light
    public Light ringLight;                 // white spotlight above the ring
    public Light redLight;
    public Light blueLight;

    [Header("Moving spotlight heads (each one holds a glowing beam)")]
    public Transform[] movingHeads;
    public GameObject[] ringBeams;          // white and golden beams on the champion
    public float sweepDegrees = 28f;
    public float cinematicSpeed = 1.3f;
    public float calmSpeed = 0.35f;

    [Header("Camera flashes")]
    public ParticleSystem cameraFlashes;

    [Header("Brightness when the arena is fully lit")]
    public float fullMainLight = 0.9f;
    public float fullRingLight = 2.2f;
    public float fullColorLight = 2.5f;
    public float brightnessChangeSpeed = 1.6f;

    /// <summary>True = moving show lights. False = calm white light.</summary>
    public bool IsCinematic { get; private set; } = true;

    // Names of the global numbers used by our shaders. The IDs are faster than text.
    private static readonly int BeamGlowId = Shader.PropertyToID("_ArenaBeamGlow");
    private static readonly int LedGlowId = Shader.PropertyToID("_ArenaLedGlow");
    private static readonly int NameRevealId = Shader.PropertyToID("_ArenaNameReveal");

    // Each brightness has a current value that follows its wanted value.
    private float beamNow, beamWanted;
    private float ledNow, ledWanted;
    private float nameNow, nameWanted;
    private float mainNow, mainWanted;
    private float ringNow, ringWanted;

    private Quaternion[] headStartRotations;
    private float sweepTime;
    private float redRange, blueRange, ringRange;

    private void Awake()
    {
        headStartRotations = new Quaternion[movingHeads.Length];
        for (int i = 0; i < movingHeads.Length; i++) headStartRotations[i] = movingHeads[i].localRotation;
        ringRange = ringLight.range;
        redRange = redLight.range;
        blueRange = blueLight.range;
    }

    private void Update()
    {
        MoveBrightness();
        ApplyBrightness();
        SweepSpotlights();
    }

    // ---------- Steps used by the entrance sequence ----------

    /// <summary>Second 0: almost dark, only a little LED light.</summary>
    public void StartDark()
    {
        IsCinematic = true;
        beamNow = beamWanted = 0f;
        nameNow = nameWanted = 0f;
        ringNow = ringWanted = 0f;
        mainNow = mainWanted = 0.12f;
        ledNow = 0f;
        ledWanted = 0.3f;
        SetRingBeams(false);
    }

    public void StartSpotlights() { beamWanted = 1f; }
    public void TurnOnScreens() { ledWanted = 1f; }
    public void RevealName() { nameWanted = 1f; }

    public void LightTheRing()
    {
        ringWanted = 1f;
        mainWanted = 0.35f;
        SetRingBeams(true);
    }

    /// <summary>Everything on. This is also the normal state after the show.</summary>
    public void ShowFullArena()
    {
        beamWanted = IsCinematic ? 1f : 0.25f;
        ledWanted = nameWanted = ringWanted = 1f;
        mainWanted = IsCinematic ? 0.75f : 1.15f;
        SetRingBeams(true);
    }

    /// <summary>Used by the Lights button.</summary>
    public void SetCinematicMode(bool cinematic)
    {
        IsCinematic = cinematic;
        ShowFullArena();
    }

    // ---------- Camera flashes ----------

    public void StartCameraFlashes() { cameraFlashes.Play(); }
    public void StopCameraFlashes() { cameraFlashes.Stop(true, ParticleSystemStopBehavior.StopEmitting); }
    public void FireCameraFlashes(int count) { cameraFlashes.Emit(count); }

    /// <summary>The range of a light is in meters, so we scale it together with the arena.</summary>
    public void SetSizeMultiplier(float size)
    {
        ringLight.range = ringRange * size;
        redLight.range = redRange * size;
        blueLight.range = blueRange * size;
    }

    // ---------- Work done every frame ----------

    private void MoveBrightness()
    {
        float step = brightnessChangeSpeed * Time.deltaTime;
        beamNow = Mathf.MoveTowards(beamNow, beamWanted, step);
        ledNow = Mathf.MoveTowards(ledNow, ledWanted, step);
        nameNow = Mathf.MoveTowards(nameNow, nameWanted, step);
        mainNow = Mathf.MoveTowards(mainNow, mainWanted, step);
        ringNow = Mathf.MoveTowards(ringNow, ringWanted, step);
    }

    private void ApplyBrightness()
    {
        Shader.SetGlobalFloat(BeamGlowId, beamNow);
        Shader.SetGlobalFloat(LedGlowId, ledNow);
        Shader.SetGlobalFloat(NameRevealId, nameNow);
        mainLight.intensity = fullMainLight * mainNow;
        ringLight.intensity = fullRingLight * ringNow;
        redLight.intensity = fullColorLight * beamNow;
        blueLight.intensity = fullColorLight * beamNow;
    }

    // Turns each head with sine waves. Neighbours use a different offset, so the beams cross.
    private void SweepSpotlights()
    {
        sweepTime += Time.deltaTime * (IsCinematic ? cinematicSpeed : calmSpeed);
        for (int i = 0; i < movingHeads.Length; i++)
        {
            float side = Mathf.Sin(sweepTime + i * 1.7f) * sweepDegrees;
            float forward = Mathf.Cos(sweepTime * 0.8f + i * 2.3f) * sweepDegrees * 0.6f;
            movingHeads[i].localRotation = headStartRotations[i] * Quaternion.Euler(forward, 0f, side);
        }
    }

    private void SetRingBeams(bool visible)
    {
        for (int i = 0; i < ringBeams.Length; i++) ringBeams[i].SetActive(visible);
    }
}
