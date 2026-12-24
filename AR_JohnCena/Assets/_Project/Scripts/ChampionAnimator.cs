using UnityEngine;

/// <summary>
/// Moves the champion display like a stage prop: it pops up with a spin, sways to the
/// music and spins again when the user taps it. The photograph itself is never changed.
/// </summary>
public class ChampionAnimator : MonoBehaviour
{
    [Tooltip("Parent of the photo and its acrylic edge.")]
    public Transform photoPivot;
    [Tooltip("The glowing ring on the trophy base.")]
    public Transform glowRing;

    public float appearSeconds = 1.1f;
    public float swayDegrees = 20f;
    public float swaySpeed = 0.9f;
    public float beatsPerMinute = 140f;     // the same tempo as the entrance music
    public float spinSeconds = 1.2f;

    private float timeSinceAppeared;
    private float spinTimeLeft;

    // OnEnable runs every time the display is switched on, so the pop-up repeats on replay.
    private void OnEnable()
    {
        timeSinceAppeared = 0f;
        spinTimeLeft = 0f;
        photoPivot.localScale = Vector3.zero;
    }

    /// <summary>One full spin. Called when the user taps the champion.</summary>
    public void Celebrate() { spinTimeLeft = spinSeconds; }

    private void Update()
    {
        timeSinceAppeared += Time.deltaTime;
        spinTimeLeft = Mathf.Max(0f, spinTimeLeft - Time.deltaTime);

        // 0 to 1 while the display is appearing.
        float appear = Mathf.Clamp01(timeSinceAppeared / appearSeconds);
        float smooth = Mathf.SmoothStep(0f, 1f, appear);
        float overshoot = 1f + Mathf.Sin(appear * Mathf.PI) * 0.12f;    // grows a little too big, then settles

        // Beat: a value that jumps to 1 on every beat and falls back to 0.
        float beat = 1f - Mathf.Repeat(Time.time * beatsPerMinute / 60f, 1f);
        float bounce = 1f + beat * beat * 0.022f;
        photoPivot.localScale = new Vector3(smooth * overshoot, smooth * overshoot * bounce, smooth);

        float appearSpin = (1f - smooth) * 540f;
        float tapSpin = Mathf.SmoothStep(0f, 360f, 1f - spinTimeLeft / spinSeconds);
        float sway = Mathf.Sin(timeSinceAppeared * swaySpeed) * swayDegrees * appear;
        photoPivot.localRotation = Quaternion.Euler(0f, sway + appearSpin + tapSpin, 0f);

        float glow = 1f + beat * 0.05f;
        glowRing.localScale = new Vector3(glow, 1f, glow);
    }
}
