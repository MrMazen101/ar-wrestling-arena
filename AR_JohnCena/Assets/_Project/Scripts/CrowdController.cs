using UnityEngine;

/// <summary>
/// Makes the audience jump and sway. Every person is a tiny mesh, and this one
/// script moves all of them. That is cheaper than one Animator per person.
/// </summary>
public class CrowdController : MonoBehaviour
{
    [Header("Audience")]
    [Tooltip("Filled by the scene builder. One entry per person.")]
    public Transform[] people;

    [Header("Movement")]
    public float jumpHeight = 0.045f;
    public float swayDegrees = 9f;
    [Tooltip("How fast the crowd changes between calm and excited.")]
    public float moodChangeSpeed = 1.5f;
    [Tooltip("How long an extra reaction lasts, in seconds.")]
    public float reactionSeconds = 3f;
    public float waveSeconds = 3.2f;
    public float waveHeight = 0.09f;

    /// <summary>0 = quiet, 1 = everybody is jumping.</summary>
    public float CurrentIntensity { get; private set; }

    private float baseIntensity;            // set by the entrance sequence
    private float reactionStrength;         // extra energy from the bell and cheer buttons
    private float reactionTimeLeft;

    // Random values, chosen once, so that people do not move together like robots.
    private Vector3[] startPositions;
    private Quaternion[] startRotations;
    private float[] timeOffsets;
    private float[] speeds;
    private float[] waveOrder;              // 0 to 1: place of each person in the wave
    private float waveTime = -1f;           // -1 means there is no wave

    private void Awake()
    {
        int count = people.Length;
        startPositions = new Vector3[count];
        startRotations = new Quaternion[count];
        timeOffsets = new float[count];
        speeds = new float[count];
        waveOrder = new float[count];
        for (int i = 0; i < count; i++)
        {
            startPositions[i] = people[i].localPosition;
            startRotations[i] = people[i].localRotation;
            timeOffsets[i] = Random.Range(0f, 10f);
            speeds[i] = Random.Range(5f, 9f);
            // The angle around the arena decides when a person stands up.
            waveOrder[i] = Mathf.Repeat(Mathf.Atan2(startPositions[i].x, -startPositions[i].z) / (2f * Mathf.PI) + 0.5f, 1f);
        }
    }

    /// <summary>Sets the normal energy of the crowd (0 to 1).</summary>
    public void SetIntensity(float value) { baseIntensity = Mathf.Clamp01(value); }

    /// <summary>Adds a short burst of excitement on top of the normal energy.</summary>
    public void React(float strength)
    {
        reactionStrength = Mathf.Clamp01(strength);
        reactionTimeLeft = reactionSeconds;
    }

    /// <summary>Starts a stadium wave that travels around the arena twice.</summary>
    public void StartWave() { waveTime = 0f; }

    private void Update()
    {
        UpdateMood();
        UpdateWave();
        for (int i = 0; i < people.Length; i++) MovePerson(i);
    }

    // Moves the current energy smoothly towards the energy we want.
    private void UpdateMood()
    {
        reactionTimeLeft = Mathf.Max(0f, reactionTimeLeft - Time.deltaTime);
        float wanted = reactionTimeLeft > 0f ? Mathf.Max(baseIntensity, reactionStrength) : baseIntensity;
        CurrentIntensity = Mathf.MoveTowards(CurrentIntensity, wanted, moodChangeSpeed * Time.deltaTime);
    }

    private void UpdateWave()
    {
        if (waveTime < 0f) return;
        waveTime += Time.deltaTime;
        if (waveTime > waveSeconds) waveTime = -1f;
    }

    // How high this person jumps because of the stadium wave.
    private float GetWaveHeight(int i)
    {
        if (waveTime < 0f) return 0f;
        float front = Mathf.Repeat(waveTime / waveSeconds * 2f, 1f);
        float distance = Mathf.Abs(Mathf.DeltaAngle(front * 360f, waveOrder[i] * 360f)) / 45f;
        return Mathf.Clamp01(1f - distance) * waveHeight;
    }

    // A sine wave gives an up and down movement. Abs keeps the feet above the floor.
    private void MovePerson(int i)
    {
        float wave = Mathf.Sin(Time.time * speeds[i] + timeOffsets[i]);
        float height = Mathf.Abs(wave) * jumpHeight * CurrentIntensity + GetWaveHeight(i);
        float sway = wave * swayDegrees * CurrentIntensity;
        people[i].localPosition = startPositions[i] + new Vector3(0f, height, 0f);
        people[i].localRotation = startRotations[i] * Quaternion.Euler(0f, 0f, sway);
    }
}
