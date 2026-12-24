using UnityEngine;

/// <summary>
/// A small original 3D referee. He walks along the left side of the ring, and when the bell
/// rings he stops, turns to the viewer and raises one arm.
/// </summary>
public class RefereeController : MonoBehaviour
{
    public Transform leftLeg, rightLeg, leftArm, rightArm;
    public float sideX = -0.47f;
    public float walkLength = 0.42f;
    public float walkSpeed = 0.13f;
    public float stepSpeed = 7f;
    public float signalSeconds = 2.4f;

    private float walked;
    private float signalTimeLeft;
    private float raise;                    // 0 = arm down, 1 = arm up

    /// <summary>Called when the bell rings.</summary>
    public void Signal() { signalTimeLeft = signalSeconds; }

    private void Update()
    {
        signalTimeLeft = Mathf.Max(0f, signalTimeLeft - Time.deltaTime);
        bool signalling = signalTimeLeft > 0f;
        raise = Mathf.MoveTowards(raise, signalling ? 1f : 0f, Time.deltaTime * 4f);
        if (!signalling) walked += walkSpeed * Time.deltaTime;

        // Walk to the front and back again. PingPong goes 0, 1, 0, 1...
        float z = Mathf.PingPong(walked, walkLength) - walkLength * 0.75f;
        bool towardsBack = Mathf.Repeat(walked, walkLength * 2f) < walkLength;
        transform.localPosition = new Vector3(sideX, 0f, z);
        Quaternion walking = Quaternion.Euler(0f, towardsBack ? 0f : 180f, 0f);
        Quaternion facingViewer = Quaternion.Euler(0f, 180f, 0f);
        transform.localRotation = Quaternion.Slerp(walking, facingViewer, raise);

        // Legs and arms swing in opposite directions.
        float swing = Mathf.Sin(Time.time * stepSpeed) * 24f * (1f - raise);
        leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
        rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
        leftArm.localRotation = Quaternion.Euler(-swing, 0f, 0f);
        float wave = Mathf.Sin(Time.time * 9f) * 9f * raise;
        rightArm.localRotation = Quaternion.Euler(swing, 0f, Mathf.Lerp(0f, 165f + wave, raise));
    }
}
